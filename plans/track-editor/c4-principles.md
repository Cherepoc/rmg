# Critique 4: principles and overengineering

Lens: `CLAUDE.md`'s rules, and what in plan v4 and `interaction.md` could be cut or made smaller without losing the
request ("every aspect, top to bottom, seen and changed; a part's or a pattern's draw rerolled; a visualisation; a UI
that is usable and intuitive", `00-process.md:3-5`). Read: `CLAUDE.md`, `01-facts-engine.md`, `01-facts-page.md`,
`plan.md` (v4), `interaction.md`; `r3-engine.md` §1 and `r4-engine.md` §1, 2, 5, 7, 8 to check cited claims; the code
at `SongDecisions.cs:393-405`, `StateTrace.cs:84`, `StateKinds.cs:194-205`, `test.sh:34-41`.

| Blocker | Major | Minor | Nitpick |
|---|---|---|---|
| 0 | 2 | 9 | 6 |

## Blockers

None found.

## Majors

### M1. The plan keeps the form by default; its binding annex has the form change and then offers to keep it

- **Evidence.**
  - `plan.md:89-91`: "While section edits exist, a song value that would re-lay the form keeps it. The form kept … is
    a visible edit with **Let the form change**."
  - `interaction.md` §9 F5 (`:279-291`): "Set the Tempo chip to 140 … The form changes … 2 edits not applied. [Keep the
    old form] [Fine]". That is the other default, which `r4-engine.md:188` calls "the fallback if the owner prefers it".
  - The fallback runs through the rest of the annex: §2's "Keep the old form / Let the form change" (`:75`); §4's
    "They stay in `songEdits` … so 'Keep the old form' can bring them back" (`:136-137`); §7's phones list (`:197`);
    the 2b try-out "Set a length, then a tempo; keep the old form" (`:313`).
  - `plan.md:8-9` makes the annex binding, and `interaction.md:5` says "Where it changes the plan, the plan follows
    it". The annex was written for v3 (`interaction.md:3`), so a builder cannot tell which default wins.
  - "A song value that **would** re-lay the form" cannot be built as written. The page cannot know in advance, and
    `r4-engine.md:179-186` says so: the page "detects a re-lay; it does not predict it" and "adds Shape kept … to a
    song-level change".
- **Why it matters here.** Under the plan's default, F5's offer, the pinned offer in Changes and the takes "Not
  applied" on a tempo change never happen. A builder following the annex would build that flow and a test for it
  (F5 is a page-test flow, `plan.md:240`), for a path the plan has closed off.
- **Fix.**
  - Rewrite F5 for the default: set the tempo, the form-kept row appears, and the length chip reads "· form kept".
    Let the form change shows the re-lay and its not-applied takes.
  - Drop "Keep the old form" as a control, or keep it only as Undo's wording after Let the form change.
  - Restate `plan.md:89` as: "a change to a song value while section edits exist adds form kept (`Form` and
    `PlaysLean` of the song heard) in the same change".

### M2. The edit-free second run of `Plan` is a hidden hold that duplicates the visible form-kept edit

- **Evidence.**
  - `plan.md:75-77`: the lean "is computed by a second, edit-free run of the song's plan … This is the one automatic
    hold".
  - `r4-engine.md:58-75` specifies it: `SongPlan` is split out of `Draw`, there is an `UneditedLean()` under
    `StateTrace.Pause`, there is `EditContext.None` and `SongStreams.Unedited`, and a rule test "the lean is the same
    with and without edits" (`plan.md:227`).
  - The plan's own *Left out*: "**Holding couplings.** That would be hidden state; the reach is shown instead"
    (`plan.md:273`). The lean hold holds a coupling: a section edit reaching other sections' passes through the
    length. It is shown to the user nowhere unless a form-kept row exists. The row's help "Your section edits never
    change how often the other sections play" (`r4-engine.md:137`) lives only on that row.
  - `CLAUDE.md`, "A decision reads what it is about": the lean is about the length of the sections the song plays.
    Read edit-free, it reads sections the song does not play.
  - The same value already has a visible source. `r4-engine.md:93-95`: "`PlaysLean` is the value 'Shape kept' gives.
    The automatic hold is '`PlaysLean` from the unedited song', and Shape kept is '`PlaysLean` given'." Plan v4 now
    adds form kept automatically too (M1).
- **Fix: one mechanism, visible.**
  - The page adds form kept (`Form` plus `PlaysLean` from the answer it is editing) with the **first section edit**,
    whenever the answer reports a length target (`lengthTarget`, `r4-engine.md:181`). That gives the same lean the
    hold gives, from a visible row.
  - Drop `UneditedLean`, `SongStreams.Unedited`, `EditContext.None` and the "lean same with and without edits" rule.
    The round trip covers form kept already (`plan.md:218`).
  - After **Let the form change**, the lean reads the edited sections. That is reading what it is about, at the
    user's word.
  - The `Plan` split may stay if the edited corpus needs it to read the form (`r4-engine.md:341-342`). The second run
    goes.
  - Saves about 1.5 steps (`r4-engine.md:19`) and one rule test, and leaves "no hidden hold" true without an
    exception. The trade-off: after Let the form change, a section edit can move other sections' passes. That reach is
    shown, as every other reach is.

## Minors

### m1. Form kept on the chip path but not on the Composition path

- **Evidence.** `interaction.md` §6 (`:184-185`): "A Composition or Parts change on an edited song changes `madeWith`
  … and remakes the song as today." `plan.md:89` keeps the form for "a song value". So the same tempo change, made
  from the chip or from the Composition panel, keeps the form or re-lays it and orphans the takes.
- **Fix.** State that form kept is added for any change that remakes an edited song, whatever the control. Better,
  with M2's fix, it already exists from the first section edit, so the question goes away.

### m2. Canonical form: drops not reported in the plan, and a duplicate set value dropped

- **Evidence.**
  - `plan.md:133`: "canonical: sorted, duplicates and uncovered take 0s dropped, set values never dropped". It does not
    say that what is dropped comes back. `r3-engine.md:86` says it does: "What canonical drops is returned among the
    orphans".
  - `r3-engine.md:69`: "For exact duplicates (same address, and same decision or concern), keep the last". Two set
    values at one address with different values therefore drop a set value. That contradicts "set values never
    dropped" and CLAUDE.md's "No silent defaults" (an order of entries choosing the value).
- **Fix.**
  - `plan.md:133` adds "each drop returned as not applied, with its reason".
  - Two different set values at one address are malformed (400, like the other `Check` cases, `r3-engine.md:79-84`),
    or the earlier one comes back as not applied. Choose one and say so.

### m3. "A set value and a take on one decision: the take is set aside" is not what the engine does

- **Evidence.** `interaction.md:45-46` shows "your take 2, set aside" struck through. A take acts on a concern's
  streams, and a set value replaces one decision's draw after it is made (`plan.md:34-35`). A Chords take under a set
  progression still reseeds the section's other harmony draws (harmonic rhythm, cadences, `r4-engine.md:44` lists 22
  harmony streams). The take is not set aside.
- **Fix.** The row says "Set by you" with "take 2 still plays the rest of the chords" (or the concern's name). Also
  state in `plan.md`'s precedence that a set value beats any take on its decision, by construction.

### m4. The bar-pattern take's automatic removal is a special case; the general mechanism already covers it

- **Evidence.**
  - `interaction.md:240-242`: "A take that covers a bar-pattern take removes it from `songEdits`, in the same change".
  - `plan.md:54-55`.
  - Under the plan's own precedence (`plan.md:49-50`, deepest wins), the letter take would win. So the page removing
    it is a hand-made exception, the mirror of form kept's automatic addition.
- **Fix.**
  - Keep the entry, and report it as not applied ("its part was taken again"), as the not-applied mechanism already
    does for other unresolvable edits (`plan.md:102-104`).
  - Removing the covering take then brings the bar's take back exactly: its letter seed is the original again. This
    is simpler and loses nothing. Removing the edit, by contrast, needs Undo to recover.

### m5. Page tests are counted from §9's flows, not from the behaviours

- **Evidence.**
  - `CLAUDE.md`: "a new behaviour of the page gets one there".
  - `plan.md:240` budgets "about 15 to 20 … one for each behaviour in `interaction.md` §9's flows, plus the map
    fitting 1280 × 800 and the phone overflow".
  - Behaviours outside §9 have none: the keys of §8 (R, [ ], K, Delete, U, L, I, Esc, Ctrl+Z), focus kept across a
    remake, the three layouts besides 1280, the press queue during a remake, the cache, Hear unedited, Loop, part
    export, the `v=` check, and `isCounted`.
- **Fix.** List the page tests per phase from the annex's behaviours (one per row of §2 and §8, one per width, one per
  §9 flow) and re-estimate. 30-40 is more likely. Cutting m6-m9 lowers it.

### m6. Overengineering: four layouts before the audience is known

- **Evidence.** `interaction.md` §7 and `plan.md:176-180`: docked at 300 px, docked at 260 px, a bottom sheet with
  collapsed and expanded states and the lanes scrolling to keep the selection above it (2b), and a separate phones
  parts list with its own header and sheet (2c). The request does not name phones. Owner question 2 (audience) is
  open.
- **Fix.**
  - One docked inspector width (`clamp`), and below 1040 px the inspector stacked under the grid, with no sheet.
  - Below 760 px, keep "Map hidden" (as 1a already does) until the owner answers question 2.
  - Saves about 2-3 steps, and the sheet's and the list's page tests.

### m7. Overengineering: the take stepper's "heard list" duplicates Undo and the numbers

- **Evidence.**
  - `interaction.md:66`: ‹ › "steps through this address's heard list: [From ‹broader› take n], Original, Take 1…".
  - `:237-238`: the heard list "keeps its numbers and marks the earlier ones 'heard before'".
  - Takes are integers and deterministic. Undo and Redo already walk the history (`:70`, F1 step 6).
- **Fix.** Make ‹ › take n−1 and n+1, where 0 is Original. Below 0 there is none. "From the broader take" is reached
  by Remove. Drop the heard list and its "heard before" marks. F1 is unchanged.

### m8. Overengineering: "Plays differently since your other edits" needs a second diff source

- **Evidence.** `interaction.md:39-40`: "The page compares the cell's bar hashes with the pinned unedited answer". That
  means per-cell bar hashes in the view, and an unedited answer kept per song. That is a second diff, beside the
  top-edge bar's diff against the previous answer (§3) and the message's "n other cells changed" (D4).
- **Fix.** Defer it. The top-edge bar and the message already show reach at the moment it happens (F3 step 2), and
  Hear unedited answers "what did my edits change" by ear. Add the note if the try-outs show users lose track.

### m9. Overengineering: part export is outside the request

- **Evidence.**
  - `plan.md:253` puts "part export" in 1b, and `:260` puts the section's part export in 4.
  - `interaction.md:143-148` builds a mix-faithful multi-channel export.
  - The request asks to see, change and reroll. Export of a part is not in it, and nothing else in the plan depends
    on it.
- **Fix.** Move it to *Left out* ("until the owner asks"), beside the loop export, which the plan already leaves out
  on the same grounds (`plan.md:274`). 1b's try-out "Download the bass and open it in a DAW" goes with it.

### m10. "A bar's notes" is left out without an owner question

- **Evidence.** The request names "to the bottom (a part's patterns, a bar's notes)" (`00-process.md:3-4`).
  `plan.md:268-271` leaves note editing out with a costed design (7-10 steps), and `plan.md:27` says so. None of the
  seven owner questions (`plan.md:280-292`) asks it. Cutting part of the stated request is a scope call, which is the
  owner's (`00-process.md:83-84`).
- **Fix.** Add question 8: "Is a bar pattern's take the bottom you want, or should line notes be movable and
  removable (`r4-engine` 6, 7-10 steps)?"

## Nitpicks

- **n1.** `interaction.md` §10 remaps its phases to the plan's in a prose note (`:306`), and its 2a row still holds the
  settled M13 alternative (`:312`). Rewrite the table in plan v4's phases.
- **n2.** The annex bans "All, Harmony" from the page (`:83-84`) but uses them in its own text: §1's kept-original row
  (`:31`), §2's Keep the chords too (`:69`), F2 step 5 (`:258`). Use Everything and Chords throughout, so that a
  builder copying row text does not leak them.
- **n3.** "Save a copy in So far", "Use for new songs too" and the "How this works" box are each small. None is in the
  request, and they could wait for a try-out to ask for them.
- **n4.** "`SongDescription` is rebuilt on the same reader" (`plan.md:147`) is a worthwhile refactor, but it is not
  needed for the editor. Make it its own step, outside the phase that ships the view.
- **n5.** Song values travel as 0-61 steps (`interaction.md:175-178`), so a tempo chip moved away and back does not
  return to the drawn bpm, and the song differs from the unedited one while showing nearly the same value. Remove
  fixes it. Say it in the tempo row's help.
- **n6.** "Hue: the section's role" (`plan.md:166`) sits beside the page's fixed part hues (`01-facts-page.md:386-388`).
  Say that the map's note glyphs do not take the part hues, or the channel has two meanings.

## Checks passed

- **Simplicity and generalisation.** These pass:
  - one request builder for 12 paths;
  - one carrier, `SongStreams`, for every stream point;
  - one place shape, `{section, times, bar}`, for fills, the intro and the ending;
  - two kinds of edit and no lock;
  - concerns as data on the streams, not cases;
  - labels on `Decision<T>`, and devices covered by a test over `GenreChoices.Devices` rather than a hand list.
- **Conventionality's ends.** A take redraws from the same pool at the section's own conventionality, so the ends
  hold for takes. A set value outside the pool is a given value, used as given and marked (`plan.md:42`), which
  `CLAUDE.md`'s "Drawn or given" allows. No chance is moved by hand.
- **State decides, Realizer realizes.**
  - Both kinds of edit are state before the notes (`plan.md:33`).
  - Fills are resolved at their stage by position, not as a render flag.
  - Note edits after the notes are rejected for the reason the principle gives (`plan.md:268-271`).
- **Lowest layer wins.**
  - Take precedence follows the `StateDepths` order (`StateKinds.cs:194-205`; `r3-engine.md:46-54`).
  - A section-level set covers the appearances, and a deeper set wins.
  - This song's value wins over the setting for every song (`interaction.md:179`).
  - A set value beats a take by construction (see m3 for its wording).
- **Lean, don't decide.** No chance or weight is multiplied or capped by hand anywhere in the plan.
- **Ask a track's role.**
  - Parts are addressed by `TrackRole` (`plan.md:62, 100`).
  - Part streams are found through the track definitions.
  - The riff's twin and the hook intro follow their source.
- **A decision reads what it is about.** These pass:
  - the energy reach, kept as reach, not held (`r4-engine.md` §8);
  - swing and waltz from a meter, reported;
  - the hook intro and doublings following their source.
  - Exception: the lean hold (M2).
  - "Form kept" as a visible automatic edit is not silent. It shows in Changes and on the chip, and a length it
    overrides is reported (`r4-engine.md:96-97`). Its default is M1's problem, not a hidden hold.
- **Streams.**
  - Takes live in a 64-bit `TakeDomain`, keyed by a `Seeds.Key` fold and never `GetHashCode`. They are proved disjoint
    over about 200 makes.
  - A set value still makes its draw.
  - The edited corpus draws each kind from its own stream (`r4-engine.md:342-343`).
  - Seeds are `ulong` and keys `long` throughout.
- **Songs change on purpose.**
  - Every step changes 0 of the 256.
  - The edited corpus is counted apart in `commit-measured.sh` and in the deploy fingerprint, so a change to what an
    edit does is counted, not hidden (`plan.md:123-125`, `214-215`).
- **Drawn or given.**
  - A set value equal to the drawn one stays set (`plan.md:41`).
  - Song values ride in `SongOverrides` as given.
  - Form kept is exact.
  - A given length overridden by form kept is reported.
- **No silent defaults.**
  - All 234 stream members are tagged explicitly, with a test and no default (`plan.md:60`).
  - Not-applied edits come back with reasons, and only a malformed request fails.
  - Decision names are never reused.
  - The canonical-form wording is m2.
- **Measure.**
  - The rules (round trip, used as given, take locality and disjointness, determinism, the shape) hold for every song.
  - The reach is a calibration measured on and off over 64 songs, with its target in a report.
  - Payload and latency have targets.
  - Edited songs on alternate days follow the existing day offset (`test.sh:34-41`).
  - Try-outs answer in `ROADMAP.md`.
- **The page is tested in a browser.** It is planned per phase; see m5 for the count.
- **Commits.** The plan's commit message shape (`r4-engine.md:349`) keeps to one summary line.
