using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     The song as the stages make it after it is put together: its state and events, then its notes, and what a stage
///     hands on to another.
/// </summary>
/// <param name="Notes">The notes, once realized (<see cref="SongStages.RealizeNotes" />); none before.</param>
/// <param name="Runs">The drums' runs, which the fills play, the lines walk with and the stages that play around a fill keep out of (<see cref="Hold.Fill" />).</param>
/// <param name="Chains">How each key change is led into, which the bass's pedal holds under and the reharmonisation and the inner lines keep the chords of (<see cref="SongStages.KeyChanges" />).</param>
/// <param name="Figures">Every section's figures, as its appearances play it (<see cref="SectionVariant" />), by the player, which a mutating groove leaves as they are and a doubling does not replace (<see cref="Composition.Figures" />).</param>
/// <param name="Polymeters">The sections a figure runs across the bar lines in, which the figures keep to and the pushes, a mutating groove, stop time's hits and the ghosts keep out of, held as <see cref="Hold.Polymeter" /> (<see cref="SongStages.Polymeter" />).</param>
internal sealed record SongDraft(
    TrackEventStateTimelineMap<StateMap> Timeline,
    ImmutableSortedDictionary<int, EventTimeline<RealizedNote>>? Notes,
    IReadOnlyList<PlayedRun> Runs,
    ImmutableArray<(double Change, ImmutableArray<double> Chords, KeyChange.Device Device)> Chains,
    ImmutableDictionary<SectionVariant, ImmutableDictionary<FigurePlayer, string>> Figures,
    ImmutableHashSet<SectionVariant> Polymeters
)
{
    /// <summary>
    ///     The figures of each appearance under a solo whose players play a figure apart from its section's, the walk under
    ///     the soloist, by its place among the song's sections and the player, its section's others with it
    ///     (<see cref="Composition.Figures" />); the section's figures elsewhere (<see cref="FiguresAt" />).
    /// </summary>
    public ImmutableDictionary<int, ImmutableDictionary<FigurePlayer, string>> AppearanceFigures { get; init; } = ImmutableDictionary<int, ImmutableDictionary<FigurePlayer, string>>.Empty;

    /// <summary>
    ///     What each section played otherwise of a figure set a player and the rule it played it by, by the section as its
    ///     appearances play it and the player, only where a rule did (<see cref="Composition.Figures" />): drawn the figure the
    ///     section drew, played the one laid, or its own rhythm; none before the figures.
    /// </summary>
    public ImmutableDictionary<(SectionVariant Variant, FigurePlayer Player), PartValue> FigureValues { get; init; } =
        ImmutableDictionary<(SectionVariant Variant, FigurePlayer Player), PartValue>.Empty;

    /// <summary>The figures a stretch the song plays as a section plays, by its appearance's place: an appearance's own under a solo, its section's as the appearance plays it elsewhere.</summary>
    public ImmutableDictionary<FigurePlayer, string> FiguresAt(SongDecisions song, int index) =>
        AppearanceFigures.GetValueOrDefault(index) ?? Figures.GetValueOrDefault(song.VariantAt(index), ImmutableDictionary<FigurePlayer, string>.Empty);

    /// <summary>
    ///     Where the song plays in stop time as stop time played it, its phrases and bars of ensemble hits that a part
    ///     carries and the sections of a drum solo over the band's hits (<see cref="StopTime.SoloHits" />), none before it or
    ///     where it is left out: the stages after it keep to these, the stages before it to the phrases drawn
    ///     (<see cref="SongDecisions.StopTime" />).
    /// </summary>
    public ImmutableArray<(double Start, double End, double BarDuration)> Stopped { get; init; } = [];

    /// <summary>What each section drew and played of its polymeter, as its appearances play it, and the rule that played a set otherwise (<see cref="SongSets.Polymeter" />); none before the polymeters.</summary>
    public ImmutableDictionary<SectionVariant, SectionValueTrace> PolymeterValues { get; init; } = ImmutableDictionary<SectionVariant, SectionValueTrace>.Empty;

    /// <summary>The sections whose cycle would play as drawn, a part playing it, before a rule of their own keeps it out, which a loop's rule is told by; none before the polymeters.</summary>
    public ImmutableHashSet<SectionVariant> PolymeterDrew { get; init; } = [];

    /// <summary>The cycle each section would play, its source's for a loop, played or not; none where no part plays it, or before the polymeters.</summary>
    public ImmutableDictionary<SectionVariant, Polymeter.Plan> PolymeterPlans { get; init; } = ImmutableDictionary<SectionVariant, Polymeter.Plan>.Empty;

    /// <summary>
    ///     What each section drew and played of a device of its lines or its harmony that a stage decides once for it, as its
    ///     appearances play it, by its variant, the entry's name and a switch's option, and the appearances of it that play it
    ///     otherwise by a rule of their own (<see cref="SongSets.StageDevices" />): its pedal, its inner line and suspension, its
    ///     call and response; none before the stage that decides it, or where it was left out.
    /// </summary>
    public ImmutableDictionary<(SectionVariant Variant, string Choice, string? Option), HeldDevice> VariantDevices { get; init; } =
        ImmutableDictionary<(SectionVariant Variant, string Choice, string? Option), HeldDevice>.Empty;

    /// <summary>
    ///     What each appearance drew and played of a device of its lines or its parts' sound that a stage decides for it alone, by
    ///     its place, the entry's name and a switch's or a setting's option (<see cref="SongSets.StageDevices" />,
    ///     <see cref="SongSets.SoundDevices" />): the solo part's answers and the lines' stacked notes, a part's articulations,
    ///     tremolo, build and variant, and the parts' levels; none before the stage that decides it, or where it was left out.
    /// </summary>
    public ImmutableDictionary<(int Index, string Choice, string? Option), SectionValueTrace> AppearanceDevices { get; init; } =
        ImmutableDictionary<(int Index, string Choice, string? Option), SectionValueTrace>.Empty;

    /// <summary>What an appearance drew and played of a device a stage decides (<see cref="VariantDevices" />, <see cref="AppearanceDevices" />), and its section's appearances' own rules; none where it is not decided.</summary>
    public (SectionValueTrace? Value, ImmutableDictionary<int, StageRule>? Held) StageDevice(SongDecisions song, Settable entry, string? option, int index) =>
        entry.Landing == SetLanding.Stage
            ? (AppearanceDevices.GetValueOrDefault((index, entry.Name, entry.ByOption ? option : null)), null)
            : VariantDevices.TryGetValue((song.VariantAt(index), entry.Name, entry.ByOption ? option : null), out var held) ? (held.Value, held.Held) : default;

    /// <summary>
    ///     The starts of the held chords an inner line would move inside with no value set, where a value set moves one of a
    ///     section's on or off, which a suspension's rule reads unset (<see cref="InnerLines" />), so that a suspension's drawn
    ///     value is what it plays with none set, an inner line set keeping it out recorded as the set's; the chords' state holds
    ///     the lines as set, and the lines' stage draws nothing a suspension could ask again. None where the inner lines play
    ///     as drawn, the chords lined as they are.
    /// </summary>
    public ImmutableHashSet<double>? LinedUnset { get; init; }

    /// <summary>
    ///     Why a rule keeps a device a stage decides out of a section's variant, or of one of its appearances by its place where
    ///     others play it, in words, by the variant, the entry's name and a switch's option, as the rule found it where it plays
    ///     as set (<see cref="InnerLines" />): an inner line's or a suspension's, whose rules have several causes.
    /// </summary>
    public ImmutableDictionary<(SectionVariant Variant, string Choice, string? Option, int? Index), string> DeviceCauses { get; init; } =
        ImmutableDictionary<(SectionVariant Variant, string Choice, string? Option, int? Index), string>.Empty;

    /// <summary>Every appearance's key as drawn and as played, by its place (<see cref="SongStages.KeyChanges" />); none before.</summary>
    public ImmutableArray<KeyChange.AppearanceKey> Keys { get; init; } = [];

    /// <summary>What every appearance drew of its tempo, by its place, which its tempo is played from with any sets (<see cref="SectionTempo.Play" />); none before the keys and tempos.</summary>
    public ImmutableArray<SectionTempo.Drawn> TempoDraws { get; init; } = [];

    /// <summary>
    ///     How the bass played its section's octaves in each appearance it plays in whose section plays them, by its place
    ///     (<see cref="Articulations.Apply" />); none before the articulations, and none where they were left out.
    /// </summary>
    public ImmutableDictionary<int, BassOctaves>? BassOctaves { get; init; }

    /// <summary>Every appearance's tempo as a multiple of the song's as it plays, and why a set does not play, by its place (<see cref="SongStages.KeyChanges" />); none before.</summary>
    public ImmutableArray<(double Tempo, StageRule? Rule)> Tempos { get; init; } = [];

    /// <summary>
    ///     Whether the hook intro quotes its chorus, as the chorus's key and tempo let it, and what of them it compares, by the
    ///     chorus's place (<see cref="SongStages.HookIntro" />); none where the song has no hook intro to quote one.
    /// </summary>
    public HookQuote? Hook { get; init; }

    /// <summary>
    ///     Every pitched part's instrument in each appearance, planned before the notes, which are realized within its range
    ///     and played on it (<see cref="InstrumentsOverTime.Plan" />); none before it is planned.
    /// </summary>
    public ImmutableDictionary<int, ImmutableArray<SectionInstrument>>? Instruments { get; init; }

    /// <summary>
    ///     Every appearance's instrument of each part the editor may set it, by its place and the part, as it would play with
    ///     none set and as it plays, and why a set plays otherwise (<see cref="SongStages.InstrumentPlan" />); none before it is planned.
    /// </summary>
    public ImmutableArray<ImmutableDictionary<TrackRole, PartProgram>>? PartPrograms { get; init; }

    /// <summary>The parts' instruments the editor may set, as planned (<see cref="PartPrograms" />); it fails before.</summary>
    public ImmutableArray<ImmutableDictionary<TrackRole, PartProgram>> Programs =>
        PartPrograms ?? throw new InvalidOperationException("The parts' instruments are read before they are planned.");

    /// <summary>The parts' instruments as planned (<see cref="Instruments" />), which a stage after the plan reads; it fails before.</summary>
    public ImmutableDictionary<int, ImmutableArray<SectionInstrument>> Planned =>
        Instruments ?? throw new InvalidOperationException("The instruments are read before they are planned.");

    /// <summary>The parts' instruments as planned, without their choice points.</summary>
    public ImmutableDictionary<int, ImmutableArray<SectionInstrument>> WithoutPoints =>
        Planned.ToImmutableDictionary(x => x.Key, x => (ImmutableArray<SectionInstrument>)[..x.Value.Select(section => section with { Points = [] })]);

    /// <summary>
    ///     The tracks whose figures a choice point lays otherwise, a strum given up or taken up in its bars, by their numbers, as
    ///     the figures lay them on the instruments planned (<see cref="Composition.Figures" />): what a stage that decides
    ///     something for a section, or the song, from its notes reads (<see cref="AsPlanned" />), the
    ///     broken pulse the last (<see cref="Composition.BrokenPulse" />); empty with no such point, and after it.
    /// </summary>
    public ImmutableDictionary<int, EventStateTimelineMap<StateMap>> PlannedTracks { get; init; } = ImmutableDictionary<int, EventStateTimelineMap<StateMap>>.Empty;

    /// <summary>A track's notes as its planned instrument plays its figures (<see cref="PlannedTracks" />), its own as they are where no choice point changes them.</summary>
    public EventStateTimelineMap<StateMap> AsPlanned(int track) => PlannedTracks.GetValueOrDefault(track) ?? Timeline.TrackTimelineMap[track];

    /// <summary>
    ///     The program a part sounds at a position in an appearance before the notes, a choice point's, a section form's own, which
    ///     its track's state keeps, or the one planned there, and the variant it articulates in there, if any (<see cref="InstrumentsOverTime.Apply" />).
    /// </summary>
    /// <param name="play">The stretch the song plays as the appearance that holds the position (<see cref="SongMap.Plays" />).</param>
    public (int Program, int? Variant) ProgramAt(int track, Play play, double position) =>
        Planned[track][play.Index].At(play, position) is { Pointed: true, Program: var pointed } ? (pointed, null) : UnpointedAt(track, play.Index, position);

    /// <summary>The program a part sounds at a position in an appearance and its variant, as <see cref="ProgramAt" />, but for its choice points.</summary>
    public (int Program, int? Variant) UnpointedAt(int track, int index, double position)
    {
        var planned = Planned[track][index];
        var state = Timeline.TrackTimelineMap.TryGetValue(track, out var map) ? map.GetEffectiveStateMapAt(position) : StateMap.Default;
        var program = InstrumentsOverTime.ProgramOf(state, planned.Program);
        return (program, program == planned.Program && planned.Mode != ArticulationMode.None && !planned.Variants.IsEmpty ? planned.Variant : null);
    }

    /// <summary>
    ///     The program a part sounds at a position of an appearance's play as the appearance sounds it itself, an intro's or the
    ///     ending's as its source: a choice point's in force there (<see cref="SectionInstrument.At" />), or what its section starts on.
    /// </summary>
    public int SourceProgramAt(int track, Play play, double position) => Planned[track][play.Index].At(play, position) is { Pointed: true, Program: var pointed }
        ? pointed
        : UnpointedAt(track, play.Index, play.Source.Start).Program;

    /// <summary>
    ///     The programs each pitched part's notes sound on as planned, by its track, its choice points left out
    ///     (<see cref="SectionInstrument.Points" />), which the song's insertion effect is drawn by (<see cref="Insertions.Draw" />),
    ///     so that a point moves no choice of the whole song's; none before they are played.
    /// </summary>
    public ImmutableDictionary<int, ImmutableArray<int>> PlannedPrograms { get; init; } = ImmutableDictionary<int, ImmutableArray<int>>.Empty;

    /// <summary>
    ///     Every doubling the sections drew, who doubles whom where and how, planned at the doubling's stage
    ///     (<see cref="LineDoubling.Plan" />), which call and response reads, and copied after the stages that edit the lines
    ///     (<see cref="SongStages.DoubledLines" />); none before it is planned.
    /// </summary>
    public ImmutableArray<DoubledLine> Doublings { get; init; } = [];

    /// <summary>
    ///     The later copy a note of a track plays, an imitation's or an echo's (<see cref="DoublingDelay.IsLater" />), where the
    ///     note is one, its source's note sounding the copy's delay before it (<see cref="DoubledLine.Copies" />); none for a
    ///     note of the track's own or of a copy in time.
    /// </summary>
    /// <param name="trackOf">The track of each part the song plays.</param>
    public DoubledLine? LaterCopyOf(IReadOnlyDictionary<TrackRole, int> trackOf, int track, double position, StateMap note)
    {
        foreach (var copy in Doublings)
            if (copy.Delay.IsLater && trackOf.TryGetValue(copy.Target, out var target) && target == track && copy.Span.IsWithin(position)
                && note.GetStateValue(CompositionStateKinds.Doubled) == (int)copy.Source + 1)
                return copy;
        return null;
    }

    /// <summary>The song's and its parts' expression, chosen before the notes, which play it (<see cref="Expression.Plan" />); none before it is chosen.</summary>
    public ExpressionPlan? Expression { get; init; }

    /// <summary>
    ///     Each kind a landing of the lanes' points adjusted, as the stages before it made it (<see cref="LanePoints" />), which the
    ///     view serves beside the value played, as a merged timeline keeps no layers once made; none for a kind given no points.
    /// </summary>
    public ImmutableDictionary<IStateKind, IStateTimeline> Unadjusted { get; init; } = ImmutableDictionary<IStateKind, IStateTimeline>.Empty;

    /// <summary>
    ///     The notes as the stages before the parts' lanes' points made them (<see cref="LanePoints.Notes" />), which the view
    ///     reads a part's lane off as it would play without them; none where the song is given no part's points.
    /// </summary>
    public ImmutableSortedDictionary<int, EventTimeline<RealizedNote>>? UnadjustedNotes { get; init; }

    /// <summary>What of the lanes' point lists a landing could not apply, each list's with its reason, as points past its appearance's end (<see cref="LanePoints" />).</summary>
    public ImmutableArray<NotApplied> NotApplied { get; init; } = [];

    /// <summary>What a rule of the song played otherwise for the lanes' point lists, each list's with the rule, as a hook intro left out where a tempo point moves its chorus's tempo (<see cref="SongStages.HookIntro" />).</summary>
    public ImmutableArray<Overridden> Overridden { get; init; } = [];

    /// <summary>
    ///     The stretches the stages have made that the others keep out of, each written by the stage that made it: a fill, a
    ///     kick-out, which the bass leaves with the kick (<see cref="SongStages.KickOutBass" />), a polymeter's sections, a
    ///     drum solo's turns, a calling verse's call and its answer (<see cref="Composition.CallAndResponse" />).
    /// </summary>
    public ImmutableArray<HeldSpan> Held { get; init; } = [];

    /// <summary>The appearance reharmonised and the substitutes it may take, decided under its melody once it is placed (<see cref="SongStages.Lines" />); none where none is.</summary>
    public ReharmonisationPlan? Reharmonisation { get; init; }

    /// <summary>
    ///     What the song holds, which a stage keeps out of by the kinds it names (<see cref="Hold" />): what the stages wrote
    ///     (<see cref="Held" />), a fill, a kick-out, a polymeter's sections, a drum solo's turns and a calling verse's call
    ///     and answer; a drop's build, its stop time as played, its solos, a cadenza's among them, the ending's final chord, and
    ///     where the form stops a part (<see cref="TimelineEdits.StopsOf" />).
    /// </summary>
    public Holds Holds(SongDecisions song) => new(
    [
        ..Held,
        ..song.Form.Builds.Select(x => new HeldSpan(Hold.Build, x.From, x.To, null)),
        ..Stopped.Select(x => new HeldSpan(Hold.Stop, x.Start, x.End, null)),
        ..song.StopTime.Concat(song.EnsembleHits).Select(x => new HeldSpan(Hold.Stopping, x.Start, x.End, null)),
        ..song.Solos.Keys.Select(x => song.Form.Map.Sections[x]).Select(x => new HeldSpan(Hold.Solo, x.Start, x.End, null)),
        // a cadenza's hold, the melody's solo over the band's held chord
        ..(song.Form.Map.Ending is { Kind: EndingKind.Cadenza } ending ? [new HeldSpan(Hold.Solo | Hold.Cadenza, ending.Start, ending.Start + ending.Held, null)] : Array.Empty<HeldSpan>()),
        // the song's final chord, the band's last hit, a ring-out's held chord, a big ending's roll and a cadenza's hold and
        // its last chord, as long as the ending plays
        ..(FormLayers.HasFinalChord(song.Form.Map.Ending.Kind) && song.Form.Map.Ending is { Duration: > 1e-9 } last
            ? [new HeldSpan(Hold.Final, last.Start, last.Start + last.Duration, null)]
            : Array.Empty<HeldSpan>()),
        ..song.Tracks.Definitions.Keys.SelectMany(track => song.Form.Edits.StopsOf(track).Select(x => new HeldSpan(Hold.Cut, x.From, x.To, track)))
    ]);
}

/// <summary>What a stretch of the song is held by, which a stage keeps out of by the kinds it names.</summary>
[Flags]
internal enum Hold
{
    /// <summary>The drums' fill, from its first note to its line.</summary>
    Fill = 1,

    /// <summary>Stop time, as it played, a section's bar of ensemble hits, and a drum solo's band hits, its section held as stop time is.</summary>
    Stop = 2,

    /// <summary>A drum solo, or the drums' turns of a solo they trade, as the drum solos played them.</summary>
    DrumSolo = 4,

    /// <summary>A part stopped by the form: a stop ending, a stripped ending's exits, a silent drop.</summary>
    Cut = 8,

    /// <summary>A calling verse's first half, the melody's call.</summary>
    Call = 16,

    /// <summary>A calling verse's second half, a part's answer.</summary>
    Answer = 32,

    /// <summary>The kick taken out before a line, the groove playing on.</summary>
    KickOut = 64,

    /// <summary>The snare rolling into a drop, faster each bar.</summary>
    Build = 128,

    /// <summary>A solo, every one, a pitched part's or the drums'.</summary>
    Solo = 256,

    /// <summary>A section running a figure across its bar lines, its cycle kept (<see cref="SongDraft.Polymeters" />).</summary>
    Polymeter = 512,

    /// <summary>The song's ending on a final chord, the whole of it (<see cref="FormLayers.HasFinalChord" />), which the band strikes together.</summary>
    Final = 1024,

    /// <summary>A cadenza's hold, from the ending's start to its held chord's end, the melody running alone over the band; a solo as well (<see cref="Solo" />).</summary>
    Cadenza = 2048,

    /// <summary>
    ///     Stop time's phrases and ensemble hits' bars as drawn (<see cref="SongDecisions.StopTime" />, <see cref="SongDecisions.EnsembleHits" />),
    ///     which the stages before stop time keep out of, as it plays them later (<see cref="Stop" />, as played).
    /// </summary>
    Stopping = 4096
}

/// <summary>A stretch the song holds, of a kind, a part's own or the whole band's.</summary>
/// <param name="Track">The track it holds; none for every track.</param>
internal readonly record struct HeldSpan(Hold Kind, double Start, double End, int? Track);

/// <summary>Every stretch the song holds, asked by the kinds a stage keeps out of.</summary>
internal sealed class Holds(ImmutableArray<HeldSpan> spans)
{
    /// <summary>Whether a stretch of a kind given meets [from, to): the band's, and a track's own where one is asked of, any part's where none is.</summary>
    public bool Meets(Hold kinds, double from, double to, int? track = null) =>
        spans.Any(x => Matches(x, kinds, track) && x.Start < to - 1e-9 && x.End > from + 1e-9);

    /// <summary>Whether a position lies in a stretch of a kind given, a hair early counting as at its start.</summary>
    public bool At(Hold kinds, double position, int? track = null) =>
        spans.Any(x => Matches(x, kinds, track) && Span.Within(position, x.Start, x.End));

    /// <summary>Where the next stretch of a kind given starts after a position, which a note lengthened stops at; none for none after it.</summary>
    public double NextAfter(Hold kinds, double position, int? track = null) =>
        spans.Where(x => Matches(x, kinds, track) && x.Start > position + 1e-9).Select(x => x.Start).DefaultIfEmpty(double.PositiveInfinity).Min();

    /// <summary>The stretches of a kind given, the band's and a track's own where one is asked of, in the song's order.</summary>
    public IEnumerable<HeldSpan> Of(Hold kinds, int? track = null) => spans.Where(x => Matches(x, kinds, track)).OrderBy(x => x.Start);

    private static bool Matches(HeldSpan span, Hold kinds, int? track) => (span.Kind & kinds) != 0 && (span.Track is null || track is null || span.Track == track);
}

/// <summary>A stage of the song after it is put together: its name, what it does, and whether a test may leave it out.</summary>
/// <param name="CanSkip">
///     Whether it only edits the song, so that a test may leave it out: nothing after it needs what it hands on, a
///     stage that reads it only keeping out of its way, as the mutations keep a figure's and a polymeter's sections as
///     they are, and with it left out keeping out of nothing.
/// </param>
internal sealed record SongStage(string Name, Func<SongDecisions, SongDraft, SongDraft> Apply, bool CanSkip);

/// <summary>
///     The song's stages after it is put together, in their order, which is their correctness: a stage that reads
///     another's work comes after it, such as the lines after the fills they walk with, and a stage that keeps another's
///     intent before it would undo it, such as a hook's quote before the lines lead into the first section. A stage after
///     the notes edits them, and draws only what reads them, a choice made of the form alone made before them, as the
///     mix filter's and the parts' articulations are.
/// </summary>
internal static class SongStages
{
    public static ImmutableArray<SongStage> All { get; } =
    [
        new("Key changes", KeyChanges, CanSkip: false),
        new("Song points", LanePoints.Song, CanSkip: true),
        new("Reharmonisation", Reharmonise, CanSkip: true),
        new("Inner lines", Composition.InnerLines.Apply, CanSkip: true),
        new("Polymeter", Polymeter, CanSkip: true),
        new("Instrument plan", InstrumentPlan, CanSkip: false),
        new("Feel turns", SectionCourses.Turn, CanSkip: true),
        new("Figures", Figures.Apply, CanSkip: true),
        new("Arpeggio slots", Composition.ArpeggioSlots.Apply, CanSkip: true),
        new("Broken pulse", Composition.BrokenPulse.Apply, CanSkip: true),
        new("Mutations", Composition.Mutations.Apply, CanSkip: true),
        new("Suspensions", Composition.InnerLines.ApplySuspensions, CanSkip: true),
        new("Fills", Fills, CanSkip: false),
        new("Lift cues", LiftCues, CanSkip: true),
        new("Drum solos", Composition.DrumSolos.Apply, CanSkip: true),
        new("Lines", Lines, CanSkip: false),
        new("Walk-ups", WalkUps, CanSkip: true),
        new("Doubling", Doubling, CanSkip: true),
        new("Call and response", Composition.CallAndResponse.Apply, CanSkip: true),
        new("Line chords", LineChordsStage, CanSkip: true),
        new("Chugs", Chugs.Apply, CanSkip: true),
        new("Octave up", OctaveUp.Apply, CanSkip: true),
        new("Doubled lines", DoubledLines, CanSkip: false),
        new("Octave lines", OctaveLines, CanSkip: true),
        new("Pedal", SectionPedals.Apply, CanSkip: true),
        new("Solos", Solos, CanSkip: true),
        new("Solo answers", SoloAnswers, CanSkip: true),
        new("Instrument choices", InstrumentChoices, CanSkip: false),
        new("Bass under a driven riff", BassUnderDrivenRiff, CanSkip: true),
        new("Articulation choices", Articulations.Choose, CanSkip: true),
        new("Expression choices", ExpressionChoices, CanSkip: false),
        new("Filtered drops", Composition.MixFilter.Drops, CanSkip: false),
        new("Mix filter", Composition.MixFilter.Apply, CanSkip: true),
        new("Mix points", LanePoints.Mix, CanSkip: true),
        new("Rootless voicings", RootlessVoicings.Apply, CanSkip: true),
        new("Levels", Levels, CanSkip: true),
        new("Notes", RealizeNotes, CanSkip: false),
        new("Drum marks", DrumMarks.Apply, CanSkip: true),
        new("Stop time", Composition.StopTime.Apply, CanSkip: true),
        new("Pushes", Composition.Pushes.Apply, CanSkip: true),
        new("Hat rolls", Composition.HatRolls.Apply, CanSkip: true),
        new("Ghosts", Composition.Ghosts.Apply, CanSkip: true),
        new("Drum ornaments", Composition.DrumOrnaments.Apply, CanSkip: true),
        new("Instruments", Instruments, CanSkip: true),
        new("Ornaments", Composition.Ornaments.Apply, CanSkip: true),
        new("Articulation", Articulations.Apply, CanSkip: true),
        new("Surf drops", SurfDrops.Apply, CanSkip: true),
        new("Timing", Pocket.Apply, CanSkip: true),
        new("Kick-out bass", KickOutBass, CanSkip: true),
        new("Expression", ExpressionStage, CanSkip: true),
        new("Points", LanePoints.Notes, CanSkip: true),
        new("Hook intro", HookIntro, CanSkip: true),
        new("Silent start", Composition.SilentStart.Apply, CanSkip: true),
        new("Risers", Composition.Risers.Apply, CanSkip: true)
    ];

    /// <summary>
    ///     The song's keys and tempos: a key change at a pattern's start, a middling song's now and then going up for a last
    ///     section that came back before, as for a last chorus, or a section, a chorus the likelier, in a key of its own,
    ///     and the wilder ones' anywhere, each place and each section from a stream of its own; a section at a tempo of its
    ///     own; and a key change led into by a chain of chords now and then; with the song's state, its swing among it. An
    ///     appearance plays the key and the tempo the editor sets it in place of its own (<see cref="SongSets.Key" />,
    ///     <see cref="SongSets.Tempo" />), every draw made as it was, and what it drew and plays of both is recorded.
    /// </summary>
    internal static SongDraft KeyChanges(SongDecisions song, SongDraft draft)
    {
        var (form, structure, ids) = (song.Form, song.Structure, song.SectionIds);
        var resolutions = SixFours(song).Select(x => x.Resolution).ToArray();
        // a deceptive cadence's two passes start in the key the pass before plays, whose V the sixth and the home follow
        bool KeepsKey(double start) => form.Map.Sections.Where((span, i) => song.SectionAt(i).Deceptive is { } deceptive
                                                                            && deceptive.Passes(span).Any(x => Math.Abs(x - start) < 1e-6)).Any();
        var keyChanges = KeyChange.Generate(
            song.Stream(SongStream.KeyChange),
            (index, pattern) => song.AppearanceStream(SongStream.KeyChange, index, pattern),
            id => song.Stream(SongStream.SectionKey, song.KeyOf(id)),
            song.Facets[Facet.Scale],
            form.Map,
            [..ids],
            structure.Roles,
            id => song.SectionOf(SectionVariant.Of(id)).LinesFrom,
            LastFull(song),
            song.Genre,
            KeepsKey,
            // the key and the tempo the editor sets an appearance (SongSets.Key, SongSets.Tempo), its own over its section's,
            // a loop as the appearance plays, its variant's
            index => SetAt(song.Sets, song, index, SongSets.Key) is { Value: { } semitones } ? (int)semitones : null,
            index => song.SectionAt(index).LinesFrom is not null
        );
        var tempoDraws = SectionTempo.Draw(place => song.AppearanceStream(SongStream.SectionTempo, place), id => song.SectionOf(SectionVariant.Of(id)).Facets[Facet.Feel],
            [..song.Played], structure.Roles, song.Genre, song.Departs);
        var tempos = SectionTempo.Play(tempoDraws, [..song.Played], TemposSet(song.Sets, song));
        var drawnTempos = SectionTempo.Play(tempoDraws, [..song.Played], _ => null);
        ImmutableArray<double> sectionTempos = [..tempos.Select(x => x.Tempo)];
        StateTrace.RecordSong(TracePoints.SectionTempo, string.Join(", ", sectionTempos.Select(x => $"{x:F2}")), sectionTempos);
        // and what each appearance drew and plays of them, its own key as a step from the song's, each key once, nearest the
        // song's, and its tempo as a ratio to the song's, a number where it is none of the entry's options
        for (var index = 0; index < form.Map.Sections.Length; index++)
        {
            var (id, sets) = (form.Map.Sections[index].SectionId, song.Sets.At(song.AppearancesAt[index]));
            var (keyDrawn, keyUsed) = (keyChanges.Appearances[index].Drawn, keyChanges.Appearances[index].Used);
            sets.Decide(SongSets.Key, id, song.KeyOf(id), index, new SetValue(null, Nearest(keyDrawn)), _ => new SetValue(null, Nearest(keyUsed)));
            sets.Decide(SongSets.Tempo, id, song.KeyOf(id), index, new SetValue(null, drawnTempos[index].Tempo), _ => new SetValue(SongSets.NameOfTempo(sectionTempos[index]), sectionTempos[index]));
        }
        StateTrace.RecordSong(TracePoints.KeyChange, keyChanges.Changes.IsEmpty ? "none" : string.Join(", ", keyChanges.Changes), keyChanges.Changes);
        var homes = draft.Timeline.TrackTimelineMap.First(x => song.Tracks.Definitions[x.Key] is PitchInstrumentTrack).Value.StateTimelineMap;
        var (preparedKeys, preparedRoots, chains) = KeyChange.Prepare(
            keyChanges.Changes,
            draft.Timeline.CommonStateTimelineMap,
            form.Map,
            song.Facets[Facet.Scale],
            place => song.Stream(SongStream.KeyPreparation, place),
            // the sections' homes, which every pitched part's state holds over the progression's roots
            position => homes.GetEffectiveStateMapAt(position).GetStateValue(StateKinds.ChordRoot),
            KeepsKey,
            // a six-four's V, which a chain takes with its six-four
            position => resolutions.Any(x => Math.Abs(x - position) < 1e-6)
        );
        StateTrace.RecordSong(TracePoints.KeyPreparation, string.Join(", ", chains.Select(x => $"{x.Chords.Length} into {x.Change}")), chains);
        var timeline = draft.Timeline.MergeStateTimelineMap(form.SongState)
            .MergeStateTimelineMap(KeyChange.ToStateTimelineMap(preparedKeys, form.Map.Duration))
            .MergeStateTimelineMap(preparedRoots)
            .MergeStateTimelineMap(SectionTempo.ToStateTimelineMap(sectionTempos, form.Map, form.Map.Duration, place => song.AppearanceStream(SongStream.TempoRamps, place),
                SectionTempo.RampChance.At(song.Facets[Facet.Form], song.Genre.Chance(GenreChoices.SectionChanges, "eased"))))
            // and the tempo bent at the phrases' edges, a genre's, over the sections' own
            .MergeStateTimelineMap(Rubato.Apply(form.Map, song.Stream(SongStream.Rubato), place => song.AppearanceStream(SongStream.Rubato, place), place => song.Sections[place].Facets[Facet.Form], song.Genre))
            .MergeStateMap(song.CommonStateMap)
            .MergeStateMap(Groove.ToStateMap(song.Swing));
        return draft with { Timeline = timeline, Chains = chains, Keys = keyChanges.Appearances, TempoDraws = tempoDraws, Tempos = tempos };
    }

    /// <summary>The value sets give an appearance of an entry, by its place, its own over its section's; none where they set none.</summary>
    private static SetValue? SetAt(SongSets sets, SongDecisions song, int index, Settable entry) =>
        sets.At(song.AppearancesAt[index]).Of(entry, song.KeyOf(song.Form.Map.Sections[index].SectionId), null);

    /// <summary>
    ///     Whether an appearance, by its place, leaves a part out throughout, as it plays or would with no value set it
    ///     (<see cref="GeneratedSection.RestsThroughout" />), its tracks playing no note anywhere the appearance plays either, its
    ///     own stretch, an intro's window or the ending, as a drum fill plays into the next section and the band strikes an
    ///     ending's last chord whoever rested before it; so that a device of the part's sound set there plays nothing.
    /// </summary>
    internal static bool PartRests(SongDecisions song, SongDraft draft, TrackRole part, int index, bool unset) =>
        song.Sections[index].RestsThroughout(part, unset)
        && !song.Playing.Where(x => x.Value.Source() == part).Any(x => draft.Timeline.TrackTimelineMap.GetValueOrDefault(x.Key)?.EventTimeline is { } notes
                                                                      && song.Form.Map.Plays.Any(play => play.Index == index && notes.Any(n => n.IsWithin(play.Span.Start, play.Span.End))));

    /// <summary>The tempo sets give each appearance, by its place, as a multiple of the song's; none where they set none (<see cref="SectionTempo.Play" />).</summary>
    internal static Func<int, double?> TemposSet(SongSets sets, SongDecisions song) =>
        index => SetAt(sets, song, index, SongSets.Tempo) is { Option: { } ratio } ? SongSets.TempoOf(ratio) : null;

    /// <summary>A key in semitones from the song's as the editor sets it, each key once, the nearest the song's, from -5 to 6 (<see cref="SongSets.Key" />).</summary>
    internal static int Nearest(int semitones) => (semitones + 5).Mod(12) - 5;

    /// <summary>
    ///     A later appearance's chords now and then substituted, from a stream of its own, planned here and decided under the
    ///     melody as the lines place it (<see cref="Reharmonisation" />); but a deceptive cadence's, its V, the sixth it moves
    ///     to and the V and the home of the pass played again after it, and a cadential six-four's and the V it resolves to,
    ///     which a substitute would undo.
    /// </summary>
    internal static SongDraft Reharmonise(SongDecisions song, SongDraft draft) =>
        draft with
        {
            Reharmonisation = Composition.Reharmonisation.Plan(song.Stream(SongStream.Reharmonisation), song.Stream(SongStream.ReharmonisationKinds), song.Facets[Facet.Progression], song.Genre, song.Form.Map,
                draft.Timeline.CommonStateTimelineMap, [..draft.Chains.SelectMany(x => x.Chords.Append(x.Change)), ..Deceptions(song, draft.Timeline.CommonStateTimelineMap),
                    ..SixFourChords(song, draft.Timeline.CommonStateTimelineMap)], LastFull(song))
        };

    /// <summary>Every deceptive cadence's chords, where they start: the V before the sixth, the sixth's, and the V and the home of the pass after it.</summary>
    private static IEnumerable<double> Deceptions(SongDecisions song, StateTimelineMap common)
    {
        var changes = common.GetStateTimeline(StateKinds.ChordChange).Select(x => x.Position).ToArray();
        foreach (var (span, index) in song.Form.Map.Sections.Select((x, i) => (x, i)))
        {
            if (song.SectionAt(index).Deceptive is not { } deceptive)
                continue;
            var (sixth, closing) = (deceptive.Passes(span)[0], deceptive.Passes(span)[1]);
            // as the changes have them, so that the plan finds them: the V before each pass, the sixth's chords, a held home's
            // both, and the home the pass after starts on
            foreach (var change in changes.Where(x => x < sixth - 1e-6).TakeLast(1).Concat(changes.Where(x => x > sixth - 1e-6 && x < sixth + deceptive.End - 1e-6))
                         .Concat(changes.Where(x => x < closing - 1e-6).TakeLast(1)).Concat(changes.Where(x => Math.Abs(x - closing) < 1e-6)))
                yield return change;
        }
    }

    /// <summary>Every cadential six-four's chords as the changes have them, so that the plan finds them: the six-four's and the V's it resolves to.</summary>
    private static IEnumerable<double> SixFourChords(SongDecisions song, StateTimelineMap common)
    {
        var changes = common.GetStateTimeline(StateKinds.ChordChange).Select(x => x.Position).ToArray();
        var sixFours = SixFours(song).SelectMany(x => new[] { x.Start, x.Resolution }).ToArray();
        return changes.Where(x => sixFours.Any(at => Math.Abs(x - at) < 1e-6));
    }

    /// <summary>
    ///     Every cadential six-four as the song plays it, the sections and an intro that plays as one, not the ending's final
    ///     chord: where it starts, where the V it resolves to does and where that ends, every pass's in full.
    /// </summary>
    internal static IEnumerable<(double Start, double Resolution, double End)> SixFours(SongDecisions song) =>
        song.Form.Map.Plays.Where(x => !x.IsEnding).SelectMany(x => song.SectionAt(x.Index).SixFour?.In(x.Span) ?? []);

    /// <summary>
    ///     The last section's place, which a key lifts at and a reharmonisation takes: its repeat where it plays twice, before
    ///     an outro or a riff section closing the song.
    /// </summary>
    internal static int LastFull(SongDecisions song) =>
        song.SectionIds.Count - 1 + (song.Repeats ? 1 : 0) - (song.Structure.Roles[song.SectionIds[^1]] is SectionRole.Outro or SectionRole.Intro ? 1 : 0);

    /// <summary>
    ///     A section's figure of its own length run across the bar lines now and then, from a stream of its own for each
    ///     section, before the drums mark the lines and the lines are placed over it.
    /// </summary>
    internal static SongDraft Polymeter(SongDecisions song, SongDraft draft)
    {
        var holds = draft.Holds(song);
        var sections = song.Form.Map.Sections;
        var stopped = sections.Select((s, i) => (s, i)).Where(x => holds.Meets(Hold.Stopping, x.s.Start, x.s.End)).Select(x => song.VariantAt(x.i)).ToHashSet();
        // and those that would stop or strike hits with no value set, as stop time would play them
        var stoppedUnset = sections.Select((s, i) => (s, i))
            .Where(x => song.Stopping.Unset.Concat(song.Hitting.Unset).Any(h => h.Start < x.s.End - 1e-9 && h.End > x.s.Start + 1e-9)).Select(x => song.VariantAt(x.i)).ToHashSet();
        var drawn = Composition.Polymeter.Generate(
            variant => song.Stream(SongStream.Polymeter, variant),
            variant => song.Stream(SongStream.Polymeter, variant, Composition.Polymeter.ClosingPlace),
            variant => song.SectionOf(variant).Facets[Facet.Feel],
            song.SectionMeters,
            song.Variants,
            song.Absent,
            song.Genre,
            song.Pinned
        );
        // a section that loops another's lines runs its source section's cycle, or none where its source runs none, its own
        // drawn all the same; but a breakdown, its kick locked to the riff, and a section in stop time or striking ensemble hits
        // (Hold.Stopping), whose band hits the bar's first beat, drawn all the same, unset as they would play with none set; and
        // a section whose every appearance leaves its riff and its bass out, by who plays or its texture; each as the editor
        // sets its variant (SongSets.Polymeter), what it drew and played recorded, a loop's its source's, and none where no
        // part plays the cycle
        // a section's cycle as it is set or drawn, a part playing it, before its own breakdown or stop, as a loop takes its
        // source's, a set at what the source played unset changing nothing of it, as a value set back at what it inherits
        var decided = new Dictionary<SectionVariant, SectionValueTrace>();
        bool Cycles(SectionVariant variant, bool on) => on && drawn[variant].Plan is not null;
        bool SetOrDrawn(SectionVariant variant, bool unset) =>
            Cycles(variant, !unset && song.SetsOf(variant).Of(SongSets.Polymeter, song.KeyOf(variant.Id), "cycle") is { } set && set.Value != decided[variant].Drawn.Value
                ? set.Value == 1
                : drawn[variant].Drawn);
        // whether every appearance of a section leaves out every part that plays a cycle, its riff, bass and chords and its
        // drums where the kick plays it, by who plays or its texture
        bool Rests(SectionVariant variant, Composition.Polymeter.Plan? plan, bool unset) =>
            plan is not null && Enumerable.Range(0, sections.Length).Where(i => song.VariantAt(i) == variant).ToArray() is [_, ..] own
            && own.All(i => plan.Parts.Concat(plan.Kick ? [TrackRole.Drum] : []).All(role => song.Sections[i].RestsThroughout(role, unset)));
        foreach (var variant in song.Variants)
        {
            var section = song.SectionOf(variant);
            var source = section.LinesFrom is { } from ? SectionVariant.Of(from) : (SectionVariant?)null;
            var plan = drawn[source ?? variant].Plan;
            using (song.Recording(variant))
                decided[variant] = song.SetsOf(variant).Switch(SongSets.Polymeter, "cycle", variant.Id, song.KeyOf(variant.Id), null, drawn[variant].Drawn, (x, unset) =>
                    section.Breakdown ? (false, StageRule.Breakdown)
                    : (unset ? stoppedUnset : stopped).Contains(variant) ? (false, StageRule.Excludes)
                    : source is { } loops ? SetOrDrawn(loops, unset) && Rests(variant, plan, unset) ? (false, StageRule.Absent) : (SetOrDrawn(loops, unset), StageRule.Loop)
                    : x && !Cycles(variant, x) ? (false, StageRule.Absent)
                    : x && Rests(variant, plan, unset) ? (false, StageRule.Absent)
                    : (x, null));
        }
        // the sections whose cycle, its own or its source's, would play with no rule of its own keeping it out, which a loop's
        // rule is told by
        var drew = song.Variants.Where(x => Cycles(x, drawn[x].Drawn)).ToImmutableHashSet();
        var polymeters = song.Variants.Where(x => decided[x].Used.Value == 1)
            .ToImmutableDictionary(x => x, x => drawn[song.SectionOf(x).LinesFrom is { } source ? SectionVariant.Of(source) : x].Plan!);
        // recorded by the sections themselves, and each appearance's own variant's, its own cycle or none, as its own
        // (StateTraceEntry.Appearance)
        var bySection = polymeters.Where(x => x.Key.Own is null).ToImmutableDictionary(x => x.Key.Id, x => x.Value);
        StateTrace.RecordSong(TracePoints.Polymeter, string.Join(", ", bySection.Select(x => $"{x.Key} {x.Value}")), bySection);
        foreach (var variant in song.Variants.Where(x => x.Own is not null))
            using (song.Recording(variant))
            {
                var own = polymeters.Where(x => x.Key == variant).ToImmutableDictionary(x => x.Key.Id, x => x.Value);
                StateTrace.RecordSong(TracePoints.Polymeter, string.Join(", ", own.Select(x => $"{x.Key} {x.Value}")), own);
            }
        return draft with
        {
            Polymeters = [..polymeters.Keys],
            PolymeterValues = decided.ToImmutableDictionary(),
            PolymeterDrew = drew,
            PolymeterPlans = song.Variants.Select(x => (Variant: x, drawn[song.SectionOf(x).LinesFrom is { } source ? SectionVariant.Of(source) : x].Plan))
                .Where(x => x.Plan is not null).ToImmutableDictionary(x => x.Variant, x => x.Plan!),
            // held where it plays, an intro's window and a hook intro as their sources
            Held = [..draft.Held, ..song.Form.Map.Plays.Where(x => !x.IsEnding && polymeters.ContainsKey(song.VariantAt(x.Index))).Select(x => x.Span).Select(x => new HeldSpan(Hold.Polymeter, x.Start, x.End, null))],
            Timeline = Composition.Polymeter.Apply(
                draft.Timeline,
                song.Playing,
                DrumGroups.Kick.Tracks,
                DrumGroups.Snare.Tracks,
                song.Form.Map,
                index => polymeters.GetValueOrDefault(song.VariantAt(index)),
                index => song.SectionAt(index).Bindings,
                // never into a stop the form makes, a stop ending's silence
                (track, position) => holds.At(Hold.Cut, position, track)
            )
        };
    }

    /// <summary>The drums marking the lines, now that the song is put together, and the runs they play, which the lines walk with.</summary>
    internal static SongDraft Fills(SongDecisions song, SongDraft draft)
    {
        // what each section's fills keep on the kick, from a sequence of its own, by its fills facet and the genre's pool
        var feet = song.Variants.ToDictionary(variant => variant, variant => song.Stream(SongStream.FillFeet, variant)
            .Pick(ByConvention.Weigh(FillLayers.Feet, song.SectionOf(variant).Facets[Facet.Fills], song.Genre.Pool<FillFeet>(GenreChoices.FillFeet))));
        // a fill's by the section it ends as the appearance before its line plays it, the section itself where none plays it there
        SectionVariant EndedBy(int id, double line) =>
            song.Form.Map.PlayingAt(line - 1e-6) is { } play && play.Source.SectionId == id ? song.VariantAt(play.Index) : SectionVariant.Of(id);
        var fills = new FillGenerator(song.Stream(SongStream.Fills), song.Tracks, song.Of(Facet.Fills), song.Meter, track => song.Stream(SongStream.UnheardLandings, track), song.Genre,
            (id, line) => feet[EndedBy(id, line)], (line, seed) => song.FillTakenAt(seed, line.Position, line.HasFill));
        // a stop-time phrase's end as heavy as a section's, the drums filling the band back in as often
        var stops = song.StopTime;
        var hits = song.EnsembleHits;
        var lines = song.Form.Lines.Select(x => stops.Any(p => Math.Abs(p.End - x.Position) < 1e-6) ? x with { Weight = Math.Max(x.Weight, 0) } : x).ToImmutableArray();
        // the runs handed on to the lines' walks and the drums' touches, none where the drums mark the form, which plays none
        // a drum heard only where the groove is taken out, in stop time or a drum solo, which clears it, landed elsewhere
        var drumSolos = song.Solos.Where(x => x.Value.IsDrumSolo || x.Value.TradesWithDrums).Select(x => song.Form.Map.Sections[x.Key]).Select(x => (x.Start, x.End, x.Meter.BarDuration));
        // and a fill into a bar of ensemble hits keeping the ground the band strikes them on
        var timeline = fills.Generate(draft.Timeline, lines, song.Form.Map, [..stops, ..hits, ..drumSolos], hits);
        StateTrace.RecordSong(TracePoints.KickOuts, string.Join(", ", fills.KickOuts.Select(x => $"{x.From}-{x.To}")), fills.KickOuts.ToImmutableArray());
        return draft with
        {
            Timeline = timeline,
            // none where the drums mark the form, which plays no fill nor kick-out
            Runs = song.DrumJob == DrumJob.Marks ? [] : fills.Runs,
            Held =
            [
                ..draft.Held,
                ..(song.DrumJob == DrumJob.Marks ? [] : fills.Spans).Select(x => new HeldSpan(Hold.Fill, x.From, x.To, null)),
                ..(song.DrumJob == DrumJob.Marks ? [] : fills.KickOuts).Select(x => new HeldSpan(Hold.KickOut, x.From, x.To, null))
            ]
        };
    }

    /// <summary>A bigger section announced, the hi-hat opening and the snare on its head before it.</summary>
    internal static SongDraft LiftCues(SongDecisions song, SongDraft draft) =>
        draft with { Timeline = Composition.LiftCues.Apply(draft.Timeline, song.Form.Lines, song.Form.Map) };

    /// <summary>
    ///     The lines placed over the whole song, as they go on from section to section and lead into the next, a hook
    ///     intro's notes of each as its chorus plays them: the melody and the bass, then the bass walking with the drums'
    ///     runs into a new section now and then and the melody leading into it where it rests, each from a sequence of its
    ///     own; the counter-melody, leading into a section where the melody does not; and the riff.
    /// </summary>
    internal static SongDraft Lines(SongDecisions song, SongDraft draft)
    {
        var map = song.Form.Map;
        var hookChorus = song.FirstChorus?.Span.Start ?? 0;
        // each line's phrases louder at their peaks as far as the genre plays its parts' velocity (VelocityLayers.SpreadOf)
        TrackEventStateTimelineMap<StateMap> Place(TrackEventStateTimelineMap<StateMap> timeline, KeyValuePair<int, IInstrumentTrack> track, LineProfile profile) =>
            SongFormGenerator.QuoteHook(LinePattern.Place(timeline, track.Key, (PitchInstrumentTrack)track.Value, profile with { PhraseArc = profile.PhraseArc * VelocityLayers.SpreadOf(song.Genre), PhraseSwell = profile.PhraseSwell * VelocityLayers.SpreadOf(song.Genre) }, map),
                track.Key, map, hookChorus);
        var (melody, bass, counter, riff, chords) = (song.Track(TrackRole.Melody), song.Track(TrackRole.Bass), song.Track(TrackRole.CounterMelody), song.Track(TrackRole.Riff), song.Track(TrackRole.Chords));

        // a reharmonised appearance's substitutes decided under the melody as it is placed, its fills with the drums among
        // it, which sound into a substitute as its other notes do, before the other lines are placed over them, as an
        // arranger keeps the tune and changes the chords around it
        var timeline = Place(draft.Timeline, melody, MelodyLayers.LineOf(song.Genre));
        (timeline, var melodyWalks) = LineFills.Apply(timeline, melody.Key, (PitchInstrumentTrack)melody.Value, chords, draft.Runs, line => song.PlaceStream(SongStream.MelodyFills, line), map, LineFills.Melody, ImmutableHashSet<double>.Empty);
        var holds = draft.Holds(song);
        timeline = Reharmonisation.Apply(timeline, draft.Reharmonisation, map, melody, MelodyLayers.LineOf(song.Genre), position => holds.At(Hold.Solo, position));
        timeline = Place(timeline, bass, BassLeadingLayers.Line);
        (timeline, _) = LineFills.Apply(timeline, bass.Key, (PitchInstrumentTrack)bass.Value, chords, draft.Runs, line => song.PlaceStream(SongStream.BassFills, line), map, LineFills.Bass, ImmutableHashSet<double>.Empty);
        timeline = Place(timeline, counter, CounterLayers.Line);
        (timeline, var counterWalks) = LineFills.Apply(timeline, counter.Key, (PitchInstrumentTrack)counter.Value, chords, draft.Runs, line => song.PlaceStream(SongStream.CounterFills, line), map, LineFills.CounterMelody, melodyWalks);
        // and running into a change of section now and then, a genre's, the likelier the louder the section it runs into,
        // where neither line walks
        var changes = song.Form.Lines.Where(x => x.Ending != x.Next).Select(x => new PlayedRun(x.Position, [], x.Lift)).ToArray();
        (timeline, _) = LineFills.Apply(timeline, counter.Key, (PitchInstrumentTrack)counter.Value, chords, changes, line => song.PlaceStream(SongStream.CounterRuns, line), map,
            LineFills.Run with { Chance = LineFills.RunChance.At(song.Facets[Facet.Melody], song.Genre.Chance(GenreChoices.LineRun, "counterMelody")) }, melodyWalks.Union(counterWalks));
        timeline = Place(timeline, riff, RiffLayers.Line);
        // and the riff turning round into its next cycle now and then, where its section's pattern starts again within it, but
        // in a polymeter, whose cycle is not its bar's; its walk from the last pulse of the bar before, a dotted quarter in 6/8
        var restarts = map.Plays.Where(x => !x.IsEnding && !draft.Polymeters.Contains(song.VariantAt(x.Index)))
            .SelectMany(play => play.Span.Patterns.Skip(1).Select(pattern => (pattern.Start, play.Span.Meter)))
            .Select(x => new PlayedRun(x.Start, [x.Start - (x.Meter.BarDuration - x.Meter.Pulses[^1]), x.Start - LineFills.ShortestNote], 0)).ToArray();
        (timeline, _) = LineFills.Apply(timeline, riff.Key, (PitchInstrumentTrack)riff.Value, chords, restarts, line => song.PlaceStream(SongStream.RiffTurnarounds, line), map,
            LineFills.Riff with { Chance = LineFills.TurnaroundChance.At(song.Facets[Facet.Melody], song.Genre.Chance(GenreChoices.Riff, "turnaround")) }, ImmutableHashSet<double>.Empty);
        return draft with { Timeline = timeline };
    }

    /// <summary>
    ///     The bass walking up or down into a chord within a section where its approach asks, diatonic or chromatic
    ///     (<see cref="LineFills.WalkUps" />), with no drums' run, so that a band without drums walks too, before the
    ///     doublings and the pedals that take the bass's notes as they are; never into a change the band pushes, which lands
    ///     an eighth before the beat the walk leads to (<see cref="Composition.Pushes.Changes" />).
    /// </summary>
    internal static SongDraft WalkUps(SongDecisions song, SongDraft draft)
    {
        var (bass, chords) = (song.Track(TrackRole.Bass), song.Track(TrackRole.Chords));
        var definition = (PitchInstrumentTrack)bass.Value;
        var holds = draft.Holds(song);
        var pushed = Composition.Pushes.Changes(song, draft).Select(x => x.At).ToArray();
        var timeline = draft.Timeline;
        foreach (var chromatic in new[] { false, true })
        {
            var runs = LineFills.WalkUps(timeline, bass.Key, definition, song.Form.Map, chromatic,
                (from, to) => holds.Meets(LineFills.KeepsOutOf, from, to, bass.Key) || pushed.Any(x => x > from + 1e-9 && x < to + 1e-6));
            (timeline, _) = LineFills.Apply(timeline, bass.Key, definition, chords, runs, line => song.PlaceStream(SongStream.WalkUps, line), song.Form.Map,
                LineFills.WalkUp with { Chromatic = chromatic }, ImmutableHashSet<double>.Empty);
        }

        return draft with { Timeline = timeline };
    }

    /// <summary>
    ///     A line doubled in a section now and then by another part, each pair and section from a sequence of its own, planned
    ///     before the stages that still edit the lines (<see cref="SongDraft.Doublings" />), which read it, and copied after
    ///     them (<see cref="DoubledLines" />): the stage a test leaves out to leave the doublings out, its plan then empty,
    ///     which the copy and call and response alike keep to.
    /// </summary>
    internal static SongDraft Doubling(SongDecisions song, SongDraft draft) =>
        draft with
        {
            Doublings = LineDoubling.Plan(
                draft.Timeline,
                // the parts the song has, which a twin left out is not
                song.Playing,
                song.Form.Map,
                song.Facets[Facet.Melody],
                // how much later each pair plays, the song's, from a stream of the pair's own
                [..LineDoubling.Pairs.Select((_, pair) => LineDoubling.DelayOf(pair, song.Stream(SongStream.DoublingDelay, pair), song.Facets[Facet.Melody]))],
                // each appearance's draws by its section and how often it played before, as every stage's per appearance
                DoublingStream(song),
                index => song.AppearanceStream(SongStream.TwinTimbres, index),
                index => song.AppearanceStream(SongStream.BlockHarmony, index),
                index => song.Sections[index].TwinLead,
                index => song.Sections[index].Resting.Contains(TrackRole.RiffTwin),
                (index, role) => draft.FiguresAt(song, index).Keys.Any(x => Figures.RoleOf(x) == role),
                (index, role) => song.Sections[index].Background?.Part == role,
                song.Genre,
                song.Tracks.Definitions,
                draft.Holds(song)
            )
        };

    /// <summary>A pair's or a part's sequence of doubling draws for an appearance, by its place and the appearance's.</summary>
    private static Func<int, int, IGenerationContext> DoublingStream(SongDecisions song) => (pair, index) => song.AppearanceStream(SongStream.LineDoubling, index, pair);

    /// <summary>
    ///     The doublings planned copied from their sources' lines as the stages before made them, none where none is planned:
    ///     never left out apart from its plan (<see cref="Doubling" />), which the stages before it read as copied.
    /// </summary>
    internal static SongDraft DoubledLines(SongDecisions song, SongDraft draft) =>
        draft with
        {
            Timeline = LineDoubling.Copy(
                draft.Timeline,
                draft.Doublings,
                song.Playing,
                Math.Max(0, -Registers.OctavesOf(song.Genre, TrackRole.Riff)),
                song.Tracks.Definitions,
                song.Form.Map.PlaceOf
            )
        };

    /// <summary>A line in octaves by its own part now and then, but a part that doubles or is doubled in the appearance, a device of its own.</summary>
    internal static SongDraft OctaveLines(SongDecisions song, SongDraft draft) =>
        draft with
        {
            Timeline = LineDoubling.Octaves(draft.Timeline, draft.Doublings, song.Playing, song.Form.Map, song.Facets[Facet.Sound], song.Energies, DoublingStream(song), song.Genre)
        };

    /// <summary>
    ///     The riff landing on a chord where a section starts now and then, its twin as it is, and the melody leaning on double
    ///     stops through a section now and then; each appearance's as the editor sets it (<see cref="SongSets.LineChords" />), what
    ///     it drew and played recorded: none where the line plays no note in it, or its instrument plays no chords wherever it
    ///     would stack them there, as it plays, its choice points included, or would with no instrument set, that instrument its cause.
    /// </summary>
    internal static SongDraft LineChordsStage(SongDecisions song, SongDraft draft)
    {
        var decided = new Dictionary<(int, string, string?), SectionValueTrace>();
        var causes = new Dictionary<(SectionVariant, string, string?, int?), string>();
        var timeline = draft.Timeline;
        foreach (var (role, way, stream) in new[] { (TrackRole.Riff, LineChords.Riff, SongStream.LineChords), (TrackRole.Melody, LineChords.Melody, SongStream.MelodyChords) })
        {
            var line = song.Track(role);
            var part = (PitchInstrumentTrack)line.Value;
            // where the line plays a note, a line the song leaves out still playing where an intro's window quotes it or a
            // section is otherwise silent
            var notes = timeline.TrackTimelineMap.GetValueOrDefault(line.Key)?.EventTimeline;
            var stretches = song.Form.Map.Plays.Where(x => !x.IsEnding).ToLookup(x => x.Index);
            // the instrument that stacks none where the line would stack in an appearance, at its notes on the places it does, or
            // where it starts with none on them; none where one of them stacks
            int? Unstacked(int index)
            {
                (Play Play, double At)[] places = [..stretches[index].SelectMany(x => LineChords.Landings(x, way).Where(at => notes!.Any(n => Math.Abs(n.Position - at) < 1e-6)).Select(at => (x, at)))];
                int?[] stacks = [..(places.Length > 0 ? places : [..stretches[index].Select(x => (x, x.Span.Start))]).Select(x => LineChords.Unstacked(draft, line.Key, part, x.Play, x.At))];
                return stacks.Contains(null) ? null : stacks[0];
            }
            StageRule? Rule(int index, bool unset) =>
                notes is null || !stretches[index].Any(x => notes.Any(n => n.IsWithin(x.Span.Start, x.Span.End))) ? StageRule.Absent
                : unset ? InstrumentRoles.PlaysChords(part.InstrumentCode) && (draft.PartPrograms?[index].GetValueOrDefault(role) is not { } program || InstrumentRoles.PlaysChords(program.Drawn)) ? null : StageRule.Requires
                : Unstacked(index) is null ? null : StageRule.Requires;
            foreach (var index in Enumerable.Range(0, song.Form.Map.Sections.Length).Where(x => Rule(x, false) is StageRule.Requires))
                causes[(song.VariantAt(index), SongSets.LineChords.Name, way.Option, index)] = $"{Articled(GeneralMidi.Programs[Unstacked(index)!.Value].ToLowerInvariant())} plays one note at a time";
            timeline = LineChords.Apply(timeline, line.Key, part, song.Form.Map, index => song.AppearanceStream(stream, index), way, song.Genre, song.Facets[Facet.Melody],
                AppearanceSwitch(song, SongSets.LineChords, way.Option, decided, Rule), (play, at) => LineChords.Unstacked(draft, line.Key, part, play, at) is null);
        }
        return draft with { Timeline = timeline, AppearanceDevices = draft.AppearanceDevices.SetItems(decided), DeviceCauses = draft.DeviceCauses.SetItems(causes) };
        static string Articled(string name) => "aeiou".Contains(name[0]) ? $"an {name}" : $"a {name}";
    }

    /// <summary>
    ///     An appearance's device as the editor sets it in place of what it drew (<see cref="SongSets.StageDevices" />), recorded
    ///     where its own stretch plays, by its place (<see cref="SongDraft.AppearanceDevices" />), what it drew and played as its
    ///     rule plays them: told the place, whether the stretch is its own and what it drew, whether it plays there, as its record
    ///     has it, an intro's window as the appearance it plays, the stage's own conditions after it.
    /// </summary>
    /// <param name="rule">The rule that keeps it out of an appearance, by its place, as it plays or would unset, none where it plays.</param>
    private static Func<int, bool, bool, bool> AppearanceSwitch(SongDecisions song, Settable entry, string option, Dictionary<(int, string, string?), SectionValueTrace> decided,
        Func<int, bool, StageRule?> rule) => (index, own, drawn) =>
    {
        var (id, sets) = (song.Played[index], song.Sets.At(song.AppearancesAt[index]));
        (bool, StageRule?) Plays(bool on, bool unset) => on && rule(index, unset) is { } by ? (false, by) : (on, null);
        if (own)
            decided[(index, entry.Name, option)] = sets.Switch(entry, option, id, song.KeyOf(id), index, drawn, Plays);
        return Plays(sets.Of(entry, song.KeyOf(id), option) is { } set ? set.Value == 1 : drawn, false).Item1;
    };

    /// <summary>Every pitched solo's line played by its soloists.</summary>
    internal static SongDraft Solos(SongDecisions song, SongDraft draft)
    {
        var holds = draft.Holds(song);
        return draft with
        {
            Timeline = Composition.Solos.Apply(
                draft.Timeline,
                song.Roles,
                song.Tracks.Definitions,
                song.Form.Map,
                song.Soloists,
                song.Solos,
                (index, place) => place == 0 ? song.AppearanceStream(SongStream.SoloLines, index) : song.AppearanceStream(SongStream.SoloLines, index, place),
                (index, place) => place == 0 ? song.AppearanceStream(SongStream.SoloChords, index) : song.AppearanceStream(SongStream.SoloChords, index, place),
                (index, place) => place == 0 ? song.AppearanceStream(SongStream.SoloMotifs, index) : song.AppearanceStream(SongStream.SoloMotifs, index, place),
                (index, place) => place == 0 ? song.AppearanceStream(SongStream.SoloPickups, index) : song.AppearanceStream(SongStream.SoloPickups, index, place),
                Composition.Solos.MarginOf(song.Genre),
                (track, position) => holds.At(Hold.Cut, position, track)
            )
        };
    }

    /// <summary>
    ///     The solo part answering the melody in its gaps now and then outside its solos, in its soloist's vocabulary, the
    ///     one its solos are played in, drawn from the same sequence.
    /// </summary>
    internal static SongDraft SoloAnswers(SongDecisions song, SongDraft draft)
    {
        // each appearance's as the editor sets it (SongSets.SoloAnswers), what it drew and played recorded, the stage's own
        // conditions its rules: none in a song without the solo part, whose soloist its decisions drew, none drawn there
        var decided = new Dictionary<(int, string, string?), SectionValueTrace>();
        var timeline = draft.Timeline;
        if (!song.Soloists.ContainsKey(TrackRole.Solo))
            foreach (var play in song.Form.Map.Plays.Where(x => !x.IsEnding && x.IsOwn))
                AppearanceSwitch(song, SongSets.SoloAnswers, "answers", decided, (_, _) => StageRule.Absent)(play.Index, true, false);
        else
            timeline = Composition.SoloAnswers.Apply(
                draft.Timeline,
                song.Roles,
                song.Tracks.Definitions,
                song.Form.Map,
                song.Soloists[TrackRole.Solo],
                index => song.Sections[index].Facets[Facet.Melody],
                index => (song.AppearanceStream(SongStream.SoloAnswers, index), song.AppearanceStream(SongStream.SoloAnswerVoicings, index), song.AppearanceStream(SongStream.SoloAnswerMotifs, index)),
                song.Genre,
                draft.Holds(song),
                (index, own, drawn, rule) => AppearanceSwitch(song, SongSets.SoloAnswers, "answers", decided, (_, unset) => rule(unset))(index, own, drawn)
            );
        return draft with { Timeline = timeline, AppearanceDevices = draft.AppearanceDevices.SetItems(decided) };
    }

    /// <summary>
    ///     Each part's level in each appearance as the editor sets it (<see cref="SongSets.Levels" />), from the quietest any
    ///     genre plays it to the loudest, the drums as one, the riff's twin as the riff: its velocity moved over every stretch the appearance
    ///     plays as, an intro's window and the ending among them, by the genre's level times how far the set is from the genre's
    ///     own, the part's level as the song draws it (<see cref="VelocityLayers.GenreLevel" />); none where nothing is set, it
    ///     is set at the genre's or the part rests throughout. What each appearance drew and played is recorded, for each part
    ///     the song plays.
    /// </summary>
    internal static SongDraft Levels(SongDecisions song, SongDraft draft)
    {
        var decided = new Dictionary<(int, string, string?), SectionValueTrace>();
        var duration = draft.Timeline.Duration;
        // each track's offsets, from where a stretch starts to where it ends
        var offsets = new Dictionary<int, SortedDictionary<double, double>>();
        string[] options = [..SongSets.Levels.Options.Where(x => song.Playing.Values.Contains(SongSets.PartOfOption(x)))];
        for (var index = 0; index < song.Form.Map.Sections.Length; index++)
        {
            var (id, sets) = (song.Played[index], song.Sets.At(song.AppearancesAt[index]));
            foreach (var option in options)
            {
                var part = SongSets.PartOfOption(option);
                var shift = VelocityLayers.Shift(part, song.Genre);
                var drawn = new SetValue(option, (shift + 1) / 2);
                var value = decided[(index, SongSets.Levels.Name, option)] =
                    sets.Decide(SongSets.Levels, id, song.KeyOf(id), index, drawn, (x, unset) => x != drawn && PartRests(song, draft, part, index, unset) ? (drawn, StageRule.Absent) : (x, null));
                var offset = VelocityLayers.GenreLevel * (2 * value.Used.Value!.Value - 1 - shift);
                if (Math.Abs(offset) < 1e-9)
                    continue;
                foreach (var track in song.Playing.Where(x => x.Value.Source() == part).Select(x => x.Key).Where(draft.Timeline.TrackTimelineMap.ContainsKey))
                foreach (var play in song.Form.Map.Plays.Where(x => x.Index == index))
                {
                    var at = offsets.TryGetValue(track, out var held) ? held : offsets[track] = [];
                    at.TryAdd(Math.Round(play.Span.End, 6), 0);
                    at[Math.Round(play.Span.Start, 6)] = offset;
                }
            }
        }
        var timeline = offsets.Count == 0 ? draft.Timeline : TrackEventStateTimelineMap.Create(duration, draft.Timeline.TrackTimelineMap.Select(x => offsets.TryGetValue(x.Key, out var at)
            ? KeyValuePair.Create(x.Key, x.Value.MergeStateTimelineMap(StateTimelineMap.Create(duration,
                [StateTimeline.Create(duration, StateKinds.Velocity, [..at.Where(o => o.Key < duration - 1e-9).Select(o => o.Value.ToTimelineItem(o.Key))])])))
            : x), draft.Timeline.CommonStateTimelineMap);
        return draft with { Timeline = timeline, AppearanceDevices = draft.AppearanceDevices.SetItems(decided) };
    }

    /// <summary>The notes, decided from the state of the whole song, in its order, none sounding into a stop.</summary>
    internal static SongDraft RealizeNotes(SongDecisions song, SongDraft draft) =>
        draft with { Notes = song.Form.Edits.CutNotes(Realizer.Realize(song.Tracks.Definitions, draft.Timeline, song.Form.Map.PlaceOf), song.Roles) };

    /// <summary>
    ///     The song's and its parts' expression, chosen before the notes, a twin's as its riff's; and each part's effects in each
    ///     appearance as the editor switches them there in place of those it carries (<see cref="SongSets.Effects" />), every draw
    ///     made as it was, what it drew and played recorded where the song plays the part, as the rules play them: none of them
    ///     where the part rests throughout (<see cref="StageRule.Absent" />), and one filter, the first on, where several are
    ///     (<see cref="StageRule.Excludes" />).
    /// </summary>
    internal static SongDraft ExpressionChoices(SongDecisions song, SongDraft draft)
    {
        var decided = new Dictionary<(int, string, string?), SectionValueTrace>();
        // the song's own swing, without its points, which change an appearance and no choice of the whole song
        var swing = song.Swing.Over(song.Form.Map);
        var switched = new Dictionary<(int Index, int Track), SectionEffects>();
        // a part's effects in an appearance as switched, a twin's its riff's
        SectionEffects EffectsAt(int index, int track, SectionEffects carried)
        {
            var source = song.DrawsAs(track);
            if (switched.TryGetValue((index, source), out var made))
                return made;
            var role = song.Tracks.Definitions[source].Role;
            if (!song.Playing.ContainsKey(source) || !SongSets.Effects.TryGetValue(role, out var entry))
                return switched[(index, source)] = carried;
            var (id, sets) = (song.Played[index], song.Sets.At(song.AppearancesAt[index]));
            bool Rests(bool unset) => PartRests(song, draft, role, index, unset);
            // the one filter that plays, unset and as set: of those on, the first, a set one before a drawn one; one asked on that
            // is not on as set or drawn asked as it would play set, as an offer is, a drawn one on as it plays unset
            var filters = Enum.GetValues<PartEffect>().Where(x => Expression.FilterOf(x) != StrongEffect.None).ToArray();
            PartEffect? filterUnset = filters.Where(carried.Plays).Select(x => (PartEffect?)x).FirstOrDefault();
            int? SetAt(PartEffect effect) => sets.Of(entry, song.KeyOf(id), SongSets.NameOfEffect(effect))?.Value is { } set ? (int)set : null;
            bool KeptOut(PartEffect effect)
            {
                var isSet = SetAt(effect) is not null || !carried.Plays(effect);
                return filters.Where(x => x == effect || (SetAt(x) ?? (carried.Plays(x) ? 1 : 0)) == 1).OrderBy(x => x == effect ? !isSet : SetAt(x) is null).First() != effect;
            }
            bool Plays(PartEffect effect)
            {
                var isFilter = Expression.FilterOf(effect) != StrongEffect.None;
                var value = decided[(index, entry.Name, SongSets.NameOfEffect(effect))] = sets.Switch(entry, SongSets.NameOfEffect(effect), id, song.KeyOf(id), index, carried.Plays(effect),
                    (on, unset) => on && Rests(unset) ? (false, StageRule.Absent)
                        : on && isFilter && (unset ? filterUnset != effect : KeptOut(effect)) ? (false, StageRule.Excludes)
                        : (on, null));
                return value.Used.Value == 1;
            }
            var plays = Enum.GetValues<PartEffect>().ToDictionary(x => x, Plays);
            // where the part rests nothing of it plays, and what it carries stays the song's, as a snare's echo follows the rhythm part's
            var played = filters.Where(x => plays[x]).Select(Expression.FilterOf).FirstOrDefault();
            return switched[(index, source)] = Rests(false) ? carried : new SectionEffects(played, plays[PartEffect.Echo], plays[PartEffect.Gate], plays[PartEffect.Detune]);
        }

        return draft with
        {
            Expression = Expression.Plan(
                song.Tracks.Definitions,
                song.Form.Map,
                song.Facets[Facet.Sound],
                song.Sound,
                [..song.Sections.Select(x => x.Facets[Facet.Sound])],
                song.Energies,
                track => song.Stream(SongStream.PartSound, song.DrawsAs(track)),
                (index, track) => song.Stream(SongStream.Expression, song.VariantAt(index), song.DrawsAs(track)),
                song.Stream(SongStream.Tone),
                song.Stream(SongStream.Tape),
                song.Stream(SongStream.Pinch),
                track => song.Stream(SongStream.Pinch, song.DrawsAs(track)),
                song.Genre,
                song.DrawsAs,
                // a part's onsets as the song swings them, as the delay waits in time, not in the grid's beats; none of a part with no
                // notes yet, a soloist's before its solos, which leans its delay no way
                track => draft.Timeline.TrackTimelineMap.TryGetValue(track, out var timeline)
                    ? [..timeline.EventTimeline.Select(x => swing.Apply(x.Position)).Distinct().Order()]
                    : [],
                EffectsAt
            ),
            AppearanceDevices = draft.AppearanceDevices.SetItems(decided)
        };
    }

    /// <summary>
    ///     The bass in every phrase of a section it plays in whose riff sounds a driven guitar (<see cref="LineDoubling.UnderDrivenRiff" />),
    ///     as the appearance sounds it where the phrase starts: a choice point's, its form's program, a heavy section's guitars
    ///     driven and a calm one's clean, which its track's state keeps, or else the instrument the riff plays there as planned
    ///     (<see cref="SongDraft.ProgramAt" />).
    /// </summary>
    internal static SongDraft BassUnderDrivenRiff(SongDecisions song, SongDraft draft) =>
        draft with
        {
            Timeline = LineDoubling.UnderDrivenRiff(
                draft.Timeline,
                song.Playing,
                song.Form.Map,
                (play, phrase) => song.Tracks.Definitions.Any(x => x.Value is PitchInstrumentTrack { Role: TrackRole.Riff }
                                                                   && InstrumentTraits.Has(draft.SourceProgramAt(x.Key, play, phrase), InstrumentTrait.Driven)),
                index => song.Sections[index].TwinLead,
                (index, phrase) => song.Sections[index].PhraseSilent is var silent && phrase < silent.Length && silent[phrase].Contains(TrackRole.Bass)
            )
        };

    /// <summary>
    ///     The parts' instruments over the song, planned before the notes by every section's sound facet, a twin's as its
    ///     riff's, from the sections alone, before the stages that read where a part plays its own, a melody raised only on
    ///     its own (<see cref="OctaveUp" />); its tracks' state given after them (<see cref="InstrumentChoices" />). A part plays
    ///     the instrument the editor sets it in an appearance in place of the one it would (<see cref="SongSets.Instruments" />),
    ///     the riff's twin the riff's, every draw made as it was, and what it would play and plays where it starts is recorded, as
    ///     its option's name, every program's, and the one its choice points hide there (<see cref="SectionValueTrace.Own" />). The
    ///     choice points of its list there (<see cref="LanePoints.Chosen" />) are laid over what is planned, the planned
    ///     instruments of the others as they were, so that a point moves no other part's.
    /// </summary>
    internal static SongDraft InstrumentPlan(SongDecisions song, SongDraft draft)
    {
        ImmutableDictionary<int, ImmutableArray<SectionInstrument>> Plan(Func<int, TrackRole, int?> given, Func<int, TrackRole, ArticulationMode?> modes) => InstrumentsOverTime.Plan(
            song.Tracks.Definitions,
            song.Form.Map,
            [..song.Sections.Select(x => x.Facets[Facet.Sound])],
            song.SectionEnergiesAt,
            // how far the song's appearances stray from its energy on the average, as drawn, a song's value, which a set
            // section's energy leaves as it was
            SectionEnergy.MeanDistance(song.Form.Map.Sections.Select(x => song.SectionEnergies[x.SectionId])),
            // a twin as its riff, drawing from the riff's sequences
            (section, track) => song.Stream(SongStream.InstrumentsOverTime, song.KeyOf(section), song.DrawsAs(track)),
            (section, track) => song.Stream(SongStream.InstrumentFamilies, song.KeyOf(section), song.DrawsAs(track)),
            song.Genre,
            song.Playing.Keys.ToHashSet(),
            // the programs each appearance's form holds its parts to, a heavy one's tremolo strings
            index => song.Sections[index].Form.Programs,
            given,
            modes
        );
        // the instrument the editor sets a part in an appearance (SongSets.Instruments), its own over its section's, and the plan
        // with none set, which it would play, made again only where one is set
        int? Set(int index, TrackRole part) => SongSets.Instruments.TryGetValue(part, out var entry) && SetAt(song.Sets, song, index, entry) is { Option: { } name }
            ? SongSets.ProgramOf(part, name)
            : null;
        // and the variant's mode the editor sets a part in an appearance (SongSets.ArticulationModes), its own over its section's,
        // none where the part rests throughout, so that a part keeping apart from it plays as drawn
        ArticulationMode? ModeSet(int index, TrackRole part) => SongSets.ArticulationModes.TryGetValue(part, out var entry) && !PartRests(song, draft, part, index, false)
                                                               && SetAt(song.Sets, song, index, entry) is { Option: { } name }
            ? SongSets.ModeOf(name)
            : null;
        var planned = Plan(Set, ModeSet);
        var unset = song.Sets.All.Any(x => SongSets.Instruments.Values.Concat(SongSets.ArticulationModes.Values).Any(entry => entry.Name == x.Choice)) ? Plan((_, _) => null, (_, _) => null) : planned;
        // and the plan without each part's instrument or variant set alone, where it is set somewhere, by the entry set, which
        // tells the parts its set moves
        var trackOf = song.Playing.TrackOf();
        bool SetSomewhere(TrackRole part, Func<int, TrackRole, object?> set) =>
            trackOf.ContainsKey(part) && Enumerable.Range(0, song.Form.Map.Sections.Length).Any(index => set(index, part) is not null);
        var withoutSet = SongSets.Instruments.Where(x => SetSomewhere(x.Key, (index, part) => Set(index, part)))
            .Select(x => (x.Value.Name, Plan: Plan((index, given) => given == x.Key ? null : Set(index, given), ModeSet)))
            .Concat(SongSets.ArticulationModes.Where(x => SetSomewhere(x.Key, (index, part) => ModeSet(index, part)))
                .Select(x => (x.Value.Name, Plan: Plan(Set, (index, given) => given == x.Key ? null : ModeSet(index, given)))))
            .ToDictionary(x => x.Name, x => x.Plan);
        // and the choice points over it, which every stage asks where it decides
        if (LanePoints.Chosen(song) is { IsEmpty: false } chosen)
            planned = planned.ToImmutableDictionary(x => x.Key, x => (ImmutableArray<SectionInstrument>)
                [..x.Value.Select((section, index) => section with { Points = chosen.GetValueOrDefault((index, song.Tracks.Definitions[x.Key].Role.Source()), []) })]);
        // and what each appearance would play and plays of each part the song plays, the program its form holds the part to
        // there, which its notes keep, its rule, and the parts whose set moves it there
        InstrumentStretch StartsOn(int track, int index) => planned[track][index].At(song.Form.Map.PlayOf(index), song.Form.Map.Sections[index].Start);
        // whether an appearance's points give a part an instrument from its start to its end, one of the appearance's own nowhere
        bool PointedThroughout(int track, int index) => StartsOn(track, index).Pointed && planned[track][index].Points.All(x => x.Program is not null);
        ImmutableArray<ImmutableDictionary<TrackRole, PartProgram>> programs =
        [
            ..song.Form.Map.Sections.Select((span, index) => SongSets.Instruments.Keys.Where(trackOf.ContainsKey).ToImmutableDictionary(part => part, part =>
            {
                var track = trackOf[part];
                ImmutableArray<string> movedBy =
                [
                    ..withoutSet.Where(x => SongSets.PartOfEntry(x.Key, null) != part && x.Value[track][index].Program != planned[track][index].Program).Select(x => x.Key).Order(StringComparer.Ordinal)
                ];
                var (starts, isHeld) = (StartsOn(track, index), song.Sections[index].Form.Programs.TryGetValue(track, out var held));
                var own = isHeld ? held : planned[track][index].Program;
                return new PartProgram(isHeld ? held : unset[track][index].Program, starts.Pointed ? starts.Program : own, own,
                    starts.Pointed ? StageRule.Points : isHeld ? StageRule.Held : null, isHeld ? [] : movedBy);
            }))
        ];
        // and how each part the song plays plays its variant there as it would and as it does: none where it rests throughout,
        // its instrument has none the genre plays, its appearance's form holds it to a program of its own, which its notes keep, or
        // its choice points give it others throughout, played plain
        var modes = new Dictionary<(int, string, string?), SectionValueTrace>();
        for (var index = 0; index < programs.Length; index++)
        {
            var (id, sets) = (song.Form.Map.Sections[index].SectionId, song.Sets.At(song.AppearancesAt[index]));
            foreach (var (part, program) in programs[index])
            {
                SetValue Named(int code) => new(SongSets.NameOfProgram(part, code), null);
                SongSets.Record(id, new SectionValueTrace(SongSets.Instruments[part].Name, null, Named(program.Drawn), Named(program.Used), index)
                {
                    Own = program.Own == program.Used ? null : Named(program.Own)
                });
            }
            foreach (var part in SongSets.ArticulationModes.Keys.Where(trackOf.ContainsKey))
            {
                var (track, entry, at) = (trackOf[part], SongSets.ArticulationModes[part], index);
                var none = new SetValue(SongSets.NameOfMode(ArticulationMode.None), null);
                modes[(index, entry.Name, null)] = sets.Decide(entry, id, song.KeyOf(id), index, new SetValue(SongSets.NameOfMode(unset[track][index].Mode), null), (value, isUnset) =>
                    value == none ? (value, null)
                    : PartRests(song, draft, part, at, isUnset) ? (none, StageRule.Absent)
                    : song.Sections[at].Form.Programs.ContainsKey(track) ? (none, StageRule.Held)
                    : (isUnset ? unset : planned)[track][at].Variants.IsEmpty ? (none, StageRule.Requires)
                    : !isUnset && PointedThroughout(track, at) ? (none, StageRule.Points)
                    : (value, null));
            }
        }
        return draft with { Instruments = planned, PartPrograms = programs, AppearanceDevices = draft.AppearanceDevices.SetItems(modes) };
    }

    /// <summary>
    ///     The parts' instruments as planned (<see cref="InstrumentPlan" />), an instrument a part switches to its track's state
    ///     there with the part's octaves on it, which its notes are realized within, as its own's are within its own
    ///     (<see cref="Registers.WithinInstrument(PitchInstrumentTrack, int, Genre)" />).
    /// </summary>
    internal static SongDraft InstrumentChoices(SongDecisions song, SongDraft draft)
    {
        var plan = draft.Planned;
        var tracks = draft.Timeline.TrackTimelineMap.ToBuilder();
        foreach (var (track, sections) in plan)
            if (tracks.TryGetValue(track, out var map) && sections.Any(x => !x.Points.IsEmpty || x.Program != ((PitchInstrumentTrack)song.Tracks.Definitions[track]).InstrumentCode))
                tracks[track] = map.MergeStateTimelineMap(StateTimelineMap.Create(draft.Timeline.Duration,
                    [InstrumentsOverTime.StateOf(sections, (PitchInstrumentTrack)song.Tracks.Definitions[track], song.Form.Map, draft.Timeline.Duration, song.Genre)]));
        // an echo on the instrument its source switches to where it plays the note echoed, as the source plays it there
        var trackOf = song.Playing.TrackOf();
        foreach (var echo in draft.Doublings.Where(x => LineDoubling.Echoes(x.Pair, x.Delay)))
        {
            var (sourceTrack, target) = (trackOf[echo.Source], trackOf[echo.Target]);
            var source = tracks[sourceTrack];
            // the source's first note at a position, found among its notes in order
            var notes = source.EventTimeline.ToImmutableArray();
            StateMap? EchoedAt(double position)
            {
                var (low, high) = (0, notes.Length);
                while (low < high)
                    if (notes[(low + high) / 2].Position <= position - 1e-6)
                        low = (low + high) / 2 + 1;
                    else
                        high = (low + high) / 2;
                return low < notes.Length && Math.Abs(notes[low].Position - position) < 1e-6
                    ? Realizer.StateAt(notes[low].Value, notes[low].Position, source, song.Tracks.Definitions[sourceTrack], draft.Timeline.CommonStateTimelineMap)
                    : null;
            }
            tracks[target] = tracks[target].WithEvents(tracks[target].EventTimeline.MapValues((position, note) =>
                draft.LaterCopyOf(trackOf, target, position, note) == echo && EchoedAt(echo.Copies(position)) is { } echoed && Realizer.PlaysSwitch(echoed)
                    ? note.With(CompositionStateKinds.Instrument, new LayerValue<PartInstrument>(StateDepths.Note, echoed.GetStateValue(CompositionStateKinds.Instrument).Value))
                    : note));
        }
        // a line's stacked notes (LineChords), and a copy's of them, given up where its part switches to an instrument that
        // plays no chords, as a melody's double stops on a piano are where it plays the flute; but a block harmony's, a soli,
        // as its horns play it; and a copy striking its source's, a unison's on a guitar, where its source gives them up, as it
        // strikes them as its source does (LineDoubling.SourceKinds)
        var blocks = draft.Doublings.Where(x => x.Block).Select(x => (Track: trackOf[x.Target], x.Span)).ToArray();
        bool Stacks(int track, double position, StateMap note) =>
            note.GetStateValue(CompositionStateKinds.LineVoices) > 1 && !blocks.Any(x => x.Track == track && x.Span.IsWithin(position));
        bool GivesUp(int track, double position, StateMap note) =>
            Stacks(track, position, note) && StateMap.Aggregate([note, tracks[track].GetEffectiveStateMapAt(position)]) is var state
            && Realizer.PlaysSwitch(state) && !InstrumentRoles.PlaysChords(state.GetStateValue(CompositionStateKinds.Instrument).Value.Program);
        var givenUp = plan.Keys.Where(tracks.ContainsKey)
            .ToDictionary(x => x, x => tracks[x].EventTimeline.Where(n => GivesUp(x, n.Position, n.Value)).Select(n => Math.Round(n.Position, 6)).ToHashSet());
        bool SourceGivesUp(int track, double position, StateMap note) =>
            Stacks(track, position, note) && note.GetStateValue(CompositionStateKinds.Doubled) is var source and > 0
            && trackOf.TryGetValue((TrackRole)(source - 1), out var sourceTrack) && givenUp.TryGetValue(sourceTrack, out var sources)
            && sources.Contains(Math.Round(draft.LaterCopyOf(trackOf, track, position, note) is { } copy ? copy.Copies(position) : position, 6));
        foreach (var track in plan.Keys.Where(tracks.ContainsKey).ToArray())
        {
            var map = tracks[track];
            tracks[track] = map.WithEvents(map.EventTimeline.MapValues((position, note) =>
                GivesUp(track, position, note) || SourceGivesUp(track, position, note)
                    ? note.With(CompositionStateKinds.LineVoices, 0)
                    : note));
        }
        return draft with { Instruments = plan, Timeline = TrackEventStateTimelineMap.Create(draft.Timeline.Duration, tracks.ToImmutable(), draft.Timeline.CommonStateTimelineMap) };
    }

    /// <summary>
    ///     The bass out with the kick where the drums take it out, the low end leaving together into the downbeat: its notes
    ///     there taken out, and one sounding into the span ending where it starts; but in a solo the bass plays, whose line
    ///     goes on, as a soloist's does, whatever the groove under it drops.
    /// </summary>
    internal static SongDraft KickOutBass(SongDecisions song, SongDraft draft)
    {
        var notes = draft.Notes!;
        var kickedOut = BassKickOuts(song, draft);
        foreach (var track in song.Roles.Where(x => x.Value == TrackRole.Bass).Select(x => x.Key).Where(notes.ContainsKey))
        {
            var timeline = notes[track];
            foreach (var (from, to) in kickedOut)
                timeline = timeline.Cleared(from, to);
            notes = notes.SetItem(track, timeline);
        }

        return draft with { Notes = notes };
    }

    /// <summary>
    ///     Where the bass goes out with the kick, as the drums take it out (<see cref="Hold.KickOut" />), but in a solo the
    ///     bass plays, which goes on; the spans in the song's order.
    /// </summary>
    internal static ImmutableArray<(double From, double To)> BassKickOuts(SongDecisions song, SongDraft draft)
    {
        var soloing = song.Solos.Where(x => x.Value.Soloists.Contains(TrackRole.Bass)).Select(x => song.Form.Map.Sections[x.Key]).ToArray();
        return [..draft.Holds(song).Of(Hold.KickOut).Where(x => !soloing.Any(s => s.Start < x.End - 1e-9 && s.End > x.Start + 1e-9)).Select(x => (x.Start, x.End))];
    }

    /// <summary>
    ///     The parts' instruments over the song on their notes, as planned, their articulations' variants played, a copy in
    ///     its source's sound on the program its source plays the note it copies on, an echo's the note it echoes; and what came of
    ///     the instruments' choice points told (<see cref="LanePoints.TellChoices" />).
    /// </summary>
    internal static SongDraft Instruments(SongDecisions song, SongDraft draft)
    {
        var trackOf = song.Playing.TrackOf();
        double Copied(int track, TimelineItem<RealizedNote> note) =>
            draft.LaterCopyOf(trackOf, track, note.Position, note.Value.State) is { } copy ? copy.Copies(note.Position) : note.Position;

        ImmutableSortedDictionary<int, EventTimeline<RealizedNote>> Played(ImmutableDictionary<int, ImmutableArray<SectionInstrument>> plan) =>
            InstrumentsOverTime.Apply(NotesOf(draft), song.Tracks.Definitions, song.Form.Map, plan, Copied);
        var played = Played(draft.Planned);
        var planned = played;
        if (draft.Planned.Values.Any(x => x.Any(section => !section.Points.IsEmpty)))
            using (StateTrace.Pause())
                planned = Played(draft.WithoutPoints);
        return LanePoints.TellChoices(song, draft with
        {
            Notes = played,
            PlannedPrograms = planned.Where(x => song.Tracks.Definitions[x.Key] is PitchInstrumentTrack).ToImmutableDictionary(x => x.Key, x => (ImmutableArray<int>)
                [..x.Value.Select(n => InstrumentsOverTime.ProgramOf(n.Value.State, ((PitchInstrumentTrack)song.Tracks.Definitions[x.Key]).InstrumentCode)).Distinct()])
        });
    }

    /// <summary>
    ///     A hook intro as its chorus plays: every part's notes of the chorus's first phrase as every stage before made them,
    ///     the twin's, the chugs', a figure's, a polymeter's, stop time's, the louder form's and the expression's among them,
    ///     played again over the intro but its last bar, which leads into the chorus as its own; a chorus played as a solo
    ///     left for the intro to quote as written.
    /// </summary>
    internal static SongDraft HookIntro(SongDecisions song, SongDraft draft)
    {
        var map = song.Form.Map;
        if (map.Intro.Kind != IntroKind.Hook)
            return draft;
        var lead = map.Origin - map.Meter.BarDuration;
        if (song.FirstChorus is not var (chorus, index) || song.Solos.ContainsKey(index) || lead <= 1e-9)
            return draft;

        // but a chorus in a key or at a tempo of its own, which the intro's would move, and which the lines' quote plays as it is:
        // where neither changes within the stretch quoted or the intro, and the chorus starts in the intro's
        bool Still<T>(StateTimeline<T> timeline) where T : notnull =>
            !timeline.Any(x => x.Position > 1e-9 && x.Position < lead - 1e-9 || x.Position > chorus.Start + 1e-9 && x.Position < chorus.Start + lead - 1e-9);
        bool StartsAlike<T>(StateTimeline<T> timeline) where T : notnull => Equals(timeline.GetEffectiveValueAt(chorus.Start), timeline.GetEffectiveValueAt(0));
        var (key, tempo) = (draft.Timeline.CommonStateTimelineMap.GetStateTimeline(StateKinds.KeyOffset), draft.Timeline.CommonStateTimelineMap.GetStateTimeline(StateKinds.Tempo));
        var hook = new HookQuote(index, Still(key) && Still(tempo), StartsAlike(key), StartsAlike(tempo));
        if (!hook.Quotes)
        {
            // left out by the tempo's points alone, where the tempo as made would have let it quote, said on the chorus's list
            if (Still(key) && StartsAlike(key) && draft.Unadjusted.GetValueOrDefault(StateKinds.Tempo) is StateTimeline<double> made && Still(made) && StartsAlike(made)
                && song.Sets.PointsAt(song.KeyOf(chorus.SectionId), song.AppearancesAt[index]).TryGetValue(LaneEntries.ChoiceOf(LaneEntries.Of("tempo"), null), out var list))
                return draft with
                {
                    Hook = hook,
                    Overridden =
                    [
                        ..draft.Overridden, new Overridden("set", $"the hook intro is left out: {(Still(tempo) ? "the chorus starts at another tempo than the intro" : "the tempo moves in the chorus's first bars")}")
                            { Section = list.Section.Value, Choice = list.Choice, Appearance = list.Appearance }
                    ]
                };
            return draft with { Hook = hook };
        }

        // a part whose chorus anticipates the change at its phrase's last bar, a note struck an eighth before it and held over
        // it, which the quote plays, leaving its own strike on that bar out, as its chorus does
        bool Anticipates(EventTimeline<RealizedNote> notes) => notes.Any(n => Math.Abs(n.Position - (chorus.Start + lead - Pushes.Early)) < 1e-6 && n.Position + n.Value.Duration > chorus.Start + lead + 1e-6)
                                                              && !notes.Any(n => Math.Abs(n.Position - (chorus.Start + lead)) < 1e-6);
        // the chorus's fade and mix filter points, the whole band's, not quoted, as the intro plays the song's own: said on the
        // chorus's lists where they move the chorus's stretch the intro quotes
        var lists = song.Sets.PointsAt(song.KeyOf(chorus.SectionId), song.AppearancesAt[index]);
        ImmutableArray<Overridden> unquoted =
        [
            ..new[] { ("fade", "fade"), ("mixFilter", "mix filter") }
                .Where(x => lists.ContainsKey(LaneEntries.ChoiceOf(LaneEntries.Of(x.Item1), null))
                            && draft.Unadjusted.GetValueOrDefault(LaneEntries.Of(x.Item1).Kind) is StateTimeline<double> made
                            && draft.Timeline.CommonStateTimelineMap.GetStateTimeline((StateKind<double>)made.StateKind) is var played
                            && made.Positions.Concat(played.Positions).Append(chorus.Start)
                                .Where(at => at >= chorus.Start - 1e-9 && at < chorus.Start + lead - 1e-9)
                                .Any(at => played.GetEffectiveValueAt(at) != made.GetEffectiveValueAt(at)))
                .Select(x => (Words: x.Item2, List: lists[LaneEntries.ChoiceOf(LaneEntries.Of(x.Item1), null)]))
                .Select(x => new Overridden("set", $"the hook intro does not play the chorus's {x.Words} points") { Section = x.List.Section.Value, Choice = x.List.Choice, Appearance = x.List.Appearance })
        ];
        return draft with
        {
            Hook = hook,
            Overridden = [..draft.Overridden, ..unquoted],
            Notes = NotesOf(draft).ToImmutableSortedDictionary(x => x.Key, x =>
            {
                var anticipates = Anticipates(x.Value);
                // the quote's first note sliding in from the chorus's note before it, which the quote leaves out, struck plain,
                // its vibrato waiting its share of the whole note
                var quoted = x.Value.Where(n => n.IsWithin(chorus.Start, chorus.Start + lead)).Select((n, i) => (i == 0 && n.Value.State.GetStateValue(CompositionStateKinds.Bend) == (int)BendKind.Slide
                    ? n.Value with
                    {
                        State = Expression.Unbent(n.Value.State, n.Value.Duration * Meter.SecondsPerBeat(tempo.GetEffectiveValueAt(n.Position)),
                            InstrumentsOverTime.ProgramOf(n.Value.State, ((PitchInstrumentTrack)song.Tracks.Definitions[x.Key]).InstrumentCode))
                    }
                    : n.Value).ToTimelineItem(n.Position - chorus.Start));
                return EventTimeline.Create(x.Value.Duration,
                    x.Value.Where(n => !n.IsWithin(0, lead) && !(anticipates && Math.Abs(n.Position - lead) < 1e-6)).Concat(quoted).OrderBy(n => n.Position));
            })
        };
    }

    /// <summary>How the parts are played beyond their notes, by every section's sound facet.</summary>
    internal static SongDraft ExpressionStage(SongDecisions song, SongDraft draft) =>
        draft with
        {
            Notes = Expression.Apply(
                NotesOf(draft),
                song.Tracks.Definitions,
                song.Form.Map,
                song.Facets[Facet.Sound],
                song.Sound,
                [..song.Sections.Select(x => x.Facets[Facet.Sound])],
                song.Energies,
                song.Soloists,
                draft.Expression ?? throw new InvalidOperationException("The expression is played before it is chosen."),
                position => Meter.SecondsPerBeat(draft.Timeline.CommonStateTimelineMap.GetStateTimeline(StateKinds.Tempo).GetEffectiveValueAt(position)),
                song.Genre,
                [..draft.Timeline.CommonStateTimelineMap.GetStateTimeline(StateKinds.ChordChange).Select(x => x.Position)],
                song.Form.Edits.CutsOf,
                draft.Holds(song),
                song.IntroSource,
                song.DrawsAs,
                song.LiftsInto,
                position => draft.Timeline.CommonStateTimelineMap.GetStateTimeline(CompositionStateKinds.BassSounds).GetEffectiveValueAt(position) > 0
            )
        };

    internal static ImmutableSortedDictionary<int, EventTimeline<RealizedNote>> NotesOf(SongDraft draft) =>
        draft.Notes ?? throw new InvalidOperationException("The notes are played before they are realized.");

    /// <summary>
    ///     The song made by every stage in order, each recorded with how many events or notes every track has after it, a
    ///     stage given left out where it may be, and the song's cancellation asked between them.
    /// </summary>
    /// <param name="skipped">The stages a test leaves out, by their names; each one that may be.</param>
    /// <param name="observe">What is done with the song after each stage, by its name, such as a test's checks of it.</param>
    internal static SongDraft Run(SongDecisions song, SongDraft draft, IReadOnlySet<string> skipped, Action<string, SongDraft> observe, CancellationToken cancellation)
    {
        // the stages left out checked as the song is asked for (SongGenerator.GenerateSong)
        foreach (var stage in All.Where(x => !skipped.Contains(x.Name)))
        {
            cancellation.ThrowIfCancellationRequested();
            draft = stage.Apply(song, draft);
            observe(stage.Name, draft);
            if (StateTrace.IsRunning)
            {
                ImmutableSortedDictionary<int, int> counts = draft.Notes is { } notes
                    ? notes.ToImmutableSortedDictionary(x => x.Key, x => x.Value.Count)
                    : draft.Timeline.TrackTimelineMap.ToImmutableSortedDictionary(x => x.Key, x => x.Value.EventTimeline.Count);
                StateTrace.RecordSong(TracePoints.SongStage, stage.Name, (stage.Name, counts));
            }
        }

        return draft;
    }
}

/// <summary>
///     Whether a hook intro quotes its chorus (<see cref="SongStages.HookIntro" />): the chorus, by its place; whether neither
///     its key nor its tempo changes within the stretch quoted or the intro; and whether it starts in the intro's key and at
///     its tempo.
/// </summary>
internal sealed record HookQuote(int Chorus, bool Still, bool KeyAlike, bool TempoAlike)
{
    /// <summary>Whether the intro quotes the chorus, which it does where the chorus plays as the intro would.</summary>
    public bool Quotes => Still && KeyAlike && TempoAlike;
}

/// <summary>
///     How a bass played its section's octaves in an appearance: on some note, or on none, as it has no weak note after
///     another of its chord on its own line, or as every such note doubles another's line, walks or leads into the next
///     chord, or is held back by more than one of these or by its range.
/// </summary>
internal enum BassOctaves
{
    Played,
    NoCandidate,
    Doubles,
    Walks,
    Leads,
    Blocked
}
