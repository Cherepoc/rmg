# The full review: after the report

What follows the report, read when the user asks for a plan, the fixing or the record (`SKILL.md`). `$R` is
the review's folder and `$S` the skill's, as there.

## The plan and the fixing

When the user asks for a plan, group every finding into packages by what they change together (the high findings
first, then each concern), each package its goal, approach, verification and critical review (overengineering and
musicality named), written in `$R/plan/plan.md`, every finding put in its package by number. Three rules shape it:

- **The failing tests first.** The `run` findings, tests failing on the review's other songs, are the first package
  after the review's instruments, worked on a worktree of the review's commit before any package changes songs: once a
  fix redraws them, a failure may pass with its cause untraced (four findings were once decided "passes since the
  songs were redrawn, no cause found"). Each is traced to its cause and fixed, or its test set right, there.
- **Two steps a package.** A package that changes songs is planned as its behaviour, one commit counting the songs it
  changes, and then its tests and docs, the fingerprint kept: a commit changing two hundred of 256 songs at once with
  its tests beside it can be neither heard nor bisected by its parts.
- **Taste waits in a queue.** The findings of taste go to the package `listening`, not one worked in order: each is
  given its status as it is planned, "open: to ask" or "open: needs code", and asked in rounds as the user listens.
  The review is done when the other packages are, the queue listed open in the record.
- **The frame before its devices.** A genre's mistakes of the song as a whole (its solos against its sung sections,
  its lead's instrument, its forms as drawn) are planned before the taste findings of the devices inside it: a device
  asked or tuned inside a wrong frame is heard through it, and three rounds once went to a break on the tune that the
  genre's frame hid.

```
python3 $S/scripts/status.py $R assign <package> <n>...     # moving a finding to another package is assigning it there
python3 $S/scripts/status.py $R check                        # until no finding is unassigned
```

Each package goes through the implementation loop, its findings read with `status.py $R show <package>` (never from
`merged.json`, whose order is another: 44 findings were once looked up there and never worked); `status.py $R summary`
gives every package's counts, commits, songs and what is not fixed, the report per package the user asks for. Fixing
from the report's summary without a plan keeps the same bookkeeping, and every report of the fixing ends with the
findings still open, counted by `status.py $R summary` (a review's lows were once left unrecorded, the summary's groups
called the whole). As each finding is done, `status.py $R set "<status>" <n>...`, the status starting fixed, partly,
decided, kept, taste or open, and the package's commit with `status.py $R package <package> <commit> "<songs changed>"`.
A package is done only when `status.py $R check <package>` passes.

- A finding of **taste** is not a fix: it becomes a listening question (`ListeningQuestionsTest`, `?listen=`), its
  change made only once the user has heard it, built and asked by `$S/listening.md`, read before the first. A
  **mistake** is fixed.
- A genre-fit change is data in `Client/genres.json`, the presets' choices named whole (a chances choice's every option,
  so that naming one does not switch the others off).
- Every commit that changes songs reruns `ListeningQuestionsTest.Write` in the same commit, so that the listening
  file's songs are the songs.
- A **cut** is a listening question heard with and without the device. Where listeners cannot tell, or prefer it
  without, the device is taken out, its code, its choice, its tests and its presets' amounts, as a commit of its own
  that counts the songs it changes; where they hear it earn its place, it goes to `decided.md` as kept, so that no
  review proposes the cut again.
- An **architecture proposal**, a **foundations proposal** or an **idiom gap** is not a package's fix: review each as the implementation loop
  reviews a plan (overengineering and musicality named; for a gap, one mechanism over a case each) and give the user
  the verdict. An accepted one is built where what is asked covers it (all of a review, its package), else goes to `ROADMAP.md` as a
  plan (`status.py set "roadmap: <its entry>"`), a rejected one to `decided.md` with its reason (`set "decided: ..."`).
- As findings are rejected or kept on purpose while fixing, add each to `decided.md` with its reason, one line each.

## The record

Once the packages are done, run the suite at the holdout offset, songs neither the review nor its fixes have met:

```
$S/scripts/runs.sh <repo> $R --holdout               # its failures in $R/holdout/findings, triaged in the record
```

Each failure is checked against the code before the review's fixes, and a new one traced to the commit that brought
it:

```
$S/scripts/bisect.sh <repo> $R <holdout> <test method>   # in a worktree of its own; its log in $R/holdout/
```

A failure at the review's commit already is older than the fixes, a finding of the record. A new one's first failing
commit says what it is: one that changed the tests alone shows older behaviour a test now sees (a rule moved onto
songs that play the device, a larger sample), a finding of the record; one that changed code is read: a fix that broke
the song is fixed now, and one that made a trace or a rule honest (figures traced as laid, not as drawn) shows older
behaviour too. A test whose own assumption a fix made stale (a part a fix now lets play) is set right now. Of the
first review's three new held-out failures, none was the fixes' doing: one stale test and two older bugs newly seen.

Then the review's record goes in the repository, `reviews/<date>.md`, committed, its tables written by
`status.py $R record <file>`: the totals, the packages with their commits and the songs they changed, every finding
open or partly done with why, and every finding by package with what became of it. To them add, by hand:

- **The guards.** For each theme of the summary, a class of finding that came more than once, the test that now keeps
  it closed (a rule over every preset at Base 0 against a crash at a plain end, a lint of calibrations under 64 songs),
  or why none can; a theme with a guard has its checklist line in the primer or its angle narrowed or taken out. A
  guard is a test that fails when the class comes back, not a package that fixed every case: calibrations moved to 64
  songs or page tests rid of their waits keep their checklist lines until a lint keeps them.
- **The briefs.** Each mechanism the fixes added that a class of finding should now be judged against (bars asked of
  the map, keep-outs as held spans, an intro played as its source) named in the primer and its angle, so that the
  next review asks whether code uses it rather than raising the old class again.
- **The holdout:** its failures and what became of each.
- **A comparison with the last review's record**, whose statuses are brought up to date from this review (found again,
  or not, its file changed by the fixes or never), naming:
  - **fix loops:** an issue fixed one way and then back. Blame every line this review's fixes removed (`git diff -U0`
    over the fixes' range, `git blame` of the base): a removed line the last review's fixes wrote is a place to read,
    and one that undoes that fix's intent is a loop. Do the same within the review's own commits.
  - **fixes that made the next finding**, the findings found again (read each pair `compare.py` gives), and those
    decided again for want of a line in `decided.md`.
  - **the delta's reach:** the new findings in files unchanged since the last review, as `compare.py` counts them.
  - the review's own slips, such as a package committed with findings unworked.
