# Critique 6: feasibility of plan v6 against the code

Lens: can v6's new parts be built as written. I read `plan.md` v6, `interaction.md` (including §11), both facts files,
and the code at `fe19afbe`. I opened `r5-form`, `r5-appearance` and `r5-choices` only to check cited claims. Nothing
was built or run. `C/` = `Rmg.Core/Composition/`, `P/` = `Rmg.WebApi/Client/`.

**Count:** 0 blockers, 5 majors, 10 minors, 9 nitpicks.

## Blockers

None found. Each new mechanism (role keys, `GivenForm`, identities, variants, takes without the appearance,
genre-keyed `Decide`) has a buildable path in the code. The problems below are about what the plan says or leaves out.

## Majors

### M1. A form edit reads the form in two ways, and the plan names only one of them

**Plan:** §3 "Energies under a form edit": "the sections' energies are read from the base form, so every section keeps
100%". §4 lists what is re-derived on the order. Tests, the shape: "the first section's role changing is the one
counted exception".

**Code:** `sectionIds` is read 28 times in `SongDecisions.Draw`, and `SongDecisions.SectionIds`/`Played` about 20
times in the stages. Under `Order` these readers split three ways.

- **Index arithmetic, which must see the order** (or `played` breaks when a drop or repeat changes the length):
  - `breakdownChorus && index == sectionIds.Length - 1` (`C/SongDecisions.cs:473, 558`);
  - `formBody = body.Where(x => x < sectionIds.Length)` (`:462`);
  - `FormPlace`/`averagePlaces` (`:431-432`);
  - `Repeats(...)`, which reads `sectionIds[^1]` (`:387-388`);
  - `LastFull` = `SectionIds.Count - 1 + …` (`C/SongStages.cs:374-375`), which places the key lift.
- **Rules about the first or the last, which change the section's own decisions:**
  - `PlanOf` sets `IsFirst = id == sectionIds[0]` (`:376`).
  - `Plan` sets `TonicHomeSectionId = sectionIds[^1]` (`C/SongFormGenerator.cs:140`). It feeds `HasTonicHome` into the
    progression, planing, chord scales and the loop test (`C/SectionGenerator.cs:441, 512-518, 551`).
  - `HookOf(sectionIds…)`, `SectionMeter`'s "no own meter for the first" (`C/SectionMeter.cs:45`), and `KeyChange`'s
    "no own key for the first" (`C/KeyChange.cs:123`) also read first or last.
  - `r5-form`'s own table ("Exception: a section that becomes or stops being the first … The last is the tonic home")
    lists the last as an exception. The plan's rule drops it. Any edit that changes the last form appearance, such as
    moving the bridge to the end or dropping the last chorus, breaks the shape rule as worded.
- **Counts by section:** `DrumCoverage.Cover` gets `sectionIds.CountBy(x => x)` (`:379-385`) and weighs its picks by
  them (`C/DrumCoverage.cs:52, 62`).
  - Read from the base: "drop every bridge" can leave a drum that coverage put only in the bridge unheard. The rule
    `ASongWithDrums_PlaysEveryDrumItHas…` (`Rmg.Tests/DrumKits/DrumCoverageTest.cs:72`) then fails on the edited corpus,
    which the plan runs the rules over.
  - Read from the order: a repeat changes other sections' kits, and the "100%" no longer holds.

The 100% measurement held everything except `played` to the base (`r5-form` table), so it cannot tell which reader got
which list. A builder in 2a has to decide all of them from the plan's single sentence.

**Fix:** in plan §4, give a short table of every reader of the form: base (energies with `MeanDistance`, ids,
coverage or not, and why) or order (`played`, the index arithmetic, `LastFull`, first, last, hook, head out).
- Name both exceptions to the shape rule: first and last.
- Decide coverage: either read the order and accept the reach, or read the base and exempt dropped sections in the
  coverage rule.
- Size 2a's engine part for this. "Engine 2-3 steps" (`r5-form` §6) does not cover about 48 readers.

### M2. The annex still says takes are not applied after a form change; the plan says they carry

**Plan:**
- §1 "The seed": "a form edit carries a take along unchanged".
- §3: "Takes therefore apply by key on any form, and `madeOn` is not needed".

**Annex:**
- D3: "On a form change, set values are re-applied by role and takes are not applied".
- F5 step 4: "every take of a re-laid form, go under Not applied".
- §9's last bullet: "on a form change it is not applied (D3)".

§11 overrides three named points, and D3 is not one of them. The annex says "Where it changes the plan, the plan
follows it". So the binding text tells the builder to detect a re-laid form on the page, which needs `madeOn` or a
comparison of forms, and to orphan every take. That is the opposite of what phase 0's 256/256 change is for
(`r5-form` §1: "D3 and plan §4 change").

**Fix:** rewrite D3, F5 step 4 and §9's last bullet. Takes are applied by key on any form. Only edits whose section or
appearance no longer exists go under Not applied. Re-word "this is no longer the take you heard" as reach.

### M3. The variant's guard on the first section's caches must also stop the reads

**Plan §6:** "Three caches for the first section (`_loopSource`, `_loopHead`, `_harmonies`) are guarded so a variant
never writes them."

**Code:** `HarmonyOf` first returns `_harmonies[plan.Id]` when it is present (`C/SectionGenerator.cs:561`), and the
cache is keyed by id. A variant keeps the section's id. `Deceives` and `BreaksDown` (`:575, 599`) fill that entry
before any section is made, inside `playsLean` (`C/SongDecisions.cs:399`).
- So a variant with its own Chord changes take, or later a set chord, reads the section's harmony and silently plays
  the chords of every chorus.
- `r5-appearance` §1a says "A variant must neither write them nor read the section's cached harmony … its own key."
  The plan lost the second half.

**Fix:** "guarded so a variant neither reads nor writes them; its harmony is drawn fresh and cached under (id, own
edits)." Add a rule test: a this-chorus Chord changes take changes that appearance's `Progression` trace value.

### M4. Phase 2a needs `LastRepeat` as a `Decision` and the edit record, but both are built in 3a

**Plan:**
- §4 and 2a's engine list: "the last repeat (switched off by its own `LastRepeat` decision)".
- 2a also ships Changes and Not applied (annex §10).
- `Decision<T>`, `DecisionValue` and `Decide` are listed in **3a**.
- The edit context (`Song.Edits`, drawn and used values, edits not applied, overriding rules) is described under the
  API with no phase.

A builder in 2a either pulls 3a's core forward without the steps for it, or invents a one-off flag that 3a then has to
undo.

**Fix:** pick one of these.
- Move the minimal `Decision<T>`, `Decide` and the edit context (not applied, with reasons) into 2a, and say so in
  its row (+1 step).
- Or make `LastRepeat` a plain `SongOverrides` bool, like the other song values, and leave `Decision<T>` in 3a.

### M5. "Choices here" cannot set the song-wide part reads per section as specified

**Plan §7:**
- "One mechanism. `Decide` keyed by the genre's own choice and option, at (section, appearance?, part)".
- "Scope as data … song, section, part in a section, appearance, or bar. `Decide` throws on the wrong scope."
- Annex §11.3: "Only drawn options are listed."

**Code:** several of the groups the plan lists are drawn once per song, or not drawn at all.
- **Feel:** a part's own feel is drawn per song, at `Track` depth, and only where the genre names `feel.<part>`
  (`C/SongTracks.cs:97-102`). Only **6 of the 50 presets** name it (`P/genres.json`). For the other 44, and for
  songs with no genre, the site is never reached, so by §11.3 the Feel row never shows. Yet the owner's answer 5 asks
  for feel by name.
- **Rhythm:** the genre's part rhythm is a song-depth layer (`C/SongTracks.cs:264-266`). The plan does solve this one
  (`GenreRhythm.Of` at the section-track layer), but it is a state layer, not a `Decide` at a draw site.
- **Drums:** the drum roles are drawn per drum per song (`C/DrumRoles.cs:167`).
- **Sound:** level is a per-song shift (`C/VelocityLayers.cs:34`).
- **Pocket:** there is one genre value, `pocket.laidBack`, applied per role by a stage (`C/Pocket.cs:56-61`). No
  per-part genre option exists to key a `Decide` by.
- **Articulation:** drawn per part per song (`ArticulationChoices`, `r5-choices` row 9).

So with scope meaning "where it is drawn":
- either these options are declared song scope, and a set at (section, part) throws;
- or they are declared "part in section", and there is no section draw to replace.

Setting them needs state at a depth between `Section` (2) and `BarPattern` (3), for feel and the drum role (both
lowest-layer-wins; two values at one depth throw, `Rmg.Core/Events/StateKinds.cs:144-150`). `StateDepths` are
consecutive ints (`:194-205`), so they would need renumbering. Level needs an additive layer, and articulation and
pocket need per-play lookups in their stages. That makes three mechanisms, not one, and the plan names only the rhythm
layer. One option can also be drawn at two scopes: `feel.<part>` is the song's draw and also the bar's change pool
(`C/PatternGenerator.cs:236-238`).

**Fix:** give each option two data fields: where it is **drawn** and where it may be **set**. List the rows by where
they may be set, not by "drawn". For each 3c group, state how a set lands:
- `Decide` replace at a section or appearance site;
- a state layer at a new section-track depth (feel, drum role, level, rhythm);
- a per-play lookup (articulation, pocket).

Either add an engine-only per-part pocket option, or drop pocket from Feel. Re-size 3c's rhythm-and-feel first step
with this in it.

## Minors

1. **The 19 stage points are not all of the section-keyed ones.**
   - `Expression` (`C/SongStages.cs:656` → `C/Expression.cs:860`), `InstrumentsOverTime` and `InstrumentFamilies`
     (`C/SongStages.cs:704-705` → `C/InstrumentsOverTime.cs:238, 255`) and `FigureSounds` (`C/Figures.cs:689`) are
     drawn by `span.SectionId` and are missing from the list.
   - So is the energy read by id, `song.SectionEnergies[x.SectionId]`, at `C/SongStages.cs:702`.
   - A this-chorus part take, or a this-chorus energy, would not reach a part's instrument switches or expression,
     while the every-chorus edit would. Fix: re-count the list by grep for `Stream(…, span.SectionId|id, …)` and
     `SectionEnergies[`.
2. **The round trip needs the ids remade exactly.**
   - `r5-form` says the engine "makes ids from `Base` in first-play order, as `SongForms.Generate` does". The drawn ids
     are not in first-play order: the intro and outro get max+1 and max+2 (`C/SongForms.cs:178-179`), and free ids are
     the generator's.
   - `DrumCoverage` orders its candidates by id before a weighted `Pick` (`C/DrumCoverage.cs:32-33, 52, 62`). So
     renumbered ids change coverage, and the round-trip rule fails on every song with an intro or outro.
   - Fix: state in plan §4 that `Base` reproduces `SongForms.Generate`'s numbering exactly.
3. **Identity and first place.**
   - `Appear`'s `appearance` both seeds the rests and texture and decides "0 plays the section's first rests"
     (`C/SectionGenerator.cs:1329-1333`). `r5-form` §3 splits them; the plan does not mention the split.
   - After the split, the claim "per-appearance draws follow their appearance through any rearrangement" is false for
     whichever appearance becomes or stops being its section's first. Ordinal 0's rests are the section's drawn ones,
     not a stream.
   - Fix: add the split to 2a and qualify the claim.
4. **"Sounds the same here" is not exact.**
   - The page test "Use in every chorus keeping the sound (the bar hashes equal)", and §1's "switching … keeps how the
     chorus sounds", ignore reach. Promoting the edit changes the earlier choruses. Voicings lead across sections and
     lines are placed over the whole song (`C/Realizer.cs:28-56`), so this chorus's registers can move.
   - Fix: compare state before the Realizer (letters, progression, pattern seeds) or pitch classes, not bar hashes.
5. **Take numbers across the two scopes.** The seed leaves the appearance out. So a this-chorus take *n* of a concern is
   the same draw as the every-chorus take *n* that it sets aside. If "highest + 1" counts per address, the first
   this-chorus roll can repeat the covering take ("plays the same notes"). Fix: number a section's takes of one concern
   across both scopes.
6. **The completeness test lacks `r5-choices`' "rare" list.** Options reached only under some genres (`feel.*` in 6 of
   50 presets) are never decided over the 256 drawn songs. Without the list the test fails, or gets relaxed by hand.
7. **Stale phase references in the annex.**
   - §11.2's "Form edits (phase 4)" and its page test "in phase 4, a drop and a move carrying edits": in v6 phase 4 is
     range export. Carrying an appearance's own edits through drop, move and repeat belongs in 2f, and 2f's row does
     not list it.
   - §7 says "< 760: The parts list (2d)" and "Before 2d", but the phones list is in 2e.
8. **Figures cannot be listed.** §11.3 lists only drawn options, but the songs never draw a figure: own 1, every
   figure 0 (`C/Figures.cs:308-312`, `r5-choices` row 4). The plan's Rhythm group still lists "figure". Say how that row
   is listed.
9. **Lane keys.**
   - §11.1's keys act on "a focused lane block", but §8's tab order has no stop for the section lane.
   - Alt+← and Alt+→ are Back and Forward in Chrome and Firefox on Windows and Linux. The page only calls
     `replaceState`, so a missed `preventDefault` leaves the site and the edits. Add the lane to the tab order and a
     page test that Alt+← on a block does not navigate.
10. **2a is undersized.** It holds the whole edit pipeline plus M1's readers, the identities and the `Appear` split,
    and M4's decision and edit record. 11-14 steps is likely 13-16.

## Nitpicks

1. The plan says "470 of 470 others", but the last commits count **463** others (`fe19afbe`, `15b0aded`). Re-measure
   in phase 0's step.
2. §3 "every section keeps 100% … through drops, moves and repeats" contradicts the shape rule's own exception, and
   `r5-form`'s 90% when the first appearance is dropped.
3. `SectionRole` needs explicit numbers and role keys need their `~role` namespace (`r5-form` §1). The plan does not
   say either. The enum has implicit values (`C/SongForms.cs:7-24`).
4. The annex's drum tabs are "Kick, Snare, Hi-hat, Toms", "as the genre editor has them". The genre editor says
   "Ground (kick)", "Backbeat (snare)" and so on (`P/genre-editor.js:33`).
5. A form edit adds the Form to a song with no length target. Restore then leaves a "Form kept" row on a song that
   never had one, and the row's Remove (= Let the form change) does nothing there.
6. Plan 2b ships "covered cells", and 2e ships "From ‹broader›", which is the covered cell's row text.
7. §11.2's "Rows of the shape (§4)" points to `r5-appearance` §4, not the annex's §4 (the inspector).
8. `Delete` has no key of its own on Mac keyboards: ⌫ sends `Backspace`. Shift+Delete for Drop inherits this.
9. "48 `SectionOf` reads": grep finds 49 lines, which include the declaration and its doc. The per-step plan will
   re-count them anyway.

## Checked and found sound

- **Role keys.**
  - `Seeds.Derive` takes a `long` with an unchecked add, so negative `~role` keys are fine
    (`Rmg.Core/Probabilities/Seeds.cs:10-13`).
  - A conventional form has one id per role (`C/SongForms.cs:171-173`). The riff section reuses the intro's id and
    role.
  - Free ids and role keys cannot collide.
- **The energy step's own stream.** `SectionEnergy.GenerateSections` draws only the own step from the shared context,
  in id order (`C/SectionEnergy.cs:89-115`). Moving it to `Stream(Dynamics, key)` is local.
- **Appearance keys and places.**
  - `{key, ordinal, copy}` with copy 0 equals the post-phase-0 `AppearanceKey`.
  - The tail's ordinals come after the base's.
  - `PlaceKey` has 13 readers and one definition (`Rmg.Core/Songs/SongMap.cs:114-118`).
- **`PlaysLean`** is a double used where `NearestLean` returns (`C/SongDecisions.cs:393-405`). Giving it exact holds
  the passes.
- **The rhythm offset.** `GenreRhythm.Of` turns shifts into additive states without drawing
  (`C/GenreRhythm.cs:58-75`). Merging it at the section-track layer (`C/SectionGenerator.cs:1051`) moves no stream.
- **Keys.** The grid's keys (§8) have no A, so A does not collide. Delete (Remove) and Shift+Delete (Drop) are
  consistent in the plan, §2, §8 and §11.1.
- **Form row words.** "Form: yours" replacing the form-kept row is consistent between plan §4, §11's preamble and
  §11.1, and §11 wins over §1's table, as stated.
- **Phase totals.** 82-110 and 29-39 add up.
