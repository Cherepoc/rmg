# Critique 8: scope and phasing (plan v8)

Lens: whether v8 delivers the request and the owner's answers; the phase order and each *Needs* entry; the sizes and
the smallest editor; phase 0's timing; phase P; what the owner asked for that is deferred; risks; the seven owner
questions; readiness for `ROADMAP.md`. Read: `CLAUDE.md`, `plan.md`, `interaction.md`, `00-process.md`, `log.md`,
`01-facts-*.md`, `ROADMAP.md` (Priorities, *Older rule failures*), the implementation-loop skill. I opened `r6-form.md`
and `r6-choices.md` only to check claims.

| Grade | Count |
|---|---|
| Blocker | 0 |
| Major | 4 |
| Minor | 9 |
| Nitpick | 5 |

## Checked and sound

- **The sums hold.** Low ends 3+7+4+13+6+5+6+11+3+5+6+6+10+1+2 = 88, high ends 117. Smallest editor (0, 1a, 1b, 2a, 2b,
  RF) 38-50; with 2d and 2f, 55-71.
- **Most Needs are real:** 1b←1a, 2a←0 (for (c), `r6-form` §5), 2a←1b (Selected), 2b←2a, 2d←2b, 2f←2d,RF (the
  one-appearance sets need the registry, the takes need `SongStreams`), 2e←2d (row-head and Chord changes/Who plays
  takes need the tags), 3a←RF,2f, 3b/3c←3a, 4←1b.
- **The owner's answers 1, 3, 4, 6 and 7** are each met by a phase: the flag (1a), ratings out (2a, D5), F6/F7 for
  takes across deploys, 2a and 2f for the form and one appearance, phase 0 for role keys. `r6-form` §5's condition
  for (a) ("pays only if D3 and F5 step 4 re-apply takes by key") is met by v8's D3 and F5.4.
- **The 49 `SectionOf` reads in 18 files** (2f) match the code (`grep` over `Rmg.Core`: 49 in 18 files).
- **Phase 0's window is open now.** Round 33's answers are recorded and the queue is empty (`fe19afbe`). The seven
  older failures still open were recorded as "each failing the same at ebb48969" (`ROADMAP.md` *Older rule failures*,
  12 December), so they stay reproducible in a worktree at that commit after phase 0.

## Major

### M1. The owner said "public", but no milestone reaches the public, and P's Needs contradicts the annex

**Evidence.**
- Owner answer 2: the public. The smallest editor (38-50) and its one-appearance extension (55-71) both stop on the
  test site. Neither includes P.
- The table makes P need 2e, which is the 10th phase in the order (about 63-81 steps in).
- `interaction.md` §10's P row, which binds and which the plan follows where they differ, says the opposite: "if it
  comes before 2e, phones get the song panel and §5's notice only".
- Q7 ("is the phones list enough for the public?") is marked "before P". But the phones list is built in 2e, which
  precedes P. Asked there, a "no" comes after the work it would have changed.

**Why it matters.** The build has no stated point at which the owner's public audience gets anything. The one fact that
decides when that point is, whether P needs 2e, is stated both ways.

**Fix.**
- Name the **smallest public editor**: the smallest editor + P, with §5's notice below 760 px. That is about 40-53
  steps, or 57-74 with 2d and 2f.
- Make P's Needs "the owner, RF (or 2f)", with 2e optional. Reword the §10 P row to match.
- Recast Q7 as the choice it is, asked **before 2e**, or at the stop/go after RF: "Public on desktop first, with phones
  told to use a wider screen; or wait for the phones list (2d and 2e, +11-15 steps)?"

### M2. "Every aspect": four per-section choices are deferred with no phase, against the binding annex and their own research

**Evidence.**
- `plan.md` §7 *Deferred* and *Left out* hold "drum roles, level, articulation and tremolo per section, and pocket per
  section", "for now", with no phase.
- `r6-choices` §1.5 places the first four in "Every choice" (3c), and sizes that phase at **12-16**. v8's 3c is
  **10-13**, so they were dropped from the size as well.
- `interaction.md` §4 says the Drums cell gets "from 3c the drums taking the role". Its §10 3c row says "the drums
  taking each role … and the deferred choices the plan places here". The annex binds, and the plan places none.
- The owner asked for "every aspect … from top to bottom" (answer 5: "a part's own rhythm and feel per section").
  Level and articulation per section are part of that, and `r6-choices` calls level "cheap" and the Play landing
  "cheap".

**Why it matters.** Without a phase, these entries leave the build silently. The total understates the request by
about 2-3 steps. And the two binding documents disagree on what 3c contains.

**Fix.**
- Put drum roles, level, articulation and tremolo per section back into 3c at `r6-choices`' 12-16, making the total
  about 90-120. Or give them a named phase 3d with its size.
- Keep only pocket per section (and per part, a new device) under *Left out*, with the reason.
- Align the annex's §4 and §10 to whichever is chosen.

### M3. Edited-form rule triage is sized at two steps, and its standing cost is in no size and no question

**Evidence.**
- 2a: "Includes 2 steps of edited-form triage". *Tests*: "Before 2a lands, the edited songs run over several offsets…
  After that they run on alternate days". Also: "Which musical rules hold on a given form is data on each rule".
- Rule tests are a large set: `Rmg.Tests` has 1,749 `[Test]`s in 404 files. Annotating which of the rules hold on a
  given form is work no step names.
- The project's record on *unedited* songs at a new offset is 3-12 failures a run. Each takes tracing commits. Seven
  have been open since 12 December (`ROADMAP.md` *Older rule failures*).
- Dropped, moved and repeated appearances reach the first, last, loop and coverage rules on paths no song has taken
  (`r6-form` §1.3-1.4).
- Running the edited songs on alternate days adds a **permanent second source of older failures**, competing for the
  same P1 time that Q1 asks about.

**Why it matters.** The riskiest unknown sits on the critical path to the first edit. Its size is a guess, and its
ongoing cost is left out of the question that decides the editor's share of the owner's time.

**Fix.**
- Make 2a's first step a measurement: the rule suite over the 64 edited songs at two or three offsets, on a branch.
  Size the triage from the count, at roughly one step per four traced failures, as P1's record suggests.
- Cost the rule annotation in 2a.
- Add the alternate-day failures to Q1 as a standing share of P1 that the editor brings.

### M4. Not ready for `ROADMAP.md`: the plan is untracked and not self-contained

**Evidence.**
- `git status` shows `?? plans/`, and `00-process.md` keeps the files "out of commits until the owner says otherwise".
- The plan defers normative detail to research files:
  - the list of malformed forms ("listed in `r6-form`");
  - which one-appearance edits are honoured (`r6-form` §4's table);
  - the landings and deferred table (`r6-choices` §1.3, §1.5);
  - RF's step breakdown (`r6-choices` §6).
- The implementation loop measures in git worktrees (`commit-measured.sh`, `CLAUDE.md` *Measure*) and hands steps to
  subagents. Untracked files are absent from a worktree, and a `git clean` loses them.
- `ROADMAP.md` entries are removed as built. A one-paragraph entry cannot carry a 361-line plan and a 545-line annex.

**Fix.** Before the loop starts:
- commit `plan.md`, `interaction.md`, `r6-form.md` and `r6-choices.md` (and the two facts files, marked dated 13
  December) under `plans/track-editor/`;
- add a `ROADMAP.md` *Open work* entry "Track editor (the owner's ask of 13 December 2026)" that points to them, lists
  the phases with their sizes and Needs, and records the owner's answers;
- place the editor in *Priorities* per Q1's answer;
- leave out `c*`, `r1-r5` and `log.md`, or keep them out of the commit as history.

## Minor

1. **Q6 (swing) is asked too late, and a "yes" has no phase.** RF delivers "a part's feel", which is the tuplet or
   grouping feel (`Feels.cs:8-12`: straight, triplets, 3+3+2). Half or double time comes in 3a. A musician's "feel"
   usually means swing or shuffle, and owner answer 5 says "rhythm or feel per section yes". If that meant swing, RF
   disappoints at its try-out. *Fix:* ask Q6 before RF, word it as "RF's feel is triplets and groupings; swing stays
   the song's. Do you want swing per section (4-6 steps, as phase …)?", and name the phase a yes would go into.

2. **Q1 is marked "before phase 0", but 1a and 1b may start before phase 0** (*Phases*, "The map can start before
   phase 0"). The first editor work therefore starts before Q1 is due. *Fix:* "before 1a".

3. **Q2 blocks nothing at 2b.** 2f already needs RF, and the order already runs RF, 2d, 2f. The answer moves only the
   stop/go point and when P can come, not the build order. *Fix:* fold Q2 into Q1's stop/go ("go after RF, or after
   2f?"), next to M1's public milestone. Mark it "before the go after RF".

4. **A missing question: form edits or takes first.**
   - The owner's own example is "seed rerolls for patterns". Up to v5 the first editing phase was "the owner's pattern
     example end to end" (`log.md`, loop 2). In v8 it sits behind 2a, the largest phase (13-16 steps), which carries
     both the pipeline and the riskiest engine work (`Order`, the base/order rule, `line.Appear`, the M3 triage).
   - The literal bar-pattern take is the 9th phase (2c), though it needs only 2b.
   - Takes first needs only `GivenForm(Base)` for sections kept, not `Order`. That would put a first edit in the
     owner's hands several steps sooner, at lower risk.
   - *Fix:* ask "the order of sections, or another take, first?", with that saving. Or state in the plan why form
     comes first: the log says the owner "promoted" form editing, but the plan does not.

5. **Hear unedited arrives in 2c, after 2f** (the 9th phase), though it is near free (it "sends `madeWith` alone",
   `interaction.md` §6). It is also the A/B the annex relies on in place of "An A/B of one thing" (*Not taken up*).
   Without it, judging a take for eight phases means Undo and Redo. *Fix:* move Hear unedited into 2b, and the
   bar-pattern take to right after RF. Leave the 760-1039 sheet where it is.

6. **1a before phase 0 builds the view on addresses that phase 0 replaces.** The view carries "the form with
   identities", and an identity is `{section, base ordinal, copy}` with "a section is its key", meaning the
   `SectionKey` that phase 0 introduces. Built first, 1a's page keys on today's ids and is reworked. The window for
   phase 0 is open today (see *Checked*). *Fix:* land phase 0 first while the window holds. Otherwise define the
   view's section address as role-or-id from 1a, matching `SectionKey`.

7. **No slack, no calendar, and eleven owner gates.**
   - Sizes "leave no slack for try-out fixes". There are about eleven user-facing phases, each ending in a test deploy
     and an owner try-out "answered in `ROADMAP.md` before the next phase".
   - The implementation loop itself says "Do not push or deploy". The plan should say the loop stops at each phase end
     for the owner's deploy.
   - At the recent pace (34 commits in the last seven days), 88-117 steps plus fixes is weeks of the loop's whole time.
     Q1 cannot be answered well without that.
   - *Fix:*
     - add about +1 step per user-facing phase for try-out fixes (total about 100-130);
     - give a calendar range at the current pace and at half of it;
     - offer to batch try-outs (2b with RF; 2c with 2e) in Q1.

8. **Load is tested only in P.**
   - Every edit remakes the whole song, plus the view's trace (×1.02-1.03). Make time is p50 315 ms and p90 1.3 s on
     the dev server (`01-facts-engine` §7).
   - The queue allows 4 waiting per client (`01-facts-page` §6).
   - Rapid takes start in 2b. If the load test fails at P, the mitigations come too late, and partial regeneration is
     *Left out*.
   - *Fix:* add a capacity estimate to 2b's calibrations (requests per editing minute, times make time, against cores)
     and the click-to-sound time there. Keep the load test in P as its check.

9. **The upkeep on weekly generator work is stated, not costed.**
   - `00-process.md` asks scope to cost "what it costs to keep as the generator changes weekly". The plan lists four
     duties that every later device step pays: a concern tag per stream member, `SetAt` per genre choice, `SectionAt`
     for stage reads, and the edited songs counted.
   - It gives no cost: suite time for the 64 edited songs and their rules, and `commit-measured.sh` changes.
   - *Fix:* one line with a measured or estimated cost per device step and in suite time, measured in 2a. Name the
     phase that changes `commit-measured.sh` and `CorpusFingerprintTest` to count edited songs.

## Nitpicks

1. **The link's length is measured twice.** It appears as a 2a calibration ("from 2a", annex §6, "with a ceiling")
   and again in P. Keep it in 2a.
2. **3a's row leaves out texture,** which §7 lists among 3a's draws ("key, half or double time, texture, passes,
   tempo").
3. **RF's Need of 2b.** The real dependency is 2a's pipeline, plus sections kept (2b), because RF's section edits are
   what the page answers with sections kept. Say so, so that nobody reorders RF before 2b and loses sections kept.
4. **Phase 0's condition is vague.** "After the P1 seeds open that day are checked against it" could say what it
   means: the open failures are pinned at `ebb48969` and reproduce in a worktree there. The commit should also name
   its user-facing cost: every shared link and So far entry on the live site plays a different song.
5. **"Worth having" includes items editing does not need.** 1b's Loop and part export are not needed to edit. Cutting
   them from the smallest editor saves about one step. Keep them if the stop/go after 1b (Q1) wants them for the
   look-only map.

## The seven questions, in brief

| Q | Right? | Phase it should block | Note |
|---|---|---|---|
| 1 Time against P1 | yes | **1a**, not 0 (m2) | add the calendar and the edited-form triage share (M3, m7) |
| 2 One appearance in the smallest | partly | the go after RF (m3) | the owner already wants it (answer 6); only the milestone is open |
| 3 Layering | yes | 2f | the plan already builds the recommended yes |
| 4 Add another | yes | 2a | well framed |
| 5 Rhythm | yes | RF | well framed |
| 6 Swing | yes | **RF**, not 3c (m1) | say what RF's "feel" is; place a yes |
| 7 Phones | reframe | **2e**, or the go after RF (M1) | ask "desktop public first, or wait for phones" |
| missing | — | 2a | form edits or takes first (m4) |
| missing | — | 3c | the deferred per-section choices, if not put back (M2) |
