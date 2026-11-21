using Rmg.Core.Events;
using Rmg.Core.Probabilities;

namespace Rmg.Core.Composition;

/// <summary>
///     How loud a note is by how strong its beat is: an accent fixed by the beat's rank in its rhythm pattern, from 0,
///     the strongest, to the pattern's max rank, the weakest, and a variation drawn around it; both as far as the
///     track's dynamics have them (<see cref="CompositionStateKinds.NoteDynamics" />), so that a bass hits its beats
///     alike and a melody moves more. The variation is drawn into the note's velocity, the accent carried as its state and
///     added as it is realized (<see cref="Of" />), so that a note struck at another beat sets its rank alone.
/// </summary>
internal static class BeatAccent
{
    /// <summary>How much louder the strongest beat of a pattern is than its weakest, before the track's dynamics.</summary>
    public const double StrongestAccent = 0.6;

    /// <summary>How much of what is left of the way to the weakest beat each weaker rank keeps: the steps halve.</summary>
    private const double StepRatio = 0.5;

    private static readonly Func<IGenerationContext, double> Variation = Generators.SplineValue();

    /// <summary>
    ///     The accent of a beat: <see cref="StrongestAccent" /> at rank 0 and none at the max rank, falling faster than
    ///     the ranks: the way left to the weakest halves with every rank, and the accent is the square of what is left,
    ///     so 0.6, 0.07, 0 over three ranks. A pattern of a single rank has nothing to set apart.
    /// </summary>
    public static double GetAccent(int rank, int maxRank)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(rank);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(rank, maxRank);

        if (maxRank == 0)
            return 0;

        var share = (1 - Math.Pow(StepRatio, rank)) / (1 - Math.Pow(StepRatio, maxRank));
        return StrongestAccent * Math.Pow(1 - share, 2);
    }

    /// <summary>
    ///     A note's accent as its state carries it, the note's own layer's: its share of the accent, the weakest rank of the
    ///     rhythm its rank is counted against and the rhythm's period and phase, in beats
    ///     (<see cref="CompositionStateKinds.AccentScale" />, <see cref="CompositionStateKinds.AccentTop" />,
    ///     <see cref="CompositionStateKinds.AccentPeriod" />, <see cref="CompositionStateKinds.AccentPhase" />).
    /// </summary>
    public static StateMap StateOf(double scale, int maxRank, double period, double phase)
    {
        return StateMap.FromStates([
            CompositionStateKinds.AccentScale.CreateState(new LayerValue<double>(StateDepths.Note, scale)),
            CompositionStateKinds.AccentTop.CreateState(new LayerValue<int>(StateDepths.Note, maxRank)),
            CompositionStateKinds.AccentPeriod.CreateState(new LayerValue<double>(StateDepths.Note, period)),
            CompositionStateKinds.AccentPhase.CreateState(new LayerValue<double>(StateDepths.Note, phase))
        ]);
    }

    /// <summary>
    ///     A note's beat accent as its state carries it: its scale times the accent of its rank against its rhythm's top
    ///     (<see cref="CompositionStateKinds.BeatRank" />), which the Realizer adds to its velocity, so that a note copied or
    ///     struck again elsewhere plays the accent of the rank it is given there; none for a note whose scale is unset, as
    ///     a hit's that is as loud as given.
    /// </summary>
    public static double Of(StateMap state)
    {
        var scale = state.GetStateValue(CompositionStateKinds.AccentScale);
        if (!scale.IsSet)
            return 0;
        var top = state.GetStateValue(CompositionStateKinds.AccentTop);
        if (!top.IsSet)
            throw new InvalidOperationException("A note's accent has a scale but no top rank to count its rank against.");
        return scale.Value * GetAccent(state.GetStateValue(CompositionStateKinds.BeatRank), top.Value);
    }

    /// <summary>A note's velocity with its beat accent, as the Realizer plays it, for a stage that reads how loud a note is before then.</summary>
    public static double VelocityOf(StateMap state) => state.GetStateValue(StateKinds.Velocity) + Of(state);

    /// <summary>
    ///     A note struck at another beat at a rank its line gives it, such as a walk's or a lead-in's weakest beat: its rank
    ///     there, counted against the top rank given, its accent's scale its own, and its rhythm's period and phase taken off,
    ///     as its rank is its line's, which it keeps wherever it is struck again (<see cref="RestrikeAt(StateMap, Meter, double)" />).
    /// </summary>
    public static StateMap Restrike(StateMap note, int rank, int maxRank) =>
        Ranked(note, rank, maxRank).Except([CompositionStateKinds.AccentPeriod, CompositionStateKinds.AccentPhase]);

    private static StateMap Ranked(StateMap note, int rank, int maxRank) =>
        note.With(CompositionStateKinds.BeatRank, rank).With(CompositionStateKinds.AccentTop, new LayerValue<int>(StateDepths.Note, maxRank));

    /// <summary>
    ///     A note struck again at a place in its bar, at the rank its own rhythm gives the place: the rank of the rhythm's
    ///     slot there, its cycles of its period and phase in the meter as they were drawn from, and the weakest where none
    ///     is, so that a strike and a note of the rhythm at the same place play alike, a rhythm of one rank's every one alike;
    ///     one with no accent, or ranked by its line rather than a rhythm (<see cref="Restrike" />), at its own rank.
    /// </summary>
    public static StateMap RestrikeAt(StateMap source, Meter meter, double inBar)
    {
        var (period, phase) = (source.GetStateValue(CompositionStateKinds.AccentPeriod), source.GetStateValue(CompositionStateKinds.AccentPhase));
        if (!source.GetStateValue(CompositionStateKinds.AccentScale).IsSet || !period.IsSet && !phase.IsSet)
            return source;
        if (!period.IsSet || !phase.IsSet)
            throw new InvalidOperationException("A note's rhythm has a period or a phase without the other.");
        var top = TopOf(source);
        var slots = Slots.GetOrAdd((meter, period.Value, phase.Value, top), x =>
            [..DyadicRankTimeline.GenerateSlots(x.Meter.BarDuration, x.Meter.GetCycles(x.Period, x.Phase), x.Top)]);
        var slot = slots.FirstOrDefault(x => Math.Abs(x.Position - inBar) < 1e-6, new DyadicRankSlot(inBar, top, 0, 0));
        return Ranked(source, slot.Rank, top);
    }

    // every rhythm's slots in its bar once, as a song's notes are struck again on few rhythms, from every thread making a song
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Meter Meter, double Period, double Phase, int Top), DyadicRankSlot[]> Slots = new();

    /// <summary>A note struck again as its rhythm's strongest beat, rank 0, as a figure's strong beat or an ending's downbeat is; one with no accent ranked 0 too.</summary>
    public static StateMap RestrikeStrongest(StateMap source) =>
        source.GetStateValue(CompositionStateKinds.AccentScale).IsSet ? Ranked(source, 0, TopOf(source)) : source.With(CompositionStateKinds.BeatRank, 0);

    private static int TopOf(StateMap note) =>
        note.GetStateValue(CompositionStateKinds.AccentTop) is { IsSet: true } top
            ? top.Value
            : throw new InvalidOperationException("A note's accent has a scale but no top rank to count its rank against.");

    /// <summary>A note as loud as its velocity says, its beat's accent none: its accent's state taken off (<see cref="Of" />).</summary>
    public static StateMap Outright(StateMap note) => note.Except([CompositionStateKinds.AccentScale, CompositionStateKinds.AccentTop, CompositionStateKinds.AccentPeriod, CompositionStateKinds.AccentPhase]);

    /// <summary>
    ///     A note's state as it is realized: its velocity the whole sum, its accent added, so that its velocity is its
    ///     state's (<see cref="Songs.RealizedNote" />); the accent's state kept, which a stage after the notes reads only to
    ///     move the accent as it strikes the note elsewhere (<see cref="RestrikeAt(Songs.RealizedNote, Meter, double)" />),
    ///     never to add it again (<see cref="VelocityOf" /> is for the state before the notes).
    /// </summary>
    public static StateMap Realized(StateMap state, double velocity) => state.With(StateKinds.Velocity, velocity);

    /// <summary>
    ///     A realized note struck again at a place in its bar, as <see cref="RestrikeAt(StateMap, Meter, double)" /> ranks it:
    ///     its velocity moved by its accent there less its accent where it was.
    /// </summary>
    public static Songs.RealizedNote RestrikeAt(Songs.RealizedNote note, Meter meter, double inBar)
    {
        var state = RestrikeAt(note.State, meter, inBar);
        return (note with { State = state }).WithVelocity(note.Velocity + Of(state) - Of(note.State));
    }

    /// <summary>The accent a note's rhythm gives its strongest beat, at the note's scale; none for a note with no accent.</summary>
    public static double StrongestOf(StateMap state) =>
        state.GetStateValue(CompositionStateKinds.AccentScale) is { IsSet: true } scale ? scale.Value * GetAccent(0, TopOf(state)) : 0;

    /// <summary>
    ///     A note's variation around its beat's accent, as far as the spread has it, times the dynamics: its velocity at the
    ///     note's layer, which the accent is added to as it is realized (<see cref="Of" />).
    /// </summary>
    /// <param name="dynamics">How far the track's notes move from its level, 1 as tuned.</param>
    /// <param name="spread">How much of its variation a note plays, its genre's (<see cref="VelocityLayers.SpreadOf" />).</param>
    public static Func<IGenerationContext, double> CreateVariationGenerator(double dynamics, double spread)
    {
        return context => dynamics * spread * Variation(context);
    }
}
