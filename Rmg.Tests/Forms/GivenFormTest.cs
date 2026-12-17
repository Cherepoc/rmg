using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Forms;

/// <summary>A form given in place of the song's own (<see cref="GivenForm" />), as the editor gives it.</summary>
public sealed class GivenFormTest
{
    private static byte[] Midi(Song song)
    {
        using var stream = new MemoryStream();
        Render.RenderSong(song).Write(stream, null);
        return stream.ToArray();
    }

    private static SongStructure FormOf(CorpusSong song) => (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;

    private static double LeanOf(CorpusSong song) => (((double Lean, bool HasTarget))song.Trace.Single(x => x.Point == TracePoints.PlaysLean).Value!).Lean;

    /// <summary>A song given back its own form and plays lean is the song it was, a genre's length among them, so that the editor's first edit changes only what it edits.</summary>
    [Test]
    public async Task ASongGivenItsOwnForm_IsTheSongItWas()
    {
        var presets = GenrePresets.All.ToArray();
        var changed = TestCorpus.InParallel(Enumerable.Range(0, 64), seed =>
        {
            var overrides = seed % 2 == 0 ? SongOverrides.None : new SongOverrides(Genre: GenrePresets.Genre(presets[seed % presets.Length]));
            var song = TestCorpus.Unedited(seed, overrides);
            var again = TestCorpus.Get(seed, overrides with { Form = new GivenForm(FormOf(song)), PlaysLean = LeanOf(song) });
            // and a song given a length, which the lean given keeps its passes from, the length told overridden
            var lengthened = TestCorpus.Unedited(seed, overrides with { Length = 200 });
            var lengthenedAgain = TestCorpus.Get(seed, overrides with { Length = 200, Form = new GivenForm(FormOf(lengthened)), PlaysLean = LeanOf(lengthened) });
            return Midi(song.Song).SequenceEqual(Midi(again.Song)) && Midi(lengthened.Song).SequenceEqual(Midi(lengthenedAgain.Song))
                   && lengthenedAgain.Song.Edits!.Overridden.Any(x => x.What == "length") ? null : (int?)seed;
        }).OfType<int>().ToArray();
        await Assert.That(changed).IsEmpty();
    }

    /// <summary>The edits of an order a test gives a form of so many sections: the first two swapped, an appearance played again first, the last dropped, and one alone.</summary>
    private static IEnumerable<ImmutableArray<FormPlace>> OrdersOf(int count)
    {
        var all = Enumerable.Range(0, count).Select(x => new FormPlace(x, 0)).ToArray();
        if (count >= 2)
            yield return [all[1], all[0], ..all.Skip(2)];
        yield return [new(count - 1, 1), ..all];
        if (count >= 2)
            yield return [..all.SkipLast(1)];
        yield return [all[0]];
    }

    /// <summary>
    ///     A form whose order is edited, an appearance moved, played again first, or the last dropped, or played alone, plays
    ///     its appearances in the order given, the last played again too, each keyed apart, every appearance the song kept
    ///     keyed as it was wherever it plays, and every section it still plays but its first and last as long as it was.
    /// </summary>
    [Test]
    public async Task AnOrderGiven_PlaysItsAppearancesInIt_EachKeyedByWhatItIs_ItsSectionsAsTheyWere()
    {
        var wrong = TestCorpus.InParallel(Enumerable.Range(0, 32), seed =>
        {
            var song = TestCorpus.Unedited(seed, new SongOverrides(LastRepeat: true));
            var form = FormOf(song);
            Dictionary<int, int> Plays(CorpusSong x) => x.Trace.Where(t => t.Point == TracePoints.SectionLength).ToDictionary(t => t.Section, t => (int)t.Value!);
            var plays = Plays(song);
            var keys = Enumerable.Range(0, form.SectionIds.Length).ToDictionary(x => new FormPlace(x, 0), x => song.Map.Appearances[x]);
            foreach (var order in OrdersOf(form.SectionIds.Length))
            {
                var given = new GivenForm(form, order);
                var edited = TestCorpus.Get(seed, new SongOverrides(Form: given, PlaysLean: LeanOf(song), LastRepeat: true));
                var played = edited.Map.Sections.Select(x => x.SectionId).Take(order.Length);
                var editedPlays = Plays(edited);
                var middle = given.Played.Distinct().Where(id => id != given.Played[0] && id != given.Played[^1]);
                if (!played.SequenceEqual(given.Played)
                    || edited.Map.Appearances.Distinct().Count() != edited.Map.Appearances.Length
                    || order.Select((x, i) => (x, i)).Any(x => keys.TryGetValue(x.x, out var key) && edited.Map.Appearances[x.i] != key)
                    || middle.Any(id => id != form.SectionIds[0] && id != form.SectionIds[^1] && editedPlays[id] != plays[id]))
                    return (int?)seed;
            }
            return null;
        }).OfType<int>().ToArray();
        await Assert.That(wrong).IsEmpty();
    }

    /// <summary>An intro given off starts the song with its first section; a last repeat given plays, or is told overridden where a fade or a last section never heard before rules it out.</summary>
    [Test]
    public async Task AnIntroGivenOff_StartsWithTheFirstSection_AndALastRepeatGiven_PlaysOrIsToldOverridden()
    {
        var wrong = TestCorpus.InParallel(Enumerable.Range(0, 64), seed =>
        {
            var plain = TestCorpus.Get(seed, new SongOverrides(Intro: false));
            var repeated = TestCorpus.Get(seed, new SongOverrides(LastRepeat: true));
            var never = TestCorpus.Get(seed, new SongOverrides(LastRepeat: false));
            bool Repeats(CorpusSong song) => (bool)song.Trace.Single(x => x.Point == TracePoints.LastRepeat).Value!;
            // nothing told overridden but of a set, a rule playing it otherwise or a note, as an edited corpus's own may be
            return plain.Map.Intro.Kind == IntroKind.Cold && plain.Trace.Single(x => x.Point == TracePoints.OpeningAlone).Value is null
                   && Repeats(repeated) != repeated.Song.Edits!.Overridden.Any(x => x.What == "lastRepeat")
                   && !Repeats(never) && never.Song.Edits!.Overridden.All(x => x.Choice is not null) ? null : (int?)seed;
        }).OfType<int>().ToArray();
        await Assert.That(wrong).IsEmpty();
    }

    /// <summary>A riff section given in a song without its riff is not applied, the song keeping its own form and saying why.</summary>
    [Test]
    public async Task ARiffSectionGiven_WithoutTheRiff_IsNotApplied()
    {
        // the intro coming back by the order, as a riff section does
        var riffed = new GivenForm(new SongStructure([0, 1, 2], ImmutableDictionary<int, SectionRole>.Empty.Add(0, SectionRole.Intro).Add(1, SectionRole.Verse).Add(2, SectionRole.Chorus)),
            [new(0, 0), new(1, 0), new(2, 0), new(0, 1)]);
        var song = TestCorpus.Get(0, new SongOverrides(Form: riffed, Parts: ImmutableDictionary<TrackRole, bool>.Empty.Add(TrackRole.Riff, false)));
        await Assert.That(song.Song.Edits!.NotApplied.Select(x => x.Edit)).IsEquivalentTo(["form"]);
        await Assert.That(FormOf(song)).IsNotEqualTo(riffed.Base);
    }

    /// <summary>A form that is no form fails its check, as the request does with a 400.</summary>
    [Test]
    public async Task AFormThatIsNoForm_FailsItsCheck()
    {
        var form = FormOf(TestCorpus.Get(0));
        GivenForm[] wrong =
        [
            new(form with { SectionIds = [] }),
            new(form with { SectionIds = [..form.SectionIds, 99] }),
            new(form with { Pass = -1 }),
            new(form, []),
            new(form, [new(form.SectionIds.Length, 0)]),
            new(form, [new(0, 0), new(0, 0)]),
            new(form, [new(0, -1)]),
        ];
        await Assert.That(() => new SongOverrides(PlaysLean: 1000).Check()).Throws<ArgumentOutOfRangeException>();
        foreach (var given in wrong)
            await Assert.That(() => new SongOverrides(Form: given).Check()).Throws<ArgumentException>();
        new SongOverrides(Form: new GivenForm(form, [new(0, 0), new(0, 1)])).Check();
    }
}
