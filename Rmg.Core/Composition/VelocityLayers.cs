using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     How loud a note is, as the sum of its layers, which <c>Render</c> plays on a fixed scale, a unit of it about 11 dB
///     around the middle: a track's level by its role, fixed, which sets the balance between the instruments; a
///     section's loudness, drawn and leaned by its energy; a track's in a section, a bar's and a bar pattern's, drawn;
///     and a note's, its beat's accent and a variation, as far as the track's dynamics have them.
/// </summary>
internal static class VelocityLayers
{
    /// <summary>
    ///     A track's level by its role: the melody and the bass on top, as they lead the mix, as loud, the bass's even
    ///     beats making it sound a little quieter; the chords a little over the drums, their stacked notes already softened (<c>Render</c>),
    ///     which by measure alone sounded too quiet; a pad under them all, as it holds; the drums as they are.
    /// </summary>
    public static double GetLevel(TrackRole role) => role switch
    {
        TrackRole.Melody or TrackRole.Solo => 0.25,
        TrackRole.Bass => 0.25,
        TrackRole.Chords => 0.1,
        TrackRole.Pad => -0.1,
        TrackRole.CounterMelody => 0.05,
        TrackRole.Riff or TrackRole.RiffTwin => 0.15,
        TrackRole.Rhythm => 0.1,
        TrackRole.Drum => 0,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "A part with no level.")
    };

    /// <summary>A part's level in a genre's song: its role's, and the genre's shift of it (<see cref="GenreLevel" />), but a soloist's, which plays at its own.</summary>
    public static double Level(TrackRole role, Genre genre) => GetLevel(role) + (role == TrackRole.Solo ? 0 : GenreLevel * Shift(role, genre));

    /// <summary>How far a genre moves a part's level, from -1, its quietest, to 1, its loudest, by the part's option (<see cref="GenreChoices.Levels" />).</summary>
    public static double Shift(TrackRole role, Genre genre) => genre.Shift(GenreChoices.Levels, GenreChoices.Name(role.ToString()));

    /// <summary>
    ///     How much louder a part plays a phrase it is left alone in: up to a leading part's level, the melody's, from its own
    ///     under it, each as the genre sets it, as a mix rides up the one part left; none for a part as loud already.
    /// </summary>
    public static double LoneLift(TrackRole role, Genre genre) => Math.Max(0, Level(TrackRole.Melody, genre) - Level(role, genre));

    /// <summary>
    ///     How much louder or quieter a genre plays a part at its most or its least (<see cref="GenreChoices.Levels" />), in the
    ///     velocity's units, about 15 to 20 MIDI steps, fewer above the middle, as a beat's drums lead it.
    /// </summary>
    public const double GenreLevel = 0.4;

    /// <summary>
    ///     The loudness of a section, shared by all its tracks, drawn either way and leaned by its energy: narrow, so that
    ///     a quiet section, whether its energy or its draw makes it so, is still heard, and its energy sounds in how few
    ///     and how sparse its drums are more than in how loud.
    /// </summary>
    public const double Section = 0.15;

    /// <summary>How much louder or quieter a track is in a section than it is in the song.</summary>
    public const double SectionTrack = 0.25;

    /// <summary>How much louder or quieter the drums are in a section.</summary>
    public const double SectionDrumGroup = 0.25;

    /// <summary>The loudness of a bar of the progression, shared by all the tracks.</summary>
    public const double Bar = 0.25;

    /// <summary>The loudness of a track's bar pattern.</summary>
    public const double BarPattern = 0.25;

    /// <summary>The loudness of a note, tipped by how strong its beat is.</summary>
    public const double Note = 1;

    /// <summary>
    ///     How far a track's notes move from its level (<see cref="CompositionStateKinds.NoteDynamics" />), by its role:
    ///     a bass and chords evenly, as their players aim at the same velocity, a melody more, and the drums as tuned.
    /// </summary>
    public static double GetDynamics(TrackRole role) => role switch
    {
        TrackRole.Bass => 0.4,
        TrackRole.Chords => 0.5,
        TrackRole.Melody or TrackRole.Solo => 0.8,
        TrackRole.Pad => 0.2,
        TrackRole.CounterMelody => 0.6,
        TrackRole.Riff or TrackRole.RiffTwin => 0.7,
        TrackRole.Rhythm => 0.45,
        TrackRole.Drum => 1,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "A part with no dynamics.")
    };

    /// <summary>
    ///     How much a section's conventionality moves the dynamics: its tilt's odds to this power
    ///     (<see cref="RhythmicUnconventionality.Tilt" />), so that a plain section plays about 0.7 of them and a wild one
    ///     about 1.4.
    /// </summary>
    public const double DynamicsLean = 0.25;

    /// <summary>How far a genre's evenness at its most or its least narrows or widens the velocity its layers draw.</summary>
    public const double EvenReach = 3;

    /// <summary>
    ///     How much of the velocity its layers draw a genre's parts play (<see cref="GenreChoices.Dynamics" />): less the more
    ///     evenly it is played, as a heavy band or a programmed beat strikes alike, and more the less, as a jazz band
    ///     breathes; the beats' accents, the parts' levels and the scale as they are.
    /// </summary>
    public static double SpreadOf(Genre genre) => Math.Pow(EvenReach, -genre.Shift(GenreChoices.Dynamics, "evenness"));

    /// <summary>A layer's random velocity, scaled by its weight, leaning louder or quieter by the tilt, such as a section's energy.</summary>
    public static Func<IGenerationContext, double> CreateGenerator(double weight, Tilt tilt = default)
    {
        return tilt.SplineValue().Then(x => x * weight);
    }
}
