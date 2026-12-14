# Track editor, critique 6: principles and overengineering (plan v6)

Lens: CLAUDE.md's principles and needless cost, concentrated on v6's additions (phase 0, `GivenForm`, variants,
precedence, Choices here, the upkeep line, sizes, the smallest editor). Read: `CLAUDE.md`, `01-facts-engine.md`,
`plan.md` v6, `interaction.md` (with §11); `r5-form`, `r5-appearance`, `r5-choices` to check cited claims; code at
`fe19afbe` where named.

| Grade | Count |
|---|---|
| Blocker | 0 |
| Major | 7 |
| Minor | 10 |
| Nitpick | 3 |

---

## Majors

### M1. The phase 0 justification and annex D3 disagree, and the plan's "what it buys" is the wrong reason

- **Evidence.**
  - Plan §3 (`plan.md:82-83`): "A section's draws no longer depend on the form … Takes therefore apply by key on any
    form, and `madeOn` is not needed."
  - The binding annex still says the opposite. D3 (`interaction.md:14-15`): "On a form change, set values are
    re-applied by role and takes are not applied." F5 step 4 (`interaction.md:295-297`): "every take of a re-laid form
    go under Not applied". §11's list of what it overrides (`interaction.md:345-347`) does not name D3 or F5.
    `r5-form` §Recommendation 3 says "D3 and plan §4 change", but v6 changed only the plan.
  - For **form edits** the role keys buy nothing: `GivenForm` makes the ids from `Base` in first-play order
    (`r5-form` §2, "The engine makes ids from `Base` … So the structure, and everything keyed by it, is the song's
    own"), the energies are read from `Base`, and the appearance identity is `{base index, copy}`. Section streams,
    energy steps and `AppearanceKey`s therefore hold under any `Order` whatever the key. Only `PlaceKey` (c) is needed
    by form edits. Role keys (a) and the energy stream (b) pay off only on a **song-level re-lay** (Let the form change,
    length, genre, facets), which is exactly where D3 still drops takes.
  - So, as the documents stand, phase 0 changes 256 of 256 songs "for the editor" while the editor discards the one
    benefit that needs it.
- **Why it matters.** CLAUDE.md, *Songs change on purpose*: "the change is made deliberately instead, and its commit
  says how many … it changed". A deliberate change needs a true reason. A builder of 2a following the annex builds
  take-dropping on re-lay; one following the plan builds re-application.
- **Fix.**
  - Rewrite D3 and F5 step 4: on a re-laid form, takes and set values are re-applied by key; an address whose section
    or appearance is gone is Not applied. Add D3/F5 to §11's override list.
  - Justify phase 0 in CLAUDE.md's own terms, which hold without the editor:
    - (b) today draws every section's own energy step from **one shared context in id order**
      (`C/SectionEnergy.cs:89-110`, `own` from `Stream(SongStream.Dynamics)` at `C/SongDecisions.cs:265`), so one
      section's step depends on which other sections exist. That breaks *Streams*: "never shared with another
      part's, so that a change to one leaves the others as they were".
    - (a) a chorus's material depends on whether a verse played before it (ids "numbered in the order the roles first
      play", `C/SongForms.cs:172`). That breaks *A decision reads what it is about*.
    - (c) a fill's seed moves when an earlier appearance is added. That is the same *Streams* rule.
  - Then (b) and (c) are not scope creep. They are the right code, and the commit can say so.

### M2. "A set value beats a take at the same scope" makes a narrower take override a broader set, which §11.3 contradicts and nothing needs

- **Evidence.**
  - Plan §1 Precedence (`plan.md:56-58`) orders appearance first, then depth, then "A set value beats a take at the same
    scope". `r5-appearance` §2 spells out the consequence: "'this chorus: take 4' beats 'every chorus: set'".
  - Annex §11.3 (`interaction.md:448-450`): "A take of the part redraws its unset choices; its set ones stay." Under
    the plan's rule, a this-chorus Melody take would drop the every-chorus "Speed −1" in that chorus. Under §11.3 it
    keeps it. One of them is built wrong.
  - Plan §1 "Set" (`plan.md:42-43`): "The draw is still made and then replaced." A take picks the **seed** a stream
    draws from, and a set replaces a **value** after the draw. They act on different things and compose without any
    precedence between them: draw from the winning take's seed, then apply the winning set.
  - Annex §1's note "your take 2, set aside" (`interaction.md:45-46`) is wrong for the same reason. The take is not set
    aside. It still plays every other draw on its stream.
- **Principles.** *Generalization over hardcoding*: one rule per axis beats a cross-kind tie-break. *State decides*: a
  set is a given value, and *Drawn or given* says "used as given".
- **Fix.** State two independent precedences. Seeds go by take precedence (appearance, then depth, then fields, then
  concern). Values go by set precedence (appearance, then depth). A set always applies over whichever seed drew. Delete
  "A set value beats a take at the same scope", and reword annex §1's note: "Set by you; your take 2 still plays the
  rest of this part".

### M3. Variant isolation is specified as "three caches never written"; reads and first-play decisions leak too

- **Evidence.**
  - Plan §6 (`plan.md:132-134`): "Three caches … are guarded so a variant never writes them."
  - Reads are also a problem. `HarmonyOf` returns `_harmonies[plan.Id]` when present (`C/SectionGenerator.cs:561`).
    A variant keeps the section's id, so a variant made after its section reads the section's chords, and a
    Chord changes take of its own is silently not played. `r5-appearance` §1a says "neither write them nor read the
    section's cached harmony"; the plan dropped the read.
  - Generation order is also a problem. `_loopSource` is set only when the first section is made, and a looping
    section made before it throws (`C/SectionGenerator.cs:205`). If the first section's first appearance is a variant,
    the base section must still be made at that place, before the variant, or the loops throw or loop the variant.
  - First-play decisions also leak. `SongMap.FirstPlays` is "Each section's first appearance as itself, which a stage
    deciding a section once by its notes reads" (`Rmg.Core/Songs/SongMap.cs:64-65`, `DistinctBy(SectionId)`). Broken
    pulse (`C/BrokenPulse.cs:79`) and arpeggio slots (`C/ArpeggioSlots.cs:27`) decide every chorus from the first
    chorus's notes. A "this chorus only" edit to chorus 1 then reaches every chorus.
  - The plan's "19 stage stream points per variant" covers stream keys, not these.
- **Principles.** *A decision reads what it is about*, and *Used as given* (`plan.md:253`).
- **Fix.** In §6:
  - A variant neither reads nor writes the first section's caches. Its harmony is drawn and kept under its own cache
    key.
  - The base section is made where the section first plays, even when that appearance plays a variant.
  - `FirstPlays` becomes distinct per variant, and every stage deciding "once per section by its notes" decides once per
    variant.
  - Add a 2f rule test: a this-one edit to the first appearance leaves every other appearance's notes as with the
    edit off, reach excepted.

### M4. 3a's hand-made section values and 3c's genre options decide the same draws twice

- **Evidence.**
  - 3a sets "key" and "the drums' half or double time" as `Decision<T>`s with hand labels (`plan.md:291`, §"Labels",
    about 34 strings).
  - Those draws are genre options. `keyChanges.sections` and the `sectionKey` pool are drawn at `SongStream.SectionKey`
    by id (`C/GenreChoices.cs:275-285`, `C/SongStages.cs:286`). `feelChances.halfTime` and `doubleTime` are "A
    section's drums in half time" (`C/GenreChoices.cs:824-828`). Stop time and ensemble hits are likewise genre options.
  - 3c then requires "every genre option narrower than the song decided where it is drawn" (`plan.md:160-161`). The
    builder will wrap the same site in both a `Decision<T>` and a genre `Decide`. The result is two rows and two
    addresses for one draw, with no precedence between them.
- **Principles.** *Generalization over hardcoding*: "one mechanism over a case each"; *Keeping it complete* (one source
  of labels).
- **Fix.**
  - Make the genre-option `Decide` 3a's mechanism wherever the value is a genre option's draw. 3a keeps hand
    `Decision<T>`s only for values with no option: energy, passes, who plays and entries, the tempo offset.
  - One registry of decidable things, each with one scope field (see m9) and its label from the genre where it has
    one.
  - This shrinks 3a and 3c together. It is the main work 2f, 3a and 3c can share.

### M5. The completeness rule is a corpus-coverage test, and the suite runs on the day's songs

- **Evidence.**
  - Plan §7 (`plan.md:160-162`): "a corpus test fails when an option narrower than the song is never decided."
  - `r5-choices` G2 kept an explicit "rare" list printed as a calibration. The plan dropped it.
  - The ROADMAP's P1 (`ROADMAP.md:9-19`): "the whole suite runs on the day's songs".
  - A site reached only in some songs (a riff with a breakdown, a figure player, a drum role) will be unreached on some
    days. That fails a "rule" that is about the code, not about every song.
- **Principles.** CLAUDE.md, *Rules and calibrations*: "A test asserts a rule, what must hold of every song … so that a
  musical change moves numbers rather than fails tests"; *Measure*: "a change that redraws the songs meets songs the
  tests never met".
- **Fix.** Make completeness a structural test, not a sampled one. Each option declared narrower than the song is
  either:
  - registered by a `Decide` call site at type initialisation; or
  - forced in a fixed set of songs through a genre naming it alone (a pool of one, a chance of 1), with `Decide`
    asserted reached.

  Keep any corpus share as a calibration with the rare list printed.

### M6. Annex §11.2 keeps r5-appearance's superseded appearance model and the wrong phase

- **Evidence.**
  - `interaction.md:418-419`: "**Form edits** (phase 4). Dropping, moving or repeating an appearance carries its own
    edits as §3 says." Annex §3 is the visual encoding. The "§3" meant is `r5-appearance` §3, where the engine is
    "ordinal-only", the **page rewrites `times`**, and "**Repeat one:** the copy gets copies of its own edits".
  - Plan v6 §5 (`plan.md:117-119`) adopts `r5-form`'s identity `{section, base ordinal, copy}`. Edits follow their
    appearance in the engine, with no rewrite, and a copy (copy ≥ 1) is its own address, so it does not inherit the
    source's own edits.
  - Form edits are phase 2a in v6, not phase 4. The page test "in phase 4, a drop and a move carrying edits"
    (`interaction.md:427`) has the same problem.
- **Principles.** *A part … made from another's notes … takes … its source's choices only where it plays the source's
  line, never the source's whole state*. Whether Play again inherits the copied appearance's own edits is a decision
  (it ties to owner question 5), and the two documents make it differently.
- **Fix.** Rewrite the §11.2 bullet:
  - "Form edits (2a, engine identity). An appearance's own edits follow its identity, and nothing is rewritten."
  - "A dropped appearance's edits are Not applied until Restore."
  - "A repeat starts with no own edits: it plays the section's (owner question 5 may make it copy them)."
  - Move the page test to 2f, with form edits present.

### M7. The smallest editor leaves out the one bottom-level edit the owner named, and puts it about 70 steps in

- **Evidence.**
  - Owner's answer 5 (`plan.md:319-320`): "A part's own rhythm and feel per section are wanted."
  - The smallest editor is 0, 1a, 1b, 2a, 2b (`plan.md:297-298`). Rhythm and feel arrive at the start of 3c (`plan.md:293`), after 2c-2f and
    3a-3b: about 60-80 steps of mostly take completeness (2d is engine-only, 6-8 steps) that the owner never named.
  - 3c's rhythm needs little:
    - a `Decide` core with its edit record and rows, which is 3a's engine;
    - rhythm via `GenreRhythm.Of` as a layer that "draws nothing" (`plan.md:149-150`);
    - a feel depth (m7);
    - scope tags for the `rhythm.*` and `feel.*` families only.
- **Fix.**
  - After 2b, cut a slice "3-core + rhythm and feel, every appearance": `Decide`, `DecisionValue`, the rows, the rhythm
    layer and the part feel. That is about 5-7 steps, and it goes in the smallest editor (about 34-46 steps).
  - Per-appearance comes with 2f. The full scope data and the completeness test stay in 3c.
  - This also gives 2a's `LastRepeat` (m10) a home.

---

## Minors

**m1. Phase 0 before P1's open failures.**
- *Evidence:* the 7 open older failures are on the day's songs (`plan.md:327-328`). CLAUDE.md, *Measure*: "each failure
  is checked against the committed code over the same songs". Re-keying redraws those songs, so a failure found before
  phase 0 is no longer on the same notes after it.
- *Fix:* say in the plan that phase 0 lands after the open failures are traced, or that their seeds are recorded and
  re-checked at the pre-phase-0 commit.

**m2. The role key's namespace is missing from the plan.**
- *Evidence:* plan §3 (`plan.md:76-77`) says "keyed by its role, or by its id for a `Free` section". `r5-form` §1 needs
  `~(long)role` and explicit `SectionRole` numbers. Without them, a free form's intro shares the streams of free
  section 5 (`(long)SectionRole.Intro`). That breaks *Streams*.
- *Fix:* name the namespace and the explicit numbers in §3. `KeyOf` throws on an unknown id (no silent defaults).

**m3. "Energies from the base" is stated as a special case.**
- *Evidence:* plan §3, last bullet. `r5-form` §2's table shows the actual rule:
  - section-scope decisions read `Base`;
  - appearance-scope decisions (steps by place, the first appearance's rests, late entries, solo place) read `Order`;
  - the first section (scale, loop source) and the tonic home follow `Order`.
- *Principle:* *Drawn or given*. `Base` is the given structure, and `Order` is how it is played.
- *Fix:* state the general rule (a section's decisions read the given base, an appearance's the order) and list the
  first and last section as its exceptions, in one place. That also covers recurrence and arc without naming energy.

**m4. Two things made from another resolve differently.**
- *Evidence:* the hook intro quotes the first chorus **as heard**, its variant included (`r5-appearance` §1 table;
  `SongMap.IntroPlay` uses `Intro.Source`'s place, `Rmg.Core/Songs/SongMap.cs:82-85`). Loops quote the first
  **section**, never its first appearance's variant (`r5-appearance` §1, "they loop the verse, not verse 1").
- *Principle:* *a part … made from another … stays what it quotes.*
- *Fix:* state the rule: "what is made from notes quotes the appearance; what is made from state quotes the section".
  Or make loops follow the first appearance's variant. Either way, say it in §6 and in §8's reach list.

**m5. Choices' "Values … are an offset" is a lean, not a set.**
- *Evidence:* plan §1 "Values are exact" (`plan.md:44`). §7 "Values are an offset" (`plan.md:149`). `r5-choices`
  `Shift`: "the genre's shift plus the set offset, clamped to −1..1".
- The round trip (`plan.md:251-252`) and "Used as given" (`:253`) rules do not apply to it. CLAUDE.md, *Architecture*
  says offsets are additive, and the plan does not say whether a this-chorus offset replaces or adds to an every-chorus
  one.
- *Fix:* name it as a third edit kind, "a lean". Exempt it from the round trip, assert instead that offset 0 changes
  nothing, and state that a narrower edit's offset **replaces** a broader one. The slider shows the offset from the
  drawn value.

**m6. A set part feel needs a depth of its own, which the plan omits.**
- *Evidence:* `r5-choices` G1. `Rhythm.Feel` is lowest-layer-wins, and the section's change is at Section depth (`C/SectionGenerator.cs:257`). Two different values at one depth throw
  (`Rmg.Core/Events/StateKinds.cs:144-150`). At Track depth, the section's change beats it.
- *Fix:* 3c names the new `SectionTrack` depth between Section and BarPattern, and a 0-of-256 check for the renumbering.
  CLAUDE.md, *Architecture*: "a note's own over its part's and its section's".

**m7. Pocket per part is outside the one mechanism.**
- *Evidence:* `r5-choices` row 8. The pocket has "Stream: none (a rule)", and the genre's `pocket` is one song value
  (`C/GenreChoices.cs:549`), "a per-part dimension the genre does not have". So there is no draw to replace, and it is
  not "the genre's own choice". The plan lists it in Feel (`plan.md:153`).
- `r5-choices` drops register and glide for the same reason ("new behaviour, not a set").
- *Fix:* drop pocket per part from 3c. If wanted, add it first as a per-part genre option, which then becomes settable
  by the mechanism.

**m8. Scope "where drawn" and scope "where settable" are conflated.**
- *Evidence:* plan §7 "Every genre option carries its scope … `Decide` throws on the wrong scope". Articulation is drawn
  per song but is to be set per section (`r5-choices` §2, "Articulation and pocket get a section scope cheaply").
- Separately, plan §6 puts "Section-wide only" on the `Decision`, and §7 puts scope on the genre option: two scope
  fields.
- *Fix:* one field, *the narrowest address a set resolves at*, on one registry (with M4). Document that the draw site
  may be broader.

**m9. The upkeep line misses the invariants v6 itself creates, and is a line where a type would hold it.**
- *Evidence:* `plan.md:242-243` covers concerns and scope only. Two more invariants arrive with v6:
  - phase 0: every section stream goes through `KeyOf`, never `Stream(s, id)`;
  - 2f: an appearance's section is read through `SectionAt`, not `SectionOf`.

  A device written next month in today's style breaks role keys or this-one edits, and no listed test catches it. The
  0-of-256 fingerprint does not, because it is a new draw.
- The line is also not tied to the phase that creates each mechanism. CLAUDE.md would state rules about code that does
  not exist yet.
- *Fix:*
  - Make the stream API take a `SectionKey` type, not an `int` id.
  - Make `SectionOf` unavailable to stage code.
  - Add each clause to CLAUDE.md's *Streams* and *Measure* bullets in the phase that builds it (2b concerns, 0/2f
    keys and `SectionAt`, 3c scope).

  I grade this minor rather than major because the type-level fix is small and can be folded into those phases.

**m10. `LastRepeat` in 2a.**
- *Evidence:* plan §4 and phase 2a (`plan.md:108, 285`). It is a `Decision<bool>`, but `Decision<T>`, `Decide` and
  `DecisionValue` are 3a's engine (`plan.md:291`). Annex §11.1 gives it no control.
- *Fix:* do one of these:
  - drop it from 2a (the last repeat is re-derived, and that is fine for the first form edits);
  - make it a field of `GivenForm` (`Tail: bool?`), given in the same way as the form;
  - add it with the Decide core of M7.

**Overengineering checked and found sound.** These are not counted as findings:
- **Use in every chorus** is an address rewrite on the page, and it sounds the same because the take seed leaves the
  appearance out.
- **The boxed badge** is a shape that the accessible name needs.
- **Play again's own variations** cost the same as an exact copy, since the identity `{…, copy}` is already there.
- **Variants** over "make unique": `r5-appearance` §1(b) shows the id is load-bearing in about 15 places.
- **Phase 0's (b) and (c)** are the right code once M1's reasons are used.

## Nitpicks

- **n1.** Owner questions 2 and 3 are cited as settled. "(owner question 2)" is at `plan.md:128`, and "(owner question
  3)" at `:159`. Both are still open at `:329-333`. Mark the plan's choice as the recommendation it builds on.
- **n2.** "470 of 470 others" (`plan.md:80`) differs from the commits' "of 463 others" (`git log`, `fe19afbe`). Name
  the date or offset measured, so the phase 0 commit compares like with like.
- **n3.** In §1 Precedence, "a section, then a part across the song" ranks two axes (time and part) as one depth
  order. Saying "a part across the song is the broadest" would read truer, and pairs with M2's two-axis wording.
