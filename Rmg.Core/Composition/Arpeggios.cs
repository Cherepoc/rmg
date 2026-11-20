using System.Collections.Immutable;
using Rmg.Core.Probabilities;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>How a section's chords are broken, one note of the chord at a time, as a picked guitar or a piano's left hand plays them.</summary>
public enum ArpeggioPattern
{
    /// <summary>The whole chord at once.</summary>
    None,

    /// <summary>From the lowest note up, and again.</summary>
    Up,

    /// <summary>From the highest note down, and again.</summary>
    Down,

    /// <summary>Up to the highest and back down.</summary>
    UpDown,

    /// <summary>Down to the lowest and back up.</summary>
    DownUp,

    /// <summary>The lowest, the highest, the middle, the highest, as a classical left hand plays.</summary>
    Alberti,

    /// <summary>The lowest and the highest in turn.</summary>
    Pairs,

    /// <summary>The root and the fifth in turn, as a bass and a hand of a stride pianist.</summary>
    RootFifth,

    /// <summary>The chord's notes in an order of no pattern.</summary>
    Random,

    /// <summary>From the lowest note up over two octaves, the chord again an octave higher.</summary>
    UpTwoOctaves,

    /// <summary>The lowest note in turn with each of the others upwards, 1–3–1–5–1–8, a metal guitar's broken chord.</summary>
    Pedal,

    /// <summary>The root on the beats and the chord's other notes up and down on the off-beats, a salsa pianist's montuno.</summary>
    Montuno,

    /// <summary>
    ///     The thumb on the beats, the root and the fifth by turns, and the fingers off them on the chord's notes above,
    ///     a folk or a country guitarist's alternating thumb.
    /// </summary>
    AlternatingThumb,

    /// <summary>
    ///     A three-finger roll: the chord's lowest note under its two highest, cycling in 8ths grouped 3+3+2 from the bar's
    ///     start, so that its accents cross the beat, a banjo's forward roll.
    /// </summary>
    Roll,

    /// <summary>From the outside in, the lowest and the highest, the next and the next but highest, as an arpeggiator converges.</summary>
    Converge,

    /// <summary>From the middle out, as an arpeggiator diverges, the converging order turned round.</summary>
    Diverge,

    /// <summary>The highest note in turn with each of the others downwards, a pedal over them, as a little finger holds the top.</summary>
    PedalAbove
}

/// <summary>A tone laid on a broken chord's notes for the part breaking it alone, which the band's chord leaves out.</summary>
public enum ChordColour
{
    None,
    Ninth,
    MajorSeventh,
    FlatSecond,
    SharpFourth,

    /// <summary>
    ///     The key's second and third held over every chord, as a guitar's open strings ring through a progression, its
    ///     tensions over one chord and its own notes over the next: sweet, their rub between the chord's colours.
    /// </summary>
    Held,

    /// <summary>The key's fifth and sixth held over every chord, or its first and second where they are a semitone apart: menacing, their rub against the tonic or its fifth.</summary>
    HeldDark,

    /// <summary>
    ///     The chord's own scale's second over its root, where it is a whole tone above it, an added ninth that never leaves
    ///     the chord's scale nor rubs a semitone against its root: the songs' own colour, as a pianist's or a guitarist's
    ///     broken chord adds its ninth.
    /// </summary>
    AddedNinth
}

/// <summary>How a broken chord's notes fall under it.</summary>
public enum ArpeggioRhythm
{
    /// <summary>In the part's own rhythm, or in a steady pulse where that shows too little of the pattern (<see cref="BrokenPulse" />).</summary>
    Steady,

    /// <summary>Its pattern once from the chord's start in a steady pulse, ending past the chord's middle, and let ring, as a harp's or a ballad pianist's run up the chord.</summary>
    Run,

    /// <summary>Its pattern once split between the chord's start and its end, its first half on the chord's first pulses and the rest on its last, leading into the next, let ring between.</summary>
    Split
}

/// <summary>A figure a part breaks its chords in, its pattern, its rhythm and the colour it lays on them.</summary>
public readonly record struct ArpeggioFigure(ArpeggioPattern Pattern, ArpeggioRhythm Rhythm, ChordColour Colour)
{
    /// <summary>The whole chord, struck at once.</summary>
    public static ArpeggioFigure Whole { get; } = new(ArpeggioPattern.None, ArpeggioRhythm.Steady, ChordColour.None);

    public override string ToString() => string.Join(" ", new[] { $"{Pattern}", Rhythm == ArpeggioRhythm.Steady ? "" : $"{Rhythm}", Colour == ChordColour.None ? "" : $"{Colour}" }.Where(x => x != ""));
}

/// <summary>
///     Arpeggios: a section's chords broken now and then, each note of the chords part one note of its chord, chosen by
///     the pattern from its place since the chord came in, in the part's own rhythm. By the chords facet: at the plain
///     end the whole chord most often and the common patterns, up, up and down and Alberti, now and then; at the wild end
///     every pattern and the whole chord alike, converging, diverging and a pedal above among them, the wildest songs'
///     alone, but a banjo's roll, a genre's alone.
/// </summary>
internal static class Arpeggios
{
    public static ImmutableArray<(ArpeggioPattern Pattern, ByConvention Weight)> Patterns { get; } =
    [
        (ArpeggioPattern.None, new ByConvention(0.7, 0.8, 1)),
        (ArpeggioPattern.Up, new ByConvention(0.1, 0.05, 1)),
        (ArpeggioPattern.UpDown, new ByConvention(0.1, 0.04, 1)),
        (ArpeggioPattern.Alberti, new ByConvention(0.1, 0.03, 1)),
        (ArpeggioPattern.Down, new ByConvention(0, 0.02, 1)),
        (ArpeggioPattern.DownUp, new ByConvention(0, 0.015, 1)),
        (ArpeggioPattern.Pairs, new ByConvention(0, 0.02, 1)),
        (ArpeggioPattern.RootFifth, new ByConvention(0, 0.015, 1)),
        (ArpeggioPattern.Random, new ByConvention(0, 0.005, 1)),
        (ArpeggioPattern.UpTwoOctaves, new ByConvention(0, 0.005, 1)),
        (ArpeggioPattern.Pedal, new ByConvention(0, 0.01, 1)),
        (ArpeggioPattern.Montuno, new ByConvention(0, 0.005, 1)),
        (ArpeggioPattern.AlternatingThumb, new ByConvention(0, 0.005, 1)),
        (ArpeggioPattern.Roll, new ByConvention(0, 0, 0)),
        (ArpeggioPattern.Converge, new ByConvention(0, 0.005, 1)),
        (ArpeggioPattern.Diverge, new ByConvention(0, 0.005, 1)),
        (ArpeggioPattern.PedalAbove, new ByConvention(0, 0.005, 1))
    ];

    /// <summary>The colours a part breaking its chord lays on it: the songs' an added ninth, by the chords facet, never at the plain end; the others a genre's, which the songs never lay.</summary>
    public static ImmutableArray<(ChordColour Colour, ByConvention Weight)> Colours { get; } =
    [
        (ChordColour.None, new ByConvention(1, 1, 1)),
        (ChordColour.AddedNinth, new ByConvention(0, 0.15, 0.4)),
        (ChordColour.Ninth, new ByConvention(0, 0, 0)),
        (ChordColour.MajorSeventh, new ByConvention(0, 0, 0)),
        (ChordColour.FlatSecond, new ByConvention(0, 0, 0)),
        (ChordColour.SharpFourth, new ByConvention(0, 0, 0)),
        (ChordColour.Held, new ByConvention(0, 0, 0)),
        (ChordColour.HeldDark, new ByConvention(0, 0, 0))
    ];

    /// <summary>Whether a colour holds the key's steps over every chord, rather than one tone over each chord's root.</summary>
    private static bool Holds(ChordColour colour) => colour is ChordColour.Held or ChordColour.HeldDark;

    /// <summary>A colour as a genre's page shows it.</summary>
    public static string LabelOf(ChordColour colour) => colour switch
    {
        ChordColour.None => "None",
        ChordColour.Ninth => "A ninth",
        ChordColour.MajorSeventh => "A major seventh",
        ChordColour.FlatSecond => "A flat second",
        ChordColour.SharpFourth => "A sharp fourth",
        ChordColour.Held => "Held tones, sweet",
        ChordColour.AddedNinth => "An added ninth, the chord's own",
        _ => "Held tones, dark"
    };

    /// <summary>A colour's semitones above the chord's root.</summary>
    public static int SemitonesOf(ChordColour colour) => colour switch
    {
        ChordColour.Ninth => 2,
        ChordColour.MajorSeventh => 11,
        ChordColour.FlatSecond => 1,
        ChordColour.SharpFourth => 6,
        _ => throw new ArgumentOutOfRangeException(nameof(colour), colour, "No colour and the held tones have no semitones over a root.")
    };

    /// <summary>
    ///     A figure's colour of a part breaking its chord, by the song's chords facet, among a genre's pool where it names one;
    ///     its held tones only on a clean instrument whose notes die away, where seconds ring as a colour, not as mud.
    /// </summary>
    public static ChordColour DrawColour(IGenerationContext context, double unconventionality, Genre genre, int program)
    {
        var holds = InstrumentTraits.Rings(program);
        var pool = genre.Pool<ChordColour>(GenreChoices.Colour);
        // a genre's pool of held tones alone, on an instrument that holds none, the chord as it is
        var allowed = Colours.Where(x => (holds || !Holds(x.Colour)) && (pool is null || pool(x.Colour) is not null)).ToArray();
        return allowed.Length == 0 ? ChordColour.None : context.Pick(ByConvention.Weigh(allowed, unconventionality, pool));
    }

    /// <summary>
    ///     A voiced chord with its colour laid on it, each tone the nearest above its lowest note (<see cref="TonesOf" />)
    ///     where the chord has it in no octave already, as <see cref="NotesOf" /> counts it.
    /// </summary>
    /// <param name="state">The note's state, its chord's scale and the section's among it.</param>
    public static ImmutableArray<int> Coloured(ImmutableArray<int> voiced, StateMap state, int root, ChordColour colour)
    {
        if (colour == ChordColour.None || voiced.IsEmpty)
            return voiced;
        var lowest = voiced.Min();
        return [..voiced, ..TonesOf(state, root, colour).Select(x => lowest + (x - lowest).Mod(12)).Distinct().Where(x => !voiced.Any(v => (v - x).Mod(12) == 0))];
    }

    /// <summary>
    ///     A colour's tones, in any octave: a tone over the chord's root, an added ninth's the chord's own second, or the key's
    ///     steps held, each but one the chord's own scale moves, which it leaves out rather than bend.
    /// </summary>
    private static IEnumerable<int> TonesOf(StateMap state, int root, ChordColour colour)
    {
        if (colour == ChordColour.None)
            return [];
        // an added ninth the chord scale's second, where it is a whole tone over the root
        if (colour == ChordColour.AddedNinth)
            return Realizer.GetChord(state).Chord is var chord && (chord.GetPitch(1) - chord.Root).Mod(12) == 2 ? [root + 2] : [];
        if (!Holds(colour))
            return [root + SemitonesOf(colour)];
        var (chordScale, _, _) = Realizer.GetChord(state);
        var scale = state.GetStateValue(StateKinds.ScaleOffsets);
        // the dark's two neighbours a semitone apart, the fifth and the sixth where they are, the first two where those are,
        // and the next such pair where neither is, a rub in every scale of one
        int[] steps = colour == ChordColour.Held ? [1, 2]
            : new[] { 4, 0, 2, 1, 3, 5, 6 }.Where(x => x < scale.Length && (scale[(x + 1) % scale.Length] - scale[x]).Mod(12) == 1).Select(x => new[] { x, (x + 1) % scale.Length }).FirstOrDefault() ?? [4, 5];
        // the key's own, neither moved with a chord a chromatic passing chord shifts by semitones nor by a step its own
        // scale moves
        var tonic = state.GetStateValue(StateKinds.KeyOffset);
        return steps.Where(x => chordScale[x] == scale[x]).Select(x => tonic + scale[x]);
    }

    /// <summary>An arpeggio as a genre's page shows it.</summary>
    public static string LabelOf(ArpeggioPattern pattern) => pattern switch
    {
        ArpeggioPattern.None => "The whole chord",
        ArpeggioPattern.UpDown => "Up and down",
        ArpeggioPattern.DownUp => "Down and up",
        ArpeggioPattern.RootFifth => "Root and fifth",
        ArpeggioPattern.UpTwoOctaves => "Up two octaves",
        ArpeggioPattern.Pedal => "Pedal point",
        ArpeggioPattern.AlternatingThumb => "Alternating thumb",
        ArpeggioPattern.Roll => "A three-finger roll",
        ArpeggioPattern.PedalAbove => "Pedal point above",
        _ => pattern.ToString()
    };

    /// <summary>A part's pool of the patterns, its own where the genre names one (<see cref="GenreChoices.PartArpeggios" />), the shared one's otherwise.</summary>
    private static Func<ArpeggioPattern, ByConvention?>? PoolOf(Genre genre, TrackRole role) =>
        genre.Pool<ArpeggioPattern>(GenreChoices.PartArpeggios[role]) ?? genre.Pool<ArpeggioPattern>(GenreChoices.Arpeggio);

    /// <summary>
    ///     How many patterns a chords part breaks its chords in through a song, by the song's chords facet: one or two at
    ///     the plain end, up to four at the wild, so that a song keeps to a few shapes, as one player's hands do.
    /// </summary>
    public static ImmutableArray<(int Count, ByConvention Weight)> VocabularySizes { get; } =
    [
        (1, new ByConvention(1, 0.45, 0.2)),
        (2, new ByConvention(0.5, 0.4, 0.35)),
        (3, new ByConvention(0, 0.15, 0.3)),
        (4, new ByConvention(0, 0, 0.15))
    ];

    /// <summary>The patterns' weights at a facet, among a genre's pool of the part's where it names one.</summary>
    private static ImmutableArray<Weighted<ArpeggioPattern>> Weights(double unconventionality, Genre genre, TrackRole role) =>
        ByConvention.Weigh(Patterns, unconventionality, PoolOf(genre, role));

    /// <summary>
    ///     The rhythms a part's figure breaks its chords in, by the song's chords facet: its own or a steady pulse the most
    ///     often, a run up the chord let ring now and then, its notes split between the chord's start and its end the
    ///     wilder; a run's and a split's only where its pattern strikes each of the chord's notes once a pass and its
    ///     instrument rings, as their notes ring on (<see cref="Sweeps" />).
    /// </summary>
    public static ImmutableArray<(ArpeggioRhythm Rhythm, ByConvention Weight)> Rhythms { get; } =
    [
        (ArpeggioRhythm.Steady, new ByConvention(1, 0.7, 0.4)),
        (ArpeggioRhythm.Run, new ByConvention(0.25, 0.2, 0.3)),
        (ArpeggioRhythm.Split, new ByConvention(0, 0.1, 0.3))
    ];

    /// <summary>Whether a pattern strikes each of the chord's notes once a pass, up or down it or from its outside in or its middle out, so that a pass of it rings unblurred.</summary>
    public static bool Sweeps(ArpeggioPattern pattern) => pattern is ArpeggioPattern.Up or ArpeggioPattern.Down or ArpeggioPattern.UpTwoOctaves or ArpeggioPattern.Converge or ArpeggioPattern.Diverge;

    /// <summary>
    ///     A chords part's vocabulary of a song, the figures it breaks its chords in, in the order drawn: as many patterns
    ///     as it draws, each among those left, by the song's chords facet, among a genre's pool of the part's where it names
    ///     one, the patterns that break the chord weighed among themselves, so that a pool that breaks it at no end of its
    ///     own still has one for a calm section's guitar, as its nearer end plays it (<see cref="ByConvention.Filled{T}" />);
    ///     none where the pool names no pattern that breaks it; and each pattern's rhythm, from a sequence of its own, drawn
    ///     for every pattern alike and kept where it sweeps on an instrument that rings (<see cref="Rhythms" />), and its
    ///     colour, from another, so that a part lays the same colour wherever it plays the figure.
    /// </summary>
    /// <param name="rhythms">The sequence the figures' rhythms are drawn from.</param>
    /// <param name="colours">The sequence the figures' colours are drawn from, one for every pattern (<see cref="DrawColour" />).</param>
    /// <param name="program">The instrument the part plays, whose ringing a run, a split and held tones need.</param>
    public static ImmutableArray<ArpeggioFigure> DrawVocabulary(IGenerationContext context, IGenerationContext rhythms, IGenerationContext colours, double unconventionality, Genre genre, TrackRole role,
        int program)
    {
        var count = context.Pick(ByConvention.Weigh(VocabularySizes, unconventionality));
        var pool = PoolOf(genre, role);
        var broken = Patterns.Where(x => x.Pattern != ArpeggioPattern.None && (pool is null || pool(x.Pattern) is not null)).ToArray();
        if (broken.Length == 0)
            return [];
        var weights = ByConvention.Weigh(broken, unconventionality, pool);
        var patterns = context.Favourites(count, weights.Select(x => x.Value), left => [..weights.Where(x => left.Contains(x.Value))]);
        return [..patterns.Select(pattern => new ArpeggioFigure(pattern,
            rhythms.Pick(ByConvention.Weigh(Rhythms, unconventionality)) is var rhythm && Sweeps(pattern) && InstrumentTraits.Rings(program) ? rhythm : ArpeggioRhythm.Steady,
            DrawColour(colours, unconventionality, genre, program)))];
    }

    /// <summary>
    ///     A section's figure of a part, by the chords facet of its unconventionality: broken as often as the patterns that
    ///     break the chord weigh against the whole chord's there, among a genre's pool of the part's where it names one, so
    ///     that the song's few patterns break it as often as all of them would; in one of its vocabulary's, by their
    ///     patterns' weights there, its first where none weighs.
    /// </summary>
    public static ArpeggioFigure Draw(IGenerationContext context, double unconventionality, Genre genre, TrackRole role, ImmutableArray<ArpeggioFigure> vocabulary)
    {
        var weights = Weights(unconventionality, genre, role);
        var breaks = weights.Where(x => x.Value != ArpeggioPattern.None).Sum(x => x.Weight) / weights.Sum(x => x.Weight);
        return context.TestProbability(breaks) ? DrawBroken(context, unconventionality, genre, role, vocabulary) : ArpeggioFigure.Whole;
    }

    /// <summary>A figure of a part's vocabulary that breaks the chord, by their patterns' weights at a section's facet, its first where none weighs; the whole chord where it has none, as the genre keeps its chords whole.</summary>
    public static ArpeggioFigure DrawBroken(IGenerationContext context, double unconventionality, Genre genre, TrackRole role, ImmutableArray<ArpeggioFigure> vocabulary)
    {
        if (vocabulary.IsEmpty)
            return ArpeggioFigure.Whole;
        var weights = Weights(unconventionality, genre, role).Where(x => vocabulary.Any(f => f.Pattern == x.Value)).ToImmutableArray();
        if (weights.IsEmpty)
            return vocabulary[0];
        var pattern = context.Pick(weights);
        return vocabulary.First(x => x.Pattern == pattern);
    }

    /// <summary>How many notes a pattern plays before it comes round again, over a chord of the notes given.</summary>
    public static int Cycle(ArpeggioPattern pattern, int notes) => pattern switch
    {
        ArpeggioPattern.Up or ArpeggioPattern.Down or ArpeggioPattern.Random or ArpeggioPattern.Converge or ArpeggioPattern.Diverge => notes,
        ArpeggioPattern.UpTwoOctaves => 2 * notes,
        ArpeggioPattern.UpDown or ArpeggioPattern.DownUp => Math.Max(2, 2 * notes - 2),
        ArpeggioPattern.Alberti => 4,
        ArpeggioPattern.Pairs or ArpeggioPattern.RootFifth => 2,
        // the pedals', the montuno's and the thumb's, the lowest, the highest or the thumb by turns with each of the others
        _ => Math.Max(2, 2 * (notes - 1))
    };

    /// <summary>The arpeggio pattern a note's state plays.</summary>
    public static ArpeggioPattern PatternOf(StateMap note) => (ArpeggioPattern)note.GetStateValue(CompositionStateKinds.Arpeggio).Value;

    /// <summary>
    ///     Whether a pattern's pass is as long as its chord has notes, so that a section keeps it to slots of its own over
    ///     every chord (<see cref="ArpeggioSlots" />): every pattern but an Alberti's, the pairs', the root and fifth's and the
    ///     roll's, whose passes are the same over every chord already, and a montuno's and a thumb's, which keep to the beat,
    ///     their fingers on the chord's own notes above its root and fifth, which a root's octave on the ladder would take.
    /// </summary>
    public static bool Slotted(ArpeggioPattern pattern) =>
        pattern is not (ArpeggioPattern.None or ArpeggioPattern.Alberti or ArpeggioPattern.Pairs or ArpeggioPattern.RootFifth or ArpeggioPattern.Roll
            or ArpeggioPattern.Montuno or ArpeggioPattern.AlternatingThumb);

    /// <summary>
    ///     A voiced chord's pitches, low to high and each once, in as many slots as given: its notes on up the chord's
    ///     pitches above its top where it has fewer, a close triad's 1-3-5-8, its fifth and then its top left out where it
    ///     has more.
    /// </summary>
    /// <param name="room">The lowest and the highest the instrument plays, the ladder slid down a rung at a time, from the
    /// chord's lowest note, while its top is above the highest and its foot stays in, so that a triad with no room for
    /// its octave plays 5-1-3-5; none to leave it where it is.</param>
    /// <param name="root">The chord's root, any octave of it, whose fifth a chord of more notes than slots leaves out first, as
    /// a pianist leaves it out of a ninth chord, and its top after; none to leave its top out alone.</param>
    public static int[] Ladder(int[] notes, int slots, (int Low, int High)? room = null, int? root = null)
    {
        if (notes.Length > slots && root is { } of)
        {
            var fifth = (of + 7).Mod(12);
            var kept = notes.ToList();
            for (var i = kept.Count - 1; i >= 0 && kept.Count > slots; i--)
                if (kept[i].Mod(12) == fifth)
                    kept.RemoveAt(i);
            notes = [..kept];
        }

        // the voicing's notes, and past them the chord's next pitch above its top or below its foot, so that a voicing
        // spread over more than an octave takes no pitch it has twice
        var classes = notes.Select(x => x.Mod(12)).ToHashSet();
        int Rung(int k)
        {
            if (k >= 0 && k < notes.Length)
                return notes[k];
            var (pitch, step) = k < 0 ? (notes[0], -1) : (notes[^1], 1);
            for (var i = k < 0 ? 0 : notes.Length - 1; i != k; i += step)
                do
                    pitch += step;
                while (!classes.Contains(pitch.Mod(12)));
            return pitch;
        }
        var from = 0;
        while (room is { } bounds && Rung(from + slots - 1) > bounds.High && Rung(from - 1) >= bounds.Low)
            from--;
        return [..Enumerable.Range(from, slots).Select(Rung)];
    }

    /// <summary>The notes a broken chord cycles through: its figure's slots where its pattern keeps to them (<see cref="ArpeggioSlots" />), its own notes otherwise (<see cref="NotesOf" />).</summary>
    public static int SlotsOf(StateMap note) =>
        note.GetStateValue(CompositionStateKinds.ArpeggioSlots) is { IsSet: true } slots && Slotted(PatternOf(note))
            ? slots.Value
            : NotesOf(note);

    /// <summary>
    ///     The notes a broken chord cycles through, as the realizer voices it: an open chord's root and fifth, or its chord's
    ///     steps and the colour its part lays on it, its tones the chord's notes leave out.
    /// </summary>
    public static int NotesOf(StateMap note)
    {
        if (note.GetStateValue(CompositionStateKinds.OpenChords) > 0)
            return 2;
        var (chord, steps, classes) = Realizer.GetChordNotes(note);
        return steps.Distinct().Count() + TonesOf(note, chord.Root, (ChordColour)note.GetStateValue(CompositionStateKinds.Colour).Value).Select(x => x.Mod(12)).Distinct().Count(x => !classes.Contains(x));
    }

    /// <summary>
    ///     Whether a pattern runs over the chord's notes, as an arpeggiator does, and so may run on into a chord too short
    ///     to hold it, rather than being anchored on the chord's lowest note or its root, as an Alberti bass, a pedal or a
    ///     thumb is, which every chord sounds first; an order of no pattern neither, as its notes are drawn by its place
    ///     and position alike.
    /// </summary>
    public static bool Runs(ArpeggioPattern pattern) => pattern is ArpeggioPattern.Up or ArpeggioPattern.Down or ArpeggioPattern.UpDown or ArpeggioPattern.DownUp
        or ArpeggioPattern.UpTwoOctaves or ArpeggioPattern.Converge or ArpeggioPattern.Diverge;

    /// <summary>The note of a voiced chord, low to high, or of its figure's slots over it, that its note of the given place in its pattern plays (<see cref="Runs" />).</summary>
    /// <param name="position">Where the note falls in its section's pattern, in beats, which a chord broken in no pattern's order draws its notes by, the same at every pass.</param>
    /// <param name="onBeat">Whether the note falls on a beat of its bar, its meter's pulses counted from the bar's start, where a montuno plays the root.</param>
    /// <param name="root">The chord's root, any octave of it, which the root and fifth and the pedal play on, as the voicing may put another note lowest.</param>
    /// <param name="order">The seed a chord broken in no pattern's order draws its notes by (<see cref="CompositionStateKinds.ArpeggioOrder" />).</param>
    /// <param name="meter">The meter of the note's bar, a short bar's own, whose groups a roll's cells keep to (<see cref="RollCells" />).</param>
    /// <param name="inBar">Where the note falls in its bar, in beats, which a roll counts its 8ths from.</param>
    /// <param name="slots">The slots its figure keeps to over every chord of the song (<see cref="ArpeggioSlots" />); none for the chord's own notes.</param>
    /// <param name="room">The lowest and the highest the instrument plays, which a figure's slots keep within (<see cref="Ladder" />); none where it has no slots.</param>
    public static int Pick(ArpeggioPattern pattern, ImmutableArray<int> voiced, int place, double position, bool onBeat, int pulse, int root, ulong order, Meter meter, double inBar, int? slots,
        (int Low, int High)? room = null)
    {
        // a figure's slots filled from the chord's pitches, each once, a voicing's doubled pitch among them once
        var notes = slots is { } count0 && Slotted(pattern) && voiced.Distinct().Count() > 1 ? Ladder([..voiced.Distinct().Order()], count0, room, root) : voiced.Order().ToArray();
        var count = notes.Length;
        if (count == 1 || pattern == ArpeggioPattern.None)
            return notes[0];

        // the root's lowest note in the voicing, the lowest note where it has none, and its fifth, the nearest above it or,
        // in an inversion that puts it lower, below it, another note than the root's where the chord has none
        var low = Array.FindIndex(notes, x => (x - root).Mod(12) == 0) is var r and >= 0 ? r : 0;
        var fifth = Array.FindIndex(notes, x => x > notes[low] && (x - notes[low]).Mod(12) == 7) is var above and >= 0 ? above
            : Array.FindLastIndex(notes, x => x < notes[low] && (x - notes[low]).Mod(12) == 7) is var below and >= 0 ? below
            : count / 2 != low ? count / 2 : (low + 1) % count;
        int[] others = [..Enumerable.Range(0, count).Where(x => x != low)];

        var cycle = Math.Max(1, 2 * count - 2);
        return pattern switch
        {
            ArpeggioPattern.Up => notes[place % count],
            ArpeggioPattern.Down => notes[count - 1 - place % count],
            ArpeggioPattern.UpDown => notes[place % cycle < count ? place % cycle : cycle - place % cycle],
            ArpeggioPattern.DownUp => notes[count - 1 - (place % cycle < count ? place % cycle : cycle - place % cycle)],
            ArpeggioPattern.Alberti => notes[(place % 4) switch { 0 => 0, 2 => count / 2, _ => count - 1 }],
            ArpeggioPattern.Pairs => notes[place % 2 == 0 ? 0 : count - 1],
            ArpeggioPattern.RootFifth => notes[place % 2 == 0 ? low : fifth],
            // an order of no pattern, the section's drawn, the same for the same place in the pattern, at every pass
            ArpeggioPattern.Random => notes[(int)(Probabilities.Seeds.Derive(order, Probabilities.Seeds.Key((long)Math.Round(position * SongMap.PlacesPerBeat), place)) % (ulong)count)],
            // over a section's slots on up the ladder twice their number, so that a triad's octave is not struck twice running;
            // one octave of them where two would pass the part's top
            ArpeggioPattern.UpTwoOctaves => slots is { } twice && voiced.Distinct().Count() > 1
                ? Ladder([..voiced.Distinct().Order()], 2 * twice, room, root) is var ladder && !(room is { } bounds && ladder[^1] > bounds.High) ? ladder[place % (2 * twice)] : notes[place % count]
                : notes[place % count] + 12 * (place / count % 2),
            ArpeggioPattern.Pedal => notes[place % 2 == 0 ? low : others[place / 2 % others.Length]],
            // the top by turns with the others from the next down
            ArpeggioPattern.PedalAbove => notes[place % 2 == 0 ? count - 1 : count - 2 - place / 2 % (count - 1)],
            // the outside in, and its turn the middle out
            ArpeggioPattern.Converge => notes[Inward(place % count, count)],
            ArpeggioPattern.Diverge => notes[Inward(count - 1 - place % count, count)],
            // on the beat the root, off it the others up and down by its place
            ArpeggioPattern.Montuno => onBeat
                ? notes[low]
                : notes[others[(place % Math.Max(1, 2 * others.Length - 2)) is var step && step < others.Length ? step : 2 * others.Length - 2 - step]],
            // the thumb on the beat, the root on its bar's even pulses and the fifth on the odd, the fingers off it on the
            // notes above the fifth by turns, or the chord's others where the fifth or the root is the top, its third among them
            ArpeggioPattern.AlternatingThumb => onBeat
                ? notes[pulse % 2 == 0 ? low : fifth]
                : notes[Fingers(count, low, fifth) is var fingers ? fingers[place / 2 % fingers.Length] : 0],
            // the bar's 8ths in its cells (<see cref="RollCells" />), each the thumb on the lowest note and then the fingers on the
            // two highest in turn
            ArpeggioPattern.Roll => FingerOf(RollCells(meter), (int)Math.Floor(inBar * 2 + 1e-6)) is var finger && finger == 0
                ? notes[0]
                : notes[Math.Max(count - 3 + finger, 1)],
            _ => throw new ArgumentOutOfRangeException(nameof(pattern), pattern, null)
        };
    }

    /// <summary>
    ///     A roll's cells of a bar, each in 8ths, in order: a group of three 8ths, a compound meter's dotted beat, a cell of
    ///     its own, and the 8ths of the groups between in threes, any remainder in twos, so that 4/4 rolls 3+3+2, 3/4 3+3,
    ///     6/8, 9/8 and 12/8 in threes and 7/8's 2+2+3 as its groups go.
    /// </summary>
    public static ImmutableArray<int> RollCells(Meter meter)
    {
        var cells = ImmutableArray.CreateBuilder<int>();
        var run = 0;
        foreach (var group in meter.Groups)
            if (group == 6)
            {
                Flush();
                cells.Add(3);
            }
            else
                run += group;
        Flush();
        return cells.ToImmutable();

        // a run's 8ths, an odd 16th's half 8th counted whole, in threes and the remainder in twos, one 8th alone a cell of one
        void Flush()
        {
            var eighths = (run + 1) / 2;
            run = 0;
            if (eighths == 1)
                cells.Add(1);
            else if (eighths > 1)
            {
                var twos = (3 - eighths % 3) % 3;
                cells.AddRange(Enumerable.Repeat(3, (eighths - 2 * twos) / 3));
                cells.AddRange(Enumerable.Repeat(2, twos));
            }
        }
    }

    /// <summary>The finger of a roll's cell that strikes an 8th of its bar, the thumb's 0, the bar's cells going round.</summary>
    private static int FingerOf(ImmutableArray<int> cells, int eighth)
    {
        eighth %= cells.Sum();
        foreach (var cell in cells)
        {
            if (eighth < cell)
                return eighth;
            eighth -= cell;
        }

        throw new InvalidOperationException("An 8th of the bar past its cells.");
    }

    /// <summary>The note of a chord of the notes given that a converging order plays at a place in its pass: the lowest, the highest, the next lowest and so on.</summary>
    private static int Inward(int place, int count) => place % 2 == 0 ? place / 2 : count - 1 - place / 2;

    /// <summary>An alternating thumb's fingers: the notes above the fifth but the root, or where none is the notes neither thumb plays, or the top.</summary>
    private static int[] Fingers(int count, int low, int fifth) =>
        Enumerable.Range(0, count).Where(x => x > fifth && x != low).ToArray() is { Length: > 0 } upper ? upper
        : Enumerable.Range(0, count).Where(x => x != low && x != fifth).ToArray() is { Length: > 0 } others ? others
        : [count - 1];
}
