using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;
using Rmg.Tests.Scales;

namespace Rmg.Tests.Sets;

/// <summary>
///     A value of a section's harmony set (<see cref="HarmonySets" />), its mode (<see cref="SongSets.Mode" />), as the editor
///     sets it, and the record of what it drew and played (<see cref="SectionValueTrace" />). Each song starts as no set has it
///     (<see cref="TestCorpus.Unset" />), an edited corpus's own left out.
/// </summary>
public sealed class HarmonyValueTest
{
    private static readonly string Mode = SongSets.Mode.Name;

    private const string FirstRule = "plays first: its mode is the song's: set the song's scale";
    private const string LoopRule = "follows the section it loops: set the first section's";

    private static SongStructure FormOf(CorpusSong song) => (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;

    private static ImmutableArray<(int Ordinal, int Copy)> IdentitiesOf(CorpusSong song) =>
        (ImmutableArray<(int Ordinal, int Copy)>)song.Trace.Single(x => x.Point == TracePoints.AppearanceIdentities).Value!;

    /// <summary>An appearance by its place among the song's sections, as a set for it alone names it.</summary>
    private static Appearance AppearanceOf(CorpusSong song, int index) => new(IdentitiesOf(song)[index].Ordinal, IdentitiesOf(song)[index].Copy);

    /// <summary>What an appearance drew and played of the mode, by its place among the song's sections, its own variant's or its section's.</summary>
    private static SectionValueTrace ValueAt(CorpusSong song, int index) => ValueAt(song, index, Mode);

    /// <summary>What an appearance drew and played of a value of its harmony, by its place among the song's sections, its own variant's or its section's.</summary>
    private static SectionValueTrace ValueAt(CorpusSong song, int index, string choice) =>
        song.EntriesAt(TracePoints.SectionValue, index).Select(x => (SectionValueTrace)x.Value!).Single(x => x.Choice == choice);

    /// <summary>The mode a section drew, as the section itself records it.</summary>
    private static string DrawnOf(CorpusSong song, int id) => DrawnOf(song, id, Mode);

    /// <summary>A value of its harmony a section drew, as the section itself records it.</summary>
    private static string DrawnOf(CorpusSong song, int id, string choice) =>
        song.Trace.Where(x => x.Point == TracePoints.SectionValue && x.Section == id).Select(x => (SectionValueTrace)x.Value!).Single(x => x.Choice == choice).Drawn.Option!;

    /// <summary>
    ///     A value of its harmony set at what the song drew, made of it: every section played at what it drew for every
    ///     appearance, and an appearance made as a variant of its own, an edited song's take's, at what it drew itself where that
    ///     is otherwise, as its harmony is drawn afresh.
    /// </summary>
    private static Set[] AtDrawn(CorpusSong song, string choice, Func<string, string> made) =>
    [
        ..PlayedOf(song).Select(id => new Set(FormOf(song).KeyOf(id), choice, made(DrawnOf(song, id, choice)), null)),
        ..song.Variants.Order().Where(i => ValueAt(song, i, choice).Drawn.Option != DrawnOf(song, song.Map.Sections[i].SectionId, choice))
            .Select(i => new Set(FormOf(song).KeyOf(song.Map.Sections[i].SectionId), choice, made(ValueAt(song, i, choice).Drawn.Option!), null) { Appearance = AppearanceOf(song, i) })
    ];

    /// <summary>The scale an appearance plays, by its place among the song's sections.</summary>
    private static Scale ScaleAt(CorpusSong song, int index) => (Scale)song.EntryAt(TracePoints.SectionScale, index)!.Value!;

    /// <summary>A mode other than one, which the tests set.</summary>
    private static string OtherThan(string mode) => mode == SongSets.NameOfScale(Rmg.Core.Composition.Scales.Phrygian)
        ? SongSets.NameOfScale(Rmg.Core.Composition.Scales.Lydian)
        : SongSets.NameOfScale(Rmg.Core.Composition.Scales.Phrygian);

    /// <summary>The sections the song plays, by their ids, in the order they first play.</summary>
    private static IEnumerable<int> PlayedOf(CorpusSong song) => song.Map.Sections.Select(x => x.SectionId).Distinct();

    /// <summary>The section the song plays first, by its id, an edited order's, which may play its base's first later or not at all.</summary>
    private static int FirstOf(CorpusSong song) => song.Map.Sections[0].SectionId;

    /// <summary>The section the song plays last, by its id, an edited order's, whose home is the song's tonic.</summary>
    private static int LastOf(CorpusSong song) => song.Map.Sections[^1].SectionId;

    // whether a section loops the song's first's lines, as it is made, its first appearance's
    private static bool Loops(CorpusSong song, int id) => song.Trace.Any(x => x.Point == TracePoints.LinesFrom && x.Section == id);

    // whether an appearance loops the song's first's lines, as it plays
    private static bool LoopsAt(CorpusSong song, int index) => song.EntryAt(TracePoints.LinesFrom, index) is not null;

    /// <summary>A section of the song's that is not its first and does not loop, the middle one's where it is such, none where the song has none.</summary>
    private static int? FreeSection(CorpusSong song)
    {
        var form = FormOf(song);
        var free = PlayedOf(song).Where(id => id != FirstOf(song) && !Loops(song, id)).ToArray();
        return free.Length == 0 ? null : free.Contains(song.Map.Sections[song.Map.Sections.Length / 2].SectionId) ? song.Map.Sections[song.Map.Sections.Length / 2].SectionId : free[0];
    }

    private static double LeanOf(CorpusSong song) => (((double Lean, bool HasTarget))song.Trace.Single(x => x.Point == TracePoints.PlaysLean).Value!).Lean;

    /// <summary>The song with sets added to those it was made with.</summary>
    private static CorpusSong With(CorpusSong song, params Set[] sets) => TestCorpus.Get(song.Seed, song.Overrides with { Sets = [..song.Overrides.Sets ?? [], ..sets] });

    private static Overridden[] ReportedOf(CorpusSong song, SectionKey key) => ReportedOf(song, key, Mode);

    private static Overridden[] ReportedOf(CorpusSong song, SectionKey key, string choice) =>
        [..song.Song.Edits!.Overridden.Where(x => x.What == "set" && x.Choice == choice && x.Section == key.Value && x.Appearance is null)];

    private static byte[] Midi(CorpusSong song)
    {
        using var stream = new MemoryStream();
        song.Rendered.Write(stream, null);
        return stream.ToArray();
    }

    // sections looping half the time, so that a song has loops and sections that do not
    private static readonly Genre HalfLoops = GenrePresets.Checked(new(ImmutableDictionary<string, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>>.Empty.Add(GenreChoices.Loop.Name,
        ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>.Empty.Add("sections", new(0.5, 0.5, 0.5)))));

    /// <summary>
    ///     Every section set the value of its harmony it drew, its mode, its progression, its chords' pace or its own chords, what it plays with
    ///     nothing set, for every appearance, plays the song as it was, note for note, and is never told played otherwise, a
    ///     loop's, drawn its first's, and the first's among them, and in songs whose sections draw templates; and the last
    ///     appearance set it alone, made as a variant of its section, plays as the same variant made by a set that changes
    ///     nothing, its bass's speed at what it inherits.
    /// </summary>
    [Test]
    [Arguments("section.mode")]
    [Arguments("progression")]
    [Arguments("harmonicRhythm")]
    [Arguments("section.chords")]
    public async Task AHarmonySetAtTheDrawn_PlaysTheSongAsItWas(string choice)
    {
        var loops = 0;
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset).Concat(LoopingSongs(16)).Concat(TemplatedSongs(16)))
        {
            var form = FormOf(song);
            loops += PlayedOf(song).Count(id => Loops(song, id));
            var set = With(song, AtDrawn(song, choice, x => x));
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(set.Song.Edits!.Overridden.Where(x => x.Choice == choice)).IsEmpty().Because($"seed {song.Seed}");
            var at = song.Map.Sections.Length - 1;
            var (id, appearance) = (song.Map.Sections[at].SectionId, AppearanceOf(song, at));
            var own = With(song, new Set(form.KeyOf(id), choice, ValueAt(song, at, choice).Drawn.Option, null) { Appearance = appearance });
            var inherited = (ImmutableDictionary<string, ImmutableDictionary<string, double>>)song.Trace.Single(x => x.Point == TracePoints.PartRhythms).Value!;
            var bass = GenreChoices.Rhythms[RhythmPart.Bass].Name;
            var nothing = With(song, new Set(form.KeyOf(id), bass, "speed", inherited[bass]["speed"]) { Appearance = appearance });
            await Assert.That(own.Variants.Contains(at) && nothing.Variants.Contains(at)).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(Midi(own).SequenceEqual(Midi(nothing))).IsTrue().Because($"seed {song.Seed}, its last appearance alone");
        }
        Console.WriteLine($"{loops} loops set the {choice} they drew");
        await Assert.That(loops).IsGreaterThan(0);
    }

    // songs whose sections draw the templates as often as their own progressions, made as no set has them
    private static IEnumerable<CorpusSong> TemplatedSongs(int count) =>
        TestCorpus.Streamed(Enumerable.Range(0, count), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: Templated))));

    // songs whose sections loop half the time, made as no set has them
    private static IEnumerable<CorpusSong> LoopingSongs(int count) =>
        TestCorpus.Streamed(Enumerable.Range(0, count), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: HalfLoops))));

    /// <summary>The rule an appearance plays its mode set otherwise by, as its harmony records it (<see cref="HarmonySets" />).</summary>
    private static StageRule? RuleAt(CorpusSong song, int index) =>
        SongDecisions.Draw(song.SongSeed, song.Overrides, false, CancellationToken.None).SectionAt(index).HarmonySets.Of(SongSets.Mode).Rule;

    /// <summary>
    ///     Every section set a mode other than it drew plays it where no rule plays it otherwise: the song's first section the
    ///     song's scale, its rule recorded and told, and a loop the first's, its rule recorded and told, wherever they differ
    ///     from the set, a section that is neither recording none; the record says what each appearance drew, what it plays
    ///     with nothing set, and what it played.
    /// </summary>
    [Test]
    public async Task AModeSet_IsTheSectionsScale_ButTheFirstsAndALoops()
    {
        var (firsts, loops, free) = (0, 0, 0);
        var songs = TestCorpus.Stream(64).Select(TestCorpus.Unset).Concat(LoopingSongs(16));
        foreach (var song in songs)
        {
            var form = FormOf(song);
            var first = FirstOf(song);
            var given = PlayedOf(song).ToDictionary(id => id, id => OtherThan(DrawnOf(song, id)));
            var set = With(song, [..given.Select(x => new Set(form.KeyOf(x.Key), Mode, x.Value, null))]);
            var spans = set.Map.Sections;
            await Assert.That(spans.Length).IsEqualTo(song.Map.Sections.Length).Because($"seed {song.Seed}");
            var rules = new Dictionary<int, HashSet<string>>();
            for (var i = 0; i < spans.Length; i++)
            {
                var id = spans[i].SectionId;
                var because = $"seed {song.Seed}, appearance {i}";
                var record = ValueAt(set, i);
                var played = SongSets.NameOfScale(ScaleAt(set, i));
                await Assert.That(record.Drawn.Option).IsEqualTo(DrawnOf(song, id)).Because(because);
                await Assert.That(record.Used.Option).IsEqualTo(played).Because(because);
                var recorded = RuleAt(set, i);
                string? rule = null;
                if (id == first)
                {
                    firsts++;
                    await Assert.That(played).IsEqualTo(record.Drawn.Option).Because(because);
                    await Assert.That(recorded).IsEqualTo(StageRule.First).Because(because);
                    rule = FirstRule;
                }
                else if (LoopsAt(set, i))
                {
                    loops++;
                    await Assert.That(played).IsEqualTo(SongSets.NameOfScale(ScaleAt(set, 0))).Because(because);
                    await Assert.That(recorded).IsEqualTo(StageRule.Loop).Because(because);
                    rule = LoopRule;
                }
                else
                {
                    free++;
                    await Assert.That(played).IsEqualTo(given[id]).Because(because);
                    await Assert.That(recorded).IsNull().Because(because);
                }
                if (played != given[id])
                    (rules.TryGetValue(id, out var told) ? told : rules[id] = []).Add(rule!);
            }
            foreach (var id in given.Keys)
                await Assert.That(ReportedOf(set, form.KeyOf(id)).Select(x => x.Rule).SingleOrDefault()?.Split("; ") ?? [])
                    .IsEquivalentTo(rules.GetValueOrDefault(id) ?? []).Because($"seed {song.Seed}, section {id}");
        }
        Console.WriteLine($"{firsts} appearances of first sections, {loops} of loops and {free} of others set a mode");
        await Assert.That(loops).IsGreaterThan(0);
        await Assert.That(free).IsGreaterThan(0);
    }

    /// <summary>
    ///     A song given a length and no lean leans its sections' plays as it would with no mode set, as the song's length is
    ///     reckoned by each section's cadence as drawn with none set; in songs whose cadences deceive, which a mode set moves.
    /// </summary>
    [Test]
    public async Task AModeSet_LeavesTheLeanOfASongGivenALength()
    {
        var moved = 0;
        var deceiving = TestCorpus.Always(GenreChoices.DeceptiveCadence, "sections");
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: deceiving, Length: 150)))))
        {
            var form = FormOf(song);
            var others = PlayedOf(song).Where(id => id != FirstOf(song)).ToArray();
            var set = With(song, [..others.Select(id => new Set(form.KeyOf(id), Mode, SongSets.NameOfScale(Rmg.Core.Composition.Scales.Locrian), null))]);
            await Assert.That(LeanOf(set)).IsEqualTo(LeanOf(song)).Because($"seed {song.Seed}");
            string Deceptions(CorpusSong of) => string.Join(" ", of.Trace.Where(x => x.Point == TracePoints.DeceptiveCadence && x.Track == SectionGenerator.SectionTrace)
                .OrderBy(x => x.Section).Select(x => $"{x.Section} {x.Value}"));
            moved += Deceptions(set) == Deceptions(song) ? 0 : 1;
        }
        Console.WriteLine($"{moved} of 64 songs' deceptive cadences moved by a mode set");
        await Assert.That(moved).IsGreaterThan(0);
    }

    /// <summary>
    ///     A mode set the song's first section and every loop, in a song given a length and no lean, plays the song as it was:
    ///     the first's mode the song's, and its loops the first's harmony as it plays, never one drawn as with none set; and a
    ///     section that neither is nor loops, set with them, plays its own. The first's mode set changes nothing it plays, so
    ///     that this bites from the chords' sets on, which a first section plays and its loops with it.
    /// </summary>
    [Test]
    public async Task AModeSetTheFirstSection_LeavesTheSongAsItWas_ItsLoopsPlayingTheFirstAsItPlays()
    {
        var (songs, free) = (0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: HalfLoops, Length: 150)))))
        {
            var form = FormOf(song);
            var first = FirstOf(song);
            var looping = PlayedOf(song).Where(id => Loops(song, id)).ToArray();
            if (looping.Length == 0)
                continue;
            songs++;
            Set[] sets = [new Set(form.KeyOf(first), Mode, OtherThan(DrawnOf(song, first)), null), ..looping.Select(id => new Set(form.KeyOf(id), Mode, OtherThan(DrawnOf(song, id)), null))];
            var set = With(song, sets);
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(LeanOf(set)).IsEqualTo(LeanOf(song)).Because($"seed {song.Seed}");
            await Assert.That(ReportedOf(set, form.KeyOf(first)).Single().Rule).IsEqualTo(FirstRule).Because($"seed {song.Seed}");
            if (FreeSection(song) is not { } other)
                continue;
            free++;
            var mode = OtherThan(DrawnOf(song, other));
            var also = With(song, [..sets, new Set(form.KeyOf(other), Mode, mode, null)]);
            await Assert.That(LeanOf(also)).IsEqualTo(LeanOf(song)).Because($"seed {song.Seed}");
            var spans = also.Map.Sections;
            for (var i = 0; i < spans.Length; i++)
                await Assert.That(SongSets.NameOfScale(ScaleAt(also, i))).IsEqualTo(spans[i].SectionId == other ? mode : SongSets.NameOfScale(ScaleAt(song, i)))
                    .Because($"seed {song.Seed}, appearance {i}");
        }
        Console.WriteLine($"{songs} songs with loops, {free} with a section besides");
        await Assert.That(songs).IsGreaterThan(0);
        await Assert.That(free).IsGreaterThan(0);
    }

    /// <summary>The central rule, every note in its chord's scale, with a section neither first nor looping set to Locrian and to Phrygian dominant.</summary>
    [Test]
    [Arguments("Locrian")]
    [Arguments("Phrygian dominant")]
    public async Task EveryPitchedNote_IsInItsScale_InASectionSetAMode(string name)
    {
        var mode = SongSets.NameOfScale(Rmg.Core.Composition.Scales.All.Single(x => x.Name == name));
        var songs = 0;
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var set = With(song, new Set(FormOf(song).KeyOf(id), Mode, mode, null));
            var spans = set.Map.Sections;
            for (var i = 0; i < spans.Length; i++)
                if (spans[i].SectionId == id)
                    await Assert.That(ScaleAt(set, i).Name).IsEqualTo(name).Because($"seed {song.Seed}, appearance {i}");
            await ScalesTest.InItsScale(set, $"seed {song.Seed}, section {id} in {name}");
        }
        await Assert.That(songs).IsGreaterThan(32);
    }

    /// <summary>A mode set one appearance makes it a variant of its section, playing the set, every other appearance's scale as it was.</summary>
    [Test]
    public async Task AnAppearancesOwnMode_MakesItAVariant_TheOthersAsTheyWere()
    {
        var songs = 0;
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            var form = FormOf(song);
            var spans = song.Map.Sections;
            var repeated = PlayedOf(song).Where(id => id != FirstOf(song) && !Loops(song, id) && spans.Count(x => x.SectionId == id) > 1).ToArray();
            if (repeated.Length == 0)
                continue;
            songs++;
            var id = repeated[0];
            var at = Enumerable.Range(0, spans.Length).Last(i => spans[i].SectionId == id);
            var mode = OtherThan(DrawnOf(song, id));
            var set = With(song, new Set(form.KeyOf(id), Mode, mode, null) { Appearance = AppearanceOf(song, at) });
            // beside an edited song's own variants, a take's
            await Assert.That(set.Variants).IsEquivalentTo(song.Variants.Add(at)).Because($"seed {song.Seed}");
            for (var i = 0; i < spans.Length; i++)
                await Assert.That(SongSets.NameOfScale(ScaleAt(set, i))).IsEqualTo(i == at ? mode : SongSets.NameOfScale(ScaleAt(song, i))).Because($"seed {song.Seed}, appearance {i}");
        }
        Console.WriteLine($"{songs} songs set one appearance's mode");
        await Assert.That(songs).IsGreaterThan(16);
    }

    /// <summary>Every value of a section's own the editor sets, not a part's, has its rule an appearance plays it otherwise by worded (<see cref="SongGenerator.SectionValueRules" />).</summary>
    [Test]
    public async Task EveryValueOfASectionsOwn_HasItsRuleWorded()
    {
        var own = SongSets.Settable.Keys.Where(x => SongSets.PartChoices.All(p => p.Name != x)).ToArray();
        await Assert.That(own).Contains(Mode);
        await Assert.That(SongGenerator.SectionValueRules.Keys).IsEquivalentTo(own);
    }

    /// <summary>
    ///     How far a mode set moves a section, neither first nor looping, set and unset in the same songs: the share whose
    ///     home, whose chords' roots and whose melody's pitches move; its target in <see cref="HarmonyValueReportTest" />.
    /// </summary>
    [Test]
    public async Task AModeSet_MovesTheHomeTheRootsAndTheMelody()
    {
        var (songs, homes, roots, melodies) = Moves(TestCorpus.Stream(64).Select(TestCorpus.Unset));
        Console.WriteLine($"of {songs} songs a mode set moved the home in {homes}, the roots in {roots} and the melody's pitches in {melodies}");
        // seen of 64 at offset 0: the home 13, the roots 43, the melody 62
        await Assert.That(songs).IsGreaterThan(32);
        await Assert.That(melodies).IsGreaterThan(songs / 4);
    }

    /// <summary>
    ///     How many songs a mode set moves, a section of each, neither first nor looping, set another mode than it drew: the
    ///     songs set, and those whose section's home, chords' roots and melody's pitches move.
    /// </summary>
    internal static (int Songs, int Homes, int Roots, int Melodies) Moves(IEnumerable<CorpusSong> unset)
    {
        var (songs, homes, roots, melodies) = (0, 0, 0, 0);
        foreach (var song in unset)
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var set = With(song, new Set(FormOf(song).KeyOf(id), Mode, OtherThan(DrawnOf(song, id)), null));
            object? At(CorpusSong of, string point) => of.Trace.Single(x => x.Point == point && x.Section == id && x.Track == SectionGenerator.SectionTrace && x.Appearance is null).Value;
            homes += (int)At(set, TracePoints.SectionHome)! == (int)At(song, TracePoints.SectionHome)! ? 0 : 1;
            roots += ((ImmutableArray<int>)At(set, TracePoints.Progression)!).SequenceEqual((ImmutableArray<int>)At(song, TracePoints.Progression)!) ? 0 : 1;
            var spans = song.Map.Sections.Where(x => x.SectionId == id).ToArray();
            string Melody(CorpusSong of) => string.Join(" ", of.Song.Notes!.Where(x => of.Song.TrackDefinitions[x.Key].Role == TrackRole.Melody)
                .SelectMany(x => x.Value).Where(x => spans.Any(s => s.IsWithin(x.Position))).Select(x => string.Join(",", x.Value.Pitches)));
            melodies += Melody(set) == Melody(song) ? 0 : 1;
        }
        return (songs, homes, roots, melodies);
    }

    private static readonly string Progression = SongSets.Progression.Name;
    private static readonly string Pace = SongSets.HarmonicRhythm.Name;

    private const string VampRule = "vamps on its home, holding one chord";
    private const string PlaningRule = "planes: every chord takes the home chord's shape";

    /// <summary>What each of a song's appearances drew and played of the values of its harmony, and their rules, as its harmony records them (<see cref="HarmonySets" />).</summary>
    private static HarmonySets[] HarmoniesOf(CorpusSong song)
    {
        var decisions = SongDecisions.Draw(song.SongSeed, song.Overrides, false, CancellationToken.None);
        return [..Enumerable.Range(0, song.Map.Sections.Length).Select(i => decisions.SectionAt(i).HarmonySets)];
    }

    /// <summary>A section's state an appearance traces, by its place among the song's sections.</summary>
    private static T At<T>(CorpusSong song, string point, int index) => (T)song.EntryAt(point, index)!.Value!;

    /// <summary>A template other than a section drew, by the song and the section, so that the sets spread over every template.</summary>
    private static string TemplateOtherThan(string drawn, int seed, int id)
    {
        var templates = Rmg.Core.Composition.Progressions.Templates;
        var at = (seed + id) % templates.Length;
        return templates[at].Name == drawn ? templates[(at + 1) % templates.Length].Name : templates[at].Name;
    }

    /// <summary>A chords' pace other than a section drew, by the song and the section.</summary>
    private static string PaceOtherThan(string drawn, int seed, int id)
    {
        var others = SongSets.HarmonicRhythm.Options.Where(x => x != drawn).ToArray();
        return others[(seed + id) % others.Length];
    }

    /// <summary>The tonic an appearance starts in, a pitch class, as the song plays it.</summary>
    private static int TonicAt(CorpusSong song, int index) =>
        song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetStateTimeline(StateKinds.KeyOffset).GetEffectiveValueAt(song.Map.Sections[index].Start + 1e-6).Mod(12);

    // the semitones from one step of a scale up to another, and the triad a scale makes on a step, by its third and fifth
    private static int Interval(Scale scale, int from, int to) => (scale.Offsets[to.Mod(7)] - scale.Offsets[from.Mod(7)]).Mod(12);
    private static (int Third, int Fifth) TriadOn(Scale scale, int step) => (Interval(scale, step, step + 2), Interval(scale, step, step + 4));

    /// <summary>
    ///     That a template an appearance does not play is recorded with the facts of it, read from its typed state: its scale,
    ///     its home and its chords' count as it traces them; and its chords changing no whole number of times the template's
    ///     roots, or, where they do, the root the record names the first the scale lacks above the home as the template has it,
    ///     its interval, its major fifth or its chord major or minor, worked out here from the scale's steps.
    /// </summary>
    private static async Task StatesAFact(CorpusSong set, int index, string name, HarmonyMisfit misfit, string because)
    {
        var template = Rmg.Core.Composition.Progressions.Templates.Single(x => x.Name == name);
        var (scale, home, count) = (ScaleAt(set, index), At<int>(set, TracePoints.SectionHome, index), At<HarmonicRhythm>(set, TracePoints.HarmonicRhythm, index).DrawnCount);
        await Assert.That((misfit.Template, misfit.Scale, misfit.Home, misfit.Chords)).IsEqualTo((template, scale, home, count)).Because(because);
        // whether the scale makes a root as the template has it, worked out from its steps
        bool Makes(int step, int semitones) => Interval(scale, home, home + step) == semitones && (template.MajorFifth && step == 4
            ? TriadOn(scale, home + step) == (4, 7) || TriadOn(scale, home + step) == (3, 7) && Interval(scale, home + 6, home) == 2
            : TriadOn(scale, home + step) is (4, 7) or (3, 7));
        if (count % template.Steps.Length != 0)
        {
            await Assert.That(misfit.Kind).IsEqualTo(HarmonyMisfitKind.Count).Because(because);
            return;
        }
        var lacking = template.Steps.Zip(template.Semitones).First(x => !Makes(x.First, x.Second));
        await Assert.That((misfit.Step, misfit.Semitones)).IsEqualTo(lacking).Because(because);
        await Assert.That(misfit.Kind).IsEqualTo(Interval(scale, home, home + lacking.First) != lacking.Second ? HarmonyMisfitKind.Interval
            : template.MajorFifth && lacking.First == 4 ? HarmonyMisfitKind.MajorFifth : HarmonyMisfitKind.Quality).Because(because);
    }

    /// <summary>
    ///     Every section set a template other than it drew, for every appearance, plays it where no rule holds it otherwise:
    ///     a loop the first's, a vamp one chord and planing the home's shape moved, each recorded and told where the set is not
    ///     what it drew; and one the section cannot play, recorded with the fact of it, its scale lacking a root above its home
    ///     as the template has it or its chords changing no whole number of times the template's, which is told. The record
    ///     says what each appearance drew, what it plays with nothing set, and what it took; every note stays in its chord's
    ///     scale; in songs whose sections vamp or plane among them.
    /// </summary>
    [Test]
    public async Task ANamedProgressionSet_PlaysButWhereARuleHoldsIt_OrItsSectionLacksIt()
    {
        var counts = new Dictionary<string, int>();
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset).Concat(LoopingSongs(16)).Concat(SongsOf(Vamping, 8)).Concat(SongsOf(Planing, 8)))
        {
            var form = FormOf(song);
            var given = PlayedOf(song).ToDictionary(id => id, id => TemplateOtherThan(DrawnOf(song, id, Progression), song.Seed, id));
            var set = With(song, [..given.Select(x => new Set(form.KeyOf(x.Key), Progression, x.Value, null))]);
            var harmonies = HarmoniesOf(set);
            var spans = set.Map.Sections;
            await Assert.That(spans.Length).IsEqualTo(song.Map.Sections.Length).Because($"seed {song.Seed}");
            var rules = new Dictionary<int, HashSet<string>>();
            for (var i = 0; i < spans.Length; i++)
            {
                var id = spans[i].SectionId;
                var because = $"seed {song.Seed}, appearance {i}, {given[id]}";
                var record = ValueAt(set, i, Progression);
                var (_, drawn, used, rule, misfit) = harmonies[i].Of(SongSets.Progression);
                await Assert.That(record.Drawn.Option).IsEqualTo(DrawnOf(song, id, Progression)).Because(because);
                await Assert.That((drawn.Option, used.Option)).IsEqualTo((record.Drawn.Option, record.Used.Option)).Because(because);
                var played = At<string?>(set, TracePoints.NamedProgression, i);
                string? told = null;
                switch (rule)
                {
                    case StageRule.Loop:
                        await Assert.That(LoopsAt(set, i)).IsTrue().Because(because);
                        await Assert.That(played).IsEqualTo(At<string?>(set, TracePoints.NamedProgression, 0)).Because(because);
                        told = used.Option == given[id] ? null : LoopRule;
                        break;
                    case null:
                        await Assert.That(LoopsAt(set, i)).IsFalse().Because(because);
                        await Assert.That(played).IsEqualTo(given[id]).Because(because);
                        break;
                    case StageRule.Vamp:
                        await Assert.That(At<bool>(set, TracePoints.Vamp, i) && played is null).IsTrue().Because(because);
                        told = VampRule;
                        break;
                    case StageRule.Planing:
                        await Assert.That(set.EntryAt(TracePoints.Planing, i)!.Value is not null && played is null).IsTrue().Because(because);
                        told = PlaningRule;
                        break;
                    case StageRule.Fit:
                        await Assert.That(played).IsNull().Because(because);
                        await StatesAFact(set, i, given[id], misfit!, because);
                        await Assert.That(misfit!.Cause).IsNull().Because(because);
                        told = SongGenerator.Words(misfit, TonicAt(set, i));
                        break;
                    default:
                        throw new InvalidOperationException($"{because}: a progression set recorded {rule}.");
                }
                var key = rule?.ToString() ?? "played";
                counts[key] = counts.GetValueOrDefault(key) + 1;
                if (told is not null)
                    (rules.TryGetValue(id, out var all) ? all : rules[id] = []).Add(told);
            }
            foreach (var id in given.Keys)
                await Assert.That(ReportedOf(set, form.KeyOf(id), Progression).Select(x => x.Rule).SingleOrDefault()?.Split("; ") ?? [])
                    .IsEquivalentTo(rules.GetValueOrDefault(id) ?? []).Because($"seed {song.Seed}, section {id}");
            await ScalesTest.InItsScale(set, $"seed {song.Seed}, every section set a template");
        }
        Console.WriteLine($"appearances set a template: {string.Join(", ", counts.OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Value}"))}");
        await Assert.That(counts.GetValueOrDefault("played")).IsGreaterThan(0);
        await Assert.That(counts.GetValueOrDefault(nameof(StageRule.Fit))).IsGreaterThan(0);
        await Assert.That(counts.GetValueOrDefault(nameof(StageRule.Loop))).IsGreaterThan(0);
        await Assert.That(counts.GetValueOrDefault(nameof(StageRule.Vamp))).IsGreaterThan(0);
        await Assert.That(counts.GetValueOrDefault(nameof(StageRule.Planing))).IsGreaterThan(0);
    }

    /// <summary>
    ///     A value of a section's harmony that does not fit it is told as a musician reads it: the template by its name and its
    ///     numerals, the root it lacks above the section's home chord, that chord by its numeral and its name in the key, and
    ///     the scale; its count with the pace that would fit; the other set that makes it not fit first; and a pace by its phrase.
    /// </summary>
    [Test]
    public async Task AMisfit_IsWordedForAMusician()
    {
        var major = Rmg.Core.Composition.Scales.Major;
        var rock = Rmg.Core.Composition.Progressions.MisfitOf("rockLoop", major, 0, 4)!;
        await Assert.That(SongGenerator.Words(rock, 0)).IsEqualTo("rock's loop (I–♭VII–IV–I) needs a ♭VII above the section's home chord, here I (C), and Major has none there");
        await Assert.That(SongGenerator.Words(rock with { Cause = (SongSets.Mode, SongSets.NameOfScale(major)) }, 9))
            .IsEqualTo("with its mode set to Major, rock's loop (I–♭VII–IV–I) needs a ♭VII above the section's home chord, here I (A), and Major has none there");
        var axis = Rmg.Core.Composition.Progressions.MisfitOf("axis", Rmg.Core.Composition.Scales.Phrygian, 0, 4)!;
        await Assert.That(SongGenerator.Words(axis, 4)).IsEqualTo("pop's axis (I–V–vi–IV) needs a major or minor chord on V above the section's home chord, here i (Em), and Phrygian makes neither there");
        var count = Rmg.Core.Composition.Progressions.MisfitOf("rockLoop", major, 5, 6)! with { Remedy = 1, FirstFourBars = true };
        await Assert.That(SongGenerator.Words(count, 0))
            .IsEqualTo("rock's loop (I–♭VII–IV–I) is 4 chords, and the chords change 6 times in its phrase's first four bars: set the chords a bar each");
        await Assert.That(SongGenerator.Words(new HarmonyMisfit(HarmonyMisfitKind.Phrase) { Bars = 2, PhraseBars = 3 }, 0))
            .IsEqualTo("a phrase of 3 bars does not divide into chords two bars long");
        var chords = new HarmonyMisfit(HarmonyMisfitKind.Chords) { Chords = 8 };
        await Assert.That(SongGenerator.Words(chords, 0)).IsEqualTo("the chords change 8 times here: give 8, 4, 2 or 1");
        await Assert.That(SongGenerator.Words(chords with { Chords = 6, FirstFourBars = true, Cause = (SongSets.HarmonicRhythm, "halfBar") }, 0))
            .IsEqualTo("with its chords' pace set to two a bar, the chords change 6 times in its phrase's first four bars: give 6, 3, 2 or 1");
        await Assert.That(SongGenerator.Words(new HarmonyMisfit(HarmonyMisfitKind.OwnChords), 0)).IsEqualTo("your own chords play");
    }

    /// <summary>
    ///     A template a section's own mode plays over its home, set it with a mode that lacks a root of it, is recorded with
    ///     the mode as its cause and told so; the section, neither first nor looping, set Phrygian, or Locrian where it drew
    ///     Phrygian.
    /// </summary>
    [Test]
    public async Task ATemplateItsModeSetLacks_IsToldWithTheMode()
    {
        var caused = 0;
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            if (FreeSection(song) is not { } id)
                continue;
            var at = Enumerable.Range(0, song.Map.Sections.Length).First(i => song.Map.Sections[i].SectionId == id);
            var (scale, home, count) = (ScaleAt(song, at), At<int>(song, TracePoints.SectionHome, at), At<HarmonicRhythm>(song, TracePoints.HarmonicRhythm, at).DrawnCount);
            if (Rmg.Core.Composition.Progressions.Templates.FirstOrDefault(x => Rmg.Core.Composition.Progressions.Named(x.Name, scale, home, count) is not null) is not { } template)
                continue;
            var mode = scale == Rmg.Core.Composition.Scales.Phrygian ? Rmg.Core.Composition.Scales.Locrian : Rmg.Core.Composition.Scales.Phrygian;
            var key = FormOf(song).KeyOf(id);
            var set = With(song, new Set(key, Mode, SongSets.NameOfScale(mode), null), new Set(key, Progression, template.Name, null));
            var value = HarmoniesOf(set)[at].Of(SongSets.Progression);
            if (value is not { Rule: StageRule.Fit, Misfit: { } misfit } || misfit.Kind == HarmonyMisfitKind.Count)
                continue;
            caused++;
            var because = $"seed {song.Seed}, {template.Name} in {mode.Name}";
            await Assert.That(misfit.Cause).IsEqualTo((SongSets.Mode, SongSets.NameOfScale(mode))).Because(because);
            await Assert.That(ReportedOf(set, key, Progression).Single().Rule).StartsWith($"with its mode set to {mode.Name}, ").Because(because);
        }
        Console.WriteLine($"{caused} songs' templates refused by a mode set");
        await Assert.That(caused).IsGreaterThan(8);
    }

    // songs of a genre, made as no set has them
    private static IEnumerable<CorpusSong> SongsOf(Genre genre, int count) =>
        TestCorpus.Streamed(Enumerable.Range(0, count), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: genre))));

    // every section vamping, or planing, or a pattern of one phrase of three bars
    private static readonly Genre Vamping = TestCorpus.Always(GenreChoices.Vamp, "sections");
    private static readonly Genre Planing = TestCorpus.Always(GenreChoices.Planing, "sections");
    private static readonly Genre ThreeBars = GenrePresets.Checked(new(ImmutableDictionary<string, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>>.Empty
        .Add(GenreChoices.PhraseBars.Name, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>.Empty.Add(PhraseLengths.NameOf(3), new(1, 1, 1)))
        .Add(GenreChoices.Phrases.Name, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>.Empty.Add(GenreChoices.PhrasesName(1), new(1, 1, 1)))));

    // the templates as likely as a progression drawn, so that a song's sections draw them
    // every section vamping, its chords drawn a template of two chords where its scale plays one, so that its drawn
    // progression repeats through a pattern of four chords or more
    private static readonly Genre VampingOnTwo = GenrePresets.Checked(new(ImmutableDictionary<string, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>>.Empty
        .Add(GenreChoices.Vamp.Name, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>.Empty.Add("sections", new(1, 1, 1)))
        .Add(GenreChoices.Progression.Name, Rmg.Core.Composition.Progressions.Templates.Where(x => x.Steps.Length == 2)
            .ToImmutableDictionary(x => x.Name, _ => new Rmg.Core.Probabilities.ByConvention(1, 1, 1)))));

    private static readonly Genre Templated = GenrePresets.Checked(new(ImmutableDictionary<string, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>>.Empty.Add(
        GenreChoices.Progression.Name, GenreChoices.Progression.Options.ToImmutableDictionary(x => x.Name, _ => new Rmg.Core.Probabilities.ByConvention(1, 1, 1)))));

    /// <summary>
    ///     Every section set "drawn", the songs' own progression, plays a progression of its own where it drew a template,
    ///     never a template, but a loop, which plays the first's; and is told otherwise only where a vamp or planing holds it;
    ///     in songs whose genre draws the templates as often as their own.
    /// </summary>
    [Test]
    public async Task ADrawnProgressionSet_TurnsADrawnTemplateOff()
    {
        var turned = 0;
        foreach (var song in TemplatedSongs(64))
        {
            var form = FormOf(song);
            var set = With(song, [..PlayedOf(song).Select(id => new Set(form.KeyOf(id), Progression, Rmg.Core.Composition.Progressions.Drawn, null))]);
            var harmonies = HarmoniesOf(set);
            for (var i = 0; i < set.Map.Sections.Length; i++)
            {
                var because = $"seed {song.Seed}, appearance {i}";
                if (harmonies[i].Of(SongSets.Progression).Rule == StageRule.Loop)
                    continue;
                await Assert.That(At<string?>(set, TracePoints.NamedProgression, i)).IsNull().Because(because);
                turned += At<string?>(song, TracePoints.NamedProgression, i) is null ? 0 : 1;
            }
            await Assert.That(set.Song.Edits!.Overridden.Where(x => x.What == "set" && x.Choice == Progression).Select(x => x.Rule).Distinct().Except([VampRule, PlaningRule])).IsEmpty()
                .Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{turned} appearances turned a template off");
        await Assert.That(turned).IsGreaterThan(0);
    }

    /// <summary>
    ///     Every section set a chords' pace other than it drew, for every appearance, plays it where its phrase holds it, a vamp
    ///     too, striking its one chord at it, told nothing; plays its own where its phrase does not divide into it, two chords
    ///     at least, recorded with the facts, which are told; and a loop the first's; in songs of three-bar phrases set two
    ///     bars a chord, which none holds, and songs whose sections vamp among them.
    /// </summary>
    [Test]
    public async Task APaceSet_IsTheSectionsSpan_OrDoesNotFitItsPhrase()
    {
        var counts = new Dictionary<string, int>();
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset).Concat(LoopingSongs(16)).Concat(SongsOf(ThreeBars, 8)).Concat(SongsOf(Vamping, 8)))
        {
            var form = FormOf(song);
            // two bars a chord in a song of three-bar phrases, which none holds
            var given = PlayedOf(song).ToDictionary(id => id, id => song.Overrides.Genre == ThreeBars && DrawnOf(song, id, Pace) != "twoBars" ? "twoBars"
                : PaceOtherThan(DrawnOf(song, id, Pace), song.Seed, id));
            var set = With(song, [..given.Select(x => new Set(form.KeyOf(x.Key), Pace, x.Value, null))]);
            var harmonies = HarmoniesOf(set);
            var spans = set.Map.Sections;
            var rules = new Dictionary<int, HashSet<string>>();
            for (var i = 0; i < spans.Length; i++)
            {
                var id = spans[i].SectionId;
                var because = $"seed {song.Seed}, appearance {i}, {given[id]}";
                var record = ValueAt(set, i, Pace);
                var (_, drawn, used, rule, misfit) = harmonies[i].Of(SongSets.HarmonicRhythm);
                // what the appearance drew, a variant's its own
                await Assert.That(record.Drawn.Option).IsEqualTo(ValueAt(song, i, Pace).Drawn.Option).Because(because);
                await Assert.That((drawn.Option, used.Option)).IsEqualTo((record.Drawn.Option, record.Used.Option)).Because(because);
                var rhythm = At<HarmonicRhythm>(set, TracePoints.HarmonicRhythm, i);
                var bars = HarmonicRhythm.BarsOf(given[id]);
                await Assert.That(HarmonicRhythm.NameOf(rhythm.Bars)).IsEqualTo(used.Option).Because(because);
                string? told = null;
                switch (rule)
                {
                    case StageRule.Loop:
                        await Assert.That(LoopsAt(set, i)).IsTrue().Because(because);
                        await Assert.That(rhythm.Bars).IsEqualTo(At<HarmonicRhythm>(set, TracePoints.HarmonicRhythm, 0).Bars).Because(because);
                        told = used.Option == given[id] ? null : LoopRule;
                        break;
                    // a vamp's too, which strikes its one chord at the pace set
                    case null:
                        await Assert.That(LoopsAt(set, i)).IsFalse().Because(because);
                        await Assert.That(rhythm.Bars).IsEqualTo(bars).Because(because);
                        if (At<bool>(set, TracePoints.Vamp, i))
                            counts["vamping"] = counts.GetValueOrDefault("vamping") + 1;
                        break;
                    case StageRule.Fit:
                        await Assert.That(HarmonicRhythm.Fits(bars, rhythm.Meter)).IsFalse().Because(because);
                        await Assert.That(rhythm.Bars).IsNotEqualTo(bars).Because(because);
                        await Assert.That((misfit!.Kind, misfit.Bars, misfit.PhraseBars)).IsEqualTo((HarmonyMisfitKind.Phrase, bars, rhythm.Meter.PhraseBars)).Because(because);
                        told = SongGenerator.Words(misfit, TonicAt(set, i));
                        break;
                    default:
                        throw new InvalidOperationException($"{because}: a pace set recorded {rule}.");
                }
                var key = rule?.ToString() ?? "played";
                counts[key] = counts.GetValueOrDefault(key) + 1;
                if (told is not null)
                    (rules.TryGetValue(id, out var all) ? all : rules[id] = []).Add(told);
            }
            foreach (var id in given.Keys)
                await Assert.That(ReportedOf(set, form.KeyOf(id), Pace).Select(x => x.Rule).SingleOrDefault()?.Split("; ") ?? [])
                    .IsEquivalentTo(rules.GetValueOrDefault(id) ?? []).Because($"seed {song.Seed}, section {id}");
            await ScalesTest.InItsScale(set, $"seed {song.Seed}, every section set a pace");
        }
        Console.WriteLine($"appearances set a pace: {string.Join(", ", counts.OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Value}"))}");
        await Assert.That(counts.GetValueOrDefault("played")).IsGreaterThan(0);
        await Assert.That(counts.GetValueOrDefault(nameof(StageRule.Loop))).IsGreaterThan(0);
        await Assert.That(counts.GetValueOrDefault(nameof(StageRule.Fit))).IsGreaterThan(0);
        await Assert.That(counts.GetValueOrDefault("vamping")).IsGreaterThan(0);
    }

    /// <summary>
    ///     A progression and a pace set the song's first section, other than it drew, leave every section looping as it did,
    ///     a set of either moving no home, so that the last section's loop and the breakdowns and kits it decides stay as drawn;
    ///     and its loops play them as the first does.
    /// </summary>
    [Test]
    public async Task AProgressionAndAPaceSetTheFirstSection_LeaveTheLoopsAsTheyWere_PlayingTheFirsts()
    {
        var (songs, loops) = (0, 0);
        foreach (var song in LoopingSongs(32))
        {
            var form = FormOf(song);
            var first = FirstOf(song);
            if (!PlayedOf(song).Any(id => Loops(song, id)))
                continue;
            songs++;
            var set = With(song, new Set(form.KeyOf(first), Progression, TemplateOtherThan(DrawnOf(song, first, Progression), song.Seed, first), null),
                new Set(form.KeyOf(first), Pace, PaceOtherThan(DrawnOf(song, first, Pace), song.Seed, first), null));
            for (var i = 0; i < song.Map.Sections.Length; i++)
            {
                var because = $"seed {song.Seed}, appearance {i}";
                await Assert.That(At<bool>(set, TracePoints.Loop, i)).IsEqualTo(At<bool>(song, TracePoints.Loop, i)).Because(because);
                await Assert.That(At<bool>(set, TracePoints.Breakdown, i)).IsEqualTo(At<bool>(song, TracePoints.Breakdown, i)).Because(because);
                if (!LoopsAt(set, i))
                    continue;
                loops++;
                await Assert.That(At<string?>(set, TracePoints.NamedProgression, i)).IsEqualTo(At<string?>(set, TracePoints.NamedProgression, 0)).Because(because);
                await Assert.That(At<HarmonicRhythm>(set, TracePoints.HarmonicRhythm, i).Bars).IsEqualTo(At<HarmonicRhythm>(set, TracePoints.HarmonicRhythm, 0).Bars).Because(because);
            }
        }
        Console.WriteLine($"{songs} songs with loops, {loops} appearances of loops");
        await Assert.That(loops).IsGreaterThan(0);
    }

    /// <summary>
    ///     How a template set a section, neither first nor looping, plays, every template set it in turn, by the section's home:
    ///     played, refused by its mode, refused by its chords' count, or held by a vamp or planing; its target in
    ///     <see cref="HarmonyValueReportTest" />.
    /// </summary>
    [Test]
    public async Task ATemplateSet_PlaysOrIsRefused_ByTheSectionsHome()
    {
        var tally = Templates(Enumerable.Range(0, 64));
        Console.WriteLine(Describe(tally));
        var all = tally.Values.Sum(x => x.Played + x.Mode + x.Count + x.Held);
        // seen of 64 songs at offset 0: 704 set, played 227, refused by the mode 338, by the count 139, held 0
        await Assert.That(all).IsGreaterThan(32 * Rmg.Core.Composition.Progressions.Templates.Length);
        await Assert.That(tally.Values.Sum(x => x.Played)).IsGreaterThan(all / 10);
    }

    /// <summary>How the templates set a section played, by its home: played, refused by the mode, refused by the count, held by a vamp or planing.</summary>
    internal sealed record TemplateTally(int Played, int Mode, int Count, int Held);

    /// <summary>
    ///     How every template set a section of each song, neither first nor looping, made as no set has it, plays, by the
    ///     section's home, its first appearance's.
    /// </summary>
    internal static ImmutableSortedDictionary<int, TemplateTally> Templates(IEnumerable<int> seeds)
    {
        var outcomes = TestCorpus.Streamed(seeds, seed =>
        {
            var song = TestCorpus.Unset(TestCorpus.Get(seed));
            if (FreeSection(song) is not { } id)
                return [];
            var at = Enumerable.Range(0, song.Map.Sections.Length).First(i => song.Map.Sections[i].SectionId == id);
            return Rmg.Core.Composition.Progressions.Templates.Select(template =>
            {
                var set = With(song, new Set(FormOf(song).KeyOf(id), Progression, template.Name, null));
                var (_, _, _, rule, _) = HarmoniesOf(set)[at].Of(SongSets.Progression);
                var count = At<HarmonicRhythm>(set, TracePoints.HarmonicRhythm, at).DrawnCount;
                var outcome = rule switch
                {
                    null => 0,
                    StageRule.Fit => count % template.Steps.Length != 0 ? 2 : 1,
                    _ => 3
                };
                return (Home: At<int>(set, TracePoints.SectionHome, at), Outcome: outcome);
            }).ToArray();
        }).SelectMany(x => x);
        return outcomes.GroupBy(x => x.Home).ToImmutableSortedDictionary(x => x.Key, x => new TemplateTally(x.Count(o => o.Outcome == 0), x.Count(o => o.Outcome == 1),
            x.Count(o => o.Outcome == 2), x.Count(o => o.Outcome == 3)));
    }

    /// <summary>A tally of the templates set, by the section's home, as the calibration and its report print it.</summary>
    internal static string Describe(ImmutableSortedDictionary<int, TemplateTally> tally)
    {
        string Line(string home, TemplateTally x) =>
            $"{home}: {x.Played + x.Mode + x.Count + x.Held} set, played {x.Played}, refused by the mode {x.Mode}, by the count {x.Count}, held {x.Held}";
        var total = new TemplateTally(tally.Values.Sum(x => x.Played), tally.Values.Sum(x => x.Mode), tally.Values.Sum(x => x.Count), tally.Values.Sum(x => x.Held));
        return string.Join("\n", tally.Select(x => Line($"home {x.Key}", x.Value)).Append(Line("all", total)));
    }


    private static readonly string Chords = SongSets.Chords.Name;

    /// <summary>The degrees a section's own chords give, in order, as the option carries them.</summary>
    private static int[] DegreesIn(string option) => [..option.Split(' ').Select(int.Parse)];

    // a step moved by octaves to within 3 steps of 0, as a home and the roots above it are kept
    private static int Within(int step) => (step + 3).Mod(7) - 3;

    /// <summary>Whether a section ends the song on its tonic, its home kept there: the song's last.</summary>
    private static bool EndsOnTonic(CorpusSong song, int id) => LastOf(song) == id;

    /// <summary>Whether a step of a scale may be a home: the tonic, or a step whose triad is major or minor, worked out from the scale's steps.</summary>
    private static bool IsHome(Scale scale, int step) => Within(step) == 0 || TriadOn(scale, step) is (4, 7) or (3, 7);

    /// <summary>
    ///     The home a section's own chords set, in steps above the key's tonic: the first degree's, but the tonic in the section
    ///     that ends the song, and where the first degree's triad is neither major nor minor.
    /// </summary>
    private static int HomeOf(CorpusSong song, int id, int[] given, Scale scale) => EndsOnTonic(song, id) || !IsHome(scale, given[0] - 1) ? 0 : Within(given[0] - 1);

    /// <summary>The degrees given laid over and over through as many chords.</summary>
    private static int[] Laid(int[] given, int count) => [..Enumerable.Range(0, count).Select(k => given[k % given.Length])];

    /// <summary>Whether degrees given play as the degrees played: as many as they, laid over and over, are the same.</summary>
    private static bool LaidAs(string given, string played) =>
        DegreesIn(played) is var chords && chords.Length % DegreesIn(given).Length == 0 && Laid(DegreesIn(given), chords.Length).SequenceEqual(chords);

    /// <summary>A section's role in a song, as the told words name it.</summary>
    private static string NameOf(CorpusSong song, int id) => SongDescriptions.RoleName(FormOf(song).Roles[id]).ToLowerInvariant();

    /// <summary>
    ///     That an appearance plays the degrees given, laid over and over through its pattern's chords from its home, as its
    ///     traced chords have them, each in steps above the home: every chord that starts where the pattern changes, a passing
    ///     chord's and a six-four's V aside, the degree given there, a phrase longer than four bars its first four bars' again as
    ///     many bars later as it plays them again; but where a device of the section's colours it, its home held over its second
    ///     chord, the chords sounding in its last bar turned around, or its last chord opened on the six-four's home.
    /// </summary>
    private static async Task PlaysTheDegrees(CorpusSong set, int index, int[] given, int home, string because)
    {
        var rhythm = At<HarmonicRhythm>(set, TracePoints.HarmonicRhythm, index);
        var meter = rhythm.Meter;
        var progression = At<ImmutableArray<int>>(set, TracePoints.Progression, index);
        var changes = rhythm.Changes;
        await Assert.That(progression.Length).IsEqualTo(changes.Length).Because(because);
        int[] drawn = [..Enumerable.Range(0, changes.Length).Where(k => !rhythm.Passing.Any(x => Math.Abs(x - changes[k]) < 1e-9) && !(Math.Abs((rhythm.Resolution ?? -1) - changes[k]) < 1e-9))];
        var (four, again) = (Meter.DefaultPhraseBars * meter.BarDuration, (meter.PhraseBars - Meter.DefaultPhraseBars) * meter.BarDuration);
        int Expected(int m) => meter.PhraseBars <= Meter.DefaultPhraseBars || changes[drawn[m]] < four - 1e-9
            ? Within(given[m % given.Length] - 1 - home)
            : Expected(Enumerable.Range(0, drawn.Length).Last(j => changes[drawn[j]] <= changes[drawn[m]] - again + 1e-9));
        var turned = At<(bool Turns, bool Changes)>(set, TracePoints.Turnaround, index).Changes;
        var sixFour = set.EntryAt(TracePoints.CadentialSixFour, index)!.Value is not null;
        for (var m = 0; m < drawn.Length; m++)
        {
            var (expected, played) = (Expected(m), progression[drawn[m]]);
            if (expected == played)
                continue;
            // a chord sounding in the pattern's last bar, which a turnaround plays
            var ends = m + 1 < drawn.Length ? changes[drawn[m + 1]] : meter.PatternDuration;
            var device = m == 1 && played == progression[drawn[0]]
                         || turned && ends > meter.PatternDuration - meter.BarDuration + 1e-9
                         || sixFour && m == drawn.Length - 1;
            await Assert.That(device).IsTrue().Because($"{because}, chord {m} on {played} for {expected}");
        }
    }

    /// <summary>Degrees other than a section drew, by the song and the section: the drawn reversed, a pop loop of four, or three chords, which a count of four does not divide.</summary>
    private static string ChordsOtherThan(string drawn, int seed, int id) => ((seed + id) % 3) switch
    {
        0 => SongSets.NameOfDegrees(DegreesIn(drawn).Reverse()),
        1 => drawn == "6 4 1 5" ? "1 5 6 4" : "6 4 1 5",
        _ => drawn == "2 5 1" ? "4 5 1" : "2 5 1"
    };

    /// <summary>
    ///     Every first chord a section draws is its home, as a set of its own chords takes its home from their first: drawn,
    ///     a template's and a loop's its first's, so that the drawn degrees set back play the home drawn.
    /// </summary>
    [Test]
    public async Task ADrawnFirstChord_IsTheHome()
    {
        var (sections, away) = (0, 0);
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset).Concat(LoopingSongs(16)).Concat(TemplatedSongs(16)))
            for (var i = 0; i < song.Map.Sections.Length; i++)
            {
                sections++;
                away += DegreesIn(ValueAt(song, i, Chords).Drawn.Option!)[0] == At<int>(song, TracePoints.SectionHome, i).Mod(7) + 1 ? 0 : 1;
            }
        Console.WriteLine($"{away} of {sections} appearances drew a first chord other than their home");
        await Assert.That(away).IsEqualTo(0);
    }

    /// <summary>
    ///     Every section set degrees other than it drew, for every appearance, plays them where no rule plays it otherwise, laid
    ///     over and over through its pattern's chords from the home their first sets, the tonic's in the section that ends the
    ///     song and where the first's chord is no home, recorded, the devices colouring them still; plays its own where its
    ///     chords' count is no whole number of them, recorded with the counts, which are told; a vamp or planing holding them on
    ///     their home, told where the set does not play as drawn; and a loop the first's, told where the set does not play as the
    ///     first's, naming the first's chords where only they make it loop. The record says what each appearance drew, what it
    ///     plays with nothing set, and what it took; every note stays in its chord's scale; in songs whose sections loop, vamp or
    ///     plane among them.
    /// </summary>
    [Test]
    public async Task ChordsSet_PlayFromTheirFirstAsHome_ButWhereARuleHoldsThem_OrTheirCountDoesNotFit()
    {
        var counts = new Dictionary<string, int>();
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset).Concat(LoopingSongs(16)).Concat(SongsOf(Vamping, 8)).Concat(SongsOf(Planing, 8)))
        {
            var form = FormOf(song);
            var given = PlayedOf(song).ToDictionary(id => id, id => ChordsOtherThan(DrawnOf(song, id, Chords), song.Seed, id));
            var set = With(song, [..given.Select(x => new Set(form.KeyOf(x.Key), Chords, x.Value, null))]);
            var harmonies = HarmoniesOf(set);
            var spans = set.Map.Sections;
            await Assert.That(spans.Length).IsEqualTo(song.Map.Sections.Length).Because($"seed {song.Seed}");
            var rules = new Dictionary<int, HashSet<string>>();
            for (var i = 0; i < spans.Length; i++)
            {
                var id = spans[i].SectionId;
                var because = $"seed {song.Seed}, appearance {i}, {given[id]}";
                var degrees = DegreesIn(given[id]);
                var record = ValueAt(set, i, Chords);
                var (_, drawn, used, rule, misfit) = harmonies[i].Of(SongSets.Chords);
                // what the appearance drew, a variant's its own
                await Assert.That(record.Drawn.Option).IsEqualTo(ValueAt(song, i, Chords).Drawn.Option).Because(because);
                await Assert.That((drawn.Option, used.Option)).IsEqualTo((record.Drawn.Option, record.Used.Option)).Because(because);
                var count = At<HarmonicRhythm>(set, TracePoints.HarmonicRhythm, i).DrawnCount;
                var laid = SongSets.NameOfDegrees(Laid(degrees, count));
                var (home, scale) = (At<int>(set, TracePoints.SectionHome, i), ScaleAt(set, i));
                // a first degree on no home, which the chords play centred on the tonic, where they play other than drawn
                var homeless = laid != drawn.Option && !EndsOnTonic(set, id) && !IsHome(scale, degrees[0] - 1);
                string? told = null;
                switch (rule)
                {
                    case StageRule.Loop:
                        await Assert.That(LoopsAt(set, i)).IsTrue().Because(because);
                        await Assert.That(used.Option).IsEqualTo(harmonies[0].Of(SongSets.Chords).Used.Option).Because(because);
                        told = LaidAs(given[id], used.Option!) ? null
                            : LoopsAt(song, i) ? LoopRule
                            : $"with your chords on the {NameOf(set, FirstOf(song))} it loops the {NameOf(set, FirstOf(song))}";
                        break;
                    case null:
                        await Assert.That(LoopsAt(set, i)).IsFalse().Because(because);
                        await Assert.That(count % degrees.Length).IsEqualTo(0).Because(because);
                        await Assert.That(used.Option).IsEqualTo(laid).Because(because);
                        await Assert.That(home).IsEqualTo(laid == drawn.Option ? home : HomeOf(set, id, degrees, scale)).Because(because);
                        await Assert.That(misfit?.Kind == HarmonyMisfitKind.Home).IsEqualTo(homeless).Because(because);
                        await PlaysTheDegrees(set, i, degrees, home, because);
                        counts[homeless ? "homeless" : "compared"] = counts.GetValueOrDefault(homeless ? "homeless" : "compared") + 1;
                        break;
                    case StageRule.Fit:
                        await Assert.That(count % degrees.Length).IsNotEqualTo(0).Because(because);
                        // its own chords as drawn; but where it loops the first with nothing set and not with the first's chords
                        // set, as their home is no longer the tonic the song's last must end on, its own drawn chords, which
                        // the song with nothing set plays none of, from its home
                        if (LoopsAt(song, i))
                        {
                            await Assert.That((DegreesIn(used.Option!).Length, DegreesIn(used.Option!)[0])).IsEqualTo((count, home.Mod(7) + 1)).Because(because);
                            await PlaysTheDegrees(set, i, DegreesIn(used.Option!), home, because);
                        }
                        else
                            await Assert.That(used.Option).IsEqualTo(drawn.Option).Because(because);
                        await Assert.That((misfit!.Kind, misfit.Chords, misfit.FirstFourBars, misfit.Cause))
                            .IsEqualTo((HarmonyMisfitKind.Chords, count, At<HarmonicRhythm>(set, TracePoints.HarmonicRhythm, i).Meter.PhraseBars > Meter.DefaultPhraseBars,
                                ((Settable, string)?)null)).Because(because);
                        told = SongGenerator.Words(misfit, TonicAt(set, i));
                        break;
                    case StageRule.Vamp or StageRule.Planing:
                        await Assert.That(rule == StageRule.Vamp ? At<bool>(set, TracePoints.Vamp, i) : set.EntryAt(TracePoints.Planing, i)!.Value is not null).IsTrue().Because(because);
                        await Assert.That((used.Option, home)).IsEqualTo((laid, HomeOf(set, id, degrees, scale))).Because(because);
                        told = LaidAs(given[id], drawn.Option!) ? null : rule == StageRule.Vamp ? VampRule : PlaningRule;
                        break;
                    default:
                        throw new InvalidOperationException($"{because}: a chords set recorded {rule}.");
                }
                var key = rule?.ToString() ?? "played";
                counts[key] = counts.GetValueOrDefault(key) + 1;
                if (told is not null)
                    (rules.TryGetValue(id, out var all) ? all : rules[id] = []).Add(told);
            }
            foreach (var id in given.Keys)
                await Assert.That(ReportedOf(set, form.KeyOf(id), Chords).Select(x => x.Rule).SingleOrDefault()?.Split("; ") ?? [])
                    .IsEquivalentTo(rules.GetValueOrDefault(id) ?? []).Because($"seed {song.Seed}, section {id}");
            await ScalesTest.InItsScale(set, $"seed {song.Seed}, every section set its own chords");
        }
        Console.WriteLine($"appearances set their own chords: {string.Join(", ", counts.OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Value}"))}");
        await Assert.That(counts.GetValueOrDefault("played")).IsGreaterThan(0);
        await Assert.That(counts.GetValueOrDefault("compared")).IsGreaterThan(0);
        await Assert.That(counts.GetValueOrDefault(nameof(StageRule.Fit))).IsGreaterThan(0);
        await Assert.That(counts.GetValueOrDefault(nameof(StageRule.Loop))).IsGreaterThan(0);
        await Assert.That(counts.GetValueOrDefault(nameof(StageRule.Vamp))).IsGreaterThan(0);
        await Assert.That(counts.GetValueOrDefault(nameof(StageRule.Planing))).IsGreaterThan(0);
    }

    /// <summary>
    ///     A section set the shortest degrees that, laid over and over, play as it drew, "1 5" for a drawn "1 5 1 5", is told
    ///     nothing, the song as it was: a vamp, which holds its chords as drawn, in songs whose sections vamp over a template of
    ///     two chords, which repeats through four or more; and a loop set "1 5"
    ///     as its first is, which plays the first's "1 5 1 5", in songs whose sections loop half the time.
    /// </summary>
    [Test]
    public async Task ChordsSetShorter_ThatPlayAsDrawn_AreToldNothing()
    {
        var (vamps, loops) = (0, 0);
        // the shortest degrees that, laid over and over, play as these
        static string Shortest(string degrees) => Enumerable.Range(1, DegreesIn(degrees).Length).Select(n => SongSets.NameOfDegrees(DegreesIn(degrees).Take(n)))
            .First(x => LaidAs(x, degrees));
        foreach (var song in SongsOf(VampingOnTwo, 32))
        {
            var form = FormOf(song);
            var given = PlayedOf(song).ToDictionary(id => id, id => Shortest(DrawnOf(song, id, Chords)));
            var set = With(song, AtDrawn(song, Chords, Shortest));
            await Assert.That(set.Song.Edits!.Overridden.Where(x => x.Choice == Chords)).IsEmpty().Because($"seed {song.Seed}");
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            var harmonies = HarmoniesOf(set);
            for (var i = 0; i < song.Map.Sections.Length; i++)
            {
                var (id, value) = (song.Map.Sections[i].SectionId, harmonies[i].Of(SongSets.Chords));
                if (given[id] == value.Drawn.Option)
                    continue;
                vamps += value.Rule == StageRule.Vamp ? 1 : 0;
            }
        }
        foreach (var song in LoopingSongs(32))
        {
            var form = FormOf(song);
            var looping = PlayedOf(song).Where(id => Loops(song, id)).ToArray();
            if (looping.Length == 0 || At<HarmonicRhythm>(song, TracePoints.HarmonicRhythm, 0).DrawnCount % 2 != 0)
                continue;
            var set = With(song, [..looping.Prepend(FirstOf(song)).Select(id => new Set(form.KeyOf(id), Chords, "1 5", null))]);
            var harmonies = HarmoniesOf(set);
            for (var i = 0; i < set.Map.Sections.Length; i++)
                loops += harmonies[i].Of(SongSets.Chords) is { Rule: StageRule.Loop, Used.Option: var used } && used != "1 5" && LaidAs("1 5", used!) ? 1 : 0;
            // the loops', the first's own set as it plays, a vamp or planing told where it drew other chords
            await Assert.That(set.Song.Edits!.Overridden.Where(x => x.What == "set" && x.Choice == Chords && x.Section != form.KeyOf(FirstOf(song)).Value)).IsEmpty()
                .Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{vamps} vamps and {loops} loops set degrees shorter than they play");
        await Assert.That(vamps).IsGreaterThan(0);
        await Assert.That(loops).IsGreaterThan(0);
    }

    /// <summary>
    ///     A section, neither first nor looping, set each degree alone as its whole progression, and its drawn chords reversed,
    ///     is made, every note in its chord's scale: a home on any degree, the leading tone's diminished chord among them.
    /// </summary>
    [Test]
    public async Task EveryDegreeAlone_AndTheDrawnReversed_KeepEveryNoteInItsScale()
    {
        var made = 0;
        var songs = TestCorpus.Streamed(Enumerable.Range(0, 64), seed =>
        {
            var song = TestCorpus.Unset(TestCorpus.Get(seed));
            if (FreeSection(song) is not { } id)
                return [];
            var key = FormOf(song).KeyOf(id);
            var reversed = SongSets.NameOfDegrees(DegreesIn(DrawnOf(song, id, Chords)).Reverse());
            return Enumerable.Range(1, 7).Select(x => $"{x}").Append(reversed).Select(x => (Given: x, Song: With(song, new Set(key, Chords, x, null)))).ToArray();
        }).SelectMany(x => x);
        foreach (var (given, set) in songs)
        {
            made++;
            await ScalesTest.InItsScale(set, $"seed {set.Seed}, its chords {given}");
        }
        Console.WriteLine($"{made} songs set a section's chords");
        await Assert.That(made).IsGreaterThan(32 * 8);
    }

    /// <summary>
    ///     A section, neither first nor the last, set Major and "7 1 4 5", whose first chord, vii°, no key is built on, centres
    ///     them on the tonic: its home the tonic, its chords vii°–I–IV–V above it, recorded as a first on no home, and told
    ///     "its chords centre on I: vii° is no home"; every note in its chord's scale.
    /// </summary>
    [Test]
    public async Task ChordsOnADiminishedFirst_CentreOnTheTonic_Told()
    {
        var centred = 0;
        var major = Rmg.Core.Composition.Scales.Major;
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            if (FreeSection(song) is not { } id || EndsOnTonic(song, id))
                continue;
            var at = Enumerable.Range(0, song.Map.Sections.Length).First(i => song.Map.Sections[i].SectionId == id);
            var key = FormOf(song).KeyOf(id);
            var set = With(song, new Set(key, Mode, SongSets.NameOfScale(major), null), new Set(key, Chords, "7 1 4 5", null));
            var because = $"seed {song.Seed}";
            var value = HarmoniesOf(set)[at].Of(SongSets.Chords);
            await ScalesTest.InItsScale(set, because);
            if (value.Rule is not null)
                continue;
            centred++;
            await Assert.That(At<int>(set, TracePoints.SectionHome, at)).IsEqualTo(0).Because(because);
            await Assert.That((value.Misfit?.Kind, value.Misfit?.Step)).IsEqualTo(((HarmonyMisfitKind?)HarmonyMisfitKind.Home, (int?)-1)).Because(because);
            await PlaysTheDegrees(set, at, [7, 1, 4, 5], 0, because);
            await Assert.That(set.Song.Edits!.Overridden.Where(x => x.What == "note" && x.Choice == Chords).Select(x => x.Rule)).Contains("its chords centre on I: vii° is no home")
                .Because(because);
        }
        Console.WriteLine($"{centred} sections centred \"7 1 4 5\" on the tonic");
        await Assert.That(centred).IsGreaterThan(16);
    }

    /// <summary>
    ///     A section, neither first nor looping, set its own chords leaves every other section's plays and deceptive cadence as
    ///     they were, its own passes moving alone: in songs whose cadences deceive, given their plays' lean, and given a length
    ///     and none, whose lean is reckoned by every section's cadence as drawn with none set.
    /// </summary>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ChordsSet_LeaveTheOtherSectionsBarsAndPasses(bool leanGiven)
    {
        var (songs, own) = (0, 0);
        var overrides = leanGiven ? new SongOverrides(Genre: Deceiving, PlaysLean: 0.25) : new SongOverrides(Genre: Deceiving, Length: 150);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Unset(TestCorpus.Get(seed, overrides))))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var set = With(song, new Set(FormOf(song).KeyOf(id), Chords, ChordsOtherThan(DrawnOf(song, id, Chords), song.Seed, id), null));
            await Assert.That(LeanOf(set)).IsEqualTo(LeanOf(song)).Because($"seed {song.Seed}");
            for (var i = 0; i < song.Map.Sections.Length; i++)
            {
                var because = $"seed {song.Seed}, appearance {i}";
                if (song.Map.Sections[i].SectionId == id)
                {
                    own += Equals(At<DeceptiveCadence?>(set, TracePoints.DeceptiveCadence, i), At<DeceptiveCadence?>(song, TracePoints.DeceptiveCadence, i)) ? 0 : 1;
                    continue;
                }
                await Assert.That(At<int>(set, TracePoints.SectionLength, i)).IsEqualTo(At<int>(song, TracePoints.SectionLength, i)).Because(because);
                await Assert.That(At<DeceptiveCadence?>(set, TracePoints.DeceptiveCadence, i)).IsEqualTo(At<DeceptiveCadence?>(song, TracePoints.DeceptiveCadence, i)).Because(because);
                await Assert.That(set.Map.Sections[i].End - set.Map.Sections[i].Start).IsEqualTo(song.Map.Sections[i].End - song.Map.Sections[i].Start).Because(because);
            }
            await ScalesTest.InItsScale(set, $"seed {song.Seed}, section {id} set its own chords");
        }
        Console.WriteLine($"{songs} songs set a section's chords, its own deceptive cadence moved in {own} appearances");
        await Assert.That(songs).IsGreaterThan(32);
        await Assert.That(own).IsGreaterThan(0);
    }

    /// <summary>
    ///     A section's own chords are refused as no degree from 1 to 7, with a leading zero, as none or more than 64, spaced
    ///     otherwise than by one space, or given a value; one to 64 of them are kept; and degrees play as others where, laid over
    ///     and over through as many, they are the same.
    /// </summary>
    [Test]
    public async Task ChordsOutOfTheirDomain_AreRefused()
    {
        var section = new SectionKey(1);
        foreach (var (option, value) in new (string?, double?)[] { ("0", null), ("8", null), ("1 8", null), ("", null), ("1  5", null), ("-1", null), ("01", null), ("1 05", null),
                     ("1 6 4 5", 1), (null, null), (string.Join(" ", Enumerable.Repeat("1", 65)), null) })
            await Assert.That(() => SongSets.Check([new Set(section, Chords, option, value)])).Throws<ArgumentException>().Because($"{option} {value}");
        foreach (var option in new[] { "1", "1 6 4 5", "7 7", string.Join(" ", Enumerable.Repeat("5", 64)) })
            SongSets.Check([new Set(section, Chords, option, null)]);
        await Assert.That(() => SongSets.Check([new Set(section, Chords, "1 5", null), new Set(section, Chords, "4", null)])).Throws<ArgumentException>();
        await Assert.That((SongSets.PlaysAs("1 5", "1 5 1 5"), SongSets.PlaysAs("1 5 1 5", "1 5"), SongSets.PlaysAs("1 5", "1 5 1"), SongSets.PlaysAs("1 5", "1 4 1 5")))
            .IsEqualTo((true, false, false, false));
    }

    /// <summary>
    ///     A template set a section, neither first nor looping, that it plays, set with its own chords too, plays the chords: the
    ///     template recorded as their own chords playing, and told; set with the template's own degrees, the template plays,
    ///     nothing told.
    /// </summary>
    [Test]
    public async Task OwnChords_BeATemplateSetWithThem()
    {
        var (beaten, kept) = (0, 0);
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            if (FreeSection(song) is not { } id)
                continue;
            var at = Enumerable.Range(0, song.Map.Sections.Length).First(i => song.Map.Sections[i].SectionId == id);
            var (scale, home, count) = (ScaleAt(song, at), At<int>(song, TracePoints.SectionHome, at), At<HarmonicRhythm>(song, TracePoints.HarmonicRhythm, at).DrawnCount);
            if (Rmg.Core.Composition.Progressions.Templates.FirstOrDefault(x => Rmg.Core.Composition.Progressions.Named(x.Name, scale, home, count) is not null) is not { } template)
                continue;
            var key = FormOf(song).KeyOf(id);
            var own = SongSets.NameOfDegrees(Rmg.Core.Composition.Progressions.Named(template.Name, scale, home, count)!.Value.Select(x => (home + x).Mod(7) + 1));
            var withOwn = With(song, new Set(key, Progression, template.Name, null), new Set(key, Chords, own, null));
            if (HarmoniesOf(withOwn)[at].Of(SongSets.Progression).Rule is null)
            {
                kept++;
                await Assert.That(At<string?>(withOwn, TracePoints.NamedProgression, at)).IsEqualTo(template.Name).Because($"seed {song.Seed}");
                await Assert.That(withOwn.Song.Edits!.Overridden.Where(x => x.What == "set" && (x.Choice == Progression || x.Choice == Chords))).IsEmpty().Because($"seed {song.Seed}");
            }
            await ScalesTest.InItsScale(withOwn, $"seed {song.Seed}, {template.Name} and its own degrees set");
            var other = own == "1 6 4 5" ? "1 5 6 4" : "1 6 4 5";
            if (count % 4 != 0)
                continue;
            var set = With(song, new Set(key, Progression, template.Name, null), new Set(key, Chords, other, null));
            var value = HarmoniesOf(set)[at].Of(SongSets.Progression);
            await ScalesTest.InItsScale(set, $"seed {song.Seed}, {template.Name} and {other} set");
            if (value.Rule is StageRule.Vamp or StageRule.Planing)
                continue;
            beaten++;
            await Assert.That((value.Rule, value.Misfit?.Kind, value.Used.Option)).IsEqualTo((StageRule.Fit, HarmonyMisfitKind.OwnChords, Rmg.Core.Composition.Progressions.Drawn))
                .Because($"seed {song.Seed}");
            await Assert.That(At<string?>(set, TracePoints.NamedProgression, at)).IsNull().Because($"seed {song.Seed}");
            await Assert.That(ReportedOf(set, key, Progression).Single().Rule).IsEqualTo("your own chords play").Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{beaten} templates beaten by a section's own chords, {kept} played with their own degrees set");
        await Assert.That(beaten).IsGreaterThan(8);
        await Assert.That(kept).IsGreaterThan(8);
    }

    /// <summary>
    ///     Chords set the song's first section for every appearance that move its home from the tonic, or to it, stop the
    ///     section that ends the song looping it, or start it, as that section loops only a first that starts on the tonic: its
    ///     chords, its bass and riff the first's or its own, its lines' source with them, and its breakdown never where it loops;
    ///     recorded as drawn, and told once, naming what follows; every other section looping as it did. The section that ends
    ///     the song set its own drawn chords besides is told it loops by the first's chords where it does so now and they play
    ///     other than its own. A set of the first section's one appearance alone, the first, tells no loop. Made by construction:
    ///     a first on the tonic set to start on vi, and one away from it set to start on I, in songs whose sections loop half the
    ///     time.
    /// </summary>
    [Test]
    public async Task ChordsSetTheFirst_StopOrStartTheLastsLoop_Told()
    {
        var (stopped, started, broken, caused) = (0, 0, 0, 0);
        foreach (var song in LoopingSongs(64))
        {
            var form = FormOf(song);
            var (first, last) = (FirstOf(song), LastOf(song));
            if (first == last)
                continue;
            var drawn = DegreesIn(DrawnOf(song, first, Chords));
            var (key, lastKey) = (form.KeyOf(first), form.KeyOf(last));
            var given = SongSets.NameOfDegrees(drawn.Skip(1).Prepend(drawn[0] == 1 ? 6 : 1));
            var lastDrawn = DrawnOf(song, last, Chords);
            var set = With(song, new Set(key, Chords, given, null), new Set(lastKey, Chords, lastDrawn, null));
            var harmonies = HarmoniesOf(set);
            var notes = set.Song.Edits!.Overridden.Where(x => x.What == "note" && x.Choice == Chords && x.Section == key.Value && x.Rule.Contains("ends the song")).Select(x => x.Rule).ToArray();
            var told = new List<string>();
            var reported = new HashSet<string>();
            for (var i = 0; i < song.Map.Sections.Length; i++)
            {
                var because = $"seed {song.Seed}, appearance {i}";
                var (was, now) = (At<bool>(song, TracePoints.Loop, i), At<bool>(set, TracePoints.Loop, i));
                await Assert.That(harmonies[i].DrawnLooped).IsEqualTo(was).Because(because);
                await Assert.That(LoopsAt(set, i)).IsEqualTo(now).Because(because);
                if (now)
                    await Assert.That(At<bool>(set, TracePoints.Breakdown, i)).IsFalse().Because(because);
                if (was == now)
                    continue;
                // the section that ends the song alone, which loops a first on the tonic only
                await Assert.That(song.Map.Sections[i].SectionId).IsEqualTo(last).Because(because);
                await Assert.That(now).IsEqualTo(drawn[0] != 1).Because(because);
                broken += At<bool>(set, TracePoints.Breakdown, i) == At<bool>(song, TracePoints.Breakdown, i) ? 0 : 1;
                told.Add(now
                    ? $"the {NameOf(song, last)} that ends the song loops it now: its chords, bass and riff the {NameOf(song, first)}'s, its breakdown and drums with them"
                    : $"the {NameOf(song, last)} that ends the song no longer loops it: its chords, bass and riff its own, its breakdown and drums with them");
                if (now && !LaidAs(lastDrawn, harmonies[i].Of(SongSets.Chords).Used.Option!))
                    reported.Add($"with your chords on the {NameOf(song, first)} it loops the {NameOf(song, first)}");
                if (now)
                    started++;
                else
                    stopped++;
            }
            await Assert.That(notes).IsEquivalentTo(told.Distinct()).Because($"seed {song.Seed}");
            caused += reported.Count;
            await Assert.That(ReportedOf(set, lastKey, Chords).SelectMany(x => x.Rule.Split("; ")).Where(x => x.StartsWith("with your chords"))).IsEquivalentTo(reported).Because($"seed {song.Seed}");
            await ScalesTest.InItsScale(set, $"seed {song.Seed}, its first section set its own chords");
            if (told.Count == 0)
                continue;
            var one = With(song, new Set(key, Chords, given, null) { Appearance = AppearanceOf(song, 0) });
            await Assert.That(one.Song.Edits!.Overridden.Where(x => x.Rule.Contains("ends the song"))).IsEmpty().Because($"seed {song.Seed}, its first appearance alone");
        }
        Console.WriteLine($"the last section's loop stopped in {stopped} appearances and started in {started}, its breakdown moving in {broken}; {caused} told looping by the first's chords");
        await Assert.That(stopped).IsGreaterThan(0);
        await Assert.That(started).IsGreaterThan(0);
        await Assert.That(caused).IsGreaterThan(0);
    }

    // every section's cadence deceiving where it plays its pattern twice or more, and sections looping half the time
    private static readonly Genre Deceiving = TestCorpus.Always(GenreChoices.DeceptiveCadence, "sections");
    private static readonly Genre DeceivingLoops = GenrePresets.Checked(new(ImmutableDictionary<string, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>>.Empty
        .Add(GenreChoices.Loop.Name, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>.Empty.Add("sections", new(0.5, 0.5, 0.5)))
        .Add(GenreChoices.DeceptiveCadence.Name, ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>.Empty.Add("sections", new(1, 1, 1)))));

    /// <summary>
    ///     Chords set the song's first section for every appearance that gain or lose its deceptive cadence's pass, cadencing
    ///     home or not, tell it on the set for every appearance the pass comes or goes in: the first's own, a loop's, which plays
    ///     the first's chords, and the closing section's whose loop starts or stops; every other section's cadence as it was.
    ///     Made by construction: a first that deceives set I–IV–V–I, and one that does not I–IV–ii–V, which cadences home, in songs
    ///     whose cadences deceive and whose sections loop half the time.
    /// </summary>
    [Test]
    public async Task ChordsSetTheFirst_TellTheDeceptivePass_WhereverItMoves()
    {
        var (own, loops, closing) = (0, 0, 0);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: DeceivingLoops)))))
        {
            var form = FormOf(song);
            var first = FirstOf(song);
            if (At<HarmonicRhythm>(song, TracePoints.HarmonicRhythm, 0).DrawnCount % 4 != 0)
                continue;
            var key = form.KeyOf(first);
            var given = At<DeceptiveCadence?>(song, TracePoints.DeceptiveCadence, 0) is null ? "1 4 2 5" : "1 4 5 1";
            var set = With(song, new Set(key, Chords, given, null));
            var expected = new HashSet<string>();
            for (var i = 0; i < song.Map.Sections.Length; i++)
            {
                var (was, now) = (At<DeceptiveCadence?>(song, TracePoints.DeceptiveCadence, i) is not null, At<DeceptiveCadence?>(set, TracePoints.DeceptiveCadence, i) is not null);
                if (was == now)
                    continue;
                var id = song.Map.Sections[i].SectionId;
                var flips = LoopsAt(song, i) != LoopsAt(set, i);
                // its own, a loop's, or the closing section's whose loop starts or stops, and none else
                await Assert.That(id == first || LoopsAt(set, i) || flips).IsTrue().Because($"seed {song.Seed}, appearance {i}");
                var whom = id == first ? "it" : $"the {NameOf(song, id)} that {(flips ? "ends the song" : "loops it")}";
                (own, loops, closing) = id == first ? (own + 1, loops, closing) : flips ? (own, loops, closing + 1) : (own, loops + 1, closing);
                expected.Add(now ? $"a deceptive cadence plays {whom} once more, as its chords cadence home"
                    : $"the deceptive cadence no longer plays {whom} once more, as its chords do not cadence home");
            }
            await Assert.That(set.Song.Edits!.Overridden.Where(x => x.What == "note" && x.Choice == Chords && x.Rule.Contains("deceptive")).Select(x => x.Rule)).IsEquivalentTo(expected)
                .Because($"seed {song.Seed}, {given}");
            await ScalesTest.InItsScale(set, $"seed {song.Seed}, its first section set {given}");
        }
        Console.WriteLine($"a deceptive pass moved in {own} appearances of the first section, {loops} of its loops and {closing} of a closing section whose loop moved");
        await Assert.That(own).IsGreaterThan(0);
        await Assert.That(loops).IsGreaterThan(0);
    }

    /// <summary>
    ///     A closing section, which ends the song on its tonic, set "6 4 1 5" ends the song on the tonic all the same: its
    ///     ending's chord the section's home, the bass and the line's last note on the tonic, and every part that plays the chord,
    ///     the chords, the pad, the rhythm part and the bass, on the tonic's triad or the colour the home chord adds as the song
    ///     ends with none set, never the vi its first bar starts on; a counter-line holds a note of its own over it, as with none
    ///     set.
    /// </summary>
    [Test]
    public async Task AClosingSectionStartingOnVi_EndsTheSongOnTheTonic()
    {
        var closed = 0;
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            var last = LastOf(song);
            if (Loops(song, last))
                continue;
            var set = With(song, new Set(FormOf(song).KeyOf(last), Chords, "6 4 1 5", null));
            var ending = set.Map.Ending;
            if (!FormLayers.HasFinalChord(ending.Kind) || HarmoniesOf(set)[^1].Of(SongSets.Chords).Rule is not null)
                continue;
            closed++;
            var because = $"seed {song.Seed}, {ending.Kind}";
            var common = set.Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
            var tonic = common.GetStateTimeline(StateKinds.KeyOffset).GetEffectiveValueAt(ending.Start).Mod(12);
            var scale = ScaleAt(set, set.Map.Sections.Length - 1);
            int[] triad = [..new[] { 0, 2, 4 }.Select(x => (tonic + scale.Offsets[x]).Mod(12))];
            await Assert.That(common.GetEffectiveStateMapAt(ending.Start + 1e-6).GetStateValue(StateKinds.ChordRoot)).IsEqualTo(0).Because(because);
            await Assert.That(set.Notes(set.Track(TrackRole.Bass))[^1].Value.Offset.Mod(12)).IsEqualTo(tonic).Because(because);
            var line = set.Notes(set.Track(Rmg.Tests.Forms.SongEndingTest.LineAtTheEnd(set)));
            await Assert.That(line.Where(n => Math.Abs(n.Position - line[^1].Position) < 1e-6).Any(n => n.Value.Offset.Mod(12) == tonic)).IsTrue().Because(because);
            // the parts that play the chord, on the tonic's triad or the colour the song's home chord adds as it ends with none set;
            // a counter-line holds a note of its own over it, as with none set
            int[] Final(CorpusSong of, TrackRole role) =>
                [..of.Rendered.Tracks.Where(x => x.Role == role).SelectMany(x => x.NoteTimeline).Where(x => x.Position >= of.Swing.Apply(of.Map.Ending.Start) - 1e-6).Select(x => x.Value.Offset.Mod(12))];
            foreach (var role in new[] { TrackRole.Chords, TrackRole.Pad, TrackRole.Rhythm, TrackRole.Bass })
                await Assert.That(Final(set, role).Except(triad).Except(Final(song, role))).IsEmpty().Because($"{because}, {role}");
            await ScalesTest.InItsScale(set, because);
        }
        Console.WriteLine($"{closed} songs set their closing section \"6 4 1 5\" and close on a chord");
        await Assert.That(closed).IsGreaterThan(16);
    }

    /// <summary>
    ///     How far a section's own chords set move the song, set and unset in the same songs, a section of each, neither first
    ///     nor looping, set chords other than it drew: the songs whose other sections' notes move, as lines lead in and out of it;
    ///     and, in songs whose cadences deceive, the appearances whose deceptive cadence, its pass played again, comes or goes,
    ///     each told as a note; its target in <see cref="HarmonyValueReportTest" />.
    /// </summary>
    [Test]
    public async Task ChordsSet_MoveTheOtherSections_AndTheDeceptivePass()
    {
        var (songs, others, gained, lost) = await ChordsMoves(Enumerable.Range(0, 64));
        Console.WriteLine($"of {songs} songs a section's own chords set moved other sections' notes in {others}; its deceptive pass gained in {gained} appearances and lost in {lost}");
        // seen of 64 seeds at offset 0, 128 songs set: the others moved in 74, the pass gained in 2 appearances and lost in 15
        await Assert.That(songs).IsGreaterThan(64);
        await Assert.That(others).IsGreaterThan(songs / 8);
        await Assert.That(gained + lost).IsGreaterThan(0);
    }

    /// <summary>
    ///     How many songs a section's own chords set moves (<see cref="ChordsSet_MoveTheOtherSections_AndTheDeceptivePass" />),
    ///     the plain songs' and those of the seeds in a genre whose cadences deceive, each note of a pass gained or lost checked
    ///     told, and every note of each song set in its chord's scale: the songs set, those whose other sections' notes move, and
    ///     the appearances that gain a deceptive pass and lose one.
    /// </summary>
    internal static async Task<(int Songs, int Others, int Gained, int Lost)> ChordsMoves(IEnumerable<int> seeds)
    {
        var seeded = seeds.ToArray();
        var moves = TestCorpus.Streamed<ChordsMove?>(seeded.Concat(seeded.Select(x => -1 - x)), seed =>
        {
            var song = TestCorpus.Unset(seed >= 0 ? TestCorpus.Get(seed) : TestCorpus.Get(-1 - seed, new SongOverrides(Genre: Deceiving)));
            if (FreeSection(song) is not { } id)
                return null;
            var key = FormOf(song).KeyOf(id);
            var set = With(song, new Set(key, Chords, ChordsOtherThan(DrawnOf(song, id, Chords), song.Seed, id), null));
            // the notes of every other section's appearances, which a section played longer or shorter moves along
            string Others(CorpusSong of) => string.Join(" ", of.Map.Sections.Select((span, i) => (span, i)).Where(x => x.span.SectionId != id).Select(x =>
                string.Join(",", of.Song.Notes!.Where(n => of.Song.TrackDefinitions[n.Key] is PitchInstrumentTrack).SelectMany(n => n.Value)
                    .Where(n => x.span.IsWithin(n.Position)).Select(n => $"{n.Position - x.span.Start:F3}:{string.Join("+", n.Value.Pitches)}"))));
            var (gained, lost) = (0, 0);
            for (var i = 0; i < song.Map.Sections.Length; i++)
            {
                if (song.Map.Sections[i].SectionId != id)
                    continue;
                var (was, now) = (At<DeceptiveCadence?>(song, TracePoints.DeceptiveCadence, i) is not null, At<DeceptiveCadence?>(set, TracePoints.DeceptiveCadence, i) is not null);
                (gained, lost) = (gained + (now && !was ? 1 : 0), lost + (was && !now ? 1 : 0));
            }
            var notes = set.Song.Edits!.Overridden.Where(x => x.What == "note" && x.Choice == Chords && x.Rule.Contains("deceptive")).Select(x => x.Rule).ToHashSet();
            string? wrong = notes.SetEquals(new[]
            {
                gained > 0 ? "a deceptive cadence plays it once more, as its chords cadence home" : null,
                lost > 0 ? "the deceptive cadence no longer plays it once more, as its chords do not cadence home" : null
            }.OfType<string>()) ? null : $"seed {song.Seed}: told {string.Join("; ", notes)}, gained {gained}, lost {lost}";
            return new ChordsMove(set, Others(set) == Others(song) ? 0 : 1, gained, lost, wrong);
        });
        var (songs, others, gainedAll, lostAll) = (0, 0, 0, 0);
        foreach (var move in moves.OfType<ChordsMove>())
        {
            if (move.Wrong is { } failed)
                throw new InvalidOperationException(failed);
            await ScalesTest.InItsScale(move.Set, $"seed {move.Set.Seed}, a section set its own chords");
            (songs, others, gainedAll, lostAll) = (songs + 1, others + move.Others, gainedAll + move.Gained, lostAll + move.Lost);
        }
        return (songs, others, gainedAll, lostAll);
    }

    // a song set its own chords, whether its other sections' notes moved, the deceptive passes its section gained and lost, and what was told wrong of them
    private sealed record ChordsMove(CorpusSong Set, int Others, int Gained, int Lost, string? Wrong);

    /// <summary>
    ///     A template set the song's first section for every appearance that moves its own or its loops' deceptive cadence tells
    ///     it on the set, as chords set do, a loop playing the first's harmony as it is set; in songs whose cadences deceive and
    ///     whose sections loop half the time, the first set a template by the song.
    /// </summary>
    [Test]
    public async Task ATemplateSetTheFirst_TellsItsLoopsDeceptivePass()
    {
        var told = 0;
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: DeceivingLoops)))))
        {
            var form = FormOf(song);
            var first = FirstOf(song);
            var template = Rmg.Core.Composition.Progressions.Templates[song.Seed % Rmg.Core.Composition.Progressions.Templates.Length].Name;
            var set = With(song, new Set(form.KeyOf(first), Progression, template, null));
            var expected = new HashSet<string>();
            for (var i = 0; i < song.Map.Sections.Length; i++)
            {
                var (was, now) = (At<DeceptiveCadence?>(song, TracePoints.DeceptiveCadence, i) is not null, At<DeceptiveCadence?>(set, TracePoints.DeceptiveCadence, i) is not null);
                if (was == now)
                    continue;
                var id = song.Map.Sections[i].SectionId;
                await Assert.That(id == first || LoopsAt(set, i)).IsTrue().Because($"seed {song.Seed}, appearance {i}");
                var whom = id == first ? "it" : $"the {NameOf(song, id)} that loops it";
                expected.Add(now ? $"a deceptive cadence plays {whom} once more, as its chords cadence home"
                    : $"the deceptive cadence no longer plays {whom} once more, as its chords do not cadence home");
            }
            told += expected.Count;
            await Assert.That(set.Song.Edits!.Overridden.Where(x => x.What == "note" && x.Choice == Progression && x.Rule.Contains("deceptive")).Select(x => x.Rule)).IsEquivalentTo(expected)
                .Because($"seed {song.Seed}, {template}");
            await ScalesTest.InItsScale(set, $"seed {song.Seed}, its first section set {template}");
        }
        Console.WriteLine($"{told} deceptive passes told of a template set the first section");
        await Assert.That(told).IsGreaterThan(0);
    }
}
