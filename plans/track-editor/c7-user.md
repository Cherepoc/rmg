# c7: the user's read of plan v7 and interaction.md

Lens: a member of the public on a first visit, and a returning musician. Read: `plan.md` (v7), `interaction.md`,
`01-facts-page.md`, README, and `P/app.js` where the annex leans on today's page (sharing, So far, autoplay).
Walked: every flow F1-F8 and every try-out row of §10, plus the tasks set for this round. Grades: blocker (a core task
cannot be done or misleads badly), major (painful or confusing in a core task; would fail the try-out), minor,
nitpick.

**Counts: 0 blockers, 10 majors, 22 minors, 7 nitpicks.**

Blockers: none found. Each task can be done by some path the annex specifies. The majors are places where that path
misleads, cannot be found, or is left unspecified.

## Majors

**M1. The lane's selection outline contradicts the form actions** (2a: drop the second verse). §3 says the outline
marks "every appearance the next edit reaches", and the default is Every chorus. A mouse click on the 2nd chorus
therefore outlines all three choruses, and a mouse user gets no focus ring (`:focus-visible`). The inspector then says
"[Drop]", and the picture says that drops every chorus. Drop, the moves and Play again act on one block, but nothing
visible marks which block that is.
*Fix:* on the lane, form actions get a channel of their own for "the block these buttons act on" (a raised or filled
block, or a caret under it), separate from the reach outline. Alternatively, the lane outlines only the clicked block
while the grid's columns show the reach. Add the channel to §3 and to the page test "the outline at each setting".

**M2. "Play again" reads as playback** (2a: play the chorus again). To the public, "Play again" next to the header's
Play, Hear it and Loop means "let me hear it again", not "add another chorus to the song". Its key P sits beside Space
(Play/Pause), and a user who presses P to play gets a new section in the form. The try-out's own wording carries the
same ambiguity.
*Fix:* name it for what it does to the song, e.g. **Repeat in the song** or **Add another chorus after this**
(the role named), and choose a key that does not suggest play, or keep P only if the label makes it unambiguous. Update
§2, F8, the "How this works" lines, the plan's "One name per control" and the try-out row.

**M3. Names by current place drift and collide** (2a: drop, move, play again, put the verse back). §2 names an
appearance by its current place in the lane ("Verse, the 2nd of 2 here") and a ghost by its place in the song's form
("the 2nd verse (dropped)"). After the drop, the page holds two different "2nd verse"s at once. Every later form
change also renames the appearances after it, so the Changes lines ("dropped the 2nd verse", "played the chorus
again") and Not applied rows no longer match the lane's labels. "Played the chorus again" does not even say which
chorus.
*Fix:* name things by their identity in the song as made, everywhere text persists (Changes lines, Not applied,
ghosts, messages): "the 2nd verse", "a repeat of the 1st chorus". Show the current place only in live labels, as
"(now 3rd)". Each Changes line names its source: "repeated the 1st chorus after the bridge".

**M4. One move is several changes** (2a: move the bridge before the last chorus, then take out the move alone).
Shift+← moves "one place", and each press is a change with its own Changes line. Moving the bridge two places by keyboard
therefore leaves "moved the bridge earlier ✕ · moved the bridge earlier ✕". Taking out "the move" needs every ✕, and
taking out one of them leaves a half-move. A drag that crosses several places gives one line, "moved the bridge
earlier", which does not say where the bridge went. §2 also does not say whether a ghost counts as a "place" (minor
m5).
*Fix:* a move is stored as its result. A later move of the same identity replaces its earlier move's line, so that
there is one line per moved appearance, and the line names the destination ("moved the bridge before the last
chorus"). Each press stays one undo step.

**M5. Delete means opposite things for one selection** (2a/2b: remove a section's take; the owner's "roll the chorus"
then remove it). A section selected from its lane block and the same section selected from its column head show the
same inspector. In the lane, R, [ ] and K act on the section (§8: "as in the grid, for the section"), so the lane
invites take work. Delete there, however, **drops the appearance**, while Delete on the column head **removes the
take**. A musician who rolled the chorus from the lane and presses Delete to undo the roll loses a chorus from the
form instead.
*Fix:* either do not bind the take keys on the lane (↓ goes to the column head, where they work), or show the key on
each action in the inspector ("Drop · Delete" beside the block's actions, "Remove · Delete in the grid" on the take
line). In addition, a Drop of a block whose section has edits of its own gets a message: "Dropped the 2nd chorus. Its
take stays for the other choruses. [Undo]".

**M6. "Restore" does not restore, and an empty Changes is not specified** (2a: restore). "Restore the song's form"
keeps Form kept where the song has a length target, even in 2a, where no section edit needs it. After Restore the
user still sees Changes (1), the ✎, `seed ✎`, disabled ratings and an `&edits=` link, all for a song that plays the
same notes as the original. Nowhere does the annex say what happens when the last edit is gone. Is the song then
unedited again, with its ✎ entry, its rating and its link back to plain?
*Fix:* Form kept stays only while a section edit needs it, so that Restore on a 2a song leaves no rows. State the rule:
when Changes holds no rows, the song is the unedited one (plain name, ratings back, plain link), and its ✎ entry in So
far stays as it was saved.

**M7. The first take's message is replaced by Form kept** (2b: reroll the verse's drums "and say what else changed").
F5.1 says the first section edit of a song with a length target adds Form kept "with the message 'Form kept while you
edit sections…'". §9 allows one message at a time, so the take's own message, "Drums in every verse: take 1. 1 other
cell changed: … [Undo] [Hear it]", is lost on exactly the first take a first-time user makes. In its place comes jargon
about form and length the user never touched, and Changes shows (2) for one edit.
*Fix:* append to the take's message instead of replacing it: "… [Undo] [Hear it] · The song's length now follows its
sections. [Let it change]". The Form kept row is not counted in Changes (n) while it is only the page's own addition.

**M8. No way to play from a section in the map** (1a try-out: "Find the second chorus and play from it"). 1a lists
"playhead, seek", but the annex gives no gesture for seeking in the map. A click on a block or cell selects it (§8)
and "playback never jumps to the target unasked" (§9). Hear it only arrives in 2a, and Space is Play/Pause from where
the song is. The try-out has no specified path; the user is left with the song panel's seek bar, whose section marks
are only hover titles.
*Fix:* specify it once for 1a onwards. Either a click on the lane or overview *background* or the time ruler seeks,
with a click on a block selecting it, or double-click or Enter on a block plays from it. Add the action to §2 and §8
and give it a page test.

**M9. "For good" in So far is false** (2a: leave with Next and come Back; a returning musician next week). §5 says the
✎ entry in So far is kept "for good". So far holds `SONGS_KEPT = 50` (`P/app.js:1329`, `:1395`), and autoplay or Next
adds an entry per song. After 50 songs the edited song is silently evicted, and with it every edit the user did not
copy as a link.
*Fix:* ✎ entries are pinned and do not count against the 50, or are evicted only after a warning. Otherwise drop "for
good" from the annex and the page, and say "until 50 newer songs push it out".

**M10. Two controls for "arpeggiate"** (RF try-out: "make the verse's guitar arpeggiate"). §4 Choices lists Figure first
("arpeggiated" is one of its kinds, plan question 4) and also an **arpeggio** row in the same Rhythm group (plan RF:
"rhythm (and busyness, figure, arpeggio)"). The user can set either. Nothing says which one makes the part
arpeggiate, how the two combine, or what the other row shows when one is set: "off, chosen by the song" next to Figure
"arpeggiated" reads as a contradiction.
*Fix:* one row per musical idea, as a user hears it. If the arpeggio row is a refinement (its pattern or direction),
it shows only under an arpeggiated figure and its label says so ("Arpeggio pattern"). The same rule applies to any
dependent row: it says what it depends on, or is hidden.

## The tasks, walked

**Drop the second verse; move the bridge; play the chorus again; undo only the move; put the verse back; restore**
(2a). The finding paths are fine: the ⋯, the inspector's buttons with their keys in their titles, "How this works",
and the Changes Form row with a ✕ per change. Problems: M1-M6 above, and m5-m6 below. The drag-off-the-lane Drop
appears only in F8 (m21).

**Reroll the verse's drums** (2b). F1 is clear, and the die and "How this works" make it findable. Problems: M7, m1,
m16.

**The chorus's bass in steady eighths, its drums busier, the verse's guitar arpeggiated** (RF, every appearance). Bass:
Bass × Chorus → This → Choices (folded) → Figure. This works, but only after unfolding a heading named "Choices" (m9).
Drums: All drums → "Drums: simpler ↔ busier", which is good. Guitar: the row heads show "Chords · clean guitar", which
is good, but M10. Undoing one of these by Delete on the cell: m3. The cell carrying a take and a set: m2.

**Only the last chorus another melody, then every chorus's drums; drop that chorus and put it back** (2f). These
work as F8.5 and the switch describe. Problems: m4, m19, and M3, whose ghost naming matters here.

**Share, reopen on a phone, reopen after a deploy** (2a, 2e). Problems: m12, m13, m22, and the F7 wording in m9.

## Minors

- **m1. F1 step 6 lists the wrong undo order.** Each [ is one change (§2), so from take 4 Undo steps 1, 2, 3, 2,
  1, Original, not "4, 1, 3…". *Fix:* correct the sequence, since a test will be written from it.
- **m2. A cell with a take and a set has two states.** §1 says "exactly one state holds", but its own note says "Set by
  you · your take 2 plays the rest". Which badge does the cell show, `⚄2` or `●`? The same question arises for a
  hollow-badged cell with a set of its own. *Fix:* say that a cell shows both badges in a fixed order, or one badge for
  "has your edits" with the detail in the row.
- **m3. Delete on a cell with several own edits** (a take, a Figure set, a busier composite) "removes the selection's
  own edit", in the singular. *Fix:* it removes all of them as one change, named in the message ("Removed 3 edits of
  bass in every chorus [Undo]"), or the most recent one, named. Choose one and say it.
- **m4. Section-wide rows at This**: the outline marks one appearance (This) while the edit reaches every chorus,
  which breaks §3's outline meaning. *Fix:* while such a row is focused, the outline shows every chorus.
- **m5. Ghost behaviour is unspecified**: Delete on a ghost; the ⋯ on a ghost for touch; Put back in the <760 parts
  list (there is no inspector); whether Move earlier or later counts a ghost as a place. Moving past a ghost changes
  nothing heard, but decides whether Put back lands before or after the moved block. *Fix:* ghosts are skipped by
  moves; Delete on a ghost is Put back, or nothing (say which); the ghost's ⋯ offers Put back.
- **m6. The intro's form actions, and Hear it after a Drop.** Can the intro be dropped or played again? §1 says only
  that it cannot be moved. After "Dropped the 2nd verse … [Hear it]", the target is gone, so what does Hear it play?
  *Fix:* say both. For example, Hear it after a drop plays from a bar before the join.
- **m7. Where "How this works" is shown.** "On top of the corner" shows it only while the corner is selected, and
  what is selected when the map opens is not specified. Its 2a line says "Drag a section", but blocks do not drag on
  touch. *Fix:* the map opens with the corner selected, and the line reads "use its ⋯" under `pointer: coarse`.
- **m8. The Map & edit button's place is unspecified.** D2 places the region but not the button that opens it. The
  plan says the form controls are "visible on a selected block"; the annex puts them in the inspector and behind the
  ⋯. *Fix:* name the button's place in the song panel, and make the plan's sentence match the annex.
- **m9. Words the public does not use:** "form", "form kept", "form yours", "Form: yours, V C V C C B C" (letters
  that are unreadable and ambiguous for pre-chorus or intro); "passes" and "its own draws" (F2's Keep the original
  row); "chords drawn as before; the style was rolled"; "build" in F7; "Takes may play differently" said to a link's
  recipient who has never rolled anything; "cells" in messages; the inspector tab "This", which collides with the
  switch's "This chorus"; "Choices" as a folded heading. *Fix:* "the order of sections" or "song layout"; written-out
  names ("Verse, Chorus, Verse…"); "made with an earlier version of RMG; parts you rerolled will sound different"; a
  tab named "Selected"; "How it plays" for Choices.
- **m10. Ctrl+Z is refused where the user just changed something.** Ctrl+Z is excluded in every `input` and `select`,
  which includes the Choices sliders and selects. Range and select inputs have no native undo, so Ctrl+Z after moving a
  slider does nothing. Composition and Parts changes count in Undo (§2), but Ctrl+Z works only in the map, and Undo
  sits in the map header, which is out of reach while the map is closed. *Fix:* exclude only text-entry fields, and let
  Ctrl+Z work anywhere on the page for an edited song. The same applies to Delete and Backspace on inspector rows.
- **m11. Undo of a panel change.** Snapshots hold `madeWith` but not the settings for every song, so undoing a
  Composition change brings the song back while the panel still shows the new value. *Fix:* the snapshot includes the
  panel's settings, or the undo restores them too.
- **m12. F7 on phones and from So far.** The F7 line offers [Map & edit] below 760 px before 2e, where the map is
  hidden. A ✎ entry opened from So far after a deploy (it "stores the fingerprint it was made on") gets no specified
  notice. *Fix:* leave out the button where the map is hidden, and give the same notice for a So far entry.
- **m13. Share.** It is not said whether the two-way menu of F6 replaces today's one-press share for every song or
  only for edited ones. On a phone it adds a step before the share sheet. "Link, until RMG's songs change" suggests the
  link stops working, but it still opens and only takes redraw. `edits=` carries `base`, the whole drawn structure,
  so the link's length is unknown and may break in chat apps. *Fix:* the menu only for edited songs; "Link (may
  change after RMG updates)"; measure and cap the link's length in 2a.
- **m14. Keyboard layouts.** [ and ] need AltGr on German, French and other layouts, so a handler that ignores
  Ctrl+Alt never sees them. *Fix:* read `event.key`, accept AltGr, and add a page test on a non-US layout, or add
  alternatives (‹ › buttons exist; also bind , and .).
- **m15. Disabled Like and Dislike explain themselves only by `title`**, which touch never shows and which some
  browsers do not show on disabled buttons. *Fix:* use `aria-describedby` and a visible one-line note on first press,
  or keep them enabled and say so in `#status`.
- **m16. "Everything" in a cell's die menu** rolls the whole section, while the outline shows only the part's cells.
  *Fix:* name it "Everything in every verse" and, while the menu item is hovered or focused, outline the column.
- **m17. Moving a block past a ghost, and drag-off** (from F8). Releasing a drag slightly outside the lane drops the
  block. *Fix:* show a drop-zone hint while dragging, and make the result clear ("Dropped…" with Undo, which exists).
- **m18. 760-1039 px before 2c**: the inspector sits below the detail view, so in RF a tablet or narrow-laptop user
  taps a cell and its Choices are a screen away. *Fix:* scroll the inspector's first row into view on selection, or
  bring the sheet forward into RF.
- **m19. The switch remembered per (section, part)** carries "This" to whichever appearance is clicked next. A user
  who rolled the last chorus's melody alone and then clicks the 1st chorus's melody rolls that one alone. *Fix:*
  remember Every or This, but announce "This chorus only" in the message for every one-appearance edit.
- **m20. No way back to plain from a parts list on phones** (2e on): Changes rows of RF sets "select their target",
  but Choices are not offered below 760 px, so a tap goes nowhere useful. *Fix:* on phones a Changes row offers only
  its ✕ and Hear it.
- **m21. Drag-off-to-drop is specified only in F8** (not in §2, §3 or "How this works"). *Fix:* add it to §2 or drop
  the gesture.
- **m22. Reopening on a phone before 2e** shows `seed ✎` with no way to see or remove the edits. *Fix:* acceptable, but
  `#status` should say "Edited song: open it on a wider screen to see its changes".


## Nitpicks

- **n1.** "Back" (§5) collides with the browser's Back, which §5 says loses the undo stack. *Fix:* "Back to your
  edited song".
- **n2.** Alt-drag for Play again moves windows on several Linux desktops (KDE, XFCE) and is not found except in F8.
- **n3.** A column head names one appearance but has no form actions (§4: "from a lane block only").
- **n4.** Ctrl+Y as Redo on Windows is not bound.
- **n5.** "Chorus, the 2nd of 3 here": "here" reads oddly. Use "Chorus 2 of 3".
- **n6.** Plan question 2 is still listed as open, though plan §6 and owner answer 6 treat it as answered.
- **n7.** Enter on a non-ghost lane block does nothing; it could go to the inspector's first row, as I does.
