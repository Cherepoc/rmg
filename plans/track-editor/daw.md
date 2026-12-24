# The editor as a DAW: cursor, scroll bar, inspector, value and playing lanes (v15)

The owner, 20 December 2026, after using the full-window editor (`full-window.md`):

1. "The line that indicates where we currently play: we should be able to place the cursor anywhere and start playing
   from there, just like in a DAW."
2. "Scroll bar: it goes beyond what it shows, into the tracks' territory (melody, chords, etc.), but does not scroll
   them. Make it not go there and place size changing buttons there instead. There is no spacing between the scroll
   bar and the tracks."
3. "Right window: remove Move later / Add another section / Drop. *Chosen by the song*: what's that? Choosing a
   specific track for a reroll is also confusing, remove for now. Every value occupies a lot of lines: move the
   explanation to a tip or a question mark. Different control types have different styles: numbers are small in width
   and large in height, list boxes the opposite. Each control one line, two at most. The side panel resizable by
   dragging. Use one word, like Override, maybe an override checkbox like Parts and Settings. Numbers can be sliders."
4. "Why is there no way to see the timeline of the state changes? I expect to see all of the state timelines, with the
   ability to edit them: an instrument change somewhere, I want to see it on the timeline, remove it, change it, add a
   new one, like additional MIDI controller lanes in a DAW. There are lots of them, so a list of which ones to show."

The owner's answers, 21 December 2026, to the review's questions: the state timelines are **the engine's render
timelines too (velocity, swing, tempo ramps), editable**; the concern takes to the ⋯ menu, yes; Stop to the cursor
**in the song panel too**; **a click on a block or a cell moves the cursor**; Parts and Settings' box **renamed
Override**. And: "now there's no space between the rows of the main page, between Generate Next and the play
controls" (step 0).

Steps 0 and A1 to D2 are page only (`Rmg.WebApi/Client/`: `map.js`, `app.js`, `app.css`, `sets.js`), tested in
`Rmg.Tests.Page`, plus one explicit report test over the view (D1): **0 of 256 songs change.** Steps E2a, E3a1, E3a2,
E3c, E3d, E4, E5 and E6 (E6a the engine, E6b the view and the page) change the engine, the view, the request and the
link; E1 only classes and reports; E2b, E3b1 and E3b2 are the page's. A song with no points and no E4 values of a user's is made as
now, so they too change **0 of 256 songs**, the fingerprint test their guard. The edited corpus (64 songs) does change
where it draws points (E3a2), effect switches (E3c), bracket points (E3d), the E4 entries, Swing at E5 and choice
points (E6), and each such commit counts the edited songs it changed.

**What it replaces**, rewritten in the step that builds each:
- `interaction.md`: §1's states table and its row texts; §2's words ("set by you", "chosen by the song", the die's ▾
  menu and its names, Move/Add/Drop "in Selected", a row's Remove); §3's legend (`●` now "overridden"; adds `!`, the lanes' marks, the dotted baseline, the
  ruler's playhead and cursor marks); §4's Selected list, How this works, the switch's default (a lane's selection is at This), Rows at
  This and at Every, F4's row texts; §7's ≥ 1280 px row (the ruler, the value lanes, the scroll row and − Fit + in it) and its fixed 320 px; §2's names
  table (adds Position, Lanes, Override, About, Same as before); §8's Tab order, the inspector's Delete, and new key tables for
  the ruler and the lanes; §7's Touch row (the ⋯ menu's contents, now with the concern takes);
  §8's lane Enter row (it opens the ⋯ menu) and the grid's ↓ from its last row; §10's 2a, 2b, 2e, RF and 3a rows (order
  actions, the take menu, "each part", "Set by you").
  For this plan's §5: §2's names table adds Lanes, Lanes grid, Choose lanes, Inspector width, Values, Playing,
  Points (the inspector's column), Own points, Glide, Add a point at the cursor and "point added/removed";
  §3's legend adds point handles, a glide's slope, the faint unadjusted line, hollow handles for inherited points and the velocity stems; §6's edit state, undo
  snapshots and the link's `edits=` carry points (LinkLengthTest re-measured with them); §10's phase table gets the
  DAW phase with its Owner-tries column.
- `full-window.md`: §2's zoom in the header; §3's 320 px.
- Phase P's edit kinds: unchanged; a lane's point list in one appearance is a set.
- ROADMAP: points (§5) in the track editor's engine section, beside sets and takes; its "No new devices: swing and
  the waltz stay the song's, pocket per section is left out" rewritten: swing and the pocket become editable along
  the song by points, never drawn per section, and the waltz stays the song's; effects may be started anywhere by a point or a section's
  Effect switch, and an instrument changed at any beat (E3c, E6); 3a's and 3c's settable entries gain
  `stepwiseness`, `dynamics` and `section.effect`; a phase row for this plan ("DAW", after P); the track editor intro ("every decision shown as chosen by the song or set by you", ROADMAP.md:572) and its
  2e row: the Chords and Who plays takes start from the block's ⋯ menu; a part's take from a section's menu is
  engine-only until the owner asks for it back.

**Out of bounds.** Single notes (the roadmap leaves them out): a note's pitch, place or own marks. A value
entry's sets stay per appearance (`Set`, `Set.Appearance`); the playing lanes (§5), and the instrument (§5's choice
points), are edited finer, by point lists along a timeline.
The form edits themselves (they stay in the block's ⋯ menu and its keys). Phones (< 760 px, no map; the ruler, the
lanes and the scroll row hidden there).

## Facts this rests on

- The playhead is `--at` on three `.map-playhead`s, moved by `map.tick(seconds)` from app.js's `render()`
  (map.js:5266), which skips the map while the seek bar is held (`isSeeking`, app.js:4318). There is no ruler; a click
  on the lanes only selects; a click on the overview scrolls, not seeks (map.js:5058). Play from here starts at the
  selected appearance or bar (map.js:508). `playFrom(seconds)` seeks and plays (app.js:4275); Play is play/pause; the
  map's Stop clicks the page's one Stop, which goes to 0 (app.js:124, 2518). The seek bar's `change` handler is a seek
  without playing, `pendingPlace` and `map.follow()` included (app.js:2573-2587). A seek leaves Loop on: from before
  the looped section it plays into it and loops, from after it plays on (app.js:4305-4313).
- `.map-scroller` is `overflow-x: auto` with no height, so it never scrolls vertically: the page does, and no
  ancestor of `.map-main` has overflow or a height, so a sibling of the scroller can be sticky to the window
  (`--header-height` is set by the map, map.js:5081). The heads (`--head`, 168 px) are sticky inside the scroller, so
  its native bar spans heads and tracks (app.css:2689, 2703). − Fit + are in the header (map.js:183). A scroll the map
  did not make stops following (map.js:5052).
- The grid addresses its parts by index (`rows[at.row]`, `rowHeads`, `cells`, map.js:568-576, 826-855, 3717).
- The inspector: `orderActions` (map.js:4779); the take line's ▾ menu of parts and concerns (map.js:3570);
  `concernLine` (map.js:3492), shown only once a concern take exists; rows built by `setRow` (11 call sites) with a
  state line (`valueState` map.js:2531) as the control's `aria-describedby`, focus kept across rebuilds by `focusKey`
  (map.js:1806-1824); amounts a − `<output>` + stepper keeping an off-step drawn value (map.js:2393-2414); pools a
  `<select>` marking options outside the genre's pool (map.js:2483); the chords' numerals `#map-chords-shown` with
  its own `aria-live` (map.js:2648). `selectSet` goes to a set's row: opens its fold, its drum tab, selects its cell
  or column head (map.js:1677-1696). The corner's song values are `valueRow` (map.js:1500), written to `values`, with
  Use for new songs too. Docked at ≥ 1280 px, fixed 320 px (app.css:3097); below, under the detail. Every commit
  rebuilds the inspector (map.js:696) and every arriving song the lanes and the inspector (`show()`).
- The engine's state:
  - **Kinds**: 146 kinds (`StateKind`), 115 of them `StateScope.Render`, listed in `daw-states.md`. Every one is
    additive, multiplicative, lowest-layer-wins or a collection (`StateKinds.cs:82-187`), so a deeper layer adds to the
    value above it, multiplies it, or replaces it by depth.
  - **Kinds written on notes**: many expression and articulation kinds are set outright on each realized note by
    stages after "Notes", with `StateMap.With`, "in place of any it had" (StateMap.cs:180-184): "Expression"
    (Expression.cs:1076-1137), "Articulation" (Articulations.cs:336-692), "Timing" (Pocket.cs:91). Velocity is not:
    later stages add to it or scale it.
  - **Velocity** is a sum of layers of order ±1, played through a tanh (`ToMidiVelocity`, Render.cs:380-389), and a
    chord's notes are softened by n^−¼.
  - **Doublings** copy notes onto the doubling part's own track, marked `Doubled` (LineDoubling.cs:385-405). The hook
    intro copies its chorus's realized notes after the notes (SongStages.cs:354-355), only where tempo and key hold
    still over the quoted stretch (SongStages.cs:1173-1178).
  - **Where they live**: a song's common timeline (the song's kinds: tempo, key, fade, swing), each track's timeline,
    and each note's own state. `Realizer` merges them (Realizer.cs:59-76, 720).
  - **Where tempo is built**: section tempos, ramps and rubato are merged into the common timeline inside the first
    stage, "Key changes" (SongStages.cs:307, 392-428). The stages run in a fixed order (SongStages.cs:305-357),
    "Notes" at :341, "Expression" at :354, "Hook intro" at :355 and "Risers" last.
  - **Swing**: set once for the song (Groove.cs:396-402) and read once, at 0, by `Render.GetSwing` (Render.cs:348-357),
    which Render and "Expression choices" (SongStages.cs:932) both call.
  - **No outside input below the song**: none injects a value into a timeline today. Sets land in a section, an
    appearance or a stage (`SetLanding`, Sets.cs:47).
  - **The view** serves no timeline but the energy per appearance (SongViews.cs).
- Parts and Settings: a checkbox named "Give the ‹name›", titled "Check to override, uncheck to randomize". In
  Settings the range is disabled until ticked; in Parts the instrument select stays enabled and a change gives it
  (app.js:3017-3110).
- The view's appearances carry `values`: a key per entry, or `entry.option` for settings, switches and per-drum devices
  (`levels.bass`, `section.plays.bass`), → `{drawn, used}`, **only where that value was decided**; instruments
  are recorded for every appearance of every part (SongStages.cs:1012), and where the form holds a program the
  instrument is played as held (SongStages.cs:1019). A tempo taken by a ratio no option names has a `used` with no
  option (SongStages.cs:405, Sets.cs:372), which `Sets.Check` refuses as a set (Sets.cs:1080). Feel, figure and
  arpeggio are in `chosen`; the parts with notes in `plays`. A served entry belongs to a part by `entry.part` or by
  `optionsAre: "parts"` (sets.js:113 `devicePartOf`). The intro and the ending carry no values.

## 1. The cursor

The **playhead is the cursor**, as in a DAW: one line, where Play starts, remembered for Stop. No snap on the ruler.

- A **ruler** row above the Sections lane, 24 px: bar numbers at the bars' starts (`view.bars`), thinned to what fits
  at the scale, faint dividers at the sections' starts with their names where they fit ("Bridge"), a playhead mark
  moved by `tick`, and a small **cursor mark** where the cursor is while the playhead is elsewhere. It is a sibling
  before `.map-scroller` in `.map-main`, `position: sticky; top: var(--header-height)`, laid out `var(--head)
  minmax(0, 1fr)`; its track cell `overflow: hidden`, its content shifted by the lanes' `scrollLeft` (a transform), so
  it stays at the window's top with the grid scrolled down. The ruler, the scroller and the scroll row share one
  wrapper, so the ruler's and the scroll row's stickiness ends with the lanes and never covers the detail. The
  transform and the scroll row's sync are written in one `scroll` handler inside `requestAnimationFrame` (a frame's lag
  on a trackpad is accepted, and looked at once in Chrome). Its head cell holds **Lanes ▾** (§4). Stacking: lane heads
  4, the ruler 6, menus 8, the header 10.
- **The cursor** is app.js's (`cursor`, seconds), drawn by the map, so the song panel's Stop has it too. It is set by
  a click, a drag or a key on the ruler; by the seek bar (a seek is a place); by every start from a place (Play from
  here, a double click on a block, a cell, a bar or a bracket, the ⋯ menu's Play from here, Changes' Hear it, the
  message line's Hear it: `playFrom` sets it; the loop's own restart does not); and, as in Ableton's arrangement, **by
  a click on a block, a cell or a lane segment**, at its appearance's start (a bar's or a bracket's at its own; a
  click on a playing lane's empty part at the beat under the pointer), as well as selecting it. A column head places
  at its appearance; row heads, the corner, the ⋯ button, a badge, a point's handle and every control inside an object
  do not place, nor does the click that ends a block's drag (`justDragged`, map.js:4159). Set while stopped or paused, it
  moves the playhead there, so Play starts from what was clicked; **while playing, an object click sets the cursor
  only** (its mark shows it, playback goes on, Stop returns to it), and a ruler click or key seeks and plays on. A
  click that only focuses (Tab, arrow keys) moves nothing: keys select, clicks place.
- **Across a remake** the cursor is carried exactly as the playhead is, by one resolution: an edit's or an undo's
  song by `placeAcross` (the same appearance by its key, the identity or the tail's tag, the same bar and beat into it,
  from `view.bars`, so a tempo edit inside it keeps the cursor on its beat: a change A2 makes to `placeAcross`
  (order.js:229-236), which today carries it by the same seconds into the appearance, so the playhead while playing is
  carried by bar and beat too, and the page tests that assert the seconds offset are named and rewritten in A2; a
  dropped appearance to the bar before the join), a settings remake by the same share of the song; another seed sets
  it to 0. app.js resolves it as it decides its own swap (`edit !== null || goesOn`), with the map's `placeAcross`
  for an edit, and while not playing swaps the playhead to the resolved cursor when it was there, so the two never
  part.
- **Play** starts from the playhead. **Stop**, everywhere (the song panel's, the map's, the lock screen's, which all
  call the page's one Stop, app.js:2518), stops and returns the playhead to the cursor; Stop with the playhead already
  there goes to 0 and sets the cursor to 0, as Ableton's double Stop does. With the map closed the cursor is set by the
  seek bar and Play from here only, so a user who never seeks sees Stop go to 0 as now. When a song **ends** and the
  page does not go on to another (autoplay off, or the map open, where the song is held at its end), the playhead
  returns to the cursor, as Stop does (Loop as now).
- **A drag** on the ruler shows the time and the playhead under the pointer and seeks once, on release; while dragging,
  the map's `tick` leaves the playheads alone (a `scrubbing` flag in the map, as `isSeeking` is in app.js). Loop is
  left as a seek leaves it (Facts).
- The ruler's **track cell** is focusable, `role=slider` (the head cell's Lanes ▾ outside it), named "Position",
  `aria-valuemin` 0, `aria-valuemax` the song's seconds, `aria-valuenow` and the value text ("1:05, bar 33")
  the cursor's, updated when the user moves it, not by `tick`, so a screen reader is not read the time on every beat.
  Keys on it, counting from the playhead while playing and from the cursor otherwise: → the next bar's start, ← the current bar's start (or the previous one within 0.25 s of it), Home / End
  the song's start and end, each setting the cursor (and, while playing, seeking); Space plays or pauses; Shift+Space
  is Play from here (the selection), as elsewhere; L and U as in the grid.
- The seek bar's `change` handler is extracted as app.js's `seekTo(seconds)`, handed to the map beside `playFrom`.
- **Unchanged**: Space pauses in place; the overview's click scrolls.

## 2. The scroll bar and the zoom

- The lanes' own bar is hidden (`scrollbar-width: none`); Shift+wheel, trackpad and keys still scroll them across.
- A **scroll row**, a sibling after the lanes (§4), `position: sticky; bottom: 0`, with the panel's background, its own
  8 px top padding and a top border, so the space above it goes where it goes, stuck over a taller grid or not. Laid
  out `var(--head) minmax(0, 1fr)`: its head cell holds **− Fit +** (from the header; keys − = + 0 as now); its track
  cell, 16 px tall, an `overflow-x: auto` div whose inner width is `laid.width`, `tabindex=-1` and `aria-hidden` (the
  lanes scroll by keys), its bar styled (`::-webkit-scrollbar`, `scrollbar-color`) so it is drawn where the platform
  overlays bars. Its `scrollLeft` and the lanes' are kept equal both ways; a write from the lanes is ignored by the
  bar's handler within 1 px, and a drag of the bar writes the lanes', which stops following as a scroll by hand does.
- **Zoom keeps the cursor**: − and + keep the cursor's x where it is in view, the view's centre otherwise.
  The maxima agree (head + width − client = width − (client − head)).
- The overview stays the whole-song minimap at the top.

## 3. The inspector

### Gone from it

- Move earlier, Move later, Add another, Drop (`orderActions`). The block's ⋯ menu and Shift+←/→, N, Delete keep them.
- The take line's ▾ menu, the one place a part was chosen for a section's reroll. A part's take stays the ⚄ of its own
  cell (selecting the cell is choosing it, as for every cell edit). The two concerns go to the block's ⋯ menu:
  "Another take of the chord changes", "Another take of who plays", at the block's address and its switch's reach
  (`addressOf({kind: "block", column})`, the block selected first as now); their `concernLine` shows, as now, once
  such a take exists. With the order actions gone, **Enter on a block opens its ⋯ menu** on the desktop too (as on a
  phone), and so does the `contextmenu` event (a right click, ContextMenu, Shift+F10), so the menu, its form actions
  and the concern takes are reached by keyboard. The menu's disabled Drop says why ("Drop: a song needs one section",
  its title and description), and Delete on the last block says it in the message line, as the order actions did. A part's take a link holds at a section is still shown at its address and in Changes, with Remove.
  TakeTest's `FromDieMenu` cases (TakeTest.cs:95-98, 461, 466, 513, 519, 542, 572, 595) start the concern takes from
  the ⋯ menu and seed a part's section take from a link.

### A row

One line, a grid of four columns shared by every row: `[☐] Label ……… [control] (?)`, every control one width (the
column) and one height (28 px); a closed select or a label longer than its width cut with "…", the whole in its title
  and name;
at the narrowest inspector (320 px) the control column shrinks, never wraps. A **second line** only for what the user
must see (below). So a row is one line, two at most.

- **☐ Override**, named "Override ‹label›"; the column's head says *Override* once. As Parts and Settings: **ticking
  it overrides with the value shown**, **unticking removes the override**. The value shown is, as today
  (map.js:2561), the set that reaches the row or else the **drawn** value, never what plays after the rules: a rule
  that acts on a set (the last chorus's rise, the intro's) would act again on a pinned `used`; where it plays
  otherwise, the second line says "played otherwise: ‹used›". The control is **enabled while unticked**, muted, and
  **a change to it ticks the box and overrides**, as Parts' instrument
  select does. Every override is an edit like any other, in Changes and the undo. At Every, where the appearances play
  different values, the second line says so before ticking ("varies: 3 of 4 choruses play Clean"), as ticking pins
  them all.
- **The value shown, as a set**: an amount off the entry's steps is overridden at its nearest step ("the song's +0.4;
  ticking sets +0.5"); a drawn tempo, kept as a factor, is mapped to its option as `optionSelect` does, and one no
  option names leaves the box disabled, the second line saying "the song's 4:3, none of the options; pick one to override";
  the control is still a change.
  Disabled controls are only those the spec disables (the first section's key, tempo and mode: "set it at the song").
- The box's and the control's `aria-describedby` are the state (what plays, the song's choice, the second line), so
  a keyboard user hears it from either.
- **At This**, under an every-appearance override: unticked, the second line "every chorus: Clean"; ticking makes this
  appearance's own. **At Every**, where some appearances have their own: the second line "the 2nd plays its own".
  **Use in every chorus** is a button on the second line of an appearance's own override. An entry set for every
  appearance only (the meter, a drum's role) at This is "every chorus only", editable, as now.
- **Delete** and Backspace on a row or its control untick it (remove its override); on a row not overridden the message
  says "Not overridden".
- **Amounts are sliders** (energy, key, levels): `<input type=range>`, `step` the entry's, and a fixed-width
  `<output>` showing the true value, and `aria-valuetext` from `valueText` (the true value while unticked, "+0.4",
  "−2 semitones"). It commits on `change` (release or a key), its output following `input`. Pools
  stay selects, the genre's marks on their options. A switch (plays) is a select of two (Plays / Rests).
- **(?)**, named "About ‹label›", `aria-expanded`, opens a popover (Escape closes it, focus returns to it): the help,
  what may vary under it, the song's choice ("The song chose +0"), and the explanatory notes ("still rises +1 as the
  last", "×1.1 the song's"). A value a rule played otherwise shows **!** in its place, named "‹label›: played
  otherwise",
  its popover saying why, then the help.
- **The second line**, when one applies: not applied (and why); played as ‹what plays›; set it at the song; every
  chorus only; every chorus: ‹value›; the 2nd plays its own; varies: n of m; plays differently since your other edits;
  rests here; not one of Rock's; overridden at its nearest step; none of the options; your setting for every song
  (the corner); Use in every chorus; Use for new songs too; Same as before (§4); the chords' "Your own…" numerals (their `aria-live`
  dropped, their changes said in the message line).
- **Focus**: the box, the control, (?) and the second line's buttons each have a `focusKey`, so a commit's rebuild
  keeps focus where it was, as rows do now.

### The corner's song values

The same row: the box is this song's own value (written to `values`). Unticked, where your Composition setting gave
the value, the second line says "your setting for every song"; the (?) popover says the box is for this song only and
Composition for every song.

### Words

**Override** replaces "set by you" and "chosen by the song" everywhere: rows (the ticked box is the state; a row says
nothing when not overridden; no `●` in rows), option labels (" · chosen by the song" goes), the cells' `●` badge's
name ("overridden"), the cells' accessible names, the folded summaries ("Values (2 overridden)", "Facets (1
overridden)"), the corner, Changes, How this works ("Each value plays as the song made it unless you override it.").
Messages and Changes rows, one pattern, target first: "Energy in every chorus: +1, overridden", "Energy in every
chorus: override removed", "Chords' instrument in the bridge: Clean, overridden, as the chorus before it". Takes: no take says
nothing; take 0 stays **Original, kept** (`=`) with Keep the chords too; **Take 3**; **From the chorus's take 2**.
Parts and Settings' box, "Give the ‹name›", becomes **Override ‹name›**. Its title becomes "Tick to set it yourself;
untick to let the song choose it" (app.js:3017-3110). The page then uses one word for one idea.

### Resizing

A 6 px handle on the inspector's left edge, `role=separator`, `aria-orientation=vertical`, named "Inspector width",
`aria-valuemin` 320, `aria-valuemax` the window less 480, `aria-valuenow` the width, `aria-valuetext` "360 pixels",
focusable, ← / → by 16 px; the width between 320 px and the window less 480 px, default 360 px, kept in this browser
(`rmg.map.inspector`, a number; anything else is replaced by the default and said once in the console, as `keptScale`
does), as `--inspector`. Docked only (≥ 1280 px). The lanes' width follows (the ResizeObserver, map.js:5080), and at
Fit the scale is recomputed.

## 4. Value lanes

**Two kinds of lane.** The owner's "state timelines" are both of these:
- **Value lanes** (this section): the **decisions the editor can change, along the song**, one per appearance: an
  instrument, a key, a tempo, a mode, a level, a device.
- **Playing lanes** (§5): the engine's own render timelines, which those decisions and the rest of generation write.
  They change within an appearance: velocity, tempo ramps, swing, fades, filters.

Both are in the one lanes region and in Lanes ▾, the value lanes under **Values** and the playing lanes under
**Playing**. The Chords lane already shows the tempo, meter and chords as the file plays them. The chords' own keys
(the progression, `section.chords`, the chords' pace) are not lanes.

- **A lane is one view key**: an entry, or `entry.option` (a part's level, a drum's device). Labelled by the entry's
  served words, grouped by its part (`devicePartOf`, `entry.part`) or as the section's. Its source:
  `values[key].used`; for feel, figure and arpeggio `chosen`. Rhythm settings (relative to an inherited value) are not
  lanes. One formatter, `valueText(key, value)`, gives the rows' and the lanes' words (today's `sectionValueText`,
  `instrumentLabel` and the device words behind it).
- **Drawn** 20 px tall, as segments, one per appearance, placed as the blocks are: an amount as a step line, its value where it changes; a pool or
  switch as a bar with the value's word where it **changes** from the previous appearance, a faint tick at every
  appearance's edge inside a run. A word too long is cut with "…", the whole in its title and name. Where the key is
  undefined or the part has no notes (`plays`), the segment is empty with a dotted baseline (hatching means "being
  remade"); the intro and the ending blank. Marks: `●` overridden (boxed for one appearance), `!` played otherwise.
- **Where, since 23 December 2026** (the owner: "show state timelines for the instrument underneath the instrument",
  collapsible, chosen by a drop-down): each part's lanes are right under its row, the song's and the sections' under the
  column heads, folded by the row's ▾ and chosen by its ☰ or Lanes ▾, the grid and its lanes one Tab stop
  (`interaction.md` §2, §8). The Energy lane is editable by dragging and a chord by clicking. What follows is the first design:
- **Where, at first**: in **one region under the grid**, as a DAW's controller lanes sit under its piano roll: the section's
  lanes first, then each part's under its part's name, each lane with its label in the head column. The region is the
  last lane in `.map-lanes`, before the playhead (map.js:270): it scrolls across with the grid, its heads are sticky
  as the lanes' are, the playhead crosses it, its width is `laid.width`. The grid is not touched (its rows stay
  parts). ↑ from the first lane goes to the grid's last row at the same appearance, ↓ from the grid's last row to the
  first lane. A segment's accessible name: "Chords' instrument in the 2nd chorus: Clean, overridden" (or "played
  otherwise", "no value", "rests"). The region is **one Tab stop** (`role=grid`, `aria-label` "Lanes grid", a row per
  lane whose label is its `rowheader`, a gridcell per segment, roving focus; Escape to the corner and I to the
  inspector as in the grid): ↑ ↓ between lanes, ← → Home / End between appearances. The Energy lane
  stays as it is (energy as it plays); `section.energy` is a lane of its own when chosen.
- **Picking and drawing on the lane** (the owner, 24 December 2026: "picking directly on the lane (and adding ability to
  draw there) is a better thing"; before, a click only highlighted the row beside it):
  - **Picking**: a click or Enter on a segment of a pool or a switch, and a click on a chord, opens its values there, a
    menu filled from its row's own list (`openValues`): the same options, marks and reasons, an option picked being the
    row's list's change, so that a value is set in one way. Under them Remove the override and Go to its row.
  - **Drawing**: a value is dragged over the sections beside it; an amount moves by how far
    the pointer has gone up or down since the press, 120 px its whole range, and each section takes it as it is passed. A
    curve on a playing lane is at the pointer's own height (§5). At the edge of what is in sight, or past it, the lanes
    scroll on, and nothing is drawn out of sight. One change, and one undo, whatever it passes. Each
    section is set at This; one that rests is passed over, one its row would not set is left out, said why.
- **Which, since 24 December 2026** (the owner agreed that a repeated lane shows once, its place given to parts with none):
  a lane for each part that plays, its rarest change that repeats no lane before it (the same decision of another part,
  drawn the same wherever both have it), or its instrument where nothing else is left, then the song's rarest changes, ten in
  all. A lane repeats another where the two are the same wherever both have a value and it has no change the other's rests
  hide. Of 64 songs' 419 parts, 129 had no lane shown; now 5, each the riff's second row, which has none to show. A
  changing instrument shows in 29 of 32 songs, where it did in 25; 152 of the 638 lanes shown never change. What follows is the first design:
- **Which, at first**: **Lanes ▾** in the ruler's head cell, a menu button (`aria-haspopup`, `aria-expanded`), opens a checklist,
  the song's keys then each playing part's (grouped by owner, with Values and Playing under each, as §5 has it), every
  key with a value in this song but those a playing lane names as its value entry (`section.tempo`,
  `levels`, as E1's registry names them: their lanes are the playing lanes, §5; they leave the value lanes in E2b,
  where their playing lanes come, never before), each that changes marked "changes
  n times" (as drawn). A change is counted **between consecutive appearances that have a value** (the nearest earlier
  one, as Same as before reads it), so a gap where the part rests or the key was not decided is not a change, and a key
  with a value in fewer than two appearances changes 0 times; with Show all that change and Hide all; Escape closes it and returns focus to the button. The button says
  how many keys change ("Lanes ▾ 14 change"); its accessible name begins with that text ("Lanes, 14 change"), its
  description "Choose lanes"; opening it focuses its filter. **The default** is the **N keys that change least often, at least
  once**, by their **drawn** value (for `chosen` keys, which have none, what plays), ties in Lanes ▾'s order, plus
  every key the user has overridden: the rarest changes are the state changes, a value that moves every section is
  not. Drawn, so an override or a removed change does not make its lane vanish. The default lives in an
  import-free module, `lanes.js` (`defaultLanes(appearances, keysInOrder, n)`, the order and grouping passed in by
  map.js), which the page tests import as a Blob, as they do `harmony.js`. N is a calibration measured in D1: an
  explicit `Rmg.Tests.Page` report runs it over 64 served songs (`api/songs/generate` as JSON, the entries from
  `api/songs/options`, as `LinkLengthTest` does) and prints the keys that change per song, the sparse keys apart, and
  for N = 4, 6, 8 the share of songs whose default shows a changing instrument, beside the baseline "every changing
  instrument and every override"; a calibration test over the same 64 keeps a wide bound on that share, the range seen
  written beside it and here; a rule test on a few seeds asserts at least one lane where any key changes. The listing
  is `lanes.js`'s too (`laneKeys`, `songLanes`: the excluded entries, an entry's keys, a key's part, taking the entries,
  the grid's parts and who plays' entry), so that the report and the calibration measure the page's own list. A part's
  lane has no value where the part rests: as it plays, where it has no notes; as drawn, where who plays was drawn
  resting (its `section.plays.<part>` drawn value, which the view gives every appearance; where it gives none, what
  plays), so that an override making a part rest does not make its lanes vanish. Who plays' own lanes, whose value is
  the playing itself, never rest. **N = 10** (`lanes.js` `DEFAULT_LANES`, measured 21 December 2026, `LanesTest`): of
  the 64 songs 32 change an instrument, which the default shows in 8 of them at N = 4 (25%), 17 at 6 (53%), 21 at 8
  (66%) and 25 at 10 (78%), the baseline showing all 32; songs change 6 to 50 keys, a median of 17, who plays' lanes
  (the pad's changing in 50 songs, the drums' in 33) among them, the tempo and the levels not since their playing lanes
  (§5) took them (measured again for E2b, the shares as before). The 7
  missed are songs where ten keys or more change as rarely as their instrument, most often 3 to 6 times, a section's
  feel changing in every part at once often among them. 10 is the largest measured, its step gaining as much as the one
  before, and 10 lanes are 200 px under the grid. Ties broken by where lanes change (those whose change positions, the
  appearances they change at, fewer other lanes share first, then Lanes ▾'s order) were measured beside it and gained
  nothing: 8, 18, 21 and 23 at N = 4, 6, 8 and 10, so ties stay in Lanes ▾'s order. The calibration's bound: at least
  half (78% seen) of at least 16 songs (32 seen). The appearances counted are the song's order: its tail, the ending, is
  blank as the intro is, though
  the view gives it values. The user's choices are kept in this browser as `rmg.map.lanes`, `{"shown": [...], "hidden":
  [...], "heights": {key: px}}`: a key shows if it is in `shown`, or the default shows it and it is not in `hidden`; Show all that
  change and Hide all write the two sets. Read against the served entries, an unknown key dropped, a height outside 40–200 px dropped; a malformed value
  replaced by `{shown: [], hidden: [], heights: {}}` and said once in the console.
- **Selecting**: focusing or clicking a segment selects it, as the Sections lane's focus does: its appearance's cell
  for a part's key, its appearance's column head for a section's, with the switch at **This**; the inspector goes to
  that key's row through `revealRow(key, column)`: it opens the row's fold and drum tab (`drumTabOf` given the key as a
  set-shaped `{choice, option, section, at}`), selects, scrolls the row into view where the inspector is docked (by its own `scrollTop`, never the
  window's; below 1280 px selecting scrolls nothing, Enter scrolling the window to the row) and highlights it, the rows in their
  own order, **without moving focus** from the segment (`selectSet` ends in `focusGrid` and needs a set). The lane's
  This is transient: it is not written to the switch's memory (`atThis`), so the block and the head keep their own. The highlighted key is kept with the selection, so a rebuild keeps it. Enter moves focus
  to the row's control; Escape there returns to the segment. Below 1280 px, where the inspector is under the detail,
  selecting a segment (focus, a click, the arrows) only highlights its row, the window left where it is; Enter scrolls the
  window to the row and focuses its control, and Escape returns to the segment, scrolling it into view.
- **Editing**:
  - "Change it": the row's control, as any row.
  - **Delete** (and Backspace) on an overridden segment removes its override at its reach ("Chords' instrument in
    the bridge: override removed"; "Chords' instrument in every chorus: override removed" where its reach is Every).
  - **Same as before** removes a change: Shift+Delete (and Shift+Backspace) on the segment, or the button "Same as
    before (Clean)" on the second line of the row the segment highlights, offered where the value the lane shows differs
    from the nearest earlier appearance's that has one. Where this segment's own override is the change, it removes
    that override; else it overrides the segment to the earlier appearance's own value as a set (its set, or its
    drawn value, as the row's box would, never its `used`; a tempo mapped to its option as `optionSelect` does). An entry set for every appearance only is set at Every and the message says so; a
    value the row would not offer here (a misfit, a disabled row) is not written and the message says why; with no
    earlier value, "No change here". Delete on a segment not overridden says "Not overridden; Shift+Delete makes it
    the same as before".
  - "Add a change" is overriding an appearance to differ from its neighbour. An empty segment offers nothing.
  - Changes, undo, redo and the link are the existing ones (`setOf`, `commit`). After a remake, focus returns to the
    same lane (by key) and the same appearance (by identity), or the lane's first segment if the appearance is gone,
    or the region's first lane if the lane is gone.
- **Not**: a change inside an appearance (that is §5's), values the editor cannot set.

## 5. Playing lanes: the engine's timelines, edited by points

**What they are.** The state the notes are played from: 146 kinds, all listed in `daw-states.md`, 115 of them read by
the rendering. A **playing lane** is one kind, for the song or for one part. Every kind that carries a timeline or a
per-note value in a song is drawn as a lane, so the owner sees all of them, but for a kind whose value lane is its
lane (Instrument, Arpeggio, the key, whose `section.key` steps per appearance as KeyOffset does). Some
take points; the rest are drawn read-only, without handles, their reason as the lane's description. A kind is
read-only where:
- adding cannot adjust it: an on/off mark, a delay, a signed or an encoded value (Legato, the echo's delay in 16ths,
  Strum's direction in its sign, Detune's in its sign, Expression.cs:849; a wide vibrato, in scale steps);
- its effect is not held to its span (a line's register, tensions and voice leading; the key, as a chord is voiced
  from the one before it, Realizer.cs:326-338);
- it is read while the notes are realized, before any landing (Length).

A single note's own marks (a bend, an ornament, a pickup) and the notes' shape (a chord's root, a scale step) are not
lanes: single notes are out of bounds.

The lanes that take points:
- **For the song**: Tempo, Swing, Fade, Mix filter.
- **For a part**: Velocity, Timing, Tone, Pump, Tremolo depth, Vibrato depth, Filter depth, Auto-pan, Reverb and
  Chorus, each for the parts it reaches (below).

E1's report and the span rule test (E3a2) confirm the list. **What they can do** (the owner, 21 December: "if a user
wants to do something we usually don't, they should be able to"): a point is one more layer of its kind, joined by the
kind's own aggregate, so it can also start what the song left at nothing.
- **One rule for starting an effect**: a device whose settings are all drawn for every part, whatever the song plays,
  starts from a point; a device that needs a choice of kind is switched on. So:
  - **Lanes that start from nothing**: Tremolo depth (a 16th tremolo, ExpressionRender.cs:22-23, of the point's
    depth), Pump (it ducks on every pulse, kicked or not, ExpressionRender.cs:255, which the lane's (?) says), Auto-pan,
    Tone, Vibrato depth (the section's drawn width's rate and wait written with it where a note had none,
    Expression.cs:858-864; a wide vibrato stays read-only), Mix filter (MixClosed, a level stepped as a fade is,
    MixFilter.cs:107-122) and Chorus (sent wherever the reverb send is, ExpressionRender.cs:157-169). Reverb is written
    on every note (Expression.cs:1077), so its points adjust a send that is always there. Their predicate is
    *always*. They land after Expression, which writes these kinds per note with `.With` and would overwrite an
    earlier layer.
  - **Devices switched on**: the filter's kinds (wobble, squelch, opening), echo, gate and tape detune, one row per
    device and part: an entry per part, `section.effect.<part>`, a Switch whose options are the devices (built so at E3c, as
    the parts' articulations are; the view's key `section.effect.<part>.<device>`), its `drawn` whether the part plays it there, landing
    where Expression chooses its effects and playing the part's own drawn settings: `PartExpression` keeps the drawn
    gate pattern and depths whether or not the part carries them (no draw moves), and a switched echo's delay leans
    toward the part's gaps as a drawn one does (Expression.cs:796-808). A switch overrides suitability (a role, an
    instrument's traits, Expression.cs:104-107): the owner's "do what we usually don't"; but one filter plays at a
    time, a set one before a drawn one, the others kept out and told. An echo
    switched on plays the part straight there, as a drawn echo does (no vibrato, bends or slides, Expression.cs:791-817),
    which its row's (?) says. The riff's twin follows the riff's. Their rows sit in an Effects group at the part's cell,
    labelled by device ("Wobble filter", "Echo"); tremolo picking's row is relabelled "Tremolo picking". Step E3c.
    Where on, Filter depth takes points.

Tempo, Fade, Velocity and Timing play in every song; the rest wherever a point is placed. E1's report prints, per lane,
the share of songs and parts where the song itself plays it.

- **Classed in a registry**, `LaneKinds` (`Rmg.Core/Composition/LaneKinds.cs`), as the genre's options are in
  `RegistryTest`. Every kind is classed as lane, read-only, value, note or notes' shape, the last four with their
  reason.
  - **`LaneKindsTest`** fails on a kind not classed, so a new kind is classed when it is made. It also checks that a
    lane's kind is additive or multiplicative, read from a new `Aggregation` on `StateKind` that the four factories
    set (StateKinds.cs:82-150).
  - **A lane's entry** gives, as data, never on the page:
    - its name ("velocity", "tempo") and its kind, plus any kinds drawn beside it read-only;
    - whether it is the song's or a part's, and **the parts it is not for**: the drums for every expression lane, as
      their effects are sent once for the song (Render.cs:255-268); a double-tracked driven part for Auto-pan
      (Render.cs:213);
    - its words: label, unit, whether it is whole (most expression kinds are ints), and how a value reads (tempo in
      BPM, fade in percent, Timing in milliseconds). Where the shown value is not the kind's own, a sampled mapping is
      served too (velocity's sum to MIDI, through `ToMidiVelocity`), so the page has no formula;
    - **its unit's conversion**, as data: none, or seconds to beats at the tempo where the note plays (Timing, whose
      kind is in beats, Pocket.cs:87-91). It is the one conversion; the join stays the kind's own aggregate;
    - its adjustment's least, most and step (a multiplicative lane's least and most reciprocal, ×0.5 and ×2), and its
      result's domain, the least and the most the kind's value may come to, in the unit its adjustment is given in: the
      kind's own, a multiplicative kind's factor, Timing's milliseconds (Swing's 0 to a quarter of an 8ths' pair, half
      that where the song swings 16ths, whose second note a quarter of a beat late would play at the next pair);
    - **where it plays**, one of a few served predicates, asserted per lane in `LaneKindsTest`: *every note* (Velocity,
      Timing but the band's hits: stop-time hits, ensemble hits and the final chord keep their 0, as Pocket does,
      Pocket.cs:68, 87), *off its default* (Filter depth, where a filter plays or is switched on), *the song swings pairs* (SwingDelay
      above 0, not a lilt alone, Groove.cs:82, 99-102), *always* (Tempo, Fade, Reverb and the lanes that start from nothing: Tremolo depth, Pump, Auto-pan, Tone,
      Vibrato depth, Mix filter and Chorus);
    - **whom a doubled note follows** (a line lane's predicate leaves out notes marked `Doubled`, so an appearance
      where all of a part's notes double another's is not applied: "the bass doubles the riff here; its notes follow
      the riff's"): "the line" (Velocity, Timing take the source part's points, as Pocket gives a
      doubled note its source's timing, Pocket.cs:84) or "the sound" (the expression lanes take the doubling part's
      own, as its reverb send is its own, Expression.cs:634-653), as the project's rule on parts made from another's
      notes has it;
    - its landing, and whether its value is read off a timeline or off the notes;
    - whether it takes points: every lane does from E5 on, a read-only kind none, its reason its entry's.
  - **How an adjustment joins** is never written by hand: it is the kind's own aggregate, added to an additive kind and
    multiplied with a multiplicative one.
  - **The entries are served** with the options (`api/songs/options`) as an array of their own, `lanes`, beside the
    section values (whose names `SongEndpointsTest` keeps equal to `Settable`'s), so a new lane needs no page code.
- **E1's report runs early**, an explicit report over 64 songs before any page step. Per kind, it prints:
  - on how many songs the song's timeline, a part's timeline, or only its notes carry it off its default;
  - its changes per song;
  - every stage that writes it, in order;
  - for a lane, the share of songs and of parts where it plays (its predicate).

  That confirms each kind's classing and landing.
- **Three landings** (the entry's `LaneLanding`, as `SetLanding` is a set's), each where nothing after it overwrites
  the kind, the timelines edited as state before the notes and the notes' kinds after them:
  - **Song**: a stage of its own, "Song points", right after "Key changes" (SongStages.cs:307), for Tempo, Fade and
    Swing on the song's timeline. It comes after the groove is merged (SongStages.cs:430) and before Lines, Fills and
    "Expression choices", so every stage that reads the tempo reads it as played. The swing is read as played by the render alone: a choice of
    the whole song's, the echo's delay, reads the song's own (E5).
  - **Mix**: a stage "Mix points" right after "Mix filter", which rewrites the song's MixClosed (MixFilter.cs:122),
    before "Levels" and "Notes", as the mix filter is state and needs no notes.
  - **Notes**: a stage "Points" after "Expression" and before "Hook intro" (SongStages.cs:354-355). It adjusts each
    realized note in the point's span, where its kind plays there, by the kind's own aggregate, clamped to its domain (a
    note already outside it never moved against the point's way);
    Velocity through `RealizedNote.WithVelocity` (RealizedNote.cs:15), its sum.

  Every writer of these kinds runs before its landing, and the landings draw nothing. Each is `CanSkip: true` (it only
  edits the song, so a test may leave it out), and returns the draft as it is where the song has no points. A landing
  writes a timeline item only where the clamped difference changes, so a held point adds none (the hook intro's
  `Still` rejects any item in its stretch, SongStages.cs:1173-1174). Each records what it adjusted from on `SongDraft`,
  the unadjusted steps and Velocity's sums, for the view to serve, since merged timelines keep no layers once made;
  and its not-applied reports on a `SongDraft` field, merged into `Edits.NotApplied` where `Overridden` is
  (SongGenerator.cs:100). (The three landings rejected in v8 put a part's points before the
  notes; these keep every part's after them.)
  - **Clamping**: a timeline lane's result is clamped by its stage. The stage reads the merged value at every change of
    the base timeline and of the point's own steps, and writes the clamped difference as its layer. A Fade where the
    base is 0 stays 0. Nothing after it adds to the kind (E1's report).
- **What else is made from the notes**:
  - **Doubled notes** (copied onto the doubling part's track, marked `Doubled` with their source's role,
    LineDoubling.cs:385-427) take the points of the part their lane follows, at the copy's own place (an echo or an
    imitation a bar later takes the source's points where it sounds). The riff's twin, all of whose notes are the
    riff's, takes the riff's Velocity and Timing and its own sound, so its Velocity and Timing lanes are read-only,
    their reason "follows the riff's".
  - **The ending's notes**, the final chord, play in the sound their part last played in (Expression's steady kinds), so
    they take, per lane of that sound, the adjustment their track's last note before the ending took: a Reverb point on
    the last appearance is still heard on the final chord. From E3d the ending takes lists of its own, added on top of
    what its notes carry (a +10 Reverb point at the ending over a +40 on the last appearance plays +50), so that a list
    the ending does not apply, its first point after the chord is struck, changes nothing; its line's lanes (Velocity;
    Timing spares the final chord, a band's hit) take points there only so.
  - **The hook intro** is made after the landings, from its chorus's realized notes, so it plays its chorus's notes'
    points, as a part made from another is treated as its source.
    - Song-timeline points at the chorus (Fade, Mix filter) are not quoted, and the hook's report says so. The hook
      intro is the intro bracket: from E3d, its own Fade and Mix filter points apply, and its Tempo, Swing and part
      points are not applied (above).
    - A Tempo point that makes the tempo **move inside** the chorus's quoted stretch stops the
      quote (SongStages.cs:1173-1178). It is reported as a set a rule plays otherwise is: "The hook intro is left out:
      the tempo moves in the chorus's first bars". A point that holds still from the stretch's start does not move it,
      but the intro quotes its chorus only where the chorus starts at the intro's tempo, as it does a drawn section
      tempo (`HookQuote.TempoAlike`): the quote copies the chorus's realized notes, their timing in seconds made at the
      chorus's tempo, and the intro's tempo is the song's, which a stage after the landings may not write. So a held
      ×1 keeps the quote, and a held ×1.1 from 1:1 leaves it out as "the chorus starts at another tempo than the intro".
  - **Silent start** and **a riser** are made last (SongStages.cs:356-357). A held first note pulled into the intro
    keeps its own place's points, as a later copy does. A riser takes its carrier's note's velocity, adjustment
    included (Risers.cs:32-47), and is left out of its carrier's lanes.
- **Served**: the view's `lanes` (`SongView.Lanes`) gives each lane, the song's and each playing part's:
  - the **played** value, as steps `[seconds, value]` merged where equal;
  - where the user's points change it, the **unadjusted** steps too;
  - Velocity's unadjusted sum at each step, so the page shows a point's effect in MIDI through the served mapping: a
    note served at MIDI `v` and sum `s` plays at `v · mapping(s + adjustment) / mapping(s)`, exact, as every other
    factor of its loudness (a chord's softening, a mute, a slur) multiplies it; the mapping is continuous, 127 times
    `ToMidiVelocity`, not rounded to a note-on's whole steps.
  - A part's unadjusted steps are read off its notes as "Points" was handed them (`Song.UnadjustedNotes`), each played
    note found there by its place and pitches (`LaneViews.Restored`); a note a stage after "Points" makes or moves, the
    hook intro's quote of its chorus or a note "Silent start" moves, is found by neither and counts as it plays, its
    chorus's points and all (E3b1).

  A timeline lane's value is the timeline's (`common.GetEffectiveStateMapAt` for the song's lanes, the part's track
  timeline merged on it for a part's). A notes lane's value is read off the
  part's realized notes, at each note's onset, the median where several start together. Velocity's is each bar's median
  MIDI velocity of the part's notes, the stems being the notes themselves; Timing's and the Length kinds' are each
  bar's median too (E2a's review), as they zigzag from note to note (the pocket plays each drum's role at its own
  offset, and a note's length follows its gap), so that a step at every note would draw noise, not a level. A lane
  that follows the line leaves out notes marked `Doubled`, whose source's they are. Steps are placed in seconds as the
  song sounds, swung, through the tempo map summed once a song.

  **Which lanes are served**: a lane whose predicate is *always* on the song and on every part it is for (a part the
  song gives no tremolo still has a Tremolo depth lane, flat at nothing); any other lane where its kind plays
  somewhere in this song, or a section's Effect switch turns it on; every read-only kind read-only. A cell where it does
  not play has the dotted baseline. So a straight song's Swing lane has no handles, its reason "This song does not
  swing".

  A size report over 64 songs prints the view's size with lanes, and a calibration test keeps a wide bound on it, the
  range seen written beside it. Seen at E2a after its review (21 December 2026, `LaneViewsTest.SizeReport`): the
  lanes' JSON 17 to 88 KB a song, median 43 KB (gzipped 4 to 22 KB, median 10), beside the rest of the view's 180 KB
  (12 KB gzipped) and the MIDI's 71 KB in base64, some 3,400 steps a song, Velocity, the accents, the Length kinds and
  the register the most; `LaneViews.Of` takes a median 37 ms a song with 64 made at once. The bound is 1 MB a song
  (`TheLanesServed_AreKeptToASize`).
- **Drawn**, as a DAW's trim automation is drawn:
  - Each playing lane is 40 px tall, and a lane can be made taller by dragging its bottom edge (kept in
    `rmg.map.lanes`).
  - **The played value** is a step line on its own scale: the unadjusted range, widened by the points the song has
    and padded, rescaled once on a commit and never during a drag, so the ritardando's steps and a part's louder
    choruses read; a step of the smallest the lane serves is at least 2 px where the lane's height has room for it, the
    padding a tenth of the range either way, less where that would crowd it, none where the range alone does (E2b,
    `playing.js` `scaleOf`: a bass's Velocity, a range of 46 MIDI (55 to 101, its notes') beside a smallest step of 0.5, needs
    190 px). The unadjusted line is drawn faint under it where points change it (E3a1 serves the unadjusted steps,
    E3b1 draws them; before points there is none to draw, the played line being the unadjusted one). A run of steps no farther apart than a 16th (a glide, rubato) is drawn as a
    line through them. Velocity's line, its stems and its unadjusted line share one scale, in MIDI through the served
    mapping.
  - **The points** are drawn on the adjustment's own axis, over the played line: 0 or ×1 at the lane's middle, the
    least and the most at its edges (a multiplicative lane's axis logarithmic, its least and most reciprocal). An
    appearance's own points are filled handles; points it plays from its section's every-appearance list are
    hollow. A point's handle sits at its adjustment, so a drag maps pixels to the adjustment
    alone, whatever the played value does under it. A hold is a flat segment and a glide a slope. A handle's title
    gives both: "×0.90 (100 BPM here)".
  - **The stems** are the part's notes as the page reads them from the song's MIDI, its own channel's, so doubled notes
    and a riser's are among them, while the line, a lane that follows the line, leaves them out (E2b). The per-note
    sums E3's points scale a stem by (`v · mapping(s + adjustment) / mapping(s)`) are left out (E3b1): served, they
    took the lanes past their size (30–168 KB a song against 17–88), and nothing would read them, as a drag shows its
    handle and its points' path and commits on release, the stems redrawn from the song made. They are served with a
    live drag preview of the stems, if one is ever built.
  - **The head** shows the label and the played value at the playhead while playing, at the cursor otherwise.
  - **The (?)** says what the line is and what the points are; on Velocity, that the line is the part's level and the
    stems what each note plays.
- **A curve drawn** (24 December 2026): a drag on a lane that takes points draws its adjustment along the song, on the
  points' axis. On release it is set as points at the beats it passes, as few as keep its shape within 4% of the axis
  (`fewestPoints`), each gliding from the one before, the first stepping to it; the points under it go, and what
  plays beside it stays: a glide it cuts into is held by a point at the beat before it, and at the beat after it what was in
  force is put back, so that a dip drawn in bar 3 leaves bars 2 and 4 as they were. As the song is made again meanwhile, it
  keeps its place in its sections. A list for each section
  it passes, one change. Escape drops it.
- **Points are sets.** A lane's points in one appearance are **one set**: its choice is the lane, per part where the
  lane is a part's (`lane.velocity.bass`, as `rhythm.<part>` names a part's entry); its kind a new `SetKind.Points`;
  its option the appearance's point list, spaced, as `SetKind.Degrees` carries chords' degrees:
  "1:1:+0.3 3:1:+0g". Each point is bar:beat:adjustment, `g` for a glide, the bar and beat within its appearance.
  - **Addressing**:
    - a set's address is unchanged (section, choice, appearance), so Changes, undo, redo, the link, `Check`,
      not-applied and the switch's This and Every come with it;
    - an appearance's own list **replaces** its section's every-appearance list there, as any set's own value does
      (Sets.cs:280-288): `SongSets.Points` resolves the lists per appearance by the same rule, addressed by section and
      choice, never by option, carried through `At`, and `PointsAt(appearance)` is what the three landings read;
    - tail repeats and a fade are `Appearance`s already (Takes.cs:66-71);
    - **the intro and the ending brackets** take points too (the owner, 21 December), as the engine has them: the
      count-in or the hook intro before the first section (an entries intro is played as the first section, so its
      points are that section's: the first section's lists land over its window before the first section too, as every
      stage treats what is made from a section as its source, and a list in the intro bracket of such a song is not applied,
      "the intro plays as the first section: its points are its"; the intro bracket is the count-in, and whatever other
      intro is not made from a section), and the ending's final chord after the last (a fade's or a strip's tail is its appearances already,
      so its points are theirs). A point list's **place** is typed: an appearance, the intro bracket or the ending
      bracket (`Set.Bracket`, its section 0 and its appearance none, `Check` refusing either beside a bracket and a
      bracket on any other set). Only the point sites meet it, as point lists are kept apart from the sets (below):
      `SongSets.Points` and `PointsAt` an appearance's, `PointsIn` a bracket's, the landings, `Check`, the page's
      `points` and the request's sets, among which a list in a bracket is sent by `bracket` in place of `section` (built
      so at E3d: the lists already rode among the request's sets from E3a1, so a request array of their own was left
      out), so no set's section changes meaning. A bracket's bars count from its start, the intro's in the song's first
      meter, as the view's bars do, the ending's in the last section's. A bracket has no This and Every. A list at a
      bracket the song does not play is not applied, whole, said on its bracket ("the song has no intro now", "the song
      has no final chord now"), the rule one (`SongEnds.NotTaken`), served on each lane of the view for the page's cells. At the hook intro, Tempo and Swing points are not applied ("the hook intro plays its
      chorus's tempo", "… its chorus's swing"): moving the tempo there would drop the quote (SongStages.cs:1173-1174), and
      the intro swings under its chorus's own Swing lists, so that it stays what it quotes; and a part's points are
      not applied ("the hook intro plays its chorus's"); Fade and Mix filter apply. A tempo point at the ending
      multiplies the song's ritardando there, so the final chord slows further; a song's fade has no final chord to meet
      one. The words follow interaction.md §1's bracket names: "in the count-in", "in the hook intro", "in the ending".
      Step E3d.
  - **Where the point lists live**: the `SongSets` constructor puts `lane.*` sets into a property of their own,
    `Points`, so `All`, the given sets' dictionary and every reader of them (some 25 sites, `SectionValuesOverridden`
    among them, SongGenerator.cs:211-221, and the 21 `Settable[...]` lookups) never meet one. `RegistryTest.Landings`
    and `EveryEntryRecorded` are untouched. The sites that do meet them are named in E3a1: `Check`, a Points branch
    before its `Settable` lookup (Sets.cs:1080, 1101), refusing two points at one place too; `FormEdits.AddressOf` and
    `Edit` (FormEdits.cs:42, 92), which deduplicate a drawn set against the given ones and address a lane list without
    its option (a list follows its appearance by its identity, as every set does); and the
    not-applied reports, with the lane's part parsed from its choice ("the song has no bass", SongDecisions.cs:759-762).
  - **The point list's grammar**, one, shared by `Check` and sets.js: points spaced, each `bar:beat:value`, bar a whole
    number from 1, beat a number from 1 in quarters (`3:2.25` is the 2nd beat's second 16th), value a signed decimal
    for an additive lane and a plain decimal factor for a multiplicative one (`1.1`), `g` after it for a glide.
  - **The page** keeps point lists apart too: a `points` array beside `sets` in the edit state, in `commit`, undo and
    the link, joined only in `setsRequest`, so map.js's `getSets()` readers (`setChangeRows`, `columnRead`'s `hasOwn`,
    `hasSetAt`, a cell's "remove its edits") never meet one; Changes reads both. sets.js parses a lane's choice (`laneOf`, `lane.<name>[.<part>]`) against the served `lanes`, reads
    and writes the list in a "points" case of `isEntryRead`, `readSets` and `setsRequest`, and the link's ceiling is
    re-measured (LinkLengthTest).
  - **The value is an adjustment** (the owner, 21 December): added to an additive kind (velocity +0.3) or multiplied
    with a multiplicative one (tempo ×1.10, fade ×0.5).
    - **Why**: every kind classed lane is added to or multiplied by its layers (`LaneKindsTest`), so a point is one
      more named layer, "Points", beside the engine's "Lift" and "Rubato". It keeps its meaning after a remake.
  - **How long it holds**: every appearance starts unadjusted (0 or ×1). A point holds to the next point in its
    appearance or to its end. A glide reaches its point in 16th steps (Swing's in pairs) from the previous point, or
    from the appearance's start, a straight line on its lane's axis: even steps on an added lane (velocity, Mix
    filter), even ratios on a factor's (Tempo, Fade), value × (target / value)^t. A point added after another in its appearance glides by default, as two breakpoints
    ramp in a DAW, and so does one added before a gliding point, so that a point added under a ramp leaves the line as it
    was;
    G toggles it. A point moves with its appearance and never holds past it when the form is edited.
  - **Across a boundary**: a crescendo into a chorus is a glide to a point at the verse's last beat, then a point at
    the chorus's start.
  - **Not applied**, with its reason, rather than refused, on the set: a list applies the points that fit and plays
    them, and its note counts the rest:
    - points past its bar's end or its appearance's end, as a section's length or meter edit can leave them ("1 of 3
      points past its bar's end in the bridge", "1 of 3 points past the bridge's end"), and a point at another's place
      ("1 of 3 points at another point's place in the bridge"); a list for every appearance names the one that was
      short ("the 2nd chorus");
    - a list where its kind does not play there ("no filter depth plays in the bridge"), where every note of its part
      doubles another's ("the bass doubles the riff in the bridge; its notes follow the riff's"), where its part plays no
      note there, or none from the list's first point on, on a driven guitar played twice for Auto-pan, or on a part the
      song leaves out. Each carries how many of the list's points it leaves out, all of them where the list plays on no
      note (`NotApplied.Points`).

    `Check` refuses only a negative or non-number place, a kind that is no lane, a read-only one, a part the lane
    is not for, the riff twin's Velocity and Timing ("follows the riff's"), and a value outside its least and most.
  - **No draws**: points draw nothing. A song with no points gets no layer and is made as now: 0 of 256, the
    fingerprint test its guard. From E3a2, the edited corpus draws point lists after its sets (`FormEdits.DrawPoint`),
    for the song's lanes and the lanes of the parts the traced song plays, the riff twin's line lanes left out, each lane's chance from a stream keyed by its name and, for a part's lane, its part's role, as a 64-bit key, so a lane that starts taking points (Swing at E5) leaves the
    others' draws as they were. Each such commit counts "n of 64 edited changed" and prints the share of drawn lists
    applied.
  - **The span rule**, a rule test in the suite: for every lane that takes points, on two seeds per lane where its
    kind plays (scanned through `TestCorpus.Get` from 1, failing if none is found in 200, so a lane never met fails
    rather than passes), a point at its least and at its most, in one appearance where the kind plays:
    - the song renders without throwing;
    - inside the span, what the lane moves changes where the clamped result differs from the unadjusted one: the
      onsets in seconds for Tempo, Swing and Timing; the controllers, bend and velocity in force at the notes' onsets
      for the rest;
    - outside, every note's onset in beats, pitch, and controllers, bend and velocity in force at its onset are
      unchanged: before the appearance and from one bar after it. Left out: the hook intro's window, [0, the origin
      less a bar), which quotes a chorus; risers (`Risers.IsRiser`), which follow their carrier's adjusted note
      wherever it is (Risers.cs:39-44); and for Tempo, the same section's other appearances, as the tempo is
      read while the song is made and a section decides some things from every play of it (BrokenPulse lays a
      section's pulse at the fastest any play goes, BrokenPulse.cs:97). So a Tempo point re-composes its section a
      little, as a tempo edit does; a named test shows it, a ×2 point at the 2nd chorus moving the 1st chorus's
      broken-chord pulse and nothing else there. The song's one echo, its length and whether it is heard once, is
      unchanged for every lane.

    An explicit run of the same over 16 songs per lane prints the range seen.
  - **Nothing writes after a landing**, a rule test over the edited corpus: no stage after a landing changes that
    landing's kinds. Before and after each later stage, it compares the notes present in both (the same track, onset
    and pitches) and the timelines; notes a stage adds or removes (Hook intro's quote, Silent start's restrikes,
    risers) are out, so a stage added later that rewrites a kind on notes it keeps fails.
  - **Messages and Changes**, in §3's one pattern, a bar named within its appearance. The message names the point:
    "Bass velocity in the bridge, bar 3 beat 1: +0.3, point added". Changes has a row per list: "Bass velocity in the
    bridge: 3 points", "Bass velocity in every chorus: points removed".
- **Editing with the mouse**, as in a DAW:
  - **Which list an edit writes**: the list the cell plays, at the inspector's switch. A press or click in the
    already-selected cell keeps the switch as it is; only a move to another cell resets it to This. Where the appearance has its own, that one, at either. Where it plays
    its section's every-appearance list, the first edit at This copies that list into the appearance's own, then
    edits it, in one commit, the message saying so ("points set here only, copied from every chorus's"); at Every it
    edits the section's list. Where there is none, at This the appearance's own. Removing the last point of the
    section's list at This does nothing and says so ("The 2nd chorus plays every chorus' points: remove them at
    Every"), as an appearance's own list is never empty.
  - A click on a playing lane's empty part places the cursor at the nearest beat (§1), the snap Add uses, moves the lanes grid's focus to that
    cell, selects the lane and its cell, and clears the point selection.
  - A **press on a handle** moves the grid's focus to its cell, selects the lane, the cell and that point, and never
    places the cursor. Drag it up or down
    for its adjustment and along the lane for its place, within its appearance, snapped to the beat (Shift: a finer
    grid, the 16th; snapping and labels follow the meter's beat, eighths in a /8 meter, written in quarters). The value
    rounds to the entry's served precision; Ctrl or Cmd steps it by the entry's step. A drag is held between its
    neighbours. It commits once, on release.
  - A **double click** on the lane's empty part moves the grid's focus there and adds a point, snapped as a drag, at the adjustment in force, and
    selects it; a double click on a handle removes it. A double click on a value lane's segment plays from its
    appearance, as a block's does.
  - **The selected lane and point** are kept with the selection (the lane by its key, the point by its bar and beat,
    its new place after a drag), as §4's highlighted key is; selecting anything that is not a playing lane's cell or
    handle clears them. So they survive the remake each commit makes, and the
    inspector follows the selected lane, not focus.
  - **Delete** removes the selected point. With none selected it says "No point selected", and where the cell has
    points "No point selected: press one, or double click it to remove it" (E3b1); E3b2, which brings the row, adds
    "untick the row to remove them all". **G** turns the selected point's glide on or off. Both act only on a point in the focused cell's lane.
- **Editing with the keyboard and the inspector**. The lanes grid (§4) holds both kinds in one order, the same as Lanes ▾'s: the song (its values, then its playing lanes),
  then each part (its values, then its playing lanes).
  - **Cells**: every lane's gridcells are its appearances, plus the intro and the ending. A value lane's intro and
    ending cells are empty but focusable, so ↑ and ↓ always have a target; a playing lane's take points from E3d, read-only before it. The grid
    and its lanes are one Tab stop (since 23 December 2026).
  - **Selecting**:
    - Focusing a cell selects as a value lane's does: a part lane's appearance cell, a song lane's column head. For
      the intro and the ending, it selects the bracket's nearest block; from E3d, its Playing block is the bracket's.
    - **PageUp / PageDown** in a cell select its previous and next point. Alt+arrows stay the browser's Back and
      Forward (interaction.md §8).
  - **The inspector's Playing block** is the same for every playing lane, at the inspector's top, for the selected lane
    and cell:
    - **The row**, under a column head of its own, "Points" (not §3's Override: points adjust): `[☐] Bass velocity
      [slider] (?)`, the box named "Points set here: Bass velocity". The box means "this appearance has its own points" (at
      This) or "every chorus has points" (at Every); its second line counts them, or says "every chorus: 2 points"
      under This, or "varies" at Every, as §3's rows do.
      - Ticking it copies the list in force (every chorus's, at This) or, with none, adds one point at the
        appearance's start at 0 or ×1.
      - The row's slider is shown while the list is empty: a change adds a point at the appearance's start and ticks
        the box in the same commit. With points, each has its line.
      - Unticking, and Delete on the row, remove the set (this appearance's points, or every chorus's).
    - **Its points**, one line each: "Bar 3 (57), beat 1 [place stepper] [slider] [☐ Glide] (Remove)", the song's bar,
      as the ruler reads it, beside the bar within the appearance. Delete or Backspace on a line or its controls
      removes that point, as its Remove does; a point added between two keeps the next one's glide. The place stepper is
      snapped as a drag is, and focusing a line selects its point.
    - **Add a point at the cursor** adds a point at the adjustment in force, as a double click does, and selects it,
      moving focus to its line. It is disabled, with its reason as its title and its description (`aria-describedby`), when the cursor is
      elsewhere: "The
      cursor is not in the bridge".
    - **Enter** from the lanes grid goes to the selected point's line when a point is selected, to the row otherwise.
    - **Where a value entry sets the same thing** (Tempo's `section.tempo`, Velocity's `levels`), a link to that row,
      its row's label and its value in its own units, "Tempo: ×1.10 ↗", "Bass' level: 0.6 ↗", the arrow not read out, read at the inspector's This or Every. It reveals the existing row (`revealRow`), never a copy.
    - **Shift+Delete** on a playing lane says "No change here": Same as before is a value lane's.
  - **One lane per thing**: a value entry named by a playing lane is not a value lane of its own (§4), from E2b on,
    E1's registry naming them. Its edits show on the playing lane's curve, and an overridden value entry shows its
    playing lane by default.
- **Which are shown**: Lanes ▾ groups by owner, the song, then each part, each with Values and Playing.
  - **The filter**: a field at the top matches the full path ("Bass › Playing › Velocity"). Ticking keeps the
    filter; Escape in a filter with text clears it, and in an empty one closes the menu.
  - **What a playing lane shows in Lanes ▾**: its range ("84–120 BPM"), not a count of changes. Show all that change
    acts on the Values only; Hide all on everything the filter shows.
  - **The default**: a playing lane shows when it has the user's points, its value entry is overridden, or, for the
    song's lanes of a kind that takes points (not the read-only Swing pair, Lilt, Waltz or Stroke, nor a straight song's
    Swing), its played value moves inside an appearance of the song's order, its tail left out as the value lanes'
    default leaves it (a tempo ramp, a fade). That is data, not a named lane. It is apart from the value lanes' 10
    (§4), and adds to them. Measured over the report's 64 songs (21 December 2026, `LanesTest`'s explicit report): Tempo
    shows in 9 (its ritardandos and ramps), no other lane in any (a fade moves only in a song's tail, the ending), so a
    song shows 0 or 1 playing lanes by default, and the lanes' region, 20 px a value lane and 40 a playing lane, their
    gaps and the parts' names aside, is 120 to 240 px, a median of 200.
  - **Kept**: the choices are kept in `rmg.map.lanes`, a playing lane's key `lane:<name>` or `lane:<name>:<part>`.
- **Choice points: the instrument at any beat (E6)** (the owner, 21 December: "isn't an instrument a state? If so I
  should be able to add a point at any time"). It is: the part's `Instrument` state places its lines
  (`Registers.WithinInstrument`), and each note's `Program` is what sounds, the render sending a program change wherever
  it differs from the one before. Both come from one plan, `InstrumentsOverTime.Plan`, a `SectionInstrument` per
  appearance, which "Instrument plan" makes, "Instrument choices" writes as state, and "Instruments" plays on the notes.
  The engine as built (E6a):
  - **One mechanism**: a part's list of choices in an appearance, `lane.instrument.<part>`, its points `bar:beat:option`, an
    option the part's instrument entry's or `own`, the appearance's own ("5:1:drawbarOrgan 7:1:own"), is laid over the plan
    as `SectionInstrument.Points`, read through one `SectionInstrument.At(play, position)`. `Plan` runs once an appearance, as
    without points: a point's program is given, so no rule of the plan's has anything to decide of it. `Check` refuses a `g`,
    an option there is not, the drums and the riff's twin, which follows the riff's. This and Every are any list's.
  - **Beside the section entry's set**: the set stays the plan's, what plays before the first point and from an `own`. A point
    at 1:1 wins over it, told on the set, and the entry's record (`PartProgram.Used`) is what the appearance starts on.
  - **The user wins**, as the owner's "do what we usually don't" has it, and points draw nothing. A point is a layer at
    `StateDepths.SectionTrack`, deeper than the form's, written for the part's own instrument too, so it plays over a form's
    hold; it plays beside a part kept apart, which does not move; a soloist plays its solo on it; and it plays plain, with no
    variant. The first two are told as notes, and recorded (`TracePoints.InstrumentPoint`).
  - **Every reader asks at the place it decides** (`SongDraft.ProgramAt`): a strummed figure per bar, given up where the bar
    starts on an instrument that strums none and taken up where it starts on one that does; the bass under a driven riff per
    phrase; a line's stacked notes where it would stack them, refused, by that instrument, only where none of them stacks;
    `ArticulationChoices` and `Apply` by the note's stretch. What is decided for a section or the song is decided as planned,
    without points, so that a point changes its stretch alone: whether a last return is raised an octave, whose pointed notes
    are sung as written, and their copies with them; the broken chords' slots and pulse (`SongDraft.AsPlanned`); and the
    song's insertion effect (`SongDraft.PlannedPrograms`).
  - **Each play of an appearance**: points are placed against each play's own span, so an entries intro's window and a hook
    intro play their source's; the ending keeps the last in force, so the final chord is voiced and played on it. No bracket
    takes a list, and `SongEnds.NotTaken` says why.
  - **A note sounds the instrument in force where it is struck**: one sounding over a point rings on in its own, and a chord
    pushed ahead of a point plays the old instrument, placed for the new one, as at a section's start.
  - **Not applied**, told by "Instruments" once the notes play (`LanePoints.TellChoices`): a list where the part plays no note,
    and each point naming an instrument the part strikes no note on before the next, or only in another part's sound ("1 of 2
    points where the chords strike no note before the next in the bridge").
  - **Classed**: `Aggregation`'s third value, lowest layer wins, and `LaneKinds`' class *choice*, its entry in
    `LaneEntries.Choices`, apart from `All`, whose readers read numbers.
  - **What else a point moves**, all of it what is made from the part or the part's own sound: its copies and its twin; the
    bass, under a riff pointed to a driven guitar or off one, in the phrases that start there; a carried echo, heard on single
    notes a point leaves of a stack; a guitar's one pinch a phrase, on another held note of it; and a driven guitar given
    anywhere doubles the part's channel for the song, which drops its auto-pan, as a section's switch does.
  - **Its span**: voices are led per instrument range for the whole song, so an instrument change re-voices that part's chords
    after it, as an appearance's own instrument already does; a line's notes keep their pitches. The span rule compares every
    other part whole but for the above, and the part's own onsets, velocities, programs and, a line's, pitches outside the
    stretch. Of the chords' notes outside it (64 songs, bars 3 and 4 of one appearance, `RevoicingReport`), 0.1% are placed
    otherwise on the organ, the strings or the piano, 0.7% on a clean guitar or a flute. The key, read-only for this reason
    (above), stays read-only, as its points would re-voice every part.
  - **No draws**: 0 of 256; the edited corpus draws choice points on its own stream, counted.

  On the page (E6b), as built:
  - **One lane, one editing model**: the Instrument value lane keeps a value lane's mouse and keys on its segments (§4). Its
    points after 1:1 are ticks on it, the instrument from there written after each and in its title; a press on a tick selects
    it and a drag moves it along the lane; the Playing block, beside the Instrument row, lists every point, the one at 1:1 too,
    so that it can be stepped later, with a select in place of the slider and Glide, and "Add a point at the cursor" adds one at
    the instrument in force, the cursor placed by the ruler or a playing lane. Its box ticked with no list starts one with the
    appearance's own at 1:1, which changes nothing heard, so that a point is added without the cursor. With a tick selected,
    Delete removes it and G says "A choice point holds"; a click on the segment selects no point. The keys table has its row.
  - **Beside a tick**: the segment after an appearance whose last point leaves another instrument is worded as a change. The
    lane shows by default where it has points. At the part's cell in the grid, the Instrument row says "2 points change it
    along the bridge, on its lane", those after its start, the block being the selected lane's alone.
  - **What the server says** of a list, its left-out points and its notes (over the form, beside a part on the same
    instrument), is on its ticks and in its block, and the left-out in Changes. The server gives each reason and note its
    appearance, by its place in the view, and its points, by bar and beat, none for the whole list (`NotApplied.At`,
    `Overridden.At`), on every lane's list, the numbers' too; so each cell says its own appearance's, and each handle or tick
    its own point's or the whole list's. `NotApplied.Points` counts the points that play in no appearance, so that a list for
    every verse whose part rests in the 1st alone is applied, saying where it is not, and only one that plays nowhere is under
    Not applied.
  - **Where none is taken**: the intro's and the ending's cells say "Chords' instrument: the intro takes no points, the
    sections do", in the block. The drums and the riff's twin have no Instrument lane or row, and a link's list for them is
    kept unused (`laneOf` takes a list of choices only for a part with an instrument entry).
  - **Where the ticks come from**: the page's own lists, as a playing lane's handles do (`listAt`, `placedPoints`, which leaves
    out what does not fit, map.js), so no stretch is served: the plan stays on `SongDraft`, and `TracePoints.InstrumentPoint`,
    which leaves out `own` and silent stretches, is the tests'. The one thing the lists cannot tell is what `own` plays where a
    point at 1:1 hides it, as `values["section.instrument.<part>"].used` is what the appearance starts on, and its `drawn` knows
    neither the set nor a set of another part's that moves it. "Instrument plan" records it beside `Used` (`PartProgram.Own`,
    `SectionValueTrace.Own`), `SectionValueView` serves it as `own`, left out where it is `used`, so that a song with no point
    at an appearance's start is served as before.
  - **The options**: `api/songs/options` serves `LaneEntries.All.Concat(LaneEntries.Choices)`. The two are not merged:
    `LaneViews`, `LanePoints` and the drawn lists read `All`'s kinds as numbers. `LaneOption.Of` gives a choice's
    `join: "choice"` and `readOnly: false` (`IsLane || IsChoice`), its numbers none as they are nullable already, and no
    `valueEntry`, which would drop the value lane it is edited on (`isLaneEntry`, lanes.js). No playing lane appears, as
    those are the view's (`playingLanes`). Its options are not served again: every part's instrument entry names all 128, which
    the page has as `programs` (sets.js) and labels by `instrumentLabel`; `own` is the page's word, "The section's own (Piano)",
    the name of what it plays there.
  - **The grammar**: `laneOf` (sets.js) returns the lane once served as no read-only one. `pointsOf` and `pointsOption` branch on
    `entry.join === "choice"`: the same place, then an option of `programs` or `own`, no `g`, each point's `value` the
    option; `adjustmentText`, `putPoints`' message and Changes' row say its label. Before that, a link's list is kept unused.
  - **A segment whose list has a point at 1:1** that names an instrument (one of `own` hides nothing): what is heard is the
    point, and the entry's set beneath it is not, so the segment and its row act on the point: the row's select writes the
    1:1 point through `putPoints`, and Delete and the row's box unticked remove it, the set or the drawn heard again, which
    a second Delete then acts on. A set written there would be told "its points play the organ from its start" and change
    nothing. `laneMeant`, which Same as before and the `!` read, takes the 1:1 point first, and Same as before writes a
    point where the segment has one. An inherited list's is `pointsTarget`'s: at This it is copied first, and its last point
    is taken out at Every, as the message says already; but Same as before at This, where that point is all there is, writes
    the earlier instrument in a list of its own. With no point at 1:1, all of these act on the set, as now.
- **Swing along the song (E5)**. The engine sets swing once, for the song (Groove.cs:396-402), and reads it once, at
  0, through `Render.GetSwing` (Render.cs:350-372), which builds the `Swing.Spans` (declared at Groove.cs:76) and is
  called by Render and by "Expression choices", before the notes (SongStages.cs:932). E5:
  - makes `GetSwing` build the spans from the SwingDelay timeline as (Start, Origin, Warps), each span's group origin
    its section's start, so odd meters' warps and lilt or waltz bars do not shift;
  - snaps swing points, and steps their glides, to pairs;
  - has every reader of the swing at a place use it, but a choice of the whole song's.

  The song's drawn swing (`song.Swing`), which generation reads (SongGenerator.cs:400-402, SongDescriptions.cs:174),
  stays the song's. No song changes: the engine's swing timeline holds one value. The Swing lane's points adjust
  SwingDelay by adding, only where the song swings pairs (SwingDelay above 0; a lilt alone is not). Lilt and waltz are drawn beside it read-only.

  As built:
  - A point plays from the start of the pair it falls in, and a second point in one pair is not applied; a glide steps at
    every pair's start. So a pair is swung by one value, its ends stay on the beat, and the time neither jumps nor turns
    back where the swing changes; every bar keeps its seconds.
  - Not applied, whole: a list in a song that swings no pairs ("the song does not swing"), and one where the section's
    meter holds none ("no pair swings there, as its meter groups its notes otherwise"), which the page says up front, by the server's
    words (the lane's `noPairs`).
  - A hook intro swings as its chorus: the chorus's Swing lists land over it too, as its notes are quoted in beats and the
    swing is placed at render; it keeps its quote, and takes no Swing list of its own ("the hook intro plays its chorus's
    swing").
  - The adjustment and the domain are an 8ths' pair's, scaled to the song's pair on the view's lane (`range`): ±0.125 of a
    beat by 0.005 where the song swings 16ths. `Check`, which knows no song, takes ±0.25, clamped where it plays.
  - The view serves the Swing lane's `pairs`, where each pair starts in a bar, for the intro, each appearance and the
    ending; the page places, drags and steps its points at them, Shift or not.
  - The swing's readers: at a place, Render (notes, ornaments, runs, program changes, risers, the mix filter's steps, the
    controllers and bends) and `LaneViews.Clock`; the song's, `SongDecisions.Swing` (the meters' reach, the lanes' period,
    whether the song swings, and "Expression choices", which leans a part's delay by its onsets over the whole song) and
    the drawn one the descriptions and the report give. So a swing point leaves the song's echo as it was. A Tempo point
    may move the echo's lean where it re-composes a broken pulse, as an edit of the notes does: the lean in 1 of 27
    echoing songs at ×2, the echo in none (`SwingPointsTest.SongWideReport`).
- **Generation kinds** (31, read only while a section's notes are drawn) are not playing lanes. Most are value lanes
  already: energy, rhythm, feel, the drums' time, a drum's role. Two more become **value lanes** (the owner, 21
  December), a line's **stepwiseness** and a part's **note dynamics** (step E4):
  - **Why not points**: both are read per bar pattern while the section is made (LinePattern.cs:79 and :463,
    PatternGenerator.cs:322). A bar pattern repeats wherever its letter comes back, so a point inside an appearance
    could not hold.
  - **The entries**: per part, as `rhythm.<part>` is (`Part` set): `stepwiseness.<part>` for the melody, the bass, the
    counter-melody and the riff, every one of which carries `LineStepwiseness`, and `dynamics.<part>`. Each lands where
    the section is made (`SetLanding.Section`), as a new section-track layer in the track's state map (near
    SectionGenerator.cs:1534):
    - `stepwiseness`, 0 to 1, used as given: the layer writes the given value minus the layers above it, as
      `SongSets.Of` does for rhythm (`GenreRhythm.Of(Given).MergeWith(Of(Inherited, -1))`), so the bar pattern's merged
      value, the one the line draws from (LinePattern.cs:79), is the given one and nothing caps a chance by hand. The
      drawn section layer keeps its draw. Its `drawn` is that merged value as the song made it, so ticking the row at
      the value shown changes nothing.
    - `dynamics`, a factor on `NoteDynamics`, which is multiplicative, from ×0 (the pattern's accent scale 0) to ×2,
      its `drawn` ×1. Expression's own accents and restrikes remain. For every part but the drums' kit pieces, as
      `NoteDynamics` sits at every part's track and section layer (SongTracks.cs:174, SectionGenerator.cs:375).
    - Both join `PartEntries`, as `rhythm.<part>` does.
  - **Reading them**: through `SongSets.Decide`, each with its `SongGenerator.SectionValueRules` entry (which
    `RegistryTest.Landings` checks) and its record for `EveryEntryRecorded`, recorded where the part plays: the test's
    Section branch (RegistryTest.cs:400-406) gains the absent-part rule its other branch has (:409-411). An
    appearance's own value makes it a variant of its section, as an appearance's own set does (phase 2f).
  - **What changes when one is set**: the part's line, and what is made from it (a doubling, a counter-melody, a hook
    intro), from the same streams. Unset, nothing changes (0 of 256).
  - **The edited corpus** draws them in a step of its own, on its own stream (`FormEdits.DrawLaneSet`), not by widening
    `DrawSet`'s range, which would move other draws (FormEdits.cs:139).
  - **On the page**: their rows are placed at the part's cell, which `cellValues` (map.js:2989-3006) is extended to do.

## Keys and Tab order (§8's, replaced)

Tab order (the overview, which §8 lists, is not focusable today and stays so): the song panel → header → song bar → Lanes ▾ → the ruler → the Sections lane → the grid → the lanes (value and playing) → − Fit
+ → the bar strip → the resize handle → the inspector → the page below. (Energy and Chords stay out of it, as now.)

| Where | Keys |
|---|---|
| The ruler | ← → by bar, Home / End (each sets the cursor, seeking while playing), Space, Shift+Space, L, U |
| A block (Sections lane) | Enter, ContextMenu, Shift+F10 open its ⋯ menu (Enter focused the order actions before) |
| The value lanes | Escape to the corner, I to the inspector; ↑ ↓ between lanes, ← → Home / End between appearances, Enter to the row, Escape back from it, Delete / Backspace, Shift+Delete / Shift+Backspace as in §4, Space, Shift+Space, L, U as in the grid; R, K, Shift+K, [ ], A say "Takes are on the grid: press ↑" |
| A playing lane (in the lanes grid) | ↑ ↓ ← → Home / End, Space, Shift+Space, L, U, Escape to the corner and I to the inspector, R, K, Shift+K, [ ], A, as the value lanes; Shift+↑ / Shift+↓ make the lane 8 px shorter / taller (40 to 200 px), kept as a drag of its edge is, the edge itself no tab stop (E2b); PageUp / PageDown select the cell's points (Alt+arrows stay the browser's); Enter to the selected point's line, or to the row with none, Escape back; Delete on a point's line removes it; Delete / Backspace remove the selected point, or say "No point selected"; G a selected point's glide; Shift+Delete says "No change here" |
| The Instrument lane (a value lane with choice points) | as the value lanes on its segments; a press on a tick selects it; with a point selected, Delete / Backspace remove it, G says "A choice point holds", Enter goes to its line in the Playing block; PageUp / PageDown select the cell's points, one at its start too |
| A row | Delete / Backspace untick |
| The resize handle | ← → by 16 px |

## Test case (every reviewer walks it)

A Rock song of 3:12 (its form and instruments assumed for the walk): intro, verse, chorus, verse, chorus, bridge,
chorus ×2, outro; the bass is Fingered Bass throughout; the chords part Clean Guitar, drawn Overdriven in the bridge (a
drawn switch, not a form's held program).
1. Stopped, the user clicks the ruler at 1:05 and presses Space: it plays from 1:05. Clicks at 2:00 while playing: it
   plays on from 2:00. Stop: back at 2:00; Stop again: 0 (the cursor too). Tabs back to the ruler, presses → twice: two bars on,
   at a bar's start; Play: from there. Double-clicks the 2nd chorus's block: it plays from its start; Stop: back there.
2. At 64 px/s, the grid scrolled down so the ruler is under the header ("Bridge" on it), drags the bottom scroll bar to
   the bridge; presses − at its left; the part names stay put.
3. The value lanes already show the chords part's Instrument ("changes 2 times", among the N rarest changes,
   as N is at least 4 and few keys change only twice). Opens Lanes ▾, ticks the
   song's Key (Song › Values › Key); Escape.
4. Clicks the bridge's segment: the bridge's chords cell is selected at This, its Instrument row highlighted in the
   inspector, the cursor at the bridge's start; picks Clean there: overridden, the lane shows Clean, `●` boxed,
   still shown (drawn values decide the default). Back on the segment, Delete: Overdriven again. Clicks "Same as
   before (Clean)" on the row: Clean, "Chords' instrument in the bridge: Clean, overridden, as the chorus before it". Undo. Ticks the bass's Instrument in
   Lanes ▾; clicks the 2nd verse's piece of the Fingered Bass run; picks Picked Bass.
5. Drags the inspector to 420 px; selects the first chorus's block, the switch at Every: Values one line each, energy a
   slider at +0, unticked; moves it to +1: ticked, every chorus +1; (?) says what it is and that the song chose +0.
6. Later change: the owner adds a new section value (say `section.pedal`, a pool no playing lane names): it appears as a row and in Lanes
   with no page code of its own. (A part entry outside today's groups would need its row placed: `cellValues` lists
   plays, the instrument, solos and the device groups.) The owner adds a new render kind (say a part's `Brightness`):
   `LaneKindsTest` fails until it is classed; classed as a lane, it appears in Lanes ▾ and takes points, with no page
   code of its own.
7. Tempo is already shown (the song's lanes whose played value moves inside an appearance: the outro's last bar steps
   down four times, the ritardando of a seed that has one). The user clicks the ruler at 0:20, in the first verse,
   opens Lanes ▾, types "vel" in its filter and ticks Bass › Playing › Velocity; presses Escape to clear the filter,
   and ticks Song › Playing › Swing. Bass velocity moves bar by bar, higher in the choruses, its notes as stems.
   - Arrows down the lanes grid to the bass velocity's bridge cell: the bridge's bass cell is selected. The
     inspector's Playing block shows `[☐] Bass velocity` and "Bass' level: 0.6 ↗". "Add a point at the cursor" is
     disabled (the cursor is in the first verse).
   - Slides the unticked slider to +0.3 ("about +12 MIDI here"): ticked, one commit, the bridge's own point list with
     a point at its start; the bridge plays louder, and the chorus after it starts unadjusted. Undo, redo.
   - Clicks the bridge's lane at bar 3 (the cursor moves there) and presses Add: a second point, selected, its line
     focused, gliding by default from +0.3; slides it to +0: the bass fades back over bars 1–2.
   - Presses Escape back to the lane; in the Tempo lane's outro cell, double-clicks at bar 2: a point, selected, holding
     (the first of its appearance); drags its handle down to ×0.90 (its title "×0.90 (100 BPM here)"): from bar 2 the
     outro is slower. Presses G: the tempo now glides from the outro's start to bar 2 and holds there, the
     ritardando's four steps under it in the last bar. The ending after the outro starts unadjusted, as every
     appearance does.
   - Moves the bridge later with Shift+→ on its block: the bridge's point list moves with it, and no other
     appearance plays louder.
   - The Swing lane (the Rock song does not swing) shows its flat line and no handles; its description says "This
     song does not swing" (a song's own reason comes before "not yet"). Fade shows too where the song fades in or out.

## Alternatives weighed

- **The overview as the scroll bar**: no new control, but the owner's words point at the bar under the tracks, and the
  overview is out of sight once the grid is scrolled down. Kept as the minimap. The second scroller is the price of
  sticky heads inside the lanes' scroller; taking the heads out would split the grid's rows.
- **Part lanes under each part's row** (v3): an automation lane's place, but rows of the grid that its index-based
  addressing does not have; (reversed by the owner, 23 December 2026: each part's lanes
  are under its row, §4) a controller-lane region under the grid is a DAW's other convention and leaves the grid
  alone.
- **Editing in a popover on the segment** (v2): a second copy of a row that every commit and arriving song rebuilds.
- **Ticking writes nothing until a change** (v2): a ticked box that is not an override looks like one, and rebuilds
  lose it.
- **Every key that changes by default** (v3): dozens of lanes (devices, who plays, feels move every section), and a
  lane vanishing when its change is overridden.
- **The engine's render timelines read-only** (v6): the owner wants them editable (§5).
- **A point that sets the played value outright** (a DAW's absolute automation): see §5's "The value is an adjustment".
- **A first cut of five playing lanes** (Tempo, Fade, Mix filter, Swing, Velocity): the owner asked for all of the
  state timelines, editable. Instead every kind that lands safely is a lane, and E1's report checks the list before
  any page step.
- **A separate plan for the playing lanes**: E1 runs early instead, so D1's lanes grid is built knowing them.
- **A playing lane apart from its value lane** (two "Tempo" lanes): one lane instead, the value entry's row linked from
  its Playing block, never copied there (v8 copied it, with three units in one block).
- **Points as a record of their own** (v7, v8: `LanePoint`, an edit kind, a link field): a point list per appearance, as one set, brings
  Changes, undo, the link, Check and Every with it.
- **A part's landing before the notes** (v8, for velocity): a timeline layer before the notes gives doubled notes the
  doubling part's points; velocity is adjusted on the realized notes instead.
- **A first cut that keeps the line kinds as lanes**: their effect goes on past the appearance (a line continues from
  its last note), so they are read-only.
- **Points holding until the next point in the song** (v7): a form edit reorders them, and an adjustment leaks past its
  appearance.
- **Delete removing a drawn change**: Delete then cycles between removing an override and making one; Same as before
  keeps the two apart.
- **Only the ruler placing the cursor** (v5, v6): it kept a paused user's place while clicking to edit; the owner
  chose Ableton's way, a click places.
- **A scroll bar's track inset** (`::-webkit-scrollbar-track { margin-left: var(--head) }`): no second scroller, but
  Chromium only and not at the window's bottom over a tall grid.

## Steps

Comparable commits: map.js alone +200 to +434 lines (5b21031f, 6c2c6960); the sets' engine 9 to 18 files, +397 to
+448 (6037c943, b73cb2dd). Each step is one commit. In order: 0, E1, A1, A2, B, C1, C2a, C2b, C2c, C3, D1, D2,
E2a, E2b, E3a1, E3a2, E3b1, E3b2, E3c, E3d, E4, E5, E6a, E6b. E1 runs early: it changes no song and no page, and its report confirms which kinds are lanes
and where they land before D1 builds the lanes' grid.

0. The song panel's gap, and the plan's rows: ROADMAP's DAW phase row (planned) and interaction.md §10's row. The hidden `#ratings-note` paragraph (added in Phase 2a, ff673648) sits between the song row
   and the transport row (index.html:63), so `.song-panel .row + .row { margin-top: 16px }` (app.css:458) no longer
   matches the transport row: Generate Next's row and the play controls touch. Fix: `.song-panel .ratings-note + .row`
   gets the same 16 px, the note's own top margin kept. Tests: measure the gap between the two rows' boxes, 16 px with
   the note hidden, and the note between them with a gap when it shows; on a phone too, where the transport's own
   margins apply (app.css:1650-1720).
A1. The ruler and the cursor: the ruler (bars, sections, playhead and cursor marks), `seekTo`, the cursor in app.js,
   Stop, drag with `scrubbing`, keys. Tests:
   - a ruler click seeks while playing and places while paused; Space after a click plays;
   - Stop to the cursor, then to 0 and the cursor 0, then stays; the song panel's and the lock screen's Stop the same,
     and to 0 with no cursor set; a seek bar's seek sets the cursor;
   - a drag seeks once, and the playhead stays under the pointer while playing;
   - → ← Home End from the playhead while playing and from the cursor otherwise; the ruler's Shift+Space;
   - the slider's value and value text not changed by playback; Loop left on;
   - the cursor mark while the playhead is elsewhere; the ruler's section dividers and names;
   - the ruler visible with the grid scrolled down; hidden on a phone.
A2. Places: object clicks placing the cursor, `playFrom` setting it, carrying it across a remake, the song's end.
   Tests:
   - a cell click while paused moves the playhead to its appearance's start, and while playing sets the cursor only
     (Stop returns there); a column head's the same; a lane segment's the same;
   - a key selecting a cell moves nothing; a ⋯ click, a row head, the corner and a block drag's end move nothing;
   - a double click on a block then Stop returns to the block's start;
   - Play from here, the ⋯ menu's Play from here, Changes' Hear it and the message line's Hear it each set the
     cursor, and the loop's restart does not;
   - a tempo override keeps the cursor at its bar; a new seed resets it; an edit dropping the cursor's appearance
     carries cursor and playhead to the same bar before the join;
   - the song's end returns to the cursor.
   A lane segment's click placing the cursor is built with the lanes, in D1: the segments do not exist before it.
B. Scroll row with − Fit +, the lanes' bar hidden. Tests (driving `scrollLeft`, measuring boxes): the row spans only
   the tracks, stays at the window's bottom over a tall grid with its gap above, kept in step both ways (a wheel on the
   lanes moves it), a drag of it stops following; Fit and a resize keep both widths equal; − and + keep the cursor's x in view;
   hidden on a phone.
C1. Removals and words: order actions, the ▾ menu, the concerns in the ⋯ menu, "Override" everywhere, the messages'
   pattern, takes' words, Parts' and Settings' Override box; the page tests' texts moved (21 "chosen by the song", 22 "song chose", `.map-order`, the
   TakeTest cases, the Parts and Settings tests' box names). Tests: the new words in a row, a badge's name, a
   summary, Changes and a message; Parts' and Settings' Override box; a concern take
   from the ⋯ menu, by mouse, by Enter, by ContextMenu and Shift+F10 on a block; the disabled Drop's reason and Delete
   on the last block (OrderTest:311 moved); a part's section take held by a link shown with Remove.
C2a. The row grid, the box (enabled control, a change ticks) and the second line across `setRow`'s 11 call sites and
   `valueState`, `playedOtherwise`, `setPrecedence`, `songValueState`, the corner's Remove and Use placement, the
   summaries; the state tests moved (`.map-set-state`, about 26). Tests: tick overrides with the value shown, untick
   removes, a change on an unticked row ticks and overrides; at This under Every; the 2nd plays its own and Use in
   every chorus; varies before ticking; a tempo none of the options; Delete on a row; the box's description; focus on
   the box after a tick; the control's description; a tick on a row a rule plays otherwise leaves the notes unchanged
   (the drawn value pinned, "played otherwise" on the second line); a long select or label cut with its title; one line at 320 px.
C2b. Sliders for amounts (`.map-stepper` tests moved, 9). Tests: one commit per release, focus on the slider after an
   arrow key, an off-step drawn value shown true, its `aria-valuetext`, and ticked at its nearest step with its note.
C2c. (?) and ! popovers, the corner's rows, the chords' numerals without `aria-live`. Tests: focus and Escape, ! on a
   row with the help after its reason, the corner's "your setting for every song" and Use for new songs too; the
   chords' numerals' changes said in the message line.
C3. The resize handle. Tests: dragged, keyed, its name, `aria-valuemin`/`max`/`now`/`text`, clamped, kept, a malformed stored width, only when
   docked, Fit recomputed.
D1. Lanes drawn and chosen, read-only: the region, `valueText`, Lanes ▾, the default's report and guard, N.
   Tests: the default shows a rare change and neither a constant key nor a value moving every section; an overridden key stays shown;
   shown/hidden kept, another seed's rare instrument change still shown after ticking one key; an unknown key dropped
   and a malformed value replaced; Lanes ▾ by keyboard, Show all that change, Hide all, Escape; a run with its ticks;
   the dotted baseline where undecided or resting; `●`, boxed and `!` marks; a long word cut with its title; the Tab
   order; ↑ ↓ ← → in the region, ↑ from its first lane into the grid and ↓ back; a segment's accessible name; the
   playhead across the region; a part resting between two drawn instruments is not a change; a key with one value is
   not shown by default; the `lanes.js` calibration and rule tests; hidden on a phone.
D2. Selecting and editing from a lane: focus selects, `revealRow` (focus kept on the segment), the transient This,
   Enter and Escape, Delete, Same as before (key and button) and its refusals, the take keys' message, focus after a
   remake. The value lanes' R, K, [ ] and A say "Takes are on the grid: press ↑" in the message line: D2's, not D1's. Tests: each case; the block at Every after arrowing along a lane; Same as before removing the segment's
   own override; the meter's at Every; below 1280 px Enter scrolls to the row.

E1. (Runs second, after 0.) `LaneKinds`: every kind classed with its landing and served value (timeline or notes),
   `LaneKindsTest` (a kind left out fails; a lane's kind additive or multiplicative), and the explicit report over 64
   songs (per kind: song timeline, part timeline or notes only, changes per song, every stage writing it, in order). No page
   change, no song change.
E2a. Lanes served: `SongView.Lanes` and its response (a lane where its kind plays, Tempo, Fade and Mix filter always,
   read-only kinds read-only), the `LaneKinds` entries served as the options' `lanes` (their words, whole flags,
   predicates, conversions, mappings, parts not for, landings), Velocity's unadjusted sums, the size report and its
   calibration; E1's report extended with each lane's share of songs and parts. Tests:
   - a timeline lane's served steps equal the timeline's at each note's onset;
   - Reverb (CC91, its value less 1), Chorus (CC93) and Velocity's medians equal the rendered MIDI's, of the first
     take, through the same chord softening; the other notes
     lanes equal the state at the render's input;
   - a part's lane only where its kind plays; the riff's twin's Velocity and Timing read-only; a riser's notes left
     out of its carrier's lanes; `SongEndpointsTest`'s section values still `Settable`'s.
E2b. Lanes drawn, read-only: the Playing groups in Lanes ▾ with the filter, every lane drawn (those that take no
   points without handles, their reason as the description), the played line on its held scale and the adjustment
   axis (logarithmic for a multiplicative lane), the velocity stems, the head's value at the
   playhead or cursor, lane heights in `rmg.map.lanes`, the default (points, an overridden value entry, a song lane
   moving inside an appearance), `lane:` keys, the cells for the intro and the ending, the button's name. Tests:
   - the outro's ritardando as four steps in its last bar, and Tempo shown by default there;
   - an unknown lane served with its words is drawn and labelled with no page code;
   - a read-only lane has no handles and its reason as its description; a straight song's Swing lane says so;
   - the head's value at the cursor, and at the playhead while playing;
   - the velocity stems at the notes' MIDI velocities;
   - an overridden `levels` shows the bass Velocity lane by default;
   - the filter's full-path match and its Escape; Hide all with a filter;
   - the lanes grid's keys across value and playing lanes, and the empty intro and ending cells;
   - a lane made taller and kept; a malformed height dropped.
E3a1. Points in the engine, the song's: `SetKind.Points` and its grammar, the `SongSets.Points` property (the lists
   kept out of `All`), `Check`'s Points branch (Sets.cs:1080, 1101) and its refusals (a lane not classed or taking none
   yet, a part the lane is not for, a negative place, a value out of range), `FormEdits.AddressOf` and `Edit`
   (FormEdits.cs:42, 92), `HasOwn` (Sets.cs:297-298), not-applied on the set with its reasons and counts, the "Song
   points" and "Mix points" stages with their clamping (Mix filter taking points from here), the unadjusted base and
   not-applied reports on `SongDraft`, `PointsAt`, the hook intro's report, the rule "nothing writes after a
   landing", the unadjusted steps served where points change a lane (moved from E2b, which had none to draw);
   ROADMAP's track editor section. Tests (explicit sets; no draws yet):
   - no points leaves the corpus unchanged (the fingerprint), and a song with one list of each lane is made and
     reported without throwing;
   - tempo ×1.1 over the bridge makes it 1/1.1 as long in seconds, the same in beats, and the fills' timing reads it;
   - a glide steps by 16ths from the previous point, or from the appearance's start; a point without `g` holds;
   - a point list follows its appearance by its identity when the form is reordered, and never holds past its appearance;
   - a list at every chorus plays in each; a chorus's own list replaces it there;
   - 1 of 3 points past a shortened appearance's end is not applied, the other two play; a list on a part the song
     leaves out is not applied, with its reason;
   - a Fade where the base is 0 stays 0; a Mix filter point clamped to its domain;
   - each refusal of `Check`, a drums' Reverb list among them;
   - a tempo point that moves the tempo in the chorus's quoted stretch reports the hook intro left out, and a held one
     writes no item there and does not; the intro and ending cells take no points (until E3d);
   - a Mix filter point where the song draws none closes the mix there and nowhere else; one in a filtered drop is
     clamped to its domain;
   - not-applied reports reach `Edits.NotApplied` from the landings;
   - two points at one place refused.
E3a2. Points in the engine, the notes': the "Points" stage, Velocity, Timing, Reverb and Chorus taking points, their
   predicates (a line lane's leaving out doubled notes), whom doubled notes follow, Timing's holds and its conversion,
   `FormEdits.DrawPoint` (each lane's chance on its own stream, keyed by lane and part; the edited corpus counted, the
   share applied printed); ROADMAP's "No new devices" rewritten for the pocket. Tests:
   - velocity +0.3 in the bridge raises each of its notes' sum by 0.3 right after the stage, and leaves the rest;
   - a Reverb point on a dry part sends it there and nowhere else; a Tremolo depth point on a part with none plays a
     16th tremolo of its depth; a Vibrato depth point on a part with none sings at the section's drawn rate and wait; a drums' Reverb list is refused;
   - a doubled note takes its source's Velocity and Timing points at its own place and its own part's Reverb points;
     a Velocity point where all the part's notes double another's is not applied, with its reason;
   - a Timing point leaves a stop-time hit and the final chord on the beat, and moves a note by its milliseconds;
   - a hook intro plays its chorus's notes' points;
   - the span rule (in the suite, two seeds per lane found by scanning; its explicit run over 16 songs per lane), with
     the Tempo test of the 2nd chorus's point moving the 1st chorus's pulse;
   - nothing writes after a landing.
E3b1. Points on the page, by mouse: sets.js's point lists (`laneOf`, the "points" case of `isEntryRead`, `readSets`,
   `setsRequest`), the faint unadjusted line where points change a lane (moved from E2b; Velocity's per-note sums left
   out, see The stems), filled and hollow handles on the adjustment axis (a press focuses the cell and selects, never
   places), which list an edit writes, double click to add and on a handle to remove, drag with Shift and Ctrl, a
   point added after another gliding, Delete, G, the lane and point kept with the selection across a remake, the link
   (LinkLengthTest re-measured), the page's `points` beside `sets`, Changes' row per list and the messages, bars named within the appearance. Tests: each
   of these, "G after a double click and a drag", a point added in a chorus playing every chorus's list (copied, the
   message saying so), undo and redo, the link's round trip with two points in one appearance.
E3b2. Points on the page, by keyboard: the Playing block (its column head, the box's name and its tick copying the
   list in force, its second lines at This and Every, its slider at the start point, the point list with place
   steppers, Add at the cursor at the adjustment in force selecting its point, its disabled reason, Enter to the
   selected point's line, the value entry's link), PageUp / PageDown, This and Every for points, Delete with no point
   selected adding "untick the row to remove them all". Tests: each of these,
   focus after a remake, a list at every chorus from Every, "every chorus: 2 points" under This, the link revealing
   `levels` without a copy, Alt+← in the lanes grid left to the browser.
E3c. Effects switched on (the owner's answer, 21 December): `section.effect.<part>` Switches, their options the filter's
   kinds, echo, gate and tape detune, landing where Expression chooses its effects, playing the part's drawn settings
   (`PartExpression` keeping them for every part, an echo's delay leaned toward the gaps), overriding suitability, an
   echo playing the part straight; registered (`RegistryTest`, `SectionValueRules`, `EveryEntryRecorded`, `drawn`
   whether the part plays it there), placed in an Effects group at a part's cell (`cellValues`), tremolo picking
   relabelled, drawn on the edited corpus on its own stream. Tests: unset leaves the 256 unchanged, the edited songs
   counted; a wobble filter switched on for the bridge's chords plays there only, on an instrument without the
   Filters trait too; an echo switched on plays the part without bends there; a gate plays the part's drawn pattern;
   the twin follows the riff's; ticking at the shown value changes nothing; the page: the Effects rows, and Filter
   depth taking a point once on.
E3d. Points in the brackets (the owner's answer, 21 December): a point list's typed place (appearance, intro bracket,
   ending bracket) through `SongSets.Points`, `PointsAt`, the landings, `Check`, the request's and the page's `points`,
   the not-applied reasons (no such bracket; the hook intro's tempo and parts), the bracket words in §2's names, the
   bracket cells taking points (interaction.md §1's "a click on a bracket selects the nearest block" kept). Tests: a
   Tempo point in a count-in and a Fade point at the ending's final chord apply; a point in a fade's tail is its
   appearance's; a Tempo point in a hook intro is not applied and the quote stays; a list at a count-in in a cold
   song is not applied; the link's round trip; the page: a point added in the ending's cell. Built (22 December): the
   lists in the brackets drawn on the edited songs too (`FormEdits.DrawBracketPoints`, a stream of its own), only into a
   bracket the song plays the lane in, by its ends recorded in the trace (`TracePoints.SongEnds`), not the ending's
   timing, a part's first ending point on the chord; 18 of 64 changed.
E4. Stepwiseness and note dynamics (the owner's answer, 21 December): `stepwiseness.<part>` and `dynamics.<part>`
   entries (`Part` set, in `PartEntries`), their words and `drawn` values, the section-track layers (stepwiseness the
   given value less the layers above), `SongSets.Decide`, `SectionValueRules`, `EveryEntryRecorded` where the part
   plays (its Section branch's absent-part rule), the trace's `SectionValue` records, `FormEdits.DrawLaneSet` on its
   own stream, the rows at a part's cell (`cellValues`). Tests:
   - unset leaves the 256 unchanged; the edited songs changed are counted;
   - a set stepwiseness is the bar pattern's merged value; ticking either row at its shown value changes no note;
   - stepwiseness at 0.9 on the bridge's melody: its share of steps, measured on the same 64 songs with the set on
     and off, printed by an explicit report (`StepwisenessSetReportTest`), and a calibration test keeping a wide bound
     with the range seen written beside it;
   - dynamics ×0 makes the pattern's accent scale 0 in that appearance;
   - an appearance's own value makes a variant, as phase 2f's test has it (the other appearances keep their onsets
     and pitches, but for the bar leading in);
   - the page: the stepwiseness row at a melody cell, set, shown in Lanes ▾ and in Changes.

   Built (22 December): `SongSets.Stepwiseness` (melody, bass, counter-melody, riff) and `SongSets.Dynamics` (melody,
   bass, chords, counter-melody, riff, rhythm), amounts in no group (`SongSets.LineValues`, ending `PartEntries`),
   landed as a layer of the part's in the section (`SectionGenerator.LineLayer`, merged over `TrackStateMap`), no stage
   of their own. Stepwiseness's `drawn` is the merged value clamped to 0..1, a set at it adding no layer; dynamics'
   ×1. Left out where no part's line reads them: the pad (made by `GeneratePad`, which reads no `NoteDynamics`), the
   soloist, the twin (playing its riff's) and the drums. A part the song leaves out is neither landed nor recorded. A
   loop's bass and riff play the section they loop: recorded with its values and the loop's rule, as its devices are.
   A part that doubles another's line throughout an appearance, playing no note of its own there, is told so where a value
   set there differs from the drawn ("the bass doubles the riff's line here"), as its notes are its source's
   (`SectionValueRules`, from `SongDraft.Doublings`); one that still plays a note of its own there, a walk or a phrase its
   source rests in, is not. The page's rows are the device rows' sliders (`isLineValue`, by the entries' names), said
   "90%" and "×1.5". Unset 0 of 256 changed (0 of 470 others); the edited songs drawn one now and then, each entry's and
   part's from a stream of its own, a sixteenth of the time, at 0, ¼, ½, ¾ or the whole of its range (31 draws on 64
   songs, 28 played as set, 3 told the part doubles another's line; 14 of 64 changed). Stepwiseness sets how often a note
   means to leap (none at 1: `LineStep` 2; 28% to 32% of the melody's notes at 0), not where it lands, and the line moves
   by step little more: a strong beat takes its chord's next note, a third or a fourth away as often, a repeated figure its
   first notes again, and a drawn 0.68 is near the top already (the bridge's melody, 64 songs: onto weak beats 54.7% steps
   at 0, 65.2% unset, 69.4% at 1; onto strong ones 30.2%, 35.3%, 36.2%). Making it stronger would mean placing a strong
   beat's step by the scale, a musical change of its own, for the owner.
E5. Swing along the song: `Render.GetSwing` building (Start, Origin, Warps) spans from the SwingDelay timeline, every
   reader of the swing at a place using it (`song.Swing` staying the song's), swing points and glides by pairs, only
   where the song swings pairs, the Swing entry taking points; ROADMAP's "No new devices" rewritten for swing (0 of
   256: the engine's swing holds one value; the edited corpus counted, as Swing joins `DrawPoint`). Tests: a swing
   point at the bridge swings the bridge only; one in a straight or a lilting, unswung song is not applied;
   a swing point leaves the song's echo as it was; a 7/8 bar's warps unchanged by a point; the
   page: the Swing lane takes a point and its reason is gone.
E6a. Choice points, the instrument at any beat, the engine (the owner's answer, 21 December): `Aggregation`'s lowest layer wins,
   the *choice* class, `given` as (beat, program) lists and `SectionInstrument` as stretches, the rules once per
   stretch with the user winning (over a form's hold, keeping apart reported), `ProgramAt(position)` and `SetAt`,
   Figures, OctaveUp, Bass under a driven riff and the guards asking where they decide, each play's stretches (the
   ending, an entries intro), the re-voicing report. Built (22 December), otherwise where §5, "The engine as built (E6a)", says so. Tests: an Organ point at the bridge's bar 5 and "the appearance's own" at bar 7 send program
   changes at the first notes from there, bar 7 on playing the appearance's variant bars again; the chords from bar 5
   are placed in the organ's register; a Flute point gives up a line's stacked notes and its bars get no strummed
   figure; a soloist plays its solo on the organ; a point over a form's hold plays, reported; a clash with a part kept
   apart plays, reported, the other part unchanged; a point in the last appearance plays and voices the final chord on
   its instrument; the twin follows the riff's; the choice span rule; 0 of 256, the edited corpus counted.
E6b. Choice points on the page (§5, "On the page (E6b)"): the lane's option and what `own` plays served, the grammar in sets.js,
   the ticks on the Instrument value lane from the page's lists, its Playing block, a segment's select and Delete on a point at
   1:1, its keys row. Tests: `own` served where a point at 1:1 hides it; a link's round trip of a list; a segment's select and
   Delete with a point at 1:1 and with none; Add at the cursor on the chords' Instrument lane, its select, a tick dragged, Delete on it, undo.
   Built (23 December), as §5 says; 0 of 256 songs changed, the view's answer 48 bytes longer for each appearance a point starts.

## Beyond the owner's words

Added by the review or by this plan, each the owner's to strike:
- the cursor mark, and the ruler's keys;
- Same as before (key and button), and the take keys' message in the lanes;
- the boxed `●` for one appearance on lanes;
- the lanes' keyboard grid, and the default lanes' calibration;
- the velocity lane's note stems, read-only; the type-to-filter in Lanes ▾;
- the inspector's list of a lane's points; lane heights; read-only lanes for kinds that take no points; hollow
  handles for inherited points; Ctrl or Cmd for fine values;
- a point added after another gliding by default.

## Answered by the owner (21 December 2026)

1. State timelines are the engine's render timelines too, editable: §5, steps E1 to E3b2 and E5.
2. The concern takes move to the ⋯ menu and only the part menu goes: as planned.
3. Stop returns to the cursor in the song panel too: §1.
4. A click on a block or a cell moves the cursor: §1.
5. Parts and Settings' box is renamed Override: §3's Words, step C1.
6. A line's stepwiseness and a part's note dynamics become lanes: value lanes, step E4.
7. Points adjust the song's curve rather than set the value outright, as the engine's own layers do: §5.
8. A section can switch an effect on for a part, "if a user wants to do something we usually don't": §5, step E3c.
9. The intro and ending brackets take points, as the engine has them (the count-in or hook intro, the ending): §5,
   step E3d.
10. The instrument is a state, so it takes a point at any beat: §5's choice points, step E6.

## Questions for the owner

None open.
