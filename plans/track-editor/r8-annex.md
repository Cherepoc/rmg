# r8: the annex after c8

`interaction.md` edited in place for plan v9. What changed, by finding.

## c8-user majors
- **M1** On the lane the outline is the selected block alone; the section's appearances are outlined only while a take or set control is focused or hovered (§3, F8.1, page test).
- **M2** The raised block becomes the **selected mark** (filled, a bar under it), on a block or on a cell and its column head: what Play from here, This and the order actions use. Breadcrumbs at Every say "(from the 2nd)" (§3, §4, page test). The ▾ caret is gone (n5).
- **M3** One word, *another*: "Add another chorus", "Added another chorus after the 1st", "another 1st chorus", block label "another", Changes "added another 1st chorus". The tail row is **The last chorus plays twice** ("the last chorus plays once ✕"). Repeat, again and rerolled are in Gone (§2, §4, F8).
- **M4** The first edit puts the ✎ entry directly above the original, `aria-current`; later it follows So far's rules; pinned = kept past 50, not moved (§5, page test: edit, Next, Previous).
- **M5** Kept original under a broader take reads "its own part, over what the chorus shares (its chords, feel and energy)"; [Keep the chords too] marked 2e; F2.4-5 reworded; the 2b try-out is "keep its drums", the melody-and-chords try-out moves to 2e (§1, F2, §10).
- **M6** §9 step 5: a remake whose fingerprints differ from the pinned unedited answer re-fetches the unedited song, marks no reach and says "RMG was updated while you edited…" (page test).
- **M7** F6 says the link may play a different-sounding song, changes kept (from 2b: takes change most); F7 separates a songs-fingerprint change from an edited-only one; `v=` carries both fingerprints (§6).

## Plan v9 decisions applied
- **The intro** is no longer a block: the intro and the tail are brackets at the lane's ends; **The intro plays** is an on/off row on the first block (2a: off only), `songForm.intro`, "no intro ✕", Restore includes it (feasibility M2; c8-user minor 12 falls away).
- **Tempo set:** the tempo of every appearance it reaches; energy and key replace the offset with the place step adding; overrides reported (first section key and tempo, +7 wrapping, looping sections) (feasibility M3, §1, F4).
- **Deeper layers stray around a set:** every set row's help ends with a line on what may still vary; "the bars' own changes of feel stop here" is gone.
- **n1:** `GivenForm(base, order)`, passes inside `base`; `pass` dropped from `songForm`.
- **Sections kept from 2b**; Restore keeps them while a section edit needs them (minor 2, F8.6).
- **P** needs RF; before 2e phones get the song panel and the notice (scope M1; §5, §10).
- **3c** adds articulation, tremolo, the drum roles' takers and level.
- **All drums** (principles m8): the registry serves the step and ends, the edit record each role's inherited value; a role not played gets no set.

## Minors and nitpicks fixed
Let the sections change labelled "(your order goes)" with the removed changes named (m3); Drop disabled on the only block left (m4); resume from the bar before the join after dropping the playing appearance (m5); Share's note in `#status` and the message line (m6); an edited link of the same version gets a line and a ✎ entry (m7); letters by `event.code` (m8); Undo not in a modal, the stack starts at the first map edit (m9); phones lane ⋯ keeps the order actions, as plan Q7 says, and the header gains Redo (m10); ghost placement and column, ↓ from a ghost (m11); the switch resets to Every at each selection (m13); "Rhythm: longer notes ↔ shorter notes", no Speed/Tempo/slower/faster on part rows (m14); the sections-kept chip's title (m15); tap selects, the header's ▶ Play from here from 1a, no scroll on tap before 2c (m16); the message line mirrors every `#status` line (m17); an added appearance's own edits go under Not applied, copy numbers never reused (m18); ✕ on ✎ entries, copies show their time (m19); Remove at a column head is the section's own edits (m20); the stack moves to the original after D5, Undo restores the ✎ entry (m21). Nitpicks 1, 2, 5-13 fixed (consistent Order example, move before the 2nd chorus, filled/unfilled badges, How this works, ⇧⌘Z only on a Mac, "leaves it out some times", order lines counted, "by itself", the Map button's title). Not taken up: m1 (Skip), m15's value wording, a confirm before Let the sections change, Hear unedited in 2b (listed in the annex).

## For plan v9 to match
- **The engine's API:** the request takes `Intro` too (`edits`, `GivenForm`, `PlaysLean`, `Intro`, `LastRepeat`).
- **The page:** "the selected appearance (a block or a cell) is marked apart from the outline"; `songForm` (with `intro` and `lastRepeat`); "the intro is a bracket, switched off by its row".
- **Phase 2a row:** "the intro and the last repeat switched off".
- **Phase 2b row:** "Let the form change" → "Let the sections change".
- **§7 Words:** the slider example "slower ↔ faster" is tempo's wording; part rows use e.g. "longer notes ↔ shorter notes". "All drums is a row" → a tab of the Drums cell.
- **§7 All drums:** the registry serves each Values entry's step and live ends, and the edit record each role's inherited value.
- **§9 Versions:** the link's `v=` carries both fingerprints; a remake answered at another version mid-session is handled on the page (annex §9.5).
- **Q7:** unchanged; the annex now follows it (the phones list edits the order, and its header has Redo).
