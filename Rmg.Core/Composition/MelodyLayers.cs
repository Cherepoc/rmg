using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;

namespace Rmg.Core.Composition;

/// <summary>
///     How a melody moves, drawn by layer: the melody instrument sets how stepwise the song's melody is, a section
///     moves it, and a section draws the shape its phrases take. Every note then draws where it means to go, from its
///     bar pattern's seed, so that a bar that comes back comes back with its shape.
/// </summary>
internal static class MelodyLayers
{
    /// <summary>Winds, strings and leads that sing, which move by step.</summary>
    public const double Stepwise = 0.8;

    /// <summary>Keyboards and guitars, in between.</summary>
    public const double Mixed = 0.6;

    /// <summary>Mallets and the like, which leap more.</summary>
    public const double Leaping = 0.4;

    /// <summary>How far the song moves away from its instrument's stepwiseness, either way.</summary>
    public const double Song = 0.15;

    /// <summary>How far a section moves away from the song's stepwiseness, either way.</summary>
    public const double Section = 0.3;

    /// <summary>How the melody moves, and what its strong beats take, as a line (<see cref="LineProfile" />).</summary>
    public static LineProfile Line { get; } = new(
        RangeWidth: 17,
        RegisterPull: 7,
        LeapSize: 7,
        StrongestWeakRank: 1,
        RepeatChance: 0.2,
        MaxLeapChance: 0.4,
        ContinueChance: 0.85,
        AimOdds: 16,
        RegisterFreedom: 0.25,
        RegisterFreedomSpread: 0.25,
        ContourShare: 1,
        ImprovisationShare: 1,
        PhraseArc: 0.2,
        PhraseSwell: 0.12
    );

    /// <summary>How much less often the melody's cycles are drawn afresh than the other tracks', so it plays riffs.</summary>
    public const double RhythmVariation = -0.2;

    /// <summary>
    ///     Where a phrase ends in its last bar, as the beat of a bar of four before which its last note starts, as far into a
    ///     bar of another length (<see cref="LinePattern.EndPhrase" />), and how likely each is;
    ///     0 for a phrase that runs on into the next, the pattern's last alone, a phrase within it ending always. The last note is held until <see cref="PhraseEndRest" /> before
    ///     the bar line, so the earlier it starts the longer it is.
    /// </summary>
    public static ImmutableArray<Weighted<int>> PhraseEnds { get; } =
    [
        new(0.2, 0),
        new(0.4, 1),
        new(0.3, 2),
        new(0.1, 3)
    ];

    /// <summary>
    ///     How much of an answer's bar, by its place in its phrase, is mutated from the question's, by the answer amount:
    ///     the phrase's first half as the question, the classic answer's start, and its second half changed; where a
    ///     phrase varies, as an improvised appearance's rhythm does too.
    /// </summary>
    public static double AnswerShare(int bar, int phraseBars) => 2 * (bar % phraseBars) >= phraseBars ? ChangedShare : 0;

    // how much of a bar in the answer's second half is changed
    private const double ChangedShare = 0.8;

    /// <summary>The chance a note of the answer's changing bars is mutated, at the middle of the melody facet.</summary>
    public const double AnswerAmount = 0.5;

    /// <summary>The chance a note of the answer's changing bars is mutated, by the melody facet: never at the plain end, every note at the wild.</summary>
    public static ByConvention AnswerAmounts { get; } = RhythmicUnconventionality.Ends(AnswerAmount, 1);

    /// <summary>
    ///     The chance the melody leads into a chord change, its last note before the change a step from
    ///     the note it changes to, with no spread; a section's is this spread by <see cref="LeadingSpread" /> either way,
    ///     so that some sections hardly lead, as a riff, and some lead most changes.
    /// </summary>
    public const double Leading = 0.5;

    /// <summary>How far a section's chance of leading spreads from <see cref="Leading" />, either way.</summary>
    public const double LeadingSpread = 0.5;

    /// <summary>
    ///     How much a song improvises its melody as its sections recur: the chance a note of a section's later appearance
    ///     is mutated from its first, as a singer varies a tune each time, drawn per song as a value around 0 of up to
    ///     twice this either way, spread evenly rather than gathered near 0, and none below 0, so that about half the
    ///     songs play their sections' melodies as first heard, as riffs do; the less conventional the song's melody, the
    ///     more it leans up.
    /// </summary>
    public const double Improvisation = 0.3;

    /// <summary>
    ///     How much more a song improvises by its end: the odds of its improvisation times this to the power of how far
    ///     into the song an appearance falls, from 0 at its start to 1 at its end, so that the last chorus, and a fade's,
    ///     varies most, as a singer ad-libs more as a song goes on; a song that does not improvise stays as it is.
    /// </summary>
    public const double ImprovisationGrowth = 3;

    /// <summary>
    ///     How much likelier a bar of a section's later appearance, where its phrase varies (<see cref="AnswerShare" />), is
    ///     to draw its melody's rhythm afresh than the song's improvisation: the odds of the improvisation times this.
    /// </summary>
    public const double ImprovisedRhythm = 2;

    /// <summary>
    ///     How far a song's improvisation reaches, by the melody facet: none at the plain end, whose sections come back as
    ///     first heard, as tuned at the middle, and the whole range at the wild end.
    /// </summary>
    public static ByConvention ImprovisationReach { get; } = new(0, Improvisation, 1);

    /// <summary>A song's improvisation (<see cref="Improvisation" />), by the melody facet of its unconventionality.</summary>
    public static double GenerateImprovisation(IGenerationContext context, double unconventionality)
    {
        var tilt = new RhythmicUnconventionality(unconventionality).Tilt;
        var improvisation = tilt.SplineValue(0)(context) * ImprovisationReach.At(unconventionality);
        // none below 0, and none at all where the reach is none, not a negative zero
        return improvisation > 0 ? Math.Min(improvisation, 1) : 0;
    }

    /// <summary>
    ///     The chance a section's melody rests at half its phrase too, as at its end, a phrase of four bars sung as two lines
    ///     of two, by the melody facet: every section at the plain end, half at the middle and none at the wild, whose
    ///     phrases run on as a played tune does; a genre's where it names it (<see cref="GenreChoices.Sung" />).
    /// </summary>
    public static ByConvention HalfRests { get; } = new(1, 0.5, 0);

    /// <summary>
    ///     The chance a section's melody is sung in 8ths, no note of it shorter, as a voice phrases where an instrument runs in
    ///     16ths, by the melody facet: every section at the plain end, half at the middle and none at the wild; a genre's where
    ///     it names it, a rapper's or a synth lead's lines the less (<see cref="GenreChoices.Sung" />).
    /// </summary>
    public static ByConvention SungEighths { get; } = new(1, 0.5, 0);

    /// <summary>
    ///     The chance a section's melody sings one bar of its pattern in triplets, three notes to a beat over the band's
    ///     straight beat, as a trap rapper's flow rides the hi-hats: the songs' never, a genre's where it names it
    ///     (<see cref="GenreChoices.Sung" />, <see cref="TripletBarOdds" />).
    /// </summary>
    public static ByConvention Triplets { get; } = new(0, 0, 0);

    /// <summary>How much likelier a triplet bar is a phrase's second or fourth, where a line answers its first, than another bar.</summary>
    public const double TripletBarOdds = 4;

    /// <summary>How much fuller a bar in triplets is than the melody's others, a flow running on where a tune would leave room.</summary>
    public const double TripletFullness = 0.3;

    /// <summary>The rhythm's states a bar in triplets plays its own of, in place of the melody's (<see cref="TripletRhythm" />).</summary>
    public static ImmutableArray<IStateKind> TripletKinds { get; } =
        [CompositionStateKinds.Rhythm.Feel, CompositionStateKinds.Rhythm.Period.Power, CompositionStateKinds.Rhythm.MaxRank, CompositionStateKinds.ShortestNote];

    /// <summary>
    ///     A bar in triplets' rhythm: a cycle of a beat and a third (<see cref="TripletCycle" />) in triplets, down to its
    ///     thirds, three notes to a beat, an 8th's triplets whatever the melody's own finest note, and fuller than its others
    ///     (<see cref="TripletFullness" />).
    /// </summary>
    public static StateMap TripletRhythm { get; } = Feels.At(StateDepths.BarPattern, Feels.Triplets).MergeWith(StateMap.FromStates([
        CompositionStateKinds.Rhythm.Period.Power.CreateState(-2),
        CompositionStateKinds.Rhythm.MaxRank.CreateState(ResolvedRhythm.MaxRankLimit),
        CompositionStateKinds.Rhythm.Fullness.CreateState(TripletFullness)
    ]));

    /// <summary>The cycle a bar's triplets play in, in beats: a beat and a third, three of them a bar of four.</summary>
    public const double TripletCycle = 4.0 / 3;

    /// <summary>
    ///     Whether a section's bar sings triplets: a bar of whole beats, every group of it beats split in two, not a compound
    ///     bar's, whose beat is three already, nor an odd one's, and as long as whole cycles of them, as 4/4 is three.
    /// </summary>
    public static bool HoldsTriplets(Meter meter) =>
        meter.Pairs(1) && meter.BarDuration / TripletCycle is var cycles && Math.Abs(cycles - Math.Round(cycles)) < 1e-9;

    /// <summary>The shortest note a sung section's melody plays, in beats: an 8th.</summary>
    public const double SungShortest = 0.5;

    /// <summary>How long the melody rests before its next phrase, in beats.</summary>
    public const double PhraseEndRest = 1;

    /// <summary>
    ///     The bar a phrase peaks in, and how likely each is: most often its third, an arch that rises and comes back
    ///     down, then its first, a phrase that falls from its start, then its last, one that rises to its end.
    /// </summary>
    public static ImmutableArray<Weighted<int>> PeakBars { get; } = [new(0.25, 0), new(0.1, 1), new(0.45, 2), new(0.2, 3)];

    /// <summary>
    ///     How much higher the melody sings in a section for its energy over the song's, its range and its aim moved up its
    ///     instrument's (<see cref="CompositionStateKinds.LineLift" />), in semitones a unit of it, so that a chorus, which
    ///     recurs and comes later, sings over its verse, and a quiet bridge under it.
    /// </summary>
    public const double EnergyRegister = 6;

    /// <summary>
    ///     The chance a melody's later letter, off a hook, plays its first's rhythm with notes of its own, as a tune's next
    ///     line keeps its first's rhythm and moves its notes, which over another chord sounds as a sequence (<see cref="PhraseScheme.Borrowed" />),
    ///     by the melody facet: a plain tune's the oftenest, development being its convention, a wild one's never, each line
    ///     drawn afresh.
    /// </summary>
    public static ByConvention SequenceChances { get; } = new(0.4, 0.3, 0);

    /// <summary>How far a genre widens or narrows the melody's range at its most, as a factor (<see cref="GenreChoices.MelodyRange" />).</summary>
    public const double GenreRangeReach = 1.5;

    /// <summary>The melody's line as a genre has it: its range narrowed, as a hook's, or widened, as a jazz tune's, by the genre's value.</summary>
    public static LineProfile LineOf(Genre genre) =>
        Line with { RangeWidth = (int)Math.Round(Line.RangeWidth * Math.Pow(GenreRangeReach, genre.Shift(GenreChoices.MelodyRange, "wide"))) };

    /// <summary>The register a phrase aims at in the bar it peaks in, in semitones above the middle of the melody's range.</summary>
    public const double PeakRegister = 5;

    /// <summary>How far below its peak a phrase aims for every bar away from it, in semitones, and how far that spreads either way.</summary>
    public const double Slope = 3;

    public const double SlopeSpread = 1;

    /// <summary>
    ///     How much of a phrase its shape takes before it starts again, and how likely each is: mostly the whole phrase,
    ///     and now and then half of it, a wave that rises and falls twice; the shorter leans unconventional.
    /// </summary>
    public static ImmutableArray<Weighted<double>> Periods { get; } = [new(0.8, 1), new(0.2, 0.5)];

    private static readonly Func<IGenerationContext, int> PeakBarGenerator = Generators.WeightedIndex(PeakBars);

    private static readonly Func<IGenerationContext, double> SlopeGenerator = Generators.SplineValue().Then(x => Slope + x * SlopeSpread);

    /// <summary>
    ///     The shape a phrase takes, as the register it aims at in each of its bars: its peak in the bar drawn, as far into
    ///     the phrase as into a phrase of four (<see cref="PeakBars" />), and lower by the slope drawn for every bar away from
    ///     it, so that it rises to its peak and falls from it; the shape starts again every period, drawn from its own
    ///     sequence, so that a period of half the phrase makes a wave.
    /// </summary>
    /// <param name="phraseBars">How many bars the phrase has.</param>
    /// <param name="periodContext">The sequence the period is drawn from.</param>
    /// <param name="unconventionality">The melody facet of the section's unconventionality, whose ends the contour's periods lean by.</param>
    public static ImmutableArray<double> GenerateContour(IGenerationContext context, IGenerationContext periodContext, double unconventionality, int phraseBars)
    {
        var peak = (int)Math.Round(PeakBars[PeakBarGenerator(context)].Value * (phraseBars - 1) / (double)(Meter.DefaultPhraseBars - 1));
        var slope = SlopeGenerator(context);
        var periods = ByConvention.Weigh(Periods.Select(x => (x.Value, RhythmicUnconventionality.WeightEnds(x.Weight, x.Value < 1 ? 1 : 0))), unconventionality);
        var period = Math.Max(1, (int)Math.Round(periodContext.Pick(periods) * phraseBars));
        return [..Enumerable.Range(0, phraseBars).Select(bar => PeakRegister - slope * Math.Abs(bar % period - peak % period))];
    }

    /// <summary>
    ///     The chance a section's melody is on a hook, its repeated bars singing their first's notes (<c>LinePattern.Hook</c>),
    ///     by its role: a chorus's and a post-chorus's, a convention, every time in the plainest songs and never in the
    ///     wildest; another section's never, but by a genre's (<see cref="GenreChoices.Hook" />).
    /// </summary>
    public static ByConvention HookChanceOf(SectionRole role) => role is SectionRole.Chorus or SectionRole.PostChorus ? new ByConvention(1, 0.6, 0) : new ByConvention(0, 0, 0);

    /// <summary>
    ///     The chance a hooked section's repeats over another chord sing its first bar's notes moved along the scale, each
    ///     its steps above the new root as above the first's, as a sequence moves, its shape kept, rather than held where they
    ///     fit and bent where they clash, as a pop hook comes back (<c>LinePattern.Hook</c>): never in the plainest songs, a
    ///     quarter of the time in the middle, always in the wildest.
    /// </summary>
    public static ByConvention HookMovesChance { get; } = new(0, 0.25, 1);
}
