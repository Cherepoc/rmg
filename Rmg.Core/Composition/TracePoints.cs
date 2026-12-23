namespace Rmg.Core.Composition;

/// <summary>The points of a song's generation that a <see cref="Events.StateTrace" /> records, by name.</summary>
internal static class TracePoints
{
    /// <summary>The effects a song plays at all (a <see cref="SongEffects" />).</summary>
    public const string SongEffects = "Song effects";

    /// <summary>The song's expression as drawn, whether it plays its parts' tones, a tape, dives and pinches (a <see cref="Composition.SongExpression" />).</summary>
    public const string SongExpression = "Song expression";

    /// <summary>A section's energy, with its pull (<see cref="SectionEnergyTrace" />).</summary>
    public const string SectionEnergy = "Section energy";

    /// <summary>An appearance's energy, its section's stepped by its place in the song, by its index (an <c>(int Index, double Energy)</c>; <see cref="SongDecisions.Energies" />).</summary>
    public const string AppearanceEnergy = "Appearance energy";

    /// <summary>A section's energy against the song's, its own layers of it as drawn, which its sound moves by (a <c>double</c>; <see cref="SongDecisions.SectionEnergies" />).</summary>
    public const string SectionEnergyAgainstSong = "Section energy against the song's";

    /// <summary>
    ///     What a section drew of a value the editor may set it and what it played, the set's where it is set, once where the
    ///     value lands (a <see cref="Composition.SectionValueTrace" />; <see cref="Composition.SongSets.Decide" />).
    /// </summary>
    public const string SectionValue = "Section value";

    /// <summary>How a section's drums keep time: 1 half time, -1 double time, 0 the song's (an <c>int</c>).</summary>
    public const string TimeFeel = "Time feel";

    /// <summary>A section's melody's or riff's line scale, by its track (a <see cref="Composition.LineScale" />).</summary>
    public const string LineScale = "LineScale";

    /// <summary>How often a section's chords change (a <see cref="HarmonicRhythm" />).</summary>
    public const string HarmonicRhythm = "Harmonic rhythm";

    /// <summary>
    ///     The parts a section leaves out as it plays, once for every section the song plays, in its order (an
    ///     <c>ImmutableHashSet</c> of <see cref="Songs.TrackRole" />s).
    /// </summary>
    public const string Arrangement = "Arrangement";

    /// <summary>
    ///     A verse the voice's draw leaves without its melody as it plays (an <c>int</c>, the appearance's place;
    ///     <see cref="GenreChoices.Voice" />), not one a solo takes or plays through.
    /// </summary>
    public const string Voice = "Voice";

    /// <summary>A line the drums announce a bigger section at, opening the hi-hat and striking the snare's head (a <c>double</c>, the line's place).</summary>
    public const string LiftCue = "Lift cue";

    /// <summary>The band's loudness rising into a louder section, at its change (a tuple of the change's position and how much more energy the section has, as far as the rhythm follows it).</summary>
    public const string Lift = "Lift";

    /// <summary>A section's planed chords' moves from its home, in semitones, none where it does not plane (an <c>ImmutableArray&lt;int&gt;?</c>).</summary>
    public const string Planing = "Planing";

    /// <summary>The song's later appearance reharmonised and where its substitutes start, none where it reharmonises none (a <c>(int, ImmutableArray&lt;double&gt;)?</c>).</summary>
    public const string Reharmonisation = "Reharmonisation";

    /// <summary>The parts a song pins to their figures (an <c>ImmutableHashSet</c> of <see cref="RhythmPart" />s).</summary>
    public const string PinnedDrums = "Pinned drums";

    /// <summary>Whether a section's bass plays in octaves (a <c>bool</c>).</summary>
    public const string OctaveBass = "Octave bass";

    /// <summary>Whether a section's bass alternates the root and the fifth (a <c>bool</c>; <see cref="Composition.SectionGenerator.AlternatingBassChance" />).</summary>
    public const string AlternatingBass = "Alternating bass";

    /// <summary>Whether a section's bass walks a boogie (a <c>bool</c>; <see cref="Composition.SectionGenerator.BoogieChance" />).</summary>
    public const string Boogie = "Boogie";

    /// <summary>Where a section holds its pedal, none where it holds none (a <see cref="Composition.PedalPlace" />?).</summary>
    public const string SectionPedal = "Section pedal";

    /// <summary>Where the drums take the kick out, from a span's start to its line (an <c>ImmutableArray</c> of <c>(double From, double To)</c>).</summary>
    public const string KickOuts = "Kick-outs";

    /// <summary>Where the time drums roll, the rolls the hat strikes a note in to roll from, from a roll's start to the beat it rolls into, at its rate a beat (an <c>ImmutableArray</c> of <c>(double From, double To, int Rate)</c>).</summary>
    public const string HatRolls = "Hat rolls";

    /// <summary>
    ///     The bars a hat roll is free to play in, no fill, build roll, stop time as drawn or played, drum solo nor the form's
    ///     stopping the hats meeting them, each its start and end, in a song whose hi-hat keeps time (an <c>ImmutableArray</c> of
    ///     <c>(double Start, double End)</c>).
    /// </summary>
    public const string HatRollBars = "Hat roll bars";

    /// <summary>A line part's notes leaning on a tension, landing on one, and in all, as it is placed (a tuple of three <c>int</c>s).</summary>
    public const string LineDevices = "Line devices";

    /// <summary>An appearance whose counter-melody imitates a line: its place, the line's part and how many bars later (an <c>(int, TrackRole, int)</c>, <see cref="Composition.LineDoubling.ImitationChance" />).</summary>
    public const string Imitation = "Imitation";

    /// <summary>An appearance whose counter-melody echoes a line on its own channel: its place, the line's part and how many beats later (an <c>(int, TrackRole, double)</c>, <see cref="Composition.LineDoubling.EchoChance" />).</summary>
    public const string LineEcho = "Line echo";

    /// <summary>The part the song opens on alone, none where it opens otherwise (a <see cref="Songs.TrackRole" />?).</summary>
    public const string OpeningAlone = "Opening alone";

    /// <summary>The figures a section's players play in place of their own rhythms, by their players (an <c>ImmutableDictionary</c> of <see cref="FigurePlayer" /> and the figure's name, <see cref="Composition.Figures" />).</summary>
    public const string Figures = "Figures";

    /// <summary>
    ///     An appearance under a solo whose players play a figure apart from its section's: its place and the figures it plays,
    ///     its section's others with them (an <c>(int, ImmutableDictionary)</c> of the place and <see cref="FigurePlayer" />
    ///     with the figure's name, <see cref="Composition.Figures.SoloWalkOdds" />).
    /// </summary>
    public const string FiguresUnderSolo = "Figures under a solo";

    /// <summary>Whether a section pushes its chord changes (a <c>bool</c>).</summary>
    public const string Push = "Push";

    /// <summary>
    ///     The chord changes a part pushes an eighth early, by its track, where it pushes any (an
    ///     <c>ImmutableArray&lt;double&gt;</c> of the changes' places, each where the change falls, not where the push strikes it;
    ///     <see cref="Composition.Pushes.Apply" />).
    /// </summary>
    public const string PushedChanges = "Pushed changes";

    /// <summary>What a section's guitars play as, calm, heavy or their own (a <see cref="SectionFormKind" />; <see cref="Composition.SectionForm" />).</summary>
    public const string SectionForm = "Section form";

    /// <summary>The appearances whose guitars play a heavy section's form, louder than the song (an <c>ImmutableArray&lt;int&gt;</c> of their indices; <see cref="Composition.SectionForm" />).</summary>
    public const string HeavyAppearances = "Heavy appearances";

    /// <summary>
    ///     An appearance of the song's last louder return whose section draws its melody raised (<see cref="Composition.OctaveUp" />):
    ///     its place among the song's sections and whether it is raised, which it is only where the melody has room for the
    ///     whole return an octave up (a tuple of an <c>int</c> and a <c>bool</c>).
    /// </summary>
    public const string OctaveUp = "Melody an octave up";

    /// <summary>What the song's drums do, keep time or mark its form (a <see cref="Composition.DrumJob" />).</summary>
    public const string DrumJob = "Drum job";

    /// <summary>The drums marking the song's form, by their tracks, empty where its drums keep the groove or it has none (an <c>ImmutableArray</c> of <c>int</c>).</summary>
    public const string DrumMarks = "Drum marks";

    /// <summary>The ornaments the song's lines play (an <c>ImmutableArray</c> of <see cref="Composition.Ornament" />).</summary>
    public const string Ornaments = "Ornaments";

    /// <summary>A section's home, its step above the song's tonic (an <c>int</c>, <see cref="Progressions.GenerateHome" />).</summary>
    public const string SectionHome = "Section home";

    /// <summary>The progression a genre names that a section plays (a <c>string</c>, <see cref="Progressions.Templates" />), none for its own drawn.</summary>
    public const string NamedProgression = "Named progression";

    /// <summary>Whether a section vamps on its home (a <c>bool</c>, <see cref="SectionGenerator.Vamp" />).</summary>
    public const string Vamp = "Vamp";

    /// <summary>Whether a section plays the song's first section's harmony, a loop (a <c>bool</c>, <see cref="SectionGenerator.Loop" />).</summary>
    public const string Loop = "Loop";

    /// <summary>Whether a section moves a chromatic line inside its held chords, as it plays it (a <c>bool</c>, <see cref="Composition.InnerLines.Apply" />).</summary>
    public const string InnerLines = "Inner lines";

    /// <summary>Whether a section suspends its held chords, as it plays it (a <c>bool</c>, <see cref="Composition.InnerLines.ApplySuspensions" />).</summary>
    public const string Suspensions = "Suspensions";

    /// <summary>Whether a section calls and its band answers, the melody singing every phrase's first half (a <c>bool</c>, <see cref="Composition.CallAndResponse" />).</summary>
    public const string CallAndResponse = "Call and response";

    /// <summary>
    ///     Whether a section turns its pattern around, its last bar a V or a ii–V into its start, and whether that changes a
    ///     chord, a last bar on V already playing none (a <c>(bool Turns, bool Changes)</c>).
    /// </summary>
    public const string Turnaround = "Turnaround";

    /// <summary>Where a section plays its appearances' first phrase in stop time, the phrases' starts, none for none (an <c>ImmutableArray&lt;double&gt;</c>).</summary>
    public const string StopTime = "Stop time";

    /// <summary>A part a silent start holds its opening note from the song's first beat in, one entry each (a <see cref="Songs.TrackRole" />; <see cref="Composition.SilentStart" />).</summary>
    public const string SilentStart = "Silent start";

    /// <summary>Whether the song stops at all, its sections then drawing stop time and ensemble hits (a <c>bool</c>; <see cref="Composition.StopTime.SongChance" />).</summary>
    public const string Stops = "Stops";

    /// <summary>Where a section strikes its last bar before a louder one in ensemble hits, the bars' starts, none for none (an <c>ImmutableArray&lt;double&gt;</c>).</summary>
    public const string EnsembleHits = "Ensemble hits";

    /// <summary>A line a section builds to and drops at, the band out for the bar before it (a <c>double</c>, the line's place).</summary>
    public const string Drop = "Drop";

    /// <summary>Where a lift drops with the band playing on, filtered, over the bar before it (a <c>double</c>, its position).</summary>
    public const string FilteredDrop = "Filtered drop";

    /// <summary>Whether a song plays its last section once more (a <c>bool</c>).</summary>
    public const string LastRepeat = "Last repeat";

    /// <summary>Whether the song's last chorus played twice plays its first pass built up from the voice alone (a <c>bool</c>; <see cref="Composition.SongForms.BreakdownChorusChance" />).</summary>
    public const string BreakdownChorus = "Breakdown chorus";

    /// <summary>
    ///     A line's walk into a change of section with the drums' run (<see cref="Composition.LineFills" />): the line the
    ///     section changes at and the walk's notes' places (a tuple of a <c>double</c> and an array of <c>double</c>s).
    /// </summary>
    public const string LineFill = "Line fill";

    /// <summary>
    ///     The bass's walk up or down into a chord within a section (<see cref="Composition.LineFills.WalkUps" />): the change it
    ///     walks into and the walk's notes' places (a tuple of a <c>double</c> and an array of <c>double</c>s).
    /// </summary>
    public const string WalkUp = "Walk-up";

    /// <summary>
    ///     The parts the song holds back at its start, and the appearance each enters at, by its place among the song's
    ///     sections (an <c>ImmutableDictionary</c> of <see cref="Songs.TrackRole" />s and <c>int</c>s).
    /// </summary>
    public const string LateEntries = "Late entries";

    /// <summary>
    ///     An appearance's texture: its place among the song's sections, its kind, the parts each phrase leaves out and the
    ///     parts it plays alone, none where it plays none alone (a tuple of an <c>int</c>, a <see cref="Composition.TextureKind" />,
    ///     an <c>ImmutableArray</c> of <c>ImmutableHashSet</c>s of <see cref="Songs.TrackRole" />s and an <c>ImmutableHashSet</c> of them).
    /// </summary>
    public const string Texture = "Texture";

    /// <summary>
    ///     A line doubled in a section: the section's place in the song, the part doubled, the part doubling and the scale
    ///     steps between them (a tuple of an <c>int</c>, two <see cref="Songs.TrackRole" />s and an <c>int</c>).
    /// </summary>
    public const string LineDoubling = "Line doubling";

    /// <summary>
    ///     A section's harmonised melody in a block, the counter-melody stacking its chord under its note: the section's
    ///     place in the song (an <c>int</c>).
    /// </summary>
    public const string BlockHarmony = "Block harmony";

    /// <summary>
    ///     Whether a section the solo part may answer the melody in does, outside its solos and where the counter-melody
    ///     rests: the section's place and whether it answers (a tuple of an <c>int</c> and a <c>bool</c>).
    /// </summary>
    public const string SoloAnswers = "Solo answers";

    /// <summary>
    ///     Every bar the band strikes, stop time's, a bar of ensemble hits' or a drum solo's, a phrase nothing carries not
    ///     among them, with its hits (an <see cref="System.Collections.Immutable.ImmutableArray{T}" /> of tuples of its start,
    ///     its end and its hits' places, an <see cref="System.Collections.Immutable.ImmutableArray{T}" /> of <c>double</c>s).
    /// </summary>
    public const string StruckBars = "Struck bars";

    /// <summary>
    ///     An echoing part's lean to a delay its echoes fall in its own gaps at (<see cref="Expression.InGaps" />): the share
    ///     of its notes whose echo falls clear, expected over its delays as the songs weigh them, and as the lean weighs them
    ///     (a tuple of two <c>double</c>s).
    /// </summary>
    public const string EchoGaps = "Echo gaps";

    /// <summary>A part that solos in the song, and the soloist it is (a tuple of a <see cref="Songs.TrackRole" /> and a <see cref="Soloist" />).</summary>
    public const string Soloist = "Soloist";

    /// <summary>
    ///     A pitched solo's segments: the appearance's place, whether the solo is of its own rather than on the melody, and
    ///     its plan (a tuple of an <c>int</c>, a <c>bool</c> and an array of <see cref="SoloLines.Segment" />s).
    /// </summary>
    public const string SoloGestures = "Solo gestures";

    /// <summary>A drum solo: the appearance's place, its plan and who plays under it (a <see cref="Composition.DrumSolo" /> record).</summary>
    public const string DrumSolo = "Drum solo";

    /// <summary>What a drum solo's feet keep time with, where they keep it, as it plays, the groove's kick in a meter the others' patterns do not fit (an <c>(int Index, SoloFeet Feet)</c>, by the appearance's place).</summary>
    public const string DrumSoloFeet = "Drum solo feet";

    /// <summary>
    ///     A solo's run or lick: its start, its shape, the sizes of the cells it starts in turn, and how many of its notes come
    ///     before its first, the rest of a cell a run going on from the gesture before plays (a tuple of a <c>double</c>, a
    ///     <see cref="Composition.SoloShape" />, an array of <c>int</c>s and an <c>int</c>).
    /// </summary>
    public const string SoloCells = "Solo cells";

    /// <summary>A solo's phrase restating the phrase before's motif: its gesture's start and how far later it plays it, 0 where in place (a tuple of two <c>double</c>s).</summary>
    public const string SoloMotif = "Solo motif";

    /// <summary>A solo on the melody's tune, every note of the melody it plays: their starts, their pitches as the soloist plays them and their held lengths as sung (an array of tuples of a <c>double</c>, an <c>int</c> and a <c>double</c>).</summary>
    public const string SoloTune = "Solo tune";

    /// <summary>A surf drop, a guitar's slide down the neck into a louder section: the bar it plays, its start and its end (a tuple of two <c>double</c>s).</summary>
    public const string SurfDrop = "Surf drop";

    /// <summary>An appearance a part tremolo-picks its notes in, by the part's track and the appearance's section: its place among the song's appearances and the step it picks at, in beats (a tuple of an <c>int</c> and a <c>double</c>; <see cref="Articulations.Choose" />, played by <see cref="Articulations.Tremolo" />).</summary>
    public const string Tremolo = "Tremolo";

    /// <summary>An appearance a part builds out of, its last bar picked faster and faster into the louder one, by the part's track and the appearance's section: its place among the song's appearances (an <c>int</c>; <see cref="Articulations.Choose" />).</summary>
    public const string TremoloBuild = "Tremolo build";

    /// <summary>Whether a song plays its cycle's last pass as its head, none of it soloed (a <c>bool</c>; <see cref="SongForms.HeadOutChance" />).</summary>
    public const string HeadOut = "Head out";

    /// <summary>A solo's run landing on a change of chord: the note's place and how many scale steps its cell moved (a tuple of a <c>double</c> and an <c>int</c>).</summary>
    public const string SoloLanding = "Solo landing";

    /// <summary>
    ///     A pitched solo's line as its soloists take it: the appearance's place and how many of the melody's notes there are
    ///     to solo on (a tuple of two <c>int</c>s), none leaving the parts to play as they would.
    /// </summary>
    public const string SoloLine = "Solo line";

    /// <summary>
    ///     Whether a part that may play its line in octaves in a section does: the section's place, the part, the
    ///     section's energy and whether it does (a tuple of an <c>int</c>, a <see cref="Songs.TrackRole" />, a
    ///     <c>double</c> and a <c>bool</c>).
    /// </summary>
    public const string Octave = "Octave";

    /// <summary>
    ///     A solo: its appearance's place among the song's sections, and its plan (a tuple of an <c>int</c> and a
    ///     <see cref="Composition.SoloPlan" />).
    /// </summary>
    public const string Solo = "Solo";

    /// <summary>A pitched solo a second part joins as its twin, a third apart (an <c>(int Index, TrackRole Second)</c>, by the appearance's place; <see cref="Composition.Solos.Twinned" />).</summary>
    public const string SoloTwin = "Solo twin";

    /// <summary>
    ///     A pitched solo's later passes backed by a part that rested through its first, the riff or the counter-melody, held on
    ///     its chords' guide tones or playing its own line, quieter (an <c>(int Index, TrackRole Part, SoloBackground Kind)</c>, by
    ///     the appearance's place; <see cref="Composition.Solos.Backgrounds" />).
    /// </summary>
    public const string SoloBackground = "Solo background";

    /// <summary>How a section's chords are broken (an <see cref="Composition.ArpeggioPattern" />).</summary>
    public const string Arpeggio = "Arpeggio";

    /// <summary>The figures a chords part breaks its chords in through a song, its vocabulary (an <c>ImmutableArray</c> of <see cref="Composition.ArpeggioFigure" />).</summary>
    public const string ArpeggioVocabulary = "Arpeggio vocabulary";

    /// <summary>How a section's broken chords fall under each chord, where not in the part's own rhythm or a steady pulse (an <see cref="Composition.ArpeggioRhythm" />).</summary>
    public const string ArpeggioRhythm = "Arpeggio rhythm";

    /// <summary>The notes a pass of a part's figure plays over each of its chords through the song, as a section plays it (an <c>int</c>, <see cref="Composition.ArpeggioSlots" />).</summary>
    public const string ArpeggioSlots = "Arpeggio slots";

    /// <summary>The steady pulse a section's part breaking its chords plays them in, in beats (<see cref="Composition.BrokenPulse" />), where its own rhythm does not stay.</summary>
    public const string BrokenPulse = "Broken pulse";

    /// <summary>
    ///     A part's instrument in a section, where it switches or articulates: the section's place among the song's, the
    ///     part, its program, how it articulates and the variant (a tuple of an <c>int</c>, a <see cref="Songs.TrackRole" />,
    ///     an <c>int</c>, an <see cref="Composition.ArticulationMode" /> and an <c>int</c>).
    /// </summary>
    public const string InstrumentOverTime = "Instrument over time";

    /// <summary>
    ///     A stretch of an appearance a part plays on the instrument a choice point gave it, over its form's or beside another part
    ///     on the same instrument (a <see cref="Composition.PlayedChoice" />, <see cref="Composition.LanePoints.TellChoices" />).
    /// </summary>
    public const string InstrumentPoint = "Instrument point";

    /// <summary>
    ///     Where a part's switch in an appearance was forced, a part it keeps apart from playing its own sound there, which it
    ///     leaves whichever way the energy goes (the appearance's index, an <c>int</c>; <see cref="InstrumentsOverTime.Plan" />).
    /// </summary>
    public const string InstrumentSwitchForced = "Instrument switch forced";

    /// <summary>How many times a section plays its pattern as drawn, before a deceptive cadence plays its last pass again (an <c>int</c>; <see cref="DeceptiveCadence" />).</summary>
    public const string SectionLength = "Section length";

    /// <summary>A section's scale (<see cref="Scale" />).</summary>
    public const string SectionScale = "Section scale";

    /// <summary>The register a section's melody aims at in each bar of its pattern (an <c>ImmutableArray</c> of doubles).</summary>
    public const string MelodyContour = "Melody contour";

    /// <summary>Where a section's melody phrases end (an <c>ImmutableArray</c> of ints): every bar of its pattern's beat before which its last note starts, 0 for a bar no phrase ends in (<see cref="MelodyLayers.PhraseEnds" />).</summary>
    public const string MelodyPhraseEnds = "Melody phrase ends";

    /// <summary>The feel a song plays in, or a section changes it to (an <c>int</c>, a step of the rhythm's period, see <see cref="Feels" />).</summary>
    public const string Feel = "Feel";

    /// <summary>
    ///     The feel a part plays in a section, a pitched part's by its track, a drum's by its own, as its choice names it (a
    ///     <c>(string Choice, string Feel)</c>, such as <c>("feel.bass", "straight")</c>, <see cref="GenreChoices.PartFeels" />).
    /// </summary>
    public const string PartFeel = "Part feel";

    /// <summary>
    ///     Every part's rhythm settings as the song's genre has them, on its scale from 0 through 0.5, as the songs have them,
    ///     to 1, which a section's part set inherits (an <c>ImmutableDictionary</c> of the choice's name and its settings' values, <see cref="SongSets" />).
    /// </summary>
    public const string PartRhythms = "Part rhythms";

    /// <summary>How far a song strays from convention, its base and every facet (an <see cref="Unconventionality" />).</summary>
    public const string SongUnconventionality = "Song unconventionality";

    /// <summary>How far a section strays from convention, every facet (an <see cref="Unconventionality" />).</summary>
    public const string SectionUnconventionality = "Section unconventionality";

    /// <summary>A section's progression, its chords' roots in steps above its home (an <c>ImmutableArray</c> of <c>int</c>).</summary>
    public const string Progression = "Progression";

    /// <summary>
    ///     The step a section's cadence could raise, none where the scale allows none, and whether it does (an
    ///     <c>(int?, bool)</c>).
    /// </summary>
    public const string CadenceRaise = "Cadence raise";

    /// <summary>
    ///     A section's deceptive cadence, the pass that starts on the sixth and the beat of its pattern its sixth ends on,
    ///     the pass after it its last, played again from home; none where it does not deceive (a <see cref="DeceptiveCadence" />).
    /// </summary>
    public const string DeceptiveCadence = "Deceptive cadence";

    /// <summary>
    ///     A section's cadential six-four, where in its pattern it starts and where the V it resolves to does; none where its
    ///     cadence plays none, a loop's its source's (a <see cref="CadentialSixFour" />).
    /// </summary>
    public const string CadentialSixFour = "Cadential six-four";

    /// <summary>
    ///     A stage of the song after it is put together, as it ends: its name and how many events or notes every track has
    ///     (a tuple of a <c>string</c> and an <c>ImmutableSortedDictionary</c> of tracks and counts; <see cref="SongStages" />).
    /// </summary>
    public const string SongStage = "Song stage";

    /// <summary>Whether a section's guitars and picked bass chug, their repeats palm-muted (a <c>bool</c>).</summary>
    public const string Chugs = "Chugs";

    /// <summary>Whether a section's riff plays in power chords (a <c>bool</c>).</summary>
    public const string RiffPowerChords = "Riff power chords";

    /// <summary>Whether a section's melody is on a hook, its repeated bars singing their first's notes (a <c>bool</c>).</summary>
    public const string MelodyHook = "Melody hook";

    /// <summary>Whether a hooked section's melody moves its repeats along the scale over another chord (a <c>bool</c>; <see cref="Composition.MelodyLayers.HookMovesChance" />).</summary>
    public const string MelodyHookMoves = "Melody hook moves";

    /// <summary>
    ///     Every appearance's identity, in the order played, its section's appearance in the base and its copy (an
    ///     <c>ImmutableArray&lt;(int Ordinal, int Copy)&gt;</c>; <see cref="Composition.GivenForm" />).
    /// </summary>
    public const string AppearanceIdentities = "Appearance identities";

    /// <summary>
    ///     The appearances that play a variant of their section of their own, by their places among the song's sections, whose
    ///     entries the trace records as theirs (an <c>ImmutableArray&lt;int&gt;</c>; <see cref="Events.StateTraceEntry.Appearance" />).
    /// </summary>
    public const string Variants = "Variants";

    /// <summary>
    ///     How a length leans every section's plays, and whether the song has a length that leans them (a <c>(double Lean,
    ///     bool HasTarget)</c>; <see cref="Composition.SongOverrides.PlaysLean" />).
    /// </summary>
    public const string PlaysLean = "Plays lean";

    /// <summary>A section's phrase scheme, which bars repeat which (a <see cref="Composition.PhraseScheme" />).</summary>
    public const string PhraseScheme = "Phrase scheme";

    /// <summary>
    ///     A part's bar patterns over its section's pattern, by track, the drums' by theirs (<see cref="FillGenerator.DrumsTrace" />):
    ///     every bar's letter, as the index of the bar pattern it plays, from 0 (an <c>ImmutableArray&lt;int&gt;</c>).
    /// </summary>
    public const string BarLetters = "Bar letters";

    /// <summary>A section's chords' own scales, in the progression's order (<see cref="ChordScale" />).</summary>
    public const string ChordScales = "Chord scales";

    /// <summary>How far a song's harmony strays from convention (a <see cref="HarmonicUnconventionality" />), and its scale.</summary>
    public const string SongHarmony = "Song harmony";

    /// <summary>How far a section's harmony strays from convention (a <see cref="HarmonicUnconventionality" />).</summary>
    public const string SectionHarmony = "Section harmony";

    /// <summary>How far a song's rhythm strays from convention (a <see cref="RhythmicUnconventionality" />).</summary>
    public const string SongRhythm = "Song rhythm";

    /// <summary>
    ///     The key changes led into by a chain of chords: each change's place, its chain's chords' starts and how it is led
    ///     into (an <c>ImmutableArray</c> of tuples of a <c>double</c>, an <c>ImmutableArray</c> of <c>double</c>s and a
    ///     <see cref="Composition.KeyChange.Device" />).
    /// </summary>
    public const string KeyPreparation = "Key preparation";

    /// <summary>A song's sections in its order and their roles (a <see cref="SongStructure" />).</summary>
    public const string SongForm = "Song form";

    /// <summary>A song's intro and ending as a point list meets them, whether they play time of their own (a <see cref="Composition.SongEnds" />).</summary>
    public const string SongEnds = "Song ends";

    /// <summary>The parts a song leaves out (an <c>ImmutableHashSet</c> of <see cref="Songs.TrackRole" />).</summary>
    public const string SongParts = "Song parts";

    /// <summary>A section's own key, in semitones from the song's, 0 for none, apart from any lift (an <c>int</c>, <see cref="Composition.KeyChange.SectionSteps" />).</summary>
    public const string SectionKey = "Section key";

    /// <summary>The band of a genre's tempo range a song plays in, where the genre weighs them; none otherwise (a <see cref="Composition.TempoBand" />?).</summary>
    public const string TempoBand = "Tempo band";

    /// <summary>Where a song changes key, and by how many semitones, up or down (an <c>ImmutableArray</c> of <see cref="Composition.KeyChange" />, empty for none).</summary>
    public const string KeyChange = "Key change";

    /// <summary>Every appearance's tempo as a multiple of the song's, by its place among the song's sections (an <c>ImmutableArray&lt;double&gt;</c>).</summary>
    public const string SectionTempo = "Section tempo";

    /// <summary>Every section's meter, by its id (an <c>ImmutableDictionary&lt;int, Meter&gt;</c>).</summary>
    public const string SectionMeter = "Section meter";

    /// <summary>Every section's polymeter, by its id, for those that play one (an <c>ImmutableDictionary&lt;int, Polymeter.Plan&gt;</c>).</summary>
    public const string Polymeter = "Polymeter";

    /// <summary>How a song swings (a <see cref="Swing" />).</summary>
    public const string Swing = "Swing";

    /// <summary>Where a song's pitched tracks sit from left to right (an <c>ImmutableDictionary</c> of tracks and pans).</summary>
    public const string Panning = "Panning";

    /// <summary>The meter a song's bars are in (a <see cref="Meter" />).</summary>
    public const string Meter = "Meter";

    /// <summary>What a song's drums are (a <see cref="DrumSetup" />).</summary>
    public const string DrumSetup = "Drum setup";

    /// <summary>The drums a section plays, its leads and the drums that double them (a <see cref="SectionKit" />).</summary>
    public const string Kit = "Kit";

    /// <summary>The drums a section has double a lead (an <c>ImmutableDictionary</c> of drum tracks and their <see cref="Doubling" />s).</summary>
    public const string Doubles = "Doubles";

    /// <summary>
    ///     The drums a section has play on the feel of a lead, bound to it or colouring its role (an
    ///     <c>ImmutableDictionary</c> of drum tracks and their leads' tracks).
    /// </summary>
    public const string FeelLeads = "FeelLeads";

    /// <summary>The roles a section draws again for the song's drums (an <c>ImmutableDictionary</c> of drum tracks and <see cref="DrumRole" />s).</summary>
    public const string DrumRoles = "Drum roles";

    /// <summary>The strokes a section changes from the song's (an <c>ImmutableDictionary</c> of drum tracks and sound indices).</summary>
    public const string DrumStrokes = "Drum strokes";

    /// <summary>Whether a section plays its percussion without the drum kit (a <c>bool</c>).</summary>
    public const string PercussionOnly = "Percussion only";

    /// <summary>How a section's drums play the bars of its later letters (a <see cref="BarDrums" />).</summary>
    public const string DrumPresence = "Drum presence";

    /// <summary>The chance a note of a section's melody's answer is mutated from the question's (a <c>double</c>).</summary>
    public const string MelodyAnswer = "Melody answer";

    /// <summary>How much a song improvises its melody as its sections recur (a <c>double</c>, <see cref="Composition.MelodyLayers.Improvisation" />).</summary>
    public const string MelodyImprovisation = "Melody improvisation";

    /// <summary>A bar pattern's state, with its phrase scheme.</summary>
    public const string BarPattern = "Bar pattern";

    /// <summary>The chord a note plays over.</summary>
    public const string Chord = "Chord";

    /// <summary>What a line's fill and landing are (<see cref="FillDecision" />).</summary>
    public const string FillDecision = "Fill decision";

    /// <summary>Whether a song bends its tempo at its phrases' edges (a <c>bool</c>; <see cref="Composition.Rubato" />).</summary>
    public const string Rubato = "Rubato";

    /// <summary>How far a song's intensity moves its sections' energy, 0 where its energy does not follow it (a <c>double</c>; <see cref="Composition.SectionEnergy.MoodStep" />).</summary>
    public const string MoodEnergy = "Mood energy";

    /// <summary>Where a fill keeps its feet under its run, from its start to its line, and what they keep (a <c>(double, double, FillFeet)</c>; <see cref="FillLayers.Feet" />).</summary>
    public const string FillFeet = "Fill feet";

    /// <summary>A drum's hit in place of the groove's, by its kind (a <c>HitKind</c>): a fill's, a landing's, a drum solo's or a build's; only the hits played, not one another took the place of or a track left empty gave up.</summary>
    public const string Fill = "Fill";

    /// <summary>A section's appearance's drum edits, its place and how many (a <c>(int, int)</c>; <see cref="Composition.Mutations" />).</summary>
    public const string Mutations = "Mutations";

    /// <summary>Whether the song's groove mutates, its sections then drawing whether they do (a <c>bool</c>; <see cref="Composition.Mutations.SongChance" />).</summary>
    public const string MutatingSong = "Mutating song";

    /// <summary>Whether a section's groove mutates, every appearance of it, in a song whose groove does (a <c>bool</c>; <see cref="Composition.Mutations.SectionChance" />).</summary>
    public const string MutatingSection = "Mutating section";

    /// <summary>Where the song's whole mix is filtered (<see cref="Composition.MixFilterPlan" />).</summary>
    public const string MixFilter = "Mix filter";

    /// <summary>Whether a section is a heavy band's breakdown (a <c>bool</c>; <see cref="Composition.Breakdowns" />).</summary>
    public const string Breakdown = "Breakdown";

    /// <summary>Whether a section's riff plays its weak notes on a drone (a <c>bool</c>; <see cref="Composition.SectionGenerator.DroneChance" />).</summary>
    public const string Drone = "Drone";

    /// <summary>Whether a section's melody is sung in 8ths, no note of it shorter (a <c>bool</c>; <see cref="Composition.MelodyLayers.SungEighths" />).</summary>
    public const string SungEighths = "Sung eighths";

    /// <summary>
    ///     The bar of a section's pattern, from 0, its melody sings in triplets (an <c>int</c>), none where it sings none
    ///     (<see cref="Composition.MelodyLayers.Triplets" />).
    /// </summary>
    public const string TripletFlow = "Triplet flow";

    /// <summary>How a section's energy moves over its phrases, its course (a <see cref="Composition.SectionCourse" />; <see cref="Composition.SectionCourses" />).</summary>
    public const string Course = "Course";

    /// <summary>Which of a section's course's readers the song plays, the loop's gate and the time feel (a <c>(bool Gate, bool Feel)</c>; <see cref="Composition.SectionCourses" />).</summary>
    public const string CourseReaders = "Course readers";

    /// <summary>
    ///     The bars whose drums a section's course turns a step from its time feel, each its start and its step, 1 slower and -1
    ///     quicker (an <c>ImmutableArray&lt;(double Start, int Step)&gt;</c>; <see cref="Composition.SectionCourses.Turn" />).
    /// </summary>
    public const string FeelTurns = "Feel turns";

    /// <summary>The song's mood (a <see cref="Composition.Mood" />).</summary>
    public const string Mood = "Mood";

    /// <summary>Whether a section is one the riff's twin leads in (a <c>bool</c>; <see cref="Composition.LineDoubling.TwinLeadChance" />).</summary>
    public const string TwinLead = "Twin lead";

    /// <summary>The section a loop's riff and bass are, the song's first, whose devices and figures they play (an <c>int</c>; <see cref="Composition.GeneratedSection.LinesFrom" />).</summary>
    public const string LinesFrom = "Lines from";

    /// <summary>Whether the song leaves its time at all, its sections then drawing half or double time (a <c>bool</c>; <see cref="Composition.Groove.DepartChance" />).</summary>
    public const string TimeChanges = "Time changes";

    /// <summary>Whether a section's riff is a figure, its first bar's notes kept over the chords that follow (a <c>bool</c>; <see cref="Composition.SectionGenerator.RiffHookChance" />).</summary>
    public const string RiffHook = "Riff hook";

    /// <summary>Whether a section's snare plays ghost notes (a <c>bool</c>; <see cref="Composition.Ghosts" />).</summary>
    public const string Ghosts = "Ghosts";

    /// <summary>
    ///     The bars the snares ghost in, those a ghosting section plays that keep no ghost out, and the ghost notes they play
    ///     there (an <c>(int Bars, int Notes)</c>; <see cref="Composition.Ghosts" />), where a section ghosts and the song has
    ///     a snare keeping the backbeat.
    /// </summary>
    public const string GhostNotes = "Ghost notes";

    /// <summary>The sections whose last bar is cut short (an <c>ImmutableHashSet&lt;int&gt;</c>; <see cref="Composition.ShortBars" />).</summary>
    public const string ShortBars = "Short bars";

    /// <summary>Whether the song's snare flams in its fills and drags into its backbeats (a <c>(bool Flams, bool Drags)</c>; <see cref="Composition.DrumOrnaments" />).</summary>
    public const string DrumOrnaments = "Drum ornaments";

    /// <summary>A song's stream placed in a section, its seed as the takes have it, by its place as its stage has it (a <see cref="Composition.TakenStream" />).</summary>
    public const string TakenStream = "Taken stream";

}
