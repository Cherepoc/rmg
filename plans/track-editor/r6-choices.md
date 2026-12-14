# Track editor, research 6: one settable registry below the song

Answers c6-feasibility M5 (with its minors 6 and 8), c6-principles M2, M4, M5 and minors m5-m8, and c6-user M5 with
its minor 2. Checked against the code at `fe19afbe`; nothing built or run. `C/` = `Rmg.Core/Composition/`,
`P/` = `Rmg.WebApi/Client/`. Line numbers were read with grep at this commit.

## Summary

1. **One registry, `Settables`.** An entry is one draw, or one state layer, that a user may set below the song. It
   names the genre options that lean it, or none. Its words, options and pool marks come from those options; only an
   entry with no option has its own domain. 3a's section values and 3c's part choices are entries in the same list.
   One draw gets one entry and one row.
2. **One scope field, `SetAt`**: the narrowest address a set resolves at, and whether an appearance may differ. Where
   a draw happens is the call's own business. When `SetAt` is narrower than the draw, the entry's **landing** (data)
   says how the set gets there:
   - **Draw:** replaced after the draw.
   - **Layer:** state at the part's section-track layer.
   - **Play:** looked up per play in a stage after assembly.
3. **A Values option's set is exact.** The set is the option's own value (0..1 on the genre's scale) at that address,
   in place of the value it inherits. It is not added to it. Setting back the inherited value changes nothing, so the
   round trip and "used as given" hold, and a narrower set replaces a broader one. A **composite** entry (All drums:
   Speed) is the one place a value is a move, and it is a move by definition, like a section's key offset.
4. **Two precedences, no cross-kind rule.** Seeds follow the takes' order, values follow the sets' order, and a set
   applies to whatever seed drew.
5. **Completeness is structural:**
   - every genre choice declares `SetAt` (a required argument);
   - every option narrower than the song is named by exactly one entry, and every entry has a landing (static tests,
     no songs);
   - reading a settable option outside `Decide` throws. That is a rule, so it fails only on wrong code, never because
     of the day's songs.

   The corpus share of entries used is a printed calibration.
6. **The depth.** `StateDepths.SectionTrack = 3` is added, and BarPattern and Note become 4 and 5. Depths are only ever
   compared by name, and the hash they enter is randomised per process, so no seed reads them: 0 of 256 songs change.
7. **First slice, "Rhythm and feel"**, after 2b, every appearance only: 6 steps (5-7). It covers:
   - a part's six rhythm settings;
   - the melody's busyness;
   - the drums by role, with All drums composites;
   - a part's feel;
   - the figure and the arpeggio;
   - its rows on the page.

   3a and 3c are replaced by "Section values" (6-8) and "Every choice" (12-16).

---

## Resolutions, finding by finding

### c6-feasibility M5: the song-wide part reads cannot be set per section as specified

**Verified.** The groups the plan lists are drawn or read at four different places:

| Group | Where it is read or drawn today | Per section? |
|---|---|---|
| A pitched part's rhythm | The genre's shift, a song-depth layer on the track definition (`C/SongTracks.cs:264-266`, `GenreRhythm.Of`, `C/GenreRhythm.cs:58-75`). Section draws vary additively around it (`CreateSectionTrackLayer`, `C/SectionGenerator.cs:1086-1097`, merged at `:1051-1053`) | No draw of the genre value per section |
| A drum role's rhythm | Song: `DrumRoles.GenerateSong` (`C/DrumRoles.cs:167`). A section's role change swaps the role's genre rhythm (`SectionPart`, `:249-250`) | The role is drawn per section (`C/SectionDrumGenerator.cs:159`); the rhythm value is not |
| A part's feel | Drawn once per song, at Track depth, only where the genre names `feel.<part>` (`C/SongTracks.cs:97-101`). The section's change applies to every track at Section depth (`C/SectionGenerator.cs:257, 273`). The bar's change is at BarPattern depth (`C/PatternGenerator.cs:236-238`) | No per-part draw in a section |
| The melody's busyness | Drawn per section around the song's, which carries the genre's shift (`C/SongDecisions.cs:237`, `C/SectionGenerator.cs:306`) | Yes, a draw |
| Level | Per song (`C/VelocityLayers.cs:33-34`) | No |
| Articulation | Drawn per part per song (`C/ArticulationChoices.cs:131-148`), and resolved per play (`In(Play?)`, `:161`) | Per play, after assembly |
| Pocket | One genre value, `pocket.laidBack` (`C/GenreChoices.cs:549`). The stage returns at the plainest feel facet (`C/Pocket.cs:59`) | No draw; no per-part option |

**Correction.** The finding says 6 of the 50 presets name `feel.<part>`. In `P/genres.json`, 6 presets have a `feel`
key, but five of them are the song's feel pool. Only Latin names a part's feel (`"feel": {"time": …}`). So in 49 of
50 presets, and in every song without a genre, the part-feel draw never happens. That makes the finding's point
stronger.

**Resolution.**
- `SetAt` is "where it may be set" and is the only scope field. Where the draw happens is the call's own address.
- Each entry carries a **landing** (Design §1.3). Feel, rhythm and level land in a layer, articulation lands per play,
  and figure, arpeggio, busyness and the drum role land at their draw.
- Rows are listed by `SetAt` and the part, never by "was drawn".
- Pocket per part is dropped (see m7).
- The first slice is re-sized with the depth in it (§6).

### c6-feasibility minors 6 (the rare list) and 8 (figures never drawn)

- **The rare list.** It is no longer needed. Completeness is structural (§4), and nothing about it reads songs. How
  many of the entries the corpus reaches is printed by an explicit report, with the entries it never reached listed,
  and it never fails.
- **Figures never drawn.** The songs give every player "its own rhythm" weight 1 and every figure 0
  (`C/Figures.cs:308-312`), so only a genre ever picks a figure. 42 of the 50 presets name one. The figure row is
  listed because its `SetAt` is part-in-section and the player's part plays there, not because the section drew one.
  - Its "as the song plays" value is the pick, usually "Its own rhythm".
  - Its options are every figure of the player, the genre's own list.
  - A figure outside the genre's pool is marked "not one of Rock's".
  - A figure the meter cannot play (`Meter.ThreeFour` on the waltz figure, `:287`) is reported "played as its own
    rhythm: needs 3/4", through the same override report as a calm section's "none".

### c6-principles M2: set versus take precedence

**Verified.**
- The plan's rule is "A set value beats a take at the same scope" (`plan.md` §1, Precedence).
- The annex says "A take of the part redraws its unset choices; set ones stay" (`interaction.md:219`). The annex's
  newer note already says the two "do not compete" (`interaction.md:49`).
- A take chooses the **seed** a stream draws from. A set replaces a **value** after the draw: the draw is still made,
  so the number of draws is unchanged.
- They act on different things, so no tie-break between them is needed.

**Resolution:** §3. The plan's sentence is deleted.

### c6-principles M4: 3a's hand Decisions and 3c's genre options cover the same draws

**Verified.** These 3a section values are draws leaned by genre options:
- The key: `keyChanges.sections` gates it and the `sectionKey` pool steps it (`C/GenreChoices.cs:275-285`), drawn at
  `SongStream.SectionKey` by id (`C/SongStages.cs:286`).
- Half and double time: `feelChances.halfTime` and `doubleTime` (`C/GenreChoices.cs:824-828`). One draw decides among
  three values (`Groove.DrawTimeFeel`, `C/Groove.cs:379-387`): one `GenerateDouble` against two summed chances.
- How the parts come in: the `texture` pool (`:355`).
- Passes: leaned by `sectionLength` and `roleLength` (`:346`, `:588`).
- Who plays: leaned by the `rests` values (`:872-873`).
- The section's own tempo: gated by `sectionChanges.tempo` (`:678-681`).

Energy has no section-scope option. Its own step is drawn in `SectionEnergy` with no choice naming it.

**Resolution.** One registry, where an entry is a **draw** and names the options that lean it (§1.1).
- **The time feel.** One entry, three values: half, as written, double. It names `feelChances.halfTime` and
  `doubleTime`, and takes its words and pool marks from them.
- **The section's key.** One entry: none, or a step. It names `keyChanges.sections` and `sectionKey`.
- **Entries with no option.** Only energy, and the domains no option has (the tempo factor, the set of resting parts),
  are hand-made.
- **Labels.** Words come from the options where they exist, so there are no longer "about 34 strings" of labels.

### c6-principles M5: completeness as a sampled corpus test fails on the day's songs

**Verified.**
- The plan says "a corpus test fails when an option narrower than the song is never decided" (`plan.md` §7).
- `ROADMAP.md:18-19`: "the whole suite runs on the day's songs".

**Resolution:** §4. There are three structural checks and one rule, none of which can fail because of which songs the
day draws. The corpus share becomes a report.

### c6-principles m5: Values offsets are a lean, not a set

**Verified.**
- `Genre.Shift` is `2·Tuned − 1` on the genre's 0..1 value (`C/Genre.cs:258-262`).
- r5-choices' `Shift` verb added the set to it and clamped the sum. That is an offset on top of whatever came before,
  so a set of "−1" meant a different value in every genre.

**Resolution:** §2. A Values set is the option's own value at the address, in place of the inherited one, so it is
exact. It lands through `GenreRhythm.Of`'s existing `sign` argument, as `DrumRoles.SectionPart` already swaps one
role's genre rhythm for another's (`C/DrumRoles.cs:249-250`): `Of(set) + Of(inherited, −1)`.
- Setting back the inherited value adds nothing, so the round trip holds.
- A narrower set replaces a broader one.
- No third kind of edit is needed.

### c6-principles m6: a part's feel needs a depth

**Verified.**
- The pitched section-track layer is merged with the section's map (`C/SectionGenerator.cs:1051-1053`), which carries
  the section's feel change at `StateDepths.Section` (`:273`). A part's set at Section depth would therefore meet a
  different value at the same depth and throw (`Rmg.Core/Events/StateKinds.cs:146-148`).
- The section-track layer already writes its arpeggio, rhythm and colour at Section depth (`C/SectionGenerator.cs:1035-1048`).
  That works only because nothing else sets those kinds at that depth.

**Resolution:** §1.4.
- Add `SectionTrack = 3`, a part's own in a section, between Section and BarPattern. BarPattern and Note become 4 and 5.
- The set feel lands there. It beats the song's, the part's own song feel and the section's change. A bar can still
  change it, from the set feel (`Feels.Of(stateMap)` at `C/PatternGenerator.cs:237` reads the merged map).

### c6-principles m7: pocket per part has no draw

**Verified.**
- The genre has one `pocket.laidBack` value (`C/GenreChoices.cs:549`).
- The stage applies it per role by a fixed `OffsetOf` (`C/Pocket.cs:61` and the following lines). There is no draw
  and no per-part option.

**Resolution.** Dropped from the editor. Pocket per part would be a new device, a per-part genre option, which the
registry would then pick up like any other. The song's pocket stays a genre value. A section's pocket (`SetAt`
Section, landing Play) is possible later, because the stage already finds a note's appearance. It is listed under
deferred (§1.5).

### c6-principles m8: scope "drawn at" versus "settable at"

**Resolution.** There is one field, `SetAt`, on the entry. "Drawn at" is not data: it is the address the call site
passes to `Decide`. The two are tied by a rule rather than a second field:
- a Draw landing's call must pass an address of exactly the entry's `SetAt` depth, or it throws;
- a narrower `SetAt` than the draw requires a Layer or Play landing (a static test).

Plan §6's "Section-wide only" is `SetAt.PerAppearance = false`, so it is the same field and not a second scope.

### c6-user M5: "busier drums" has no single control, and the slider ends need words

**Verified.**
- The drums' rhythm is four `rhythm.<role>` choices, each with the same six settings (`C/GenreChoices.cs:920-924`).
- Only the melody has "busyness" (`C/GenreRhythm.cs:43`, `:92`).
- Each setting moves its own state kind (`:64-71`). Three of them move only one way:
  - off the beat only away from the beat (`Max(0, …)`);
  - finest notes only coarser (`Min(0, …)`);
  - weight on weaker beats only up.

**Resolution:**
- **Composite entries (§5).** All drums gets six of them, one per setting, so "Drums: Fullness" is one slider over the
  four roles.
- **Worded ends** are data beside `GenreRhythm.Settings`, so the genre editor gets them too.
- **One-sided settings** show only the half that moves: their slider runs from the inherited value to the setting's
  one live end.
- **A single "Busier" over several settings** (fullness and speed together) waits for the try-out, as the finding
  itself advises. Which settings it moves would be data on a composite, so adding it later costs one entry.

### c6-user minor 2: genre jargon for the public

**Resolution:** §5. Each entry carries its own public words, as a required field with no fallback:
- a short label;
- worded ends for a slider;
- one sentence of help.

Option labels stay the genre's. The genre editor keeps its own labels for its authors. The full description stays
behind "more", as the annex already says (`interaction.md` §4, "Words").

---

## Design

### 1. What an entry is, where it is decided, and how a song-wide read becomes settable per section

#### 1.1 The entry

```
record Settable(
    string Key,                       // "rhythm.bass.speed", "feel.bass", "section.timeFeel", "section.energy"
    SettableDomain Domain,            // Pool(options) | Chance | Value(0..1, steps?) | Move(units) | Hand(type)
    SetAt SetAt,                      // narrowest address depth + PerAppearance
    Landing Landing,                  // Draw | Layer | Play
    ImmutableArray<(GenreChoice, string?)> Options,   // the genre options that lean this draw; empty = hand
    PublicWords Words,                // label, ends (Value/Move), help; required, no fallback
    ImmutableArray<(string Key, double Weight)> Targets = default)  // composite only
```

- **Where entries come from.** Every option of `GenreChoices.All` whose choice declares `SetAt` narrower than the song
  belongs to exactly one entry. Most entries are derived mechanically: one Pool choice is one entry, and one Chances
  or Values option is one entry. Where one draw reads several options together, a single declared entry names all of
  them: the time feel (two chances, one draw), the key (a chance and a pool), passes. Hand entries are the few with no
  options: energy, the set of resting parts, the tempo factor.
- **Where the list lives.** In `Rmg.Core/Composition/Settables.cs`. It is served beside `/api/genres/choices`
  (`Rmg.WebApi/Genres/GenreEndpoints.cs:65-69`), which already serves choices, so the page's `PART_CHOICES`
  (`P/genre-editor.js:363-371`) becomes the entries' part tags.

#### 1.2 Where it is decided

There is one `Decide` on the always-present edit context (`SongEdits`, on `SongDecisions`, returned as `Song.Edits`):

- `Pick(entry, at, stream, weights)` and `Test(entry, at, stream, chance)` are for **Draw** landings. Each draws as
  today from the stream it is given, then returns the winning set at `at`, or the draw.
- `Value(entry, at, inherited)` is for **Layer** and **Play** landings, and draws nothing.

Every verb records `(entry, address, drawn-or-inherited, used, overridden-by?)`. That one record is what the round
trip, the view and Not applied read. An edit left unconsumed at the end of the make is Not applied, "not drawn here",
with the place it addressed.

#### 1.3 Landings

| Landing | What it does | Entries in it |
|---|---|---|
| **Draw** | Replace after the draw, at the draw's own address. The draw count is unchanged | figure (`C/Figures.cs:381`), arpeggio (`C/SectionGenerator.cs:1024`), busyness (`:306`), drum role (`C/SectionDrumGenerator.cs:159`), section devices, the bass's, riff's and melody's bools, ghosts, the time feel, key, texture |
| **Layer** | State at the part's section-track layer: an additive difference for Values, and a value at `SectionTrack` depth for lowest-layer-wins kinds. Draws nothing | the six rhythm settings, pitched (merged at `C/SectionGenerator.cs:1051-1053`) and by drum role (merged into `trackStateMaps` at `C/SectionDrumGenerator.cs:225-228`, for each drum whose section role is the role, by `SectionRole`, `:165`); part feel; level |
| **Play** | A stage after assembly asks `Value(entry, {section, appearance, part}, drawn)` per play | articulation (inside `In(Play?)`, `C/ArticulationChoices.cs:161`), tremolo |

- **Which landing.** An entry's landing follows from its `SetAt` and where its draw is:
  - the draw happens at `SetAt`: Draw;
  - the draw is broader and the value is state before the notes: Layer;
  - the value is read after the notes: Play.

  The static test checks the declared landing against that.
- **A broader address goes through the same landing.** A part's rhythm set "across the song" is a set with no
  section, which covers every section's layer. No second landing is needed.

#### 1.4 The depth

- `StateDepths` becomes Song 0, Track 1, Section 2, **SectionTrack 3**, BarPattern 4, Note 5.
- **Verified that no song changes:**
  - Every use of a depth in `Rmg.Core`, `Rmg.WebApi` and `Rmg.Tests` names the constant. The 13 test uses and the
    ~35 core uses were found by grep, and there are no literal depths: `grep -E "LayerValue<[^>]+>\(\s*[0-9-]"` finds
    none.
  - The only comparisons are `MaxBy(Depth)` and equality (`StateKinds.cs:145-147`), `< StateDepths.Note`
    (`C/Pushes.cs:94`), and `== / != StateDepths.Note` (`C/Realizer.cs:116, 338, 358`). All of these keep their order.
  - A depth enters `StateMap.GetHashCode` (`Rmg.Core/Events/StateMap.cs:282-292`). That hash is `System.HashCode`,
    randomised per process, so it cannot feed a seed.
- **Expected effect.** 0 of 256 songs change. The commit measures and says so.
- **Other kinds can follow.** The section-track layer's own arpeggio, arpeggio rhythm and colour (`:1035-1048`) may
  move to the new depth in a later step. That is not needed now.

#### 1.5 Deferred, and why

| Deferred | Why | Where |
|---|---|---|
| Drum roles per section | The vocabulary is inverted: the genre gives a pool of drums per role, the section draws a role per drum. "These drums take this role" needs its own Not applied, when one drum is named in two roles | Every choice |
| Level per section | Cheap (an additive velocity layer), but not asked for. The units must be checked against `VelocityLayers.GenreLevel` | Every choice |
| Articulation and tremolo per section | The Play landing is cheap, but it is a second landing kind. The first slice keeps to Draw and Layer | Every choice |
| Pocket per section | Play landing, plus bypassing the early return at the plainest facet (`C/Pocket.cs:59`): a set must play where the song plays none | Later, if wanted |
| Pocket per part | A new device | Left out |
| Per appearance | Needs 2f's variants for state made before assembly. Play-landed entries resolve by play index for free | 2f |

### 2. What "set" means for a Values option

- **The value is the option's own, at the address.** It is a number on the genre's 0..1 scale: 0.5 is as the songs
  have it. "As the song plays here" is the value the address inherits: the genre's (0.5 where the genre does not name
  it), or a broader set.
- **It lands as a difference.** The layer adds `Of(set) − Of(inherited)` as states, through `GenreRhythm.Of`'s `sign`
  argument. Every layer below still varies around it, as it varies around the genre's value. "Used as given" therefore
  means the address plays the given shift, which is what a shift is. The notes are not fixed, just as a genre's value
  does not fix them.
- **Rules.**
  - Round trip: each inherited value, set back at its address, makes identical MIDI, because the difference is empty.
  - Used as given: the recorded value used equals the value set, or an override is reported (pinned, doubled, lead
    feel, the melody's triplet bar).
- **Steps.** Stepped settings move in quarters of the scale, since `Step = round(2·shift)` (`C/GenreRhythm.cs:63`).
  The page offers the five stepped values and a continuous slider for fullness and repetition.
- **Composites are moves.** A composite's value is how far it moves its targets from what they otherwise play, in
  their own units, and that is its definition. Its value set back (0) changes nothing, so the round trip holds. It is
  the same kind of value as plan §1's section offsets for key, tempo and energy.

### 3. Set and take: one precedence each

**Seeds** (takes only): an appearance's over every appearance's, then the deeper address (bar pattern, part in
section, section, part across the song), then the edit with more fields, then a named concern over Everything. This is
the plan's rule without its last sentence. "Part across the song" is the broadest address, as c6-principles n3 says.

**Values** (sets only): an appearance's over every appearance's, then the deeper address. At one address, a target's
own set beats a composite's move over it, because it names more.
- A composite's move adds to a broader own set of its target. For example, every chorus Speed 0.75 with this chorus
  "All drums +1" plays 1.0.
- An own set at the same or a narrower address replaces the move.

**How they compose.**
- A stream draws from the seed its winning take gives.
- Each `Decide` on that stream replaces its value by the winning set.
- Every other draw on the stream is the take's.
- A Layer or Play set draws nothing and is unaffected by takes.

So a take never removes a set, a set never sets a take aside, and there is no rule that relates the two kinds. The
annex's note "your take 2, set aside" (c6-principles M2) is reworded to "Set by you; your take 2 still plays the rest
of this part". The annex's line 49 already reads this way.

### 4. Completeness, structurally

Nothing here samples songs:

1. **Every choice declares where it may be set.** `SetAt` is a required argument of `Pool`, `Chances` and `Values` in
   `GenreChoices`. There is no default, so a missing one does not compile. The first slice adds the field.
   "Every choice" audits all 189 choices by their read sites: 236 genre reads in 71 files (r5-choices §2), classified
   by file.
2. **Static test: options to entries.** Every option of a choice whose `SetAt` is narrower than the song is named by
   exactly one entry. Every entry's options exist. Every composite's targets exist and are Values entries.
3. **Static test: landings.** Each entry's declared landing agrees with its `SetAt` and the read site's scope, given as
   data on the entry (§1.3). Layer and Play landings are written once per family and **iterate the registry**: the
   rhythm layer applies every entry whose landing is Layer and whose option belongs to a `rhythm.*` choice. A new
   option of a covered family is therefore landed by construction.
4. **Rule (runtime): a settable option is read only through `Decide`.**
   - `Genre.Pool`, `Chance` and `Shift` throw for an option whose choice's `SetAt` is narrower than the song.
   - The verbs and the landings read through an overload that takes a token only `Settables` can make.
   - A device written next month in today's style therefore throws the first time any song reaches it. That is a
     failure of wrong code, which the device's own measuring on the corpus meets first. It cannot fail because of
     which songs the day draws.
5. **Report, not test.** For each entry: the share of 64 songs in which it is reached, and the list never reached.
   This is printed only.

**The gap, honestly.** Nothing proves that a choice declared `Song` is not actually drawn per section. That is a
wrong declaration, not a missing call. It is caught once by the audit in "Every choice". After that, the `CLAUDE.md`
line covers it: "a new genre choice declares where it may be set; one narrower than the song is read through
`Decide`". A scoped genre reader that throws when a section-time read meets a `Song` declaration would close the gap.
It is costlier, since it would add the scope to 236 reads, and it is not proposed.

### 5. The public's words and composite controls

- **Words are per entry, and required.**
  - `Words.Label` is short and public: "Speed", "Feel", "Figure", "Drums in half time".
  - `Words.Ends` gives the words at each end for Value and Move entries. They live in one table beside
    `GenreRhythm.Settings`:
    - speed: "slower ↔ faster";
    - off the beat: "on the beat ↔ off it";
    - finest notes: "finer ↔ coarser";
    - weight on weaker beats: "strong beats ↔ weaker beats";
    - fullness: "sparser ↔ fuller";
    - repetition: "varied ↔ repeated".

    The genre editor's sliders read the same table.
  - `Words.Help` is one sentence.
- **Where words come from.** Option labels ("A pulse in even 8ths", "Triplets") stay the genre's, which is the one
  source for options. `GenreChoiceDescriptions` (151 entries, `C/GenreChoiceDescriptions.cs`) stays behind "more".
  Public words are a separate field because the two audiences differ, and a heuristic "first clause" is not a source.
- **A composite is one entry over several.** `Targets` lists the target entries and a weight each, and `Domain` is
  `Move`.
  - **All drums.** Six composites, `rhythm.drums.<setting>`, each moving the same setting of the four roles with
    weight 1. In the inspector they lead the Drums cell's first tab, "All drums".
  - **"Busyness" for every part.** This is the same mechanism over every pitched part's fullness and the melody's
    busyness. It is deferred until the try-out shows what "busier" should move: speed, fullness or both. Whichever
    the answer, it is one entry of data.
  - Composites are not genre options, so the genre editor does not show them. They are the only entries that name
    other entries rather than options.

### 6. The first slice: "Rhythm and feel" (after 2b; every appearance only)

Six steps; the range is 5-7.

| # | Step | Content |
|---|---|---|
| 1 | **The core** | `Settables` with `SetAt`, `Landing`, `Words`, `Targets`; `SongEdits` with `Decide` (`Pick`, `Test`, `Value`), the record, Not applied "not drawn here"; sets on the wire (`DecisionValue` beside the takes in `SongOverrides.Edits`); value precedence. Rule tests: the round trip over every record entry; canonical edits. `SetAt` only on the slice's choices for now: `rhythm.*`, `feel.<part>`, `figure.*`, `arpeggio.<part>`. The other choices get it in "Every choice", where the field becomes required |
| 2 | **The depth and the pitched rhythm** | `StateDepths.SectionTrack` (0 of 256, measured); the Layer landing for the six settings at `C/SectionGenerator.cs:1051`; busyness by Draw at `:306`. Override reports: pinned (`C/PatternGenerator.cs:243-245`; proposed: apply the set after the pin, so it wins), the melody's triplet bar. Used-as-given test |
| 3 | **The drums' rhythm and All drums** | The Layer landing by section role at `C/SectionDrumGenerator.cs:225-228`. A drum doubling a lead reports "plays its lead's rhythm" (`DoubleLeads`, `:171-178`). Six composites; composite precedence; test that a composite at 0 changes nothing |
| 4 | **A part's feel** | Layer at `SectionTrack` depth for pitched parts and drum roles. Inherited = `Feels.Of` of the part's section state. Reports: a lead's feel (`C/PatternGenerator.cs:246-247`), a pinned part's bars (no bar change, `:237`) |
| 5 | **Figure and arpeggio** | Draw landings: the figure after `context.Pick` at `C/Figures.cs:381`; the arpeggio after `Arpeggios.Draw` at `C/SectionGenerator.cs:1024`. A pattern outside the song's vocabulary plays Steady with no colour (r5-choices G3). Reports: the figure rules (`C/Figures.cs:353-363, 405-422`), a meter the figure cannot play, a calm section's breaker |
| 6 | **The page** | Choices → Rhythm (Figure first, then the six sliders with worded ends) and Feel, at a cell, for every appearance only. All drums and the role tabs; the `●` badge; the Set-by-you rows in Changes. Page tests, about 8 |

- **If it runs to 7,** step 5's arpeggio moves to "Every choice". The annex's try-out task "make the verse's guitar
  arpeggiate" (`interaction.md` §10) then moves with it.
- **What the try-out tests.** Steady eighths (the bass's figure), drums busier (All drums: fullness or speed), and a
  part's feel.
- **`LastRepeat` (c6-principles m10, c6-feasibility M4).** Once the core exists it can be a Draw entry over
  `lastRepeat.songs`. 2a comes first, though, so the recommendation stands to make it a `GivenForm` field
  (`Tail: bool?`) there and not wait for this slice.

### 7. Sizes

| Phase | Replaces | Contents | Steps |
|---|---|---|---|
| **Rhythm and feel** (after 2b) | part of 3a's core, part of 3c | §6 | **5-7** |
| **Section values** | 3a (9-11) | Energy, passes, who plays and entries, tempo, key, half or double time, texture as registry entries, each for every appearance or one (2f's variants); their words; the section head's rows | **6-8** |
| 3b, unchanged | 3b (6-9) | Chords, meter, mode, instrument. Mode and meter are entries over `scale` and `meter`; chords are hand | 6-9 |
| **Every choice** | 3c (15-20) | `SetAt` required on all 189 choices and the audit; the reader token and its rule; the static tests; the Play landing (articulation, tremolo); level; drum roles; ghosts, hat rolls; the bass's, riff's and melody's devices; section devices; the Style, Drums, Sound and Devices groups; who solos | **12-16** |

- **Total for these phases:** 29-40, against 30-40 for 3a, 3b and 3c. M4's de-duplication saves about 1-2 steps, and
  the structural completeness costs about +1.
- **Plan total:** about 81-110 steps.
- **The smallest editor** (0, 1a, 1b, 2a, 2b and Rhythm and feel) is about 34-46 steps.
- Removing 3a's core from 3a is why "Section values" is smaller than 3a. The core is built once, in the first slice.

## Guesses (not verified)

- **G1.** No trace description or stored value prints a depth number that a test reads. Tests read typed values
  (`CLAUDE.md`), and `DrumRolesTest.cs:27` compares the constant. If some trace text shows `Depth = 3`, it is text,
  and tests do not read text.
- **G2.** The Layer landing's difference `Of(set) − Of(inherited)` is exact under rounding, because each term is
  rounded by itself, as `SectionPart` already does. At the step boundaries a set of 0.62 and one of 0.6 play alike,
  which the page's five stops avoid.
- **G3.** Applying a set after the pin (`C/PatternGenerator.cs:243-245`) changes no unedited song, because it is a
  no-op without edits. That a pinned part's rows should still be settable is a judgment, not a fact.
- **G4.** The audit of 189 choices takes about one step. r5-choices' count (58 part reads, about 20 of them per song)
  suggests most choices are `Song`.
- **G5.** The six composites cover "drums busier" for the try-out. If the owner reaches for one "Busier" slider, it is
  one more composite entry.
- **G6.** Throwing for settable options read outside `Decide` finds no existing read the slice's families miss. To be
  checked in step 1 by grep for `Rhythms[`, `PartFeels[`, `Figures[` and `PartArpeggios[` outside their sites. The
  known extra reads are the bar change's pool, `_genre.Names(PartFeels…)` at `C/PatternGenerator.cs:236` (`Names`
  reads no amount, so it stays allowed), and `GenreRhythm.Of` at three song sites, which are the landings' own reads.

## Questions for the owner

None new. The slice's shape follows the owner's answer 5 and the annex's §10. Two open plan questions bear on it and
remain open as they are:
- **Q3 (feel).** Swing per section or part would be a new device. The slice's feel is the part's tuplet feel.
- **Q4 (rhythm).** The figures are the "kinds", and the six settings fine-tune them. Whether a single "Busier" slider
  is wanted is for the try-out to show, not a question to ask first.
