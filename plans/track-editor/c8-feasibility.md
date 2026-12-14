# Critique 8: feasibility against the code at `fe19afbe`

Lens: can each part of plan v8, with `interaction.md`, be built as written on today's code? I read `CLAUDE.md`,
`01-facts-engine.md`, `plan.md` v8 and `interaction.md`, and opened `r5-form`, `r5-appearance` and `r6-form` only to
check cited claims. `C/` = `Rmg.Core/Composition/`.

**Count: 0 blockers, 4 majors, 10 minors, 5 nitpicks.**

## What holds (checked, no finding)

- **Copy 0 keeps every song.** `GeneratedSection.Appear` passes `SongMap.TimesBefore(played, index)`
  (`C/SongDecisions.cs:524`), so `isFirst` ⇔ ordinal 0 on an unedited song. `LinePattern.Appear`'s gate
  `appearance > 0` (`C/LinePattern.cs:578`) with `appearance = pairs * ordinal + pair` (`C/SectionGenerator.cs:1418`)
  is `!(ordinal == 0 && pair == 0)`, which is the plan's `improvises`. The `drawn == 1` branch (`pairs` = 1) and the
  deceptive branch (`:1423`) use the same arithmetic. The seed key is unchanged for copy 0, so 0 of 256 holds. One
  edge case is m1.
- **`SectionOf`.** There are 49 `SectionOf(` matches in 18 files. 48 are in stages; the 49th is
  `SongDecisions.cs:57` (`Lifts`), which is not a stage (n5). Outside Core there is one read, in
  `Rmg.Tests/Rendering/TremoloTest.cs`.
- **The bar feel.** `C/PatternGenerator.cs:236-238` draws from a fresh `GenerationContext(Derive(seed, FeelStream))`
  each bar, so "drawn and not applied" moves no other stream. Its pool is the part's own feel option when the genre
  names it. Holes in the "holds" claim are m2.
- **Depths.** Every depth write names a `StateDepths` constant, `KeysOwnScale` included (`C/KeyChange.cs:366`). No
  literal depth or depth arithmetic exists, so inserting `SectionTrack` = 3 changes no song.
- **Energy.** `SectionEnergy.GenerateSections` draws every section from one context, in id order
  (`C/SectionEnergy.cs:88-110`, after `GenerateSong` on the same `dynamicsContext`, `C/SongDecisions.cs:265-269`).
  Phase 0(b) is right. The appearance's step `AppearanceStep(Place, averagePlace, contrast)` does not read the
  section's energy, so "a set replaces the section's offset, the place step adds" is buildable for energy.
- **`PlaceKey`** keys by appearance index (`Rmg.Core/Songs/SongMap.cs:114-118`), as phase 0(c) says.
- **Streams.** The 234 stream members are 158 `SongStream` and 76 `SectionStream` (the facts file says 75). The 24
  song streams placed by section are the 20 `Stream(SongStream.X, id)` sites plus `ShortBars`, `SectionMeter`,
  `SectionPhrases` and `SectionPhraseBars`.
- **A set below a song gate.** The device gates I read draw first and gate afterwards (`Ghosts.cs:37-41`,
  `StopTime.cs:67-71`, `Pushes.cs:19-20`). Replacing the gate at an address therefore moves no stream. Structural
  gates are a separate case (m10).
- **"2a changes no stage file".** Stages read seeds through `AppearanceStream` (`SongDecisions.cs:135-141`) and
  `map.PlaceKey`, and place through `TimesBefore` (`StopTime.cs:82`, `Rubato.cs:52`, `Reharmonisation.cs:65`). Both
  are fixed outside stage files. This holds if `SongDecisions.SectionIds` and `Played` become the order (plan: "stages
  see only the order").
- **Sizes add up:** 88-117 in total, 38-50 for the smallest editor, 55-71 with 2d and 2f.

## Majors

### M1. The loop head is written during planning, before "the first made first"

**Evidence.**
- The plan says `_loopHead` and `_loopSource` are written "only by the section the order plays first, made first as
  itself". `r6-form` §4 places this at `generateSection(form[0])`, `C/SongDecisions.cs:411`.
- But `_loopHead` is written inside `HarmonyOf` (`C/SectionGenerator.cs:568-569`), and `HarmonyOf` is first reached
  long before `:411`. `DrawDrums(PlanOf(id))` → `BreaksDown(plan)` → `HarmonyOf` runs at `C/SongDecisions.cs:377`
  (and `:384`, the coverage), iterating `sectionIds.Distinct()`. `Deceives(PlanOf(id))` in the plays lean
  (`:398`) reaches it the same way.
- `PlanOf` takes `IsFirst` from `id == sectionIds[0]` (`:376`).
- `HarmonyOf` caches by `plan.Id` alone (`:561`, `:570`), whatever `IsFirst` the plan carried.

**What goes wrong.** Under an `Order` whose first section is not `Base`'s first:
- If the planning loops iterate the base (the plan's "a section's draw reads the base", "drum coverage reads the
  base"), a looping section planned before the order's first throws `"A section loops before the song's first has its
  harmony."` (`Head`, `:176`, read at `:551`).
- If `PlanOf` still reads the base's first, the base's first writes the head. The order's first then gets a cached
  harmony drawn with the wrong `IsFirst`: the song's scale (`:437`), `looped` and breakdown (`:588`) all follow the
  wrong section.

**Fix.** State in §4:
- `PlanOf`'s `IsFirst` and `HasTonicHome` read the order in every caller, planning included.
- Every planning loop that reaches `HarmonyOf` (drums, coverage, plays lean) starts at the order's first, or
  `HarmonyOf(PlanOf(order[0]))` is called before any of them.
- Coverage reads the base only for its ids and counts (`CountBy`, `:382`), not for `PlanOf`.

Add a rule test: an `Order` moving a looping section to the front, on the seeds where the base's first section loops
nothing.

### M2. The annex lets the user drop the intro; the given form cannot express it

**Evidence.**
- `interaction.md` §1 ("The intro is a block that can be dropped and put back… it follows the first section, or the
  quoted chorus, by itself"), §2 (Drop) and §10 (2a) promise this. That intro is the form generator's
  (`IntroKind`, `SongMap.IntroSpan`, the hook or entries intro), made from the first section or the quoted chorus.
- It is not in `SongStructure.SectionIds`. Intro-role sections (`C/SongForms.cs:177-196`) are a different thing.
- `GivenForm.Order` is a list of `{base index, copy}` over `Base`, and only `LastRepeat` is offered beside it. A
  builder of 2a has no field for "drop the intro".

**Fix.** Either:
- add `Intro` as a plain `SongOverrides` bool beside `LastRepeat`, with the intro's draws still made (`plan.Intro`
  drawn, then replaced by `IntroKind.None`; the hook and entries fix-ups at `C/SongDecisions.cs:366-371` follow it),
  and list it in §4 and in 2a; or
- have the annex make the generated intro not droppable in 2a, and lift "dropped and put back" from intro-role
  sections only.

### M3. Section tempo has no "section offset"; key and tempo have first-section rules a set meets

**Evidence.**
- Tempo: `SectionTempo.Generate` (`C/SectionTempo.cs:61-92`) has no section-level value. Each appearance draws its
  own `hasOwn`, `factor`, `keeps` and `modulates` from its appearance stream. Then three place rules apply:
  - the first section is always 1 (`id == played[0]`);
  - a return may keep the previous appearance's tempo (`last[id]`);
  - a metric modulation multiplies the previous appearance's tempo.
- So plan §1 and annex §1/F4 ("a set replaces the section's offset from the song's value; the place step still
  adds") name a quantity that does not exist for tempo, and a set on whichever section plays first is silently `1`.
- Key: `ownKeys` is a per-section offset, so it fits. But the first section is forced to 0
  (`C/KeyChange.cs:123`, `id != sectionIds[0]`), and the song's first pattern is skipped (`:137`). A key set on the
  first section is overridden there too.

**Fix.** Before 3a, define the tempo set:
- It replaces each appearance's `hasOwn ? factor : 1`, i.e. forces `hasOwn` with the set factor.
- Say whether `keeps` and `modulates` (place rules that read the previous appearance) still apply over it.
- For both key and tempo, say that a set on the section playing first beats the "first sets the song's" rule, or is
  reported as overridden ("played as the song's: it plays first").

The "used as given" rule test needs one of the two.

### M4. "A moved appearance keeps its melody" cannot hold as a rule

**Evidence.**
- The improvisation amount is a place value: `Tilt.Of(MelodyLayers.ImprovisationGrowth, Place(index))
  .Chance(improvisation, 1)` (`C/SongDecisions.cs:525`), with `Place(index) = index / (played.Length - 1)`.
- `LinePattern.Appear` mutates by that amount (`C/LinePattern.cs:576-596`).
- Any move changes the moved appearance's index, and any drop or add changes `played.Length`. So every improvising
  appearance plays other notes after a form edit, even with its seed kept.
- `improvises` also flips when an appearance gains or loses `isFirst`.

**What goes wrong.** The rule test in §4 fails on most songs with improvisation > 0. A builder following `CLAUDE.md`
("a rule that fails is a bug to fix") may "fix" it by making the growth read identity, which silently changes the
identity/place rule the plan just set.

**Fix.** Reword the test so it holds: a moved appearance keeps its line's seed key and its draws (the trace's typed
values), and its notes only where its `isFirst` and amount are unchanged (or improvisation is 0). Name the
improvisation growth in the place-rule list beside first, last and the loops.

## Minors

- **m1. The rhythm-key sentinel.**
  - `LinePattern.Appear` uses the appearance number itself as each redrawn bar's rhythm key, with 0 meaning "not
    redrawn" (`C/LinePattern.cs:589-593`; `PatternGenerator.cs:82, 123`).
  - Under the new API, ordinal 0 pair 0 has key 0. Once it is not first (moved behind a later chorus, or a copy moved
    before it), it has `improvises = true` and key 0, so its rhythm redraw is silently lost and only its notes mutate.
  - **Fix:** when `improvises` and the key is 0, use a non-zero rhythm key (e.g. `Key(0, copy)` or a fixed stream).
    Key 0 with `improvises` never occurs today, so 0 songs change.
- **m2. "A set part feel holds" needs more than `:236-238`.** A part's feel is also replaced in its bars by:
  - its lead's feel (`PatternGenerator.cs:246-247`);
  - a melody's triplet bar (`:240`, `MelodyLayers.TripletKinds`);
  - a fill's feel at Note depth (`FillGenerator.cs:363`).

  Other lowest-layer-wins kinds a registry entry may set at `SectionTrack` are also written deeper by draws: the
  `DrumStroke` bar stroke (`PatternGenerator.cs:226`), the figures' whole-chord arpeggio (`Figures.cs:587`), and
  note-depth articulation and instrument (`ArticulationChoices.cs:205`, `SongStages.cs:748`). **Fix:** make it the
  registry's rule, as data on each entry's landing: a set holds over the deeper drawn writes of its kind, or is
  reported as overridden with the rule's label. The feel is then one case of it.
- **m3. `Peek` is not compiler-enforced.**
  - `Genre.Lean` is in Core and is a generation read: `HarmonicUnconventionality.cs:17` uses it for `ChordShape`. So
    `Peek` must be callable from Core, and any device can call it.
  - **Fix:** make `Peek` internal to tests and the API (`InternalsVisibleTo`), or keep a static test listing its
    callers. Treat `Genre.Lean`'s generation use as a deciding call where its option is settable.
  - The rewrite touches about 237 read sites (127 `Chance`, 65 `Pool`, 2 `Range`, 43 `Shift`), which the RF and 3c
    sizes should name.
- **m4. "Through `SectionAt` or `VariantAt`" leaves no accessor for by-id base reads.**
  - Several of the 48 stage reads have no appearance: `LinesFrom` by id (`SongStages.cs:291`, `SectionPedals.cs:40`,
    `Figures.cs:404-409`, `SongStages.cs:398`), and the per-id dictionaries (`Ghosts.cs:35`, `Pushes.cs:19`,
    `StopTime.cs:67`, `InnerLines.cs:57, 75`, `BrokenPulse.cs:87-124`).
  - Loops quote the section, so these need the base section by key; the 23 points need a loop over variants, not
    ids.
  - **Fix:** name a third accessor (e.g. `BaseSection(key)`), and say these loops iterate `(key, variant)`.
- **m5. Per-appearance passes and the copy-0 key.**
  - 3a sets passes for one appearance, so `pairs` differs per variant. The copy-0 key `pairs * ordinal + pair` then
    collides across appearances (ordinal 1 with pairs 2 gives 2, 3; ordinal 2 with pairs 1 gives 2), and two
    appearances improvise alike.
  - A passes set on the section also re-keys every later appearance's line.
  - **Fix:** take `pairs` for the key from the base section's `Plays`, or use the `Key(Key(ordinal, copy), pair)` form
    for any variant whose `Plays` differs.
- **m6. Phase 0 has no triage budget.**
  - It redraws 256 of 256 songs, and `CLAUDE.md` Measure says each failing test is checked against the committed code
    on the same songs. Seven older failures are already open (`f2cb4334`).
  - 2a budgets 2 triage steps for edited forms; phase 0's 3-4 budgets none.
  - **Fix:** make phase 0 4-6 steps.
- **m7. The bar-letters inline point has no phase.**
  - §2 names three inline take points (bar letters, fill lines, contour). 2b lists "section points and tags", 2d
    "SongStreams, positions, every tag", and 2e fill takes.
  - The bar-pattern take (2c, which Needs only 2b) depends on the bar-letters point, which no phase owns.
  - **Fix:** assign each inline point to a phase, and correct 2c's Needs (to 2d if it lands there).
- **m8. 1a and 1b before phase 0 work, but the view changes under them.**
  - 1a and 1b need no new keys: they are read-only and persist no address.
  - But the view's "form with identities" would carry the int id before phase 0 and the `SectionKey` after. Phase 0's
    3-4 steps include no view or page work.
  - **Fix:** 1a emits `KeyOf(id)` from the start. It is a pure function of the structure (`r5-form` §144) and changes
    no stream until phase 0 keys by it.
- **m9. Key set details.** A set key is moved to within a fifth of the key before (`KeyChange.cs:148-150`), so
  "song's +7" plays as −5. A section looping another's lines takes its source's key whatever it draws (`:125`). Both
  should be reported as overridden, or as reach in the row's text, rather than shown as set and played.
- **m10. Structural gates.** "A set below a song gate replaces the gate" fits chance gates. It does not fit
  preconditions:
  - ghosts need `DrumJob.Groove` (`Ghosts.cs:41`): drums that only mark the form keep no time to ghost around;
  - stop time is cut by a drum solo or an intro of entries.

  **Fix:** add a per-entry flag marking which gates a set replaces and which preconditions report it overridden.

## Nitpicks

- **n1.** The annex's request is `GivenForm(base, pass, order)` (§6), the plan's `GivenForm(Base, Order?)` with
  `Pass` inside `Base`. `SongStructure` already carries `Pass` (`C/SongForms.cs:47`). One spelling should go.
- **n2.** §3(a) lists the section streams and the 24 song streams, but not `AppearanceKeys` (the 37 appearance streams
  and 6 solo streams, `C/SongDecisions.cs:141, 479-511`), which `r5-form` §147 re-keys by `KeyOf` in the same commit.
- **n3.** §5 does not restate the identity of the last repeat and the fades: "ordinals after the base's"
  (`r5-form` 267). `TimesBefore` over `played` would collide with a kept ordinal after a drop.
- **n4.** RF's Need of 2b is a page dependency (badges, the state table). The engine needs only 2a; say so, so the
  phase can be reordered if the owner asks.
- **n5.** "49 `SectionOf` reads in 18 files" counts `SongDecisions.cs:57`, which is not a stage. Taking `SectionOf`
  away also touches `TremoloTest`.
