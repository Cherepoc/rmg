---
name: full-review
description: Review the whole codebase with many agents, every file read in full by one of them, every cross-cutting concern, every musical device and every cluster of genre presets followed by another, the suite run on other songs first, every finding verified, and a report written. Use when asked for a "full review", to "review everything", to "rerun the review", or to have agents read all of the files.
---

# The full review

A review that reads every line rather than a sample, and runs the code before it reads it. One reviewer has one context
and skims what does not fit, so coverage is made a contract: every file is given to exactly one reviewer, in slices
small enough to read whole, each reviewer accounts for every file it was given, and the accounts are checked against
the file list. Cross-cutting reviewers follow one concern each across the code, device reviewers one family of musical
devices end to end and against each other, genre reviewers one cluster of presets each; verifiers check every finding
but those of taste, and the result is a report, not commits.

**Delta or full.** A delta review slices only the files changed since the last review's commit, which take in the last
review's fixes; the angles, device families and genre clusters still cover the whole code. It is the default where the
last review recorded its commit (`review.json`). A full review slices every file: when the user asks for a full re-read,
when the last review recorded no commit, or when the last full one was more than about a hundred commits ago. Each
review's comparison counts the new findings in files the last review read unchanged; while that count stays low, the
delta reads enough.

**One agent at a time.** Launch an agent, wait for its notification, check that its file exists and parses, then launch
the next. Run several at once only where the user asked for it, and as many as they said.

A full run is about 53 slices (24 of them the tests), 10 angles, the architecture and the foundations reviewers, 6 device families
and 8 genre clusters, about 20 verifier batches, and three runs of the suite; a delta run has as many slices as changed
files fill, and neither design reviewer. Confirm with the user before starting where they did not ask for the review by
name, and ask: delta or full, whether to include the tests, which model the agents use (the current one by default: the
user chose it over a faster one, and Sonnet, tried on two slices and a verifier batch on 4 November 2026, missed two of
their three mediums and rated the third low, missed a slice's walk of the sections, the review's main theme, and
rejected a finding the fixing confirmed), and whether to run agents one at a time (the default) or several.

## The files

- **The review's folder**, outside the repository and kept between sessions: `R=~/Projects/sw/rmg-reviews/<date>`.
  The latest earlier folder there is the last review, `L`. Nothing is written in the repository until the fixes are
  done, when the review's record is (*The record*, `after.md`).
- **The briefs**, this skill's own (`S=<repo>/.claude/skills/full-review`): `primer.md` (the project, the checklist,
  the output), `angles.md` (the cross-cutting concerns, the device families, the genre clusters), `verify.md` (the
  verifiers' brief), `listening.md` (the questions of taste, for the fixing), `decided.md` (findings decided against
  or kept on purpose, which no reviewer raises again) and `after.md` (the plan, the fixing and the record).
- **The scripts**, in `$S/scripts`: `manifest.py` (the slices, the commit), `offsets.py` (the corpora), `devices.py`
  (the devices, the genre clusters, the stages), `runs.sh`, `ledger.py` (what each device costs and earns), `run_findings.py`, `coverage.py`, `verify_batches.py`,
  `merge.py`, `compare.py`, `status.py` (the fixing's bookkeeping), `bisect.sh` (a held-out failure to its commit);
  `load.py` and `areas.py` are shared.
- **The review's record**, `$R/review.json`: the commit read, the date, the mode, the offsets and the holdout.

## Phase 0: what changed, and the briefs brought up to date

The review reads a worktree of its commit, `<repo>` = `~/Projects/sw/rmg-review-wt` (`git -C <repo> checkout --detach
<commit>` first), so that work on master goes on beside it; every prompt names it, the briefs staying in the repository.

```
python3 $S/scripts/manifest.py <repo> $R --last $L    # a delta; no --last for a full review; --no-tests to leave them out
python3 $S/scripts/offsets.py $R                      # two corpora drawn afresh, and a holdout for after the fixes
python3 $S/scripts/compare.py $L $R --files           # the files added, removed and grown since the last review
python3 $S/scripts/devices.py <repo> $R               # every device by family, the presets by cluster, the stages in order
git -C <repo> log --since=<L's date> --oneline
```

The slicer cuts the source files (`.cs`, and the page's `.js`, `.css`, `.html`) into slices of about 2,200 lines by
subsystem. `devices.py` exits 1 on a genre choice, stage or preset its tables do not place, and on a name in them the
code no longer has: put each right in its tables first. The stage list the primer points to (`$R/stages.txt`) is
written by it, not by hand. Then, for every file added and every commit since the last review, bring the briefs up to
date in what no script lists: a mechanism the primer or the angles name that is gone taken out, a new concern named
where it belongs, an angle a guard test now keeps (*The record*, `after.md`) narrowed or its checklist line taken out. Read the four
briefs whole before going on.

## Phase 1: the runs

```
$S/scripts/runs.sh <repo> $R
```

It builds and runs the reports' smoke test first, stopping where it fails: the review measures with the reports, and
one that has rotted is fixed before any reviewer reads its numbers (a review once spent its first package mending
them). Then the suite at the review's offsets and the four preset reports (the fourth, `sounding.txt`, how the parts sound together), one at a time under the memory cap (`test.sh`'s: 8 GB on all the cores but four, the suite four tests at a time), every
failure run again alone at its offset, and every failure a finding (`findings/run-<offset>.json`) with its seed and
offset: category `run` for the verifiers to trace, or `flaky` where it passed alone, a test racing under the suite's
load rather than a song breaking it; and every song a report could not make, which it prints rather than fails on
(`findings/run-reports.json`). Then the device ledger, from the reports:

```
python3 $S/scripts/ledger.py <repo> $R               # ledger.md: each device's presets, plays, code, past findings, questions
```
 Runs on other songs find what reading does not: a second corpus found thirteen bugs, most of them
two devices meeting, which no reviewer of one file sees. The offsets are drawn afresh each review, as corpora fixed
across reviews are ones the fixes have been tuned to.

## Phase 2: the reviewers

One at a time (see above), every one read only (never building, never running tests).

**A slice reviewer per slice** (`$R/slices/<id>.txt`):

> You are a code reviewer on one slice of a full-codebase review. First read the primer at `$S/primer.md`, then
> `$S/decided.md`, then `<repo>/CLAUDE.md`, and follow the primer exactly. The review's folder is `$R`.
>
> Your slice is "`<id>`". Its files (repo root `<repo>`) are listed in `$R/slices/<id>.txt`. Read every line of every
> one of them.
>
> Write your JSON to `$R/findings/<id>.json`. Read only: never edit repository files, never build or run dotnet.

**A cross-cutting reviewer per concern**, the numbered angles of `angles.md` but musicality, which the device and genre
reviewers below take:

> You are a cross-cutting reviewer in a full-codebase review of `<repo>`. First read `$S/primer.md`, then
> `$S/angles.md`, then `$S/decided.md`, then `<repo>/CLAUDE.md`. The review's folder is `$R`.
>
> Your angle is number `<n>`, "`<id>`". Cover it completely as angles.md describes.
>
> Write your JSON to `$R/findings/angle-<id>.json`. Read only: never edit repository files, never build or run dotnet.

**The architecture reviewer**, on a full review only, the prompt of a cross-cutting reviewer with angle 12,
"`architecture`", as `angles.md`'s *architecture reviewer* describes: at most three proposals of another design, each
with what the current one has cost by the records' numbers and measurements, its migration and what it deletes. Run it
last of the reviewers, so that this review's runs are in `$R/run/`.

**The foundations reviewer**, on a full review only, the prompt of a cross-cutting reviewer with angle 13,
"`foundations`", as `angles.md`'s *foundations reviewer* describes: at most two proposals of another model the generator
makes music with (its rhythm, melody, harmony, form, voicing), each from counted evidence and with the experiment that
would decide it by ear, one part in one genre as a genre option asked against the current model; never machine
learning. Run it after the architecture reviewer, so that it reads the runs and that reviewer's proposals.

**A device reviewer per family** (form, harmony, lines, drums, solos, sound), as `angles.md`'s *device families*
describe, its devices in `$R/devices/<family>.txt`, the ledger in `$R/ledger.md`, its output
`$R/findings/angle-device-<family>.json`: every device end to end, and whether each earns its place, a cut proposed
only as a question heard with and without it.

**A genre-fit reviewer per cluster of presets** (`$R/genres/<cluster>.txt`), as `angles.md`'s *genre-fit reviewers*
describe; on a full review it also proposes at most two idiom gaps, devices the engine lacks, telling it so in its
prompt:

> You are a genre reviewer in a full-codebase review of `<repo>`. First read `$S/primer.md`, then `$S/angles.md` (its
> *genre-fit reviewers*), then `$S/decided.md`, then `<repo>/CLAUDE.md`.
>
> Your cluster is "`<cluster>`", its presets listed in `$R/genres/<cluster>.txt`. The reports are in `$R/run/`.
>
> Write your JSON to `$R/findings/angle-genre-<cluster>.json`. Read only: never edit repository files, never build or
> run dotnet.

## The coverage check

```
python3 $S/scripts/coverage.py $R
```

It reports the slices and angles done, the findings by severity, invalid JSON, every file a slice did not read in full
or did not account for, every device a device family did not account for, every preset its cluster's reviewer did not,
and a musical reviewer proposing more than three listening questions, three cuts or two idiom gaps. Give each gap to a fresh agent (or send the
reviewer back to cut its questions to three) until none is left: a reviewer's message that it finished is not
coverage, the lists are.

## Phase 3: verification

```
python3 $S/scripts/verify_batches.py $R              # every finding but taste; --high-medium for those alone
```

Every finding, the low ones too, as the fixing plans every one and a low finding unchecked costs more there than a
verifier here; and every `elsewhere` entry, which a reviewer noted outside its slice and which is otherwise in no table
(the half and double time named the wrong way round was raised by five reviewers this way and reached no table).
Findings of taste (cuts among them) are not sent, as reading cannot verify how a thing sounds; nor are architecture
proposals and idiom gaps. Batches
of at most 30 by area, one verifier each:

> You are a verifier in a full-codebase review of `<repo>`. Read `$S/verify.md` and follow it exactly.
>
> Input: `$R/verify/<area>-input.json`
> Output: `$R/verify/<area>-output.json`
> Read only: never edit repository files, never build or run dotnet.

## Phase 4: the report

```
python3 $S/scripts/merge.py $R                       # once: the numbers it gives are the plan's
python3 $S/scripts/compare.py $L $R
python3 $S/scripts/status.py $R init                 # the fixing's bookkeeping, plan or none
```

The merge drops the rejected and the duplicates, merges only findings that are the same issue (the same file and
category, and summaries of the same words), the most severe leading each group with every merged summary printed under
it, and writes `$R/report.md`: the totals, the listening questions ranked, the high findings in full, and every area's
findings as a table numbered by `n`, the verifier's severity with the reviewer's beside it where they differ. The
comparison names the findings new, recurring and gone since the last review, and how many of the new are in files
unchanged since it; read each recurring one before calling it a regression. Write the summary at the top of `report.md`:
what is in good shape, the high findings and what to fix first, the themes, what recurs. Give the user the report and
wait. Do not commit the review's folder or its report.

## After the report

When the user asks for a plan, the fixing or the record, read `after.md` (beside this file): the packages, their
bookkeeping with `status.py`, and the holdout run and record that close the review.
