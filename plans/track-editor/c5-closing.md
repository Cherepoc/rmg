# Track editor, closing review of plan v5 and its annex

Read: `CLAUDE.md`, `plan.md` (v5), `interaction.md`, the four `c4-*.md`, `log.md` Loop 4, `r4-engine.md` §1, §2, §5,
and the code where a claim turns on it (`C/` = `Rmg.Core/Composition/`, `P/` = `Rmg.WebApi/Client/`).

**Counts:** 0 blockers, 3 majors, 11 minors, 6 nitpicks.

| # | Grade | One line |
|---|---|---|
| R1 | major | Keep the chords too still promises "the chords it had", but the chords draw by the section's facets, which the Everything take rolls (round 4 feasibility M3, user M3, still partly open) |
| N1 | major | Form kept is a page act, but the edited corpus and the shape rule do not include it, and the corpus's source of the form (`Plan`) went with the second run: the rule fails on 61 of 64 edited songs |
| N2 | major | "Form kept holds the passes under the genre, the facets and experimental" (annex F5.6, plan's "panel change" test) is false: a section's passes read its form facet, the genre and its harmony |

## 1. Round 4's blockers and majors

| Finding | Status | Evidence in v5 |
|---|---|---|
| **User B1** (plan keeps the form, annex re-lays it) | **Resolved** | One default in both: plan §3 "the first section edit of a song with a length target adds Form kept"; annex F5 rewritten to it (steps 1-6); §1's row and §2's "Let the form change / Keep the form" follow; the panels take the same path (plan §3 "under the panels' changes as under the chips'"). B1's fix points 1 and 4 were decided otherwise (form kept comes with the first section edit, and stays after the last), each stated. But see N2: what F5.6 promises under genre and facet changes is not true. |
| **Feasibility M1** (lean hold in 2c, section takes in 2a) | **Resolved for the page; partly for the corpus** | Form kept (`Form` + `PlaysLean`) lands in 2a with the takes (plan phase table 2a; annex §10 2a). With `PlaysLean` given, the lean closure (`C/SongDecisions.cs:394-405`) is not run, so other sections' passes hold. M1's second half, that the edited corpus reads its addresses from `Plan` (r4 §5), is no longer covered: see N1. |
| **Feasibility M2** (shape rule vs loops) | **Resolved** | Plan §3 Loops, §5 reach list, Tests "The sections looping the first are exempt, and counted as reach". |
| **Feasibility M3** (keeps keep seeds, not notes) | **Partly** | Keep the original took option (b): plan §1 "A keep holds the part's own streams, not its notes … and the page says so"; annex §1 row and F2.4. Keep the chords too did not: see R1. No measure of how often a kept part's notes differ was added. |
| **Feasibility M4** (default, and how the page applies it) | **Resolved** | One default, applied at the first section edit from the view (annex §6 "taken from the view (which carries both)"); the meter is in annex §1's row. Leftover: the plan's own list of the view's contents does not name `PlaysLean`, the form's `Pass` or the length target (minor m2). |
| **Principles M1** (same as B1) | **Resolved** | As B1. |
| **Principles M2** (hidden edit-free second run) | **Resolved** | Plan §3 "There is no edit-free second run"; form kept is "the only edit the page adds by itself, and it is never hidden". |
| **User M1** (phases disagree; Back homeless in 2a) | **Resolved**, one leftover | Annex §10 rows match plan phases 1a-4 row for row; the message line, badges, top-edge bars and Back are in 2a in both. Leftover: the phones list's phase (minor m1). |
| **User M2** (Chords and Drums name two things) | **Resolved** | Scope menu: Everything, Chord changes, Who plays, then each part; the Drums part is the drums' scope with fills (plan §The page; annex §2). |
| **User M3** (= while the melody changes) | **Partly** | Row text now says what is kept and what follows; Shift+K added; [Keep the chords too] on the row. The way out it offers still does not hold the chords: R1. |
| **User M4** (Original writes a stale keep) | **Resolved** | Plan §The page and annex §2: stepping to Original where nothing covers removes the take. A K left uncovered staying is a stated choice (annex F2.6). |
| **User M5** (drums-only reroll may be impossible) | **Resolved** | The drums' reach is measured in 2a's first step (plan Calibrations; annex F3.4), and the 2a try-out asks what else changed. Reach is accepted and shown, by principle. |
| **User M6** (So far ✎ changes silently) | **Resolved** | Plan identity list and annex §6: the ✎ entry stores the fingerprint and shows F7's line under another. |
| **User M7** (two homes per value) | **Partly** | "The last hand wins" (plan §The page; annex §6) settles which value plays. Not settled: what the Composition panel shows while a chip value stands, since `applyReport` (`P/song-settings.js`) fills not-given settings from the report (minor m11). Chips land only in 2d, so this is a 2d matter. |
| **Scope M1** (bottom of "top to bottom") | **Resolved** | Owner question 5. |
| **Scope M2** (2a without feedback) | **Resolved** | 2a holds badges, top-edge bars, the message line, Changes and Back in both documents. |
| **Scope M3** (form protection after the takes) | **Resolved** | Form kept is in 2a. |

### R1 (major). Keep the chords too does not keep the chords

- **Plan §1:** "With Keep the chords too, a Chord changes take 0 beside it keeps the chords it is sung over."
  **Annex F2.5:** "the melody is sung over the chords it had."
- `HarmonyOf` draws with the section's facets and its energy tilt
  (`C/SectionGenerator.cs:563-566`: `Facets(plan.Id)`, `RhythmOf(facets)`, `GetEnergy`). `Facets` comes from
  `SectionStream.Unconventionality` (`:672-675`), a section-wide stream an Everything take rolls. A Chord changes take
  0 holds the 22 harmony streams, not the facets they lean by. So on most songs the kept melody is sung over other
  chords, and the 2d try-out "Roll the chorus, keep its melody" fails on its own words.
- No test catches it: the keep rule checks seeds ("the kept part's own stream seeds are the song's").
- **Fix**, one of:
  - Keep the chords too also writes take 0 on the section's facets (its character), and says so ("keeps the chords and
    the section's character; the rest of the take still plays"); or
  - weaken it like Keep the original: "the chords keep their own draws, and lean by the chorus's new character", and
    add to the reach calibration how often the kept chords (and the kept part's notes) differ.

## 2. Plan and annex against each other

Agreeing: the phase table and §10 (every row 1a-4, contents and try-outs); control names (§2 against the plan's
list, Shift+K, Original's behaviour); the form-kept default, its controls, its presence in Changes, its staying after
the last section edit; keep semantics (part's own streams, follows what the section shares); scope names; the request
(`edits`, `madeOn`, `Form`, `PlaysLean`); the builder signature `songRequest(seed, settings, {skip, edits, madeOn})`;
the version tag and F7; the ✎ entry's fingerprint; the try-out stop. No old names (Harmony, All, Shape kept, Keep the
old form) remain in either.

Disagreements:

1. **The phones list's phase** (minor m1). Plan phase table: 2d. Plan §The page, widths: "Below 760 px: the parts
   list with Changes (from phase 2c)". Annex §7: "< 760 … The parts list (2b)" and "Before 2b, Map is hidden below
   760". Three phases for one thing; 2d is meant (plan Q2 also says 2d).
2. **The view's contents** (minor m2). Annex §6: form kept is "taken from the view (which carries both)". Plan's
   §The view lists the form, the bar table, chords, energy and the cells; not `PlaysLean`, not the form's `Pass`
   (`SongStructure.Pass`, `C/SongForms.cs:47`), not whether the song has a length target, which the page needs to
   decide whether to add form kept at all.
3. **An uncovered keep** (minor m6). Plan §API: canonical form drops "an uncovered take 0", and "every edit dropped
   comes back as not applied with its reason". Annex F2.6: the keep "stays in `songEdits`", shows as `=` (§1), and
   "the request leaves an uncovered take 0 out". If the page sends it, the engine returns it as not applied and the
   annex's `=` state never shows; if the page leaves it out, the plan's canonical drop never fires for it. Say the page
   does not send it, and the engine's drop is only for other clients.
4. **What form kept holds under genre and facets.** Plan §3 says only "the intro and ending may still change"; annex
   F5.6 says "the form and its passes hold". Both overstate it the same way: N2.

## 3. New problems

### N1 (major). The edited corpus and the shape rule do not carry form kept

- v4 had an engine-side hold (the second run); r4 §5 built the edited corpus on it ("61 of 64 have a length target and
  the hold (§1) is exercised") and drew the edits with `SongEdits.Draw(seed, plan)`, reading the form "from `Plan`".
- v5 moved the hold to the page. Nothing says the edited corpus adds form kept to its section edits, nor where it gets
  the unedited song's `Form` and `PlaysLean`. `Plan` (the `SongPlan` split) is no longer in v5 at all.
- Plan Tests: "A section edit leaves the form, and every other section's bars and meters, as they were." Without form
  kept, a section take moves the lean and so every section's passes on songs with a target (plan §3's own "length
  lean"). As written the rule fails on most of the 64. The page-side rule "Under form kept, a tempo … change moves no
  section's passes" is the only one qualified.
- `RMG_CORPUS_EDITS` days (musical rules over edited songs) also need `madeOn` and form kept from somewhere.
- **Fix.** State that the edits drawn for a song include form kept wherever they hold a section edit and the song has
  a target, exactly as the page adds it, with `Form` and `PlaysLean` read from the unedited make's trace (one more
  make, or keep r4's `Plan` split without its second run, and say which). Qualify the shape rule "with form kept, as
  the page sends it", and count the lean's reach without it as reach.

### N2 (major). Form kept does not hold the passes under genre, facet or experimental changes

- Annex F5.6: "Under genre, facet and experimental changes the form and its passes hold". Plan Tests: "Under form
  kept, a tempo, meter or panel change moves no section's passes"; the Composition panel holds the facets and
  experimental.
- With `PlaysLean` given, a section's passes are still `SectionLength.Draw(…, Facets(sectionId)[Facet.Form], role,
  lean, _genre)` (`C/SectionGenerator.cs:666-670`): a facet, experimental or genre change moves the section facets and
  the genre's pool, and so the passes. A deceiving section's extra pass follows its harmony, which reads the facets and
  energy (`:563-566`; `C/SongDecisions.cs:398-399`), and the energy reads the genre and mood intensity
  (`:266-268`). Round 4 feasibility minor 1 said this; v5 states the opposite.
- **Fix.** Form kept holds the form's ids and the lean always, and the passes and bar counts under tempo, meter and
  key. Under the genre, the facets, experimental and the mood the passes may move too, shown as reach. Restate plan
  §3 "What form kept holds", annex F5.6 and the test ("a tempo or meter change, from a chip or a panel").

### Minors

- **m1. The phones list's phase.** Section 2, item 1.
- **m2. The view's form-kept fields.** Section 2, item 2. Add `PlaysLean`, the form with its `Pass`, and the length
  target to plan §The view.
- **m3. "With a length target" is a special case with a gap.** Form kept is added only when the song has a target.
  A song without one that gets a length later (the panel's Length), or a genre with a range, re-lays with no hold, and
  its section takes go to Not applied. Adding form kept at every first section edit (with no target the lean is 0 and
  the form is drawn without length, so it changes nothing heard) removes the condition and the gap.
- **m4. When form kept is added again.** After Let the form change, does the next section edit add form kept again
  (with the form now heard)? "The first section edit … adds" does not say. Say "a section edit adds form kept whenever
  none stands", which also holds the passes against the lean, or say what marks a song as let change (it would have to
  travel in the link).
- **m5. A panel change against form kept.** "A panel … removes this song's own value for the same thing" (plan §The
  page; annex §6). Annex F5.3 keeps form kept under a Length change. Say that form kept is not "the same thing" as any
  panel value: only Let the form change and Remove take it away.
- **m6. An uncovered keep.** Section 2, item 3.
- **m7. A length set under form kept is neither played nor reported** (round 4 feasibility minor 2, not taken up).
  v5 makes form kept automatic in 2a, so a Composition length setting is inert on most edited songs. The message says
  so (F5.3); the "Used as given" rule cannot, since the length is a `SongOverrides` field, not a `Decide`d value.
  Either report `Length` as overridden by form kept in `Song.Edits`, or state that the rule covers `Decision<T>` values.
- **m8. The two fingerprints are not plumbed today, and the plan names none of it.**
  - `/api/version` returns `VersionResponse(Version, Commit)` (`Rmg.WebApi/Songs/SongEndpoints.cs:33, 192`); the build
    stamps the number from `VERSION`, no fingerprint (`SongsVersion.cs`).
  - `deploy.sh:180-183` computes only `--fingerprint` (`Compute`) plus the genres' hash. r4 §5 put the edited group in
    `Compute`; v5 keeps it out of the songs' fingerprint, so `--fingerprint` must exclude it while `ComputeBySong`
    (for `commit-measured.sh`) lists it: a new CLI command for the edited group, its run in `deploy.sh`, both passed to
    the publish as MSBuild properties, and fields on `VersionResponse`.
  - The ahead-of-time check (`deploy.sh:236-237`) compares only the songs' fingerprint; the edited group should be
    checked the same way.
  - "songs 4": from the `<16 hex>` or with the genres' 8? Say which. ("`/api/version` returns it": both.)
- **m9. 2a at 10-12 steps is light.** It holds the take engine (`TakeDomain`, section stream points, 76 tags,
  precedence, not-applied reasons), form kept on the wire and in the page, `madeOn`, the builder on 12 paths, the
  edited corpus with its rules and its fingerprint plumbing (m8), the drums' reach calibration, and on the page the
  stepper, Undo/Redo, Remove, badges, top-edge bars, the message line, Changes, Back, the ✎ entry and the link, each
  with page tests. 13-16 is likelier; or let the loop split it at the identity work (link, ✎, Back) and say so.
- **m10. 2a meets covered cells before 2d specifies them.** 2a ships section takes and cell takes, so a cell under a
  chorus take is covered in 2a, and its stepper's "Original" there is a keep. The hollow badge, "From ‹broader›" and
  Keep the original are 2d. Say what 2a shows on a covered cell (the hollow badge, which costs nothing more) and what
  Original does there (either a keep, which the engine's precedence already plays, or not offered until 2d).
- **m11. The panel's shown value under a chip value** (user M7's remainder). Say that `applyReport` does not fill the
  panel from a value this song set, and what the panel row shows. 2d.

### Nitpicks

- Annex §4 Changes item 1: "(§8 flow 5)" is §9 F5.
- Annex §4: "Song-level rows add 'Use for new songs too'". The form-kept row must not; it is not a setting.
- Neither document names where form kept is stored (`songValues` or `songEdits`), which decides its place in undo
  snapshots and `edits=`. Annex §6 calls it a song-level edit, so `songValues`.
- "Local and page-test servers return 'unstamped'": the version-notice page test then needs a stamped value faked
  (route interception or a test setting). Say which.
- Annex F2.5 lists "energy" among what the Everything take rolled; energy is set, not taken (plan §2). It is the
  energy's tilt through the rolled facets.
- "Section edit", which triggers form kept, is undefined: cell, section head, bar pattern and fill count; a part's
  take across the song does not.

### Checked, no problem

- **Form kept against "the page adds nothing hidden".** It is the one automatic edit, visible in Changes and on the
  length chip, removable, and the plan says so; no conflict.
- **Against "drawn or given".** `Form` and `PlaysLean` are given values taken exactly from the answer; the form's draws
  are still made and replaced, and the lean is a computed value whose closure draws only from section streams, so
  skipping it moves no other draw (`C/SongDecisions.cs:394-405`; `HarmonyOf` caches by id and pauses the trace). The
  one given value it overrides, the length, is m7.
- **Against the round trip.** Form kept equal to the drawn form and lean makes the same song, which the round-trip rule
  states ("the form kept among them"), so the first section edit's other cells do not change because of it.
- **`SongOverrides`** has no `Form` or `PlaysLean` today (`C/Unconventionality.cs:136-150`), as the plan says.
- **The try-outs** in plan and annex agree, and the loop's stop for a test deploy is stated.
