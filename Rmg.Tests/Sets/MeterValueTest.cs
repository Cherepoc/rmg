using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;
using Rmg.Tests.Scales;

namespace Rmg.Tests.Sets;

/// <summary>
///     A section's meter set (<see cref="SongSets.Meter" />), for every appearance only, as the editor sets it, the record of what
///     it drew and plays (<see cref="SectionValueTrace" />, <see cref="MeterValue" />) and what it reaches beyond its bars
///     (<see cref="MeterReach" />). Each song starts as no set has it (<see cref="TestCorpus.Unset" />), an edited corpus's own
///     left out.
/// </summary>
public sealed class MeterValueTest
{
    private static readonly string MeterChoice = SongSets.Meter.Name;

    private static SongStructure FormOf(CorpusSong song) => (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;

    /// <summary>The song with sets added to those it was made with.</summary>
    private static CorpusSong With(CorpusSong song, params Set[] sets) => TestCorpus.Get(song.Seed, song.Overrides with { Sets = [..song.Overrides.Sets ?? [], ..sets] });

    private static byte[] Midi(CorpusSong song)
    {
        using var stream = new MemoryStream();
        song.Rendered.Write(stream, null);
        return stream.ToArray();
    }

    /// <summary>Every section's meter as the song plays it, by its id.</summary>
    private static ImmutableDictionary<int, Meter> MetersOf(CorpusSong song) => (ImmutableDictionary<int, Meter>)song.Trace.Single(x => x.Point == TracePoints.SectionMeter).Value!;

    /// <summary>What a section drew and plays of its meter, as the section's record has it, decided before any section is made.</summary>
    private static SectionValueTrace ValueOf(CorpusSong song, int id) =>
        song.Trace.Where(x => x.Point == TracePoints.SectionValue && x.Section == id && x.Appearance is null).Select(x => (SectionValueTrace)x.Value!).Single(x => x.Choice == MeterChoice);

    /// <summary>What the song decided before it was put together, its sections' meters among them, as its overrides make it.</summary>
    private static SongDecisions DecisionsOf(CorpusSong song) => SongDecisions.Draw(song.SongSeed, song.Overrides, false, CancellationToken.None);

    /// <summary>The sections the song plays, by their ids, in the order they first play.</summary>
    private static IEnumerable<int> PlayedOf(CorpusSong song) => song.Map.Sections.Select(x => x.SectionId).Distinct();

    /// <summary>The section the song plays first, by its id, an edited order's, which may play its base's first later or not at all.</summary>
    private static int FirstOf(CorpusSong song) => song.Map.Sections[0].SectionId;

    /// <summary>The section the song plays last, by its id, an edited order's, whose home is the song's tonic.</summary>
    private static int LastOf(CorpusSong song) => song.Map.Sections[^1].SectionId;

    // whether a section loops the song's first's lines, as it is made
    private static bool Loops(CorpusSong song, int id) => song.Trace.Any(x => x.Point == TracePoints.LinesFrom && x.Section == id && x.Appearance is null);

    // whether a section is a breakdown, as it is made
    private static bool BreaksDown(CorpusSong song, int id) => song.Trace.Any(x => x.Point == TracePoints.Breakdown && x.Section == id && x.Appearance is null && (bool)x.Value!);

    /// <summary>A section of the song's that is not its first and does not loop, the middle one's where it is such, none where the song has none.</summary>
    private static int? FreeSection(CorpusSong song)
    {
        var form = FormOf(song);
        var free = PlayedOf(song).Where(id => id != FirstOf(song) && !Loops(song, id)).ToArray();
        return free.Length == 0 ? null : free.Contains(song.Map.Sections[song.Map.Sections.Length / 2].SectionId) ? song.Map.Sections[song.Map.Sections.Length / 2].SectionId : free[0];
    }

    private static double LeanOf(CorpusSong song) => (((double Lean, bool HasTarget))song.Trace.Single(x => x.Point == TracePoints.PlaysLean).Value!).Lean;

    /// <summary>The meters by their names, as the entry's options give them.</summary>
    private static readonly string[] Names = [..Meter.Options.Select(x => Meter.NameOf(x.Meter))];

    /// <summary>A meter's name other than those given, by a seed.</summary>
    private static string OtherThan(int seed, params string[] names)
    {
        var others = Names.Except(names).ToArray();
        return others[seed % others.Length];
    }

    // what the song reports played otherwise of its meter sets, and what it notes of one
    private static Overridden[] Told(CorpusSong song, string what, SectionKey key) =>
        [..song.Song.Edits!.Overridden.Where(x => x.What == what && x.Choice == MeterChoice && x.Section == key.Value)];

    /// <summary>A genre naming the options given played always, at every end, the songs' own everywhere else.</summary>
    private static Genre Always(params (GenreChoice Choice, string Option)[] options) =>
        GenrePresets.Checked(new(options.GroupBy(x => x.Choice.Name).ToImmutableDictionary(x => x.Key, x => x.ToImmutableDictionary(o => o.Option, _ => new ByConvention(1, 1, 1)))));

    // songs leaving their time, every section but the first in a meter of its own
    private static readonly (GenreChoice, string)[] OwnMeters = [(GenreChoices.TimeChanges, "songs"), (GenreChoices.SectionChanges, "meter")];

    private static IEnumerable<CorpusSong> SongsOf(Genre genre, int count, int from = 0) =>
        TestCorpus.Streamed(Enumerable.Range(from, count), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: genre))));

    /// <summary>
    ///     Every section set the meter it drew, what it plays with nothing set, the first's the song's, plays the song as it was,
    ///     note for note, and is never told played otherwise; in the corpus's songs and in songs whose sections draw meters of
    ///     their own.
    /// </summary>
    [Test]
    public async Task AMeterSetAtTheDrawn_PlaysTheSongAsItWas()
    {
        var own = 0;
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset).Concat(SongsOf(Always(OwnMeters), 16)))
        {
            var form = FormOf(song);
            var songName = Meter.NameOf(song.Map.Meter);
            own += PlayedOf(song).Count(id => ValueOf(song, id).Drawn.Option != songName);
            var set = With(song, [..PlayedOf(song).Select(id => new Set(form.KeyOf(id), MeterChoice, ValueOf(song, id).Drawn.Option, null))]);
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(set.Song.Edits!.Overridden.Where(x => x.Choice == MeterChoice)).IsEmpty().Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{own} sections set the meter of their own they drew");
        await Assert.That(own).IsGreaterThan(16);
    }

    /// <summary>
    ///     A section in a meter of its own set the song's meter plays the song's own, its groups in the song's order, not in an
    ///     order drawn afresh: in songs in 7/8, whose groups play in three orders, every section but the first in a meter of
    ///     its own.
    /// </summary>
    [Test]
    public async Task AMeterSetNamingTheSongs_PlaysTheSongsOwn()
    {
        var songs = 0;
        var genre = Always(OwnMeters);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: genre, Meter: new Meter([4, 4, 6]))))))
        {
            var form = FormOf(song);
            var songName = Meter.NameOf(song.Map.Meter);
            var own = PlayedOf(song).Where(id => id != FirstOf(song) && ValueOf(song, id).Drawn.Option != songName).ToArray();
            if (own.Length == 0)
                continue;
            songs++;
            var id = own[song.Seed % own.Length];
            var set = With(song, new Set(form.KeyOf(id), MeterChoice, songName, null));
            await Assert.That(MetersOf(set)[id].Groups).IsEquivalentTo(song.Map.Meter.Groups, CollectionOrdering.Matching).Because($"seed {song.Seed}, section {id}");
            await Assert.That(ValueOf(set, id).Used.Option).IsEqualTo(songName).Because($"seed {song.Seed}");
            await ScalesTest.InItsScale(set, $"seed {song.Seed}, section {id} set the song's meter");
        }
        Console.WriteLine($"{songs} songs set a section the song's meter");
        await Assert.That(songs).IsGreaterThan(24);
    }

    /// <summary>
    ///     A meter set a section neither first nor looping is the section's meter, its phrases and its bars as they were; the
    ///     first section's set is the song's, recorded and reported played otherwise where it names another; every other
    ///     section's meter as it was; recorded as played beside what it drew, and given to every appearance of the section by the
    ///     view, a variant's among them.
    /// </summary>
    [Test]
    public async Task AMeterSet_IsTheSectionsMeter_TheFirstsTheSongs()
    {
        var (songs, variants) = (0, 0);
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var form = FormOf(song);
            var first = FirstOf(song);
            var (drawn, songName) = (ValueOf(song, id).Drawn.Option!, Meter.NameOf(song.Map.Meter));
            var given = OtherThan(song.Seed, drawn);
            var firstGiven = OtherThan(song.Seed + 1, songName);
            var spans = song.Map.Sections;
            var last = Enumerable.Range(0, spans.Length).Last(i => spans[i].SectionId == id);
            var identities = (ImmutableArray<(int Ordinal, int Copy)>)song.Trace.Single(x => x.Point == TracePoints.AppearanceIdentities).Value!;
            var set = With(song, new Set(form.KeyOf(id), MeterChoice, given, null), new Set(form.KeyOf(first), MeterChoice, firstGiven, null),
                new Set(form.KeyOf(id), SongSets.Energy.Name, null, 1) { Appearance = new Appearance(identities[last].Ordinal, identities[last].Copy) });
            var because = $"seed {song.Seed}, section {id} set {given}";
            await ScalesTest.InItsScale(set, because);

            var (before, after) = (MetersOf(song), MetersOf(set));
            await Assert.That(Meter.NameOf(after[id])).IsEqualTo(given).Because(because);
            await Assert.That((after[id].Phrases, after[id].PhraseBars)).IsEqualTo((before[id].Phrases, before[id].PhraseBars)).Because(because);
            foreach (var other in before.Keys.Where(x => x != id))
                await Assert.That(after[other].Equals(before[other]) && after[other].Groups.SequenceEqual(before[other].Groups)).IsTrue().Because($"{because}, section {other}");
            for (var i = 0; i < spans.Length; i++)
                if (spans[i].SectionId == id)
                    await Assert.That(set.Map.Sections[i].BarCount).IsEqualTo(spans[i].BarCount).Because($"{because}, appearance {i}");

            // the records, the first's as the song's, its rule typed and reported
            await Assert.That(ValueOf(set, id)).IsEqualTo(new SectionValueTrace(MeterChoice, null, new SetValue(drawn, null), new SetValue(given, null), null)).Because(because);
            await Assert.That(ValueOf(set, first)).IsEqualTo(new SectionValueTrace(MeterChoice, null, new SetValue(songName, null), new SetValue(songName, null), null)).Because(because);
            var decisions = DecisionsOf(set);
            await Assert.That((decisions.MeterValues[first].Rule, decisions.MeterValues[id].Rule)).IsEqualTo((StageRule.First, (StageRule?)null)).Because(because);
            await Assert.That(Told(set, "set", form.KeyOf(first)).Length).IsEqualTo(1).Because(because);
            await Assert.That(Told(set, "set", form.KeyOf(id))).IsEmpty().Because(because);

            // every appearance of the section given it by the view, its last, a variant, among them
            variants += set.Variants.Contains(last) ? 1 : 0;
            var view = SongViews.Make(set.Song, set.Rendered, set.Trace, set.VariantTrace);
            foreach (var appearance in view.Appearances.Where(x => x.Id == id))
                await Assert.That(appearance.Values[MeterChoice]).IsEqualTo(new SectionValueView(new SetValue(drawn, null), new SetValue(given, null))).Because(because);
        }
        Console.WriteLine($"{songs} songs set a section's meter, {variants} with a variant of it");
        await Assert.That(songs).IsGreaterThan(32);
        await Assert.That(variants).IsEqualTo(songs);
    }

    /// <summary>
    ///     A song given a length and its lean, a meter set a section neither first nor looping leaves every other appearance's
    ///     passes as they were; without its lean given a meter set leans the song anew, a known gap the page never meets, as it
    ///     pins the lean, counted.
    /// </summary>
    [Test]
    public async Task AMeterSet_UnderALeanGiven_LeavesEveryOtherAppearancesPasses()
    {
        var (songs, releaned) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Length: 150)))))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var key = FormOf(song).KeyOf(id);
            var given = OtherThan(song.Seed, ValueOf(song, id).Drawn.Option!);
            var pinned = TestCorpus.Get(song.Seed, song.Overrides with { PlaysLean = LeanOf(song), Sets = [new Set(key, MeterChoice, given, null)] });
            await ScalesTest.InItsScale(pinned, $"seed {song.Seed}, section {id} set {given}");
            static double Passes(SectionSpan span) => Math.Round((span.Duration + span.Cut) / span.Meter.PatternDuration);
            var spans = song.Map.Sections;
            await Assert.That(pinned.Map.Sections.Length).IsEqualTo(spans.Length).Because($"seed {song.Seed}");
            for (var i = 0; i < spans.Length; i++)
                if (spans[i].SectionId != id)
                    await Assert.That(Passes(pinned.Map.Sections[i])).IsEqualTo(Passes(spans[i])).Because($"seed {song.Seed}, appearance {i}");
            releaned += LeanOf(With(song, new Set(key, MeterChoice, given, null))) == LeanOf(song) ? 0 : 1;
        }
        Console.WriteLine($"{songs} songs given a length set a section's meter, {releaned} leaned anew without the lean given");
        await Assert.That(songs).IsGreaterThan(32);
    }

    /// <summary>
    ///     Every meter set a section neither first nor looping, in the corpus's songs: the song made, the section in it, its
    ///     patterns whole and the file signing every change of bar, every drum the song has heard, and every pitched note in its
    ///     chord's scale.
    /// </summary>
    [Test]
    [MethodDataSource(nameof(Options))]
    public async Task EveryMeter_OnASection_KeepsTheDrumAndScaleRules(int option)
    {
        var name = Names[option];
        var songs = 0;
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var set = With(song, new Set(FormOf(song).KeyOf(id), MeterChoice, name, null));
            var because = $"seed {song.Seed}, section {id} in {name}";
            await Assert.That(Meter.NameOf(MetersOf(set)[id])).IsEqualTo(name).Because(because);
            foreach (var span in set.Map.Sections)
            {
                await Assert.That(span.Meter).IsEqualTo(MetersOf(set)[span.SectionId]).Because(because);
                var patterns = (span.Duration + span.Cut) / span.Meter.PatternDuration;
                await Assert.That(Math.Abs(patterns - Math.Round(patterns))).IsLessThan(1e-9).Because(because);
            }
            Meter BarBefore(int i) => set.Map.Sections[i - 1] is var before && before.Cut > 0 ? ShortBars.Of(before.Meter) : before.Meter;
            var changes = set.Map.Sections.SelectMany((x, i) => (i > 0 && !x.Meter.HasSameBar(BarBefore(i)) ? new[] { x.Start } : []).Concat(x.Cut > 0 ? [x.End - x.Meter.BarDuration + x.Cut] : []));
            await Assert.That(set.Rendered.Meters.Select(x => x.Position).ToArray()).IsEquivalentTo(new[] { 0.0 }.Concat(changes).ToArray(), CollectionOrdering.Matching).Because(because);
            if (set.Song.Draws!.Parts.Contains(TrackRole.Drum))
                await Assert.That(set.Song.TrackDefinitions.Keys.Where(set.Song.IsDrum).Where(x => !set.Song.Notes!.TryGetValue(x, out var notes) || notes.Count == 0)).IsEmpty().Because(because);
            await ScalesTest.InItsScale(set, because);
        }
        await Assert.That(songs).IsGreaterThan(32);
    }

    public static IEnumerable<int> Options() => Enumerable.Range(0, Meter.Options.Length);

    /// <summary>A meter set for one appearance alone is refused, as the meter is set for every appearance only; for every appearance it is taken.</summary>
    [Test]
    public async Task AMeterSetForOneAppearance_IsRefused()
    {
        var section = new SectionKey(3);
        SongSets.Check([new Set(section, MeterChoice, "3/4", null)]);
        await Assert.That(() => SongSets.Check([new Set(section, MeterChoice, "3/4", null) { Appearance = new Appearance(0, 0) }])).Throws<ArgumentException>();
        await Assert.That(() => SongSets.Check([new Set(section, MeterChoice, "3/4", 1)])).Throws<ArgumentException>();
        await Assert.That(() => SongSets.Check([new Set(section, MeterChoice, "4/3", null)])).Throws<ArgumentException>();
        await Assert.That(SongSets.Meter.EveryAppearanceOnly).IsTrue();
        await Assert.That(SongSets.Settable.Values.Where(x => x.EveryAppearanceOnly).Select(x => x.Name)).IsEquivalentTo([MeterChoice, ..SongSets.DrumRoleDevices.Select(x => x.Name)]);
    }

    /// <summary>
    ///     What a meter set reaches beyond its bars, as the song decided it (<see cref="MeterReach" />), is what the song plays
    ///     with it and without it, read from the songs made, and every note told of it is one of what moved, each of which is
    ///     told (<see cref="Reaches" />). In songs that force each by construction: loops stopped, a breakdown with them, and
    ///     started; a waltz and a lilt begun; a hook intro gone and come.
    /// </summary>
    [Test]
    public async Task AMeterSet_ReachesWhatItIsTold()
    {
        var counts = new Dictionary<string, int>();
        var loops = Always((GenreChoices.Loop, "sections"), (GenreChoices.Breakdown, "sections"), (GenreChoices.TimeChanges, "songs"));
        var ownMeters = Always([..OwnMeters, (GenreChoices.Loop, "sections"), (GenreChoices.Breakdown, "sections")]);
        var feels = Always((GenreChoices.FeelChances, "swing"), (GenreChoices.FeelChances, "lilt"), (GenreChoices.FeelChances, "waltz"));
        var hooks = Always((GenreChoices.Intro, "hook"));
        var ownHooks = Always([..OwnMeters, (GenreChoices.Intro, "hook")]);
        // each song's section and the meter it is set, none where the song has no such section
        IEnumerable<(CorpusSong Song, Func<CorpusSong, (int Id, string Meter)?> Pick)> cases =
        [
            ..TestCorpus.Stream(32).Select(TestCorpus.Unset).Select(x => (x, (Func<CorpusSong, (int, string)?>)Free)),
            // a looping section set another bar than the first's, which stops its loop, over 64 songs, as its own kit drawn
            // otherwise with a breakdown is rare (seen 4 at offset 0, 2 edited, none of 32 edited songs)
            ..SongsOf(loops, 64).Select(x => (x, (Func<CorpusSong, (int, string)?>)(song => PlayedOf(song).Where(id => Loops(song, id)).OrderByDescending(id => FormOf(song).Roles[id] is SectionRole.Bridge or SectionRole.Free)
                .Select(id => ((int, string)?)(id, OtherThan(song.Seed, Meter.NameOf(song.Map.Meter)))).FirstOrDefault()))),
            // a section in a meter of its own set the song's, which may start its loop
            ..SongsOf(ownMeters, 32).Select(x => (x, (Func<CorpusSong, (int, string)?>)(song => PlayedOf(song).Where(id => id != FirstOf(song) && !MetersOf(song)[id].HasSameBar(song.Map.Meter))
                .Select(id => ((int, string)?)(id, Meter.NameOf(song.Map.Meter))).FirstOrDefault()))),
            // a section set 3/4 or 6/8, which may begin a waltz or a lilt
            ..SongsOf(feels, 32).Select(x => (x, (Func<CorpusSong, (int, string)?>)(song => FreeSection(song) is { } id ? (id, song.Seed % 2 == 0 ? "3/4" : "6/8") : null))),
            // the chorus set another bar, which takes the hook intro away, or the song's, which brings it
            ..SongsOf(hooks, 32).Select(x => (x, (Func<CorpusSong, (int, string)?>)(song => ChorusOf(song) is { } id ? (id, OtherThan(song.Seed, Meter.NameOf(song.Map.Meter))) : null))),
            ..SongsOf(ownHooks, 32).Select(x => (x, (Func<CorpusSong, (int, string)?>)(song => ChorusOf(song) is { } id ? (id, Meter.NameOf(song.Map.Meter)) : null)))
        ];
        foreach (var (song, pick) in cases)
            if (pick(song) is var (id, given) && ValueOf(song, id).Drawn.Option != given)
                await Reaches(song, [(id, given)], counts);
        Console.WriteLine(string.Join(", ", counts.Select(x => $"{x.Key} {x.Value}")));
        foreach (var what in new[] { "loop", "breakdown", "own kit", "waltz", "swing", "hook intro", "fill" })
            await Assert.That(counts.GetValueOrDefault(what)).IsGreaterThan(0).Because(what);

        (int, string)? Free(CorpusSong song) => FreeSection(song) is { } id ? (id, OtherThan(song.Seed, ValueOf(song, id).Drawn.Option!)) : null;
    }

    /// <summary>
    ///     Two sections of a swung song in 4/4 both set 7/8 move its swing together: each set is told it moves with the other,
    ///     the song's swing drawn as it was with both put back (<see cref="MetersReach.DrawnSwing" />), and the song with one
    ///     put back swings as with both set.
    /// </summary>
    [Test]
    public async Task TwoMeterSets_MovingTheSwingTogether_AreEachToldSo()
    {
        var counts = new Dictionary<string, int>();
        var swung = Always((GenreChoices.FeelChances, "swing"), (GenreChoices.Meter, "4/4"));
        foreach (var song in SongsOf(swung, 32).Where(x => SwingOf(x).Delay > 0 && Meter.NameOf(x.Map.Meter) == "4/4"))
        {
            var form = FormOf(song);
            int[] free = [..PlayedOf(song).Where(id => id != FirstOf(song) && !Loops(song, id)).Take(2)];
            if (free.Length == 2)
                await Reaches(song, [..free.Select(id => (id, "7/8"))], counts);
        }
        Console.WriteLine(string.Join(", ", counts.Select(x => $"{x.Key} {x.Value}")));
        // seen of 32 songs: 60 sets at offset 0, 62 at 20805000000
        await Assert.That(counts.GetValueOrDefault("swing with others")).IsGreaterThan(0);
    }

    /// <summary>
    ///     An intro whose riff a verse loops opens on it alone; every section looping it set another bar ends its loop, and the
    ///     intro then opens with the band, or its riff comes in late where the song drew it to, which each set is told.
    /// </summary>
    [Test]
    public async Task MeterSets_EndingTheIntrosLoop_AreToldTheRiffIntroGoes()
    {
        var counts = new Dictionary<string, int>();
        var riffs = Always((GenreChoices.RiffSection, "verses"), (GenreChoices.Loop, "sections"), (GenreChoices.TimeChanges, "songs"));
        foreach (var song in SongsOf(riffs, 48).Where(RiffIntro))
            await Reaches(song, [..PlayedOf(song).Where(id => Loops(song, id)).Select(id => (id, OtherThan(song.Seed, Meter.NameOf(song.Map.Meter))))], counts);
        Console.WriteLine(string.Join(", ", counts.Select(x => $"{x.Key} {x.Value}")));
        // seen of 48 songs: 26 sets at offset 0, 68 at 20805000000, each song looping its intro in several sections, so told with them
        await Assert.That(counts.GetValueOrDefault("riff intro") + counts.GetValueOrDefault("riff intro with others")).IsGreaterThan(0);
    }

    /// <summary>
    ///     A looping section, which plays the first's chords, set another bar plays its own, whose cadence may deceive where the
    ///     first's does not, or the other way round, its pass played again or no longer; told as it moves.
    /// </summary>
    [Test]
    public async Task AMeterSet_EndingALoop_TellsTheDeceptiveCadenceMoving()
    {
        var counts = new Dictionary<string, int>();
        var deceiving = Always((GenreChoices.DeceptiveCadence, "sections"), (GenreChoices.Loop, "sections"), (GenreChoices.TimeChanges, "songs"));
        foreach (var song in SongsOf(deceiving, 48))
            if (PlayedOf(song).FirstOrDefault(id => Loops(song, id), -1) is var id and >= 0)
                await Reaches(song, [(id, OtherThan(song.Seed, Meter.NameOf(song.Map.Meter)))], counts);
        Console.WriteLine(string.Join(", ", counts.Select(x => $"{x.Key} {x.Value}")));
        // seen of 48 songs: 11 of 41 sets at offset 0, 12 of 41 at 20805000000
        await Assert.That(counts.GetValueOrDefault("deceptive cadence")).IsGreaterThan(0);
    }

    // whether the song's intro opens on its riff alone, as a section looping it makes it
    private static bool RiffIntro(CorpusSong song) => FormOf(song).Roles[FirstOf(song)] == SectionRole.Intro && PlayedOf(song).Any(id => Loops(song, id));

    // a section's value made, as its record has it
    private static T? AtSection<T>(CorpusSong song, string point, int id) => song.Trace.Where(x => x.Point == point && x.Section == id && x.Appearance is null).Select(x => (T?)x.Value).FirstOrDefault();

    // what the drums hold in the song after its every stage: its fills and kick-outs among them
    private static ImmutableArray<HeldSpan> HeldOf(CorpusSong song)
    {
        SongDraft? last = null;
        SongGenerator.GenerateSong(song.SongSeed, song.Overrides, ImmutableHashSet<string>.Empty, (_, draft) => last = draft, CancellationToken.None);
        return [..last!.Held];
    }

    /// <summary>
    ///     Sets sections of a song meters and checks what each is told against the songs made: the song with every set, with
    ///     each put back alone and with each alone, and with none. A set is told, each once, and only: its section looping now
    ///     or no longer, as it would with the set put back; breaking down now or no longer; its cadence deceiving now or no longer,
    ///     where it plays its pattern twice or more both ways; every section whose kit moves; the song's swing, its waltz and its
    ///     hook intro, as they move from the song with none set, where the set moves them alone or the others do not without
    ///     it, with the others where several do; the intro opening on its riff alone now or no longer, its riff then late as the
    ///     song drew it, where the set's loop moves; and the fill or kick-out the drums hold into each appearance of another
    ///     section after one of its. The scale rule holds of the song with every set, but for a breakdown's riff, which leaves
    ///     the scale with nothing set too, older than the meter.
    /// </summary>
    private static async Task Reaches(CorpusSong song, (int Id, string Meter)[] given, Dictionary<string, int> counts)
    {
        var form = FormOf(song);
        Set SetOf((int Id, string Meter) x) => new(form.KeyOf(x.Id), MeterChoice, x.Meter, null);
        var set = With(song, [..given.Select(SetOf)]);
        var because = $"seed {song.Seed}, {song.Overrides.Genre?.ToString() ?? "plain"}, {string.Join(", ", given.Select(x => $"section {x.Id} set {x.Meter}"))}";
        // a breakdown's riff, in power chords on a chord's other notes, leaves the scale in 4/4 too and with nothing set, older
        // than the meter (seen at the committed code, 18 December 2026)
        var breakdowns = set.Map.Plays.Where(x => BreaksDown(set, x.Span.SectionId)).Select(x => x.Span).ToArray();
        await ScalesTest.InItsScale(set, because, (role, position) => role == TrackRole.Riff && breakdowns.Any(x => position >= x.Start - 1e-3 && position < x.End + 1e-3));
        var decisions = DecisionsOf(set);
        await Assert.That(decisions.MetersReach).IsNotNull().Because(because);
        await Assert.That(decisions.MetersReach!.DrawnSwing.PairsAs(SwingOf(song)) && decisions.MetersReach.DrawnSwing.Waltz == SwingOf(song).Waltz).IsTrue().Because(because);
        await Assert.That(decisions.MetersReach.DrawnHookIntro).IsEqualTo(song.Map.Intro.Kind == IntroKind.Hook).Because(because);
        var held = HeldOf(set);
        string Name(int id) => SongDescriptions.RoleName(form.Roles[id]).ToLowerInvariant();
        var first = Name(FirstOf(song));
        // each set with the others' alone, and alone
        var without = given.ToDictionary(x => x.Id, x => given.Length == 1 ? song : With(song, [..given.Where(o => o.Id != x.Id).Select(SetOf)]));
        var alone = given.ToDictionary(x => x.Id, x => given.Length == 1 ? set : With(song, SetOf(x)));
        bool Moves(int id, Func<CorpusSong, CorpusSong, bool> differ) => differ(alone[id], song) || differ(without[id], set);
        bool Hook(CorpusSong of) => of.Map.Intro.Kind == IntroKind.Hook;
        bool LoopFlips(int id) => Loops(set, id) != Loops(without[id], id);
        string Shared(Func<int, bool> part, string note) => given.Count(x => part(x.Id)) > 1 ? $"with your other meter sets, {note}" : note;
        var (swing, unset) = (SwingOf(set), SwingOf(song));
        foreach (var (id, _) in given)
        {
            var reference = without[id];
            await Assert.That(decisions.MeterValues[id].Reach).IsNotNull().Because(because);
            // each note expected, and whether it is told where its cause cannot be read from the songs
            var expected = new Dictionary<string, string>();
            HashSet<string> either = [];
            if (LoopFlips(id))
                expected[Loops(set, id) ? $"it loops the {first} now, in the {first}'s meter: its chords, bass and riff the {first}'s" : "it no longer loops the " + first + ", in a different meter: its chords, bass and riff are written separately"] = "loop";
            if (BreaksDown(set, id) != BreaksDown(reference, id))
                expected[BreaksDown(set, id) ? "it breaks down now, as it no longer loops" : "it no longer breaks down, as a loop never does"] = "breakdown";
            var (deceives, drawnDeceives) = (AtSection<DeceptiveCadence>(set, TracePoints.DeceptiveCadence, id) is not null, AtSection<DeceptiveCadence>(reference, TracePoints.DeceptiveCadence, id) is not null);
            var (plays, drawnPlays) = (AtSection<int>(set, TracePoints.SectionLength, id), AtSection<int>(reference, TracePoints.SectionLength, id));
            var deceptiveNote = deceives ? "a deceptive cadence plays it once more, as its chords cadence home" : "the deceptive cadence no longer plays it once more";
            if (plays >= 2 && drawnPlays >= 2 && deceives != drawnDeceives)
                expected[deceptiveNote] = "deceptive cadence";
            else if (plays >= 2 && drawnPlays < 2)
                either.Add(deceptiveNote);
            foreach (var kit in PlayedOf(song).Order().Where(x => !SameKit(reference, set, x)))
                expected[kit == id ? "its kit is drawn otherwise with it" : $"the {Name(kit)}'s kit takes other drums, as the song's drums are spread over its sections"] = kit == id ? "own kit" : "other kit";
            if (!swing.PairsAs(unset) && Moves(id, (x, y) => !SwingOf(x).PairsAs(SwingOf(y))))
                expected[Shared(x => Moves(x, (a, b) => !SwingOf(a).PairsAs(SwingOf(b))), "the song's swing moves with it, song-wide, as every meter it plays shapes it")] = "swing";
            // a waltz moved by more than a rounding's residue, as the song reckons it (seed 10 at offset 20806000000 waltzed by
            // 1e-16 in a 12/16 chorus, as none)
            static bool WaltzMoves(Swing one, Swing other) => Math.Abs(one.Waltz - other.Waltz) > 1e-9;
            if (WaltzMoves(swing, unset) && Moves(id, (x, y) => WaltzMoves(SwingOf(x), SwingOf(y))))
                expected[Shared(x => Moves(x, (a, b) => WaltzMoves(SwingOf(a), SwingOf(b))), swing.Waltz > 0 == unset.Waltz > 0 ? "the song's waltz moves with it, song-wide"
                    : swing.Waltz > 0 ? "the song waltzes now where its bars are in three" : "the song no longer waltzes, as none of its bars is in three")] = "waltz";
            if (Hook(set) != Hook(song) && Moves(id, (x, y) => Hook(x) != Hook(y)))
                expected[Shared(x => Moves(x, (a, b) => Hook(a) != Hook(b)), Hook(set)
                    ? "the song opens on its hook intro now, as the chorus plays in the first section's bar"
                    : $"the song opens {set.Map.Intro.Kind switch { IntroKind.CountIn => "on a count-in", IntroKind.Entries => "on its parts coming in one by one", _ => "on its first section" }} "
                      + "in place of its hook intro, as the chorus plays in another bar than the first section's")] = "hook intro";
            var late = ((ImmutableDictionary<TrackRole, int>)set.Trace.Single(x => x.Point == TracePoints.LateEntries).Value!).ContainsKey(TrackRole.Riff);
            if (LoopFlips(id) && RiffIntro(set) != RiffIntro(song))
                expected[Shared(LoopFlips, RiffIntro(set) ? "the intro opens on its riff alone now, as a section loops it"
                    : late ? "the intro no longer opens on its riff alone, its riff coming in late, as drawn"
                    : "the intro no longer opens on its riff alone, its riff playing from the start with the band")] = "riff intro";
            var spans = set.Map.Sections;
            foreach (var index in Enumerable.Range(0, spans.Length - 1).Where(i => spans[i].SectionId == id && spans[i + 1].SectionId != id))
            {
                Hold[] kinds = [..held.Where(x => x.Kind is Hold.Fill or Hold.KickOut && Math.Abs(x.End - spans[index + 1].Start) < 1e-6).Select(x => x.Kind)];
                if (kinds.Length > 0)
                    expected[$"the {(kinds.Contains(Hold.Fill) ? "fill" : "kick dropping out")} into the {Name(spans[index + 1].SectionId)} after it plays in its meter"] = kinds.Contains(Hold.Fill) ? "fill" : "kick-out";
            }
            string[] told = [..Told(set, "note", form.KeyOf(id)).Select(x => x.Rule)];
            await Assert.That(told.Distinct().Count()).IsEqualTo(told.Length).Because(because);
            await Assert.That(told.Except(either)).IsEquivalentTo(expected.Keys.Except(either)).Because(because);
            await Assert.That(Told(set, "set", form.KeyOf(id))).IsEmpty().Because(because);
            counts["sets"] = counts.GetValueOrDefault("sets") + 1;
            foreach (var (note, cause) in expected)
                counts[note.StartsWith("with your other") ? $"{cause} with others" : cause] = counts.GetValueOrDefault(note.StartsWith("with your other") ? $"{cause} with others" : cause) + 1;
            counts["deceptive cadence unread"] = counts.GetValueOrDefault("deceptive cadence unread") + either.Count;
        }
    }

    // the song's first chorus, where the song opens on another section, as a hook intro quotes it
    private static int? ChorusOf(CorpusSong song)
    {
        var form = FormOf(song);
        return form.Roles[FirstOf(song)] is SectionRole.Chorus or SectionRole.Intro ? null : PlayedOf(song).Cast<int?>().FirstOrDefault(x => form.Roles[x!.Value] == SectionRole.Chorus);
    }

    private static Swing SwingOf(CorpusSong song) => (Swing)song.Trace.Single(x => x.Point == TracePoints.Swing).Value!;

    // whether a section's drums are alike in two songs: percussion alone or not, and its kit, its leads, its drums' roles and doubles
    private static bool SameKit(CorpusSong one, CorpusSong another, int id)
    {
        T? At<T>(CorpusSong song, string point) => song.Trace.Where(x => x.Point == point && x.Section == id && x.Appearance is null).Select(x => (T?)x.Value).FirstOrDefault();
        static bool Alike<TKey, TValue>(ImmutableDictionary<TKey, TValue> x, ImmutableDictionary<TKey, TValue> y) where TKey : notnull =>
            x.Count == y.Count && x.All(e => y.TryGetValue(e.Key, out var value) && Equals(value, e.Value));
        var (kit, other) = (At<SectionKit>(one, TracePoints.Kit), At<SectionKit>(another, TracePoints.Kit));
        if (kit is null || other is null)
            return kit is null && other is null;
        return At<bool>(one, TracePoints.PercussionOnly) == At<bool>(another, TracePoints.PercussionOnly) && kit.Drums.SequenceEqual(other.Drums)
               && Alike(kit.Leads, other.Leads) && Alike(kit.Roles, other.Roles) && Alike(kit.Doubles, other.Doubles);
    }

    /// <summary>
    ///     What a meter set a section neither first nor looping changes, set and unset in the same songs: the songs whose swing
    ///     or waltz moves, whose drums strike otherwise in the section, whose section starts to loop, whose hook intro comes or
    ///     goes, and whose other sections' kits move; its target in <see cref="MeterValueReportTest" />.
    /// </summary>
    [Test]
    public async Task AMeterSet_HowFarItReaches()
    {
        var (songs, swings, onsets, loops, hooks, kits) = Measure(TestCorpus.Stream(64).Select(TestCorpus.Unset));
        Console.WriteLine($"of {songs} songs a meter set moved the swing or the waltz in {swings}, the section's drums in {onsets}, started its loop in {loops}, "
                          + $"brought or took the hook intro in {hooks} and moved other sections' kits in {kits}");
        // seen of 64 at offset 0: the swing or the waltz 5, the drums 59, a loop 0, the hook intro 3, other kits 0; at offset
        // 20805000000: 8, 57, 0, 4, 0
        await Assert.That(songs).IsGreaterThan(32);
        await Assert.That(onsets).IsGreaterThan(songs / 2);
    }

    /// <summary>What a meter set changes over songs (<see cref="AMeterSet_HowFarItReaches" />), each set a section neither first nor looping a meter of another bar, by its seed.</summary>
    internal static (int Songs, int Swings, int Onsets, int Loops, int Hooks, int Kits) Measure(IEnumerable<CorpusSong> songs)
    {
        var (count, swings, onsets, loops, hooks, kits) = (0, 0, 0, 0, 0, 0);
        foreach (var song in songs)
        {
            if (FreeSection(song) is not { } id)
                continue;
            count++;
            var set = With(song, new Set(FormOf(song).KeyOf(id), MeterChoice, OtherThan(song.Seed, ValueOf(song, id).Drawn.Option!), null));
            var (swing, unset) = (SwingOf(set), SwingOf(song));
            swings += swing.Delay != unset.Delay || swing.Lilt != unset.Lilt || swing.Waltz != unset.Waltz ? 1 : 0;
            // the drums' onsets in the section's first appearance, from its start
            string Onsets(CorpusSong of)
            {
                var span = of.Map.Sections.First(x => x.SectionId == id);
                return string.Join(" ", of.Song.Notes!.Where(x => of.Song.IsDrum(x.Key)).SelectMany(x => x.Value).Where(x => span.IsWithin(x.Position))
                    .Select(x => Math.Round(x.Position - span.Start, 4)).Distinct().Order());
            }
            onsets += Onsets(set) != Onsets(song) ? 1 : 0;
            loops += Loops(set, id) != Loops(song, id) ? 1 : 0;
            hooks += (set.Map.Intro.Kind == IntroKind.Hook) != (song.Map.Intro.Kind == IntroKind.Hook) ? 1 : 0;
            kits += PlayedOf(song).Any(x => x != id && !SameKit(song, set, x)) ? 1 : 0;
        }
        return (count, swings, onsets, loops, hooks, kits);
    }
}
