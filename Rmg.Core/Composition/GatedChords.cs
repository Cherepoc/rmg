using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A trance gate's chords (<see cref="StrongEffect.Gate" />): the gated part holding its chords through every section it
///     plays in, each changing on a beat, so that the gate chops one held sound in time rather than the part's own rhythm.
/// </summary>
internal static class GatedChords
{
    private const double Epsilon = 1e-6;

    /// <summary>How loud a held chord struck again at a bar line plays, of its first stroke's velocity.</summary>
    public const double RestrikeVelocity = 0.8;

    /// <summary>
    ///     A part's notes as held chords: for every chord of the song, from the first beat of the bar the part plays at or
    ///     after, every note it plays over the chord as one, the notes it sounds longest there struck as they are on the
    ///     first's beat, at the rank their own rhythm gives the place, but those voiced rootless only where the bass sounds
    ///     from that beat, so that a chord held from before the bass enters keeps its root, and a chord voiced rootless
    ///     alone there played as it is, held until the next chord, the section's end or the
    ///     band's next stop, whichever comes first; a note pushed ahead of a chord,
    ///     as it reaches the chord's beat, the chord's, and a chord the same as the one before it part of it. Stop time's
    ///     notes as they are, its hits, an arpeggio's, a broken chord being a rhythm of its own, which the gate chops as it
    ///     plays, as trance gates a pluck, a build's strokes, which strike it faster and faster (<see cref="Articulations.Tremolo" />), and a solo's, a line of its own. A chord on an instrument that dies away as it rings, a guitar's or a piano's, is
    ///     struck again, softer, on every bar line it holds across, so that the gate has a sound to chop.
    /// </summary>
    /// <param name="changes">Where the chords change, in order.</param>
    /// <param name="cuts">Where the band stops, as at a drop, which a held chord ends by.</param>
    /// <param name="stopTime">
    ///     The spans the band stops in, stop time and the drums' turns of a solo, whose notes stay as they are, the band's
    ///     none in a drums' turn, and which a held chord ends by rather than being held, or pushed on its beat, into.
    /// </param>
    /// <param name="decays">Whether a note's instrument dies away as it rings (<see cref="InstrumentTrait.Decays" />).</param>
    /// <param name="role">The gated part's role, whose chord may leave its root to the bass (<see cref="Realizer.LeavesRoot" />).</param>
    /// <param name="bassSounds">Whether a bass sounds at a position, which a rootless chord leaves its root to (<see cref="CompositionStateKinds.BassSounds" />).</param>
    /// <param name="gates">Whether the part is gated in an appearance, by its place, whose notes alone are held; another's as they are.</param>
    public static EventTimeline<RealizedNote> Hold(
        EventTimeline<RealizedNote> timeline,
        SongMap map,
        IReadOnlyList<double> changes,
        IReadOnlyList<double> cuts,
        IReadOnlyList<(double Start, double End)> stopTime,
        Func<RealizedNote, bool> decays,
        TrackRole role,
        Func<double, bool> bassSounds,
        Func<int, bool> gates
    )
    {
        bool InStopTime(double position) => stopTime.Any(x => Span.Within(position, x.Start, x.End));
        var stops = cuts.Concat(stopTime.Select(x => x.Start)).Order().ToArray();
        double NextStop(double position) => stops.FirstOrDefault(x => x > position + Epsilon, double.PositiveInfinity);

        // every stretch the song plays as a section's, an intro's window as its section's first bars, that the part is gated
        // in; an intro of its own's and the ending's notes, which play no gate, as they are, and those of a stretch it is not
        // gated in, and a broken chord's, a build's strokes and a solo's, which hold no chord
        bool HoldsNoChord(RealizedNote note) => note.State.GetStateValue(CompositionStateKinds.Arpeggio).Value != 0 || note.State.GetStateValue(CompositionStateKinds.LineSolo) != 0
                                                || note.State.GetStateValue(CompositionStateKinds.Articulation).Value.BuildFrom > 0 && note.State.GetStateValue(CompositionStateKinds.Picked) > 0;
        var played = map.Plays.Where(x => !x.IsEnding).ToArray();
        var ungated = played.Where(x => !gates(x.Index)).Select(x => x.Span).ToArray();
        var held = timeline.Where(x => InStopTime(x.Position) || HoldsNoChord(x.Value) || x.Position < played[0].Span.Start - Epsilon || x.Position >= map.Sections[^1].End - Epsilon
                                       || ungated.Any(s => s.IsWithin(x.Position))).ToList();
        foreach (var section in played.Where(x => gates(x.Index)).Select(x => x.Span))
        {
            var bar = section.Meter.BarDuration;
            // the next beat of the bar at or after a position
            double Beat(double position)
            {
                var start = section.BarAt(position).Start;
                return section.Meter.Pulses.Select(x => start + x).Append(start + bar).First(x => x >= position - Epsilon);
            }

            // the section's chords, each from its beat, and the notes played over each
            var starts = changes.Where(x => x > section.Start + Epsilon && x < section.End - Epsilon).Select(Beat).Prepend(section.Start).Distinct().ToArray();
            var chords = new List<(double Start, double End, RealizedNote Note)>();
            // over a chord, the notes before a stop apart from those after it
            foreach (var group in timeline
                         .Where(x => section.IsWithin(x.Position) && !InStopTime(x.Position) && !HoldsNoChord(x.Value))
                         .Select(x => (Beat: Beat(x.Position), x.Value, Stop: NextStop(x.Position), x.Position))
                         .Where(x => x.Beat < Math.Min(section.End, x.Stop) - Epsilon)
                         .GroupBy(x => (Chord: starts.Last(s => s <= x.Beat + Epsilon), x.Stop)))
            {
                var start = group.First().Beat;
                // the notes it sounds longest over it, their chord with them, a stab pushed ahead of it or a passing note left
                // out, as they are, their velocity and their state from the same note; a chord leaving its root to the bass
                // only where the bass sounds from its start, so that a shorter voicing keeping its root may be held over the
                // one sounded longest, and where every one leaves it and the bass is silent there, the notes as they are, not
                // held from before the bass
                var voicings = group.GroupBy(x => string.Join(",", x.Value.Pitches)).ToArray();
                var holding = voicings.Where(x => !Realizer.LeavesRoot(role, x.First().Value.State) || bassSounds(start)).ToArray();
                if (holding.Length == 0)
                {
                    held.AddRange(group.Select(x => x.Value.ToTimelineItem(x.Position)));
                    continue;
                }

                var longest = holding.MaxBy(x => x.Sum(y => y.Value.Duration))!.First().Value;
                var end = Math.Min(Math.Min(starts.FirstOrDefault(s => s > group.Key.Chord + Epsilon, section.End), section.End), group.Key.Stop);
                if (chords.Count > 0 && chords[^1].Note.Pitches.SequenceEqual(longest.Pitches) && Math.Abs(chords[^1].End - start) < Epsilon)
                    chords[^1] = chords[^1] with { End = end };
                else
                    chords.Add((start, end, longest));
            }

            foreach (var (start, end, note) in chords)
                held.AddRange(Strokes(note, start, end, decays(note), section.Bars.Select(x => x.Start), map));
        }

        return EventTimeline.Create(timeline.Duration, held.OrderBy(x => x.Position));
    }

    /// <summary>
    ///     A held chord's strokes from where it starts to where it ends: struck again, softer, on every bar line it holds
    ///     across, where it dies away, each stroke at the rank its own rhythm gives its place in its bar's own meter
    ///     (<see cref="BeatAccent.RestrikeAt(RealizedNote, Meter, double)" />); one stroke held where it sustains.
    /// </summary>
    /// <param name="barLines">Where the bars it may hold across start.</param>
    public static IEnumerable<TimelineItem<RealizedNote>> Strokes(RealizedNote note, double start, double end, bool decays, IEnumerable<double> barLines, SongMap map)
    {
        var strokes = decays ? barLines.Where(x => x > start + Epsilon && x < end - Epsilon).Prepend(start).ToArray() : [start];
        return strokes.Select((x, i) =>
        {
            var struck = BeatAccent.RestrikeAt(note with { Duration = (i + 1 < strokes.Length ? strokes[i + 1] : end) - x }, map.PlaceOf(x).Meter, map.PlaceOf(x).Beat);
            return struck.WithVelocity(i == 0 ? struck.Velocity : Render.ScaleLoudness(struck.Velocity, RestrikeVelocity)).ToTimelineItem(x);
        });
    }
}
