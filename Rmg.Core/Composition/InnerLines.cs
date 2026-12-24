using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A line inside a held chord, a stage of the song after it is put together (<see cref="SongStages" />): a chromatic
///     line, the line cliché, or a suspension, the chord's third lifted to its fourth or lowered to its second and back.
/// </summary>
internal static class InnerLines
{
    /// <summary>The chance a section moves a chromatic line inside its held chords, by its chords facet: never in the plainest songs.</summary>
    public static ByConvention Chance { get; } = new(0, 0.15, 0.3);

    /// <summary>How long a chord is held, in bars, before a line moves inside it.</summary>
    public const int Bars = 2;

    /// <summary>
    ///     The chance a section suspends its held chords, by its chords facet: never but in a genre that names it, which
    ///     plays it at its plain end too, a cadence's sus4 as conventional as it is.
    /// </summary>
    public static ByConvention SuspensionChance { get; } = new(0, 0, 0);

    /// <summary>How long a chord is held, in bars, before it is suspended.</summary>
    public const int SuspensionBars = 1;

    /// <summary>
    ///     The chance a suspending section suspends a held chord other than its cadence's, which it always suspends, by its
    ///     chords facet: the cadence's chord alone at the plain end, and every held chord at the wild end.
    /// </summary>
    public static ByConvention Elsewhere { get; } = new(0, 0.3, 1);

    /// <summary>
    ///     How a chord is suspended, by its chords facet, its steps the semitones above its root its third is moved to, the
    ///     third itself after them: sus4 then the third at the plain end, sus2 then sus4 then the third at the wild end, and
    ///     sus2 then the third between.
    /// </summary>
    public static ImmutableArray<(ImmutableArray<int> Steps, ByConvention Weight)> Suspensions { get; } =
    [
        ([5], new ByConvention(1, 0.5, 0)),
        ([2], new ByConvention(0, 0.2, 0)),
        ([2, 5], new ByConvention(0, 0.3, 1))
    ];

    /// <summary>Why a section moves no inner line: no chord of its held long enough outside a solo.</summary>
    public static string NoChordHeld => $"no chord is held {Bars} bars here outside a solo";

    /// <summary>Why a section moves no inner line: no chord of its held long enough has the shape or the scale to take it.</summary>
    public const string NoChordLines = "no held chord here can take the line: its chords hold a sixth or a seventh, or its scale refuses the line's next note";

    /// <summary>Why a section suspends no chord: none of its held a bar outside a solo.</summary>
    public const string NoChordHeldABar = "no chord is held a bar here outside a solo";

    /// <summary>Why a section suspends no chord: an inner line moves inside every chord of its held a bar.</summary>
    public const string LinedThrough = "an inner line moves inside its held chords";

    /// <summary>Why a section suspends no chord: stop time strikes every chord of its held a bar that no inner line moves inside.</summary>
    public const string StoppedThrough = "stop time strikes its held chords and rests";

    /// <summary>Why a section suspends no chord: none held a bar has, by any way of suspending it, a third to move, a step of its scale for it, or the chords' notes to sound it.</summary>
    public const string NoChordSuspends = "no held chord here takes a suspension: none has a third the chords sound and a step of its scale to move it to";

    /// <summary>
    ///     A chromatic line inside a held chord, in a section that takes it, decided as the song's state before the lines are
    ///     placed, so that the melody placed over it fits it as it fits any chord, each step of it a change of chord of the
    ///     same root, the rest of the chord held (<see cref="Cliche" />). A chord a key change moves or leads with, or moved
    ///     by semitones, kept, and a solo's.
    /// </summary>
    internal static SongDraft Apply(SongDecisions song, SongDraft draft)
    {
        var drawn = song.Variants.ToDictionary(variant => variant, variant =>
            song.Stream(SongStream.InnerLines, variant).TestProbability(Chance.At(song.SectionOf(variant).Facets[Facet.Chords], song.Genre.Chance(GenreChoices.HarmonyDevices, "innerLine"))));
        var held = new HeldChords(song, draft);
        // every chord held long enough outside a solo, and the line each would move inside it, which draws nothing, a chord
        // apart from the others
        var chords = held.Held(song.Variants.ToDictionary(x => x, _ => true), Bars).Select(x => (Chord: x, Line: Cliche(x, held.NotesIn, held.At, held.PlayedFrom))).ToArray();
        // each as the editor sets its variant (SongSets.InnerHarmony), what it drew and played recorded: none where no chord of
        // its is held long enough outside a solo, or none of those can take the line, each appearance's own told where others
        // hold one
        var (values, causes) = Decide(song, "innerLine", drawn, TracePoints.InnerLines, (variant, spans, _) =>
            chords.Where(x => x.Chord.Variant == variant && (spans is null || spans.Contains(x.Chord.Span.Start))).ToArray() is not { Length: > 0 } own ? (StageRule.Requires, NoChordHeld)
            : own.All(x => x.Line is not { Lined: true }) ? (StageRule.Requires, NoChordLines)
            : null);
        IEnumerable<(Steps Steps, bool Lined, double Start)> Lining(Func<SectionVariant, bool> taking) =>
            chords.Where(x => taking(x.Chord.Variant) && x.Line is not null).Select(x => (x.Line!.Value.Steps, x.Line!.Value.Lined, x.Chord.Start));
        var lining = Lining(variant => values[variant].Plays).ToArray();
        var steps = new Steps();
        foreach (var line in lining)
            steps.Add(line.Steps);
        // and the chords it would move inside with none set, where a set moves a section's on or off, which a suspension's rule
        // reads as drawn, the chords' state then holding the lines as set
        var unset = values.Values.Any(x => x.Value.Used != x.Value.Drawn)
            ? Lining(variant => values[variant].Drew).Where(x => x.Lined).Select(x => x.Start).ToImmutableHashSet()
            : null;
        return (lining.Any(x => x.Lined) ? held.With(steps, CompositionStateKinds.InnerLine, "Inner line") : draft) with
        {
            VariantDevices = draft.VariantDevices.SetItems(values.Select(x => KeyValuePair.Create((x.Key, SongSets.InnerHarmony.Name, (string?)"innerLine"), x.Value))),
            DeviceCauses = draft.DeviceCauses.SetItems(causes),
            LinedUnset = unset
        };
    }

    /// <summary>
    ///     A suspension inside a held chord, in a section that takes it, a stage of its own after the chords' figures are
    ///     placed and before the lines, so that it reads the notes the chords strike and the melody placed over it fits it
    ///     (<see cref="Suspend" />): each step of it a change of chord of the same root, as the cliché's are, a chord the
    ///     cliché moves inside kept, and a chord in stop time's phrases as drawn, whose chords strike the bar's first beat and
    ///     rest, sounding no step after it (<see cref="StopTime" />).
    /// </summary>
    internal static SongDraft ApplySuspensions(SongDecisions song, SongDraft draft)
    {
        var drawn = song.Variants.ToDictionary(variant => variant, variant => song.Stream(SongStream.Suspensions, variant)
            .TestProbability(SuspensionChance.At(song.SectionOf(variant).Facets[Facet.Chords], song.Genre.Chance(GenreChoices.HarmonyDevices, "suspension"))));
        var held = new HeldChords(song, draft);
        // every chord held a bar outside a solo, and the suspension each would take, drawn from a sequence of the chord's own
        // asked afresh, whether by its draw or by its shape alone, read once each
        var chords = held.Held(song.Variants.ToDictionary(x => x, _ => true), SuspensionBars).ToArray();
        // whether a chord takes a suspension by any of the ways it may be suspended, its cadence and its draws aside, which
        // draws nothing, read once each; a chord's draws made only where its section suspends it, as its sequence is drawn
        // there alone
        var suspends = new Dictionary<double, bool>();
        bool Suspends((double Start, double End, Meter Meter, double Origin, SectionSpan Span, SectionVariant Variant) chord) =>
            suspends.TryGetValue(chord.Start, out var known) ? known
            : suspends[chord.Start] = Suspensions.Any(x => Suspend(chord, (true, x.Steps), false, held.ShapedIn, held.TrackAt, held.Sounding) is not null);
        // each as the editor sets its variant (SongSets.InnerHarmony), what it drew and played recorded: none where no chord of
        // its is held a bar outside a solo, where an inner line moves inside every one or stop time strikes the others, as they
        // play or would with none set, and where none of the rest takes a suspension by any way of suspending it, each
        // appearance's own told where others suspend one; which of those it suspends, and how, as its chords draw, which may
        // be none (SongSets.InnerHarmony's words)
        bool Lined(double start, double end, bool unset) => unset && draft.LinedUnset is { } lined ? lined.Contains(start) : held.Lined(start, end);
        // and one a hook intro plays as its chorus's, stopped where the chorus's is, whose notes it quotes (SongStages.HookIntro)
        var intro = song.Form.Map.Intro.Kind == IntroKind.Hook && song.FirstChorus is var (chorus, index) && !song.Solos.ContainsKey(index)
            ? (End: song.Form.Map.Origin - song.Form.Map.Meter.BarDuration, Source: chorus.Start)
            : (End: 0.0, Source: 0.0);
        bool Stopped(double start, double end, bool unset)
        {
            var (from, to) = start < intro.End - 1e-9 ? (intro.Source + start, intro.Source + Math.Min(end, intro.End)) : (start, end);
            return (unset ? song.Stopping.Unset : song.StopTime).Any(p => p.Start < to - 1e-9 && p.End > from + 1e-9);
        }
        // a chord an inner line set moves inside that it would not unset, whose suspension the chords' state, which holds the
        // line, cannot be asked: taken to suspend as drawn, as its shape is the chords' unlined
        bool Unasked(double start, double end) => held.Lined(start, end);
        var (values, causes) = Decide(song, "suspension", drawn, TracePoints.Suspensions, (variant, spans, unset) =>
            chords.Where(x => x.Variant == variant && (spans is null || spans.Contains(x.Span.Start))).ToArray() is not { Length: > 0 } own ? (StageRule.Requires, NoChordHeldABar)
            : own.Where(x => !Lined(x.Start, x.End, unset)).ToArray() is not { Length: > 0 } free ? (StageRule.Excludes, LinedThrough)
            : free.Where(x => !Stopped(x.Start, x.End, unset)).ToArray() is not { Length: > 0 } open ? (StageRule.Excludes, StoppedThrough)
            : open.Any(x => Unasked(x.Start, x.End) || Suspends(x)) ? null
            : (StageRule.Requires, NoChordSuspends));
        var steps = new Steps();
        foreach (var chord in chords.Where(x => values[x.Variant].Plays && !held.Lined(x.Start, x.End) && !Stopped(x.Start, x.End, false)))
            if (Suspend(chord, DrawSuspension(song, chord), true, held.ShapedIn, held.TrackAt, held.Sounding) is { } suspension)
                steps.Add(suspension);
        return (steps.Falls.Count == 0 ? draft : held.With(steps, CompositionStateKinds.Suspension, "Suspension")) with
        {
            VariantDevices = draft.VariantDevices.SetItems(values.Select(x => KeyValuePair.Create((x.Key, SongSets.InnerHarmony.Name, (string?)"suspension"), x.Value))),
            DeviceCauses = draft.DeviceCauses.SetItems(causes)
        };
    }

    /// <summary>
    ///     A device of a section's held chords decided for each variant (<see cref="SongSets.InnerHarmony" />), as the editor
    ///     sets it in place of what it drew, its rule played over either: what it drew and played recorded, and traced as it
    ///     plays, each as an appearance's own where it is its variant (<see cref="StateTraceEntry.Appearance" />), and the
    ///     appearances of it that play it otherwise by the rule of their own where others play it; and each rule's cause in
    ///     words as it plays, the variant's and an appearance's own (<see cref="SongDraft.DeviceCauses" />).
    /// </summary>
    /// <param name="rule">
    ///     The rule that keeps the device out of a variant, or of one of its appearances by the starts of the stretches it plays as,
    ///     as it plays or would unset, and its cause; none where it plays.
    /// </param>
    private static (Dictionary<SectionVariant, HeldDevice> Values, Dictionary<(SectionVariant, string, string?, int?), string> Causes) Decide(SongDecisions song, string option,
        Dictionary<SectionVariant, bool> drawn, string point, Func<SectionVariant, ISet<double>?, bool, (StageRule Rule, string Cause)?> rule)
    {
        var own = song.Form.Map.Plays.Where(x => !x.IsEnding).ToLookup(x => song.VariantAt(x.Index));
        var values = new Dictionary<SectionVariant, HeldDevice>();
        var causes = new Dictionary<(SectionVariant, string, string?, int?), string>();
        foreach (var variant in song.Variants)
            using (song.Recording(variant))
            {
                var value = song.SetsOf(variant).Switch(SongSets.InnerHarmony, option, variant.Id, song.KeyOf(variant.Id), null, drawn[variant], (on, unset) =>
                {
                    if (!on || rule(variant, null, unset) is not var (by, cause))
                        return (on, null);
                    if (!unset)
                        causes[(variant, SongSets.InnerHarmony.Name, option, null)] = cause;
                    return (false, by);
                });
                var heldBy = value.Used.Value == 1
                    ? own[variant].GroupBy(x => x.Index).Select(x => (x.Key, Rule: rule(variant, x.Select(play => play.Span.Start).ToHashSet(), false))).Where(x => x.Rule is not null).ToArray()
                    : [];
                foreach (var (index, by) in heldBy)
                    causes[(variant, SongSets.InnerHarmony.Name, option, index)] = by!.Value.Cause;
                values[variant] = new HeldDevice(value, heldBy.ToImmutableDictionary(x => x.Key, x => x.Rule!.Value.Rule));
                StateTrace.RecordSection(point, SectionGenerator.SectionTrace, variant.Id, $"{value.Used.Value == 1}", value.Used.Value == 1);
            }
        return (values, causes);
    }

    /// <summary>The song's held chords as a stage finds them, and the chords' notes and state in them.</summary>
    private sealed class HeldChords
    {
        private readonly SongDecisions _song;
        private readonly SongDraft _draft;
        private readonly StateTimelineMap _common;
        private readonly double[] _changes;
        private readonly HashSet<double> _kept;
        private readonly KeyValuePair<int, IInstrumentTrack> _chordsTrack;
        private readonly EventStateTimelineMap<StateMap>? _chordsMap;
        // the chords' notes over their state and the song's as the realizer reads them (Realizer.Striking)
        private readonly EventStateTimelineMap<StateMap>? _striking;
        private readonly EventTimeline<StateMap>? _chords;
        private readonly EventTimeline<StateMap>[] _pitched;

        public HeldChords(SongDecisions song, SongDraft draft)
        {
            (_song, _draft) = (song, draft);
            _common = draft.Timeline.CommonStateTimelineMap;
            // the chords' changes, an inner line's steps, which hold their chord's root, aside
            _changes = Realizer.HeldChanges(_common);
            _kept = draft.Chains.SelectMany(x => x.Chords.Append(x.Change)).ToHashSet();
            _chordsTrack = song.Track(TrackRole.Chords);
            _chordsMap = draft.Timeline.TrackTimelineMap.GetValueOrDefault(_chordsTrack.Key);
            _chords = _chordsMap?.EventTimeline;
            _striking = _chordsMap is null ? null : Realizer.Striking(_chordsMap, _chordsTrack.Value, _common);
            _pitched = [..draft.Timeline.TrackTimelineMap.Where(x => song.Tracks.Definitions[x.Key] is PitchInstrumentTrack).Select(x => x.Value.EventTimeline)];
        }

        /// <summary>
        ///     Every chord held long enough in a section that takes the line, and in an intro that plays as one, a hook's or an
        ///     intro of entries' window, as its source takes it, but in a solo, its source's: where it starts and ends, its bars
        ///     counted from its own start, and the section as the appearance plays it; a chord a key change moves or leads with,
        ///     or moved by semitones, kept.
        /// </summary>
        public IEnumerable<(double Start, double End, Meter Meter, double Origin, SectionSpan Span, SectionVariant Variant)> Held(IReadOnlyDictionary<SectionVariant, bool> taking, int bars)
        {
            var holds = _draft.Holds(_song);
            return _song.Form.Map.Plays
                .Where(x => !x.IsEnding && taking[_song.VariantAt(x.Index)] && !holds.Meets(Hold.Solo, x.Source.Start, x.Source.End)).Select(x => (x.Span, Variant: _song.VariantAt(x.Index)))
                .SelectMany(play => _changes.Where(x => Span.Within(x, play.Span.Start, play.Span.End))
                    .Select(x => (Start: x, End: Math.Min(_changes.FirstOrDefault(c => c > x + 1e-9, play.Span.End), play.Span.End), play.Span.Meter, Origin: play.Span.Start, play.Span, play.Variant))
                    .Where(x => x.End - x.Start >= bars * x.Meter.BarDuration - 1e-9))
                .Where(x => !_kept.Contains(x.Start) && _common.GetEffectiveStateMapAt(x.Start).GetStateValue(StateKinds.ChordShift) == 0);
        }

        /// <summary>Whether an inner line moves inside a chord already.</summary>
        public bool Lined(double start, double end) =>
            _common.GetStateTimeline(CompositionStateKinds.InnerStep).Any(x => x.Value != 0 && x.Position > start + 1e-9 && x.Position < end - 1e-9);

        /// <summary>The chords' notes in a chord.</summary>
        public StateMap[] NotesIn(double start, double end) => _chords?.Where(x => x.IsWithin(start, end)).Select(x => x.Value).ToArray() ?? [];

        /// <summary>Every pitched part's shaped notes in a chord.</summary>
        public StateMap[] ShapedIn(double start, double end) =>
        [
            .._pitched.SelectMany(x => x.Where(n => n.IsWithin(start, end)).Select(n => n.Value))
                .Where(x => !x.GetStateValue(StateKinds.ChordNotePitchOffsets).IsDefaultOrEmpty)
        ];

        /// <summary>The chords' state at a place, the section's home among it, with no note's.</summary>
        public StateMap TrackAt(double at) => _chordsMap is null ? _common.GetEffectiveStateMapAt(at) : Realizer.StateAt(StateMap.Default, at, _chordsMap, _chordsTrack.Value, _common);

        /// <summary>
        ///     The chord as the chords' note at a place sounds it, in its own scale where it has one, the section's otherwise, or
        ///     as the chords' state has it there where they sound none.
        /// </summary>
        public (StateMap? Played, StateMap State) At(double at)
        {
            var played = _chords?.LastOrDefault(x => x.Position <= at + 1e-9).Value;
            return (played, played is null ? TrackAt(at) : Realizer.StateAt(played, at, _chordsMap!, _chordsTrack.Value, _common));
        }

        /// <summary>
        ///     The chords' notes sounding from a place to another, each in its state as the realizer reads it: the one sounding
        ///     there, and every one they strike after it before the other, whose shape the realizer strikes a note held into a
        ///     step in (<see cref="Realizer.Struck" />).
        /// </summary>
        public StateMap[] PlayedFrom(double from, double end) =>
            _chords is null ? [] :
            [
                .._chords.Where(x => x.Position > from + 1e-9 && x.Position < end - 1e-9).Prepend(_chords.LastOrDefault(x => x.Position <= from + 1e-9))
                    .Where(x => x.Value is not null).Select(x => Realizer.StateAt(x.Value, Math.Max(x.Position, from), _chordsMap!, _chordsTrack.Value, _common))
            ];

        /// <summary>
        ///     The notes the chords strike in each of a held chord's steps about to be placed, from one to the next, as the
        ///     realizer strikes them with the steps in the song's state, as <see cref="With" /> writes them (<see cref="Realizer.Struck" />):
        ///     those they strike again at a step among them, each in its state there. Read over the chords' notes from a bar
        ///     before the chord to the first at or after its end, as a note struck again is struck within a bar of the one it
        ///     goes on from.
        /// </summary>
        /// <param name="steps">The chord's steps, as the stage would write them.</param>
        /// <param name="positions">Where the steps start, the chord's start first.</param>
        /// <param name="end">Where the chord ends.</param>
        /// <param name="bar">How long the chord's bars are.</param>
        public StateMap[][] Sounding(Steps steps, double[] positions, double end, double bar)
        {
            if (_striking is null)
                return [..positions.Skip(1).Select(_ => Array.Empty<StateMap>())];
            var chords = _striking.EventTimeline;
            var after = chords.FirstOrDefault(x => x.Position >= end - 1e-9, new TimelineItem<StateMap>(double.PositiveInfinity, StateMap.Default)).Position;
            var near = EventTimeline.Create(chords.Duration, chords.Where(x => x.Position > positions[0] - bar + 1e-9 && x.Position < after + 1e-9));
            var striking = _striking.WithEvents(near).MergeStateTimelineMap(Timelines(steps, CompositionStateKinds.Suspension, "Suspension").OfScope(StateScope.Render));
            var struck = Realizer.Struck(_chordsTrack.Value.Role, striking, _song.Form.Map.PlaceOf);
            return
            [
                ..Enumerable.Range(0, positions.Length - 1).Select(k => struck.Where(x => x.Position > positions[k] - 1e-9 && x.Position < positions[k + 1] - 1e-9)
                    .Select(x => Realizer.StateAt(x.Value, x.Position, _chordsMap!, _chordsTrack.Value, _common)).ToArray())
            ];
        }

        /// <summary>The draft with an inner line's steps as its state, what each moves the chord by as the kind given, in a layer of its own.</summary>
        public SongDraft With(Steps steps, StateKind<int> moves, string layer) =>
            _draft with { Timeline = _draft.Timeline.MergeStateTimelineMap(Timelines(steps, moves, layer)) };

        /// <summary>An inner line's steps as the song's state, what each moves the chord by as the kind given, in a layer of its own.</summary>
        private StateTimelineMap Timelines(Steps steps, StateKind<int> moves, string layer)
        {
            static IEnumerable<TimelineItem<T>> Once<T>(IEnumerable<TimelineItem<T>> items) => items.GroupBy(x => x.Position).Select(x => x.Last()).OrderBy(x => x.Position);
            var duration = _common.Duration;
            return StateTimelineMap.Create(duration,
            [
                StateTimeline.Create(duration, moves, Once(steps.Falls)).WithLayer(layer),
                StateTimeline.Create(duration, CompositionStateKinds.InnerStep, Once(steps.Numbers)).WithLayer(layer),
                StateTimeline.Create(duration, StateKinds.ChordChange, Once(steps.Marks)).WithLayer(layer),
                StateTimeline.Create(duration, StateKinds.ScaleAlterations, Once(steps.Scales)).WithLayer(layer)
            ]);
        }
    }

    /// <summary>
    ///     An inner line's steps as the song's state: what each moves the chord by, its number among them, from 1, the mark
    ///     that makes it a change of chord, and the scale altered to hold it, each undone at the chord's end.
    /// </summary>
    private sealed record Steps(List<TimelineItem<int>> Falls, List<TimelineItem<int>> Numbers, List<TimelineItem<int>> Marks, List<TimelineItem<LayerValue<StepAlterations>>> Scales)
    {
        public Steps() : this([], [], [], [])
        {
        }

        /// <summary>Another's steps added to these.</summary>
        public void Add(Steps other)
        {
            Falls.AddRange(other.Falls);
            Numbers.AddRange(other.Numbers);
            Marks.AddRange(other.Marks);
            Scales.AddRange(other.Scales);
        }
    }

    /// <summary>
    ///     A chromatic line inside a held chord, the line cliché: over a chord two bars long or longer that the chords play as
    ///     a triad or a power chord, the chord's root voice falling a semitone each quarter of the chord, on the meter's group
    ///     nearest it, the root, its major seventh, its seventh and its sixth, as the chords Cmaj7, C7 and C6 over C, the
    ///     chord's scale altered to hold the fallen note where it has it not (a C7's B♭ in C major); one of a sixth or a
    ///     seventh of its own kept, and a line stopped where the scale cannot take its next note. None where the chords play the
    ///     chord otherwise; and whether its line moves, the steps undone at its end either way. A chord's line reads the chords'
    ///     notes and the song's state alone, drawing nothing, apart from any other chord's.
    /// </summary>
    private static (Steps Steps, bool Lined)? Cliche((double Start, double End, Meter Meter, double Origin, SectionSpan Span, SectionVariant Variant) chord,
        Func<double, double, StateMap[]> notesIn, Func<double, (StateMap? Played, StateMap State)> at, Func<double, double, StateMap[]> playedFrom)
    {
        // a chord the chords play as a triad or a power chord, its root among its notes and none from its sixth up but the
        // root again, which the line passes through: the shape every note of the chords in it has, as every part has it then
        bool Lines((double Start, double End) chord) =>
            notesIn(chord.Start, chord.End) is { Length: > 0 } notes
            && notes.All(note => note.GetStateValue(StateKinds.ChordNotePitchOffsets) is { IsEmpty: false } heights
                                 && heights.Any(IsRoot) && heights.All(x => IsRoot(x) || x * Realizer.OctaveNoteCount < Highest));
        static bool IsRoot(double height) => Math.Abs(height - Math.Round(height)) < 1e-9;
        if (!Lines((chord.Start, chord.End)))
            return null;
        var steps = new Steps();
        var lined = false;
        var (start, end, meter, origin, _, _) = chord;
        var before = start;
        for (var quarter = 1; quarter < 4; quarter++)
        {
            // on the meter's nearest group, never on the step before it
            var position = origin + meter.NearestGroupStart(start + quarter * (end - start) / 4 - origin);
            if (position <= before + 1e-9 || position >= end - 1e-9)
                break;
            before = position;
            var (played, state) = at(position);
            var (offsets, root, context) = Realizer.GetChord(state);
            // the fallen note a step or two under the root, the seventh's step for the first two quarters and the sixth's
            // for the third, each within a semitone of it in every mode, raised or lowered onto it where the scale has it
            // not, the chord's own alterations kept: a minor chord's flat sixth raised, never its seventh lowered beside it
            var target = context.Root - quarter;
            var step = quarter < 3 ? -1 : -2;
            if (Altered(state, offsets, root, context, step, target) is not { } line)
                break;
            // and where the chords' notes sound it, the one there and every one after it to the chord's end, which holds the
            // step where the line stops, and whose shape a note held into a step is struck in: the fallen note in place of the
            // root, as a shape with a note a semitone over its root would snap back onto it
            if (played is not null
                && playedFrom(position, end).Any(note => Realizer.GetChordNotes(note.With(CompositionStateKinds.InnerLine, quarter)
                        .With(StateKinds.ScaleAlterations, new LayerValue<StepAlterations>(StateDepths.Note, line))) is var (sounding, _, classes)
                    && (!classes.Contains((sounding.Root - quarter).Mod(Realizer.OctaveNoteCount)) || classes.Contains(sounding.Root.Mod(Realizer.OctaveNoteCount)))))
                break;
            lined = true;
            steps.Falls.Add(quarter.ToTimelineItem(position));
            steps.Numbers.Add(quarter.ToTimelineItem(position));
            steps.Marks.Add((Change * quarter).ToTimelineItem(position));
            steps.Scales.Add(new LayerValue<StepAlterations>(StateDepths.Note, line).ToTimelineItem(position));
        }

        steps.Falls.Add(0.ToTimelineItem(end));
        steps.Numbers.Add(0.ToTimelineItem(end));
        steps.Marks.Add(0.ToTimelineItem(end));
        steps.Scales.Add(LayerValue<StepAlterations>.Unset.ToTimelineItem(end));

        return (steps, lined);
    }

    /// <summary>
    ///     A suspension inside a held chord: over a chord a bar long or longer whose shape every pitched part plays it in has a
    ///     third and none of the notes it moves to, the third lifted to the chord's fourth or lowered to its second and back to the
    ///     third, as Dsus4–D or Asus2–Asus4–A, its steps at even parts of the chord on the meter's group nearest each, the
    ///     first on the chord's change; in a suspending section the chord held over a phrase's last bar, its cadence's,
    ///     and the others now and then (<see cref="Elsewhere" />), each drawn by its place in the pattern, so that every pass
    ///     suspends the same chords alike (<see cref="Suspensions" />). The chord's scale altered by a semitone to hold the
    ///     fourth or the second where it has it not (Fsus4's B♭ in C major), the chord's own alterations kept, and a chord
    ///     kept as it is where a step cannot be made: in a scale of other than seven notes, without a third on its third
    ///     step, or where the chords sound no note in a step or one that would not sound it. None where the chord is not
    ///     suspended, by its draws (<see cref="DrawSuspension" />); or whether it would be suspended by its shape alone, its
    ///     cadence and its draw aside, where it is not drawing.
    /// </summary>
    private static Steps? Suspend((double Start, double End, Meter Meter, double Origin, SectionSpan Span, SectionVariant Variant) held,
        (bool Elsewhere, ImmutableArray<int> Targets) draw, bool drawing,
        Func<double, double, StateMap[]> shapedIn, Func<double, StateMap> trackAt, Func<Steps, double[], double, double, StateMap[][]> sounding)
    {
        var (start, end, meter, origin, span, _) = held;
        var (elsewhere, targets) = draw;
        var bar = span.BarOf(end - 1e-6);
        var cadence = span.EndsPhrase(bar) && Math.Abs(span.Bar(bar).End - end) < 1e-9;
        if (drawing && !(cadence || elsewhere) || !Suspends(shapedIn(start, end), targets))
            return null;
        // the steps at even parts of the chord, the first at its start, the third's last, each on the meter's nearest
        // group and after the one before
        var positions = new double[targets.Length + 1];
        positions[0] = start;
        for (var k = 1; k < positions.Length; k++)
            positions[k] = origin + meter.NearestGroupStart(start + k * (end - start) / positions.Length - origin);
        if (Enumerable.Range(1, targets.Length).Any(k => positions[k] <= positions[k - 1] + 1e-9) || positions[^1] >= end - 1e-9)
            return null;
        var (lines, thirds) = (new List<StepAlterations>(), new List<int>());
        for (var k = 0; k < targets.Length; k++)
        {
            var state = trackAt(positions[k]);
            var (offsets, root, chord) = Realizer.GetChord(state);
            // a scale of seven notes, its third step the chord's third, and the note moved to, the fourth's step or the
            // second's, on it or a semitone from it
            var third = chord.GetPitch(2) - chord.Root;
            if (offsets.Length != Scales.StepCount || third is not (3 or 4)
                || Altered(state, offsets, root, chord, targets[k] == 5 ? 3 : 1, chord.Root + targets[k]) is not { } line)
                break;
            lines.Add(line);
            thirds.Add(third);
        }

        if (lines.Count < targets.Length)
            return null;
        var suspension = new Steps();
        for (var k = 0; k < positions.Length; k++)
        {
            suspension.Falls.Add((k < targets.Length ? targets[k] : 0).ToTimelineItem(positions[k]));
            suspension.Scales.Add((k < targets.Length ? new LayerValue<StepAlterations>(StateDepths.Note, lines[k]) : LayerValue<StepAlterations>.Unset).ToTimelineItem(positions[k]));
            if (k == 0)
                continue;
            suspension.Numbers.Add(k.ToTimelineItem(positions[k]));
            suspension.Marks.Add((Change * (SuspensionMark + k)).ToTimelineItem(positions[k]));
        }

        suspension.Numbers.Add(0.ToTimelineItem(end));
        suspension.Marks.Add(0.ToTimelineItem(end));
        // and the chords sounding each step as they would strike it with the steps placed, every note of theirs in it the
        // note moved to in place of the third
        var heard = sounding(suspension, positions, end, meter.BarDuration);
        if (Enumerable.Range(0, targets.Length).Any(k => heard[k].Length == 0 || heard[k].Any(x => Realizer.GetChordNotes(x.With(CompositionStateKinds.Suspension, targets[k])
                .With(StateKinds.ScaleAlterations, new LayerValue<StepAlterations>(StateDepths.Note, lines[k]))) is var (chordOf, _, classes)
            && (!classes.Contains((chordOf.Root + targets[k]).Mod(Realizer.OctaveNoteCount)) || classes.Contains((chordOf.Root + thirds[k]).Mod(Realizer.OctaveNoteCount))))))
            return null;
        return suspension;
    }

    /// <summary>
    ///     A held chord's draws for its suspension, by its place in its pattern, so that every pass suspends it alike: whether a
    ///     chord other than a cadence's is suspended (<see cref="Elsewhere" />), and the steps it is suspended by (<see cref="Suspensions" />).
    /// </summary>
    private static (bool Elsewhere, ImmutableArray<int> Targets) DrawSuspension(SongDecisions song,
        (double Start, double End, Meter Meter, double Origin, SectionSpan Span, SectionVariant Variant) held)
    {
        var facet = song.SectionOf(held.Variant).Facets[Facet.Chords];
        var context = song.Stream(SongStream.Suspensions, held.Variant, song.Form.Map.PatternPlaceKey(held.Start));
        var elsewhere = context.TestProbability(Elsewhere.At(facet));
        return (elsewhere, context.Pick(ByConvention.Weigh(Suspensions.Select(x => (x.Steps, x.Weight)), facet)));
    }

    /// <summary>
    ///     Whether the parts' shaped notes in a chord each have a third and none of the notes a suspension moves it to, in any
    ///     octave: a triad, a seventh or a sixth, never a power chord or a chord suspended already.
    /// </summary>
    private static bool Suspends(StateMap[] notes, ImmutableArray<int> targets) =>
        notes.Length > 0 && notes.All(note => Realizer.Suits(note.GetStateValue(StateKinds.ChordNotePitchOffsets), targets.AsSpan()));

    /// <summary>
    ///     The chord's scale alterations with a step of it, counted from the chord's root, raised or lowered a semitone onto a
    ///     pitch where it has it not, the chord's own kept; none where it is further, the chord's own move it already, or the
    ///     scale would fall out of order.
    /// </summary>
    private static StepAlterations? Altered(StateMap state, ImmutableArray<int> offsets, int root, ChordContext chord, int step, int target)
    {
        var alterations = state.GetStateValue(StateKinds.ScaleAlterations) is { IsSet: true } own ? own.Value : StepAlterations.None;
        var index = (root + step).Mod(offsets.Length);
        var by = target - chord.GetPitch(step);
        var moved = by == 0 ? alterations
            : Math.Abs(by) == 1 && alterations.By(index) == 0
                ? new StepAlterations(alterations.Raised | (by > 0 ? 1 << index : 0), alterations.Lowered | (by < 0 ? 1 << index : 0))
                : (StepAlterations?)null;
        var unaltered = state.GetStateValue(StateKinds.ScaleOffsets) is { IsEmpty: false } scale ? scale : offsets;
        return moved is { } line && Realizer.TryAlterScaleSteps(unaltered, line) is not null ? line : null;
    }

    /// <summary>How high above its root a chord's notes may reach, in semitones, for a line to fall through it: under its sixth.</summary>
    private const double Highest = 8.5;

    /// <summary>How far a quarter of an inner line moves the chord changes' count, so that each is a change of its own, unlike the chords' around it.</summary>
    private const int Change = 1000;

    /// <summary>How far a suspension's steps' marks are from the cliché's, so that the two are never told alike.</summary>
    private const int SuspensionMark = 10;
}
