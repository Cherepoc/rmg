using System.Collections.Immutable;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     Another take of a section's draws, or of one part's in it, as the editor asks for it (<see cref="SongOverrides.Takes" />):
///     its streams drawn again from seeds of the take's own, every other draw as it was. Take 0 is the song's own: given a
///     part under its section's take, it keeps the original, the part drawing its own as the song made them over what the
///     section shares taken again.
/// </summary>
/// <param name="Section">The section, by what it is (<see cref="SongStructure.KeyOf" />), wherever it plays.</param>
/// <param name="Part">The part whose draws are taken again in it; none for the section's every draw.</param>
/// <param name="Number">Which take, from 1, each its own draw; 0 a part's original kept.</param>
public sealed record Take(SectionKey Section, TrackRole? Part, long Number);

/// <summary>
///     The takes a song is given, applied where a section's streams are made (<see cref="SectionGenerator" />): a stream of a
///     part's own drawn from the part's take where it has one, else from its section's, and a stream the section's parts
///     share from the section's alone, a part's take leaving its chords, who plays and its feel as they were.
/// </summary>
public sealed class SongTakes
{
    /// <summary>
    ///     The domain a take's seed is mixed through, a 64-bit constant no stream or place is, so that a take's seed is one
    ///     nothing else derives: <c>Derive(Derive(S, TakeDomain), Key(entry, n))</c>, S the stream's own seed.
    /// </summary>
    public const long TakeDomain = 0x5441_4B45_0000_0001;

    private readonly ImmutableDictionary<(long Section, TrackRole? Part), long> _numbers;

    public SongTakes(IEnumerable<Take> takes) => _numbers = takes.ToImmutableDictionary(x => (x.Section.Value, x.Part), x => x.Number);

    public static SongTakes None { get; } = new([]);

    /// <summary>
    ///     A stream's seed as the takes have it: drawn again from the take of the part it is its own where it has one, else
    ///     from its section's, mixed with the take's entry, the section and the part, so that two takes of one number at two
    ///     addresses draw apart; as it is where neither is given.
    /// </summary>
    /// <param name="seed">The stream's own seed.</param>
    /// <param name="part">The part the stream is its own, by its tag (<see cref="PartOf" />); none for one the section's parts share.</param>
    public ulong Apply(ulong seed, SectionKey section, TrackRole? part)
    {
        if (part is { } role && _numbers.TryGetValue((section.Value, role), out var own))
            return own == 0 ? seed : Seeds.Derive(Seeds.Derive(seed, TakeDomain), Seeds.Key(Seeds.Key(section.Value, (long)role), own));
        if (_numbers.TryGetValue((section.Value, null), out var whole))
            return Seeds.Derive(Seeds.Derive(seed, TakeDomain), Seeds.Key(Seeds.Key(section.Value, -1), whole));
        return seed;
    }

    /// <summary>The part a section's stream is its own, which a take of the part draws again; none for a stream its parts share, its chords, who plays, its feel and its form.</summary>
    internal static TrackRole? PartOf(SectionStream stream) => stream switch
    {
        SectionStream.MelodyAnswer or SectionStream.MelodyLeading or SectionStream.MelodyImprovisation or SectionStream.Hook or SectionStream.HookMoves
            or SectionStream.MelodyRhythms or SectionStream.SungEighths or SectionStream.TripletFlow or SectionStream.LineScale or SectionStream.MelodyBusyness
            or SectionStream.RegisterFreedom => TrackRole.Melody,
        // and a part's own devices, the bass's octaves, its alternating root and fifth and its boogie, the riff's power
        // chords, its drone, its hook and its twin's lead
        SectionStream.BassImprovisation or SectionStream.BassLeading or SectionStream.OctaveBass or SectionStream.AlternatingBass or SectionStream.Boogie => TrackRole.Bass,
        SectionStream.CounterLeading or SectionStream.CounterImprovisation => TrackRole.CounterMelody,
        SectionStream.Riff or SectionStream.RiffLeading or SectionStream.RiffImprovisation or SectionStream.RiffLineScale or SectionStream.PowerChords or SectionStream.Drone
            or SectionStream.RiffHook or SectionStream.TwinLead => TrackRole.Riff,
        SectionStream.Arpeggio => TrackRole.Chords,
        SectionStream.RhythmArpeggio => TrackRole.Rhythm,
        // the drums' streams by a drum's track their track's part's (IsByTrack)
        SectionStream.Percussion or SectionStream.Kit or SectionStream.KitCompanion or SectionStream.Drums => TrackRole.Drum,
        _ => null
    };

    /// <summary>Whether a section's stream decides its place in the form, how many times it plays its pattern, which no take draws again, so that a take leaves the song's form as it was.</summary>
    internal static bool IsForm(SectionStream stream) => stream is SectionStream.Length;

    /// <summary>Whether a section's stream is drawn by a track, its place, the track's part its own whatever the stream's tag.</summary>
    internal static bool IsByTrack(SectionStream stream) => stream is SectionStream.PitchedTracks or SectionStream.DrumTracks or SectionStream.CalmArpeggio
        or SectionStream.ArpeggioOrder or SectionStream.DrumStrokes or SectionStream.DrumPresence or SectionStream.DrumRoles or SectionStream.DrumBindings or SectionStream.DrumFeels;
}
