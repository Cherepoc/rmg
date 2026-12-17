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

    /// <summary>The scale an appearance plays, by its place among the song's sections.</summary>
    private static Scale ScaleAt(CorpusSong song, int index) => (Scale)song.EntryAt(TracePoints.SectionScale, index)!.Value!;

    /// <summary>A mode other than one, which the tests set.</summary>
    private static string OtherThan(string mode) => mode == SongSets.NameOfScale(Rmg.Core.Composition.Scales.Phrygian)
        ? SongSets.NameOfScale(Rmg.Core.Composition.Scales.Lydian)
        : SongSets.NameOfScale(Rmg.Core.Composition.Scales.Phrygian);

    /// <summary>The sections the song plays, by their ids, in the order they first play.</summary>
    private static IEnumerable<int> PlayedOf(CorpusSong song) => song.Map.Sections.Select(x => x.SectionId).Distinct();

    // whether a section loops the song's first's lines, as it is made, its first appearance's
    private static bool Loops(CorpusSong song, int id) => song.Trace.Any(x => x.Point == TracePoints.LinesFrom && x.Section == id);

    // whether an appearance loops the song's first's lines, as it plays
    private static bool LoopsAt(CorpusSong song, int index) => song.EntryAt(TracePoints.LinesFrom, index) is not null;

    /// <summary>A section of the song's that is not its first and does not loop, the middle one's where it is such, none where the song has none.</summary>
    private static int? FreeSection(CorpusSong song)
    {
        var form = FormOf(song);
        var free = PlayedOf(song).Where(id => id != form.SectionIds[0] && !Loops(song, id)).ToArray();
        return free.Length == 0 ? null : free.Contains(form.SectionIds[form.SectionIds.Length / 2]) ? form.SectionIds[form.SectionIds.Length / 2] : free[0];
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
    ///     Every section set the value of its harmony it drew, its mode, its progression or its chords' pace, what it plays with
    ///     nothing set, for every appearance, plays the song as it was, note for note, and is never told played otherwise, a
    ///     loop's, drawn its first's, and the first's among them, and in songs whose sections draw templates; and the last
    ///     appearance set it alone, made as a variant of its section, plays as the same variant made by a set that changes
    ///     nothing, its bass's speed at what it inherits.
    /// </summary>
    [Test]
    [Arguments("section.mode")]
    [Arguments("progression")]
    [Arguments("harmonicRhythm")]
    public async Task AHarmonySetAtTheDrawn_PlaysTheSongAsItWas(string choice)
    {
        var loops = 0;
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset).Concat(LoopingSongs(16)).Concat(TemplatedSongs(16)))
        {
            var form = FormOf(song);
            loops += PlayedOf(song).Count(id => Loops(song, id));
            var set = With(song, [..PlayedOf(song).Select(id => new Set(form.KeyOf(id), choice, DrawnOf(song, id, choice), null))]);
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(set.Song.Edits!.Overridden.Where(x => x.Choice == choice)).IsEmpty().Because($"seed {song.Seed}");
            var at = song.Map.Sections.Length - 1;
            var (id, appearance) = (song.Map.Sections[at].SectionId, AppearanceOf(song, at));
            var own = With(song, new Set(form.KeyOf(id), choice, DrawnOf(song, id, choice), null) { Appearance = appearance });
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
            var first = form.SectionIds[0];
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
            var others = PlayedOf(song).Where(id => id != form.SectionIds[0]).ToArray();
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
            var first = form.SectionIds[0];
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
            var repeated = PlayedOf(song).Where(id => id != form.SectionIds[0] && !Loops(song, id) && spans.Count(x => x.SectionId == id) > 1).ToArray();
            if (repeated.Length == 0)
                continue;
            songs++;
            var id = repeated[0];
            var at = Enumerable.Range(0, spans.Length).Last(i => spans[i].SectionId == id);
            var mode = OtherThan(DrawnOf(song, id));
            var set = With(song, new Set(form.KeyOf(id), Mode, mode, null) { Appearance = AppearanceOf(song, at) });
            await Assert.That(set.Variants).IsEquivalentTo([at]).Because($"seed {song.Seed}");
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
            await Assert.That(set.Song.Edits!.Overridden.Where(x => x.Choice == Progression).Select(x => x.Rule).Distinct().Except([VampRule, PlaningRule])).IsEmpty()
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
                await Assert.That(record.Drawn.Option).IsEqualTo(DrawnOf(song, id, Pace)).Because(because);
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
            var first = form.SectionIds[0];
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
}
