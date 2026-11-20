using System.Collections.Immutable;
using Rmg.Core.Probabilities;

namespace Rmg.Core.Composition;

/// <summary>A figure a soloist's runs are made of, played again from note to note.</summary>
public enum SoloShape
{
    /// <summary>Up or down the scale, step by step.</summary>
    Scale,

    /// <summary>A short figure played again a step on, and again, as a sequence climbs.</summary>
    Sequence,

    /// <summary>The scale's thirds stacked from the note it is on, broken, a sequence of the scale's own chords as it moves a third on.</summary>
    Arpeggio,

    /// <summary>Around a note, a step above it and below and back.</summary>
    Turn,

    /// <summary>A note struck again between every other, as a pedal under a moving line.</summary>
    Pedal,

    /// <summary>The chord's own notes, broken, its anchor moving to the chord's next note: an arpeggio of the chord sounding.</summary>
    Chord,

    /// <summary>The chord's own notes leaping and turning, wide, as a tapper's figure is.</summary>
    Wide
}

/// <summary>
///     A figure a soloist's runs are made of: its notes as steps from its anchor, its first, up the set it plays in, the
///     scale's or the chord's own notes, a cell playing as many of them as it has notes; how far the anchor moves on to the
///     next cell in that set; and whether it walks, its next cell going on past where it ended, as a burst does.
/// </summary>
internal sealed record SoloFigure(ImmutableArray<int> Steps, bool OnChord, int Advance, bool Walks)
{
    /// <summary>
    ///     A shape's own figure: a scale's straight on, a sequence's and a turn's a step on, an arpeggio's, the scale's
    ///     thirds stacked from wherever it is, a third, a pedal's under its moving notes a step, and a chord's or a wide
    ///     figure's, the chord's notes, its next note.
    /// </summary>
    public static SoloFigure Of(SoloShape shape) => shape switch
    {
        SoloShape.Scale => new([0, 1, 2, 3, 4, 5, 6, 7, 8], false, 1, true),
        SoloShape.Sequence => new([0, 1, 2, 3, 4, 5, 6, 7, 8], false, 1, false),
        SoloShape.Arpeggio => new([0, 2, 4, 7, 9, 11, 14, 16, 18], false, 2, false),
        SoloShape.Turn => new([0, 1, 0, -1], false, 1, false),
        SoloShape.Pedal => new([0, 1, 0, 2, 0, 3, 0, 4, 0], false, 1, false),
        SoloShape.Chord => new([0, 1, 2, 3, 4, 5, 6, 7, 8], true, 1, false),
        SoloShape.Wide => new([0, 1, 2, 4, 2, 1], true, 1, false),
        _ => throw new ArgumentOutOfRangeException(nameof(shape), shape, null)
    };
}

/// <summary>
///     A soloist of a song, whose solos sound like one player's, as the drummer's fills do (<see cref="Drummer" />): the
///     speeds it runs at, in notes a beat, the sizes of the cells its runs are made of, and whether it groups cells of
///     several sizes into a larger figure, such as five and seven; the shapes it plays them in; how often it pauses; how
///     far and how fast its intensity swings; how wide it ranges, in scale steps; and how far it leans to bigger bends and
///     to slides, and whether it bends at all and sings a vibrato at all, its own choice rather than the song's, which is
///     the band's, a guitar or a synth lead the likelier to bend. Drawn once for every part that solos in a song, by the
///     song's melody facet, its expression by the sound facet: at the plain end 8ths and 16ths in cells of three or four, the scale, a sequence or the chord, and a steady
///     player; at the wild end any speed, cells of five, seven or nine grouped, and one who swings from runs to long notes
///     in a beat. A soloist on an instrument that plays chords stacks some of its notes, the chord's notes under its own,
///     as a pianist's or a guitarist's solo does, as many as it favours, and a wild one now and then planes them, its
///     chord's shape moved with its line.
/// </summary>
internal sealed record Soloist(
    ImmutableArray<int> Speeds,
    ImmutableArray<int> CellSizes,
    bool Groups,
    ImmutableArray<SoloShape> Shapes,
    double PauseRate,
    double Volatility,
    double JumpChance,
    int RegisterSteps,
    double BendLean,
    double SlideLean,
    double MaxNotesASecond,
    bool Bends,
    bool Vibrates,
    double Stamina,
    ImmutableArray<int> PhraseBars,
    double OffBarChance,
    double BreathChance,
    ImmutableDictionary<SoloGesture, double> GestureWeights,
    double BendRate,
    double ChordRate,
    int Voices,
    bool Planes,
    bool Octaves,
    bool Approaches,
    double MotifInversion,
    double LandingChance,
    int TopReach,
    double PhraseArc
)
{
    /// <summary>
    ///     Whether the soloist mutes now and then an unaccented note of a lick at 16ths or slower, a ghost, as a funk player's
    ///     percussive line does, never a run's nor a fast lick's (<see cref="SoloLines.GhostRate" />); a song's decision for its
    ///     soloist (<see cref="Articulations.SoloGhostChance" />).
    /// </summary>
    public bool Ghosts { get; init; }

    /// <summary>
    ///     The chance a phrase after its first comes in early, on a pickup half a beat to a beat and a half before its bar,
    ///     out of the rest the phrase before leaves, as a blues or a jazz player leads into a line; a song's decision for its
    ///     soloist (<see cref="PickupChances" />).
    /// </summary>
    public double PickupChance { get; init; }

    /// <summary>The chance a soloist's phrase comes in on a pickup, by the melody facet; a genre's where it names it (<see cref="GenreChoices.SoloStyle" />).</summary>
    public static ByConvention PickupChances { get; } = new(0.1, 0.3, 0.4);

    /// <summary>
    ///     Whether the soloist leaves space, as a blues player does: its section's lines each a call of a bar, an answer on its
    ///     motif and a rest the band fills, its gestures leaning to held notes and its runs a beat at most; a song's decision
    ///     for its soloist (<see cref="SpaceChances" />).
    /// </summary>
    public bool Spacious { get; init; }

    /// <summary>
    ///     The chance a pitched soloist leaves space, by the melody facet: never at the plain end, and no more apt in a wild
    ///     song than in a middling one; a genre's where it names it, the Blues' most.
    /// </summary>
    public static ByConvention SpaceChances { get; } = new(0, 0.1, 0.1);

    /// <summary>
    ///     Whether the soloist riffs on the band's rhythm now and then, a note or two struck on its onsets, as a funk horn or a
    ///     Latin soloist does (<see cref="SoloGesture.Rhythm" />); a song's decision for its soloist (<see cref="RiffChances" />).
    /// </summary>
    public bool Riffs { get; init; }

    /// <summary>
    ///     Whether the soloist plays its own figures, a turning or a wide one drawn for each shape it favours, rather than the
    ///     shapes' own (<see cref="DrawFigures" />); a song's decision for its soloist (<see cref="OwnFigureChances" />).
    /// </summary>
    public bool OwnFigures { get; init; }

    /// <summary>The chance a pitched soloist plays its own figures: every one's, but a genre's where it names it.</summary>
    public static ByConvention OwnFigureChances { get; } = new(1, 1, 1);

    /// <summary>
    ///     Whether the soloist plays a run's figure as many times running as its speed has it and holds the rest of its
    ///     gesture on a note of the chord (<see cref="SoloLines.RepeatsAt" />), rather than run its cells to the gesture's end;
    ///     a song's decision for its soloist (<see cref="RepeatChances" />).
    /// </summary>
    public bool Repeats { get; init; }

    /// <summary>The chance a pitched soloist plays a run's figure again and again: every one's, but a genre's where it names it.</summary>
    public static ByConvention RepeatChances { get; } = new(1, 1, 1);

    /// <summary>
    ///     Whether the soloist's pause right after a run leans away (<see cref="SoloLines.PauseAfterRunOdds" />), so that its
    ///     silences fall after its held notes and licks rather than between its runs, a pitched soloist's, not a drummer's
    ///     round its kit; a song's decision for its soloist (<see cref="SettleChances" />).
    /// </summary>
    public bool Settles { get; init; }

    /// <summary>The chance a pitched soloist's silences fall after its held notes and licks: every one's, but a genre's where it names it.</summary>
    public static ByConvention SettleChances { get; } = new(1, 1, 1);

    /// <summary>The chance a pitched soloist riffs on the band's rhythm, by the melody facet: seldom; a genre's where it names it, Funk's the most.</summary>
    public static ByConvention RiffChances { get; } = new(0, 0.05, 0.1);

    /// <summary>
    ///     The chance a run's note off the beat approaches its next on the beat chromatically, a semitone beside it; a song's
    ///     decision for its soloist (<see cref="ChromaticChances" />).
    /// </summary>
    public double ChromaticChance { get; init; }

    /// <summary>
    ///     The chance a soloist approaches a note chromatically, by the melody facet: never at the plain end; a genre's where it
    ///     names it, Jazz's the most and the folk genres' never, whose lines keep to their mode.
    /// </summary>
    public static ByConvention ChromaticChances { get; } = new(0, 0.1, 0.2);

    /// <summary>The chance a phrase restating the phrase before's motif plays it displaced, later in the bar; a song's decision for its soloist (<see cref="DisplaceChances" />).</summary>
    public double DisplaceChance { get; init; }

    /// <summary>The chance a soloist displaces a restated motif, by the melody facet: never at the plain end.</summary>
    public static ByConvention DisplaceChances { get; } = new(0, 0.3, 0.5);

    /// <summary>How much a spacious soloist leans its gestures to the held and from the run, as odds, and how long its run is at most, in beats.</summary>
    public const double SpaceOdds = 4, SpaceRun = 1;

    /// <summary>
    ///     The chance a run's note on a change of chord's downbeat lands on the new chord's nearest note, as a player aims a
    ///     run at the change, by the melody facet: a convention, every time at the plain end, and never at the wild, whose
    ///     runs go where they go (<see cref="SoloLines" />).
    /// </summary>
    public static ByConvention LandingChances { get; } = new(1, 0.7, 0);

    /// <summary>
    ///     How far past its instrument's top a soloist's own solo reaches, in semitones, at the most (<see cref="SoloLines" />):
    ///     a guitarist's top frets, a saxophonist's altissimo, a trumpeter's screech; and how much of it a soloist takes, by the
    ///     melody facet: none at the plain end, which keeps to the range the instrument's players play in, all of it at the
    ///     wild.
    /// </summary>
    public const int TopExtension = 4;

    public static ByConvention TopReaches { get; } = new(0, 0.5, 1);

    /// <summary>The chance a phrase answering the motif before inverts it rather than moving it, by the melody facet: never at the plain end.</summary>
    public static ByConvention MotifInversionChance { get; } = new(0, 0.3, 0.5);

    /// <summary>
    ///     The chance a soloist that stacks approaches a chord change by its chord: its stacked note off the beat before the
    ///     change planed, its shape moved with the note against the band's chord, by the melody facet: never at the plain
    ///     end, which is never reharmonised, and as often at the wild end as in the middle.
    /// </summary>
    public static ByConvention ApproachChance { get; } = new(0, 0.5, 0.5);

    /// <summary>The chance a soloist plays its held notes, licks and quotes in octaves, its runs alone, by the melody facet: never at the plain end, and as often at the wild end as in the middle, a colour no wilder there.</summary>
    public static ByConvention OctaveChance { get; } = new(0, 0.1, 0.1);

    /// <summary>
    ///     How often a soloist on an instrument that plays chords stacks a gesture, about which each draws its own: a
    ///     conventional way to solo on one, a plain soloist's too, leaned by the gesture and its intensity (<see cref="SoloLines" />).
    /// </summary>
    public static ByConvention ChordRates { get; } = new(0.25, 0.3, 0.35);

    /// <summary>How far a soloist's own rate of stacking strays from its facet's, as odds, half or twice as likely at most.</summary>
    public const double ChordSpreadOdds = 2;

    /// <summary>How many notes a soloist's stacked notes have, its own and the chord's under it: two or three the plainest, four the wilder.</summary>
    public static ImmutableArray<(int Voices, ByConvention Weight)> VoiceOptions { get; } =
    [
        (2, new ByConvention(1, 0.4, 0.3)),
        (3, new ByConvention(1, 0.4, 0.3)),
        (4, new ByConvention(0, 0.2, 0.4))
    ];

    /// <summary>
    ///     The chance a soloist planes its chords, their shape moved with its line note for note rather than the band's chord
    ///     under it, as a pianist moves fourths in parallel: never at the plain end, and every time at the wild.
    /// </summary>
    public static ByConvention PlaneChance { get; } = new(0, 0.15, 1);

    /// <summary>
    ///     How often a soloist that bends bends a note it holds, an 8th or longer, by the sound facet: a third of them in the
    ///     middle, as a rock guitarist bends, most of them at the wild end; leaned by its lean to bends and its solo's intensity.
    /// </summary>
    public static ByConvention BendRates { get; } = new(0, 0.35, 0.85);

    /// <summary>
    ///     The fastest a soloist plays, in notes a second, which its speeds keep under at a song's tempo: a plain one's
    ///     16ths at 120, a middling one's sextuplets at 130, a wild one's 64ths at 105.
    /// </summary>
    public static ByConvention MaxNotesASeconds { get; } = new(8, 13, 28);

    /// <summary>
    ///     The wildest speeds, 32nds in sextuplets and 64ths, of the wild end alone, as a shredder's, each by a chance of its
    ///     own, drawn after the rest of the vocabulary so that it stays as it was, every wild soloist's to play as fast as
    ///     its notes a second allow (<see cref="MaxNotesASeconds" />).
    /// </summary>
    public static ImmutableArray<(int NotesABeat, ByConvention Chance)> FastestSpeedChances { get; } =
    [
        (12, new ByConvention(0, 0, 1)),
        (16, new ByConvention(0, 0, 1))
    ];

    /// <summary>
    ///     How long a soloist keeps up its fastest speed, in beats, as a power of two about which each draws its own: a beat
    ///     at the plain end, a few in the middle, and anything from a burst to bars of it at the wild end, as the fastest
    ///     players run on; a slower speed lasts the longer, as many notes as the fastest's.
    /// </summary>
    public static ByConvention StaminaPowers { get; } = new(0, 2, 2.5);

    public static ByConvention StaminaSpread { get; } = new(0, 0.5, 2);

    /// <summary>How long a soloist's phrases are, in bars: two or four the plainest, one the wilder too.</summary>
    public static ImmutableArray<(int Bars, ByConvention Weight)> PhraseBarOptions { get; } =
    [
        (2, new ByConvention(1, 0.5, 0.35)),
        (4, new ByConvention(1, 0.4, 0.3)),
        (1, new ByConvention(0, 0.1, 0.35))
    ];

    /// <summary>The chance a phrase starts off the bar, a beat or two in, as a wild soloist's may: never at the plain end.</summary>
    public static ByConvention OffBarChances { get; } = new(0, 0.05, 0.5);

    /// <summary>The chance a soloist breathes after a phrase's release, a plain one the oftener.</summary>
    public static ByConvention BreathChances { get; } = new(0.8, 0.45, 0.4);

    /// <summary>How many beats the soloist may play a speed at in one run: its stamina at its fastest, the longer the slower.</summary>
    public double BeatsAt(int notesABeat) => Stamina * Speeds[^1] / notesABeat;

    /// <summary>The speeds a soloist may run at, in notes a beat, each by a chance of its own: 8ths always, 16ths but for one middling soloist in ten, triplets, sextuplets and 32nds the wilder.</summary>
    public static ImmutableArray<(int NotesABeat, ByConvention Chance)> SpeedChances { get; } =
    [
        (2, new ByConvention(1, 1, 1)),
        (4, new ByConvention(1, 0.9, 1)),
        (3, new ByConvention(0, 0.4, 1)),
        (6, new ByConvention(0, 0.5, 0.8)),
        (8, new ByConvention(0, 0.2, 0.5))
    ];

    /// <summary>The sizes of a run's cells, in notes: four and three the plainest, the odd and long ones the wilder.</summary>
    public static ImmutableArray<(int Size, ByConvention Weight)> CellSizeOptions { get; } =
    [
        (4, new ByConvention(1, 0.35, 0.15)),
        (3, new ByConvention(1, 0.24, 0.15)),
        (6, new ByConvention(0, 0.25, 0.2)),
        (5, new ByConvention(0, 0.08, 0.2)),
        (7, new ByConvention(0, 0.08, 0.2)),
        (9, new ByConvention(0, 0, 0.1))
    ];

    /// <summary>How many sizes and how many shapes a soloist favours: one the plainest, three the wilder.</summary>
    public static ImmutableArray<(int Count, ByConvention Weight)> Counts { get; } =
    [
        (1, new ByConvention(1, 0.5, 0.2)),
        (2, new ByConvention(0, 0.35, 0.4)),
        (3, new ByConvention(0, 0.15, 0.4))
    ];

    /// <summary>The chance a soloist groups cells of several sizes into one figure, five and seven say.</summary>
    public static ByConvention GroupingChance { get; } = new(0, 0.3, 1);

    /// <summary>The shapes a drummer's runs round its kit are made of.</summary>
    public static ImmutableArray<(SoloShape Shape, ByConvention Weight)> ShapeOptions { get; } =
    [
        (SoloShape.Scale, new ByConvention(1, 0.35, 0.2)),
        (SoloShape.Sequence, new ByConvention(1, 0.25, 0.2)),
        (SoloShape.Arpeggio, new ByConvention(1, 0.2, 0.2)),
        (SoloShape.Turn, new ByConvention(0, 0.12, 0.2)),
        (SoloShape.Pedal, new ByConvention(0, 0.08, 0.2))
    ];

    /// <summary>
    ///     The shapes a pitched soloist's runs are made of: walks of the scale, sequences, arpeggios and the chord broken the
    ///     plainest, figures turning in themselves, pedals and a tapper's wide figures the wilder; a wide figure leaning to a
    ///     guitar, as tapping is a guitarist's (<see cref="WideSuitOdds" />).
    /// </summary>
    public static ImmutableArray<(SoloShape Shape, ByConvention Weight)> PitchedShapeOptions { get; } =
    [
        (SoloShape.Scale, new ByConvention(1, 0.3, 0.15)),
        (SoloShape.Sequence, new ByConvention(1, 0.2, 0.15)),
        (SoloShape.Arpeggio, new ByConvention(1, 0.15, 0.1)),
        (SoloShape.Chord, new ByConvention(1, 0.15, 0.15)),
        (SoloShape.Turn, new ByConvention(0, 0.12, 0.2)),
        (SoloShape.Pedal, new ByConvention(0, 0.05, 0.1)),
        (SoloShape.Wide, new ByConvention(0, 0.03, 0.15))
    ];

    /// <summary>How much likelier a guitarist is to favour a wide figure than another soloist, and another the less, as odds.</summary>
    public const double WideSuitOdds = 3;

    /// <summary>
    ///     The soloist's own figure for each shape it favours (<see cref="DrawFigures" />): a turning or a wide one its own,
    ///     drawn, the others the shape's (<see cref="SoloFigure.Of" />).
    /// </summary>
    public ImmutableDictionary<SoloShape, SoloFigure> Figures { get; init; } = ImmutableDictionary<SoloShape, SoloFigure>.Empty;

    /// <summary>How many cells a soloist's anchor moves on after, by the melody facet: every one the plainest, every two or three the wilder, a figure played again in place first.</summary>
    public int AnchorEvery { get; init; } = 1;

    /// <summary>Whether a soloist's figures of the scale move their anchor to the chord's next note, each cell starting on the chord, rather than the scale's next step.</summary>
    public bool AnchorsOnChord { get; init; }

    public static ImmutableArray<(int Every, ByConvention Weight)> AnchorEveryOptions { get; } =
    [
        (1, new ByConvention(1, 0.6, 0.4)),
        (2, new ByConvention(0, 0.3, 0.35)),
        (3, new ByConvention(0, 0.1, 0.25))
    ];

    /// <summary>
    ///     The chance a soloist anchors its figures of the scale on the chord's notes rather than the scale's steps, by the
    ///     melody facet: a choice between two plain ways, each played at every end, the chord's a little the likelier past
    ///     the plain end and no likelier at the wild end than in the middle.
    /// </summary>
    public static ByConvention AnchorOnChordChance { get; } = new(0.3, 0.4, 0.4);

    /// <summary>How many times a drawn figure turns in itself, by the melody facet: once the plainer, three times the wilder.</summary>
    public static ImmutableArray<(int Turns, ByConvention Weight)> TurnOptions { get; } =
    [
        (1, new ByConvention(1, 0.5, 0.3)),
        (2, new ByConvention(0, 0.35, 0.4)),
        (3, new ByConvention(0, 0.15, 0.3))
    ];

    /// <summary>
    ///     How far a drawn figure moves from one note to the next, in its set's steps, as likely each: a turning figure's
    ///     the scale's step or two, a wide one's the chord's next note, or two or three on, a tapper's leap.
    /// </summary>
    private static readonly int[] TurnMoves = [1, 1, 1, 2], WideMoves = [1, 1, 2, 3];

    /// <summary>How far a drawn figure spans at most, in its set's steps, a turning one's within a sixth, a wide one's two octaves of a triad's notes, and how many times it is drawn at most to keep to the rules.</summary>
    private const int TurnSpan = 5, WideSpan = 6, FigureTries = 32;

    /// <summary>
    ///     The soloist with its own figures, from a sequence of its own: for each shape it favours, a turning or a wide
    ///     one drawn, from its anchor up, turning as many times as it draws, every move a step or more so that no note is
    ///     struck twice running, within its span, and every cell of the soloist's sizes ending within two steps of its
    ///     anchor, so that it is heard played again; the shape's own where none keeps to them; and how often its anchor
    ///     moves on, and whether on the chord's notes.
    /// </summary>
    public Soloist DrawFigures(IGenerationContext context, double melody)
    {
        SoloFigure Drawn(SoloShape shape)
        {
            var (moves, span) = shape == SoloShape.Wide ? (WideMoves, WideSpan) : (TurnMoves, TurnSpan);
            var length = CellSizes.Max();
            for (var attempt = 0; attempt < FigureTries; attempt++)
            {
                var turns = context.Pick(ByConvention.Weigh(TurnOptions, melody));
                var at = Enumerable.Range(1, Math.Max(1, length - 2)).OrderBy(_ => context.GenerateDouble()).Take(turns).ToHashSet();
                var (steps, way) = (new List<int> { 0 }, 1);
                for (var i = 1; i < length; i++)
                {
                    if (at.Contains(i))
                        way = -way;
                    steps.Add(steps[^1] + way * moves[context.GenerateInt(0, moves.Length)]);
                }

                if (steps.Max() - steps.Min() <= span && CellSizes.All(size => Math.Abs(steps[Math.Min(size, steps.Count) - 1]) <= 2))
                    return new SoloFigure([..steps], shape == SoloShape.Wide, 1, false);
            }

            return SoloFigure.Of(shape);
        }

        // drawn all the same where it plays the shapes' own, so that its anchor's draws are as they were
        var figures = Shapes.ToImmutableDictionary(x => x, x => x is SoloShape.Turn or SoloShape.Wide && Drawn(x) is var drawn && OwnFigures ? drawn : SoloFigure.Of(x));
        var every = context.Pick(ByConvention.Weigh(AnchorEveryOptions, melody));
        var onChord = context.TestProbability(AnchorOnChordChance.At(melody));
        return this with { Figures = figures, AnchorEvery = every, AnchorsOnChord = onChord };
    }

    /// <summary>How often a soloist pauses between its gestures, a plain one breathing the more, about which each draws its own.</summary>
    public static ByConvention PauseRates { get; } = new(0.35, 0.15, 0.1);

    /// <summary>How far and how fast its intensity swings, a plain soloist building steadily and a wild one leaping.</summary>
    public static ByConvention Volatilities { get; } = new(0.1, 0.3, 0.9);

    /// <summary>
    ///     The chance a gesture's intensity is thrown anywhere rather than following its phrase, by the melody facet: never at
    ///     the plain end, a plain soloist building steadily, leaned by how far the soloist's volatility strays from its
    ///     facet's (<see cref="VolatilitySpreadOdds" />).
    /// </summary>
    public static ByConvention JumpChances { get; } = new(0, 0.15, 0.45);

    /// <summary>How far a soloist's chance of throwing its intensity strays with its volatility from its facet's, as odds, half or twice as likely at most.</summary>
    public const double VolatilitySpreadOdds = 2;

    /// <summary>How wide it ranges, in scale steps, about which each draws its own.</summary>
    public static ByConvention Registers { get; } = new(8, 11, 15);

    /// <summary>How far a soloist leans to bigger bends and to slides, around a lean of its own, wider the wilder its sound.</summary>
    public static ByConvention ExpressionSpread { get; } = new(0, 0.5, 1);

    public const double ExpressionLean = 0.5;

    /// <summary>
    ///     The chances a soloist bends at all and sings a vibrato at all, by the sound facet: never at the plain end, always at
    ///     the wild; a genre's bends its own (<see cref="GenreChoices.Effects" />), a blues player's nearly always, a classical
    ///     player's never.
    /// </summary>
    public static ByConvention BendChance { get; } = new(0, 0.6, 1);

    public static ByConvention VibratoChance { get; } = new(0, 0.85, 1);

    /// <summary>How much likelier a guitar or a synth lead is to bend than its genre's soloists are, and another instrument that bends less likely, as odds.</summary>
    public const double BendSuitOdds = 4;

    /// <summary>How an instrument leans to bending: to it, a guitar and a synth lead, as their players do, and away from it, any other, whose players bend seldom.</summary>
    private static double BendSuit(int program) => InstrumentTraits.Has(program, InstrumentTrait.SoloBends) ? 1 : -1;

    /// <summary>The program of a soloing drummer, none, which neither bends nor plays chords.</summary>
    public const int DrumsProgram = -1;

    /// <param name="program">The instrument the soloing part plays, which leans whether it bends; <see cref="DrumsProgram" /> for the drums.</param>
    /// <param name="genreBends">The genre's chance a soloist bends at all, which its instrument leans; none for the songs'.</param>
    /// <param name="genreLandings">The genre's chance a run lands on a chord change; none for the songs'.</param>
    /// <param name="dynamics">How much of the velocity its layers draw its genre plays (<see cref="VelocityLayers.SpreadOf" />), which its phrases' arc takes.</param>
    public static Soloist Generate(IGenerationContext context, double melody, double sound, int program, ByConvention? genreBends, ByConvention? genreLandings, double dynamics)
    {
        // every draw made in this order, whatever the instrument
        var speeds = SpeedChances.Where(x => context.TestProbability(x.Chance.At(melody))).Select(x => x.NotesABeat).ToArray();
        var sizes = Favourites(context, CellSizeOptions, melody);
        var groups = context.TestProbability(GroupingChance.At(melody));
        var shapes = program == DrumsProgram ? Favourites(context, ShapeOptions, melody)
            : Favourites(context, PitchedShapeOptions, melody, Tilt.Of(WideSuitOdds, InstrumentTraits.IsGuitar(program) ? 1 : -1), x => x == SoloShape.Wide ? 1 : 0);
        var pauseRate = PauseRates.At(melody) * (0.5 + context.GenerateDouble());
        var volatilityDraw = context.GenerateDouble();
        var volatility = Volatilities.At(melody) * (0.5 + volatilityDraw);
        // and the chance it throws a gesture's intensity, about its facet's by the same draw, spread in its odds
        var jumpChance = Tilt.Of(VolatilitySpreadOdds, 2 * volatilityDraw - 1).Chance(JumpChances.At(melody), 1);
        var register = (int)Math.Round(Registers.At(melody)) + context.GenerateInt(-2, 3);
        var bendLean = ExpressionLean + ExpressionSpread.At(sound) * Generators.SplineValue()(context);
        var slideLean = ExpressionLean + ExpressionSpread.At(sound) * Generators.SplineValue()(context);
        var bends = context.TestProbability(Tilt.Of(BendSuitOdds, BendSuit(program)).Chance(BendChance.At(sound, genreBends), 1));
        var vibrates = context.TestProbability(VibratoChance.At(sound));
        var fastest = FastestSpeedChances.Where(x => context.TestProbability(x.Chance.At(melody))).Select(x => x.NotesABeat).ToArray();
        var stamina = Math.Pow(2, StaminaPowers.At(melody) + StaminaSpread.At(melody) * Generators.SplineValue()(context));
        var phraseBars = Favourites(context, PhraseBarOptions, melody);
        var chordDraw = context.GenerateDouble();
        // its own rate about its facet's, spread in its odds, as a chance is
        var chordRate = InstrumentRoles.PlaysChords(program) ? Tilt.Of(ChordSpreadOdds, 2 * chordDraw - 1).Chance(ChordRates.At(melody), 1) : 0;
        var voices = context.Pick(ByConvention.Weigh(VoiceOptions, melody));
        var planes = context.TestProbability(PlaneChance.At(melody));
        var octaves = context.TestProbability(OctaveChance.At(melody));
        var approaches = context.TestProbability(ApproachChance.At(melody));
        return new Soloist([..speeds.Concat(fastest).Order()], sizes, groups && sizes.Length > 1, shapes, pauseRate, volatility, jumpChance, register, bendLean, slideLean, MaxNotesASeconds.At(melody), bends, vibrates, stamina,
            phraseBars, OffBarChances.At(melody), BreathChances.At(melody), SoloLines.Gestures.ToImmutableDictionary(x => x.Gesture, x => x.Weight.At(melody)), BendRates.At(sound), chordRate, voices, planes, octaves, approaches, MotifInversionChance.At(melody),
            LandingChances.At(melody, genreLandings), (int)Math.Round(TopExtension * TopReaches.At(melody)), SoloLines.PhraseArc * dynamics);
    }

    /// <summary>The options a soloist favours, as many as it draws, each picked from those left.</summary>
    private static ImmutableArray<T> Favourites<T>(IGenerationContext context, ImmutableArray<(T Option, ByConvention Weight)> options, double melody) where T : notnull =>
        Favourites(context, options, melody, new Tilt(0), _ => 0);

    /// <summary>The options a soloist favours, as many as it draws, each picked from those left, leaned by a tilt as each leans.</summary>
    private static ImmutableArray<T> Favourites<T>(IGenerationContext context, ImmutableArray<(T Option, ByConvention Weight)> options, double melody, Tilt tilt, Func<T, double> lean) where T : notnull
    {
        var count = context.Pick(ByConvention.Weigh(Counts, melody));
        var weights = options.ToDictionary(x => x.Option, x => x.Weight);
        return context.Favourites(count, options.Select(x => x.Option),
            left => left.Any(x => weights[x].At(melody) > 0) ? tilt.Weigh(ByConvention.Weigh(left.Select(x => (x, weights[x])), melody), lean) : []);
    }
}
