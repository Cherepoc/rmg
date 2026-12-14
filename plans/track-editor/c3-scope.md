# Critique 3: scope and phasing (plan v3)

Lens: does v3 deliver the owner's request, are the phases the right cuts, are the sizes plausible, what is missing
to build it, what risks are not named, the owner questions, and the upkeep as the generator changes weekly.

Read: `CLAUDE.md`, `plan.md` (v3), `00-process.md`, `log.md`, `01-facts-engine.md`, `01-facts-page.md`, ROADMAP
Priorities, `.claude/skills/implementation-loop/SKILL.md`, `README.md` (Web service), `deploy.sh:165-200`, `VERSION`,
`git log`. I opened `r2-givens.md` and `r3-engine.md` §7-8 and `r3-page.md` (scope M5) only to check claims the plan
cites.

Counts: blocker 0, major 5, minor 12, nitpick 5.

## Blockers

None found. The plan can be built as written, phase by phase. Every phase keeps the corpus (0 of 256), so it never
disturbs the measuring the project depends on.

## Major

### M1. The first two phases have no edit. The owner's example arrives only after 18-25 steps.

**Evidence.** Phases 1a (5-7) and 1b (4-6) only show the song. The owner's own example ("seed rerolls for patterns")
comes in 2a. The 1a-2a total of 18-25 steps is what the plan itself calls "the smallest editor worth having"
(plan.md:296). So the request's core interaction, rolling a part and hearing it, is first used about ten steps in.
By then the lanes, the canvas glyphs, the detail view, the ARIA grid and the cache are already built around it,
untried.

The roll does not need the note views. The plan's own phone layout (plan.md:219-220) is a section lane with each
part listed beside its dice. On desktop that is the section × part grid without its glyphs.

**Fix.** Reorder into thinner slices, so the interaction comes first and the views thicken around it:
- **1a (about 4-5 steps):** the JSON answer, `SongViews` with the form and bar table only, the full-width mode, the
  section lane and a plain cell per part, and the playhead and seek.
- **2a-core:** the roll, end to end (M2).
- **Then** the glyphs, the detail view, the keyboard grid, the cache and part export, as 1b.

This keeps every phase a vertical slice. It lets the owner try the dice on the test site at about step 10, not 20.

### M2. Phase 2a, at 9-12 steps, is too big for one slice.

**Evidence.** 2a holds three different kinds of work:
- **The engine's takes:** `TakeDomain`, the section stream points, the letter point and the carrier.
- **The edited song's identity across the page:** the request builder on all 12 paths, `IS_SONG`, the name hash,
  the link and `v=`, history entries and `isCounted`. `r3-page` scope M5 lists the 12 paths.
- **The UI's whole apparatus:** dice, steppers, Original, Hear unedited, badges, the what-changed diff, the change
  list and undo.

`r3-page` had put undo, the change list, the cache use and the diff in 2b (`r3-page.md:64, 90, 126`). v3 moved them
into 2a without resizing it.

Under the loop, a step that fails review twice is postponed (SKILL.md, intro). A postponed step inside 2a leaves a
half-built identity on master: an edited song whose download, link or rating is the unedited song's. That is the
failure the request builder exists to prevent.

**Fix.** Cut 2a in two, each shippable:
- **2a, a take end to end (6-7 steps).** The takes in the engine for the Part concern and the letter. The builder on
  every path. The identity: link, history, name hash and `isCounted`. Dice, stepper, Original and undo.
- **2a′, seeing the take (3-5 steps).** Badges, the what-changed diff, the change list and Hear unedited.

Then the identity work can never ship half done, and the owner's example is heard after 2a.

### M3. Nothing checks that the UI is "good, usable and intuitive", which the request asks for.

**Evidence.**
- **The request:** "good usable and intuitive UI".
- **The tests:** the plan's about 15 page tests check function only (plan.md:269-277): drawn, sends its edit,
  undo, link.
- **The loop:** the implementation loop reviews each step for principles, overengineering and musicality (SKILL.md
  step 2). It has no check that a person can use the page. CLAUDE.md keeps Chrome "for looking at the page".
- **The critiques:** the c-user critiques walked the plan's words, not a built page.

So no phase has an acceptance criterion for usability, and no point where the owner tries it.

**Fix.** End each user-facing phase (1a, 2a, 2a′, 2b, 3a) with a gate, as the listening rounds already work:
- deploy to the test site;
- the owner tries a short list of named tasks, such as `00-process.md`'s "reroll the drums of the verse only",
  "change the bridge's chords" and "share the result";
- the answers are recorded in `ROADMAP.md` before the next phase starts.

This costs one owner session a phase, not steps.

### M4. Edited songs do not survive a deploy that changes songs, and no question asks the owner whether that is acceptable.

**Evidence.**
- **How long an edit lasts.** "Set values survive versions; takes become other draws, as seeds do" (plan.md:117).
  Nothing is kept server-side, and the durable form is the MIDI "as you hear it", which cannot be edited again.
- **How often songs change.** Often: since 13 November, commits report songs changed on at least seven days. Many
  "0 of 256" commits still change presets' songs (77c85b5f: "0 of 256 songs changed (7 of 463 others)"), and the
  fingerprint covers those (`Rmg/Program.cs:23`). Listening rounds deploy to the test site about weekly ("Round 33
  deployed", 15b0aded).

So a user's rolled song, the editor's whole product, plays differently within days, with a notice but no way back.
For a plain generator that is acceptable. For an editor, where the user puts work in, it is the main thing the
owner would want to decide, and none of the nine questions asks it.

**Fix.** Add an owner question with the options costed:
- (a) Accept it: the file is the durable result, as planned.
- (b) Keep the previous build serving old versions' edited links. This is a second process at deploy, about 2-3
  steps plus deploy.sh work.
- (c) Write the takes' resolved values as set values on save, so more of the edit survives, since set values do.

Which one changes how 2a's "Share" is worded.

### M5. Edited songs reach states the corpus never plays, and no rule test runs on them.

**Evidence.**
- **The rules run on drawn songs.** CLAUDE.md's rules ("every note in its chord's scale" and the rest) are asserted
  over `TestCorpus` songs, which are all drawn. ROADMAP Priority 1 is a running list of rule failures found
  only by playing other seeds (*Older rule failures*, traced on most days since October).
- **Edits make new states.** A set value puts a song where no draw goes: a device on where the song's gate is off
  (`r3-engine.md` §8), a section's meter, tempo or key offset given out of its usual pairing, a part playing that the
  form left out. Rolls, by contrast, are only other draws.
- **The plan's tests don't cover it.** They check round trip, used-as-given, the take's locality, the shape, orphans
  and determinism (plan.md:250-262). Round trip sets the drawn values back, so it never leaves the drawn states.
  None runs the musical rules over edited songs.

So weekly generator changes can break edited songs, with wrong notes or a 500, and nobody sees it. This is the
largest upkeep cost of the editor, and the plan does not name it.

**Fix.**
- Add a corpus of edited songs: `TestCorpus` with random edits a song, drawn from a stream of its own, over 64
  songs, with sets weighted to the gate-crossing ones.
- Run the rule tests on it at the day's offset, as `test.sh` runs the others.
- Record its failures under *Older rule failures* like the rest.
- Count its cost in the test-time estimate (plan.md:267), and add a line in CLAUDE.md's Measure paragraph: the rules
  hold under edits.

This lands with 3a, the first set values.

## Minor

### m1. The completeness rule does not cover new section devices, which arrive weekly.

**Evidence.**
- **What 3c covers.** 3c makes "the 20 section devices" settable (plan.md:143, 292), which are the options named
  `"sections"` (`r2-givens.md:382-384`). `r2-givens.md:463` says "about 25 in all".
- **What arrives.** The log adds devices drawn per section almost weekly: 47bdd064 (the strum drawn per section),
  854cc998 (a section's course turning its drums' feel), 71350bce (walk-up). `GenreChoiceDescriptions.cs` changed
  26 times since 1 November.
- **What the rules catch.** The CLAUDE.md line (plan.md:243-244) covers only a value "made settable". A new device
  that never calls `Decide` is just missing from the inspector, and no test fails.

**Fix.**
- Add a rule test: every `Devices` choice drawn at section scope has a `Decision`.
- Widen the CLAUDE.md line to say so.
- State the cost per new device in the plan: a `Decide` call, a label, and its override reasons. About S, and part
  of the device's own step.

### m2. Phase 1a is undersized, and carries a refactor it does not need.

**Evidence.** 1a's 5-7 steps hold:
- the JSON answer, and moving the page harness off `X-Song-*` (`r3-page.md:482-483`);
- `SongViews`;
- compression;
- the full-width mode, with the transport and live region moved;
- the overview and lanes;
- per-cell note glyphs from spessasynth (whose usability for this is under "Not verified", `01-facts-page.md`);
- the playhead, seek, and resume at the same bar using two bar tables;
- the ARIA grid with its roving tabindex.

Each is a step or more. "`SongDescription` is rebuilt on the same reader" (plan.md:137) is a refactor of the admin
path that the map does not need.

**Fix.**
- Size 1a at 7-10, or thin it as M1 proposes.
- Drop the `SongDescription` rebuild from 1a. Do it as its own 0-song refactor whenever convenient, or not at all.

### m3. The total is probably low, and its arithmetic is off by one.

**Evidence.** The rows sum to 52-71, not 52-70. 1a is under-counted (m2). Phase 5's 4-6 steps cover:
- a note-editing UI: add, move and delete on a piano roll and a drum grid, snapping and undo;
- a patch stage;
- note addressing and orphaning.

That is closer to 6-10. 3c covers 20-25 devices, each with its override reasons, in 5-7 steps, about four devices
a step.

**Fix.** State 60-80. Ask Q1 against that range, since the ranking against P1 depends on it.

### m4. Phase 5 is framed as optional but without its workflow consequence.

**Evidence.** The framing (plan.md:294) is right that it breaks "state decides" and that it is orphaned when its
bar's pattern or chords change. It does not say what the user meets:
- note edits must come last;
- any later roll or set above them, or any deploy that changes songs (M4), drops them;
- a note-edited song is the most fragile kind, so its "for good" form is in practice only the file.

`00-process.md:4-5` puts "a bar's notes" in the request's "bottom". So the owner should decide with that in view.

**Fix.**
- Add these consequences to Q6.
- Name "Download part" plus a DAW as the alternative already delivered in 1b.

### m5. "Test only" has no mechanism.

**Evidence.**
- **The question.** Q1 asks whether phases go live or only to the test site.
- **The problem.** Test and live deploy the same commit (`deploy.sh`). Generator work keeps deploying, so a
  half-built editor on master reaches live with the next live deploy.
- **The precedent.** Listening mode is gated by a server flag, `RMG_LISTENING` (`deploy.sh:58, 492`).

**Fix.** Add a server flag, such as `RMG_EDITOR`, that hides "Map" and refuses `edits`, set by the deploy's
environment, in 1a. Q1's "live" then becomes a config change, not a code freeze.

### m6. The deploy and API changes 2a needs are not listed in any phase.

**Evidence.**
- **The version tag.** It needs the deploy to stamp the fingerprint into the build and `/api/version` to return it
  (plan.md:113-115). `/api/version` today returns the number and the commit (`SongEndpoints.cs:33`). Neither change
  is in 2a's contents.
- **The local dev server** has no deploy, so it has no fingerprint, and the plan does not say what it sends.

**Fix.**
- List "the fingerprint stamped and served" in 2a, with a 0-song step.
- Say what a dev build sends, such as "dev", which never warns.

### m7. README and in-page help are not planned.

**Evidence.** README documents:
- `POST /api/songs/generate` as returning a `.mid`, its body's fields and its `X-Song-*` headers;
- `/api/version`;
- the page's behaviour (README.md:82-157).

1a changes the answer, 2a adds `edits` and `madeOn`, and 2a changes `/api/version`. For help, the plan gives each
`Decision` a label and help line (plan.md:140-144). Nothing explains the map's own vocabulary: dice, take, Original,
the `⚄3` and `●` badges, "chosen by the song / set by you", faint and dotted outlines.

**Fix.**
- Each phase updates README's Web service and page sections in its own step.
- 2a′ adds a small legend or first-open hint for the badges and outlines, with a page test that it shows.

### m8. The song level of the map is unclear: what does the corner's inspector show?

**Evidence.**
- **What the plan says.** The song is a selection level (the grid's corner, plan.md:162). The chips are the page's
  settings, and "the Composition and Parts panels stay" (plan.md:153-154).
- **What it leaves open.** What the inspector lists when the song is selected. It could be the Composition panel's
  rows again, which makes two UIs for one value, or a pointer to the panels below a 550-px map, which means scrolling
  away from the map. Nor does it say whether the genre chip opens the genre editor, the only way to change the 189
  song-wide choices.

"Every aspect, top to bottom" starts at this level.

**Fix.** Decide it in the plan. The corner's inspector reuses the Composition panel's rows as one component, and
the genre chip opens the genre editor. Add a page test that a value changed from the inspector shows in the panel.

### m9. What can be set, what only rolled, and what neither: the plan should list it.

**Evidence.**
- **The headline.** "Every decision the engine names" (plan.md:16).
- **What can be set:** about 35 section values and devices, plus solos, plus the form.
- **What can only be rolled:** a fill, a groove, a part's rhythm and feel in a section, and the "about 230 call
  sites" of per-section genre choices (plan.md:299). Some of these are what a user means by "aspect", such as "no
  fill out" (`r3-page.md:392`).
- **What neither:** "this chorus only" (left out).

The owner reads the headline as a promise.

**Fix.** Add a short table to "What it is" with three columns: settable, rollable only, neither. Ask the owner to
accept it in place of the headline.

### m10. The ROADMAP entry and what becomes of `plans/` are not specified.

**Evidence.**
- **The handoff.** `00-process.md:93-94` says the plan goes into ROADMAP under *Open work* once accepted. The loop
  removes ROADMAP lines step by step (SKILL.md step 7), and ROADMAP keeps "Decided, and kept", "Put off, with their
  reasons" and "Parked".
- **What v3 leaves open:**
  - which of its decisions go to "Decided, and kept": no lock, no automatic pin, couplings shown rather than
    pinned, nothing server-side;
  - which of its "Left out" go to "Parked";
  - the Priorities line (Q1's answer);
  - whether `plans/track-editor/` is committed or deleted.

**Fix.** Add a last section, "Into the roadmap":
- the phases as step-sized items under *Open work*;
- the decisions with their reasons under "Decided, and kept";
- the left-outs under "Parked";
- the Priorities line;
- `plans/` deleted once the entry is committed, its reasons kept in the entry.

### m11. No measurement step for the page's numbers.

**Evidence.**
- **The numbers asserted.** Latency of about 0.6 s p50 and 1.6 s p90 (plan.md:198), measured from the dev server's
  make times, not click to sound. The trace cost of ×1.02-1.03. The view of about 1,500 entries.
- **What the loop measures.** Its measure step (SKILL.md step 4) is about songs, and every editor step changes 0
  of them.

So no step measures what the editor changes: payload size, click-to-sound time, and the make time with edits (the
length lean's second harmony draw, plan.md:72-73).

**Fix.** Add an explicit report test in 1a: the JSON answer's size, compressed and not, and the make time with and
without the view, over 64 songs. Add a page-side timing in a page test with the generate answer delayed by a known
amount. Keep the targets in the report, as CLAUDE.md's calibrations do.

### m12. Q7, Q8 and Q9 are not the owner's to answer, or not part of this request.

**Evidence.**
- **Q7** (game developers, loop export). This is a new audience and feature, outside the request.
- **Q8** (form-change default). The plan already decides it, with reasons (`r3-shape`).
- **Q9** (a device set on under an off gate). CLAUDE.md answers it: a choice is its deepest layer's
  (`CreateLowestLayerWins`), and a supplied value is used as given. `r3-engine.md` §8 resolves it that way.

Asking the owner what the principles already settle dilutes the questions that matter.

**Fix.**
- Drop Q7 and park the loop export in ROADMAP's "Parked" with its 2-3-step cost.
- Drop Q8 and Q9, stating the decisions under "The model of an edit" with their principle.
- Add M4's question.
- Add m13's "stop points".

### m13. A question is missing: where the owner may stop.

**Evidence.** Q6 offers a stop only before phase 5. But 3a-4 are 22-30 steps of settable values and form, with a
cost the plan does not weigh against P1. Q1 asks a rank, not a stopping point.

**Fix.** Ask once: "after 2b (rolling everywhere), continue with set values (3a-3c) and form (4), or stop and judge
from use?" Pair it with M3's gate.

## Nitpicks

### n1. Q2 does not say what its answer changes.

**Fix.** List what each answer changes:
- **If owner-first:** phones (2b), the version notice, `isCounted` and the words table can wait.
- **If public:** they stay, and server capacity under rolling matters. Every roll is a whole song, and the queue
  holds 4 per client (`01-facts-page.md`, server limits).

### n2. Q3 and Q4 are both "is the edited song counted, and how". Merge them into one question with two parts.

### n3. The cache's placement.

The cache sits in 1b, but its consumers (undo, Hear unedited, the takes heard) come in 2a. Move it into 2a′ (M2),
or say 1b uses it for the download and the MP3 only.

### n4. The fingerprint samples 256 corpus songs plus the presets.

An edit-only path, such as a device on under an off gate, can change with no fingerprint change, so the version
notice cannot promise it. Word the notice as "may play differently", not "plays differently".

### n5. A synergy the plan does not mention.

3c's per-section device toggle with "Hear unedited" is the listening rounds' with/without comparison, in any song.
Q1 might weigh that the editor serves P1 listening.

## What is right

- **The vertical-slice principle,** with every phase shippable and the owner's example as an explicit slice (2a).
  Only the cut points and sizes need adjusting (M1, M2).
- **0 of 256 songs changed in every editor step.** This keeps the editor out of the generator's measuring entirely,
  and the plan says so.
- **The model is small.** There are two kinds of edit, set and take. There is no lock, no automatic pin and no note
  patch before the last stage. Couplings are shown, not pinned. This keeps the upkeep to a tag on each stream and a
  `Decision` on each settable value, both enforced by rule tests that fail.
- **Phase 5 is costed and left to the owner,** with its contradiction of "state decides" named. It is not built by
  default.
- **"Left out, and why"** is clear and keeps the scope honest: this-chorus-only, collaboration, audio, partial
  regeneration.
- **Edited songs withheld by `isCounted()` until the owner decides** is the right default for ratings and
  analytics. So are the map being off under `?listen=` and listening's requests carrying no edits.
- **The interplay with the page is mostly covered:** one request builder on every path with a throw on missing
  options (no silent defaults), the 12 paths inventoried, part export, and `PhoneTest`'s overflow kept.
- **The sizes went up from v2** and are stated per phase, with 1a-2a named as the smallest worthwhile editor. That
  is the right frame for Q1, once the range is corrected (m3).
- **The page-test cost (about 15 tests, about 6 s) and the suite cost (about 20 s)** are stated and small.
