# Critique 7: scope and phasing (plan v7)

Lens: does v7 deliver the request and the owner's answers; the phase order and its *Needs* column; sizes; phase 0
beside the listening rounds and P1; phase P; what is deferred; risks; the five owner questions; readiness for
`ROADMAP.md`. Read: `CLAUDE.md`, `plan.md` v7, `interaction.md` (§10 closely), `01-facts-*.md` (skimmed), `r6-*.md`
only to check claims, `ROADMAP.md` *Priorities*, the implementation-loop skill, `git log`.

| Grade | Count |
|---|---|
| Blocker | 0 |
| Major | 2 |
| Minor | 9 |
| Nitpick | 4 |

**Overall.** v7 covers the request and every owner answer somewhere in its 88-118 steps. The sums check: the table
adds to 87.5-117.5, and the smallest editor to 36.5-48.5. The visualisation (1a, 1b), the form (2a), rerolls (2b, then
2c-2e), a part's rhythm and feel (RF), "every appearance or one" (2f) and phase P are all there. The two majors are
about order. The owner's "or just one" sits behind three phases it does not really need, and is left out of the
smallest editor without asking. And the *Needs* column, which exists so that phases can be reordered, is wrong in a
way that would let 3a be pulled forward without the variants its own content needs.

---

## Majors

### M1. "Edits to every appearance or just one" is out of the smallest editor, behind 2c-2e it does not need, and no owner question says so

**Evidence.**
- The owner's answer 6 puts three things on one line: "sections are dropped and rearranged, a part is edited, and
  edits go to every appearance or one (2a, 2f)" (`plan.md:319-320`).
- The smallest editor is 0, 1a, 1b, 2a, 2b and RF (`plan.md:296-297`). RF is "for every appearance only"
  (`interaction.md:442`, §10 RF row). So the first 37-49 steps give the first two of those asks and not the third.
- 2f is reached only after 2c (3-5), 2d (6-8) and 2e (6-8). That puts 15-21 more steps ahead of it, and 2f itself
  is 9-11, so "just one" arrives at roughly step 61-81 of 88-118.
- The *Needs* for 2f are "2e, RF" (`plan.md:288`). Only part of that holds:
  - **2d is needed.** The 23 stage points per variant draw "the stream from the carrier with the variant's edits"
    (`r6-form.md`, §4 table, the stage-points row), and the carrier, `SongStreams`, is 2d.
  - **2e is not needed.** It adds the Chord changes and Who plays scopes, Keep the chords too, row-head and fill
    takes, chips and phones. A one-appearance take with 2b's scopes (Everything, each part), and a one-appearance
    *set* of RF's choices, need none of it. Only one of 2f's two rule tests uses 2e: "a this-one Chord take moves
    `Progression`" (`r6-form.md:320`). That test can wait for 2e, or 2e's own step can add it.
  - **2c is not needed** by 2f at all. The *Needs* column already allows 2c after 2f, but the table's order and
    `interaction.md` §10 ("then 2c-2f") build it first.
- None of the five owner questions surfaces this cut. Q1 asks only about P1 and a stop/go after 1b.

**Why major.** It leaves out something the owner named, from the editor the plan calls "worth having", and does not
ask. And the order spends 15-21 steps on things the owner did not name (hear-unedited, the 760-1039 sheet, chord and
who-plays scopes, phones) before it.

**Fix.**
- Change 2f's *Needs* to "2d, RF". Move 2e's Chord changes test into 2e, as "a this-one Chord changes take, once 2f
  is in".
- Order 2d → 2f → 2c → 2e, or at least state that 2c may follow 2f.
- Add an owner question: "Is 'this chorus only' part of the smallest editor (about +15-19 steps: 2d and 2f), or does
  it come later?" Then quote the smallest editor both ways: 37-49 without it, about 52-68 with 2d and 2f.

### M2. 3a's *Needs* is "RF", but its content and its try-out need 2f's variants

**Evidence.**
- `plan.md:289` gives 3a the content "Energy, passes, who plays, entry, key, tempo, half or double time, as registry
  entries", with *Needs* RF.
- `interaction.md` §10's 3a row reads "Values **for every appearance or one**". Its try-out is "Make **the last
  chorus** more energetic than the others".
- `r6-choices.md:418` says the same: "each for every appearance or one (2f's variants)".
- This-one energy is a per-variant read: `_sectionEnergies`, `SongStages.cs:702`, and `SectionAt`
  (`r6-form.md` §4). All of those are 2f's work (`plan.md:124-129`).
- The plan defines *Needs* as "the phases a phase cannot come before" (`plan.md:274-275`). That is the column a
  reorder reads. Q1 invites reordering, and energy is the most obvious value to pull forward.

**Why major.** As written, the column permits 3a straight after RF. Built in that order, 3a's "or one" and its
try-out cannot be delivered, or 3a quietly grows to include the variants.

**Fix.** Either give 3a *Needs* "RF, 2f", or split it:
- 3a: every appearance, *Needs* RF;
- its "or one" rows: arriving with 2f, or 2f extended to them.

Change the §10 row and its try-out to match. The same check applies to 3b's instrument for one appearance
(`r6-form.md` §4 lists the instrument as honoured per appearance): note it on 3b's row.

---

## Minors

### m1. RF's *Needs* omits 2b, though its first step and its page build on 2b's

**Evidence.**
- RF's core step puts "sets on the wire (`DecisionValue` **beside the takes** in `SongOverrides.Edits`)"
  (`r6-choices.md:398`). The edits field on the wire is 2b's.
- RF shows "the `●` badge" (`interaction.md` §10). The badge system ("badges, covered cells") is introduced in 2b
  (`plan.md:283`).
- Form kept is added "at the first section edit (2b on)" (`interaction.md:292`). An RF set is a section edit.
- The row text "Set by you · your take 2 plays the rest of this part" (`interaction.md:50-52`) and "A take of the part
  redraws its unset choices" (`:219-220`) both assume takes.
- The column says "2a", so RF could come before 2b. r6-choices' own heading says "after 2b" (`:392`).

**Fix.** Either make it *Needs* "2b", or keep "2a" and add to RF's content: "the edits on the wire, the badge
system, and form kept at the first section edit, if it comes before 2b".

### m2. 1a's dependence on phase 0 is not real, and §3 drops r6-form's ordering constraint for phase 0

**Evidence.**
- 1a is read-only: no inspector, no edits (`interaction.md` §10). Its view shows appearances and cells, and a
  pre-phase-0 view differs only in which songs it shows, not in its schema.
- Phase 0 has a window: "the commit lands when no round is deployed" (`plan.md:83-84`). r6-form adds "Phase 0 lands
  after P1's open failures are traced, or with their seeds re-checked at the pre-phase-0 commit"
  (`r6-form.md:287-288`). Plan §3 omits that. Seven failures are open (`plan.md:325`; f2cb4334).
- Phase 0 changes every song at every offset, so an untraced older failure's seed stops reproducing it.

**Fix.**
- Give 1a *Needs* "—" and 2a *Needs* "0, 1b". That lets the visible, low-risk map and its stop/go (Q1) start while
  phase 0 waits for its window.
- Copy r6-form's P1 ordering line into §3's "In the commit".
- Note that the window is open today: round 33 is answered and the queue is empty (fe19afbe).

### m3. 2a bundles the shared edit pipeline with the riskiest engine work, and gates every editable phase on both

**Evidence.**
- 2a holds the form engine (`GivenForm`, the base/order rule, identity and place, the edited-form triage) and the
  pipeline every later phase uses: the request builder, Changes, Undo and Redo, Remove, messages, Back, the ✎ entry,
  the link, the edited songs and their fingerprint, and the minimal record (`plan.md:282`).
- 2b and RF need only the pipeline. A take or a set needs no given form, except "form kept", which is `Base` and
  `Pass` only.
- At 13-16 steps with an open-ended triage (m4), 2a is where a slip delays everything else.

**Fix.** Name a split point inside 2a: the pipeline and form kept first, committed and try-able, then drop, move and
play again. Make 2b's and RF's *Needs* "2a's pipeline". That keeps the owner's order but stops the form triage from
blocking takes.

### m4. The edited-form triage budget (one to two steps) is thin against the corpus's history

**Evidence.**
- `plan.md:258-259` budgets "one to two steps of triage" for the rules on given forms.
- Every new offset of the drawn songs has found 6-12 failures: "at 5600000000 twelve … at 6700000000 eleven … at
  7800000000 six" (`ROADMAP.md:9-17`). Each batch took two to three commits; for 7 December alone there are three,
  4fa53dcf, 92c003b7 and 5ade9822.
- Edited forms are a new distribution, not a new offset: an ending moved earlier, three choruses in a row, a dropped
  first verse. The place rules (first, last, loops of the first, `LandTheUnheard`) are exactly where `r6-form`
  expects exceptions.

**Fix.** Budget 2-4 steps, or measure first. Run the edited songs over two offsets in 2a's first step and size the
triage from the count, as `r5-form`'s 100% kept is re-measured there (`plan.md:266`). Say which moves 2a allows
(can the ending move?), since that bounds the distribution.

### m5. "Feel" means three different things in the plan, the annex and r6; pocket is in no phase; the deferral reasons are misquoted

**Evidence.**
- The annex's Feel group at a cell is "feel, **pocket, articulation, tremolo**" (`interaction.md:200-201`). RF ships
  only the part's feel (`r6-choices.md:401`).
- Pocket per section is "Later, if wanted" (`r6-choices.md:290`), so it is in no phase. Yet the annex specifies its
  row.
- Plan §7 gives one reason for all the deferrals: "each needs a per-play lookup of a value drawn per song"
  (`plan.md:164-166`). r6-choices gives different reasons:
  - drum roles: "the vocabulary is inverted";
  - level: "Cheap (an additive velocity layer)" with a Layer landing;
  - articulation and tremolo: a Play landing (`r6-choices.md:285-291`).
- *Left out* says "Per section, for now" (`plan.md:306`), while r6 places drum roles, level, articulation and tremolo
  in 3c ("Every choice", `r6-choices.md:420`). The plan's 3c row names none of them.
- The owner's "rhythm or feel" matches the genre editor's `rhythm.` and `feel.` families (`01-facts-engine.md:297-298`),
  which RF delivers, so the deferral is defensible. But a musician's most common per-section "feel" change is a
  palm-muted verse against an open chorus, which is articulation.

**Fix.**
- Correct §7's reasons from r6-choices §1.5.
- List drum roles, level, articulation and tremolo on 3c's row, and keep only pocket under *Left out*.
- Drop pocket from the annex's Feel group, or mark it "later".
- Fold articulation into Q4 (see m8), since the Play landing is "cheap" and would add about 1 step to RF.

### m6. Phase P: its *Needs* is only "the owner", and it ignores phones and link length

**Evidence.**
- `plan.md:293` gives P *Needs* "the owner".
- Below 760 px the map is hidden until 2e (`interaction.md` §7). The audience is "the public" (answer 2). So P after
  the smallest editor gives phone visitors nothing, and nobody has decided that.
- The link carries `songForm` with `base`, "the drawn `SongStructure` exactly, ids, roles and passes"
  (`plan.md:90-91`; `interaction.md:273-286`), plus every edit. No measure of its length is planned, though sharing
  is a named flow (F6) and links pass through chat apps.
- 429/503 retry already exists in `requestSong` (`01-facts-page.md:25`). P's real work there is the map's display of
  it, which the row could say.

**Fix.**
- Give P *Needs* "2a at the least".
- Add an owner question, or a stated default: "public before or after 2e's phones list".
- Add "the link's length at 30 edits" as a calibration measured in 2a, with a ceiling and a fallback, such as a
  compact encoding.

### m7. An edited song's other song events still count as the unedited seed's

**Evidence.**
- Every song event carries `{seed, version, settings, genre}` (`aboutSong()`, `01-facts-page.md:341-343`). These
  include `play`, `listened`, `download_mid` and `shared`.
- The facts say: "Today an edit that is not representable in those would be rated and counted as the unedited song"
  (`:349-350`).
- The plan takes edited songs out of the *ratings* (2a: Like and Dislike disabled, `interaction.md:264`). It counts
  editor use only in P, and adding an event name "needs a server change" (`:340`).
- From 2a on, an edited song's `listened` and `shared` events land on the seed's version identity. On the test site
  this is harmless. Public, it skews the listening data behind the P2 ratings report.

**Fix.** In 2a, withhold song events for an edited song as `isNamed()` already does, or mark them with an `edited`
detail. In P, add the editor's own event names.

### m8. The owner questions: each should name the phase it blocks; Q4 misstates RF; Q3 has no cost

**Evidence.**
- **Q1** must be answered before the ROADMAP entry: it decides the editor's place in *Priorities*.
- **Q5** changes 2a's engine (a copy's identity seed).
- **Q4** shapes RF, and **Q3** shapes RF or 3c.
- **Q2** shapes 2f, and §6 already builds the recommended answer (`plan.md:119-120`).
- The plan does not say which answer is needed by when, so the loop may start 2a with Q5 open.
- **Q4** says rhythm "is set by choosing among its figures … and the exact notes are left to takes". RF also offers
  the six rhythm sliders and busyness (`plan.md:284`; `r6-choices.md:399`). The owner would be judging less than what
  is planned.
- **Q3** asks whether per-section swing is wanted but gives no size or phase, so the owner cannot weigh it.
- **Missing questions:** M1's (one appearance in the smallest editor) and m6's (public before phones).

**Fix.**
- Prefix each question with "needed before phase X".
- Restate Q4 as "a figure, six rhythm sliders and busyness, the notes left to takes (and per-section articulation,
  about +1 step?)".
- Give Q3 a rough size from r6-choices' swing/waltz note (render work) and the phase it would join.
- Add the two missing questions.

### m9. Readiness for `ROADMAP.md`: the binding detail lives in untracked files, and the entry's shape is unstated

**Evidence.**
- `plans/` is untracked (git status). `00-process.md` keeps it "out of commits until the owner says otherwise".
- The plan's decisions point into research files for their content:
  - RF's six steps exist only in `r6-choices.md` §6;
  - 2a's engine list is in `r6-form.md` §6-7;
  - the variant table is in `r6-form.md` §4;
  - `interaction.md` is "binding".
- The implementation loop removes built entries from `ROADMAP.md` per step (SKILL.md step 7). A 334-line plan plus a
  480-line annex cannot sit in `ROADMAP.md`, which is already 2,000+ lines, and the plan does not say what goes
  there. It also does not say where the editor sits in *Priorities*: that is Q1.

**Fix.** State the ROADMAP entry's shape:
- a priority line (from Q1);
- an *Open work* section with the phase table, *Needs*, sizes, the try-outs, and a pointer to
  `plans/track-editor/plan.md` and `interaction.md`.

Commit `plan.md`, `interaction.md`, `01-facts-*.md` and the cited r5/r6 files with the entry, since the loop's briefs
cite them by section. Then the plan is ready, once Q1 is answered and M1 and M2 are settled.

---

## Nitpicks

- **n1.** The plan's 2e row lists "From ‹broader›" (`plan.md:287`), while 2b already ships covered cells with
  "From ‹broader›" (`plan.md:283`; `interaction.md` §10 2b). Say 2e adds it for row-head takes.
- **n2.** 2a needs only 1b's inspector, the "This" tab and Changes. The piano roll, Loop and part export could follow
  2a if the smallest editor must shrink. This is worth one line beside the smallest editor.
- **n3.** Q1 gives the owner steps but no calendar time. Recent active days carry 7-26 commits (`git log`, 30 November
  to 12 December). A rough "88-118 steps is about N working days of the loop" would let the owner weigh turns with
  P1.
- **n4.** About 45-55 new browser tests (`plan.md:268`) add to a suite whose speed is itself a P1 item ("A faster
  suite", `ROADMAP.md:1903`). Note the expected added time in 1a's first step.

---

## Checked and found sound

- **The sums.** The sizes add to the stated totals. r6's lower figures (81-110, 34-46) predate 2a's and 2f's rises
  and P's addition, which together account for the difference.
- **Dependencies that hold:**
  - 2a on 0, through (c), `PlaceKey` by appearance;
  - 2b on 2a, through the pipeline (but see m3);
  - 2d on 2b, through `TakeDomain`;
  - 2e on 2d, through the tags;
  - 3c on 3a, through the registry with `SetAt` made required;
  - 4 on 1b;
  - 2c on 2b: the bar-pattern seed is derived per letter (`01-facts-engine.md:161-162`), so it does not need 2d's
    inline bar-letter point.
- **Phase 0 and listening.** It is one commit, changes 256 of 256, writes the questions again and lands with no round
  deployed. That is right, apart from m2.
- **The owner's answers.** Each is carried:
  - public: phase P;
  - out of the ratings: Like and Dislike disabled;
  - takes redrawn across deploys: F7;
  - rhythm and feel: RF;
  - form and one appearance: 2a and 2f;
  - keyed by role: phase 0 (a).
- **Notes.** Note editing is left out and named as future work, as the owner allowed.
