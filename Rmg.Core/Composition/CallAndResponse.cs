using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     Call and response, as a blues, soul, funk, country or Latin band answers its singer: in a verse whose phrases split in
///     two, the melody sings every phrase's first half, its last note there held to the half rather than cut, and rests in
///     the second but for its walk into the next section, where the riff answers it, or the counter-melody where no riff
///     plays, playing nothing in the first; a phrase that no part answers is left whole. A section's decision, the same wherever it
///     plays but in an appearance with edits of its own, by a genre's chance, the songs' own seldom and never in the plainest. A stage of the song after its lines are
///     placed (<see cref="SongStages" />).
/// </summary>
internal static class CallAndResponse
{
    /// <summary>The chance a verse calls and is answered, by the melody facet: never in the plainest songs, seldom in the others.</summary>
    public static ByConvention Chance { get; } = new(0, 0.05, 0.05);

    internal static SongDraft Apply(SongDecisions song, SongDraft draft)
    {
        var calling = song.Variants.ToDictionary(variant => variant, variant =>
        {
            var id = variant.Id;
            var calls = song.Stream(SongStream.CallAndResponse, variant).TestProbability(Chance.At(song.SectionOf(variant).Facets[Facet.Melody], song.Genre.Chance(GenreChoices.CallAndResponse, "sections")))
                        && song.Structure.Roles[id] == SectionRole.Verse && song.SectionMeters[id].PhraseBars % 2 == 0;
            // recorded as an appearance's own where it is its variant (StateTraceEntry.Appearance)
            using (song.Recording(variant))
                StateTrace.RecordSection(TracePoints.CallAndResponse, SectionGenerator.SectionTrace, id, $"{calls}", calls);
            return calls;
        });
        // the parts that may answer, the riff before the counter-melody, by their tracks, but a part doubling another's line
        // in a stretch, as the doubling planned it, no answer of its own there
        int[] answerers = [..new[] { TrackRole.Riff, TrackRole.CounterMelody }.Where(song.Playing.Values.Contains).Select(x => song.Track(x).Key)];
        var doubles = draft.Doublings.Select(x => (Track: song.Track(x.Target).Key, x.Span)).ToHashSet();
        // its line, a walk into the next section none
        bool Plays(int track, double from, double to) =>
            draft.Timeline.TrackTimelineMap.TryGetValue(track, out var timeline)
            && timeline.EventTimeline.Any(x => x.Value.GetStateValue(CompositionStateKinds.Walk) == 0 && x.IsWithin(from, to));
        var melodyTrack = song.Track(TrackRole.Melody).Key;
        // every calling appearance's phrases, each split at its half, but in a solo, and answered by the first part that
        // plays its line in its second half, doubling none there; a phrase none answers, or whose melody does not call, left
        // whole, as the melody cut there would leave a gap
        var holds = draft.Holds(song);
        // every stretch the song plays as a section, an intro's window as its section's first bars
        var halves = song.Form.Map.Plays.Where(x => !x.IsEnding && calling[song.VariantAt(x.Index)]).Select(x => x.Span).Where(x => !holds.Meets(Hold.Solo, x.Start, x.End))
            .SelectMany(span => span.Phrases.Select(p => (Span: span, p.Start, Half: p.Start + span.Meter.PhraseBars / 2 * span.Meter.BarDuration, p.End)))
            .Select(x => (x.Start, x.Half, x.End, Answerer: answerers.Where(track => !doubles.Contains((track, x.Span)) && Plays(track, x.Half, x.End)).Select(track => (int?)track).FirstOrDefault()))
            .Where(x => x.Answerer is not null && Plays(melodyTrack, x.Start, x.Half))
            .ToArray();
        if (halves.Length == 0)
            return draft;

        // a part's notes left out where it rests, a part doubling it resting with it as its copy is made after
        // (SongStages.DoubledLines)
        var edits = new Dictionary<int, Func<EventTimeline<StateMap>, EventTimeline<StateMap>>>();
        // the melody's first half, its last note held to the half, and its walk into the next section
        var melody = draft.Timeline.TrackTimelineMap[melodyTrack].EventTimeline;
        var held = melody.Where(x => halves.FirstOrDefault(h => x.IsWithin(h.Start, h.Half)) is { End: > 0 } phrase
                                     && !melody.Any(n => n.Position > x.Position + 1e-9 && n.IsWithin(phrase.Start, phrase.Half)))
            .ToDictionary(x => Math.Round(x.Position, 6), x => halves.First(h => x.IsWithin(h.Start, h.Half)).Half - x.Position);
        TimelineItem<StateMap> Held(TimelineItem<StateMap> note) =>
            held.TryGetValue(Math.Round(note.Position, 6), out var length) ? note.Value.With(StateKinds.HeldDuration, length).ToTimelineItem(note.Position) : note;
        edits[melodyTrack] = notes => EventTimeline.Create(notes.Duration, notes
            .Where(x => x.Value.GetStateValue(CompositionStateKinds.Walk) != 0 || !halves.Any(h => x.IsWithin(h.Half, h.End)))
            .Select(Held));
        // the answer, its second half, the answering part resting in the first
        foreach (var answering in halves.Select(x => x.Answerer!.Value).Distinct())
            edits[answering] = notes => EventTimeline.Create(notes.Duration, notes.Where(x => !halves.Any(h => h.Answerer == answering && Span.Within(x.Position, h.Start, h.Half))));
        // the halves handed on, which the stages after keep out of: stop time out of the answer, the solo part's answers too
        ImmutableArray<HeldSpan> calls = [..halves.SelectMany(x => new[] { new HeldSpan(Hold.Call, x.Start, x.Half, melodyTrack), new HeldSpan(Hold.Answer, x.Half, x.End, x.Answerer) })];
        return draft with { Timeline = draft.Timeline.MapTrackEvents(edits), Held = [..draft.Held, ..calls] };
    }
}
