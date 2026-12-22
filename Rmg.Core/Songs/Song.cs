using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;

namespace Rmg.Core.Songs;

public sealed class Song
{
    public Song(
        double duration,
        Meter meter,
        ImmutableSortedDictionary<int, IInstrumentTrack> trackDefinitions,
        TrackEventStateTimelineMap<StateMap> trackEventStateTimelineMap,
        SongMap? map,
        ImmutableSortedDictionary<int, EventTimeline<RealizedNote>>? notes,
        SongDraws? draws
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(duration);

        Duration = duration;
        Meter = meter;
        TrackDefinitions = trackDefinitions;
        TrackEventStateTimelineMap = trackEventStateTimelineMap;
        Map = map;
        Notes = notes;
        Draws = draws;
    }

    /// <summary>What a generated song drew, or was given in place of drawing; none for a song made otherwise.</summary>
    public SongDraws? Draws { get; }

    /// <summary>What a generated song's edits came to, those not applied and those a rule played otherwise; none for a song made otherwise.</summary>
    public SongEdits? Edits { get; init; }

    /// <summary>What the editor may set a generated song's sections and what each would do there (<see cref="SongOffers" />); none for a song made otherwise.</summary>
    public SongOffers? Offers { get; init; }

    /// <summary>
    ///     Each kind of the song's timeline its lanes' points adjusted, as it would play without them, which the view serves beside
    ///     the value played (<see cref="Composition.LaneViews" />); none for a kind given no points, or a song made otherwise.
    /// </summary>
    public ImmutableDictionary<IStateKind, IStateTimeline> Unadjusted { get; init; } = ImmutableDictionary<IStateKind, IStateTimeline>.Empty;

    /// <summary>
    ///     Every playing track's notes as they were before its parts' lanes' points adjusted them, which the view reads a part's
    ///     lane off as it would play without them (<see cref="Composition.LaneViews" />); none where the song is given no part's
    ///     points, or is made otherwise.
    /// </summary>
    public ImmutableSortedDictionary<int, EventTimeline<RealizedNote>>? UnadjustedNotes { get; init; }

    /// <summary>
    ///     Every playing track's notes, by its number, as the song's generation decided them from its state; none for a
    ///     song made otherwise, which <c>Render</c> decides them for.
    /// </summary>
    public ImmutableSortedDictionary<int, EventTimeline<RealizedNote>>? Notes { get; }

    /// <summary>Where the song's intro, sections and ending are, for a generated song.</summary>
    public SongMap? Map { get; }

    public double Duration { get; }

    /// <summary>The meter the song's bars are in.</summary>
    public Meter Meter { get; }

    /// <summary>The meter the bar at a position is in, as the map has it; the song's where it has none.</summary>
    public Meter MeterAt(double position) => Map?.MeterAt(position) ?? Meter;

    /// <summary>Where a position is in the song's bars, as the map has it; in the song's meter from its start where it has none.</summary>
    public Place PlaceOf(double position)
    {
        if (Map is { } map)
            return map.PlaceOf(position);
        var bar = (int)Math.Floor(position / Meter.BarDuration + 1e-9);
        var beat = Math.Max(0, position - bar * Meter.BarDuration);
        return new Place(bar, bar.Mod(Meter.PatternBarCount), beat, Meter, bar.Mod(Meter.PatternBarCount) * Meter.BarDuration + beat);
    }

    public ImmutableSortedDictionary<int, IInstrumentTrack> TrackDefinitions { get; }

    public TrackEventStateTimelineMap<StateMap> TrackEventStateTimelineMap { get; }
}
