using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Sets;

/// <summary>
///     A device of a section's bass, riff or melody set (<see cref="SongSets.LineDevices" />): its bass in octaves, its bass's
///     cycle, its riff's power chords, chugs, drone and hook, its melody's hook and 8ths, and its riff's twin leading, as the
///     editor sets them, and the record of what it drew and played and the rule that played a set otherwise
///     (<see cref="SectionValueTrace" />). Each song starts as no set has it (<see cref="TestCorpus.Unset" />), an edited
///     corpus's own left out; each rule's case made by the song given, never found among songs.
/// </summary>
public sealed class LineDeviceValueTest
{
    /// <summary>Every option of the devices, a switch's each, the bass's cycle by none, as its record names it.</summary>
    internal static readonly (Settable Entry, string? Option)[] Options =
        [..SongSets.LineDevices.SelectMany(e => e.Kind == SetKind.Switch ? e.Options.Select(o => (e, (string?)o)) : [(e, (string?)null)])];

    internal static SongStructure FormOf(CorpusSong song) => (SongStructure)song.Trace.Single(x => x.Point == TracePoints.SongForm).Value!;

    private static ImmutableArray<(int Ordinal, int Copy)> IdentitiesOf(CorpusSong song) =>
        (ImmutableArray<(int Ordinal, int Copy)>)song.Trace.Single(x => x.Point == TracePoints.AppearanceIdentities).Value!;

    /// <summary>An appearance by its place among the song's sections, as a set for it alone names it.</summary>
    internal static Appearance AppearanceOf(CorpusSong song, int index) => new(IdentitiesOf(song)[index].Ordinal, IdentitiesOf(song)[index].Copy);

    /// <summary>What an appearance drew and played of a device, by its place among the song's sections, its own variant's or its section's.</summary>
    internal static SectionValueTrace ValueAt(CorpusSong song, int index, Settable entry, string? option) =>
        song.EntriesAt(TracePoints.SectionValue, index).Select(x => (SectionValueTrace)x.Value!).Single(x => x.Choice == entry.Name && x.Option == option);

    /// <summary>What a section drew and played of a device, as the section itself records it.</summary>
    internal static SectionValueTrace ValueOf(CorpusSong song, int id, Settable entry, string? option) =>
        song.Trace.Where(x => x.Point == TracePoints.SectionValue && x.Section == id).Select(x => (SectionValueTrace)x.Value!).Single(x => x.Choice == entry.Name && x.Option == option);

    /// <summary>A device set a section, or one appearance of it, at a value: a switch's at its option, the cycle by its option.</summary>
    internal static Set SetOf(SectionKey key, Settable entry, string? option, SetValue value) =>
        entry.Kind == SetKind.Pool ? new Set(key, entry.Name, value.Option, null) : new Set(key, entry.Name, option, value.Value);

    /// <summary>A value other than the one given: a switch's the other, the cycle's the next of its options.</summary>
    internal static SetValue Other(Settable entry, string? option, SetValue value) => entry.Kind == SetKind.Pool
        ? new SetValue(entry.Options[(entry.Options.IndexOf(value.Option!) + 1) % entry.Options.Length], null)
        : new SetValue(option, 1 - value.Value);

    /// <summary>The sections the song plays, by their ids, in the order they first play.</summary>
    internal static IEnumerable<int> PlayedOf(CorpusSong song) => song.Map.Sections.Select(x => x.SectionId).Distinct();

    // whether a section loops the song's first's lines, as it is made
    internal static bool Loops(CorpusSong song, int id) => song.Trace.Any(x => x.Point == TracePoints.LinesFrom && x.Section == id);

    // whether a section breaks down, as it is made
    internal static bool BreaksDown(CorpusSong song, int id) => song.Trace.Any(x => x.Point == TracePoints.Breakdown && x.Section == id && (bool)x.Value!);

    /// <summary>A section of the song's that is not its first and does not loop, the middle one's where it is such, none where the song has none.</summary>
    internal static int? FreeSection(CorpusSong song, Func<int, bool>? also = null)
    {
        var free = PlayedOf(song).Where(id => id != song.Map.Sections[0].SectionId && !Loops(song, id) && (also?.Invoke(id) ?? true)).ToArray();
        return free.Length == 0 ? null : free.Contains(song.Map.Sections[song.Map.Sections.Length / 2].SectionId) ? song.Map.Sections[song.Map.Sections.Length / 2].SectionId : free[0];
    }

    /// <summary>The song with sets added to those it was made with.</summary>
    internal static CorpusSong With(CorpusSong song, params Set[] sets) => TestCorpus.Get(song.Seed, song.Overrides with { Sets = [..song.Overrides.Sets ?? [], ..sets] });

    internal static byte[] Midi(CorpusSong song)
    {
        using var stream = new MemoryStream();
        song.Rendered.Write(stream, null);
        return stream.ToArray();
    }

    // what the song reports played otherwise of a device set, a section's for every appearance
    internal static Overridden[] Told(CorpusSong song, SectionKey key, Settable entry, string? option) =>
        [..song.Song.Edits!.Overridden.Where(x => x.What == "set" && x.Choice == entry.Name && x.Section == key.Value && x.Option == (entry.ByOption ? option : null))];

    /// <summary>A genre whose sections play each device half the time, at every end, the songs' own everywhere else.</summary>
    internal static readonly Genre Halves = GenrePresets.Checked(new(new (GenreChoice Choice, string Option)[]
        {
            (GenreChoices.OctaveBass, "sections"), (GenreChoices.AlternatingBass, "sections"), (GenreChoices.AlternatingBass, "boogie"), (GenreChoices.Riff, "powerChords"),
            (GenreChoices.Riff, "chugs"), (GenreChoices.Riff, "drone"), (GenreChoices.Sung, "eighths"), (GenreChoices.Doubling, "twin"), (GenreChoices.Hook, "sections")
        }.GroupBy(x => x.Choice.Name).ToImmutableDictionary(x => x.Key, x => x.ToImmutableDictionary(o => o.Option, _ => new ByConvention(0.5, 0.5, 0.5)))));

    /// <summary>The parts given a song, each in it or left out.</summary>
    internal static ImmutableDictionary<TrackRole, bool> PartsOf(params (TrackRole Part, bool In)[] parts) => parts.ToImmutableDictionary(x => x.Part, x => x.In);

    // a riff and its twin, so that the twin may lead
    internal static readonly ImmutableDictionary<TrackRole, bool> Twinned = PartsOf((TrackRole.Riff, true), (TrackRole.RiffTwin, true), (TrackRole.Bass, true), (TrackRole.Melody, true));

    /// <summary>Songs of a genre and parts given, unset.</summary>
    internal static IEnumerable<CorpusSong> SongsOf(Genre genre, ImmutableDictionary<TrackRole, bool>? parts, int count, int from = 0, GivenForm? form = null) =>
        TestCorpus.Streamed(Enumerable.Range(from, count), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: genre, Parts: parts, Form: form, Intro: form is null ? null : false))));

    /// <summary>The point each device's option is traced at as the section plays it, the cycle's by its boogie.</summary>
    private static readonly ImmutableDictionary<(string, string?), string> Points = new Dictionary<(string, string?), string>
    {
        [(SongSets.OctaveBass.Name, "octaves")] = TracePoints.OctaveBass,
        [(SongSets.Riff.Name, "powerChords")] = TracePoints.RiffPowerChords,
        [(SongSets.Riff.Name, "chugs")] = TracePoints.Chugs,
        [(SongSets.Riff.Name, "drone")] = TracePoints.Drone,
        [(SongSets.Riff.Name, "hook")] = TracePoints.RiffHook,
        [(SongSets.Hook.Name, "hook")] = TracePoints.MelodyHook,
        [(SongSets.Sung.Name, "eighths")] = TracePoints.SungEighths,
        [(SongSets.TwinLead.Name, "twin")] = TracePoints.TwinLead,
        [(SongSets.BassCycle.Name, null)] = TracePoints.Boogie
    }.ToImmutableDictionary();

    /// <summary>Whether an appearance's traced device is what its record has it play: a switch's on, the cycle's a boogie, its root and fifth, or none.</summary>
    private static bool TracedAsPlayed(CorpusSong song, int index, Settable entry, string? option, SetValue used)
    {
        var traced = (bool)song.EntryAt(Points[(entry.Name, option)], index)!.Value!;
        if (entry.Kind == SetKind.Switch)
            return traced == (used.Value == 1);
        var alternates = (bool)song.EntryAt(TracePoints.AlternatingBass, index)!.Value!;
        return traced == (used.Option == "boogie") && (used.Option == "boogie" || alternates == (used.Option == "rootAndFifth"));
    }

    /// <summary>
    ///     Every section set every device at what it drew, what it plays with nothing set, for every appearance, and each
    ///     appearance made as a variant of its own at what it drew itself where that is otherwise, plays the song as it was, note
    ///     for note, and is never told played otherwise; in the corpus's songs and in songs whose sections play every device half
    ///     the time, a riff's twin among their parts.
    /// </summary>
    [Test]
    public async Task ADeviceSetAtTheDrawn_PlaysTheSongAsItWas()
    {
        var on = 0;
        foreach (var song in TestCorpus.Stream(48).Select(TestCorpus.Unset).Concat(SongsOf(Halves, Twinned, 16)))
        {
            var form = FormOf(song);
            Set[] sets =
            [
                ..PlayedOf(song).SelectMany(id => Options.Select(x => SetOf(form.KeyOf(id), x.Entry, x.Option, ValueOf(song, id, x.Entry, x.Option).Drawn))),
                ..song.Variants.Order().SelectMany(i => Options.Where(x => ValueAt(song, i, x.Entry, x.Option).Drawn != ValueOf(song, song.Map.Sections[i].SectionId, x.Entry, x.Option).Drawn)
                    .Select(x => SetOf(form.KeyOf(song.Map.Sections[i].SectionId), x.Entry, x.Option, ValueAt(song, i, x.Entry, x.Option).Drawn) with { Appearance = AppearanceOf(song, i) }))
            ];
            on += PlayedOf(song).Sum(id => Options.Count(x => ValueOf(song, id, x.Entry, x.Option).Drawn is { Value: 1 } or { Option: "rootAndFifth" or "boogie" }));
            var set = With(song, sets);
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(set.Song.Edits!.Overridden.Where(x => x.What == "set" && SongSets.LineDevices.Any(e => e.Name == x.Choice))).IsEmpty().Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{on} devices set on as drawn");
        await Assert.That(on).IsGreaterThan(64);
    }

    /// <summary>
    ///     A section, neither the first nor a loop, set every device otherwise than it drew plays each as set or by a rule its
    ///     record names, told where it does; its traced devices are what its record plays; and every other section draws and
    ///     plays as it did: in the corpus's songs and in songs whose sections play every device half the time.
    /// </summary>
    [Test]
    public async Task EveryDeviceSetOtherwise_PlaysAsSet_OrByItsRecordedRule()
    {
        var (songs, sets, ruled) = (0, 0, 0);
        foreach (var song in TestCorpus.Stream(48).Select(TestCorpus.Unset).Concat(SongsOf(Halves, Twinned, 16)))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var key = FormOf(song).KeyOf(id);
            var given = Options.ToDictionary(x => x, x => SetOf(key, x.Entry, x.Option, Other(x.Entry, x.Option, ValueOf(song, id, x.Entry, x.Option).Drawn)));
            var set = With(song, [..given.Values]);
            foreach (var x in Options)
            {
                var value = new SetValue(given[x].Option, given[x].Value);
                var rules = 0;
                foreach (var index in Enumerable.Range(0, song.Map.Sections.Length).Where(i => song.Map.Sections[i].SectionId == id))
                {
                    var because = $"seed {song.Seed}, {x.Entry.Name} {x.Option} at {index}";
                    var played = ValueAt(set, index, x.Entry, x.Option);
                    await Assert.That(played.Used == value ? played.Rule is null : played.Rule is not null).IsTrue().Because(because);
                    await Assert.That(TracedAsPlayed(set, index, x.Entry, x.Option, played.Used)).IsTrue().Because(because);
                    rules += played.Rule is null ? 0 : 1;
                }
                sets++;
                ruled += rules > 0 ? 1 : 0;
                await Assert.That(Told(set, key, x.Entry, x.Option).Length).IsEqualTo(rules > 0 ? 1 : 0).Because($"seed {song.Seed}, {x.Entry.Name} {x.Option}");
            }
            foreach (var other in PlayedOf(song).Where(x => x != id))
            foreach (var x in Options)
                await Assert.That(ValueOf(set, other, x.Entry, x.Option)).IsEqualTo(ValueOf(song, other, x.Entry, x.Option)).Because($"seed {song.Seed}, section {other}");
        }
        Console.WriteLine($"{songs} songs set a section every device otherwise: {sets} sets, {ruled} played otherwise by a rule");
        await Assert.That(songs).IsGreaterThan(48);
    }

    /// <summary>
    ///     A form of a verse and a chorus, played verse, chorus, verse, chorus, verse, so that the chorus is neither the song's
    ///     first nor its last, the section whose home is the tonic, as the song ends there, the verse.
    /// </summary>
    internal static readonly GivenForm VerseChorus = new(new SongStructure([0, 1, 0, 1, 0],
        ImmutableDictionary<int, SectionRole>.Empty.Add(0, SectionRole.Verse).Add(1, SectionRole.Chorus)));

    /// <summary>
    ///     A genre whose every section but the first loops the first, and whose songs keep their time and give every section a
    ///     pattern of two phrases of four bars, every section in the same meter, as a loop's must be.
    /// </summary>
    internal static readonly Genre Looping = GenrePresets.Checked(new(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>>.Empty
        .Add(GenreChoices.Loop.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("sections", new ByConvention(1, 1, 1)))
        .Add(GenreChoices.TimeChanges.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("songs", new ByConvention(0, 0, 0)))
        .Add(GenreChoices.Phrases.Name, ImmutableDictionary<string, ByConvention>.Empty.Add(GenreChoices.PhrasesName(2), new ByConvention(1, 1, 1)))
        .Add(GenreChoices.PhraseBars.Name, ImmutableDictionary<string, ByConvention>.Empty.Add(PhraseLengths.NameOf(4), new ByConvention(1, 1, 1)))));

    /// <summary>Songs whose chorus loops the verse, the song's first: songs of the genre above in the form above, with no intro.</summary>
    private static IEnumerable<CorpusSong> LoopingChoruses(int count) => SongsOf(Looping, Twinned, count, form: VerseChorus);

    /// <summary>
    ///     A loop plays the song's first section's riff and bass devices, whatever it is set, as drawn its first's as drawn,
    ///     its twin never leading, the rule recorded and told where the set differs: each song's chorus looping its verse.
    /// </summary>
    [Test]
    public async Task ALoop_PlaysItsSourcesDevices()
    {
        var loops = 0;
        (Settable, string?)[] lines = [..Options.Where(x => x.Entry != SongSets.Hook && x.Entry != SongSets.Sung)];
        foreach (var song in LoopingChoruses(24))
        {
            var (first, id) = (0, 1);
            await Assert.That(Loops(song, id)).IsTrue().Because($"seed {song.Seed}");
            loops++;
            var key = FormOf(song).KeyOf(id);
            var given = lines.ToDictionary(x => x, x => SetOf(key, x.Item1, x.Item2, Other(x.Item1, x.Item2, ValueOf(song, id, x.Item1, x.Item2).Drawn)));
            var set = With(song, [..given.Values]);
            foreach (var (entry, option) in lines)
            {
                var value = ValueOf(set, id, entry, option);
                var source = ValueOf(set, first, entry, option);
                var because = $"seed {song.Seed}, {entry.Name} {option}";
                await Assert.That(value.Used).IsEqualTo(entry == SongSets.TwinLead ? new SetValue(option, 0) : source.Used).Because(because);
                await Assert.That(value.Drawn).IsEqualTo(entry == SongSets.TwinLead ? new SetValue(option, 0) : source.Drawn).Because(because);
                await Assert.That(value.Rule).IsEqualTo(StageRule.Loop).Because(because);
                await Assert.That(Told(set, key, entry, option).Select(x => x.Rule))
                    .IsEquivalentTo([entry == SongSets.TwinLead ? "a loop plays the first section's riff, which no twin leads" : "follows the section it loops: set the first section's"]).Because(because);
            }
        }
        Console.WriteLine($"{loops} songs set a loop's devices");
        await Assert.That(loops).IsEqualTo(24);
    }

    /// <summary>
    ///     A device set on the song's first section, every appearance's, reaches the section that loops it, which plays it as
    ///     set and draws the first's as drawn, set nothing of its own: told on the set, and not where the loop sets its own.
    /// </summary>
    [Test]
    public async Task AFirstSectionsDevice_ReachesItsLoop_Told()
    {
        var songs = 0;
        foreach (var song in LoopingChoruses(16))
        {
            songs++;
            var form = FormOf(song);
            var hook = Other(SongSets.Riff, "hook", ValueOf(song, 0, SongSets.Riff, "hook").Drawn);
            var set = With(song, SetOf(form.KeyOf(0), SongSets.Riff, "hook", hook));
            var loop = ValueOf(set, 1, SongSets.Riff, "hook");
            await Assert.That((loop.Used, loop.Drawn)).IsEqualTo((hook, ValueOf(song, 0, SongSets.Riff, "hook").Drawn)).Because($"seed {song.Seed}");
            string[] Notes(CorpusSong of) => [..of.Song.Edits!.Overridden.Where(x => x.What == "note" && x.Choice == SongSets.Riff.Name && x.Section == form.KeyOf(0).Value).Select(x => x.Rule)];
            await Assert.That(Notes(set)).IsEquivalentTo(["the chorus that loops it plays it too"]).Because($"seed {song.Seed}: {string.Join("; ", Notes(set))}");
            await Assert.That(Notes(With(set, SetOf(form.KeyOf(1), SongSets.Riff, "hook", hook)))).IsEmpty().Because($"seed {song.Seed}");
        }
        await Assert.That(songs).IsEqualTo(16);
    }

    /// <summary>
    ///     A loop's devices, which play its source's whatever it is set, offer every value but the one it plays off, by the loop's
    ///     rule, before any is set: recorded and offered in words and in short, its twin's lead on by its own; each song's
    ///     chorus looping its verse, none set.
    /// </summary>
    [Test]
    public async Task ALoopsDevices_AreOfferedOff_BeforeTheyAreSet()
    {
        var songs = 0;
        (Settable, string?)[] lines = [..Options.Where(x => x.Entry != SongSets.Hook && x.Entry != SongSets.Sung)];
        foreach (var song in LoopingChoruses(16))
        {
            songs++;
            var index = song.Map.Sections.Select((x, i) => (x, i)).First(x => x.x.SectionId == 1).i;
            var offers = song.Song.Offers!.Appearances[index].Options;
            foreach (var (entry, option) in lines)
            {
                var value = ValueOf(song, 1, entry, option);
                SetValue[] others = entry.Kind == SetKind.Pool
                    ? [..entry.Options.Where(x => x != value.Used.Option).Select(x => new SetValue(x, null))]
                    : [new SetValue(option, 1 - value.Used.Value)];
                var because = $"seed {song.Seed}, {entry.Name} {option}";
                await Assert.That(value.Refused).IsEquivalentTo(others.Select(x => new RefusedValue(x, StageRule.Loop))).Because(because);
                var words = entry == SongSets.TwinLead ? "a loop plays the first section's riff, which no twin leads" : "follows the section it loops: set the first section's";
                await Assert.That(offers.Where(x => x.Choice == entry.Name && (entry.Kind == SetKind.Pool || x.Option == option)))
                    .IsEquivalentTo(others.Select(x => new SetOffer(entry.Name, x.Option!, null, words, "follows the loop") { Value = x.Value })).Because(because);
            }
            // its source's, which loops nothing, offers none off but where another device keeps one out
            await Assert.That(song.Song.Offers.Appearances[0].Options.Where(x => x.Choice == SongSets.BassCycle.Name)).IsEmpty().Because($"seed {song.Seed}");
        }
        await Assert.That(songs).IsEqualTo(16);
    }

    /// <summary>
    ///     A device's options its genre may draw, a chance of the genre's above 0 at an end, offered as the genre's, and those it
    ///     never draws not: in songs whose riff never chugs nor drones nor plays a hook, every other device drawn half the time,
    ///     and in songs whose bass never alternates nor walks a boogie.
    /// </summary>
    [Test]
    public async Task ADevicesGenreOptions_AreThoseItsGenreDraws()
    {
        foreach (var song in SongsOf(HalvesUnchugged, Twinned, 4))
        {
            var genre = song.Song.Offers!.Genre;
            await Assert.That(genre[SongSets.Riff.Name]).IsEquivalentTo(["powerChords"]).Because($"seed {song.Seed}");
            await Assert.That(genre[SongSets.BassCycle.Name]).IsEquivalentTo(SongSets.BassCycle.Options).Because($"seed {song.Seed}");
            await Assert.That(genre[SongSets.OctaveBass.Name]).IsEquivalentTo(["octaves"]).Because($"seed {song.Seed}");
        }
        var plain = SongsOf(GenrePresets.With("djent", GenreChoices.AlternatingBass, ("sections", 0), ("boogie", 0)), null, 1).Single();
        await Assert.That(plain.Song.Offers!.Genre[SongSets.BassCycle.Name]).IsEquivalentTo(["none"]);
    }

    /// <summary>
    ///     A riff set to chug turns off the drone its section drew, set nothing of its own, told on the chugs set: in songs
    ///     whose riff always drones and never chugs, with no twin to lead, no loop and no bridge to break down.
    /// </summary>
    [Test]
    public async Task AChuggingRiffSet_StopsTheDroneItDrew_Told()
    {
        var songs = 0;
        var genre = GenrePresets.With("djent", (GenreChoices.Riff, [("drone", 1)]), (GenreChoices.Loop, [("sections", 0)]));
        var parts = PartsOf((TrackRole.Riff, true), (TrackRole.RiffTwin, false), (TrackRole.Bass, true), (TrackRole.Melody, true));
        foreach (var song in SongsOf(genre, parts, 16, form: VerseChorus))
        {
            songs++;
            var key = FormOf(song).KeyOf(1);
            await Assert.That(ValueOf(song, 1, SongSets.Riff, "drone").Used.Value).IsEqualTo(1).Because($"seed {song.Seed}");
            var set = With(song, SetOf(key, SongSets.Riff, "chugs", new SetValue("chugs", 1)));
            var drone = ValueOf(set, 1, SongSets.Riff, "drone");
            await Assert.That((drone.Drawn.Value, drone.Used.Value, drone.Rule)).IsEqualTo((1.0, 0.0, (StageRule?)null)).Because($"seed {song.Seed}");
            await Assert.That(set.Song.Edits!.Overridden.Where(x => x.What == "note" && x.Choice == SongSets.Riff.Name && x.Option == "chugs" && x.Section == key.Value).Select(x => x.Rule))
                .Contains("the drone stops here, as the riff chugs").Because($"seed {song.Seed}");
        }
        await Assert.That(songs).IsEqualTo(16);
    }

    /// <summary>
    ///     A breakdown's riff chugs and no twin leads it, whatever it is set: in djent songs whose bridge, neither first nor a
    ///     loop, breaks down, every song leaving its time, given a riff and its twin.
    /// </summary>
    [Test]
    public async Task ABreakdown_ChugsWithNoTwin_WhateverItIsSet()
    {
        var breakdowns = 0;
        var genre = GenrePresets.With("djent", (GenreChoices.Breakdown, [("sections", 1)]), (GenreChoices.TimeChanges, [("songs", 1)]), (GenreChoices.Loop, [("sections", 0)]));
        var bridged = new GivenForm(new SongStructure([0, 1, 0, 1, 2, 1],
            ImmutableDictionary<int, SectionRole>.Empty.Add(0, SectionRole.Verse).Add(1, SectionRole.Chorus).Add(2, SectionRole.Bridge)));
        foreach (var song in SongsOf(genre, Twinned, 24, form: bridged))
        {
            const int id = 2;
            await Assert.That(BreaksDown(song, id)).IsTrue().Because($"seed {song.Seed}");
            breakdowns++;
            var key = FormOf(song).KeyOf(id);
            var set = With(song, SetOf(key, SongSets.Riff, "chugs", new SetValue("chugs", 0)), SetOf(key, SongSets.TwinLead, "twin", new SetValue("twin", 1)));
            var (chugs, twin) = (ValueOf(set, id, SongSets.Riff, "chugs"), ValueOf(set, id, SongSets.TwinLead, "twin"));
            await Assert.That((chugs.Used.Value, chugs.Rule)).IsEqualTo((1.0, StageRule.Breakdown)).Because($"seed {song.Seed}");
            await Assert.That((twin.Used.Value, twin.Rule)).IsEqualTo((0.0, StageRule.Breakdown)).Because($"seed {song.Seed}");
            await Assert.That(Told(set, key, SongSets.Riff, "chugs").Select(x => x.Rule)).IsEquivalentTo(["a breakdown's riff chugs on its pedal"]).Because($"seed {song.Seed}");
            await Assert.That(Told(set, key, SongSets.TwinLead, "twin").Select(x => x.Rule)).IsEquivalentTo(["a breakdown has no twin lead"]).Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{breakdowns} songs set a breakdown's chugs off and its twin on");
        await Assert.That(breakdowns).IsEqualTo(24);
    }

    /// <summary>A genre whose sections play every device half the time but the riff's chugs and drone, never drawn.</summary>
    private static readonly Genre HalvesUnchugged = GenrePresets.Checked(Halves with
    {
        Choices = Halves.Choices.SetItem(GenreChoices.Riff.Name, Halves.Choices[GenreChoices.Riff.Name].SetItem("chugs", new ByConvention(0, 0, 0)).SetItem("drone", new ByConvention(0, 0, 0)))
    });

    /// <summary>Whether a part plays a note as an appearance of a section, by its role and the program it plays the note on.</summary>
    private static bool PartPlays(CorpusSong song, int id, Func<TrackRole, int, bool> who) =>
        song.Song.TrackDefinitions.Where(x => x.Value is PitchInstrumentTrack).Any(x => song.Song.Notes!.GetValueOrDefault(x.Key)?.Any(n =>
            song.Map.PlayingAt(n.Position) is { } at && song.Map.Sections[at.Index].SectionId == id
            && who(x.Value.Role, InstrumentsOverTime.ProgramOf(n.Value.State, ((PitchInstrumentTrack)x.Value).InstrumentCode))) == true);

    /// <summary>
    ///     A device of a part the song leaves out plays nowhere, whatever it is set, the rule recorded and told: a bass's octaves
    ///     and cycle, a melody's hook and 8ths and a twin's lead, in songs given none of them. A riff's devices play in a song
    ///     with no riff, which plays where a section would otherwise be silent: its chugs set on noted where a guitar or a picked
    ///     bass plays, whose repeats it mutes, and its drone set on noted where the riff plays no note; neither noted where set
    ///     as drawn.
    /// </summary>
    [Test]
    public async Task ADeviceOfAPartLeftOut_PlaysNowhere_Told()
    {
        var (songs, chugsNoted, droneNoted) = (0, 0, 0);
        var parts = PartsOf((TrackRole.Bass, false), (TrackRole.Melody, false), (TrackRole.Riff, false), (TrackRole.RiffTwin, false));
        foreach (var song in SongsOf(HalvesUnchugged, parts, 24))
        {
            if (FreeSection(song, id => !BreaksDown(song, id)) is not { } id)
                continue;
            songs++;
            var key = FormOf(song).KeyOf(id);
            var set = With(song, SetOf(key, SongSets.OctaveBass, "octaves", new SetValue("octaves", 1)), SetOf(key, SongSets.BassCycle, null, new SetValue("boogie", null)),
                SetOf(key, SongSets.Hook, "hook", new SetValue("hook", 1)), SetOf(key, SongSets.Sung, "eighths", new SetValue("eighths", 1)),
                SetOf(key, SongSets.TwinLead, "twin", new SetValue("twin", 1)), SetOf(key, SongSets.Riff, "drone", new SetValue("drone", 1)));
            // the chugs set apart, as a riff that chugs drones not
            var chugging = With(song, SetOf(key, SongSets.Riff, "chugs", new SetValue("chugs", 1)));
            foreach (var (entry, option, part) in new (Settable, string?, string)[]
                     {
                         (SongSets.OctaveBass, "octaves", "the song has no bass"), (SongSets.BassCycle, null, "the song has no bass"), (SongSets.Hook, "hook", "the song has no melody"),
                         (SongSets.Sung, "eighths", "the song has no melody"), (SongSets.TwinLead, "twin", "the song has no twin to lead its riff")
                     })
            {
                var value = ValueOf(set, id, entry, option);
                await Assert.That(value.Used is { Value: 0 } or { Option: "none" } && value.Rule == StageRule.Absent).IsTrue().Because($"seed {song.Seed}, {entry.Name}");
                await Assert.That(value.Drawn is { Value: 0 } or { Option: "none" }).IsTrue().Because($"seed {song.Seed}, {entry.Name}");
                await Assert.That(Told(set, key, entry, option).Select(x => x.Rule)).IsEquivalentTo([part]).Because($"seed {song.Seed}, {entry.Name}");
            }
            // the riff's chugs and drone, drawn off, played as set
            foreach (var (of, option) in new[] { (chugging, "chugs"), (set, "drone") })
                await Assert.That(ValueOf(of, id, SongSets.Riff, option) is { Drawn.Value: 0, Used.Value: 1, Rule: null }).IsTrue().Because($"seed {song.Seed}, {option}");
            var chugs = PartPlays(chugging, id, Articulations.Chugs);
            var drone = !PartPlays(set, id, (role, _) => role == TrackRole.Riff);
            string[] Noted(CorpusSong of) => [..of.Song.Edits!.Overridden.Where(x => x.What == "note" && x.Choice == SongSets.Riff.Name && x.Section == key.Value).Select(x => $"{x.Option}: {x.Rule}")];
            await Assert.That(Noted(chugging).Contains("chugs: the song has no riff: the guitars' and a picked bass's repeats are muted here, and the bass plays no octaves")).IsEqualTo(chugs)
                .Because($"seed {song.Seed}: {string.Join("; ", Noted(chugging))}");
            // the absent riff's note where the riff plays no note there, beside what the drone moves
            await Assert.That(Noted(set).Contains("drone: the song has no riff: a riff left out plays only where a section would otherwise be silent, as none here is")).IsEqualTo(drone)
                .Because($"seed {song.Seed}: {string.Join("; ", Noted(set))}");
            (chugsNoted, droneNoted) = (chugsNoted + (chugs ? 1 : 0), droneNoted + (drone ? 1 : 0));
            // set as drawn, noted nowhere
            var asDrawn = With(song, SetOf(key, SongSets.Riff, "drone", new SetValue("drone", 0)), SetOf(key, SongSets.Riff, "chugs", new SetValue("chugs", 0)));
            await Assert.That(asDrawn.Song.Edits!.Overridden.Where(x => x.What == "note" && x.Choice == SongSets.Riff.Name)).IsEmpty().Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{songs} songs set the devices of parts they leave out, {chugsNoted} noted their chugs, {droneNoted} their drone");
        await Assert.That(songs).IsGreaterThan(16);
        await Assert.That(chugsNoted).IsGreaterThan(0);
        await Assert.That(droneNoted).IsGreaterThan(0);
    }

    /// <summary>
    ///     A device another of the section's excludes plays off, the rule recorded and told: a bass's octaves and a drone where the
    ///     riff chugs, power chords where it drones; and the riff in single notes where its twin leads, neither chugging nor in
    ///     power chords: each set so in a section neither first, looping nor breaking down, in songs given a riff and its twin.
    /// </summary>
    [Test]
    public async Task ADeviceExcluded_PlaysOff_ByWhatExcludesIt()
    {
        var songs = 0;
        foreach (var song in SongsOf(Halves, Twinned, 32))
        {
            if (FreeSection(song, id => !BreaksDown(song, id)) is not { } id)
                continue;
            songs++;
            var key = FormOf(song).KeyOf(id);
            Set On(Settable entry, string option, int value) => SetOf(key, entry, option, new SetValue(option, value));
            var chugging = With(song, On(SongSets.TwinLead, "twin", 0), On(SongSets.Riff, "chugs", 1), On(SongSets.OctaveBass, "octaves", 1), On(SongSets.Riff, "drone", 1));
            await Assert.That(ValueOf(chugging, id, SongSets.Riff, "chugs").Used.Value).IsEqualTo(1).Because($"seed {song.Seed}");
            foreach (var (entry, option, told) in new (Settable, string, string)[] { (SongSets.OctaveBass, "octaves", "the section chugs: its bass plays no octaves"), (SongSets.Riff, "drone", "the riff chugs here, on no open string") })
            {
                var value = ValueOf(chugging, id, entry, option);
                await Assert.That((value.Used.Value, value.Rule)).IsEqualTo((0.0, StageRule.Excludes)).Because($"seed {song.Seed}, {option}");
                await Assert.That(Told(chugging, key, entry, option).Select(x => x.Rule)).IsEquivalentTo([told]).Because($"seed {song.Seed}, {option}");
            }
            var droning = With(song, On(SongSets.TwinLead, "twin", 0), On(SongSets.Riff, "chugs", 0), On(SongSets.Riff, "drone", 1), On(SongSets.Riff, "powerChords", 1));
            await Assert.That(ValueOf(droning, id, SongSets.Riff, "drone").Used.Value).IsEqualTo(1).Because($"seed {song.Seed}");
            await Assert.That(ValueOf(droning, id, SongSets.Riff, "powerChords") is { Used.Value: 0, Rule: StageRule.Excludes }).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(Told(droning, key, SongSets.Riff, "powerChords").Select(x => x.Rule)).IsEquivalentTo(["the riff drones here, in single notes"]).Because($"seed {song.Seed}");
            var twinned = With(song, On(SongSets.TwinLead, "twin", 1), On(SongSets.Riff, "chugs", 1), On(SongSets.Riff, "powerChords", 1), On(SongSets.Riff, "drone", 1));
            await Assert.That(ValueOf(twinned, id, SongSets.TwinLead, "twin").Used.Value).IsEqualTo(1).Because($"seed {song.Seed}");
            foreach (var option in new[] { "chugs", "powerChords" })
            {
                await Assert.That(ValueOf(twinned, id, SongSets.Riff, option) is { Used.Value: 0, Rule: StageRule.Twin }).IsTrue().Because($"seed {song.Seed}, {option}");
                await Assert.That(Told(twinned, key, SongSets.Riff, option).Select(x => x.Rule)).IsEquivalentTo(["the riff's twin leads here, the riff in single notes"]).Because($"seed {song.Seed}, {option}");
            }
            await Assert.That(ValueOf(twinned, id, SongSets.Riff, "drone") is { Used.Value: 0, Rule: StageRule.Excludes }).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(Told(twinned, key, SongSets.Riff, "drone").Select(x => x.Rule)).IsEquivalentTo(["the riff's twin leads here, the riff in single notes"]).Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{songs} songs set devices that exclude others");
        await Assert.That(songs).IsGreaterThan(16);
    }

    /// <summary>A device set one appearance makes it a variant of its section, playing the set, every other appearance's devices as they were.</summary>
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
            var at = Enumerable.Range(0, spans.Length).Last(i => spans[i].SectionId == id);
            var drawn = ValueAt(song, at, SongSets.Riff, "hook").Drawn;
            var set = With(song, SetOf(FormOf(song).KeyOf(id), SongSets.Riff, "hook", Other(SongSets.Riff, "hook", drawn)) with { Appearance = AppearanceOf(song, at) });
            await Assert.That(set.Variants).IsEquivalentTo(song.Variants.Add(at)).Because($"seed {song.Seed}");
            await Assert.That(ValueAt(set, at, SongSets.Riff, "hook").Used.Value).IsEqualTo(1 - drawn.Value).Because($"seed {song.Seed}");
            for (var i = 0; i < spans.Length; i++)
                if (i != at)
                    foreach (var x in Options)
                        await Assert.That(ValueAt(set, i, x.Entry, x.Option)).IsEqualTo(ValueAt(song, i, x.Entry, x.Option)).Because($"seed {song.Seed}, appearance {i}");
        }
        Console.WriteLine($"{songs} songs set one appearance's riff hook");
        await Assert.That(songs).IsGreaterThan(16);
    }

    /// <summary>
    ///     A bass's octaves set on in a verse that drew none, its every appearance, are heard on its bass's notes, or, where an
    ///     appearance's bass plays none an octave away, told why where one thing alone held them back; the share heard measured, its
    ///     target in <see cref="LineDeviceValueReportTest" />.
    /// </summary>
    [Test]
    public async Task AnOctaveBassSet_IsHeard_OrToldWhyNot()
    {
        var measure = await Octaves(TestCorpus.Stream(64).Select(TestCorpus.Unset));
        Console.WriteLine(measure);
        // seen at offset 0: of 43 verses 25 heard, 21.7% of their bass's notes moved, 7 told why none moved; at 20805000000 of
        // 36, 25 heard, 20.5%
        await Assert.That(measure.Verses).IsGreaterThan(24);
        await Assert.That(measure.Heard).IsGreaterThan(measure.Verses / 8);
    }

    /// <summary>A bass's octaves set on in a verse, the articulations, which play them, left out: told nothing of them, as nothing was played to tell by.</summary>
    [Test]
    public async Task AnOctaveBassSet_WithTheArticulationsLeftOut_IsToldNothing()
    {
        var (songs, told) = (0, 0);
        foreach (var song in TestCorpus.Stream(24).Select(TestCorpus.Unset))
        {
            var form = FormOf(song);
            if (song.Absent.Contains(TrackRole.Bass) || PlayedOf(song).FirstOrDefault(id => form.Roles[id] == SectionRole.Verse, -1) is not (var id and >= 0))
                continue;
            songs++;
            var overrides = song.Overrides with { Sets = [SetOf(form.KeyOf(id), SongSets.OctaveBass, "octaves", new SetValue("octaves", 1))] };
            told += TestCorpus.Get(song.Seed, overrides).Song.Edits!.Overridden.Count(x => x.What == "note" && x.Choice == SongSets.OctaveBass.Name);
            var skipped = TestCorpus.Skipping(song.Seed, overrides, "Articulation");
            await Assert.That(skipped.Song.Edits!.Overridden.Where(x => x.What == "note" && x.Choice == SongSets.OctaveBass.Name)).IsEmpty().Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{songs} songs, {told} told of their octaves with the articulations played");
        await Assert.That(told).IsGreaterThan(0);
    }

    /// <summary>What a bass set to play octaves is told where an appearance's plays them on no note: none of its notes could, or each that could doubles a line, walks or leads into the next chord.</summary>
    private static readonly string[] OctaveNotes =
    [
        "octaves need a busier bass: set its speed", "the bass doubles another part's line here, which takes no octaves", "the bass walks here, which takes no octaves",
        "the bass's every repeat leads into the next chord here, which takes no octaves"
    ];

    /// <summary>What an octave bass set on in each song's first verse with a bass that drew none moves: the verses set, those heard, the bass's notes in them and those moved, and the verses told their bass needs to be busier.</summary>
    internal sealed record OctaveMeasure(int Verses, int Heard, int Notes, int Moved, int Told, string Why = "")
    {
        public override string ToString() => $"of {Verses} verses set octaves {Heard} ({Heard / (double)Math.Max(1, Verses):P0}) heard, {Moved} of their bass's {Notes} notes ({Moved / (double)Math.Max(1, Notes):P1}) moved; "
                                             + $"{Told} told why none moved ({Why})";
    }

    /// <summary>
    ///     An octave bass set on in each song's first verse with a bass that drew none and plays it as set, measured
    ///     (<see cref="OctaveMeasure" />), and asserted told where an appearance whose bass plays moves none of its notes, and
    ///     not told where every one moves some.
    /// </summary>
    internal static async Task<OctaveMeasure> Octaves(IEnumerable<CorpusSong> unset)
    {
        var (verses, heard, notes, moved, noted) = (0, 0, 0, 0, 0);
        var kinds = new Dictionary<string, int>();
        foreach (var song in unset)
        {
            var form = FormOf(song);
            if (song.Absent.Contains(TrackRole.Bass) || PlayedOf(song).FirstOrDefault(id => form.Roles[id] == SectionRole.Verse, -1) is not (var id and >= 0)
                || ValueOf(song, id, SongSets.OctaveBass, "octaves").Drawn.Value == 1)
                continue;
            var key = form.KeyOf(id);
            var set = With(song, SetOf(key, SongSets.OctaveBass, "octaves", new SetValue("octaves", 1)));
            var indices = Enumerable.Range(0, song.Map.Sections.Length).Where(i => song.Map.Sections[i].SectionId == id).ToArray();
            if (indices.Any(i => ValueAt(set, i, SongSets.OctaveBass, "octaves").Used.Value != 1))
                continue;
            verses++;
            var bass = song.Song.Track(TrackRole.Bass);
            var (anyMoved, unheard) = (false, false);
            foreach (var index in indices)
            {
                // the notes played as the appearance, an intro's window and the ending's too
                string[] In(CorpusSong of) => [..of.Song.Notes!.GetValueOrDefault(bass)?.Where(x => of.Map.PlayingAt(x.Position)?.Index == index).Select(x => $"{x.Position:F4} {string.Join(",", x.Value.Pitches)}") ?? []];
                var (before, after) = (In(song), In(set));
                var count = before.Except(after).Count();
                notes += before.Length;
                moved += count;
                anyMoved |= count > 0;
                unheard |= count == 0 && before.Length > 0;
            }
            heard += anyMoved ? 1 : 0;
            // told only where an appearance moved none, and so where none did: a line that plays octaves of its own already hears
            // them, though they move nothing
            var told = set.Song.Edits!.Overridden.Where(x => x.What == "note" && x.Choice == SongSets.OctaveBass.Name && x.Section == key.Value).Select(x => x.Rule).ToArray();
            await Assert.That(told.All(OctaveNotes.Contains) && told.Length <= 1).IsTrue().Because($"seed {song.Seed}: {string.Join("; ", told)}");
            await Assert.That(told.Length == 0 || unheard).IsTrue().Because($"seed {song.Seed}: told where every appearance moved its bass");
            noted += told.Length;
            foreach (var x in told)
                kinds[x] = kinds.GetValueOrDefault(x) + 1;
        }
        return new OctaveMeasure(verses, heard, notes, moved, noted, string.Join("; ", kinds.Select(x => $"{x.Value} {x.Key}")));
    }

    /// <summary>
    ///     A value set drawn of every device's kind, among the others, over many draws: each a value of its entry the song
    ///     checks, for every appearance or one.
    /// </summary>
    [Test]
    public async Task DrawSet_DrawsEveryDevice()
    {
        var form = FormOf(TestCorpus.Get(0));
        var chords = form.SectionIds.Distinct().ToDictionary(x => x, _ => 4);
        Set[] drawn = [..Enumerable.Range(0, 2000).Select(seed => FormEdits.DrawSet(new GenerationContext((ulong)seed), form, chords, SongSets.DrumRoleDevices))];
        foreach (var set in drawn)
            SongSets.Check([set]);
        foreach (var entry in SongSets.LineDevices)
            await Assert.That(drawn.Where(x => x.Choice == entry.Name).Select(x => x.Option).Distinct().Count()).IsEqualTo(entry.Options.Length).Because(entry.Name);
    }
}
