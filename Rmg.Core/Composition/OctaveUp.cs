using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     The song's last return sung an octave up, as a singer takes the last chorus up for the climax: its last appearance of
///     a section heard before, louder than the song and no solo's, where its section draws it (<see cref="SectionForm.RaisesMelody" />),
///     with the appearances of it straight before that are as loud, a chorus played twice over at the end, and the ending
///     that plays on from them, raised whole or not at all, so that the last chorus goes up first, and a verse coming back
///     louder only where it is the song's last return. Only where the melody plays every note of it on its own instrument
///     with room for it an octave up, no higher than a fifth past the part's own range nor past the instrument's top, nor
///     past the top of the instrument a copy of it in unison plays on, so that a tune already sitting high is never pushed
///     shrill; but the notes a choice point gives another instrument, sung as written, the return raised around them; never
///     in octaves (<see cref="LineDoubling.Octaves" />). Before the doublings, so that a copy of the melody in
///     unison or an echo of it goes up with it, and a harmony, in its own register, stays under it.
/// </summary>
internal static class OctaveUp
{
    /// <summary>
    ///     How far past the top of its part's range a raised melody may go, in semitones: a fifth, a climax's reach, no
    ///     shriller; a fourth raised hardly fewer, an octave, the instrument's top alone, a few more where a part's range is an
    ///     octave wide (30 November 2026).
    /// </summary>
    public const int Headroom = 7;

    /// <summary>The song with its last return's melody an octave up where its section draws it and it has room, the return traced, raised or not.</summary>
    public static SongDraft Apply(SongDecisions song, SongDraft draft)
    {
        if (!song.Playing.Values.Contains(TrackRole.Melody))
            return draft;
        var (map, sections) = (song.Form.Map, song.Form.Map.Sections);
        var (track, part) = song.Track(TrackRole.Melody) is var melody ? (melody.Key, (PitchInstrumentTrack)melody.Value) : default;
        // a return louder than the song, heard before, no solo's
        bool Returns(int index) => song.Louder[index] && !song.Solos.ContainsKey(index) && sections.Take(index).Any(x => x.SectionId == sections[index].SectionId);
        var last = Enumerable.Range(0, sections.Length).LastOrDefault(Returns, -1);
        if (last < 0 || !song.Sections[last].Form.RaisesMelody)
            return draft;
        var first = last;
        while (first > 0 && sections[first - 1].SectionId == sections[last].SectionId && Returns(first - 1))
            first--;
        var plays = map.Plays.Where(x => x.Index >= first && x.Index <= last).ToArray();
        // the melody planned its own instrument throughout, whatever its choice points give it, and every copy of it going up with it, a unison's or an echo's, on an
        // instrument that reaches its top
        var copies = draft.Doublings.Where(x => x.Index >= first && x.Index <= last && x.Unison.IsSet && LineDoubling.Pairs[x.Pair].Source == TrackRole.Melody).ToArray();
        var room = Enumerable.Range(first, last - first + 1).All(x => draft.UnpointedAt(track, x, sections[x].Start).Program == part.InstrumentCode)
                   && Highest(draft.Timeline, track, part, [..plays.Select(x => x.Span)]) is { } highest && highest + Realizer.OctaveNoteCount <= Top(part)
                   && copies.All(x => highest + Realizer.OctaveNoteCount <= InstrumentRanges.Of(x.Unison.Value.Program).High);
        for (var index = first; index <= last; index++)
            StateTrace.RecordSection(TracePoints.OctaveUp, SectionGenerator.SectionTrace, sections[index].SectionId, room ? $"{index}" : $"{index}, no room", (index, room));
        if (!room)
            return draft;
        var (timeline, notes) = (draft.Timeline, draft.Timeline.TrackTimelineMap[track]);
        // but the notes a choice point gives another instrument, which the room was not asked of
        bool Raises(double position) => plays.Where(x => x.Span.IsWithin(position)).Select(x => draft.Planned[track][x.Index].At(x, position)).Any(x => !x.Pointed || x.Program == part.InstrumentCode);
        return draft with
        {
            Timeline = TrackEventStateTimelineMap.Create(timeline.Duration, timeline.TrackTimelineMap.SetItem(track, notes.WithEvents(notes.EventTimeline.MapValues((position, note) =>
                Raises(position) ? note.With(CompositionStateKinds.LineRaise, note.GetStateValue(CompositionStateKinds.LineRaise) + 1) : note))), timeline.CommonStateTimelineMap)
        };
    }

    /// <summary>The highest a raised melody may sing: a fifth past its part's range, within its instrument's as the part tunes it.</summary>
    private static int Top(PitchInstrumentTrack part) =>
        Math.Min(Realizer.GetRange(part).High + Headroom, InstrumentRanges.Of(part.InstrumentCode).High + Registers.TuningOn(part, part.InstrumentCode));

    /// <summary>
    ///     The highest note the melody sings in the stretches given, as the realizer places a line's on its own instrument: its
    ///     step over its chord, moved by octaves into its range as raised; none where it sings none there.
    /// </summary>
    private static int? Highest(TrackEventStateTimelineMap<StateMap> timeline, int track, PitchInstrumentTrack part, IReadOnlyList<SectionSpan> spans)
    {
        var (notes, common, range) = (timeline.TrackTimelineMap[track], timeline.CommonStateTimelineMap.OfScope(StateScope.Render), Realizer.GetRange(part));
        int? highest = null;
        foreach (var note in notes.EventTimeline.Where(x => spans.Any(s => s.IsWithin(x.Position))))
        {
            var state = Realizer.StateAt(note.Value, note.Position, notes, part, common);
            var raise = Realizer.OctaveNoteCount * state.GetStateValue(CompositionStateKinds.LineRaise);
            var pitch = Realizer.IntoRange(Realizer.GetChord(state).Chord.GetPitch(state.GetStateValue(StateKinds.ScaleStep)) + state.GetStateValue(StateKinds.Alteration) + raise,
                range.Low + raise, range.High + raise);
            highest = Math.Max(highest ?? pitch, pitch);
        }

        return highest;
    }
}
