# Track editor, research 6: the form read two ways, ids, identity, variants, phase 0

Resolves `c6-feasibility` M1, M3, M4 and its minors 1-3 (and 10), and `c6-principles` M1, M3, m3, m4, m10. Read from
the code at `fe19afbe`; nothing built or run. `C/` = `Rmg.Core/Composition/`. Each finding is a claim. Where the code
says otherwise, that is stated.

## Summary

| Finding | Resolution |
|---|---|
| F-M1, P-m3: base vs order | One rule: **a section's draw reads the base, a rule about a place reads the order, and an appearance's draw reads its identity.** All 28 readers in `Draw` and all 20 stage readers are classified (§1). Only about 12 lines in `Draw` read the base. Every stage reader already reads the order, so no stage file changes in 2a. |
| F-M1: shape-rule exceptions | First **and** last. Both are place rules that land on a section's own state because a section is made once. The loops of the first follow the first (§1.4). |
| F-M1: coverage | Coverage reads the base. The coverage rule test still holds, through `LandTheUnheard` (`C/FillGenerator.cs:141-177`), which exists for exactly this case. The critique's "the rule then fails" is not what the code does (§1.3). |
| F-m2: ids, round trip | `GivenForm.Base` carries the drawn `SongStructure` as it is: its ids, roles and pass. Nothing is renumbered (§2). |
| F-m3: identity vs place | Draws follow identity; rules about first, last, before and after follow place. The section's first rests go to whichever appearance plays first. The plan's claim is qualified (§3). |
| F-M3, P-M3, F-m1, P-m4: variants | The harmony cache is keyed by (id, variant). The loop caches are written only by the base first section, which is always made first. Hand-offs and `FirstPlays` are keyed by variant. There are **23** stage stream points, not 19, plus one energy read. A table says what a variant can and cannot honour (§4). |
| P-M1: phase 0's reasons | (b) and (c) break CLAUDE.md's *Streams* rule today, and (c) breaks `AppearanceKey`'s own stated rule. Form edits need only (c); takes surviving a re-laid form need all three. Recommended: all three, in one commit, with these reasons (§5). |
| F-M4, P-m10: 2a's dependencies | `LastRepeat` becomes a plain `SongOverrides` bool, as every song value is (plan §1). A minimal edit record (not applied and overridden, with reasons) moves into 2a. `Decision<T>` and `Decide` stay in 3a and build on that record (§6). |
| Sizes | 0: 2.5-3.5. 2a: 13-16. 2f: 9-11. The smallest editor is about 32-42 steps (§7). |

---

## 1. Base and order

### 1.1 The rule

> **What a section is reads the base; where it plays reads the order.** A section's own draws, and every input they
> take from the form (how often and where on average the section plays, the energies' spread, the drum coverage's
> weights), read the **base**, the form as drawn or given. Every rule about a place reads the **order**, the form as
> played: first, last, before and after, counts and lengths as heard, and index arithmetic over `played`. Every
> appearance's own draw reads its **identity** (§3).

- **Energies need no special case.** Recurrence, arc and `MeanDistance` are inputs to a section's draw, so they read the
  base. The appearance step is a place rule, so it reads the order. Because `averagePlaces` also reads the base (the
  same average the arc used), arc plus step is a function of place alone: `AppearanceStep = c·Arc·2·(place − avg)`
  (`C/SectionEnergy.cs:39-42`) against the arc's `c·Arc·(2·avg − 1)` (`:103`). So an appearance's energy follows its
  new place exactly, and the section's own energy does not move.
- **Under *Drawn or given*,** the base is the given structure, so it is used as given. The order is how it is played.
- **Without an order,** base and order are the same array. 0 songs change by construction.

### 1.2 Every reader

**In `SongDecisions.Draw`** (all 28 lines that read `sectionIds`; `C/SongDecisions.cs`). B = base, O = order.

| Line | Reader | Reads | Why |
|---|---|---|---|
| 262 | `sectionIds = structure.SectionIds` | split | `drawn` (B) and `form` (O, `Order` resolved, no tail) |
| 269 | `SectionEnergy.GenerateSections` | B | Section draw: recurrence, arc |
| 306 | `MeanDistance` | B | The spread the sections' draws lean by |
| 333 | `formGenerator.Plan(…)`: `TonicHomeSectionId = ids[^1]` (`C/SongFormGenerator.cs:140`) | **O** | Place: the last leads home |
| 339 | `SectionMeter.Generate`: the set and each section's draw | B | Per-section draw |
| 339 → `C/SectionMeter.cs:45` | `id == sectionIds[0]` | **O** | Place: the first sets the song's meter. Pass `form[0]` |
| 349, 355 | phrases, phrase bars | B | Per-section draw |
| 365 | `HookOf` | O | Place: the first chorus, in the first's bar |
| 370 | entries window = the first's phrase bars | O | Place |
| 376 | `PlanOf`: `IsFirst`, `HasTonicHome` | **O** | Place (§1.4) |
| 377 | `sectionDrums` over the distinct ids | B | Planned per section. **Iterated with `form[0]` first**, because `BreaksDown` → `HarmonyOf` → a loop's `Head` throws before the first's harmony is drawn (`C/SectionGenerator.cs:176, 551, 599`) |
| 383 | `DrumCoverage` counts | B | A section draw's weights (§1.3) |
| 389 | `Repeats`: the last came back before | O | Place |
| 397 | `DrawPlays`, `Deceives` per section | B | Per-section draw, iterated with `form[0]` first, as at 377 |
| 399-404 | the song's seconds: last, count, sum | O | Measures the song as played. Moot when `PlaysLean` is given (form kept) |
| 411 | `generateSection(first)`: the first made first | O | The loops' source |
| 417 | `Fading` from the last's plays | O | Place |
| 421 | `played` = form + tail | O | |
| 432-433 | `FormPlace`, `averagePlaces` | B | The arc's own average (§1.1) |
| 466, 468 | `formBody`, head out: `x < sectionIds.Length`, `formBody[^Pass..]` | O | Index arithmetic over `played` |
| 473, 536 | breakdown chorus at `index == sectionIds.Length - 1` | O | Index arithmetic |
| 617 | `ShortBars.Draw` over the distinct ids | B | Per-section draw (section-wide only) |
| 621 | `new SongDecisions(…, sectionIds, played, …)` | O as `SectionIds`, B as a new `Base` | Stages read the order (below) |

**In the stages** (all 20 readers of `SongDecisions.SectionIds` and `Played`):

| Reader | Reads | Note |
|---|---|---|
| `KeyChange`: `id != sectionIds[0]` (`C/KeyChange.cs:123`); the song starts in its own key (`:133`) | O | Place |
| `LastFull` (`C/SongStages.cs:375-376`): the key lift, reharmonisation | O | Place |
| `SectionTempo`: `[..song.Played]`, the first at the song's tempo, a return keeps its tempo (`C/SectionTempo.cs:85-87`) | O | Place. Draws by `AppearanceStream`, so identity |
| `DrumSolos` `Played[index]` (`C/DrumSolos.cs:254`) | O | |
| 14 iterations of `SectionIds.Distinct()`: `Pushes:19, 61`, `CallAndResponse:23`, `StopTime:67, 117, 162`, `Figures:340`, `Ghosts:35, 57`, `SectionPedals:31`, `Mutations:96`, `InnerLines:55, 74`, `SongStages:391, 398, 427` | O | Each draws from `Stream(X, id)` of its own, so the set moves no draw. A dropped section's stage draws are simply not made, and no span reads them |
| `SongStages.cs:702` `SectionEnergies[x.SectionId]` | B | A section's energy (and per variant in 2f, §4) |
| `SongDescriptions:49` letters | O | Describes the form heard |

**In `SongMap`:** `Sections`, `Plays`, `TimesBefore`, `FirstPlays`, `Intro.Source`, `Sections[0]` and `[^1]` read the
order by construction, since the map is assembled from `played` (`C/SongFormGenerator.cs:205`). `PlaceKey` reads
identity after phase 0 (c).

**Consequence for 2a's size.** The engine change is confined to `Draw` (about 12 lines switch to `drawn`, plus the
first-first iteration), `Appear` (§3), the given-form path in `SongForms`, and `AppearanceKeys`. **No stage file
changes**, because every stage reader is O or a set iteration. That is checked by the round trip and the shape rule,
not by reading 48 sites again.

### 1.3 Drum coverage: base, and the rule still holds

- **Base.** `DrumCoverage.Cover` changes section kits, and weighs by how often a section plays
  (`C/DrumCoverage.cs:52, 62`). It is a section draw, so it reads the base. Then a Play again or a move changes no kit,
  and the 100% holds.
- **The critique's risk is covered by existing code.** If the base puts a groove drum only in the bridge, and the
  bridge is dropped, the drum is not silent:
  - `FillGenerator.LandTheUnheard` lands, once, every song drum with no note outside stop time
    (`C/FillGenerator.cs:141-177`).
  - Its doc names this case: "one of the groove that the song's form left out of every section that had it
    (DrumCoverage)".
  - `FillSounds` holds every song drum (`C/FillSounds.cs:39-53`).
  - The rule test is `ASongWithDrums_PlaysEveryDrumItHas_InItsGroove_ItsFills_OrItsLandings`
    (`Rmg.Tests/DrumKits/DrumCoverageTest.cs:72`), so a landing satisfies it.
- **The alternative,** coverage on the order: the drum would then join a played section's groove, but any edit that
  changes counts (Play again) re-weighs the `Pick` and moves another section's kit. That is a third exception to the
  shape rule, for a drum heard once anyway. It is rejected.
- **Guess:** the edited corpus shows a few songs where a groove drum is heard only as a landing after a drop. That is a
  calibration to print, not a rule.

### 1.4 The shape rule, restated

> Under a form edit, every section the order still plays keeps all of its own decisions (the 38 section-scope trace
> points), except:
> 1. a section that **becomes or stops being the order's first**. The first plays the song's scale
>    (`C/SectionGenerator.cs:437`), meter (`C/SectionMeter.cs:45`) and key (`C/KeyChange.cs:123`), never breaks down
>    (`:588`), never loops (`:551`), and is the loops' source and head (`:419, 568`);
> 2. a section that **becomes or stops being the order's last**: the tonic home (`C/SongFormGenerator.cs:140`). It sets
>    home 0, the progression's length rule, planing, chord scales and the loop test (`C/SectionGenerator.cs:441,
>    512-518, 551`);
> 3. the sections that **loop the first**, when the first changes.

- **Why these are not special cases.** They are place rules (rule 2 of §1.1) that land on a section's own state because
  a section is made once. With the rule, the shape test's exceptions follow from it rather than being listed by hand.
- **Plan §3's sentence becomes:** "every section keeps 100% of its own decisions through drops, moves and repeats that
  leave the first and the last where they were".
- **Guess, to re-measure in 2a's first step:** `r5-form`'s four measured edits keep 100%, since none moves the first or
  the last unless a form ends on the edited section. Its prototype held "everything but `played`" to the base
  (`c6-feasibility` M1), which is not this rule.

---

## 2. Ids and the round trip

- **The problem (verified).** Drawn ids are not in first-play order:
  - the intro and outro get max+1 and max+2 (`C/SongForms.cs:178-179`);
  - the riff section reuses the intro's id (`:184-191`);
  - free ids are the generator's (`:166`).
  - `DrumCoverage` orders its candidates by id before a weighted `Pick` (`C/DrumCoverage.cs:32-33`), so renumbering
    changes coverage.
- **Fix.** `GivenForm(Base, Order?)` with `Base` the drawn `SongStructure` exactly: `SectionIds` (ids in the base's
  order), `Roles` (id → role) and `Pass`.
  - The trace already records that value (`StateTrace.RecordSong(TracePoints.SongForm, …, structure)`,
    `C/SongDecisions.cs:261`).
  - The view hands it out. The page echoes it, and never builds or renumbers a base.
  - Addresses use keys (`KeyOf`); the id appears only in this echoed value.
  - The round trip holds by construction: the given structure is the drawn one, and its draws (`SongForm`, `Structure`,
    `SongEnds`) are still made.
- **`Check` (400s):**
  - every id has a role;
  - a non-`Free` role has exactly one id, so `KeyOf` is injective;
  - ids are ≥ 0;
  - `Pass` ≥ 0;
  - `Order` indexes `Base.SectionIds`, with no `(base, copy)` pair twice.
- **Rejected:**
  - *Renumbering in first-play order.* It breaks coverage, and so the round trip, on every song with an intro or outro.
  - *Ordering coverage by key in phase 0, so that ids stop mattering.* It needs an audit of every id-ordered iteration
    (coverage, traces' `OrderBy`, `ImmutableDictionary<int,…>` enumerations), which is unbounded. Carrying the ids is
    exact with no audit.

---

## 3. Identity and place

**Rule: a draw follows identity; a rule about first, last, before or after follows place.** Without an order, the two
are equal.

- **Identity:** `{key, base ordinal, copy}`, `AppearanceKeys[i]`.
- **Place:** the index in `played`, and `TimesBefore` over `played`.

| Decision | Follows | Code |
|---|---|---|
| Every `AppearanceStream` (37), the six solo streams, later rests and texture seeds `Derive(ArrangementSeed, identity)`, `PlaceKey` (after phase 0 c) | identity | `C/SongDecisions.cs:135-141, 479-511`; `C/SectionGenerator.cs:1331, 1358` |
| **The section's first rests and voice** (`appearance == 0` plays `Resting`, `Voiced`) | **place**: the first time the order plays the section | `C/SectionGenerator.cs:1329-1331` |
| Rests no more than the time before (`Intersect(before)`, `restedBefore` by id) | place | `:1332-1333`; `C/SongDecisions.cs:528, 555` |
| `keepsTexture` at index 0 (entries or riff intro), stripped tail | place | `C/SongDecisions.cs:530-531` |
| No solo in the first appearance; `WithSoloist`'s pick | place (the solo's own draws stay identity) | `C/Solos.cs:287, 321` |
| Late entries, energy step, louder | place | `C/SongDecisions.cs:437-441` |
| Stop time on a section's first appearance (`TimesBefore == 0`) | place; returns are drawn by identity | `C/StopTime.cs:79-82` |
| Rubato `returns`, reharmonisation's "later", late entries' first return | place | `C/Rubato.cs:52`, `C/Reharmonisation.cs:65`, `C/LateEntries.cs:43` |
| Section tempo: the first at the song's, a return keeps its tempo | place; draws by identity | `C/SectionTempo.cs:85-87` |
| Key: the start in the song's key, the lift at `LastFull` | place; pattern draws by identity | `C/KeyChange.cs:133-137` |
| `FirstPlays` (broken pulse, arpeggio slots) | place: the first heard | `Rmg.Core/Songs/SongMap.cs:65` |
| `IsFirst`, tonic home, hook, entries window | place | §1.4 |

- **`Appear` splits** its `appearance` into `identity` (a `long`, which seeds) and `isFirst` (a bool, the place).
  - Today `Derive(ArrangementSeed, appearance)` with `appearance` = times before.
  - After the split, the seed is the base ordinal for copy 0, so 0 songs change, and `Seeds.Key(ordinal, copy)` for a
    copy. That is the same pattern as `AppearanceKeys`.
  - The identity seed for ordinal 0 already exists: texture draws from it today (`:1358`). So an appearance that stops
    being first draws its rests from a stream of its own, with no new stream.
- **The plan's claim, qualified (§5):** "Per-appearance draws and edits follow their appearance through any
  rearrangement. The rules about place (the section's first rests, the first appearance's solo and stop, rests carried
  from the time before, the entries) are read again on the new order." An appearance moved before its section's first
  plays the section's first rests; the old first draws its own.

---

## 4. Variants (2f)

**Rule: what is planned before the sections reads the base section; what a section makes, and every stage's
once-per-section decision, is per variant. A variant never writes what the base section owns.**

| Cache or read | Code | Rule |
|---|---|---|
| `_harmonies[plan.Id]`: read first, written after | `C/SectionGenerator.cs:561, 570` | Keyed by `(Id, Variant)`, with `SectionPlan.Variant` (0 = the section). A variant neither reads nor writes the section's entry. Its harmony is drawn fresh, from streams the carrier resolves with its own edits. Rule test: a this-chorus Chord changes take changes that appearance's `Progression` trace value |
| Pre-section readers of the harmony: `Deceives` in the plays lean, `BreaksDown` in `DrawDrums` | `C/SongDecisions.cs:377, 398` | Read the base section (planning): the lean and the kit are section-wide |
| `_loopHead` written when `IsFirst` | `:568-569` | Written only by `IsFirst && Variant == 0`. A variant of a looping section reads it: loops quote the section |
| `_loopSource` written when `IsFirst` | `:419-421` | The same |
| Generation order: loops need the first made first | `:205`; `C/SongDecisions.cs:411` | `generateSection(form[0])` makes the **base** first section at `:411` always, even when every appearance of it plays a variant. Its cost is one `Generate`, only in that case |
| `sectionDrums[id]`, `sectionMeters[id]`, `shortBars`, `playsLean` | `C/SongDecisions.cs:335-405, 617` | Section-wide: the variant takes them as given |
| A variant's breakdown | `:588` | Section-wide: read from the section, as its kit was planned by it (`r5-appearance` guess, now the rule) |
| `_sectionEnergies[id]` in `GetEnergy`, `DrawForm`, `LineLift` | `:278, 589, 631, 679` | The variant's own energy, through its plan, for 3a's this-one energy. The drums' energy lambda (`:98-99`) stays the section's: planned |
| `SongStages.cs:702` `SectionEnergies[x.SectionId]` | | `SectionAt(i)`'s energy layers. This is the energy read by id that F-m1 names |
| Stage stream points by section | 19 listed plus **`Expression` (`C/Expression.cs:860`), `InstrumentsOverTime`, `InstrumentFamilies` (`C/InstrumentsOverTime.cs:238, 255`), `FigureSounds` (`C/Figures.cs:689`) = 23** | Drawn per variant: the dictionary keyed by variant, the stream from the carrier with the variant's edits, and the inputs (`SectionOf` → `SectionAt`) the variant's |
| Hand-offs and lazies keyed by section id: `SongDraft.Figures`, `SongDraft.Polymeters` (`C/SongStages.cs:22-23`), `SongDecisions.Pushing`, `Ghosts` (`:90, 96`), `StopTime`'s `stopping`, `hits` (`C/StopTime.cs:67, 117`), `BrokenPulse`'s `pulses`, `passes` (`C/BrokenPulse.cs:76-78`) | | Keyed by variant. The span's variant comes from `SongDecisions.VariantAt(index)` |
| `FirstPlays` (`Rmg.Core/Songs/SongMap.cs:65`), read by `BrokenPulse:79` and `ArpeggioSlots:27` | | Distinct by variant: each variant decided by its first play. A this-one edit to chorus 1 no longer reaches every chorus |
| `restedBefore` by id | `C/SongDecisions.cs:528, 555` | Stays by section: a place rule, shown as reach |

**What is made from what** (P-m4). The rule: **what is made from notes quotes the appearance; what is made from state
quotes the section.**
- The hook intro copies the first chorus's notes as heard (`C/SongStages.cs:827-870`; `IntroPlay` uses the source's
  span), so it plays that appearance's variant.
- Loops take `LoopSource` and `LoopHead`, the first section's state, so they loop the base first section.

This is CLAUDE.md's own split: "made from another … stays what it quotes", and "made from another's notes … only
where it plays the source's line".

**Which edits a variant honours:**

| Edit for one appearance | Honoured? |
|---|---|
| A part take, a Chord changes take, Who plays, a device, the instrument, the energy (3a), a part's rhythm and feel (3c) | Yes, in that appearance. The energy reaches its harmony and lines, not its planned kit |
| A this-one Chord changes take on chorus 1, where the chorus is the first and the bridge loops it | Yes in chorus 1. Chorus 2 and later play the section's chords, and the bridge keeps looping the **section's** chords (state quotes the section). Shown as reach: "the bridge loops the chorus, not this chorus" |
| A Chord changes take or a set chord on an appearance of a **looping** section | A take redraws the loop decision only if that stream is tagged Chord changes (guess, checked in 2e's tags). Otherwise the loop wins, and the edit is reported **overridden by its rule** ("loops the first section"). A set chord breaks the loop for that variant, as used as given |
| Meter, phrases, phrase bars, the short bar, the kit and its coverage, breakdown, the plays lean | No: section-wide, offered for every appearance only (data on the `Decision`, plan §6) |
| A scale, meter or key on the first appearance | Overridden by the first's rule, and reported |
| Any edit on a dropped appearance | Not applied ("its appearance was dropped"); it comes back on Restore |

---

## 5. Phase 0: its reasons, and what each part buys

**Checked against the code:**
- **(b) energy step.** `own` is one `SplineValue` drawn per section from the shared `dynamicsContext`, in id order
  (`C/SectionEnergy.cs:88-115`, `.OrderBy(x => x.Key)` `:94`). The same context first draws the song's energy
  (`C/SongDecisions.cs:264-269`). So a section's step depends on how many sections with lower ids exist. That breaks
  *Streams* ("never shared with another part's, so that a change to one leaves the others as they were").
- **(c) `PlaceKey`** is `Key(index in the form, offset)` (`Rmg.Core/Songs/SongMap.cs:114-118`). An appearance added
  or dropped earlier moves every later fill, drop, key preparation, bend and pinch seed. That breaks `AppearanceKey`'s
  own stated rule: "so that an appearance added before it leaves it as it was" (`C/SongDecisions.cs:131-133`). It also
  breaks `PlaceKey`'s own: "stays as it was where something before the section moves" (`SongMap.cs:108-111`).
- **(a) role keys.** Conventional ids are "numbered in the order the roles first play" (`C/SongForms.cs:171-173`), and
  the intro and outro are max+1 and max+2 (`:178-179`). So a chorus's every stream depends on whether a verse precedes
  it and how many body roles the form has. That breaks *A decision reads what it is about*, and *Streams*' "a part's
  keyed by its role" applied to sections. It is the weakest of the three, because ids are a stable identity within
  one form.

**What each buys:**

| Part | Needed for form edits (an order over a given base) | Needed for takes surviving a re-laid form (Let the form change, length, genre, facets) | CLAUDE.md reason without the editor | Corpus (`r5-form`) |
|---|---|---|---|---|
| (a) role keys | **No.** The base's ids are given (§2), so id-keyed streams hold under any order | **Yes.** A re-laid form renumbers ids | *Reads what it is about* (moderate) | 213/256 |
| (b) energy stream | **No.** The base is held, so the shared draw is identical | **Yes.** Another section count shifts every later step | *Streams* (strong) | +43, so 256/256 |
| (c) `PlaceKey` by appearance | **Yes.** Otherwise a drop or move redraws every later fill (drums' cells kept 83% → 91% on "drop every bridge") | Yes | `AppearanceKey`'s own rule (strong) | 256/256 alone |

`c6-principles` M1 is right that role keys buy form edits nothing. It is wrong that phase 0 is therefore editor creep.
(b) and (c) are fixes CLAUDE.md asks for anyway, and (c) is needed by 2a.

**Recommendation: phase 0 = (a) + (b) + (c), one commit.**
- **(b) and (c) are the right code** by *Streams*. Each alone moves almost every song, so the corpus moves once
  whatever the content.
- **(a) adds no further corpus move,** since (b) and (c) already change all 256. Its code is one `KeyOf` and the
  mechanical sites (24 song-stream sites, `StreamSeed`, `AppearanceKeys`).
  - It is the only part that makes takes and section edits survive a re-laid form. That happens under Let the form
    change, genre, facets and length, and in 7-48% of song-value edits on songs with a target (plan §4).
  - It pays only if D3 and F5 step 4 are rewritten to re-apply takes by key (`c6-feasibility` M2, `c6-principles` M1).
    Without that rewrite, drop (a).
- **The commit message gives the reasons above,** and the count per part as `r5-form` measured it, re-measured against
  the current "of 463 others".
- **It also contains:**
  - explicit `SectionRole` numbers;
  - the `~(long)role` namespace;
  - `KeyOf` throwing on an unknown id;
  - the stream API taking a `SectionKey` type, not an `int` (`c6-principles` m9), so a new device cannot key by id.
- **Order.** Phase 0 lands after P1's open failures are traced, or with their seeds re-checked at the pre-phase-0
  commit (`c6-principles` m1).

---

## 6. 2a's minimal core

- **`LastRepeat`** becomes `SongOverrides.LastRepeat: bool?`.
  - It replaces `lastRepeatDrawn` (`C/SongDecisions.cs:391`); the draw is still made, from its own stream.
  - Plan §1 already puts song values in `SongOverrides` fields. So this is the general mechanism, not a one-off flag,
    and 3a's `Decision<T>` never has to undo it.
  - `Repeats` keeps its rule (`:388-389`): a fade, or a last section that never came back, overrides a given `true`.
  - In 2a the page only offers *off*.
- **The edit record,** `Song.Edits` with two lists, returned in the JSON answer and drawn in Changes:
  - `NotApplied(edit, reason)`;
  - `Overridden(what, rule)`.

  2a fills it with:
  - form kept overriding the length;
  - `LastRepeat` overridden by its rule;
  - the riff-section form not applied (`r5-form` §2);
  - later, from 2b on, edits on a dropped appearance or section.
- **3a builds on it.** `Decision<T>`, `DecisionValue` and `Decide` add drawn and used values per address to the same
  record, with no rework. That is `c6-feasibility` M4's first option, cut to the half that 2a needs.

---

## 7. Sizes

| Phase | Was | Now | What changed |
|---|---|---|---|
| 0 | 2-3 | **2.5-3.5** | `SectionKey` type at the stream API; P1 seeds re-checked; three-part count re-measured |
| 2a | 11-14 | **13-16** | Engine: `Draw` split by §1, first-first iteration, the given structure with ids and `Check`, the `Appear` split, identity keys with copies, `LastRepeat` as an override, the edit record (+0.5-1). Rule tests: round trip with `Order` = base, the shape rule with first and last, identity follows, coverage over the edited corpus. Page: the lane's tab stop and an Alt+← page test (F-m9). Engine about 4-5 steps (was 2-3) |
| 2f | 7-9 | **9-11** | 23 points, not 19; hand-offs and `FirstPlays` by variant; `(Id, Variant)` harmony key; the base first always made; `SectionAt` energy; carrying own edits through form edits (moved from the annex's "phase 4"; identity makes it engine-free, page and tests about 0.5-1); two rule tests (a this-one Chord take moves `Progression`; a this-one edit to the first appearance leaves the others, reach excepted) |

- **Total:** about 87-115 (was 82-110).
- **Smallest editor** (0, 1a, 1b, 2a, 2b): about **32-42** (was 29-39).

---

## Changes this asks of plan v6

- **§3, energies:** replace the bullet with §1.1's rule. Qualify "100%" as in §1.4.
- **§3, what it buys:** replace with §5's table and reasons.
- **§4, the given form:** `GivenForm(Base: the drawn SongStructure, Order?)`, `PlaysLean`. Add a short reader table
  (§1.2), and coverage reading the base (§1.3).
- **§5:** qualify identity (§3).
- **§6:** use §4's rules and table in place of "three caches guarded so a variant never writes them". Count 23 points.
  Add the notes-and-state rule.
- **§8 reach:** add "the bridge loops the chorus, not this chorus", and "a drum heard once as a landing after a drop".
- **Tests, the shape:** first **and** last, and the sections looping the first.
- **Phases:** 2a gets `LastRepeat` as an override and the edit record. Sizes as in §7.

## Guesses (not verified)

- `r5-form`'s four edits keep 100% under §1.1's rule (re-measure in 2a's first step).
- Coverage on the base leaves a groove drum landing-only in a few edited songs; it is printed as a calibration.
- The base first section, made though every appearance plays a variant, costs one `Generate` (about 5-15 ms) only in
  that case.
- Whether a Chord changes take un-loops a looping section depends on 2e's tag of the loop stream.
- Sizes are implementation-loop steps by comparison with `r5`'s.
