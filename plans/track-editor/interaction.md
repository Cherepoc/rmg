# Track editor: the interaction (annex to plan.md, binding)

What the user sees, presses and hears. It is written for plan v9. It resolves `c3-user`, `c6-user`, `c7-user` and
`c8-user`, and the interaction findings of `c6-*`, `c7-*` and `c8-*` (`r7-annex.md`, `r8-annex.md`), with the designs
of `r5-form` §4, `r5-appearance` §5 and `r5-choices` §5 folded in. Where it differs from the plan, the plan follows it.
Each control is marked with the phase it arrives in (§10). `P/` = `Rmg.WebApi/Client/`.

Decisions this spec takes (the lead or the owner may overturn them):
- **D1. Song-level values changed in the map are this song's edits.** The Composition and Parts panels stay "for every
  song" (§6).
- **D2. The editor is the page's editing view** (the owner, 14 December 2026, replacing "Nothing moves"; see
  `full-window.md`). **Map & edit** sits in the song panel's name row, after Share, and opens the view: the map alone in
  the whole window, the song panel, So far and the other panels out of sight, the address the song's with `#edit`,
  which Back leaves. Its sticky header has ← Song, the song's name, Play, ▶ Play from here, Stop, the time, Undo,
  Redo, Loop and a message line that mirrors every `#status` line and every map message, with its buttons. `#status`
  stays the one live region. Nothing has to fit the window: the lanes scroll across, the page down.
- **D3. Edits apply by key on any form** (plan §4, §5). Takes and set values land on the same draws whether the order
  was edited by hand or re-laid by the song. Only an edit whose target is gone (its section, its appearance, or its
  bar pattern's letter) is Not applied, and it comes back when the target does. Whatever plays differently is shown as
  reach.
- **D4. What changed** shows the target and "n other places changed", with Undo. Named causes come later, each as a
  typed value in the view, and only for couplings the reach calibration shows to be common.
- **D5. No edits, no edited song.** When Changes holds no rows (`songValues` and `songEdits` empty, `songForm` null),
  the song is the unedited one: its plain name, Like and Dislike back, a link without `edits=`, and no live ✎ entry.
  Undo can still bring the edits back (§5).
- **D6. Names by identity.** Every text that stays (Changes, Not applied, ghosts, messages, the switch) names an
  appearance as the song made it; only live labels add where it plays now (§2).

## 1. States

### A cell (a part × an appearance) and a decision row

For takes, exactly one state holds at each address. A set is shown beside it. Both are computed from the page's edits
and the edits record the engine returns.

| State | When | Badge | Row text in the inspector |
|---|---|---|---|
| **The song's** | no edit addresses or covers it | none | nothing (a value's row its box unticked, its control showing what the song chose, muted; DAW, its value said before) |
| **Your take n** | a take of its own | `⚄n`, filled | "Take n" ‹ › · ⚄ · Remove |
| **From ‹broader›'s take n** | a broader take covers it (the deepest only) | `⚄n`, unfilled | "From the chorus's take 2" · [Keep the original] |
| **Kept original** | a take 0 here | `=` | Uncovered: "Original, kept: plays as the song made it" · Remove. Under a broader take: "Original, kept: its own part, over what the chorus shares (its chords, feel and energy)", and from 2e [Keep the chords too] |
| **Not applied** | its target is gone or unknown | none | only in Changes: "Not applied: ‹reason›" · Remove |
| **Overridden** (beside any of the above) | a value set here | `●`, named "overridden" | its box ticked, "Energy: +1, overridden" on its second line, "The song chose +0" in its (?)'s popover; unticking removes it (DAW; Remove before, and "(the song chose +0)" on the line until C2c) |

- **Where badges sit.** At the cell's top right: the take's badge, then `●` if the cell has a set of its own. A bar
  pattern's badge sits at that bar's x position in the cell, and on every bar of its letter in the detail view's bar
  strip. A section's or part's own edit is badged on its column head or row head, and its cells carry the unfilled
  badge.
- **One appearance.** An edit for one appearance (2f) has its badge **boxed**, on that cell only, or on that
  appearance's column head. Where it takes the place of an every-appearance edit of the same kind, the cell shows only
  its boxed badge. The accessible name says "your take 4, the 3rd chorus only".

**Notes.** A note is never a state and never a badge. What the user must see is on the row's second line, the server's
notes of a set among them, which say where or why it is not heard as set ("the band plays on here: …"); what the page
explains of the value itself, an appearance's step by its place, which way a rhythm setting changes how it plays, is
in its (?)'s popover (DAW, C2c):
- **"Plays differently since your other edits":** the cell's notes differ from the unedited song's, and nothing
  addresses or covers it. The page compares bar hashes with the pinned unedited answer.
- **"Rests the 2nd time: the song leaves it out some times":** the section value says it plays, but this cell is
  empty.
- **"Follows the riff" / "Quotes the chorus":** the riff's twin and the hook intro. They have no dice and no values.
- **A set value and a take on one part:** a take picks the seeds the part draws from, and a set replaces one value
  after the draw, whichever seed drew it. The take row adds "your set values stay".
- **A section's energy or key set** replaces the section's offset from the song's value. Its place still adds: "the
  3rd chorus still rises +1 as the last", in the popover.
- **A section's tempo set** is the tempo of every appearance it reaches, whatever each would have drawn: "Tempo: 132,
  ×1.1 the song's, overridden", the popover saying "The song chose 120".
- **A value outside the genre's pool:** "not one of Rock's".
- **A set value a rule overrode:** one form at This and at Every (DAW): "· played otherwise: ‹what plays› (‹rule label›)"
  at This, a part's rhythm and feel's "Overridden · played otherwise: ‹what plays› (‹rule label›)" too, and "· played
  otherwise in the 1st verse: ‹what plays› (‹rule label›)" at Every. Among them: a key or tempo set
  on the section heard first ("played as the song's: it plays first"), a key of +7 ("played as −5"), a key set on a
  section that loops the first ("follows the section it loops"). The line stays; the row's (?) becomes **!**, its
  popover saying why first (DAW, C2c).
- **Deeper layers stray around a set.** Every set row's help, in its popover, ends with one line saying what may still
  vary under it, for example a feel: "a bar or a lead may still change it here and there".

### The song's values (the song bar and the corner)

| State | Chip shows | Row text |
|---|---|---|
| The song's | the value | nothing, its box unticked (DAW; the value alone before) |
| Your setting (Composition panel, every song) | the value | "Your setting for every song" on its second line, its box unticked; its popover "Your setting for every song: 120 bpm" |
| Overridden (this song, 2e) | `●` value, "overridden:" to a screen reader | its box ticked, "132 bpm, overridden" · Use for new songs too on its second line, "The song chose 120" (or "Your setting for every song: 120") in its popover; unticking removes it (DAW; Remove before) |
| Sections kept (2b) | the real length, "· sections kept", titled "The song's length follows its sections" | on length, experimental, the facets, genre, mood, tempo and meter: "sections kept: [Let the sections change]" |
| Your order (2a) | the real length, "· your order" | as sections kept where the song has a length target; else none |

### The section lane

- **A block** is one appearance, labelled by its role; one you added adds "another".
- **A ghost block** is a dropped appearance (2a): thin and unfilled, right after the appearance it followed in the
  song's order (first, if it was first). Its name is "the 2nd verse (dropped)". It offers **Put back** (Enter, its ⋯,
  its inspector), and nothing else: moves skip it, Delete on it does nothing. Its grid column is narrow and empty; ↓
  from it does nothing.
- **The intro and the tail** are brackets at the lane's ends, not blocks, and no order action reaches them. The
  bracket and its row are named by the intro's kind: **The count-in plays**, **The hook intro plays**; an intro of
  entries, laid over the first phrase, is drawn inside the first block, and its row is **The parts come in one by
  one**. A section whose role is Intro is an ordinary block, dropped and moved like any other. The generated intro
  is made from the first section or the quoted chorus and follows it by itself; the tail (the last chorus played
  twice, fades) sits inside the ending's bracket. A click on a bracket selects the nearest block, whose Selected tab
  has **The intro plays** or **The last chorus plays twice** (§2), and puts the cursor at the bracket's start; a
  double-click plays from it.
- **A click places** (DAW), as in a DAW's arrangement: a click on a block, a cell or a column head puts the cursor at
  its appearance's start, a bar's in the bar strip at the bar's own, as well as selecting it. Stopped or paused, the
  playhead goes with it, so Play starts from what was clicked; while the song plays, the cursor alone moves (its mark
  shows it), playback goes on, and Stop returns there. A row head, the corner, a ghost, the ⋯ button, a control inside
  a thing and the click that ends a block's drag do not place; nor does a key that selects (keys select, clicks place).
  Every start from a place sets the cursor too: Play from here, a double click, the ⋯ menu's Play from here, Changes'
  Hear it and the message line's Hear it; the loop's own restart does not.
- **Across a remake** the cursor goes where the playhead goes: a change's or an undo's song keeps it in the same
  appearance, at the same bar and the same place in that bar (a tempo changed there keeps it on its beat), at the bar
  before the join where its appearance was dropped; a song made again with other settings keeps its share of the song;
  another song starts it at 0. Stopped at the cursor, the playhead goes with it.

## 2. Words: one name per control

The plan and the page use only these names. The plan's *form kept* and *form edit* are, on the page, **sections kept**
and **your order**.

| The page says | Does | Key | From |
|---|---|---|---|
| **Map** / **Map & edit**, **Close map** | opens / closes the region ("Map", titled "See the song's sections and parts", in 1a-1b) | | 1a |
| **Play from here** | plays from the start of the selected appearance (§3) | double-click; Shift+Space; ▶ in the map header; ▶ on the Selected tab (1b) | 1a |
| **Loop** | loops the selected section | L | 1b |
| **Position** (the ruler) | the cursor, where Play starts and Stop returns: a click or a drag on the ruler puts it there, seeking (and playing on while playing), as the seek bar does; Stop returns to it, and a Stop already there goes to the start, the cursor with it. Its value said as "1:05, bar 33", changed when you move it, not as the song plays | ← → by bar, Home / End (the ruler) | DAW |
| **Zoom out** (−) / **Fit** / **Zoom in** (+) | the lanes' scale halved, fitted to the window, doubled, kept in this browser; − and + keep the cursor where it is in view, the view's middle otherwise. In the scroll row's head, under the lanes (DAW; in the header before) | − ; 0 ; = or + | DAW |
| **Lanes ▾** ("Lanes ▾ 14 change", named "Lanes, 14 change", described "Choose lanes") | in the ruler's head: how many of the song's value lanes change, and a list of every lane, **Choose lanes**: a filter, focused as it opens ("Filter lanes"), matching a lane's whole path by its words, each anywhere in it ("bass velocity" finds "Bass › Playing › Velocity"), a group or a kind with none left hidden; **Show all that change**, of the value lanes the filter shows, and **Hide all**, of every lane it shows; the song's lanes, then each part's under its name, each owner's **Values**, "changes 2 times" beside one that changes (as the song drew it, between each appearance that has a value and the one before that has one), then its **Playing**, each with the range it plays ("84–120 BPM", its one value where it never moves); each ticked where it is shown. A tick shows a lane, an untick hides it, kept in this browser (`rmg.map.lanes`, a playing lane's key `lane:tempo` or `lane:velocity:bass`: a key the server does not serve dropped, a choice not of its shape replaced by none and said once in the console). Unticked, a song shows the sections' key and mode (`SECTION_LANES`) and 10 value lanes (`lanes.js`, `DEFAULT_LANES`): one for each part that plays, the one that changes least often, at least once, or its instrument, then the song's that change least often, none that only repeats another's values, chosen as the song opens or its genre or a value of the whole song's changes, and every one you overrode, but not the energy nor who plays, which the Energy lane and the cells show; an edit of a section swaps none; and beside them the playing lanes with your points, those whose value entry you overrode, and a song's lane that takes points moving inside an appearance (a ritardando) | Enter or Space opens it; Escape in the filter with words clears them, the list staying open, and in an empty one or elsewhere closes it, focus back on Lanes ▾; Shift+Tab from its filter back to Lanes ▾, the list open, and Tab from Lanes ▾ into it; focus leaving the list for anywhere but Lanes ▾ closes it | DAW |
| **A part's lanes** ▾ / ▸ and ☰ ("Bass lanes"; "Song and section lanes" in the corner) | at the right of each row head and of the corner ("Song, sections"): ▾ folds that row's lanes away, ▸ brings them back, kept in this browser (`rmg.map.lanes.folded`), and with none chosen opens the list; ☰ opens the list of that row's own lanes, the same list as Lanes ▾'s cut to them. A lane ticked in either list unfolds its row | V folds and unfolds the focused row's lanes, Shift+V opens its list | 23 Dec 2026 |
| **Lanes grid** (the value lanes and the playing lanes) | in the grid itself, each part's lanes right under the part, the song's and the sections' under the column heads, an owner's value lanes before its playing lanes (in a region of their own under the grid until 23 December 2026); a column for the intro, one for each appearance of the order, and one for the ending, the song's tail in it, as its bracket on the Sections lane. **A value lane**: a decision the editor can change along the song (an instrument, a key, a mode, a device, who plays; not the chords' own, nor a rhythm setting, nor an entry a playing lane names as its value entry, the section's tempo and the levels, whose lanes are Tempo and Velocity), a segment an appearance, what plays there; its head the entry's words ("Instrument") or, where they do not name its own subject, its name ("Ground (kick)'s feel"). A segment named "Chords' instrument in the 2nd chorus: Clean, overridden" (or "played otherwise", "no value", "rests"), its words whole in its title; the intro's and the ending's blank ("Mode in the intro: no value"). On a part's instrument's, its points in an appearance (DAW E6b) are ticks, the instrument from there written after each, pressed and dragged as a playing lane's handles, a double click removing one, and a point at its start is the segment itself. **A playing lane** (DAW §5): what the engine plays along the song, as the server serves it and its words, a lane the page does not know drawn and labelled all the same: its played value a step line on its own scale, a lane that takes points the adjustment's axis through its middle (logarithmic where it multiplies), a velocity's notes as stems; nothing drawn where its part rests; 40 px tall, taller by a drag of its bottom edge, up to 200, kept in this browser; its head its label and its value at the playhead while playing, at the cursor otherwise, its description why it takes no points ("This song does not swing.", "Read-only: …"). Its cells named "Bass velocity in the 2nd chorus: 84–92 MIDI" (or "rests"), a bracket's by its bracket's words, "in the count-in", "in the hook intro", "in the ending" (DAW E3d). A click on a segment or a cell puts the cursor at its appearance's start (§1), at a playing lane's nearest beat, focus on it. A segment or cell focused or clicked is selected (D2): its appearance's cell for a part's lane, its column head for a song's, the block nearest the intro or the ending for theirs, at This, which the switch keeps for that selection alone, the block and the head keeping their own; for a value lane the inspector shows the key's row, its fold and its drum tab open, highlighted, and, where the inspector is docked, scrolled into its view by its own scroll, never the window's; below 1280 px selecting scrolls nothing, Enter scrolling the window to the row. Focus stays on the segment, and focusing the segment selected again keeps its selection, as the switch set at it | ↑ ↓ through parts and lanes in the order they are drawn, ← → between columns, Home / End to the intro and the ending; Enter, Escape, I, Delete, Shift+Delete; Shift+↑ / Shift+↓ a playing lane's height (§8) | DAW |
| **An amount dragged** | on the Energy lane, and on a value lane of an amount or a setting: a segment dragged up or down with the mouse sets it for that appearance, and dragged across, for each section it passes, at the level it passes it ("+0.7, 3 sections"), one change; 120 px its whole range, its level and value drawn as it goes, "+0.7, here only" where it could be set for every one, one change on release, going on where the song is made again under it. The Energy lane draws the energy as it plays, with the step its place in the song adds, a drag moving it by what it sets; each section's written on it; its title and the drag say the row's number, and a press that slips less than 8 px is a click; a click selects its row and sets nothing. By touch it scrolls | Escape during the drag drops it; the row's slider by keys | 23 Dec 2026 |
| **A value picked on its lane** | a click on a segment of a pool or a switch opens its values there, a menu named "Chords' instrument in the 2nd verse": its row's options, the one shown marked, one that cannot play there off with why, letters typed finding one; then **Remove the override**, where it has one, and **Go to its row**. A pick is one change, as its row's list makes it. A press on the segment again, Escape, Tab or focus leaving closes it; it stays open as the song is made again. The first section's key, mode and meter, the song's, have none | Enter on the segment; ↑ ↓ Home End; Escape | 24 Dec 2026 |
| **A value drawn over sections** | a segment of a pool or a switch dragged along its lane sets its value in every section it is dragged over, as far as it is, "Pad's instrument from the 2nd verse to the bridge: Violin, overridden.", one change; a section where the part rests passed over, one its row would not set left out and said why; one that has it already drawn over too, and where all have, "Mode: Major there already." At the edge in sight the lanes scroll on. By touch it scrolls | Escape during the drag drops it | 24 Dec 2026 |
| **A curve drawn** | a drag on a playing lane that takes points: its adjustment along the song, set as points in each section it passes (DAW §5), "Bass velocity from the 1st verse to the 1st chorus: drawn, 6 points.", one change | Escape during the drag drops it; Ctrl or Cmd for whole steps | 24 Dec 2026 |
| **A chord clicked** | on the Chords lane: its section's column head selected at This, the chord changes' row highlighted, and its progressions opened at the chord, as a value's are, the genre's first, then the others that fit the section, grouped as "Not one of IDM's" (24 December 2026, the owner), set in that section alone, **Your chords…** among them going to their field. The section is the one pressed in, a hook intro's the chorus it quotes; below 1280 px, as an energy pressed, nothing scrolls, by a press or by the arrows. Chords are set per section, not one by one | | 23 Dec 2026 |
| **Playing block** (Points, Points set here: ‹lane›, Glide, Add a point at the cursor) | at the inspector's top for a playing lane's cell selected (DAW §5): under its column head, **Points**, the lane's row, its box named "Points set here: Bass velocity", ticked where the appearance has its own points (This) or every appearance has points (Every), a tick copying the list in force there (every chorus's into the appearance's at This, the appearance's into every chorus's at Every) or adding a point at the appearance's start at none or ×1, an untick removing that list; its second line "3 points", "Every chorus: 2 points" under This, each followed by why any are not applied there ("Every verse: a point · not applied: the chords play no note in the 1st verse"), at Every "No points for every chorus" where it has none, "the points below are set for the 2nd chorus only" where the lines are the appearance's, and "set separately: the 3rd chorus"; its slider where no list plays there, a change adding a point at the start, ticked with it. Then a line per point, "Bar 3 (57), beat 1", the bar within the appearance and the song's, its place stepper (◂ ▸, "A beat earlier" / "A beat later", Shift a 16th, held in its appearance and between its neighbours), its slider, **Glide** and Remove; focusing a line selects its point. **Add a point at the cursor**, at the adjustment in force, selecting it and focusing its line, off where the cursor is elsewhere, its reason its title and description ("The cursor is not in the bridge"). Where a value entry sets the same thing, a link to its row, its label and what plays there in its words, "Tempo: … ↗", "Melody's level: … ↗", revealing it, never a copy. A bracket's block, the intro's or the ending's (DAW E3d), is its own list's, with no This and Every and no link, its words the bracket's: "Tempo in the count-in", "in the hook intro", "in the ending", its points on the ending's final chord alone. A lane that takes no points, and a bracket where the song plays none of its list, by the reason the view serves on the lane ("the song has no intro now", "the intro plays as the first section: its points are its", "the hook intro plays its chorus's tempo"), say why. A part's instrument's points' block (DAW E6b) is beside its Instrument row while its lane is selected, a select in place of each point's slider and Glide, "The section's own (Piano)" first; where a point starts the appearance, the row's box, its select, Delete and Same as before are that point's, its second line "Drawbar Organ, by a point at its start · hides Flute, set" | Delete / Backspace on a point's line remove it; on the row untick it; Escape back to the lane's cell | DAW |
| **Same as before (Clean)** | on the second line of the row a value lane's segment highlights, where the value the lane shows there differs from the nearest earlier appearance's that has one and Same as before would change it, naming that appearance's own value, its title what it writes ("Make it the 2nd verse's own: String Ensemble 1"): where the segment's own override is the change, removes it ("Mode in the 2nd chorus: override removed."); else overrides the segment's appearance to the earlier one's own value (its set, or what the song drew, never what a rule played; an amount at its nearest step, a tempo by its option), every appearance's where the entry is set for every appearance only ("Meter in every chorus: 3/4, overridden (it cannot differ between choruses)."). A value the row would not offer there is not written, the message saying why ("Meter in the 2nd verse: 3/4 is not set, as it plays in the song's meter: set it at the song."; "… is not set, as it cannot play here: ‹why›"; "… is none of the options, so it is not set."). Not offered, Shift+Delete saying why, where the earlier appearance plays otherwise than its own by a rule ("Chords' instrument in the bridge: the 2nd chorus plays Tremolo Strings by a rule; its own is String Ensemble 1."), and where the segment's own value is as before already, a rule playing it otherwise here ("… already as before; a rule plays it otherwise here."); with no earlier value, or none differing, "No change here". Values compared as the row's box writes them: a tempo by its option, an amount at its nearest step | Shift+Delete or Shift+Backspace on the segment | DAW |
| **Inspector width** (the handle) | where the inspector is docked (≥ 1280), a 6 px separator on its left edge sets its width: a drag, the width following the pointer, or a key; between 320 px and the window less 480 px, 360 px where none is set, kept in this browser (a stored width not a number replaced by 360 and said once in the console), clamped again as the window changes. Its value said as "360 pixels"; the lanes follow, and at Fit still fit | ← widens, → narrows, by 16 px (the inspector is on the right) | DAW |
| **Bass, whole song (.mid)** | the part export (§4) | | 1b |
| **Bass in this chorus (.mid)** | the part export over the cell's appearance alone (§4); none where the part rests | | 4 |
| **Move earlier** / **Move later** | in the block's ⋯ (DAW: no longer in Selected). Moves the block one place among the blocks that play, ghosts skipped. Each press is one change; Changes keeps one line per moved appearance, naming where it is now | Shift+← / Shift+→ (lane) | 2a |
| **Add another ‹role›** ("Add another chorus") | in the block's ⋯. A new appearance of the section, put right after the block, with its own small variations. It is named "another 1st chorus" (a second, "another 1st chorus (2)") | N (lane) | 2a |
| **Drop** | in the block's ⋯. Takes the appearance out of the song. Off on the only block left playing (`aria-disabled`, kept in the arrows' cycle, doing nothing), its title and description "Drop: a song needs one section", which Delete on that block says in the message line | Delete or Backspace (lane only) | 2a |
| **Another take of the chord changes** / **Another take of who plays** | in the block's ⋯, after Drop: rolls the section's concern at the block's address and its switch's reach, the block selected first. Its take's line shows in Selected once such a take exists | | DAW |
| **Put back** | returns a dropped appearance (removes that drop) | Enter (on a ghost) | 2a |
| **The intro plays** (named by its kind, §1) | on/off row on the first block, shown where the song has a generated intro or you turned it off. 2a offers only off | | 2a |
| **The last chorus plays twice** (the ending's role) | on/off row on the last block, shown where the song plays it twice or you turned it off. 2a offers only off | | 2a |
| **Restore the song's order** | removes every change to the order, the intro's and the last chorus's included. From 2b, sections kept stay while a section edit needs them | | 2a |
| **Let the sections change / Keep the sections** | removes / adds again sections kept (F5). Where you have an order of your own it reads "Let the sections change (your order goes)", and its message names the order's changes it removed, with Undo | | 2b |
| **Undo / Redo** | the last change, the song's whole snapshot (§6). Every note-changing change to this song counts: map, chips, panels, Remove | Ctrl+Z; Shift+Ctrl+Z or Ctrl+Y (on a Mac only ⇧⌘Z) | 2a |
| **Remove** | takes away edits, wherever offered: on a row its one edit, by unticking its box (DAW; a Remove button before); on a cell or row head, all of its own edits at the switch's reach; on a column head, the section's own edits only, the parts' own staying. One change, named: "Removed 2 edits of every chorus; the parts' own edits stay". On Changes rows it is ✕, named "Remove ‹row›" | Delete or Backspace (grid, inspector) | 2a |
| **Hear it** | plays the target's next appearance; after a Drop, from the bar before the join | | 2a |
| **Back to your edited song** | returns to the edited song just left (§5) | | 2a |
| **Save a copy in So far** | duplicates the current entry at once | | 2a |
| **Another take** (die ⚄) | rolls the selection. The number is the highest taken + 1, counted over the section's takes of that scope for every appearance and for each one, so a number names one draw (its seed leaves the appearance out). A press during a remake queues one more; further presses are absorbed | R (grid) | 2b |
| **Previous take / Next take** (‹ ›) | steps through the heard list: [From ‹broader› take n], Original, Take 1… Each step is one change | [ ] (grid) | 2b |
| **Original** | take 0. Where nothing broader covers the address it removes the take; under a covering take it is Keep the original | | 2b |
| **Keep the original** | writes take 0 under a covering take | K (grid) | 2b |
| **Hear unedited** | toggle: the song without this song's edits. Announces "Unedited" / "Edited". Any edit returns to the edited song first | U | 2c |
| **Keep the chords too** | writes the section's Chord changes take 0 beside a kept part | Shift+K (grid) | 2e |
| **Use for new songs too** | copies this song's value into the settings for every song | | 2e |
| **Let the song choose** | clears a setting for every song (panels, and Changes' folded group) | | 2e |
| **Every chorus \| This chorus (the 2nd)** (the switch) | which appearances the next edit reaches (§4) | A (grid) | 2f |
| **Use in every chorus** | moves an edit made for one appearance to the section, replacing the section's own | | 2f |
| **Leave out of this song** | a part plays in no section | | 3a |
| **‹label›** (an amount's slider: "Energy", "Key", "Bass' level", "Hat rolls") | the inspector's control of an amount, a section's energy and key and a device's setting (DAW; − and + a step either way before, "Less energy" and "More energy"): a slider stepped as its entry, its ends its title ("Less energy ↔ More energy"), beside it an output of one width saying the true value in short, its number and unit, never cut ("+0.4", "G (+2)", "E", "35%"), its words whole in its title and its `aria-valuetext` ("E, the song's key", "35% of free bars"), a drawn value off the steps included, the slider at its nearest step. It overrides on its change, a release or a key, one change each; the output follows it as it moves | ← → ↑ ↓ by a step, PageUp / PageDown, Home / End (the slider) | DAW |
| **About ‹label›** ("About energy"; (?)) / **‹label›: played otherwise** ("Tempo: played otherwise"; !) | every inspector row's fourth column, `aria-expanded`: opens a popover in the row's flow under its line, scrolled into view, one at a time, of the help and what may vary under it, what the song chose ("The song chose +0"; at the corner "Your setting for every song: 120 bpm" where your setting gave it) and the notes the page explains the value by ("the 3rd chorus still rises +1 as the last"); at the corner, that Override is for this song only and Composition for every song. ! in place of (?) where a rule plays the value otherwise, its popover saying why first, then the help. A press outside closes it; a remake closes it, focus kept on its (?) or ! (DAW, C2c; the help under the row and "(the song chose …)" on its line before) | Escape closes it, focus back on the (?) | DAW |
| **Override ‹name›** ("Override tempo", "Override bass") | the Composition and Parts panels' box, titled "Tick to set it yourself; untick to let the song choose it": ticked, the value shown is used for every song; unticked, the song chooses it (DAW; "Give the ‹name›" before). Every row of the inspector has one too, "Override ‹label›" ("Override energy"), titled the same: ticking overrides with the value shown, unticking removes the override, a change to its control ticks it; off while unticked only where no option names the value shown | Delete or Backspace on a ticked row (inspector) | DAW |

- **Keys.** Ctrl is ⌘ on a Mac. Backspace does whatever Delete does, everywhere. Letters (with or without Ctrl) are
  read by `event.code`, so they work on any layout, Cyrillic and Greek included. [ and ] are read by `event.key`, AltGr
  accepted, so they work on German and French layouts; where that key gives a letter, by `event.code`.
- **Gestures.** A block is moved by dragging it to a place between blocks; released off the lane, the drag is
  cancelled. Nothing is dropped or added by dragging.
- **A block's ⋯ names:** Play from here, Move earlier, Move later, Add another ‹role›, Drop, then Another take of the
  chord changes and Another take of who plays (DAW; until then the die's ▾ named "Everything in every verse", each
  part, Chord changes and Who plays, and is gone: a part's take is its own cell's ⚄). A part's take of a section a link
  holds shows at its cell and in Changes, with Remove. The Drums part is the drums' scope, fills included; the Chords
  part is the comping part; the solo part is the **Soloist**. Never All, Harmony, Arrangement or cell.
- **Override.** One word for a value set by you, where the page said "set by you" and "chosen by the song" before
  (DAW): a row not overridden says nothing of it, its box unticked; one overridden says "+1, overridden", its box
  ticked, what the song chose in its (?)'s popover ("(the song chose +0)" on the line until C2c); at This under every appearance's, its box unticked, "Every chorus: +1" (DAW; "overridden in every
  chorus" before); the `●` badge is named "overridden", as a cell's, a head's and a
  row head's names say it; the folded summaries count "Values (2 overridden)", "Facets (1 overridden)", "Effects and
  tricks (3 on, 1 overridden)"; an option's label names it alone. **Messages and Changes rows**, one pattern, target
  first: "Energy in every chorus: +1, overridden", "Chords' instrument in the bridge: Clean, overridden", "Bass' figure
  in the verse: a pulse in even 8ths, overridden" (a part's possessive as the server's labels write it), "Push in every
  chorus: changes on the beat, overridden", "Hi-hat's role in every chorus: colour, overridden" (a label that names its
  part or drum alone), "Meter in every chorus: 3/4, overridden (it cannot differ between choruses)", Use in every
  chorus's "Energy in every chorus: +1, from the 2nd chorus", and Remove's "Energy in every chorus: override removed",
  "Pad in this song: override removed". Who plays names its part: "Pad in every chorus: rests, overridden". **Takes:** no take
  says nothing; Original, kept (`=`) with Keep the chords too; "Take 3"; "From the chorus's take 2".
- **Names of appearances.** By identity, as the song made them: "the 2nd chorus". One you added is "another 1st
  chorus"; a dropped one adds "(dropped)". Live labels (a block's accessible name and title, the breadcrumbs) add the
  place where it differs: "the 2nd chorus (now 3rd)". A selection is "Pad in every verse" or "Pad in the 2nd verse".
- **Words used everywhere:** take, override and overridden, every chorus, sections kept, your order, another
  (an appearance you added), plays twice (the song's own ending), places (not cells) in messages. **Gone:** revert, ↩,
  "Undo this edit", "with it", register, given, form (on the page), Shape kept, "Keep a copy", "Hear the unedited
  song", "set aside", scope (for the switch), device, passes, draws and appearances (in public text), build, Play
  again, repeat and again (for an appearance you added), rerolled; Speed, Tempo, slower and faster on any part's row
  (they are the song's tempo); set by you, chosen by the song, "Give the ‹name›" (DAW).

## 3. Visual encoding: one meaning per channel

| Channel | Meaning, and only that |
|---|---|
| **Outline** (2 px, accent) | the reach: every appearance the next edit reaches. While focus or the pointer is on the lane, the next edit is an order action, so the outline is the selected block alone. The section's appearances are outlined while a take or set control (grid, inspector) is focused or hovered: every appearance at Every, or on a section-wide row |
| **Selected mark** (filled, a bar under it) | the selected appearance: the block, or the cell and its column head. Play from here, This and the order actions act on it. A click that selects it also puts the cursor at its start (§1), which the ruler's marks show, not this mark |
| **Focus ring** (`:focus-visible`, offset dashes) | keyboard focus, on one cell or block |
| **Glyph** in the cell | its notes; empty means it rests |
| **Dimmed glyph** | muted, for listening only. Tooltip: "for listening only; not in the link or downloads" |
| **Hatch** | being remade |
| **Top-edge bar** | changed by the last change; it clears at the next (a hover or the message line says which) |
| **Badge** `⚄n` filled / `⚄n` unfilled / `=` / `●`; **boxed** | your take / from a broader take / kept original / overridden (its name); for this appearance only |
| **Thin unfilled block** | a dropped appearance (ghost) |
| **Hue** of a section block | its role |
| **Value lane** (20 px) | a pool's or a switch's value a bar, its words where it changes from the appearance before that has one and after a rest, kept at the lanes' left edge as they scroll, a faint tick at each other appearance's start; an amount's a step line, its value written where it changes; `●` where you overrode it, boxed for this appearance alone; `!` where a rule plays it otherwise than set or drawn; the segment selected underlined, and its row in the inspector tinted, the tint running 4 px past it on every side, with no line at its edge |
| **Dotted line** in a value lane | no value there: the song decided none, or the part rests (no notes); the intro and the ending blank. Hatching still means "being remade" |
| **Playing lane** (40 px, taller by its edge) | what plays, as a step line (accent) on the lane's own scale, a run of steps within a 16th a slope; where the part rests, nothing, its cell dotted |
| **Dashed line** in a playing lane | the adjustment's axis, none or ×1, on a lane that takes points; none on a read-only lane |
| **Stems** in a Velocity lane (faint) | each of the part's notes at its MIDI velocity, on the line's scale; the line the bars' medians |
| **Ruler marks** | a bar's number at its start, thinned to what fits; a faint divider at a section's start, its name where it fits; the playhead, a line; the cursor, a small accent triangle from the ruler's top, shown only while the playhead is elsewhere |

No meaning rests on colour alone: the badges differ in shape, and each cell's and block's accessible name carries its
state and its note.

## 4. The inspector

**Two tabs: "Selected" and "Changes (n)".** n counts the rows In this song, each line of the Order row, and Not
applied; a sections-kept row the page added (F5) is shown but not counted. Both tabs are always reachable. The map
opens with the corner selected.

**"How this works"** sits at the top of the Selected tab, whatever is selected, until dismissed (remembered; a phase
that adds a line brings it back once). It names only what the phase has:
- 2a: "Drag a section to move it, or use its ⋯" (under `pointer: coarse`: "Use a section's ⋯ to move it"). "On the
  lane, Delete drops it. Every change is listed in Changes and can be undone. Nothing here changes other songs" (from
  2e: "…other songs, except Use for new songs too and Edit genres").
- 2b adds: "⚄ plays another take of what you select."
- RF adds: "How it plays sets a part's rhythm and feel in a section."
- 3a adds: "Each value plays as the song made it unless you override it." (DAW; "Each value is chosen by the song or set
  by you" before).

**A value's row** (DAW): one line of four columns every row shares, `[☐] Label ……… [control] (?)`, the box column's
head saying *Override* once over each group of rows; every control one width and 28 px tall, a closed list's choice or
a label longer than its column cut with "…", whole in its title and its name; at the narrowest inspector (320 px) the
control column shrinks rather than wrapping. The box, "Override ‹label›", ticked where the row is overridden at the
switch's reach: ticking overrides with the value shown, the set that reaches the row or else what the song drew, never
what a rule plays, an amount off its steps at its nearest step ("The song's +0.27; ticking sets +0.25", an energy said
to two places); a part's feel, figure and arpeggio, which the view gives only as they play, with what plays. A box
unticked is off only where it has nothing to override with, and its second line says why: a tempo no option names ("The
song's 164 bpm, ×1.37, none of the options; pick one to override"), a pool of which nothing plays here ("Nothing of it
plays here; pick one to override"), All drums where no drum plays ("No drum plays here to override") or where the drums
are set apart ("Set per drum: set each in its role's tab to override it"), and the first section's key, tempo, mode and
meter, whose controls are off too ("Plays in the song's key: set it at the song"). The control is enabled while unticked,
muted, and a change to it ticks the box. A second line only where the row says something: its state, its notes
("varies", "played otherwise: ‹what plays›", "every chorus: ‹value›", "the 2nd chorus plays its own"), Use in every
chorus, Use for new songs too, set it at the song. What explains the value is in the popover of the row's fourth column,
its (?), "About ‹label›", or its ! where a rule plays it otherwise (§2): the help and what may vary under it, what the
song chose, overridden or not ("The song chose +0"; at the corner "Your setting for every song: 120 bpm" where your
setting gave it), and the notes the page explains the value by, an appearance's step by its place ("The 3rd chorus plays
+1.5: its place in the song adds +0.5"), which way a rhythm setting changes how it plays; the !'s why first, a set's
by its rules ("Played otherwise in the intro: 120 bpm, the song's tempo (‹rule›)"), a drawn value's by what plays ("The
song plays it as −5 here"), its second line still saying "played otherwise". The server's notes of a set, which say
where it is not heard as set, and a figure an arpeggio is not heard with, stay on the second line. The popover opens in
the row's flow under its line, the second line below it in sight, scrolled into view. It stays in the page while closed,
so that the second line, its notes among them set it at the song, then what the song chose, the help and the popover's
notes describe the box and the control. A button that is the row's control, Leave out of this song, is named
by its own words, not the row's label. The box, the control, the (?) or ! and the second line's buttons keep focus across
a remake, a button gone with the override it moved, as Use for new songs too, leaving it on the row's box; a popover open
across a remake closes, the focus on its (?) or ! where it was in either (the simpler of keeping it open on the same row).

**The corner's song values** (DAW) are rows of the same kind: the box is this song's own value; unticked where your
Composition setting gave the value, its second line "Your setting for every song"; its popover "Override sets it for this
song only; Composition sets it for every song.", which is not read out with the box; Use for new songs too on its second line. Its amounts are sliders with
their value beside them, as a section's. The chords' Your chords… numerals' preview, under the row's line, is said in the message line once
typing rests 300 ms and only where it says something new, for a while and never in place of an error there, not by a
live region of the row's own (DAW, C2c; `aria-live` before).

### "Selected", top to bottom

At a **cell** (a part in a section):
1. **Breadcrumbs and name** (1b), with ▶ Play from here. `Song › Chorus › Drums`, then "Drums in every chorus (3
   times; from the 2nd)", or "Drums in the 2nd chorus" when the switch says This.
2. **The switch** (2f), below.
3. **The take line** (2b). The state text, none where it has no take, ‹ Take 3 ›, ⚄ Another take (of the selection's
   own part; the ▾ gone, DAW), and "Remove · Delete". Covered and kept actions and the notes (§1) follow. If the cell carries bar takes, it warns:
   "Another take replaces your take of bar 5's pattern". At Every, if the selected appearance has its own take of this
   scope, it adds "the 3rd chorus keeps its own take 4", and Hear it goes to the next appearance that follows the
   every-chorus take.
4. **The bar pattern** (1b read-only, takes 2c): its letters, "A A B A". Select a bar in the detail view to roll it.
5. **Values** (3a-3b), folded, remembering its state. The rows of §1: Plays here, Solos here beside it (3c), and the
   part's instrument, each where the view offers it.
6. **How it plays** (RF, then 3c), folded, below.
7. **Export** (1b): "Bass, whole song (.mid)", and "Bass in this chorus (.mid)" where the part plays (4).

At a **section** (a lane block or a column head):
1. **Breadcrumbs and name** (1b), with ▶ Play from here.
2. **The song's ends** (2a, from a lane block only, for the selected block): the first block's The intro plays, the
   last's The last chorus plays twice. The order actions are the block's ⋯'s and the lane's keys (DAW; in Selected
   before: Move earlier, Move later, Add another, Drop).
3. **The switch** (2f), **the take line** (2b), **Values** (3a), as at a cell. The take line's Remove reads "Remove ·
   Delete in the grid" when reached from the lane.
4. **Effects and tricks (n on)** (3c), folded: the section's own on/off choices, as rows of How it plays.

At a **ghost block** (2a): "The 2nd verse (dropped)" · [Put back]. With 2f, "and its 2 own edits".

At a **row head** (a part across the song): the take line (2e), Leave out of this song (3a), Export (1b). The row
head shows the part's instrument under its role ("Chords · clean guitar"), from 1a.

At the **corner** (the song): the song's values as rows: genre, key, tempo, meter, mood, experimental, length, then
the facets, folded. Read-only before 2e. The song bar's chips are a compact read-out of these rows: clicking one
selects the corner and focuses its row. The genre row offers the page's genres for this song, and "Edit genres…"
opens the genre editor, for every song. The tempo row's help: "With a length set, a tempo change may re-lay the
sections."

### The switch (2f)

- **Place.** Under the breadcrumbs, for a section or a cell whose section plays more than once: **Every chorus |
  This chorus (the 2nd)**. "This" is always the selected appearance, named in the switch.
- **What it governs.** Every row below it: the take line and its actions, Keep the chords too, Values, How it plays,
  and Remove.
- **Default.** Every chorus, at each new selection; it stays while the selection does. Every one-appearance edit's
  message ends "…, the 2nd chorus only".
- **Not offered** for a section played once. The intro, the riff's twin and the hook intro have no dice.
- **Section-wide rows** (meter, phrases, phrase bars, the short bar, the kit; plan §6) look like any row at Every. At
  This they stay editable, labelled "every chorus only", the outline shows every chorus while one is focused, and the
  message says "Meter in every chorus: 3/4, overridden (it cannot differ between choruses)".
- **Rows at This:** "Take 4, the 2nd chorus only (every chorus: take 2)", with Remove and Use in every chorus. A value
  reads "Energy: +2, overridden, this chorus only · every chorus: +1, set aside here", its box
  ticked, Use in every chorus on its second line; under every appearance's alone, its box unticked, "Every chorus: +1",
  which ticking makes this appearance's own (DAW; "+1, overridden in every chorus (the song chose +0)" before).
- **Rows at Every:** "Take 2 · the 2nd chorus plays its own take 4". A value drawn per appearance shows "varies: 3 of
  4 choruses play the bass" while nothing is set there, before ticking, as ticking pins them all; a value an appearance
  sets of its own, "the 2nd chorus plays its own: +2".

### How it plays (RF, then 3c)

A part's own character in a section, as one list of rows. The rows, their words and their kinds come from the
engine's registry of settable choices; the page names no choice.

- **Groups at a cell:** Rhythm (Figure, Arpeggio, then the rhythm sliders and busyness) and Feel (the part's feel); from 3c,
  Style: the part's line devices (the bass's octaves, the riff's chugs), its articulation and tremolo, and its level.
- **One row per musical idea.** Where one entry refines another, the registry says so, and the refining row shows only
  under the value it refines, named for it. **Arpeggio** is a row of its own: the section's arpeggio for the chords and
  the rhythm part (`C/SectionGenerator.cs:1020-1035`), heard under "Its own rhythm" and under a figure that breaks its
  chords. Under a figure that strikes whole chords it reads "not heard with this figure", and a set one stays in
  Changes the same way. The rhythm part, which has no Figure, shows Arpeggio alone.
- **The Drums cell** has tabs: **All drums**, then one per role with the registry's labels (today's genre editor's:
  "Ground (kick)", "Backbeat (snare)", "Time (hi-hat)", "Colour (toms)"), each with, from 3c, the drums taking the role
  first, each a select of the roles that moves it, set for every appearance only as the meter is, then Rhythm and Feel
  ("Colour (toms): not played here" where no drum plays it). All drums holds the sliders, then the drums' Style, their level.
  The section's drum rows (ghost notes, hat rolls; 3c) follow the tabs.
- **All drums** is the page's, not the registry's: one slider per rhythm setting ("Drums: simpler ↔ busier"). Moving
  it writes, as one change, one exact set per drum role: the role's inherited value, served by the edit record, plus
  the registry's step, held at the registry's ends (that role's row says "at its end"). A role with no inherited value
  here gets no set, and the slider says so ("toms: not played here"). The slider shows the step while every role's set
  equals its inherited value plus it, else "set per drum". Changes shows the sets as one row, "Drums in every chorus: a
  step busier", while they agree, else a row per drum. Its Remove takes out all of them; a role set alone afterwards
  replaces only that role's set.
- **Which rows.** The choices settable for this part at this reach. A choice the song left off here still has its
  row, reading "off" (a figure: "The part's usual rhythm"). A part the song leaves out has no rows.
- **Words.** Each row has a short public label ("Rhythm", "Swing feel"), and help, in its (?)'s popover: the
  description's first sentence, with the full text behind "more", then the line on what may still vary (§1).
- **One control per kind:**
  - **Select:** one of the options, the drawn one marked, any outside the genre's pool marked "not one of Rock's".
  - **On / off / as drawn.**
  - **Slider of an amount** (DAW): a device's setting, a part's level, the hat rolls' share, as a section's energy and
    key: its true value beside it in short ("35%"), whole in its title and its value said ("35% of free bars"), its worded ends its title (§2).
  - **Slider with worded ends:** centred on "as the song plays", its ends in words ("longer notes ↔ shorter notes",
    "on the beat ↔ off it"), stepped or continuous as the registry says. A set reads in the same words: "Rhythm: a
    step toward shorter notes, overridden".
- **Takes.** A take of the part redraws its unset choices; set ones stay (§1). Keep the original keeps the part's
  streams, and its sets stay too.

### "Changes (n)", top to bottom

1. **A pinned offer** while one stands (F5). It goes at the next change.
2. **In this song**, in place order: the song, the order, then sections in the order's sequence (a section's
   every-row first, then its appearances' rows), then parts across the song. A row reads "Drums in every chorus: take
   3", a set's "Energy in every chorus: +1, overridden" (§2, Override); clicking it selects its target (an appearance's row sets the switch to This); its ✕ removes it. Song-level rows
   add Use for new songs too.
3. **The Order row** (2a), in its place under the song:
   - **Sections kept** (2b; no order changes): "Sections kept: the song's length follows its sections" · [Let the
     sections change].
   - **Your order:** "Order: yours. Verse, Chorus, Chorus (another), Bridge, Chorus, Chorus", then one line per
     change, each with its ✕: "dropped the 2nd verse ✕ · added another 1st chorus ✕ · moved the bridge: now before the
     2nd chorus ✕ · no intro ✕ · the last chorus plays once ✕". A moved appearance has one line, replaced at each later
     move of it (and taken out when a move brings it back to where the rest of the order puts it). The row offers
     [Restore the song's order], and from 2b [Let the sections change] where the song has a length target.
   - A change's ✕ takes that one out; the order is rebuilt from the rest (§6). Taking out an added appearance also
     takes out the changes that name it, and the message names them.
4. **Not applied** (2a), grouped by reason, each row with its reason and ✕:
   - "its appearance was dropped" (back on Put back or Restore);
   - "that added chorus was removed" (2f: its own edits; copy numbers are never reused within a song's edits);
   - "the song has no bridge now", "bar pattern B is gone" (back when the target is);
   - **From the link, not used**: what an older link held that this version cannot use (F7).

   They stay in the page's edits and are sent again until removed.
5. **Your settings for every song (n)** (2e), folded. Each has Let the song choose, and a note: "Change them in
   Composition below."
6. **Save a copy in So far.**

When the last row goes, the song is unedited again (D5), and the tab says "No changes: this is the song as RMG made it".

**Part export.** "Bass, whole song (.mid)" writes the conductor track (tempo, meter, markers), the part's own channels
(its double, riser and twin included), and the mix as the download has it. "Bass in this chorus (.mid)" (built in 4),
at a cell the part plays in, writes the same over the cell's appearance alone: its notes as the cell counts them (one
struck just ahead of the start moved whole to 0; one struck just ahead of the next appearance, left out), moved to start
at 0, a note sounding at the end cut there, the tempo, meter, key and each channel's program, controllers, parameters
(the bend's range) and bend in force at the start carried in at 0. It is named `<song>-<part>-<label>.mid`, the label
as the appearance's block shows it, lowercased and hyphenated: "…-bass-chorus-2.mid".

## 5. Leaving the song (2a)

- **Nothing blocks.** Previous and Next song, the media session's keys, a "So far" click, Generate Next and Play seed
  all work as today.
- **The map's header** has Play and Stop, not Previous and Next.
- **After leaving an edited song,** the message line and `#status` say: "Left your edited song; it is in So far ✎.
  [Back to your edited song]". It replays it with its undo stack.
- **The ✎ entry.** The first edit of a song puts its ✎ entry directly above the original, which stays, and makes it
  `aria-current`, so Previous from the next song lands on it. From then on it follows So far's rules like any entry;
  its remakes keep its place. ✎ entries are pinned: kept past So far's 50, not moved. Each has its own ✕ (on hover and
  focus; in its ⋯ on touch), and Clear takes them all. A copy (Save a copy) shows the time it was saved. When the song
  is unedited again (D5) its live ✎ entry is taken out; copies stay.
- **An edited link opened** adds its ✎ entry, and `#status` says "An edited song: 4 changes. [Map & edit]" (F7 when
  made with an earlier RMG).
- **The undo stack:** in memory, keyed by the entry, for the tab's life. When D5 takes the ✎ entry out, the stack moves
  to the original entry, and an Undo that brings edits back puts the ✎ entry back in its place. A reload, or the
  browser's Back leaving the site, loses the stack; the entry then opens with its edits and an empty Undo.
- **While the map is open,** the song does not advance at its end. A song that ends and does not go on to another
  (autoplay off, a song by seed, or the map open) goes back to the cursor, as Stop takes it (a loop as before).
- **Close map** keeps the edits, and the button reads "Map & edit ✎".
- **The name** shows `seed ✎`, with the full name in its title.
- **Like and Dislike** are disabled, with a visible line under them, also their `aria-describedby`: "Ratings are for
  songs as RMG made them."
- **Below 760 px before 2e** (P may come first), the map is hidden; an edited song plays as edited, and `#status` says
  "An edited song: open it on a wider screen to see its changes."

## 6. What the page keeps and sends

- **Four things per song:**
  - `madeWith`: the settings and genre the song was made with: the page's settings then, plus any Composition or Parts
    change made while on it.
  - `songValues`: the song-level values set in the map (2e).
  - `songEdits`: the section, part, bar and fill edits.
  - `songForm` (2a): null, or `{base, playsLean?, intro?, lastRepeat?, changes}`. `base` comes from the view, ids,
    roles and passes included; `playsLean` only where the song has a length target; `intro` and `lastRepeat` only when
    turned off. `changes` lists the order's changes in the order made, each on appearance identities: drop `{id}`,
    move `{id, before: id | end}` (at most one per `id`: a later move takes out the earlier and is added at the end),
    another `{source id, copy, before: id | end}`. Sections kept is `changes` empty, no `intro`, no `lastRepeat`.
- **When `songForm` is there.** In 2a, only while it has changes, `intro` or `lastRepeat`; Restore makes it null. From
  2b, sections kept is added at the first section edit of a song with a length target, and taken out, in the same
  change, with the last section edit that needs it; Restore leaves it while one does.
- **The request** is `songRequest(seed, madeWith overlaid with songValues, {skip, edits, form})`; it throws when one is
  missing.
  - `edits` is `songEdits`, canonical; an uncovered take 0 is left out.
  - `form` is `GivenForm(base, order)` with `PlaysLean`, `Intro` and `LastRepeat`, where `order` is null for sections
    kept, else the base order with `changes` applied in turn.
  - Song-level values ride in today's `SongOverrides` fields, in today's units (the 0-61 steps), so a chip writes only
    when the user moves it.
- **Hear unedited** sends `madeWith` alone.
- **The link** keeps `settings=` and `genre=` as `madeWith`, so it opens the same unedited song. `edits=` (the page's
  encoding) holds `songValues`, `songEdits` and `songForm`; `v=` holds both fingerprints, the songs' and the edited
  songs'. The So far entry is `seed:settings:genre:edits` the same way, and stores both fingerprints. The link's length
  at 30 edits is a calibration of 2a, with a ceiling.
- **Undo snapshots** hold `{madeWith, songValues, songEdits, songForm}` and the panels' settings for every song, so
  undoing a Composition change puts the panel back too. The mix is not part of them. A song's stack starts at its
  first edit in the map.
- **A Composition or Parts change on an edited song** changes `madeWith` and the settings for every song, and remakes
  the song. Where this song has its own value for the same thing, the panel's change removes it. It is one undoable
  change, not a row In this song.

## 7. Layouts by width

The map is the same at every width above 760 px; only the inspector's place changes.

| Width | Layout |
|---|---|
| **≥ 1280** | The editing view (D2). Header 44 · song bar 32 · overview 16 · the ruler 24, sticky under the header while the lanes are in sight, Lanes ▾ in its head · lane · energy 40 · chords · grid, each part's lanes under its row and the song's and sections' under the column heads, value lanes 20 px each and playing lanes 40 px or as tall as you made them, folded by the row's ▾ (Lanes grid, §2; none on a phone) · detail 260, the inspector docked right at 360 px, sticky under the header, its width set by the handle on its left edge (Inspector width, §2) between 320 px and the window less 480 px and kept in this browser. The lanes at a scale of their own (16 px a second), scrolled across with their heads kept, the overview's window showing what they show, the playhead followed while playing until the user scrolls · the scroll row under the lanes, on the window's bottom while they are in sight, 8 px of room and a line above it: − Fit + in its head (− and + keep the cursor where it is in view, the view's middle otherwise), and in its track, 16 px, the lanes' bar, theirs hidden, spanning only their tracks and kept in step with them both ways (a drag of it is a scroll by hand). `#status` reaches the user through the message line (D2). |
| **1040-1279** | The same, the inspector under the detail, at the lanes' width. No drawer covers the selection. |
| **760-1039** | The same as 1040-1279: the inspector under the detail, the page scrolling (the bottom sheet cut, the owner, 14 December 2026: the editor scrolls, nothing has to fit). |
| **< 760** | From 2e, the parts list. Header: Play, Undo, Redo, Hear unedited, Changes (n), Close. Then the section lane, with its ⋯ (the order actions and the concerns' takes, as on touch), the selected section's chords, and its parts as rows: name, state, ‹ ⚄ ›, mute, solo. Changes (n) opens a sheet with the full Changes tab, whose rows offer only ✕ and Hear it. Values and How it plays are not offered here, so the switch, in the parts list's header, governs takes only. Before 2e, Map is hidden below 760 (§5). |

**Touch** (any width, `pointer: coarse`): blocks are not dragged. A tap selects. Each block has a ⋯ that opens Play
from here, Move earlier, Move later, Add another, Drop, Another take of the chord changes and Another take of who plays;
a ghost's ⋯ opens Put back. A right click, the ContextMenu key and Shift+F10 open a block's or a ghost's ⋯ too. With a mouse the ⋯ shows on
hover and focus.

## 8. Keyboard and focus

**Tab order:** the song panel → the map's header (Play, ▶ Play from here, Stop, Undo, Redo, Hear unedited, Loop,
Close map, the message line's buttons) → the song bar's chips → **Lanes ▾** (the ruler's head) → **the ruler** (one
stop, Position) → **the section lane** (one stop) → the grid and its lanes (one stop; a row's ▾ and ☰ by V and Shift+V) → **the scroll row's** − Fit + (its bar no stop: the lanes scroll by keys) → the detail view's bar strip (one stop) → **the inspector's handle** (Inspector width, one stop, docked only) → the inspector's tabs → its rows →
the page below.

**On the ruler** (DAW). Its keys count from the playhead while the song plays, and from the cursor otherwise.

| Key | Does |
|---|---|
| → | the cursor to the next bar's start (the song's end after the last), seeking; playing on while it plays |
| ← | the cursor to the current bar's start, or the bar before's within 0.25 s of it, seeking |
| Home / End | the cursor to the song's start / end, seeking |
| Space, Shift+Space, L, U | Play/Pause, Play from here (the selection), Loop, Hear unedited, as in the grid |

**In the lanes grid** (DAW). The segment or cell focused is selected, at This (Lanes grid, §2). Value lanes and playing lanes take the same keys
but where said.

| Key | Does |
|---|---|
| ↑ ↓ | the lane or the part's row above or below, as drawn, at the same appearance (into a part's row, the first's from the intro; from the ending, the song's tail's first where it has one, else the last's) |
| V / Shift+V | folds the row's lanes away, focus to its row / opens its list |
| ← → , Home/End | the column before or after; the intro's, before the first appearance, and the ending's, after the last |
| Shift+↑ / Shift+↓ | on a playing lane, 8 px shorter / taller (40 to 200 px), kept as a drag of its edge is; on a value lane nothing. The edge itself is no tab stop: pressed, it takes ↑ ↓ by 8 px and Home / End to 40 and 200 px |
| Enter, Delete, G, PageUp / PageDown, Shift+Delete on a playing lane | Enter goes to the selected point's line in the inspector's Playing block, or to its row with none selected (its slider where no list plays there, else its box), Escape back; on a lane that takes no points, or at the intro and the ending, it says why; PageUp / PageDown select the cell's previous and next point, the last or the first where none is, saying it; Delete removes the selected point and G turns its glide on or off, each saying "No point selected" where none is, "No point selected: press one, or double click it to remove it" where the cell has points, Delete adding ", or untick the row to remove them all"; Shift+Delete "No change here" |
| Enter, Delete, G, PageUp / PageDown on a part's instrument's lane | with a point selected, Enter goes to its line and Delete removes it, G saying "A choice point holds"; PageUp / PageDown select the segment's points; with none, Enter and Delete as on any value lane, Delete removing the point that starts the segment before the set it hides |
| Enter (value lane) | the segment's values opened at it, where its row has a list; an amount's, the row's control (its box where the control is off), the row scrolled into view, the docked inspector by its own scroll, below 1280 px the window; Escape in the row comes back to the segment, scrolling it into view. On an empty segment "No value here"; where the row is not shown, "Its row is not shown here" |
| Delete, Backspace (value lane) | removes the override that plays at the segment, at its reach ("Chords' instrument in the bridge: override removed."; "Chords' instrument in every chorus: override removed." where it is every chorus's); where none does, "Not overridden; Shift+Delete makes it the same as before"; on a part's instrument's lane (DAW E6b), a tick selected first, then the point that starts the segment, then its set, and where only later points are, "Not overridden at its start; press a tick to remove it; …" ("PageDown selects the point there" where the one point is the section's own at its start); on an empty segment, "No value here" |
| Shift+Delete, Shift+Backspace | Same as before (§2); at the intro and the ending "No change here" |
| R, K, Shift+K, [ ], A | nothing; the message says "Takes are on the grid: press ↑" |
| Esc | the grid's corner |
| I | the inspector's first control |
| U, L, Space, Shift+Space | as in the grid |

**On the inspector's handle** (DAW, docked only).

| Key | Does |
|---|---|
| ← | widens the inspector by 16 px, as it sits on the right, up to the window less 480 px |
| → | narrows it by 16 px, down to 320 px |

**In the lane** (2a). The lane is for the order: it binds no take keys.

| Key | Does |
|---|---|
| ← → , Home/End | move focus between blocks, ghosts included. The focused block is selected |
| Shift+← / Shift+→ | Move earlier / later |
| N | Add another |
| Delete, Backspace | Drop (on a ghost nothing; on the only block left playing nothing, the message saying "Drop: a song needs one section") |
| Enter | on a ghost, Put back; on a block, its ⋯ (the order's actions and the concerns' takes; DAW, the inspector's first row before), Escape back to the block |
| ContextMenu, Shift+F10 | its ⋯, as Enter on a block |
| ↓ | into the grid, at the block's column head (from a ghost, nothing) |
| R, [ ], K, A | nothing; the message says "Takes are on the grid: press ↓" |
| U, L, Space, Shift+Space, I, Esc | as in the grid |

The map binds no Alt+arrow: Alt+← and Alt+→ stay the browser's Back and Forward.

**In the grid:**

| Key | Does |
|---|---|
| Arrows, Home/End, Ctrl+Home | move focus; the focused cell or head is selected. ↑ from a column head goes to the lane; ↑ ↓ go through a row's lanes where they are shown, the row heads' column skipping them |
| V / Shift+V | folds or unfolds the row's lanes / opens its list |
| Enter | into the bar strip |
| C (section head) | its chords to choose from, as a click on a chord opens them |
| Esc | bar strip → its cell; a cell or a head → the corner; the corner → Close map, without closing |
| R, [ ], K, Shift+K | Another take, Previous/Next take, Keep the original, Keep the chords too |
| Delete, Backspace | Remove (§2), as one change; where it has none, the message says "Nothing changed here to remove" |
| A | the switch |
| U, L, Space, Shift+Space | Hear unedited, Loop, Play/Pause, Play from here |
| I | the inspector's first row (and the sheet at 760-1039). Esc there returns to the cell |

In the inspector, Delete and Backspace on a row or its control untick its box, removing its override; on a row not
overridden the message says "Not overridden" (DAW). On an amount's slider (DAW) the arrows step it, PageUp / PageDown
and Home / End as the browser moves a slider; each key is one change, which overrides, focus staying on the slider
across its remake; a drag is one change, on its release, its output following it until then. Undo and Redo work anywhere on the page
while the song has an undo stack, sliders and selects included, except in a text field or while a modal (the genre
editor) is open. Each key is offered only from the phase of its control (§2).

**Focus across a remake.** Focus stays on the same address: the same part, section and appearance identity. If that is
gone, it goes to the same row at the nearest bar, failing that the corner. After a Drop it goes to the next block; after
a move or Add another, to the moved block or the new one. On a value lane's segment it stays on the same lane (by its
key) and the same appearance (by its identity), the segment selected again with its row highlighted; on the lane's first
segment where the appearance is gone, and on the first lane's where the lane is. Nothing extra is announced. The message line's buttons are
mirrored on the target's row, so they are never only in the header.

## 9. Flows

Every remake follows the same steps:
1. The target's cells are hatched, and the old song plays on.
2. The new song resumes at the same appearance identity, bar and beat; failing that (the appearance playing was
   dropped), from the bar before the join; failing that, at the same fraction. Playback never jumps to the target
   unasked.
3. Changed cells get the top-edge bar.
4. The message is one of these, and a note the change brings (sections kept added, "the 2nd chorus only") is appended
   to it, never put in its place:
   - "‹Target›: take 3. 2 other places changed: bass in the bridge, pad in the outro. [Undo] [Hear it]". Up to 3 are
     named, else "n other places changed".
   - "… plays the same notes. [Another take]".
   - "Your take 3 of the melody in every chorus now plays differently. Undo brings it back." After a remake from
     anything but a take. The heard list keeps its numbers and marks the earlier ones "heard before".
   - "1 edit not applied: see Changes."
   - "Your take 3 of bar 5's pattern was removed: another take of the bass replaces it. Undo brings it back." A take
     that covers a bar-pattern take removes it, in the same change. A letter-keyed take never re-targets other bars.
   - "Energy in every chorus: +1, overridden. The 3rd chorus keeps its own energy." When an every-chorus edit meets an appearance
     with its own edit of the same kind (2f).
   - "Dropped the 2nd chorus. The chorus's take 2 still plays in the other choruses. [Undo]" When the dropped
     appearance's section has edits.
5. **A remake at another version.** Each answer carries both fingerprints. When they differ from the pinned unedited
   answer's (a deploy mid-session), the page fetches the unedited song again, marks no top-edge bars and counts no
   other places, and says, in place of step 4: "RMG was updated while you edited: the whole song may sound different.
   Your changes are kept." (edited songs' fingerprint only: "…: your takes may sound different."). Undo steps back
   through your changes, on the new version.

**F1. Roll and go back** (2b).
1. Click Drums × Verse 1. It is selected, and every verse's drum cell is outlined.
2. Press R. "Drums in every verse: take 1", and the badge `⚄1`.
3. R, R. Takes 2 and 3 play.
4. Press [ twice. Take 1 plays again, from the cache.
5. Press R. Take 4, the highest + 1.
6. Undo steps back through takes 1, 2, 3, 2, 1 and Original, one change each. Remove (or Delete) returns the verse
   drums to Original in one change.

**F2. Roll the chorus, keep the melody** (2b; Keep the chords too 2e).
1. Click the Chorus column head. ⚄ is at Everything in every chorus. Press R.
2. "Chorus: take 1". The head gets `⚄1`, every chorus cell an unfilled `⚄1`.
3. Click Melody × Chorus: "From the chorus's take 1", with [Keep the original].
4. Press K. The badge becomes `=`; the row reads "Original, kept: its own part, over what the chorus shares (its
   chords, feel and energy)". Its notes follow the new chords.
5. From 2e, Shift+K keeps the song's chords where it can, but the take's new style may still change them, and the row
   says so ("chords kept; the new style may still change them"). From 3b it sets the chords heard.
6. The keep stays even when nothing covers it; keeping first and rolling second gives the same result.
7. **Variant:** roll the Drums row head (2e), then K on Drums × Chorus.

**F3. Keep the chorus's drums while rolling the verse** (2b).
1. R on Drums × Verse: "Drums in every verse: take 1. 1 other place changed: drums in every chorus. [Undo] [Another
   take]".
2. The chorus drums' row: no take, and "Plays differently since your other edits". Keep the original is not
   offered there, since nothing covers it.
3. The user rolls again or undoes. How often a verse's drum take reaches the chorus is measured in 2b's first step
   and said in the drums row's help.

**F4. Set a section's energy** (3a).
1. Bridge head → Values → Energy: its box unticked, "+0" shown, muted.
2. Drag its slider to +1 and release, or press → on it until +1, each press a change (or tick the box, overriding with +0 as shown): "Energy: +1, overridden", its (?) saying "The song chose +0", the box
   ticked; the energy lane shows the step. A take of the bridge, or a change of order, leaves it at the song's +1.
3. "Energy in the bridge: +1, overridden. 3 other places changed… [Undo] [Hear it]". Unticking takes the override out:
   "Energy in the bridge: override removed."
4. Key reads the same way: "Key: +2, overridden". Tempo reads as §1's note. Where a rule overrides the set,
   the row says so (§1), and its (?) is a !, its popover saying why.

**F5. A tempo change with section edits: the sections are kept** (2b).
1. The song has a length target. The first take appends to its message: "· The song's length now follows its
   sections. [Let the sections change]". Changes shows the Sections kept row, uncounted.
2. Set the tempo to 140. The sections hold; the length chip shows "3:24 · sections kept".
3. Setting the length says: "The sections are kept, so the length follows them. [Let the sections change]".
4. Let the sections change: one change removes sections kept, with your order if any (its message names the changes
   removed), and the song re-lays at 140. Every take and set value applies by its key on the new layout. An edit whose
   section is gone goes under Not applied ("the song has no bridge now"). The message names the places that play
   differently, and offers [Keep the sections], which adds them back as they were, your order included.
5. Removing the last section edit removes sections kept with it, and the message says the length may change. Undo
   steps back one change at any point.
6. Under genre, facet and experimental changes the sections hold, but the intro, the ending and how often each
   section plays may move; the message names them.
7. After Let the sections change, sections kept comes back by itself only when every section edit is removed and a new
   one made.

**F6. Share** (2a).
1. Share works as today, one press, for every song. An edited song's link carries `&edits=` and `&v=`.
2. For an edited song, `#status` and the message line add: "After RMG updates, this link may play a
   different-sounding song; your changes are kept. The .mid keeps it as you hear it." From 2b: "…; your changes are
   kept, and your takes change most."

**F7. Open an edited link after an update** (2a).
1. The page compares `v=` with `/api/version`, remakes, and shows one line in `#status`:
   - the songs' fingerprint differs: "An edited song, made with an earlier RMG: the song itself may sound different.
     6 changes, 1 not applied. [Map & edit]";
   - only the edited songs' differs: "An edited song, made with an earlier RMG: its takes may sound different. 6
     changes. [Map & edit]".

   Below 760 px before 2e the button is left out. A ✎ entry opened from So far after an update gets the same line.
2. If the link has an order of its own, the line adds "Its order plays as given." If the server cannot use it, it says
   "Its order could not be used: the song's own order plays", and the order's changes go under From the link, not
   used.
3. If the link's genre is not kept here, the same line says so.
4. Map & edit opens with Changes selected.

**F8. Change the order** (2a; own edits 2f).
1. Select the 2nd verse on the lane: it is selected and outlined alone. Press Delete (or its ⋯'s Drop).
   "Dropped the 2nd verse. 3 other places changed… [Undo] [Hear it]". A ghost stays at its place; Changes shows
   "Order: yours … dropped the 2nd verse ✕".
2. Select the bridge and press Shift+← (or drag it between blocks): "Moved the bridge: now before the 2nd chorus."
   Changes has one line for it, whatever the number of presses; each press is one undo step.
3. Select the 1st chorus and press N: "Added another chorus after the 1st, with its own small variations." The new
   block is "another 1st chorus". It starts with no edits of its own: it plays the section's.
4. Put back on the ghost (or the drop's ✕): the 2nd verse returns; the move and the added chorus stay.
5. On the first block, switch The intro plays off: "No intro." Its ✕ in Changes turns it back on.
6. Restore the song's order with no other edits: Changes is empty, and the song is unedited again (D5). From 2b, with
   section edits that need sections kept, Restore leaves them kept.
7. From 2f, an appearance's own edits follow its identity. Dropping it says "Dropped the 3rd chorus and its 2 own
   edits", which go under Not applied until it is put back.

## 10. What each phase shows

Phases are as in plan v9, in its order: 0, 1a, 1b, 2a, 2b, **RF** (Rhythm and feel: a part's rhythm and feel per
section, for every appearance only), 2d, 2f, 2c, 2e, 3a, 3b, 3c, 4 and P.

| Phase | Shows | Owner tries (test site; answers in `ROADMAP.md` before the next phase) |
|---|---|---|
| **0** | nothing new (songs change once) | — |
| **1a** | "Map": the song bar read-only, overview, the lane read-only with its brackets, energy, chords, cells, row heads with instruments, playhead, the selected mark, Play from here (double-click, Shift+Space, the header's ▶), the grid's keys. No inspector. Map hidden below 760 | Find the second chorus and play from it. Say which parts play in the bridge. Read the verse's chords. |
| **1b** | The detail view, Loop, the cache, "Selected" read-only with ▶, Export | Loop the chorus and look at its drum pattern. Download the bass and open it in a DAW. |
| **2a** | "Map & edit". The lane's order actions (drag, ⋯, the buttons in Selected, their keys; DAW: Selected's gone), ghosts and Put back, The intro plays and The last chorus plays twice (off), the Order row with a ✕ per change, Restore the song's order, Undo, Redo, Remove, the message line, top-edge bars, Hear it, Changes, Not applied, D5, Back to your edited song, the ✎ entry with its ✕, the link with its order, "How this works" | Drop the second verse; move the bridge before the 2nd chorus; add another chorus; take out the move alone; put the verse back; switch the intro off; share it and open the link; leave with Next and come back with Previous. |
| **2b** | Another take on a cell or a section head (Everything, each part; DAW: the die's ▾ gone), the stepper, Original, badges, covered cells (From ‹broader›) with Keep the original; sections kept, its offer and Let the sections change / Keep the sections | Reroll the verse's drums and say what else changed; go back to the take before. Roll the chorus, keep its drums as they were. |
| **RF** Rhythm and feel | How it plays at a cell: Rhythm (Figure, Arpeggio pattern under it, the sliders, busyness) and Feel (the part's feel), for every appearance; All drums and the role tabs; the `●` badge and Set by you rows (DAW: Overridden) | Make the chorus's bass play steady eighths and its drums busier; make the verse's guitar arpeggiate. |
| **2d** | nothing new (engine) | — |
| **2f** | The switch and A, takes and How it plays for one appearance, the boxed badge, Use in every chorus, own edits through order changes | Give only the last chorus another melody; then roll every chorus's drums and hear the last keep its melody. Drop that chorus and put it back. |
| **2c** | Hear unedited, the bar-pattern take, the 760-1039 px sheet | Roll bar 5's bass pattern. Hear the song unedited and back. |
| **2e** | Chord changes and Who plays (DAW: from the block's ⋯), Keep the chords too, row-head and fill takes, chips as this song's values, the phones list with the ⋯ on its lane | Roll the chorus, keep its melody and its chords. Roll the song's drums, keep the chorus's. Open an edited link on a phone. |
| **3a** | Values for every appearance or one: energy, passes, plays, entry, key, tempo, the drums' half or double time; Leave out of this song | Make the last chorus more energetic than the others. Leave the pad out of the verse. |
| **3b** | Chords, meter, mode, instrument | Change the bridge's chords; after two other edits, remove only that. |
| **3c** | The rest of How it plays: Style, Sound, articulation, tremolo, the drums taking each role and their level, ghost notes, hat rolls; Effects and tricks on a section; the Soloist | Turn an effect off in the chorus; give the verse's bass octaves. |
| **4** | "Bass in this chorus (.mid)" | Export the chorus's bass. |
| **P** | nothing new. It needs RF; if it comes before 2e, phones get the song panel and §5's notice only | — |
| **DAW** | The ruler and the cursor, the scroll row, the one-line inspector, value lanes and playing lanes with points (`daw.md`) | Place the cursor in the bridge and play from it. Show the bass's velocity and make the bridge louder, fading back over two bars. Switch the chords to an organ at the bridge's bar 5. |

**Page tests** named by this annex, beside one per behaviour: Play from here by double-click, Shift+Space and the
header's ▶; the lane is a tab stop, its keys work and its take keys do nothing; Alt+← on a block moves nothing; Delete
drops a block and removes on a cell; on the lane the outline is one block; a clicked cell carries the selected mark;
the outline at each switch setting; two moves of one block leave one line, naming its place; a form change's ✕ and Put
back; Drop disabled on the only block left; the intro switched off and back by its ✕; Restore leaving an unedited song
(plain name, ratings, link), and Undo then bringing the ✎ entry back; drop, move, share and open the link in a fresh
context, with the same bar hashes; edit, Next, Previous landing on the ✎ entry with its edits; a ✎ entry kept past 50
newer songs, and removed by its ✕; a remake answered at another version (no reach, the update line); [ with AltGr, and
R on a Cyrillic layout; Ctrl+Z after a slider and after a Composition change (the panel back too), and not while the
genre editor is open; All drums writing one set per role that plays; Arpeggio pattern only under an arpeggiated figure;
the switch and its key; the boxed badge; Use in every chorus keeping this chorus's state (letters, progression,
pattern seeds); take numbers unique across the switch; precedence shown in the rows; a drop carrying own edits (2f).

## Not taken up

- **An A/B of one thing** (c3-user minor 6): the stepper and Undo cover it.
- **"Roll until it stays"** and an "everything but the chords" take: Keep the chords too does the latter from
  the other side.
- **Named causes** (D4).
- **A `beforeunload` prompt** (c6-user minor 7): the song is kept in So far and the link; only the undo stack is lost,
  as on a reload.
- **Moving a dropped appearance's own edits to another** (c6-user nitpick 3): Remove and Put back cover it.
- **"Colour (toms)" against the chords' Colour** (c6-user nitpick 1): the registry's public labels decide.
- **Testing the try-out rows with someone new** (c6-user minor 2): a process step for the try-out, not the page.
- **Form actions on a column head** (c7-user nitpick 3): the lane is the order's one place; the column head is the
  section's takes.
- **A drop zone for dragging off the lane** (c7-user minor 17): dragging no longer drops.
- **Coalescing a slider's arrow-key steps into one undo step**: each committed change is one step, as everywhere.
- **Skip for Drop** (c8-user minor 1): no page text uses *drop* for a drag's end, and the help now says "On the lane,
  Delete drops it".
- **"1 step above the song" for value rows** (c8-user minor 15, second half): the wording waits for 3a's try-out.
- **A confirm before Let the sections change** (c8-user minor 3): its label says the order goes, and Undo brings it
  back.
- **Hear unedited in 2b** (c8-scope minor 5): the plan keeps it in 2c.

Each is cheap to add once the owner asks.
