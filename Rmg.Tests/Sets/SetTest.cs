using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.Sets;

/// <summary>A part's rhythm, feel or figure set in a section (<see cref="Set" />), as the editor sets it, each song starting as no set has it (<see cref="TestCorpus.Unset" />).</summary>
public sealed class SetTest
{
    private static SongStructure FormOf(CorpusSong song) => (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;

    /// <summary>A section's draws: its chords, bar patterns, plays and its chords parts' arpeggios, by section and track.</summary>
    private static Dictionary<(string Point, int Section, int Track), string> Draws(CorpusSong song) => song.Trace
        .Where(x => x.Point is TracePoints.Progression or TracePoints.BarLetters or TracePoints.SectionLength or TracePoints.Arpeggio or TracePoints.PhraseScheme)
        .ToDictionary(x => (x.Point, x.Section, x.Track), x => x.Value switch { ImmutableArray<int> values => string.Join(",", values), var value => $"{value}" });

    /// <summary>The notes of a song's parts, by track, where they start and their pitches, in the spans given or out of them.</summary>
    private static IEnumerable<(int, double, string)> Notes(CorpusSong song, Func<int, bool> tracks, Func<double, bool> at) => song.Song.Notes!.Where(x => tracks(x.Key))
        .SelectMany(t => t.Value.Where(n => at(n.Position)).Select(n => (t.Key, Math.Round(n.Position, 6), string.Join(",", n.Value.Pitches))));

    private static readonly string Bass = GenreChoices.Rhythms[RhythmPart.Bass].Name;

    /// <summary>
    ///     A set draws nothing: a section set its bass's speed, feel and figure draws every section's chords, bar patterns,
    ///     plays and arpeggios as it did; and the bass plays otherwise in the section in most songs.
    /// </summary>
    [Test]
    public async Task ASet_DrawsNothing_AndPlaysThePartOtherwise()
    {
        var (changed, songs) = (0, 0);
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            var form = FormOf(song);
            var id = form.SectionIds[form.SectionIds.Length / 2];
            var key = form.KeyOf(id);
            var set = TestCorpus.Get(song.Seed, song.Overrides with
            {
                Sets = [new Set(key, Bass, "speed", 1), new Set(key, GenreChoices.PartFeels[RhythmPart.Bass].Name, "tuplets3", null), new Set(key, GenreChoices.Figures[FigurePlayer.Bass].Name, "eighths", null)]
            });
            var (before, after) = (Draws(song), Draws(set));
            await Assert.That(after.Keys.ToHashSet().SetEquals(before.Keys)).IsTrue().Because($"seed {song.Seed}");
            foreach (var (point, value) in before)
                await Assert.That(after[point]).IsEqualTo(value).Because($"seed {song.Seed}, {point}");
            var bass = song.Song.Track(TrackRole.Bass);
            if (bass < 0)
                continue;
            var spans = song.Map.Sections.Where(x => x.SectionId == id).ToArray();
            songs++;
            changed += Notes(song, x => x == bass, x => spans.Any(s => s.IsWithin(x))).SequenceEqual(Notes(set, x => x == bass, x => spans.Any(s => s.IsWithin(x)))) ? 0 : 1;
        }
        Console.WriteLine($"{changed} of {songs} songs' basses played otherwise in the set section");
        // seen 63 of 64 at offset 0
        await Assert.That(changed).IsGreaterThan(songs / 2);
    }

    /// <summary>
    ///     A part's rhythm set back at what it inherits, the genre's value of every setting and its busyness, plays the
    ///     song as it was, as a set lands as its difference from what it inherits.
    /// </summary>
    [Test]
    public async Task ARhythmSetAtWhatItInherits_PlaysTheSongAsItWas()
    {
        // the corpus's songs, and songs of a genre that moves the bass's and the hi-hat's rhythms off the songs'
        var genre = new Genre(new[] { (RhythmPart.Bass, new[] { ("speed", 0.8), ("offbeat", 0.9), ("fullness", 0.3) }), (RhythmPart.Time, [("fineness", 0.2), ("repetition", 0.7)]) }
            .ToImmutableDictionary(x => GenreChoices.Rhythms[x.Item1].Name, x => x.Item2.ToImmutableDictionary(y => y.Item1, y => new Rmg.Core.Probabilities.ByConvention(y.Item2, y.Item2, y.Item2))));
        foreach (var song in TestCorpus.Stream(16).Select(TestCorpus.Unset).Concat(Enumerable.Range(0, 8).Select(x => TestCorpus.Unset(TestCorpus.Get(x, new SongOverrides(Genre: genre))))))
        {
            var form = FormOf(song);
            var key = form.KeyOf(form.SectionIds[0]);
            var inherited = (ImmutableDictionary<string, ImmutableDictionary<string, double>>)song.Trace.Single(x => x.Point == TracePoints.PartRhythms).Value!;
            ImmutableArray<Set> sets = [..GenreChoices.Rhythms.Values.SelectMany(choice => choice.Options.Select(o => new Set(key, choice.Name, o.Name, inherited[choice.Name][o.Name])))];
            var set = TestCorpus.Get(song.Seed, song.Overrides with { Sets = sets });
            await Assert.That(Notes(set, _ => true, _ => true).SequenceEqual(Notes(song, _ => true, _ => true))).IsTrue().Because($"seed {song.Seed}");
        }
    }

    /// <summary>A figure set plays where no rule of its section overrides it, and is reported overridden where one does.</summary>
    [Test]
    public async Task AFigureSet_PlaysIt_OrIsReportedOverridden()
    {
        var (played, overridden) = (0, 0);
        var choice = GenreChoices.Figures[FigurePlayer.Bass].Name;
        foreach (var song in TestCorpus.Stream(32).Select(TestCorpus.Unset))
        {
            var form = FormOf(song);
            var id = form.SectionIds[0];
            var set = TestCorpus.Get(song.Seed, song.Overrides with { Sets = [new Set(form.KeyOf(id), choice, "eighths", null)] });
            // the figures each appearance of the section plays, its own where it plays a variant of its own (an edited song's)
            var traced = set.Trace.Concat(set.VariantTrace).Where(x => x.Point == TracePoints.Figures && x.Section == id).ToArray();
            var plays = Enumerable.Range(0, set.Map.Sections.Length).Where(x => set.Map.Sections[x].SectionId == id)
                .Select(x => (ImmutableDictionary<FigurePlayer, string>?)(traced.FirstOrDefault(e => e.Appearance == x) ?? traced.FirstOrDefault(e => e.Appearance is null))?.Value).ToArray();
            var reported = set.Song.Edits!.Overridden.Any(x => x.Choice == choice && x.Section == form.KeyOf(id).Value);
            await Assert.That(plays.All(x => x?.GetValueOrDefault(FigurePlayer.Bass) == "eighths") || reported).IsTrue().Because($"seed {song.Seed}");
            played += reported ? 0 : 1;
            overridden += reported ? 1 : 0;
            // and its own rhythm set, no figure laid
            var own = TestCorpus.Get(song.Seed, song.Overrides with { Sets = [new Set(form.KeyOf(id), choice, Figures.Own, null)] });
            var ownFigures = (ImmutableDictionary<FigurePlayer, string>?)own.Trace.SingleOrDefault(x => x.Point == TracePoints.Figures && x.Section == id)?.Value;
            await Assert.That(ownFigures?.ContainsKey(FigurePlayer.Bass) ?? false).IsFalse().Because($"seed {song.Seed}");
            await Assert.That(own.Song.Edits!.Overridden).IsEmpty().Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{played} of 32 songs' first sections play the bass's set figure, {overridden} report it overridden");
        // seen 25 of 32 at offset 0, the 7 others calm sections
        await Assert.That(played).IsGreaterThan(16);
    }

    /// <summary>A part's feel set in a section is the feel it plays there, as the view shows it.</summary>
    [Test]
    public async Task AFeelSet_IsTheFeelThePartPlays()
    {
        var choice = GenreChoices.PartFeels[RhythmPart.Bass].Name;
        foreach (var song in TestCorpus.Stream(16).Select(TestCorpus.Unset))
        {
            var form = FormOf(song);
            var id = form.SectionIds[0];
            var set = TestCorpus.Get(song.Seed, song.Overrides with { Sets = [new Set(form.KeyOf(id), choice, "tuplets3", null)] });
            foreach (var entry in set.Trace.Where(x => x.Point == TracePoints.PartFeel && x.Section == id && (((string Choice, string Feel))x.Value!).Choice == choice))
                await Assert.That((((string, string Feel))entry.Value!).Feel).IsEqualTo("tuplets3").Because($"seed {song.Seed}");
        }
    }

    /// <summary>A chords part's arpeggio set in a section is the pattern it breaks its chords in there, and whole chords set keep them whole.</summary>
    [Test]
    public async Task AnArpeggioSet_IsThePatternThePartPlays()
    {
        var (choice, checkedSongs) = (GenreChoices.PartArpeggios[TrackRole.Chords].Name, 0);
        foreach (var song in TestCorpus.Stream(16).Select(TestCorpus.Unset))
        {
            var chords = song.Song.Track(TrackRole.Chords);
            if (chords < 0)
                continue;
            var form = FormOf(song);
            var id = form.SectionIds[0];
            foreach (var (option, pattern) in new[] { ("up", ArpeggioPattern.Up), ("none", ArpeggioPattern.None) })
            {
                var set = TestCorpus.Get(song.Seed, song.Overrides with { Sets = [new Set(form.KeyOf(id), choice, option, null)] });
                var played = set.Trace.Where(x => x.Point == TracePoints.Arpeggio && x.Section == id && x.Track == chords).Select(x => (ArpeggioPattern)x.Value!).ToArray();
                await Assert.That(played).IsEquivalentTo([pattern]).Because($"seed {song.Seed}, {option}");
            }
            checkedSongs++;
        }
        await Assert.That(checkedSongs).IsGreaterThan(8);
    }

    /// <summary>A set of a section the song does not play is not applied and says so; a set that is none fails its check.</summary>
    [Test]
    public async Task ASetOfNoSection_IsNotApplied_AndOneThatIsNoSet_FailsItsCheck()
    {
        var song = TestCorpus.Unset(TestCorpus.Get(0));
        var missing = Enum.GetValues<SectionRole>().Select(x => new SectionKey(~(long)x)).First(x => !FormOf(song).SectionIds.Any(id => FormOf(song).KeyOf(id) == x));
        var set = TestCorpus.Get(0, song.Overrides with { Sets = [new Set(missing, Bass, "speed", 1)] });
        // the song's own edits not applied, an edited corpus's take of an appearance its form edit drops, left out
        await Assert.That(set.Song.Edits!.NotApplied.Except(song.Song.Edits!.NotApplied).Select(x => (x.Edit, x.Section))).IsEquivalentTo([("set", (long?)missing.Value)]);

        var key = new SectionKey(~(long)SectionRole.Chorus);
        await Assert.That(() => new SongOverrides(Sets: [new Set(key, Bass, "speed", 1.5)]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Sets: [new Set(key, Bass, "speed", null)]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Sets: [new Set(key, "meter", "fourFour", null)]).Check()).Throws<ArgumentException>();
        await Assert.That(() => new SongOverrides(Sets: [new Set(key, GenreChoices.Figures[FigurePlayer.Bass].Name, "eighths", null), new Set(key, GenreChoices.Figures[FigurePlayer.Bass].Name, "walk", null)]).Check())
            .Throws<ArgumentException>();
        new SongOverrides(Sets: [new Set(key, Bass, "speed", 1), new Set(key, Bass, "fullness", 0)]).Check();
    }
}
