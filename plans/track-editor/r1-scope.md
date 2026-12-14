# Track editor, research round 1: scope, phasing, risk and cost

Standpoint: what to build first, in what order, what it costs to keep while the generator changes weekly, how it meets
the rest of the project, what can make it fail, what to leave out, and how the implementation loop builds and measures
it. Read from `CLAUDE.md`, `00-process.md`, `01-facts-engine.md`, `01-facts-page.md`, `ROADMAP.md` and the code at
`fe19afbe`. Nothing was built or run. Sizes are in implementation-loop steps: **S** 1-2, **M** 3-5, **L** 6-10, **XL**
more than 10.

## Recommendations

1. **Define "every aspect" as every decision the engine names, not every note.** Completeness means: every song value
   (exists), every section's and every section×part's draw rerollable, every value the engine already draws per section
   givable, every bar-pattern rerollable, and every genre choice the song read settable at the scope it was read. Notes
   are seen and heard, never edited one by one (5, below). Without this definition the ask never finishes. With it,
   the editor's catalogue can be derived from data and checked by a test (recommendation 4).

2. **Smallest phase worth having: the map, then rerolls with the form pinned.** Ship a read-only map first (phase 1,
   M), because it is cheap, robust and useful without any engine mechanism. But the first phase that is *visibly an
   editor* is phase 2: rerolls per section and per section×part, an undo list, and the form pinned as given the moment
   any section is edited. Phases 1 and 2 together are about 10-14 steps, and they deliver the core loop: "hear the song,
   point at the bad part, roll it again, keep the rest".

3. **Six phases, each shippable** (detail under *Phases*):

   | # | Phase | Delivers | Engine | Size |
   |---|---|---|---|---|
   | 1 | The map | A song's sections, bars, chords, energy, key/tempo/meter changes and which part plays where, with a playhead and click-to-seek | Exposes what exists: a typed plan read off the trace (`TracePoints` values), as `SongDescription` already is | M |
   | 2 | Rerolls | Reroll a section (all), its harmony, its drums or one part in it; undo; link; changed cells highlighted | New: a salt per (section, group) at the one choke point `SectionGenerator.StreamSeed`; the form given (`SongOverrides`) | L |
   | 3 | Section values | Give a section's energy, plays, key, tempo, meter, which parts play, soloist, a progression among drawn alternatives | New: section-scoped overrides, "drawn then replaced" at each draw, as `SongOverrides` is | L |
   | 4 | Patterns | See a part's bars in a section as a piano roll; reroll one bar pattern (a phrase letter) | New: a salt per (section, track, letter) at `PatternGenerator`'s derive; notes per track parsed on the page | L |
   | 5 | Form | Reorder, repeat, drop appearances of drawn sections; change the length | Exposes `SongStructure` as given (built in phase 2), plus checks of a given form | M |
   | 6 | Choices per section | A genre choice set for one section or one part in it (a device on or off here only) | New and the deepest: a genre patch by scope, read at the ~230 `Pool`/`Chance`/`Shift`/`Range` call sites | XL |

   Order 1, 2, 3, 4 is firm; 5 and 6 can swap or wait for use to show demand. Phase 6 is the one most likely to be
   cut or narrowed to devices (`GenreChoices.Devices`) only.

4. **Keep the editor complete by classification, not by hand-listed UI.** Every editable thing is derived from data
   the engine must already keep, and a rule test fails when a new item is not classified, so the editor cannot fall
   behind silently ("no silent defaults"):
   - every `SectionStream` member tagged with its group (harmony, drums, form/arrangement, or a `TrackRole`); the
     reroll cells are the groups, the test fails on an untagged member;
   - every `TracePoint` with a section or track tagged as shown on the map or not; the test fails on an untagged one;
   - every `GenreChoice` given a scope (song, section, part) in its constructor, so a new choice cannot compile without
     one; the editor's per-section catalogue is the choices that scope allows, and later the choices the song read
     there (a read trace on `Genre`, phase 6).
   The page renders from these lists with the existing names, labels and `GenreChoiceDescriptions`; nothing on the page
   names a device.

5. **Couple to names the project already keeps stable, never to stages.** The editor addresses sections by id under a
   pinned form, parts by `TrackRole`, choices by `GenreChoice.Name`, values by their `SongReport` names. It never
   addresses a stage, a `SongStream` number, a `SongDraft` hand-off or a note position. The stage list changed by 12
   stages, the trace by 32 points and the song streams by 19 in six weeks (below); the genre choices by 8 names and the
   section streams by 5.

6. **An edited song is its own song.** Its name is the existing `seed[.identity][~genre]` plus an edits text; it gets
   a link and a history entry (the edits in the URL), but its ratings are kept apart from the seed's (or withheld in
   phase 2, `isNamed()`), and it sends a new analytics event naming each edit's kind and scope. Rerolls are the most
   direct dislike signal the project could collect: "the chorus's drums rolled again" says more than a thumbs-down.

7. **Sibling to the genre editor, sharing its parts.** The genre says how songs of a kind go; an edit says how this
   song goes. A song-scope choice stays in the genre editor (opened from the track editor), a section-scope one is an
   edit. The track editor reuses the tile, the given/drawn Override, the tabs per part and `genre-charts.js`, but is not
   a superset of the genre editor and does not replace it.

8. **Build it as the loop builds devices: every editor step changes 0 of 256 songs.** The editor's mechanisms are off
   when no edit is given, so `CorpusFingerprintTest` holds unchanged at every step; the rule that makes it trustworthy is
   the **round trip**: give back every value the song drew, as edits, and the MIDI is identical. A step that has to
   move a draw onto a stream of its own so that it can be rerolled apart changes songs on purpose, is counted, and
   rewrites the listening questions, as any such commit.

9. **Leave out:** free note editing, new sections of new material, chords typed by hand, per-appearance edits (until
   asked), per-drum rerolls inside a section, multi-song projects, collaboration, server-side projects, audio editing or
   mixing beyond today's mix, and editing on phones (the map is viewed on a phone; editing is desktop-first). Reasons in
   *What to leave out*.

## Reasoning

### The pace the editor has to keep

Counted at `fe19afbe` against `f8a3e240` (the last commit before 1 November 2026):

| | 1 Nov | 13 Dec | Change in six weeks |
|---|---|---|---|
| Commits | | | 433 since 1 November, up to 52 a day |
| Song-changing commits | | | 78 of them changed at least one of 256 songs |
| Named `GenreChoice`s | 137 | 145 | +8 |
| Stages in `SongStages.All` | 38 | 50 | +12 |
| Trace points (`TracePoints`) | 120 | 152 | +32 |
| `SongStream` members | 139 | 158 | +19 |
| `SectionStream` members | 71 | 76 | +5 |
| `SongReport.cs` commits | | | 2 |
| `app.js` commits | | | 9 |

The surfaces that change fastest (stages, trace points, streams) are the ones an editor must not hand-list. The ones
that change slowly (the report, the genre choices' names, `TrackRole`, section roles) are where it should attach. Each
new device already gets a genre choice with a name, a label and a description, because the genre editor needs them;
that is the existing habit an editor can ride for free.

Two consequences for any saved edit:

- **An edit is valid for one version.** A seed's song is already not stable across versions; an edit's result is less
  stable still, since a salt's outcome changes with any change to what draws from its stream. That is the same contract
  links have today, and the durable artefact stays the MIDI download.
- **An edit's address must survive other edits, not other versions.** Pinning the form (phase 2) keeps section ids
  stable while the user works; across versions, a given form is re-read as given, so even an old link's sections still
  line up, though what plays in them is new.

### Why the map first

Phase 1 needs no new mechanism: `SongDescription` already holds sections with bars, energy, density, texture, key,
bpm, drums, parts and chords as numerals, built from the trace with `explains: false`, but only behind `/admin`. A
public, typed "plan" (sections and their appearances in bars and seconds, chords per bar, which part plays in which
appearance, each value's given/drawn) is the backbone every later phase draws on: phase 2 puts reroll buttons on its
cells, phase 3 makes its values givable, phase 4 opens its cells into bars. It is also the part that pays for itself
if the editing phases are delayed: today the page knows only section starts, roles and the chord markers.

It is not an editor, though, so it should ship with phase 2 close behind, not as the end of the first effort.

### Why rerolls before values and choices

- **They fit the engine as it is.** Every section decision draws from `Stream(sectionId, SectionStream.X)`, and all of
  them go through one private method, `SectionGenerator.StreamSeed` (`SectionGenerator.cs:216-219`; 55 call sites in
  `SectionGenerator.cs` and 6 in `SectionDrumGenerator.cs`). A salt looked up there, by (section id, the stream's
  group), rerolls a group with one mechanism, and with no salt the seed is the one it is today. That obeys "a decision
  draws from a stream of its own" and costs no change to any draw.
- **They need no catalogue of meanings.** A reroll asks nothing of the user but "again"; a value or a choice needs a
  label, a range, a description and a reason it is in this place.
- **They respect "lean, don't decide".** A reroll draws again at the same conventionality and the same genre, so a
  rolled chorus is still a chorus of this song. A given value overrides the taste; that is phase 3's and later.
- **Groups, not single streams.** A part in a section draws from several streams (a melody: `PitchedTracks`,
  `MelodyLeading`, `MelodyImprovisation`, `MelodyAnswer`, `MelodyRhythms`, `SungEighths`, `TripletFlow`, ...), so the
  cell's reroll is the group's. Tagging the 76 members once is a small step; the test that every member is tagged keeps
  it complete.
- **What phase 2 does not reroll:** decisions drawn after assembly from song streams keyed by appearance or place
  (fills, stop time, pushes, solos, doubling, key changes). A user who rolls "the chorus's drums" may expect its fills
  to change; they will not, until the same salt is looked up at `SongDecisions.Stream`/`AppearanceStream` by the
  appearance's section. That is a follow-up step inside phase 2 or 3, and the group tags extend to `SongStream`.

### Why the form must be pinned

The form is drawn from the length, the tempo and the meter (`SongDecisions.cs:255-260`), and section ids are numbered
from the form. So changing the tempo after editing the verse can re-form the song and re-key every section stream:
every edit is then orphaned or, worse, lands on another section. The fix that fits the principles is "drawn or given":
once there is any edit below the song, the page gives the drawn `SongStructure` back as a value (a new
`SongOverrides.Form`, consumed "drawn then replaced" like `Key` and `Tempo`), so top-level changes no longer move the
sections. A form edit (phase 5) is then just a different given form. The edit list carries the form it was made under;
an edit whose section the form no longer has is shown as orphaned, never dropped silently.

### Why section values before patterns and choices

Section values (energy, plays, key, tempo, meter, which parts play, soloist) are the musician's coarse knobs ("make
the chorus bigger", "let the bridge drop the drums"), they are already drawn per section, and most are already traced
with a typed value (`AppearanceEnergy`, `SectionTempo`, `KeyChange`, `Arrangement`, `Texture`, `Solo`), so the map
already shows them. Making them givable is the `SongOverrides` pattern one layer down: draw anyway, then replace, so
no other stream moves. Each value is one small step; the mechanism is one more.

Patterns come after because the view (a piano roll from the MIDI's per-track notes in a section's span) is the page's
biggest new drawing, and the reroll (a salt on `Derive(Derive(seed, track), letter)`, `PatternGenerator.cs:72-76`) is
narrow but meets cascades (a melody's letter may borrow another's rhythm; repeated letters share seeds, so rolling
letter A rolls every A bar, which is right and must be shown).

Choices per section are last because they are the deepest change: a `Genre` is song-wide, and the ~230 call sites that
ask it (129 `Chance`, 68 `Pool`, 30 `Shift`, 3 `Range`, over 70 files) take it from a field set once
(`SectionGenerator._genre`, `PatternGenerator._genre`, `FillGenerator._genre`, ...). A per-section patch needs either
an ambient scope that `Genre` reads (a section and track in effect while a draw is made) or every generator taking a
genre per section. Both touch much of the engine. Only phase 6 would let the user say "no stop time in this chorus"
or "a strum in this verse only"; phases 2-5 already cover most of what a listener wants to change.

### Maintenance: coupled and robust designs

| Design | Coupling | Breaks when |
|---|---|---|
| A panel per device, hand-written (a "fills" inspector, a "stop time" inspector) | Tight | Every new device; every device folded or renamed (the rare-device pruning in *Parked*) |
| Rerolling a stage (skip it or salt its stream) | Tight | Stages are added, split, reordered (12 in six weeks); `skip` is already reserved to listening |
| Addressing `SongStream` numbers on the page | Tight | Never renumbered, but 19 added in six weeks; their meaning is internal |
| Note-level edits after the `Realizer` | Tight, and fragile | Any change to placement, voicing, a stage after the notes: the edited note's position or pitch no longer exists |
| Reading the trace's descriptions | Tight | Forbidden already (`CLAUDE.md`: tests read typed values) |
| Section × part rerolls by stream group | Loose | A new `SectionStream` member: one tag, enforced by a test |
| Section values given, from typed trace points | Loose | A new value: one tag on its trace point; the override is a pattern |
| Genre choices by name, at a declared scope | Loose | A new choice: the constructor demands its scope; description already written |
| `TrackRole`, section role, section id under a pinned form | Loose | Practically never |

The catalogue the editor shows is then the union of three lists the engine keeps anyway: the stream groups (rerolls),
the tagged trace points (values seen and givable), and the scoped genre choices (choices). An editor step adds a tag
and nothing on the page; a generator step that forgets the tag fails a test, which is how the project already keeps
`TrackRole` asked rather than numbers.

### Interplay

- **Listening rounds.** Keep the editor out of listening mode (`asksQuestion` already stops keeping, history and URL;
  the editor should be hidden there). Two later links are worth it: the editor's "this section with / without the
  device" is what the owner does before queueing a question, so it is a scouting tool for rounds; and a section-scoped
  patch (phase 6) would let a question switch a device off in the heard section only, which the round rules ("a song
  without that changes the device alone") would welcome. Neither belongs in the first phases.
- **Analytics and ratings.** Ratings are keyed by version + seed + identity + genre. An edited song is not that song.
  Phase 2: `isNamed()` false for an edited song as far as ratings and song events go, but it keeps its link and history
  (the edits are in the name, so it is reproducible). Later: rate edited songs under the full name with an `edited`
  flag in the summary. A new event `edited` (kind: reroll/value/choice, scope: song/section/part/pattern, the part, the
  choice name, no seed needed) needs a server change to the closed event list; it is the cheapest high-value data the
  editor yields, and the ratings report (P2) can read it.
- **Sharing links.** The URL gains `&edits=<text>`: a format letter, the pinned form, then edits as (scope, address,
  kind, value). Phase 2's rerolls are a few characters each; a pinned form of 16 sections is under 40. Links already
  break across versions; edited ones break the same way. The history entry string gains the edits too, and `rmg.songs`
  holds 50 of them; the 500-rating store needs no change.
- **CLI.** Add `--edits <text>` that parses the same format (as `SongSettings` is mirrored server-side), so tests,
  reports and the owner can reproduce an edited song. Small, and it keeps the format honest.
- **MIDI export.** Unchanged: an edited song renders as any song. The label text event should carry the edits so a
  downloaded file names how it was made.
- **The genre editor.** A section-level choice (phase 6) overlaps a song-wide genre choice: the section's patch wins
  where it is given (lowest layer wins, as `CreateLowestLayerWins` decides for state). Song-scope choices stay the
  genre's, because a song-scope choice edit made in the track editor would otherwise need a kept genre (spending the
  200-a-day quota) or a second way to say the same thing. The track editor opens the genre editor for them.
- **The settings panels.** Composition and Parts already give song values and parts. The map's song row is those
  values; it should drive the same `settings` and `settingsChanged(true)`, not duplicate them.

### Risks and mitigations

| Risk | Why it is real here | Mitigation |
|---|---|---|
| **Edits that do nothing** | A section that loops the first's chords and lines (`LinesFrom`) ignores its own harmony reroll; a doubling, the riff twin, the hook intro copy another part's notes; a stop or a drum solo holds a span; a part that does not play in an appearance | The plan carries a hash of each (appearance, part) cell's notes; the page compares before and after and says "nothing changed here" or marks the cells that did; cells the trace says are derived (`LinesFrom`, `Doubled`, twin) show their source and roll it, or offer no reroll |
| **Edits that change too much** | Chord voicings lead across sections and lines are placed over the whole song, so a reroll in the verse can move later registers; a harmony reroll changes the melody that reads it | Show the changed cells (above); measure the spill as a calibration (share of other cells' notes changed by a reroll); never promise "lock" beyond "every other stream draws as before" |
| **Orphaned edits** | The form, and so section ids, move with length, tempo, meter and genre | The form pinned as given at the first section edit; an edit the form no longer has listed as orphaned; a form edit (phase 5) maps edits by section id, which a given form keeps |
| **Too many knobs** | 189 choices × sections × parts | Rerolls first; values on the map's cells, not in forms; choices only in phase 6, only those the scope allows (later: the song read there), grouped by the genre editor's families |
| **Genre vs song confusion** | Two places to set "a strum" | One rule: song scope is the genre's, everything narrower is the song's edit; the scope shown on every tile |
| **Latency** | A whole song per edit: about 0.13 s warm on one core in the CLI, p50 0.3 s and p90 1.3 s on the dev server; no partial regeneration | Acceptable for a click; the existing remake (debounce, latest wins, swap at the same fraction) already hides it; the swap should keep the bar, not the fraction, once the plan knows bars; partial regeneration stays out |
| **Server load** | Rerolls are bursts of whole songs; 4 waiting per client already bounds one client | The queue as is; a reroll button disabled while its song is on its way; the mix's background re-request for the download skipped while editing |
| **Test-suite time** | The suite takes minutes; page tests ~40 s with 147 tests; `GenreEditorTest` alone 1,446 lines | Engine edit rules over 64 songs with one or two edits each (a song costs about 0.13 s); the round trip over 64; heavier spill reports explicit; page tests for behaviours, not per device (the catalogue is data) |
| **Engine growth for the editor's sake** | Section overrides and genre scopes thread through hot code | Each new mechanism is one choke point (`StreamSeed`, the draw-then-replace helper, the genre read) and is off when no edit is given, so the fingerprint is the guard |
| **Edits not reproducible** | A salt cut to `int`, an edit order that matters | Salts as `ulong` derived from a reroll count; edits as a set keyed by address, last one per address wins; the round-trip and determinism rules |
| **The owner's time** | The editor competes with listening rounds and generator work, which are P1 | Phases 1-2 are the commitment; later phases wait for use (the `edited` events show which edits people make) |

### What to leave out, and why

- **Free note editing.** Notes are made by the `Realizer` and the stages after it from state; an edited note is
  addressed by a position and a pitch that any upstream change (another edit, a new version) moves, so it orphans more
  than anything else, and it turns RMG into a piano roll competing with every DAW. The MIDI download already hands notes
  to tools made for that. Seeing notes (phase 4) stays in.
- **New sections, new roles, a form drawn by hand from nothing.** A section's material comes from the generator; a
  "new verse" is a reroll, which phase 2 gives. Phase 5 keeps to reordering what was drawn.
- **Chords typed by hand.** A typed chord bypasses the scale, the conventionality and every reader of the harmony
  (cadences, suspensions, the bass's walk-up rules); "every note in its chord's scale" is a rule. Choosing among drawn
  progressions (phase 3) keeps the rules.
- **Per-appearance edits** (only the last chorus). Appearances are the same section by design; their own streams are
  keyed by appearance, so it is possible later, but it doubles the address space and the UI's questions.
- **Per-drum rerolls inside a section.** The drums of a section share one stream (`SectionStream.Drums`); splitting it
  changes songs and only matters once someone asks.
- **Multi-song projects, collaboration, server-side storage, accounts.** No accounts exist; local storage and links
  cover one person's work.
- **Audio editing, effects, a mixer beyond today's.** The render's mix is already editable; anything more is a
  synthesiser project.
- **Editing on phones.** The 360 px rule (`PhoneTest`) still holds: the map must fit and scroll, but the editing
  controls can be desktop-first.
- **Partial regeneration and a cache of drafts.** A song costs a fraction of a second; caching `SongDecisions` would
  couple the server to every stage's inputs.

### How the loop builds it, and what "measured on the corpus" means

Every step is planned, reviewed, built, measured and committed as the loop does now. The editor's measures:

- **Fingerprint unchanged with no edits** (`CorpusFingerprintTest`): every editor step says "0 of 256 songs changed".
- **Round trip, a rule**: over 64 songs, give back every value the plan reports as drawn (the form, each section's
  values, later each choice at its scope) as edits: the MIDI is identical. This proves both that each value is used as
  given and that giving it moves no other draw.
- **Used as given, a rule**: a value given at a section is the value the trace reports there (`StateTraceEntry.Value`).
- **Locality, a rule**: a reroll of (section, group) leaves every trace entry of every other (section, group) before
  the `Realizer` as it was; the notes of tracks the group does not reach and the trace does not mark as reading it stay
  identical (the shape of `CorpusFingerprintTest.ReportWithoutMelody`).
- **Effect, a calibration**: the share of songs in which a reroll changes its cell's notes (some cells cannot change),
  and the spill, the share of other cells' notes it changes, printed with wide bounds, their targets in an explicit
  report.
- **Determinism, a rule**: the same edits give the same MIDI twice, through the request, the link and the CLI.
- **Completeness, a rule**: every `SectionStream` member, every section- or track-scoped `TracePoint` and every
  `GenreChoice` classified; a new one fails the test until it is.
- **Page tests**: the map agrees with the report and the MIDI markers; a reroll sends its edit and swaps the song;
  undo; the link carries the edits; an edited song shows as edited (no rating mixed with the seed's); the 360 px rule.

A step that must change songs to make a thing editable (a draw moved to a stream of its own) is a separate, deliberate
commit, its songs counted and traced to the move, the listening questions rewritten, as `CLAUDE.md` asks.

## Phases

### Phase 1: the map (M, 3-5 steps)

- **Delivers:** a view of the song under the player: sections as blocks on a bar axis with their role, energy and
  key/tempo/meter where they change; chords per bar; a lane per part showing where it plays (texture, late entries,
  soloists); playhead, click to seek. Read-only.
- **Engine:** a typed plan built from trace values (`SongForm`, `Progression`, `Arrangement`, `Texture`,
  `AppearanceEnergy`, `KeyChange`, `SectionTempo`, `Solo`, ...) and `SongMap`, like `SongDescriptions.Of`; the tags on
  trace points that say which the map shows. No new mechanism.
- **Server:** the plan in the response, as a body part or a second request by song name (the `X-Song-Settings` header
  should not grow by bars × chords).
- **Page:** one new module and a panel; the bar axis from the plan, not from fractions of the song.
- **Tests:** the plan's bars and starts agree with `SongMap` and the MIDI's markers (rule); page tests for drawing and
  seeking; 360 px.

### Phase 2: rerolls (L, 6-9 steps)

- **Delivers:** on each cell and each section, "again"; undo and redo; the edited song's link and history; the changed
  cells shown after each roll.
- **Engine:** the edits input (a new field beside `SongOverrides`, parsed with checks, no silent defaults); salts at
  `StreamSeed` by (section id, group); the group tags and their test; `SongOverrides.Form`; later the same salt at the
  appearance-keyed song streams of that section (fills, stop time, solos), each a step.
- **Page:** the edit list, the link format, `isNamed()` and ratings for edited songs, the `edited` event.
- **Server:** the request field, the event name, the CLI option.
- **Tests:** fingerprint, round trip of the form, locality, determinism, completeness, effect and spill reported.

### Phase 3: section values (L, 6-10 steps)

- **Delivers:** a section's energy, plays, key, tempo, meter, parts in or out, soloist, and its progression among a few
  drawn alternatives, given on the map's cells, each shown as drawn or given as the Composition panel does.
- **Engine:** section overrides by section id, each consumed "drawn then replaced" at its draw; one step per value or
  pair of values.
- **Tests:** used as given, round trip, fingerprint.

### Phase 4: patterns (L, 6-8 steps)

- **Delivers:** a cell opened into its bars as a piano roll (notes from the MIDI, per track and span); a phrase
  letter's bars rerolled, every bar of that letter shown as changed.
- **Engine:** a salt by (section, track, letter) at the pattern seed's derive; the letters and their bars in the plan.
- **Page:** notes parsed from the MIDI already loaded (spessasynth's `BasicMIDI`, to be checked), drawn in canvas or SVG.
- **Tests:** locality within the part, determinism, the roll agrees with the MIDI.

### Phase 5: form (M, 3-5 steps)

- **Delivers:** appearances dragged into another order, repeated or dropped; the length given.
- **Engine:** checks of a given form (an intro first, an ending last, ids the song has, at least one appearance of
  each section kept or its edits orphaned); appearance-keyed streams already survive inserted appearances.
- **Tests:** a given form plays as given; a form given back changes nothing.

### Phase 6: choices per section (XL, 10+ steps, may be cut to devices only)

- **Delivers:** the genre editor's tiles at a section's or a section part's scope: "no stop time in this chorus".
- **Engine:** a genre patch by scope, read by the genre at the draw's scope; each `GenreChoice` declaring the scopes it
  is read at; later a read trace, so a section shows only the choices it read.
- **Tests:** used as given at scope and nowhere else; fingerprint; completeness.

## Guesses (not verified)

- That a single salt lookup in `StreamSeed` covers every pre-assembly draw a section makes: the 61 `Stream(...,
  SectionStream.X)` calls were counted, but helpers that take a seed (`StreamSeed` derived further) and draws in other
  classes fed a section's seed were not traced one by one.
- That users want rerolls more than knobs: from the musician's standpoint and prior art (Hookpad, Band-in-a-Box,
  Scaler all lead with regenerate), not from RMG's data; the `edited` events would show it.
- That phases 1 and 2 fit in 10-14 loop steps: from the loop's recent pace (a device with its tests in 1-3 commits)
  and the page's size; the page work (a new view at 360 px with tests) may be the larger half.
- That the live server's latency is near the dev server's p50 0.3 s: its core count and build were not checked.
- That a pinned form of 16 sections fits in under 40 URL characters: from the form being a list of small ids and roles.
- That the spill of a reroll into later sections' registers is small: the `Realizer` leads across sections by
  documentation, not by measurement.
- That phase 6 needs an ambient scope rather than threading a genre per section: from the genre being held in fields
  of generators built once per song.

## Open questions only the owner can answer

1. **Who is it for?** The owner's tool for exploring the generator, or the public site's visitors? It decides the polish,
   phones, the analytics, and whether phases 5-6 are wanted at all.
2. **Ratings of edited songs:** withheld, or kept under the edited name and shown apart on the dashboard?
3. **The `edited` event:** may the page tell which edits people make (kind and scope, no seed), under the same opt-out
   as other events?
4. **A returning section:** an edit to "the chorus" changes every chorus (as the engine has it). Acceptable as the only
   behaviour until someone asks for one appearance?
5. **Songs changed for editability:** may a draw be moved to a stream of its own (changing songs, a listening round's
   questions rewritten) to make a finer reroll possible, such as one drum in a section?
6. **Song-scope choices stay the genre's:** is opening the genre editor from the track editor the right answer, or
   should a song-scope choice edit be a song edit too (no kept genre, no quota spent)?
7. **Priority:** after phases 1-2, does the editor wait behind listening and generator work (P1 today), or go on?
8. **Free note editing out for good**, with the MIDI download as the way to a DAW?
9. **Desktop-first editing**, the map alone required to work at 360 px?
