using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A broken chord's steady pulse: a part breaking its chords in a section whose own rhythm plays too few notes for a
///     chord to show its pattern whole, as a half note's two notes show a chord's lowest and the next, plays it in a steady
///     pulse instead, quarters, 8ths or 16ths, as a pianist's left hand or a guitarist's picking hand runs on through the
///     changes. A section draws its pulse, from a sequence of its own, among those in which one of its chords (its
///     <see cref="HarmonicRhythm" />) holds the pattern whole, no faster than a hand plays (<see cref="MostPerSecond" />)
///     nor than the part's shortest note, as a calm section's guitar keeps to 8ths, leaned to the faster by its energy; where
///     none holds it whole, the densest such, so that a shorter chord, a passing one or a turnaround's, plays on in the
///     pulse rather than speeding up. Its own rhythm stays where it shows the pattern already, as a synth's 16ths do,
///     and where it plays a figure, off the 16ths or in a feel other than straight, a triplet feel's, its notes on the
///     16ths or not; a three-finger roll keeps its own 8ths. Each note of
///     the pulse is struck as the part's own note at or before it, in the bars the part plays, from its first note there,
///     a held one, a cadence's or an ending's, held as it was and nothing laid after it. Where its figure runs or splits
///     (<see cref="ArpeggioRhythm" />), the pattern once under each chord whatever its own rhythm, a run from the chord's
///     start ending past its middle, a split half at its start and half on its last pulses, its notes let ring between
///     as each is struck once (<see cref="Articulations" />). A stage before the fills, as the figures are (<see cref="SongStages" />).
/// </summary>
internal static class BrokenPulse
{
    /// <summary>The pulses a section draws among, in beats, each with its lean to energy, the faster the more.</summary>
    public static ImmutableArray<(double Beats, double Lean)> Pulses { get; } = [(1, -1), (0.5, 0), (0.25, 1)];

    /// <summary>The most notes a second a pulse plays, 16ths at 120 beats a minute.</summary>
    public const double MostPerSecond = 8;

    /// <summary>
    ///     What a pulse keeps out of: a part the form stops, the final chord and a figure run across the bar lines; and stop
    ///     time's phrases and ensemble hits' bars as drawn (<see cref="SongDecisions.StopTime" />), as stop time, a later stage,
    ///     plays them.
    /// </summary>
    internal const Hold KeepsOutOf = Hold.Cut | Hold.Final | Hold.Polymeter;

    /// <summary>Whether a part breaks its chord in a pattern the pulse plays: any but the whole chord and the roll, whose 8ths are its own.</summary>
    private static bool Broken(StateMap note) =>
        (ArpeggioPattern)note.GetStateValue(CompositionStateKinds.Arpeggio).Value is not (ArpeggioPattern.None or ArpeggioPattern.Roll);

    /// <summary>
    ///     How long a section's chords last, as most of its time hears them: the length its chords' time is the most of, the
    ///     half that lasts longer counted, so that a passing chord or a turnaround's shorter chord leaves it as it is.
    /// </summary>
    private static double ChordLength(double[] changes, SectionSpan span)
    {
        double[] bounds = [span.Start, ..changes.Where(x => x > span.Start + 1e-9 && x < span.End - 1e-9), span.End];
        var lengths = bounds.Zip(bounds.Skip(1), (a, b) => b - a).Order().ToArray();
        var half = lengths.Sum() / 2;
        var sum = 0.0;
        return lengths.First(x => (sum += x) >= half - 1e-9);
    }

    /// <summary>The rank of a place in its bar, in beats: the meter's level its node starts on, 0 the bar's start, the last its 16ths and a place between them.</summary>
    private static int RankOf(Meter meter, double inBar) =>
        meter.Levels.Select((level, rank) => (level, rank)).Where(x => x.level.Any(node => (node.Start / 4.0).IsEqualToByEpsilon(inBar))).Select(x => (int?)x.rank).FirstOrDefault()
        ?? meter.Levels.Length - 1;

    internal static SongDraft Apply(SongDecisions song, SongDraft draft)
    {
        var holds = draft.Holds(song);
        var stops = song.StopTime.Concat(song.EnsembleHits).ToArray();
        var tempo = draft.Timeline.CommonStateTimelineMap.GetStateTimeline(StateKinds.Tempo);
        var changes = draft.Timeline.CommonStateTimelineMap.GetStateTimeline(StateKinds.ChordChange).Select(x => x.Position).ToArray();
        // the sections as the song plays them, an intro's window and a hook intro as their sources, each decided where it plays as itself
        var plays = song.Form.Map.Plays.Where(x => !x.IsEnding).ToArray();
        var edits = new Dictionary<int, Func<EventTimeline<StateMap>, EventTimeline<StateMap>>>();
        foreach (var (track, role) in song.Playing.Where(x => x.Value is TrackRole.Chords or TrackRole.Rhythm && draft.Timeline.TrackTimelineMap.ContainsKey(x.Key)))
        {
            // the notes as they read their state, their own over the track's, its section's arpeggio among it
            var notes = Realizer.GetNoteStates(draft.Timeline.TrackTimelineMap[track], song.Tracks.Definitions[track], draft.Timeline.CommonStateTimelineMap).ToArray();
            var heard = notes.GroupBy(x => Math.Round(x.Position, 6)).ToDictionary(x => x.Key, x => x.Select(n => n.Value).ToArray());
            StateMap[] Heard(TimelineItem<StateMap> note) => heard[Math.Round(note.Position, 6)];
            // each section's pulse, by its first own appearance's notes, none where its own rhythm stays
            var pulses = new Dictionary<int, double>();
            // and each section's rhythm where its figure runs or splits, which lays each chord's pass
            var passes = new Dictionary<int, ArpeggioRhythm>();
            foreach (var span in plays.Where(x => x.IsOwn).Select(x => x.Span).DistinctBy(x => x.SectionId))
            {
                var id = span.SectionId;
                var own = notes.Where(x => Span.Within(x.Position, span.Start, span.End)).ToArray();
                var broken = own.Where(x => Broken(x.Value)).ToArray();
                var chordsFigure = role == TrackRole.Chords && draft.Figures.GetValueOrDefault(id)?.ContainsKey(FigurePlayer.Chords) == true;
                // a section in a feel other than straight, triplets or another tuplet's, keeps its part's rhythm, though its notes
                // fall on the 16ths, as a held chord's do, so that no straight pulse runs against its groove
                if (broken.Length == 0 || chordsFigure || draft.Polymeters.Contains(id) || song.SectionOf(id).Feel != Feels.Straight
                    || own.Any(x => !(x.Position * 4).IsEqualToByEpsilon(Math.Round(x.Position * 4))))
                    continue;

                var chord = ChordLength(changes, span);
                var cycle = broken.Max(x => Arpeggios.Cycle((ArpeggioPattern)x.Value.GetStateValue(CompositionStateKinds.Arpeggio).Value, Arpeggios.SlotsOf(x.Value)));
                // a pulse each of the meter's groups holds whole, no faster than a hand nor the part's shortest note
                var perSecond = Meter.BeatsPerSecond(tempo.GetEffectiveValueAt(span.Start));
                var shortest = own.Max(x => x.Value.GetStateValue(CompositionStateKinds.ShortestNote));
                var allowed = Pulses.Where(x => span.Meter.Pairs(x.Beats) && x.Beats >= shortest - 1e-9 && perSecond / x.Beats <= MostPerSecond + 1e-9).ToArray();
                // a run's or a split's pass, its pattern once under the chord, whatever its own rhythm: a run's pulse one whose last
                // note falls past the chord's middle, drawn by energy, or, where none does, the slowest that the chord holds it in;
                // a split's one that leaves a gap between its halves; in a steady pulse where none fits
                var rhythm = (ArpeggioRhythm)broken[0].Value.GetStateValue(CompositionStateKinds.ArpeggioRhythm).Value;
                if (rhythm != ArpeggioRhythm.Steady)
                {
                    var fits = allowed.Where(x => rhythm == ArpeggioRhythm.Run ? cycle * x.Beats <= chord + 1e-9 : cycle * x.Beats < chord - 1e-9).ToArray();
                    var reaching = rhythm == ArpeggioRhythm.Run ? fits.Where(x => (cycle - 1) * x.Beats >= chord / 2 - 1e-9).ToArray() : fits;
                    if (fits.Length > 0)
                    {
                        pulses[id] = reaching.Length > 0
                            ? song.Stream(SongStream.BrokenPulse, id, track).Pick(song.SectionOf(id).EnergyTilt.Weigh(reaching.Select(x => new Weighted<(double Beats, double Lean)>(1, x)), x => x.Lean)).Beats
                            : fits.Max(x => x.Beats);
                        passes[id] = rhythm;
                        continue;
                    }
                }

                // its own notes to a chord, over the bars it plays in
                var bars = Enumerable.Range(0, span.BarCount).Select(span.Bar).Count(b => own.Any(x => Span.Within(x.Position, b.Start, b.End)));
                var ownPerChord = own.Length / Math.Max(1, bars * span.Meter.BarDuration / chord);
                if (ownPerChord >= cycle - 1e-9)
                    continue;
                var whole = allowed.Where(x => chord / x.Beats >= cycle - 1e-9).ToArray();
                if (whole.Length > 0)
                    pulses[id] = song.Stream(SongStream.BrokenPulse, id, track).Pick(song.SectionOf(id).EnergyTilt.Weigh(whole.Select(x => new Weighted<(double Beats, double Lean)>(1, x)), x => x.Lean)).Beats;
                // where none shows the pattern whole, the densest, where it is denser than its own
                else if (allowed.Length > 0 && chord / allowed.Min(x => x.Beats) > ownPerChord)
                    pulses[id] = allowed.Min(x => x.Beats);
            }

            if (pulses.Count == 0)
                continue;
            var dynamics = song.Tracks.Definitions[track].StateMap.GetStateValue(CompositionStateKinds.NoteDynamics);
            edits[track] = timeline =>
            {
                var played = timeline.ToList();
                var laid = new HashSet<int>();
                foreach (var span in plays.Select(x => x.Span))
                {
                    if (!pulses.TryGetValue(span.SectionId, out var pulse))
                        continue;
                    var meter = span.Meter;
                    for (var index = 0; index < span.BarCount; index++)
                    {
                        var (bar, end) = span.Bar(index);
                        bool In(double position) => Span.Within(position, bar, end);
                        var own = played.Where(x => In(x.Position)).OrderBy(x => x.Position).ToArray();
                        if (own.Length == 0 || !own.All(x => Heard(x).All(Broken)) || holds.Meets(KeepsOutOf, bar, end, track)
                            || stops.Any(x => x.Start < end - 1e-9 && x.End > bar + 1e-9))
                            continue;
                        // the pulse from the bar's first note to its first held one, or its end, the held one kept
                        var held = Array.FindIndex(own, x => Heard(x).Any(n => n.GetStateValue(StateKinds.HeldDuration) > 0));
                        var until = held < 0 ? end : own[held].Position;
                        var onsets = Enumerable.Range(0, (int)Math.Round((end - bar) / pulse)).Select(i => bar + i * pulse)
                            .Where(x => x >= own[0].Position - 1e-9 && x < until - 1e-9 && InPass(x, span, pulse, own)).ToArray();
                        // none in a bar of a chord whose pass ended before it, which rings on, or of its own rhythm where it keeps it
                        if (onsets.Length == 0 && !passes.ContainsKey(span.SectionId))
                            continue;
                        laid.Add(span.SectionId);
                        played.RemoveAll(x => In(x.Position) && x.Position < until - 1e-9);
                        // a pass's notes marked as its, which strike each of their chord's notes once (Articulations)
                        var passing = passes.ContainsKey(span.SectionId);
                        played.AddRange(onsets.Select(at => Struck(own, at, bar, end, meter)).OfType<TimelineItem<StateMap>>()
                            .Select(x => passing ? x.Value.With(CompositionStateKinds.ArpeggioPass, 1).ToTimelineItem(x.Position) : x));
                    }
                }

                foreach (var id in laid)
                    StateTrace.RecordSection(TracePoints.BrokenPulse, track, id, $"{pulses[id]}", pulses[id]);
                return EventTimeline.Create(timeline.Duration, played.OrderBy(x => x.Position));
            };

            // whether a pulse falls in its section's pass under its chord where it runs or splits: a run's first notes from the
            // chord's start, a split's first half of them there and the rest on the chord's last pulses, as many as the chord's
            // pattern plays in a pass over its own notes; every pulse where it keeps a steady one
            bool InPass(double at, SectionSpan span, double pulse, TimelineItem<StateMap>[] own)
            {
                if (!passes.TryGetValue(span.SectionId, out var rhythm))
                    return true;
                var from = Math.Max(span.Start, changes.LastOrDefault(x => x <= at + 1e-9));
                var to = Math.Min(span.End, changes.FirstOrDefault(x => x > at + 1e-9, span.End));
                // the pass over this chord's own notes, as its part's note under it breaks it
                if (own.FirstOrDefault(x => x.Position >= from - 1e-9 && x.Position < to - 1e-9) is not { Value: not null } under)
                    return false;
                var state = Heard(under)[0];
                var notes = Arpeggios.Cycle((ArpeggioPattern)state.GetStateValue(CompositionStateKinds.Arpeggio).Value, Arpeggios.SlotsOf(state));
                // its pulses since the chord came in and to its end, a chord off the pulse's grid counted from the pulse after its start
                var (since, left) = ((int)Math.Floor((at - from) / pulse + 1e-9), (int)Math.Ceiling((to - at) / pulse - 1e-9));
                var first = rhythm == ArpeggioRhythm.Run ? notes : (notes + 1) / 2;
                return since < first || rhythm == ArpeggioRhythm.Split && left <= notes - first;
            }

            // a note of the pulse struck as the part's own note under the same chord in its bar, the one at or before it or, before
            // the first, that one, so that it plays the chord's shape every part plays there; none under a chord the part strikes
            // nothing of in the bar, as it played nothing there; at the rank of its place, its accent moved with it as its
            // variation is kept
            TimelineItem<StateMap>? Struck(TimelineItem<StateMap>[] own, double at, double bar, double end, Meter meter)
            {
                var from = Math.Max(bar, changes.LastOrDefault(x => x <= at + 1e-9));
                var to = Math.Min(end, changes.FirstOrDefault(x => x > at + 1e-9, end));
                var under = own.Where(x => x.Position >= from - 1e-9 && x.Position < to - 1e-9).ToArray();
                if (under.Length == 0)
                    return null;
                var source = under.LastOrDefault(x => x.Position <= at + 1e-9) is { Value: not null } before ? before : under[0];
                if (Math.Abs(source.Position - at) < 1e-9)
                    return source;
                var (rank, onset, maxRank) = (RankOf(meter, source.Position - bar), RankOf(meter, at - bar), meter.Levels.Length - 1);
                return source.Value
                    .With(StateKinds.Velocity, source.Value.GetStateValue(StateKinds.Velocity) + VelocityLayers.Note * BeatAccent.GetShift(rank, onset, maxRank, dynamics))
                    .With(CompositionStateKinds.BeatRank, onset)
                    .ToTimelineItem(at);
            }
        }

        return edits.Count == 0 ? draft : draft with { Timeline = draft.Timeline.MapTrackEvents(edits) };
    }
}
