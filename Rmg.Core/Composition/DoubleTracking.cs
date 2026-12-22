using System.Collections.Immutable;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A driven guitar's part played twice, as a mix doubles a heavy guitar from side to side: the riff, its twin, the
///     rhythm part and the chords, on a driven guitar, each all the way to a side and its second take all the way to the
///     other, on the other driven guitar, so that the two sound apart rather than as one in the middle, a little late, as
///     a second take is, and each as loud as the two together are the part alone.
/// </summary>
internal static class DoubleTracking
{
    /// <summary>How late the second take plays, in seconds: close enough not to flam a chug, apart enough to widen.</summary>
    public const double Delay = 0.008;

    /// <summary>
    ///     How loud each take plays, as its channel volume, so that the two sound as loud as the part: half its power each,
    ///     a channel volume's loudness going with 40·log10 of it, and two takes apart adding in power.
    /// </summary>
    public static readonly double Level = Math.Pow(0.5, 0.25);

    /// <summary>Whether a part on the program given is played twice.</summary>
    public static bool Doubles(TrackRole role, int program) =>
        role is TrackRole.Riff or TrackRole.RiffTwin or TrackRole.Rhythm or TrackRole.Chords && InstrumentTraits.Has(program, InstrumentTrait.Driven);

    /// <summary>Whether a part is played twice somewhere, on its own program or one its notes switch to.</summary>
    /// <param name="own">The part's own program.</param>
    public static bool PlaysTwice(TrackRole role, int own, IEnumerable<RealizedNote> notes) =>
        Doubles(role, own) || notes.Any(x => Doubles(role, InstrumentsOverTime.ProgramOf(x.State, own)));

    /// <summary>The programs a second take plays on another: the other driven guitar, overdriven for distortion and back.</summary>
    public static ImmutableSortedDictionary<int, int> SecondTakes { get; } = new Dictionary<int, int> { [29] = 30, [30] = 29 }.ToImmutableSortedDictionary();

    /// <summary>The second take's program: the other driven guitar (<see cref="SecondTakes" />), or the same for any other.</summary>
    public static int SecondTake(int program) => SecondTakes.GetValueOrDefault(program, program);
}
