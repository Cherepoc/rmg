# c6: the user's critique of plan v6 (form editing, every appearance or one, choices here)

Read: `plan.md` v6, `interaction.md` (with §11), `01-facts-page.md`, and the code where needed (`P/genre-editor.js`,
`C/GenreChoices.cs`, `C/GenreChoiceDescriptions.cs`, `C/GenreRhythm.cs`, `C/Figures.cs`, `C/Arpeggios.cs`).
Lens: a member of the public, and the owner on the try-out, doing the tasks below in order.

**Count:** 0 blockers, 6 majors, 22 minors, 4 nitpicks.

## The walk-through

| Task | What happens under v6 | Verdict |
|---|---|---|
| Drop the 2nd verse | ✕ on hover or drag off the lane; message "Dropped the 2nd verse…" | works with a mouse; Delete does not do it (M6) |
| Move the bridge before the last chorus | drag with a caret, or Alt+←/→ | works |
| Play the chorus again | Alt-drag or Alt+↓ only | hard to find (M2) |
| Undo one of them | Undo undoes the last; the others only by Undo in order or Restore all | the last only (M1) |
| Restore the song's form | one button on the "Form: yours" row, beside Remove (= Let the form change) | works; two near-twins (m21); what happens to takes is contradictory (M3) |
| Only the last chorus gets another melody | flip the switch to "This chorus (3rd of 3)", then R | works if the switch is noticed (m22) |
| Then roll every chorus's drums | switch back to Every, R on the drums | works; the last keeps its melody, as the owner wants |
| Make the last chorus more energetic | Values → Energy at "This chorus" | works; a later "every chorus +1" erases the difference (m19) |
| Chorus bass in steady eighths | Choices → Rhythm → "Bass's figure: A pulse in even 8ths", or six sliders | possible; two routes, one exact (m4) |
| Chorus drums busier | four role tabs × six sliders, no single control | likely fails the try-out (M5) |
| Verse guitar arpeggiates | Choices → Rhythm → Arpeggios on the part that is the guitar | works once the user knows which part the guitar is (m3) |
| Turn a device off | Devices (n on), off | works; "device" and the labels are jargon (m2) |
| Drop the chorus with its own melody | "Dropped the 3rd chorus and its 2 own edits. [Undo]"; its edits go under Not applied, "its appearance was dropped"; they come back on Restore | works and is shown; the names go odd (m11, m16) |
| Share and reopen | `edits=` holds songValues and songEdits | the form's place in the link and in Undo is not specified (M4) |

## Blockers

None found.

## Majors

**M1. Form edits cannot be undone one at a time, and a dropped appearance cannot be put back alone.**
- **Task:** "drop the second verse, move the bridge, play the chorus again, undo one of them."
- **Problem:** Undo is linear, so only the last can be undone without losing the later ones.
  - The form is one edit: a single "Form: yours" row, whose actions are Restore (all of it) and Remove (all of it,
    and the form-kept too).
  - A dropped appearance vanishes from the lane. Play again on another verse makes a new copy with other draws, not
    the verse that was dropped. To get the original 2nd verse back after two later edits, the user must lose them.
  - The owner's 2a task ("undo one") passes only if "one" is the last.
- **Fix:** make the Form row list its changes: "dropped the 2nd verse ✕ · moved the bridge ✕ · played the chorus
  again ✕". Each ✕ takes that one out of `Order`, which is a list the page can rebuild. Show a dropped appearance as a
  thin ghost block at its old place, with **Put back**. Both are page-only; the engine still gets one `Order`.

**M2. Play again, Move earlier and Move later have no visible control.**
- **Task:** "play the chorus again" (the owner's 2a try-out); the first-time user at 2a, whose only edit is the form.
- **Problem:** §11.1 gives Play again only as Alt-drag or Alt+↓. Move is a drag or Alt+←/→, and Drop is a drag-off or
  a ✕ on hover.
  - Nothing on the page says Alt-drag exists.
  - On a touch screen (760-1039 px tablets, and 2a comes before the 2c sheet) there is no hover and no Alt.
  - "This" at a section is read-only at 2a (from 1b), so the inspector offers nothing either.
  - §11.1's Words list four names (Move earlier, Move later, Play again, Drop) that no button carries.
- **Fix:** put the four as buttons in "This" for a selected section block ("Chorus, the 2nd of 3 here: Move earlier ·
  Move later · Play again · Drop"), each with its key in its title. On touch, add a ⋯ on the block that opens the same
  four. This also gives the 2a user something in the inspector that is an edit.

**M3. Whether takes survive a form change is contradictory, and the user sees the difference.**
- **Task:** Restore the song's form, or Remove on the Form row, after takes were made (2b on); also any panel change
  while form kept is off.
- **Problem:** the two documents disagree.
  - Annex D3, F5 step 4 and §9's last bullet say that on a form change takes are not applied ("the form changed: this
    is no longer the take you heard").
  - Plan v6 §1 ("a form edit carries a take along unchanged") and §3 ("Takes therefore apply by key on any form, and
    `madeOn` is not needed") say the opposite.
  - §11's preamble lists what it overrides (Form: yours, key A, Choices), not D3.
  - So the page could put every take under Not applied when the user presses Remove or Let the form change, which
    the engine no longer requires.
- **Fix:** rewrite D3, F5.4 and §9's bullet to v6. A take applies by its key on any form. Only an edit whose section
  or appearance is gone goes under Not applied, and the message says which cells play differently (reach).

**M4. The form's page state is not part of the song's state: not in Undo, the link or So far.**
- **Task:** "share and reopen"; Undo of a form edit; Back.
- **Problem:** the specification never says the page keeps or sends the form.
  - §6 says the page keeps three things (`madeWith`, `songValues`, `songEdits`). Undo snapshots hold those three. The
    link's `edits=` holds `songValues` and `songEdits`. The So far entry is `seed:settings:genre:edits`.
  - The request adds "the given form (`GivenForm`, `PlaysLean`)", but from where is not said. `Order`, `Base`, `Pass`
    and `PlaysLean` are in none of the three.
- **Fix:** name a fourth kept thing, `songForm` (`Base`, `Pass`, `Order?`, `PlaysLean?`), or say that `songEdits`
  holds it. Then list it in the snapshot, the link's encoding, the ✎ entry and the builder's `{form}`.
  - Add a page test: drop, move, share, open the link in a fresh context, and get the same bar hashes.
  - F7's line after an update should also say "your form may differ" when the base form's length differs, since
    `Order` is base indices.

**M5. "Make the chorus's drums busier" has no control that does it.**
- **Task:** the owner's 3c try-out.
- **Problem:** the Drums cell has four role tabs. Each has six offset sliders: Speed, Off the beat, Finest notes,
  Weight on weaker beats, Fullness and Repetition.
  - Busyness exists only for the melody.
  - To make the drums busier the user must guess which setting means busier (Fullness? Speed? Finest notes?) and move
    it on up to four tabs.
  - The value reads "Speed: as the song plays · set by you: −1 step", which does not say whether −1 is faster or
    slower.
  - The section's ghost notes and hat rolls sit lower, after the tabs.
- **Fix:**
  - Label each slider's ends in words ("sparser ↔ fuller", "slower ↔ faster", "on the beat ↔ off it").
  - Give the Drums cell a first tab, **All drums**, whose rows offset the same setting on every role at once. That is
    one mechanism: the rhythm layer applied per role, at four addresses.
  - Report what the try-out finds in the reach calibration before adding anything named "busier".

**M6. Delete on a selected block does not drop it.**
- **Task:** drop the second verse from the keyboard; a first-time user at 2a.
- **Problem:** on a focused lane block or column head, Delete is "Remove the selection's own edit", and Drop is
  Shift+Delete.
  - At 2a a section has no edit of its own, so Delete does nothing and says nothing.
  - From 2b, Delete on a block silently removes the section's take, a different and audible change. Undo saves it,
    but the user did not ask for it.
  - In every editor people know (slides, DAWs, file lists) Delete on a selected block deletes the block.
  - On a Mac there is no Delete key at all (the key labelled delete is Backspace), so neither Remove nor Drop has a
    key there.
- **Fix:**
  - On a lane block, make Delete and Backspace mean Drop: the lane edits the form.
  - In the grid's cells and the inspector, Delete and Backspace keep Remove.
  - On a column head, where both meanings meet, Delete says "Shift+Delete drops the 2nd chorus; Delete removes your
    take" in the message line before doing anything.
  - Make Backspace a twin of Delete everywhere.

## Minors

1. **Section-wide rows under "This chorus".** "Rows of the shape (§4) grey 'This chorus'" cannot work. The switch is
   one control at the top, not per row, and §4 has no "shape" rows; plan §6 calls them section-wide only (meter,
   phrases, phrase bars, the short bar, the kit). With the switch at This, such a row either refuses or silently edits
   every chorus. **Fix:** at This, those rows stay editable, are labelled "every chorus only", and the message says
   "Meter set for every chorus (it cannot differ between choruses)".
2. **The Choices words are the genre editor's, made for a genre's author, not the public.**
   - Labels such as "Pocket", "Rudiments", "Drums' marks", "Drum roles by the energy", "Articulation variants",
     "Insertion effect", "Time keeper's figure" and "Weight on weaker beats".
   - Option labels such as "The tresillo, 3+3+2 in each half bar" and "The tumbao…".
   - Descriptions used as help that run to 100+ words: articulation's is one 150-word sentence, and arpeggio's names
     Alberti, montuno and converging arpeggiators. In a 260-300 px inspector that is a wall.
   - The heading "Devices" is the project's word.
   - **Fix:** show the description's first clause as help, with the full text behind "more". Name the fold "Effects
     and tricks" or similar, or keep "Devices" with a one-line gloss. Reuse the labels (one source), but test the five
     try-out rows with someone who is not the owner.
3. **Which part is "the guitar".** The task "make the verse's guitar arpeggiate" needs the user to know whether the
   guitar is the Chords part or the Rhythm part; Arpeggios exist for both. The grid's row heads are roles. **Fix:** the
   row head shows the instrument under the role ("Chords · clean guitar"), as the Parts panel knows it.
4. **Steady eighths has two routes, one exact.** "Bass's figure: A pulse in even 8ths" does it. The six sliders only
   approximate it, and they come first. In a calm section a figure is dropped (`Figures.cs`: `Calm` → null), so the
   set shows "played as off". Meanwhile plan Q4 still asks the owner whether rhythm is chosen "by its kind", which
   §11.3 has already decided. **Fix:** put Figure first in Rhythm, before the sliders. Reword Q4 as "the figures are the
   kinds; is that enough?"
5. **"Form edits (phase 4)"** in §11.2, and its page test "in phase 4". The plan's phase 4 is range export, so dropping
   a chorus with its own edits (the walk-through's last task) has no phase home. **Fix:** say 2f (the message "Dropped
   the 1st chorus and its 2 own edits" and its test).
6. **§2, §4 and §8 are not updated by §11.**
   - The Words table lacks Move earlier/later, Play again, Drop, Restore the song's form, Use in every chorus and the
     switch.
   - "This" (§4) lacks the switch and Choices.
   - The grid's keys lack A.
   - The tab order has no stop for the section lane, so a lane block may be unreachable by Tab.
   - "One name per control" relies on §2 being complete. **Fix:** fold §11 into §2, §4 and §8, and add the lane to the
     tab order (one stop, with arrows moving between blocks).
7. **Alt+← / Alt+→ is the browser's Back and Forward on Windows and Linux.** If focus is anywhere but a block, the
   page goes back. The page only ever calls `replaceState` (facts §2), so Back leaves RMG, and the undo stack, which
   lives in memory, is lost. **Fix:** preventDefault on the map. Better, use keys the browser does not own (for
   example Ctrl+Shift+←/→, or < and >), and keep a `beforeunload` prompt while the undo stack is not empty.
8. **Phones.** Below 760 px:
   - the lane is "tap to select" only, so the form cannot be edited at all;
   - Values and Choices are not offered, so the switch in the parts list's header governs only takes;
   - §11.1 is silent on both.

   **Fix:** say it, or give the block's ⋯ menu (M2) on phones too.
9. **"How this works" at 2a** says "⚄ plays another take", which does not exist until 2b. It says nothing of the form,
   2a's only edit. **Fix:** per phase text: at 2a, "Drag a section to move it; ✕ drops it; Play again repeats it.
   Nothing here changes other songs."
10. **Restore on a song with no length target.** A form edit adds the Form even there, and Restore "removes the order
    and keeps form kept". So such a song ends pinned, shows "· form kept", and offers Let the form change for a target
    it never had. **Fix:** on a song with no length target, Restore removes the Form entirely.
11. **Ordinals under form edits.** "The 2nd of 3", "the 2nd verse" and "the 3rd chorus" may count by the base form
    (the appearance key) or by the current lane, and the spec does not say which.
    - After a move, the Changes rows' names change, or lie.
    - A Play again copy has no name ("the chorus again").
    - A dropped appearance's Not applied row says "the 3rd chorus" when two are left.

    **Fix:** current position everywhere a place is named, "(played again)" after a copy, and "(dropped)" on the
    orphan's row.
12. **Stepping every chorus while on a chorus with its own take.** At Every, ‹ › or R changes the other choruses, but
    resume plays the focused appearance, which keeps its own take, so the user hears nothing change. **Fix:** in that
    case the take line adds "the 3rd chorus keeps its own take 4", and Hear it jumps to the next appearance that
    follows the every-chorus take.
13. **Take numbers across the switch.** The seed excludes the appearance, so take 4 "this chorus only" and take 4
    "every chorus" are the same draw. "Highest taken + 1" is per address and does not say whether it counts both.
    Rolling Every can land on the number set aside here, and the row then reads "Take 4… every chorus: take 4, set
    aside". **Fix:** count the highest over the section's addresses of both scopes, so a number names one heard draw.
14. **Where Choices and Devices sit.**
    - The plan puts Devices inside Choices (six groups, Drums among them).
    - §4 has Devices as its own fold.
    - §11.3 gives a cell four groups (Rhythm, Feel, Style, Sound), drum tabs with Figure as its own, and puts devices
      on the section head.
    - The switch's governed list (§11.2) names "Values and Devices", not Choices.

    **Fix:** one list in §4, used by the plan, with Choices among the rows the switch governs.
15. **Turning a device on.** Chances are "on or off, replacing the song's gate as well". But "only drawn options are
    listed", so a device whose song gate is shut may not be drawn in the section, and then has no row to turn on.
    **Fix:** say whether a closed song gate still lists the section's row (it should, "off, chosen by the song").
16. **Orphans after reopening.** On a reopened link, Not applied rows are grouped "From the link, not used", which
    misnames a dropped appearance's edits: they are not failures of the link. **Fix:** keep the reason grouping ("its
    appearance was dropped") above the link grouping.
17. **The form across builds.** `Order` is base indices. After an update the base form may have another length or
    order, so the indices can point at other sections or fall out of range, and F7 warns only that takes may differ.
    (Part of M4's fix.)
18. **"A set value beats a take at the same scope"** (plan §1) implies a this-chorus take might beat an every-chorus
    set. A set replaces the draw whatever its seed, and §11.3 says the set wins. **Fix:** "A set value wins over any
    take on its decision", and the row shows it.
19. **"More energetic than the others" is not kept.** The last chorus's +1 is an offset from the song's energy. A later
    "every chorus +1" is set aside there, so all choruses then play 7. The row says so, but the user's intent is lost.
    Acceptable under the layering rule (owner Q2), but the message should name it: "the 3rd chorus keeps its own
    energy".
20. **Play again's variation is not said.** A repeat is a new appearance with its own draws (plan Q5, still open), and
    a user expecting a copy hears differences. **Fix:** the message says "Played the chorus again (its own small
    variations)", or wait for Q5.
21. **Two near-identical actions on the Form row.** Restore the song's form and Remove (= Let the form change) differ
    only in whether form kept stays. **Fix:** show Remove only when form kept was added by the page for a length
    target, with the words "Let the form change".
22. **The switch's default and memory.** A click on one cell outlines all three choruses (Every is the default). The
    outline shows it, but "remembers its state per selection" does not say whether the selection is Melody × Chorus or
    one appearance's cell. If it is the former, clicking the 1st chorus after editing "this" (the 3rd) makes "this" the
    1st. **Fix:** remember per (section, part), and say that "this" is always the clicked appearance, named in the
    switch.

## Nitpicks

1. §11.3's drum tabs "Kick, Snare, Hi-hat, Toms" are not the genre's labels: "Ground (kick)", "Backbeat (snare)",
   "Time (hi-hat)", "Colour (toms)" (`GenreRhythm.LabelOf`). The plan says the labels are the genre's. "Colour" as a
   drum role also clashes with the chord "Colour" choice.
2. Wrong references: §11.1 "The tail and the intro are not draggable (§2)", and §11.2 "Rows of the shape (§4)".
3. A dropped appearance's own edits cannot be moved to another appearance; Remove and Restore are the only ways out.
   This is a convenience for later.
4. The annex's opening line still says "for plan v6" and "resolves c3-user", while its §11 resolves the owner's
   answers. Name the r5 files there too.
