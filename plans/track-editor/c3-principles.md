# c3: critique of plan v3, the principles and overengineering

Lens: the binding rules of `CLAUDE.md`, then what in v3 could be cut or made smaller. Read: `plan.md` (v3),
`01-facts-engine.md`, `01-facts-page.md`, and `r2-givens`, `r2-rolls`, `r3-engine`, `r3-shape` only where the plan
cites them. Code read at `fe19afbe`. `C/` = `Rmg.Core/Composition/`.

| Blocker | Major | Minor | Nitpick |
|---|---|---|---|
| 0 | 4 | 9 | 6 |

## Blockers

None found.

## Majors

### M1. The length lean from the unedited song is a pin under another name, and its inputs are not all named

- **Plan:** `plan.md:71-73`: "With edits present, it is computed from the song as the seed drew it, before its
  edits. This costs a second draw of the sections' harmony and changes 0 songs." And `plan.md:70`: "No automatic pin."
- **CLAUDE.md:** "A decision reads what it is about", and "Drawn or given".
- **Is the rule right?** Yes, in intent. The lean is about how the song the seed drew meets the length target. If one
  section's edit moved every other section's passes, the lean would be reading the user's other edits by the way.
  But the plan presents it as "no automatic pin", and that is not quite true. The rule silently holds one song-level
  value, the lean, at its unedited draw whenever any edit exists. That is the pin principle M1 objected to, cut down
  to one scalar. It is the right pin, so name it as such.
- **What the plan leaves out.** The lean's closure reads more than the sections' harmony (`C/SongDecisions.cs:393-405`):
  - `DrawPlays` reads the section's `Length` stream and its `Facets` (`C/SectionGenerator.cs:666-676`). An All take on
    the section moves both.
  - `Deceives` reads `HarmonyOf`, and through it the section's facets and energy (`GetEnergy`). A section energy set
    in 3a reaches it (`C/SectionGenerator.cs:559-575`). `HarmonyOf` also caches into `_harmonies` and sets `_loopHead`.
    So the unedited copy has to be a second `SectionGenerator`, not a second call on the same one, or the edited
    generator reuses the unedited harmony.
  - `sectionMeters[id].PatternDuration` and `Phrases` come from `SongStream.SectionMeter`, `SectionPhrases` and
    `SectionPhraseBars`, placed by section id (`C/SongDecisions.cs:335-356`). `r3-engine` 3 tags these as All. They are
    computed outside the closure, with the takes applied, and a meter set in 3b replaces them (`r2-givens` #7).
  - `IntroDuration` reads the first section's meter and the hook's (`:403`).

  If any of these is read edited, an All take or a set meter on the verse moves the chorus's passes. That breaks the
  plan's own rule "A section edit leaves … every other section's bars … as they were" (`plan.md:256`).
- **Fix.**
  - State the rule as: the closure and everything it reads (facets, meters, phrases, phrase bars, energies, the intro
    plan, plays, deceives) come from one carrier with no takes and no set values (`SongStreams.Unedited`), through a
    second `SectionGenerator`.
  - Add one direct rule test: with any edit, the recorded `PlaysLean` equals the lean without edits. This needs the
    new trace point that `r3-shape` §2 already asks for.
  - Rename "No automatic pin" to "One automatic hold: the length lean, from the unedited song". Give it a line in the
    Shape kept row's help, so that it is not hidden.
  - Measure the cost when edits exist (it is a guess in `r3-shape` §2) and print it in the test-time report.

### M2. Phase 5's note patch as a final stage breaks "a part made from another … stays what it quotes"

- **Plan:** `plan.md:294`: "as a final patch stage after every other. It contradicts nothing after it, can disagree
  with copies made before it".
- **CLAUDE.md:**
  - "A part of the song made from another, such as a hook intro from its chorus, is treated by every stage as its
    source is, so that it stays what it quotes."
  - "a stage after the notes plays the state, and draws only what reads the notes".
- **The problem.** A patch after stage 50 is neither state nor something read off the notes. It is a decision made
  after every reader. Several copies would not follow it:
  - the hook intro copies the chorus's notes (stage 48);
  - doubled lines are copied at stage 22;
  - the riff twin is the riff moved.

  So moving a chorus melody note leaves the intro quoting the old one. The plan accepts "can disagree with copies";
  the rule forbids it.
- **Fix.** Pick one:
  - **(a)** Make a note edit Note-depth state, keyed by the line note's `NoteKey`, which already exists and is stable
    under a repeated bar pattern (`C/LinePattern.cs:496-500`). Apply it before the Realizer. A moved note is an
    additive scale-step offset ("an offset is additive"), and a removed one is a rest. Copies and the Realizer then
    follow, and a note whose `NoteKey` is gone is orphaned. The engine facts' depth 4 (`StateDepths.Note`) is there for
    this.
  - **(b)** Move phase 5 to "Left out" until the owner asks. Then question 6 asks only "wanted?", and no design is
    committed that contradicts the rule.

  Recommend (b) now, and (a) if it is ever wanted. Do not plan the final-stage patch.

### M3. Edited songs are outside the fingerprint, so "songs change on purpose" does not cover them

- **Plan:**
  - `plan.md:113-115`: the version tag carries "the fingerprint it already computes".
  - `plan.md:117`: "Set values survive versions; takes become other draws".
  - `plan.md:248`: "with no edits, nothing differs".
- **CLAUDE.md:** "Songs change on purpose … its commit says how many of 256 drawn songs it changed".
- **The gap.** `deploy.sh:179-182` fingerprints the corpus's songs (no edits) and `genres.json`. Suppose a commit
  changes the take seed's entry key, the precedence order, canonical form, the edit context's resolution, or how a
  set value is applied. Then every edited link changes, with 0 of 256 songs changed. The commit counts nothing, the
  version does not move, and an opened link shows no notice (`plan.md:116`). The promise in the version notice fails
  silently, for exactly the code the editor adds.
- **Fix.**
  - Add an edited corpus: the same 256 seeds, each with a small set of edits drawn from the test's own stream (one
    section take, one part take, one letter take, one set value from phase 3 on).
  - Fingerprint it beside `CorpusFingerprintTest` and count it in commits ("0 of 256 songs changed (n of 256 edited)").
  - Include it in the deploy fingerprint, so the `v=` tag moves when edited songs do.
  - This also gives the round-trip and determinism rules a fixed sample.

### M4. "What changed" names causes the view does not carry, and is more page than phase 2a needs

- **Plan:** `plan.md:180-189`:
  - four outline classes: the target; "with it"; dotted for "moved register only"; and "anything else, with a line
    naming the cause";
  - a taken-cell message, a heard-takes reset, and "changes nothing";
  - all of this in 2a (`plan.md:288`), the largest phase at 9-12 steps.
- **CLAUDE.md:**
  - "Algorithmic simplicity over realism … drop a realistic constraint when it costs special cases."
  - "Tests read the trace's typed values … never its descriptions."
- **The problem.**
  - **The cause has no source.** The view holds the form, the bar table, chords, energies, and plays, letters and
    fills (`plan.md:131-135`). Nothing in it says a drum joined the chorus through coverage, or that the soloist moved.
    `r3-shape` §4 has the page name the cause "from the trace", but the plan says "Only the view reads the trace"
    (`plan.md:137`). So naming the cause needs:
    - a cause-per-cell record in the view, for six couplings;
    - a trace point each;
    - rules to attribute a changed cell to one of them.

    None of that is planned or sized.
  - **The dotted class.** "Moved register only" needs a second, pitch-class hash per cell for one outline style.
- **Fix.** In 2a, outline only:
  - the target;
  - the other changed cells, with one line "n other cells changed", and "Undo this edit".

  Then:
  - Keep "changes nothing", and the taken-cell message, which guards a real loss.
  - Drop the dotted class.
  - Add a named cause only for couplings the reach calibration (`plan.md:265`) shows are common. Each comes as a typed
    value in the view, so the page still names no device.

  This also takes about two steps out of 2a.

## Minors

### m1. "Song" as the default concern for untagged streams is a silent default

- **Plan:** `plan.md:55-56`: "The rest are Song by default, and a rule test fails on a placed stream without a tag."
- **CLAUDE.md:** "No silent defaults in wiring: a missing argument or entry fails."
- **The problem.**
  - A placeless stream that should be reached gets Song silently if its tag is forgotten, and no test sees it.
    `r3-engine` 3 names one: `MelodyImprovisation`, which "can be tagged Part(Melody) if a song-wide melody roll should
    reach it".
  - `r2-rolls` §2.1 had the stricter rule, "every enum member has a tag". v3 dropped it to save 71 tags.
- **Fix.** Tag every `SongStream` and `SectionStream` member explicitly, Song included, as data beside the enum. Make
  the test "every member has a tag". It costs 71 one-word entries, and the default disappears.

### m2. Two positional addresses: `Position` resolves to an offset, fills to a phrase

- **Plan:**
  - `plan.md:64-66`: `Position` "resolves to (section, times, offset)".
  - `plan.md:91-92`: "A fill is (section, times, phrase), which survives meter edits".
- **CLAUDE.md:** "Prefer one mechanism that covers several cases."
- **The problem.**
  - The fill point (`C/FillGenerator.cs:130`) hashes the same `PlaceKey` as the 9 `Position` sites. So it is a tenth
    position site, addressed another way.
  - No address the page makes uses an offset. Walk-ups, turnarounds, key preparation, ornaments and loose figures are
    reached only by broader section or part takes. The offset only adds an `Offset` field and its `Check` rule ("Offset
    without Times").
- **Fix.** Resolve every `Position` to `{Section, Times}`. Line sites, the fills and the line fills, also add the line's
  index, as the fill address does. Drop `Offset` from `TakePlace`. The fill becomes an ordinary `Position` site, and
  the "survives meter edits" argument then holds for walk-ups too.

### m3. The take seed's entry key is unspecified

- **Plan:** `plan.md:36`: `Derive(Derive(S, TakeDomain), Key(entry, n))`.
- **CLAUDE.md:** "Seeds are 64-bit `ulong`s and keys 64-bit `long`s".
- **The problem.** Neither the plan nor `r2-rolls` says how `(concern, section, times, role, letter)` becomes one
  `long`. `HashCode.Combine` and `string.GetHashCode` are randomised per process in .NET. Either would quietly break
  determinism (`plan.md:262`) and every shared link.
- **Fix.** One line: the entry key is `Seeds.Key` folded over the fields in a fixed order, with absent fields as a
  fixed sentinel. Add a test that it is equal across two processes. The edited corpus of M3 catches it anyway.

### m4. Orphans have no place on the page

- **Plan:** `plan.md:93-95`: an orphan "comes back with its reason, and the song is made without it". The page section
  (`plan.md:179-197`) never shows one.
  - `r3-shape` §2 has "3 edits re-applied, 1 orphaned".
  - The version notice (`plan.md:116`) is "a one-line notice".
- **CLAUDE.md:** "No silent defaults". An edit the user made that the song quietly plays without is a silent drop.
- **Fix.**
  - Orphans are rows in the change list's "In this song" group, marked "not applied: <reason>", with Remove.
  - Say whether the page keeps them in `songEdits`, so they are re-sent and may resolve again after "Keep the old
    form", or drops them. Recommend keeping them until removed.
  - Add one page test.

### m5. A take re-applied by role on a changed form is another draw reported as the same edit

- **Plan:** `plan.md:88`: "On a changed conventional form, it is found by role … and reported as 're-applied'."
- **The problem.**
  - A take's meaning is "this draw I heard". Under the new form the chorus's streams are re-keyed by its new id, so
    "take 3" is a different chorus (`r3-shape` §3 says so).
  - Re-applying it keeps a badge and a "Take 3" on something the user never heard.
  - A set value does keep its meaning.
- **CLAUDE.md:** "Algorithmic simplicity". The re-applied take is a special case with no musical meaning.
- **Fix.** On a form change, re-apply set values by role and orphan takes, with the reason "the form changed: this is
  no longer the take you heard". "Keep the old form" brings them back. This is one rule fewer to explain.

### m6. The mixer's instrument beats a section's set instrument: the shallower layer wins

- **Plan:** `plan.md:291` (3b): "the mixer's greys the section rows".
- **CLAUDE.md:** "A choice is its deepest layer's". Also "Prefer one mechanism".
- **The problem.**
  - A part gets two song-level instrument settings, the mixer's (render-only, `Render.cs:299` drops every program
    change) and the new `SongOverrides.Instruments[role]` decision (`r2-givens` M2).
  - Where the mixer's is set, the song-level setting beats the section's set value.
  - `r2-givens` raised "retire the mixer's instrument into the decision?" as an owner question. v3's nine questions
    dropped it.
- **Fix.** Either:
  - make the mixer's instrument control the song-level decision, so deepest wins and there is one instrument per
    part; or
  - restore the owner question, and keep the section instrument out of 3b until it is answered.

### m7. Two mechanisms for "set by you"

- **Plan:**
  - Song values stay in `SongOverrides`, reported by `SongReport`'s `Drawn<T>{value, isGiven}`.
  - Section values go through `Decide` and `Song.Edits` (`plan.md:125-127`).
  - Shape kept adds `Form` and `PlaysLean` as `SongOverrides` again (`r3-shape` §2).
- **CLAUDE.md:** "Generalization over hardcoding … one mechanism that covers several cases".
- **The problem.** The inspector has one row per decision (`plan.md:167`), but it reads two sources in two shapes:
  drawn and isGiven from one, drawn and used from the other, and overrides only from `Song.Edits`.
- **Fix.** It is not needed in 2a. In 3a, report the song-level givens through the same `EditOutcome` record, at
  address Song, so the inspector and the change list read one list. A song decision is then a `Decision<T>` at depth
  0. `SongOverrides` stays the input, so no song changes.

### m8. The page tests miss several new behaviours

- **Plan:** `plan.md:269-277`: about 15 tests.
- **CLAUDE.md:** "a new behaviour of the page gets one there".
- **Not covered:**
  - "Hear unedited";
  - the version notice on an edited link;
  - "Keep the old form";
  - what changed (target outlined, "changes nothing");
  - revert in the change list, and "Let the song choose";
  - Close map putting the transport back;
  - an edited song kept by autoplay, and withheld by `isCounted`;
  - orphans (m4);
  - "Download part" (listed as "part export", fine).
- **Fix.** Make the rule per phase: each phase's row names its page tests. Expect about 22-25 tests rather than 15.

### m9. Moving the transport into the map's header is avoidable machinery

- **Plan:** `plan.md:148-150`: "The page's transport and status line move into the map's header … 'Close map' puts
  them back."
- **CLAUDE.md:** "Algorithmic simplicity". Moving live DOM between two parents carries:
  - focus and `aria-live` subtleties, since `#status` is the page's only live region (`index.html:124`);
  - phone layout;
  - a page test to keep them consistent.
- **Fix.** Open the map directly below the song panel, which is always open and holds the transport (`01-facts-page`
  §1). It can span the width there. Nothing moves, and there is still one transport and one live region. The map's
  header keeps only Undo, Redo, Hear unedited, loop, zoom and Close.

## Nitpicks

- **n1.** `plan.md:37`: "A take can never equal a stream's or a place's seed." It can, at odds of 2^-64, and the test
  samples. Say "is never seen to equal".
- **n2.** `plan.md:39-41`: take precedence's three keys are right; see the passed checks. The second key ("more
  fields set") only orders places inside depth 2 (section; section and times; section and role). State it as part of
  the depth: letter, then section with role or times, then section, then role, then none. Then the rule reads as the
  engine's one ordering, and the third key only separates All from a named concern.
- **n3.** `plan.md:118-119`: the "share popover" is two items. Put them in the existing Share as two buttons, with no
  new component.
- **n4.** `plan.md:267, 269`: "about 20 s more" and "15 tests, about 6 s" are given without arithmetic. Eight rules ×
  64 songs × on/off is about 1,000 makes at 0.15-0.3 s each, before the lean's second draw. Show the sum, and say
  whether the rules share one set of makes.
- **n5.** `plan.md:130`: "read off the trace". Say "off the trace's typed `Value`s", as CLAUDE.md's Measure rule asks
  of tests. The view is a product reader of `TracePoints`, which are `internal`, so it lives in Core.
- **n6.** `plan.md:81-82`: "A length edit under it drops the lean and keeps the form". Make this an engine rule
  reported through `Overridden` (the lean given is not used because a length is given), not the page rewriting the
  user's row. Then the row stays what the user set, and the round-trip rule holds.

## Checks passed

- **Simplicity and generalisation.**
  - One take mechanism behind one carrier (`SongStreams`), seven points.
  - Concerns as data.
  - The page "names no device" (`plan.md:237`).
  - Set and take are the only two kinds, with no lock (`plan.md:47`).
- **Conventionality's ends.** A set value outside the genre's pool is allowed and marked (`plan.md:34`). The ends
  govern draws, and `SongOverrides` already lets a given meter stand outside the pool (`r2-givens` m1). This is
  consistent with "Drawn or given … used as given". A device set on where the song's gate is off is the deeper
  layer's, and is asked of the owner (question 9).
- **State decides, Realizer realizes.**
  - Takes and set values are state decided before the notes (`plan.md:25`).
  - Structural rules after `Decide` report overrides rather than being bypassed.
  - "No patch on the notes before the last stage" is right; phase 5 is M2.
- **Lowest layer wins.** Take precedence takes the `StateDepths` order first: a section over a part across the song,
  as Section 2 is over Track 1 (`Rmg.Core/Events/StateKinds.cs:194-205`). The three keys are needed:
  - depth alone ties All and a named concern at one section;
  - "fields set" alone would let a song-wide bass take beat "the whole chorus".

  This is not overengineered, only stated in three parts (n2). A set value beats a take of its concern.
- **Lean, don't decide.** Nothing multiplies or caps a chance. A device given replaces the composite as a given, and
  the draw is still made (`r3-engine` 8).
- **Ask a track's role.** Part streams resolve through `SongTracks.Definitions`. A Track place before the roles exist
  throws. Parts are addressed by `TrackRole`. The riff twin and hook intro have no dice, following their source, as
  CLAUDE.md asks.
- **A decision reads what it is about.**
  - Late entries read only the energies.
  - Couplings are shown as reach, not pinned. Coverage's rule cannot be pinned anyway.
  - The lean's subject is right; M1 is about naming and completeness.
- **Streams.**
  - `TakeDomain` is a 64-bit constant, and take numbers are `long`.
  - No take means every seed is as today.
  - `Position` keeps the hash beside it, so no seed changes.
  - Point 7 starts from the raw first draw.
  - Decision names are never reused, like `SongStream` numbers.
- **Songs change on purpose.** Every step changes 0 of 256 unedited songs, checked by `CorpusFingerprintTest`
  (edited songs are M3).
- **Drawn or given.**
  - A set value equal to the drawn one is kept (`plan.md:33`).
  - The draw is made and replaced, as `SongOverrides` does.
  - Shape kept is two exact givens whose skipped generators use fresh streams.
  - Offsets apply only to additive amounts (key, tempo, energy), as CLAUDE.md says of offsets.
- **No silent defaults** (except m1 and m4).
  - `songRequest` throws on a missing option.
  - Canonical drops come back as orphans with reasons, never as a 400.
  - Only a malformed request fails.
  - A `Decision<T>` without a label does not compile.
- **Measure.**
  - Rules are stated as rules: round trip, used as given, locality by seeds, disjoint, the shape, determinism.
  - Reach is a calibration over 64 songs, on and off, with a wide bound and its target in a report.
- **Page tested in a browser.** Committed to; coverage is m8.
- **Overengineering, kept.**
  - **The 8-answer cache.** It is small, and it makes "download and MP3 equal the song heard" true by construction.
    It also serves undo, Hear unedited and the take steppers without new requests.
  - **The fingerprint in the version tag.** It is already computed, and it is the only thing that moves on test
    deploys. Its gap is M3, not its presence.
  - **`Decision<T>`.** It turns "a label for every settable value" and "no silent default" into compile errors. It is
    not too much for 33 rows.
  - **`DecisionValue`.** One flat union, with doubles round-tripped exactly.
  - **The badges.** Two glyphs, shape plus colour; cheap and needed for accessibility.
  - **The change list's two groups.** "In this song" against "For every song" answers c2's settings/edits confusion.
    It is one list with a heading.
  - **`Position` for 9 sites.** One overload and two signatures buy "an address covers what is under it" with no
    exceptions. Only its offset is surplus (m2).
  - **The second draw for the lean.** Unavoidable if the rule holds. Its cost is a few sections' harmony, when edits
    exist only. Its spec is M1.
  - **Phases.** They are vertical slices, each shippable, and 1a-2a is the smallest useful editor. Only phase 5 should
    go (M2b).
