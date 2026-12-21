# Every state timeline the engine has (for daw.md §5)

146 kinds of state (`StateKind`s), from `Rmg.Core/Events/StateKinds.cs` and `Rmg.Core/Composition/CompositionStateKinds.cs`
(the nested families counted once each: `Rhythm.*` with its `Period.*` and `Phase.*`, `Fill.*`, `Incremental.*`,
`Pool.*`):

- **115 render kinds** (`StateScope.Render`): what the notes are realized and played from; they reach `Realizer` and
  `Render`.
- **31 generation kinds** (`StateScope.Composition`): read only while a section's notes are drawn, gone before the song
  is put together.

**States and options.** The genre's options are not states. An option is a choice the song draws, such as a section's
feel, an effect or an instrument. The draw then writes one or more states, and one state often carries many options:
`Echo` holds every echo device's choice, and `Instrument` every instrument switch. The editor's value lanes (§4) are
those choices, one per appearance. The lanes below are the states the choices write, along the time.

**Song** means one timeline the whole band shares (`isShared`). **Part** means each part's own timeline, or each note's.
A kind may live on a timeline, or only on single notes (one note's mark). Which kinds actually carry values on a
timeline, and how often they change, is what E1's report measures. The **Lane?** column is the proposed classing, to be
confirmed by E1, which `LaneKindsTest` then holds:

- **lane**: shown and editable by points (§5).
- **read-only**: drawn as a lane without handles, its reason given in the row and as the lane's description.
- **value**: already a value lane (§4).
- **note**: a single note's (out of bounds).
- **notes' shape**: the notes themselves (out of bounds).

## Render kinds (115)

### Time and tempo (song)

| Kind | What it is | Lane? |
|---|---|---|
| Tempo | the tempo, multiplied by every layer: section tempos, ramps, rubato, the ending's ritardando | lane (song, song landing; value entry `section.tempo`) |
| SwingDelay | how late a swung pair's second note plays | lane ("Swing", song; points from E5, added, only where the song swings pairs) |
| SwingPeriod | a swung pair's length | read-only (in "Swing") |
| SwingLilt | how late a lilted three's second note plays | read-only (in "Swing") |
| SwingWaltz | how early a waltz bar's second pulse plays | read-only (in "Swing"; the waltz stays the song's) |
| TimingOffset | how far a part's notes play off the beat, late above 0 (the pocket) | lane (part, notes landing, every note but the band's hits, in milliseconds) |

### Loudness and mix

| Kind | What it is | Lane? |
|---|---|---|
| Velocity | how hard notes are struck, summed over the song's, section's, part's, bar's and note's layers | lane (part, notes landing, each note's sum; value entry `levels`) |
| AccentScale, AccentTop, AccentPeriod, AccentPhase | how a part's beats are accented | read-only (the note's own layer sets them; "how much accent" a lane later, if asked) |
| Fade | how far the whole band is faded in (intros, fade-outs) | lane (song, song landing, clamped 0–1) |
| MixClosed | how closed the whole mix's filter is (filtered drops) | lane (song, "Mix points" landing right after "Mix filter", which rewrites it, MixFilter.cs:122; from nothing; clamped 0–1) |
| Tone | a part's brightness below its sound's own | lane (part, notes landing, from nothing: a point darkens a part the song left bright) |
| Pump | how deep a pump ducks each beat | lane (part, notes landing, from nothing) |

### Pitch and key

| Kind | What it is | Lane? |
|---|---|---|
| KeyOffset | the key, in semitones (key changes) | value (`section.key`; points would re-voice the chords after their span) |
| ScaleOffsets | the scale | read-only (the mode, a value lane, `section.mode`) |
| ScaleAlterations | a chord's raised or lowered steps | notes' shape |
| ChordRoot, ChordShift | a chord's root, and a chord moved by semitones | notes' shape |
| ScaleStep, Alteration | a placed note's scale step, and its semitones off it | notes' shape |
| ChordNotePitchOffsets, ChordVoicingFixed, ChordRootless, ChordVoicingReset | a chord's shape and voicing | notes' shape |
| VoiceLeading | how smoothly a part's chords move, 0 to 1 | read-only (read while the notes are realized, and a chord leads the next, past its appearance) |
| ChordChange, ChordApproach, ChordArrival | where chords change, and how the bass leads into them | notes' shape |
| InnerLine, Suspension, InnerStep, BassSounds | inner lines, suspensions, a rootless chord's root left to the bass | notes' shape |
| Wow | a tape's pitch drift, in cents | read-only |
| Detune | a part's detune, in cents | read-only (signed: its sign is its direction, Expression.cs:849; a point would detune the other way) |

### Note length and playing style

| Kind | What it is | Lane? |
|---|---|---|
| NextNoteDurationFactor | how long notes are held toward the next one (staccato to legato) | read-only ("Length": read while the notes are realized, before any landing) |
| QuarterNoteDurationPower | how a note's length scales with the gap to the next | read-only (in "Length") |
| HeldDuration | a note's length set outright | note |
| Legato | a note slurred from the one before | read-only (an on/off mark, which adding cannot adjust) |
| PalmMute | palm-muted notes | read-only (an on/off mark) |
| Strum | how far apart a guitar's chord strikes its strings, its sign the stroke's direction | read-only (signed) |
| Stroke | how long a guitar's stroke takes | read-only (the song's, one value) |
| Picked | a tremolo-picked note's stroke | note |
| Articulation | how a part plays its notes where it is | value (the part's style) |
| GateLength | the share of the way to its next note a looping part's note sounds | read-only (a section course's) |
| Gate | the 16ths a trance gate lets sound | read-only (a bar's bit pattern; the gate device is a value) |

### Effects (Expression)

| Kind | What it is | Lane? |
|---|---|---|
| Vibrato, VibratoRate, VibratoDelay, WideVibrato | vibrato depth, rate, delay and a guitar's wide vibrato | lane (part, notes landing: Vibrato's depth, from nothing, with the section's drawn rate and wait), the rest read-only (WideVibrato in scale steps) |
| Bend, BendDepth, BendRise | a note's bend, its depth and how long it takes | note |
| Swell | a note swelled in | read-only (an on/off mark) |
| Tremolo | tremolo depth | lane "Tremolo depth" (part, notes landing, from nothing: a 16th tremolo of the point's depth) |
| Filter, FilterDepth, FilterCycle | a filter sweep's movement, depth and cycle | lane (part, notes landing: FilterDepth, only where a filter plays), the rest read-only |
| Echo, EchoOnce | an echo's delay in 16ths, and an echo repeated once | read-only (a delay), note (EchoOnce) |
| Reverb, Chorus | reverb and chorus sends (Reverb stored one more than its send, 0 none) | lane (pitched parts, notes landing, from nothing (a point on a dry part adds a send), clamped to 1–128; the drums' sends are the song's, read-only) |
| AutoPan | auto-pan depth | lane (part, notes landing, from nothing) |
| Pinch | a pinch harmonic | note |
| Cycled | a chord cycled at a sound chip's rate | note |

### Sound and instrument

| Kind | What it is | Lane? |
|---|---|---|
| Instrument | the instrument a part switches to | value (its section instrument entry), and choice points at any beat, landed in the instrument plan (§5, E6) |
| Program | a note's General MIDI program | read-only (what sounds: set per note from the instrument plan, `InstrumentsOverTime.Apply`; the Instrument lane is served off it) |
| SoundsAs | a note played in another part's sound | note |
| DrumStroke | the sound a drum plays steadily | value (the drum's devices) |
| ArticulationOffset, ArticulationIndex | which of a drum's sounds its walk picks; a single hit's sound | read-only (the walk), note (a hit) |
| OpenChords, PowerChord | chords as root and fifth; a riff's power chords | value (the part's devices) |

### Broken chords (arpeggios)

| Kind | What it is | Lane? |
|---|---|---|
| Arpeggio, ArpeggioRhythm, ArpeggioOrder, ArpeggioSlots | how chords are broken, their rhythm, order and notes | value (`arpeggio.<part>`), the rest read-only |
| ArpeggioPass | a note laid in a pass of the pattern | note |
| Colour | the tone a broken chord lays on it | value |

### Lines (melody, bass, riff, solos)

| Kind | What it is | Lane? |
|---|---|---|
| LineRegister | how far above or below its range's middle a line aims, per bar | read-only (a line goes on from its last note, past the appearance) |
| LineLift | how far a section moves a line's range | read-only (as LineRegister) |
| LineTension, LineAppoggiatura, LineGoal | chances: tensions on strong beats, appoggiaturas, phrases ending on a goal | read-only (chances, which adding would cap by hand; and as LineRegister) |
| LineStep, LineTurn, LineScale, LineApproach, LineLanding, LinePhraseStart | how a line's notes move, turn, pass, lead and land | notes' shape |
| LineHookBar, LineHookMoves | a hooked line's bar and its moves | notes' shape |
| LinePedal, LineDrone | a line chugging on a pedal, or droning | value (the part's devices) |
| LineVoices, LinePlanes, LineRaise, Octave | a line's stacked notes, planing, octaves up, octaves | value (where a device), else note |
| LinePickup, Walk, Doubled | a pickup note, a walk into the next section, a doubled note | note |
| LineSolo, LineAnswer, SoloRelease | a solo's notes, an answer's, a solo's release | note |
| SoloIntensity | how intense a solo is, 0 to 100 | read-only (SoloLines sets it per note while it plays the solo) |
| TwinLead | a riff's twin playing as a soloist | value |
| Pedal, PedalNote | a held pedal and its pitch | value (`section.pedal`), note |

### Rhythm placement

| Kind | What it is | Lane? |
|---|---|---|
| BeatRank | how strong a note's beat is | notes' shape |
| NoteKey | which note of a figure a note is | notes' shape |
| EvenFrom, EvenTo | where a run of even notes (a hat roll) starts and ends | note |
| Ornament, OrnamentStep | a note's grace notes, turn or trill | note |

## Generation kinds (31)

These are read while a section's notes are drawn, before the song is put together. A point on one would have to land
where the section is made (as a `Set` lands, `SetLanding.Section`) and would redraw the notes. Most already have a
value lane that sets them:

| Kind | What it is | Lane? |
|---|---|---|
| Energy | a section's energy | value (`section.energy`) |
| Rhythm.Fullness, Rhythm.Variation, Rhythm.MaxRank, Rhythm.RankOffset, Rhythm.Seed | a part's rhythm: how full, how varied, how fine | value (`rhythm.<part>` settings) |
| Rhythm.Feel | a part's feel | value (`feel.<part>`) |
| Period.Value, Period.Power, Period.Limit, Phase.Value, Phase.Rank, Phase.RankedOffset | a rhythm's period and phase | value (via the rhythm settings) |
| TimeStep | half or double time | value (the drums' time) |
| DrumRole | a drum's role | value |
| Pinned | a drum pinned to its figure | value |
| Fill.RunChance, Fill.Unconventionality | how a fill runs | read-only (the fill is a take, `Take.Fill`) |
| LineStepwiseness | how much a line moves by step rather than leap | value (`stepwiseness`, E4, used as given) |
| LineTripletBar, MelodyPhraseEnd | a melody's triplet bar and phrase end | notes' shape |
| ShortestNote | the shortest note a part plays | read-only |
| Tuning | a part's instrument tuning | read-only |
| NoteDynamics | how far a part's notes move from its level | value (`dynamics`, a factor, E4) |
| Incremental.ConsecutiveOffset, Incremental.RandomOffset, Incremental.Multiplier | a drum's walk among its sounds | read-only |
| ValueSeed | a bar pattern's seed | notes' shape |
| Pool.Index, Pool.Collection, RoleChord | the chord pool, and a chord by its role | notes' shape |

## Counts (proposed, before E1)

14 lanes that take points: 4 for the song (Tempo, Swing, Fade, Mix filter) and 10 for a part (Velocity, Timing, Tone, Pump,
Tremolo depth, Vibrato depth, Filter depth, Auto-pan, Reverb, Chorus), and the Instrument lane's choice points (E6).
Tremolo depth, Pump, Auto-pan, Tone, Vibrato depth, Mix filter and Chorus start from nothing: a point plays them where
the song did not (the owner's answer), as their settings are drawn for every part; Reverb adjusts a send every note
has. Filter depth takes points where the song plays a filter or a section's Effect switch turns one on (E3c), as a
filter needs its kind. Each lands where nothing after it overwrites it: "Song points" after "Key changes"
(Tempo, Fade, Swing), "Mix points" after "Mix filter" (Mix filter), "Points" after "Expression" (the part lanes), the
instrument plan (choice points), as §5 says. A kind stays out of the list if its effect goes on past its appearance (a
line's register, tensions, voice leading, the key), if adding cannot adjust it (flags, delays, signed or encoded
values), or if it is read before any landing (Length). Those are drawn read-only, about 30, so every timeline is seen;
about 25 are already value lanes; the rest are notes or the notes' shape. Lanes ▾ is grouped by owner, has a filter,
and shows by default the lanes with the user's points or an overridden value entry, and the song's lanes whose value
moves inside an appearance. The span rule, in the suite, keeps every lane honest.
