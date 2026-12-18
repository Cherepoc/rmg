using System.Collections.Immutable;
using Rmg.Core.Songs;

namespace Rmg.Core.Rendering;

/// <summary>
///     How a song is heard, as asked: how loud it plays, and every part's and drum group's say over its own sound. It
///     leaves every note as the song decided it; a part or a drum group left out is not written at all.
/// </summary>
/// <param name="Volume">How loud the whole song plays, from 0 to 1, over every part's own volume.</param>
/// <param name="Parts">A part's mix, by its role; a part not named plays as the song has it.</param>
/// <param name="DrumGroups">A drum group's mix, by its name (<see cref="Composition.DrumGroups" />); a group not named plays as the song has it.</param>
public sealed record SongMix(double Volume, ImmutableDictionary<TrackRole, PartMix> Parts, ImmutableDictionary<string, DrumGroupMix> DrumGroups)
{
    /// <summary>The song as it was made.</summary>
    public static SongMix None { get; } = new(1, ImmutableDictionary<TrackRole, PartMix>.Empty, ImmutableDictionary<string, DrumGroupMix>.Empty);

    /// <summary>The names of the drum groups a mix may name.</summary>
    public static ImmutableArray<string> DrumGroupNames { get; } = [..Composition.DrumGroups.All.Select(x => x.Name)];

    /// <summary>A part's mix, as it is named; a riff's twin's as its riff's, on the other side.</summary>
    public PartMix? Of(TrackRole role)
    {
        if (Parts.TryGetValue(role, out var mix))
            return mix;

        return role == TrackRole.RiffTwin && Parts.TryGetValue(TrackRole.Riff, out var riff) ? riff with { Pan = -riff.Pan } : null;
    }

    /// <summary>
    ///     The programs a part's own instrument sounds on, the instrument first, then its colours, every one of which a part's
    ///     instrument given plays in place of, every other program it switches to, drawn or set, played as it is
    ///     (<see cref="Composition.InstrumentsOverTime.OwnSounds" />).
    /// </summary>
    public static ImmutableArray<int> OwnSounds(int program) => Composition.InstrumentsOverTime.OwnSounds(program);

    /// <summary>The programs a doubled part's second take plays on another, every other on the same (<see cref="Composition.DoubleTracking.SecondTakes" />).</summary>
    public static ImmutableSortedDictionary<int, int> SecondTakes => Composition.DoubleTracking.SecondTakes;

    /// <summary>The names of the drum groups the song plays a note of.</summary>
    public static ImmutableArray<string> DrumGroupsOf(Song song)
    {
        return
        [
            ..song.TrackDefinitions
                .Where(x => x.Value is PercussionInstrumentTrack && song.Notes?.GetValueOrDefault(x.Key)?.Count > 0)
                .Select(x => Composition.DrumGroups.GroupOf(Composition.DrumGroups.GetDrum(x.Key)).Name)
                .Distinct()
        ];
    }
}

/// <param name="Instrument">The General MIDI program it plays, the drums' kit; none for the song's own.</param>
/// <param name="Volume">How loud it plays, from 0 to 1.</param>
/// <param name="Pan">Where it sits, from -1, left, to 1, right; none for the song's own.</param>
public sealed record PartMix(int? Instrument, double Volume, double? Pan);

/// <param name="Volume">How loud its drums play, from 0 to 1, as a part of every note's own loudness.</param>
public sealed record DrumGroupMix(double Volume);
