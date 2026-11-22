using System.Collections.Immutable;

namespace Rmg.Core.Composition;

/// <summary>
///     A chord as drawn: the heights of its notes above the root in fractions of an octave, laid out by a voicing,
///     which <see cref="Realizer.GetChordNotes" /> snaps to the scale.
/// </summary>
/// <param name="IsVoicingFixed">
///     Whether the layout is what the chord is, such as a quartal stack or a cluster, so that it is moved only by whole
///     octaves and never laid out another way.
/// </param>
/// <param name="IsRootless">
///     Whether it is voiced rootless, its root left to the bass, so that the chords part leaves it out where a bass sounds
///     under it (<see cref="RootlessVoicings" />); its notes, which every other part reads, keep it.
/// </param>
/// <param name="Shape">The shape the chord was voiced from, which tells how conventional it is; a chord is its notes, not its shape.</param>
public sealed record Chord(ImmutableArray<double> Heights, bool IsVoicingFixed, bool IsRootless, ChordShape Shape)
{
    public bool Equals(Chord? other)
    {
        return other is not null && IsVoicingFixed == other.IsVoicingFixed && IsRootless == other.IsRootless && Heights.SequenceEqual(other.Heights);
    }

    public override int GetHashCode()
    {
        var hashCode = new HashCode();
        hashCode.Add(IsVoicingFixed);
        hashCode.Add(IsRootless);
        foreach (var height in Heights)
            hashCode.Add(height);
        return hashCode.ToHashCode();
    }
}
