using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     A note of a line to place: the note, its state as <c>Realizer</c> reads it, and the chord it plays over, as the
///     scale's steps above the chord's root, the chord's notes among them, and their pitch classes.
/// </summary>
internal sealed record LineNote(
    TimelineItem<StateMap> Note,
    StateMap State,
    ChordContext Chord,
    ImmutableArray<int> Steps,
    IReadOnlySet<int> Classes
)
{
    public double Position => Note.Position;
}

/// <summary>
///     Where a line's notes are placed, the melody's and the bass's, before <c>Realizer</c>: its notes in order over
///     their chords, for the line's rules to place one after another, and every placed note kept as its scale step
///     above its chord's root, and the semitones it is raised or lowered from it, which <c>Realizer</c> plays.
/// </summary>
internal static class LinePlacement
{
    private const int OctaveNoteCount = 12;

    /// <summary>A track's notes in order, each over the chord it plays, as <c>Realizer</c> works them out.</summary>
    /// <param name="common">The state every track shares, such as the chords and the key.</param>
    public static ImmutableArray<LineNote> GetNotes(EventStateTimelineMap<StateMap> track, IInstrumentTrack definition, StateTimelineMap common)
    {
        var states = Realizer.GetNoteStates(track, definition, common);
        return
        [
            ..track.EventTimeline.Zip(states).Select(x =>
                {
                    var (note, state) = x;
                    var (chord, steps, classes) = Realizer.GetChordNotes(state.Value);
                    return new LineNote(note, state.Value, chord, steps, classes);
                }
            )
        ];
    }

    /// <summary>
    ///     The notes placed at the pitches given, each kept as its scale step above its chord's root and, off the scale,
    ///     the semitones it is raised or lowered from the step nearest it.
    /// </summary>
    public static EventTimeline<StateMap> Store(double duration, IEnumerable<(LineNote Note, int Pitch)> placed)
    {
        return EventTimeline.Create(
            duration,
            placed.Select(x =>
                {
                    var step = GetScaleStep(x.Note.Chord, x.Pitch);
                    var alteration = x.Pitch - x.Note.Chord.GetPitch(step);
                    var value = x.Note.Note.Value.With(StateKinds.ScaleStep, step);
                    return (alteration == 0 ? value : value.With(StateKinds.Alteration, alteration)).ToTimelineItem(x.Note.Position);
                }
            )
        );
    }

    /// <summary>A stored line's note's pitch over its chord: its scale step's, raised or lowered by its alteration.</summary>
    internal static int PitchOf(ChordContext chord, StateMap note) => chord.GetPitch(note.GetStateValue(StateKinds.ScaleStep)) + note.GetStateValue(StateKinds.Alteration);

    /// <summary>
    ///     A line's scale step, counted from its chord's root, moved off the third its chord leaves out, a sus chord's or one
    ///     an inner line suspends, to the chord's note beside it that sounds in its place, its fourth, or its second where it
    ///     has no fourth, in the step's octave, as a line keeps to the chord the band plays; any other step as it is, and the
    ///     third of a chord that has neither, a power chord's, which a line may sound.
    /// </summary>
    /// <param name="chord">The chord's notes, in scale steps above its root, as <c>Realizer</c> reads them (<see cref="Realizer.GetChordNotes" />); none where no chord sounds.</param>
    internal static int OffMissingThird(int step, IEnumerable<int> chord) => InPlaceOfMissingThird(step, chord).DefaultIfEmpty(step).First();

    /// <summary>
    ///     The steps a chord sounds in place of the third it leaves out where a line's step is that third, its fourth first,
    ///     then its second, in the step's octave (<see cref="OffMissingThird" />); none where the step is no third, or the
    ///     chord has its third or neither; the chord read only where the step is a third, as a caller may read it lazily.
    /// </summary>
    internal static IEnumerable<int> InPlaceOfMissingThird(int step, IEnumerable<int> chord)
    {
        if (step.Mod(Scales.StepCount) != 2)
            yield break;
        var shape = chord.Select(x => x.Mod(Scales.StepCount)).ToHashSet();
        if (shape.Contains(2))
            yield break;
        if (shape.Contains(3))
            yield return step + 1;
        if (shape.Contains(1))
            yield return step - 1;
    }

    /// <summary>The scale step of a note, counted from the chord's root: the step whose note is nearest it.</summary>
    internal static int GetScaleStep(ChordContext chord, int note)
    {
        // a scale step is between one and a few semitones, so the step is near the note's distance in sevenths of
        // an octave
        var guess = (int)Math.Round((note - chord.Root) * (double)Scales.StepCount / OctaveNoteCount);
        return Enumerable.Range(guess - 4, 9).MinBy(x => Math.Abs(chord.GetPitch(x) - note));
    }
}
