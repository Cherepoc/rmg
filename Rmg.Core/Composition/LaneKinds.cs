using System.Collections.Immutable;
using Rmg.Core.Events;

namespace Rmg.Core.Composition;

/// <summary>How the editor draws a kind of state along the song (<c>plans/track-editor/daw-states.md</c>'s legend).</summary>
public enum LaneClass
{
    /// <summary>A lane that takes points, each one more layer of the kind, joined by its own aggregate.</summary>
    Lane,

    /// <summary>
    ///     A lane of choices, whose points each name one of the options of the entry that sets the kind per appearance, in place
    ///     of what is above it, as the deepest layer wins, holding to the next (<see cref="LaneEntry.IsChoice" />).
    /// </summary>
    Choice,

    /// <summary>Drawn as a lane without handles, its reason the lane's description.</summary>
    ReadOnly,

    /// <summary>A value lane's already, set per appearance by its section value or a part's device.</summary>
    Value,

    /// <summary>A single note's own mark, out of the editor's bounds.</summary>
    Note,

    /// <summary>The notes themselves, their pitches and their places, out of the editor's bounds.</summary>
    Shape
}

/// <summary>
///     A kind of state as the editor classes it: by its <see cref="IStateKind.Name" />, its class and why. A lane's
///     reason says what the lane is; any other's why it takes no points. Every kind is named in full, the nested
///     families' each by its own name, as none is named per instance yet; a family whose kinds were would be classed by a
///     row of their names' prefix.
/// </summary>
public sealed record LaneKind(string Name, LaneClass Class, string Reason);

/// <summary>
///     Every kind of state the program makes, classed for the editor (<c>plans/track-editor/daw.md</c> §5), as the genre's
///     options are in the registry: <c>LaneKindsTest</c> fails on a kind made and not classed here, so that a new kind is
///     classed when it is made.
/// </summary>
public static class LaneKinds
{
    // the composition kinds' names, as CompositionStateKinds makes them
    private const string C = "Composition";

    private static LaneKind Lane(string name, string reason) => new(name, LaneClass.Lane, reason);

    private static LaneKind Choice(string name, string reason) => new(name, LaneClass.Choice, reason);

    private static LaneKind ReadOnly(string name, string reason) => new(name, LaneClass.ReadOnly, reason);

    private static LaneKind Value(string name, string reason) => new(name, LaneClass.Value, reason);

    private static LaneKind Note(string name, string reason) => new(name, LaneClass.Note, reason);

    private static LaneKind Shape(string name, string reason) => new(name, LaneClass.Shape, reason);

    private const string AnOnOffMark = "an on/off mark, which adding cannot adjust";

    private const string TheNotesThemselves = "the notes themselves";

    private const string ASingleNotes = "a single note's mark";

    public static ImmutableArray<LaneKind> All { get; } =
    [
        // time and tempo
        Lane("Tempo", "the song's tempo, every layer's multiplied"),
        Lane("SwingDelay", "how late a swung pair's second note plays (Swing)"),
        ReadOnly("SwingPeriod", "a swung pair's length, drawn in Swing"),
        ReadOnly("SwingLilt", "how late a lilted three's second note plays, drawn in Swing"),
        ReadOnly("SwingWaltz", "how early a waltz bar's second pulse plays, drawn in Swing; the waltz stays the song's"),
        Lane(C + "TimingOffset", "how far a part's notes play off the beat (the pocket)"),

        // loudness and mix
        Lane("Velocity", "how hard a part's notes are struck, every layer's summed"),
        ReadOnly(C + "AccentScale", "how a part's beats are accented, the note's own layer's"),
        ReadOnly(C + "AccentTop", "how a part's beats are accented, the note's own layer's"),
        ReadOnly(C + "AccentPeriod", "how a part's beats are accented, the note's own layer's"),
        ReadOnly(C + "AccentPhase", "how a part's beats are accented, the note's own layer's"),
        Lane("Fade", "how far the whole band is faded in"),
        Lane(C + "MixClosed", "how closed the whole mix's filter is"),
        Lane(C + "Tone", "a part's brightness below its sound's own"),
        Lane(C + "Pump", "how deep a pump ducks each beat"),

        // pitch and key
        Value("KeyOffset", "the key, section.key: points would re-voice the chords after their span"),
        ReadOnly("ScaleOffsets", "the scale, whose mode is a value lane, section.mode"),
        Shape("ScaleAlterations", "a chord's raised or lowered steps, " + TheNotesThemselves),
        Shape("ChordRoot", "a chord's root, " + TheNotesThemselves),
        Shape("ChordShift", "a chord moved by semitones, " + TheNotesThemselves),
        Shape("ScaleStep", "a placed note's scale step, " + TheNotesThemselves),
        Shape("Alteration", "a placed note's semitones off its step, " + TheNotesThemselves),
        Shape("ChordNotePitchOffsets", "a chord's shape, " + TheNotesThemselves),
        Shape("ChordVoicingFixed", "a chord's voicing, " + TheNotesThemselves),
        Shape("ChordRootless", "a chord's voicing, " + TheNotesThemselves),
        Shape("ChordVoicingReset", "a chord's voicing, " + TheNotesThemselves),
        ReadOnly("VoiceLeading", "read while the notes are realized, and a chord leads the next, past its appearance"),
        Shape("ChordChange", "where chords change, " + TheNotesThemselves),
        Shape("ChordApproach", "how the bass leads into a chord, " + TheNotesThemselves),
        Shape("ChordArrival", "how the bass arrives on a chord, " + TheNotesThemselves),
        Shape(C + "InnerLine", "an inner line, " + TheNotesThemselves),
        Shape(C + "Suspension", "a suspension, " + TheNotesThemselves),
        Shape(C + "InnerStep", "an inner line's step, " + TheNotesThemselves),
        Shape(C + "BassSounds", "a rootless chord's root left to the bass, " + TheNotesThemselves),
        ReadOnly(C + "Wow", "a tape's pitch drift, its device switched on"),
        ReadOnly(C + "Detune", "signed: its sign is its direction, which a point would turn"),

        // note length and playing style
        ReadOnly("NextNoteDurationFactor", "Length: read while the notes are realized, before any landing"),
        ReadOnly("QuarterNoteDurationPower", "in Length, read while the notes are realized, before any landing"),
        Note("HeldDuration", "a note's length set outright, " + ASingleNotes),
        ReadOnly(C + "Legato", AnOnOffMark),
        ReadOnly(C + "PalmMute", AnOnOffMark),
        ReadOnly(C + "Strum", "signed: its sign is the stroke's direction"),
        ReadOnly(C + "Stroke", "the song's, one value"),
        Note(C + "Picked", "a tremolo-picked note's stroke, " + ASingleNotes),
        Value(C + "Articulation", "the part's style"),
        ReadOnly(C + "GateLength", "a section course's"),
        ReadOnly(C + "Gate", "a bar's bit pattern; the gate device is a value"),

        // effects
        Lane(C + "Vibrato", "vibrato depth"),
        ReadOnly(C + "VibratoRate", "drawn with Vibrato depth, the section's drawn rate"),
        ReadOnly(C + "VibratoDelay", "drawn with Vibrato depth, the section's drawn wait"),
        ReadOnly(C + "WideVibrato", "a guitar's wide vibrato, in scale steps, which adding cannot adjust"),
        Note(C + "Bend", "a note's bend, " + ASingleNotes),
        Note(C + "BendDepth", "a bend's depth, " + ASingleNotes),
        Note(C + "BendRise", "how long a bend takes, " + ASingleNotes),
        ReadOnly(C + "Swell", AnOnOffMark),
        Lane(C + "Tremolo", "tremolo depth"),
        ReadOnly(C + "Filter", "a filter sweep's movement, its kind a device switched on"),
        Lane(C + "FilterDepth", "a filter sweep's depth"),
        ReadOnly(C + "FilterCycle", "a filter sweep's cycle, drawn with Filter depth"),
        ReadOnly(C + "Echo", "an echo's delay in 16ths, which adding cannot adjust"),
        Note(C + "EchoOnce", "an echo repeated once, " + ASingleNotes),
        Lane(C + "Reverb", "the reverb send"),
        Lane(C + "Chorus", "the chorus send"),
        Lane(C + "AutoPan", "auto-pan depth"),
        Note(C + "Pinch", "a pinch harmonic, " + ASingleNotes),
        Note(C + "Cycled", "a chord cycled at a sound chip's rate, " + ASingleNotes),

        // sound and instrument
        Choice(C + "Instrument", "the part's instrument, changed at any beat of a section by a point, held to the next one"),
        ReadOnly(C + "Program", "what sounds, set per note from the instrument plan"),
        Note(C + "SoundsAs", "a note played in another part's sound, " + ASingleNotes),
        Value("DrumStroke", "the drum's devices"),
        ReadOnly("ArticulationOffset", "a drum's walk among its sounds"),
        Note("ArticulationIndex", "a single hit's sound, " + ASingleNotes),
        Value(C + "OpenChords", "the part's devices"),
        Value(C + "PowerChord", "the part's devices"),

        // broken chords
        Value(C + "Arpeggio", "the part's arpeggio entry"),
        ReadOnly(C + "ArpeggioRhythm", "drawn with the arpeggio"),
        ReadOnly(C + "ArpeggioOrder", "drawn with the arpeggio"),
        ReadOnly(C + "ArpeggioSlots", "drawn with the arpeggio"),
        Note(C + "ArpeggioPass", "a note laid in a pass of the pattern, " + ASingleNotes),
        Value(C + "Colour", "the tone a broken chord lays on it"),

        // lines
        ReadOnly(C + "LineRegister", "a line goes on from its last note, past the appearance"),
        ReadOnly(C + "LineLift", "a line goes on from its last note, past the appearance"),
        ReadOnly(C + "LineTension", "a chance, which adding would cap by hand, and a line goes on past the appearance"),
        ReadOnly(C + "LineAppoggiatura", "a chance, which adding would cap by hand, and a line goes on past the appearance"),
        ReadOnly(C + "LineGoal", "a chance, which adding would cap by hand, and a line goes on past the appearance"),
        Shape(C + "LineStep", "how a line's notes move, " + TheNotesThemselves),
        Shape(C + "LineTurn", "how a line turns, " + TheNotesThemselves),
        Shape(C + "LineScale", "how a line passes, " + TheNotesThemselves),
        Shape(C + "LineApproach", "how a line leads, " + TheNotesThemselves),
        Shape(C + "LineLanding", "how a line lands, " + TheNotesThemselves),
        Shape(C + "LinePhraseStart", "where a line's phrase starts, " + TheNotesThemselves),
        Shape(C + "LineHookBar", "a hooked line's bar, " + TheNotesThemselves),
        Shape(C + "LineHookMoves", "a hooked line's moves, " + TheNotesThemselves),
        Value(C + "LinePedal", "the part's devices"),
        Value(C + "LineDrone", "the part's devices"),
        Value(C + "LineVoices", "the part's devices"),
        Value(C + "LinePlanes", "the part's devices"),
        Value(C + "LineRaise", "the part's devices"),
        Value(C + "Octave", "the part's devices"),
        Note(C + "LinePickup", "a pickup note, " + ASingleNotes),
        Note(C + "Walk", "a walk into the next section, " + ASingleNotes),
        Note(C + "Doubled", "a doubled note, " + ASingleNotes),
        Note(C + "LineSolo", "a solo's notes, " + ASingleNotes),
        Note(C + "LineAnswer", "an answer's notes, " + ASingleNotes),
        Note(C + "SoloRelease", "a solo's release, " + ASingleNotes),
        ReadOnly(C + "SoloIntensity", "set per note while the solo is played"),
        Value(C + "TwinLead", "a riff's twin playing as a soloist"),
        Value(C + "Pedal", "section.pedal"),
        Note(C + "PedalNote", "the pitch a pedal holds, " + ASingleNotes),

        // rhythm placement
        Shape(C + "BeatRank", "how strong a note's beat is, " + TheNotesThemselves),
        Shape(C + "NoteKey", "which note of a figure a note is, " + TheNotesThemselves),
        Note(C + "EvenFrom", "where a run of even notes starts, " + ASingleNotes),
        Note(C + "EvenTo", "where a run of even notes ends, " + ASingleNotes),
        Note(C + "Ornament", "a note's grace notes, turn or trill, " + ASingleNotes),
        Note(C + "OrnamentStep", "an ornament's step, " + ASingleNotes),

        // generation: read while a section's notes are drawn, gone before the song is put together
        Value(C + "Energy", "section.energy"),
        Value(C + "RhythmFullness", "the part's rhythm settings"),
        Value(C + "RhythmVariation", "the part's rhythm settings"),
        Value(C + "RhythmMaxRank", "the part's rhythm settings"),
        Value(C + "RhythmRankOffset", "the part's rhythm settings"),
        Value(C + "RhythmSeedValue", "the part's rhythm settings"),
        Value(C + "RhythmFeel", "the part's feel"),
        Value(C + "RhythmPeriodValue", "the part's rhythm settings"),
        Value(C + "RhythmPeriodPower", "the part's rhythm settings"),
        Value(C + "RhythmPeriodLimit", "the part's rhythm settings"),
        Value(C + "RhythmPhaseValue", "the part's rhythm settings"),
        Value(C + "RhythmPhaseRank", "the part's rhythm settings"),
        Value(C + "RhythmPhaseRankedOffset", "the part's rhythm settings"),
        Value(C + "TimeStep", "the drums' time"),
        Value(C + "DrumRole", "the drum's role"),
        Value(C + "Pinned", "a drum pinned to its figure"),
        ReadOnly(C + "FillRunChance", "how a fill runs; the fill is a take"),
        ReadOnly(C + "FillUnconventionality", "how a fill runs; the fill is a take"),
        Value(C + "LineStepwiseness", "stepwiseness"),
        Shape(C + "LineTripletBar", "a melody's triplet bar, " + TheNotesThemselves),
        Shape(C + "MelodyPhraseEnd", "a melody's phrase end, " + TheNotesThemselves),
        ReadOnly(C + "ShortestNote", "the shortest note a part plays, read while its notes are drawn"),
        ReadOnly(C + "Tuning", "a part's instrument tuning, read while its notes are drawn"),
        Value(C + "NoteDynamics", "dynamics"),
        ReadOnly(C + "ArticulationOffsetIncrementalConsecutiveOffset", "a drum's walk among its sounds"),
        ReadOnly(C + "ArticulationOffsetIncrementalRandomOffset", "a drum's walk among its sounds"),
        ReadOnly(C + "ArticulationOffsetIncrementalMultiplier", "a drum's walk among its sounds"),
        Shape(C + "ValueSeedValue", "a bar pattern's seed, " + TheNotesThemselves),
        Shape(C + "ChordPoolIndex", "the chord pool, " + TheNotesThemselves),
        Shape(C + "ChordPoolCollection", "the chord pool, " + TheNotesThemselves),
        Shape(C + "RoleChord", "a chord by its role, " + TheNotesThemselves)
    ];

    private static readonly ImmutableDictionary<string, LaneKind> ByName = All.ToImmutableDictionary(x => x.Name);

    /// <summary>The kind's class, by its name; none for a kind not classed.</summary>
    public static LaneKind? Of(IStateKind kind) => ByName.GetValueOrDefault(kind.Name);
}
