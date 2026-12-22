using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A song never silent at its start: where its first note comes a bar or more in, its parts resting through their first
///     phrase's start, the earliest of its pitched parts that the intro brings in first comes in on its first beat, its first note held from there into
///     where it was, a held chord rather than a line where one is near as early, as an ambient piece's pad opens it, a chord
///     leaving its root to the bass no held chord; and with it every part that comes in as early playing its line, its
///     source's where it doubles one, the same first note held. A
///     stage of the song after it is put together (<see cref="SongStages" />).
/// </summary>
internal static class SilentStart
{
    /// <summary>The parts that hold a song's first chord, the likeliest first, before a line's.</summary>
    private static readonly TrackRole[] Holders = [TrackRole.Pad, TrackRole.Chords, TrackRole.Rhythm, TrackRole.Bass];

    internal static SongDraft Apply(SongDecisions song, SongDraft draft)
    {
        var notes = SongStages.NotesOf(draft);
        var bar = song.Form.Map.MeterAt(0).BarDuration;
        var first = notes.Values.Where(x => x.Count > 0).Select(x => x[0].Position).DefaultIfEmpty(0).Min();
        if (first < bar - 1e-9)
            return draft;
        // the pitched parts by their first notes, a holder within a bar of the earliest before a line: of an intro of
        // entries, those it brings in first, as a song opening on one part alone opens on it, none another; an intro
        // opening on its drums alone, the pitched parts of the earliest entry that brings one in
        bool Sounds(int track) => notes.TryGetValue(track, out var x) && x.Count > 0 && song.Tracks.Definitions[track] is PitchInstrumentTrack;
        var entries = song.Form.Map.Intro.Entries;
        var firstIn = entries.IsDefaultOrEmpty ? null
            : entries.OrderBy(x => x.Entry).GroupBy(x => x.Entry).Select(x => x.SelectMany(e => e.Tracks).Where(Sounds).ToHashSet()).FirstOrDefault(x => x.Count > 0);
        var pitched = notes.Where(x => Sounds(x.Key) && (firstIn is null || firstIn.Contains(x.Key))).ToArray();
        if (pitched.Length == 0)
            return draft;
        var earliest = pitched.Min(x => x.Value[0].Position);
        // a chord that leaves its root to the bass (RootlessVoicings) no whole chord to hold over the silence before the bass,
        // held as a line is
        var (track, timeline) = pitched.Where(x => x.Value[0].Position < earliest + bar - 1e-9)
            .OrderBy(x => Array.IndexOf(Holders, song.Tracks.Definitions[x.Key].Role) is var i and >= 0 && !Realizer.LeavesRoot(song.Tracks.Definitions[x.Key].Role, x.Value[0].Value.State) ? i : Holders.Length)
            .ThenBy(x => x.Value[0].Position).First();
        // and the line it plays wherever another part the intro brings in as early plays its first note with it, its source's
        // where it doubles one and every doubling of that, so that a doubling stays on its source's line; a doubling held
        // where its source does not come in with it unmarked as a copy
        int Doubles(EventTimeline<RealizedNote> part) => part[0].Value.State.GetStateValue(CompositionStateKinds.Doubled);
        var line = Doubles(timeline) is var doubled and > 0 ? (TrackRole)(doubled - 1) : song.Tracks.Definitions[track].Role;
        var together = pitched.Where(x => Math.Abs(x.Value[0].Position - timeline[0].Position) < 1e-9
                                          && (song.Tracks.Definitions[x.Key].Role == line || Doubles(x.Value) == (int)line + 1)).Select(x => x.Key).ToArray();
        var sourced = together.Any(x => song.Tracks.Definitions[x].Role == line);
        foreach (var part in together)
        {
            StateTrace.RecordSong(TracePoints.SilentStart, $"{song.Tracks.Definitions[part].Role}", song.Tracks.Definitions[part].Role);
            notes = notes.SetItem(part, Held(song, draft, part, notes[part], earliest, sourced));
        }
        return draft with { Notes = notes };
    }

    /// <summary>
    ///     A part's notes with its first note held from the song's start into where it was; a holder coming in after the
    ///     earliest part held only until that part comes in, so that it sounds over no other chord; a part the gate chops
    ///     struck again, softer, on every bar line of a section it holds across, where it dies away, where the gate chops it, as the gate holds its
    ///     chords (<see cref="GatedChords" />), so that the gate has a sound to chop; a doubling's opening unmarked as a copy
    ///     where its source is not held with it.
    /// </summary>
    private static EventTimeline<RealizedNote> Held(SongDecisions song, SongDraft draft, int track, EventTimeline<RealizedNote> timeline, double earliest, bool sourced)
    {
        var opening = sourced ? timeline[0] : (timeline[0].Value with { State = timeline[0].Value.State.With(CompositionStateKinds.Doubled, 0) }).ToTimelineItem(timeline[0].Position);
        // gated where the appearance it opens in gates it, or the first the song plays where it opens before any, and the gate
        // holds its chords there, as Expression holds them
        var plan = draft.Expression ?? throw new InvalidOperationException("A song's start is held before its expression is chosen.");
        var gated = Expression.HoldsForGate(song.Tracks.Definitions[track].Role) && plan.Parts[track].Sections[(song.Form.Map.PlayingAt(opening.Position) ?? song.Form.Map.Plays[0]).Index].Effects.Gates;
        var decays = InstrumentTraits.Has(InstrumentsOverTime.ProgramOf(opening.Value.State, ((PitchInstrumentTrack)song.Tracks.Definitions[track]).InstrumentCode), InstrumentTrait.Decays);
        IEnumerable<TimelineItem<RealizedNote>> To(double end) => gated
            ? GatedChords.Strokes(opening.Value, 0, end, decays, song.Form.Map.Plays.Where(x => !x.IsEnding).SelectMany(x => x.Span.Bars.Select(b => b.Start)), song.Form.Map)
            : [(opening.Value with { Duration = end }).ToTimelineItem(0)];
        return opening.Position > earliest + 1e-9
            ? EventTimeline.Create(timeline.Duration, To(earliest).Concat(timeline))
            : EventTimeline.Create(timeline.Duration, To(opening.Position + opening.Value.Duration).Concat(timeline.Skip(1)));
    }
}
