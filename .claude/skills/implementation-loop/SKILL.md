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
   its own) and **musicality** (how it will sound, what a player would do, what could sound wrong). Name what is
   wrong, risky or guessed, and revise the plan. Repeat until it is doable, or postpone.
3. **Implement.** Follow the surrounding code's style and comment density. Build, and run the whole test suite, and
   the page tests when the page (`Rmg.WebApi/Client/`) changed.
4. **Measure.** Run the reports before and after; compare against the targets. A refactor must keep the corpus
   fingerprint (`dotnet Rmg/bin/Release/net10.0/Rmg.dll --fingerprint`); a change in behaviour says in the commit what
   it changed, in numbers.
5. **Implementation review.** Review the diff critically: correctness, principles, overengineering, musicality, dead
   code, tests reading the trace's typed values, what the measurements do and do not show. Fix, edit or undo, and
   measure again.
6. **Commit.** One summary line, no body, no trailers, on master. Do not push or deploy. A step that changes songs
   reruns `ListeningQuestionsTest.Write` (`./test.sh --treenode-filter "/*/*/ListeningQuestionsTest/Write"`) and
   commits `Rmg.WebApi/Client/listening.json` with it, in the same commit, so that the questions' songs, places and
   measures are the songs the commit makes; a deployed round's questions changed so are said in the commit.
7. **Roadmap.** Remove what the step implemented from `ROADMAP.md`, add what it deferred, and keep its sections intact
   (`grep -c "^## " ROADMAP.md` before and after).

## Subagents

You decide, verify and commit; the legwork may go to a subagent (`general-purpose`), briefed with the step's plan, the
files to read (`CLAUDE.md` first), the files it may change, "do not commit", and what to report back.
- `model: "sonnet"` for the mundane: a mechanical edit over many files, a test or report written to a given plan, a
  preset's data, running reports and returning their numbers, the roadmap's edits. The default model for the plan's
  critique, musicality and the implementation review.
- One subagent that builds or runs tests at a time, and none while you do: the machine holds one suite (3 GB) and one
  build. Read-only work may run beside it. Tell it another agent shares the tree: no `git stash`, no reverting files it
  did not change.
- Its "all green" and its facts are claims: build, run the suite and read the diff yourself before committing.
- For a step that changes a mechanism, the implementation review may be a fresh subagent's (default model), given the
  plan and the diff but not your conclusions, asked to answer "none found" rather than invent.

## Reporting

Give the user a short status between steps: what was done, the numbers, and what is next. At the end, a summary of
every step with its commit, its measurements, and whatever was postponed or left to listening.

## Tools

- `dotnet` is `~/.dotnet/dotnet`: `export PATH=$HOME/.dotnet:$PATH`.
- Build: `dotnet build Rmg.slnx -c Release --nologo -v quiet -p:UseSharedCompilation=false --disable-build-servers`,
  and `dotnet build-server shutdown` before a suite, whose idle nodes once ran the machine out of memory.
- Songs changed: `dotnet Rmg/bin/Release/net10.0/Rmg.dll --fingerprint-songs > before.txt` before the change and
  again after it, the lines that differ the songs it changed, of 256.
- Page tests: `./test.sh --page`, about 40 s, after a build of the solution.
- A second corpus: `RMG_CORPUS_OFFSET=1000000` before the tests runs them on other songs, a seed a test names then
  the corpus's moved by it; for a change that redraws many songs, or now and then, each failure a bug to fix or a
  calibration to give a wider sample, checked against the committed code first.
- Tests: `./test.sh`, after a build, in 3 GB on all the cores but two, as the machine runs other work: never
  `dotnet run --project Rmg.Tests` bare, whose corpus then counts the machine's whole memory as its own; one class,
  explicit report tests included: `./test.sh --treenode-filter "/*/*/ClassName/*" --output detailed`. `./test.sh --build ...`
  builds the tests in the cap first.
- The corpus: `TestCorpus.Stream(n)` for songs read once, `TestCorpus.Range(n)` only for songs kept,
  `TestCorpus.Measure(n, song => ...)` and `TestCorpus.InParallel`, with song counts in powers of two.
