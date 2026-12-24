using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;
using static Rmg.Tests.Sets.DrumDeviceValueTest;
using static Rmg.Tests.Sets.LineDeviceValueTest;

namespace Rmg.Tests.Sets;

/// <summary>
///     A device of a section's lines or harmony that a stage decides set (<see cref="SongSets.StageDevices" />): its pedal, its
///     inner line and suspension, its call and response, the solo part's answers and the lines' stacked notes, as the editor
///     sets them, and the record of what it drew and played and the rule that played a set otherwise (<see cref="SectionValueTrace" />).
///     Each song starts as no set has it (<see cref="TestCorpus.Unset" />), an edited corpus's own left out; each rule's case made
///     by the song given, another set or the genre, never found among songs.
/// </summary>
public sealed class StageDeviceValueTest
{
    /// <summary>Every option of the devices, a switch's each, the pedal by none, as its record names it.</summary>
    internal static readonly (Settable Entry, string? Option)[] Devices =
        [..SongSets.StageDevices.SelectMany(e => e.Kind == SetKind.Switch ? e.Options.Select(o => (e, (string?)o)) : [(e, (string?)null)])];

    /// <summary>What an appearance drew and played of a device, by its place among the song's sections: a section's landing as its variant or section made it, a stage's its own.</summary>
    internal static SectionValueTrace StageAt(CorpusSong song, int index, Settable entry, string? option) => entry.Landing == SetLanding.Stage
        ? song.Trace.Concat(song.VariantTrace).Where(x => x.Point == TracePoints.SectionValue).Select(x => (SectionValueTrace)x.Value!)
            .Single(x => x.Choice == entry.Name && x.Option == option && x.Appearance == index)
        : ValueAt(song, index, entry, option);

    /// <summary>A genre whose sections play every device of the stages' half the time, its pedals at any place alike, the songs' own everywhere else.</summary>
    internal static readonly Genre StageHalves = GenrePresets.Checked(new(new (GenreChoice Choice, string Option, double Chance)[]
        {
            (GenreChoices.HarmonyDevices, "innerLine", 0.5), (GenreChoices.HarmonyDevices, "suspension", 0.5), (GenreChoices.HarmonyDevices, "pedal", 0.5),
            (GenreChoices.SectionPedal, "home", 1), (GenreChoices.SectionPedal, "dominant", 1), (GenreChoices.SectionPedal, "drone", 1), (GenreChoices.CallAndResponse, "sections", 0.5),
            (GenreChoices.SoloAnswers, "sections", 0.5), (GenreChoices.LineChords, "riff", 0.5), (GenreChoices.LineChords, "melody", 0.5)
        }.GroupBy(x => x.Choice.Name).ToImmutableDictionary(x => x.Key, x => x.ToImmutableDictionary(o => o.Option, o => new ByConvention(o.Chance, o.Chance, o.Chance)))));

    /// <summary>The parts every device of the stages' plays on: a riff, a melody, a bass and the solo part, the counter-melody left out so that the solo part may answer.</summary>
    internal static readonly ImmutableDictionary<TrackRole, bool> Answering = PartsOf((TrackRole.Riff, true), (TrackRole.Melody, true), (TrackRole.Bass, true), (TrackRole.Solo, true),
        (TrackRole.CounterMelody, false));

    // the corpus's songs and songs playing every device half the time
    internal static IEnumerable<CorpusSong> Mixed(int corpus, int halves) => TestCorpus.Stream(corpus).Select(TestCorpus.Unset).Concat(SongsOf(StageHalves, Answering, halves));

    /// <summary>
    ///     Every section set every device of a section's landing at what it drew, for every appearance, an appearance made as a
    ///     variant of its own at what it drew itself where that is otherwise, and every appearance set a device it decides itself
    ///     at what it drew, plays the song as it was, note for note, and is never told played otherwise: in the corpus's songs and
    ///     in songs that play every device half the time.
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
                ..PlayedOf(song).SelectMany(id => sections.Select(x => SetOf(form.KeyOf(id), x.Entry, x.Option, ValueOf(song, id, x.Entry, x.Option).Drawn))),
                ..song.Variants.Order().SelectMany(i => sections.Where(x => ValueAt(song, i, x.Entry, x.Option).Drawn != ValueOf(song, song.Map.Sections[i].SectionId, x.Entry, x.Option).Drawn)
                    .Select(x => SetOf(form.KeyOf(song.Map.Sections[i].SectionId), x.Entry, x.Option, ValueAt(song, i, x.Entry, x.Option).Drawn) with { Appearance = AppearanceOf(song, i) })),
                ..Enumerable.Range(0, song.Map.Sections.Length).SelectMany(i => stages.Select(x =>
                    SetOf(form.KeyOf(song.Map.Sections[i].SectionId), x.Entry, x.Option, StageAt(song, i, x.Entry, x.Option).Drawn) with { Appearance = AppearanceOf(song, i) }))
            ];
            on += sets.Count(x => x.Value == 1 || x.Option is "home" or "dominant" or "drone");
            var set = With(song, sets);
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
            await Assert.That(set.Song.Edits!.Overridden.Where(x => x.What == "set" && SongSets.StageDevices.Any(e => e.Name == x.Choice)).Select(x => $"{x.Choice}: {x.Rule}"))
                .IsEmpty().Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{on} devices set on as drawn");
        await Assert.That(on).IsGreaterThan(32);
    }

    // the notes an appearance's stretch plays of a part
    private static TimelineItem<RealizedNote>[] NotesOf(CorpusSong song, TrackRole role, SectionSpan span) =>
        song.Song.Notes!.TryGetValue(song.Track(role), out var notes) ? [..notes.Where(x => x.IsWithin(span.Start, span.End))] : [];

    // whether any note of an appearance's stretch has a state kind other than none
    private static bool Any(CorpusSong song, SectionSpan span, StateKind<int> kind) =>
        song.Song.Notes!.Values.Any(notes => notes.Any(x => x.IsWithin(span.Start, span.End) && x.Value.State.GetStateValue(kind) != 0));

    /// <summary>
    ///     Whether an appearance plays a device as set on, as its notes have it in any stretch it plays as: a held pedal note in the bass or the pad; a step
    ///     of an inner line or a suspension in its chords' state; the melody resting in a phrase's second half its answerer
    ///     plays; an answer on the solo part's track; a stacked note of the riff or the melody.
    /// </summary>
    private static bool Heard(CorpusSong song, int index, Settable entry, string? option) =>
        song.Map.Plays.Where(x => x.Index == index && !x.IsEnding).Any(x => HeardIn(song, x.Span, entry, option));

    // whether a stretch an appearance plays as, its own or an intro's window, plays a device as set on
    private static bool HeardIn(CorpusSong song, SectionSpan span, Settable entry, string? option)
    {
        if (entry == SongSets.Pedal)
            return NotesOf(song, TrackRole.Bass, span).Concat(NotesOf(song, TrackRole.Pad, span)).Any(x => x.Value.State.GetStateValue(CompositionStateKinds.Pedal) > 0);
        if (entry == SongSets.InnerHarmony)
            return Any(song, span, option == "innerLine" ? CompositionStateKinds.InnerLine : CompositionStateKinds.Suspension);
        if (entry == SongSets.CallAndResponse)
            // the second half's first bar, as a pickup into the next phrase may sound in its last
            return span.Phrases.Any(p => p.Start + span.Meter.PhraseBars / 2 * span.Meter.BarDuration is var half
                                         && !NotesOf(song, TrackRole.Melody, span).Any(x => x.IsWithin(half, half + span.Meter.BarDuration) && x.Value.State.GetStateValue(CompositionStateKinds.Walk) == 0)
                                         && NotesOf(song, TrackRole.Melody, span).Any(x => x.IsWithin(p.Start, half)));
        if (entry == SongSets.SoloAnswers)
            return NotesOf(song, TrackRole.Solo, span).Any(x => x.Value.State.GetStateValue(CompositionStateKinds.LineAnswer) > 0);
        // a stack written and sounded: an instrument of one note at a time gives it up as it plays it
        return NotesOf(song, option == "riff" ? TrackRole.Riff : TrackRole.Melody, span).Any(x => x.Value.State.GetStateValue(CompositionStateKinds.LineVoices) > 1 && x.Value.Pitches.Length > 1);
    }

    /// <summary>
    ///     A section, neither the first nor a loop, set every device otherwise than it drew plays each as set or by a rule its
    ///     record names, told where it does or where an appearance of it plays it otherwise by its own; its pedal, its inner line,
    ///     its suspension and its call traced as it plays them; each device set on heard in its notes in some of the appearances
    ///     that play it, no more than as many as play it where it is set off; and every other section draws and plays its devices
    ///     as it did: in the corpus's songs and in songs that play every device half the time.
    /// </summary>
    [Test]
    public async Task EveryDeviceSetOtherwise_PlaysAsSet_OrByItsRecordedRule()
    {
        var (songs, sets, ruled) = (0, 0, 0);
        var heard = Devices.ToDictionary(x => x, _ => (On: 0, Heard: 0));
        foreach (var song in Mixed(32, 16))
        {
            if (FreeSection(song) is not { } id)
                continue;
            songs++;
            var key = FormOf(song).KeyOf(id);
            var at = AppearancesOf(song, id);
            var given = Devices.ToDictionary(x => x, x => Other(x.Entry, x.Option, StageAt(song, at[0], x.Entry, x.Option).Drawn));
            var set = With(song, [..Devices.Select(x => SetOf(key, x.Entry, x.Option, given[x]))]);
            foreach (var x in Devices)
            {
                var rules = 0;
                var told = Told(set, key, x.Entry, x.Option);
                foreach (var index in at)
                {
                    var because = $"seed {song.Seed}, {x.Entry.Name} {x.Option} at {index}";
                    var played = StageAt(set, index, x.Entry, x.Option);
                    await Assert.That(played.Used == given[x] ? played.Rule is null : played.Rule is not null).IsTrue().Because(because);
                    rules += played.Rule is null ? 0 : 1;
                    var plays = played.Used is { Value: 1 } or { Option: "home" or "dominant" or "drone" };
                    if (x.Entry == SongSets.Pedal)
                        await Assert.That(!plays || (PedalPlace?)set.EntryAt(TracePoints.SectionPedal, index)!.Value == SongSets.PedalOf(played.Used.Option!)).IsTrue().Because(because);
                    else if (x.Entry == SongSets.InnerHarmony)
                        await Assert.That((bool)set.EntryAt(x.Option == "innerLine" ? TracePoints.InnerLines : TracePoints.Suspensions, index)!.Value!).IsEqualTo(plays).Because(because);
                    else if (x.Entry == SongSets.CallAndResponse)
                        await Assert.That(!plays || (bool)set.EntryAt(TracePoints.CallAndResponse, index)!.Value!).IsTrue().Because(because);
                    if (!plays || played.Drawn == played.Used)
                        continue;
                    var count = heard[x];
                    var sounds = Heard(set, index, x.Entry, x.Option);
                    heard[x] = (count.On + 1, count.Heard + (sounds ? 1 : 0));
                    // an inner line and a call set on and told played otherwise nowhere sound in every appearance; a suspension
                    // in those its chords draw to suspend, its cadence's always and the others now and then, below
                    if (told.Length == 0 && (x is { Entry.Name: "harmonyDevices", Option: "innerLine" } || x.Entry == SongSets.CallAndResponse))
                        await Assert.That(sounds).IsTrue().Because($"{because}: set on, recorded played, not heard");
                }
                sets++;
                ruled += rules > 0 ? 1 : 0;
                await Assert.That(told.Length).IsLessThanOrEqualTo(1).Because($"seed {song.Seed}, {x.Entry.Name} {x.Option}");
                // one of a part the song leaves out told not applied, for want of the part, in place of played otherwise
                var isApplied = set.Song.Edits!.NotApplied.All(y => y.Choice != x.Entry.Name || y.Part != x.Option);
                if (rules > 0)
                    await Assert.That(told.Length).IsEqualTo(isApplied ? 1 : 0).Because($"seed {song.Seed}, {x.Entry.Name} {x.Option}");
            }
            foreach (var other in PlayedOf(song).Where(x => x != id))
            foreach (var x in Devices.Where(x => x.Entry.Landing == SetLanding.Section))
                await Assert.That(ValueOf(set, other, x.Entry, x.Option)).IsEqualTo(ValueOf(song, other, x.Entry, x.Option)).Because($"seed {song.Seed}, {x.Entry.Name} {x.Option} in section {other}");
            foreach (var index in Enumerable.Range(0, song.Map.Sections.Length).Where(i => song.Map.Sections[i].SectionId != id))
            foreach (var x in Devices.Where(x => x.Entry.Landing == SetLanding.Stage))
                await Assert.That(StageAt(set, index, x.Entry, x.Option)).IsEqualTo(StageAt(song, index, x.Entry, x.Option)).Because($"seed {song.Seed}, {x.Entry.Name} {x.Option} at {index}");
        }
        Console.WriteLine($"{songs} songs set a section every device otherwise: {sets} sets, {ruled} played otherwise by a rule; heard where set on: "
                          + string.Join(", ", heard.Select(x => $"{x.Key.Entry.Name} {x.Key.Option} {x.Value.Heard} of {x.Value.On}")));
        await Assert.That(songs).IsGreaterThan(32);
        // a suspension set on heard in many appearances that play it, as its chords draw (seen 44 of 87 at offset 0 and 31 of 52
        // at 20806000000)
        var suspended = heard[(SongSets.InnerHarmony, "suspension")];
        await Assert.That(suspended.Heard).IsGreaterThan(suspended.On / 4);
        // each device set on heard somewhere it plays
        foreach (var (device, count) in heard)
            await Assert.That(count.Heard).IsGreaterThan(0).Because($"{device.Entry.Name} {device.Option}: {count.Heard} of {count.On}");
    }

    /// <summary>A genre whose every section is one phrase of three bars, so that no phrase splits in two, its sections never calling.</summary>
    private static readonly Genre ThreeBars = GenrePresets.Checked(new(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>>.Empty
        .Add(GenreChoices.Phrases.Name, ImmutableDictionary<string, ByConvention>.Empty.Add(GenreChoices.PhrasesName(1), new ByConvention(1, 1, 1)))
        .Add(GenreChoices.PhraseBars.Name, ImmutableDictionary<string, ByConvention>.Empty.Add(PhraseLengths.NameOf(3), new ByConvention(1, 1, 1)))
        .Add(GenreChoices.CallAndResponse.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("sections", new ByConvention(0, 0, 0)))));

    /// <summary>
    ///     Call and response set on where a section's phrases are three bars, with no half to answer, plays none, the rule
    ///     recorded and told, and is offered off before it is set; set on in a chorus of even phrases, it calls there: in songs
    ///     of three-bar phrases and in the corpus's songs given a verse and a chorus.
    /// </summary>
    [Test]
    public async Task CallAndResponseSet_WhereItsPhrasesHaveNoHalf_PlaysNone()
    {
        var (odd, called) = (0, 0);
        foreach (var song in SongsOf(ThreeBars, Answering, 16))
        {
            if (FreeSection(song) is not { } id)
                continue;
            odd++;
            var at = AppearancesOf(song, id);
            await Assert.That(StageAt(song, at[0], SongSets.CallAndResponse, "calls").Refused).IsEquivalentTo([new RefusedValue(new SetValue("calls", 1), StageRule.Requires)])
                .Because($"seed {song.Seed}");
            var key = FormOf(song).KeyOf(id);
            var set = With(song, SetOf(key, SongSets.CallAndResponse, "calls", new SetValue("calls", 1)));
            foreach (var index in at)
                await Assert.That((StageAt(set, index, SongSets.CallAndResponse, "calls").Used.Value, StageAt(set, index, SongSets.CallAndResponse, "calls").Rule))
                    .IsEqualTo((0.0, (StageRule?)StageRule.Requires)).Because($"seed {song.Seed}");
            await Assert.That(Told(set, key, SongSets.CallAndResponse, "calls").Select(x => x.Rule)).IsEquivalentTo(["its phrases are of an odd number of bars, with no half to answer"])
                .Because($"seed {song.Seed}");
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
        }
        foreach (var song in SongsOf(StageHalves, Answering, 16, form: VerseChorus))
        {
            var chorus = AppearancesOf(song, 1);
            if (ValueOf(song, 1, SongSets.CallAndResponse, "calls").Refused.Any(x => x.Value.Value == 1))
                continue;
            var set = With(song, SetOf(FormOf(song).KeyOf(1), SongSets.CallAndResponse, "calls", new SetValue("calls", 1)));
            var value = ValueOf(set, 1, SongSets.CallAndResponse, "calls");
            await Assert.That((value.Used.Value, value.Rule)).IsEqualTo((1.0, (StageRule?)null)).Because($"seed {song.Seed}");
            called += chorus.Count(i => Heard(set, i, SongSets.CallAndResponse, "calls")) > 0 ? 1 : 0;
        }
        Console.WriteLine($"{odd} songs of three-bar phrases set to call, {called} choruses set to call heard calling");
        await Assert.That(odd).IsGreaterThan(8);
        await Assert.That(called).IsGreaterThan(4);
    }

    /// <summary>
    ///     The riff set to land on a chord in an appearance whose riff is set an instrument that plays one note at a time, a
    ///     flute, stacks none there, the song played as unset, the rule recorded and told by the instrument, and is offered off there before it is set: in
    ///     songs with a riff on an instrument that plays chords.
    /// </summary>
    [Test]
    public async Task LineChordsSet_OnAnInstrumentPlayingOneNote_StackNone()
    {
        var songs = 0;
        var instrument = SongSets.Instruments[TrackRole.Riff];
        await Assert.That(instrument.Options).Contains("flute");
        foreach (var song in SongsOf(StageHalves, Answering, 32))
        {
            if (FreeSection(song) is not { } id || StageAt(song, AppearancesOf(song, id)[0], SongSets.LineChords, "riff").Refused.Length > 0)
                continue;
            var index = AppearancesOf(song, id)[0];
            var key = FormOf(song).KeyOf(id);
            var appearance = AppearanceOf(song, index);
            var flute = With(song, new Set(key, instrument.Name, "flute", null) { Appearance = appearance });
            // where its form holds the riff to its own, a heavy section's, the flute set is not played
            if (StageAt(flute, index, instrument, null).Used.Option != "flute")
                continue;
            songs++;
            await Assert.That(StageAt(flute, index, SongSets.LineChords, "riff").Refused).IsEquivalentTo([new RefusedValue(new SetValue("riff", 1), StageRule.Requires)])
                .Because($"seed {song.Seed}");
            var set = With(flute, SetOf(key, SongSets.LineChords, "riff", new SetValue("riff", 1)) with { Appearance = appearance });
            var value = StageAt(set, index, SongSets.LineChords, "riff");
            await Assert.That((value.Used.Value, value.Rule)).IsEqualTo((0.0, (StageRule?)StageRule.Requires)).Because($"seed {song.Seed}");
            await Assert.That(set.Song.Edits!.Overridden.Where(x => x.What == "set" && x.Choice == SongSets.LineChords.Name).Select(x => x.Rule))
                .IsEquivalentTo(["a flute plays one note at a time"]).Because($"seed {song.Seed}");
            // the set adding no stack the flute would play
            await Assert.That(Midi(set).SequenceEqual(Midi(flute))).IsTrue().Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{songs} songs set the riff's chord on a flute");
        await Assert.That(songs).IsGreaterThan(8);
    }

    /// <summary>
    ///     A pedal set where the section vamps on its home, one chord under any span, holds none, the vamp's rule recorded and told;
    ///     and a pedal, an inner line, a suspension, call and response, the solo part's answers and the lines' stacked notes set
    ///     in a song that leaves out every part they play on hold none, absent: in songs set a vamp, and in songs given no bass,
    ///     pad, riff, melody's answerer nor solo part.
    /// </summary>
    [Test]
    public async Task APedalUnderAVamp_AndDevicesWithNoPart_PlayNone()
    {
        var vamps = 0;
        foreach (var song in TestCorpus.Stream(24).Select(TestCorpus.Unset))
        {
            if (FreeSection(song) is not { } id || song.Absent.Contains(TrackRole.Bass) && song.Absent.Contains(TrackRole.Pad))
                continue;
            var key = FormOf(song).KeyOf(id);
            var set = With(song, DeviceSet(key, SongSets.Vamp, 1), SetOf(key, SongSets.Pedal, null, new SetValue("home", null)));
            var value = ValueOf(set, id, SongSets.Pedal, null);
            // a chord off the home in its first phrase, as a key change's preparation brings, gives the pedal a change to hold under
            var common = set.Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
            if (AppearancesOf(set, id).Select(i => set.Map.Sections[i]).Any(span => common.GetStateTimeline(StateKinds.ChordChange)
                    .Where(x => x.Position > span.Start + 1e-9 && x.Position < span.Phrases.First().End - 1e-9)
                    .Any(x => common.GetEffectiveStateMapAt(x.Position).GetStateValue(StateKinds.ChordRoot) != common.GetEffectiveStateMapAt(span.Start).GetStateValue(StateKinds.ChordRoot))))
            {
                await Assert.That((value.Used.Option, value.Rule)).IsEqualTo(("home", (StageRule?)null)).Because($"seed {song.Seed}");
                continue;
            }
            vamps++;
            await Assert.That((value.Used.Option, value.Rule)).IsEqualTo(("none", (StageRule?)StageRule.Vamp)).Because($"seed {song.Seed}");
            await Assert.That(Told(set, key, SongSets.Pedal, null).Select(x => x.Rule)).IsEquivalentTo(["the section vamps on its home: one chord, nothing to hold a pedal under"])
                .Because($"seed {song.Seed}");
        }
        var absent = 0;
        var none = PartsOf((TrackRole.Bass, false), (TrackRole.Pad, false), (TrackRole.Riff, false), (TrackRole.CounterMelody, false), (TrackRole.Solo, false));
        foreach (var song in SongsOf(StageHalves, none, 16))
        {
            if (FreeSection(song) is not { } id)
                continue;
            absent++;
            var key = FormOf(song).KeyOf(id);
            var at = AppearancesOf(song, id);
            (Settable Entry, string? Option, SetValue Value)[] given =
            [
                (SongSets.Pedal, null, new SetValue("home", null)), (SongSets.CallAndResponse, "calls", new SetValue("calls", 1)),
                (SongSets.SoloAnswers, "answers", new SetValue("answers", 1)), (SongSets.LineChords, "riff", new SetValue("riff", 1))
            ];
            var set = With(song, [..given.Select(x => SetOf(key, x.Entry, x.Option, x.Value))]);
            foreach (var (entry, option, _) in given)
            foreach (var index in at)
            {
                var value = StageAt(set, index, entry, option);
                await Assert.That(value.Used).IsEqualTo(entry == SongSets.Pedal ? new SetValue("none", null) : new SetValue(option, 0)).Because($"seed {song.Seed}, {entry.Name} at {index}");
                // call and response in phrases of an odd number of bars refused by their halves first, and where a solo plays
                // every appearance by the solo
                await Assert.That(entry == SongSets.CallAndResponse && set.Map.Sections[index].Meter.PhraseBars % 2 != 0 ? value.Rule == StageRule.Requires
                    : entry == SongSets.CallAndResponse ? value.Rule is StageRule.Absent or StageRule.Excludes
                    : value.Rule == StageRule.Absent).IsTrue().Because($"seed {song.Seed}, {entry.Name} at {index}: {value.Rule}");
            }
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{vamps} songs set a pedal under a vamp, {absent} with no part to play the devices");
        await Assert.That(vamps).IsGreaterThan(12);
        await Assert.That(absent).IsGreaterThan(8);
    }

    /// <summary>
    ///     A loop holds the pedal of the section it loops, whatever it is set, the rule recorded and told where the set differs:
    ///     each song's chorus looping its verse, the song's first.
    /// </summary>
    [Test]
    public async Task ALoop_HoldsItsSourcesPedal()
    {
        var (loops, ruled) = (0, 0);
        foreach (var song in SongsOf(Looping, Answering, 24, form: VerseChorus))
        {
            if (!song.Trace.Any(x => x.Point == TracePoints.LinesFrom && x.Section == 1))
                continue;
            loops++;
            var key = FormOf(song).KeyOf(1);
            var drawn = ValueOf(song, 1, SongSets.Pedal, null);
            await Assert.That(drawn.Drawn).IsEqualTo(drawn.Used).Because($"seed {song.Seed}");
            var given = Other(SongSets.Pedal, null, drawn.Used);
            var set = With(song, SetOf(key, SongSets.Pedal, null, given));
            var value = ValueOf(set, 1, SongSets.Pedal, null);
            await Assert.That(value with { Refused = [] }).IsEqualTo(drawn with { Rule = value.Rule, Refused = [] }).Because($"seed {song.Seed}");
            await Assert.That(value.Rule).IsNotNull().Because($"seed {song.Seed}");
            if (value.Rule == StageRule.Loop)
            {
                ruled++;
                await Assert.That(Told(set, key, SongSets.Pedal, null).Select(x => x.Rule)).IsEquivalentTo(["it loops the verse, whose pedal it holds: set the verse's"]).Because($"seed {song.Seed}");
            }
            await Assert.That(Midi(set).SequenceEqual(Midi(song))).IsTrue().Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{loops} songs set a loop's pedal, {ruled} by the loop's rule");
        await Assert.That(loops).IsGreaterThan(16);
        await Assert.That(ruled).IsGreaterThan(8);
    }

    /// <summary>
    ///     A device of a section's landing set one appearance makes it a variant of its section, playing the set, every other
    ///     appearance's devices as they were; one of a stage's set one appearance makes none, playing the set there alone. A
    ///     section another of whose appearances plays as itself after the set: where every one is a variant, an edited song's
    ///     take making the others, a figure's slots are each variant's own rather than the section's, which its first
    ///     appearance as itself decided (<c>ArpeggioSlots</c>; seed 6 at offset 20806000000).
    /// </summary>
    [Test]
    public async Task AnAppearancesOwnDevice_MakesAVariant_WhereItsSectionDecidesIt()
    {
        var songs = 0;
        foreach (var song in Mixed(24, 16))
        {
            var spans = song.Map.Sections;
            if (FreeSection(song, id => Enumerable.Range(0, spans.Length).Count(i => spans[i].SectionId == id && !song.Variants.Contains(i)) > 1) is not { } id)
                continue;
            songs++;
            var at = AppearancesOf(song, id).Last();
            var key = FormOf(song).KeyOf(id);
            var pedal = Other(SongSets.Pedal, null, StageAt(song, at, SongSets.Pedal, null).Drawn);
            var set = With(song, SetOf(key, SongSets.Pedal, null, pedal) with { Appearance = AppearanceOf(song, at) });
            await Assert.That(set.Variants).IsEquivalentTo(song.Variants.Add(at)).Because($"seed {song.Seed}");
            var value = StageAt(set, at, SongSets.Pedal, null);
            await Assert.That(value.Used == pedal || value.Rule is not null).IsTrue().Because($"seed {song.Seed}");
            // another section's records as they were; the set section's other appearances, whose record a rule may now read over
            // fewer stretches, playing their devices as they did
            for (var i = 0; i < spans.Length; i++)
                if (spans[i].SectionId != id)
                    foreach (var (entry, option) in Devices)
                        await Assert.That(StageAt(set, i, entry, option) with { Refused = [] }).IsEqualTo(StageAt(song, i, entry, option) with { Refused = [] })
                            .Because($"seed {song.Seed}, {entry.Name} {option} at {i}");
                else if (i != at)
                {
                    foreach (var point in new[] { TracePoints.SectionPedal, TracePoints.CallAndResponse })
                        await Assert.That(set.EntryAt(point, i)?.Value).IsEqualTo(song.EntryAt(point, i)?.Value).Because($"seed {song.Seed}, {point} at {i}");
                    // its notes as they were, but one leading into the appearance set
                    if (i + 1 != at)
                        await Assert.That(NotesAt(set, i)).IsEqualTo(NotesAt(song, i)).Because($"seed {song.Seed}, the notes at {i}");
                }
            var answers = Other(SongSets.SoloAnswers, "answers", StageAt(song, at, SongSets.SoloAnswers, "answers").Drawn);
            var answered = With(song, SetOf(key, SongSets.SoloAnswers, "answers", answers) with { Appearance = AppearanceOf(song, at) });
            await Assert.That(answered.Variants).IsEquivalentTo(song.Variants).Because($"seed {song.Seed}");
            var played = StageAt(answered, at, SongSets.SoloAnswers, "answers");
            await Assert.That(played.Used == answers || played.Rule is not null).IsTrue().Because($"seed {song.Seed}");
            foreach (var i in AppearancesOf(song, id).Where(x => x != at))
                await Assert.That(StageAt(answered, i, SongSets.SoloAnswers, "answers")).IsEqualTo(StageAt(song, i, SongSets.SoloAnswers, "answers")).Because($"seed {song.Seed} at {i}");
        }
        await Assert.That(songs).IsGreaterThan(16);
    }

    /// <summary>A genre whose chords are all sevenths, each held two bars, which no inner line can fall through.</summary>
    private static readonly Genre HeldSevenths = GenreOf((GenreChoices.ChordShape, "seventh", 1), (GenreChoices.HarmonicRhythm, HarmonicRhythm.NameOf(2), 1));

    /// <summary>
    ///     An inner line set on in a section whose held chords are all sevenths, none of which a line can fall through, plays none
    ///     there, its rule and its cause recorded and told, and is offered off before it is set: songs of seventh chords held two
    ///     bars.
    /// </summary>
    [Test]
    public async Task AnInnerLineSet_WhereNoHeldChordTakesIt_PlaysNone()
    {
        var (songs, lines) = (0, 0);
        foreach (var song in SongsOf(HeldSevenths, null, 24))
        {
            if (FreeSection(song) is not { } id)
                continue;
            var at = AppearancesOf(song, id);
            var key = FormOf(song).KeyOf(id);
            var set = With(song, SetOf(key, SongSets.InnerHarmony, "innerLine", new SetValue("innerLine", 1)));
            var value = ValueOf(set, id, SongSets.InnerHarmony, "innerLine");
            var told = Told(set, key, SongSets.InnerHarmony, "innerLine").Select(x => x.Rule).ToArray();
            if (value.Rule is null)
            {
                // where a held chord takes the line, it moves in every appearance told nothing
                foreach (var index in at.Where(_ => told.Length == 0))
                    await Assert.That(Heard(set, index, SongSets.InnerHarmony, "innerLine")).IsTrue().Because($"seed {song.Seed} at {index}");
                continue;
            }
            songs++;
            await Assert.That((value.Used.Value, value.Rule)).IsEqualTo((0.0, (StageRule?)StageRule.Requires)).Because($"seed {song.Seed}");
            // each variant of the section its own cause, told together, an edited song's take making one (seed 1 at offset 0)
            await Assert.That(told.Length > 0 && told.SelectMany(x => x.Split("; ")).All(x => x == InnerLines.NoChordLines || x == InnerLines.NoChordHeld)).IsTrue().Because($"seed {song.Seed}: {string.Join("; ", told)}");
            lines += told.SequenceEqual([InnerLines.NoChordLines]) ? 1 : 0;
            await Assert.That(ValueOf(song, id, SongSets.InnerHarmony, "innerLine").Refused).Contains(new RefusedValue(new SetValue("innerLine", 1), StageRule.Requires))
                .Because($"seed {song.Seed}");
            foreach (var index in at)
                await Assert.That(Heard(set, index, SongSets.InnerHarmony, "innerLine")).IsFalse().Because($"seed {song.Seed} at {index}");
        }
        Console.WriteLine($"{songs} songs of held sevenths set an inner line where none is taken, {lines} of them holding chords no line falls through");
        await Assert.That(lines).IsGreaterThan(4);
    }

    /// <summary>A genre whose every section but the first loops the first, vamping on its home in one key, as a chord leading into another changes a vamp's, and holds a dominant pedal under its last phrase.</summary>
    private static readonly Genre VampingLoops = GenreOf((GenreChoices.Loop, "sections", 1), (GenreChoices.TimeChanges, "songs", 0), (GenreChoices.Phrases, GenreChoices.PhrasesName(2), 1),
        (GenreChoices.PhraseBars, PhraseLengths.NameOf(4), 1), (GenreChoices.Vamp, "sections", 1), (GenreChoices.HarmonyDevices, "pedal", 1), (GenreChoices.SectionPedal, "dominant", 1),
        (GenreChoices.KeyChanges, "lastSection", 0), (GenreChoices.KeyChanges, "sections", 0), (GenreChoices.KeyChanges, "patterns", 0));

    /// <summary>
    ///     A section that drew a dominant pedal under chords that never change, a vamp's, plays none by its rule, and set none,
    ///     which is what it plays, the section looping it holds none too, as it follows the set and not the draw: each song's
    ///     chorus looping its verse.
    /// </summary>
    [Test]
    public async Task ALoop_FollowsItsSourcesPedalSet_NotItsDraw()
    {
        var (loops, moved) = (0, 0);
        foreach (var song in SongsOf(VampingLoops, null, 16, form: VerseChorus))
        {
            if (!song.Trace.Any(x => x.Point == TracePoints.LinesFrom && x.Section == 1) || song.Absent.Contains(TrackRole.Bass) && song.Absent.Contains(TrackRole.Pad))
                continue;
            var verse = ValueOf(song, 0, SongSets.Pedal, null);
            await Assert.That(verse.Drawn.Option).IsEqualTo("none").Because($"seed {song.Seed}: {verse}");
            // drawn the dominant, held as the loop holds it
            await Assert.That((PedalPlace?)song.EntryAt(TracePoints.SectionPedal, AppearancesOf(song, 1)[0])!.Value).IsEqualTo(PedalPlace.Dominant).Because($"seed {song.Seed}");
            loops++;
            var set = With(song, SetOf(FormOf(song).KeyOf(0), SongSets.Pedal, null, new SetValue("none", null)));
            foreach (var index in AppearancesOf(set, 1).Concat(AppearancesOf(set, 0)))
                await Assert.That((PedalPlace?)set.EntryAt(TracePoints.SectionPedal, index)!.Value).IsNull().Because($"seed {song.Seed} at {index}");
            await Assert.That(ValueOf(set, 1, SongSets.Pedal, null).Used.Option).IsEqualTo("none").Because($"seed {song.Seed}");
            // the loop's notes moved only where its own chords change under the dominant its source drew
            moved += Midi(set).SequenceEqual(Midi(song)) ? 0 : 1;
            await Assert.That(Midi(set).SequenceEqual(Midi(song)) || ValueOf(song, 1, SongSets.Pedal, null).Used.Option == "dominant").IsTrue().Because($"seed {song.Seed}");
        }
        Console.WriteLine($"{loops} songs set none on a vamping verse a loop follows, {moved} of their loops' notes moved");
        await Assert.That(loops).IsGreaterThan(8);
    }

    // the notes an appearance plays, as a text compared before and after a set
    private static string NotesAt(CorpusSong song, int index) => string.Join(" ", song.Song.Notes!.SelectMany(x =>
        x.Value.Where(n => song.Map.PlayingAt(n.Position)?.Index == index).Select(n => $"{x.Key}:{n.Position:F3}:{string.Join(",", n.Value.Pitches)}:{n.Value.Duration:F3}")));

    /// <summary>A value set drawn of every device's kind, among the others, over many draws: each a value of its entry the song checks, a switch's on and off, every pool's option; and a value between refused.</summary>
    [Test]
    public async Task DrawSet_DrawsEveryStageDevice_AndCheckRefusesAValueBetween()
    {
        var form = FormOf(TestCorpus.Get(0));
        var chords = form.SectionIds.Distinct().ToDictionary(x => x, _ => 4);
        Set[] drawn = [..Enumerable.Range(0, 4000).Select(seed => FormEdits.DrawSet(new GenerationContext((ulong)seed), form, chords, SongSets.DrumRoleDevices))];
        foreach (var set in drawn)
            SongSets.Check([set]);
        foreach (var (entry, option) in Devices)
            await Assert.That(drawn.Where(x => x.Choice == entry.Name && (option is null || x.Option == option)).Select(x => entry.Kind == SetKind.Pool ? x.Option : $"{x.Value}").Distinct().Count())
                .IsEqualTo(entry.Kind == SetKind.Pool ? entry.Options.Length : 2).Because($"{entry.Name} {option}");
        await Assert.That(() => SongSets.Check([new Set(form.KeyOf(0), SongSets.CallAndResponse.Name, "calls", 0.5)])).Throws<ArgumentException>();
        await Assert.That(() => SongSets.Check([new Set(form.KeyOf(0), SongSets.Pedal.Name, "tonic", null)])).Throws<ArgumentException>();
    }
}
