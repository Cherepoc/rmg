# Track editor, research 5: sections keyed by role, and form editing

Owner's answers 6 (sections can be removed and rearranged, now wanted) and 7 (key section streams by role, one deliberate
change to most songs, measured). Read from the code at `fe19afbe`. `C/` = `Rmg.Core/Composition/`.

Everything measured was measured on a prototype in a throwaway worktree on disk (`rmg-worktree-rolekey`, removed after),
with four scratch programs referencing its `Rmg.Core.dll`. The prototype's diff and the programs are in the session
scratchpad (`rolekey/prototype.diff`). No tracked file was changed; the main tree has only `plans/` added.

## Recommendation

1. **Phase 0, before 1a: sections keyed by role** (about 2 steps). It is one measured commit that changes **256 of 256**
   songs (**470 of 470** others). The commit message can report it in three parts, each measured:
   - **(a) Section streams by key: 213 of 256** (452 of 470 others). A section's key is its role in a conventional form,
     and its id in a free one. The 43 songs left alone are exactly the free forms with no intro or outro.
     - The key covers every `SectionStream` (`StreamSeed`) and the 24 song streams placed by a section id.
     - It also goes into `AppearanceKey`.
   - **(b) Section energy by key: +43, so 256 of 256.** A section's own energy step is drawn from a stream of its key,
     not in id order from the shared `Dynamics` context.
   - **(c) Places by appearance: 256 of 256** (469 of 470 others). `SongMap.PlaceKey` takes the appearance's key in
     place of its index in the form.
   - Do it before 1a, so that the view's section address is the key from the first map. No take or link ever holds an
     id, and the corpus moves once, before the second fingerprint exists.
2. **The key is `role` for every section with a role, and `id` for a `Free` one.**
   - A conventional form has one section per role (`C/SongForms.cs:172`).
   - A free form's ids are a function of its own stream: numbered as `SongStructureGenerator` makes the sections, and
     kept as a prefix when the length moves (`C/SongStructureGenerator.cs:49, 102`).
   - So both keys are already stable identities. A first-play ordinal would add nothing, and would change the 43 free
     songs for no gain.
   - Role keys take a namespace of their own (`~(long)role`). Otherwise a free form's intro could share streams with
     its free section 5. `SectionRole` gets explicit numbers, as `TrackRole` does in `r4-engine` §3.
3. **Takes and section edits then survive a re-laid form**, because the section's streams are the same draws. D3 and plan
   §4 change: on a changed form, takes are re-applied by key and reported. `madeOn` is no longer needed to resolve
   anything, and is dropped; the page sees a re-lay by comparing the forms in the views.
   - What still moves is music the form decides, as reach. Measured on 76 songs whose conventional form re-lays between
     120 s and 240 s:
     - 80% of the sections both forms share keep every section-scope decision, against 32% today;
     - 86% with (b);
     - the rest change their chords, leaning on an energy re-derived from the new form.
4. **Form editing is a given form: a base and an order.**
   - The base is the form as heard when the form was first given. It is the planned **Form kept** `Form`, unchanged.
   - The order is a list of the base's appearances as played: `{base index, copy}`. Copy 0 is the appearance itself, and
     copy n ≥ 1 is a repeat of it.
   - **The sections' energies are read from the base**, and each appearance's step from its place in the order. Measured
     on 184 conventional songs:
     - dropping the 2nd verse, dropping every bridge, repeating the 1st chorus and swapping two appearances in the middle
       keep **100%** of the sections' own decisions with this hold;
     - with the energies re-derived from the edited form, it is 82%, 85%, 90% and 97%;
     - only a section that becomes or stops being the first changes. It is then played in the song's scale, or the
       loops change their source: 90% kept when the first appearance is dropped.
5. **An appearance is identified by its place in the base, `{key, ordinal in the base}`**, plus its copy. That is today's
   `AppearanceKey` (key, times before), so 0 songs change from it.
   - Every per-appearance stream is keyed by that identity: rests, texture, solo, section tempo, key change, hat rolls,
     mutations, drum marks, filter dips, surf drops, doubling, line chords, and places (fills, drops) through (c).
   - A per-appearance edit ("this chorus only") is addressed the same way. It follows its appearance through any
     rearrangement.
   - If its appearance is dropped, the edit is not applied ("its appearance was dropped"), and it comes back with
     Restore.
6. **Order: 0 → 1a → 1b → 2a → 2b.**
   - 2a, "the edit pipeline and the form": Changes, undo, the request builder, the link, the edited corpus and the second
     fingerprint, form kept, and form edits as the first edit kind.
   - 2b, "first takes".
   - Form editing is 4-6 steps of its own. It needs no stream tags and no `TakeDomain`, so it is the simplest edit to
     prove the pipeline with. Phase 4 keeps only the range-cut part export (about 1 step).
   - The plan grows by about 2 steps for phase 0 and 1-2 for form editing, and saves about half a step of `madeOn`
     resolution.

## Measurements

| What | How | Result |
|---|---|---|
| Corpus change, (a) role keys | `--fingerprint-songs`, before and after, Release, 28 cores, about 15 s a run | **213 of 256**, 452 of 470 others |
| The 213 | forms of the 256 dumped (`Song.Draws.Appearances`) | 184 conventional and 29 free with an intro or outro changed. All 43 unchanged are free forms without either |
| (a) + (b) energy own step by key | same | **256 of 256**, 470 of 470 |
| (a) + (c) places by appearance key | same | 256 of 256, 469 of 470 |
| (a) + (b) + (c) | same | **256 of 256, 470 of 470** |
| Prototype with no `Form` given | fingerprints compared | identical to (a): the given-form path is inert when absent |
| A section's own decisions across a song-level re-lay | 256 plain seeds at `Length` 120 s and 240 s. Of the 181 conventional at both lengths, 76 re-lay. 235 sections share a role. All 38 section-scope trace points compared (`Progression`, `Phrase scheme`, `Section unconventionality`, …) | today 76/235 kept (32%), 7 songs fully; (a) 189/235 (80%), 37 songs; (a)+(b) 201/235 (86%), 49 songs. The only point that differs is `Progression` (46 with (a), 34 with (b)), through the energy |
| The same at 150 s and 180 s | same | 18 re-lay; 50 of 58 kept (86%) |
| A form edit, the sections' own decisions | 184 conventional songs, `Form` given (prototype), each edit vs the unedited song, the 38 points per shared section | see the table below |
| A form edit, per-appearance notes (onset and pitches, per track) | the same songs; each appearance compared by (role, times) | see the table below |
| Odd given forms | 96 seeds; any exception counted | 0 failures: one appearance (75), the first alone (96), a pre-chorus without a chorus (29), the chorus first (75), the outro first and the intro last (2), the intro twice (18), one section 4 times running (96), reversed (96). Musical rules not run |

**The sections' own decisions under a form edit** (shared sections whose 38 section-scope values are all kept):

| Edit (songs) | Energies from the edited form | Energies held from the base |
|---|---|---|
| Drop the 2nd verse (184) | 544/663 (82%); every section kept in 87 songs | **663/663 (100%)** |
| Drop every bridge (160) | 377/444 (85%); 100 songs | **444/444 (100%)** |
| Repeat the 1st chorus (184) | 594/663 (90%); 124 songs | **663/663 (100%)** |
| Swap two appearances in the middle (184) | 640/663 (97%); 161 songs | **663/663 (100%)** |
| Drop the first appearance, where it returns (138) | 362/461 (79%) | 417/461 (90%): `Section scale` 41, `Progression` 21, because another section is now first |

The differing values without the hold are `Progression`, `Chord scales`, `Harmonic rhythm`, `Cadence raise` and
`Time feel`, all of which lean on the section's energy.

**Notes per appearance under a form edit** (onset and pitches, track by track; velocity left out, as it follows the place):

| Edit | Energies re-derived, (a) | Held, (a) | Held, (a)+(c) |
|---|---|---|---|
| Drop every bridge: appearances fully kept | 8% | 45% | 50% |
| Drums cells / pitched cells kept | 69% / 60% | 83% / 83% | **91%** / 86% |
| Swap two in the middle: appearances fully kept | 27% | 37% | 35% |
| Drums cells / pitched cells kept | 82% / 70% | 85% / 76% | 86% / 76% |

- With velocity included, only 3-10% of appearances keep every note. That is the energy's step by place, which is meant:
  a last chorus plays bigger.
- The rest is the song read again. Voicings lead across sections, the lines are placed over the whole song, the key lift
  falls on the last chorus, and fills read the sections around them. All of it is reach, shown as cells changed.

---

## 1. Sections keyed by role

### What is keyed by a section id today (verified)

- **Every section stream.** The seed is `Derive(Derive(_seed, sectionId), stream)` (`C/SectionGenerator.cs:217`). This
  covers the drums (`SectionDrumGenerator` takes the same `Stream`), the bar patterns and `NoteKey`s derived from them,
  and the appearances' rests and texture (`ArrangementSeed`, `:382`, `:1331`, `:1358`).
- **Song streams placed by a section id, 24 sites:**
  - `SectionMeter`, `SectionPhrases`, `SectionPhraseBars` (`C/SongDecisions.cs:336, 349, 355`);
  - `ShortBars` (`:617`);
  - `SectionKey`, `Polymeter` ×2, `FillFeet`, `Expression`, `InstrumentsOverTime`, `InstrumentFamilies`
    (`C/SongStages.cs:286, 387-388, 427, 656, 704-705`);
  - `Pushes` (`C/Pushes.cs:20`); `StopTime`, `EnsembleHits` (`C/StopTime.cs:72, 117`);
  - `CallAndResponse` (`C/CallAndResponse.cs:25`); `BrokenPulse` ×2 (`C/BrokenPulse.cs:110, 124`);
  - `Figures`, `FiguresUnderSolos`, `Strums`, `FigureSounds` (`C/Figures.cs:343, 345, 362, 689`);
  - `SectionPedal` (`C/SectionPedals.cs:33`); `MutatingSections` (`C/Mutations.cs:100`); `Ghosts` (`C/Ghosts.cs:37`);
  - `InnerLines`, `Suspensions` ×2 (`C/InnerLines.cs:57, 74, 315`).

  The prototype moved all of them to `song.SectionStream(stream, id[, other])`, which is `Stream(stream,
  Structure.KeyOf(id)[, other])`. No other `Stream(…, id)` was found. Multi-line calls and `Seeds.Derive` sites were
  grepped too.
- **The appearance key:** `Seeds.Key(played[index], times before)` (`C/SongDecisions.cs:141`). It feeds 37
  `AppearanceStream` sites and the six solo streams (`:479-511`).
- **The section energy's own step,** "drawn in the order of the ids" from the shared `Dynamics` context
  (`C/SectionEnergy.cs:86-115`, `.OrderBy(x => x.Key)` `:94`).
- **Places:** `PlaceKey = Key(index in the form, offset)` (`Rmg.Core/Songs/SongMap.cs:114-118`). It is read by fills,
  drops (`C/SongFormGenerator.cs:425`), key preparation, line fills, drum ornaments, loose figures, bends and pinches
  (`Expression.cs:975, 1008, 1044`), and suspensions by pattern place.

### The design

- **`SongStructure.KeyOf(id)`:** `Roles[id] is Free ? id : ~(long)role`. It is one function, and every site above asks
  it. The ids stay as they are: the in-song labels the map, the caches and `restedBefore` use.
- **`SectionGenerator`** takes `Func<int, long> sectionKey` in its constructor, and `StreamSeed` derives by it.
- **`SongDecisions.AppearanceKeys`**, an array computed once in `Draw` for `played`, replaces `AppearanceKey(played,
  index)`. With no given order it is `Key(KeyOf(id), times before)`. With one, it is the identity of §3. `SongMap`
  carries the same array, and `PlaceKey` becomes `Key(AppearanceKeys[index], offset)`. The intro's index −1 is kept
  as it is.
- **The energy's own step** comes from `Stream(SongStream.Dynamics, KeyOf(id))`. Recurrence and arc stay computed from
  the form, by place.
  - Tag that stream `Song`, not Everything. Then a section take still does not roll the energy, and the plan's
    "energy is set, not taken" stands.
- **No silent default.** `KeyOf` throws on an id the structure lacks.

### Why the role, and not today's numbering by first play

- A role-keyed section is form-independent by construction.
- A numbering chosen to keep VCVCBC's V=0, C=1, B=2 would leave about 35% of the songs' sections alone. That would bend
  the code to the fingerprint (CLAUDE.md, "Songs change on purpose"). (b) and (c) change every song anyway.

### Does the take seed survive?

- **Section takes, yes.** A take's seed is `Derive(Derive(S, TakeDomain), Key(entry, n))`, with `S` a section stream
  seed. `S` now depends on the role and not on the form. The entry's `Section` must be the key as well, never the id:
  that is the one rule to state in 2b.
- **Appearance takes, yes, through `AppearanceKeys`.** The appearance is addressed as `{key, ordinal}`, its draw's own
  identity.
- **Position takes,** `{section, times, bar}`, survive only with (c). Without it, `PlaceKey`'s index moves when an
  appearance before it is dropped or moved. With (c), the drums' cells kept rose from 83% to 91% on "drop every
  bridge".
- **What the take's draws lean on can still move.** In a song-level re-lay, the section's energy is re-derived from the
  new form, and about 1 section in 7 then draws other chords. That is reach, shown as "plays differently since". Under
  form kept, or a form edit, the energy is held (§2), so nothing moves.
- **A free form re-laid by length** keeps its ids as a prefix, so a take on free section 3 lands on the same material.
  `r3-shape`'s orphaning of `Free` edits (its owner question 2) is no longer needed. "Which section is it" is answered
  by the streams: it is the same section.

---

## 2. Form editing

### The given form

`SongOverrides.Form` grows from plan §3's `SongStructure` to:

```
GivenForm(Base, Pass, Order?)
  Base:  the section keys in the order the form plays them (roles, or free ids), exactly the form heard when it was first given
  Pass:  the cycle's pass, as SongStructure.Pass
  Order: null, or the appearances as played: [(Base: index into Base, Copy: 0 the appearance itself, n a repeat of it)]
```

- **Form kept** is `Order = null`, which is today's plan. **A form edit** sets `Order`.
- The engine makes ids from `Base` in first-play order, as `SongForms.Generate` does (`:172`). So the structure, and
  everything keyed by it, is the song's own. The round trip holds: base = the drawn form, `Order = null`, gives
  identical MIDI. The prototype's inert path is measured above.
- **Checked as malformed (400), since only the page makes it:**
  - an empty `Base` or `Order`;
  - an index out of range;
  - a `(Base, Copy)` pair twice;
  - a negative copy;
  - a key that is neither a role nor a free id ≥ 0.
- **Not applied, with a reason:** a riff section (`Intro` returning) with the riff given out (`r3-shape` §2). The form
  is then drawn.
- **Musically odd is not invalid.** "Whatever an end makes is meant." A pre-chorus with no chorus, an outro first, the
  intro twice, one appearance, or one section four times running are all made. In the prototype none of the eight odd
  kinds threw on 96 seeds. Whether every musical rule holds on them is a guess. The edited corpus's form kind (below)
  is what tests it.

### What is held, what is re-derived, what is drawn again

| Thing | After a form edit | Evidence |
|---|---|---|
| Each section's own material: facets, harmony, phrase scheme, patterns, drums, devices, passes | **kept** (its streams, by key). Exception: a section that becomes or stops being the first. The first plays the song's scale and meter and is the loops' source. The last is the tonic home | `C/SectionGenerator.cs:437, 551, 568`; `C/SongDecisions.cs:376`; measured 100% / 90% |
| Section energies (recurrence, arc, own step) | **held: read from `Base`** | §Measurements; without the hold, 3-21% of sections change chords |
| Passes | held by `PlaysLean`, given with form kept; a song with no target has lean 0 | plan §3 |
| An appearance's energy step and loudness | re-derived by its place in the order | `C/SongDecisions.cs:438` |
| Per-appearance draws: rests, texture, solo draw, tempo, key change, hat rolls, fills (c) | **kept by identity** (§3) | `AppearanceStream` sites |
| Rules by place: the first appearance's rests and voice, "no solo in the first", rests intersected with the previous appearance's, late entries, the soloist's appearance (`WithSoloist` picks a place, `C/Solos.cs:282-292`), head out, breakdown chorus | re-derived on the order | `C/SongDecisions.cs:438-512`, `C/SectionGenerator.cs:1329-1333` |
| Intro kind and ending kind | drawn as before (`Plan` reads only the last id, `C/SongFormGenerator.cs:101-140`) | |
| A hook intro | re-derived: no chorus to quote, or a chorus first, gives `WithoutHook`'s own draw (`C/SongDecisions.cs:365-367`) | |
| The entries window | from the new first section's phrase bars (`:369-370`) | |
| Last repeat and fade repeats | re-derived after the order, by the same rule (`:387-421`). The `LastRepeat` draw is unchanged | |
| Fills between sections | seeds kept by the appearance key (c); what they play reads the new neighbours and lift | |
| Key changes | the lift re-derived onto the new last full chorus (`LastFull`); each appearance's draws by identity | `C/SongStages.cs:283-295` |
| Loops of the first section | follow the new first | measured in the 90% row |
| Voicings and line registers | re-led over the new order | `C/Realizer.cs`, `LinePattern.Place` |

So nothing is drawn again from a new stream. Everything either keeps its draws by key and identity, or is a rule
re-read on the new order.

### Removing a whole kind, and repeats

- **Dropping every bridge** is the same as dropping each of its appearances. The role's streams are simply unused.
  - Its edits, at the section or an appearance, are not applied ("the form has no bridge now"). They stay in
    `songEdits`, and come back with Restore.
  - The other sections keep their energy, because the base still holds the bridge's recurrence: 444 of 444 kept.
- **Repeating an appearance is not new material.** The section is the same one, generated once and cached by id
  (`:407-408`). Only the repeat's per-appearance draws are its own, from its identity's streams. Section-level edits
  ("every chorus") apply to it. Appearance-only edits of the copied appearance do not (owner question 1).
- **A section of a role the base lacks** (adding a bridge to VCVC) stays left out. With role keys it is no longer hard:
  its streams are the bridge this song would have drawn. It is a later option, not a question now.

### The tail

- The last repeat and the fades are the engine's, appended after the order. The lane shows them inside the ending's
  bracket, not as draggable blocks.
- To drop the last repeat is to set the song's `LastRepeat` decision off: one `Decision<bool>`, used as given, from its
  own stream (`:391`). The fades go with the ending.
- This keeps the given form to the form's own appearances. Otherwise the breakdown chorus and fade rules
  (`:421-425`) would need an order-aware version.

---

## 3. An appearance's identity

- **Played ordinal among its role** ("the 2nd verse as played") is rejected.
  - After the 2nd verse is dropped, the 3rd verse becomes "the 2nd". It would draw the old 2nd's rests, texture and
    solo, and its "this verse only" edits would land on the wrong verse or be orphaned.
  - In the prototype, which keyed by played order, that is visible: dropping a verse shifts every later verse's
    per-appearance draws.
- **Adopted: the identity is the appearance's place in the base,** `{key, ordinal in the base}`, plus the copy.
  - The key is `Key(KeyOf(id), ordinal)` for copy 0, today's key, so no song changes. A repeat's key is
    `Key(that, copy)`.
  - The engine's last repeat and fades keep `(key, ordinal)` with ordinals after the base's, so they never collide
    with a copy.
- **In `Appear`,** `appearance` today is both the seed (`Derive(ArrangementSeed, appearance)`) and the rule "0 plays the
  section's first rests" (`C/SectionGenerator.cs:1329-1333`). It splits: the identity seeds the draws, and the place
  decides "first". Without a given order the two are equal.
- **The page labels by place,** "Chorus, the 2nd of 3 here", and addresses by identity. A per-appearance edit is
  `{section: key, times: ordinal in the base, copy}`.
- **On "Let the form change"** (the base itself re-laid), the identities are re-read on the new base. Takes land on the
  same draws. Set values are re-applied, and reported. An ordinal past the new base's count is not applied.

---

## 4. Interaction (for `interaction.md`)

- **Words:**
  - **Move earlier** and **Move later**;
  - **Play again**: a repeat, put right after the block;
  - **Drop**;
  - **Restore the song's form**: removes the order and keeps form kept;
  - **Let the form change**: unchanged; it now also drops the order, which the message says.

  "Remove" stays one edit's removal, never an appearance's.
- **The section lane:**
  - A block is one appearance. Clicking selects the section, and outlines every appearance (channel rule). The form
    actions act on the block clicked or focused, named "Chorus, the 2nd of 3 here".
  - Dragging a block shows a drop caret between blocks, and the song remakes on release. Alt-drag is Play again at the
    drop place. A block dragged off the lane, or ✕ on hover, is Drop.
  - The tail and the intro are not draggable (§2). The intro follows the first section, or the quoted chorus, by itself.
- **Keys on a focused lane block or column head** (the grid's keys are taken):
  - **Alt+← / Alt+→**: Move earlier or later.
  - **Alt+↓**: Play again.
  - **Shift+Delete**: Drop. Delete stays "Remove the selection's own edit".

  Each is one undoable change. Focus follows the moved appearance's identity, and after a Drop it goes to the next
  block.
- **Changes:**
  - The form-kept row becomes one row: "Form: yours, V C V C C B C (dropped the 2nd verse, played the chorus again)",
    with [Restore the song's form] and Remove (= Let the form change).
  - The edits of dropped appearances go under Not applied, "its appearance was dropped".
- **The message:** "Dropped the 2nd verse. 3 other cells changed… [Undo] [Hear it]". The "other cells" are the reach
  above.
- **Remake and resume** (interaction §9 step 2): it resumes at the same identity, and failing that at the nearest
  appearance of the role.
- **The length chip** shows the new real length, "· form yours". A form edit adds the Form even to a song with no
  length target, with `PlaysLean` left out.

## 5. Order and sizes

| # | Phase | Steps | Note |
|---|---|---|---|
| **0** | Sections keyed by role: `KeyOf`, explicit `SectionRole` values, the 24 song-stream sites, `SectionStream`, `AppearanceKeys` (no order yet), the energy's own step, `PlaceKey` by appearance. Rule test: one role in two forms (a length re-lay) keeps its `Section unconventionality`, `Phrase scheme` and pattern seeds. The commit measured, the listening questions written again, and older failures on the new songs triaged against the committed code | **2** | 256/256; before 1a, so that the view addresses keys from the start |
| 1a, 1b | as planned | 11-15 | the view's section address is `{key, role}` |
| **2a** | The edit pipeline and the form: the request builder, Changes, Undo, Redo, Remove, the message line, Back, the ✎ entry and link, the edited corpus and second fingerprint, **form kept**, **form edits** (`GivenForm.Order`, energies from the base, identities with copies, `Check`, the `LastRepeat` decision, the lane's drag and keys, Restore), the try-out | **11-14** | form editing about 4-6 of them: engine 2-3, page 2-3 |
| **2b** | First takes: `TakeDomain`, the section stream points and tags, the stepper, badges, covered cells, the drums' reach measured first | **5-7** | entry `Section` = key; takes re-applied on a changed form |
| 2c-3c | as planned; "this chorus only" (the other researcher) after 2a, on the identities | as planned | |
| 4 | "Bass in this chorus (.mid)", the range cut | 1 | the rest of phase 4 is in 2a |

- **Why form edits first among edits.** They exercise every part of the pipeline (request, Changes, undo, link,
  fingerprint, remake and resume) with a deterministic, visible edit. They need none of the 234 stream tags. The owner
  asked for them now.
- **Why phase 0 first.** Every take, link and edited-corpus song after it is role-keyed from birth. The corpus changes
  once, before the edits fingerprint exists. D3's "takes not applied on a changed form" and `madeOn`'s resolution are
  never built. Without it, 2a's takes would be built to be orphaned, and re-keyed later at a second corpus change.
- **The edited corpus** draws one form edit a song from its own stream: drop, move, Play again or none. That puts
  odd forms under the musical rules on edited days.
- **Rule tests:**
  - A form edit keeps every section's own decisions (the 38 points), except the section that became or stopped being
    the first.
  - `Order` equal to the base gives identical MIDI.
  - An appearance moved keeps its identity-keyed trace values, except place rules (first rests, no solo first).
  - A dropped appearance's edits come back on Restore.

## Changes this asks of plan v5

- §2 Positions: "no seed changes" becomes "`PlaceKey` is the appearance's key and offset, from phase 0".
- §2 Energy: the own step is a section-keyed stream tagged `Song`; still set, not taken.
- §3: Form kept is `GivenForm(Base, Pass)` plus `PlaysLean`. A form edit adds `Order`. The sections' energies are read
  from the base: a second hold of the addresses' substrate, beside the lean's.
- §4: a section is `{key, role}`. Takes on a changed form are re-applied by key. `madeOn` is dropped. "Bridge 2" stays
  dropped.
- Phases: 0 added; 2a and 2b reshaped; 4 shrunk. Left out: "adding a section of a new role" stays out, now cheap if
  wanted.
- D3 in `interaction.md` is reversed for takes. The lane gets §4's words and keys.

## Guesses (not verified)

- The musical rule tests pass on odd given forms. Only "no exception" was measured, on 8 kinds.
- A cycle form (`Pass > 0`, genre-only) with appearances dropped still plays its head out sensibly. No plain song has
  a cycle, so it was not exercised.
- Phase 0's commit meets several older rule failures on the 256 new songs. Their triage is within its 2 steps.
- The remaining reach on a form edit (voicings, line registers, key lift, neighbours' fills) is heard as "the song
  re-read", not as damage. The note-level numbers above say how much moves, not how it sounds.
- Sizes are in implementation-loop steps, by comparison with r4's.

## Questions for the owner

1. **Play again: a new appearance or a copy?** Recommended: a repeated chorus is another appearance of the chorus, with
   its own rests, texture, solo and fills, and the edits for every chorus. The alternative is an exact replay of the
   one copied, its "this chorus only" edits included.
2. **When you edit the form, should each section keep its energy as it was** (recommended: its chords and drums then
   stay exactly as they were, and only each appearance's loudness follows its new place)? Or should the energies follow
   the new form, so that dropping a verse changes the chorus's chords in about 1 chorus in 5?
3. **The one-time change is 256 of 256 songs, not about 80%,** because the energy's draw and the fills' places are keyed
   by section too, so that edits survive a rearrangement. Without those two it is 213 of 256. Is the whole corpus
   acceptable in one go? Ratings and listening rounds start over by version either way.
