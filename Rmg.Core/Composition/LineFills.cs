using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A line filling with the drums into a change of section: where the drums play a run, the line walks too now and
///     then, the likelier into a louder section, on the run's rhythm, a note an 8th apart at the most, by the scale's
///     steps from the note it played before to a step from the note the next section starts on, where it lands: the bass
///     in place of its own notes there, and the melody into its rest, a pickup of a few notes leading into the section,
///     as a singer leads into a chorus. Made once the lines are placed, the walk's notes each kept as a line's are, a
///     scale step above the chord it plays over.
/// </summary>
internal static class LineFills
{
    /// <summary>How a line fills: how likely into a section of as much energy, whether only where it rests, at most how many notes, and how near before its walk its note before is, in bars.</summary>
    /// <param name="Runs">Whether it runs an octave of the scale in 16ths into the note it lands on, rather than walking on the drums' rhythm.</param>
    /// <param name="Chromatic">Whether it walks by semitones into the note it lands on, rather than by the scale's steps.</param>
    /// <param name="Point">The trace point its walks are traced at.</param>
    /// <param name="KeepsStart">
    ///     Whether the note it walks from is kept as its line placed it, a walk's own (<see cref="CompositionStateKinds.Walk" />), which
    ///     a bass's cycle of root and fifth or its octaves leave as it is, so that the walk goes on from the note it sounds.
    /// </param>
    /// <param name="Exact">
    ///     Whether it walks the scale exactly where it walks, read at its first note, as a raised step there has it, rather than at
    ///     the note before, and never holds a note where the scale has fewer on the way than the walk has, as a sus chord's missing
    ///     third taken out leaves it, leaving the line as it was there instead.
    /// </param>
    public sealed record Way(double Chance, bool IntoRest, int MostNotes, int ReachBars, bool Runs = false, bool Chromatic = false, string Point = TracePoints.LineFill, bool KeepsStart = false,
        bool Exact = false);

    /// <summary>The bass, walking with half the runs in place of its notes, a bar from its note before.</summary>
    public static Way Bass { get; } = new(0.5, false, int.MaxValue, 1);

    /// <summary>The melody, leading into a section with a third of the runs where it rests, three notes at most, two bars from its note before.</summary>
    public static Way Melody { get; } = new(0.3, true, 3, 2);

    /// <summary>The counter-melody, as the melody, where the melody does not.</summary>
    public static Way CounterMelody { get; } = Melody;

    /// <summary>The riff, turning round into its next cycle over its own notes, two notes at most, a bar from its note before.</summary>
    public static Way Riff { get; } = new(0, false, 2, 1);

    /// <summary>
    ///     The chance a riff turns round into its next cycle within a section, a walk of its cycle's last beat in 8ths by the
    ///     scale's steps into the cycle's first note, as a riff's turnaround leads it round, by the melody facet: now and then,
    ///     a plain riff a little less (<see cref="GenreChoices.Riff" />).
    /// </summary>
    public static ByConvention TurnaroundChance { get; } = new(0.25, 0.3, 0.3);

    /// <summary>
    ///     The bass walking up or down into a chord within a section where its approach asks (<see cref="ChordApproach.Walk" />),
    ///     every time it can (<see cref="WalkUps" />), on the bar's last pulses, three notes at most, from its note before in the
    ///     chord it leaves, which it keeps as its line placed it; never holding a note on the way, where a missing third takes one
    ///     out.
    /// </summary>
    public static Way WalkUp { get; } = new(1, false, 3, 1, Point: TracePoints.WalkUp, KeepsStart: true, Exact: true);

    /// <summary>What a walk-up keeps out of: the drums' fills and solos, stop time, a cut, a kick-out, a build, a polymeter's cycle and the ending's last chord.</summary>
    internal const Hold KeepsOutOf = Hold.Fill | Hold.Stop | Hold.Stopping | Hold.DrumSolo | Hold.Cut | Hold.KickOut | Hold.Build | Hold.Polymeter | Hold.Final | Hold.Cadenza;

    /// <summary>
    ///     The widest a walk-up fills, in semitones between its note before and the root it walks into: a fourth; the narrowest
    ///     a minor third, and a chromatic one's a whole step, filled by the semitone between, which the scale has no note for,
    ///     as the IV's root walks into the V's or the flat VII's into the I.
    /// </summary>
    private const int WidestWalkUp = 5, NarrowestWalkUp = 3, NarrowestChromaticWalkUp = 2;

    /// <summary>The shortest a walk's note is, in beats: an 8th.</summary>
    public const double ShortestNote = 0.5;

    /// <summary>
    ///     The chance a line runs into a change of section, the likelier into a louder one, an octave of the scale in 16ths
    ///     up into the note it lands on, as a disco string section sweeps into a chorus, a genre's that the songs never
    ///     play (<see cref="GenreChoices.LineRun" />).
    /// </summary>
    public static ByConvention RunChance { get; } = new(0, 0, 0);

    /// <summary>A line running into a section, over its own notes, from two bars of its note before, its chance a genre's: the counter-melody's, a string section's sweep.</summary>
    public static Way Run { get; } = new(0, false, RunNotes, 2, Runs: true);

    /// <summary>A run's notes: an octave of the scale, 16ths apart.</summary>
    public const int RunNotes = 7;

    public const double RunStep = 0.25;

    /// <param name="streams">A run's own sequence, by its line's position, keyed by its place (<see cref="SongDecisions.PlaceStream(SongStream, double)" />), so that the runs before it leave it.</param>
    /// <param name="taken">The lines another line walks into, which this one leaves to it.</param>
    /// <param name="chords">The chords part, whose chord as it strikes it a walk's note keeps to (<see cref="Realizer.BandAt" />).</param>
    /// <returns>The song, and the lines this line walks into.</returns>
    public static (TrackEventStateTimelineMap<StateMap> Song, ImmutableHashSet<double> Walked) Apply(
        TrackEventStateTimelineMap<StateMap> song,
        int lineTrack,
        PitchInstrumentTrack definition,
        KeyValuePair<int, IInstrumentTrack> chords,
        IReadOnlyList<PlayedRun> runs,
        Func<double, IGenerationContext> streams,
        SongMap map,
        Way way,
        IReadOnlySet<double> taken
    )
    {
        var track = song.TrackTimelineMap[lineTrack];
        var common = song.CommonStateTimelineMap;
        var bandAt = Realizer.BandAt(song.TrackTimelineMap[chords.Key], chords.Value, common, map.PlaceOf);
        var (low, high) = Realizer.GetRange(definition);
        var walkedInto = new HashSet<double>();
        var events = track.EventTimeline.ToList();
        foreach (var run in runs)
        {
            if (!streams(run.Line).TestProbability(Tilt.Of(SectionEnergy.HighOdds, run.Lift).Chance(way.Chance, 1)))
                continue;

            var sweeps = way.Runs;
            var positions = sweeps ? [..Enumerable.Range(0, RunNotes).Select(k => run.Line - (RunNotes - k) * RunStep)] : Thin(run.Positions).TakeLast(way.MostNotes).ToArray();
            var from = positions[0];
            // from the last note in the scale before it, a note leading into the change by a half step giving way to the
            // walk, which leads there now
            var before = events.FindLastIndex(x => x.Position < from - 1e-9 && x.Value.GetStateValue(StateKinds.Alteration) == 0);
            var after = events.FindIndex(x => x.Position >= run.Line - 1e-9);
            // where the line plays on either side, not into a section it rests in or out of one, and into its own rest
            // where it walks only there
            if (before < 0 || after < 0 || events[after].Position > run.Line + map.MeterAt(run.Line).BarDuration || events[before].Position < from - way.ReachBars * map.MeterAt(from).BarDuration
                || !sweeps && way.IntoRest && events.Any(x => x.IsWithin(from, run.Line)) || taken.Contains(run.Line))
                continue;

            var target = Pitch(events[after]);
            // by the scale, where it starts walking for an exact walk, as a raised step there has it, or by semitones, those the walk's notes take
            // nearest the note it lands on, on the side it comes from
            var scale = way.Chromatic
                ? Enumerable.Range(1, positions.Length).Select(k => target - k * Math.Sign(target - Pitch(events[before]))).Order().ToArray()
                : ScaleNotes(way.Exact ? events[before].Value.ToTimelineItem(from) : events[before], low, high);
            // whether a pitch of the walk at a place, on a pulse, is the third the band's chord there leaves out, a sus chord's or
            // a suspended one's, which the walk passes over rather than strike
            bool OnMissingThird(double position, int pitch) =>
                map.PlaceOf(position).OnPulse && LinePlacement.GetScaleStep(Chord(events[before].Value.ToTimelineItem(position)), pitch) is var step
                                              && LinePlacement.OffMissingThird(step, BandAt(position)) != step;
            // a walk by the scale's notes from a note, taken again without a pitch it would strike on a pulse on a missing third;
            // none where it strikes one the scale's notes cannot leave out, as the note it lands on
            int[]? Walked(int start)
            {
                var notes = scale.ToList();
                while (true)
                {
                    var walk = Walk(notes, start, target, positions.Length);
                    var struck = positions.Zip(walk).Where(x => OnMissingThird(x.First, x.Second)).Select(x => x.Second).ToHashSet();
                    if (struck.Count == 0)
                        return walk;
                    if (notes.RemoveAll(struck.Contains) == 0)
                        return null;
                }
            }

            // a run the scale's notes nearest under the note it lands on, rising into it, or over it, falling, where the
            // line's range has too few under it, each the next of the scale at its own place, as a chord changing under the
            // run changes it, passing a missing third on a pulse, and no run where the range has too few on either side, as a
            // walk there would hold notes rather than sweep; a walk from the note before
            int[]? Swept(int direction)
            {
                var swept = new int[positions.Length];
                var next = target;
                for (var k = positions.Length - 1; k >= 0; k--)
                {
                    int[] here = [..ScaleNotes(events[before].Value.ToTimelineItem(positions[k]), low, high).Where(x => (direction > 0 ? x < next : x > next) && !OnMissingThird(positions[k], x))];
                    if (here.Length == 0)
                        return null;
                    next = swept[k] = direction > 0 ? here[^1] : here[0];
                }

                return swept;
            }

            if ((!sweeps ? Walked(Pitch(events[before])) : Swept(1) ?? Swept(-1)) is not { } walk)
                continue;
            // an exact walk, a walk-up, not played where it would hold a note, a step struck on a pulse on the band's missing
            // third taken out of its way
            if (way.Exact && walk.Prepend(Pitch(events[before])).Zip(walk, (a, b) => a == b).Any(x => x))
                continue;
            var walked = positions.Zip(walk, (position, pitch) => (position, pitch)).Select((x, i) => Place(events[before], x.position, x.pitch, i)).ToArray();
            walkedInto.Add(run.Line);
            StateTrace.RecordSection(way.Point, lineTrack, map.PlayingAt(run.Line)?.Span.SectionId ?? 0, $"{positions.Length} notes into {run.Line}{(sweeps ? ", a run" : "")}", (run.Line, positions));
            // a note held into the rest let go where the walk starts, a line singing one note at a time
            var held = events[before].Value.GetStateValue(StateKinds.HeldDuration);
            if (held > from - events[before].Position)
                events[before] = events[before].Value.With(StateKinds.HeldDuration, from - events[before].Position).ToTimelineItem(events[before].Position);
            if (way.KeepsStart)
                events[before] = events[before].Value.With(CompositionStateKinds.Walk, 1).ToTimelineItem(events[before].Position);
            var last = events[before].Position;
            events.RemoveAll(x => x.Position > last + 1e-9 && x.Position < run.Line - 1e-9);
            events.AddRange(walked);
            events.Sort((x, y) => x.Position.CompareTo(y.Position));
        }

        var filled = EventTimeline.Create(track.EventTimeline.Duration, events);
        return (song.MapTrackEvents(new Dictionary<int, Func<EventTimeline<StateMap>, EventTimeline<StateMap>>> { [lineTrack] = _ => filled }), [..walkedInto]);

        // the chord a note plays over, as Realizer reads its state there: its own, its track's, its definition's and the song's
        ChordContext Chord(TimelineItem<StateMap> note) => Realizer.ChordAt(note.Value, note.Position, track, definition, common);

        int Pitch(TimelineItem<StateMap> note) => LinePlacement.PitchOf(Chord(note), note.Value);

        // the chord's notes as the chords part strikes it at a place (Realizer.BandAt), in scale steps above its root, none where
        // it strikes none since the change; read only as the steps are, where a note may need them
        IEnumerable<int> BandAt(double position)
        {
            if (bandAt(position) is { } state)
                foreach (var step in Realizer.GetChordNotes(state).Steps)
                    yield return step;
        }

        // the scale's notes in the bass's range, of the chord a note plays over at its place
        int[] ScaleNotes(TimelineItem<StateMap> note, int from, int to)
        {
            var chord = Chord(note);
            return [..Enumerable.Range(-4 * Scales.StepCount, 12 * Scales.StepCount).Select(chord.GetPitch).Where(x => x >= from && x <= to).Distinct().Order()];
        }

        // a note of the walk at its place, as a line's note: the step above the chord there nearest the walk's pitch, on the
        // scale there, as a raised step may have changed it; a bass's note plays its step, not the chord's shape; a note of
        // its own, as a lead-in's is, on the weakest beat and as loud as the note it walked from would be there, its own key
        // from that note's and its place in the walk, going on in that note's phrase
        TimelineItem<StateMap> Place(TimelineItem<StateMap> before, double position, int pitch, int index)
        {
            // a weak beat of its line, as its profile has it, which the song put together keeps rather than a section's rhythm
            // (Figures.Walked), its accent that beat's at the note's own scale
            var maxRank = Profile(definition.Role).StrongestWeakRank + 1;
            var state = BeatAccent.Restrike(before.Value.Except([StateKinds.HeldDuration, CompositionStateKinds.LinePickup, ..StateKinds.ChordShape]), maxRank, maxRank)
                .With(CompositionStateKinds.NoteKey, Seeds.Key(before.Value.GetStateValue(CompositionStateKinds.NoteKey), index + 1))
                .With(CompositionStateKinds.LinePhraseStart, (int)PhraseStart.None);
            // a chromatic walk's note off the scale kept as the step nearest it, raised or lowered
            var chord = Chord(state.ToTimelineItem(position));
            var step = LinePlacement.GetScaleStep(chord, pitch);
            return state.With(StateKinds.ScaleStep, step).With(StateKinds.Alteration, way.Chromatic ? pitch - chord.GetPitch(step) : 0).With(CompositionStateKinds.Walk, 1).ToTimelineItem(position);
        }
    }

    /// <summary>
    ///     Where the bass walks up or down into a chord within a section (<see cref="ChordApproach.Walk" />): at a change its
    ///     approach asks to walk, diatonic or chromatic, where it lands on the new chord's root, from its note before in the chord
    ///     it leaves a third or a fourth away, a chromatic one's a whole step too, so that the walk fills the step between them
    ///     rather than running, on the bar's last pulses, as many as the scale's notes between them, or the semitones up to
    ///     three; not into a section, which the bass walks into with the drums, and never in a stretch the song holds that a
    ///     walk-up keeps out of.
    /// </summary>
    /// <param name="held">Whether a stretch, from and to, meets one a walk-up keeps out of (<see cref="KeepsOutOf" />).</param>
    internal static PlayedRun[] WalkUps(TrackEventStateTimelineMap<StateMap> song, int bassTrack, PitchInstrumentTrack definition, SongMap map, bool chromatic, Func<double, double, bool> held)
    {
        var track = song.TrackTimelineMap[bassTrack];
        var common = song.CommonStateTimelineMap;
        var events = track.EventTimeline.ToList();
        var asked = chromatic ? ChordApproach.ChromaticWalk : ChordApproach.Walk;
        var changes = Realizer.HeldChanges(common.OfScope(StateScope.Render));
        var runs = new List<PlayedRun>();
        for (var i = 1; i < changes.Length; i++)
        {
            var change = changes[i];
            // within a section's play, from a chord of its own
            if (map.PlayingAt(change) is not { IsEnding: false } play || change < play.Span.Start + 1e-9)
                continue;
            var from = Math.Max(changes[i - 1], play.Span.Start);
            var after = events.FindIndex(x => Math.Abs(x.Position - change) < 1e-6);
            var last = events.FindLastIndex(x => x.Position < change - 1e-9);
            if (after < 0 || last < 0 || events[last].Position < from - 1e-9 || (ChordApproach)events[last].Value.GetStateValue(CompositionStateKinds.LineApproach) != asked)
                continue;
            // onto the new chord's root
            var landing = Chord(events[after]);
            var target = Pitch(events[after]);
            if ((target - landing.GetPitch(0)).Mod(Realizer.OctaveNoteCount) != 0 || Chord(events[last]).GetPitch(0).Mod(Realizer.OctaveNoteCount) == target.Mod(Realizer.OctaveNoteCount))
                continue;
            // the bar's pulses before the change, in the chord it leaves
            var place = map.PlaceOf(change - 1e-6);
            var bar = change - 1e-6 - place.Beat;
            double[] pulses = [..place.Meter.Pulses.Select(x => bar + x).Where(x => x > from + 1e-9 && x < change - 1e-9)];
            for (var count = Math.Min(WalkUp.MostNotes, pulses.Length); count > 0; count--)
            {
                var positions = pulses[^count..];
                var before = events.FindLastIndex(x => x.Position < positions[0] - 1e-9 && x.Value.GetStateValue(StateKinds.Alteration) == 0);
                if (before < 0 || events[before].Position < from - 1e-9)
                    continue;
                var start = Pitch(events[before]);
                var width = Math.Abs(target - start);
                if (width < (chromatic ? NarrowestChromaticWalkUp : NarrowestWalkUp) || width > WidestWalkUp)
                    continue;
                var chord = Chord(events[before].Value.ToTimelineItem(positions[0]));
                var between = chromatic
                    ? Math.Min(WalkUp.MostNotes, width - 1)
                    : Enumerable.Range(-4 * Scales.StepCount, 12 * Scales.StepCount).Select(chord.GetPitch).Distinct().Count(x => x > Math.Min(start, target) && x < Math.Max(start, target));
                if (between != count)
                    continue;
                if (!held(positions[0], change))
                    runs.Add(new PlayedRun(change, [..positions], 0));
                break;
            }
        }

        return [..runs];

        ChordContext Chord(TimelineItem<StateMap> note) => Realizer.ChordAt(note.Value, note.Position, track, definition, common);

        int Pitch(TimelineItem<StateMap> note) => LinePlacement.PitchOf(Chord(note), note.Value);
    }

    /// <summary>The profile of a line that walks, by its part.</summary>
    private static LineProfile Profile(TrackRole role) => role switch
    {
        TrackRole.Bass => BassLeadingLayers.Line,
        TrackRole.Melody => MelodyLayers.Line,
        TrackRole.CounterMelody => CounterLayers.Line,
        TrackRole.Riff => RiffLayers.Line,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "A part that plays no walk.")
    };

    /// <summary>The run's notes, an 8th apart at the most, from its last back, so that the walk ends on the run's last.</summary>
    private static double[] Thin(IReadOnlyList<double> positions)
    {
        var kept = new List<double>();
        foreach (var position in positions.Reverse())
            if (kept.Count == 0 || kept[^1] - position >= ShortestNote - 1e-9)
                kept.Add(position);
        kept.Reverse();
        return [..kept];
    }

    /// <summary>
    ///     The walk's pitches, as many as asked: by the scale's notes from the one after the start to the one a step from
    ///     the target on the start's side, spread over the walk where it has fewer notes than the way, and held where more.
    /// </summary>
    internal static int[] Walk(IReadOnlyList<int> scale, int start, int target, int count)
    {
        var direction = target >= start ? 1 : -1;
        var approach = direction > 0 ? scale.LastOrDefault(x => x < target, target) : scale.FirstOrDefault(x => x > target, target);
        int[] way = [..scale.Where(x => direction > 0 ? x > start && x <= approach : x < start && x >= approach)];
        if (direction < 0)
            way = [..way.Reverse()];
        if (way.Length == 0)
            way = [approach];

        return [..Enumerable.Range(0, count).Select(k => way[count == 1 ? way.Length - 1 : (int)Math.Round(k * (way.Length - 1) / (double)(count - 1))])];
    }
}
