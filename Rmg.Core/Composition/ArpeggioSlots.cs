using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A section's slots of a part breaking its chords: how many notes a pass of its pattern plays over each chord, the
///     same over every chord of the section, as a guitarist's picking pattern keeps to its strings and a pianist's to its
///     hand rather than to the chord's notes, so that a pattern of 8 is 4+4 over a triad as over a seventh chord. The most
///     notes a chord of the section breaks into, but no more than one past the size most of its chords have, so that a
///     single ninth chord does not stretch the rest: a chord of fewer plays its notes on up its octaves into the slots, a
///     triad's 1-3-5-8, and one of more leaves its top out (<see cref="Arpeggios.Ladder" />). Only a pattern whose pass is as
///     long as its chord has notes and plays over them alone (<see cref="Arpeggios.Slotted" />); an Alberti's, the pairs'
///     and the roll's are the same over every chord already, and a montuno and a thumb keep to the beat. A stage before the broken pulse, which lays its passes by the slots (<see cref="SongStages" />).
/// </summary>
internal static class ArpeggioSlots
{
    internal static SongDraft Apply(SongDecisions song, SongDraft draft)
    {
        var changes = draft.Timeline.CommonStateTimelineMap.GetStateTimeline(StateKinds.ChordChange).Select(x => x.Position).ToArray();
        int ChordOf(double position) => changes.Count(x => x <= position + 1e-9);
        // the sections as the song plays them, each decided where it plays as itself and kept wherever it plays, an intro's
        // window, a hook intro and the ending as their sources
        var plays = song.Form.Map.Plays.ToArray();
        var edits = new Dictionary<int, Func<EventTimeline<StateMap>, EventTimeline<StateMap>>>();
        foreach (var (track, _) in song.Playing.Where(x => x.Value.PlaysChords() && draft.Timeline.TrackTimelineMap.ContainsKey(x.Key)))
        {
            // the notes as they read their state, their own over the track's, its section's arpeggio among it
            var notes = Realizer.GetNoteStates(draft.Timeline.TrackTimelineMap[track], song.Tracks.Definitions[track], draft.Timeline.CommonStateTimelineMap).ToArray();
            var slots = new Dictionary<int, int>();
            foreach (var span in plays.Where(x => x.IsOwn && !x.IsEnding).Select(x => x.Span).DistinctBy(x => x.SectionId))
            {
                // each chord's notes as it breaks them, its first broken note's
                var sizes = notes.Where(x => Span.Within(x.Position, span.Start, span.End) && Arpeggios.Slotted(PatternOf(x.Value)))
                    .GroupBy(x => ChordOf(x.Position)).Select(x => Arpeggios.NotesOf(x.First().Value)).ToArray();
                if (sizes.Length == 0)
                    continue;
                var commonest = sizes.GroupBy(x => x).OrderByDescending(x => x.Count()).ThenByDescending(x => x.Key).First().Key;
                slots[span.SectionId] = Math.Min(sizes.Max(), commonest + 1);
                StateTrace.RecordSection(TracePoints.ArpeggioSlots, track, span.SectionId, $"{slots[span.SectionId]}", slots[span.SectionId]);
            }

            if (slots.Count == 0)
                continue;
            // the section's slots on each of its notes, as the section decides them for its part
            edits[track] = timeline => EventTimeline.Create(timeline.Duration, timeline.Select(note =>
                plays.Where(x => Span.Within(note.Position, x.Span.Start, x.Span.End)).Select(x => (int?)x.Source.SectionId).FirstOrDefault() is { } id && slots.TryGetValue(id, out var count)
                    ? note.Value.With(CompositionStateKinds.ArpeggioSlots, new LayerValue<int>(StateDepths.Section, count)).ToTimelineItem(note.Position)
                    : note));
        }

        return edits.Count == 0 ? draft : draft with { Timeline = draft.Timeline.MapTrackEvents(edits) };
    }

    private static ArpeggioPattern PatternOf(StateMap note) => (ArpeggioPattern)note.GetStateValue(CompositionStateKinds.Arpeggio).Value;
}
