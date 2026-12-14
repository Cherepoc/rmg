# Track editor, research 4: the engine's remaining findings

Cluster:
- feasibility M1-M5, m1-m3 and m8, m12;
- principles M1-M3, m1-m3 and m5;
- scope M4 and M5.

Read from the code at `fe19afbe`. `C/` = `Rmg.Core/Composition/`. Every finding cited was re-read in the code. Where one is
wrong or incomplete, that is said.

Two throwaway programs were run, both in the scratchpad (`leancost/`, `relay/`). They referenced the Release
`Rmg.Core.dll` and `Rmg.WebApi.dll` already built from this tree: the build postdates `HEAD`, and no tracked file has
changed. The solution was not rebuilt. The tree is unchanged but for this file.

## Summary

| # | Finding | Resolution | Size |
|---|---|---|---|
| 1 | feasibility M1, principles M1 | The lean is computed by **the planning half of `Draw` run a second time**, edit-free. It is one function, `SongPlan`, from the top of `Draw` to the lean. The second run gets the unedited carrier and no edit context, under `StateTrace.Pause()`. Its one output is a `PlaysLean`, the same value "Shape kept" gives. It runs only when edits exist, a length target exists and no lean is given. **Measured:** at most 5.3 ms a song, 4.2% of a make. Named **the one automatic hold: the shape every address stands on**. | 2b, about 1.5 steps |
| 2 | feasibility M2 | Keep "used as given". Song-level edits are not read from the unedited song: that would be hidden state, and it breaks the round trip and "Hear unedited". **Measured** on 141 songs with a target: a ±10% tempo re-lays the form in 18-23% and moves passes or bars in another 28-45%. A meter change does so in 48% and 36%. Key and darkness: 0%. Without a target: 0% for every edit. The table is corrected below. The owner is given these numbers for question 8. | none |
| 3 | feasibility M3, principles m2, m3, m5, feasibility m5, m12 | One place shape: **`Position` resolves to `{Section, Times, Bar}`**. A fill is an ordinary `Position` site. An entry without `Times` covers every appearance's line at that bar. The intro resolves under its source section with `Times = -1`, and the ending under the last appearance, past its bars. **Takes are orphaned on a changed form**, and set values are re-applied by role (3a). Keying the entry by role cannot help, because the stream's own seed holds the id. The entry key is specified as a `Seeds.Key` fold. `madeOn` ships in 2a. | 2a +0.5 step |
| 4 | feasibility M4 | A decision is decided at the address of its draw. A per-appearance draw is decided at `{Section, Times}`, and a section-level set covers every appearance, because the deeper set wins. The round trip sets every recorded draw back at its own address, and then holds. "This chorus only" stays unoffered. | none extra |
| 5 | principles M3, feasibility M5, scope M5 | **An edited corpus:** 64 preset songs, each with edits drawn from its own stream, as a group `edits/<n>` in `SongFingerprint`. So it is in the deploy fingerprint and `v=`, and `commit-measured.sh` counts it. The editor's rules run on it every suite. The musical rules run on edited songs through `RMG_CORPUS_EDITS` on alternate days. No `EditsVersion`. Cost: about +1.4 s a fingerprint run, and about 5 s on the suite. | 2a +1 step, 3a +0.5 |
| 6 | principles M2 | Feasible for line parts. A note edit is Note-depth state keyed by `NoteKey`, applied inside `Lines`' `Place`, before `QuoteHook`, the walks, doubling and the `Realizer`. Copies follow. Chords, pads and drums have no `NoteKey`. Moves by scale step and removals: 7-10 steps; adding notes and moving them in time: 4-6 more. **Recommend: phase 5 out of the plan; this design if the owner wants it.** | — |
| 7 | principles m1 | Tag every member of both enums, Song included, in one table beside each enum. The test is "every member has a tag". That is 234 entries, 71 more than planned. | +0.25 step |
| 8 | feasibility m1-m3, m8 | Energy: list it as reach. Two readers were missed: instrument switches and late entries. Swing and waltz from a meter: list it as reach; it is a rule, so it cannot be held. The first section's meter is the song's: a rule that reports itself. The trace runs only for JSON requests. The take tests need no per-take makes: about 200 makes, 2-3 s. The view is `SongViews.Make(song, rendered, trace)`. | — |

---

## 1. The length lean: its inputs, the edit-free pass, its cost, its rule

### Verified: the full input list

The lean is `length?.NearestLean(closure) ?? 0` (`C/SongDecisions.cs:393-405`). `NearestLean` tries the 25 quarter
steps from −3 to 3 and keeps the nearest (`C/SongLength.cs:32, 77-78`). Through the closure, it reads:

| Input | Where it comes from | What can edit it |
|---|---|---|
| The target | `overrides.Length`, or the genre's `Length` range drawn from `GenreLength` (`:255-256`) | song-level only |
| `SecondsOf` | the song's tempo (`:251-253`) | song-level only |
| `sectionIds`, `structure.Roles` | the form (`:260`) | song-level, or "Shape kept" |
| `DrawPlays` | the section's `Length` stream, its form facet from `Facets(id)` (the section's `Unconventionality` stream per facet), and the genre (`C/SectionGenerator.cs:666-676`) | an All take on the section |
| `sectionMeters[id].Phrases` | the song stream `SectionPhrases` by id, by the section's form facet (`:347-351`) | an All take; a meter set (3b) |
| `Deceives(PlanOf(id))` → `HarmonyOf` → `DrawHarmony` | the section's facets and energy (`GetEnergy`: the song's state with `_sectionEnergies[id]`, `C/SectionGenerator.cs:679-698`), and 22 harmony streams (`Home` … `CadentialSixFour`, `:433-552`). It also reads the plan: `IsFirst`, `Role`, `HasTonicHome` from `plan.TonicHomeSectionId` (`:333`), and `Meter`. A looping section returns the first section's harmony (`Head`, `:550-552`), which depends on the first section's harmony, meter and form (`DrawForm` → the `Form` and `Breakdown` streams, `_departs`, the instruments, `:569, 582-604`). `VerseOverRiff` also reads `_absent` | a Harmony or All take; an energy set (3a); a chord, mode or device set (3b, 3c); anything on the first section, through loops |
| `plan.Ending` → `Fading` | `formGenerator.Plan` (`:333`), from song streams | song-level |
| `lastRepeatDrawn` → `Repeats` | the `LastRepeat` song stream (`:391`) | song-level |
| `sectionMeters[id].PatternDuration` | the meter from `SectionMeter` by id (`:335-343`, with the section's feel facet, the song's meter and `departs`), times its phrases and phrase bars (`SectionPhraseBars`, `:353-356`) | an All take; a meter set |
| `IntroDuration(plan, first meter, hook meter)` | `C/SongFormGenerator.cs:161-167`. The hook comes from `HookOf(…, sectionMeters)` (`:365`), and the entries window from the first section's phrase bars (`:369-370`) | through the first section's and the quoted chorus's meters |

Two corrections to the critiques:
- **The cache is filled before the lean.** `DrawDrums` → `BreaksDown(plan)` → `HarmonyOf` (`:377`;
  `C/SectionGenerator.cs:599, 655`). So the critiques are right that a second call on the same generator returns the
  edited harmony.
- **Darkness does not reach the lean.** No mood lean touches the harmony draws that `Deceives` reads, measured: see §2.

### The design: `SongPlan`, run twice

- **Split `Draw` at the lean.** Everything from the top of `SongDecisions.Draw` to the lean becomes one private function
  `SongPlan Plan(seed, overrides, SongStreams streams, EditContext edits, ct)`. It returns what the rest of `Draw` uses:
  - the genre, facets and tracks;
  - the form, energies and mean distance;
  - `sectionGenerator` and `formGenerator`;
  - `plan`, `sectionMeters`, `swing`, `hook`;
  - `length` and `lastRepeatDrawn`.

  The lean is `Lean(SongPlan)`, the closure as it is today.
- **In `Draw`:**
  ```
  var planned = Plan(seed, overrides, streams, edits, ct);
  var playsLean = overrides.PlaysLean                                  // Shape kept: given
      ?? (planned.Length is null ? 0
          : edits.IsEmpty ? Lean(planned)                              // today's path, 0 songs changed
          : UneditedLean());                                           // the one automatic hold
  double UneditedLean() { using var _ = StateTrace.Pause(); return Lean(Plan(seed, overrides, SongStreams.Unedited, EditContext.None, ct)); }
  ```
  The drums and coverage stay where they are, after `Plan`. They are not needed for the lean and are not run twice.
- **Why the whole planning half, and not a second `SectionGenerator` alone.** It covers every input in the table by
  construction:
  - meters, phrases and phrase bars;
  - energies, the plan and the hook;
  - the facets and the loop head;
  - any input a later commit adds.

  A hand-built second generator would have to recompute the meters, phrases and phrase bars beside it and would drift.
  It is also the same split that the edited corpus needs, to read the form before making the song (§5).
- **Purity.**
  - `GenerationContext.CreateContext` makes a fresh context (`Rmg.Core/Probabilities/GenerationContext.cs:43-46`).
  - `root` is only handed to the generator (`C/SongDecisions.cs:170, 298`).
  - The section generator's caches (`_harmonies`, `_loopHead`) are per instance.

  So the second run shares nothing with the first. Under `Pause` it records nothing (`Rmg.Core/Events/StateTrace.cs:84-94`).
  With `EditContext.None` it writes nothing to `Song.Edits`.
- **One value, two sources.** `PlaysLean` is the value "Shape kept" gives (`r3-shape` §2). The automatic hold is
  "`PlaysLean` from the unedited song", and Shape kept is "`PlaysLean` given". With a lean given, the second run is
  skipped.
  - A length edit under Shape kept drops the given lean (plan §3) and so falls back to the unedited run at the new
    length. Report that through `Overridden`, as principles n6 asks, so that the user's row stays as set.
- **Songs: 0 changed.** With no edits, `Draw` takes today's path.
- **New trace point.** `TracePoints.PlaysLean` (a `double`), recorded once in `Draw`. It is needed for the rule test
  and Shape kept, and moves no draw.

### Cost, measured

- **The method.** `leancost/` makes 150 songs, 3 seeds of each of the 50 presets, on two pinned cores: one makes the
  song, the other samples the trace's entry count with timestamps. The window from the call to the first
  `Section unconventionality` entry is everything before the first section is made:
  - the song's draws;
  - the drums, coverage and every section's harmony;
  - the lean.

| | mean | median |
|---|---|---|
| a whole make | 127.0 ms | 96.7 ms |
| the call to the first section (an upper bound on `Plan`) | **5.3 ms (4.2%)** | 4.7 ms (4.5% per song) |
| of which, the song's draws up to the intro plan | 3.5 ms | 2.4 ms |
| of which, drums, coverage, harmonies and the lean | 1.8 ms | 1.4 ms |

- **The second run** costs `Plan` without the drums: under 5.3 ms, about 3-4% of a make. It is paid only when edits
  exist, a target exists and no lean is given.
- `r3-shape`'s guess of "a few ms" holds. The plan's test-time table should carry it.

### The rule tests

1. **The hold.** On every edited-corpus song (§5), the traced `PlaysLean` with the edits equals the traced `PlaysLean`
   of the same request without them. The corpus is preset songs, so most have a target.
   - The plain 256 have none: `Genre.None` names no `Length` range (`C/Genre.cs:162-170`), so their lean is always 0. A
     test on them would prove nothing.
   - Add three direct cases on 64 preset songs each: an All take on the first section, an energy set on the chorus (3a),
     and a meter set on the chorus (3b).
2. **The shape** (the plan's rule, unchanged). A section edit leaves the form and every other section's passes, bar
   count and meters as they were.

### Naming

- Replace the plan's "No automatic pin" with: **"One automatic hold: the plays lean is read from the song as the seed
  drew it, because the shape is what every address (sections, appearances, bars, letters, fills) stands on."**
- The Shape kept row's help says it: "Your section edits never change how often the other sections play."
- **Nothing else is held.** The mean distance, swing and late entries are music and are shown as reach (§8). Only the
  substrate of the addresses is held.

---

## 2. The length target's reach

### Measured (`relay/`)

- **The songs.**
  - 141 songs with a target: 3 seeds of each of the 47 presets with a `Length` range.
  - 41 without one: 32 with no genre, and 3 seeds each of reggae, dub and orchestral.
- **The comparison.** Each song made again with one song-level value given. The result compares:
  - the traced `Song form`;
  - each section's `Section length` × `PatternBarCount`, for the same form.

| Edit | With a target: form re-laid | With a target: same form, passes or bars changed | Without a target: either |
|---|---|---|---|
| Tempo ×1.1 | 23.4% | 27.7% | 0% |
| Tempo ×0.9 | 18.4% | 45.4% | 0% |
| Tempo given equal to the drawn one | 0% | 0% | 0% |
| Meter, the next option | 48.2% | 35.5% | 0%, bar counts included |
| Intensity +0.5 | 7.1% | 12.1% | 0% |
| Darkness +0.5 | 0% | 0% | 0% |
| Key +2 | 0% | 0% | 0% |

- **Conventional forms:** 118 of 141 songs with a target, and 33 of 41 without.

### Recommendation: keep "used as given"; offer the old shape

**Reading the tempo or meter from the unedited song is rejected.**
- **There is no unedited tempo to read.** The tempo and meter are settings (`SongOverrides`), not edits. The engine sees
  only the new value. Holding the old one would need the page to send it: that is "Shape kept" (`Form` plus
  `PlaysLean`) under another name, hidden.
- **It breaks "drawn or given".** A given tempo with a target must meet the target at the tempo played
  (`SecondsOf`, `C/SongDecisions.cs:253`). Planning the form at another tempo misses the length the user also set.
- **It breaks two of the plan's rules.**
  - "Hear unedited", the same settings without edits, would play another form than the edited song's.
  - The round trip would fail: setting the drawn values back as edits would change which tempo the form reads.

**What changes is the data and the default.**
- **The page detects a re-lay; it does not predict it.** The answer carries the form, and the page compares it with
  `madeOn` (`r3-shape` §2). The answer also carries `lengthTarget` (seconds or null), for the help text. The page
  needs no list of which controls re-lay.
- **Owner question 8, with numbers.** With section edits present, a tempo nudge re-lays the form about one time in five
  (orphaning every section take, §3). It moves passes or bars about two times in five more. A meter change does one or
  the other five times in six.
  - On that evidence I now recommend **keeping the shape by default while section-addressed edits exist**. The page
    adds "Shape kept" (`Form` and `PlaysLean` from the song heard) to a song-level change, as a visible row with
    "Let the song re-plan its form", and the change is still heard.
  - The other default (hear the new form, then offer "Keep the old form") stays the fallback if the owner prefers it.
  - Under Shape kept with a meter change, the bar counts hold: 0 of 41 songs without a target changed passes or bars.
    `DrawPlays` and the phrase draws read no meter.

### The classification, corrected

"Shape" means the form's ids and every section's passes and bar counts.

| Song-level edit | With a target (47 of 50 presets, or any given length) | Without a target |
|---|---|---|
| Key, swing, drum pieces, darkness | keeps the shape | keeps the shape |
| Tempo | **may re-lay** (measured) | keeps (measured) |
| Meter | **may re-lay** (measured); bar lengths always change | keeps ids and bar counts (measured); bar lengths change; a hook intro may drop (`HookOf`) |
| Mood intensity | **may re-lay** (measured; it leans `Tempo` and `TempoBand`) | keeps (measured) |
| Mode (`Scale`) | keeps the form; passes may move through the first section's harmony and its loops (`Deceives`, `_songScale`, `C/SectionGenerator.cs:437`) (guess) | a deceptive pass in the first section and its loops may move (guess) |
| Parts in or out | the riff re-lays (`hasRiff`, `C/SongDecisions.cs:260`); passes may move through the intro (`!absent.Contains(Drum)` → the intro plan → `IntroDuration`) and the verse-over-riff loop | the riff re-lays; others keep, but the intro may change |
| Length | re-lays | adds a target, so re-lays |
| Experimental, a facet, the genre | may remake everything | may remake everything |

The shape tests follow this table: on songs with no target, "keeps" is asserted for tempo, meter and mood. On genre
songs, either the re-lay or, under Shape kept, the held shape is asserted.

---

## 3. Addresses

### One place shape: `{Section, Times, Bar}`

**Verified.**
- `PlaceKey(p) = Key(IndexAt(p + 1e-9), round(offset × 96))` (`Rmg.Core/Songs/SongMap.cs:114-118`).
- `IndexAt` gives the last section starting at or before `p`, and −1 before the first (`:31-44`).
- Every fill line is hashed through it (`C/FillGenerator.cs:124-131`).
- Section lines sit at the start of a section and at each phrase's end (`:186-213`).
- The ending's lines sit at `end` and at `end + held` (`C/SongFormGenerator.cs:339-341, 365`). They resolve to the last
  index with an offset at or past its duration.
- An entries window before the origin has lines at index −1 (`:289-309`).

**Resolution.** The carrier's `Position` overloads keep today's `PlaceKey` for the seed and hand the takes this place:
- `Section = Sections[i].SectionId`, `Times = TimesBefore(i)`, `Bar = Sections[i].BarOf(p)`, where
  `i = IndexAt(p + 1e-9)`. `SectionSpan.BarOf` exists (`SongMap.cs:253`) and counts a hair early as the bar it is at.
- **The ending.** Its lines are at or past the last appearance's end, so `Bar ≥ BarCount`. Both lines are addressed,
  each by its own bar. The ending is made of the last section (`CreateEnding(sections[^1], …)`, `:323-325`).
- **The intro (index −1).** It resolves to the section the intro plays as, `Map.Intro.Source` (`SongMap.cs:219-220`; the
  hook's chorus or the first section), with `Times = −1` and `Bar` counted from the intro's start in that section's
  meter. This follows CLAUDE.md: "a part … made from another … is treated by every stage as its source is". An entry
  `{Section}` with no `Times` reaches the intro's lines. An entry `{Section, Times ≥ 0}` does not.
- **Offset is dropped from `TakePlace`**, with its `Check` rule. `Bar` comes in at depth 3, beside the letter. `Check`
  adds "Bar without Section".
- **A fill is an ordinary `Position` site.** "Another fill here" is `(Drums, {Section, Bar})`, and it covers that bar's
  line in every appearance of the section. This keeps "an edit to the chorus is to every chorus" with no exception
  (feasibility n6). Each appearance's new fill is its own draw, because each line's stream seed differs (`PlaceKey`).
  - Adding `Times` would give "this chorus only". The wire accepts it, and the page does not offer it.
  - It also rolls the drum ornaments in that bar (`C/DrumOrnaments.cs:77`, tagged Drums), which flam inside the fill.
    That is wanted.
- **What survives.**
  - The bar index survives a meter edit that keeps bar counts: every meter edit without a target, and every one under
    Shape kept (§2).
  - It survives every other section's edit.
  - A bar past the appearance's lines orphans the entry.

### Takes on a changed form: orphaned. Sets: re-applied by role (3a)

- **Why keying the entry by role cannot help.** The take seed is `Derive(Derive(S, TakeDomain), Key(entry, n))`. `S`
  is `Derive(Derive(root, sectionId), stream)` (`C/SectionGenerator.cs:208-220`). On a new form the chorus has a new
  id, so `S` is already another chorus. Its take 0, the "original", is a different draw too. A take means "this draw I
  heard", and no entry key brings it back.
- **The one thing that would help** is keying section streams by role in conventional forms. This is an owner question
  (Q1 below), because it changes every conventional song once.
  - The measured share is 118 of 141 songs with a target and 33 of 41 without, so about 80% of the 256 (guess).
  - It also needs the song streams placed by section id (`SectionMeter`, `SectionPhrases`, `SectionPhraseBars`,
    `SectionKey`, the fill feet) re-keyed alike.
  - The section energies would still be redrawn, because they come from one `Dynamics` context over the form
    (`C/SongDecisions.cs:269`).
- **Adopted** (principles m5): on a changed form, every take addressed below the song is orphaned, with "the form
  changed: this is no longer the take you heard". The page keeps the orphans until they are removed, so "Keep the old
  form" brings them back (principles m4). A `{Role}` take across the song is not section-addressed and stays.

### The entry key (principles m3)

The entry key is stable and 64-bit, with no `GetHashCode`:
```
const long Absent = long.MinValue;
static long EntryKey(TakeEntry e, long n)
{
    var k = (long)e.Concern;                           // Concern has explicit values, never renumbered
    k = Seeds.Key(k, e.Section ?? Absent);
    k = Seeds.Key(k, e.Times ?? Absent);               // −1 is the intro
    k = Seeds.Key(k, e.Role is { } r ? (long)r : Absent);
    k = Seeds.Key(k, e.Letter ?? Absent);
    k = Seeds.Key(k, e.Bar ?? Absent);
    return Seeds.Key(k, n);
}
```
- `Seeds.Key` is SplitMix64 and platform-stable (`Rmg.Core/Probabilities/Seeds.cs:5-22`).
- `TrackRole`'s numbers already bear seeds (`PartTracks` by `(int)role`, `C/SongDecisions.cs:206`). Give it and
  `Concern` explicit values, so a reorder fails review rather than moving links.
- **The entry stays in the key.** Without it, a song-wide drums take 2 and a later whole-chorus take 2 would give the
  chorus the same drums, so a roll of the chorus would not change them.
- **The test.** The edited corpus's fingerprint, made in two processes, is equal. A separate cross-process test is not
  needed.

### `madeOn`: in 2a

- **2a.** The request carries `madeOn` (`SectionIds`, roles, `Pass`) whenever a section-addressed edit exists. If the
  form in force differs, **every** section-addressed edit is orphaned, which in 2a means every take below the song.
  This settles feasibility m5: a free form can no longer land an edit on another section silently.
- **2b.** Nothing to add, because takes are never re-applied.
- **3a.** Set values on a changed conventional form are re-applied by role and reported. A `Free` section's set is
  orphaned (`r3-shape` §3).
- Under Shape kept, `Form` equals `madeOn`.

---

## 4. The round trip with per-appearance values

### Verified

These are drawn per appearance:
- **Rests.** Appearance 0 takes the section's `FirstRests`, which the drum planning also reads
  (`C/SectionGenerator.cs:99, 227`). Later appearances draw their own from `Derive(ArrangementSeed, appearance)`,
  intersected with the rests before (`:1329-1333`).
- **Texture.** Every appearance draws it, the first included (`:1358`).
- **Solos.** Drawn by `AppearanceKey` (`C/SongDecisions.cs:479, 489`).
- **A section's tempo.** Drawn by appearance, as a chain: kept, modulated or its own (`C/SectionTempo.cs:61-90`).
- **A part's instrument.** Planned per appearance (`InstrumentsOverTime.Plan`, stage 5).

These are section-level:
- energy (`:269`), passes, meter (`:335`), chords and mode (`HarmonyOf`);
- the section's own key (`SongStream.SectionKey` by id, `C/SongStages.cs:290`). The key lifts are per appearance, but
  they are not a section value.

### Resolution: decide at the address of the draw

- **Every `Decide` call passes the address its draw belongs to.** A section's draw is decided at `{Section}`, an
  appearance's at `{Section, Times}`, and a part's in an appearance at `{Section, Times, Role}`. Appearance 0's rests
  are decided inside `FirstRests` at `{Section, Times = 0}`, so the drums see a set value.
- **The lookup is the takes' matching rule.** The deepest set covering the address wins: `{Section, Times}` over
  `{Section}`. So a section-level set (the only kind the page makes) applies to every appearance, as plan §5 says. The
  rules after it still act and report overrides: rests intersected with those before, held parts, a solo's rests.
  "This chorus only" is the same call at `{Section, Times}`. The wire accepts it, and the page does not offer it.
- **The rule, restated:** "Every value the song drew, set back at the address it was drawn at, makes the identical
  MIDI." The test reads `Song.Edits`' record `(decision, address, drawn)` and sends each back as a set. It does not
  need a list of which decisions are per appearance. Shape kept is included.
- **What the page shows.** A per-appearance decision's row at section scope shows "varies: 3 of 4 choruses play the
  bass" when the drawn values differ. Setting it makes them alike. That is one string, from the record.

---

## 5. Edited songs: a corpus, the fingerprint, the rules

### The design

- **The corpus.** `SongFingerprint.EditedSeeds = 64`. Seed `s` is played in preset `s mod 50`, so 61 of 64 have a
  length target and the hold (§1) is exercised.
- **The edits.** `SongEdits.Draw(seed, plan)` draws each kind from a stream of its own:
  `Derive(Derive(seed, EditsDomain), kind)`. So a kind added later leaves the others' draws alone (CLAUDE.md,
  Streams). It reads the form and the parts from `Plan` (§1), about 3-5 ms, not from a made song. Per song:
  - one section take, with its concern drawn from All, Harmony, Drums and Arrangement;
  - one part-in-section take;
  - one part-across-the-song take;
  - one fill take, `{Section, Bar}`, with the bar drawn from 0 and the first phrase line;
  - one letter take (letter 0);
  - take numbers drawn from 1-4;
  - from 3a, two set values a song, one in two of them a device set crossing a song gate (scope M5).

  An edit that does not resolve is orphaned, as it would be for a user.
- **The fingerprint.**
  - `Compute` hashes the group after the others. `ComputeBySong` lists it as `edits/<n> <hash>`.
  - The deploy fingerprint (`deploy.sh:179-183`) then moves when an edited song does, so `v=` warns.
- **`commit-measured.sh`.**
  - Count the group apart from the others: `edited() { grep '^edits/' "$1"; }`, with `others` leaving those lines out.
  - The message becomes "…; 0 of 256 songs changed (0 of 463 others, 3 of 64 edited)".
  - CLAUDE.md's "Songs change on purpose" gets the three counts.
- **No `EditsVersion`.** The group catches what principles M3 and feasibility M5 name:
  - the entry key;
  - precedence;
  - canonical form;
  - how a set is applied;
  - a new tag on a sampled stream.

  A hand-bumped number would rely on discipline for the same thing. Coverage is a sample, but 64 songs × 5-7 edits
  reach every edit kind dozens of times.
- **The editor's rules** run over the 64 on every suite:
  - round trip;
  - used as given;
  - locality;
  - the hold and the shape;
  - determinism;
  - orphans.
- **The musical rules on edited songs** (scope M5).
  - `TestCorpus` gets `RMG_CORPUS_EDITS=1`. Its `Generate` then gives every song it makes the edits drawn for its seed,
    with `madeOn` from `Plan`. This applies to the plain and the preset songs alike.
  - No rule test changes.
  - `test.sh` sets it on **alternate days** with the day's offset, odd day numbers edited. That keeps a failure's
    diagnosis to one cause: the seed, or the edits.
  - A failure is checked against the committed code as today, and recorded under *Older rule failures*.

### Cost

- **Fingerprint.** `--fingerprint-songs` took 14.7 s for 726 songs on 28 cores, measured. 64 edited songs at about
  1.1 makes each add about **1.4 s** a run, and `commit-measured.sh` runs it twice.
- **The editor's rules on the suite.** About 6 makes a song (round trip, determinism, two for locality, two for the
  shape) × 64 is about 400 makes. At 0.13 s each on 14 cores, that is about **4-5 s**.
- **An edited day.** Each song costs `Plan` once more (3-5%) and the hold's second `Plan` (3-4%). So the suite is
  about **+7%** on those days.

---

## 6. Notes as state, keyed by `NoteKey`

### Verified

- **`NoteKey`.** `NoteKey = Key(Key(barPatternSeed, beat.Source), beat.Slot)`, never 0 (`C/LinePattern.cs:496-500`). It
  is set on each beat's note state with its `LineStep` and `LineTurn` (`:88-105`). It is an additive `long` kind
  (`C/CompositionStateKinds.cs:46`).
- **It is stable under repetition.** Every bar of the same letter, in every appearance, carries the same keys, so a
  note edit keyed by it is to every repetition: "every chorus", in the letter's bars.
- **A mutated note gets a new key** (`LinePattern.Mutate`, `:445-470`), as do walks, fills and figures
  (`C/LineFills.cs:227`, `C/Figures.cs:657`, `C/SongFormGenerator.cs:756`). So an edit does not reach an improvised
  appearance's mutated note. That is reach to show, not an error.
- **Line notes are placed** in stage 15, `Lines` (`C/SongStages.cs:465-499`): `LinePattern.Place` gives each note a
  scale step above its chord's root. Then, in order:
  - `QuoteHook` copies the hook intro's line inside the same `Place` (`:471-472`);
  - the walks follow (`LineFills.Apply`);
  - reharmonisation is decided under the placed melody;
  - doubling copies at stage 22 (`LineDoubling`; the riff twin is a doubling, `C/LineDoubling.cs:116`);
  - the `Realizer` runs at stage 34;
  - the hook intro's notes are copied at stage 48.
- **No `NoteKey` (0)** on chord and pad parts, on restrikes (`C/SectionGenerator.cs:1514`) and on drums.

### Design, if wanted

- **The edit.** `{Section, Role, NoteKey}`. `Section` is for display and orphaning. The key itself is song-unique to
  2^-64.
  - **Move:** `+k` scale steps, an additive `ScaleStep` layer at Note depth. It stays in the scale, so "every note in
    its chord's scale" holds.
  - **Remove:** drop the event.
- **Where it applies.** It is applied in `Lines`' local `Place`, right after `LinePattern.Place` and before `QuoteHook`.
  So the hook intro, the walks into it, reharmonisation, doubling, the twin and the `Realizer` all follow, as CLAUDE.md
  requires. A key that is gone is orphaned.
- **The page.** It needs each note's key. The view carries per-cell notes with keys (about 2,500 notes, 16 bytes each),
  and the piano roll edits by key.
- **Size.**
  - Move and remove on line parts: about **7-10 steps**. That is the engine (2-3), the view's note keys (1), the page's
    note selection, keys and badges (3-4), and tests (1-2).
  - Adding notes and moving them in time need a new key (bar pattern, beat) and the rhythm's rules: **4-6 more**.
  - Chords, pads and drums need keys of their own (by bar pattern and slot): **3-4 more**.
- **Recommendation: principles M2's (b).** Move phase 5 to "Left out". Owner question 6 becomes "wanted?", with this
  design and size as the answer if yes. The final-stage patch is not planned.

---

## 7. Explicit concern tags for every stream (principles m1)

- `SongStream` has 158 members (`C/SongGenerator.cs:163-331`) and `SectionStream` 76 (`C/SectionGenerator.cs:1542+`),
  so 234 in all.
- **The tags.** The plan tags 163. Tagging the remaining 71 as `Song` is 71 one-word entries in the same table beside
  each enum.
- **The test** is "every member of both enums has a tag" (`Enum.GetValues`). It is AOT-safe and needs no attribute
  reflection.
- **Optional:** a switch expression with no discard arm, plus `CS8509` in `WarningsAsErrors`, would make a missing tag
  fail to compile. Whether `CS8509` already fires elsewhere was not checked, because the build was not rerun. The test
  is enough.
- **Cost:** about a quarter of a step, in 2b. The silent default is gone.

---

## 8. Minors

- **An energy set moves other sections (m1).** Verified: `MeanDistance` over every section's energy
  (`C/SongDecisions.cs:306`) leans each section's drum moves (`C/SectionDrumGenerator.cs:160`). Two readers were
  missed:
  - **instrument switches**, `InstrumentsOverTime.Plan` taking the mean over the appearances' energies
    (`C/InstrumentsOverTime.cs:206`);
  - **late entries** (`C/SongDecisions.cs:441`).

  **Resolution: reach, not a hold.** A set energy changes the song's contrast, and reading it there is reading what the
  decision is about. Holding it would be a second automatic hold, of music rather than of the addresses' substrate. Add
  one row to the couplings: "an energy set: other sections' drum moves, instrument switches and entries".
- **Swing and waltz from a section meter (m2).** Verified: both read every section's meter (`:359-362`). `Heaviest`
  caps the amount so that no meter's shortest note plays under 0.1 s (`C/Groove.cs:224-275`). That is a rule, so it
  cannot be held. Add "swing and waltz, from a section's meter (an All take or a meter set)" to the couplings.
  - **The first section always plays the song's meter** (`id == sectionIds[0]`, `C/SectionMeter.cs:45`). Make it a rule
    after `Decide` that reports the override, with "set the song's meter instead".
- **The trace only for JSON (m3).** At `Rmg.WebApi/Songs/SongEndpoints.cs:92`, wrap `GenerateSong` in
  `StateTrace.Start(explains: false)` when the request accepts JSON. It runs in the request's flow after the queue, and
  `Current` is per flow (`StateTrace.cs:50-78`). The view is built after `Render`, as
  `SongViews.Make(song, rendered, trace.Entries)`. If every `generate()` takes JSON (feasibility m7), every page song
  pays the trace's 0-3% (`r3-engine` §5).
- **The bar table needs the rendered song.** Verified. The seconds come from `rendered.TempoTimeline` (rubato, ramps,
  ritardando), as `SongDescriptions.Of` does (`C/SongDescriptions.cs:24-31`), and the bars from `Song.Map`.
- **The take tests' cost (m8).** The carrier records every `(stream, place) → seed` it hands out, behind a test hook.
  - **Disjoint:** one make per song (64), then every `T(S, n)` for `n` in 1-4 and the entries drawn, checked against
    the set of every `S`. That is set work, about 10^6 lookups, with no makes.
  - **Locality:** 1-2 random entries per song, each one make, about 128. A seed changes only where the entry covers
    its place. The edited corpus's own draws can serve.
  - **Total:** about 200 makes, **2-3 s**, not the 10^4 makes of `r2-rolls`.

---

## Measurements

| What | Result | How |
|---|---|---|
| `Plan` (everything before the first section), upper bound | 5.3 ms mean, 4.2% of a 127 ms make; 4.7 ms median | `leancost/`: 150 preset songs, the trace's entries timed by a sampling thread, two pinned cores |
| Song-level edits re-laying the form, with a target | tempo ±10%: 18-23% re-laid, 28-45% passes or bars moved; meter: 48% and 36%; intensity +0.5: 7% and 12%; darkness, key: 0 | `relay/`: 141 songs |
| The same without a target | 0% for every edit, bar counts included | `relay/`: 41 songs |
| Conventional forms | 118 of 141 with a target, 33 of 41 without | `relay/` |
| Presets with a length range | 47 of 50 (not reggae, dub or orchestral) | `genres.json` |
| `--fingerprint-songs` | 14.7 s for 726 songs on 28 cores | `Rmg.dll`, Release |

## Guesses (not verified)

- The second `Plan` without the drums costs about 3-4% of a make. Only its upper bound, 4.2%, was measured.
- Section streams keyed by role would change about 80% of the 256 songs, by the conventional share measured on 182.
- Mode (`Scale`) and parts edits move passes with a target. Read from the code, not measured.
- 64 edited songs × 5-7 edits cover every edit kind many times over. Not counted.
- `CS8509` as an error may already fire in existing switches. Not built.
- The view's note keys cost about 40 KB a song before compression.

## Questions for the owner

1. **Key conventional sections' streams by role?** It is one deliberate change of about 80% of songs. Then a re-laid
   form (one tempo nudge in five, with a target) keeps each section's own draws and its takes, and takes are re-applied
   for real. Without it, takes are orphaned on a form change (planned).
2. **With section edits present, should a song-level change keep the shape by default** (recommended now, on §2's
   numbers), or play the new form and offer the old one (plan v3)?
3. **The intro's lines under its source section** (`Times = −1`), so that a roll of the first section's or the quoted
   chorus's drums reaches the intro's fills (recommended)? Or reached only by song-wide rolls?
4. **A fill roll covers that bar in every appearance** (recommended: no exception to "every chorus"). Or only the
   appearance clicked?
5. **Edited-song rule runs on alternate days** (recommended), or every day, at about twice the suite's time?
6. **Phase 5:** move it to "Left out" (recommended). If wanted, it is the `NoteKey` design: 7-10 steps for moving and
   removing notes on line parts.
