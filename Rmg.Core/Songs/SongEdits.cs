using System.Collections.Immutable;
using System.Text.Json.Serialization;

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
public sealed record NotApplied(string Edit, string Reason)
{
    /// <summary>The section a take or a set addresses, by its key (<see cref="SongStructure.KeyOf" />); none for an edit of the song's or a part's take across the song.</summary>
    public long? Section { get; init; }

    /// <summary>The choice a set gives, by its name; none for another edit.</summary>
    public string? Choice { get; init; }

    /// <summary>The part a take addresses, by its name as the view gives it (<c>bass</c>, <c>counterMelody</c>); none for a section's every draw or another edit.</summary>
    public string? Part { get; init; }

    /// <summary>The concern a take addresses, by its name (<c>chords</c>, <c>plays</c>); none for a take of every draw or another edit (<see cref="Composition.Take.Concern" />).</summary>
    public string? Concern { get; init; }

    /// <summary>Whether a take addresses the fill into its section (<see cref="Composition.Take.Fill" />); none for another take or edit.</summary>
    public bool? Fill { get; init; }

    /// <summary>The bar pattern a take addresses, by its letter from 0; none for a take of every draw of its part or another edit.</summary>
    public int? Letter { get; init; }

    /// <summary>The one appearance a take or a set addresses (<see cref="Composition.Take.Appearance" />); none for every appearance or another edit.</summary>
    public Composition.Appearance? Appearance { get; init; }

    /// <summary>
    ///     How many of a lane's point list's points play nowhere, left out in every appearance that plays the list, all of them
    ///     where it plays on no note, and 0 where each plays in one of them at least; none for another edit.
    /// </summary>
    public int? Points { get; init; }

    /// <summary>Where a lane's point list's points are left out, each reason with its appearance and its points (<see cref="LeftPoints" />); left out for another edit.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ImmutableArray<LeftPoints>? At { get; init; }

    /// <summary>The bracket a lane's point list addresses, <c>intro</c> or <c>ending</c>, in place of a section (<see cref="Composition.Set.Bracket" />); none for another edit.</summary>
    public string? Bracket { get; init; }
}

/// <summary>
///     A value given that a rule of the song played otherwise, by what it gives (such as <c>lastRepeat</c> or <c>set</c>), and the
///     rule; or, as a <c>note</c>, a value set that plays as set and something more, such as a length a deceptive cadence plays
///     once more.
/// </summary>
public sealed record Overridden(string What, string Rule)
{
    /// <summary>The section a set addresses, by its key (<see cref="SongStructure.KeyOf" />); none for a value of the song's.</summary>
    public long? Section { get; init; }

    /// <summary>The choice a set gives, by its name; none for another value.</summary>
    public string? Choice { get; init; }

    /// <summary>The option a set gives its value at, a setting's or a switch's, such as the part a set plays or rests; none for another set or value.</summary>
    public string? Option { get; init; }

    /// <summary>The one appearance a set gives the value in (<see cref="Composition.Set.Appearance" />); none for every appearance or another value.</summary>
    public Composition.Appearance? Appearance { get; init; }

    /// <summary>The appearance and the points a note of a lane's point list is of; left out for another value.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PointsAt? At { get; init; }
}

/// <summary>A point's place in its appearance, as its list writes it: its bar from 1 and its beat from 1, in quarters.</summary>
public sealed record PointPlace(int Bar, double Beat);

/// <summary>
///     Why points of a lane's list are left out at one place: its appearance, by its place among the view's, none for a bracket;
///     and the points, none for the whole list.
/// </summary>
public sealed record LeftPoints(string Reason, int? Appearance, ImmutableArray<PointPlace>? Points);

/// <summary>Points of a lane's list at one appearance, by its place among the view's.</summary>
public sealed record PointsAt(int Appearance, ImmutableArray<PointPlace> Points);
