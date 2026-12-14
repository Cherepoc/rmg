# Critique 6: scope and phasing of plan v6

Lens: whether v6 delivers the request and the owner's answers, the phases and their order, the sizes, the smallest
editor, what is missing, the risks, the five open questions, and whether it is ready for `ROADMAP.md`. Read:
`CLAUDE.md`, `plan.md` v6, `interaction.md` (with §10-11), the facts files' outlines and cost sections, `log.md`'s loop
5, and `r5-form`, `r5-appearance` and `r5-choices` only to check claims.

**Count:** 0 blockers, 5 majors, 9 minors, 4 nitpicks.

## What holds

- **The totals add up.** The table sums to 82-110 steps, and the smallest editor (0, 1a, 1b, 2a, 2b) to 29-39.
- **The r5 sizes are carried over faithfully**, except for the one gap in m5:
  - 3c is `r5-choices`' 14-19 plus one step for the Soloist;
  - 2f is `r5-appearance`' 7-9;
  - 2a and phase 4 are `r5-form` §5's.
- **Form edits before takes is right.** They need none of the 234 tags and no `TakeDomain`, they are deterministic and
  visible, and the owner asked for them (answer 6). That makes them the cheapest edit for proving the pipeline.
- **Phase 0 before 1a is right, if the editor goes ahead.** The view addresses sections by key from the first map, and
  the corpus moves once, before the second fingerprint exists.
- **Every one of the owner's answers is covered somewhere:**
  - public: the phones list and the sheet are kept;
  - ratings: Like and Dislike are off for edited songs;
  - takes across deploys: they redraw;
  - a part's own character: 3c;
  - every appearance or one: 2a and 2f;
  - role keys: phase 0.
- **The timing of phase 0 is good now.** Round 33 is answered and the queue is empty (`fe19afbe`).

## Majors

### M1. The owner's explicit asks come last, behind take plumbing they do not depend on

- **Evidence.**
  - Answer 5 asks for "a part's own rhythm and feel per section" (plan, *The owner's answers*).
  - That is 3c, the last phase but one. It starts after 67-86 steps (0 through 3b) and is itself 15-20.
  - Set values (3a), the other half of "every aspect", start after 52-69 steps.
  - Ahead of both are 2c-2f (22-30 steps). 2d among them is engine only and gives the user nothing (§10: "nothing
    new").
  - Neither 3a nor 3c needs 2c-2e:
    - 3a's `Decision<T>`, `DecisionValue` and `Decide` draw nothing and need no `SongStreams` carrier.
    - 3c's rhythm is "a state layer… it draws nothing" (plan §7), and `r5-choices` §6 lists only 3a as its
      prerequisite.
    - The one interplay with takes, "a set value beats a take" and "a take of the part redraws its unset choices",
      works with 2b's takes.
  - Only the per-appearance rows need 2f, and `r5-appearance` §6 already costs those apart (+0.5 each in 3a-3c).
- **Effect.** The build would spend about 25 steps deepening rerolls before the first thing the owner asked for by
  name.
- **Fix.**
  - **Reorder:** 0, 1a, 1b, 2a, 2b, then 3a for every appearance, then 3c's rhythm and feel for every appearance
    (see m2), then 2c, 2d, 2e, 2f. In 2f, add the "this chorus" rows to 3a and 3c at the +0.5 each already costed.
    3b and the rest of 3c follow.
  - **State the dependency of each phase** in the table (a "needs" column), so that the order is checked rather than
    inherited.
  - **Ask the owner** whether set values and rhythm or feel should come before take depth (m8).

### M2. The binding annex still says takes are not applied after a form change; the plan says they are

- **Evidence.**
  - Plan §3 says: "Takes therefore apply by key on any form, and `madeOn` is not needed."
  - `r5-form` ("Changes this asks of plan v5") says: "D3 in `interaction.md` is reversed for takes."
  - The annex was not changed to match. Three passages still describe the old behaviour:
    - **D3:** "On a form change, set values are re-applied by role and takes are not applied."
    - **F5 step 4:** "every take of a re-laid form go[es] under Not applied ('the form changed: this is no longer the
      take you heard')".
    - **§9:** "on a form change it is not applied (D3)".
  - §11 says it wins over earlier sections only where it differs from them, and it does not touch D3.
- **Effect.**
  - The annex is binding, and 2a and 2b build Let the form change and Not applied.
  - So the build would follow the reversed rule, or stop to ask.
  - That would also reopen `madeOn`, which r5-form dropped.
- **Fix.**
  - Rewrite D3: on a re-laid form, set values and takes are re-applied by key, and what changes shows as reach.
  - Rewrite F5 step 4 and the §9 bullet to match. Keep "Not applied" only for an edit whose section or appearance is
    gone.
  - Bar-pattern takes keyed by a letter the new form no longer has also count as gone.

### M3. A public audience, but no way to the public and no test of "intuitive" by anyone new

- **Evidence.**
  - Answer 2 says the audience is the public, and the request asks for "good usable and intuitive UI".
  - Answer 1 keeps the editor behind a test-site flag "until the owner says otherwise".
  - No phase takes the flag off, and no criterion says when it can go.
  - Every try-out is the owner's (§10). The owner knows the engine's words and is the one user who cannot test whether
    "take", "covered" and "Keep the original" are intuitive.
  - Every press of R is a whole make on the server:
    - p50 315 ms, p90 1.3 s (`01-facts-engine` §7);
    - there is no rate limiter beyond `SongQueue`'s 429 and 503 (`01-facts-page` §6).
  - The plan measures payload and click-to-sound time, but never the server's load under people rolling.
  - Nothing records whether anyone uses the editor. The analytics events are not extended.
- **Fix.** Add a phase "Public", about 2-3 steps, after the smallest editor:
  - measure the server under a rolling burst (n clients × R), and decide the queue's limits;
  - handle 429 and 503 in the map's message line, with a test;
  - add tally events for the editor (opened, an edit made, shared), so that the ratings report can tell use apart;
  - check the README and help text for a first-time visitor;
  - try out with at least one person who is not the owner on the §10 tasks.

  Add an owner question on what makes it ready for the live site.

### M4. The rules on edited songs open a new source of rule failures, unsized and outside P1's framing

- **Evidence.**
  - The plan runs "the musical rules… over the 64 edited songs, on alternate days", one form edit each.
  - Musically odd forms "are made as given, and the musical rules run on them" (§4).
  - `CLAUDE.md` says "a rule that fails is a bug to fix".
  - `r5-form`'s guesses say the rules were checked only for "no exception", on 8 kinds of form. Cycle forms with
    appearances dropped were never exercised.
  - P1's history: every new offset found 2-12 older failures, each traced in a commit (`ROADMAP.md` Priorities 1), and
    7 are open today.
  - So drops of every bridge, repeated first sections and moved outros on alternate days are likely to feed P1's queue
    for a long time. Neither 2a's 11-14 steps nor Q1's framing counts them.
- **Fix.**
  - **In 2a, decide as data which rules hold on a given form:**
    - rules about notes, chords and ranges hold;
    - rules about the form's own conventions, such as the first section, rests in the first appearance or no solo
      first, are exempt.
    - The plan already does this for loops ("the shape rule exempts them").
  - **Run the edited corpus once over several offsets before it joins the daily suite.**
  - **Budget 1-2 steps** in 2a to triage what that run finds.
  - **Say in Q1** that the editor adds to P1's failure queue.

### M5. Not ready to go into `ROADMAP.md` as it stands

- **Evidence.**
  - `CLAUDE.md` says "Planned work and the decisions behind it are in `ROADMAP.md`", and the implementation loop
    works from it, removing what each step builds.
  - `plans/` is untracked (git status `?? plans/`). The plan cites some forty research and critique files by name,
    and its evidence lives in them.
  - Its place in Priorities depends on Q1, which is open.
  - The binding annex contradicts the plan (M2), and some of its references are stale (m5, n3).
- **Fix.**
  1. Answer Q1, which places it.
  2. Fix M2, m5 and n3.
  3. Commit `plan.md`, `interaction.md` and the two facts files. Leave out, or archive apart, the r and c files the
     plan does not need to be read.
  4. Add a ROADMAP section, *Track editor*, with the phases, their sizes, a needs column, the open questions with the
     phase each blocks, and a line in Priorities at the place Q1 gives.
  5. Land the `CLAUDE.md` upkeep line with the mechanisms it guards (m9), not with the ROADMAP entry.

## Minors

### m1. Phase 0 is scheduled unconditionally

- **The problem.** Phase 0 has no value without the editor, and it changes every song. r5-form's own question on
  that was dropped.
- **Evidence.**
  - Phase 0 changes 256 of 256 songs. Its only reason is the editor.
  - Q1 (the priority) is open.
  - Listening is P1 "alongside", with a round deployed every 1-4 days. A 256/256 change while a round is deployed
    replaces every question's songs and places.
  - The implementation loop only notes it ("Say when a deployed round's questions changed").
  - `r5-form` asked "Is the whole corpus acceptable in one go?" (its Q3): role keys alone are 213 of 256, and the
    energy step and the places add the other 43. Answer 7 was given to "one deliberate change to most songs", and v6
    drops the question.
- **Fix.**
  - Phase 0 runs only once Q1 puts the editor on the roadmap, as the editor's first step.
  - It lands when no round is deployed, and goes out as its own deploy, with no round.
  - Tell the owner in one line that it is all 256, the extra 43 coming from the energy and the places for 80% → 86%
    kept and fills that follow their appearance.

### m2. 3c is 15-20 steps with one try-out

- **The problem.** The part the owner asked for, rhythm and feel, sits inside the plan's largest phase.
- **Fix.**
  - Split 3c into **3c "Rhythm and feel"**, about 7-9 steps:
    - the scope and part tags;
    - `Decide` by choice and option;
    - the rhythm layer;
    - the feel depth;
    - the inspector's Choices group with its three controls;
    - its tests.
  - Split off **3d "Style, drums, devices, Soloist"**, about 8-11 steps.
  - Each gets its own try-out. §10's 3c tasks already split along this line: "the bass play steady eighths, its drums
    busier" go to 3c, and "turn a device off" goes to 3d.

### m3. The first edit comes late, and the owner's own example is not in it

- **The problem.**
  - The first thing the owner can edit arrives after 24-32 steps (0, 1a, 1b, 2a).
  - 2a, at 11-14 steps, is the largest phase but one and has one try-out.
  - The owner's example, "seed rerolls for patterns", is not tried until 2b.
- **Fix.**
  - Deploy 2a and 2b as one try-out, so that the first editor the owner sees does both a form edit and a reroll.
  - Alternatively, give 2a a midpoint check once the pipeline works with one kind of form edit (Drop).

### m4. The sizes have no slack

- **The problem.** Three costs are left out of the 82-110:
  - **Try-out fixes.** Each phase's try-out answers go into `ROADMAP.md`, but no steps are budgeted to act on them.
  - **Phase 0's triage.** That it fits "within its 2 steps" is a guess (`r5-form`, *Guesses*).
  - **The upkeep.** Every later generator step gets a concern tag, a scope and a decide site, and the plan does not
    estimate that cost on P1 and P4 work.
- **Fix.**
  - Add about 1 step per user-facing phase for try-out fixes, or say the range excludes them.
  - Note the upkeep's cost per new device, and put it to the owner in Q1.

### m5. The work of carrying one-appearance edits through form edits was lost from v6

- **Evidence.**
  - `r5-appearance` §6 adds "+1 in 4: carrying own edits through drop, move and repeat".
  - v6 moved form edits to 2a, so this work belongs in 2f. 2f stays at 7-9 and phase 4 at 1.
  - The annex still files it under phase 4: §11.2 "Form edits (phase 4)", and its page test "in phase 4, a drop and a
    move carrying edits".
  - Identity addresses make the engine side automatic. The page side is still work: the message "Dropped the 1st
    chorus and its 2 own edits", Not applied, Restore, and the tests.
- **Fix.** Move it to 2f, at +0.5-1 step, and correct §11.2.

### m6. Exports that were not asked for

- **The problem.**
  - Part export (1b) and the range export (phase 4) are not in the request or the answers.
  - Part export is inside the smallest editor.
- **Fix.**
  - Move part export out of 1b to phase 4, beside the range cut, as "later, on ask". That saves about 1 step from the
    smallest editor.
  - Or say why the owner would want it.

### m7. Q1 is badly framed

- **The problem.** Q1 offers "before P1, between its two items, or after it".
  - P1's two items are continuous: rules on the day's songs, and listening "alongside". So "after" means never.
  - "Between" is not a place.
- **Fix.** Ask instead:
  1. Should the editor take the loop's main line, with listening rounds and failure triage between its phases? Or
     should it take a share, such as one phase between rounds?
  2. Should there be a stop/go after 1b, the map seen, before the 50-70 steps of edits?

  Say beside it what the editor costs P1: phase 0's song change (m1), the edited corpus's failures (M4) and the
  upkeep (m4).

### m8. Questions that are missing, and two that need not block

- **Missing:**
  - **The order** (M1): set values and rhythm or feel before take depth?
  - **What makes it ready for the live site** (M3).
  - **256 versus 213 songs in phase 0** (m1), as one line.
- **Q2 (layers)** is needed only at 2f. **Q4 (rhythm by kind)** is mostly answered already:
  - answer 5's "editing notes … maybe later" rules out step-by-step drawing;
  - 3c's figures are the kinds.
  - Mark both with the phase they block, and let the try-outs answer them. The question list should not hold up the
    ROADMAP entry.
- **Q3 and Q5 are right.** Q5 blocks 2a and should be answered first.

### m9. The `CLAUDE.md` upkeep line is written as one change

- **The problem.**
  - "A new stream member gets a concern" binds from 2d's tags.
  - "A new genre option gets its scope" binds from 3c's.
  - "The edited songs are counted" binds from 2a. 2a also has to extend `commit-measured.sh` and
    `--fingerprint-songs` to count them, which 2a's line does not list.
- **Fix.**
  - Add each clause in the phase that adds its test.
  - List the `commit-measured.sh` change in 2a.

## Nitpicks

- **n1.** "80% of shared sections keep every decision" (plan §3) is the figure for role keys alone. Phase 0 includes
  the energy's own step, which gives **86%** (`r5-form` §1, Measurements).
- **n2.** The plan says "470 of 470 others", but today's commits count 463 others (`15b0aded`, `fe19afbe`). Measure
  again at phase 0.
- **n3.** The annex has stale phase references:
  - §7: "The parts list (2d)" and "Before 2d, Map is hidden below 760". The phones list is now in 2e.
  - F3: the drums' reach "measured in 2a's first step". The plan has it in 2b.
- **n4.** Q3 (swing per section) gives no size for the device it would add. The owner needs that to weigh it.

## The majors in one line each

- **M1.** The owner's named asks come last: set values and a part's rhythm and feel (3a, 3c) wait behind 22-30 steps
  of take depth (2c-2f), which they do not need. Reorder to 3a, then 3c's rhythm and feel, straight after 2b.
- **M2.** The binding annex (D3, F5 step 4, §9) still says takes are not applied after a form change; plan §3 and
  r5-form say they are re-applied by key. Fix the annex before 2a.
- **M3.** The audience is public, but there is no way to the live site, no load test of server-side rerolls, no
  analytics of use, and no try-out by anyone but the owner. Add a "Public" phase and a readiness question.
- **M4.** The rules running on odd edited forms open an unsized stream of rule failures into P1. Decide as data which
  rules hold on a given form, run it over several offsets first, and budget the triage in 2a.
- **M5.** It is not ready for `ROADMAP.md`: `plans/` is untracked, Q1 places it, and the annex contradicts the plan.
  Commit the plan, annex and facts, and add a *Track editor* section with a needs column.
