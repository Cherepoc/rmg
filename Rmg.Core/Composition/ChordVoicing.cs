using System.Collections.Immutable;
using Rmg.Core.Probabilities;

namespace Rmg.Core.Composition;

/// <summary>
///     Lays out a chord shape by moving some of its notes by octaves, which keeps the chord and changes how it is spread,
///     by the chords facet of the unconventionality: the plainest songs close, as a triad sits under the hand, the voice
///     leader inverting it as it moves (<see cref="VoiceLeader" />), the wildest spread and dropped as much as close, and
///     stretched over two octaves now and then; and, in a genre's pool alone (<see cref="GenreChoices.Voicing" />), rootless,
///     a chord of four notes or more laid out close with its root left to the bass, which the chords part leaves out where
///     a bass sounds under it (<see cref="RootlessVoicings" />). A shape whose layout is what it is keeps it.
/// </summary>
internal static class ChordVoicing
{
    /// <summary>The voicings, each with its weights at the ends as the songs have them, the fewest notes it takes, and how it lays a shape out.</summary>
    internal static readonly ImmutableArray<Voicing> Voicings =
    [
        // its inversions the voice leader's, which lays out every chord it moves to in each of them
        new("Close", new ByConvention(1, 0.7, 2), 1, x => x, false),
        // the second highest note an octave down
        new("Drop 2", new ByConvention(0, 0.15, 1), 3, x => [x[^2] - 12, ..x[..^2], x[^1]], false),
        // the second lowest note an octave up
        new("Open", new ByConvention(0, 0.15, 1), 3, x => [x[0], ..x[2..], x[1] + 12], false),
        // stretched over two octaves and more, a pianist's spread or a guitarist's wide stretch: the lowest note kept, the
        // second lowest two octaves up and the rest one
        new("Spread", new ByConvention(0, 0.05, 0.5), 3, x => [x[0], ..x[2..].Select(y => y + 12), x[1] + 24], false),
        // a jazz pianist's comping over a bass: close, its root left out of the chords part's notes where a bass sounds it,
        // so that a seventh plays its third, fifth and seventh, and a ninth's or a thirteenth's four notes, the voice leader
        // inverting them, play the A and B forms, the third or the seventh lowest; never as the songs have it
        new("Rootless", new ByConvention(0, 0, 0), 4, x => x, true)
    ];

    /// <summary>
    ///     The shape's heights, in semitones above its root, laid out by a voicing that suits its note count, drawn within a
    ///     genre's pool where it names one, and whether the voicing is rootless.
    /// </summary>
    /// <param name="unconventionality">The chords facet of the unconventionality.</param>
    /// <param name="pool">A voicing's weights in the genre's pool, none for one it leaves out; none for the voicings as the songs have them.</param>
    public static Voiced Apply(IGenerationContext context, ChordShape shape, double unconventionality, Func<Voicing, ByConvention?>? pool)
    {
        if (shape.IsVoicingFixed)
            return new Voiced(shape.Targets, false);

        var voicings = Voicings.Where(x => shape.Targets.Length >= x.MinNoteCount).Select(x => (x, x.Weight));
        var voicing = context.Pick(ByConvention.Weigh(voicings, unconventionality, pool));
        return new Voiced([..voicing.Apply(shape.Targets).Order()], voicing.IsRootless);
    }

    /// <summary>A voicing: its name, its weights at the ends as the songs have them, the fewest notes it takes, how it lays a shape out, and whether it leaves the root to the bass.</summary>
    internal sealed record Voicing(
        string Name,
        ByConvention Weight,
        int MinNoteCount,
        Func<ImmutableArray<double>, ImmutableArray<double>> Apply,
        bool IsRootless
    );

    /// <summary>A shape laid out: its heights in semitones above its root, and whether its root is left to the bass.</summary>
    public readonly record struct Voiced(ImmutableArray<double> Heights, bool IsRootless);
}
