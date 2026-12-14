# Track editor, research 5: a part's own rhythm and feel in a section (the genre's choices at section and part scope)

Checked against the code at `fe19afbe`. Nothing built or run. `C/` = `Rmg.Core/Composition/`, `P/` = `Rmg.WebApi/Client/`.
Line numbers were read with grep at this commit. Counts were made with grep (method below), not by running code.

## Recommendation

1. **One mechanism, "Choices here": `Decide` keyed by the genre's choice and option.** A set value is a genre choice's
   option at an address: `{section, times?, part}`, `choice` (`"arpeggio.chords"`, `"riff"`), `option` where the choice
   has several (`"drone"`, `"speed"`), and a value. The engine's semantics are route (a)'s: the draw is made, then
   replaced, recorded with the drawn value beside it, and a rule that overrides it is reported. The vocabulary is route
   (b)'s: the names, labels, options and descriptions are the genre's (`GenreChoices`, `GenreChoiceDescriptions`). No
   decision has a hand-written label.
2. **The value follows the choice's kind**, with no special cases:
   - **Pool:** one option, exact (an arpeggio, a figure, a feel, a line scale).
   - **Chances:** the option on or off, exact (drone, power chords, a bar of triplets). Like 3c's devices, it replaces
     the drawn bool, the song's gate included.
   - **Values:** an offset added to the genre's shift where the site reads it. For a part's rhythm, it is a state layer
     at the part's section depth, built by the genre's own `GenreRhythm.Of` (`C/GenreRhythm.cs:58`), so it reads
     "Speed −1 step", as the genre editor's slider does.
3. **Scope is data on every genre option.** Each option says where the songs draw it: song, section, part in a
   section, appearance or bar. Each also says which part it belongs to, which moves the page's hand list `PART_CHOICES`
   (`P/genre-editor.js:363-371`) into the engine.
   - `Decide` throws when an option is decided at a scope other than its own.
   - A rule test fails when an option declared narrower than the song is never reached through `Decide` in the corpus
     (or is not listed as rare).
   - A new option must declare its scope: there is no default. So a device added next week is settable where it is
     drawn, or a test fails.

   This replaces the plan's rule "every section-scope device in `GenreChoices.Devices` has a `Decision`" with a broader
   one.
4. **Phase: 3c becomes "Choices here".** It covers section devices and a part's choices, one mechanism instead of
   3c's device bools plus a 3d. It holds about 14 user-meaningful groups (§1), reached through about 25 sites and
   about 45 options. Size: **14-19 steps**, against 3c's 6-9 plus about 13-17 for a separate 3d. Rhythm and feel come
   first (answer 5 names them).
5. **What "feel" honestly means per part** (§3):
   - per part: the tuplet or grouping feel, the pocket, the articulation;
   - per section, for the drums as a whole: half or double time (3a #13);
   - for the song only: swing and the waltz. They are rendered from common state read at position 0
     (`Rmg.Core/Rendering/Render.cs:344-352`), so a section's or a part's swing would be a new device with render work.

   That last item is owner question 1.
6. **Appearance scope** (answer 6). Every part choice here is drawn once per section, and a section is generated once
   (`C/SongDecisions.cs:518-519`). A set for one appearance therefore needs that appearance's section made again with
   the set. That is `r5-appearance`'s mechanism, and this file does not duplicate it (§6). A few choices are already per
   appearance or read after assembly (tremolo, figures under a solo, pocket, articulation), and need only the
   appearance index.

## 1. Inventory: what makes a part's rhythm and feel in a section

Below, "Value?" says whether a `Decide` at (section, part) is cheap: a single variable or state, drawn there, that can
be replaced after the draw.

### Rhythm

| # | Decision | Drawn at | Stream | Value? |
|---|---|---|---|---|
| 1 | **A pitched part's rhythm settings** (speed, off the beat, finest notes, weight on weaker beats, fullness, repetition) | Additive rhythm states drawn in every layer: song, track, section, section-track (`CreateSectionTrackLayer`, `C/SectionGenerator.cs:1086-1097`, returned at `:1051`), bar (`C/LayerStates.cs:37-47`). The genre's are a song-depth layer (`C/SongTracks.cs:264-266`) | `SectionStream.PitchedTracks` by track (`:794`) | **Yes, as an offset:** merge `GenreRhythm.Of(patch, rhythm.<part>)` into the section-track layer at `:1051`. Nothing is drawn, no stream moves. Exact values do not exist: the bar layer varies around the sum, as the genre's shift does |
| 2 | **The drums' rhythm, by role** (Ground, Backbeat, Time, Colour; the same six settings) | The drum's section-track layer (`C/SectionDrumGenerator.cs:225`). The genre's role rhythm at song depth (`C/DrumRoles.cs:167`), moved by a section's role change (`:250`) | `SectionStream.DrumTracks` by drum | **Yes, as an offset,** by the drum's role in the section (`SectionRole`, `:165`) |
| 3 | **The melody's busyness** | `_songMelodyBusyness.GenerateSection` (`C/SectionGenerator.cs:306`); the genre's shift (`C/GenreRhythm.cs:92`, `C/SongDecisions.cs:237`) | `SectionStream.MelodyBusyness` | Yes, as an offset (`rhythm.melody` "busyness") |
| 4 | **A figure in place of the part's own rhythm** (kick, snare, time, comp, claves, riff, chords, bass: a tumbao, a skank, a clave) | Figures stage: `context.Pick(weighed)` per player in turn (`C/Figures.cs:381`), settled at `:386` | `SongStream.Figures` by section, one stream for all players | **Yes:** replace after the pick, at `:381`. The pick consumes one double whatever the pool (`Rmg.Core/Probabilities/Generators.cs:21`), so the later players' draws hold. The songs never draw a figure (`Figures.OptionsOf`, `:308-312`: own 1, every figure 0), so here a set adds what only a genre could |
| 5 | **The chords' and the rhythm part's arpeggio** | `Arpeggios.Draw` (`C/SectionGenerator.cs:1024`), from the song's vocabulary of 1-4 figures (`C/SongDecisions.cs:291`); traced `TracePoints.Arpeggio` by track and section | `SectionStream.Arpeggio` / `RhythmArpeggio` | **Yes:** replace `figure.Pattern`. A pattern outside the song's vocabulary has no drawn rhythm or colour, so it plays Steady with no colour (guess G3) |
| 6 | **Drums' half or double time** | `Groove.DrawTimeFeel` (`C/SectionGenerator.cs:325`) | `SectionStream.TimeFeel` | Already 3a #13. It is per section, for the drum group (`CompositionStateKinds.TimeStep`, `C/SectionDrumGenerator.cs:219`), not per part |

### Feel

| # | Decision | Drawn at | Stream | Value? |
|---|---|---|---|---|
| 7 | **A part's feel** (straight, triplets, groups of 3...) | Lowest-layer-wins `Rhythm.Feel`: the song's; a part's own, per song, only where the genre names `feel.<part>`, at Track depth (`C/SongTracks.cs:99-101`); the section's change, for every track, at Section depth (`C/SectionGenerator.cs:257`); a bar's change (`C/PatternGenerator.cs:236-237`) | `PartFeel` per part (song); `SectionStream.Feel` | **Yes, but new state:** no per-part draw exists in a section. A set is `Feels.At(depth, feel)` on the part's track state. It needs a depth deeper than the section's change, or two different values at one depth throw (`Rmg.Core/Events/StateKinds.cs:144-150`). See G1 |
| 8 | **The pocket** (laid back, tight, rushing) | Pocket stage, after the notes: one offset per role, scaled by the song's genre shift (`C/Pocket.cs:56-61`, `:74`) | none (a rule) | **Yes, as an offset:** the stage already finds the appearance at a note's position (`:77`); a set shift per part there adds to the genre's. At the plainest feel facet the stage returns early (`:58-60`), so the set must bypass that. It is a per-part dimension the genre does not have (the genre's `pocket` is one value) |
| 9 | **Articulation** (slurred steps, stabs, dead notes, let ring, rolled chords, frames) | `Articulations.Choose`: per part **per song** (`C/ArticulationChoices.cs:131-148`) | `SongStream.Roll`, `DeadNotes`, `Stabs`, `Legato`, `LetRing`, `FrameArpeggio` by track | **Yes:** each part's choice is already looked up per play (`In(Play?)`, `:161`). A set at (section, part) replaces the flags for plays of that section. It is state before the notes, as CLAUDE.md asks |
| 10 | **Tremolo** (picked notes, build into a louder section) | Per appearance and track (`C/ArticulationChoices.cs:101-121`) | `SongStream.Tremolo`, `TremoloBuild` by appearance and track | Yes, at `{section, times, part}` or every appearance |

### The part's own style (the genre editor's part tabs)

| # | Decision | Drawn at | Value? |
|---|---|---|---|
| 11 | **Bass:** alternating root and fifth, boogie, octaves, leading into a chord | `C/SectionGenerator.cs:348`, `:353`, `:638` (bools); `bassLeading` `:289` and the genre's shift in the bar states (`C/BarStateGenerator.cs:241`) | Bools: yes. Leading: an offset |
| 12 | **Riff:** power chords, chugs, drone, hook, its line scale | `:632`, `:636`, `:359`, `:361` (bools); `LineScales.Draw` `:983` (pool) | Yes |
| 13 | **Melody:** sung in 8ths, a bar of triplets, sequences, half-phrase rests, line scale, tensions | `:973`, `:804`, `:834`, `C/BarStateGenerator.cs:215`, `:983`, `AddLine` `:1009` | Yes |
| 14 | **Drums:** which drums play each role (ride or hi-hat on the time); ghost notes; hat rolls | `DrumRoles.DrawSection` per drum (`C/SectionDrumGenerator.cs:159`); ghosts per section (`C/Ghosts.cs:38`); hat rolls per bar (`C/HatRolls.cs:54`) | Roles: yes, but the vocabulary is inverted (below). Ghosts: yes. Hat rolls are drawn per bar, so a section set means every bar or none |

**Not part character, or settable elsewhere:**
- The instrument is 3b #11.
- Who plays is 3a.
- The bar pattern is a take.
- The register is song-level: `Registers.Tuned` on the track definition (`C/Registers.cs:78`), and the Realizer places lines. It is left out.
- The level per part is an additive velocity, and could be an offset at the section-track layer (cheap, under "Sound").
- Doubling is per appearance and per pair. It is left out here: it is not one part's own.

**The drum roles' vocabulary is inverted.** The genre names, per role, a pool of drums (`drumRole.time` = {hi-hat,
ride}, `C/GenreChoices.cs:940-943`). A section draws, per drum, a role (`DrumRoles.DrawSection`). Set at a section,
"names" for a role means "these drums take this role here":
- each named drum's drawn role is replaced;
- a drum named in two roles is not applied.

That is the one place the value is not the choice's option as-is. It goes last.

### The ~14 groups the inspector shows

| Group | Rows (choice: options) |
|---|---|
| **Rhythm** | Speed · Off the beat · Finest notes · Weight on weaker beats · Fullness · Repetition (`rhythm.<part>`) · Busyness (melody) · Figure (`figure.<player>`) |
| **Feel** | Feel (`feel.<part>`) · Pocket (`pocket`, per part) · Articulation (`articulation`'s options that apply to the part's role) · Tremolo |
| **Style** | The part's own: arpeggio (chords, rhythm part); bass's cycle, octaves, leading; riff's power chords, chugs, drone, hook, scale; melody's 8ths, triplets, sequences, line scale |
| **Drums** (Drums part) | A tab per role, as the genre editor has it (`P/genre-editor.js:383-388`): Drums, Rhythm, Feel, Figure. Then for the section: half or double time, ghost notes, hat rolls |
| **Sound** | Instrument (3b) · Level (offset) |

## 2. The two routes

### Counted

- **Genre reads.** `grep -rnE "[gG]enre\.(Pool|Chance|Range|Shift|Lean|Names|Gives)[<(]" Rmg.Core` outside
  `Genre.cs` finds 236 lines, in 71 files. That matches the plan's "about 230".
  - SectionGenerator: 30.
  - SongDecisions: 20.
  - Expression: 15.
  - Solos: 12.
- **Part-character choices.** Of these, 58 read the choices in §1 (rhythm, feel, figure, arpeggio, articulation,
  roles, bass, riff, melody, ghosts, hat rolls, pocket, levels, register, glide, doubling, instruments).
  - About 35 already run per section or per appearance (`SectionGenerator`, `BarStateGenerator`, `Figures`, `Ghosts`,
    `Mutations`, `Arpeggios`, `LineScales`, `LineDoubling`, tremolo).
  - About 20 run once per song:
    - `SongTracks.cs:99-101` (part feels) and `:264-266` (part rhythms);
    - `Registers.cs:99`;
    - `VelocityLayers.cs:34`;
    - `Expression.cs:830-832`;
    - `ArticulationChoices.cs:70-75`;
    - `Pocket.cs:61`;
    - `MelodyLayers.cs:211`;
    - `DrumRoles.cs:114`, `:167`;
    - `Ornaments.cs:55`.

### (a) `Decision<T>` at each draw site, as 3a

- **Cost.** One `Decide` per site. About 25 sites cover §1. Each is S, and the rhythm and feel layers are M.
- **Semantics.** Exact: the draw is made, then replaced; it is recorded with the drawn value; overrides are reported.
  This is what the plan's model needs (plan "Set", "Used as given").
- **Weakness.** Each decision would carry its own label, options and help: about 45 hand-written ones, beside the
  genre's 189 choices that already say the same. Completeness rests on a list of decisions that grows by hand.

### (b) A genre patch at (section, part), read where the genre is read

The appeal is real: a new choice would be settable by construction. But four facts in the code break it as the
mechanism:

1. **A genre choice leans; it does not set.**
   - The arpeggio: a one-option pool at a section makes `Arpeggios.Draw` break the chord with chance 1. Then
     `DrawBroken` picks within the song's vocabulary, and returns the vocabulary's first figure where the pool's option
     is not in it (`C/Arpeggios.cs:321-337`). "Up" set would play some other pattern.
   - The chances: they are multiplied by energy tilts and gated (`C/SectionGenerator.cs:632-636`, `:359`
     `&& !chugs && !twinLead`). r2-givens found the same for section devices.
2. **A third of the part sites read the genre once per song.** A part's feel is drawn per song where the genre names
   it (`C/SongTracks.cs:99-101`), and rhythm, articulation, levels, register and pocket are per song too. A
   section-scoped patch there is silently ignored, or needs a new per-section draw and a new stream at each.
3. **Nothing would be recorded.** The page needs the drawn value beside the set one, and a reason when a rule plays it
   otherwise. A pool read has no address and no "drawn".
4. **Threading the scope** means passing `(section, part)` to about 58 part sites and 236 in all. Most of SectionGenerator
   reads a `_genre` field. That is the plan's XL.

### The combination, recommended

Take (a)'s engine and (b)'s vocabulary.

- **One decision type.** It is keyed by a `GenreChoice` and an option, with three verbs, one per kind:
  - `Pick(context, weights, choice, at, nameOf)`: draws as now, then returns the set option;
  - `Test(context, chance, choice, option, at)`: draws as now, then returns the set bool;
  - `Shift(choice, option, at)`: the genre's shift plus the set offset, clamped to −1..1.

  Each records `(choice, option, address, drawn, used)` on the edit context.
- **The call sites change in place.** `stream.TestProbability(X.At(u, _genre.Chance(c, o)))` becomes
  `choices.Test(stream, X.At(u, _genre.Chance(c, o)), c, o, at)`. The draw count is unchanged, so with no edits the
  corpus is unchanged.
- **The rhythm needs no site.** Its Values are applied where the section-track layer is built, by reusing
  `GenreRhythm.Of` on a patch holding only the set options. It already turns a shift into the six additive states,
  with the genre's own step rules (`C/GenreRhythm.cs:58-75`).
- **Scope is data, enforced by the decision itself** (Recommendation 3). This is the "keeping it complete" rule (plan,
  *Keeping it complete*) for every narrower-than-song option, not only devices.
  - A new choice is settable where it is drawn as soon as its site uses one of the three verbs.
  - A site that does not is caught by the corpus test. It finds options declared narrower that `Decide` never saw,
    beside an explicit "rare" list printed as a calibration.
- **Generalisation.**
  - It is one mechanism for section devices (3c's 20 `"sections"` options, r2-givens) and part choices.
  - Its vocabulary is shared with the genre editor and `/api/genres/choices` (`Rmg.WebApi/Genres/GenreEndpoints.cs:65-69`
    already serves labels, options, tags and descriptions).
  - `PART_CHOICES` becomes engine data (a part tag on the option), so the genre editor and the inspector group alike.
- **Song-scope part choices stay song values** (articulation's per-song draw, register, glide, levels' song amount).
  - Articulation and pocket get a section scope cheaply, as above: their stages already resolve a note's appearance.
  - Register and glide do not: that would be new behaviour, not a set. They are listed as song-scope with that reason.

## 3. Feel: song, section or part

| Feel | Where it lives | Per part? |
|---|---|---|
| Swing, lilt, the waltz's early beat | Common state, rendered from position 0 for the whole song (`C/SongDecisions.cs:359-362`, `Rmg.Core/Rendering/Render.cs:344-352`) | **No.** It is a song value (`SongOverrides.Swing`). Per section or per part it would be a new device in the render |
| A tuplet or grouping feel | `Rhythm.Feel`, lowest layer wins, per track (`C/Feels.cs:96-106`) | **Yes** (row 7). The genre already has it per part (`feel.<part>`, `C/GenreChoices.cs:931-934`) |
| Half or double time | The section's drum group (`TimeStep`, `C/SectionDrumGenerator.cs:219`) | Section, for the drums (3a #13) |
| Pocket | A stage, a rule per role (`C/Pocket.cs`) | **Yes,** as an offset per part (row 8) |
| Articulation | Per part per song, read per play (`C/ArticulationChoices.cs:161`) | **Yes** (row 9) |
| Groove held, polymeter, mutation | Song (`grooveHold`), section devices | Section devices, through the same mechanism |

So "a part's own feel" is its tuplet feel, its pocket and its articulation, and that is honest.

## 4. What follows a part's rhythm set, and what overrides it

**What follows (reach, shown as cells changed).** A part made from another's notes takes what it plays as. That is
CLAUDE.md's rule, and it holds here:
- the riff's twin (no rows: the plan's dice rule);
- a drum doubling a lead: its rhythm is the lead's (`DoubleLeads`, `C/SectionDrumGenerator.cs:171-178`);
- a drum bound to a lead;
- the bass with the riff, and the rhythm part with the riff in unison (`LineDoubling`);
- the bass under a driven riff (stage 28);
- the kick-out bass;
- the hook intro, which quotes the chorus.

Lines walk with the drums' runs (`C/SongStages.cs:479-485`). The counter-melody avoids where the melody walks. The
melody is reharmonised under. Bass leading is its own value (`:289`), and does not follow the rhythm. Drum coverage is
drawn before sections (`C/SongDecisions.cs:377-385`): a rhythm set does not move it, but a drum-role set may change
which drum carries a role.

**Rules that override a set,** each reported as "played as …: ‹rule›" (r2-givens' `Overridden` reasons):
- **A pinned part.** Every layer's rhythm is replaced by the song's (`C/PatternGenerator.cs:234-245`). Proposed: apply
  the set after the pin, as the deepest layer, so a set wins. Otherwise report "pinned".
- **A drum doubling a lead** plays the lead's rhythm (`C/SectionDrumGenerator.cs:171-178`).
- **A drum on its lead's feel** (`C/PatternGenerator.cs:245-246`).
- **The melody's triplet bar.** It replaces the rhythm kinds in that bar (`C/PatternGenerator.cs:239-240`).
- **A figure in place of the part's own rhythm.** The rhythm settings are unheard where the figure plays; the row says
  so.
- **The figure rules** (`C/Figures.cs:353-363`, `:405-422`):
  - a shared figure;
  - a breakdown's kick on the riff;
  - a calm section has none;
  - the clave's side kept across the song;
  - a loop's bass and riff take the source's;
  - a polymeter keeps only following figures.
- **A looping section's bass and riff** are the first section's lines (`C/SectionGenerator.cs:891-898`), so a set there
  is reported: "plays the first section's bass".
- **The arpeggio in a calm section.** Its breaker draws a figure where none (`C/SectionGenerator.cs:1027-1031`). That is not an
  override of a set, but a set "whole chord" there is overridden.
- **Stages after assembly:** stop time, holds, solos making room, call and response. These are the same reasons as for
  any set.

## 5. The inspector

For a cell (a part in a section), "This" gains **Choices**, folded like Values and Devices, with sub-groups Rhythm,
Feel, Style and Sound. The Drums cell has role tabs (Kick, Snare, Hi-hat, Toms), each with Drums, Rhythm, Feel and
Figure, then the section's drum rows.

- **The words.** Each row is the genre choice's label and option label, with its description as help, the same text
  the genre editor shows. The values come from the edits record: "Speed: as the song plays · set by you: −1 step".
- **The controls.** The genre editor's tile shows three ends (plain, middle, wild) per option, and is not the control
  for one value. The inspector reuses the choice's options, labels and descriptions with one control per kind:
  - Pool: a select of the options, the drawn one marked, the genre's out-of-pool options marked "not one of Rock's"
    (plan, "Outside the pool");
  - Chances option: as drawn, on, or off;
  - Values option: a slider centred on "as the song plays", stepped where the rhythm steps (−2..+2), continuous for
    fullness and repetition.
- **Only drawn options are listed.** A part's rows are the options whose scope is part in section and whose part tag
  is this part's. An option the section never draws shows nothing. Rows for a part the song leaves out are absent, as
  in the genre editor (`P/genre-editor.js:435`).
- **Takes.** A set value wins over a take (`interaction.md` §1, "A set value and a take on one decision"). A take of
  the part redraws its unset choices; its set ones stay. "Keep the original" keeps the part's streams, and sets are
  not streams, so they stay too.
- **The section head** shows the section-scope options (3c's devices) the same way.

## 6. Size and phase

3c becomes **"Choices here"**: section devices and part choices, one mechanism. It needs 3a's `Decide`,
`DecisionValue` and view rows first.

| Step group | Steps |
|---|---|
| Scope and part tags on every option; `/api/genres/choices` serves them; `PART_CHOICES` moves to the engine; the three verbs over `Decide`; the scope rule and the corpus completeness test | 2-3 |
| Rhythm (pitched and drum roles) and busyness as offsets at the section-track layer; feel as a set at a new depth (G1); override reports: pinned, doubled, lead feel, triplet bar | 3 |
| Figures and arpeggio (Pool sets, overrides reported) | 2 |
| Articulation per section and part; tremolo per appearance; pocket per part | 2 |
| Section devices (3c's first six) and the part devices of §1, rows 11-13 (about 13 options): mostly converting a `TestProbability` | 2-3 |
| Drum roles per section (the inverted vocabulary) | 1-2 |
| Inspector: Choices group, role tabs, the three controls; page tests | 2-3 |
| **Total** | **14-19** |

- **Against the plan.** 3c was 6-9 steps for devices and the Soloist. The Soloist stays in 3c (+1). So 3c grows to
  about 15-20, and the plan's total grows by about 9-11 steps, not by a separate 13-17.
- **Order inside the phase.** Rhythm and feel first, then figures and arpeggio, which answer "a part's own rhythm" most
  directly.
- **Appearance scope.** The part choices are drawn per section (`generateSection` cached by id,
  `C/SongDecisions.cs:518-519`), so "only the 2nd chorus" needs that appearance's section made again with its sets. Its
  streams are keyed by the section id, so every other draw repeats, and only the set parts differ (G4).
  `r5-appearance` decides the mechanism. Here it costs nothing beyond it:
  - an address with `times`;
  - the deepest-address rule (an appearance's set over its section's).

  Tremolo, pocket, articulation and figures (`SongDraft.FiguresAt` already reads per appearance, `C/SongStages.cs:34-35`)
  resolve by appearance index after assembly, at no extra cost.

## Guesses (not verified)

- **G1. Feel needs a depth of its own.**
  - A part's set feel in a section must beat the section's change, which is at Section depth and shared, and still let a
    bar change it.
  - Proposed: a `SectionTrack` depth between Section and BarPattern, the later ones renumbered. Depths are only compared
    (`Rmg.Core/Events/StateKinds.cs:139-150`), so 0 songs should change.
  - Not checked: whether anything stores or compares a depth number, or merges the section's map into a track map a
    second time.
- **G2. The completeness test is fair.** A corpus run of 64 songs reaches most narrower-than-song options through
  `Decide`, so the test that each is reached is fair if its rare list is short. Rare options (a genre's figures, which
  the songs never draw) need songs with a genre that names them, such as preset songs. This was not measured.
- **G3. An arpeggio pattern outside the song's vocabulary,** played Steady with no colour, sounds right. Drawing its
  rhythm and colour from new streams would be the alternative.
- **G4. An appearance's section made again** with its sets repeats every other draw. The section generator's only
  mutable state is `_loopSource`, `_loopHead` and `_harmonies` (`C/SectionGenerator.cs:161-167`). A remake must not set
  the loop source again, and must record its trace under the appearance. This was not traced through
  `SectionDrumGenerator` or the line placement.
- **G5. The step counts** follow r2-givens' sizes (a converted site is S) and were not re-estimated per site.
- **G6. "About 45 options"** counts the §1 rows' options for the parts that have them. It was not computed from
  `GenreChoices.All`.

## Questions for the owner

1. **Swing per section or per part.** In RMG, swing and the waltz are the song's alone. A part's own feel here is its
   tuplet feel (triplets, groups of 3), its pocket (laid back or on top) and its articulation. Is that what you meant
   by "feel", or do you want a chorus, or a part, to swing differently? That would be a new device, with render work.
2. **A part's rhythm as steps, not notes.** A part's rhythm is set as the genre editor's settings (speed, off the beat,
   finest notes, weight on weaker beats, fullness, repetition), one or two steps either way, or as a named figure (a
   tumbao, a skank). Its exact notes stay a take. Is "faster, busier, more off the beat, or this figure" the edit you
   want, rather than "play 8ths"?
