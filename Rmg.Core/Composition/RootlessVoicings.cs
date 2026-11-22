using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     Where a bass sounds, which a rootless chord leaves its root to (<see cref="ChordVoicing" />): from each of its own
///     notes' start to its end as the realizer plays it (<see cref="Realizer.BassSounding" />), struck again through a
///     change it plays on over, an inner line's step among them, a note of another part's line it plays left out; but not
///     where the kick takes it out with it (<see cref="SongStages.BassKickOuts" />), nor where the form stops or cuts it, a
///     note starting in either taken out and one sounding into it ending there. The song's state
///     (<see cref="CompositionStateKinds.BassSounds" />), which the chords part reads at each of its notes as it voices its
///     chord. Its last stage before the notes, after every one that adds or takes out the bass's notes, a section it sits
///     out, a drum solo's, a filtered drop's among them; it draws nothing.
/// </summary>
internal static class RootlessVoicings
{
    internal static SongDraft Apply(SongDecisions song, SongDraft draft)
    {
        var common = draft.Timeline.CommonStateTimelineMap;
        var duration = common.Duration;
        var render = common.OfScope(StateScope.Render);
        var changes = render.GetStateTimeline(StateKinds.ChordChange).Select(x => x.Position).ToImmutableArray();
        double BarAt(double position) => song.Form.Map.MeterAt(position).BarDuration;
        var kickedOut = SongStages.BassKickOuts(song, draft);
        var sounding = new List<(double From, double To)>();
        foreach (var (track, _) in song.Roles.Where(x => x.Value == TrackRole.Bass))
        {
            if (draft.Timeline.TrackTimelineMap.GetValueOrDefault(track) is not { EventTimeline.Count: > 0 } map)
                continue;
            var cuts = song.Form.Edits.CutsOf(track).Order().ToArray();
            ImmutableArray<(double From, double To)> silent = [..kickedOut, ..song.Form.Edits.StopsOf(track)];
            foreach (var (from, to) in Realizer.BassSounding(map, song.Tracks.Definitions[track], render, changes, BarAt))
                sounding.AddRange(Without((from, cuts.FirstOrDefault(x => x > from + 1e-9 && x < to - 1e-9, to)), silent));
        }

        // the spans joined, 1 over each and 0 between them
        var joined = new List<(double From, double To)>();
        foreach (var (from, to) in sounding.Where(x => x.To > x.From + 1e-9).OrderBy(x => x.From))
            if (joined.Count > 0 && from <= joined[^1].To + 1e-9)
                joined[^1] = (joined[^1].From, Math.Max(joined[^1].To, to));
            else
                joined.Add((from, to));
        var items = joined.SelectMany(x => new[] { 1.ToTimelineItem(x.From), 0.ToTimelineItem(x.To) }).Where(x => x.Position < duration - 1e-9).ToList();
        if (items.Count == 0 || items[0].Position > 1e-9)
            items.Insert(0, 0.ToTimelineItem(0));

        return draft with
        {
            Timeline = draft.Timeline.MergeStateTimelineMap(StateTimelineMap.Create(duration,
                [StateTimeline.Create(duration, CompositionStateKinds.BassSounds, items.Where(x => x.Position < duration - 1e-9)).WithLayer("Rootless voicings")]))
        };
    }

    /// <summary>
    ///     A note's span as the spans given leave it, as the kick-out and the form's stops take notes out: none where it starts
    ///     in one, which takes the note out, and ending where the first after its start begins, as a note sounding into one
    ///     ends there.
    /// </summary>
    private static IEnumerable<(double From, double To)> Without((double From, double To) span, ImmutableArray<(double From, double To)> taken)
    {
        if (taken.Any(x => Span.Within(span.From, x.From, x.To)))
            yield break;
        var to = taken.Where(x => x.From > span.From + 1e-9).Select(x => x.From).Append(span.To).Min();
        if (to > span.From + 1e-9)
            yield return (span.From, to);
    }
}
