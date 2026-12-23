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
        // then takes, an intro's window's, a hook intro's and the ending's as their sources'; and an appearance with edits of
        // its own where it plays as itself, whose chords decide the slots of a figure no section plays, which only its own
        // notes take, so that an edit of one appearance leaves the others as they were
        var firsts = song.Form.Map.Plays.Where(x => x.IsOwn).DistinctBy(x => song.VariantAt(x.Index)).ToArray();
        SectionSpan[] own = [..firsts.Where(x => song.VariantAt(x.Index).Own is null).Select(x => x.Span)];
        (SectionVariant Variant, SectionSpan Span)[] variants = [..firsts.Where(x => song.VariantAt(x.Index).Own is not null).Select(x => (song.VariantAt(x.Index), x.Span))];
        (SectionVariant Variant, SectionSpan Span)[] varied = [..song.Form.Map.Plays.Where(x => song.VariantAt(x.Index).Own is not null).Select(x => (song.VariantAt(x.Index), x.Span))];
        var edits = new Dictionary<int, EventStateTimelineMap<StateMap>>();
        var asPlanned = new Dictionary<int, EventStateTimelineMap<StateMap>>();
        foreach (var (track, _) in song.Playing.Where(x => x.Value.PlaysChords() && draft.Timeline.TrackTimelineMap.ContainsKey(x.Key)))
        {
            // the notes as they read their state, their own over the track's, its section's arpeggio among it
            TimelineItem<StateMap>[] NotesOf(EventStateTimelineMap<StateMap> of) => [..Realizer.GetNoteStates(of, song.Tracks.Definitions[track], draft.Timeline.CommonStateTimelineMap)];
            var played = draft.Timeline.TrackTimelineMap[track];
            // and the slots decided by the notes the part's planned instrument plays, as a choice point changes its own bars alone
            var planned = draft.AsPlanned(track);
            var notes = NotesOf(planned);
            // each figure's chords over every section the part plays it in as itself, the notes each breaks into as its first
            // broken note's
            Dictionary<ArpeggioPattern, int> SlotsIn(SectionSpan[] spans) =>
                notes.Where(x => spans.Any(span => span.IsWithin(x.Position)) && Arpeggios.Slotted(Arpeggios.PatternOf(x.Value)))
                    .GroupBy(x => Arpeggios.PatternOf(x.Value)).ToDictionary(x => x.Key, figure =>
                    {
                        var sizes = figure.GroupBy(x => ChordOf(x.Position)).Select(x => Arpeggios.NotesOf(x.First().Value)).ToArray();
                        var commonest = sizes.GroupBy(x => x).OrderByDescending(x => x.Count()).ThenByDescending(x => x.Key).First().Key;
                        return Math.Min(sizes.Max(), commonest + 1);
                    });
            var (slots, variantSlots) = (SlotsIn(own), variants.ToDictionary(x => x.Variant, x => SlotsIn([x.Span])));
            if (slots.Count == 0 && variantSlots.Values.All(x => x.Count == 0))
                continue;
            // recorded as an appearance's own where it is its variant (StateTraceEntry.Appearance)
            foreach (var span in own)
                if (notes.Where(x => span.IsWithin(x.Position)).Select(x => Arpeggios.PatternOf(x.Value)).FirstOrDefault(slots.ContainsKey) is var pattern && slots.ContainsKey(pattern))
                    StateTrace.RecordSection(TracePoints.ArpeggioSlots, track, span.SectionId, $"{slots[pattern]}", slots[pattern]);
            foreach (var (variant, span) in variants)
                if (notes.Where(x => span.IsWithin(x.Position)).Select(x => Arpeggios.PatternOf(x.Value)).FirstOrDefault(variantSlots[variant].ContainsKey) is var pattern
                    && variantSlots[variant].TryGetValue(pattern, out var count))
                    using (song.Recording(variant))
                        // a figure the sections play in their slots, as its notes take them (SlotOf)
                        StateTrace.RecordSection(TracePoints.ArpeggioSlots, track, span.SectionId, $"{slots.GetValueOrDefault(pattern, count)}", slots.GetValueOrDefault(pattern, count));

            // the figure's slots on each of its notes, as the song decides them for its part
            bool SlotOf(Dictionary<double, ArpeggioPattern> patterns, double position, out int count)
            {
                count = 0;
                return patterns.TryGetValue(Math.Round(position, 6), out var pattern)
                       && (slots.TryGetValue(pattern, out count)
                           || varied.FirstOrDefault(x => x.Span.IsWithin(position)) is { Span: not null } at && variantSlots[at.Variant].TryGetValue(pattern, out count));
            }

            EventStateTimelineMap<StateMap> Slotted(EventStateTimelineMap<StateMap> of)
            {
                var patterns = NotesOf(of).GroupBy(x => Math.Round(x.Position, 6)).ToDictionary(x => x.Key, x => Arpeggios.PatternOf(x.First().Value));
                return of.WithEvents(EventTimeline.Create(of.EventTimeline.Duration, of.EventTimeline.Select(note =>
                    SlotOf(patterns, note.Position, out var count)
                        ? note.Value.With(CompositionStateKinds.ArpeggioSlots, new LayerValue<int>(StateDepths.Section, count)).ToTimelineItem(note.Position)
                        : note)));
            }
            edits[track] = Slotted(played);
            if (draft.PlannedTracks.ContainsKey(track))
                asPlanned[track] = Slotted(planned);
        }

        return edits.Count == 0 ? draft : draft with
        {
            Timeline = TrackEventStateTimelineMap.Create(draft.Timeline.Duration, draft.Timeline.TrackTimelineMap.SetItems(edits), draft.Timeline.CommonStateTimelineMap),
            PlannedTracks = draft.PlannedTracks.SetItems(asPlanned)
        };
    }
}
