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
///     plays but in an appearance with edits of its own, by a genre's chance, the songs' own seldom and never in the plainest, a
///     verse's by convention and any section's whose phrases split in two as the editor sets it (<see cref="SongSets.CallAndResponse" />).
///     A stage of the song after its lines are placed (<see cref="SongStages" />).
/// </summary>
internal static class CallAndResponse
{
    /// <summary>The chance a verse calls and is answered, by the melody facet: never in the plainest songs, seldom in the others.</summary>
    public static ByConvention Chance { get; } = new(0, 0.05, 0.05);

    internal static SongDraft Apply(SongDecisions song, SongDraft draft)
    {
        // the parts that may answer, the riff before the counter-melody, by their tracks, but a part doubling another's line
        // in a stretch, as the doubling planned it, no answer of its own there
        int[] answerers = [..new[] { TrackRole.Riff, TrackRole.CounterMelody }.Where(song.Playing.Values.Contains).Select(x => song.Track(x).Key)];
        var doubles = draft.Doublings.Select(x => (Track: song.Track(x.Target).Key, x.Span)).ToHashSet();
        // its line, a walk into the next section none
        bool Plays(int track, double from, double to) =>
            draft.Timeline.TrackTimelineMap.TryGetValue(track, out var timeline)
            && timeline.EventTimeline.Any(x => x.Value.GetStateValue(CompositionStateKinds.Walk) == 0 && x.IsWithin(from, to));
        var melodyTrack = song.Track(TrackRole.Melody).Key;
        var holds = draft.Holds(song);
        // a stretch's phrases, each split at its half, answered by the first part that plays its line in its second half,
        // doubling none there; a phrase none answers, or whose melody does not call, left whole, as the melody cut there would
        // leave a gap
        (double Start, double Half, double End, int? Answerer)[] Answered(SectionSpan span) =>
        [
            ..span.Phrases.Select(p => (p.Start, Half: p.Start + span.Meter.PhraseBars / 2 * span.Meter.BarDuration, p.End))
                .Select(x => (x.Start, x.Half, x.End, Answerer: answerers.Where(track => !doubles.Contains((track, span)) && Plays(track, x.Half, x.End)).Select(track => (int?)track).FirstOrDefault()))
                .Where(x => x.Answerer is not null && Plays(melodyTrack, x.Start, x.Half))
        ];
        // why an appearance's stretch plays no call: a solo, or no phrase answered
        StageRule? Kept(SectionSpan span) => holds.Meets(Hold.Solo, span.Start, span.End) ? StageRule.Excludes : Answered(span).Length == 0 ? StageRule.Absent : null;
        // and an appearance's, where every stretch it plays as keeps it, its own's rule
        var plays = song.Form.Map.Plays.Where(x => !x.IsEnding).ToLookup(x => song.VariantAt(x.Index));
        StageRule? KeptIn(IGrouping<int, Play> stretches) => stretches.All(x => Kept(x.Span) is not null) ? Kept(stretches.OrderBy(x => x.IsOwn ? 0 : 1).First().Span) : null;
        var decided = new Dictionary<SectionVariant, HeldDevice>();
        var calling = song.Variants.ToDictionary(variant => variant, variant =>
        {
            var id = variant.Id;
            // a verse's by convention, any section's set
            var drawn = song.Stream(SongStream.CallAndResponse, variant).TestProbability(Chance.At(song.SectionOf(variant).Facets[Facet.Melody], song.Genre.Chance(GenreChoices.CallAndResponse, "sections")))
                        && song.Structure.Roles[id] == SectionRole.Verse;
            // phrases of an even number of bars, whose halves answer each other
            var split = song.SectionMeters[id].PhraseBars % 2 == 0;
            var sets = song.SetsOf(variant);
            var calls = (sets.Of(SongSets.CallAndResponse, song.KeyOf(id), "calls") is { } set ? set.Value == 1 : drawn) && split;
            // recorded as an appearance's own where it is its variant (StateTraceEntry.Appearance), what it drew and played as the
            // editor sets it, none where its phrases have no halves, where a solo plays every appearance of it or no phrase of it
            // is answered, an appearance's own told where others play it
            using (song.Recording(variant))
            {
                StateTrace.RecordSection(TracePoints.CallAndResponse, SectionGenerator.SectionTrace, id, $"{calls}", calls);
                var value = sets.Switch(SongSets.CallAndResponse, "calls", id, song.KeyOf(id), null, drawn, (on, _) =>
                    !on ? (false, null)
                    : !split ? (false, StageRule.Requires)
                    : plays[variant].Select(x => Kept(x.Span)).ToArray() is { Length: > 0 } kept && kept.All(x => x is not null)
                        ? (false, kept.All(x => x == StageRule.Excludes) ? StageRule.Excludes : StageRule.Absent)
                        : (true, null));
                decided[variant] = new HeldDevice(value, value.Used.Value == 1
                    ? plays[variant].GroupBy(x => x.Index).Select(x => (x.Key, Rule: KeptIn(x))).Where(x => x.Rule is not null).ToImmutableDictionary(x => x.Key, x => x.Rule!.Value)
                    : ImmutableDictionary<int, StageRule>.Empty);
            }
            return calls;
        });
        draft = draft with { VariantDevices = draft.VariantDevices.SetItems(decided.Select(x => KeyValuePair.Create((x.Key, SongSets.CallAndResponse.Name, (string?)"calls"), x.Value))) };
        // every calling appearance's phrases, but in a solo
        // every stretch the song plays as a section, an intro's window as its section's first bars
        var halves = song.Form.Map.Plays.Where(x => !x.IsEnding && calling[song.VariantAt(x.Index)]).Select(x => x.Span).Where(x => !holds.Meets(Hold.Solo, x.Start, x.End))
            .SelectMany(Answered)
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
