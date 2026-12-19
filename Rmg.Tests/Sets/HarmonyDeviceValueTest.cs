using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;
using Rmg.Tests.Scales;
using static Rmg.Tests.Sets.DrumDeviceValueTest;
using static Rmg.Tests.Sets.LineDeviceValueTest;

namespace Rmg.Tests.Sets;

/// <summary>
///     A device of a section's harmony set (<see cref="SongSets.HarmonyDevices" />): its turnaround, its vamp on its home, its
///     planing and its deceptive cadence, as the editor sets them, drawn with its harmony (<see cref="HarmonySets" />), and
///     the record of what it drew and played and the rule that played a set otherwise (<see cref="SectionValueTrace" />).
///     Each song starts as no set has it (<see cref="TestCorpus.Unset" />), an edited corpus's own left out; each rule's case
///     made by the genre, the form or another set given, never found among songs.
/// </summary>
public sealed class HarmonyDeviceValueTest
{
    /// <summary>Every device of the harmony, each a switch of one option.</summary>
    internal static readonly Settable[] Entries = [..SongSets.HarmonyDevices];

    /// <summary>What a section drew and played of a device of its harmony, as the section itself records it.</summary>
    internal static SectionValueTrace HarmonyOf(CorpusSong song, int id, Settable entry) => ValueOf(song, id, entry, entry.Options[0]);

    /// <summary>A genre whose sections turn around and deceive half the time, vamp and plane a quarter of it, the songs' own everywhere else.</summary>
    internal static readonly Genre HarmonyHalves = GenreOf((GenreChoices.Turnaround, "sections", 0.5), (GenreChoices.Vamp, "sections", 0.25), (GenreChoices.Planing, "sections", 0.25),
        (GenreChoices.DeceptiveCadence, "sections", 0.5));

    // the corpus's songs and songs playing every device of the harmony often
    internal static IEnumerable<CorpusSong> Mixed(int corpus, int halves) => TestCorpus.Stream(corpus).Select(TestCorpus.Unset).Concat(SongsOf(HarmonyHalves, null, halves));

    private static T At<T>(CorpusSong song, string point, int index) => (T)song.EntryAt(point, index)!.Value!;

    /// <summary>Whether an appearance's harmony, as traced, plays a device: a turnaround that changes a chord, neither vamping nor planing, a vamp, planing, a deceptive cadence.</summary>
    internal static bool Traced(CorpusSong song, int index, Settable entry)
    {
        var vamps = At<bool>(song, TracePoints.Vamp, index);
        var planes = song.EntryAt(TracePoints.Planing, index)!.Value is not null;
        return entry.Name switch
        {
            "turnaround" => At<(bool Turns, bool Changes)>(song, TracePoints.Turnaround, index).Changes && !vamps && !planes,
            "vamp" => vamps,
            "planing" => planes,
            "deceptiveCadence" => song.EntryAt(TracePoints.DeceptiveCadence, index)!.Value is not null,
            _ => throw new ArgumentOutOfRangeException(nameof(entry), entry.Name, null)
        };
    }

    /// <summary>The song's lean of its sections' plays, as it was given or reckoned.</summary>
    private static double LeanOf(CorpusSong song) => (((double Lean, bool HasTarget))song.Trace.Single(x => x.Point == TracePoints.PlaysLean).Value!).Lean;

    /// <summary>
    ///     Every section set every device of its harmony at what it drew, what it plays with nothing set, for every appearance,
    ///     and each appearance made as a variant of its own at what it drew itself where that is otherwise, plays the song as it
    ///     was, note for note, and is never told played otherwise: in the corpus's songs and in songs whose
    ///     sections play the devices often.
    /// </summary>
    [Test]
    public async Task ADeviceSetAtTheDrawn_PlaysTheSongAsItWas()
    {
        var on = 0;
        foreach (var song in Mixed(48, 16))
        {
            var form = FormOf(song);
            Set[] sets =
            [
                ..PlayedOf(song).SelectMany(id => Entries.Select(x => DeviceSet(form.KeyOf(id), x, HarmonyOf(song, id, x).Drawn.Value!.Value))),
                // and each variant, an edited song's take's, at what it drew itself where that is otherwise
                ..song.Variants.Order().SelectMany(i => Entries.Where(x => DeviceAt(song, i, x).Drawn != HarmonyOf(song, song.Map.Sections[i].SectionId, x).Drawn)
                    .Select(x => DeviceSet(form.KeyOf(song.Map.Sections[i].SectionId), x, DeviceAt(song, i, x).Drawn.Value!.Value, i, song)))
            ];
            on += PlayedOf(song).Sum(id => Entries.Count(x => HarmonyOf(song, id, x).Drawn.Value == 1));
            var set = With(song, sets);
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(set.Song.Edits!.Overridden.Where(x => Entries.Any(e => e.Name == x.Choice))).IsEmpty().Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{on} devices set on as drawn");
        await Assert.That(on).IsGreaterThan(16);
    }

    /// <summary>
    ///     A section, neither the first nor a loop, set every device of its harmony otherwise than it drew plays each as set or by
    ///     a rule its record names, told where it does; its traced harmony plays what its record plays; and every other section
    ///     draws and plays as it did: in the corpus's songs and in songs whose sections play the devices often.
    /// </summary>
    [Test]
    public async Task EveryDeviceSetOtherwise_PlaysAsSet_OrByItsRecordedRule()
    {
        var (songs, sets, ruled) = (0, 0, 0);
        var rules = new Dictionary<(string, StageRule), int>();
        foreach (var song in Mixed(48, 16))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var key = FormOf(song).KeyOf(id);
            var given = Entries.ToDictionary(x => x, x => OtherThan(HarmonyOf(song, id, x)));
            var set = With(song, [..given.Select(x => DeviceSet(key, x.Key, x.Value))]);
            foreach (var entry in Entries)
            {
                var times = 0;
                foreach (var index in AppearancesOf(song, id))
                {
                    var because = $"seed {song.Seed}, {entry.Name} at {index}";
                    var played = DeviceAt(set, index, entry);
                    await Assert.That(played.Used.Value == given[entry] ? played.Rule is null : played.Rule is not null).IsTrue().Because(because);
                    await Assert.That(Traced(set, index, entry)).IsEqualTo(played.Used.Value == 1).Because(because);
                    if (played.Rule is { } rule)
                    {
                        times++;
                        rules[(entry.Name, rule)] = rules.GetValueOrDefault((entry.Name, rule)) + 1;
                    }
                }
                sets++;
                ruled += times > 0 ? 1 : 0;
                await Assert.That(Told(set, key, entry, entry.Options[0]).Length).IsEqualTo(times > 0 ? 1 : 0).Because($"seed {song.Seed}, {entry.Name}");
            }
            foreach (var other in PlayedOf(song).Where(x => x != id))
            foreach (var entry in Entries)
                await Assert.That(HarmonyOf(set, other, entry)).IsEqualTo(HarmonyOf(song, other, entry)).Because($"seed {song.Seed}, section {other}");
        }
        Console.WriteLine($"{songs} songs set a section every device of its harmony otherwise: {sets} sets, {ruled} played otherwise by a rule "
                          + $"({string.Join(", ", rules.OrderBy(x => x.Key).Select(x => $"{x.Key.Item1} {x.Key.Item2} {x.Value}"))})");
        await Assert.That(songs).IsGreaterThan(48);
    }

    // whether a section loops the song's first's harmony, as it is made
    private static bool Loops(CorpusSong song, int id) => (bool)song.Trace.First(x => x.Point == TracePoints.Loop && x.Section == id).Value!;

    /// <summary>
    ///     A loop plays the song's first section's harmony, its devices the first's whatever it is set, as drawn its first's as
    ///     drawn, the rule recorded and told where the set differs, and offered off by it before any is set; its deceptive
    ///     cadence the first's where it plays its pattern twice or more, its own single pass keeping it out else: each song's
    ///     chorus looping its verse.
    /// </summary>
    [Test]
    public async Task ALoop_PlaysItsSourcesHarmonyDevices()
    {
        var loops = 0;
        foreach (var song in SongsOf(Looping, null, 24, form: VerseChorus))
        {
            var (first, id) = (0, 1);
            await Assert.That(Loops(song, id)).IsTrue().Because($"seed {song.Seed}");
            loops++;
            var index = AppearancesOf(song, id)[0];
            var key = FormOf(song).KeyOf(id);
            var offers = song.Song.Offers!.Appearances[index].Options;
            foreach (var entry in Entries.Where(x => x != SongSets.DeceptiveCadence))
            {
                var drawn = HarmonyOf(song, id, entry);
                await Assert.That(offers.Where(x => x.Choice == entry.Name)).IsEquivalentTo([
                    new SetOffer(entry.Name, entry.Options[0], null, "follows the section it loops: set the first section's", "follows the loop") { Value = 1 - drawn.Used.Value }
                ]).Because($"seed {song.Seed}, {entry.Name}");
            }
            var given = Entries.ToDictionary(x => x, x => OtherThan(HarmonyOf(song, id, x)));
            var set = With(song, [..given.Select(x => DeviceSet(key, x.Key, x.Value))]);
            foreach (var entry in Entries)
            {
                var (value, source) = (HarmonyOf(set, id, entry), HarmonyOf(set, first, entry));
                var because = $"seed {song.Seed}, {entry.Name}";
                if (entry == SongSets.DeceptiveCadence)
                {
                    await Assert.That(value.Rule is null or StageRule.Loop or StageRule.Requires).IsTrue().Because(because);
                    await Assert.That(value.Used.Value == given[entry] ? value.Rule is null : value.Rule is not null).IsTrue().Because(because);
                    continue;
                }
                await Assert.That((value.Used, value.Drawn, value.Rule)).IsEqualTo((source.Used, source.Drawn, StageRule.Loop)).Because(because);
                await Assert.That(Told(set, key, entry, entry.Options[0]).Select(x => x.Rule)).IsEquivalentTo(["follows the section it loops: set the first section's"]).Because(because);
            }
        }
        Console.WriteLine($"{loops} songs set a loop's harmony's devices");
        await Assert.That(loops).IsEqualTo(24);
    }

    /// <summary>A genre whose every section but the first loops the first, as <see cref="LineDeviceValueTest.Looping" />, and whose every cadence deceives.</summary>
    private static readonly Genre DeceivingLoops = GenrePresets.Checked(Looping with
    {
        Choices = Looping.Choices.Add(GenreChoices.DeceptiveCadence.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("sections", new ByConvention(1, 1, 1)))
    });

    /// <summary>
    ///     A loop whose source's harmony deceives, set no deceptive cadence and one pass, plays none as set, no rule recorded nor
    ///     told: each song's chorus looping its verse, the verse set its own chords I–IV–I–V, which cadence home, the chorus one
    ///     pass of its pattern.
    /// </summary>
    [Test]
    public async Task ALoopSetNoDeceptiveCadence_InOnePass_PlaysAsSet_ByNoRule()
    {
        var (loops, deceiving) = (0, 0);
        foreach (var song in SongsOf(DeceivingLoops, null, 24, form: VerseChorus))
        {
            var form = FormOf(song);
            var set = With(song, new Set(form.KeyOf(0), SongSets.Chords.Name, "1 4 1 5", null), new Set(form.KeyOf(1), SongSets.Length.Name, SectionLength.NameOf(1), null),
                DeviceSet(form.KeyOf(1), SongSets.DeceptiveCadence, 0));
            await Assert.That(Loops(set, 1)).IsTrue().Because($"seed {song.Seed}");
            loops++;
            var value = HarmonyOf(set, 1, SongSets.DeceptiveCadence);
            await Assert.That((value.Used.Value, value.Rule)).IsEqualTo((0.0, (StageRule?)null)).Because($"seed {song.Seed}");
            await Assert.That(Told(set, FormOf(song).KeyOf(1), SongSets.DeceptiveCadence, "deceptive")).IsEmpty().Because($"seed {song.Seed}");
            // its source's harmony deceiving, as the verse plays it where it plays twice or more
            deceiving += AppearancesOf(set, 0).Any(i => set.EntryAt(TracePoints.DeceptiveCadence, i)!.Value is not null) ? 1 : 0;
        }
        Console.WriteLine($"{loops} loops set no deceptive cadence in one pass, {deceiving} of their sources deceiving");
        await Assert.That(loops).IsEqualTo(24);
        // seen 11 at offset 0 and 10 at 20806000000, the verse playing once in the others
        await Assert.That(deceiving).IsGreaterThan(4);
    }

    /// <summary>
    ///     A vamp holds its one chord: a turnaround, a deceptive cadence and planing, which it leaves nothing to slide, set on
    ///     play none by its rule; each offered off before it is set, recorded and told: in songs whose every
    ///     section vamps.
    /// </summary>
    [Test]
    public async Task AVamp_HoldsTheTurnaroundTheCadenceAndPlaning()
    {
        var songs = 0;
        var cases = new (Settable Entry, StageRule Rule, string Words, string Short)[]
        {
            (SongSets.Turnaround, StageRule.Vamp, "the section vamps on its home, holding one chord", "a vamp"),
            (SongSets.Planing, StageRule.Vamp, "the section vamps on its home: one chord, nothing to slide", "a vamp"),
            (SongSets.DeceptiveCadence, StageRule.Vamp, "the section vamps on its home, holding one chord", "a vamp")
        };
        foreach (var song in SongsOf(TestCorpus.Always(GenreChoices.Vamp, "sections"), null, 24))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var key = FormOf(song).KeyOf(id);
            await Assert.That(HarmonyOf(song, id, SongSets.Vamp).Used.Value).IsEqualTo(1).Because($"seed {song.Seed}");
            var index = AppearancesOf(song, id)[0];
            var offers = song.Song.Offers!.Appearances[index].Options;
            foreach (var (entry, rule, words, @short) in cases)
                await Assert.That(offers.Where(x => x.Choice == entry.Name && x.Value == 1)).IsEquivalentTo([new SetOffer(entry.Name, entry.Options[0], null, words, @short) { Value = 1 }])
                    .Because($"seed {song.Seed}, {entry.Name}");
            var set = With(song, [..cases.Select(x => DeviceSet(key, x.Entry, 1))]);
            foreach (var (entry, rule, words, _) in cases)
            {
                await Assert.That(HarmonyOf(set, id, entry) is { Used.Value: 0 } value && value.Rule == rule).IsTrue().Because($"seed {song.Seed}, {entry.Name}");
                await Assert.That(Told(set, key, entry, entry.Options[0]).Select(x => x.Rule)).IsEquivalentTo([words]).Because($"seed {song.Seed}, {entry.Name}");
            }
        }
        await Assert.That(songs).IsGreaterThan(16);
    }

    /// <summary>
    ///     Planing holds every chord to the home chord's shape: a turnaround and a deceptive cadence set on play none by its rule,
    ///     recorded and told: in songs whose every section planes, a section that does.
    /// </summary>
    [Test]
    public async Task Planing_HoldsTheTurnaroundAndTheCadence()
    {
        var songs = 0;
        foreach (var song in SongsOf(TestCorpus.Always(GenreChoices.Planing, "sections"), null, 24))
        {
            if (FreeSection(song, id => HarmonyOf(song, id, SongSets.Planing).Used.Value == 1) is not { } id)
                continue;
            songs++;
            var key = FormOf(song).KeyOf(id);
            var set = With(song, DeviceSet(key, SongSets.Turnaround, 1), DeviceSet(key, SongSets.DeceptiveCadence, 1));
            foreach (var entry in new[] { SongSets.Turnaround, SongSets.DeceptiveCadence })
            {
                await Assert.That(HarmonyOf(set, id, entry) is { Used.Value: 0, Rule: StageRule.Planing }).IsTrue().Because($"seed {song.Seed}, {entry.Name}");
                await Assert.That(Told(set, key, entry, entry.Options[0]).Select(x => x.Rule)).IsEquivalentTo(["the section planes: every chord takes the home chord's shape"])
                    .Because($"seed {song.Seed}, {entry.Name}");
            }
        }
        await Assert.That(songs).IsGreaterThan(16);
    }

    /// <summary>A genre of every section's pattern one phrase of four bars, passing no chords, and the songs' own else.</summary>
    private static readonly Genre OnePhrase = GenrePresets.Checked(new(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>>.Empty
        .Add(GenreChoices.Phrases.Name, ImmutableDictionary<string, ByConvention>.Empty.Add(GenreChoices.PhrasesName(1), new ByConvention(1, 1, 1)))
        .Add(GenreChoices.PhraseBars.Name, ImmutableDictionary<string, ByConvention>.Empty.Add(PhraseLengths.NameOf(4), new ByConvention(1, 1, 1)))
        .Add(GenreChoices.PassingChords.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("chords", new ByConvention(0, 0, 0)))));

    // a section's harmony held to move: no vamp and no planing set
    private static Set[] Moving(SectionKey key) => [DeviceSet(key, SongSets.Vamp, 0), DeviceSet(key, SongSets.Planing, 0)];

    /// <summary>
    ///     A deceptive cadence set on where its section plays its pattern once, its length set to one pass of a one-phrase
    ///     pattern, plays none by its condition, recorded and told so; and where it plays twice but its chords never leave home,
    ///     its own chords set I alone, its turnaround off, plays none by its condition, told of its chords.
    /// </summary>
    [Test]
    public async Task ADeceptiveCadence_NeedsTwoPassesAndACadenceHome()
    {
        var songs = 0;
        foreach (var song in SongsOf(OnePhrase, null, 24))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var key = FormOf(song).KeyOf(id);
            var once = With(song, [..Moving(key), new Set(key, SongSets.Length.Name, SectionLength.NameOf(1), null), DeviceSet(key, SongSets.DeceptiveCadence, 1)]);
            await Assert.That(HarmonyOf(once, id, SongSets.DeceptiveCadence) is { Used.Value: 0, Rule: StageRule.Requires }).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(Told(once, key, SongSets.DeceptiveCadence, "deceptive").Select(x => x.Rule)).IsEquivalentTo(["it plays its pattern once: a deceptive cadence needs a pass to play again"])
                .Because($"seed {song.Seed}");
            var home = With(song, [..Moving(key), new Set(key, SongSets.Length.Name, SectionLength.NameOf(2), null), new Set(key, SongSets.Chords.Name, "1", null),
                DeviceSet(key, SongSets.Turnaround, 0), DeviceSet(key, SongSets.DeceptiveCadence, 1)]);
            await Assert.That(HarmonyOf(home, id, SongSets.DeceptiveCadence) is { Used.Value: 0, Rule: StageRule.Requires }).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(Told(home, key, SongSets.DeceptiveCadence, "deceptive").Select(x => x.Rule))
                .IsEquivalentTo(["its chords do not cadence home, from the home chord to the fifth, with a sixth to turn to"]).Because($"seed {song.Seed}");
        }
        await Assert.That(songs).IsGreaterThan(16);
    }

    /// <summary>
    ///     A turnaround set on where the pattern's last bar is on the fifth already, its own chords set I–V a bar each, plays none
    ///     by its condition, recorded and told so, its chords as they were.
    /// </summary>
    [Test]
    public async Task ATurnaround_NeedsALastBarToTurn()
    {
        var songs = 0;
        foreach (var song in SongsOf(OnePhrase, null, 24))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var key = FormOf(song).KeyOf(id);
            Set[] chords = [..Moving(key), new Set(key, SongSets.HarmonicRhythm.Name, HarmonicRhythm.NameOf(1), null), new Set(key, SongSets.Chords.Name, "1 5", null)];
            var set = With(song, [..chords, DeviceSet(key, SongSets.Turnaround, 1)]);
            await Assert.That(HarmonyOf(set, id, SongSets.Turnaround) is { Used.Value: 0, Rule: StageRule.Requires }).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(Told(set, key, SongSets.Turnaround, "turnaround").Select(x => x.Rule)).IsEquivalentTo(["its last bar turns on the fifth already"]).Because($"seed {song.Seed}");
            var index = AppearancesOf(song, id)[0];
            await Assert.That(At<ImmutableArray<int>>(set, TracePoints.Progression, index))
                .IsEquivalentTo(At<ImmutableArray<int>>(With(song, [..chords, DeviceSet(key, SongSets.Turnaround, 0)]), TracePoints.Progression, index), CollectionOrdering.Matching)
                .Because($"seed {song.Seed}");
        }
        await Assert.That(songs).IsGreaterThan(16);
    }

    /// <summary>
    ///     Planing set on in the song's last section, which ends home, on two chords, its own chords I–V two bars each, plays none
    ///     by its condition, as it would have no slide home between them, recorded and told so: a verse, a chorus and a closing
    ///     bridge.
    /// </summary>
    [Test]
    public async Task Planing_NeedsAChordToSlideHomeBy_InTheLastSection()
    {
        var songs = 0;
        var closing = new GivenForm(new SongStructure([0, 1, 0, 1, 2],
            ImmutableDictionary<int, SectionRole>.Empty.Add(0, SectionRole.Verse).Add(1, SectionRole.Chorus).Add(2, SectionRole.Bridge)));
        foreach (var song in SongsOf(OnePhrase, null, 24, form: closing))
        {
            songs++;
            var key = FormOf(song).KeyOf(2);
            var set = With(song, DeviceSet(key, SongSets.Vamp, 0), new Set(key, SongSets.HarmonicRhythm.Name, HarmonicRhythm.NameOf(2), null), new Set(key, SongSets.Chords.Name, "1 5", null),
                DeviceSet(key, SongSets.Planing, 1));
            await Assert.That(HarmonyOf(set, 2, SongSets.Planing) is { Used.Value: 0, Rule: StageRule.Requires }).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(Told(set, key, SongSets.Planing, "planing").Select(x => x.Rule)).IsEquivalentTo(["the song ends here on two chords, with no slide home between them"])
                .Because($"seed {song.Seed}");
        }
        await Assert.That(songs).IsEqualTo(24);
    }

    /// <summary>
    ///     A deceptive cadence set on in a section, neither first nor looping, that drew none leaves every other section's plays,
    ///     deceptive cadence and length as they were and the song's lean of its plays, as that is reckoned by every section's
    ///     cadence as drawn with none set; its own section a pass longer where its chords cadence home, told so: in songs given
    ///     their plays' lean, and given a length and none.
    /// </summary>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ADeceptiveCadenceSet_LeavesTheOtherSectionsPasses_ItsOwnAPassLonger(bool leanGiven)
    {
        var (songs, longer) = (0, 0);
        var overrides = leanGiven ? new SongOverrides(PlaysLean: 0.25) : new SongOverrides(Length: 150);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Unset(TestCorpus.Get(seed, overrides))))
        {
            if (FreeSection(song, id => HarmonyOf(song, id, SongSets.DeceptiveCadence).Drawn.Value == 0) is not { } id)
                continue;
            songs++;
            var key = FormOf(song).KeyOf(id);
            var set = With(song, DeviceSet(key, SongSets.DeceptiveCadence, 1));
            await Assert.That(LeanOf(set)).IsEqualTo(LeanOf(song)).Because($"seed {song.Seed}");
            var gained = false;
            for (var i = 0; i < song.Map.Sections.Length; i++)
            {
                var because = $"seed {song.Seed}, appearance {i}";
                var (before, after) = (At<DeceptiveCadence?>(song, TracePoints.DeceptiveCadence, i), At<DeceptiveCadence?>(set, TracePoints.DeceptiveCadence, i));
                if (song.Map.Sections[i].SectionId == id)
                {
                    await Assert.That(before).IsNull().Because(because);
                    await Assert.That(after is not null).IsEqualTo(DeviceAt(set, i, SongSets.DeceptiveCadence).Used.Value == 1).Because(because);
                    await Assert.That(set.Map.Sections[i].BarCount - song.Map.Sections[i].BarCount).IsEqualTo(after is null ? 0 : song.Map.Sections[i].Meter.PatternBarCount).Because(because);
                    gained |= after is not null;
                    continue;
                }
                await Assert.That(At<int>(set, TracePoints.SectionLength, i)).IsEqualTo(At<int>(song, TracePoints.SectionLength, i)).Because(because);
                await Assert.That(after).IsEqualTo(before).Because(because);
                await Assert.That(set.Map.Sections[i].End - set.Map.Sections[i].Start).IsEqualTo(song.Map.Sections[i].End - song.Map.Sections[i].Start).Because(because);
            }
            longer += gained ? 1 : 0;
            string[] notes = [..set.Song.Edits!.Overridden.Where(x => x.What == "note" && x.Choice == SongSets.DeceptiveCadence.Name).Select(x => x.Rule)];
            string[] told = gained ? ["the deceptive cadence plays it once more, a pass longer than drawn"] : [];
            await Assert.That(notes).IsEquivalentTo(told).Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{songs} songs set a section's deceptive cadence on, {longer} a pass longer");
        await Assert.That(songs).IsGreaterThan(32);
        await Assert.That(longer).IsGreaterThan(0);
    }

    /// <summary>
    ///     Every pitched note stays in its section's scale and the key with every device of a section's harmony set on, a vamp
    ///     holding the others, and with a turnaround and a deceptive cadence on, no vamp nor planing: a section of each of 64
    ///     songs, neither first nor looping.
    /// </summary>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task EveryPitchedNote_IsInItsScale_WithTheDevicesSet(bool all)
    {
        var songs = 0;
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var key = FormOf(song).KeyOf(id);
            var set = With(song, all ? [..Entries.Select(x => DeviceSet(key, x, 1))]
                : [..Moving(key), DeviceSet(key, SongSets.Turnaround, 1), DeviceSet(key, SongSets.DeceptiveCadence, 1)]);
            await ScalesTest.InItsScale(set, $"seed {song.Seed}, section {id} set {(all ? "every device" : "a turnaround and a deceptive cadence")}");
        }
        await Assert.That(songs).IsGreaterThan(48);
    }

    /// <summary>A device of the harmony set one appearance makes it a variant of its section, playing the set, every other appearance's devices as they were.</summary>
    [Test]
    public async Task AnAppearancesOwnDevice_MakesItAVariant_TheOthersAsTheyWere()
    {
        var songs = 0;
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            var spans = song.Map.Sections;
            if (FreeSection(song, id => spans.Count(x => x.SectionId == id) > 1) is not { } id)
                continue;
            songs++;
            var at = AppearancesOf(song, id)[^1];
            var drawn = DeviceAt(song, at, SongSets.Vamp);
            var set = With(song, DeviceSet(FormOf(song).KeyOf(id), SongSets.Vamp, OtherThan(drawn), at, song));
            await Assert.That(set.Variants).IsEquivalentTo(song.Variants.Add(at)).Because($"seed {song.Seed}");
            await Assert.That(DeviceAt(set, at, SongSets.Vamp).Used.Value).IsEqualTo(OtherThan(drawn)).Because($"seed {song.Seed}");
            await Assert.That(Traced(set, at, SongSets.Vamp)).IsEqualTo(OtherThan(drawn) == 1).Because($"seed {song.Seed}");
            for (var i = 0; i < spans.Length; i++)
                if (i != at)
                    foreach (var entry in Entries)
                        await Assert.That(DeviceAt(set, i, entry)).IsEqualTo(DeviceAt(song, i, entry)).Because($"seed {song.Seed}, appearance {i}");
        }
        Console.WriteLine($"{songs} songs set one appearance's vamp");
        await Assert.That(songs).IsGreaterThan(16);
    }

    /// <summary>
    ///     A value set drawn of every device of the harmony, among the others, over many draws: each on and off, a value the song
    ///     checks; and a value between refused.
    /// </summary>
    [Test]
    public async Task DrawSet_DrawsEveryHarmonyDevice_AndCheckRefusesAValueBetween()
    {
        var form = FormOf(TestCorpus.Get(0));
        var chords = form.SectionIds.Distinct().ToDictionary(x => x, _ => 4);
        Set[] drawn = [..Enumerable.Range(0, 3000).Select(seed => FormEdits.DrawSet(new GenerationContext((ulong)seed), form, chords, SongSets.DrumRoleDevices))];
        foreach (var set in drawn)
            SongSets.Check([set]);
        foreach (var entry in Entries)
            await Assert.That(drawn.Where(x => x.Choice == entry.Name).Select(x => x.Value).Distinct().Count()).IsEqualTo(2).Because(entry.Name);
        await Assert.That(() => SongSets.Check([DeviceSet(form.KeyOf(0), SongSets.Vamp, 0.5)])).Throws<ArgumentException>();
        await Assert.That(() => SongSets.Check([new Set(form.KeyOf(0), SongSets.Vamp.Name, "turnaround", 1)])).Throws<ArgumentException>();
    }
}
