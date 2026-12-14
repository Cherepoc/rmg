# c7: feasibility of plan v7 against the code at HEAD

Lens: whether what v7 added or changed can be built as written, checked against `fe19afbe`. Read: `CLAUDE.md`,
`plan.md` (v7), `interaction.md`, `01-facts-engine.md`. `r5-form`, `r6-form` and `r6-choices` were opened only to check
cited claims. Nothing was built or run. `C/` = `Rmg.Core/Composition/`.

**Count:** 0 blockers, 2 majors, 8 minors, 6 nitpicks.

## What holds (checked, none found)

- **Phase 0 (b).** `SectionEnergy.GenerateSections` draws one `own` spline value per section from the shared
  `dynamicsContext` in id order (`C/SectionEnergy.cs:91-116`, `OrderBy` at `:94`), after `GenerateSong` drew from the same
  context (`C/SongDecisions.cs:265-269`). The recurrence and arc builders add constants. Moving `own` to a stream per
  `SectionKey` is local.
- **Phase 0 (c).** `PlaceKey` is `Key(index in Sections, offset)` (`Rmg.Core/Songs/SongMap.cs:114-118`). Its users are
  fills, drops, key changes, bends and pinches, drum ornaments, loose figures and line runs (`C/FillGenerator.cs:130`,
  `C/SongFormGenerator.cs:425-428`, `C/KeyChange.cs:277`, `C/Expression.cs:975, 1008, 1044`, `C/DrumOrnaments.cs:77`,
  `C/Figures.cs:549`, `C/LineFills.cs:113`). Every appearance-wise draw in Assemble goes through it, including the
  drops' three seeds. No stage keys a stream by raw appearance index: every such site goes through
  `AppearanceStream` or `PlaceKey`.
- **Phase 0 (a) and `SectionKey`.** The section streams all pass through `StreamSeed` (`C/SectionGenerator.cs:208-220`),
  and the section facets through `Facets(id)` (`:673-676`). The song streams placed by section are the ones the plan
  counts (`Pushes`, `SectionKey`, `Polymeter` ×2, `FillFeet`, `Expression`, `InstrumentsOverTime`, `InstrumentFamilies`,
  `CallAndResponse`, `StopTime`, `EnsembleHits`, `Figures`, `FiguresUnderSolos`, `Strums`, `FigureSounds`,
  `MutatingSections`, `BrokenPulse`, `SectionPedal`, `InnerLines`, `Suspensions` ×2, `Ghosts`, plus `SectionMeter`,
  `SectionPhrases`, `SectionPhraseBars`, `ShortBars` in `Draw`). No other `Seeds.Key/Derive` takes a section id. The
  `~(long)role` namespace keeps role keys negative and Free ids at 0 or above, so they cannot collide, including in a free
  form with an intro or outro (`C/SongForms.cs:166-179`).
- **The base/order rule in `Draw`.** All 28 `sectionIds` readers in `C/SongDecisions.cs:262-621` are as `r6-form` §1.2
  classifies them, and about 12 switch to the base. The arc-plus-step algebra holds: `AppearanceStep` is
  `c·Arc·2·(place − avg)` (`C/SectionEnergy.cs:39-42`) and the arc is `c·Arc·(2·avg − 1)` (`:108`).
  `formGenerator.Plan` reads only `ids[^1]` and draws nothing by id (`C/SongFormGenerator.cs:101-140`).
  `SectionMeter.Generate` reads `sectionIds[0]` as the place it is (`C/SectionMeter.cs:45`). The stages read
  `song.Structure` only for `Roles` (`C/CallAndResponse.cs:26`, `C/SongStages.cs:278, 376`), never as the order. So "2a
  changes no stage file" holds.
- **Coverage reads the base, and `LandTheUnheard` catches what that misses.** `LandTheUnheard` lands every song drum
  with no note outside stop time, once, on a landing or a line (`C/FillGenerator.cs:151-177`). Its doc names the
  DrumCoverage case, and `DrumCoverage`'s own doc points back to it (`C/DrumCoverage.cs:6-13`).
- **`Base` carrying the structure exactly.** `SongStructure(SectionIds, Roles, Pass)` (`C/SongForms.cs:47`) is all that
  `SongForms.Generate` returns. The intro, outro and riff-section ids are in it (`:176-198`).
- **`SectionTrack` at depth 3 changes no song.** Every depth in `Rmg.Core`, `Rmg.WebApi` and `Rmg.Tests` names a
  constant. No `LayerValue` is built from a literal. The comparisons are `MaxBy`, equality, `< Note` and `== / != Note`
  (`Rmg.Core/Events/StateKinds.cs:147-149`, `C/Pushes.cs:94`, `C/Realizer.cs:116, 338, 358`), plus test asserts against
  constants (`Rmg.Tests/DrumKits/DrumRolesTest.cs:27`, `Rmg.Tests/Grooves/PinnedDrumTest.cs:46`). Each keeps its order
  under the renumbering.
- **`Of(set) + Of(inherited, −1)`.** `GenreRhythm.Of` already applies `sign` to all six states, the stepped ones
  through `Step` (`C/GenreRhythm.cs:58-74`). `DrumRoles.SectionPart` already uses that form (`C/DrumRoles.cs:250`). Each
  term rounds by itself, so a set equal to the inherited value adds nothing.
- **The tail's identity.** `r5-form` §3 gives the last repeat and the fades ordinals after the base's, so they never
  collide with a dropped ordinal (see n4: the plan should carry this).
- **Sizes add up.** The phase rows sum to 87.5-117.5 and the smallest editor to 36.5-48.5, matching the plan's "88-118"
  and "37-49".

## Majors

### M1. The `Appear` split leaves out how a line is placed, which takes the appearance number as a seed, a "first" test and an ordinal

**Evidence.**
- The plan (§4, "Identity and place") and `r6-form` §3 split `Appear`'s `appearance` into an identity seed and
  `isFirst`, and look only at the rests and texture (`C/SectionGenerator.cs:1329-1358`).
- The same `int appearance` is also passed on to `Appear(int appearance, double improvisation)` (`:1392`, and the
  solo branches at `:1367, 1371, 1390`). That passes it to `SectionLine.Appear` as `line.Appear(appearance, …)` or as
  `line.Appear(pairs * appearance + pair, …)` (`:1417-1419, 1425`).
- In `SectionLine.Appear` (`C/LinePattern.cs:572-597`) it is three things:
  - a seed: `Derive(Seed, appearance)`;
  - a place rule: `appearance > 0` gates all improvisation, since "the first time as they were made";
  - a rhythm key: `rhythmKeys` holds `appearance`.
- `pairs * appearance + pair` is ordinal arithmetic that assumes dense ordinals 0, 1, 2…

**What goes wrong.**
- A copy's identity is `Seeds.Key(ordinal, copy)`, a `long`, which does not fit the `int` parameter.
- If a builder passes the identity through unchanged, the "first time as made" gate follows identity, not place:
  - a later chorus moved to the front plays improvised;
  - the base's first chorus, moved later, plays exactly as made.

  Both contradict "first, last, before and after follow its place".
- If a builder passes the place index instead, every moved appearance's melody redraws.
- Either way the shape rule's "each kept appearance keeps its section's own decisions" fails on the melody, and the
  plan never says which is meant.

**Fix.** Make the split say what each use reads:
- `line.Appear` takes a seed key and the flag `improvises = !(isFirst && pair == 0)`.
- For copy 0, the key is today's `pairs * ordinal + pair`, so no song changes.
- For a copy, the key is `Seeds.Key(Seeds.Key(ordinal, copy), pair)`.
- `rhythmKeys` takes the same key.

Add these sites to 2a's engine step, and add a rule test that a moved appearance's melody keeps its notes (the moved-first
case excepted).

### M2. Setting a part's feel collides with the bars' own feel changes, which read the same option outside `Decide` and win at a deeper depth

**Evidence.**
- RF sets `feel.<part>` per section as a Layer at `SectionTrack` depth (`r6-choices` §1.3, §6 step 4).
- Every bar then draws a change of the feel it came to, from the part's own feel pool:
  - `feelPool = … GenreChoices.PartFeels[own] …` (`C/PatternGenerator.cs:236`);
  - `Feels.DrawChange(…, Feels.Of(stateMap), …, _genre, feelPool)` (`:237`), which reads
    `genre.Pool<int>(PartFeels[part])` (`C/Feels.cs:85`);
  - the result is merged at **`StateDepths.BarPattern`** (`C/PatternGenerator.cs:238`), which is depth 4 after the
    renumbering.

**Two consequences.**
1. **The completeness rule as written throws on the slice's own family.** `r6-choices` G6 lists `:236` (`Names`, allowed)
   but not `:237`. That is a `Pool` read of a settable option at bar level, outside any deciding call. Under "the genre
   readers throw when a settable option is read outside its deciding call" (plan §7), it throws in every song whose genre
   names a part feel. Choosing what that read is, a second deciding call at the bar-pattern address or an allowed
   "variation pool" read, is a design decision the plan does not make.
2. **"Used as given" fails silently.**
   - In the bars that draw a change, the drawn bar feel (depth 4) beats the user's set (depth 3).
   - The set's reports list only a lead's feel and a pinned part (`r6-choices` §6 step 4), not bar changes.
   - The used-as-given rule test then either fails or has to be loosened ad hoc.

**Fix.** Decide in RF step 4, and write it into plan §7, either way:
- **Option A:** a set feel suppresses the part's bar changes in that section. The bar change's draw is still made, so
  nothing moves, and the read becomes a token read under the feel entry.
- **Option B:** the bar changes stay as variation around the set, reported as "changes for a bar now and then".

Name `Feels.DrawChange` in G6's list of the family's reads.

## Minors

1. **"The base first section" (§6, Loops) contradicts §4.**
   - §4 defines *base* as the form as drawn, and lists "the loop source" among the first-section exceptions, which
     follow place, that is the order.
   - In the code, `_loopSource` and `_loopHead` are written by `plan.IsFirst` (`C/SectionGenerator.cs:419, 568`).
     `PlanOf` takes `IsFirst` from the order (`r6-form` §1.2, row 376).
   - `r6-form` §4 means "the order's first section, as variant 0". Read literally, §6 gates the loops on
     `Base.SectionIds[0]`.

   **Fix:** "written only by the first section's own (variant 0) generation, the order's first, which is always made
   first".

2. **`GivenForm(Base, Pass, Order?)` carries `Pass` twice.**
   - `SongStructure` already has `Pass` (`C/SongForms.cs:47`), and §4 says `Base` carries "passes included".
   - The annex's `songForm {base, pass, …}` → `GivenForm(base, pass, order)` repeats it.
   - `r6-form` §2 has `GivenForm(Base, Order?)`.

   **Fix:** drop the separate `Pass`, or say what it is if it means something else, and have `Check` reject a mismatch.

3. **`Check` misses an empty `Order`.**
   - `played` would be empty, and `Draw` indexes `sectionIds[0]` and `[^1]` unguarded (`C/SongDecisions.cs:370, 376,
     389, 411, 417`). That is a 500, not a 400.
   - **Fix:** add "`Order` non-empty", and decide whether an order may put an `Intro`-role section anywhere but first.
     The annex says the intro block cannot be moved; the engine does not enforce it.

4. **`LastRepeat` exists only in the plan.**
   - Plan §4 and the API name it, and `r6-form` §6 says "in 2a the page only offers off".
   - The annex has no control for it, and `songForm` (§6) does not carry it. The tail "is not a block" (§1).

   **Fix:** either give the annex its control and wire (the ending bracket's "Leave out the last repeat"), or move the
   field to the phase that offers it.

5. **The throw rule needs an inspection read, or it throws in tests and the API.**
   - 16 reads in `Rmg.Tests` and `Rmg.WebApi` call `Chance`, `Pool`, `Range` or `Lean` directly. Examples:
     `GenerateSongRequestTest.cs:122` (`Meter` pool), `LouderFormsByRuleReportTest.cs:25`, `GenrePresetsTest.cs:103`.
   - `Genre.Lean` wraps `Pool` (`C/Genre.cs:47`).
   - Some options are read at more than one address. `Scale` is read at the song and per section
     (`C/SongDecisions.cs:228`, `SectionGenerator.PickScale`); `Meter` likewise.
   - Each read of a choice that 3b or 3c declares narrower throws, though none is wrong code.

   **Fix:** state that the token is for draws only, add a non-throwing `Options(choice)` read for tests, the API and
   reports, and allow one deciding call per address (song and section) for the same option.

6. **RF "needs 2a" only, but its wire is 2b's.**
   - `r6-choices` §6 step 1 puts sets "beside the takes in `SongOverrides.Edits`".
   - The canonical edits (sorting, duplicates, a two-set conflict as an error), the address encoding, and Not applied
     by key for section edits are named nowhere before 2b. 2a's record covers only form kept, `LastRepeat` and the riff
     section.
   - The annex adds form kept "at the first section edit (2b on)", which misses an RF set made before 2b.

   **Fix:** put `SongOverrides.Edits` with canonical addresses into 2a, or let whichever of 2b and RF comes first build
   it, sized in both. Make the form-kept trigger "the first section edit".

7. **2f's size counts stream points, not readers.**
   - A variant's state reaches the stages through `song.SectionOf(id)`: 49 calls in 18 files, besides the 23 points and
     the 7 hand-offs.
   - Each of them reads a section where a variant is wanted. `r6-form` §4 names `SectionOf → SectionAt` only for the
     points' inputs.

   **Fix:** list the `SectionOf` sites in 2f's first step and re-size it (likely the top of 9-11, or 12).

8. **Phase 0 drops `r6-form`'s condition on P1.**
   - `r6-form` §5 says phase 0 "lands after P1's open failures are traced, or with their seeds re-checked at the
     pre-phase-0 commit", and sizes it with that.
   - Plan §3 keeps only "when no round is deployed". After phase 0, the 7 open failures' recorded seeds make other songs.
     The redraw of 256 + 463 songs will also meet older failures that need the worktree triage `CLAUDE.md` asks for.

   **Fix:** restore the condition in §3, and name the triage in phase 0's 2.5-3.5.

## Nitpicks

1. **`PlaceKey` by appearance (phase 0 c) needs a key per span.** `SongMap` knows ids, not roles (`SongMap.cs:13`), and
   from 2a copies are not derivable from `played`. Pass `AppearanceKeys` into the map at Assemble.
2. **Name clash.** `SongStream.SectionKey` (the key-change stream, `C/SongStages.cs:286`) and the new `SectionKey` type
   read alike at a call site. Consider `SectionId`-free wording, or a different type name.
3. **The section-wide lists differ.** Plan §6 and annex §4 list meter, phrases, phrase bars, the short bar and the kit.
   `r6-form` §4 adds breakdown, coverage and the plays lean.
4. **The tail is not addressed in the plan.** §5 "an appearance is {section, base ordinal, copy}" does not say that the
   tail's ordinals come after the base's (`r5-form` §3). A builder will look for it.
5. **"Energy is the one hand-made entry, beside …" (§7)** lists three. Say "the hand-made entries: energy, the tempo
   factor, the resting parts".
6. **The landings test checks a declaration against a declaration.** The read site's scope is data on the entry, so the
   "static" landings test cannot catch a wrong scope. Only the runtime throw and the audit can. §7's wording
   ("structural, none can fail") oversells it slightly. Also, `SetAt` is "required" (§7) but added only to the slice's
   choices in RF (`r6-choices` §6 step 1); say when it becomes required (3c).
