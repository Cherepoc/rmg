# Critique 4: scope and phasing (plan v4 and `interaction.md`)

Lens: does v4 deliver the owner's request, are the phases the right cuts, are they shippable and sized right, what is
missing to build it, what is not named, the owner questions, the upkeep, and readiness for `ROADMAP.md` and the
implementation loop.

The request: "track visual editor. Ability to edit on the html page every aspect of the track from top to bottom.
Including seed rerolls for patterns, for example. This has to have some way of visualization and good usable and
intuitive UI."

| Grade | Count |
|---|---|
| Blocker | 0 |
| Major | 3 |
| Minor | 11 |
| Nitpick | 5 |

## Blockers

None found.

## Majors

### M1. The bottom of "top to bottom" was cut without asking the owner

**Evidence.** The request asks for "every aspect of the track from top to bottom". Plan l.23-27 redefines this as
"every decision the engine names". It then leaves out the two things a reader of the request would put at the bottom:
- notes, edited one by one (*Left out*, l.268-271);
- any per-part choice other than the instrument.

On the second point: the part families of `GenreChoices.All` are rhythm, feel, figure, arpeggio, drum role,
articulation and expression (`01-facts-engine` §8). Each of them can be taken again but never set, and "Per-section
genre choices beyond the devices" are left out too (l.276). `r4-engine` Q6 asked the owner about note editing. v4
dropped that question when it cut the list to seven (log, loop 3: "Questions are cut to seven"). So the plan now
decides, on the owner's behalf, the part of the request that is literally his. "Track" is also read as "song" with no
check. If the owner meant a track as a part (a MIDI track), then "every aspect of the track" is mostly the per-part
layer, which v4 covers only with takes and an instrument.

**Fix.** Add one owner question, framed with costs:

> "Top to bottom" stops at a part's patterns: they can be taken again, and a part's instrument can be set. Should it
> also reach:
> (a) a part's rhythm, feel, figure or articulation set per section (cost to be measured; about 230 call sites);
> (b) notes moved or removed on line parts (`NoteKey`, 7-10 steps; adding notes 4-6 more)?
> And by "track", do you mean the song, or one part of it?

Keep both items in *Left out* until the owner answers.

### M2. 2a ships takes without the feedback that makes them usable; 2a and 2b disagree on what they hold

**Evidence.** Plan l.254-255 puts these in 2b, not in 2a:
- the badges;
- the top-edge bars;
- **the message line** ("‹Target›: take 3. 2 other cells changed…");
- Hear unedited.

Yet 2a holds Back, `madeOn` and not-applied. Back is reached only through the message "Left your edited song; it is in
So far ✎. [Back]" (`interaction.md` §5, §9). The not-applied notice "1 edit not applied: see Changes" is also a
message. Without messages in 2a, Back has no button, and an orphaned edit only bumps the Changes count.

The first take flow, F1 (§9), relies on the message and the `⚄1` badge at step 2. The "smallest editor worth having"
(l.263, 1a+1b+2a) is therefore a die whose result shows nowhere on the map. That falls short of the request's "good
usable and intuitive UI", and the owner's 2a try-out would judge a crippled editor.

**Fix.** Re-cut on what the user needs to understand a take:
- **2a = take + feedback:** Another take, the stepper, Original, Undo and Redo, badges, the top-edge bar, the message
  line, and the Changes tab with Remove.
- **2b = the edited song's identity:** link, ✎ entry, `seed ✎`, Back, Hear unedited, `isCounted`, the request builder
  on all 12 paths, the 760-1039 sheet and the bar-pattern take.

Until 2b, a song with edits is not shareable. `madeOn` stays in 2a with M3's fix. Sizes stay roughly the same; only
the cut moves.

### M3. Form protection lands in 2c, two phases after the takes it protects

**Evidence.** Plan §3 makes "form kept" the default while section edits exist, and names the lean hold as the one
automatic hold. Both are 2c items (l.256; `r4-engine` table row 1: "2b, about 1.5 steps" in the old numbering). The
takes ship in 2a.

61 of the 64 edited preset songs have a length target (`r4-engine` §5), and presets reach through tempo and meter in
47 of 50 (log, loop 3). Plan §3's table puts a ±10% tempo change at a re-laid form in 18-23% of songs with a target,
and a meter change at 48%. So through 2a and 2b, one tempo nudge in five orphans every take, and with M2 unfixed it
does so silently.

`interaction.md` §10 sets the condition for 2a: "a form change must not move section edits silently". The plan meets
it only with `madeOn` and a Changes row, which is the weakest of the annex's two options.

**Fix.** Do one of these:
- Move "form kept by default" and the lean hold (about 1.5 steps) into 2a. Leave Let the form change, Keep the old
  form and the chip states in 2c.
- Or take the annex's other option until 2c: while section edits exist, grey the form-moving settings with "Remove
  your edits to change the form".

Either way, state the choice in the plan, not in the annex's either/or.

## Minors

### m1. 2c mixes an engine refactor with page work, and 2a and 2c look undersized

**Evidence.** 2c (8-10 steps) holds three kinds of work:
- **Engine:** the `SongStreams` carrier replacing `CreateStream`, the three-argument `Stream` and `AppearanceStream`
  in the busiest files; the positions; precedence; Keep and Keep the chords too; the 234 tags with their tests.
- **The lean hold.**
- **Page:** chips as this song's values, form kept, and the phones list.

2a (7-9 steps) has about fifteen deliverables across engine, wire, fingerprint, `commit-measured.sh`, identity and
undo. The engine refactor must change 0 songs "where the right code keeps it". That is the riskiest work in the plan,
and it shares a phase and a try-out with a phone layout.

**Fix.** Split 2c into:
- **2c, engine:** the carrier, the positions, the tags, Keep and precedence;
- **2d, page:** every scope in the menu, the chips, Let the form change, the phones list.

Re-estimate 2a after M2's re-cut. Add a line saying the loop may split or merge, which it will anyway.

### m2. The rules are not phased; some cannot hold in the phase that ships takes

**Evidence.** *Tests and measures* (l.212-241) lists the rules without phases. "A take touches only its own seeds:
under its concern and address" needs the concern tags (2c). Precedence and "Keep" are 2c too. 2a's takes would ship
without their locality rule, or the loop would invent a partial one.

**Fix.** Give each rule its phase. For 2a, the locality rule is: a cell take changes only that part's
`PitchedTracks` (or that section's `Drums`) stream, and a section take only that section's streams. The full
concern-based rule comes in 2c.

### m3. 2a's take wiring may be built twice

**Evidence.** 2a applies takes at "the section stream points" (l.254). 2c then introduces `SongStreams`, which replaces
the stream helpers (l.64-66). A section take in 2a reaches only `SectionStream` members. In 2c the same take also
reaches the appearance-keyed song streams: rests and texture, solos, line chords (`01-facts-engine` §3). So what a 2a
take plays changes at 2c, and 2a's plumbing may be thrown away.

**Fix.** Build the carrier's interface in 2a with only the section points wired, and grow it in 2c. Say in the plan
that 2c changes what a section take plays: the edited group moves, and test-site links made in 2a re-draw.

### m4. The binding annex uses another phase numbering and still carries a settled either/or

**Evidence.** In `interaction.md`:
- §10 keeps v3's numbering with a mapping note ("This table's 2b is the plan's 2c").
- §7 says the parts list is "(2b)" and that Map is hidden below 760 px "before 2b". The plan says 2c (l.180, l.256).
- §10's 2a row still offers the M13 either/or that the note calls settled.
- §10's 2a try-out still says "Roll bar 5's bass pattern", which moved to 2b.

A build step reading the binding annex for its phase gets the wrong list.

**Fix.** Renumber §7 and §10 to v4's phases (after M2 and m1), drop the mapping note, and write the try-out of each
phase into its own row.

### m5. The try-outs need a deploy and a stop that the implementation loop doesn't do

**Evidence.** The loop does not stop between steps and does not deploy ("Do not push or deploy",
`implementation-loop` SKILL step 7). Plan l.243-244 needs three things at each user-facing phase end:
- a test-site deploy;
- the owner's try-out;
- the answers recorded in `ROADMAP.md` before the next phase.

**Fix.** State it in the plan and in the ROADMAP entry: "At each phase's end the loop stops. The phase is deployed to
the test site (`deploy-test.env`, `RMG_EDITOR` on), and the owner tries its tasks. The next phase starts after the
answers are recorded."

### m6. Not ready to put into `ROADMAP.md` as text the loop can use

**Evidence.** `plans/` is untracked, and `00-process.md` says it is "kept out of commits until the owner says
otherwise". The loop edits `ROADMAP.md` step by step ("remove what the step implemented") and briefs subagents with
files to read. A ROADMAP entry pointing to an uncommitted `plans/track-editor/plan.md` will not survive a worktree, and
its subagents will not see it in `commit-measured.sh`'s worktree.

`plan.md` also cites `r3-*`/`r4-*` "beside each decision" as evidence, and the loop's planning step would open those
files.

**Fix.** On acceptance, commit `plan.md` and `interaction.md` and leave out the r and c files. One way is a
`docs/track-editor/` folder, or put them under *Open work* the way other plans are. The ROADMAP entry gets the phase
table with sizes and try-outs, and a link to the two committed files. Make sure no decision depends on reading an
uncommitted research file.

### m7. Two questions rest on numbers the plan could measure

**Evidence.**
- Q7 asks the owner to accept a one-time change to "about 80%, a guess" of the songs. CLAUDE.md: "Measure."
- Q4's "most weeks" can be read from git. Since 13 November, 41 of about 200 commits changed songs among the 256, and
  more changed the 463 others that the fingerprint also hashes. The real rate of fingerprint changes per deploy is
  countable from the deploy history.

**Fix.** Measure both before asking:
- Q7: the share of songs a role key changes (one run).
- Q4: the share of deploys whose fingerprint moved in the last month.

Put each number in its question.

### m8. Q2 (audience) doesn't say what its answer cuts

**Evidence.** If the answer is "for me first", these can wait:
- the phones list (2c);
- the 760-1039 bottom sheet (2b);
- Q3 (analytics);
- F7's notice when a link is opened on another build;
- part of the identity work (`isCounted`, ratings disabled).

That is several steps. As framed, the answer changes nothing in the plan.

**Fix.** Frame Q2 with consequences: "If it is for you first, the phone layouts, analytics and the link's version
notice move after a 'public' decision, saving about N steps." Make Q3 conditional on Q2 being "public".

### m9. Q6 (loops for game developers) is outside the request

**Evidence.** Nothing in the request touches loops or game audio. The item is already in *Left out* with its reason
(l.274-275). A question about it spends the owner's attention on a tangent, while M1's question, which is about the
request itself, is missing.

**Fix.** Drop Q6 from the questions and keep the *Left out* entry. Put M1's question in its place.

### m10. "Used as given" across 20 devices in 3c is an unbounded instrumenting job, sized at 5-7 steps

**Evidence.** 3c replaces `draw && songGate` and has "later rules reporting overrides" (l.259). The rule (l.220) says
a set value is either played or reported with the rule that overrode it. Many later rules can override a device:
`Holds` claim spans for fill, stop, solo, cut, call/answer, kick-out, build, polymeter, final chord and cadenza
(`01-facts-engine` §9), as do energy gates and pools. Each of them would need to report. The plan names neither the
overriders nor their count.

**Fix.** Make 3c's first step an inventory: for each of the 20 devices, the rules that can drop it, measured on the
edited corpus as "set on, played off". Size 3c from that inventory. Name the risk in the plan.

### m11. The upkeep line understates the upkeep

**Evidence.** The CLAUDE.md line (l.209-210) covers tags, `Decision<T>` rows and the third count. It leaves out four
costs:
- **The view.** `SongViews` reads the trace, so a retyped or renamed trace point the view uses breaks the map. Only a
  page test that reads that field would catch it.
- **The edited days.** They run on alternate days and bring a second source of older rule failures, each to be traced
  against committed code with the same edits. P1's triage grows with it.
- **Commit messages.** Every commit message carries a third count.
- **Docs.** The README's page and API sections change each phase.

**Fix.** Add a short *Upkeep* list with these four. Add a rule test that every field of the view is filled from a
typed trace value over the corpus, so that a generator change breaks a test rather than the page.

## Nitpicks

- **n1.** "Thirteen section values" (l.25) counts the form, which is not a section value (`r3-engine` §6: "The song's
  form, the pin's, is the thirteenth"). 3a lists "how parts come in", but texture, one of `r3-engine`'s twelve, is
  named in no phase. Count twelve and place texture.
- **n2.** The owner named "seed rerolls for patterns". The bar-pattern take is outside the smallest editor (2b). A cell
  take is probably what the owner meant. Say so in 2a's try-out ("reroll the bass's pattern in the verse"), so that
  the try-out answers the request's own example.
- **n3.** 1b (piano roll, Loop, part export) comes before the first take. Putting 2a before 1b, with the cache moved
  into 2a for the stepper, would put a reroll in the owner's hands 4-6 steps sooner. This is a matter of taste; the
  current order is defensible.
- **n4.** Q1 asks two things (rank against P1, and the test-site flag). Split them, or say the flag is the default
  answer.
- **n5.** The click-to-sound target (0.6 s p50) has no stated consequence if it is missed. The dev server's make p50 is
  315 ms and p90 1.3 s (`01-facts-engine` §7). One line naming the fallback would do: keep playing the old song under
  the hatch, which is already the design, and report the measured times.

## What is right

- **Vertical slices with try-outs.** Each phase gives the owner something to try, and a test-site flag keeps
  unfinished phases off the live page. Recording the answers before the next phase fits how this repo already runs
  its listening rounds.
- **Takes before sets.** This matches the request's own example (rerolls). The set-value machinery (`Decision<T>`,
  `DecisionValue`, offsets) is deferred to 3a, where it is first needed.
- **Completeness by data, not by hand.** These keep "every aspect" true as the generator grows weekly, at a small,
  named cost:
  - a test fails on an untagged stream member;
  - every section device in `GenreChoices.Devices` must have a `Decision`;
  - the page names no device.
- **The edited corpus inside the fingerprint and `commit-measured.sh`.** It makes "songs change on purpose" cover
  edits without a hand-bumped version. This is the right answer to how the editor survives frequent generator
  changes.
- **"Every editor step changes 0 of the 256"** is a clear, checkable bar for the loop.
- ***Left out* gives reasons and costs** (note editing as `NoteKey` state, "this chorus only", the loop export). This
  keeps the scope honest, apart from M1's question, which still belongs to the owner.
- **The sizes add up** (51-69 is the sum of the rows). The smallest useful editor is named, and phase 4 (form) is
  last, where its risk belongs.
- **The annex.** One request builder for all 12 paths, "nothing moves" in the song panel, and undo for the tab's life
  are the right foundations for a page that already has one 3,223-line module.
