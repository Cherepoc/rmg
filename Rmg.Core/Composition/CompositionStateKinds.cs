using System.Collections.Immutable;
using Rmg.Core.Events;

namespace Rmg.Core.Composition;

internal static class CompositionStateKinds
{
    private const string Prefix = "Composition";

    public static RhythmStateKinds Rhythm { get; } = new(Prefix);

    public static FillStateKinds Fill { get; } = new(Prefix);

    public static StateKind<ulong> ValueSeed { get; } = StateKinds.CreateAdditive<ulong>(Prefix + "ValueSeedValue");

    public static IncrementalStateKinds IncrementalArticulationOffset { get; } =
        new(Prefix + StateKinds.ArticulationOffset.Name);

    // how much a line, such as the melody, moves by step rather than by leap, from 0 to 1
    public static StateKind<double> LineStepwiseness { get; } = StateKinds.CreateAdditive<double>(Prefix + "LineStepwiseness");

    // how strong a note's beat is, 0 the strongest, from its rhythm pattern; kept by the song, as the render state is,
    // for placing its lines once it is put together, as the line state below is
    public static StateKind<int> BeatRank { get; } = StateKinds.CreateAdditive<int>(Prefix + "BeatRank", StateScope.Render);

    // how much of a beat's accent a note plays, the note's own layer's: its share of the accent at its part's dynamics,
    // such as a line's VelocityLayers.Note times its dynamics or a fill's run's weight; the weakest rank of the rhythm its
    // BeatRank is counted against, so that its accent (BeatAccent.GetAccent) is its beat's wherever it is struck; and its
    // rhythm's period and phase, in beats, from which a note struck again elsewhere ranks its place as the rhythm does
    // (BeatAccent.RestrikeAt); none of them for a note as loud as given
    public static StateKind<LayerValue<double>> AccentScale { get; } = StateKinds.CreateLowestLayerWins<double>(Prefix + "AccentScale", StateScope.Render);
    public static StateKind<LayerValue<int>> AccentTop { get; } = StateKinds.CreateLowestLayerWins<int>(Prefix + "AccentTop", StateScope.Render);
    public static StateKind<LayerValue<double>> AccentPeriod { get; } = StateKinds.CreateLowestLayerWins<double>(Prefix + "AccentPeriod", StateScope.Render);
    public static StateKind<LayerValue<double>> AccentPhase { get; } = StateKinds.CreateLowestLayerWins<double>(Prefix + "AccentPhase", StateScope.Render);

    // how far a line's note means to go: 1 a step, 2 a leap, 0 the same note
    public static StateKind<int> LineStep { get; } = StateKinds.CreateAdditive<int>(Prefix + "LineStep", StateScope.Render);

    // a line's note's draw, from 0 to 1, of whether it goes on the way the line goes or turns back, which the aim of
    // its phrase leans (LineProfile.GetContinueChance)
    public static StateKind<double> LineTurn { get; } = StateKinds.CreateAdditive<double>(Prefix + "LineTurn", StateScope.Render);

    // which note of a figure a line's note is: the key of its beat in its bar pattern's rhythm, the same for a beat of a
    // bar that comes back and for a beat of a cycle that repeats the one before, so that the note plays again, and is
    // mutated alike, wherever the figure does; 0 for none
    public static StateKind<long> NoteKey { get; } = StateKinds.CreateAdditive<long>(Prefix + "NoteKey", StateScope.Render);

    // how far above or below the middle of its range a line aims in a bar, in semitones, for the phrase's shape
    public static StateKind<double> LineRegister { get; } = StateKinds.CreateAdditive<double>(Prefix + "LineRegister", StateScope.Render);

    // a hooked line's bar's letter in its phrase's scheme, from 1, where its section hooks (LinePattern.Hook); 0 for none
    public static StateKind<int> LineHookBar { get; } = StateKinds.CreateAdditive<int>(Prefix + "LineHookBar", StateScope.Render);

    // 1 where a hooked line's repeats over another chord sing its first bar's notes moved along the scale (LinePattern.Hook)
    public static StateKind<int> LineHookMoves { get; } = StateKinds.CreateAdditive<int>(Prefix + "LineHookMoves", StateScope.Render);

    // the bar of its pattern, from 1, a melody sings in triplets, a rapper's flow, its notes three to a beat; 0 for none
    // (MelodyLayers.Triplets)
    public static StateKind<int> LineTripletBar { get; } = StateKinds.CreateAdditive<int>(Prefix + "LineTripletBar");

    // how far a section moves a line's range up or down its instrument's, with where it aims, in semitones, such as a
    // chorus's melody over its verse's (MelodyLayers.EnergyRegister)
    public static StateKind<double> LineLift { get; } = StateKinds.CreateAdditive<double>(Prefix + "LineLift", StateScope.Render);

    // the chance a line's note on a strong beat lands on a tension, a note of the scale outside its chord, rather than on
    // one of the chord's (LinePattern.Tensions)
    public static StateKind<double> LineTension { get; } = StateKinds.CreateAdditive<double>(Prefix + "LineTension", StateScope.Render);

    // the chance a line's note on a strong beat leans on a tension that the next note resolves by step (LinePattern.Appoggiaturas)
    public static StateKind<double> LineAppoggiatura { get; } = StateKinds.CreateAdditive<double>(Prefix + "LineAppoggiatura", StateScope.Render);

    // the chance a line's phrase ends on a goal, its held last note on its chord's root or third (LinePattern.Goals)
    public static StateKind<double> LineGoal { get; } = StateKinds.CreateAdditive<double>(Prefix + "LineGoal", StateScope.Render);

    // how a line's note's bar leads out into the next chord (a ChordApproach), and what its first note lands on (a
    // ChordArrival), the line's own, where bar state would be every track's
    public static StateKind<int> LineApproach { get; } = StateKinds.CreateAdditive<int>(Prefix + "LineApproach", StateScope.Render);
    public static StateKind<int> LineLanding { get; } = StateKinds.CreateAdditive<int>(Prefix + "LineLanding", StateScope.Render);

    // the notes a line's passing notes take (a LineScale), a melody's or a riff's (Line), 0 for all of the section's scale
    public static StateKind<int> LineScale { get; } = StateKinds.CreateAdditive<int>(Prefix + "LineScale", StateScope.Render);

    // how a note is played beyond its pitch, as Expression decides it: its vibrato in cents, how it bends (a BendKind),
    // 1 for a swell, its tremolo's and its sweep's depth in percent, its echo's delay in 16ths, and its reverb, 1 more
    // than the send, and chorus, from 0 to 127
    public static StateKind<int> Vibrato { get; } = StateKinds.CreateAdditive<int>(Prefix + "Vibrato", StateScope.Render);

    // a wide vibrato, a guitar's: how many semitones above the note it reaches, a scale note, and back
    public static StateKind<int> WideVibrato { get; } = StateKinds.CreateAdditive<int>(Prefix + "WideVibrato", StateScope.Render);
    public static StateKind<int> Bend { get; } = StateKinds.CreateAdditive<int>(Prefix + "Bend", StateScope.Render);

    // how far a bend goes, in semitones, up or down, to the scale note its size in scale steps reaches
    public static StateKind<int> BendDepth { get; } = StateKinds.CreateAdditive<int>(Prefix + "BendDepth", StateScope.Render);

    // how long a bend or a slide takes to move, in milliseconds, and how fast a vibrato goes, in tenths of a cycle a second
    public static StateKind<int> BendRise { get; } = StateKinds.CreateAdditive<int>(Prefix + "BendRise", StateScope.Render);
    public static StateKind<int> VibratoRate { get; } = StateKinds.CreateAdditive<int>(Prefix + "VibratoRate", StateScope.Render);

    // how many of its cycles a vibrato waits after the note's pitch holds, in tenths
    public static StateKind<int> VibratoDelay { get; } = StateKinds.CreateAdditive<int>(Prefix + "VibratoDelay", StateScope.Render);
    public static StateKind<int> Swell { get; } = StateKinds.CreateAdditive<int>(Prefix + "Swell", StateScope.Render);
    public static StateKind<int> Tremolo { get; } = StateKinds.CreateAdditive<int>(Prefix + "Tremolo", StateScope.Render);

    // how far a note is played off its place, in beats, late above 0, by its part's role (Pocket.Apply)
    public static StateKind<double> TimingOffset { get; } = StateKinds.CreateAdditive<double>(Prefix + "TimingOffset", StateScope.Render);

    // 1 for a note palm-muted, its articulation, which it keeps its duration through: the rendering plays it, for General
    // MIDI short and a touch softer, for a plugin as a keyswitch or a controller ahead (Render)
    public static StateKind<int> PalmMute { get; } = StateKinds.CreateAdditive<int>(Prefix + "PalmMute", StateScope.Render);

    // how far apart in beats a guitar's chord strikes its strings, its stroke, down from the lowest above 0 and up from the
    // highest below, the rendering spreading its notes (Articulations.Apply)
    public static StateKind<double> Strum { get; } = StateKinds.CreateAdditive<double>(Prefix + "Strum", StateScope.Render);

    // 1 for a note slurred into from the note before, its articulation: the note before held into it, and for General MIDI
    // its attack softer, for a plugin a legato keyswitch (Render)
    public static StateKind<int> Legato { get; } = StateKinds.CreateAdditive<int>(Prefix + "Legato", StateScope.Render);

    // a note's ornament, a grace note's, a turn's or a trill's quick notes before it, each in semitones from it, 0 the note
    // itself, and how long each lasts in beats, the rendering playing them from the note's start and the note after them
    // (Ornaments.Apply); none for none
    public static StateKind<ImmutableArray<int>> Ornament { get; } = StateKinds.CreateCollection<int>(Prefix + "Ornament", StateScope.Render);

    // how long each of an ornament's quick notes lasts, in beats, a choice the note's own layer makes, never summed with
    // another's (Ornaments.Apply, DrumOrnaments.Apply)
    public static StateKind<LayerValue<double>> OrnamentStep { get; } = StateKinds.CreateLowestLayerWins<double>(Prefix + "OrnamentStep", StateScope.Render);

    // where a run of even notes starts and ends, in beats, a hat roll's or a ratchet's, which the rendering spaces evenly
    // between the swung places of its ends rather than swings note by note; none, an end of 0, for a note of no such run
    public static StateKind<double> EvenFrom { get; } = StateKinds.CreateAdditive<double>(Prefix + "EvenFrom", StateScope.Render);

    public static StateKind<double> EvenTo { get; } = StateKinds.CreateAdditive<double>(Prefix + "EvenTo", StateScope.Render);

    // how many semitones a chord's root voice falls inside it, a chromatic line's, 1 to 3 a quarter of the chord, its scale
    // altered to hold it where it has it not; 0 for none (InnerLines.Apply)
    public static StateKind<int> InnerLine { get; } = StateKinds.CreateAdditive<int>(Prefix + "InnerLine", StateScope.Render);

    // the semitones above its root a chord's third is moved to inside it, a suspension's, 5 for its fourth and 2 for its
    // second, its scale altered to hold it where it has it not; 0 for none, the third (InnerLines.Apply)
    public static StateKind<int> Suspension { get; } = StateKinds.CreateAdditive<int>(Prefix + "Suspension", StateScope.Render);

    // an inner line's step inside a held chord after its first, a cliché's or a suspension's, by its number from 1, which
    // the chords strike again; 0 for none, a chord's own change among them (InnerLines.Apply)
    public static StateKind<int> InnerStep { get; } = StateKinds.CreateAdditive<int>(Prefix + "InnerStep", StateScope.Render);

    // 1 over a chord a bass sounds under, a note of it struck in the chord and not taken out with the kick, where
    // the chords part leaves a rootless chord's root to it (RootlessVoicings); 0 for none
    public static StateKind<int> BassSounds { get; } = StateKinds.CreateAdditive<int>(Prefix + "BassSounds", StateScope.Render);

    // 1 for a drum a song pins to its figure, which plays its song's rhythm settings in every bar (DrumRoles.Pins)
    public static StateKind<int> Pinned { get; } = StateKinds.CreateAdditive<int>(Prefix + "Pinned");

    // 1 for a note of a line's walk into the next section (LineFills), which a doubling of the part leaves as it is
    public static StateKind<int> Walk { get; } = StateKinds.CreateAdditive<int>(Prefix + "Walk", StateScope.Render);

    // the part a note doubles, its role's number plus 1, for a note a part plays doubling another's line note for note
    // (LineDoubling), which the bass's own octaves and alternating fifths leave as the line has it and which plays as its
    // source chose (Articulations.Choose); 0 for the part's own
    public static StateKind<int> Doubled { get; } = StateKinds.CreateAdditive<int>(Prefix + "Doubled", StateScope.Render);

    // a section's time, a step of every drum's period: 1 for half time, -1 for double time (Groove.DrawTimeFeel), apart from
    // the drum's own rhythm, so that a pinned drum, whose rhythm its song sets, plays in it too
    public static StateKind<int> TimeStep { get; } = StateKinds.CreateAdditive<int>(Prefix + "TimeStep");

    // 1 for a line chugging on a pedal, its weak notes mostly on its chord's root at the bottom of its range and its accents
    // free to take any note of its scale, as a chugging riff's (Chugs)
    public static StateKind<int> LinePedal { get; } = StateKinds.CreateAdditive<int>(Prefix + "LinePedal", StateScope.Render);

    // 1 for a line droning, its weak notes on an open string, the key's own, the lowest its instrument plays, and its strong
    // ones its melody an octave or more over it, as a black metal or a djent riff leaps between the string and the frets
    public static StateKind<int> LineDrone { get; } = StateKinds.CreateAdditive<int>(Prefix + "LineDrone", StateScope.Render);

    // 1 for a riff's note in a section its twin leads in, played as a soloist plays, its twin's too
    public static StateKind<int> TwinLead { get; } = StateKinds.CreateAdditive<int>(Prefix + "TwinLead", StateScope.Render);

    // 1 for a riff's note played as a power chord, its perfect fifth over it and its octave where the range has it
    public static StateKind<int> PowerChord { get; } = StateKinds.CreateAdditive<int>(Prefix + "PowerChord", StateScope.Render);

    // 1 for a chord part's chords played as their root and its perfect fifth, no third nor colour, as a part a genre moves an
    // octave down plays them, a third so low a blur (Registers.WithinInstrument)
    public static StateKind<int> OpenChords { get; } = StateKinds.CreateAdditive<int>(Prefix + "OpenChords", StateScope.Render);

    // how deep a pump ducks the note on every beat, in percent of its expression, 0 for none (Expression.PumpDepth)
    public static StateKind<int> Pump { get; } = StateKinds.CreateAdditive<int>(Prefix + "Pump", StateScope.Render);
    public static StateKind<int> AutoPan { get; } = StateKinds.CreateAdditive<int>(Prefix + "AutoPan", StateScope.Render);
    public static StateKind<int> Echo { get; } = StateKinds.CreateAdditive<int>(Prefix + "Echo", StateScope.Render);

    // a filter's movement (the StrongEffect it is), how far it closes, in percent, and its cycle or its opening's length, in
    // beats, counted from its section's start (ExpressionRender)
    public static StateKind<int> Filter { get; } = StateKinds.CreateAdditive<int>(Prefix + "Filter", StateScope.Render);
    public static StateKind<int> FilterDepth { get; } = StateKinds.CreateAdditive<int>(Prefix + "FilterDepth", StateScope.Render);
    public static StateKind<double> FilterCycle { get; } = StateKinds.CreateAdditive<double>(Prefix + "FilterCycle", StateScope.Render);

    // a part's tone, how far below its sound's own its brightness sits in its section, in the brightness controller's
    // steps, 0 for its own, which a filter's movement closes further from (Expression.Tone)
    public static StateKind<int> Tone { get; } = StateKinds.CreateAdditive<int>(Prefix + "Tone", StateScope.Render);

    // how closed the whole mix is, from 0, open, to 1, as far as a filter closes, stepped as a fade is (MixFilter)
    public static StateKind<double> MixClosed { get; } = StateKinds.CreateAdditive<double>(Prefix + "MixClosed", StateScope.Render, isShared: true);

    // a driven guitar's note pinched into a harmonic, 1 (Expression.Pinches)
    public static StateKind<int> Pinch { get; } = StateKinds.CreateAdditive<int>(Prefix + "Pinch", StateScope.Render);

    // a tape's wow, how far the song's pitch drifts either way, and a part's detune, how far it is held off, in cents
    // (Expression.TapeChance)
    public static StateKind<int> Wow { get; } = StateKinds.CreateAdditive<int>(Prefix + "Wow", StateScope.Render);
    public static StateKind<int> Detune { get; } = StateKinds.CreateAdditive<int>(Prefix + "Detune", StateScope.Render);

    // the 16ths a trance gate lets a held note sound in, a bar's sixteen as bits from its first, 0 for none (Expression.Gate)
    public static StateKind<int> Gate { get; } = StateKinds.CreateAdditive<int>(Prefix + "Gate", StateScope.Render);

    // the share of the way to its next note a looping part's note sounds, its section's course's, 0 for its own length
    // (SectionCourses.Gate)
    public static StateKind<double> GateLength { get; } = StateKinds.CreateAdditive<double>(Prefix + "GateLength", StateScope.Render);

    public static StateKind<int> Reverb { get; } = StateKinds.CreateAdditive<int>(Prefix + "Reverb", StateScope.Render);
    public static StateKind<int> Chorus { get; } = StateKinds.CreateAdditive<int>(Prefix + "Chorus", StateScope.Render);

    // the semitones a part's own instrument is tuned from its standard tuning, below 0 down (Registers.TuningOf)
    public static StateKind<int> Tuning { get; } = StateKinds.CreateAdditive<int>(Prefix + "Tuning");

    // the General MIDI program a note plays, 1 more than its number, 0 for its track's own
    public static StateKind<int> Program { get; } = StateKinds.CreateAdditive<int>(Prefix + "Program", StateScope.Render);

    // the shortest note a part's bar patterns play, in beats, as a calm section's broken chords keep to 8ths; 0 for as short
    // as its rhythm has them
    public static StateKind<double> ShortestNote { get; } = StateKinds.CreateAdditive<double>(Prefix + "ShortestNote");

    // how a section's chords are broken, an ArpeggioPattern, 0 for the whole chord at once, the deepest layer's
    public static StateKind<LayerValue<int>> Arpeggio { get; } = StateKinds.CreateLowestLayerWins<int>(Prefix + "Arpeggio", StateScope.Render);

    // the seed a chord broken in no pattern's order draws its notes by, the section's own for its part, the deepest layer's
    public static StateKind<LayerValue<ulong>> ArpeggioOrder { get; } = StateKinds.CreateLowestLayerWins<ulong>(Prefix + "ArpeggioOrder", StateScope.Render);

    // how a section's broken chords fall under each chord, an ArpeggioRhythm, 0 for the part's own rhythm or a steady pulse,
    // the deepest layer's
    public static StateKind<LayerValue<int>> ArpeggioRhythm { get; } = StateKinds.CreateLowestLayerWins<int>(Prefix + "ArpeggioRhythm", StateScope.Render);

    // the notes a pass of a part's figure plays over each chord, the same over every chord of the song (ArpeggioSlots); none
    // for the chord's own notes
    public static StateKind<LayerValue<int>> ArpeggioSlots { get; } = StateKinds.CreateLowestLayerWins<int>(Prefix + "ArpeggioSlots", StateScope.Render);

    // 1 for a broken chord's note the broken pulse laid in a pass of its pattern under its chord, a run's or a split's
    public static StateKind<int> ArpeggioPass { get; } = StateKinds.CreateAdditive<int>(Prefix + "ArpeggioPass", StateScope.Render);

    // the tone a part breaking its chord lays on it, a ChordColour, 0 for none, the deepest layer's
    public static StateKind<LayerValue<int>> Colour { get; } = StateKinds.CreateLowestLayerWins<int>(Prefix + "Colour", StateScope.Render);

    // 1 for a note of a solo's line, which any part plays as a line, one note at a time, rather than as its part would
    public static StateKind<int> LineSolo { get; } = StateKinds.CreateAdditive<int>(Prefix + "LineSolo", StateScope.Render);

    // 1 for a note of an answer to the melody (SoloAnswers), its level set under the melody's before it is slurred, as a
    // solo's is over the band's
    public static StateKind<int> LineAnswer { get; } = StateKinds.CreateAdditive<int>(Prefix + "LineAnswer", StateScope.Render);

    // 1 for a solo's release, the held note a phrase ends on
    public static StateKind<int> SoloRelease { get; } = StateKinds.CreateAdditive<int>(Prefix + "SoloRelease", StateScope.Render);

    // the part whose sound a note plays in, its role's number plus 1, as a counter-melody doubling the melody in its
    // timbre does; 0 for its own part's
    public static StateKind<int> SoundsAs { get; } = StateKinds.CreateAdditive<int>(Prefix + "SoundsAs", StateScope.Render);

    // 1 for a note holding a pedal under a key change or a section, the bass's, which is not struck again on the chord where
    // the chord changes, or the pad's, held as a line where the song has no bass (SectionPedals)
    public static StateKind<int> Pedal { get; } = StateKinds.CreateAdditive<int>(Prefix + "Pedal", StateScope.Render);

    // the pitch class a part's pedal holds where it holds one, plus one, 0 for none, the part's state, on which a note it holds
    // into the pedal is struck again (KeyChange.Pedal, Realizer.Struck)
    public static StateKind<int> PedalNote { get; } = StateKinds.CreateAdditive<int>(Prefix + "PedalNote", StateScope.Render);

    // how many notes a line's note stacks, its own on top and the chord's below, as a solo's or a riff's landing may, 0 or 1 for the note alone
    public static StateKind<int> LineVoices { get; } = StateKinds.CreateAdditive<int>(Prefix + "LineVoices", StateScope.Render);

    // 1 for a line's stacked note that planes, its chord's shape moved with it whatever the band plays, rather than the band's chord under it
    public static StateKind<int> LinePlanes { get; } = StateKinds.CreateAdditive<int>(Prefix + "LinePlanes", StateScope.Render);

    // how intense a solo is at a note, from 0 to 100, which leans how it is played
    public static StateKind<int> SoloIntensity { get; } = StateKinds.CreateAdditive<int>(Prefix + "SoloIntensity", StateScope.Render);

    // 1 for a line's note played in octaves by its own part, the note and the note an octave from it
    public static StateKind<int> Octave { get; } = StateKinds.CreateAdditive<int>(Prefix + "Octave", StateScope.Render);

    // 1 for an echoing note repeated once, almost as loud, a cascade's, where an echo otherwise dies away over several
    public static StateKind<int> EchoOnce { get; } = StateKinds.CreateAdditive<int>(Prefix + "EchoOnce", StateScope.Render);

    // 1 for a note of a chord cycled at a sound chip's frame rate, which no echo repeats, as its cycle would blur
    public static StateKind<int> Cycled { get; } = StateKinds.CreateAdditive<int>(Prefix + "Cycled", StateScope.Render);

    // how a part plays its notes where it is, chosen as its track's state before the notes are realized, a note's own
    // choice over its part's, and played by them (Articulations.Choose)
    public static StateKind<LayerValue<ArticulationChoice>> Articulation { get; } = StateKinds.CreateLowestLayerWins<ArticulationChoice>(Prefix + "Articulation", StateScope.Render);

    // the instrument a part switches to where it is and its octaves on it, chosen as its track's state before the notes are
    // realized within them (InstrumentsOverTime.Plan); unset where it plays its own
    public static StateKind<LayerValue<PartInstrument>> Instrument { get; } = StateKinds.CreateLowestLayerWins<PartInstrument>(Prefix + "Instrument", StateScope.Render);

    // how long a guitar's stroke takes across its strings, in seconds, the song's (Articulations.Choose)
    public static StateKind<double> Stroke { get; } = StateKinds.CreateAdditive<double>(Prefix + "Stroke", StateScope.Render);

    // a tremolo-picked note's stroke, its place among the note's strokes from 1 (Articulations.Tremolo)
    public static StateKind<int> Picked { get; } = StateKinds.CreateAdditive<int>(Prefix + "Picked", StateScope.Render);

    // how many octaves a line's note and its range sit above where its track places them: a harmonised riff's, up the neck
    public static StateKind<int> LineRaise { get; } = StateKinds.CreateAdditive<int>(Prefix + "LineRaise", StateScope.Render);

    // how a line's note starts its phrase (a PhraseStart): afresh, at where the phrase aims, or going on from the note
    // before, as the line's freedom to change register draws it (LineProfile.RegisterFreedom); none for a note within one
    public static StateKind<int> LinePhraseStart { get; } = StateKinds.CreateAdditive<int>(Prefix + "LinePhraseStart", StateScope.Render);

    // 1 for a note added in the pulse before a chord change for the line to lead into the next chord on, as the bass's pickup, which
    // stays only where the line does lead into a new chord (LinePattern.Place)
    public static StateKind<int> LinePickup { get; } = StateKinds.CreateAdditive<int>(Prefix + "LinePickup", StateScope.Render);

    // where the melody's phrase ends in its last bar: 0 for no end, or the beat, from 1 to 3, before which its last note
    // starts; it holds that note, and rests until the next phrase
    public static StateKind<int> MelodyPhraseEnd { get; } = StateKinds.CreateAdditive<int>(Prefix + "MelodyPhraseEnd");

    // the chord of a bar with a role in the phrase, such as the home chord, in place of the pool's pick; empty or one
    public static StateKind<ImmutableArray<Chord>> RoleChord { get; } =
        StateKinds.CreateCollection<Chord>(Prefix + "RoleChord", isShared: true);

    // how far a track's notes move from its level, by their beats' accents and at random: less for a bass that hits its
    // beats alike, more for a melody; a section's conventionality moves it
    public static StateKind<double> NoteDynamics { get; } = StateKinds.CreateMultiplicative<double>(Prefix + "NoteDynamics");

    // a drum's role in the groove (a DrumRole), set by the lowest layer, such as a section's over its song's
    public static StateKind<LayerValue<int>> DrumRole { get; } = StateKinds.CreateLowestLayerWins<int>(Prefix + "DrumRole");

    // how loud and busy a section is meant to be, around 0: it leans the section's draws, never decides them
    public static StateKind<double> Energy { get; } = StateKinds.CreateAdditive<double>(Prefix + "Energy", isShared: true);

    // every track plays the same chord, so the pool and the pick are the same for all of them
    public static PoolStateKinds<Chord> ChordPool { get; } = new(Prefix + "ChordPool", isShared: true);

    public sealed class IncrementalStateKinds
    {
        private readonly ImmutableArray<IStateKind> _all;

        public IncrementalStateKinds(string prefix)
        {
            prefix += "Incremental";

            ConsecutiveOffset = StateKinds.CreateAdditive<double>(prefix + "ConsecutiveOffset");
            RandomOffset = StateKinds.CreateAdditive<double>(prefix + "RandomOffset");
            Multiplier = StateKinds.CreateMultiplicative<double>(prefix + "Multiplier");

            _all =
            [
                ConsecutiveOffset,
                RandomOffset,
                Multiplier
            ];
        }

        public StateKind<double> ConsecutiveOffset { get; }

        public StateKind<double> RandomOffset { get; }

        public StateKind<double> Multiplier { get; }

        public ImmutableArray<IStateKind> GetAll()
        {
            return _all;
        }
    }

    /// <summary>What the fills are drawn by: each drum group's chance of joining a run, and how unconventional that is.</summary>
    public sealed class FillStateKinds
    {
        public FillStateKinds(string prefix)
        {
            prefix += "Fill";

            RunChance = StateKinds.CreateAdditive<double>(prefix + "RunChance");
            Unconventionality = StateKinds.CreateAdditive<double>(prefix + "Unconventionality");
        }

        /// <summary>A drum group's chance of joining a run in a section of conventionality in the middle.</summary>
        public StateKind<double> RunChance { get; }

        /// <summary>
        ///     How a drum group's run chance leans to its ends (<see cref="RhythmicUnconventionality.Ends" />): 1 an
        ///     unconventional group's, never at the plain end and every time at the wild, 0 the snare's and the toms', which a
        ///     plain section plays as often as a wild one.
        /// </summary>
        public StateKind<double> Unconventionality { get; }
    }

    public sealed class RhythmStateKinds
    {
        public RhythmStateKinds(string prefix)
        {
            prefix += "Rhythm";

            Period = new PeriodStateKinds(prefix + "Period");
            Phase = new DyadicRhythmStateKinds(prefix + "Phase");
            MaxRank = StateKinds.CreateAdditive<int>(prefix + "MaxRank");
            Seed = StateKinds.CreateAdditive<ulong>(prefix + "SeedValue");
            RankOffset = StateKinds.CreateAdditive<int>(prefix + "RankOffset");
            Fullness = StateKinds.CreateAdditive<double>(prefix + "Fullness");
            Variation = StateKinds.CreateAdditive<double>(prefix + "Variation");
            Feel = StateKinds.CreateLowestLayerWins<int>(prefix + "Feel");
            All =
            [
                Period.Value, Period.Power, Period.Limit, Feel, Phase.Value, Phase.Rank, Phase.RankedOffset, MaxRank, Seed, RankOffset,
                Fullness, Variation
            ];
        }

        /// <summary>Every kind of the rhythm's state, such as a drum that doubles another takes from it.</summary>
        public ImmutableArray<IStateKind> All { get; }

        public PeriodStateKinds Period { get; }

        /// <summary>
        ///     The feel its cycles play in (<see cref="Feels" />), straight, or a tuplet or a grouping of a prime: the song's,
        ///     or a section's, a bar's or a fill's where it changes it, the lowest layer's winning.
        /// </summary>
        public StateKind<LayerValue<int>> Feel { get; }

        public DyadicRhythmStateKinds Phase { get; }

        public StateKind<int> MaxRank { get; }

        public StateKind<ulong> Seed { get; }

        public StateKind<int> RankOffset { get; }

        /// <summary>
        ///     How much of a position's chance of being kept is left for every rank it is from the rank offset: near 1
        ///     every position is kept, as in a roll, and lower the pattern thins out.
        /// </summary>
        public StateKind<double> Fullness { get; }

        /// <summary>
        ///     The chance of a cycle drawing afresh what it keeps: 1 draws every cycle afresh, and 0 repeats the first,
        ///     as a riff.
        /// </summary>
        public StateKind<double> Variation { get; }
    }

    public sealed class PeriodStateKinds
    {
        public PeriodStateKinds(string prefix)
        {
            Value = StateKinds.CreateAdditive<double>(prefix + "Value");
            Power = StateKinds.CreateAdditive<int>(prefix + "Power");
            Limit = StateKinds.CreateAdditive<int>(prefix + "Limit");
        }

        public StateKind<double> Value { get; }

        public StateKind<int> Power { get; }

        /// <summary>
        ///     How many steps under the longest cycle a part's is kept (<see cref="ResolvedRhythm.Of" />): 1 for a drum
        ///     keeping a role, whose cycle is a bar at most, so that no bar goes without its backbeat or its time.
        /// </summary>
        public StateKind<int> Limit { get; }
    }

    public sealed class DyadicRhythmStateKinds
    {
        public DyadicRhythmStateKinds(string prefix)
        {
            Value = StateKinds.CreateAdditive<double>(prefix + "Value");
            Rank = StateKinds.CreateAdditive<int>(prefix + "Rank");
            RankedOffset = StateKinds.CreateAdditive<double>(prefix + "RankedOffset");
        }

        public StateKind<double> Value { get; }

        public StateKind<int> Rank { get; }

        public StateKind<double> RankedOffset { get; }
    }

    /// <summary>
    ///     A pool the layers add entries to, in the order they are merged, and an index into it the layers add draws
    ///     to; the index is folded into the pool's length to pick an entry.
    /// </summary>
    public sealed class PoolStateKinds<T>
    {
        /// <param name="isShared">Whether the pool and the pick must be the same for every track.</param>
        public PoolStateKinds(string prefix, bool isShared)
        {
            Index = StateKinds.CreateAdditive<int>(prefix + "Index", isShared: isShared);
            Collection = StateKinds.CreateCollection<T>(prefix + "Collection", isShared: isShared);
        }

        public StateKind<int> Index { get; }

        public StateKind<ImmutableArray<T>> Collection { get; }

        /// <summary>The entry the map's index picks from its pool.</summary>
        public T Pick(StateMap stateMap)
        {
            var collection = stateMap.GetStateValue(Collection);
            if (collection.IsEmpty)
                throw new InvalidOperationException($"The pool {Collection.Name} is empty.");

            return collection[stateMap.GetStateValue(Index).BounceInBounds(0, collection.Length - 1)];
        }
    }
}
