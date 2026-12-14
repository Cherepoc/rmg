# Critique 2: principles and overengineering

Lens: the project's principles (`CLAUDE.md`) and overengineering. I reviewed `plan.md` (version 2) against
`01-facts-engine.md` and `01-facts-page.md`, opened the `r2-*.md` files only to check what they were cited for, and
read the code at `fe19afbe` where a claim needed it. Nothing was built or run. `C/` = `Rmg.Core/Composition/`.

| Blocker | Major | Minor | Nitpick |
|---|---|---|---|
| 0 | 5 | 12 | 4 |

---

## Blockers

None found. Two of the majors below (M4, M5) break a principle, but only in a detail of the cited design that one line
of text fixes. The plan's own statement of each is compliant or ambiguous, so neither stops the plan from working.

---

## Major

### M1. The pin at "the first edit of any kind" pins more, earlier and more silently than any edit needs

**Evidence.**
- Plan model 2: "The song's shape is pinned at the first edit of any kind... given back as new `SongOverrides.Form`
  and `Passes`... the length target is then read nowhere."
- `r2-givens.md:119-123`: under the pin, a change of experimental, a facet, the genre or the mood keeps the
  arrangement. "A form the genre's pool leaves out stays given, marked 'outside the genre'."
- CLAUDE.md, "Drawn or given": "A value the song draws... follows the generator's taste; a value supplied in its place
  (`SongOverrides`) is used as given." CLAUDE.md, conventionality: "A genre's pool keeps to the options it names."
- What each edit actually reaches:
  - **The form** is drawn before any section exists (`C/SongDecisions.cs:260`), from the length, tempo and meter.
    No take, and no section edit, can move it. Only a song-level change re-lays it.
  - **The passes** are re-leaned over every section by one `NearestLean`. That lean reads each section's deceptive
    cadence and pattern duration (`C/SongDecisions.cs:393-405`), so a harmony or shape take on one section can change
    another section's passes. This coupling is real, but it acts on the passes only.
  - **Fills** do not need the form pinned. The take's place is `{Section, Times, Offset}` (`r2-rolls.md:203`), which
    is an appearance key, not an appearance index.
  - **Section edits** already survive a new form, because they are addressed by role and ordinal (plan model 3).

**Problem.**
- After the first take, a song-level control no longer means what it says. Two users with the same seed, settings and
  takes get different forms, depending on whether the tempo was set before or after the first roll.
- A genre picked after the first take plays a form the genre never draws, although nobody gave that form.
- The pin's machinery is about a phase in size:
  - two new overrides
  - the deceptive-cadence rule (`drawn = n - 1`, or the cadence dropped and reported)
  - the length re-lean under the pin
  - "Let the song choose its form"
  - the orphaned-pin case
  - the guard in `settingsChanged`
  - a pin that `canonical` must keep
- `r2-givens` owner question 1 ("pin at any edit, or only at a section edit?") was dropped from the plan's owner
  questions, so the plan decided it alone.

**Fix.**
- At the first **section** edit (a take or a set value), pin only what that edit can move: each section's
  **passes**.
- Leave the form drawn. When a song-level change would re-lay the form while section edits exist, the guard that
  `r2-page` already plans for length ("scope M4") asks whether to keep the form. Only "yes" gives `Form`, and the
  form chip then shows it as given.
- Restore owner question 1.

This keeps rule 3 ("the map stays") for every section edit, drops the hidden form given, and leaves song controls
meaning what they say.

### M2. The given-value table over all 152 trace points, and its upkeep, are out of proportion

**Evidence.**
- Plan, "Keeping it complete": "a table of the 152 trace points, each givable or not with its reason, checked by a
  test."
- `r2-givens.md:320-331`: each row holds a scope, givability or a reason, a domain (`Options(song, address)`), a kind
  and a played-as point. A reflection test checks it.
- Phase 3 makes 13 decisions givable, plus about 25 device bools (`r2-givens.md:443-477`).
- Churn: in the last two months `TracePoints` grew from 102 to 152 constants. `TracePoints.cs` was touched by 64
  commits. (`git show c33f8b93:…TracePoints.cs`; c33f8b93 is the last commit before 13 October.)
- The page is to take its labels and help from "the trace points' descriptions" (plan, "Keeping it complete"). Those
  descriptions are XML `<summary>` comments, not runtime strings. The point's value is a developer name such as
  `"LineScale"` (`C/TracePoints.cs:24`). So the table would also need user-facing labels: about 150 more strings to
  write and keep.

**Problem.**
- Most of the rows are "not givable: <reason>" text for points nobody will set. Some are not decisions at all
  (`SongStage`).
- Each device the generator gains (about six points a week) costs a hand-written row.
- CLAUDE.md, generalization: "a drawn or derived value over a fixed table".

**Fix.**
- **Givability is where `Decide` is called.** The registry has rows only for givable decisions, each with its domain,
  its kind and its label. That is about 40 rows by the end of phase 3.
- **A non-givable decision is shown read-only,** with the reason derived from its stream's concern ("rolled with the
  chorus's drums"), not a reason written for each row.
- **The completeness test** asserts only that every point recorded at section scope or deeper either goes through
  `Decide` or sits in one plain set of "not givable", with no reasons.
- Drop the plan's claim that labels come from the trace points' descriptions, or budget the strings.

### M3. Take 0 is both the "keep" idiom and forbidden

**Evidence.**
- Plan model 1: "'roll the chorus but keep its melody' is the chorus's take with the melody's take 0 given."
- Plan, API: "canonical (sorted, no take 0, no duplicates)."
- `r2-rolls.md:283-284`: "`Check` accepts take 0 only where a broader entry covers it."
- `r2-page.md:407-414`: canonical "drops take 0", and the server's `Check` "rejects take 0 ... (400)".

**Problem.** Built as the API line reads, the only way to keep a part under a broader roll is a 400. The plan's "no
lock as a third kind" then has no lock at all.

**Fix.** One rule, stated once in the plan:
- canonical drops a take 0 that no broader entry covers;
- `Check` rejects only those, with a 400;
- a covered take 0 is kept and is part of the song's name.

### M4. The canonical list drops a set value equal to the drawn one (the "drawn or given" rule)

**Evidence.**
- `r2-page.md:412-413`: canonical "drops a given value equal to the drawn one, unless it is a pin". The plan adopts
  "canonical" without restating this.
- CLAUDE.md: "a value supplied in its place... is used as given."

**Problem.**
- Setting the chorus's energy to the value it already has is a meaningful act: keep this while I change other things.
  Dropping that edit turns the value back into a draw. After the next harmony roll, genre change or version, it moves,
  and nothing tells the user it was dropped.
- It also means the page can never send the round trip that the plan's first rule tests.

**Fix.** Keep every set value until the user reverts it. Drop only take 0 (M3) and exact duplicates.

### M5. Takes find a stream's part by track number

**Evidence.**
- `r2-rolls.md:200`, point 3: `Track` → `Role` "by the static role of the track (`SongTracks`' constant track
  numbers, drums by `DrumGroups`)". The constants are at `C/SongTracks.cs:15-23`.
- The carrier is `SongStreams(seed, takes, roleOfTrack)`, made "at the top of `SongDecisions.Draw`", which is before
  `SongTracks.Create` (`:203`).
- CLAUDE.md: "Ask a track's role (`TrackRole`), never its number."

**Problem.** A number-to-role table is asking the number. It breaks silently the day the track numbering changes, and
any test that checks the mapping only re-checks the same table.

**Fix.**
- Make the role map once the tracks exist. `TrackRoles.TrackOf` and the definitions already give it.
- Streams drawn before `SongTracks.Create` are song-level and take no track place, so they need no role.
- Drums take `Role = Drum` from their definitions, not from `DrumGroups` numbers.
- The plan's own wording ("the role of the track that is its place") is right. Make `r2`'s mechanism match it.

---

## Minor

### m1. Seven concerns where four, plus All and Song, would do

**Evidence.**
- `r2-rolls.md:266`: Shape is "offered only inside 'the whole section' in phase 2". But plan phase 2b offers rolling
  a section's "harmony, drums or shape".
- The plan's list of concerns has no "Song" concern, although about 100 song streams are tagged Song in
  `r2-rolls.md:236`.
- Fills is its own concern, apart from Drums.

**Fix.**
- Fold Shape into All for phase 2, and add it back if "another shape" is asked for.
- Fold section fills into Drums: "other drums here" naturally includes their fills. The per-fill take (point 6) needs
  only an address, not a concern.
- Name Song in the plan, or derive it (m2).

### m2. Tag the placed streams only

**Evidence.**
- Plan model 4: each of the 75 section streams and 158 song streams carries a concern, and rule tests fail without
  one.
- Churn in the same two months: song streams went from 107 to 158 and section streams from 65 to 76.

**Fix.**
- A song stream with no section, appearance or track place is Song by its place kind, and needs no tag.
- Tag only the placed members: every section stream, and the section- or appearance-keyed song streams.
- The rule test still fails on a placed member with no tag, so nothing is silent.
- This roughly halves the table and its upkeep.

### m3. Precedence ranks the concern before the address

**Evidence.**
- `r2-rolls.md:188-189`: "first by concern (a named concern over `All`), then by place."
- CLAUDE.md: "A choice is its deepest layer's."

**Problem.** A song-wide `(Harmony, {})` take beats `(All, {Chorus})` in the chorus's harmony, so the user who rolls
"the whole chorus" keeps the song's harmony take there. It is defensible, but it is the opposite of address depth,
and the plan does not say it.

**Fix.** State the order in the plan, and prefer address depth first, so that a deeper address wins. "Keep its
melody" works either way, because that take 0 is deeper in both concern and place.

### m4. The reach calibration's cause attribution is machinery with no knob

**Evidence.**
- Plan: "by cause (the 13 couplings)".
- `r2-givens.md:178-190`: "register only / follows / coupled / unexplained", a couplings table kept as data, and
  "unexplained under 5%".

**Problem.**
- CLAUDE.md says to measure "and tune it against the numbers", but nothing here is tuned. The rules (takes change
  only their seeds; under the pin the map stays) already guard the mechanism.
- "Unexplained under 5%" is a rule wearing a calibration's bound.

**Fix.**
- Keep a plain explicit report: cells changed outside the target, per edit kind, edit on and off on the same 64 songs,
  listing the songs.
- Add the cause split only if a number surprises.

### m5. The trace's cost is asserted, not measured

**Evidence.**
- Plan, API: "with `explains` off, which costs little (`StateTrace.cs:116-119`)".
- Those lines say only that `explains` makes generation "several times slower"; they say nothing of the cost with it
  off.
- `r2-givens.md:317-319` and `:481` call it a guess, to be measured "before phase 1 relies on it".
- CLAUDE.md: "Measure."

**Fix.** Keep r2's step: time 64 songs with the trace on and off before phase 1, and write the number in the plan.

### m6. `Decide` ties applying an edit to the trace

**Evidence.** `r2-givens.md:300-304`: `Decide` "records the trace entry ... marks the edit as consumed"; orphans are
"the edits left unconsumed". But:
- `StateTrace.Start` throws if a trace already runs (`StateTrace.cs:122-123`);
- the plain `.mid` answer and `refreshDownload` run without the view.

**Fix.**
- An `Edits` object on `SongDecisions` applies the values and counts what was consumed, whether or not a trace runs.
- The trace only records what happened.
- This is "state decides" with the trace kept an observer.

### m7. The download path drops edits silently

**Evidence.**
- `01-facts-page.md:52-54`: a mix change re-requests the `.mid` (`refreshDownload`) through a whole generate.
- Plan, API: "The plain `.mid` answer is unchanged." Plan, versions: "Download is the durable result."
- The plan never says the download request carries the edits, or where its orphans go.

**Fix.**
- `refreshDownload` sends `songEdits`.
- The `.mid` answer gains an orphan count header. Or simpler: the download is cut from the JSON answer's base64 MIDI
  and re-requested only after a mix change.
- Add a page test: a mix change on an edited song downloads the edited song.

### m8. Two instruments for one part

**Evidence.**
- Plan phase 3b: "the instrument as a decision (the mixer's then greys the section rows)".
- Plan: "`settings` is the one source of truth."
- `r2-givens.md:255-258`, owner question 3 ("retire the mixer's?"), which the plan's question list dropped.

**Fix.** Either the song-level part instrument stays the mixer's (`settings`) and only a section's instrument is an
edit, or the owner decides to retire one. Restore the question.

### m9. Phase 2b's page carries features of uncertain worth

**Evidence.** Phase 2b packs into 6-8 steps:
- dice and take steppers
- Original, and hear the original
- loop a section (`01-facts-page.md:137`: no loop exists)
- the four-class diff
- the change list, undo and the link
- part export
- the identity hash and `isCounted`
- phones

**Fix.**
- **A 2b core:** dice, Original and steppers, the change list and undo, the link and identity, and a two-class diff
  (the target, and anything else changed, with its summary line).
- **After use:** loop, hear-original, part export (a DAW trims a part in one action, as `r2-page` itself argues for
  ranges), the "with it" and "register" classes, and phone editing.
- **The same rule for phases 3b and 3c:** as phase 4 "waits for use", let 3b and 3c wait on how 3a is used.
  Together they are about 11-15 steps.

### m10. The `CLAUDE.md` line is understated and unnecessary

**Evidence.**
- Plan: "The weekly upkeep this costs is a line in `CLAUDE.md`: a new stream gets a concern, and a new trace point
  gets its row."
- Measured over the last two months: about 6 trace points and 7 streams a week, so about 13 rows a week.
- Both are already enforced by failing rule tests.

**Fix.**
- No `CLAUDE.md` line. The failing test's message names the table.
- With M2 and m2, the upkeep is a tag for each placed stream and a row for each givable decision.

### m11. The soloist's track does not resolve to a source

**Evidence.**
- Plan model 3: "parts made from another's line (the riff's twin, the solo part's, the hook intro) resolving to their
  source, so they have no dice of their own".
- `TrackRoles.Source` maps only the twin (`Rmg.Core/Songs/TrackRole.cs:50`).
- `r2-rolls.md:235` tags `SoloLines`, `SoloChords` and `SoloMotifs` as `Part(Solo)`, so the solo part does have dice.

**Fix.** Say which is meant. Either the solo track's row rolls its own solo-line streams (`Part(Solo)`), or it has no
dice. In neither case is there a `Source()`.

### m12. The view is a second product of the trace beside `SongDescription`

**Evidence.**
- `r2-givens.md:308-316`: `SongView.Of` "beside `SongDescriptions`, sharing its trace readers"; "`SongDescription`
  stays the admin's text".
- `SongDescription` already holds sections with bars, energy, chords, texture, parts and soloists
  (`01-facts-engine.md:258-261`).

**Fix.**
- Make one record. Extend `SongDescription` with the bar table, letters, fills and decisions, and serve it as the
  view.
- Render the admin text from the same record.
- That leaves one reader of the trace to keep, not two sharing helpers.

---

## Nitpicks

- **n1. "Never" in "a take can never equal any stream's or place's seed".** It is 2^-64 against `Seeds.Key` places,
  not never. Say "by construction against small places, with odds of 2^-64 against hashed keys", which is what the
  rule test checks.
- **n2. The collision recorder sits in `Seeds.Derive`.** It is a `[ThreadStatic]` check on the hottest function
  (`r2-rolls.md:61`). Record at the `Takes` and stream-creation points instead, which see every seed a stream or take
  makes.
- **n3. A nested take dropped "with undo".** The change summary should also name the dropped take. Otherwise the drop
  is visible only to someone who presses undo.
- **n4. What "Hear original" sets aside.** Say whether it sets the pin aside too. If the settings changed since, the
  original has another form, and resuming at "the same bar" needs the bar-table mapping to handle a missing
  appearance.

---

## Checks passed

- **State decides, `Realizer` realizes.** Both kinds of edit are state before the notes, there is no note patch, the
  fill take is a stage before the notes, and devices are given at their existing bools (`r2-givens.md:391-399`).
- **A choice is its deepest layer's.** A narrower take wins over a broader one, and a section's given wins over the
  song's drawn value. Givens of additive kinds are offsets and lowest-layer kinds are absolute (`r2-givens.md:262-279`;
  key, tempo and energy verified as additive or a factor).
- **Lean, don't decide.** No chance is multiplied or capped by hand. A device per section is given as its bool rather
  than as a genre chance patch, and the plan gives the right reason: a chance only leans (`r2-givens.md:393-396`).
  A length under the pin re-leans through the existing `NearestLean`.
- **Generalization.** The page names no device. The device list is decision data, and labels for choices come from
  `GenreChoiceDescriptions`. (For trace points, see M2.)
- **Conventionality.** A set value outside the genre's pool is allowed and marked. This matches the song-level
  precedent `overrides.Meter ?? Meter.Draw(...)` (`C/SongDecisions.cs:241`, verified). Only the pin's unasked form
  given is at odds with it (M1).
- **A decision reads what it is about.** Couplings are named and measured, not hidden. The hook intro and the riff's
  twin follow their sources (`TrackRole.Source`, verified). Section devices reach every track.
- **Streams.**
  - Takes go through a 64-bit `TakeDomain` and a `Seeds.Key` entry key, with take numbers as `long` and nothing cut to
    `int`.
  - With no takes every seed is bit-identical, and every step changes 0 of 256 songs.
  - No phase-2 roll needs a stream split. Where one would (a section's energy, which shares `Dynamics`), the plan
    gives the value instead of rolling it.
  - Bar letters derive per track and letter (`C/PatternGenerator.cs:72-76`, verified).
- **Songs change on purpose.** The only changes to every song (streams keyed by role, the energy split) are owner
  questions, not steps.
- **Drawn or given.** A set value is drawn all the same and then replaced, as `SongOverrides` does. The pin is visible
  as a chip (`r2-givens`). (For dropped equal givens, see M4.)
- **No silent defaults.**
  - An orphan is returned with its reason, and only a malformed request fails.
  - Decision names are never reused.
  - Nothing is carried to the next song.
  - A version change is said.
  - (Exceptions: m7 and M4.)
- **Measure.**
  - Rules (round trip, used as given, a take's own seeds, disjoint seeds, the map stays, orphans, determinism) are
    kept apart from the reach calibration.
  - The calibration runs on 64 songs, edit on and off on the same songs, with the target in a report and a wide bound
    in the test.
  - The swap at the bar line waits for a measurement.
- **The page is tested in a browser.** 10-15 page tests are listed, with canvas views clicked by computed coordinates
  and `PhoneTest`'s overflow checks kept.
