using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Core.Composition;

/// <summary>
///     Where the pitched parts sit: every part's octaves, as drawn, kept within its instrument's range
///     (<see cref="InstrumentRanges" />), an octave counted where half of it or more is the instrument's, and the melody
///     over the chords, its singable middle a fourth or more above theirs, the one further from where it sits best
///     moved by an octave where its instrument has one, the other otherwise, as an arranger keeps the tune on top.
/// </summary>
public static class Registers
{
    /// <summary>The octave of a part's range note 0 sits in, as the octave offsets count from (<see cref="Realizer" />).</summary>
    private const int ZeroOctave = 5;

    /// <summary>How far the melody's middle sits above the chords' at least, in semitones: a fourth.</summary>
    public const int MelodyOverChords = 5;

    /// <summary>How many times the melody and the chords are moved apart by an octave at most.</summary>
    private const int Moves = 2;

    /// <summary>Where the melody's middle sits best, C5, and the chords', D4, which the one further from its own moves from first.</summary>
    public const int MelodyCentre = 72, ChordsCentre = 62;

    /// <summary>The octaves, as offsets, an instrument plays: those of which half or more is in its range.</summary>
    public static (int Low, int High) OctavesOf(int program)
    {
        var (low, high) = InstrumentRanges.Of(program);
        // the lowest whose top six notes are in its range, and the highest whose bottom six are
        return ((int)Math.Ceiling((low - 6) / 12.0) - ZeroOctave, (int)Math.Floor((high - 5) / 12.0) - ZeroOctave);
    }

    /// <summary>
    ///     A part's octaves, as drawn, moved within its instrument's, as many as it has room for; both moved an octave where a
    ///     genre's register for the part is at its lowest quarter or its highest (<see cref="GenreChoices.Register" />), as
    ///     a guitar tuned down plays, or a bass up high; a chord part moved down playing its chords open, root and fifth, as a
    ///     guitar's low strings do, a third down there a blur (<see cref="CompositionStateKinds.OpenChords" />).
    /// </summary>
    public static PitchInstrumentTrack WithinInstrument(PitchInstrumentTrack part, Genre genre) => WithinInstrument(
        part.Role.PlaysChords() && OctavesOf(genre, part.Role) < 0
            ? new PitchInstrumentTrack(part.StateMap.MergeWith(StateMap.FromStates([CompositionStateKinds.OpenChords.CreateState(1)])), part.InstrumentCode, part.MinOctaveOffset, part.MaxOctaveOffset, part.Role, part.Pan)
            : part, part.InstrumentCode, genre, OctavesOf(genre, part.Role));

    /// <summary>
    ///     A part's octaves, as it has them, its genre's register moved already, kept within another instrument's, one it
    ///     switches to, as the register moves that instrument's (<see cref="InstrumentsOverTime" />).
    /// </summary>
    public static PitchInstrumentTrack WithinInstrument(PitchInstrumentTrack part, int program, Genre genre) => WithinInstrument(part, program, genre, 0);

    /// <param name="by">How many octaves the part's own are moved first: its register's for its drawn octaves, none for its own moved.</param>
    private static PitchInstrumentTrack WithinInstrument(PitchInstrumentTrack part, int program, Genre genre, int by)
    {
        var moved = OctavesOf(genre, part.Role);
        var (low, high) = OctavesOf(program) is var (l, h) ? (l + moved, h + moved) : default;
        var width = part.MaxOctaveOffset - part.MinOctaveOffset;
        var min = Math.Clamp(part.MinOctaveOffset + by, low, high);
        var max = Math.Clamp(min + width, min, high);
        return Moved(part, Math.Max(low, max - width), max);
    }

    /// <summary>
    ///     How many semitones a genre tunes a part's instrument, the riff's twin as the riff: its tuning's shift in twelfths of an
    ///     octave, below 0 down (<see cref="GenreChoices.Tuning" />).
    /// </summary>
    public static int TuningOf(Genre genre, TrackRole role) =>
        GenreChoices.Name(role.Source().ToString()) is var name && GenreChoices.Tuning.Options.Any(x => x.Name == name)
            ? (int)Math.Round(12 * genre.Shift(GenreChoices.Tuning, name))
            : 0;

    /// <summary>The lowest note a part's instrument is tuned down to, B0, a five-string bass's lowest, below which a note is felt more than heard.</summary>
    public const int LowestTuned = 23;

    /// <summary>
    ///     A part tuned as its genre tunes it, its own instrument's every note moved by as many semitones, its lowest no lower
    ///     than <see cref="LowestTuned" />, so that a bass tuned with guitars an octave down stops at B0 (<see cref="Realizer.RangeOf" />).
    /// </summary>
    public static PitchInstrumentTrack Tuned(PitchInstrumentTrack part, Genre genre) => Math.Max(TuningOf(genre, part.Role), LowestTuned - InstrumentRanges.Of(part.InstrumentCode).Low) is var tuning and not 0
        ? new PitchInstrumentTrack(part.StateMap.MergeWith(StateMap.FromStates([CompositionStateKinds.Tuning.CreateState(tuning)])), part.InstrumentCode, part.MinOctaveOffset, part.MaxOctaveOffset, part.Role, part.Pan)
        : part;

    /// <summary>
    ///     How many semitones a part tunes an instrument it plays: its own's tuning on any of its family, a guitar's on every
    ///     guitar and a bass's on every bass, as a band tuned down is on whichever it picks up; none on another.
    /// </summary>
    public static int TuningOn(PitchInstrumentTrack part, int program) =>
        program / InstrumentRanges.FamilySize == part.InstrumentCode / InstrumentRanges.FamilySize ? part.StateMap.GetStateValue(CompositionStateKinds.Tuning) : 0;

    /// <summary>A part's own instrument's range, as the part tunes it.</summary>
    public static (int Low, int High) RangeOf(PitchInstrumentTrack part)
    {
        var ((low, high), tuning) = (InstrumentRanges.Of(part.InstrumentCode), part.StateMap.GetStateValue(CompositionStateKinds.Tuning));
        return (low + tuning, high + tuning);
    }

    /// <summary>How many octaves a genre moves a part, the riff's twin as the riff: -1, 0 or 1, by its register's shift.</summary>
    public static int OctavesOf(Genre genre, TrackRole role) =>
        GenreChoices.Name(role.Source().ToString()) is var name && GenreChoices.Register.Options.Any(x => x.Name == name)
            ? genre.Shift(GenreChoices.Register, name) switch { <= -0.5 => -1, >= 0.5 => 1, _ => 0 }
            : 0;

    /// <summary>
    ///     The melody and the chords placed apart, the melody's singable middle a fourth or more above the chords' middle, each
    ///     moved by an octave within its instrument, as far as a genre's register moved it (<see cref="WithinInstrument" />),
    ///     the one further from where it sits best first; as they were where they are apart or cannot be.
    /// </summary>
    public static (PitchInstrumentTrack Melody, PitchInstrumentTrack Chords) Apart(PitchInstrumentTrack melody, PitchInstrumentTrack chords, Genre genre)
    {
        var highest = OctavesOf(melody.InstrumentCode).High + OctavesOf(genre, melody.Role);
        var lowest = OctavesOf(chords.InstrumentCode).Low + OctavesOf(genre, chords.Role);
        for (var move = 0; move < Moves && MiddleOfMelody(melody) < MiddleOf(chords) + MelodyOverChords; move++)
        {
            var (up, down) = (melody.MaxOctaveOffset < highest, chords.MinOctaveOffset > lowest);
            // the one further below or above where it sits best, as far as its instrument lets it
            if (up && (!down || MelodyCentre - MiddleOfMelody(melody) >= MiddleOf(chords) - ChordsCentre))
                melody = Moved(melody, melody.MinOctaveOffset + 1, melody.MaxOctaveOffset + 1);
            else if (down)
                chords = Moved(chords, chords.MinOctaveOffset - 1, chords.MaxOctaveOffset - 1);
            else
                break;
        }

        return (melody, chords);
    }

    private static double MiddleOf(PitchInstrumentTrack part)
    {
        var (low, high) = Realizer.GetRange(part);
        return (low + high) / 2.0;
    }

    private static double MiddleOfMelody(PitchInstrumentTrack melody)
    {
        var (low, high) = Realizer.GetRange(melody);
        var (from, to) = Line.GetSingableRange(low, high, MelodyLayers.Line.RangeWidth);
        return (from + to) / 2.0;
    }

    private static PitchInstrumentTrack Moved(PitchInstrumentTrack part, int min, int max) => min == part.MinOctaveOffset && max == part.MaxOctaveOffset
        ? part
        : new PitchInstrumentTrack(part.StateMap, part.InstrumentCode, min, max, part.Role, part.Pan);
}
