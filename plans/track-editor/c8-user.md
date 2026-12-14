# Critique 8: the user's lens (plan v8, interaction.md)

Read: `plan.md` v8, `interaction.md`, `01-facts-page.md`, the README's page section, and `P/app.js` around So far,
Previous/Next and Share. The walk takes each phase's try-out from §10 and the extra tasks, as a first-time member of the
public and as a returning musician.

| Grade | Count |
|---|---|
| Blocker | 0 |
| Major | 7 |
| Minor | 21 |
| Nitpick | 13 |

No blockers found: every task can be done with what the annex specifies. The majors are places where the page shows or
says something other than what happens.

## The walk, briefly

- **1a.** "Find the second chorus and play from it" works: double-click or Shift+Space, the accessible name "the 2nd
  chorus". Parts in the bridge and the verse's chords can be read. Minors 16 and nitpick 13.
- **1b.** Loop, the detail view and the bass export work as written.
- **2a.** Drop the 2nd verse: major 1, the outline lies. Move the bridge: works, with minors 11 and 12. Add another
  chorus: major 3, it has three names and one of them clashes. Undo only the move: the move line's ✕ works. Put the
  verse back: works. Restore: works, with minor 2 from 2b on. Share and reopen: minor 6 and minor 7. Leave with Next
  and come back: major 4.
- **2b.** Reroll the verse's drums and say what else changed: works well (F3, the top-edge bars, up to 3 places
  named). Go back a take: works. Roll the chorus and keep its melody: major 5.
- **RF.** Steady eighths on the chorus's bass, busier chorus drums, an arpeggiating verse guitar: all reachable
  (How it plays, Figure, the All drums slider, the row heads' instruments). Minor 14.
- **2f.** Another melody for the last chorus only, every chorus's drums rolled, the last chorus keeping its melody,
  and dropping and putting back that chorus with its own edit: all work through §4's switch, the boxed badge and Not
  applied. Minors 13 and 18.
- **Phone, after a deploy.** Reopening on a phone works before 2e (§5's notice) and from 2e (the parts list), with
  minor 10. Reopening after a deploy: majors 6 and 7.
- **Throughout.** Major 2: a clicked cell is not marked.

## Major

**M1. In 2a, the lane's outline shows every verse while Drop removes one.** Task: drop the second verse.
- What happens: F8.1 says "Select the 2nd verse on the lane: it is raised, and every verse is outlined. Press Delete."
  §3 defines the outline as "every appearance the next edit reaches".
- In 2a the only edits are the order actions, and every one of them acts on the raised block alone. The outline
  therefore says Delete will drop every verse.
- A first-time user hesitates or undoes; a careful one never presses Delete. This is the first try-out of 2a.
- **Fix.** While focus or the pointer is on the lane, the outline is the raised block alone, since the lane's next
  edit is an order action. It shows the section's appearances only while a take or set control (grid, inspector, die
  menu) is focused or hovered. Before 2b the lane draws no section-wide outline at all. Add a page test: on the lane,
  the outline is one block.

**M2. A cell clicked with the mouse has no mark.** Tasks: any cell task from 1a on ("Play from here", "the 3rd chorus
keeps its own take 4", Hear it).
- What happens: §3 gives the raised block (lane only), the focus ring (`:focus-visible`, so keyboard only) and the
  outline (every appearance at Every).
- A mouse click on Drums × the 2nd verse therefore shows every verse's drums outlined, and nothing marks the 2nd.
- ▶ Play from here "plays from the start of the selected appearance", which the user cannot see. §4's "the 3rd chorus
  keeps its own take 4" depends on the clicked appearance too.
- The plan says "the selected block is marked apart from the outline", but nothing marks a selected cell.
- **Fix.** Give the selected cell the same mark the raised block has: filled, or a caret under the column. Add it to
  §3's table as "the selected appearance: the one Play from here and This use". The breadcrumbs name it at Every too:
  "Drums in every verse (from the 2nd)".

**M3. "Repeat" names two different things, and Add another has three names.** Task: add another chorus, then use
the last block's row.
- The same action is "Add another chorus" (the button), "Repeated the 1st chorus" (the message), "repeated the 1st
  chorus" (Changes), "the 1st chorus's repeat" (its name) and "again" (its block label).
- Meanwhile "The last chorus repeats" is the tail, another device, offered on the last block's Selected tab.
- A user who adds another chorus at the end then sees "The last chorus repeats" on it. They cannot tell whether
  switching it off removes their added chorus.
- **Fix.** Use one word for the action and its result, "another": "Added another chorus after the 1st", "the 1st
  chorus's other", or "the added chorus (after the 1st)", and in Changes "added another 1st chorus ✕". Rename the tail
  row to what it is: "The song ends by repeating its last chorus" or "Repeat the last lines at the end". Add the words
  to §2's list of words used everywhere.

**M4. Where a ✎ entry sits in So far, and what Previous and Next walk, is not specified.** Task (2a try-out): leave
with Next and come back.
- Previous and Next walk the list's DOM siblings of the `aria-current` entry (`P/app.js` `previousSong`/`nextSong`).
- §5 says the first edit adds a ✎ entry "and leaves the original entry in place", and that ✎ entries are pinned. It
  does not say whether the ✎ entry goes above the original, to the top or into a pinned group, or which entry is
  current while editing.
- If Previous after Next lands on the unedited original, the user hears the song without their edits, sees an empty
  Changes, and concludes the edits are lost. The "Back to your edited song" button is the only sure way back, and it
  sits in `#status`, which the map's scroll has taken off screen (minor 17).
- **Fix.** Specify that the ✎ entry replaces the original's place while it is current: it sits directly above the
  original and becomes `aria-current`, so Previous from the next song reaches it. "Pinned" means kept past 50, not
  moved. Add a page test: edit, Next, Previous lands on the ✎ entry with its edits.

**M5. "Roll the chorus, keep its melody" (2b try-out) does not keep the melody as heard.**
- In 2b the section take's Everything redraws the chorus's chords.
- Keep the original keeps the melody's own draws, which then follow the new chords, so its notes change. The row says
  so ("It still follows what the chorus shares: its chords…").
- The way out, Keep the chords too, arrives in 2e, and only "where it can" until 3b. Yet §1's Kept original row
  already shows "[Keep the chords too]", although that control is 2e.
- The owner's try-out, and any musician, will hear a different melody after pressing K. The page's own word
  "Original, kept: plays as the song made it" then reads as false.
- **Fix.**
  - Reword the 2b try-out to what 2b can do, for example "Roll the chorus's drums and bass, keep the rest".
  - Reword the row in 2b to "Original, kept: its own line, over the chorus's new chords".
  - Mark §1's [Keep the chords too] as 2e.
  - Or bring the section's Chord changes concern forward so that K under a section take can offer keeping the chords
    in 2b.

**M6. A deploy during an editing session is not handled.** Task: reopen after a deploy. The same thing happens
without reopening, mid-session, on the test site, where deploys are frequent.
- An open tab keeps the old bundle. The next remake comes back from the new server, whose `X-Song-Version`, or edited
  fingerprint, may differ.
- Every cell then plays differently, and the message attributes it to the last edit: "Drums in every verse: take 2.
  n other places changed…" with n large. "Plays differently since your other edits" lights up everywhere, compared
  against a pinned unedited answer from the old version.
- Undo does not bring the old song back either.
- F7 covers only a link or a So far entry opened after an update.
- **Fix.** When a remake's version or fingerprint differs from the pinned answer, re-fetch the unedited song, show
  F7's line ("RMG was updated while you edited: the song may sound different. Your changes are kept."), and do not
  count the difference as the edit's reach. Add a page test that answers a remake with another `X-Song-Version`.

**M7. F6's and F7's messages misstate what an update changes.** Tasks: share, then reopen after a deploy.
- F6 says "Parts you rerolled may sound different after RMG updates", and F7 says "Parts rerolled there may sound
  different".
- When the songs' fingerprint bumps `VERSION`, which happens on any commit that changes songs, the seed makes a
  different song (README: "after an update an old link can play a different song"). Every part then sounds different,
  not only the rerolled ones. Only set values and the order survive.
- In 2a there are no takes, so for an order-only song "parts you rerolled" names nothing.
- A recipient who hears a different song while being told only the rerolled parts changed is misled.
- **Fix.**
  - F6, from 2a: "After RMG updates, this link may play a different-sounding song; your changes to the order are kept.
    The .mid keeps it as you hear it." From 2b, add "and parts you took again (takes) change most".
  - F7: separate a songs-version change ("made with an earlier RMG: the song itself may sound different") from an
    edited-only fingerprint change, where the takes are what changed.

## Minor

1. **"Drop" next to dragging** (2a). "Drag a section to move it… Delete drops it" uses *drop* for both the end of a
   drag and taking the section out. Fix: name the action **Skip** ("Skip the 2nd verse", "(skipped)",
   "Put back"). "Leave out" is taken by parts in 3a.
2. **Restore from 2b with section edits.** §6 says "Restore makes it [`songForm`] null". From 2b, a song with a length
   target and section edits needs sections kept, so Restore would also let the sections re-lay, a change the user did
   not ask for. Fix: from 2b, Restore leaves sections kept (`changes` empty) while a section edit needs it, and F8.5
   says so.
3. **Let the sections change discards the user's order.** It is offered casually, in the tempo row's help, F5's
   messages and the Order row. One press removes the drops, moves and repeats ("with your order"), with only Undo to
   recover. Fix: where the song has your order, the button reads "Let the sections change (your order goes)", and the
   message names the order changes removed.
4. **Dropping the last block.** An empty `Order` is a 400. Nothing disables Drop on the last block that plays, or on
   the last non-intro block. A user holding Delete reaches it. Fix: Drop disabled with a reason ("A song needs one
   section") on the last playing block other than the intro; a page test.
5. **Resuming after dropping the block being heard.** §9.2 resumes "at the same role's nearest appearance", which can
   be an earlier verse. The listener expects to hear the join. Fix: after a Drop of the playing appearance, resume
   from the bar before the join (as Hear it does).
6. **Share's confirmation has no place.** Today's confirmation is a transient button label (`shareLabel`), an icon
   on phones, or the share sheet. F6's sentence fits none of these. Fix: say it in `#status` and on the map's message
   line. Use the page's word *take*, not "rerolled" (§2's words).
7. **Opening an edited link of the same version.** Above 760 px, the recipient gets only `seed ✎` and "Map & edit ✎",
   with nothing saying what ✎ means. Nor is it said whether the opened link adds a pinned ✎ entry to their So far.
   Fix: one `#status` line, "An edited song: 4 changes. [Map & edit]", and the link's song added as a ✎ entry.
8. **Keys by `event.key` on non-Latin layouts.** On Russian, Greek or Hebrew layouts, R, N, K, A, U, L, I and even
   Ctrl+Z give other characters, so none of them work for a public audience. Fix: letters by `event.code` when
   `event.key` is not a Latin letter; `[ ]` by `event.key` with AltGr, as written.
9. **Ctrl+Z "anywhere on the page".** This includes while the genre editor's modal is open, where it would undo the
   song behind it. It is also unclear whether a Composition change on an unedited song starts an undo stack, which
   would give every visitor a new global Ctrl+Z. Fix: not while a modal is open; the stack starts at the first map
   edit, or the annex says otherwise.
10. **What phones can do is said two ways.** Plan Q7 says the phones list "does not edit the form or values". Annex
    §10 gives it "the ⋯ on its lane", which §7's Touch paragraph defines with Move, Add another and Drop. Its Changes
    sheet's ✕ also edits the order. Its header has Undo but no Redo. Fix: pick one: the phones lane ⋯ offers Play
    from here only, or the plan's Q7 says the order is editable. Add Redo to the header or leave it out on purpose.
11. **Ghosts and the grid.** It is not said whether a ghost has a grid column, where ↓ from a ghost goes, or where a
    ghost sits when a moved block is anchored next to it. A move is `before: id`, and moves skip ghosts, so Put back
    can place the verse on either side of the moved bridge. Fix: a ghost has a narrow empty column; ↓ from a ghost
    does nothing; a ghost sits after the block it followed in the song's order.
12. **Moving before the intro.** "Moves are disabled at the ends and on the intro" leaves open whether the first
    block after the intro can move earlier, past it, and whether a drag can land before the intro. Fix: the intro is
    a fixed end: Move earlier is disabled on the block after it, and no drop place lies before it.
13. **The switch remembered per (section, part) is a sticky mode.** After "only the last chorus's melody" (2f), the
    switch stays at This for the chorus's melody. A later R on the 1st chorus's melody then makes a one-appearance
    take there too. Fix: the switch returns to Every after each one-appearance edit, or the message says which mode
    stays ("still This chorus: press A for every chorus").
14. **"Speed" for a part's rhythm slider** ("Speed: a step faster") reads as tempo to the public, and tempo sits in
    the corner row beside it. Fix: the registry's label says "Notes: fewer ↔ more" or "Rhythm: slower ↔ quicker
    notes"; a check that no part row is called Speed or Tempo.
15. **Public words.**
    - The length chip "3:24 · sections kept" and the row "Sections kept · [Let the sections change]" do not say what
      is kept or why. F5's "The song's length now follows its sections" says it better and should be the chip's title.
    - "Energy: song's +1 (song chose +0)" is cryptic. Better: "Energy: 1 step above the song (the song chose
      level)".
16. **Touch and tablets before 2c.**
    - At 760-1039 px, "a selection scrolls its first row into view": every tap on a cell jumps the page down past the
      detail view, away from the map.
    - In 1a there is no inspector and no ⋯, so Play from here on a tablet is a double-tap, which mobile browsers
      take as zoom.
    - Fix: before 2c, scroll only when the inspector is off screen and the selection was made by keyboard; give 1a
      blocks a tap-to-select plus a ▶ in the map header ("Play from the selected").
17. **The map's scroll hides `#status` and So far.** On open, "the page scrolls the map's top to the viewport's top".
    `#status`-only lines (busy 429/503, a genre that could not be fetched, F7's line) and the new ✎ entry are then off
    screen. Fix: mirror every `#status` line in the map's message line while the map is open, not only map messages.
18. **A removed repeat's own edits** (2f). Taking out a repeat takes out the order changes naming it. Its own edits
    have no stated fate or reason. If a later Add another reuses its copy number, they attach to a new appearance the
    user never edited. Fix: they go under Not applied, "that added chorus was removed"; copy numbers are never reused
    within a song's edits.
19. **✎ entries can only go with Clear.** They are pinned past 50 and go "only with Clear", which empties the whole
    list. A live ✎ entry and its copies all read `seed ✎`. Fix: a per-entry remove on ✎ entries (✕ on hover and
    focus, in the entry's ⋯ on touch); copies show their time or "copy 2".
20. **Remove at a column head.** "All of its own edits at the switch's reach" at a section head could mean the
    section's own takes and sets, or also every cell edit in that section. Fix: say which, and name the count in the
    message ("Removed 2 edits of every chorus; the parts' own edits stay").
21. **The undo stack after D5.** The stack is "keyed by the entry", and D5 removes the live ✎ entry. After Restore,
    leaving and coming back, it is not said whether Undo can still bring the edits back. Fix: the stack moves to the
    original entry when the ✎ entry goes; Undo re-adds the ✎ entry.

## Nitpick

1. §4's Order example ("Intro, Verse, Chorus, Bridge, Chorus, Chorus" with "repeated the 1st chorus" and "now before
   the 3rd chorus") is not one consistent song: the repeat is missing from the list, and the bridge sits before the
   2nd chorus.
2. In F8.2, "Shift+← twice: now before the 2nd chorus" holds only for some forms. The 2a try-out "move the bridge
   before the last chorus" is where most bridges already are. Better: "move the bridge before the 2nd chorus".
3. The plan's 2b row says "Let the form change"; the annex says "Let the sections change".
4. Plan §7 calls All drums "a row on the page"; the annex makes it a tab.
5. ▾ means both the die's menu and the raised block's caret; the raised block could use an underline bar instead.
6. "How this works":
   - It is "three lines" but grows to six by 3a.
   - "Delete drops it" is false in the grid.
   - "Nothing here changes other songs" is false from 2e (Use for new songs too, Edit genres…).
   - When a phase adds a line, it is not said whether a dismissed panel comes back.
7. §10 row P says "if it comes before 2e", but the plan's P needs 2e.
8. On a Mac, Ctrl+Y becomes ⌘Y, which opens History in Chrome and Safari. Offer only ⇧⌘Z there.
9. "The song thins out some appearances": *appearances* is not a public word. Better: "the song leaves it out some
   times".
10. Changes (n): whether each order line counts, or the Order row counts once, is not said.
11. The `⚄n` badge comes "solid / hollow", but there is no solid die glyph. Say that it means the badge's fill.
12. F5.7 says sections kept "comes back only when every section edit is removed and a new one made", but Keep the
    sections brings it back at once. Add "by itself".
13. "Map" (1a-1b) tells a first-time visitor nothing. Give it a title: "See the song's sections and parts".
