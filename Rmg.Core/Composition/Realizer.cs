using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     Decides the song's notes from its state, the stage between the stages that edit the state and those that edit
///     the notes (<see cref="SongStages" />): every note's chord, pitches and
///     length, in the song's order: the chords in the register that follows from the chord before, as they are led, and
///     the lines, the melody's and the bass's, as they were placed before it (<see cref="LinePlacement" />); and every
///     drum hit's sound. It sees the whole song, because the chords are led across its sections, and a section that
///     comes back plays on from where the song is.
/// </summary>
internal static class Realizer
{
    internal const int OctaveNoteCount = 12;

    /// <summary>A perfect fifth, in semitones, a power chord's.</summary>
    private const int PerfectFifth = 7;
    private const int ZeroOctaveOffset = 5;

    // drum sounds are mostly one-shots that play out whatever the note length, so every drum note is a sixteenth
    private const double PercussionNoteDuration = 0.25;


    private static readonly ImmutableArray<int> ChromaticScaleOffsets = [..Enumerable.Range(0, OctaveNoteCount)];

    /// <summary>
    ///     The notes of every track that plays, by its number, from the song's state, each note within the range of the
    ///     instrument its part plays where it is (<see cref="CompositionStateKinds.Instrument" />).
    /// </summary>
    /// <param name="placeOf">Where a position is in the song's bars, its bar's meter and its beat in it.</param>
    public static ImmutableSortedDictionary<int, EventTimeline<RealizedNote>> Realize(
        ImmutableSortedDictionary<int, IInstrumentTrack> trackDefinitions,
        TrackEventStateTimelineMap<StateMap> song,
        Func<double, Place> placeOf
    )
    {
        // a note reads only the state Render would; a track's definition also holds what its generation used
        var commonStateTimelineMap = song.CommonStateTimelineMap.OfScope(StateScope.Render);
        // where the chords change, which a note that plays the chord ends by
        var changes = ChangesOf(commonStateTimelineMap);
        var tracks = ImmutableSortedDictionary.CreateBuilder<int, EventTimeline<RealizedNote>>();
        // the parts a note may sound as (CompositionStateKinds.SoundsAs), by their roles
        var parts = trackDefinitions.Values.OfType<PitchInstrumentTrack>().GroupBy(x => x.Role).ToDictionary(x => x.Key, x => x.First());
        foreach (var (trackNumber, track) in trackDefinitions)
        {
            var trackEventStateTimelineMap = song.TrackTimelineMap.GetValueOrDefault(trackNumber);
            if (trackEventStateTimelineMap == null || trackEventStateTimelineMap.EventTimeline.Count == 0)
                continue;

            tracks[trackNumber] = track switch
            {
                PitchInstrumentTrack pitchInstrumentTrack => RealizeStruck(pitchInstrumentTrack, parts, trackEventStateTimelineMap, commonStateTimelineMap, changes, placeOf),
                PercussionInstrumentTrack percussionInstrumentTrack => RealizePercussionTrack(percussionInstrumentTrack, GetNoteStates(trackEventStateTimelineMap, track, commonStateTimelineMap)),
                _ => throw new ArgumentException($"Track {trackNumber} is of no kind that plays.", nameof(trackDefinitions))
            };
        }

        return tracks.ToImmutable();
    }

    /// <summary>Every note's state, as a note reads it: its own, over its track's, its definition's and the common state.</summary>
    internal static EventTimeline<StateMap> GetNoteStates(
        EventStateTimelineMap<StateMap> track,
        IInstrumentTrack definition,
        StateTimelineMap commonStateTimelineMap
    )
    {
        return NoteStates(Merged(track, definition, commonStateTimelineMap));
    }

    /// <summary>A track's notes over its own state, its definition's and the common state, merged.</summary>
    private static EventStateTimelineMap<StateMap> Merged(EventStateTimelineMap<StateMap> track, IInstrumentTrack definition, StateTimelineMap commonStateTimelineMap) =>
        track.MergeStateMap(definition.StateMap.OfScope(StateScope.Render)).MergeStateTimelineMap(commonStateTimelineMap);

    /// <summary>Every note's state in a merged track, its own over what the track's merged state is where it plays.</summary>
    private static EventTimeline<StateMap> NoteStates(EventStateTimelineMap<StateMap> merged) =>
        merged.ToMappedEventTimeline((s1, s2) => StateMap.Aggregate([s1, s2]));

    /// <summary>The lowest and the highest note of a pitched track's range (<see cref="RangeOf" />).</summary>
    internal static (int Low, int High) GetRange(PitchInstrumentTrack track) =>
        RangeOf(track.MinOctaveOffset, track.MaxOctaveOffset, track.InstrumentCode, track.StateMap.GetStateValue(CompositionStateKinds.Tuning));

    /// <summary>
    ///     A line's range: its octaves' notes within its instrument's (<see cref="InstrumentRanges" />), its top moved by as
    ///     many octaves as a genre's register moved the part past the instrument's own, as a bass plays up high, but its floor
    ///     the instrument's, a guitar going lower only as it is tuned down (<see cref="Registers.WithinInstrument(PitchInstrumentTrack, int, Genre)" />),
    ///     as far as an octave's width is left, which a line needs to sound every note: a bass in an octave half below its
    ///     strings plays those below them an octave up, as a bassist does below the low E; and the whole of it moved by as many
    ///     semitones as the instrument is tuned, as its frets' notes are (<see cref="Registers.Tuned" />).
    /// </summary>
    internal static (int Low, int High) RangeOf(int minOctave, int maxOctave, int program, int tuning)
    {
        var (low, high) = ((minOctave + ZeroOctaveOffset) * OctaveNoteCount + tuning, (maxOctave + ZeroOctaveOffset + 1) * OctaveNoteCount - 1 + tuning);
        var highestOctave = Registers.OctavesOf(program).High;
        var (l, h) = InstrumentRanges.Of(program);
        var (lowest, highest) = (l + tuning, h + tuning + OctaveNoteCount * Math.Max(0, maxOctave - highestOctave));
        // an octave's width up from the instrument's floor where it cuts the octaves short, as a bass plays the notes below
        // its low E an octave up, so that a line never leaves the instrument's range below
        var from = Math.Max(low, lowest);
        var top = Math.Min(Math.Max(high, from + OctaveNoteCount - 1), highest);
        // and down from the instrument's top where it cuts them short, as an oboe's line high in its range keeps below its
        // top note
        return (Math.Min(from, top - OctaveNoteCount + 1), top);
    }

    /// <summary>
    ///     A note's range as the realizer placed it, read from its state after the notes, when every note carries the program it
    ///     plays on: that of an instrument its part switches to there, drawn or set, tuned as the part tunes its family, but a
    ///     solo's and a note's whose appearance's form holds the part to a program of the form's and no choice point gives it one
    ///     over the form's, placed in the part's own (<see cref="PlaysSwitch" />).
    /// </summary>
    /// <param name="formHolds">Whether the note's appearance's form holds its part to a program of its own (<see cref="SectionForm.Programs" />).</param>
    internal static (int Low, int High) RangeAsPlayed(PitchInstrumentTrack part, StateMap state, bool formHolds) =>
        state.GetStateValue(CompositionStateKinds.Instrument) is { IsSet: true, Value: var on, Depth: var depth } && state.GetStateValue(CompositionStateKinds.LineSolo) == 0
        && (!formHolds || depth == StateDepths.SectionTrack)
            ? RangeOf(on.MinOctave, on.MaxOctave, on.Program, Registers.TuningOn(part, on.Program))
            : GetRange(part);

    /// <summary>
    ///     Whether a note plays on an instrument its part switches to there (<see cref="CompositionStateKinds.Instrument" />):
    ///     its own, as a copy in another's register is, a choice point's, or its section's, but where the note keeps a program of
    ///     its own, as a section's form gives it, which a point is deeper than, or plays a solo, on the part's.
    /// </summary>
    internal static bool PlaysSwitch(StateMap state) =>
        state.GetStateValue(CompositionStateKinds.Instrument) is { IsSet: true } playing
        && (playing.Depth >= StateDepths.SectionTrack || state.GetStateValue(CompositionStateKinds.Program) == 0) && state.GetStateValue(CompositionStateKinds.LineSolo) == 0;

    /// <summary>
    ///     The chord a note plays over, and its notes, in scale steps above its root, and as pitch classes; a note
    ///     without a chord plays its root alone.
    /// </summary>
    internal static (ChordContext Chord, ImmutableArray<int> Steps, IReadOnlySet<int> Classes) GetChordNotes(StateMap stateMap)
    {
        var (scaleOffsets, chordRootNoteIndex, chord) = GetChord(stateMap);
        var chordSteps = SnapChordToScale(scaleOffsets, chordRootNoteIndex, ChordTargets(stateMap));
        return (chord, chordSteps, chordSteps.Select(x => chord.GetPitch(x).Mod(OctaveNoteCount)).ToHashSet());
    }

    /// <summary>
    ///     A chord's notes as targets, in semitones above its root: its shape's, its root's in every octave fallen where a
    ///     chromatic line moves it inside the chord (<see cref="CompositionStateKinds.InnerLine" />), and its third's in every
    ///     octave moved to the fourth or the second where the chord is suspended and its shape suits it (<see cref="CompositionStateKinds.Suspension" />, <see cref="Suits" />);
    ///     a note without a chord its root alone, unmoved.
    /// </summary>
    internal static IEnumerable<double> ChordTargets(StateMap stateMap)
    {
        var heights = stateMap.GetStateValue(StateKinds.ChordNotePitchOffsets);
        var falls = stateMap.GetStateValue(CompositionStateKinds.InnerLine);
        // a suspension moving only a shape it suits, one with a third and without the note moved to
        var suspended = stateMap.GetStateValue(CompositionStateKinds.Suspension) is var to and not 0 && Suits(heights, to) ? to : 0;
        return heights.IsEmpty ? [0] : heights.Select(x => x * OctaveNoteCount is var semitones && Math.Abs(x - Math.Round(x)) < 1e-9 ? semitones - falls
            : suspended != 0 && IsThird(semitones) ? semitones - semitones.Mod(OctaveNoteCount) + suspended : semitones);
    }

    /// <summary>Whether a chord's target, in semitones above its root, is its third in any octave, between its second and its fourth, which the scale snaps to a minor or a major third.</summary>
    internal static bool IsThird(double semitones) => semitones.Mod(OctaveNoteCount) is > 2.5 and < 4.5;

    /// <summary>
    ///     Whether a chord's shape, its heights in octaves above its root, may be suspended to notes some semitones above its
    ///     root: it has a third and none of them, in any octave.
    /// </summary>
    internal static bool Suits(ImmutableArray<double> heights, params ReadOnlySpan<int> targets)
    {
        if (!heights.Any(x => IsThird(x * OctaveNoteCount)))
            return false;
        foreach (var height in heights)
        foreach (var target in targets)
            if (Math.Abs((height * OctaveNoteCount).Mod(OctaveNoteCount) - target) < 0.5)
                return false;
        return true;
    }

    /// <summary>
    ///     A pitched track's notes, over its events with the notes struck again at the changes of chord (<see cref="Struck" />).
    /// </summary>
    /// <param name="parts">The song's pitched parts, by their roles, which a note sounding as one is placed as.</param>
    private static EventTimeline<RealizedNote> RealizeStruck(
        PitchInstrumentTrack track,
        IReadOnlyDictionary<TrackRole, PitchInstrumentTrack> parts,
        EventStateTimelineMap<StateMap> raw,
        StateTimelineMap commonStateTimelineMap,
        ImmutableArray<double> changes,
        Func<double, Place> placeOf
    )
    {
        var merged = Merged(raw, track, commonStateTimelineMap);
        var events = Struck(track.Role, merged, placeOf);
        return RealizePitchTrack(track, parts, NoteStates(merged.WithEvents(events)), changes, placeOf);
    }

    /// <summary>
    ///     A track's notes with those it strikes again at a change of chord, from its state alone: a note of the chords or the
    ///     bass that would sound across a change of chord stops there and is struck again on the change, over the new chord,
    ///     as a player strikes a new chord where it comes: the bass's on the new root, as the bass lands most often, or on the
    ///     pedal held from it, and the chords' in the shape of their next note, which their pool picked for the new chord,
    ///     and over its figure's slots, voiced from the chord before; and the chords' at an inner line's step, their chord held with its root voice fallen
    ///     or its third suspended, in the shape their bar plays it in. Only where the track plays on within a bar of the
    ///     change, and for the chords where their next note is of the chord changed to or the change a step of their line: a
    ///     part that stops, for a rest or a section it sits out, only stops. Again until no note sounds across a change, as a
    ///     struck note may sound across the next. A note struck again plays the accent its own rhythm gives the change's place
    ///     (<see cref="BeatAccent.RestrikeAt(StateMap, Meter, double)" />). The readers before the notes of where the bass
    ///     sounds (<see cref="BassSounding" />), of the chord the band strikes (<see cref="BandAt" />) and of the chords a
    ///     suspension's steps sound (<see cref="InnerLines" />) read it here, as the realizer plays it.
    /// </summary>
    /// <param name="track">The track's notes and state, read over its definition's and the song's as the realizer reads them.</param>
    /// <param name="placeOf">Where a position is in the song's bars, its bar's meter and its beat in it.</param>
    internal static EventTimeline<StateMap> Struck(EventStateTimelineMap<StateMap> track, IInstrumentTrack definition, StateTimelineMap common, Func<double, Place> placeOf) =>
        Struck(definition.Role, Striking(track, definition, common), placeOf);

    /// <summary>
    ///     A track's notes over its own state, its definition's and the song's as the realizer reads them, its render state,
    ///     which <see cref="Struck(TrackRole, EventStateTimelineMap{StateMap}, Func{double, Place})" /> strikes from.
    /// </summary>
    internal static EventStateTimelineMap<StateMap> Striking(EventStateTimelineMap<StateMap> track, IInstrumentTrack definition, StateTimelineMap common) =>
        Merged(track, definition, common.OfScope(StateScope.Render));

    /// <summary>Where the song's chords change, in order, an inner line's steps among them.</summary>
    internal static ImmutableArray<double> ChangesOf(StateTimelineMap common) => [..common.GetStateTimeline(StateKinds.ChordChange).Select(x => x.Position)];

    /// <param name="merged">The track's notes over its state, its definition's and the song's, merged (<see cref="Striking" />).</param>
    internal static EventTimeline<StateMap> Struck(TrackRole role, EventStateTimelineMap<StateMap> merged, Func<double, Place> placeOf)
    {
        var events = merged.EventTimeline;
        if (!(role.PlaysChords() || role == TrackRole.Bass))
            return events;

        var changes = ChangesOf(merged.StateTimelineMap);
        // whether a change is an inner line's step, which holds its chord
        bool IsStep(double change) => merged.GetEffectiveStateMapAt(change).GetStateValue(CompositionStateKinds.InnerStep) > 0;
        // where the chord changed to is held to, its inner line's steps, which hold its root, part of it
        double HeldUntil(double change) =>
            changes.FirstOrDefault(x => x > change + 1e-9 && !IsStep(x), double.PositiveInfinity);
        // struck at the change at the accent its own rhythm gives the place (BeatAccent.RestrikeAt), open, a scratch's dead
        // stroke held into the change rung on the new chord
        TimelineItem<StateMap> At(StateMap note, double change) =>
            BeatAccent.RestrikeAt(note.Except([CompositionStateKinds.PalmMute]), placeOf(change).Meter, placeOf(change).Beat).ToTimelineItem(change);
        while (true)
        {
            var struck = new List<TimelineItem<StateMap>>();
            foreach (var (index, change) in Crossings(role, NoteStates(merged.WithEvents(events)), changes, placeOf))
            {
                // where the track plays on within a bar, as it played, not into another part's line, a solo's or a riff it
                // doubles
                if (index + 1 >= events.Count || events[index + 1].Position >= change + placeOf(change).Meter.BarDuration - 1e-9 || PlaysAnothersLine(events[index + 1].Value))
                    continue;

                // the bass's note sounding into a pedal struck again on the pedal's note, in the octave nearest it, as the pedal
                // holds from the change, a line it doubles among them, which the pedal holds under in place of the doubling
                // (KeyChange.Pedal), but a solo's
                if (role == TrackRole.Bass && merged.GetEffectiveStateMapAt(change).GetStateValue(CompositionStateKinds.PedalNote) is > 0 and var pedalled
                    && events[index].Value.GetStateValue(CompositionStateKinds.LineSolo) == 0)
                {
                    ChordContext ChordOf(StateMap state, double at) => GetChord(StateMap.Aggregate([state, merged.GetEffectiveStateMapAt(at)])).Chord;
                    var (sounding, chord) = (events[index], ChordOf(events[index].Value, change));
                    var pitch = LinePlacement.PitchOf(ChordOf(sounding.Value, sounding.Position), sounding.Value);
                    var pedal = pitch + ((pedalled - 1 - pitch).Mod(12) is var up && up > 6 ? up - 12 : up);
                    var step = LinePlacement.GetScaleStep(chord, pedal);
                    struck.Add(At(sounding.Value.Except([CompositionStateKinds.Doubled]).With(StateKinds.ScaleStep, step).With(StateKinds.Alteration, pedal - chord.GetPitch(step))
                        .With(CompositionStateKinds.Pedal, 1), change));
                    continue;
                }

                // nor another part's line, which holds its note as its line does
                if (PlaysAnothersLine(events[index].Value))
                    continue;

                var (note, next) = (events[index].Value, events[index + 1]);
                // the new root in the octave nearest the note it goes on from, by how far the root moved, read over the track's
                // whole state, the section's home among it, a line's step counting whole octaves of the scale
                if (role == TrackRole.Bass)
                {
                    int RootAt(double position) => merged.GetEffectiveStateMapAt(position).GetStateValue(StateKinds.ChordRoot);
                    var moved = (RootAt(change) - RootAt(events[index].Position)).Mod(Scales.StepCount);
                    moved -= moved > Scales.StepCount / 2 ? Scales.StepCount : 0;
                    var octave = (int)Math.Round((note.GetStateValue(StateKinds.ScaleStep) - moved) / (double)Scales.StepCount);
                    struck.Add(At(note.With(StateKinds.ScaleStep, octave * Scales.StepCount).With(StateKinds.Alteration, 0), change));
                    continue;
                }

                var heldUntil = HeldUntil(change);
                if (next.Position < heldUntil - 1e-9)
                    struck.Add(At(AsNext(note, next.Value), change));
                // and where the change is an inner line's step, the chord it holds with its root voice fallen a semitone or its
                // third suspended, each step sounding, cut by the next and struck again there, in the shape its bar plays the
                // held chord in: its next note's, where that comes in the bar before the line ends, or its own, where it is the bar's
                else if (IsStep(change))
                {
                    var place = placeOf(change);
                    bool InBar(double position) => position > change - place.Beat - 1e-9 && position < change - place.Beat + place.Meter.BarDuration - 1e-9;
                    if (InBar(next.Position) && next.Position < heldUntil - 1e-9)
                        struck.Add(At(AsNext(note, next.Value), change));
                    else if (InBar(events[index].Position))
                        struck.Add(At(note, change));
                }
            }

            if (struck.Count == 0)
                return events;
            events = EventTimeline.Create(events.Duration, [..events, ..struck]);
        }
    }

    /// <summary>
    ///     The notes, by their index, that would sound across a change of chord with no note on it, and the change, which
    ///     they stop at: by their own length (<see cref="Length" />), none for a held note nor a bass's pedal, which hold
    ///     across the change and are not struck again.
    /// </summary>
    /// <param name="notes">Every note's state, as a note reads it.</param>
    private static IEnumerable<(int Index, double Change)> Crossings(TrackRole role, EventTimeline<StateMap> notes, ImmutableArray<double> changes, Func<double, Place> placeOf)
    {
        for (var i = 0; i < notes.Count; i++)
        {
            var (position, state) = (notes[i].Position, notes[i].Value);
            var next = i + 1 < notes.Count ? notes[i + 1].Position : notes.Duration;
            var pedals = role == TrackRole.Bass && state.GetStateValue(CompositionStateKinds.Pedal) > 0;
            var unclipped = pedals || state.GetStateValue(StateKinds.HeldDuration) > 0 ? 0 : Length(state, next - position, placeOf(position).Meter.BarDuration);
            var change = position + UntilChange(changes, position);
            if (position + unclipped > change + 1e-9 && (i + 1 < notes.Count ? next : double.PositiveInfinity) > change + 1e-9)
                yield return (i, change);
        }
    }

    /// <summary>
    ///     A pitched track's notes: its chords each placed from the one before on the same instrument, and a line's as it was
    ///     placed, each within its instrument's range.
    /// </summary>
    /// <param name="changes">Where the song's chords change, in order.</param>
    private static EventTimeline<RealizedNote> RealizePitchTrack(
        PitchInstrumentTrack track,
        IReadOnlyDictionary<TrackRole, PitchInstrumentTrack> parts,
        EventTimeline<StateMap> eventStateTimelineMap,
        ImmutableArray<double> changes,
        Func<double, Place> placeOf
    )
    {
        // the chords are placed in order, each following from the one before on the same instrument, in its octaves: the
        // instrument the part plays there, but a note a section's form gives an instrument of its own and a solo's, which
        // play on the part's
        var leaders = new Dictionary<(int, int, int), VoiceLeader>();
        var home = GetRange(track);
        ((int Low, int High) Line, VoiceLeader Leader, (int Low, int High) Home, int Shift, int Ceiling) On(StateMap state)
        {
            var playing = state.GetStateValue(CompositionStateKinds.Instrument);
            // a note's own, a guitar doubling another's line in its register, whatever instrument its section's form gives it
            var switched = PlaysSwitch(state);
            // a copy in another part's sound on that part's instrument, an echo, placed as that part places its note there:
            // in its range, moved by its octaves on the instrument, tuned as it tunes it
            var part = switched && playing.Depth == StateDepths.Note && state.GetStateValue(CompositionStateKinds.SoundsAs) is var soundsAs and > 0 && parts.TryGetValue((TrackRole)(soundsAs - 1), out var other) ? other : null;
            var own = part ?? track;
            var (min, max, program) = switched
                ? (playing.Value.MinOctave, playing.Value.MaxOctave, playing.Value.Program)
                : (track.MinOctaveOffset, track.MaxOctaveOffset, track.InstrumentCode);
            // the part's own instrument's family tuned as it tunes it, another as it is
            var tuning = Registers.TuningOn(own, program);
            // a chord voiced in its octaves above the instrument's lowest note as tuned, an octave's width at least, led on
            // through a change of instrument in them, a line placed in its range within the instrument's
            var (absoluteMinOctave, octaveCount) = (min + ZeroOctaveOffset, max - min + 1);
            var top = (absoluteMinOctave + octaveCount) * OctaveNoteCount - 1;
            var floor = Math.Min(Math.Max(absoluteMinOctave * OctaveNoteCount, InstrumentRanges.Of(program).Low + tuning), top - OctaveNoteCount + 1);
            if (!leaders.TryGetValue((min, max, floor), out var leader))
                leaders[(min, max, floor)] = leader = new VoiceLeader(floor, top, notes => [..FitChordIntoRange(absoluteMinOctave, octaveCount, notes).Select(x => IntoRange(x, floor, top)).Distinct().Order()]);

            // a line on an instrument its section switches to placed in the part's range first and moved by the octaves
            // between their octaves, so that it keeps its shape, a run whole, a note's own placed in its register already
            var line = RangeOf(min, max, program, tuning);
            // and a raised line's no higher than its instrument's top and as far past it as a solo reaches
            var ceiling = InstrumentRanges.Of(program).High + tuning + Soloist.TopExtension;
            return part is not null || switched && playing.Depth != StateDepths.Note
                ? (line, leader, part is null ? home : GetRange(part), OctaveNoteCount * (min - own.MinOctaveOffset), ceiling)
                : (line, leader, line, 0, ceiling);
        }
        var items = eventStateTimelineMap.WithDurations().ToArray();
        var notes = new TimelineItem<RealizedNote>[items.Length];
        // a note's place in its pattern, which an arpeggio plays its chord's notes in turn by: on from the note before under the
        // same chord, and at a change begun again where the new chord holds the whole of its pattern over the notes it breaks
        // into, the pattern is another or its section's pattern starts again, so that a section played again plays as it did;
        // but a run's carried on into a chord too short to hold it, so that fast chords share a long run, the next playing on
        // where the one before left it, as an arpeggiator runs on through the changes, and a pattern anchored on the chord's
        // bass, an Alberti's, sounds it under every chord (Arpeggios.Runs), as a run's or a split's pass begins under each
        bool SameChord(int i) => UntilChange(changes, items[i - 1].Position) > items[i].Position - items[i - 1].Position + 1e-9;
        bool CarriesOn(int i, int broken)
        {
            var state = items[i].Value.Value;
            var pattern = Arpeggios.PatternOf(state);
            if (!Arpeggios.Runs(pattern) || state.GetStateValue(CompositionStateKinds.ArpeggioPass) != 0
                || Arpeggios.PatternOf(items[i - 1].Value.Value) != pattern
                || placeOf(items[i].Position).PatternBeat < placeOf(items[i - 1].Position).PatternBeat - 1e-9)
                return false;
            // the part's notes under the chord, from this one to the next change
            var end = items[i].Position + UntilChange(changes, items[i].Position);
            var under = 0;
            while (i + under < items.Length && items[i + under].Position < end - 1e-9)
                under++;
            return under < Arpeggios.Cycle(pattern, broken);
        }

        var place = 0;
        for (var i = 0; i < items.Length; i++)
        {
            var (range, voiceLeader, from, shift, ceiling) = On(items[i].Value.Value);
            notes[i] = RealizeNote(items[i], voiceLeader, track.Role, range, from, shift, ceiling, placeOf(items[i].Position), changes,
                broken => i > 0 && (SameChord(i) || CarriesOn(i, broken)) ? place + 1 : 0, out var placed);
            place = placed;
        }

        return EventTimeline.Create(eventStateTimelineMap.Duration, notes);
    }

    /// <summary>
    ///     A chord's note struck again at a change as its next note plays the new chord: in its shape, and broken over the
    ///     slots of its figure, a section's that the note held into from another may not have (<see cref="ArpeggioSlots" />).
    /// </summary>
    private static StateMap AsNext(StateMap note, StateMap next) =>
        note.OnShapeOf(next).Except([CompositionStateKinds.ArpeggioSlots]).MergeWith(next.Subset([CompositionStateKinds.ArpeggioSlots]));

    /// <summary>
    ///     Whether a note plays another part's line, a solo's on any part or a line it doubles, as the rhythm part or the
    ///     bass plays the riff, so that it sounds as its line does, held across a change of chord rather than struck again.
    /// </summary>
    internal static bool PlaysAnothersLine(StateMap state) =>
        state.GetStateValue(CompositionStateKinds.LineSolo) == 1
        || state.GetStateValue(CompositionStateKinds.Doubled) is var source and > 0 && ((TrackRole)(source - 1)).PlaysLine();

    /// <summary>A drum's hits, each of the sound its note names or its articulation's walk picks.</summary>
    private static EventTimeline<RealizedNote> RealizePercussionTrack(PercussionInstrumentTrack track, EventTimeline<StateMap> noteTimeline)
    {
        if (track.Sounds.IsEmpty)
            throw new ArgumentException("Articulation codes cannot be empty", nameof(track));

        return EventTimeline.Create(noteTimeline.Duration, noteTimeline.Select(RealizeHit));

        TimelineItem<RealizedNote> RealizeHit(TimelineItem<StateMap> timelineItem)
        {
            var stateMap = timelineItem.Value;
            var articulationOffset = stateMap.GetStateValue(StateKinds.ArticulationOffset);
            var noteVelocity = BeatAccent.VelocityOf(stateMap);

            var fixedIndex = stateMap.GetStateValue(StateKinds.ArticulationIndex);
            // a note may name its sound, as a fill does; a drum that strikes plays its stroke; otherwise the walk of the
            // articulation picks it
            var stroke = stateMap.GetStateValue(StateKinds.DrumStroke);
            var articulationIndex = fixedIndex > 0 ? Math.Min(fixedIndex, track.Sounds.Length) - 1
                : stroke.IsSet ? stroke.Value
                : articulationOffset.ToIndex(track.Sounds.Length);
            // struck as hard as the note is, whatever its sound, which the sound set makes as loud as it is
            var sound = track.Sounds[articulationIndex];
            return new RealizedNote([sound.Code], noteVelocity, PercussionNoteDuration, BeatAccent.Realized(stateMap, noteVelocity)).ToTimelineItem(timelineItem.Position);
        }
    }

    /// <summary>
    ///     Whether a note leaves its chord's root out, to the bass: the chords part's struck or rolled chord, not open nor a
    ///     line, voiced rootless where a bass sounds (<see cref="ChordVoicing" />, <see cref="RootlessVoicings" />).
    /// </summary>
    internal static bool LeavesRoot(TrackRole role, StateMap state) =>
        role == TrackRole.Chords && !PlaysAnothersLine(state) && state.GetStateValue(CompositionStateKinds.OpenChords) == 0
        && Arpeggios.PatternOf(state) is ArpeggioPattern.None or ArpeggioPattern.Roll
        && state.GetStateValue(StateKinds.ChordRootless) > 0 && state.GetStateValue(CompositionStateKinds.BassSounds) > 0;

    /// <summary>
    ///     How long a note sounds by its own state, before a change of chord or the next note cuts it: towards the next note of
    ///     its track by its length's factor, a gap longer than a bar silence it is not held through, and no longer than a bar,
    ///     as a note of the track's own length may be in a short one, such as a whole note in 3/4.
    /// </summary>
    /// <param name="gap">How far its track's next note is, in beats.</param>
    private static double Length(StateMap stateMap, double gap, double bar)
    {
        // a looping part's note as long as its section's course has it, a share of the way to its next, no shorter than a 32nd
        // or the way itself (SectionCourses.Gate)
        if (stateMap.GetStateValue(CompositionStateKinds.GateLength) is var gate and > 0)
            return Math.Max(gate * Math.Min(gap, bar), Math.Min(Math.Min(gap, bar), SectionCourses.Shortest));
        var quarterNoteDuration = QuarterNoteDuration(stateMap.GetStateValue(StateKinds.QuarterNoteDurationPower));
        var nextNoteDurationFactor = NextNoteDurationFactor(stateMap.GetStateValue(StateKinds.NextNoteDurationFactor));
        return Math.Min(Math.Min(gap, bar).WeightedAverage(nextNoteDurationFactor, quarterNoteDuration), bar);
    }

    /// <summary>How far towards its next note a note's length goes, from 0, a quarter note's own, to 1, the whole way, as its kind's sum is read (<see cref="StateKinds.NextNoteDurationFactor" />).</summary>
    internal static double NextNoteDurationFactor(double sum) => sum.BounceInBounds(0, 1);

    /// <summary>A note's own length, in beats, from a 16th to a whole note, as its power's sum is read (<see cref="StateKinds.QuarterNoteDurationPower" />).</summary>
    internal static double QuarterNoteDuration(double power) => power.BounceInBounds(-2, 2).Pow2();

    /// <summary>
    ///     Where a bass's own notes sound the chords' roots, from each note's start to its end, as the realizer plays them:
    ///     each note it strikes, those it strikes again at a change among them (<see cref="Struck" />), a held note for its
    ///     hold and any other by its own length, ending by its next note and where the chord changes; a note of another part's
    ///     line it plays, a solo's or a riff it doubles (<see cref="PlaysAnothersLine" />), and a pedal's, which holds one note
    ///     under chords of other roots, left out, as they sound no roots.
    /// </summary>
    /// <param name="track">The bass's notes and state, read over its definition's and the song's as the realizer reads them.</param>
    /// <param name="placeOf">Where a position is in the song's bars, its bar's meter and its beat in it.</param>
    internal static IEnumerable<(double From, double To)> BassSounding(EventStateTimelineMap<StateMap> track, IInstrumentTrack definition, StateTimelineMap common,
        Func<double, Place> placeOf)
    {
        var merged = Striking(track, definition, common);
        var changes = ChangesOf(merged.StateTimelineMap);
        foreach (var note in NoteStates(merged.WithEvents(Struck(definition.Role, merged, placeOf))).WithDurations())
        {
            var (position, (gap, state)) = (note.Position, note.Value);
            if (PlaysAnothersLine(state) || state.GetStateValue(CompositionStateKinds.Pedal) > 0)
                continue;
            var held = state.GetStateValue(StateKinds.HeldDuration);
            var bar = placeOf(position).Meter.BarDuration;
            yield return (position, position + (held > 0 ? held : Math.Min(Math.Min(Length(state, gap, bar), Math.Min(gap, bar)), UntilChange(changes, position))));
        }
    }

    /// <summary>How long from a position until the chords next change, or for ever where they do not.</summary>
    private static double UntilChange(ImmutableArray<double> changes, double position)
    {
        foreach (var change in changes)
            if (change > position + 1e-9)
                return change - position;

        return double.PositiveInfinity;
    }

        /// <summary>A pitched note: its chord, its length, and its pitches, as the track's line places them.</summary>
    /// <param name="range">The range a line's note is placed in, its instrument's there.</param>
    /// <param name="home">The range a line's note is placed in first, its part's where its section switches it to another instrument, else <paramref name="range" />.</param>
    /// <param name="shift">The semitones a line's note moves by from <paramref name="home" />, the octaves between the part's and the instrument's.</param>
    /// <param name="ceiling">The highest a raised line's range reaches, its instrument's top and as far past it as a solo reaches (<see cref="Soloist.TopExtension" />).</param>
    /// <param name="placeFor">The note's place in its pattern, by the notes its chord breaks into, one where it is not broken.</param>
    /// <param name="place">The place it played at, which the next note goes on from.</param>
    private static TimelineItem<RealizedNote> RealizeNote(
        TimelineItem<WithDuration<StateMap>> timelineItemWithDuration,
        VoiceLeader voiceLeader,
        TrackRole role,
        (int Low, int High) range,
        (int Low, int High) home,
        int shift,
        int ceiling,
        Place at,
        ImmutableArray<double> changes,
        Func<int, int> placeFor,
        out int place
    )
    {
        var position = timelineItemWithDuration.Position;
        var bar = at.Meter.BarDuration;
        // a note is held towards the next note of its track, but a gap longer than a bar is silence, such as a bar in
        // which the track does not play, and the note is not held through it
        var nextNoteDuration = Math.Min(timelineItemWithDuration.Value.Duration, bar);
        var stateMap = timelineItemWithDuration.Value.Value;

        var (scaleOffsets, chordRootNoteIndex, chord) = GetChord(stateMap);

        // the chord notes, in scale steps above the root
        var chordSteps = SnapChordToScale(scaleOffsets, chordRootNoteIndex, ChordTargets(stateMap));

        var noteVelocity = BeatAccent.VelocityOf(stateMap);
        var duration = Length(stateMap, timelineItemWithDuration.Value.Duration, bar);
        // a melody sings one note at a time, so a note ends by the next, unless it is held, as a phrase's last note is
        var heldDuration = stateMap.GetStateValue(StateKinds.HeldDuration);
        // a bass's pedal, which holds its note through the chords' changes, to its next note
        var pedals = role == TrackRole.Bass && stateMap.GetStateValue(CompositionStateKinds.Pedal) > 0;
        // a line's, its role's own or another part's it plays (PlaysAnothersLine), held as its line holds, the bass's own
        // alone ending where the chord changes; a pad's pedal a line's note, its open fifth over it (SectionPedals)
        var anothers = PlaysAnothersLine(stateMap);
        var isLine = role.PlaysLine() || anothers || stateMap.GetStateValue(CompositionStateKinds.Pedal) > 0;
        if (heldDuration > 0)
            duration = heldDuration;
        else if (isLine && (role != TrackRole.Bass || anothers))
            duration = Math.Min(duration, nextNoteDuration);
        else
            // a note that plays the chord, the chords' or the bass's, ends where the chord changes, rather than sound the
            // old chord over the new; a melody's may, as a suspension does; the bass's by its next note too, one at a time
            duration = pedals ? Math.Min(duration, nextNoteDuration) : Math.Min(role == TrackRole.Bass ? Math.Min(duration, nextNoteDuration) : duration, UntilChange(changes, position));

        int ToNote(int stepAboveRoot) => chord.GetPitch(stepAboveRoot);
        // a chord part a genre moves an octave down plays no third nor colour (Registers.WithinInstrument)
        var open = !isLine && stateMap.GetStateValue(CompositionStateKinds.OpenChords) > 0;

        // a raised line's note and range an octave or more above the track's (CompositionStateKinds.LineRaise), its range's
        // top within its instrument's and as far as a solo reaches past it, as a solo's note raised past its part's octaves
        // is, so that a power chord's fifth over it stays there too
        var raise = OctaveNoteCount * stateMap.GetStateValue(CompositionStateKinds.LineRaise);
        range = (range.Low + raise, raise > 0 ? Math.Max(range.Low + raise, Math.Min(range.High + raise, ceiling)) : range.High);

        // a line's note in the track's range, moved by octaves where its step lands outside it over a chord other than
        // the one it was placed over
        int InRange(int note) => IntoRange(note, range.Low, range.High);

        // a rootless chord's root left to the bass where one sounds under the chords part, its struck or rolled chord the
        // rest of its notes, a broken chord's pattern playing its root as it would (ChordVoicing, RootlessVoicings); a root
        // voice an inner line moves no longer the root, and kept
        var arpeggio = Arpeggios.PatternOf(stateMap);
        var voiced = LeavesRoot(role, stateMap) ? [..chordSteps.Where(x => x.Mod(Scales.StepCount) != 0)] : chordSteps;

        // how a track plays its chord is its role's: a line, the melody's or the bass's, the note placed for it before,
        // as its scale step above the chord's root and its alteration; the chords the whole chord, led from the one before
        ImmutableArray<int> notes = role switch
        {
            _ when isLine => [InRange(IntoRange(ToNote(stateMap.GetStateValue(StateKinds.ScaleStep)) + stateMap.GetStateValue(StateKinds.Alteration) + raise, home.Low + raise, home.High + raise) + shift)],
            // a part playing its chords open their root and its perfect fifth, as a power chord is never diminished
            TrackRole.Chords or TrackRole.Rhythm or TrackRole.Pad => voiceLeader.Place(
                open ? [ToNote(0), ToNote(0) + PerfectFifth] : [..voiced.Select(ToNote)],
                ToNote(0),
                open || stateMap.GetStateValue(StateKinds.ChordVoicingFixed) > 0,
                stateMap.GetStateValue(StateKinds.VoiceLeading),
                stateMap.GetStateValue(StateKinds.ChordVoicingReset)
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(role), role, "A pitched track plays the chords, the melody, the bass or a pad.")
        };

        // a riff in power chords plays its note, the perfect fifth over it whatever the scale, as a power chord is never
        // diminished, and its octave where the range has it; at the top of its range, where the fifth is not, the shape an
        // octave down, its note the octave on top, as a guitar plays it lower on the neck; its landing on a chord a power
        // chord too, as a guitar hits one with the crash (LineChords)
        var voices = stateMap.GetStateValue(CompositionStateKinds.LineVoices);
        if (isLine && stateMap.GetStateValue(CompositionStateKinds.PowerChord) > 0)
            notes = notes[0] + PerfectFifth > range.High && notes[0] - OctaveNoteCount >= range.Low
                ? [notes[0], notes[0] - OctaveNoteCount, notes[0] - OctaveNoteCount + PerfectFifth]
                : [notes[0], ..new[] { notes[0] + PerfectFifth, notes[0] + OctaveNoteCount }.Where(x => x <= range.High)];
        // a line's stacked note, a solo's or a riff's, plays its note on top and the chord's under it, from a minor third down so that its note
        // stays clear, where its note is the chord's, and alone where not, or the chord's shape from its top down, planed
        // with the line whatever its note; a chord's notes in no octave of their own
        else if (isLine && voices > 1)
            notes = [notes[0], ..Stack(notes[0], voices - 1, stateMap).Where(x => x >= range.Low)];
        // a line in octaves plays its note and the note an octave above, or below where above would leave the range, its
        // own first
        else if (isLine && stateMap.GetStateValue(CompositionStateKinds.Octave) > 0)
            notes = notes[0] + OctaveNoteCount <= range.High ? [notes[0], notes[0] + OctaveNoteCount]
                : notes[0] - OctaveNoteCount >= range.Low ? [notes[0], notes[0] - OctaveNoteCount]
                : notes;

        // a broken chord plays one of its notes, by its pattern and its place in it, for as many notes as it breaks into, the
        // colour its part lays on it among them; a rolled one whole, its colour too, which the articulations roll in 8ths
        // (Articulations.ThreeFingerRoll); another note its place as a note of one
        var colour = open ? ChordColour.None : (ChordColour)stateMap.GetStateValue(CompositionStateKinds.Colour).Value;
        if (role.PlaysChords() && !isLine && arpeggio == ArpeggioPattern.Roll)
        {
            notes = [..Arpeggios.Coloured(notes, stateMap, ToNote(0), colour)];
            place = placeFor(1);
        }
        else if (role.PlaysChords() && !isLine && arpeggio != ArpeggioPattern.None)
        {
            // over its section's slots where its pattern keeps to them, so that every chord of the section breaks alike
            var broken = Arpeggios.Coloured(notes, stateMap, ToNote(0), colour);
            int? slots = stateMap.GetStateValue(CompositionStateKinds.ArpeggioSlots) is { IsSet: true } kept && Arpeggios.Slotted(arpeggio) ? kept.Value : null;
            place = placeFor(slots ?? broken.Length);
            // within the part's range, as its chords are voiced, the slots slid down the chord's octaves where its ladder would
            // pass its top, so that a broken chord does not climb into a lead's register
            notes = [Arpeggios.Pick(arpeggio, broken, place, at.PatternBeat, at.OnPulse, at.Pulse, ToNote(0), stateMap.GetStateValue(CompositionStateKinds.ArpeggioOrder).Value, at.Meter, at.Beat, slots,
                (range.Low, range.High))];
        }
        else
            place = placeFor(1);

        return new RealizedNote(notes, noteVelocity, duration, BeatAccent.Realized(stateMap, noteVelocity)).ToTimelineItem(position);
    }

    /// <summary>
    ///     The notes a line's stacked note plays under its own, from the highest down: the band's chord's where its note is
    ///     the chord's, none where not, or the chord's shape's from its top down where it planes.
    /// </summary>
    private static IEnumerable<int> Stack(int top, int count, StateMap stateMap)
    {
        var (chord, steps, classes) = GetChordNotes(stateMap);
        if (stateMap.GetStateValue(CompositionStateKinds.LinePlanes) > 0)
        {
            // the shape in close position, its highest note on the line's
            var heights = steps.Select(x => (chord.GetPitch(x) - chord.GetPitch(0)).Mod(OctaveNoteCount)).Distinct().OrderDescending().ToArray();
            return heights.Skip(1).Select(x => top - (heights[0] - x)).Take(count);
        }

        return classes.Contains(top.Mod(OctaveNoteCount))
            ? Enumerable.Range(MinStackGap, OctaveNoteCount).Select(x => top - x).Where(x => classes.Contains(x.Mod(OctaveNoteCount))).Take(count)
            : [];
    }

    /// <summary>How far under a stacked note its chord's notes start, in semitones: a minor third, so that a note beside the chord's stays clear of them.</summary>
    private const int MinStackGap = 3;

    /// <summary>
    ///     The chord a stored line's note plays over at its place, as a note there reads its state: its own, its track's,
    ///     its definition's and the song's.
    /// </summary>
    internal static ChordContext ChordAt(StateMap note, double position, EventStateTimelineMap<StateMap> track, IInstrumentTrack definition, StateTimelineMap common) =>
        GetChord(StateAt(note, position, track, definition, common)).Chord;

    /// <summary>
    ///     The chords part's chord at a place as it strikes it there, for a line to keep to: the state of its note struck at or
    ///     before it since the chord changed, those it strikes again at a change among them (<see cref="Struck" />), read as a
    ///     note there reads it, over the chords' own track and definition; none where it strikes no shaped chord since.
    /// </summary>
    /// <param name="placeOf">Where a position is in the song's bars, its bar's meter and its beat in it.</param>
    internal static Func<double, StateMap?> BandAt(EventStateTimelineMap<StateMap> chords, IInstrumentTrack definition, StateTimelineMap common, Func<double, Place> placeOf)
    {
        var struck = new Lazy<EventTimeline<StateMap>>(() => Struck(chords, definition, common, placeOf));
        return BandAt(() => struck.Value, chords, definition, common);
    }

    /// <param name="struck">The chords part's notes with those it strikes again (<see cref="Struck" />).</param>
    internal static Func<double, StateMap?> BandAt(Func<EventTimeline<StateMap>> struck, EventStateTimelineMap<StateMap> chords, IInstrumentTrack definition, StateTimelineMap common)
    {
        var held = HeldChanges(common.OfScope(StateScope.Render));
        return position =>
        {
            var since = held.LastOrDefault(x => x <= position + 1e-9);
            if (struck().LastOrDefault(x => x.Position <= position + 1e-9) is not { Value: { } note } at || at.Position < since - 1e-9)
                return null;
            var state = StateAt(note, position, chords, definition, common);
            return state.GetStateValue(StateKinds.ChordNotePitchOffsets).IsDefaultOrEmpty ? null : state;
        };
    }

    /// <summary>
    ///     Where the song's chords change, in order, but at an inner line's steps: a step is no new chord, so that the note
    ///     struck since the chord changed names the band's chord through its steps, read in the step's state, its third
    ///     suspended or its root fallen.
    /// </summary>
    internal static double[] HeldChanges(StateTimelineMap common) =>
        [..common.GetStateTimeline(StateKinds.ChordChange).Select(x => x.Position).Where(x => common.GetEffectiveStateMapAt(x).GetStateValue(CompositionStateKinds.InnerStep) == 0)];

    /// <summary>A pitch moved by whole octaves into a range, the fewest it takes, up past its low end or down past its high.</summary>
    internal static int IntoRange(int pitch, int low, int high) =>
        pitch < low ? pitch + OctaveNoteCount * (int)Math.Ceiling((low - pitch) / (double)OctaveNoteCount)
        : pitch > high ? pitch - OctaveNoteCount * (int)Math.Ceiling((pitch - high) / (double)OctaveNoteCount)
        : pitch;

    /// <summary>A stored note's state at its place, as the realizer reads it: its own, its track's, its definition's and the song's.</summary>
    internal static StateMap StateAt(StateMap note, double position, EventStateTimelineMap<StateMap> track, IInstrumentTrack definition, StateTimelineMap common) =>
        StateMap.Aggregate([note, track.GetEffectiveStateMapAt(position), definition.StateMap.OfScope(StateScope.Render), common.GetEffectiveStateMapAt(position)]);

    /// <summary>
    ///     The chord a note is played over: the scale, with the steps the note's bar raises, the chord root's step in
    ///     it, and the pitch of every step counted from the root, in the key and the octave.
    /// </summary>
    internal static (ImmutableArray<int> ScaleOffsets, int RootIndex, ChordContext Chord) GetChord(StateMap stateMap)
    {
        var scaleOffsets = stateMap.GetStateValue(StateKinds.ScaleOffsets);
        if (scaleOffsets.IsEmpty)
            scaleOffsets = ChromaticScaleOffsets;
        if (stateMap.GetStateValue(StateKinds.ScaleAlterations) is { IsSet: true } altered)
            scaleOffsets = AlterScaleSteps(scaleOffsets, altered.Value);

        // the chord root, in scale steps
        var rootIndex = stateMap.GetStateValue(StateKinds.ChordRoot);
        // a chord moved by semitones, every note over it with it
        var basePitch = stateMap.GetStateValue(StateKinds.KeyOffset) + stateMap.GetStateValue(StateKinds.ChordShift);
        return (scaleOffsets, rootIndex, new ChordContext(step => basePitch + GetScalePitch(scaleOffsets, rootIndex + step), rootIndex));
    }

    /// <summary>
    ///     The scale with its steps raised or lowered a semitone as given (<see cref="ChordScale" />). The scale must stay in
    ///     order within the octave: a step cannot be moved onto the next one.
    /// </summary>
    internal static ImmutableArray<int> AlterScaleSteps(ImmutableArray<int> scaleOffsets, StepAlterations alterations) =>
        TryAlterScaleSteps(scaleOffsets, alterations)
        ?? throw new ArgumentException($"Moving the steps {alterations} of the scale {string.Join(", ", scaleOffsets)} puts it out of order.", nameof(alterations));

    /// <summary>The scale with its steps raised and lowered (<see cref="AlterScaleSteps" />); none where it falls out of order.</summary>
    internal static ImmutableArray<int>? TryAlterScaleSteps(ImmutableArray<int> scaleOffsets, StepAlterations alterations)
    {
        if (alterations == StepAlterations.None)
            return scaleOffsets;

        var offsets = scaleOffsets.Select((x, step) => x + alterations.By(step)).ToArray();

        for (var i = 0; i < offsets.Length; i++)
            if (offsets[i] < 0 || offsets[i] >= OctaveNoteCount || i > 0 && offsets[i] <= offsets[i - 1])
                return null;

        return [..offsets];
    }

    /// <summary>
    ///     The chord's notes, in scale steps above its root, ascending. Every target, in semitones above the root's
    ///     pitch, goes to the scale note nearest to it, the lowest target first and the lower note on a tie, so the
    ///     same chord takes the scale's own shape in any scale. A target whose nearest note is already taken goes to the
    ///     free one of that note's two neighbours that is nearer, and a target with neither left is dropped.
    /// </summary>
    internal static ImmutableArray<int> SnapChordToScale(
        ImmutableArray<int> scaleOffsets,
        int rootIndex,
        IEnumerable<double> targets
    )
    {
        if (scaleOffsets.IsEmpty)
            throw new ArgumentException("Scale offsets cannot be empty.", nameof(scaleOffsets));

        var rootPitch = GetScalePitch(scaleOffsets, rootIndex);
        double Distance(int step, double target) =>
            Math.Abs(GetScalePitch(scaleOffsets, rootIndex + step) - rootPitch - target);

        // a chord's few notes, so a list looked through rather than a sorted set, and put in order at the end
        var ordered = targets.ToArray();
        Array.Sort(ordered);
        var steps = new List<int>(ordered.Length);
        foreach (var target in ordered)
        {
            var nearest = FindNearestStep(scaleOffsets, rootIndex, rootPitch, target);
            if (!steps.Contains(nearest))
            {
                steps.Add(nearest);
                continue;
            }

            var (closer, further) = Distance(nearest - 1, target) <= Distance(nearest + 1, target)
                ? (nearest - 1, nearest + 1)
                : (nearest + 1, nearest - 1);
            if (!steps.Contains(closer))
                steps.Add(closer);
            else if (!steps.Contains(further))
                steps.Add(further);
        }

        steps.Sort();
        return [..steps];
    }

    private static int FindNearestStep(ImmutableArray<int> scaleOffsets, int rootIndex, int rootPitch, double target)
    {
        // the scale's pitches rise with its steps, so the nearest step is within a scale's length of the step an even
        // division of the octave would give
        var length = scaleOffsets.Length;
        var guess = (int)Math.Floor(target / OctaveNoteCount * length);
        var nearest = guess - length;
        var nearestDistance = double.MaxValue;
        for (var step = guess - length; step <= guess + length; step++)
        {
            var distance = Math.Abs(GetScalePitch(scaleOffsets, rootIndex + step) - rootPitch - target);
            if (distance < nearestDistance)
            {
                nearest = step;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    /// <summary>The pitch of a scale step, in semitones above the scale's first note in octave 0.</summary>
    private static int GetScalePitch(ImmutableArray<int> scaleOffsets, int step)
    {
        var (octave, degree) = step.ToPeriodRemainder(scaleOffsets.Length);
        return scaleOffsets[degree] + octave * OctaveNoteCount;
    }

    /// <summary>
    ///     The chord moved into the track's range as a whole, by the octaves that bring its lowest note where
    ///     <see cref="FixNoteOffset" /> would, so it keeps its voicing. A note still above the range comes down by
    ///     octaves, and one that lands on another note of the chord is dropped.
    /// </summary>
    internal static ImmutableArray<int> FitChordIntoRange(int absoluteMinOctave, int octaveCount, ImmutableArray<int> notes)
    {
        if (notes.IsEmpty)
            return [];

        var lowestNote = notes.Min();
        var shift = FixNoteOffset(absoluteMinOctave, octaveCount, lowestNote) - lowestNote;
        var maxNote = (absoluteMinOctave + octaveCount) * OctaveNoteCount - 1;

        var result = new SortedSet<int>();
        foreach (var note in notes.Order())
        {
            var fittedNote = note + shift;
            while (fittedNote > maxNote)
                fittedNote -= OctaveNoteCount;
            result.Add(fittedNote);
        }

        return [..result];
    }

    private static int ToIndex(this double offset, int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);

        return length > 1
            ? offset
                .ToIndexOverLength(length)
                .Mod(length)
            : 0;
    }

    private static int ToIndexOverLength(this double offset, int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);

        // to the nearest step, halves away from zero, so that small offsets either way stay put
        return (int)Math.Round(offset * length, MidpointRounding.AwayFromZero);
    }

    // each value is rounded before summing, so that every layer shifts a pattern by a whole step, a small offset of one
    // layer never tipping another's over into the next step
    private static int ToIndex(this ImmutableArray<double> offset, int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);

        return length > 1
            ? offset
                .Sum(x => x.ToIndex(length))
                .Mod(length)
            : 0;
    }

    private static (int periodIndex, int remainder) ToPeriodRemainder(this int offset, int periodLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(periodLength);

        var remainder = offset.Mod(periodLength);
        var periodIndex = (offset - remainder) / periodLength;
        return (periodIndex, remainder);
    }

    internal static int FixNoteOffset(int absoluteMinOctave, int octaveCount, int noteOffset)
    {
        if (absoluteMinOctave is < 0 or > 10)
            throw new ArgumentOutOfRangeException(nameof(absoluteMinOctave), "Min octave must be between 0 and 10");

        var absoluteMaxOctave = absoluteMinOctave + octaveCount - 1;
        if (octaveCount < 1 || absoluteMaxOctave > 10)
            throw new ArgumentOutOfRangeException(
                nameof(octaveCount),
                "Octave count must be between 1 and 11-absoluteMinOctave."
            );

        var octaveNote = noteOffset.Mod(OctaveNoteCount);
        if (octaveCount == 1)
            return octaveNote + absoluteMinOctave * OctaveNoteCount;

        var noteOctave = (noteOffset - octaveNote) / OctaveNoteCount;
        var fixedOctaveOffset = noteOctave.BounceInBounds(absoluteMinOctave, absoluteMaxOctave);
        return fixedOctaveOffset * OctaveNoteCount + octaveNote;
    }
}
