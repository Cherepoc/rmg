using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>How far each part plays off the beat, a stage of the song after it is put together (<see cref="SongStages" />).</summary>
internal static class Pocket
{
    /// <summary>
    ///     How far each part plays off the beat, in seconds at its middle, late above 0, as a band's pocket, alike at every
    ///     tempo: the backbeat a little behind, the time a hair ahead, the bass a touch ahead, a lead laid back; a rule a role,
    ///     never a jitter.
    /// </summary>
    public static double OffsetOf(TrackRole role, DrumRole? drum) => (role, drum) switch
    {
        (TrackRole.Drum, DrumRole.Backbeat) => 0.01,
        (TrackRole.Drum, DrumRole.Time) => -0.0025,
        (TrackRole.Drum, _) => 0,
        (TrackRole.Bass, _) => -0.005,
        (TrackRole.Melody or TrackRole.Solo, _) => 0.0075,
        (TrackRole.CounterMelody, _) => 0.005,
        _ => 0
    };

    /// <summary>How much of its offsets a song plays by its feel facet: none in the plainest, which keep to the click, more in the wildest.</summary>
    public static ByConvention Amount { get; } = new(0, 1, 1.5);

    /// <summary>
    ///     How far a genre laying back moves the late offsets at its most, as a factor: four times, as a laid-back band's
    ///     backbeat and lead sit far behind (<see cref="Factor" />).
    /// </summary>
    public const double GenreReach = 4;

    /// <summary>
    ///     How far a genre rushing moves the late offsets at its least, as a factor below 0: as far ahead of the beat as the
    ///     roles' own are behind it, a punk or a bluegrass band on top of the beat (<see cref="Factor" />).
    /// </summary>
    public const double RushReach = 1;

    /// <summary>
    ///     The factor a genre's pocket plays its late offsets by, from its shift, -1 to 1 (<see cref="GenreChoices.Pocket" />):
    ///     above the middle laid back, <see cref="GenreReach" /> to the power of the shift, as a lean of a value is a ratio,
    ///     each step as far again behind; below it rushing, linear from the roles' own at the middle through 0, tight on the
    ///     grid, at a quarter of the way, to <see cref="RushReach" /> ahead at the bottom, as a factor crossing 0 has no ratio
    ///     to lean by.
    /// </summary>
    public static double Factor(double shift) => shift >= 0 ? Math.Pow(GenreReach, shift) : 1 + (1 + RushReach) * shift;

    /// <summary>Whether a note at a position is one of the band's hits, stop time's, an ensemble hit's or the final chord's, which the band strikes together on the beat.</summary>
    internal static bool Anchored(Holds holds, double position) => holds.At(Hold.Stop | Hold.Final, position);

    /// <summary>
    ///     Every note played off the beat as its part's role has it (<see cref="OffsetOf" />), as much as the song's feel
    ///     facet plays it and a genre's pocket moves it, laid back, tight or rushing (<see cref="Factor" />); but stop time and its ensemble hits, the band
    ///     striking together, and a bass on the kick's figure in the kick's place.
    /// </summary>
    internal static SongDraft Apply(SongDecisions song, SongDraft draft)
    {
        var amount = Amount.At(song.Facets[Facet.Feel]);
        if (amount == 0)
            return draft;
        var reach = Factor(song.Genre.Shift(GenreChoices.Pocket, "laidBack"));
        // the late offsets by it, laid back or rushing ahead; the early ones, the bass's and the time's, as far as it tightens
        // them, as a laid-back band lays its backbeat back and never rushes its bass for it, and a rushing band's stay ahead
        double Played(double offset) => amount * offset * (offset > 0 ? reach : Math.Min(Math.Abs(reach), 1));
        var notes = SongStages.NotesOf(draft);
        var tempo = draft.Timeline.CommonStateTimelineMap.GetStateTimeline(StateKinds.Tempo);
        var result = notes.ToBuilder();
        // but stop time's hits, the ensemble hits and the ending's final chord, the band striking together
        var holds = draft.Holds(song);
        foreach (var (track, timeline) in notes)
        {
            // a drum by its role in the song's groove, whatever a section makes of it
            var definition = song.Tracks.Definitions[track];
            var offset = Played(OffsetOf(definition.Role, definition.Role == TrackRole.Drum ? DrumRoles.Of(definition.StateMap) : null));
            // but a bass playing the kick's figure, note for note with it, in the kick's place
            var onKick = Played(OffsetOf(TrackRole.Drum, DrumRole.Ground));
            bool WithKick(double position) => definition.Role == TrackRole.Bass && song.Form.Map.PlayingAt(position) is { Index: var index }
                                              && draft.FiguresAt(song, index).GetValueOrDefault(FigurePlayer.Bass) is { } figure
                                              && Figures.Of(FigurePlayer.Bass, figure)?.Follows == FigurePlayer.Ground;
            // a drum in a fill or a drum solo, a run round the kit, all on the kick's time, so that its strokes keep together
            bool Runs(double position) => definition.Role == TrackRole.Drum && holds.At(Hold.Fill | Hold.DrumSolo, position, track);
            // and a note doubling another part's line in that part's place, so that the two play it together
            double OffsetOfNote(RealizedNote note, double position) =>
                note.State.GetStateValue(CompositionStateKinds.Doubled) is var source and > 0 ? Played(OffsetOf((TrackRole)(source - 1), null))
                : WithKick(position) || Runs(position) ? onKick
                : offset;
            // in beats at the tempo where the note plays
            double Beats(RealizedNote note, double position) => Anchored(holds, position) ? 0 : OffsetOfNote(note, position) * Meter.BeatsPerSecond(tempo.GetEffectiveValueAt(position));
            result[track] = EventTimeline.Create(timeline.Duration, timeline.Select(note => Beats(note.Value, note.Position) is var beats && beats == 0
                ? note
                : (note.Value with { State = note.Value.State.With(CompositionStateKinds.TimingOffset, beats) }).ToTimelineItem(note.Position)));
        }

        return draft with { Notes = result.ToImmutable() };
    }
}
