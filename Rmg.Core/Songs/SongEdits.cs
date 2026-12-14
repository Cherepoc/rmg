using System.Collections.Immutable;

namespace Rmg.Core.Songs;

/// <summary>
///     What a song's edits came to, beside the song they made: each edit the song could not apply, and each value given
///     that a rule of the song played otherwise, each with its reason, so that whoever edited it is told.
/// </summary>
public sealed record SongEdits(ImmutableArray<NotApplied> NotApplied, ImmutableArray<Overridden> Overridden)
{
    /// <summary>Every edit applied as given.</summary>
    public static SongEdits None { get; } = new([], []);
}

/// <summary>An edit the song could not apply, by what it edits (such as <c>form</c>), and why.</summary>
public sealed record NotApplied(string Edit, string Reason);

/// <summary>A value given that a rule of the song played otherwise, by what it gives (such as <c>lastRepeat</c>), and the rule.</summary>
public sealed record Overridden(string What, string Rule);
