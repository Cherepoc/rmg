---
name: implementation-loop
description: Implement a feature or a roadmap plan step by step, each step planned, critically reviewed, implemented, measured, reviewed again and committed. Use when asked to "enter the implementation loop", "implement every step", or to work through a roadmap plan.
---

# The implementation loop

Work through the task given (a feature, a plan in `ROADMAP.md`, or the roadmap's priorities) one step at a time,
without stopping to ask between steps. Stop only when every step is done, when a decision is genuinely the user's (ask
it, with a recommendation), or when a step fails its reviews twice (postpone it in `ROADMAP.md` with the reason and go
on).

The steps given are a starting point, not a contract. Split a step into smaller ones where it is too big to measure or
review on its own, or where one part of it can be committed and judged before the rest; merge steps where they
change the same code for the same reason, or where one alone would leave nothing worth measuring. Say so in the
step's plan, with the reason, and report the steps as done.

## Each step

1. **Plan.** Read the code the step touches. Say what changes, where, why, and how it will be measured: the report
   tests, the targets, and what the corpus should and should not change. Measure a baseline first where the step
   changes behaviour.
2. **Critical review of the plan.** Check it against `CLAUDE.md`'s principles (simplicity, generalization, state
   decides, leaning through data, streams, no silent defaults) and against whether it is worth doing, and always name
   two things explicitly: **overengineering** (what could be cut, a smaller mechanism, a case that needs no code of
   its own or one the code already plays elsewhere) and **musicality** (how it will sound, what a player would do, what could sound wrong). Name what is
   wrong, risky or guessed, and revise the plan. Repeat until it is doable, or postpone.
3. **Implement.** Follow the surrounding code's style and comment density. Build, and run the step's own tests.
4. **Measure.** Run the reports before and after; compare against the targets. A refactor changes no songs
   (`commit-measured.sh` counts them; undo or amend otherwise); a change in behaviour says in the commit what
   it changed, in numbers; a new device, its row in `GenreDevicesReportTest` and how it is heard, what its doc says it does measured in the notes. A share
   that looks wrong is first checked for the measure's own fault: a match too strict, a value before it is rendered,
   songs the device cannot apply to.
5. **Implementation review.** Review the diff critically: correctness, principles, overengineering, musicality, dead
   code, tests reading the trace's typed values, a new device's rule test, failing without the fix, its plain end among it, and a stage that adds
   notes in `HoldsTest`, what the measurements do and do not show. Fix, edit or undo, and
   measure again.
6. **Suite.** Once the review's fixes are in, never beside the review, which finds something in most steps:
   `./test.sh`, and `./test.sh --page` (about 40 s, after a build) when the page (`Rmg.WebApi/Client/`) changed.
7. **Commit.** On master. Do not push or deploy. In `ROADMAP.md`, remove what the step implemented,
   add what it deferred, and keep its sections intact (`grep -c "^## " ROADMAP.md` before and after).
   `./commit-measured.sh "message" files...` (`--staged "message"` for a hunk of a file two steps share), `ROADMAP.md`
   among the files: it writes the songs the step changed into the message and the listening questions again, so one
   suite may cover several steps, each committed apart. Say when a deployed round's questions changed.

## Subagents

You decide, verify and commit; the legwork may go to a subagent (`general-purpose`), briefed with the step's plan, the
files to read (`CLAUDE.md` first), the files it may change, "do not commit", and what to report back.
- `model: "sonnet"` for the mundane: a mechanical edit over many files, a test or report written to a given plan, a
  preset's data, running reports and returning their numbers, the roadmap's edits. The default model for the plan's
  critique, musicality and the implementation review.
- A package of many small, independent fixes: one subagent (default model) implements and tests it, reporting per finding,
  uncommitted; you read the diff, run the suite and commit it in groups.
- One build or suite at a time, a subagent's or yours: the machine holds one suite (8 GB) and one build, and a build
  swaps the DLLs a running suite loads. Read-only work may run beside it. Tell it another agent shares the tree: no `git stash`, no reverting files it
  did not change.
- Its "all green" and its facts are claims: check them and read the diff yourself.
- For a step that changes a mechanism, the implementation review is a fresh subagent's (default model), given the
  plan and the diff but not your conclusions, asked to answer "none found" rather than invent.

## Reporting

Give the user a short status between steps: what was done, the numbers, and what is next. At the end, a summary of
every step with its commit, its measurements, and whatever was postponed or left to listening.

## Tools

- `dotnet` is `~/.dotnet/dotnet`: `export PATH=$HOME/.dotnet:$PATH`.
- Build: `dotnet build Rmg.slnx -c Release --nologo -v quiet -p:UseSharedCompilation=false --disable-build-servers`,
  and `dotnet build-server shutdown` before a suite, whose idle nodes once ran the machine out of memory.
- The day's songs: `./test.sh` alone runs the suite at the day's offset, which it prints, and a filtered run at 0, the
  songs the calibrations were measured on. A failure at the day's offset is rerun with `RMG_CORPUS_OFFSET` set to it and
  checked against the committed code over the same songs (a worktree) before the step is blamed; `RMG_CORPUS_OFFSET=0
  ./test.sh` for the suite on the corpus's own, and other offsets before the commit where the step's failures were found.
- Tests: through `./test.sh`, after a build, in its 8 GB cap, never `dotnet run --project Rmg.Tests` bare; one class,
  explicit report tests included: `./test.sh --treenode-filter "/*/*/ClassName/*" --output detailed`.
- The corpus: `TestCorpus.Stream(n)` for songs read once, `TestCorpus.Range(n)` only for songs kept,
  `TestCorpus.Measure(n, song => ...)` and `TestCorpus.InParallel`, with song counts in powers of two.
