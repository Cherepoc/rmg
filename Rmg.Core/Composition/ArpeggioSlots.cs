using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A part's slots of a figure it breaks its chords in: how many notes a pass of its pattern plays over each chord, the
///     same over every chord the part plays the figure over through the song, as a guitarist's picking pattern keeps to
///     its strings and a pianist's to its hand rather than to the chord's notes, so that a pattern of 8 is 4+4 over a
///     triad as over a seventh chord, and a figure of the song's vocabulary sounds the same in its verse as in its chorus.
///     The most notes a chord of the figure breaks into, but no more than one past the size most of them have, so that a
///     single ninth chord does not stretch the rest: a chord of fewer plays its notes on up its octaves into the slots, a
///     triad's 1-3-5-8, and one of more leaves its top out (<see cref="Arpeggios.Ladder" />). Only a pattern whose pass is
///     as long as its chord has notes and plays over them alone (<see cref="Arpeggios.Slotted" />); an Alberti's, the
///     pairs' and the roll's are the same over every chord already, and a montuno and a thumb keep to the beat. A part's
///     figure is its pattern, which its vocabulary holds once (<see cref="Arpeggios.DrawVocabulary" />). A stage before the
///     broken pulse, which lays its passes by the slots (<see cref="SongStages" />).
/// </summary>
internal static class ArpeggioSlots
{
    internal static SongDraft Apply(SongDecisions song, SongDraft draft)
    {
        var changes = draft.Timeline.CommonStateTimelineMap.GetStateTimeline(StateKinds.ChordChange).Select(x => x.Position).ToArray();
        int ChordOf(double position) => changes.Count(x => x <= position + 1e-9);
        // the sections where they play as themselves, whose chords decide a figure's slots, which every note of the figure
        // then takes, an intro's window's, a hook intro's and the ending's as their sources'
        var own = song.Form.Map.Plays.Where(x => x.IsOwn && !x.IsEnding).Select(x => x.Span).DistinctBy(x => x.SectionId).ToArray();
        var edits = new Dictionary<int, Func<EventTimeline<StateMap>, EventTimeline<StateMap>>>();
        foreach (var (track, _) in song.Playing.Where(x => x.Value.PlaysChords() && draft.Timeline.TrackTimelineMap.ContainsKey(x.Key)))
        {
            // the notes as they read their state, their own over the track's, its section's arpeggio among it, and each one's
            // pattern by its place
            var notes = Realizer.GetNoteStates(draft.Timeline.TrackTimelineMap[track], song.Tracks.Definitions[track], draft.Timeline.CommonStateTimelineMap).ToArray();
            var patterns = notes.GroupBy(x => Math.Round(x.Position, 6)).ToDictionary(x => x.Key, x => PatternOf(x.First().Value));
            // each figure's chords over every section the part plays it in as itself, the notes each breaks into as its first
            // broken note's
            var slots = notes.Where(x => own.Any(span => Span.Within(x.Position, span.Start, span.End)) && Arpeggios.Slotted(PatternOf(x.Value)))
                .GroupBy(x => PatternOf(x.Value)).ToDictionary(x => x.Key, figure =>
                {
                    var sizes = figure.GroupBy(x => ChordOf(x.Position)).Select(x => Arpeggios.NotesOf(x.First().Value)).ToArray();
                    var commonest = sizes.GroupBy(x => x).OrderByDescending(x => x.Count()).ThenByDescending(x => x.Key).First().Key;
                    return Math.Min(sizes.Max(), commonest + 1);
                });
            if (slots.Count == 0)
                continue;
            foreach (var span in own)
                if (notes.Where(x => Span.Within(x.Position, span.Start, span.End)).Select(x => PatternOf(x.Value)).FirstOrDefault(slots.ContainsKey) is var pattern && slots.ContainsKey(pattern))
                    StateTrace.RecordSection(TracePoints.ArpeggioSlots, track, span.SectionId, $"{slots[pattern]}", slots[pattern]);

            // the figure's slots on each of its notes, as the song decides them for its part
            edits[track] = timeline => EventTimeline.Create(timeline.Duration, timeline.Select(note =>
                patterns.TryGetValue(Math.Round(note.Position, 6), out var pattern) && slots.TryGetValue(pattern, out var count)
                    ? note.Value.With(CompositionStateKinds.ArpeggioSlots, new LayerValue<int>(StateDepths.Section, count)).ToTimelineItem(note.Position)
                    : note));
        }

        return edits.Count == 0 ? draft : draft with { Timeline = draft.Timeline.MapTrackEvents(edits) };
    }

    private static ArpeggioPattern PatternOf(StateMap note) => (ArpeggioPattern)note.GetStateValue(CompositionStateKinds.Arpeggio).Value;
}
