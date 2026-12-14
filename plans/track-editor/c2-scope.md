# Critique 2: scope and phasing

Lens: does plan v2 deliver the owner's request, are its phases the right cuts and sizes, what is missing to build and
keep it. Read: `CLAUDE.md`, `plan.md` v2, `01-facts-engine.md`, `01-facts-page.md`, `00-process.md`, `log.md`, the
implementation-loop skill, `ROADMAP.md` Priorities, `README.md` (the page, the API, analytics), and the code where a
claim is cited below.

Count: blocker 0, major 5, minor 9, nitpick 3.

## Blockers

None found.

## Major

### M1. Phase 2 is cut across the layers, so the owner's own example arrives about 20 steps in and the take model is untried until then

**Evidence.** The request names one concrete thing: "seed rerolls for patterns". Phase 1 (5-7 steps) is read-only.
Phase 2a (6-8 steps) is engine only and gives the user nothing ("The user gets: —"). The first roll anyone can press
comes at the end of 2b, some 17-23 steps in. 2a builds all seven `Takes` points, every concern, the pin (`Form`,
`Passes`), addresses and orphans before any of it is clicked. 2a without 2b is a fine place to commit (every step
changes 0 songs), but it is not worth deploying and gives no feedback. If the take model turns out wrong in use (the
narrower take winning, takes dropped under a broader roll, what a "take" means to a user), all of 2a is redone.

**Fix.** Phase 2 as vertical slices, each one shippable:
- **2.1:** takes of a bar pattern and of a part in a section, end to end: `TakeDomain`, the inline point at
  `PatternGenerator.cs:75`, the `PitchedTracks` point, the edits in the request, the dice, the stepper, Original, undo,
  and the edit in the link. Check whether this slice needs the pin. It should not: a part's draws do not move a
  section's bars or the length lean. If so, the pin waits for the first edit that can move bars.
- **2.2:** section, harmony, drums and shape takes, with the pin and `SongStreams`.
- **2.3:** fills, the part across the song, the diff by class, hear original, loop a section, and part export.

Say in the plan that 1 + 2.1 is the smallest editor worth having (about 12-16 steps), and the place to stop and look at
use before going on. This also gives owner question 1 a concrete answer to rank.

### M2. Phase 1 is too big for 5-7 steps, and 2b is too big for 6-8; the total is nearer 55-70 steps than 39-53

**Evidence.** Phase 1 holds:
- the JSON answer;
- the view off the trace: bar table, chords, energy, plays and letters and fills per cell, and **the decisions at
  each address with their drawn and used values**, which nothing reads until 2b and 3a;
- compression;
- a host interface carved out of `app.js` (3,223 lines of module-level state, `01-facts-page` §1);
- the mode and a layout wider than today's (`.layout` max 1000 px, `main` 760 px, the side column absolutely
  positioned, against the plan's 1040 px with the inspector on the right);
- section, energy, chord and part lanes;
- the cell glyphs;
- a piano roll *and* a drum grid;
- notes parsed from the MIDI (unverified, `01-facts-page` "Not verified");
- the playhead;
- bar-table resume, which replaces the fraction resume at `app.js:580-596` that today's tests may assert;
- the phone layout and page tests.

That is ten or more loop steps, each with the page suite and a review.

2b holds the dice, the steppers, Original, hear original, **loop a section**, the diff by class, the change list,
undo and redo, the identity (link, history, name hash, `isCounted`), phones and part export. The player has no
looping at all today, and whether its seek is accurate enough to loop is unverified (`01-facts-page` "Not verified").
That is 9-12 steps, not 6-8.

**Fix.**
- Split phase 1:
  - **1a:** the JSON answer, the bar table, the section, energy and chord lanes, the playhead, bar resume and the
    wider layout.
  - **1b:** the part lanes, the cells and the detail view.
- Move "the decisions at each address" into the first phase that shows them.
- Size 1a at 4-6 steps and 1b at 5-7, and 2b (or the 2.x slices of M1) at 9-12.
- Give the total honestly, so that owner question 1 is answered against the real cost.

### M3. The help and labels come from a source that does not exist at runtime

**Evidence.** The plan says: "Its labels and help are the engine's (`GenreChoiceDescriptions`, the trace points'
descriptions)". `TracePoints` is `internal static class` (`Rmg.Core/Composition/TracePoints.cs:4`). Its descriptions
are `///` XML comments, which are not in the binary. They are written for the code: "a `SectionEnergyTrace`", "an
`(int Index, double Energy)`", "its own layers of it". Its names are identifiers such as `"LineScale"`. Only the devices
have runtime help (`GenreChoiceDescriptions`). The 13 givable values, the seven take concerns and the take words
("Original", "with it", "register") have none. The request asks for an "intuitive" UI, and the plan's own Words table
cannot be met from trace text.

**Fix.**
- Give each row of the 152-row given-value table a user label and a one-sentence help in the page's words.
- Give each concern a label and a one-sentence help as well.
- Test that every givable row and concern has both, as the completeness test does for the rows.
- Cost the work in 3a, and put the concerns' words in phase 2.
- Change the "Keeping it complete" sentence to say this.

### M4. The bottom of "top to bottom" is dropped on a reason that is partly wrong, and question 5 is asked so as to get a no

**Evidence.** The owner asked for "every aspect … from top to bottom", and `00-process.md` defines the bottom as "a
part's patterns, a bar's notes". The plan stops at a bar pattern. It says a note patch "fights the stages that read the
state" and "would be undone or contradicted". A patch applied as the *last* stage, after `Risers`
(`SongStages.All` #50), is undone by nothing. What it can do is contradict: a doubled line, the hook intro and the riff
twin are copies made before it. And it is orphaned whenever its bar's pattern or chords change. That is a real cost
with a known shape, not an impossibility. CLAUDE.md allows a stage after the notes that edits notes. Question 5 ("Is
editing single notes out for good?") gives the owner neither the option nor its cost.

**Fix.** Rewrite question 5 with the option costed:
- a final stage applying note patches addressed by (part, appearance, bar, `NoteKey` or position);
- orphaned through the plan's existing orphan path when the bar's pattern take or chords change;
- not carried to copies made earlier, which the inspector says;
- about 4-6 steps, as a phase 5 after phase 3.

Recommend it or not, but let the owner decide with the cost in view. Update the "Left out" reason to match.

### M5. Which answer the page asks for, and that every request carries the edits, is unsaid; the download, the durable result, can silently be the unedited song

**Evidence.** The JSON answer is "with `Accept: application/json`", and "the plain `.mid` answer is unchanged". Phase 1
promises "the remake resumes at the same bar", but the plan does not say whether the page always asks for JSON or only
in the map. Each answer has a cost:
- **Always:** `generate()` reads the headers (`app.js:1081-1120`), and so do the page harness (`SongPage.cs:161`, its
  `Answered` read in 8 places), `DoubledPartTest.cs:55,113` and `RiserTest.cs:49`. All of them move.
- **Only in the map:** bar resume and the bar table exist only there.

Separately, the edits live beside the settings (`songEdits`), not in them. `requestFor(seed, settings)`
(`song-settings.js:54-75`) is called by `generate`, by `refreshDownload` (`app.js:2817-2860`, which asks again for the
`.mid` after every mix change) and by the listening path. Unless every one of these adds the edits, the `.mid`
offered after a mix change, and the `.mp3` rendered from it, are the unedited song. The plan names Download as the
durable result.

**Fix.**
- Decide it in phase 1. The recommendation: the JSON answer always, with the old headers kept on it for one phase so
  that the harness moves in one step.
- Make the edits an argument of the one request builder, so that no path can leave them out.
- Add a page test: after an edit and a mix change, the downloaded MIDI equals the song being played.

## Minor

### m1. Drum patterns cannot be rolled drum by drum

**Evidence.** A part is addressed by `TrackRole`, and every drum track has the role `Drum`. So "roll the kick, keep the
hats" is not possible, though a drum's pattern is the most common "pattern" a user means. The bar letters are already
derived per track (`Derive(Derive(seed, track), letter)`, `PatternGenerator.cs:72-76`, `01-facts-engine` §3), so the
inline point can key a take by the drum track.

**Fix.** Address a drum bar pattern by (section, drum group, letter), with the group taken from the track's
`DrumGroups`. Keep the whole kit's section take as it is. Measure whether the drums' shared `SectionStream.Drums` draw
lets a group be rolled alone.

### m2. "Phase 4 waits for use", but use is not measured

**Evidence.** The plan withholds analytics from edited songs until the owner answers question 2. The event names are a
closed set, and a new one needs a server change (`01-facts-page` §9). So nothing will show whether the editor is used,
or which edits are, and phase 4's trigger can never fire on data.

**Fix.** Add one event in phase 1, `editor_opened`, and one in phase 2, `edited` with the edit's kind only and no
values. Both should be anonymous and outside ratings, whatever question 2 decides about rating. Or say that phase 4
waits for the owner's own word, not for use.

### m3. What the editor does to the existing page is not said

**Evidence.**
- **Two seek affordances.** The section marks under the seek bar (`showSections`, `app.js:2872`) and the map's ruler
  and section lane both seek, and only one should.
- **No room for the inspector.** The "So far" column sits absolutely to the right of `main` (`app.css:87-113`), where
  the inspector would go.
- **The panels behave differently under the pin.** Once the shape is pinned, a tempo given in the Composition panel
  keeps every bar, and a length re-leans the passes. Today's panels do neither, and they would not say so.

**Fix.**
- Say in phase 1a what happens to each: the marks hidden in map mode, "So far" folded while the map is open, and the
  wider layout.
- In the panels, mark the pinned behaviour with the same sentence the inspector uses ("the shape is kept").

### m4. The README, the API docs and listening mode are not in any phase

**Evidence.**
- **The README.** It documents the page (`README.md:134-156`) and the generate request (`:88-125`). The `edits` field,
  the JSON answer, the map and its link format would all be undocumented.
- **Listening mode.** It generates through the same path with `asksQuestion` (`app.js:1306`). The plan does not say
  whether the map opens there. An edit made during a question would change the song being judged.

**Fix.**
- Add a README line to the steps of phases 1, 2 and 3.
- Turn the map off under `?listen=`, or open it read-only there, with a page test.

### m5. The engine rules have no test-time budget

**Evidence.** Each of the new rules makes several songs per song it checks:
- **Round trip:** every value set back as edits.
- **A take changes only its own seeds:** one remake per (concern, address).
- **Disjoint seeds:** recording every derived seed.

The suite already runs at its memory cap (8 GB, `d291945b`), and the page tests are said to take 40 s against the
plan's "about 5 s" for 10-15 more. Measured from the code: each page test asks the server for songs, four at a time.

**Fix.**
- Give each rule its song count: 64 songs, one random address and concern per song for locality, and the round trip
  over 64.
- Keep the seed recorder test-only.
- Time the page tests after phase 1 and write the number beside the bound.

### m6. The upkeep line covers less than the weekly work adds

**Evidence.** The CLAUDE.md line proposed is "a new stream gets a concern, a new trace point gets its row". Both halves
are already enforced by tests. The weekly cost they miss:
- **New devices.** The log shows new devices almost weekly (`2b1204a3`, `fa8f9fd8`, `71350bce`). After phase 3c, a new
  device is switchable in a section only if its section bool goes through `Decide`, and no test says so.
- **Wrong concerns.** A stream with the wrong concern passes "has a concern".
- **The trace as API.** The view is a public API built from `internal` trace values. Retyping a trace point's `Value`
  changes the answer.

**Fix.**
- Extend the line: "a new device's section switch goes through `Decide`".
- Add a test that every device has a section row, and a test that every trace value the view reads serialises.
- Add one item to the implementation loop's step 5 review: "the editor's concern and row for what the step adds".

### m7. Questions 4 and 6 can be answered by the plan

**Evidence.**
- **Question 6** (does a part's roll keep its instrument): the plan's own rule answers it. "The narrower wins", and the
  instrument is its own decision (3b) and its own setting (the Parts panel). A roll of a part's draws keeps the
  instrument, which is the Parts panel's or 3b's, unless that is rolled itself.
- **Question 4:** the plan already decides that a section's energy "is set, not rolled", and the stream keyed by role
  is phase 4's, which "waits for use".

**Fix.**
- Answer 6 in the plan.
- Drop 4 until phase 4 is planned.

That leaves the owner four questions that are really theirs.

### m8. Questions that are missing

**Evidence and fix.** Three questions only the owner can answer:
- **"Track".** The owner wrote "every aspect of the track". The plan reads it as the song. In a DAW a track is one part,
  and if that is the meaning, a part's own view (its lane and detail view, its rolls and settings) would come first.
  One line confirms the reading.
- **Where each phase ships.** Does each phase go live as it lands, or stay on the test instance until phase 2 (or 2.1)
  is in? A read-only map on the live site is visible to the public before any editing exists.
- **The editor and listening.** Should the editor become the owner's listening tool? Phase 3c's device switch per
  section is a with-and-without on demand, which could change how rounds are built.

### m9. Server load from editing is not named

**Evidence.**
- **More songs per user.** Every roll, every "Hear original", and every mix change with its background `.mid`
  re-request (`refreshDownload`) makes a whole song (p50 0.3 s, p90 1.3 s on the dev database, `01-facts-engine` §7).
  An editing session makes a song every few seconds; a listener makes one every few minutes.
- **The queue.** It keeps 4 waiting per client and turns the rest away with 429 or 503 (`SongQueue`).
- **Unmeasured.** The live machine's cores are not measured anywhere in the plan.

**Fix.**
- Name the load as a risk.
- In 2.1, measure the songs made per minute of editing in a page test, and `songs.make_ms` under it.
- If the queue turns edits away, let the mix re-request skip while the map is open (the download being made when it
  is pressed).

## Nitpicks

### n1. Question 2 is three questions

**Evidence.** It asks who the editor is for, whether edited songs are rated and counted, and whether an `edited` event
may be sent.

**Fix.** Split it, so that each gets its own answer.

### n2. Phase 2a's "The user gets" reads "—"

**Fix.** Say "nothing visible: a commit point, not a release". This falls away under M1's slices.

### n3. Admin describe does not need to leave the edits out

**Evidence.** The generate path takes edits, so admin describe could take them too.

**Fix.** Pass the edits to `describe` instead of saying they are left out.

## What is right

- **"Every aspect" is defined as a checkable list.** It is every decision the engine names, each givable or listed
  as not with its reason, checked by a test against the 152 trace points. Completeness becomes a rule instead of a
  promise, and new decisions cannot slip past.
- **Two kinds of edit, both state.** A set value made exactly as `SongOverrides` makes it, with the draw kept, and a
  take with its own 64-bit domain. This fits CLAUDE.md's "drawn or given" and "streams", and keeps every step at 0
  of 256 songs changed. Upkeep is enforced by tests, not by memory.
- **The cut of phase 3 into 3a, 3b and 3c is right.** The values people change most (energy, passes, parts, key,
  tempo, time feel) come before chords and devices. The about 230 genre-choice sites per section are rightly
  left unplanned.
- **Phase 1 alone is worth shipping.** The song as a map with a playhead is new value for the public and for the
  owner's listening, and it is the foundation every later phase uses.
- **The versions are handled honestly.** "Say so, don't keep", with Download as the durable result, avoids a store
  of MIDI files that the weekly generator changes would make expensive.
- **Phones are kept to a parts list with dice.** This is the right scope for a 360 px page.
- **Single-note editing, collaboration and audio are left out with reasons.** Partial regeneration is left out too
  (M4 asks only that the note-editing reason be made accurate and the option costed).
- **Edits belong to the song, not the settings,** so nothing leaks into the next seed. `isCounted()` is the right
  switch, extending the existing `isNamed()` pattern.
