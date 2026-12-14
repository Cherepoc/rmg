# r3: the page — the user's edit loop

Loop 3 research for one cluster: critique 2's user M2-M4 and M6-M11, scope M5, and feasibility's minors on the MP3
export, the background `.mid` refresh and `IS_SONG`. Every claim about the code was read at `fe19afbe`
(`P/` = `Rmg.WebApi/Client/`). Nothing was built or run. Guesses are marked **Guess** and are gathered at the end,
followed by the owner's questions. Builds on `r2-page.md`. Where this file differs from r2, the difference is stated.

## The one idea the cluster turns on

**Two kinds of value, and one place for each.**

- A **song value** (the chips: key, tempo, meter, mood, experimental, length, genre) is a *setting*. It has one truth,
  `settings`. It is kept for new songs, as today (`keepCurrentSettings`, `P/app.js:1303-1312`).
- Anything **below the song** is an *edit* of this song (`songEdits`). It never carries to another seed.

The critique's M2 is that the two look alike and that Undo walks only one of them. The fix is not to move the chips
into the edits, which would make two truths for a tempo: the Composition panel's and the map's. Instead:

- **Undo walks the song**, meaning every note-changing state of it.
- **The change list shows both**, each kind labelled for what it is.

Everything else in the cluster hangs off three small pure pieces:

- `songRequest()`: one request builder (scope M5).
- `answers`: a small in-memory cache of answers keyed by the request (M4).
- the diff of cells that phase 2b already plans, reused for M3 and M6.

## Findings

### user M2: chips are settings and Undo skips them

**Verified.**
- The chips are bound to `settings` (plan, "The page"; `r2-page` scope M4).
- A note-changing setting goes through `settingsChanged(true)` and then `scheduleRegeneration` (`P/app.js:2693-2701`,
  `:1197-1217`). It is kept for the next visit by `keepCurrentSettings` (`:1303-1312`).
- Undo as planned walks "the edit list's snapshots", so a chip change is outside it.

**Resolution.**

1. **The undo stack holds snapshots of the song, not of the edit list.**
   - A snapshot is `{ given: formatSettings(givenOnly(settings)), genre: settings.genre, edits: wantedEdits }`.
   - It covers what names the song: the same parts as `identityOf` plus the genre, and nothing of the mix.
   - A snapshot is pushed on every note-changing change made while the map is open, from a chip, a Composition or
     Parts panel row, the genre editor's Play, or an edit.
   - The push sits in one place, `settingsChanged(true)`, plus the edit path.
   - The stack belongs to the song on the page. Generate, Next or a "So far" entry clears it, as they clear
     `songEdits`.
   - **The mix is not undone.** Instrument, volume and pan are heard at once and are listening controls, as mute and
     solo are. This is said in Undo's tooltip: "Undoes changes to the song, not to the mix".
   - Undoing a chip restores the setting, so the restored value is again the one kept for new songs. There is one
     truth, and Undo moves it.
2. **The change list has two groups, both views and neither a copy.**
   - **"In this song"** holds the edits, as planned.
   - **"For every song"** holds the given song values. It is read from `settings`' given flags, the count
     `givenCount` already gives the Composition heading (`P/app.js:1315-1323`). Each row has "Let the song choose",
     which un-gives the value through the same setter the panel uses.
   - The group is folded to one line ("For every song: 3 set · kept for new songs") when it has more than three rows.
3. **A chip that is set says which kind it is.** A small "every song" tag shows beside the bold value. A section's own
   key, tempo or energy (phase 3a) shows "this song" in the inspector. Add both to the Words table: *for every song /
   in this song*.

**Phase.**
- Phase 1: the chips as views (already r2).
- Phase 2b: the snapshot undo and the two groups, where Undo and the change list first exist.

**Page test (2b).** Roll a part, set tempo from the chip, then press Undo:
- the tempo goes back, and the next request's body has the earlier tempo and the take;
- a second Undo removes the take.

### user M3: a kept take silently becomes another

**Verified.** A take is a seed key (plan, model 1). Under a new genre, mood or experimental value, the same draws
read other pools, so "Take 3" can sound different. `r2-page` noted that the label is still true. What is missing is
that the user is never told.

**Resolution: say what happened, from the diff, rather than predict it.**
- After every remake, phase 2b's diff already compares each cell's notes. Add one rule:
  - When the remake was caused by something **other than a take** (a chip, a panel, a set value, Undo)
  - and a cell **carrying a take** changed,
  - then the one-line summary names it: "Tempo set for every song. Your take 3 of the melody in every chorus now
    plays differently. Undo brings it back."
- The stepper's label stays "Take 3", because it is still take 3. The heard-takes list for that address is reset to
  {Original, 3}, so that stepping never promises a sound the user remembers but can no longer hear.
- Where the decision can be set (3a onward), the take's inspector row says: "A take lasts while the song's values stay
  as they are; set it to keep it."
- **No warning before the change.** It would need the page to predict which values a stream reads, which is a rule
  on the page that the engine does not give (`r2-page` M3). The diff knows after the fact, and Undo (M2) plus the
  cache (M4) make going back instant.

**Phase 2b.**

### user M4: A/B costs a round trip each way; two variants

**Verified.**
- Each flip is a full generate (plan, "Latency": 0.6 s p50, 1.6 s p90 click to sound).
- Each generate counts against 4 waiting per client (`SongQueue`, facts-page §6).
- `r2-page` cut the cache (principles m5).

**Resolution: bring back a small cache.** The reason to cut it, splitting the commit path, no longer holds. Phase 1
builds `commit(answer)` for the JSON answer anyway (`r2-page` A/B). Given that, the cache is about 25 lines:

- **Key.** The canonical request string, i.e. `wantedOf` extended with edits and skip (`P/app.js:386-388`, M5 below).
  It already includes the seed, the settings with the mix, and the genre.
- **Value.** The raw answer body as an `ArrayBuffer`, re-parsed on commit, and its version.
- **Size.** 8 answers, least recently used first out. **Guess:** 60-150 KB each with the view, so 1 MB at most.
- **Cleared** when an answer arrives with a version other than the cached ones'. Within a version the song is
  deterministic (plan, "Determinism"), so a hit is the song the server would make.
- **Used by:**
  - "Hear the unedited song" (a held toggle: press A, release B);
  - Undo and Redo;
  - stepping to a heard take;
  - a "So far" entry of this session;
  - the MP3 export and the download refresh, when the request matches (M5). Today the export always asks again,
    even with the mix unchanged (`P/app.js:1672`).
- A hit swaps at the same bar with no server work. Only the spessasynth load remains (**Guess:** around 100 ms,
  `r2-page` guess 1).
- **Not persistence.** It lives in memory and goes with the tab, so "no MIDI kept" stands.

**Two variants side by side.**
- No split view. Add **"Keep a copy"** in the change list.
- It leaves the current ✎ "So far" entry as it is and makes the next remake prepend a new entry rather than replace
  it. Today a remake replaces its place (`addToHistory`, `P/app.js:1374-1402`); the copy is one flag on that call.
- The two entries are then compared by clicking them, and they are served from the cache while the tab lives.
- No names for entries; they are seeds with ✎ and the hash, as today.

**Phase 2b.** The cache comes with Hear unedited and Undo.

**Page test.** Toggle "Hear the unedited song" twice: the second time, no `api/songs/generate` request is recorded
(`SongPage.Answer` counts them).

### user M6: no persistent marks of edits on the map

**Verified.** Plan v2 has transient diff outlines only. The inspector shows set or rolled for the selection alone.

**Resolution.** A badge in the top-right corner of whatever an edit addresses. It is drawn from `songEdits` resolved
against the view's addresses, never from the diff:

| Edit | Badge | Where |
|---|---|---|
| a take | a die glyph with the number, `⚄3` | the cell; the section block for a section's take; the row header for the part across the song |
| a set value | a filled dot `●` | as above; a section value on its block |
| a bar pattern's take or value | the same, small | on the bar in the detail view, and a dot on its cell |
| several on one thing | `⚄3 ●` or `+2` | |

- The two kinds differ in **shape**, not only colour (m14).
- Orphans have no place on the map; they show in the change list only.
- Each badge's meaning goes into the thing's accessible name ("…, take 3, set by you: energy") (M8).
- Clicking a badge selects the thing and scrolls its change-list row into view.

**Phase.** 2b for takes, 3a for set values.

### user M7: density at 1040 px, and the page's 1000/760 px grid

**Verified.**
- `.layout` is a grid with a 1000 px maximum, `main` plus a 220 px empty column (`P/app.css:87-97`).
- `main` itself is 760 px at most (`:75-81`).
- The "So far" list `.side` is positioned absolutely into that column (`:508-514`).
- Below 1040 px the page is one 760 px column (`:1492-1520`).
- The map cannot live inside `main`.

**Arithmetic** (a 4-minute song at 120 bpm in 4/4 is 120 bars):

| Viewport | Lanes' width (less 112 px row headers, 300 px inspector, 32 px margins) | px per bar at fit |
|---|---|---|
| 1280 | 836 | 7.0 |
| 1440 | 996 | 8.3 |
| 1920 | 1476 | 12.3 |

Fit is an overview, never a reading width. A chord name needs about 28 px. "Pre-chorus 2" needs about 90 px at 13 px
type.

**Resolution.**

1. **The map is a full-width region** (`section.map`), inserted before `.layout` and outside its grid.
   - The page below it stays as it is: panels, "So far", footer. The panels stay reachable by scrolling, as the plan
     wants.
   - **One transport.** On open, the existing `.row.transport` and `#status` (`P/index.html:61-85, 124`) are moved
     into the map's header, and moved back on close. The same elements keep the same listeners and the one
     `role=status` live region. A live region hidden with its panel would go silent, which this avoids.
   - The seek row is hidden while the map is open, because the ruler is the seek (scope m3). It comes back on close.
   - On open, the page scrolls to the map's top.
2. **Horizontal: an overview strip and a zoom.**
   - **The overview strip** (16 px) shows the section blocks at fit width, always, with a rectangle for the visible
     window. Dragging the rectangle or clicking the strip scrolls the lanes.
   - **The lanes** use one zoom value in px per bar:
     - "Fit" when fit is at least 16 px per bar;
     - otherwise 24 px per bar, with the lanes scrolling horizontally;
     - ±, or Ctrl+wheel over the lanes, steps it.
   - Prior art: Ableton Live's Arrangement Overview strip, and the zoomed ruler with a scrolling track area of
     every DAW.
   - While playing, the lanes follow the playhead by a page, unless the user scrolled them in the last 5 s.
3. **Labels by the room they have.** All derived, with no table:
   - A section block shows its full name at ≥ 90 px.
   - At ≥ 24 px it shows the role's shortest unique prefix in this song plus its ordinal ("C2", "Pr2"). The prefix
     comes from the song's roles.
   - Below 24 px it shows colour only.
   - The full name is always in the block's title, its accessible name and the breadcrumbs.
   - The chord lane shows names when every change in view has ≥ 28 px, and ticks otherwise. The selected section's
     chords are always written over the detail view (already planned), so they can be read at any zoom.
4. **Vertical: fit a 768 px laptop** (about 650 px of viewport after the browser's chrome).

   | Element | Height |
   |---|---|
   | header (transport, Undo/Redo, Hear unedited, Loop, zoom, Close) | 44 px |
   | song bar | 32 |
   | overview | 16 |
   | sections | 28 |
   | energy | 14 |
   | chords | 18 |
   | part lanes: only the parts in the song (`partsInSong`), the drums one row, 22 px each, ≤ 10 rows | ≤ 220 |
   | detail view (fixed; folds to 0 with a toggle; no resizable splitter until asked for) | 180 |
   | **Total** | **≈ 552** |

5. **The inspector.** At ≥ 1280 px it is docked on the right, 300 px wide. From 1040 to 1279 px it is a drawer over
   the right edge, opened by selecting something and closed by Esc or its ×. Below 1040 px, the map is the parts list
   (the plan's phone layout). Tablets get that list too.

**Wireframe** (1440 × 900):

```
┌─────────────────────────────────────────────────────────────────────────────────────────────────────────────┐
│ ◀◀ ▶ ■ ▶▶  Am · Dm7 · 120 · 4/4   🔊━━━   │ Undo  Redo │ ◐ Hear unedited │ ⟲ Loop │ − Fit + │ Close map  │  header
│ status: Chorus drums: take 3. Also changed: bass in the bridge, register.                                   │  (role=status)
├─────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Genre Rock ▾ │ Key A ●every song │ Tempo 120 │ Meter 4/4 │ Mood ▾ │ Experimental ━━○━ │ Length 4:00     │  song bar
├────────────┬────────────────────────────────────────────────────────────────────┬───────────────────────────┤
│            │ ▕I▏V1▕▏P▏C1 ⚄2▕▏V2▕▏P▏C2▕▏B ●▕▏C3▕▏O▏[▓▓▓▓window▓▓▓▓]              │ Song › Chorus › Drums     │  overview
│  Song      │ Intro │ Verse 1   │ Pre-ch│ Chorus 1   ⚄2 │ Verse 2   │ Pre-ch│ Ch…│ ───────────────────────── │  sections
│  energy    │ ▁▁▂▂▂▂▃▃▃▃▃▃▃▃▄▄▅▅▅▅▆▆▆▆▆▆▆▆▃▃▃▃▃▃▃▃▄▄▅▅▆▆▆▆▆▆                     │ Drums in every chorus     │
│  chords    │ Am  F  C  G │ Am F │ Dm  G │ F  G  Am  Am│ …                          │ Take 3        ‹ ⚄ ›  ⚄3  │
├────────────┼───────────────────────────────────────────────────────────────────▲─┤ ~~Original~~             │
│ ⚄ Melody ⚄1│ ░░  ░░░░ │ ▚▚▚▚▚▚▚▚ │ ░░▚▚ │ ▚▚▚▚▚▚▚▚▚▚▚▚ │ ▚▚▚▚▚▚▚▚ │ ░░▚▚ │ ▚▚│ playhead  │ Pattern  A A B A          │
│   Chords   │ ▒▒▒▒▒▒▒▒ │ ▒▒▒▒▒▒▒▒ │ ▒▒▒▒ │ ▒▒▒▒▒▒▒▒▒▒▒▒ │ ▒▒▒▒▒▒▒▒ │ ▒▒▒▒ │ ▒▒│           │ Fills         ‹ ⚄ ›       │
│   Bass   ● │          │ ▁▂▁▂▁▂▁▂ │ ▁▂▁▂ │ ▁▂▁▂▁▂▁▂▁▂▁▂ │ ▁▂▁▂▁▂▁▂ │ ▁▂▁▂ │ ▁▂│           │ Energy  ●7 (song: 6)      │
│   Pad      │ ▔▔▔▔▔▔▔▔ │          │ ▔▔▔▔ │ ▔▔▔▔▔▔▔▔▔▔▔▔ │          │ ▔▔▔▔ │ ▔▔│           │ ───────────────────────── │
│   Drums    │          │ ┆┇┆┇┆┇┆┇ │ ┆┇┆┇ │╔┆┇┆┇┆┇┆┇┆┇┆┇╗│ ┆┇┆┇┆┇┆┇ │ ┆┇┆┇ │╔┆│           │ CHANGES                   │
│   …        │          │          │      │╚════════⚄3══╝│          │      │╚═│           │ In this song         ×    │
├────────────┴──────────────────────────────────────────────────────────────────────┤  Drums, every chorus: T3 ↩│
│ Chorus › Drums   bars 17-24   chords: F G Am Am | F G Am E          [▾ fold]       │  Bridge energy: 7      ↩ │
│  A        A        B        A    (bar letters; selected bar's letter highlighted)  │ For every song (kept…)   │
│  kick  ●   ●   ●   ●  │ ●   ●   ●   ● │ ● ●   ●   ● │ ●   ●   ●   ●                 │  Key A         Let choose │
│  snare     ●       ●  │    ●       ●  │    ●     ●● │    ●       ●                 │ [Keep a copy]             │
│  hats  ● ● ● ● ● ● ●  │ ...                                                        │                           │
└────────────────────────────────────────────────────────────────────────────────────┴───────────────────────────┘
   overview: ▕▏ blocks at fit width, [window] = the lanes' visible range; ⚄n a take, ● a set value; ╔═╗ selection
   the page's panels, "So far" and the footer continue below, unchanged
```

**Phase 1** (scope's 1a), except the badges (M6) and the change list (2b).

**Page tests.**
- At 1280 × 800, the detail view's top is above 800 px.
- No element of the map is past the viewport's right edge.
- The section blocks' labels never overflow their blocks.

### user M8: accessibility

**Verified.**
- The page has no document-level keyboard shortcuts today. The only `keydown` handlers are the seed input's Enter
  (`P/app.js:873`), the seek bar's (`:1824`) and a one-off gesture wait (`:845-850`).
- Messages go through one `role=status aria-live=polite` paragraph (`P/index.html:124`, `announce`, `P/app.js:235`).
- The genre editor's tabs follow the WAI-ARIA tabs pattern (facts-page §5).

**Resolution.**

1. **Focus: one grid, one tab stop.**
   - The lanes are a `role=grid` (WAI-ARIA APG grid pattern), with a roving `tabindex`. Its kinds of cell are:
     - Row 0 is the section lane: `columnheader` cells, one per appearance.
     - Column 0 is the row headers: `rowheader`, one per part (M11).
     - The corner cell is the song.
     - The body cells are `gridcell`, a part in an appearance.
   - Selection is the focused cell, so the selection level is the cell's kind. No separate mode exists.
   - Arrows move within the grid. Home and End go to the row's ends, Ctrl+Home to the corner.
   - Enter on a body cell moves focus into the detail view's bar strip, a `role=listbox` of bars with their letters.
     Esc returns to the cell.
   - Esc on a body cell or a header goes to the corner. Esc on the corner moves focus to "Close map" and **does not
     close the map**.
   - Mute, solo and the die in a row header are buttons inside the `rowheader`. Tab reaches them only from the
     focused header (the APG grid's "interactive content in cells").
2. **Names.**
   - Body cell: "Bass in every chorus, 8 bars, plays, pattern A A B A, take 2". A resting cell reads "Bass in every
     chorus, rests".
   - Section header: "Chorus, the 2nd of 3 times, bars 41 to 48".
   - Row header: "Melody across the song, take 1".
   - Die: "Another take of the drums in every chorus".
   - Stepper: "Previous take", "Next take", with `aria-valuetext` "Take 3, 2 of 4 heard".
   - Badges go into the names (M6). The canvas glyphs are `aria-hidden`; the name carries what they show.
3. **Shortcuts scoped to focus.**
   - R (roll), the arrows, Enter and Esc are handled on the grid and the bar strip only, never on `document`.
     Because they are active only while that component has focus, they meet WCAG 2.1.4's "active only on focus" case.
   - Ctrl/⌘+Z and Shift+Ctrl/⌘+Z are handled on the map region, ignored when the event's target is an `input`,
     `select` or `textarea`, so a slider or the seed field keeps its own.
4. **Announcements, through the existing `announce()`** (no second live region):
   - when a remake starts from the map: "Making: drums in every chorus…", only if it is still pending after 1 s, so
     a fast swap says one thing;
   - the one-line summary when it lands;
   - "Not heard: the server is busy" on failure.
   - The pending cells get `aria-busy=true`. "Hear the unedited song" announces "Unedited" and "Edited" on toggle.

**Phase.** 1 for the grid, names, focus and scoping; 2b for the dice, steppers and announcements.

**Page tests.**
- Tab into the map lands on one cell; ArrowRight moves `aria-selected`.
- R in the seed input generates nothing.
- Esc at the corner focuses "Close map" and the map stays open.
- After a roll, `#status` holds the summary.

### user M9: sharing durability, and what the version notice keys on

**Verified.**
- `X-Song-Version` is the number only (`W/Songs/SongEndpoints.cs:164`).
- `/api/version` returns `{version, commit}` (`:33`, `VersionResponse` `:192`), read by `showVersion` for the footer
  (`P/app.js:3210-3222`).
- The MIDI label already carries the number, the commit, the seed and the genre (`SongsVersion.Label`,
  `Rmg.Core/Versions/SongsVersion.cs:23-31`).
- The link carries no version today; the plan adds `&v=`.
- `deploy.sh` raises the number only when the corpus fingerprint changes, and never on a test instance
  (`RMG_BUMP_VERSION=false`, `deploy.sh:37-39, 185-193`).
- Share today copies or hands over the link, nothing else (`P/app.js:1572-1615`).

**What to key on: neither the commit nor the bare number.**
- **The commit** changes on every deploy. Most deploys change 0 of 256 songs (the recent log), so a commit-keyed
  notice would show on nearly every old link, and a notice that always shows is read as noise.
- **The number** never moves on the test instance, though test deploys do change songs.
- **The right key is the songs' fingerprint, which is what the number stands for.**
  - `deploy.sh:180-183` already computes it (corpus plus `genres.json` hash) and records it in `VERSION`.
  - Proposed: the deploy stamps the computed fingerprint into the published app, as the build stamps the commit.
  - `/api/version` and the JSON answer add `songs: "<first 8 hex>"`.
  - The link's `v` becomes `<number>-<fp8>`, for example `v=0.7.003-E8CBCD81`.
  - On live the two parts always move together, so nothing changes there. On test the fingerprint moves while the
    number stays, so the notice shows where songs really changed.
- **Caveat.** The corpus fingerprint covers unedited songs. An engine change that moves only takes would slip past it.
  Including a few edited songs in the fingerprint is the engine cluster's call (owner question 4).

**The share sheet for an edited song.**
- Unedited songs keep today's Share unchanged, so `PhoneTest`'s share tests hold.
- For an edited song, Share opens a small popover anchored to the button (not modal):

```
  Share this edited song
  ─────────────────────────────────────────────────────────
  Link        Opens this song, with its 6 changes, in RMG.
              It plays as you hear it until RMG's songs change
              (now version 0.7.003). After that, values you set
              still hold, but takes and the rest may sound different.
                                                   [ Copy link ]
  File        The song exactly as you hear it, for good.
                                   [ .mid ]  [ .mp3 ]  [ Share file ]
```

- "Share file" shows only where `navigator.canShare({ files: [file] })` is true. It shares the current `.mid` blob,
  which needs no new request. `.mp3` runs the existing export.
- The words name a fact the user can act on, not a warning.

**Opening an edited link.** One line in `#status`, using `announce`'s non-fading form:
- Same `v`: "An edited song: 6 changes. [Open map]".
- Other `v`: "An edited song, made with RMG 0.7.003; this is 0.7.005. Values set by its maker play as set; takes and
  the rest may sound different. [Open map]".
- When only the fingerprint part differs, the line says "an earlier build" in place of the number.

**The file leads back to the song.** In phase 2a, the server appends `, edits <hash8>` to the MIDI label beside the seed
and the genre. The full link is not written, because the label should stay short. **Guess:** the hash is enough to
find the entry in "So far".

**Phase.**
- 2b: the popover, the open line and `v`.
- 2a: the label.
- The fingerprint stamp can go with `v` in 2b; it is a deploy change plus one field.

### user M10: a game developer's chorus loop

**Verified.**
- The export renders the whole song through its own `OfflineAudioContext` with a 1 s tail (`P/export.js:8, 14-46`).
- It encodes with lamejs in a worker (`P/mp3-worker.js:2`).
- Nothing renders a range.
- The bar table (phase 1) gives any appearance's start and end in seconds.

**What "export a section as a loop" requires:**

1. **The range** of the selected appearance, from the bar table.
2. **Ringing notes and reverb across the loop point.**
   - Render from the start to the end plus the tail, then add the tail's samples onto the head and cut at the end.
     This is the standard way to make a seamless loop of a rendered section.
   - It is about 10 lines over the `AudioBuffer`, and it makes the second and later passes sound as the loop does in
     a game.
   - **Guess:** whether spessasynth can start an offline render mid-song with the right programs and controllers, or
     the range must be cut out of a copy of the `BasicMIDI` first, is unread.
3. **The fill into the next section.**
   - The appearance ends with whatever leads out of it, possibly a fill toward a louder section.
   - Minimal: export the appearance as made, and prefer by default an appearance whose next appearance is the same
     section, or the last one.
   - A "no fill out" option waits for fills being settable (phase 3).
4. **The format.**
   - **MP3 does not loop gaplessly.** Encoders pad the start and end, and the gap is audible at the loop point
     ([compuphase](https://compuphase.com/mp3/mp3loops.htm),
     [Vimeo engineering](https://medium.com/vimeo-engineering-blog/a-brief-history-of-gapless-audio-and-what-you-can-do-about-it-ea9e1c343215)).
     Games use Ogg Vorbis or WAV for this.
   - The page has no Ogg encoder. A WAV writer is about 30 lines with no library.
   - So loops export as **WAV**. MP3 stays for whole songs.
5. **A MIDI of the range** for DAW users: the events in the range, notes cut at its end, the conductor track kept.
   This comes from `writeMIDI` on a trimmed copy, the same tool as part export.

**Phase.** Out of phases 1-3. Proposed as a small independent phase **"Loop export"** of 2-3 steps, after 2b and before
4. It needs only the bar table and the existing offline render, not a form. Do it if the owner names game developers as
an audience (owner question 1). The playback loop of a section stays where the plan has it.

### user M11: rolling a part across the song, and where "Map" goes

**Resolution.**
- **The part-across-the-song level is the grid's row header** (M8 gives it for free).
  - Clicking or focusing a row header selects `Song › Melody`.
  - The inspector shows its takes, with "Another take of the melody everywhere".
  - The header's die is the same action.
  - The selection levels become: song (corner), section (column header), part (row header), part in a section
    (cell), bar pattern (detail strip). One grid, five kinds of cell, no new mode.
- **The inspector orders dice from broad to narrow** for a cell: "Melody everywhere", "Melody in every chorus",
  "Bar 5's pattern (A)".
- **Instrument on a part roll.** It is kept. The instrument is its own decision and its own setting, and the narrower
  wins (scope m7 answers the plan's question 6).
- **"Map" goes in the song row** (`P/index.html:37-46`), after the "Now playing" field and before the song actions. It
  is a text button with an icon, as Share is.
  - On phones it is an icon with a transient label, as Share is (`PhoneTest` `:56-69`).
  - `PhoneTest`'s line 1 becomes `generate, autoplay, seed, map`. The seed field is flexible and narrows.
  - **Guess:** 360 px holds it. The transport line, line 2, already holds seven icons, so Map does not go there.
  - In the open map, "Close map" in the header replaces it.

**Phase.** 1 for "Map", the row header level and Close. 2b for the dice in it.

### scope M5 and feasibility minors: every request carries the edits

**Inventory of request paths** (`P/app.js` unless named):

| Path | Line | Builds today | Must carry |
|---|---|---|---|
| `generate()`: new song, remake, link, history, Previous/Next, listening | 1069 | `withSkip(requestFor(seed, requested), skip)` | the edits: `wantedEdits` for a remake, `[]` for a new song, the entry's or link's own |
| `wantedOf()`: an ask's identity, used to tell the same ask from another | 386-388 | `JSON.stringify(requestFor(seed, s))` | edits and skip, or an edit-only change looks like the same ask |
| the in-flight "newer" check: settings changed while a song came | 1092-1097 | compares identity, genre, drum groups | `wantedEdits` against the request's edits |
| `exportMp3()` | 1672 | `withSkip(requestFor(songSeed, heardSettings()), songSkipped)` | `songEdits` |
| `refreshDownload()`: the `.mid` again after a mix change | 2850 | the same | `songEdits` |
| listening `play`, which calls `generate` | 3038 | `asked` with `skipped` | `[]`, explicitly; the map is off under `?listen=` |
| link open | 3110 | `generate(linked.seed, …)` | `linked.edits` from `&edits=` |
| history replay, `playFromList` → `playNew` | 1459-1461, 355-363 | `readEntry` → settings and genre | the entry's 4th segment |
| `readEntry` | 1533-1534 | `entry.split(":")`, 3 parts | 4 parts; an empty genre is null |
| `addToHistory` entry | 1376 | `seed:settings[:genre]` | `seed:settings:genre:edits`, with the genre possibly empty |
| `IS_SONG` | `P/storage.js:52` | `^seed:settings(:genre{1,32})?$` | below |
| `songLink()`, `songName()`, `aboutSong()` | 928-939, 978-990, 964-973 | | `&edits=`, `&v=`, the hash, `isCounted` (r2) |

**One request builder.** In `song-settings.js`, beside `requestFor`:

```js
/** The request for a song: its seed, its settings, the stages it leaves out and its edits, each required. */
export function songRequest(seed, settings, { skip, edits }) {
    if (skip === undefined || edits === undefined) throw new Error("songRequest needs skip and edits");
    const request = requestFor(seed, settings);
    if (skip.length > 0) request.skip = skip;
    if (edits.length > 0) request.edits = canonical(edits);
    return request;
}
```

- `withSkip` goes away. The "no silent defaults" rule makes leaving out the edits a thrown error, not an unedited
  song.
- `app.js` adds one helper for the song as heard, used by `exportMp3`, `refreshDownload` and the cache key:
  `heardRequest() = songRequest(songSeed, heardSettings(), { skip: songSkipped, edits: songEdits })`.
- `wantedOf(seed, s, opts) = JSON.stringify(songRequest(seed, s, opts))`. It is also the cache key (M4).

**`IS_SONG`** becomes:

```
/^[0-9A-Za-z_-]{1,11}:[0-9A-Za-z_-]+(:[0-9A-Za-z_-]{1,32}|:[0-9A-Za-z_-]{0,32}:[0-9A-Za-z_-]{1,4096})?$/
```

- An empty genre is allowed only when edits follow, so `seed:settings:` stays rejected as today.
- The edits use base64url without padding, a subset of the class.
- **Guess:** 4096 characters covers a heavy session, and 50 entries stay well under localStorage's limit.

**JSON or `.mid`.** Accept scope's recommendation.
- **Every `generate()` asks for the JSON answer**, map open or not. Bar-aligned resume and the cache want one commit
  path, and a second parser for the plain answer would be a second truth.
- **`exportMp3` and `refreshDownload` ask for `audio/midi`**, because they want bytes only. That spares the server
  the view. The request body is the same builder's either way, so the edits cannot differ.
- The JSON answer keeps the old `X-Song-*` headers for one phase, so that the harness (`SongPage.cs:161`) and
  `DoubledPartTest`/`RiserTest` move in one later step.
- Before a request, both paths look in the cache (M4) by `heardRequest()`. An export with the mix unchanged then makes
  no new song.

**Page tests** (2b, when edits exist; in phase 1 the builder lands with `edits: []` and the throw):
1. **The download is the song heard.** Roll a part, then change an instrument. The `refreshDownload` request body
   recorded by `SongPage.Answer` has the same `edits`, seed and identity as the last generate. The downloaded blob,
   parsed with `BasicMIDI` in the page, has the same note-on list (time, channel, key) as the bytes the player
   loaded.
2. **The same for Export `.mp3`'s request.**
3. **A "So far" entry of an edited song** survives a reload, through `IS_SONG`, and replays with its edits in the
   body.
4. **A listening question's requests** carry no `edits`.

## Changes to the plan's text

- **The page, change list and undo.**
  - Undo walks snapshots of the song: given settings, genre, edits.
  - The change list has "In this song" and "For every song" groups, and "Keep a copy".
  - A take's cell changed by another cause is named in the summary.
- **Latency.** "Nothing is cached" becomes "an 8-answer memory cache keyed by the request, cleared on a new version".
- **Layout.**
  - A full-width region outside `.layout`, with the transport and status moved into its header.
  - The overview strip and zoom; labels by room; the inspector docked at ≥ 1280 px and a drawer below.
  - Vertical budget 552 px.
- **Selection.** One `role=grid`: the corner is the song, column headers sections, row headers parts across the song,
  cells parts in a section, the detail strip bar patterns.
- **Accessibility.** As M8.
- **Model 6, versions.** `v = number-fp8`. The share popover for edited songs. The open line.
- **Export.** "Loop export" as an optional phase between 2b and 4 (WAV, tail wrapped).
- **Code.** `songRequest(seed, settings, {skip, edits})` is the only request builder. Its 12 call sites are as the
  inventory.

## Guesses

1. An answer with its view is 60-150 KB, so 8 cost about 1 MB.
2. A cache hit's swap, spessasynth's load plus a seek, takes about 100 ms (unmeasured, as in `r2-page`).
3. Moving `.row.transport` and `#status` between parents keeps every listener and test selector working. They are
   located by id, and `PhoneTest` runs with the map closed.
4. Map fits on `PhoneTest`'s line 1 at 360 px with the seed field narrowed.
5. spessasynth can render a range offline, either from a mid-song start or from a trimmed `BasicMIDI` copy.
6. The deploy can stamp the fingerprint it computes into the app, as the build stamps the commit.
7. A label of 8 hex for the edits is enough to find a downloaded file's song again.
8. 24 px per bar is enough for the glyphs to read as patterns. 16 px per bar as the "fit" threshold is taste.

## Owner questions

1. **Game developers as an audience?** If yes, "Loop export" (WAV, 2-3 steps) goes between 2b and 4. If no, it is
   left out with that reason.
2. **The version notice on test.** Key `v` on the songs' fingerprint, so that test links say when songs changed under
   the same number? It needs the deploy to stamp the fingerprint, and one field on `/api/version`.
3. **The share popover for unedited links too?** Their seeds drift across versions in the same way and say nothing
   today. Proposed for edited songs only, which keeps Share as it is for most songs.
4. **Should the corpus fingerprint include a few edited songs** (takes and set values), so that a change moving only
   takes raises the version? This is shared with the engine cluster.
