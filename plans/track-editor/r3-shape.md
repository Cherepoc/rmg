# Track editor, research 3: the song's shape, the pin and addressing

Cluster: principles M1, feasibility M1 and M6, user M1 and M5. Read from the code at `fe19afbe`; nothing built or run.
`C/` = `Rmg.Core/Composition/`. Every finding was re-read in the code; where one is wrong or partly wrong, that is said.

## Summary

1. **No automatic pin.** The form is drawn before any section exists, so no section edit can move it. The only
   path from one section's edit to another section's bars is the length lean (`NearestLean`), and an engine rule
   closes it: **the lean is taken from the song as the seed drew it, before its edits.** No pin row is needed for
   locality, no deceptive-cadence rule, and song controls keep meaning what they say.
2. **"Shape kept" is an edit the user makes, visible as a row.** It gives two exact values, the form (`Form`) and the
   lean (`PlaysLean`). It is offered when a song-level change re-lays the form while section edits exist ("The form
   changed. Keep the old one?"), and can be set from the form chip at any time. It has its own revert.
3. **Sections are addressed as `{id, role}` against the form the edits were made on** (`madeOn`, one per request). On
   the same form an edit resolves by id. On another conventional form it resolves by role and is reported
   "re-applied". On another free form an edit to a `Free` section is orphaned. "Bridge 2" is dropped: a conventional
   form has one section per role.
4. **A fill is addressed by its line:** `{section, times, phrase}`, where phrase is the line's phrase in its
   appearance and 0 is the line into it. It survives meter changes and other sections' edits.
5. **Couplings are shown as reach, not pinned.** A section take can move drum coverage, the soloist's appearance and
   the song's swing; it cannot move late entries, which read only song-level energies. The also-changed line carries
   "Undo this edit".
6. **The rule test** "under the pin the bar table changes only where a section's shape was edited" becomes two rules.
   A section edit leaves the form and every other section's bars as they were. "Shape kept" holds the form under
   every song-level edit, or reports itself orphaned.

---

## 1. What an edit needs held, and what each song-level edit moves

### What moves the shape (verified)

The order is in `SongDecisions.Draw` (`C/SongDecisions.cs:166-640`).

- **The form** (`SongForms.Generate`, `:260`) is drawn from these inputs, and nothing else:
  - the song's form facet;
  - the length target, from `overrides.Length` or the genre's range (`:255-258`). Through it the form also reads
    the tempo (`SecondsOf`, `:253`) and the meter (`meter.PatternDuration`, `:258`);
  - the genre: its `FormChances`, `Form` pool and `RiffSection` (`C/SongForms.cs:152-193`);
  - whether the song has a riff (`hasRiff`, `:180`).

  It is drawn before any section exists, so no section stream reaches it.
- **Section ids** come from the form:
  - In a conventional form there is one id per role, numbered in the order the roles first play
    (`C/SongForms.cs:170-173`). So the chorus is id 1 in VCVCBC but id 2 in VPCVPCBC.
  - In a free form ids are numbered in creation order (`C/SongStructureGenerator.cs:63-79`), and every section is
    `Free` (`C/SongForms.cs:167`).
  - Intro and outro take the ids after (`:178-179`).
  - Every section stream is keyed by id (`C/SectionGenerator.cs:208-220`), so a new form re-keys every section.
- **A section's own bars** are drawn from these:
  - its meter, by its own feel facet, its role, the song's meter, the genre and `departs` (`:335-343`;
    `C/SectionMeter.cs:25-40`). Feasibility M1 says the form facet; it is the feel facet;
  - its phrases and phrase bars, by its form facet and the genre (`:346-355`);
  - its passes, from `SectionLength.Draw` on its own `Length` stream, by its form facet and the lean (`SectionGenerator.cs:666-670`),
    plus one where its harmony deceives (`:368-374`);
  - its short bar, by its form facet, the genre and `departs` (`SongDecisions.cs:615-616`).

  A section's facets come from its own section stream (`Facets`, `SectionGenerator.cs:673-676`). So a take on a
  section's Shape (or All) concern can move all of these, but only for that section.
- **Coupling across sections, before assembly:**
  - **The lean.** `NearestLean` takes every section's `DrawPlays` and `Deceives` (`:393-405`). So a Shape, Harmony
    or All take on one section can change the lean, and with it every section's passes. This applies only when a
    length target exists. With none, the lean is 0 (`?? 0`, `:405`).
  - **The intro.** It reads the first section's meter and phrase bars (`:367-368`) and the chorus it quotes, which
    must have the first section's bar (`HookOf`, `C/SongFormGenerator.cs:147-153`).
  - **The tail.** Fading reads the last section's passes (`:387, 417`), and the last repeat is gated by fading
    (`:388`).
  - **The song's swing.** It reads every section's meter (`:359-362`). It does not change the bars, but it moves
    every section's feel.
- **The tail is appended after the form:** `played = sectionIds + last repeat + fades` (`:420`). A fill's seed is
  `PlaceKey` = (appearance index, offset from that appearance's start) (`Rmg.Core/Songs/SongMap.cs:114-118`). So
  while the form stands, the index of every appearance of the form is stable. A tail appearance coming or going, or
  an intro getting longer, moves no other fill.
  - **Feasibility M1 is partly wrong here.** It says "every fill's appearance index" shifts. It shifts only on a
    form change, which re-keys everything anyway. A fill moves otherwise only where its own section's phrases or
    meter change.

### What each kind of edit needs held

| Edit | Needs | Not needed |
|---|---|---|
| A section's take or set value | its section id, that is, the form | its passes, the other sections' bars |
| A part in a section | the id; the part's role (`TrackRole`) | — |
| A bar pattern | the id; the letter, from the section's phrase scheme (its own Shape stream) | the meter |
| A fill | the id; the appearance's `times` existing; its line existing | appearance indices (stable under the form) |
| An appearance ("this chorus only", later) | the id; `times` existing | — |
| A part across the song | nothing: it is keyed by role over every section | — |

So the one thing a section-addressed edit needs held is **the form** (ids, order, roles). The passes need holding
only against the lean coupling, and the rule in §2 removes that coupling.

### The song-level edits, classified by the code

"Target" means a length target: a given length, or the genre's range, which most presets have.

| Edit | Form (ids) | Passes | A section's bars | Intro / tail | Class |
|---|---|---|---|---|---|
| Key | no | no | no | no | **keeps the sections**. `SectionGenerator._key` is stored and never read (`:33, 94`); the key reaches only the stages |
| Swing (given) | no | no | no | no | **keeps**. It is read only by `Groove.Generate` (`:359`) |
| Drum pieces | no | no | no | no | **keeps** (guess: kits and coverage change, bars do not) |
| Tempo | only with a target | only with a target | no | no | **keeps without a target**; **may re-lay** with one. Swing and the waltz always move (`:359-362`) |
| Mood | only with a target (it leans `Tempo` and `TempoBand`, `C/Mood.cs:52-54`) | a section's +1 from a deceptive cadence (harmony pools lean by mood) | no | no | **keeps the form without a target**; passes may move by one |
| Meter (song) | only with a target | only with a target | yes: every section's bar length, and which own meters a section may take (`SectionMeter.cs:36-37`) | the hook intro may drop (`HookOf`) | **keeps ids; remakes bar lengths**. Bar counts are kept (guess) |
| Length | yes | yes | no | fades | **may re-lay**. In a free form, a longer target keeps the parts as a prefix (`SongStructureGenerator.cs:102-104`) |
| Parts in or out | only the riff (riff section, `SongForms.cs:180`) | no | no | the intro: who opens alone, a count-in without drums (`SongFormGenerator.cs:101-118`) | **keeps the sections**, except a riff form and the intro |
| Experimental, a facet | yes (form facet) | yes | yes (every section's facets stray around the song's) | yes | **may remake the shape**. The feel facet also redraws the song's meter (`:241`) |
| Genre | yes | yes | yes | yes | **may remake the shape** |

So a "Shape kept" (form plus lean) holds the form under every edit. It holds the passes under tempo, meter and
parts. It does not hold the passes under experimental, a facet or the genre, and under mood only up to a deceptive
cadence. It holds the bars under none of experimental, a facet, the genre or the meter. That is as it should be: those
controls are asked to change the music, and the bars are part of it.

## 2. The design: no automatic pin; "Shape kept" on the user's word

### The engine rule: the lean reads the song as drawn

`NearestLean`'s closure (`C/SongDecisions.cs:393-405`) asks `DrawPlays` and `Deceives` of a `SectionGenerator` with
no edits applied. The sections are then made with the edits, at that lean. The effects:
- A section's edit changes its own passes, including its deceptive pass, and never another section's.
- The length target keeps meaning "this song, as the seed drew it, near this length". An edited section plays its
  own passes, and the song's length drifts by that section's change. That drift is what the edit asked for.
- **Songs: 0 changed.** With no edits, the edit-free generator is the generator.
- **Cost.** When edits exist, each section's harmony is drawn twice, once with them and once without, for `Deceives`.
  `HarmonyOf` already runs under `StateTrace.Pause` (`SectionGenerator.cs:564`). `DrawPlays` makes fresh streams.
  Guess: a few milliseconds; to be measured.
- **Principles.**
  - "A decision reads what it is about": the lean is about the song's length, not about the user's later edits.
  - "Drawn or given": a passes count the user sets in phase 3a is used as given, and the lean ignores it. The
    `drawn = n - 1` deceptive rule from `r2-givens` is needed only there, not in phase 2.

### "Shape kept": an edit like any other

- **What it gives.** Two new `SongOverrides`:
  - `Form` (a `SongStructure`: ids, roles, `Pass`). Given, `SongForms.Generate` is skipped. Its three streams are
    fresh contexts, so nothing else moves.
  - `PlaysLean` (a double, one of `SongLength.Leans`, the quarter steps from -3 to 3, `SongLength.cs:32`). Given,
    `NearestLean` is skipped.

  Both are exact, and both round-trip. `PlaysLean` needs a new trace point to be reported. Without a target the lean
  is 0, and the row shows only the form.
- **When it is made.** Only on the user's word, in two ways:
  1. **Ask after.** A song-level edit is sent with the section edits and `madeOn` (§3). If the view's form differs
     from `madeOn`, the song plays as remade (so the change is heard), and the change list shows one line: "The form
     changed (V C V C B C → V P C V P C B C): 3 edits re-applied, 1 orphaned. [Keep the old form]". Keeping it
     re-sends the request with `Form = madeOn`, plus the lean the song had. Asking after, rather than asking first
     (principles M1's guard), lets the user hear before choosing, and needs no page-side list of which controls may
     re-lay the form.
  2. **From the form chip:** "Keep this shape" at any time, for example before changing the tempo.
- **How it shows** (user M1).
  - It is the first row of the change list: "Shape kept: Intro, Verse, Chorus ×3, Bridge" with its own revert, "Let
    the song choose its shape". Reverting it re-resolves the section edits as in §3, and lists what was re-applied
    or orphaned, with undo.
  - The form chip shows the form as set by you.
  - Under it, the length chip reads "plays the sections more or fewer times; keeps the shape".
- **Under it.**
  - A **length** edit drops `PlaysLean` and keeps `Form`. The row then says so: the sections play more or fewer
    times to make the length.
  - **Tempo, meter, key, mood and parts** keep both.
  - A **facet, experimental or genre** edit keeps both. The row notes that the sections' own shapes may change.
- **When it lapses.**
  - It is never dropped on its own: it is the user's, and it is visible.
  - If a song edit makes the given form unplayable (a riff section with the riff given out, `SongForms.cs:180`),
    `Check` returns it orphaned with its reason. The form is then drawn, and the edits are re-resolved.
  - A form the genre's pool leaves out stays given, marked "outside the genre" (as in `r2-givens` m1).
- **No other hidden state.** `madeOn` is bookkeeping for addressing (§3), not a pin: it moves no draw. It is sent
  only while a section-addressed edit exists. Reverting every edit therefore leaves a request with no edits at all,
  which settles user M1's "the pin outlives every reverted edit".

## 3. Addressing

- **A section is `{id, role}`.** The request carries `madeOn`, the form the page last saw, as ids and roles, whenever
  a section-addressed edit is present. The resolver works as follows:
  - **The form in force equals `madeOn`:** the edit resolves by id. That is exact, and it covers every conventional
    and free form.
  - **The form differs, and the role is not `Free`:** the edit resolves to the one id with that role
    (`C/SongForms.cs:170-173`; intro and outro have one each) and is reported as "re-applied". A set value keeps its
    meaning ("the chorus at energy +0.4"). A take is applied to the new chorus's streams, so it is another chorus,
    not the one heard, and the report says so. A role that is gone orphans its edit.
  - **The form differs, and the role is `Free`:** the edit is orphaned, with "the form changed" as its reason
    (feasibility M6). The remedy is "Keep the old form".
    - Note for the owner: the same id in a new free form draws from the same section streams
      (`SectionGenerator.cs:208-220`). So resolving by id would keep that section's own draws, heard in another
      place. Orphaning is chosen because the user cannot tell which section "section 2" of another free form is.
  - The page then rewrites the re-applied edits' ids and `madeOn` from the new view. No second remake is needed: the
    engine already applied them.
- **"Bridge 2" and the ordinal are dropped.** A conventional form has one section per role (feasibility M6, verified:
  `form.Distinct()` maps each role to one id).
- **Takes on sections use the id in `TakePlace.Section`**, as `r2-rolls` §2.1 already assumes ("section by id under
  the pinned form", its step 5). The resolver turns `{id, role}` into that id before the `Takes` table sees it.
- **An appearance** is `{section, times}`, the pair `AppearanceKey` already hashes (`C/SongDecisions.cs:141`). It is
  stable while the form is: the tail is appended.
- **A fill** is `{section, times, phrase}`, where phrase is the index of its line among the lines of that appearance.
  Line 0 is the section-change line at the appearance's start, the fill into it, played at the end of the section
  before; then come the phrase lines (`C/FillGenerator.cs:186-210`). Intro lines are addressed under the intro's role.
  - **Why not the offset in beats** (`r2-rolls` #6): an offset changes with a meter edit. A phrase index survives one,
    and survives every other section's edit.
  - The fill's own seed is still `PlaceKey`. The take is applied over it, so after a meter change the take is
    re-applied at the same line (another fill there), reported as re-applied.
  - A phrase index past the appearance's lines orphans the edit, for example after its passes went down.
- **A bar pattern** is `{section, role, letter}`. A letter beyond the section's scheme orphans the edit (the scheme is
  the section's own Shape stream, so this happens only after a Shape take on it or a song-level facet or genre edit).

## 4. Cross-section couplings a section edit can trigger

| Coupling | Triggered by a section edit? | Evidence |
|---|---|---|
| The plays lean | **No longer** (rule in §2) | `:393-405` |
| Drum coverage | **Yes**, by a Drums, Shape or All take: a kit that loses the only copy of a drum, or gains a drum joined elsewhere, moves the joins. `BreaksDown` and `PlaysDrums` also feed it | `C/DrumCoverage.cs:22-62`; `:377-385` |
| Late entries | **No**, by any take. They read `played`, the energies and the form facet (`:439-445`). Energies come from the song-level `Dynamics` stream (`SectionEnergies`, `:268`; `GetEnergy`, `SectionGenerator.cs:682-698`), not from section streams. **Yes**, by a section energy set in phase 3a. User M5 overstates this | |
| The soloist's appearance | **Yes**, by a Shape or All take: it changes the section's facets (`Solos.Draw`, by facets) or its breakdown or calm form, which decide `keepsOut`. `WithSoloist` picks one appearance among all (`Solos.cs:282-292`) | `:463-485` |
| Rests carried from the previous appearance | **Not across sections**: `restedBefore` is keyed by the section's own id (`:525, 551`). It is reach inside the target | |
| The song's swing | **Yes**, by a Shape take that changes the section's meter | `:359-362` |
| The intro | **Yes**, from the first section's or the quoted chorus's shape | `:363-371` |
| Loops | **Yes**, from the first section's harmony. This is "made from it follows" | `SectionGenerator.cs:246-282` |
| Voicings, registers, reharmonisation, key preparation, lifts | **Yes**, after assembly, by the music's own reading | `r2-givens` table |

**Recommendation: show these as reach. Pin none at the edit.**
- **An automatic pin is hidden state.** Hidden state is exactly what user M1 objects to. Each such pin would also
  need its own rules for going stale:
  - a soloist's appearance pinned onto one that later plays a breakdown;
  - a joined drum pinned onto a section whose kit no longer fits it.
- **Coverage cannot be honoured by a pin.** Its rule is "every drum the song has is heard"
  (`DrumCoverage.cs:6-12`). When the verse drops a drum only it had, the drum must go somewhere. Pinning the chorus
  only moves the question.
- **Late entries are not reach of a take**, so there is nothing to pin in phase 2.
- **What the page does instead** (user M5's second and third fixes, adopted):
  - the also-changed line names the cause from the trace ("the chorus's drums: a drum the verse dropped joined the
    chorus, so every drum is heard"), and carries **"Undo this edit"**;
  - the take stepper lets the user try the verse's next take, which may leave the chorus alone.
- **The reach calibration** (`r2-givens`, its cause table) measures how often each coupling moves a cell. If drum
  coverage is often heard, the remedy is an explicit given: a section's kit set in phase 3a, which coverage then
  works around. That is an owner question, not a pin.

## 5. The rule tests replacing "under the pin the bar table changes only where a section's shape was edited"

All read trace values (`SongForm`, `SectionMeter`, `SectionLength`, `DeceptiveCadence`, `ShortBars`, `LastRepeat`,
`OpeningAlone`) and the view's bar table, over 64 songs or more, with the edit on and off.

1. **A section edit keeps the shape elsewhere.** This applies to every section-addressed edit kind: a take at a
   section in every concern, a part, a letter, a fill, and later every phase-3 given at a section.
   - The form (`SongForm`'s value) is identical.
   - Every appearance of every other section keeps its section id, bar count and bars' meters.
   - The edited section's appearances may differ only in their own bars.
   - The intro may differ only if the edited section is the first or the chorus the intro quotes.
   - The tail (`LastRepeat`, fades) may differ only if it is the last section.

   This holds by the rule in §2. Without that rule it fails for every song with a length target.
2. **"Shape kept" holds the form.**
   - Under every song-level edit (key, tempo, swing, meter, mood, parts, experimental, each facet, length, genre),
     a song with `Form` given plays exactly that form as the first `sectionIds.Length` appearances, or returns the
     form orphaned with its reason.
   - With `PlaysLean` also given, tempo, key, swing, meter and parts edits keep every section's `SectionLength`
     value. The other edits are excluded, by the table in §1.
3. **Keeping edits keep the shape.** A key or swing edit changes no bar table at all. A tempo edit with no length
   target changes no bar count. This is the classification in §1, held as a rule, so a later change that makes key
   or tempo reach the form fails loudly.
4. **Round trip** (it replaces the plan's version). The drawn values set back as edits, with `Form` and `PlaysLean`
   among them, make identical MIDI.
5. **Addressing.**
   - On the same form, every section edit resolves to its id.
   - After a form change, a conventional edit resolves by role and is reported re-applied, and a `Free` one is
     orphaned.
   - An edit is never applied to a section of another role.
   - A fill's `{section, times, phrase}` resolves to a line or is orphaned.

## Resolutions per finding

- **Principles M1. Agree, with a smaller fix.**
  - Verified: the form is drawn before the sections (`:260`), and passes couple only through the lean (`:393-405`).
  - One addition: harmony takes couple through `Deceives` as well as Shape takes.
  - Instead of pinning the passes at the first section edit, the lean reads the song as drawn (§2), so there is no
    pin at all.
  - The form is given only on the user's word. That word is asked for after the change is heard, not before.
  - Owner question 1 is restored in its new form (below).
- **Feasibility M1. Agree on the facts, with two corrections. Reject the fix of pinning the whole shape.**
  - Correction: section meters lean by the section's feel facet, not its form facet.
  - Correction: the form's appearance indices do not shift while the form stands, because the tail is appended and
    `PlaceKey` is relative to the appearance's start.
  - Under a facet, experimental or genre edit, the bars changing is what the control asks for. Pinning every
    section's meter and short bar would make those controls half dead.
  - Adopted instead: the classification in §1, the narrowed rules in §5, and "Shape kept" holding the form only.
- **Feasibility M6. Agree.**
  - Under one form, sections resolve by id.
  - On a form change, conventional sections resolve by role, and edits to `Free` sections are orphaned.
  - "Bridge 2" is dropped.
  - Addition: `madeOn` tells the engine whether the form changed. Without it, a free form's ids cannot be told apart
    across forms.
- **User M1. Agree; settled by design.**
  - There is no invisible pin. "Shape kept" is a row with a revert, made only on the user's word.
  - Length redraws the form unless the shape is kept.
  - Nothing outlives the reverted edits: `madeOn` goes with the last section edit.
  - The facet-chip naming is outside this cluster.
- **User M5. Partly agree.**
  - Coverage, the soloist and swing are real reach of a section take.
  - Late entries are not reach of a take; they move only with a set energy.
  - Reject pinning the couplings at the edit (§4).
  - Adopt "Undo this edit" on the also-changed line, and causes named from the trace.

## Guesses (unverified)

- Edits make each section's harmony be drawn twice. The cost is a few milliseconds per song.
- A song-meter edit keeps every section's bar count. `PhraseLengths.Draw` and `DrawPlays` read no meter, but the
  section meter's own draws may shift.
- A parts edit leaves every section's harmony draw, and so its deceptive pass, as it was.
- Drum pieces given keep the form and bars.
- How often each coupling moves a cell: unmeasured, for the reach calibration.

## Questions for the owner

1. When a song-level change re-lays the form while section edits exist, which default do you want?
   - Recommended: the new form, heard, with "Keep the old form" offered.
   - Otherwise: keep the form by default, with "Let the song choose its shape" offered.
2. On a free-form change, should an edit to a free section be orphaned (recommended), or re-applied by id? Re-applied
   by id, it keeps that section's own draws, heard in another place.
3. If listening shows that drum coverage moving another section's drums is a nuisance, should phase 3a add a
   section's kit as a given value?
