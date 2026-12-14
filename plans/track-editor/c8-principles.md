# Critique 8: principles and overengineering (plan v8)

Lens: `CLAUDE.md` as binding (simplicity, generalisation, the two ends, state decides, lean don't decide, streams, drawn
or given, no silent defaults, songs change on purpose, measure, rules and calibrations, a decision reads what it is
about). Read: `plan.md` v8, `interaction.md`, `01-facts-engine.md`; `r6-choices`, `r6-form`, `r5-form`,
`r5-appearance` only to check what the plan cites; code at `fe19afbe`. Nothing built or run.

| Grade | Count |
|---|---|
| Blocker | 0 |
| Major | 4 |
| Minor | 8 |
| Nitpick | 4 |

**Overall.** v8 is simpler than v7 in the places that mattered: no composite entries, one registry, and refining rows
as data. Phase 0 is justified by the rules it cites. The sizes add up: 88-117 in total, 38-50 for the smallest editor,
55-71 with 2d and 2f. The four majors are local:
- one v8 change goes against `CLAUDE.md`'s own "drawn or given";
- one guarantee is claimed but the design does not provide it;
- one generalisation is false for one of its three members;
- one key is shaped to keep the fingerprint inside a plan that already changes every song.

---

## Majors

### M1. "A set feel holds over the bars' draws" contradicts *Drawn or given* and v8's own energy and Values rules

**Where.** `plan.md:178-180`, `interaction.md:225-226`.

**What the plan says.** "A set part feel holds in its bars: the bars' feel draws are still made, and not applied. So
the set is used as given."

**Why it is wrong.**
- **`CLAUDE.md`, *Drawn or given*:** "a value supplied in its place … is used as given, a facet set outright as the
  song's, its sections straying a little around it as around a drawn one". The layer below a given value still strays
  around it. That is what "used as given" means here.
- **The same plan applies that meaning elsewhere:**
  - Energy (`plan.md:48-49`): "the appearance's place step still adds".
  - A Values set (`r6-choices` §2): "Every layer below still varies around it … 'Used as given' therefore means the
    address plays the given shift".
- **The plan reverses its own research.** `r6-choices` (c6-principles m6) resolved the feel the other way: "A bar can
  still change it, from the set feel (`Feels.Of(stateMap)` at `C/PatternGenerator.cs:237` reads the merged map)."
- **It costs a special case.** The bar change is a BarPattern-depth value that wins by `CreateLowestLayerWins`
  (`C/PatternGenerator.cs:236-238`). Doing nothing gives the `CLAUDE.md` behaviour. Holding the set means writing code
  that suppresses a deeper layer, which inverts "a choice is its deepest layer's" for one kind.

**Fix.** Drop the sentence and the annex's help "the bars' own changes of feel stop here". The set lands at
`SectionTrack`, and the bars change from it as they change from a drawn feel. Used as given is checked at the
`SectionTrack` value, as it is for the Values sets. If the owner's try-out shows that a set feel must hold:
- reuse the existing pinned path, under which a pinned part "plays … the song's and its section's feel but no bar's of
  its own" (`C/PatternGenerator.cs:232-237`), so there is one mechanism, not two;
- record in the plan that this departs from *Drawn or given*, and why.

### M2. "Settable options are typed … which the compiler enforces" is not enforced: `Peek` must be public

**Where.** `plan.md:170-172`.

**Why the claim fails.**
- **`Peek` has to be public.** The API (`Rmg.WebApi`) is to read settable options through it. `Rmg.Core` grants
  internals only to `Rmg.Tests` (`Rmg.Core/Assembly.cs:3`), so `Peek` cannot be internal.
- **So any code can read past the entry.** Every device in `Rmg.Core/Composition` can then call `Peek` in place of the
  deciding call. A device that does so silently ignores a user's set. That is exactly the failure the typing was meant
  to make impossible.
- **What it replaced was louder.** `r6-choices` §4.4 had a runtime rule: readers throw, with a token only `Settables`
  can make. The plan's reason for dropping it, "so nothing throws on a user's request", misreads that rule. It threw on
  wrong code, for any song that reached the read, with or without edits.
- **`Genre.Lean` does not exist.** `Rmg.Core/Composition/Genre.cs` has no `Lean`. The mood lean is `Genre.AtMood`
  (`:195-238`). It rewrites every choice's options generically through `Mood.Leans`, so it is a transform over
  untyped choices, not a read through `Peek`.
- **The split is unplaced.** A typed split of `GenreChoice` reaches every generic consumer: `GenreChoices.All`, the
  genre editor's serialisation, `AtMood`, `GenreChoiceDescriptions`. The plan neither places nor sizes this work in
  any phase.
- **`Scale` and `Meter` add another gap.** "An option read at both song and section level (`Scale`, `Meter`) is two
  entries" leaves the song-level read of a settable option to go through `Peek` from inside Composition. That is the
  same gap again.

**Fix.** Pick one of these and say which:
- **(a)** Keep the runtime rule from `r6-choices` §4.4: plain readers throw on a settable option; `Decide` and the
  landings use a token. Tests and the API read through a separate accessor that lives outside `Rmg.Core.Composition`'s
  reach. This is a rule that fails only on wrong code.
- **(b)** Keep the types, and add a static test that no type in `Rmg.Core.Composition` other than `Settables` and
  `Genre`'s own transforms calls `Peek`. Say that the guard is that test, not the compiler.

Either way, name `AtMood` rather than `Genre.Lean`, and put the work in RF's steps.

### M3. "Section energy, key and tempo: a set replaces the section's offset … the place step still adds" is false for tempo

**Where.** `plan.md:48-49`, `interaction.md:58-59` and F4.4.

**What the code does.**
- **Energy has an offset.** It is three layers drawn per section: recurrence, arc and own step
  (`C/SectionEnergy.cs:88-115`), with the appearance's step added later.
- **Key has an offset.** `ownKeys[id]` is drawn per section (`C/KeyChange.cs:118-126`), and the lifts and pattern
  changes add to it.
- **Tempo has no section offset and no place step.**
  - `SectionTempo.Generate` (`C/SectionTempo.cs:63-92`) draws a factor **per appearance**, from
    `AppearanceStream(SongStream.SectionTempo, place)`.
  - A return keeps its earlier tempo only by a `KeepChance` draw.
  - A metric modulation is taken relative to the appearance before.
  - "The first section sets the song's tempo" forces 1.
- **The plan contradicts itself.** `plan.md:153` lists tempo among the draws, while `:154` lists "the tempo factor" as
  a hand domain.

**What goes wrong.** A builder told to "replace the section's offset" for tempo finds nothing to replace. The annex
also promises "Key and tempo read the same way: '… (song chose +0)'", which tempo cannot show: the song's choice
differs per appearance.

**Fix.** State tempo on its own terms:
- A tempo set replaces the factor of every appearance it reaches. Every draw is still made: `hasOwn`, `factor`,
  `keeps`, `modulates` and `ratio`.
- A set on the first section is reported as overridden by "the first sets the song's tempo".
- The row at Every shows "varies" when the drawn factors differ (`interaction.md:216-217` already has that form).
- Keep "offset plus place step" for energy and key only.

### M4. `line.Appear`'s key is shaped to keep the fingerprint, and it ties a line's seed to the section's passes

**Where.** `plan.md:110-113`.

**What the plan says.** "For copy 0 the key stays `pairs * ordinal + pair`, so no song changes; a copy's key is
`Key(Key(ordinal, copy), pair)`."

**Why it is wrong.**
- **It is a lookup left mixed to keep the songs.** `CLAUDE.md`, *Songs change on purpose*: "code is never bent to
  keep it (draw orders kept by hand, helpers shaped round a draw, lookups left mixed); the change is made deliberately
  instead". This key is two formulas, linear for copy 0 and hashed for a copy, kept mixed only so that no song changes.
- **The linear form reads something it is not about.** `pairs` is the section's passes halved
  (`C/SectionGenerator.cs:1412-1418`). A passes set (3a) or a length lean that changes one section's plays therefore
  re-keys the improvised line of every later appearance of that section, not only the added pair. That breaks *A
  decision reads what it is about*.
- **The cost is already paid.** Phase 0 changes every song on purpose, so the uniform key costs no extra change to the
  songs.

**Fix.** Use one key, `Key(identity, pair)`, where `identity` is the appearance identity (`plan.md:118`, `r6-form` §3).
Land it in phase 0 beside (a)-(c) as a fourth reason ("a line's seed reads its section's passes"), or count it in 2a.
The appearance identity itself (copy 0 being the appearance, a copy `Key(ordinal, copy)`) is a tree, not a mixed
lookup, and can stay (see n4).

---

## Minors

### m1. Phase 0 is "one commit" but sized 3-4 steps, and 256 of 256 can verify nothing

**Where.** `plan.md:74-86` and the phase table.

**Problems.**
- Three re-keyings in one commit each change every song, so the count says nothing about any one of them.
- `CLAUDE.md` allows "a refactor may change songs by moving draws alone … the songs it changed counted and traced to
  the move". A re-key should leave every distribution as it was.

**Fix.**
- One step and one commit per part, each counted.
- Add a check that the corpus report tests' numbers stay within their noise before and after: energy spread, fills
  per song, key changes, coverage. That shows each change only moved draws.

### m2. Phase 0(a) leaves the principle it cites broken where ids still order things

**Where.** `plan.md:76-78`, `r6-form` §2.

**What stays.** After role keys, these still read the first-play id order, so a chorus's coverage still depends on
whether a verse precedes it:
- `DrumCoverage` orders its candidates by id (`C/DrumCoverage.cs:32-33`, cited in `r6-form`);
- `GenerateSections` orders by id (`C/SectionEnergy.cs:94`).

`r6-form` rejects ordering by key as an "unbounded audit". Yet phase 0 is the one window where such a change is free.

**Fix.** Either order coverage by `SectionKey` in phase 0 (energy no longer needs the order once (b) gives each
section its own stream), or state in (a) what still reads id order and why that is accepted.

### m3. "A set below a song gate" is a one-sentence special case, not data

**Where.** `plan.md:181-182`.

**What is missing.**
- The registry has a general relation for one row depending on another's value: "an entry may refine another …
  named as data". The gate is the same kind of relation, a section's device under the song's gate, but the plan
  states it as prose with no field.
- It does not say that the device's song-level parameters must be drawn whether the gate is on or off. Only then does
  "the draw is still made, so no other stream moves" hold, and the device have values to play when a section opens it.
- `CLAUDE.md`'s two levels ("the song's chance reaches its end and the parts' share may stop short") are not named.

**Fix.** Give an entry an optional `Gate`, the song-level entry it overrides at its address, as data beside
`Refines`. Add a static test that every gated entry's device draws its parameters "all the same" (the codebase's
idiom, as at `C/KeyChange.cs:139`). Where one does not, its step in 3c counts the songs that change.

### m4. `Unaudited` is a named default that any new choice can take

**Where.** `plan.md:167-168`.

**Problems.**
- Making `SetAt` required from RF, with `Unaudited` allowed, touches all 189 declarations.
- It guards nothing: a choice added between RF and 3c can declare `Unaudited` just as easily. `CLAUDE.md`, *No silent
  defaults*, is met in letter only.
- Nothing says that `Unaudited` goes away after 3c's audit.

**Fix.** Either require `SetAt` only from 3c (as `r6-choices` §6 did), or freeze the `Unaudited` set in a test listing
the choices allowed it. Then a new choice cannot join, and 3c deletes the value.

### m5. "Which musical rules hold on a given form is data on each rule" can become a way to relax a failing rule

**Where.** `plan.md:274`.

**The risk.** `CLAUDE.md`: "a rule that fails is a bug to fix, a calibration that drifts a sample to widen". A
per-rule opt-out for edited forms is an easy way out.

**Fix.**
- The default is "holds".
- An opt-out names the edit that breaks the rule (for example "a dropped section leaves its drum to `LandTheUnheard`").
- A test asserts the rule does fail under that edit, so the opt-out cannot go stale.

### m6. The address list has no drum role, though RF sets by role

**Where.** `plan.md:116-121`.

**The gap.** A part is its `TrackRole`, and every drum track's role is `Drum`. RF sets a rhythm and a feel per drum
role, and All drums writes "one exact set per drum role" (`interaction.md:234-239`). `r6-choices` §1.3 lands them by
section drum role.

**Fix.** Add `(section, appearance?, Drum, drumRole)` to §5, and say whether a drum-role set follows the role or the
drums taking it when a section reassigns roles.

### m7. "Two orders" is one order stated twice, and each statement has a gap

**Where.** `plan.md:59-65`.

**The gaps.**
- The take order lists "bar pattern, then section, then a part across the song" and leaves out "part in section",
  which `r6-choices` §3 had.
- The set order says "narrower beats broader", which is defined only where one address contains the other.

**Fix.** State one order: one appearance over every appearance, then the address that contains the other, then more
fields, then a named concern over Everything. Apply it to takes and to sets separately, which is what "never
competing" means. Say that one entry's set addresses form a chain (part across the song ⊃ part in section ⊃ part in
an appearance), so the order is total for sets.

### m8. The page does the engine's arithmetic for All drums

**Where.** `interaction.md:234-239`.

**The problem.** "Each the role's inherited value plus the step, held at the setting's ends", with the one-sided
settings (`r6-choices`: three of the six move one way only). That is scale knowledge living in page code, against
"the page names no device" (`plan.md:242`).

**Fix.** The registry serves each Values entry's step and its live ends, and the edit record serves each role's
inherited value. The page only adds and clamps by those numbers. A role with no inherited value in the section (no
drum takes it) gets no set, and the slider says so.

---

## Nitpicks

- **n1.** "A test proves take seeds disjoint from the song's" (`plan.md:56`). Hashed seeds cannot be proven disjoint.
  What can be tested structurally is that `TakeDomain` is a stream number no draw uses. Say that.
- **n2.** "Energy is the one hand-made entry, beside the domains no option has (the tempo factor, the resting parts)"
  (`plan.md:154`) reads as one entry and as three. Say three hand entries.
- **n3.** "All 234 stream members" (`plan.md:69`). `SongStream` has 158 and `SectionStream` 75, which makes 233. Name
  the 234th, or correct the count.
- **n4.** The appearance identity (copy 0 is today's key, a copy is `Key(ordinal, copy)`, `r6-form` §3) is a tree in
  which copy 0 *is* the appearance. It is not a fingerprint-shaped lookup like M4's, and should be kept. Say so
  beside M4's fix, so that the two are not confused.

---

## Checked and found sound (none found)

- **No composite entries** (`plan.md:163-165`). This is the right simplification. Exact sets, with the page writing
  one per role, remove a third kind of value and its precedence rule (subject to m8).
- **Section energy and key sets replacing the offset.** They match *Drawn or given* (the place step strays around the
  set) and the code (`C/SectionEnergy.cs`, `C/KeyChange.cs:118-126`). Only tempo fails (M3).
- **Stages through `SectionAt` and the upkeep line.**
  - `SectionAt(index)` is the appearance's unappeared variant (`r5-appearance:27`).
  - The 48 reads in 18 files match the plan's 49 within one.
  - Taking `SectionOf` away from stages makes a later device honour one-appearance edits by construction.
  - The `CLAUDE.md` clause states it in the file's own style.
- **Rows refining others as data** (`plan.md:155-156`). One relation and no per-device case. m3 asks for the gate to
  join it.
- **Phase 0's justification.** Each part is verified:
  - (b): one shared context in id order, `C/SectionEnergy.cs:88-110`;
  - (c): `PlaceKey` by index, `Rmg.Core/Songs/SongMap.cs:114-118`, against its own doc at `:108-111`;
  - (a): ids numbered by first play.

  Bundling (a) because (b) and (c) already change every song is legitimate under *Songs change on purpose* (but see
  m1, m2 and M4).
- **`LandTheUnheard`** for drum coverage on an edited order is an existing mechanism (`C/FillGenerator.cs:141-177`),
  not a new device.
- **Sizes.**
  - 0 + 1a + 1b + 2a + 2b + RF = 38-50.
  - Adding 2d and 2f gives 55-71.
  - Adding the rest gives 88-117.

  Fixing M2 adds about 0.5-1 step to RF. M4 costs nothing if folded into phase 0.
