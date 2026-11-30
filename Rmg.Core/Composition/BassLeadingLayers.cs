using System.Collections.Immutable;
using Rmg.Core.Probabilities;

namespace Rmg.Core.Composition;

/// <summary>
///     How much the bass leads into the next chord, drawn by layer: the bass instrument sets where the song starts,
///     and a section moves it. The amount sets, bar by bar, how often its last note before a change leads into it (see
///     <c>StateKinds.ChordApproach</c>); what it lands on in the new chord leans by the section's conventionality, among
///     a genre's landings where it names them (<see cref="Arrivals" />, <c>StateKinds.ChordArrival</c>,
///     <see cref="GenreChoices.BassLanding" />).
/// </summary>
internal static class BassLeadingLayers
{
    /// <summary>Upright, acoustic and fretless basses, which walk into their chords.</summary>
    public const double Walking = 0.8;

    /// <summary>Electric basses and the low winds, in between.</summary>
    public const double Moderate = 0.55;

    /// <summary>Synth basses, which mostly sit on the roots.</summary>
    public const double Plain = 0.15;

    /// <summary>How far the song moves away from its bass's amount, either way.</summary>
    public const double Song = 0.15;

    /// <summary>How far a section moves away from the song's amount, either way.</summary>
    public const double Section = 0.3;

    /// <summary>The chance of a bar leading into the next at the most leading.</summary>
    public const double MaxApproachChance = 0.8;

    /// <summary>
    ///     What the bass lands on in a new chord, and how likely each is, whatever the bass: mostly the root, now and then
    ///     an inversion or the note its figure plays; all but the root lean unconventional.
    /// </summary>
    public static ImmutableArray<Weighted<ChordArrival>> Arrivals { get; } =
    [
        new(0.8, ChordArrival.Root),
        new(0.05, ChordArrival.Third),
        new(0.05, ChordArrival.Fifth),
        new(0.1, ChordArrival.Free)
    ];

    /// <summary>The arrivals' weights at the ends: the root a plain song's, the others leaning unconventional.</summary>
    public static ImmutableArray<(ChordArrival Arrival, ByConvention Weight)> ArrivalWeights { get; } =
    [
        ..Arrivals.Select(x => (x.Value, RhythmicUnconventionality.WeightEnds(x.Weight, x.Value == ChordArrival.Root ? 0 : 1))),
        // a genre's alone, which the songs never play
        (ChordArrival.StepDown, new ByConvention(0, 0, 0))
    ];

    /// <summary>A landing as a genre's page shows it.</summary>
    public static string LabelOf(ChordArrival arrival) => arrival switch
    {
        ChordArrival.Root => "The root",
        ChordArrival.Third => "The third",
        ChordArrival.Fifth => "The fifth",
        ChordArrival.Free => "Its figure's note",
        ChordArrival.StepDown => "A step down",
        _ => throw new ArgumentOutOfRangeException(nameof(arrival), arrival, null)
    };

    /// <summary>
    ///     How far a genre's bass leads into its chords more or less (<see cref="GenreChoices.Bass" />), as the odds of
    ///     leading at its most and their inverse at its least.
    /// </summary>
    public const double GenreLeadOdds = 8;

    /// <summary>How a bar leads into the next, and how likely each way is when it does.</summary>
    public static ImmutableArray<Weighted<ChordApproach>> Approaches { get; } =
    [
        new(0.4, ChordApproach.ScaleStep),
        new(0.25, ChordApproach.HalfStepBelow),
        new(0.15, ChordApproach.Fifth),
        new(0.1, ChordApproach.HalfStepAbove),
        new(0.1, ChordApproach.Anticipation)
    ];

    /// <summary>
    ///     The approaches' weights at the ends: the semitone above, the line's least settled way in, leaning unconventional,
    ///     never in the plainest song, the others as plain as they are middling; and the walk-ups (<see cref="ChordApproach.Walk" />),
    ///     a country bassist's, diatonic or chromatic, a genre's alone, which the songs never play (<see cref="GenreChoices.BassApproach" />).
    /// </summary>
    public static ImmutableArray<(ChordApproach Approach, ByConvention Weight)> ApproachWeights { get; } =
    [
        ..Approaches.Select(x => (x.Value, RhythmicUnconventionality.WeightEnds(x.Weight, x.Value == ChordApproach.HalfStepAbove ? 1 : 0))),
        (ChordApproach.Walk, new ByConvention(0, 0, 0)),
        (ChordApproach.ChromaticWalk, new ByConvention(0, 0, 0))
    ];

    /// <summary>An approach as a genre's page shows it.</summary>
    public static string LabelOf(ChordApproach approach) => approach switch
    {
        ChordApproach.ScaleStep => "A scale step",
        ChordApproach.HalfStepBelow => "A semitone below",
        ChordApproach.HalfStepAbove => "A semitone above",
        ChordApproach.Fifth => "The next chord's fifth",
        ChordApproach.Anticipation => "The next root, early",
        ChordApproach.Walk => "A walk up the scale",
        ChordApproach.ChromaticWalk => "A chromatic walk",
        _ => throw new ArgumentOutOfRangeException(nameof(approach), approach, null)
    };

    /// <summary>
    ///     How the bass moves, as a line (<see cref="LineProfile" />): by step, its notes on the stronger beats the chord's and
    ///     the others passing along the scale, over the whole of its range, which it keeps to rather than to a phrase's shape; it never starts a phrase
    ///     afresh in another register, and varies less than the melody as its sections recur.
    /// </summary>
    public static LineProfile Line { get; } = new(
        RangeWidth: 23,
        RegisterPull: 7,
        LeapSize: 7,
        StrongestWeakRank: 1,
        RepeatChance: 0.2,
        MaxLeapChance: 0.4,
        ContinueChance: 0.85,
        AimOdds: 16,
        RegisterFreedom: 0,
        RegisterFreedomSpread: 0,
        ContourShare: 0,
        ImprovisationShare: 0.5,
        PhraseArc: 0,
        PhraseSwell: 0
    );

    /// <summary>How much the bass moves by step rather than by leap, from 0 to 1 (<see cref="CompositionStateKinds.LineStepwiseness" />).</summary>
    public const double Stepwiseness = 0.8;
}

/// <summary>How the bass's last note before a chord change leads into the next chord's first note.</summary>
public enum ChordApproach
{
    None = 0,

    /// <summary>The scale note next to the next note, from the side the line comes from.</summary>
    ScaleStep = 1,

    /// <summary>A semitone below the next note, in the scale or not.</summary>
    HalfStepBelow = 2,

    /// <summary>A semitone above the next note.</summary>
    HalfStepAbove = 3,

    /// <summary>The next chord's fifth nearest its root, a dominant's way in.</summary>
    Fifth = 4,

    /// <summary>The next note itself, a little early.</summary>
    Anticipation = 5,

    /// <summary>
    ///     A walk by the scale's steps on the bar's last pulses from the note before into the next root a third or a fourth
    ///     away, up or down, as a country bassist walks into the IV (<see cref="LineFills.WalkUps" />); a scale step into it
    ///     where it cannot walk.
    /// </summary>
    Walk = 6,

    /// <summary>A walk by semitones on the bar's last pulses into the next root a third or a fourth away, a wild song's; a scale step into it where it cannot walk.</summary>
    ChromaticWalk = 7
}

/// <summary>What the bass plays on the first note of a new chord.</summary>
public enum ChordArrival
{
    /// <summary>The note its line would play anyway.</summary>
    Free = 0,

    Root = 1,

    /// <summary>The chord's third, for an inversion.</summary>
    Third = 2,

    /// <summary>The chord's fifth, for an inversion.</summary>
    Fifth = 3,

    /// <summary>
    ///     The chord's note a semitone or a whole tone below the last chord's landing, an inversion where it is not the root, so that
    ///     the bass steps down through the chords as a ballad's or a film piano's does; the root where none is.
    /// </summary>
    StepDown = 4,

    /// <summary>
    ///     The chord's guide tone nearest the note before, its third or its seventh, or another of its notes but its root where it
    ///     has neither, as a solo's held background moves by step as the chords change (<see cref="Solos.Backgrounds" />); a
    ///     line's every note asks it, not its chord's first alone.
    /// </summary>
    Guide = 5
}
