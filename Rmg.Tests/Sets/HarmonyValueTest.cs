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
    private static SectionValueTrace ValueAt(CorpusSong song, int index) =>
        song.EntriesAt(TracePoints.SectionValue, index).Select(x => (SectionValueTrace)x.Value!).Single(x => x.Choice == Mode);

    /// <summary>The mode a section drew, as the section itself records it.</summary>
    private static string DrawnOf(CorpusSong song, int id) =>
        song.Trace.Where(x => x.Point == TracePoints.SectionValue && x.Section == id).Select(x => (SectionValueTrace)x.Value!).Single(x => x.Choice == Mode).Drawn.Option!;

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

    private static Overridden[] ReportedOf(CorpusSong song, SectionKey key) =>
        [..song.Song.Edits!.Overridden.Where(x => x.What == "set" && x.Choice == Mode && x.Section == key.Value && x.Appearance is null)];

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
    ///     Every section set the mode it drew, what it plays with nothing set, for every appearance, plays the song as it was,
    ///     note for note, and is never told played otherwise, a loop's, drawn its first's, and the first's among them; and the
    ///     last appearance set it alone, made as a variant of its section, plays as the same variant made by a set that changes
    ///     nothing, its bass's speed at what it inherits.
    /// </summary>
    [Test]
    public async Task AModeSetAtTheDrawn_PlaysTheSongAsItWas()
    {
        var loops = 0;
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset).Concat(LoopingSongs(16)))
        {
            var form = FormOf(song);
            loops += PlayedOf(song).Count(id => Loops(song, id));
            var set = With(song, [..PlayedOf(song).Select(id => new Set(form.KeyOf(id), Mode, DrawnOf(song, id), null))]);
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(set.Song.Edits!.Overridden.Where(x => x.Choice == Mode)).IsEmpty().Because($"seed {song.Seed}");
            var at = song.Map.Sections.Length - 1;
            var (id, appearance) = (song.Map.Sections[at].SectionId, AppearanceOf(song, at));
            var own = With(song, new Set(form.KeyOf(id), Mode, DrawnOf(song, id), null) { Appearance = appearance });
            var inherited = (ImmutableDictionary<string, ImmutableDictionary<string, double>>)song.Trace.Single(x => x.Point == TracePoints.PartRhythms).Value!;
            var bass = GenreChoices.Rhythms[RhythmPart.Bass].Name;
            var nothing = With(song, new Set(form.KeyOf(id), bass, "speed", inherited[bass]["speed"]) { Appearance = appearance });
            await Assert.That(own.Variants.Contains(at) && nothing.Variants.Contains(at)).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(Midi(own).SequenceEqual(Midi(nothing))).IsTrue().Because($"seed {song.Seed}, its last appearance alone");
        }
        Console.WriteLine($"{loops} loops set the mode they drew");
        await Assert.That(loops).IsGreaterThan(0);
    }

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
}
