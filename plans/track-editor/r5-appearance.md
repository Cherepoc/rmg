# Track editor, research 5: every appearance, or just this one

Owner's answer 6: an edit to a section or to a part in a section can be made for **every appearance** or for **one
appearance only**. Read from the code at `fe19afbe`; nothing built or run. `C/` = `Rmg.Core/Composition/`.

## Recommendation

1. **The model: layered edits, not a fork.** An edit's address may carry `times`: `{section, times}`,
   `{section, times, role}` and `{section, times, role, letter}`. An edit without `times` is for every appearance. One
   with `times` is for that appearance alone, and it wins there. Every-chorus edits made later still reach the 2nd
   chorus wherever it has no edit of its own. This is option (c) as the user sees it.
2. **The mechanism: an appearance with edits of its own is made as a variant of its section.** This is option (a).
   - Today `generateSection` is cached by section id (`C/SongDecisions.cs:407-408`). It becomes cached by
     **(id, the appearance's own edits)**.
   - An appearance with no edits of its own gets the section as today, as the same object, so 0 songs change by
     construction.
   - A variant is made by the same `SectionGenerator.Generate`, with the appearance's own edits placed over the
     section's. It keeps the section's id. So the appearance key, the carried rests (`restedBefore`), `TimesBefore`,
     `IsFirst`, the hook and the tail all stay as they are.
   - Two appearances with equal own edits share one variant.
3. **The take's seed leaves `times` out.** A take number names one draw of the section's stream. `times` only says
   where that draw is played.
   - So switching an edit between "this chorus" and "every chorus" keeps how the 2nd chorus sounds.
   - A form edit that moves, drops or repeats an appearance can carry its edits along and keep their sound.
   - This changes `r4-engine` §3's `EntryKey`, which folds `Times`. Nothing is built yet.
4. **The stages read the appearance's own section.**
   - `SongDecisions` gets `SectionAt(index)`: the appearance's unappeared variant. It is `SectionOf(Played[index])`
     when the appearance has no own edits.
   - The 48 `SectionOf(id)` reads in 18 files become `SectionAt(index)` where they read an appearance.
   - The 19 stage stream points keyed by section id are drawn per variant, not per id: stop time, ensemble hits,
     pushes, ghosts, inner lines, suspensions (two points), polymeter (two), mutations, the section's pedal, its key,
     the fill feet, call and response, figures, figures under solos, strums, and broken pulse (two).
   - With no own edits, variants are ids, so the draws are unchanged.
5. **What stays section-wide.** The section's shape is planned before any section is made, and every address stands on
   it: its meter, phrases, phrase bars, short bar, and the drum kit planned with the song's coverage. Those rows offer
   only "Every chorus". Everything made with the section, or after it, can be set or taken per appearance, passes
   included.
6. **Precedence.** `times` comes first: for one appearance, an edit with `times` beats one without. After that come the
   plan's rules, then the annex's "a set value beats a take", which now holds at the same scope only.
7. **Rearranging (phase 4).** The engine knows an appearance only by its ordinal, `times`. The page carries each
   appearance's own edits through a form edit by rewriting their `times`, in the same undoable change. Dropping an
   appearance removes its own edits, and Undo brings them back. Under answer 7, the address `(role, times)` holds
   wherever the user did not move an appearance of that role.
8. **The page.**
   - The top of "This" gets one switch: **Every chorus | This chorus (2nd of 3)**. It governs every row and the die
     below it, and the key A toggles it.
   - The outline keeps one meaning, the selection, which is now what the next edit reaches: every appearance, or the
     one.
   - An edit for one appearance has a **boxed** badge on that cell only.
   - **Use in every chorus** promotes such an edit.
9. **Size.** A new phase **2e "This one"** after 2d, of **7-9 steps**. Then +0.5 in each of 3a, 3b and 3c for the
   value rows, and +1 in phase 4 for carrying edits through form edits. That is about **9.5-12.5 steps** in all. It
   cannot come before 2c, because 2c brings the carrier to the stage stream points.

---

## 1. The options, and why (c) on top of (a)

### What is per section today (verified)

- **Each section is made once and cached.** `generateSection` is
  `id => sectionGenerator.Generate(PlanOf(id), sectionDrums[id], playsLean)`, cached
  (`C/SongDecisions.cs:407-408`). `SongDecisions.SectionOf` is that function (`:33`, documented at `:13`).
- **An appearance only varies the section it is given.** Each one is `generateSection(id).Appear(...)`
  (`C/SongDecisions.cs:523`, `C/SectionGenerator.cs:1311-1399`), which redraws:
  - its rests: from `Derive(ArrangementSeed, appearance)` for a later appearance, intersected with those before
    (`:1329-1333`);
  - its texture (`:1358`);
  - its solo;
  - its late entries;
  - its lines, re-placed with improvisation (`Appear(int, double)`, `:1401`).

  Everything else is the section's: harmony, drums, patterns, facets, devices and passes.
- **Section streams are keyed by id alone.** `StreamSeed(id, s) = Derive(Derive(_seed, id), s)`
  (`C/SectionGenerator.cs:207-220`). There is no place for an appearance.
- **Stages draw section decisions once per id** from `song.Stream(SongStream.X, id)`, as a dictionary keyed by id. For
  example:
  - pushes: `C/Pushes.cs:18-20`;
  - stop time: `C/StopTime.cs:67-73`;
  - polymeter: `C/SongStages.cs:386-399`;
  - fill feet: `:427`;
  - the section's key: `:286`.

  The stages read a section through `SectionOf(span.SectionId)`, 48 reads in 18 files.
- **So `r2-rolls`' "the engine side of 'this chorus only' is free" holds only for streams already keyed by appearance**
  (`AppearanceStream`, 37 points, and the fills' `PlaceKey`). It does not hold for content: a part, the chords or the
  drums.

### (a) An appearance with edits of its own is made as its own section, cached by (id, its edits)

- **The cache.** The key is `(id, OwnEdits)`. `OwnEdits` is the canonical list of edits carrying this appearance's
  `times`, with `times` dropped. Empty means the section as today: `generateSection(id)`, the same object.
- **Generation.** `Generate(PlanOf(id), sectionDrums[id], playsLean)`, under an edit view with the section's edits and
  its own on top. The section stream points (`StreamSeed`, `Stream(id, s, place)`, the letter point and the melody
  sub-streams) ask the carrier as in 2a, which answers with the own edits first.
- **What must be guarded.** `Generate` and `HarmonyOf` write three caches only for the song's first section, and keep
  one per id:
  - `_loopSource` (`C/SectionGenerator.cs:419-421`);
  - `_loopHead` (`:568-569`);
  - `_harmonies[plan.Id]` (`:570`).

  A variant must neither write them nor read the section's cached harmony. Its harmony is drawn fresh and kept under
  its own key. That is two conditions and one cache key.
- **The appearance loop in `Draw`.** It reads `generateSection(played[index])` for:
  - the energies (`:439`);
  - "plays no solo", which reads breakdown and calm (`:473`);
  - the solos' facets (`:479-512`);
  - the riff intro (`:453`);
  - the fade (`:417`, the last form appearance);
  - `Appear` (`:523`).

  Each becomes `sectionAt(index)`. These are about 10 call sites in one function.

### (b) "Make unique" (FL Studio): the appearance becomes a section of its own

To keep "the chorus with another melody" and not "another chorus", the new id would have to draw as its source.
That is a `DrawsAs` for sections, like the riff twin's (`C/SongDecisions.cs:156`). And every table keyed by id
would need the new id:
- `sectionMeters`, `sectionDrums`, `sectionEnergies`, `Roles` and `shortBars`;
- `averagePlaces` and `restedBefore` (`:434, 555`);
- `AppearanceKey` and `TimesBefore` (`:141`, `Rmg.Core/Songs/SongMap.cs:104`). The new id's first appearance would
  count as times 0, losing "parts only join as a section comes back";
- `IsFirst`, `plan.TonicHomeSectionId`, `Repeats` (`sectionIds[^1]`) and `HookOf`.

The id is load-bearing in about 15 places beside the streams. As a user model, a fork also stops later every-chorus
edits from reaching the copy. That is FL's semantics, and owner question 1 asks about it. **Rejected as the
mechanism.** As a user model it is only offered if the owner wants it, and then it is (a) with the section's later
edits not inherited.

### (c) `times` in every address, the take entry carrying it

(c) is the wire and the precedence, and (a) is how it is realized. The wire already accepts `Times` (`r4-engine` §3-4).
Without (a), a `times` entry at a section stream point has nothing to act on, because the section is made once.

### Does it still read right musically? A chorus whose 2nd appearance has another melody (a Melody take at `{Chorus, 1, Melody}`)

| What | What happens | Why (code) |
|---|---|---|
| Its chords' voicing | It works. The voicings are led over the notes as played, so a chord after the 2nd chorus may be voiced otherwise. That is reach, as listed (plan §5). | The `Realizer` realizes the whole song in order (`C/Realizer.cs:28-56`) |
| Reharmonisation | It is decided again under the 2nd chorus's melody, per appearance. That is reach inside the target. | Decided under the placed melody (`C/SongStages.cs:465-499`) |
| Its fills | Unchanged. Fills are drawn per line by `PlaceKey`, before the lines. | Stage 12 comes before 15 (`01-facts-engine` §1). `PlaceKey` is per appearance index (`SongMap.cs:114-118`) |
| The hook intro | It quotes the **first** chorus, as heard. A melody of the 2nd's own is not quoted. If the 1st chorus has an edit of its own, the intro quotes it, because the intro block is made from that appearance's section and its notes copied from it. That is "a part made from another stays what it quotes". | `Assemble` makes the intro from `sections[quoted]` (`C/SongFormGenerator.cs:222`), the appeared list. `HookIntro` copies the first chorus span's notes (`C/SongStages.cs:826-870`). `QuoteHook` works by position (`:470-472`) |
| Loops of the first section | They loop the first section as made for **every** appearance. An edit to its 1st appearance alone does not reach them: they loop the verse, not verse 1. | `_loopSource` is set when the first section is made (`C/SectionGenerator.cs:419-421`). The variant guard (§1a) keeps it the section's |
| The riff's twin | It follows the riff's notes in that appearance. Whether the twin leads (`TwinLead`) is the variant's, if its own edit rolls it. | Doubled from the notes (stage 22). `TwinLead` is drawn in `Generate` (`:339-340`) |
| The melody's question and answer, and improvisation | Per appearance as today, now over the variant's line. | `Appear(int, double)` (`:1401-1425`) |
| Rests carried | The 3rd chorus cannot rest more than the 2nd did, so a "Who plays" edit of the 2nd's own can change the 3rd's rests. That is reach, by a rule. | `drawn.Intersect(before)` (`:1333`), `restedBefore` by id (`C/SongDecisions.cs:528, 555`) |
| The drum kit | It is the section's, planned with the song's coverage. A drum take of the 2nd's own redraws the drum parts, bars and patterns inside that kit, and moves no other section's drums (no coverage reach). | `sectionDrums` planned and `DrumCoverage.Cover` before any section (`C/SongDecisions.cs:377-385`) |

### The cost

- **One more `Generate` per distinct variant**, at most one per appearance. Appearances without own edits share the
  section's.
- **Guess:** a section's make is about 5-15 ms of the 127 ms mean make (`r4-engine` §1 measured only the 5.3 ms before
  the first section). So one appearance edit costs about +5-10%. The worst case, every appearance its own, about
  doubles the section-making part, perhaps +30-40% of a make. **2e's first step measures it.**
- Nothing else is paid. The stages run once per song as today, iterating variants (as many as the ids when nothing is
  appearance-edited).

## 2. Precedence

**The rule.** Among the edits reaching one stream, or one decision, in one appearance:
1. An edit carrying this appearance's `times` beats one without.
2. Then the plan's order: a bar pattern, then a section (a part in it), then a part across the song, then none.
3. Then more fields set.
4. Then a named concern over Everything.

**Sets and takes on one decision.** A set value beats a take **at the same scope**. So "this chorus: take 4" beats
"every chorus: set". The narrower the aim, the more it wins. The annex §1 note becomes: "A set value and a take on one
decision at the same scope: the set value wins".

**Why `times` is the most significant key, and not just one more level.**
- **Every-chorus bar take, then a this-one part take.** The user sets "every chorus: bar 5's melody, take 2", then
  "the 2nd chorus: melody, take 4". In the 2nd chorus the part take wins at the letter point too. The bar's seed
  derives from the part's stream draw (`C/PatternGenerator.cs:72-76`), so the bar take would be another draw anyway
  (plan §1, Bar patterns).
- **The bar take stays.** Annex M6 removes a bar-pattern take when a take covers it, and that applies only where the
  cover is complete (same or broader scope). Here the bar take still plays in every other chorus. In the 2nd chorus it
  is shown set aside.
- **A part across the song.** "Melody across the song: take 3", then "the 2nd chorus: Everything, take 1". The 2nd
  chorus's melody comes from its own Everything take, as a section take beats a part across the song today.

**The number line.**
- **The rule.** "Another take" at "this chorus" numbers from the highest take of the same (section, concern, role) at
  any scope, plus one. Since the seed leaves `times` out, a this-one take with the covering take's number would play
  the same, and a roll would do nothing.
- **What it gives.** The stepper at "this chorus" steps through the section's heard takes too. "Try the 2nd chorus on
  the take I heard in every chorus" is then one ‹.

**The entry key** (`r4-engine` §3) loses its `Times` fold. Everything else stays: concern, section, role, letter, bar
and n.
- Appearance-keyed and position streams still differ per appearance, because their own seed `S` already does
  (`AppearanceKey`, `PlaceKey`).
- The disjointness test is unchanged.

## 3. Rearranging and removing, and role-keyed streams

**An appearance is addressed by its ordinal among its section's appearances.**
- It is `times`, `SongMap.TimesBefore` (`SongMap.cs:104`), counting the tail (the last repeat and the fades,
  `C/SongDecisions.cs:421`).
- The page names it "Chorus 2" in the lane, and "the 2nd chorus" or "This chorus (2nd of 3)" in text (annex §2:
  "the 2nd of 3 here").
- The intro (`times = -1`) is not an appearance the user edits. It follows the chorus it quotes, or the first section,
  and has no dice (plan §2).
- The ending is made of the last appearance, so it follows that appearance's own edits.

**The engine's natural per-appearance draws follow the place, the user's edits follow the appearance.**
- Rests, texture, the energy step, solos and every `AppearanceStream` are keyed by `(section, times)` by design. So an
  appearance moved to second place draws as a second chorus does: fuller, and later in the song's arc. That is right,
  and it is CLAUDE.md's intent for that key (`C/SongDecisions.cs:131-141`).
- The user's own edits are content. The page carries them with the appearance through a form edit, by rewriting their
  `times` in the same undoable change. Because the seed leaves `times` out (§2), they sound the same after the
  rewrite.
  - **Drop an appearance:** its own edits are removed with it. The message says "and its 2 own edits", and Undo
    restores them.
  - **Move one:** its edits go with it, renumbered among its section's appearances. Moving a bridge between two
    choruses changes no chorus's ordinal, so nothing is rewritten.
  - **Repeat one:** the copy gets copies of its own edits, so it plays the same takes and values. Its natural draws
    are its place's.
- The engine stays ordinal-only. There is no appearance identity on the wire.

**Removing Chorus 1.**
- Chorus 2 becomes `times 0`, and its own edits are rewritten to 0.
- It now takes the section's first rests (`appearance == 0`, `:1329-1331`).
- The hook intro now quotes it, with its own edits: it is the first chorus.
- Late entries and energy steps follow the new places, and the message lists them as other cells changed.

**Under answer 7 (section streams keyed by role).**
- In a conventional form the address is `(role, times)`; in a free form it stays `(id, times)`.
- **Under form edits.** The pair is stable under any form edit that does not add or drop an appearance of that role
  before it, and the page's rewrite covers those that do.
- **Under a re-laid form** (a song-level change without form kept), an edit for one appearance is re-applied at the
  same ordinal and reported as re-applied, like the others (answer 7). Where the new form has fewer appearances of the
  role, it is "Not applied: the 3rd chorus is gone".

## 4. What is per appearance, and how

### Already per appearance: `times` in the address is enough

These need no variant. The carrier's appearance and position points resolve `{section, times}`
(`r4-engine` §3; plan §2, Positions):
- rests after the first appearance, and the texture;
- solos, trades, rolls, twins, backgrounds and hits (`C/SongDecisions.cs:477-512`);
- late entries (song-level, read by appearance);
- the section's tempo, key changes and lifts, tempo ramps and rubato;
- line doubling, line chords, melody chords, block harmony and twin timbres;
- tremolo, the tremolo build, the mix filter and surf drops;
- stop time's returns, hat rolls, mutations' appearance draws, drum marks and drum solos;
- the solo lines;
- the instrument plan;
- fills;
- the lines' improvised placement.

### Per appearance only through a variant

- **Everything `Generate` draws** (`C/SectionGenerator.cs:232-424`):
  - the facets, harmony and chords, and the section's state;
  - the drum parts, bars and patterns within the planned kit;
  - the phrase scheme and the letters;
  - every pitched part's track state and patterns;
  - the devices (power chords, chugs, octave bass, drone, riff hook, alternating bass, boogie, twin lead), breakdown
    and form, course and time feel;
  - the first appearance's rests;
  - the passes, deceptive cadence included.
- **Values set per appearance in phase 3.**
  - Energy, through `GetEnergy` for the variant (`:679-698`). Its reach is listed (plan §5).
  - Chords, mode, a device, a part's instrument, and a part's own rhythm and feel (answer 5).
  - Passes. Assembly already takes each appearance's own duration (`C/SongFormGenerator.cs:234-242`), and the lean is
    read from the unedited song (`r4-engine` §1). The fade reads the last form appearance's variant, not the section
    (`C/SongDecisions.cs:417`).
- **The 19 stage stream points keyed by section id** (§Recommendation 4), drawn per variant.

### Section-wide only

The shape planned before the sections:
- the meter (`SectionMeter`, `C/SongDecisions.cs:335-343`), phrases and phrase bars (`:346-356`);
- the short bar (`:617`);
- the drum kit planned with the coverage (`:377-385`).

The swing, the hook, the intro's length and the lean read them per id. Per appearance they would need per-appearance
planning, which is a second planning model for a rare want. Their rows show "Every chorus" with "This chorus" greyed,
and the tooltip "planned with the form". This is data on the `Decision` (`Scope: Section`), not a case in the page.

### The rules, restated

- **No own edits, no change.** With no `times` edit, `SectionAt(i)` is `SectionOf(Played[i])`, the same object, and
  every stage draw is keyed as today: 0 of 256 songs change. A rule test asserts the reference equality on the 256.
- **Round trip.** Every value the song drew, set back at the address it was drawn at, makes the identical MIDI. A
  variant's values were drawn at `{section, times}` for each appearance it plays, and are set back there. Appearances
  given equal values share a variant again.
- **A take touches only its own seeds.**
  - A this-one take changes only the seeds of its concern in its appearance's variant, and its appearance's
    appearance-keyed and position seeds.
  - Every other appearance's seeds are as they were. The recorder of `r4-engine` §8 checks it per appearance.
- **Locality on the music.**
  - Under a this-one edit, every other appearance's unappeared section is equal, and the form, every bar and every
    meter hold.
  - The edited appearance's own bars may change (passes).
  - The appeared sections differ only through the listed reach: carried rests, voicings, and the hook intro when the
    1st chorus is edited.
- **The edited corpus.** `SongEdits.Draw` gains one kind, "a this-one edit": a part take at `{section, times ≥ 1}`, from
  its own stream (`r4-engine` §5). The edits fingerprint moves once, and is counted.
- **The trace.** A variant's section entries are recorded with the appearances it plays. Each section-scope entry gets
  the variant's `times` list (empty = every). The view reads per-appearance values (letters, decisions, "varies") from
  it. The trace grows by a few entries per variant.

## 5. The page (annex vocabulary)

- **The switch.**
  - **Place.** At the top of "This", under the breadcrumbs, for a section or a cell whose section plays more than
    once: **Every chorus | This chorus (2nd of 3)**. The clicked appearance is "this".
  - **What it governs.** Every row and the die below it: Another take, ‹ ›, Original, Keep the original, Keep the
    chords too, the Values and Devices rows, and Remove.
  - **Default.** Every chorus. The plan's "an edit to the chorus is to every chorus" stays the default, and the
    switch remembers its state per selection.
  - **Where it is not offered.** A section played once has no switch. The intro, the riff's twin and the hook intro
    have no dice. Rows of the shape (§4) grey "This chorus".
  - **Its key.** A toggles it in the grid (annex §8 gains one key). It is not called "scope": the die's ▾ is the scope
    menu.
- **The name** follows the switch: "Melody in every chorus (3 times)" or "Melody in the 2nd chorus".
- **The outline** still means only "the selection". The selection is now what the next edit reaches: every
  appearance when the switch says Every, the one cell when it says This. The focus ring stays on the cell. So the
  outline previews the reach of R, and the annex rule "drawn on every appearance of it" becomes "on every appearance
  the selection reaches".
- **Badges.**
  - An edit for one appearance has its badge (`⚄n`, `=` or `●`) **boxed**, on that cell only, or on that appearance's
    column head for a section edit.
  - An every-appearance edit keeps today's badges on every appearance.
  - Where a this-one edit sets an every-chorus edit aside, the cell shows only its own boxed badge.
  - It is a shape difference, not a colour. The cell's accessible name says "your take 4, this chorus only".
- **Rows.**
  - At "This chorus": "Take 4, this chorus only · every chorus: take 2, set aside here". It offers Remove and
    **Use in every chorus**, which moves the edit to the section and replaces the section's own. It sounds the same
    here (§2), and it is one undoable change.
  - At "Every chorus": "Take 2 · the 2nd chorus plays its own take 4".
  - A value drawn per appearance shows "varies: 3 of 4 choruses play the bass" (`r4-engine` §4).
- **Changes.**
  - The rows read "Melody in the 2nd chorus: take 4", in place order: the section's every-row first, then its
    appearances' rows.
  - Clicking one selects that cell, with the switch at This.
- **Form edits** (phase 4). Dropping, moving or repeating an appearance carries its own edits as §3 says. The message
  names them: "Dropped the 1st chorus and its 2 own edits. [Undo]".
- **Below 760 px.** The parts list's header gets the same switch for the selected section.
- **Page tests** (one per behaviour):
  - the switch and its key;
  - the outline at each setting;
  - the boxed badge;
  - Use in every chorus keeping the sound (the bar hashes equal);
  - precedence shown in the rows;
  - in phase 4, a drop and a move carrying edits.

## 6. Size and phase

| Step | Work | Steps |
|---|---|---|
| 1 | Variants: the `(id, own edits)` cache, the three cache guards, `sectionAt(index)` in `Draw`, `SongDecisions.SectionAt`. The rule test of reference equality on the 256, and the cost measured (one, and every, appearance edited). | 1.5 |
| 2 | Stages: the 48 `SectionOf` reads by appearance and the 19 section-keyed stream points per variant (18 files, mechanical). 0 songs changed. | 2 |
| 3 | The entry key without `Times`, the precedence with `times` first, the number line. The rules: a take touches only its own seeds per appearance, locality per appearance, and the round trip with variants. The edited corpus's new kind. | 1-1.5 |
| 4 | The trace's `times` on variant entries; the view's per-appearance values and "varies". | 1 |
| 5 | The page: the switch, its key, the outline, the boxed badges, the rows, Use in every chorus, Changes, the phones header, and the page tests. | 1.5-3 |
| | **Phase 2e "This one"**, after 2d | **7-9** |
| | 3a, 3b, 3c: `Decide` at `{section, times}` reaching the variant; the shape rows greyed | +0.5 each |
| | 4: carrying own edits through drop, move and repeat | +1 |

**Why 2e.**
- It needs 2c's carrier at the stage points: the 19 section-keyed points are among 2c's call sites.
- Its page sits with 2d's other scopes.
- As its own phase, it gets its own try-out: "Give the 2nd chorus another melody; then use it in every chorus. Make
  the last chorus's drums different."
- Folding it into 2c and 2d (engine and page) is the alternative, at the same total.

## Guesses (not verified)

- **The cost.** A section's make is 5-15 ms, so one appearance edit adds 5-10% to a make, and every appearance edited
  adds 30-40%. Step 1 measures it.
- **Breakdown and planned drums.** A variant made a breakdown by an Everything take of its own may not fit the drums
  planned for the section, which read the section's `BreaksDown` (`C/SectionGenerator.cs:655`). Its drum parts then
  play the planned kit in half time. To be tested in step 1. If it plays wrongly, the variant reads its breakdown from
  the section.
- **Coverage.** It still holds under this-one drum takes, because a drum the kit covers stays in the section's other
  appearances. A section whose every appearance carries its own drum take could lose one, and the coverage rule test
  over the edited corpus would show it.
- **The numbers.** 48 `SectionOf` reads and 19 section-keyed stream points were counted by grep. Some reads are
  per-id loops that become per-variant loops, not per-appearance reads.

## Questions for the owner

1. **One chorus changed: does it still follow the others?** You change the 2nd chorus's drums alone, then roll the
   melody of every chorus.
   - **Recommended:** the 2nd chorus gets the new melody too. It keeps only what you changed for it alone.
   - **Otherwise:** the 2nd chorus becomes a separate copy, as FL Studio's "make unique" does, and your later
     every-chorus edits skip it.
