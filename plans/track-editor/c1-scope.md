# Critique, loop 1: scope and phasing

Lens: does `plan.md` (version 1) deliver the owner's request ("edit on the html page every aspect of the track from
top to bottom ... including seed rerolls for patterns ... visualization and good usable and intuitive UI"), are the
phases the right cuts and sizes, what is missing, what is risked, the owner questions, and the cost of keeping it as
the generator changes. Read: `CLAUDE.md`, `plan.md`, `00-process.md`, `01-facts-engine.md`, `01-facts-page.md`,
`ROADMAP.md` (Priorities), `.claude/skills/implementation-loop/SKILL.md`, the last 60 commits, `README.md`,
`Rmg/SongBatch.cs`, `Rmg.WebApi/Client/index.html`. The `r1-*.md` files were not read.

Counts: **0 blockers, 6 majors, 8 minors, 2 nitpicks.**

## Blockers

None found. Every phase as written can be built and shipped; the findings below are about what it leaves out, in what
order, and at what cost.

## Majors

### M1. Chords can only be rolled. The reason given for not giving them contradicts the plan's own model, and the "drawn alternatives" it offers do not exist

- **Evidence.** "Left out" says: "A chord is rolled or chosen among the section's drawn alternatives; typing one in
  needs a melody to fit it." The engine draws no alternatives. The facts list one progression per section
  (`TracePoints.Progression`, int[] degrees), and `grep -i alternative` over `SectionGenerator.cs` and `Progressions*`
  finds nothing. No phase delivers "chosen among alternatives" either. The plan's own propagation rule (model 5) is
  "Chords rolled: the melody keeps its draws and is sung again over the new chords". So the melody fits any chords the
  section is given, exactly as it fits rolled ones, and "needs a melody to fit it" is no reason to leave given chords
  out. The engine also already knows named progressions (`TracePoints.NamedProgression`, `Progressions.Templates`),
  which make a ready option list.
- **Why it matters.** Harmony is the second thing a musician edits after "another take", and "change the bridge's
  chords" is one of the process's own test tasks (`00-process.md`, critique "The user"). As planned, the only way to
  get a chosen progression is to keep rolling.
- **Fix.** Delete "chosen among the section's drawn alternatives". Put "a section's progression given" into phase 3
  as a value: its options are the genre's and the song's named templates, plus degrees picked per chord slot under the
  section's harmonic rhythm. The melody is sung again over it by the same rule as a roll. Keep "typed chord symbols"
  (any chord quality, free durations) out, for the reason of harmonic rhythm and the stages that rewrite chords
  (cadences, six-four, passing chords, reharmonisation), not for the melody's sake.

### M2. Per-section devices and fills, the most "aspect-like" edits, have no phase short of the last, and fills none at all

- **Evidence.** The plan defines "every aspect" as "every decision the engine names". But the decisions a listener
  names first are devices: a fill, a stop, a push, a key lift, a doubling, call and response, a section's swing or
  feel. These are post-assembly stages 1-50 and genre `Chances` choices (`GenreChoices.Devices`). The plan's phases
  give them:
  - phase 2: rolls of "the song's parts, a section, its harmony or drums, a part in a section". Model 4 tags
    section-keyed streams only. The many appearance-keyed `SongStream` members (key changes, solos, doubling, line
    chords, stop time) and the song-wide `SongStream.Fills` (whose fills are keyed by `PlaceKey`) are not listed as
    rollable from the page.
  - phase 3: values for energy, parts, key, tempo, meter, soloist and instrument. No device on or off.
  - phase 6 ("waits for use to show demand", XL, ~230 call sites): "a genre choice set for one section".
  - Model 3 defines an address "a fill by (appearance, offset)", but no phase uses it.

  So "no stop time in this chorus", "another fill into the chorus" and "swing this verse only" are out of the firm
  plan.
- **Fix.**
  - (a) Phase 2 also tags the appearance-keyed and fill streams with concerns and offers their rolls ("another fill
    here" on a fill's place in the map, at the fill-line seed by `PlaceKey`). This is the same mechanism, at the
    places streams are made.
  - (b) Split phase 6. Its cheap half becomes a firm phase: the `Devices` list (every `Chances` choice and pool with
    "none") given on or off at a section. That is one `Decide` per device chance where a section is in context, not a
    scope on all 189 choices. Measure how many of `genre.Chance` call sites have a section at hand before sizing it.
  - (c) If either is kept out, move it to "Left out" with its reason and ask the owner. Today the plan's definition
    quietly excludes it.

### M3. The two things the owner named, pattern rerolls and a visualisation, are phased behind ~20 steps, while the plan does not say that phase 2 already rolls patterns

- **Evidence.** The detail view (piano roll or drum grid), the bar letters, the bar-pattern roll and section looping
  are all phase 4, after phases 1 (M), 2 (L) and 3 (L): some 15-25 implementation-loop steps in. But:
  - phase 2's "a part in a section" roll already rerolls that part's patterns in that section, because its
    `PitchedTracks` stream seeds the bar-pattern seeds (`PatternGenerator.cs:72-76`). The plan never says this is the
    owner's "seed rerolls for patterns".
  - phase 1's view already carries "per section × part ... its phrase letters", so the letters are known in phase 1.
  - the read-only detail view needs only the parsed MIDI and the bar table, both phase 1's.
  - the letter take is the same mechanism as phase 2's takes, at one more seed maker (`Derive(Derive(seed, track),
    letter)`).
  - looping is a player feature (seek back at the section's end) needing nothing from phases 2-3.
- **Fix.**
  - Move the read-only detail view, the letters on the ruler and section looping into phase 1. The visualisation is
    then complete when phase 1 ships.
  - Move the take per (section, part, letter) into phase 2.
  - Say in phase 2's row "rerolls a part's patterns in a section (the owner's pattern reroll)".
  - Phase 4 dissolves, or is kept as "drums per piece" if a drum-only roll per drum turns out possible (the facts
    leave this open: one `SectionStream.Drums` stream, but bar seeds derived per track).
  - Order becomes: map and its views → takes at every grain → values → form → choices here.

### M4. How the editor coexists with the Composition and Parts panels is not decided

- **Evidence.** The panels already give every song-level value, drawn or given (`index.html:138-147`; README "The
  page", Composition and Parts). The editor's song bar has chips for "genre, form, key, tempo, meter, mood,
  experimental, length". It leaves out the 9 facets, swing, drum pieces and the parts' plays. Its part lanes carry
  "mute and solo in the row header", which the Parts mixer also does.
  - The plan does not say whether the panels stay, hide in edit mode, or move into the inspector.
  - It does not say which control is the source of truth.
  - It does not say what the panels' tempo and length sliders do once the form is pinned. Model 2 says "a song-level
    edit that would change the form ... asks first", so after the first section edit the same tempo slider either
    asks a question it never asked before or silently keeps the form.
- **Why it matters.** Two partial editors of the same values, with behaviour that changes after an unrelated edit,
  undercut "intuitive". "Every aspect from the top" is then delivered only by going back to the old panels.
- **Fix.** State the rule:
  - The editor's Song selection shows the Composition and Parts rows themselves, the same `settings` keys and the same
    row components, so everything the song level offers is in the inspector.
  - The panels stay as they are outside edit mode.
  - Mute and solo are one set (`muted`/`soloed`) shown in both.
  - The "asks first" on form-changing values applies wherever the value is changed, panel or chip, and a test covers
    the panel path.
  - List the panel and editor touchpoints as phase 1 work.

### M5. "Accept drift, keep the take" loses edited songs in practice: the page keeps no MIDI, and the songs change several times a week

- **Evidence.**
  - Model 6: "The page keeps the MIDI of the song as last heard". The page facts (§2, "Storage") say the MIDI bytes
    are not persisted: only the current song's bytes, in memory and a blob URL.
  - Songs changed in 55 commits in the last month (plan). `VERSION` is bumped on every deploy that changes them.
  - A take after a version bump is "another, equally random draw". So a user who spends an hour rolling the chorus
    drums to take 7 reloads after a deploy and hears something else, with nothing kept to compare against.
  - No phase delivers keeping the MIDI, and the plan does not name this as a risk to the feature's whole value.
- **Fix.**
  - In phase 2, keep each edited song's last-heard MIDI in IndexedDB (the store `rmg` already holds the soundfont),
    keyed by its name and version, bounded like "So far".
  - Play the kept MIDI when the version has moved, with "made by version X; Remake in this version" and the remake as
    a second entry.
  - Make "Download .mid" prominent in edit mode as the durable result.
  - Ask the owner whether that is enough (question below).

### M6. Phase 2 is sized L but carries an unphased identity change across the page, server and analytics

- **Evidence.** Phase 2's row lists concerns, takes, the form pinned, orphans, dice, steppers, the change list, the
  diff and `&edits=`. The plan also says "An edited song is its own song. Its name is the seed's with the edits; it has
  a link and a place in So far; its ratings are kept apart". That reaches:
  - the history entry format checked by `IS_SONG` (`storage.js:52,164-182`)
  - `rmg.settings` (format B only)
  - the rating key `version:seed[.identity][~genre]`
  - `aboutSong()`/`isNamed()` (`app.js:919-973`)
  - the server's `SongSettings.Parse` in tally and the rating summary by identity (`AnalyticsEndpoints.cs:64`,
    `EventStore.Summary.cs:250-324`)
  - the admin describe endpoint
  - listening mode's `asksQuestion` path

  None of this is in any phase row. Phase 2 as written is more like 12-16 steps than 6-10: the engine takes with
  their rule tests (round trip, locality, determinism, completeness, orphans), the `SongOverrides.Form` override, the
  API, then the page work and the identity work.
- **Fix.**
  - Split phase 2 into 2a, the engine and API (takes, concerns, form pin, orphans, the rule tests, 0 of 256 songs
    changed), which is shippable as a tested API with no page, and 2b, the page (dice, steppers, change list, diff,
    link, kept MIDI per M5).
  - Until the owner answers question 2, an edited song uses the existing switch: link and "So far" yes, ratings and
    analytics withheld, as `isNamed()` already does for songs no name reproduces. The identity work then becomes its
    own later step, sized when the answer comes.
  - List the touchpoints above in the phase.

## Minors

### m1. Phase 1 is worth shipping, but not as "Edit"

A read-only map with a playhead is the first view of a song's structure the page has. Today bars, chords per section,
energy and notes per part are not on it (page facts §3). It serves the owner's listening work (where does the device
play), so it is worth shipping alone. But it ships an "Edit" button that edits nothing.

**Fix.** Call phase 1's mode "Map" (or "Score") and rename it "Edit" when phase 2b lands. With M3's additions (detail
view, looping), phase 1 is the whole visualisation.

### m2. There is no decision catalogue, and labels and help have no source for most of what is edited

"Its labels and descriptions are the engine's (`GenreChoiceDescriptions`)". That file describes genre choices only. It
has nothing for roll concerns (harmony, drums, arrangement, a role) or for phase 3's section decisions (energy,
texture, soloist, a part playing). There is also no phase-3 list of which section decisions are givable now and which
are rollable only: the model says "every value a section draws givable", while phase 3 names seven.

**Fix.** Make the catalogue the engine's data, one record per decision: name, label, one-line description, scope,
options or range, and whether it varies by appearance. Add a rule test that each has a description, as the stream
concerns have. In phase 3, list the decisions given now and those left rollable only, each with its reason. Budget
the help text (the inspector's one line under the pointer, as the panels have) as part of each phase.

### m3. The weekly cost is real but unnamed in the process that pays it

- Every new stream needs a concern, every new section decision a `Decide` call, a label and an option list, and every
  givable decision must pass the round-trip rule. That is a few lines per device, paid in every implementation-loop
  step that adds one: most commits of the last month (strum, walk-up, course, triplet flow ...).
- The locality calibration (how far a roll spills) will move with most generator changes.
- The plan relies on the build failing, which is right. But neither `CLAUDE.md` nor the implementation-loop skill
  says what to do when it fails.

**Fix.** When phase 2a lands, add one line under `CLAUDE.md` Architecture or Streams ("a new stream names its
concern; a section decision is made through `Decide` with its catalogue entry"), and add the editor's rule tests to
the skill's implementation review. Give the locality calibration a wide bound, per "Rules and calibrations".

### m4. Listening mode and the editor are not related

The process asked for "its interplay with the listening rounds". The plan says nothing about `?listen=`:
- whether edit mode is offered there (`asksQuestion` keeps settings, URL and history untouched, page facts §9)
- whether `skip` and edits may combine
- whether the map helps the owner find the device's place in a question's song, which is the likeliest first use
  (memory: "listen parts name the device ... its place plays it")

**Fix.** Phase 1: the map is shown in listening mode, read-only, with the question's place marked. Phase 2b: no edits
under `?listen=`. State both.

### m5. Server load from rolling is not named as a risk

Each roll is a whole make: p50 0.3 s, p90 1.3 s on the dev server (engine facts §7). The queue holds 4 waiting per
client. A public user rolling at the speed the UI invites may multiply the server's load several times over. Question
1 asks who the editor is for, but the plan does not tie the answer to load.

**Fix.** Ship phases 2b onwards behind a setting (on for the owner and test deploy) until `songs.make_ms` per edited
request is measured on the live server. Record edited requests apart in the song log.

### m6. Phases 5 and 6 "wait for use to show demand", but nothing measures use

If question 2 is answered no (no `edited` event), there is no signal but the owner's own use.

**Fix.** Name the signal: an `edited` event by kind, if allowed, or the owner's word. Also take the cheap half of
phase 5 out of the gated set. Phase 2a already adds `SongOverrides.Form` (the pinned form), so "repeat or drop an
appearance" with a given form is small once it exists, and it is the "top" of "top to bottom". Only the
"streams keyed by role" half changes every song and should wait.

### m7. Several needed pieces appear in the plan's text but in no phase row

- the phone layout (parts list with dice, pin, mute, solo; `PhoneTest`)
- the change list's undo cache
- the "Words" glossary as UI text
- the README's "The page" section (it documents Composition, Parts, Genres and Sharing, and will need the editor and
  `&edits=`)
- the admin describe endpoint accepting edits, so that the owner can read an edited song's `SongDescription`

CLI parity is not needed: the CLI takes only a seed and a genre (`Rmg/SongBatch.cs:38`, no `SongOverrides` beyond
`Genre`), so an `--edits` option would be new scope. Say so in "Left out".

**Fix.** Put each in a phase row. Phones and README go with the phase whose page they describe, and admin describe
goes with 2a.

### m8. The owner questions miss the decisions only the owner can make, and ask two the plan can answer

- **Answerable by the plan.** Q3 ("an edit to the chorus is to every chorus") follows from the engine making a
  section once (`generateSection` cached by id), and Q4 (melody sung again) follows from "kept to the pitch would need
  a reharmoniser". Keep both as confirmations ("we will ...; say if not") rather than open questions.
- **Missing questions.**
  - **Priority.** Where does the editor rank against ROADMAP's P1, the rules on other corpora and listening rounds,
    which the last 60 commits are almost all about? Phases 1-3 are 25-35 steps.
  - **Drift.** After M5's fix, is "the kept MIDI plays, the remake may differ" acceptable for edited songs across
    deploys?
  - **Panels.** May the Composition and Parts rows move into the editor's Song inspector, or must the panels stay as
    the primary place (M4)?
  - **Devices per section.** Is on or off for one section required for "every aspect" (M2), or may it wait?
  - **Given chords.** Is a section's progression, picked from named ones or by degrees, wanted in phase 3 (M1)?

**Fix.** Add these five, and reword Q3 and Q4 as confirmations.

## Nitpicks

### n1. Q7 contradicts the plan's own "Words"

"Words" already decides "take (not stream, salt or seed)" and the dice icon, while Q7 asks "Roll, New take,
Regenerate, Shuffle?".

**Fix.** Ask only for the button's verb, with "take" kept as the noun.

### n2. "Order 1-2-3-4 is firm" is stated without the reason for the order

**Fix.** Give the reason (each phase's engine work is the next one's base), so a later loop can weigh M3's reorder
against it.

## What is right

- **The two-kind edit model.**
  - Given values are made as `SongOverrides` makes them, drawing and then replacing, and takes are derived only where
    one is given. This makes every editor step a 0-of-256 change, which is the only way a feature this large can ride
    beside weekly generator work (`CorpusFingerprintTest`).
  - Rejecting note patches and frozen tracks is right for this engine (doublings, the twin and the hook intro read
    state), and the plan says why.
- **Completeness as a rule test.** A stream without a concern, or a decision outside `Decide`, fails the build. This
  turns the weekly cost into a visible, small, per-device cost rather than silent rot.
- **Orphans kept, never dropped or failing.** This is the right answer to section ids renumbering, and pinning the
  form at the first edit below the song is the cheapest way to make addresses stable.
- **One request, one make, notes from the MIDI.** "What is drawn is what is heard", and the JSON stays small.
- **A mode in place, the song playing, resuming at the same bar.** This is what makes rolling feel like listening.
  The bar-accurate resume is a standalone improvement worth having even without the editor.
- **Phase 1 first.** A read-only view that needs none of the edit machinery, and one that exposes view data
  (`SongMap`, the state) the later phases render from.
- **Leaving out partial regeneration, multi-song projects and audio editing.** Correct, with reasons.
- **Owner questions 1, 2, 5, 6 and 8.** Each is genuinely the owner's: audience, analytics, changing songs on purpose,
  note editing, phones.
