using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;
using static Rmg.Tests.Sets.LineDeviceValueTest;

namespace Rmg.Tests.Sets;

/// <summary>
///     A device of a section's drums or band set (<see cref="SongSets.DrumDevices" />): its snare's ghost notes, its hat rolls'
///     share of bars, its pushes, its polymeter, its stop time and its ensemble hits, as the editor sets them, and the record of
///     what it drew and played and the rule that played a set otherwise (<see cref="SectionValueTrace" />). Each song starts as
///     no set has it (<see cref="TestCorpus.Unset" />), an edited corpus's own left out; each rule's case made by the song
///     given, another set or the genre, never found among songs.
/// </summary>
public sealed class DrumDeviceValueTest
{
    /// <summary>Every device by its one option, as its record names it.</summary>
    internal static readonly (Settable Entry, string Option)[] Devices = [..SongSets.DrumDevices.Select(x => (x, x.Options.Single()))];

    /// <summary>What an appearance drew and played of a device, by its place among the song's sections: a section's landing as its variant or section made it, a stage's its own.</summary>
    internal static SectionValueTrace DeviceAt(CorpusSong song, int index, Settable entry) => entry.Landing == SetLanding.Stage
        ? song.Trace.Concat(song.VariantTrace).Where(x => x.Point == TracePoints.SectionValue).Select(x => (SectionValueTrace)x.Value!)
            .Single(x => x.Choice == entry.Name && x.Appearance == index)
        : ValueAt(song, index, entry, entry.Options.Single());

    /// <summary>A device set a section, or one appearance of it, at a value.</summary>
    internal static Set DeviceSet(SectionKey key, Settable entry, double value, int? appearance = null, CorpusSong? song = null) =>
        new Set(key, entry.Name, entry.Options.Single(), value) { Appearance = appearance is { } at ? AppearanceOf(song!, at) : null };

    /// <summary>A value other than the one drawn: a switch's the other, a share of bars all where it drew under half and none otherwise.</summary>
    internal static double OtherThan(SectionValueTrace drawn) => drawn.Drawn.Value < 0.5 ? 1 : 0;

    /// <summary>The appearances of a section, by their places.</summary>
    internal static int[] AppearancesOf(CorpusSong song, int id) => [..Enumerable.Range(0, song.Map.Sections.Length).Where(i => song.Map.Sections[i].SectionId == id)];

    /// <summary>A genre's chances of every device of the drums' at a half at every end, its songs stopping, the songs' own everywhere else.</summary>
    internal static readonly Genre DrumHalves = GenrePresets.Checked(new(new (GenreChoice Choice, string Option, double Chance)[]
        {
            (GenreChoices.Ghosts, "sections", 0.5), (GenreChoices.HatRolls, "bars", 0.5), (GenreChoices.Push, "sections", 0.5), (GenreChoices.Polymeter, "sections", 0.5),
            (GenreChoices.StopTime, "sections", 0.5), (GenreChoices.StopTime, "returns", 0.5), (GenreChoices.EnsembleHits, "sections", 0.5), (GenreChoices.Stops, "songs", 1)
        }.GroupBy(x => x.Choice.Name).ToImmutableDictionary(x => x.Key, x => x.ToImmutableDictionary(o => o.Option, o => new ByConvention(o.Chance, o.Chance, o.Chance)))));

    /// <summary>A genre of the given chances alone, at every end, the songs' own everywhere else.</summary>
    internal static Genre GenreOf(params (GenreChoice Choice, string Option, double Chance)[] chances) => GenrePresets.Checked(new(chances.GroupBy(x => x.Choice.Name)
        .ToImmutableDictionary(x => x.Key, x => x.ToImmutableDictionary(o => o.Option, o => new ByConvention(o.Chance, o.Chance, o.Chance)))));

    // the corpus's songs and songs playing every device half the time
    private static IEnumerable<CorpusSong> Mixed(int corpus, int halves) => TestCorpus.Stream(corpus).Select(TestCorpus.Unset).Concat(SongsOf(DrumHalves, null, halves));

    /// <summary>
    ///     Every section set every device at what it drew, for every appearance, an appearance made as a variant of its own at
    ///     what it drew itself where that is otherwise, and every appearance set a device it decides itself at what it drew,
    ///     plays the song as it was, note for note, and is never told played otherwise; in the corpus's songs and in songs that
    ///     play every device half the time.
    /// </summary>
    [Test]
    public async Task ADeviceSetAtTheDrawn_PlaysTheSongAsItWas()
    {
        var on = 0;
        foreach (var song in Mixed(32, 16))
        {
            var form = FormOf(song);
            var sections = Devices.Where(x => x.Entry.Landing == SetLanding.Section).ToArray();
            var stages = Devices.Where(x => x.Entry.Landing == SetLanding.Stage).ToArray();
            Set[] sets =
            [
                ..PlayedOf(song).SelectMany(id => sections.Select(x => DeviceSet(form.KeyOf(id), x.Entry, ValueOf(song, id, x.Entry, x.Option).Drawn.Value!.Value))),
                ..song.Variants.Order().SelectMany(i => sections.Where(x => ValueAt(song, i, x.Entry, x.Option).Drawn != ValueOf(song, song.Map.Sections[i].SectionId, x.Entry, x.Option).Drawn)
                    .Select(x => DeviceSet(form.KeyOf(song.Map.Sections[i].SectionId), x.Entry, ValueAt(song, i, x.Entry, x.Option).Drawn.Value!.Value, i, song))),
                ..Enumerable.Range(0, song.Map.Sections.Length).SelectMany(i => stages.Select(x => DeviceSet(form.KeyOf(song.Map.Sections[i].SectionId), x.Entry, DeviceAt(song, i, x.Entry).Drawn.Value!.Value, i, song)))
            ];
            on += sets.Count(x => x.Value > 0);
            var set = With(song, sets);
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(set.Song.Edits!.Overridden.Where(x => SongSets.DrumDevices.Any(e => e.Name == x.Choice)).Select(x => $"{x.Choice}: {x.Rule}")).IsEmpty().Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{on} devices set on as drawn");
        await Assert.That(on).IsGreaterThan(32);
    }

    /// <summary>Whether an appearance plays a device as its trace has it: its ghosts, its push, its polymeter, its stop time, its ensemble hits; a share of bars rolling is measured apart.</summary>
    private static bool? Traced(CorpusSong song, int index, Settable entry)
    {
        var span = song.Map.Sections[index];
        if (entry == SongSets.Ghosts)
            return (bool)song.EntryAt(TracePoints.Ghosts, index)!.Value!;
        if (entry == SongSets.Push)
            return (bool)song.EntryAt(TracePoints.Push, index)!.Value!;
        if (entry == SongSets.Polymeter)
            return song.PolymeterAt(index) is not null;
        if (entry == SongSets.Stops)
            return song.Trace.Concat(song.VariantTrace).Where(x => x.Point == TracePoints.StopTime).SelectMany(x => (ImmutableArray<double>)x.Value!).Any(x => Math.Abs(x - span.Start) < 1e-6);
        if (entry == SongSets.EnsembleHits)
            return song.Trace.Concat(song.VariantTrace).Where(x => x.Point == TracePoints.EnsembleHits).SelectMany(x => (ImmutableArray<double>)x.Value!).Any(span.IsWithin);
        return null;
    }

    /// <summary>
    ///     A section, neither the first nor a loop, set every device otherwise than it drew plays each as set or by a rule its
    ///     record names, told once where it does or where an appearance of it plays it otherwise by its own; its ghosts, its push
    ///     and its polymeter traced as its record plays them, stop time and ensemble hits never where it plays them off; and
    ///     every other section draws and plays its devices as it did: in the corpus's songs and in songs that play every device
    ///     half the time.
    /// </summary>
    [Test]
    public async Task EveryDeviceSetOtherwise_PlaysAsSet_OrByItsRecordedRule()
    {
        var (songs, sets, ruled) = (0, 0, 0);
        foreach (var song in Mixed(32, 16))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var key = FormOf(song).KeyOf(id);
            var at = AppearancesOf(song, id);
            var given = Devices.ToDictionary(x => x.Entry, x => OtherThan(DeviceAt(song, at[0], x.Entry)));
            var set = With(song, [..Devices.Select(x => DeviceSet(key, x.Entry, given[x.Entry]))]);
            foreach (var (entry, option) in Devices)
            {
                var rules = 0;
                foreach (var index in at)
                {
                    var because = $"seed {song.Seed}, {entry.Name} at {index}";
                    var played = DeviceAt(set, index, entry);
                    await Assert.That(played.Used.Value == given[entry] ? played.Rule is null : played.Rule is not null).IsTrue().Because(because);
                    if (Traced(set, index, entry) is { } traced)
                        await Assert.That(entry == SongSets.Stops || entry == SongSets.EnsembleHits ? !traced || played.Used.Value == 1 : traced == (played.Used.Value == 1)).IsTrue().Because(because);
                    rules += played.Rule is null ? 0 : 1;
                }
                sets++;
                ruled += rules > 0 ? 1 : 0;
                var told = Told(set, key, entry, option);
                await Assert.That(told.Length).IsLessThanOrEqualTo(1).Because($"seed {song.Seed}, {entry.Name}");
                if (rules > 0)
                    await Assert.That(told.Length).IsEqualTo(1).Because($"seed {song.Seed}, {entry.Name}");
            }
            foreach (var other in PlayedOf(song).Where(x => x != id))
            foreach (var (entry, option) in Devices.Where(x => x.Entry.Landing == SetLanding.Section))
                await Assert.That(ValueOf(set, other, entry, option)).IsEqualTo(ValueOf(song, other, entry, option)).Because($"seed {song.Seed}, {entry.Name} in section {other}");
            foreach (var index in Enumerable.Range(0, song.Map.Sections.Length).Where(i => song.Map.Sections[i].SectionId != id))
                await Assert.That(DeviceAt(set, index, SongSets.HatRolls)).IsEqualTo(DeviceAt(song, index, SongSets.HatRolls)).Because($"seed {song.Seed}, hat rolls at {index}");
        }
        Console.WriteLine($"{songs} songs set a section every device otherwise: {sets} sets, {ruled} played otherwise by a rule");
        await Assert.That(songs).IsGreaterThan(32);
    }

    /// <summary>A genre whose drums mark the form, its sections ghosting and rolling every bar.</summary>
    private static readonly Genre Marking = GenrePresets.Checked(new(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>>.Empty
        .Add(GenreChoices.DrumJob.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("marks", new(1, 1, 1)))));

    /// <summary>The drums in the song, which a song may otherwise leave out.</summary>
    private static readonly ImmutableDictionary<TrackRole, bool> Drums = PartsOf((TrackRole.Drum, true));

    /// <summary>
    ///     Ghosts and hat rolls set on where the song's drums mark its form, or where the song has no drums, play none, the rule
    ///     recorded and told: in songs whose genre's drums mark the form and in songs given no drums.
    /// </summary>
    [Test]
    public async Task GhostsAndRolls_WhereNoDrumsKeepTime_PlayNone()
    {
        var songs = 0;
        foreach (var (song, rule, words) in SongsOf(Marking, Drums, 12).Select(x => (x, StageRule.Marks, "the song's drums mark its form, keeping no time to "))
                     .Concat(SongsOf(DrumHalves, PartsOf((TrackRole.Drum, false)), 12).Select(x => (x, StageRule.Absent, "the song has no drums"))))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var key = FormOf(song).KeyOf(id);
            var set = With(song, DeviceSet(key, SongSets.Ghosts, 1), DeviceSet(key, SongSets.HatRolls, 1));
            foreach (var index in AppearancesOf(song, id))
            foreach (var entry in new[] { SongSets.Ghosts, SongSets.HatRolls })
            {
                var value = DeviceAt(set, index, entry);
                await Assert.That((value.Used.Value, value.Rule)).IsEqualTo((0.0, (StageRule?)rule)).Because($"seed {song.Seed}, {entry.Name} at {index}");
                await Assert.That(value.Drawn.Value).IsEqualTo(0).Because($"seed {song.Seed}, {entry.Name} at {index}");
            }
            await Assert.That(Told(set, key, SongSets.Ghosts, "ghosts").Single().Rule).StartsWith(rule == StageRule.Absent ? words : words + "ghost around").Because($"seed {song.Seed}");
            await Assert.That(Told(set, key, SongSets.HatRolls, "bars").Single().Rule).StartsWith(rule == StageRule.Absent ? words : words + "roll").Because($"seed {song.Seed}");
        }
        await Assert.That(songs).IsGreaterThan(16);
    }

    /// <summary>
    ///     Ghosts and hat rolls, where the song's drums mark its form, offer their on and their most off by its rule before any
    ///     is set, recorded and offered in words and in short, at every appearance: in songs whose genre's drums mark the form.
    /// </summary>
    [Test]
    public async Task GhostsAndRolls_WhereTheDrumsMarkTheForm_AreOfferedOff_BeforeTheyAreSet()
    {
        foreach (var song in SongsOf(Marking, Drums, 12))
        foreach (var index in Enumerable.Range(0, song.Map.Sections.Length))
        {
            var offers = song.Song.Offers!.Appearances[index].Options;
            foreach (var (entry, option, words) in new[] { (SongSets.Ghosts, "ghosts", "ghost around"), (SongSets.HatRolls, "bars", "roll") })
            {
                var because = $"seed {song.Seed}, {entry.Name} at {index}";
                await Assert.That(DeviceAt(song, index, entry).Refused).IsEquivalentTo([new RefusedValue(new SetValue(option, 1), StageRule.Marks)]).Because(because);
                await Assert.That(offers.Where(x => x.Choice == entry.Name)).IsEquivalentTo([
                    new SetOffer(entry.Name, option, null, $"the song's drums mark its form, keeping no time to {words}", "the drums mark the form") { Value = 1 }
                ]).Because(because);
            }
        }
    }

    /// <summary>Songs that never stop nor solo, whose sections run a polymeter half the time and never break down.</summary>
    private static readonly Genre Cycling = GenreOf((GenreChoices.Polymeter, "sections", 0.5), (GenreChoices.Stops, "songs", 0), (GenreChoices.Breakdown, "sections", 0),
        (GenreChoices.Solos, "sections", 0));

    /// <summary>No soloist's part, which the song would place a solo of its own on; with the genre's sections soloing none, no solo.</summary>
    private static readonly ImmutableDictionary<TrackRole, bool> Unsoloed = PartsOf((TrackRole.Solo, false));

    /// <summary>A riff and a bass, which a polymeter's cycle runs on.</summary>
    private static readonly ImmutableDictionary<TrackRole, bool> RiffAndBass = PartsOf((TrackRole.Riff, true), (TrackRole.Bass, true), (TrackRole.Drum, true));

    /// <summary>
    ///     A riff and a bass and no soloist's part, which the song would place a solo of its own on, keeping out the push of a
    ///     section it solos in every appearance of (seed 12 at offset 20806000000 soloed its only verse).
    /// </summary>
    private static readonly ImmutableDictionary<TrackRole, bool> RiffAndBassUnsoloed = RiffAndBass.Add(TrackRole.Solo, false);

    /// <summary>Songs that never stop nor solo nor break down, whose sections push every change and run no polymeter.</summary>
    private static readonly Genre Pushing = GenreOf((GenreChoices.Push, "sections", 1), (GenreChoices.Polymeter, "sections", 0), (GenreChoices.Stops, "songs", 0),
        (GenreChoices.Breakdown, "sections", 0), (GenreChoices.Solos, "sections", 0));

    /// <summary>
    ///     A push set where a polymeter is set too plays none, its cycle running across the changes, the rule recorded and told,
    ///     what it drew the push it plays unset; and a polymeter set alone turns the push it drew off, told on the polymeter's set,
    ///     the push's record as it drew and played it, no rule: in songs that push every change and run no polymeter, a riff and
    ///     a bass among their parts and no soloist.
    /// </summary>
    [Test]
    public async Task APolymeterSet_ExcludesThePush()
    {
        var (songs, cycled) = (0, 0);
        foreach (var song in SongsOf(Pushing, RiffAndBassUnsoloed, 24))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var key = FormOf(song).KeyOf(id);
            var set = With(song, DeviceSet(key, SongSets.Polymeter, 1), DeviceSet(key, SongSets.Push, 1));
            if (ValueOf(set, id, SongSets.Polymeter, "cycle").Used.Value != 1)
                continue;
            cycled++;
            var push = ValueOf(set, id, SongSets.Push, "changes");
            await Assert.That((push.Drawn.Value, push.Used.Value, push.Rule)).IsEqualTo((1.0, 0.0, (StageRule?)StageRule.Excludes)).Because($"seed {song.Seed}");
            await Assert.That(Told(set, key, SongSets.Push, "changes").Select(x => x.Rule)).IsEquivalentTo(["the section runs a polymeter, whose cycle runs across its changes"]).Because($"seed {song.Seed}");
            await Assert.That(set.Trace.Where(x => x.Point == TracePoints.PushedChanges).SelectMany(x => (ImmutableArray<double>)x.Value!).Where(x => AppearancesOf(set, id).Any(i => set.Map.Sections[i].IsWithin(x))))
                .IsEmpty().Because($"seed {song.Seed}");
            // the polymeter alone, which reaches the push
            var alone = With(song, DeviceSet(key, SongSets.Polymeter, 1));
            var reached = ValueOf(alone, id, SongSets.Push, "changes");
            await Assert.That((reached.Drawn.Value, reached.Used.Value, reached.Rule)).IsEqualTo((1.0, 0.0, (StageRule?)null)).Because($"seed {song.Seed}");
            await Assert.That(alone.Song.Edits!.Overridden.Where(x => x.What == "note" && x.Choice == SongSets.Polymeter.Name).Select(x => x.Rule))
                .IsEquivalentTo(["its changes stay on the bar, as its cycle runs across them"]).Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{songs} songs set a push and a polymeter, {cycled} cycling");
        await Assert.That(cycled).IsGreaterThan(songs / 2);
    }

    /// <summary>Latin songs that never push, whose chords a guitar strums on the beat and off it.</summary>
    private static readonly Genre Unpushed = GenrePresets.With("latin", (GenreChoices.Push, [("sections", 0)]));

    /// <summary>
    ///     The notes an appearance plays as they are heard, each part's by its instrument: a note's place, as rendered, after
    ///     its timing and its strum, its length to where the next of its key starts, as MIDI plays it, and its velocity, each by
    ///     the appearance it plays as: every appearance's.
    /// </summary>
    private static string[][] Heard(CorpusSong song)
    {
        var tracks = Rmg.Core.Rendering.Render.RenderSong(song.Song).Tracks;
        return [..song.Map.Sections.Select(x => In(x.Start, x.End))];

        string[] In(double start, double end) => [..tracks.SelectMany(track => track.NoteTimeline.GroupBy(x => x.Value.Offset).SelectMany(key =>
        {
            var notes = key.OrderBy(x => x.Position + x.Value.Shift).ToArray();
            return notes.Select((x, i) => (Note: x, End: i + 1 < notes.Length ? Math.Min(x.Position + x.Value.Shift + x.Value.Duration, notes[i + 1].Position + notes[i + 1].Value.Shift) : x.Position + x.Value.Shift + x.Value.Duration))
                .Where(x => x.Note.Position >= start - 1e-6 && x.Note.Position < end - 1e-6)
                .Select(x => $"{track.Role}/{track.PitchInstrumentCode}:{x.Note.Value.Offset}:{x.Note.Position + x.Note.Value.Shift - start:F3}:{x.End - x.Note.Position - x.Note.Value.Shift:F3}:{x.Note.Value.Velocity:F3}");
        })).Order()];
    }

    /// <summary>
    ///     A push set on in a section of a song that pushes nowhere leaves every other appearance's notes as they are heard, their
    ///     strums among them, whose hand swings by the steps of its own appearance's chords, not the pushed ones' (seeds 146 and
    ///     185 at offset 20806000000 strummed every off-beat chord of the song up once the chorus pushed): in Latin songs that
    ///     never push.
    /// </summary>
    [Test]
    public async Task APushSet_LeavesTheOtherAppearances_AsHeard()
    {
        var (songs, pushed) = (0, 0);
        foreach (var song in SongsOf(Unpushed, null, 128))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var set = With(song, DeviceSet(FormOf(song).KeyOf(id), SongSets.Push, 1));
            if (ValueOf(set, id, SongSets.Push, "changes").Used.Value != 1)
                continue;
            pushed++;
            var (before, after) = (Heard(song), Heard(set));
            for (var i = 0; i < song.Map.Sections.Length; i++)
                if (song.Map.Sections[i].SectionId != id)
                    await Assert.That(after[i].Except(before[i]).Concat(before[i].Except(after[i])).Take(8)).IsEmpty().Because($"seed {song.Seed}, appearance {i}");
        }
        Console.WriteLine($"{songs} songs set a section's push on, {pushed} pushing");
        await Assert.That(pushed).IsGreaterThan(songs / 2);
    }

    /// <summary>
    ///     A polymeter set where none was drawn plays the cycle the section draws where its genre runs one in every section: songs
    ///     that never stop and never run one, set one, and the same songs of a genre that runs one in every section.
    /// </summary>
    [Test]
    public async Task APolymeterOpened_IsTheOneItsGenreDraws()
    {
        var songs = 0;
        var never = GenreOf((GenreChoices.Polymeter, "sections", 0), (GenreChoices.Stops, "songs", 0), (GenreChoices.Breakdown, "sections", 0));
        var always = GenreOf((GenreChoices.Polymeter, "sections", 1), (GenreChoices.Stops, "songs", 0), (GenreChoices.Breakdown, "sections", 0));
        foreach (var (song, every) in SongsOf(never, RiffAndBass, 16).Zip(SongsOf(always, RiffAndBass, 16)))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var set = With(song, DeviceSet(FormOf(song).KeyOf(id), SongSets.Polymeter, 1));
            var value = ValueOf(set, id, SongSets.Polymeter, "cycle");
            await Assert.That((value.Drawn.Value, value.Used.Value, value.Rule)).IsEqualTo((0.0, 1.0, (StageRule?)null)).Because($"seed {song.Seed}");
            foreach (var index in AppearancesOf(song, id))
                await Assert.That($"{set.PolymeterAt(index)}").IsEqualTo($"{every.PolymeterAt(index)}").Because($"seed {song.Seed} at {index}");
        }
        await Assert.That(songs).IsGreaterThan(12);
    }

    /// <summary>
    ///     A polymeter set on plays none in a breakdown, in a section that stops, where no riff nor bass plays its cycle, and in a
    ///     loop where its source runs none, each rule recorded and told: a djent bridge breaking down; a section set to stop in a
    ///     song that never stops; a song given neither riff nor bass; a chorus looping the verse, set otherwise than it.
    /// </summary>
    [Test]
    public async Task APolymeterSet_PlaysNone_ByItsSectionsRule()
    {
        var counts = new Dictionary<StageRule, int>();
        async Task Check(CorpusSong song, int id, CorpusSong set, StageRule rule, string words)
        {
            var value = ValueOf(set, id, SongSets.Polymeter, "cycle");
            await Assert.That((value.Used.Value == 1, value.Rule)).IsEqualTo((false, (StageRule?)rule)).Because($"seed {song.Seed}, {rule}");
            await Assert.That(Told(set, FormOf(song).KeyOf(id), SongSets.Polymeter, "cycle").Select(x => x.Rule)).IsEquivalentTo([words]).Because($"seed {song.Seed}, {rule}");
            counts[rule] = counts.GetValueOrDefault(rule) + 1;
        }
        var bridged = new GivenForm(new SongStructure([0, 1, 0, 1, 2, 1], ImmutableDictionary<int, SectionRole>.Empty.Add(0, SectionRole.Verse).Add(1, SectionRole.Chorus).Add(2, SectionRole.Bridge)));
        var breaking = GenrePresets.With("djent", (GenreChoices.Breakdown, [("sections", 1)]), (GenreChoices.TimeChanges, [("songs", 1)]), (GenreChoices.Loop, [("sections", 0)]));
        foreach (var song in SongsOf(breaking, Twinned, 8, form: bridged))
        {
            await Assert.That(BreaksDown(song, 2)).IsTrue().Because($"seed {song.Seed}");
            await Check(song, 2, With(song, DeviceSet(FormOf(song).KeyOf(2), SongSets.Polymeter, 1)), StageRule.Breakdown, "a breakdown's kick locks to its riff, in no cycle");
        }
        foreach (var song in SongsOf(Cycling, RiffAndBass, 12, form: VerseChorus))
        {
            var key = FormOf(song).KeyOf(1);
            var set = With(song, DeviceSet(key, SongSets.Stops, 1), DeviceSet(key, SongSets.Polymeter, 1));
            if (AppearancesOf(song, 1).All(i => DeviceAt(set, i, SongSets.Stops).Used.Value != 1))
                continue;
            await Check(song, 1, set, StageRule.Excludes, "the section stops or strikes ensemble hits, the band on the bar's first beat");
        }
        foreach (var song in SongsOf(Cycling, PartsOf((TrackRole.Riff, false), (TrackRole.Bass, false), (TrackRole.Chords, false)), 8))
            if (FreeSection(song) is { } id)
                await Check(song, id, With(song, DeviceSet(FormOf(song).KeyOf(id), SongSets.Polymeter, 1)), StageRule.Absent,
                    "no riff nor bass plays a cycle here: the song leaves them out or pins them to their figures");
        var still = GenrePresets.Checked(Looping with { Choices = Looping.Choices.SetItem(GenreChoices.Stops.Name, Cycling.Choices[GenreChoices.Stops.Name]) });
        foreach (var song in SongsOf(still, RiffAndBass, 8, form: VerseChorus))
        {
            // set otherwise than it drew, its source's cycle
            var loop = With(song, DeviceSet(FormOf(song).KeyOf(1), SongSets.Polymeter, 1 - ValueOf(song, 1, SongSets.Polymeter, "cycle").Drawn.Value!.Value));
            await Check(song, 1, loop, StageRule.Loop, "it loops the verse, whose cycle it plays: set the verse's");
        }
        Console.WriteLine(string.Join(", ", counts.Select(x => $"{x.Key} {x.Value}")));
        await Assert.That(counts.GetValueOrDefault(StageRule.Breakdown)).IsEqualTo(8);
        await Assert.That(counts.GetValueOrDefault(StageRule.Excludes)).IsGreaterThan(6);
        await Assert.That(counts.GetValueOrDefault(StageRule.Absent)).IsGreaterThan(4);
        await Assert.That(counts.GetValueOrDefault(StageRule.Loop)).IsEqualTo(8);
    }

    /// <summary>
    ///     Stop time set in one appearance of a song that never stops opens it there and nowhere else, played where a part
    ///     carries its rests and told otherwise; set where the appearance's texture brings its parts in over its first phrase,
    ///     set by another value, it plays none, the rule recorded and told: in songs of a verse and a chorus with no intro and
    ///     no solo.
    /// </summary>
    [Test]
    public async Task StopTimeSet_InASongThatNeverStops_StopsThereAlone()
    {
        var (songs, stopped, thinned) = (0, 0, 0);
        foreach (var song in SongsOf(GenreOf((GenreChoices.Stops, "songs", 0), (GenreChoices.Solos, "sections", 0)), Unsoloed, 24, form: VerseChorus))
        {
            songs++;
            var key = FormOf(song).KeyOf(1);
            var steady = new Set(key, SongSets.Texture.Name, SongSets.NameOfTexture(TextureKind.Steady), null) { Appearance = AppearanceOf(song, 3) };
            var set = With(song, DeviceSet(key, SongSets.Stops, 1, 3, song), steady);
            var value = DeviceAt(set, 3, SongSets.Stops);
            await Assert.That((value.Drawn.Value, value.Used.Value, value.Rule)).IsEqualTo((0.0, 1.0, (StageRule?)null)).Because($"seed {song.Seed}");
            for (var index = 0; index < song.Map.Sections.Length; index++)
                if (index != 3)
                    await Assert.That(Traced(set, index, SongSets.Stops)).IsEqualTo(false).Because($"seed {song.Seed} at {index}");
            var notes = set.Song.Edits!.Overridden.Where(x => x.What == "note" && x.Choice == SongSets.Stops.Name && x.Rule.StartsWith("the band plays on here")).ToArray();
            await Assert.That(Traced(set, 3, SongSets.Stops) == true ? notes.Length == 0 : notes.Length == 1).IsTrue().Because($"seed {song.Seed}");
            stopped += Traced(set, 3, SongSets.Stops) == true ? 1 : 0;
            // a built texture set beside it
            var build = steady with { Option = SongSets.NameOfTexture(TextureKind.Build) };
            var built = With(song, DeviceSet(key, SongSets.Stops, 1, 3, song), build);
            if (built.Song.Edits!.Overridden.Any(x => x.What == "set" && x.Choice == SongSets.Texture.Name))
                continue;
            thinned++;
            var thin = DeviceAt(built, 3, SongSets.Stops);
            await Assert.That((thin.Used.Value, thin.Rule)).IsEqualTo((0.0, (StageRule?)StageRule.Requires)).Because($"seed {song.Seed}");
            await Assert.That(Told(built, key, SongSets.Stops, "stopTime").Select(x => x.Rule)).IsEquivalentTo(["its texture brings its parts in over its first phrase"]).Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{songs} songs set the chorus's second appearance to stop, {stopped} stopped, {thinned} thinned too");
        await Assert.That(stopped).IsGreaterThan(songs / 2);
        await Assert.That(thinned).IsGreaterThan(songs / 2);
    }

    /// <summary>
    ///     Ensemble hits set where the song ends after the section play none, the rule recorded and told; and set in a song that
    ///     never stops, into a chorus set louder, they are struck where the song goes into it, an appearance that does not told
    ///     why: in songs of a verse, a chorus and an outro that plays last.
    /// </summary>
    [Test]
    public async Task EnsembleHitsSet_StrikeIntoALouderSection_OrAreTold()
    {
        var (songs, struck) = (0, 0);
        var outro = new GivenForm(new SongStructure([0, 1, 0, 1, 2], ImmutableDictionary<int, SectionRole>.Empty.Add(0, SectionRole.Verse).Add(1, SectionRole.Chorus).Add(2, SectionRole.Outro)));
        foreach (var song in SongsOf(GenreOf((GenreChoices.Stops, "songs", 0), (GenreChoices.Solos, "sections", 0)), Unsoloed, 16, form: outro))
        {
            songs++;
            var form = FormOf(song);
            var last = With(song, DeviceSet(form.KeyOf(2), SongSets.EnsembleHits, 1));
            var value = ValueOf(last, 2, SongSets.EnsembleHits, "hits");
            // its only appearance goes into none, the rule recorded; a last section the song plays again may go into a louder one
            if (song.Map.Sections.Length == 5)
                await Assert.That((value.Drawn.Value, value.Used.Value, value.Rule, Traced(last, 4, SongSets.EnsembleHits))).IsEqualTo((0.0, 0.0, (StageRule?)StageRule.Requires, (bool?)false)).Because($"seed {song.Seed}");
            // the song's last appearance's rule among its others', a last section played twice going into itself
            await Assert.That(Told(last, form.KeyOf(2), SongSets.EnsembleHits, "hits").Single().Rule).Contains("the song ends after it: hits lead into a louder section").Because($"seed {song.Seed}");
            var louder = With(song, DeviceSet(form.KeyOf(0), SongSets.EnsembleHits, 1), new Set(form.KeyOf(1), SongSets.Energy.Name, null, 2));
            var verse = ValueOf(louder, 0, SongSets.EnsembleHits, "hits");
            await Assert.That((verse.Used.Value, verse.Rule)).IsEqualTo((1.0, (StageRule?)null)).Because($"seed {song.Seed}");
            var into = AppearancesOf(louder, 0).Where(i => Traced(louder, i, SongSets.EnsembleHits) == true).ToArray();
            struck += into.Length > 0 ? 1 : 0;
            // told where an appearance of it strikes none, by its own rule or as the band plays on, not what it reaches
            var told = louder.Song.Edits!.Overridden.Where(x => x.Choice == SongSets.EnsembleHits.Name && x.Section == form.KeyOf(0).Value
                                                                && (x.What == "set" || x.Rule.StartsWith("the band plays on here"))).ToArray();
            await Assert.That(into.Length == AppearancesOf(louder, 0).Length ? told.Length == 0 : told.Length > 0).IsTrue().Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{songs} songs set hits into their end, {struck} struck them into a louder chorus");
        // seen at offset 0: 10 of 16; at 20805000000 13 of 16
        await Assert.That(struck).IsGreaterThan(songs / 4);
    }

    // the bars of an appearance's span, each its start and end
    private static IEnumerable<(double Start, double End)> BarsOf(SectionSpan span) => Enumerable.Range(0, span.BarCount).Select(i => (span.Start + i * span.Meter.BarDuration, Math.Min(span.End, span.Start + (i + 1) * span.Meter.BarDuration)));

    /// <summary>
    ///     A section's bars free for a hat roll, no fill, build roll, stop time, drum solo nor the form's stop meeting them
    ///     (<see cref="TracePoints.HatRollBars" />), whose hi-hat strikes every 8th as the song unset plays them, over every
    ///     appearance of it, and those of them that roll as the song set plays them.
    /// </summary>
    internal static (int Bars, int Rolled) Rolled(CorpusSong unset, CorpusSong song, int id)
    {
        var rolls = song.Trace.Where(x => x.Point == TracePoints.HatRolls).SelectMany(x => (ImmutableArray<(double From, double To, int Rate)>)x.Value!).ToArray();
        var free = song.Trace.Where(x => x.Point == TracePoints.HatRollBars).SelectMany(x => (ImmutableArray<(double Start, double End)>)x.Value!).Select(x => Math.Round(x.Start, 6)).ToHashSet();
        var hat = unset.Song.Notes!.GetValueOrDefault(DrumGroups.GetTrackNumber(DrumDefinitions.HiHat))?.Select(x => x.Position).ToArray() ?? [];
        // the hat striking every 8th of it, as a roll of the half of a beat into any of its beats finds a note to roll from
        bool Strikes(double from, double to) => hat.Any(x => x >= from - 1e-9 && x < to - 1e-9);
        var bars = AppearancesOf(song, id).SelectMany(i => BarsOf(song.Map.Sections[i]))
            .Where(b => free.Contains(Math.Round(b.Start, 6)) && Enumerable.Range(0, (int)Math.Round((b.End - b.Start) * 2)).All(k => Strikes(b.Start + k / 2.0, b.Start + (k + 1) / 2.0))).ToArray();
        return (bars.Length, bars.Count(b => rolls.Any(r => r.To > b.Start + 1e-9 && r.To <= b.End + 1e-9)));
    }

    /// <summary>
    ///     A rule: hat rolls set every bar of a section roll nearly every bar of it free for one whose hi-hat strikes every 8th,
    ///     and set none roll none: in the corpus's songs whose drums keep time on a hi-hat, the share measured.
    /// </summary>
    [Test]
    public async Task HatRollsSet_EveryBar_RollEveryFreeBar()
    {
        var (songs, bars, rolled) = (0, 0, 0);
        foreach (var song in TestCorpus.Stream(48).Select(TestCorpus.Unset))
        {
            if (FreeSection(song) is not { } id || AppearancesOf(song, id).Any(i => DeviceAt(song, i, SongSets.HatRolls).Rule is not null))
                continue;
            var key = FormOf(song).KeyOf(id);
            var every = With(song, DeviceSet(key, SongSets.HatRolls, 1));
            if (AppearancesOf(song, id).Any(i => DeviceAt(every, i, SongSets.HatRolls).Rule is not null))
                continue;
            songs++;
            var (count, rolls) = Rolled(song, every, id);
            (bars, rolled) = (bars + count, rolled + rolls);
            await Assert.That(Rolled(song, With(song, DeviceSet(key, SongSets.HatRolls, 0)), id).Rolled).IsEqualTo(0).Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{songs} songs set a section's hat rolls every bar: {rolled} of {bars} free bars rolled ({rolled / (double)Math.Max(1, bars):P0})");
        // seen at offset 0: 123 of 123 free bars rolled
        await Assert.That(songs).IsGreaterThan(16);
        await Assert.That(rolled).IsGreaterThanOrEqualTo(bars * 9 / 10);
    }

    /// <summary>The appearances a song plays as solos, by their places.</summary>
    private static int[] Soloed(CorpusSong song) => [..song.Trace.Where(x => x.Point == TracePoints.Solo).Select(x => ((ValueTuple<int, SoloPlan>)x.Value!).Item1).Distinct()];

    /// <summary>
    ///     A push, stop time and ensemble hits set where a solo plays play none there: a push set a section some of whose
    ///     appearances solo is told so for them where the others push, the rule recorded where all do; stop time set an
    ///     appearance that solos plays none, the rule recorded and told; and hits set it are told: in songs of a verse and a
    ///     chorus whose later appearances solo half the time, that never stop and draw neither a push, hits nor a polymeter.
    /// </summary>
    [Test]
    public async Task ASolo_KeepsOutThePush_TheStopAndTheHits()
    {
        var (songs, partly) = (0, 0);
        const string words = "a solo plays here, over the band as it was";
        var soloing = GenreOf((GenreChoices.Solos, "sections", 0.5), (GenreChoices.Stops, "songs", 0), (GenreChoices.Push, "sections", 0), (GenreChoices.EnsembleHits, "sections", 0),
            (GenreChoices.Polymeter, "sections", 0));
        foreach (var song in SongsOf(soloing, null, 48, form: VerseChorus))
        {
            var form = FormOf(song);
            if (Soloed(song).FirstOrDefault(i => song.Map.Sections[i].SectionId == 1 && i + 1 < song.Map.Sections.Length, -1) is var at && at < 0)
                continue;
            songs++;
            var key = form.KeyOf(1);
            var pushed = With(song, DeviceSet(key, SongSets.Push, 1));
            var push = ValueOf(pushed, 1, SongSets.Push, "changes");
            var all = AppearancesOf(song, 1).All(i => Soloed(song).Contains(i));
            partly += all ? 0 : 1;
            await Assert.That((push.Used.Value, push.Rule)).IsEqualTo(all ? (0.0, (StageRule?)StageRule.Excludes) : (1.0, null)).Because($"seed {song.Seed}");
            await Assert.That(Told(pushed, key, SongSets.Push, "changes").Select(x => x.Rule)).IsEquivalentTo(["a solo plays here, over changes on the bar"]).Because($"seed {song.Seed}");
            var stopped = With(song, DeviceSet(key, SongSets.Stops, 1, at, song));
            var stop = DeviceAt(stopped, at, SongSets.Stops);
            await Assert.That((stop.Used.Value, stop.Rule)).IsEqualTo((0.0, (StageRule?)StageRule.Requires)).Because($"seed {song.Seed}");
            await Assert.That(stopped.Song.Edits!.Overridden.Where(x => x.Choice == SongSets.Stops.Name).Select(x => x.Rule)).IsEquivalentTo([words]).Because($"seed {song.Seed}");
            var hit = With(song, DeviceSet(key, SongSets.EnsembleHits, 1), new Set(form.KeyOf(0), SongSets.Energy.Name, null, 2));
            await Assert.That(Told(hit, key, SongSets.EnsembleHits, "hits").Single().Rule).Contains(words).Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{songs} songs soloing in a chorus, {partly} in some of its appearances alone");
        await Assert.That(songs).IsGreaterThan(8);
        await Assert.That(partly).IsGreaterThan(2);
    }

    /// <summary>
    ///     Stop time and ensemble hits set the first section where an intro brings the band in over it play none there, the
    ///     rules recorded or told: in songs of a verse and a chorus whose intro brings its parts in over the verse's first
    ///     phrase, that never stop.
    /// </summary>
    [Test]
    public async Task AnIntroBuildingTheFirstSection_KeepsOutItsStopAndHits()
    {
        var songs = 0;
        const string words = "the intro brings the band in over it";
        var entering = GenreOf((GenreChoices.Intro, "entries", 1), (GenreChoices.IntroWindow, "phrase", 1), (GenreChoices.Stops, "songs", 0), (GenreChoices.Solos, "sections", 0));
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 12), seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Genre: entering, Parts: Unsoloed, Form: VerseChorus, Intro: true)))))
        {
            await Assert.That(song.Map.Intro is { Kind: IntroKind.Entries, Window.IsBefore: false }).IsTrue().Because($"seed {song.Seed}");
            songs++;
            var form = FormOf(song);
            var stopped = With(song, DeviceSet(form.KeyOf(0), SongSets.Stops, 1, 0, song));
            var stop = DeviceAt(stopped, 0, SongSets.Stops);
            await Assert.That((stop.Used.Value, stop.Rule)).IsEqualTo((0.0, (StageRule?)StageRule.Requires)).Because($"seed {song.Seed}");
            await Assert.That(stopped.Song.Edits!.Overridden.Where(x => x.Choice == SongSets.Stops.Name).Select(x => x.Rule)).IsEquivalentTo([words]).Because($"seed {song.Seed}");
            var hit = With(song, DeviceSet(form.KeyOf(0), SongSets.EnsembleHits, 1), new Set(form.KeyOf(1), SongSets.Energy.Name, null, 2));
            await Assert.That(Traced(hit, 0, SongSets.EnsembleHits)).IsEqualTo(false).Because($"seed {song.Seed}");
            await Assert.That(Told(hit, form.KeyOf(0), SongSets.EnsembleHits, "hits").Single().Rule).Contains(words).Because($"seed {song.Seed}");
        }
        await Assert.That(songs).IsEqualTo(12);
    }

    /// <summary>
    ///     Ensemble hits set a section that goes into no louder one in any appearance play none, the rule recorded and told,
    ///     where none of its appearances goes into itself:
    ///     in songs of a verse set louder and a chorus set quieter, that never stop.
    /// </summary>
    [Test]
    public async Task EnsembleHitsSet_IntoNoLouderSection_PlayNone()
    {
        var (songs, refused) = (0, 0);
        foreach (var song in SongsOf(GenreOf((GenreChoices.Stops, "songs", 0), (GenreChoices.Solos, "sections", 0)), Unsoloed, 16, form: VerseChorus))
        {
            songs++;
            var form = FormOf(song);
            var set = With(song, DeviceSet(form.KeyOf(0), SongSets.EnsembleHits, 1), new Set(form.KeyOf(0), SongSets.Energy.Name, null, 2), new Set(form.KeyOf(1), SongSets.Energy.Name, null, -2));
            // but a song whose last verse plays again, going into itself, louder
            if (AppearancesOf(set, 0).Any(i => i + 1 < set.Map.Sections.Length && set.Map.Sections[i + 1].SectionId == 0))
                continue;
            refused++;
            var value = ValueOf(set, 0, SongSets.EnsembleHits, "hits");
            await Assert.That((value.Used.Value, value.Rule)).IsEqualTo((0.0, (StageRule?)StageRule.Requires)).Because($"seed {song.Seed}");
            await Assert.That(Told(set, form.KeyOf(0), SongSets.EnsembleHits, "hits").Single().Rule).Contains("hits lead into a louder section, and the next is not").Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{songs} songs set hits into a quieter chorus, {refused} striking none");
        // seen at offset 0: 8 of 16; at 20805000000 11 of 16
        await Assert.That(refused).IsGreaterThan(songs / 4);
    }

    /// <summary>Songs playing percussion alone, no snare nor hi-hat among their drums, whose drums keep time.</summary>
    private static readonly Genre Percussive = GenreOf((GenreChoices.DrumSetup, "percussion", 1), (GenreChoices.DrumJob, "groove", 1));

    /// <summary>
    ///     Ghosts set where no snare of the song's keeps the backbeat and hat rolls where its hi-hat keeps no time play none, each
    ///     rule recorded and told: in songs of percussion alone.
    /// </summary>
    [Test]
    public async Task GhostsAndRolls_WithNoSnareNorHat_PlayNone()
    {
        var songs = 0;
        foreach (var song in SongsOf(Percussive, PartsOf((TrackRole.Drum, true)), 12))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var key = FormOf(song).KeyOf(id);
            var set = With(song, DeviceSet(key, SongSets.Ghosts, 1), DeviceSet(key, SongSets.HatRolls, 1));
            foreach (var index in AppearancesOf(song, id))
            foreach (var entry in new[] { SongSets.Ghosts, SongSets.HatRolls })
            {
                var value = DeviceAt(set, index, entry);
                await Assert.That((value.Drawn.Value, value.Used.Value, value.Rule)).IsEqualTo((0.0, 0.0, (StageRule?)StageRule.Absent)).Because($"seed {song.Seed}, {entry.Name} at {index}");
            }
            await Assert.That(Told(set, key, SongSets.Ghosts, "ghosts").Select(x => x.Rule)).IsEquivalentTo(["no snare of the song's keeps the backbeat to ghost around"]).Because($"seed {song.Seed}");
            await Assert.That(Told(set, key, SongSets.HatRolls, "bars").Select(x => x.Rule)).IsEquivalentTo(["the song's hi-hat keeps no time to roll"]).Because($"seed {song.Seed}");
        }
        await Assert.That(songs).IsGreaterThan(8);
    }

    /// <summary>A part set to rest or play in a section, every appearance of it, or one.</summary>
    private static Set PlaysSet(SectionKey key, TrackRole part, double value, int? appearance = null, CorpusSong? song = null) =>
        new(key, SongSets.Plays.Name, GenreChoices.Name(part.ToString()), value) { Appearance = appearance is { } at ? AppearanceOf(song!, at) : null };

    /// <summary>
    ///     Ghosts, hat rolls and a polymeter set where the parts they play on rest play none: a section whose drums are set to rest
    ///     in every appearance ghosts and rolls in none, the rule recorded and told; one whose drums rest in one appearance of
    ///     it ghosts in the others, told for that one, or none where theirs rest too; and a polymeter set where every part its cycle plays on rests plays none,
    ///     the rule recorded and told: in songs that never stop, a riff and a bass among their parts, whose drums ghost and
    ///     roll where they play, and songs whose pad holds the harmony, no chords.
    /// </summary>
    [Test]
    public async Task ADevice_WhereItsPartsRest_PlaysNone()
    {
        var (songs, partly, cycles) = (0, 0, 0);
        const string rests = "the drums rest here";
        foreach (var song in SongsOf(Pushing, RiffAndBass, 48))
        {
            if (FreeSection(song) is not { } id)
                continue;
            var key = FormOf(song).KeyOf(id);
            // a song whose snare keeps the backbeat and whose hi-hat keeps time, ghosting and rolling there where its drums play
            if (With(song, DeviceSet(key, SongSets.Ghosts, 1), DeviceSet(key, SongSets.HatRolls, 1)).Song.Edits!.Overridden.Any(x => x.What == "set"))
                continue;
            var resting = With(song, PlaysSet(key, TrackRole.Drum, 0), DeviceSet(key, SongSets.Ghosts, 1), DeviceSet(key, SongSets.HatRolls, 1));
            if (resting.Song.Edits!.Overridden.Any(x => x.Choice == SongSets.Plays.Name))
                continue;
            songs++;
            var ghosts = ValueOf(resting, id, SongSets.Ghosts, "ghosts");
            await Assert.That((ghosts.Used.Value, ghosts.Rule)).IsEqualTo((0.0, (StageRule?)StageRule.Absent)).Because($"seed {song.Seed}");
            foreach (var index in AppearancesOf(song, id))
                await Assert.That(DeviceAt(resting, index, SongSets.HatRolls).Rule).IsEqualTo(StageRule.Absent).Because($"seed {song.Seed} at {index}");
            await Assert.That(Told(resting, key, SongSets.Ghosts, "ghosts").Select(x => x.Rule)).IsEquivalentTo([rests]).Because($"seed {song.Seed}");
            await Assert.That(Told(resting, key, SongSets.HatRolls, "bars").Select(x => x.Rule)).IsEquivalentTo([rests]).Because($"seed {song.Seed}");
            // the drums resting in one appearance of several
            if (AppearancesOf(song, id) is [var first, _, ..])
            {
                var one = With(song, PlaysSet(key, TrackRole.Drum, 0, first, song), DeviceSet(key, SongSets.Ghosts, 1));
                if (!one.Song.Edits!.Overridden.Any(x => x.Choice == SongSets.Plays.Name))
                {
                    // the others ghosting, or none where their drums rest too, the rule recorded
                    var some = ValueOf(one, id, SongSets.Ghosts, "ghosts");
                    await Assert.That((some.Used.Value, some.Rule) is (1.0, null) or (0.0, StageRule.Absent)).IsTrue().Because($"seed {song.Seed}");
                    partly += some.Used.Value == 1 ? 1 : 0;
                    await Assert.That(Told(one, key, SongSets.Ghosts, "ghosts").Single().Rule).Contains(rests).Because($"seed {song.Seed}");
                    await Assert.That(Told(one, key, SongSets.Ghosts, "ghosts").Select(x => x.Rule)).IsEquivalentTo([rests]).Because($"seed {song.Seed}");
                }
            }
        }
        // every part a cycle plays on resting, its riff, its bass and its drums, the pad holding the harmony, no chords
        foreach (var song in SongsOf(Pushing, PartsOf((TrackRole.Riff, true), (TrackRole.Bass, true), (TrackRole.Drum, true), (TrackRole.Pad, true), (TrackRole.Chords, false)), 24))
        {
            if (FreeSection(song) is not { } id)
                continue;
            var key = FormOf(song).KeyOf(id);
            var still = With(song, PlaysSet(key, TrackRole.Drum, 0), PlaysSet(key, TrackRole.Riff, 0), PlaysSet(key, TrackRole.Bass, 0), DeviceSet(key, SongSets.Polymeter, 1));
            if (still.Song.Edits!.Overridden.Any(x => x.Choice == SongSets.Plays.Name))
                continue;
            cycles++;
            var cycle = ValueOf(still, id, SongSets.Polymeter, "cycle");
            await Assert.That((cycle.Used.Value, cycle.Rule)).IsEqualTo((0.0, (StageRule?)StageRule.Absent)).Because($"seed {song.Seed}");
            await Assert.That(Told(still, key, SongSets.Polymeter, "cycle").Select(x => x.Rule)).IsEquivalentTo(["no part that plays its cycle plays here, resting or left out by its texture"])
                .Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{songs} songs resting a section's drums, {partly} in one appearance, {cycles} every part a cycle plays on");
        await Assert.That(songs).IsGreaterThan(12);
        await Assert.That(partly).IsGreaterThan(4);
        await Assert.That(cycles).IsGreaterThan(8);
    }

    /// <summary>
    ///     A device of a section's landing set one appearance makes it a variant of its section, playing the set, every other
    ///     appearance's device as it was, recorded as it was but a push or hits every appearance left of the section refuses,
    ///     recorded where it was told, and the values its rules would refuse were they set, which read the appearances left, as
    ///     where they all rest; one of a stage's set one appearance makes none.
    /// </summary>
    [Test]
    public async Task AnAppearancesOwnDevice_MakesAVariant_WhereItsSectionDecidesIt()
    {
        var songs = 0;
        foreach (var song in TestCorpus.Stream(48).Select(TestCorpus.Unset))
        {
            var spans = song.Map.Sections;
            if (FreeSection(song, id => spans.Count(x => x.SectionId == id) > 1) is not { } id)
                continue;
            songs++;
            var at = AppearancesOf(song, id).Last();
            var key = FormOf(song).KeyOf(id);
            var push = DeviceAt(song, at, SongSets.Push);
            var set = With(song, DeviceSet(key, SongSets.Push, OtherThan(push), at, song));
            await Assert.That(set.Variants).IsEquivalentTo(song.Variants.Add(at)).Because($"seed {song.Seed}");
            var value = DeviceAt(set, at, SongSets.Push);
            await Assert.That(value.Used.Value == OtherThan(push) || value.Rule is not null).IsTrue().Because($"seed {song.Seed}");
            // the pushes and hits as they play, as a refusal of every appearance left in the section's own variant, a solo's or
            // one going into no louder section, is recorded on it where it was told of each before
            double[] Pushed(CorpusSong x, int i) => [..x.Trace.Where(t => t.Point == TracePoints.PushedChanges).SelectMany(t => (ImmutableArray<double>)t.Value!).Where(spans[i].IsWithin)];
            for (var i = 0; i < spans.Length; i++)
                if (i != at)
                    foreach (var (entry, _) in Devices)
                        if (entry == SongSets.Push)
                            await Assert.That(Pushed(set, i)).IsEquivalentTo(Pushed(song, i)).Because($"seed {song.Seed}, push at {i}");
                        else if (entry == SongSets.EnsembleHits)
                            await Assert.That(Traced(set, i, entry)).IsEqualTo(Traced(song, i, entry)).Because($"seed {song.Seed}, hits at {i}");
                        else
                            await Assert.That(DeviceAt(set, i, entry) with { Refused = [] }).IsEqualTo(DeviceAt(song, i, entry) with { Refused = [] })
                                .Because($"seed {song.Seed}, {entry.Name} at {i}");
            var stop = With(song, DeviceSet(key, SongSets.Stops, OtherThan(DeviceAt(song, at, SongSets.Stops)), at, song));
            await Assert.That(stop.Variants).IsEquivalentTo(song.Variants).Because($"seed {song.Seed}");
        }
        await Assert.That(songs).IsGreaterThan(16);
    }

    /// <summary>A value set drawn of every device's kind, among the others, over many draws: each a value of its entry the song checks, a switch's on and off, a share of bars at its every step.</summary>
    [Test]
    public async Task DrawSet_DrawsEveryDrumDevice()
    {
        var form = FormOf(TestCorpus.Get(0));
        var chords = form.SectionIds.Distinct().ToDictionary(x => x, _ => 4);
        Set[] drawn = [..Enumerable.Range(0, 3000).Select(seed => FormEdits.DrawSet(new GenerationContext((ulong)seed), form, chords, SongSets.DrumRoleDevices))];
        foreach (var set in drawn)
            SongSets.Check([set]);
        foreach (var entry in SongSets.DrumDevices)
            await Assert.That(drawn.Where(x => x.Choice == entry.Name).Select(x => x.Value).Distinct().Count()).IsEqualTo(entry.Kind == SetKind.Switch ? 2 : 5).Because(entry.Name);
    }
}
