# The editor in the whole window, scrolled both ways

The owner, 14 December 2026: song editing a page of its own, occupying it fully; no need to fit the whole song into
the window, horizontally or vertically. Replaces D2 ("Nothing moves") and §7's layout table in `interaction.md`.

## Decision

A **full-window editing view of the same page**, not a second HTML document. `map.js` gets the player, the song as the
server answered it, the edits, the undo stack, the remake, the ✎ entry and the status line from `app.js`; a second
document would need all of that moved into a shared module and the song handed across tabs, for nothing this view lacks.

## What changes

### 1. The editing view (app.js, map.js, app.css, index.html)

- **Map & edit** switches the page into the editing view: `body.editing`. Everything but the map is hidden (the song
  panel, So far, Composition, Parts, the footer); the map takes the window from its top edge, no panel border, no gutter
  arithmetic. `fit()`, `GUTTER`, `--map-top` and the `.side` height rule go.
- The map's **header** becomes the view's bar, `position: sticky; top: 0`: **← Song** (closes the view, returns focus
  to the Map & edit button), the song's name with ✎, Play, ▶ Play from here, Stop, the time (elapsed / total), Undo,
  Redo, Loop, and the message line. The song panel's transport keeps working underneath (hidden elements are still
  clicked through), so nothing about playing changes.
- **Address**: opening pushes a history entry, the song's link with `#edit`; Back (the browser's) or ← Song closes the
  view and pops it; loading a link with `#edit` opens the song in the view. Escape does not close it (it already closes
  menus and the selection).
- **So far** is out of sight while editing. The ✎ entry is still written and updated as now; Back to your edited song
  and an entry's ✕ are reached after ← Song. Save a copy stays in the message line, as now.
- Below 760 px the Map button stays hidden, as now (2e's parts list is a later phase).

### 2. Horizontal scale and scroll (map.js, app.css)

- The lanes (Sections, Energy, Chords, the parts grid) get a **width from the song's length**: `--song-px` = max(the
  room the window has, seconds × `PX_PER_SECOND`), `PX_PER_SECOND` = 16 to start (a 4-bar section at 120 bpm is 128 px,
  wide enough for its name and a part cell's badges). `place()` keeps its percentages, now of that width.
- The lanes sit in one **horizontal scroller**, `overflow-x: auto`; the lane heads (`--head`) are `position: sticky;
  left: 0` with the panel's background, so a part's name is always beside its row. The playhead's formula is unchanged,
  as it is relative to the scroller's content.
- The **overview** stays the whole song at the window's width; its window rectangle shows what the scroller shows,
  updated on scroll and resize; a click on the overview scrolls the lanes there (no drag, cut in review).
- **Following the playhead**: while playing, if the playhead leaves the visible part, the lanes scroll so it is a
  quarter in from the left; a scroll by the user stops following until the next Play or Play from here.
- Selecting a section, bar or cell scrolls it into view horizontally (`reveal()` grows a horizontal case).
- **Zoom** (− Fit +, which the spec has and was never built): − and + halve and double `PX_PER_SECOND` between 4 and
  64; **Fit** sets it to the window's width, today's view. Kept in this browser. (Ctrl+wheel cut in review.) From
  `daw.md` §2 (step B) − Fit + are in the scroll row's head under the lanes, not the header, and the lanes' own bar is
  hidden for the scroll row's, which spans only their tracks.

### 3. Vertical (app.css, map.js)

- Nothing is capped to the window: the parts grid shows every part at its full row height, the detail view gets taller
  (`180 px` → 260 px, its piano roll's rows larger), and the page scrolls. The header stays on top (sticky).
- At ≥ 1280 px the **inspector** docks right, 320 px, `position: sticky; top: <header>`, its own scroll
  (`max-height: 100vh - header`), as §7 planned and never built; below that it stays under the detail, as now.
- The scroll-to-top on open (fit a 768 px laptop) goes.

### 4. Tests (Rmg.Tests.Page)

- MapTest, DetailTest, OrderTest, TakeTest, SetTest and EditedSongTest open the map by `#map` and some read `#status`,
  `#play` or So far while it is open: those read the map's own header and message line instead, or close the view first.
- New tests: the view hides the song panel and So far and returns on ← Song and on Back; a link with `#edit` opens it;
  a long song's lanes scroll and their heads stay put; the overview's window follows the scroll and a click on it
  scrolls; the playhead is followed while playing and not after a scroll by hand; −, + and Fit change the scale and are
  remembered; the inspector docked right at 1280 and below at 1100.

## Critique

- **Overengineering.** Zoom and following the playhead are the two things beyond "full window and scroll". Without the
  following, a scrolled lane leaves the playhead off screen while the song plays, which is the first thing a user meets;
  keep it. Zoom could wait, but Fit is today's view, and a fixed 16 px/s is a guess; − Fit + is the smallest way not to
  guess. Ctrl+wheel can be cut to a later step if it costs special cases. The `#edit` address is cheap (a pushState and
  a popstate) and makes Back do what a user expects of a "page".
- **Risk.** Hiding the song panel hides the seek bar and the volume; the header's time and the overview cover the seek,
  and the volume is left to ← Song. The `.click()` on the hidden song panel's buttons is how the map plays today, so
  nothing new. Sticky heads inside a scroller inside a sticky page need one test at a long song.
- **Not changed.** Engine, the request, the edits, undo, the link's edits. 0 songs change.

## Steps

A. The editing view (§1) and its tests; the existing map tests moved to the header. `./test.sh --page`.
B. The horizontal scale, the scroller, the sticky heads, the overview window, following the playhead, − Fit + (§2), and
   the vertical (§3), with their tests. (Zoom merged in: it is the same scale variable.)

Each committed apart (0 of 256 songs changed), `interaction.md`'s D2 and §7 rewritten in step 1.
