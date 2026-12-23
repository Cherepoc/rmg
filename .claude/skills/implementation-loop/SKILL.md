---
name: implementation-loop
description: Implement a feature or a roadmap plan step by step, each step planned, critically reviewed, implemented, measured, reviewed again and committed. Use when asked to "enter the implementation loop", "implement every step", or to work through a roadmap plan.
---

# The implementation loop

Work through the task given (a feature, a plan in `ROADMAP.md`, or the roadmap's priorities) one step at a time,
without stopping to ask between steps. Stop only when every step is done, when a decision is genuinely the user's (ask
it, with a recommendation), or when a step fails its reviews twice (postpone it in `ROADMAP.md` with the reason and go
on).

The steps given are a starting point, not a contract. Split a step too big to measure or review on its own, or with a
part that can be judged before the rest; merge steps that change the same code for the same reason, or where one alone
leaves nothing worth measuring. Say so in the step's plan, with the reason.

Before the first step, save the starting commit's whole suite, `./test.sh > <file>`: its day's offset, printed first, is
every later whole suite's (`RMG_CORPUS_OFFSET`; a filtered run stays at 0), as the songs change with the date. Where the
steps add sets, the edited songs' too (`RMG_CORPUS_EDITED=1 RMG_TEST_TIMEOUT=90m`, an hour).

## Each step

1. **Plan.** Read the code the step touches. Say what changes, where, why, and how it will be measured: the report
   tests, the targets, and what the corpus should and should not change. Measure a baseline first where the step
   changes behaviour.
2. **Critical review of the plan.** Check it against `CLAUDE.md`'s principles (simplicity, generalization, state
   decides, leaning through data, streams, no silent defaults) and against whether it is worth doing, and always name
   two things explicitly: **overengineering** (what could be cut, a smaller mechanism, a case that needs no code of
   its own or one the code already plays elsewhere) and **musicality** (how it will sound, what could sound wrong). Name
   what is wrong, risky or guessed, and revise the plan. Repeat until it is doable, or postpone.
3. **Implement.** Follow the surrounding code's style and comment density. Build, and run the step's own
   tests alone: no whole suite before step 6, nor asked for in a subagent's brief.
4. **Measure.** Run the reports before and after; compare against the targets. A refactor changes no songs
   (`commit-measured.sh` counts them; undo or amend otherwise); a change in behaviour says in the commit what it changed,
   in numbers; a new device, its row in `GenreDevicesReportTest` and how it is heard, what its doc says it does measured
   in the notes. A share that looks wrong is first checked for the measure's own fault: a match too strict, a value
   before it is rendered, songs the device cannot apply to.
5. **Implementation review.** Review the diff critically: correctness, principles, overengineering, musicality, dead
   code, a new device's rule test, failing without the fix, its plain end among it, a stage that adds notes in
   `HoldsTest`, what the measurements do and do not show. Fix or undo, and measure again.
6. **Suite.** Once the review's fixes are in, never beside the review, which finds something in most steps:
   `./test.sh --against <the starting suite's file>` (half an hour), which prints the failures the start had not, and
   `./test.sh --page` (4 minutes) when the page changed.
7. **Commit.** On master, not pushed or deployed. In `ROADMAP.md`, remove what the step implemented,
   add what it deferred, and keep its sections intact (`grep -c "^## " ROADMAP.md` before and after).
   `./commit-measured.sh "message" files...` (`--staged "message"` for a hunk of a file two steps share), `ROADMAP.md`
   among them where changed: it writes the songs the step changed into the message and the listening questions again,
   so one suite may cover several steps, each committed apart. Say when a deployed round's questions changed.

## Subagents

You decide, verify and commit; the legwork may go to a subagent (`general-purpose`), briefed with the step's plan, the
files to read (`CLAUDE.md` first), the files it may change, "do not commit", and what to report back.
- `model: "sonnet"` for the mundane (mechanical edits, a test or report to a given plan, running reports); the default
  model for critique and review.
- A package of many small, independent fixes: one subagent (default model) implements and tests it, reporting per finding,
  uncommitted; you read the diff, run the suite and commit it in groups. Steps of one kind share one brief in a file;
  a subagent doing several steps saves each step's diff apart, for `git apply --cached`.
- One build or suite at a time, a subagent's or yours: the machine holds one suite (8 GB) and one build, and a build
  swaps the DLLs a running suite loads. Read-only work may run beside it. Tell it another agent shares the tree: no `git
  stash`, no reverting files it did not change, and nothing of its own still running when it reports.
- Its "all green" is a claim: check it and read the diff yourself.
- For a step that changes a mechanism, the implementation review is a fresh subagent's (default model), given the
  plan and the diff but not your conclusions, asked to answer "none found" rather than invent.

## Reporting

Between steps, a short status: what was done, the numbers, what is next. At the end, every step with its commit, its
measurements, and what was postponed or left to listening.

## Tools

- Build: `export PATH=$HOME/.dotnet:$PATH; dotnet build Rmg.slnx -c Release --nologo -v quiet -p:UseSharedCompilation=false --disable-build-servers`,
  then `dotnet build-server shutdown` before a suite, for its memory. Test only after it succeeds: a failed build leaves
  the old DLLs.
- To diagnose a song: `SongDumpTest` prints its notes over a window, stages left out beside them (variables in its doc).
- Tests: only through `./test.sh`, in its memory cap; one class, explicit report tests included:
  `./test.sh --treenode-filter "/*/*/ClassName/*" --output detailed`, a failure's at the offset it failed at.
- The corpus: `TestCorpus.Stream(n)` for songs read once, `TestCorpus.Range(n)` only for songs kept,
  `TestCorpus.Measure(n, song => ...)` and `TestCorpus.InParallel`, with song counts in powers of two.
