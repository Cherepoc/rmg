using System.Collections.Immutable;
using Rmg.Core.Probabilities;

namespace Rmg.Core.Composition;

/// <summary>
///     How often a section's chords change: every chord as long as the others, a number of bars that the section's
///     phrase holds a whole number of, two at least, such as a chord a bar, two a bar or one every two bars, in the
///     section's meter.
/// </summary>
/// <param name="Bars">How long a chord lasts, in bars.</param>
internal sealed record HarmonicRhythm(double Bars, Meter Meter)
{
    /// <summary>How long a chord lasts, in bars; a copy of another span changes elsewhere than the one it was made from.</summary>
    public double Bars
    {
        get;
        init => (field, _changes) = (value, null);
    } = Bars;

    /// <summary>The meter the pattern is in; a copy in another changes elsewhere than the one it was made from.</summary>
    public Meter Meter
    {
        get;
        init => (field, _changes) = (value, null);
    } = Meter;

    /// <summary>How long a chord lasts, in beats.</summary>
    public double Span => Bars * Meter.BarDuration;

    /// <summary>
    ///     The spans a section's chords may last, in bars, and how often: a chord a bar the most, one every two bars,
    ///     as a loop of two chords plays, now and then, and two a bar rarely; each leans by how fast it is, from -1, the
    ///     slowest, to 1, the fastest, so that a section with more energy changes its chords faster.
    /// </summary>
    public static ImmutableArray<(Weighted<double> Span, double Lean)> Spans { get; } =
    [
        (new Weighted<double>(0.25, 2), -1),
        (new Weighted<double>(0.6, 1), 0),
        (new Weighted<double>(0.15, 0.5), 1)
    ];

    /// <summary>A span as a genre's page shows it.</summary>
    public static string LabelOf(double bars) => bars switch
    {
        0.5 => "Two a bar",
        1 => "One a bar",
        _ => "One every two bars"
    };

    /// <summary>A span's name, as a genre names it: "halfBar", "oneBar", "twoBars".</summary>
    public static string NameOf(double bars) => bars switch
    {
        0.5 => "halfBar",
        1 => "oneBar",
        2 => "twoBars",
        _ => throw new ArgumentOutOfRangeException(nameof(bars), bars, null)
    };

    /// <summary>The span a name names, in bars (<see cref="NameOf" />).</summary>
    public static double BarsOf(string name) => Spans.Select(x => x.Span.Value).Single(x => NameOf(x) == name);

    /// <summary>
    ///     A section's harmonic rhythm in its meter, leaned by its energy's pull, among a genre's pool of the spans where it
    ///     names one; the songs' spans alike at every end, so that a genre's alone leans by its conventionality.
    /// </summary>
    public static HarmonicRhythm Draw(IGenerationContext context, Tilt energy, Meter meter, double unconventionality, Genre genre)
    {
        var leans = Spans.ToDictionary(x => x.Span.Value, x => x.Lean);
        var spans = ByConvention.Weigh(Spans.Select(x => (x.Span.Value, new ByConvention(x.Span.Weight, x.Span.Weight, x.Span.Weight))), unconventionality,
            genre.Pool<double>(GenreChoices.HarmonicRhythm, NameOf));
        // as many chords in every phrase, a span of two bars none in a phrase of three: a chord a bar where none of the
        // genre's fits
        var fitting = spans.Where(x => Fits(x.Value, meter) && x.Weight > 0).ToImmutableArray();
        if (fitting.Length < spans.Count(x => x.Weight > 0))
            spans = fitting.IsEmpty ? [new Weighted<double>(1, 1)] : fitting;
        return new HarmonicRhythm(context.Pick(energy.Weigh(spans, span => leans[span])), meter);
    }

    /// <summary>Whether a span shares a phrase of the meter alike, two chords a phrase at least, so that its progression has a home and a cadence.</summary>
    public static bool Fits(double bars, Meter meter) => meter.PhraseBars / bars is var chords && Math.Abs(chords - Math.Round(chords)) < 1e-9 && chords >= 2;

    /// <summary>Where a passing chord starts in the pattern, between the drawn chords, in beats (<see cref="PassingChords" />); none for most.</summary>
    public ImmutableArray<double> Passing
    {
        get => _passing;
        // a copy with passing chords changes elsewhere than the one it was made from
        init => (_passing, _changes) = (value, null);
    }

    private readonly ImmutableArray<double> _passing = [];

    /// <summary>Where the V a cadential six-four resolves to starts in the pattern, its last chord split in two (<see cref="Progressions.SixFour" />); none for most.</summary>
    public double? Resolution
    {
        get;
        // a copy with a six-four changes elsewhere than the one it was made from
        init => (field, _changes) = (value, null);
    }

    /// <summary>
    ///     How many chords a progression is drawn for over the pattern, its passing chords and a six-four's V aside: a phrase
    ///     longer than four bars its first four bars' chords, which it plays again (<see cref="PhraseLengths.Extend" />).
    /// </summary>
    public int DrawnCount
    {
        get
        {
            var drawn = new HarmonicRhythm(Bars, Meter);
            return Meter.PhraseBars > Meter.DefaultPhraseBars ? drawn.Changes.Count(x => x < Meter.DefaultPhraseBars * Meter.BarDuration - 1e-9) : drawn.Count;
        }
    }

    /// <summary>How many chords the pattern has, its passing chords among them.</summary>
    public int Count => Changes.Length;

    /// <summary>
    ///     Where every chord starts in the pattern, in beats: every span on from the pattern's start, on the start of the
    ///     group nearest it, so that two chords a bar change at 4/4's and 6/8's middle and on 3/4's third beat; and its
    ///     passing chords between, and a cadential six-four's V.
    /// </summary>
    public ImmutableArray<double> Changes => _changes ??= [
        ..Enumerable.Range(0, (int)Math.Round(Meter.PatternDuration / Span)).Select(x => Meter.NearestGroupStart(x * Span)).Concat(Passing).Concat(Resolution is { } resolution ? [resolution] : []).Order()
    ];

    private ImmutableArray<double>? _changes;

    public bool Equals(HarmonicRhythm? other) => other is not null && Bars.Equals(other.Bars) && Meter.Equals(other.Meter) && Passing.SequenceEqual(other.Passing) && Resolution == other.Resolution;

    public override int GetHashCode() => HashCode.Combine(Bars, Meter, Passing.Length);

    /// <summary>How long a chord of the pattern lasts, in beats, up to the next chord's start.</summary>
    public double LengthOf(int index)
    {
        var changes = Changes;
        return (index + 1 < changes.Length ? changes[index + 1] : Meter.PatternDuration) - changes[index];
    }

    /// <summary>The chord playing at a place in the section, of its pattern's chords, the pattern played again after it.</summary>
    public int IndexAt(double position)
    {
        var inPattern = position.Mod(Meter.PatternDuration);
        return Math.Clamp(Changes.Count(x => x <= inPattern + 1e-9) - 1, 0, Count - 1);
    }
}
