# r1: the page's engineering

Standpoint: building the track editor into the page as it is (plain ES modules, esbuild, no framework, spessasynth
from the CDN, Playwright page tests). Read at `fe19afbe`. Nothing built, run or measured. `C/` = `Rmg.WebApi/Client/`.
Facts already in `01-facts-page.md` and `01-facts-engine.md` are cited by their section, not repeated.

## Recommendations

1. **One request, one make, one response.** When the editor is open, the page asks the same `POST api/songs/generate`
   with `Accept: application/json` and gets one JSON body: `{seed, version, genreKey, report, structure, midi}`,
   `midi` the file in base64. Without that header the endpoint answers the MIDI as today. No second request (it
   would make the song twice), no structure in a header (a header grows with the song and proxies cap headers), no
   multipart (`fetch` parses only `multipart/form-data`, and by hand otherwise).
2. **The structure comes from the server; the notes come with it.** The `structure` holds the song's time base
   (bars with their start tick and second, beats a bar, appearance key and bar within it), the sections and their
   appearances, each part's lanes and the decisions behind them with drawn/given and their addresses, and each part's
   notes as columnar integer arrays in ticks. The MIDI is parsed only by the player. Parsing it on the page
   (`BasicMIDI.getNoteTimes`, which spessasynth_core has) would give notes by channel in seconds with no address, no
   pattern, no given/drawn, so it cannot stand alone, and joining it to a structure is two sources for one song.
3. **Draw in musical time.** Every view's x axis is ticks (bars), never seconds: tempo ramps, rubato and section
   tempos make seconds uneven. The playhead maps the player's seconds to ticks through the bar table (piecewise linear
   within a bar).
4. **Rendering is hybrid, no library.** DOM (and small SVG) for what is clicked, read, tested and focused: the
   section strip, lane blocks (one per appearance × part, about 150, not one per bar), selection, the inspector.
   Canvas 2D for what is dense: the notes inside lane blocks, the piano roll, the drum grid. The playhead is one
   absolutely positioned element moved by `transform: translateX`, never a canvas redraw. Canvases are the size of the
   viewport, not of the song (virtualised: draw the visible tick range), scaled by `devicePixelRatio`.
5. **The editor is a mode of the same page, not a modal and not a new page.** A button on the song panel switches the
   body to `editing`: the layout widens to the viewport, the transport stays (docked at the bottom), the settings
   panels fold away. A modal `<dialog>` hides the transport and locks the page (`html:has(dialog:modal)`,
   C/app.css:1849-1865); a separate HTML page would load the player and soundfont a second time and split the state
   the "So far" list, the URL and the mix live in.
6. **Its code is its own folder, loaded on opening**, through a dynamic `import("./editor/index.js")` with esbuild's
   `--splitting` added to the bundle command (Client.targets:71). It talks to app.js through one narrow host object;
   app.js gains a button, the host and a few generalisations, not the editor's state.
7. **The edit document is a value inside the settings.** `settings.edits` (a canonical map from an edit's address
   to what it gives: a value or a reroll's salt), so that the existing remake path does the work: `settingsChanged(true)`
   → `scheduleRegeneration` (200 ms debounce, abort the in-flight remake) → `generate` → swap. `identityOf` includes
   the edits, so a change made while one is on its way is remade once it lands (C/app.js:1096-1103) and a song is named
   by its edits too.
8. **Undo and redo are a stack of `{settings, edits}` snapshots** (small values), kept by the editor's store, each
   step a remake; an LRU of the last ~16 responses keyed by the request's canonical JSON makes undo and redo instant
   and costs the server nothing.
9. **Links carry edits in the URL** as `&edits=`: canonical JSON, `deflate-raw` (`CompressionStream`), base64url.
   Rerolls and given values are tens of bytes each; past a cap (about 1,500 characters) the document is kept by the
   server under a key like a genre, but **only when shared or listed**, never per remake, since every generate with a
   new genre already spends one of 200 a day per network (Genres/GenreStore.cs:37-47) and rerolls would spend them in
   minutes.
10. **Keep the existing request policy; add no second one.** Abort-and-replace with a 200 ms debounce holds at most
    one remake and one download refresh in flight per page, under the 4-per-client queue limit
    (Songs/SongQueue.cs, Program.cs:67). The editor's JSON response carries the MIDI, so a remake from the editor
    needs no `refreshDownload` (C/app.js:2817-2860).
11. **A swap keeps the bar, not the fraction.** `pendingSwap`'s `share` (C/app.js:582, 590) becomes a place
    `{appearanceKey, barInAppearance, beatInBar}` read from the old song's bar table and found in the new one's;
    falling back to the same bar number, then to the fraction. Optionally the swap waits for the next bar line
    (at most one bar) so the cut lands on the beat.
12. **On a phone**: the overview (sections × lanes, scrolled sideways inside its own box) and the inspector (reroll,
    give, reset, 44 px targets) work; the piano roll and drum grid are shown read-only at 360 px; editing a note is for
    a fine pointer.
13. **Tests**: the editor's pure modules (time base, document, layout) are tested in the page like `harmony.js`
    (HarmonyTest.cs:14-22); views by DOM locators and by clicking at coordinates the layout function gives; the request
    policy by `SongPage`'s recorded requests, `Slow` and `Busy`. No screenshots. About 10-15 tests, a few seconds.
14. **Enable compression of JSON** (ASP.NET `ResponseCompression` for `application/json`, or `encode` in the
    Caddyfile): neither is on today (no `UseResponseCompression` in Rmg.WebApi; README.md:368-373 Caddyfile has none).

### Module layout

```
Client/
  app.js                  + "Edit" button, editorHost (below), swap by place, settings.edits in identity/URL/list
  song-settings.js        requestFor() sends edits; applyReport() unchanged
  settings.js             identityOf() + edits key; readSongLink() reads &edits=
  storage.js              IS_SONG accepts the edits field; rmg.edit-draft (the open document)
  editor/
    index.js              openEditor(host): mounts the mode, wires store <-> views <-> host   (lazy chunk)
    document.js           pure, no imports: canonical edits, add/remove/replace by address, encode/decode for URL
    store.js              createStore(): get, change(next, {undoable}), undo, redo, subscribe; holds selection too
    timebase.js           pure, no imports: bar table; ticksAt(seconds), secondsAt(ticks), placeAt(seconds), secondsOf(place)
    model.js              structure JSON -> lanes, blocks, decisions, notes (columnar, sliced by tick range)
    views/
      overview.js         DOM section strip + lane blocks; one canvas behind for the blocks' notes
      roll.js             canvas piano roll / drum grid (rows = pitches or drum pieces), one module for both
      inspector.js        DOM: the selection's decisions, drawn/given, reroll, give, reset; reuses genre tile patterns
      playhead.js         one overlay element per view, transform only; follow-scroll while playing
      canvas.js           DPR sizing, visible range, ResizeObserver, redraw on next frame only
```

The host object app.js hands to `openEditor`:

```
{
  song():           { seed, version, report, structure, settings }     // the song on the page now
  onSong(fn):       called after every swap with the new song
  onTick(fn):       called from render() each frame while playing, with seconds (no second rAF loop)
  change(settings): settingsChanged(true) with the new settings (edits inside), which remakes
  seek(seconds):    the seek bar's own path (pendingPlace, SETTLE_MS)
  close():          leaves the mode
}
```

### Data flow

```
 user action (reroll, give, undo)
        |
        v
 editor/store  --{settings, edits}-->  host.change()  -->  app.js settingsChanged(true)
        ^                                                       |
        |                                          scheduleRegeneration (200 ms, abort older)
        |                                                       |
        |                                   LRU hit? ----yes---> deliver at once
        |                                                       | no
        |                                  POST generate, Accept: application/json
        |                                                       |
        |                         {seed, version, genreKey, report, structure, midi(base64)}
        |                                                       |
        |                     applyReport, readHarmony(midi), offerDownload(midi), URL, So far
        |                                                       |
        |                     place = old timebase.placeAt(t); t' = new timebase.secondsOf(place)
        |                                                       |
        +---- host.onSong(song) <---- player.loadSong(midi); currentTime = t'; play if it was
                    |
              model.js -> views redraw (visible range only)
              render() each frame -> host.onTick(seconds) -> playhead translateX(timebase.ticksAt(s))
```

## Reasoning

### 1. Data for the views

What the page has today: the section starts and roles from `X-Song-Settings` and the chords from MIDI markers
(01-facts-page §3). A lane view needs bars, appearances and which part plays where; a piano roll needs notes per part;
an inspector needs the decisions and whether each was drawn or given; a reroll needs an address. Only the server has
the last three.

- **MIDI parsing on the page would work for notes alone.** spessasynth_core 4.3.22 (already in the import map,
  C/index.html:15, and loaded at start since app.js imports export.js statically, C/app.js:7, export.js:1) has
  `BasicMIDI.getNoteTimes(minDrumLength)`, which returns 16 channel arrays of `{midiNote, start, length, velocity}`
  with start and length in seconds (read in the CDN source, `getNoteTimesInternal`). The page could map channels to
  parts (`channelsOf`, C/app.js:2266) and drum notes to groups (`drumGroupOfNote`, C/app.js:141). But it loses ticks
  (bars must come back from seconds through tempo changes), it merges a part with nothing to tell which pattern, bar
  letter or stage a note came from, and the notes are the realised ones (pocket shifts, ornaments) with no address to
  edit them by. Note-level editing needs the server's addresses anyway, so the notes may as well come with them.
- **Header: no.** The structure is tens of kilobytes. Chromium allows about 256 KB of response headers
  ([Chromium review 1566703002](https://codereview.chromium.org/1566703002)), Caddy reads up to 10 MiB from upstream
  ([Caddy reverse_proxy docs](https://caddyserver.com/docs/caddyfile/directives/reverse_proxy)), but nginx's default
  `proxy_buffer_size` is 4-8 KB and Apache's mod_proxy caps a header line at 8 KB
  ([Red Hat](https://access.redhat.com/solutions/5774021)); a self-hoster behind one of those would get a 502 on long
  songs. The `X-Song-Settings` header itself is already 2.5-4 KB by estimate (01-facts-page, Not verified).
- **A second request: no.** Generation is all or nothing (01-facts-engine §7); a structure endpoint would make the
  song again, through the queue, doubling the server's work per edit, or need a server-side cache of made songs keyed
  by request (new state, misses after a restart).
- **Combined JSON with base64 MIDI: yes.** MIDI is about 30 KB (01-facts-engine §7), 40 KB in base64. Notes as
  columnar arrays per part (start, length in ticks, pitch, velocity; ~2,500 notes median) are about 40-50 KB as JSON
  text; decisions a few tens more. About 100 KB raw, perhaps 25-35 KB gzipped (guess). Decoding: `atob` into a
  `Uint8Array`, or `Uint8Array.fromBase64` where present. Same endpoint, chosen by `Accept`, so the queue, the abort
  handling, the genre keeping, the logging and `SongPage.Answer`'s routing (SongPage.cs:200-201) all hold unchanged.
- **When to ask for it.** Only while the editor is open (or has been this visit). Opening the editor on a song that
  came as plain MIDI asks for it once more (a same-seed remake, ~0.3 s median make on the dev server, 01-facts-engine
  §7), which swaps in the identical song at the same place. Whether every song should come as JSON is a question for
  the owner (below).
- **Caching.** POST is not cached by the browser. An in-page LRU keyed by the canonical request JSON (deterministic:
  same version + request = same song) serves undo, redo and going back to an earlier reroll. A GET form cached
  `immutable` by version is possible but adds a version handshake; not worth it now.

### 2. Rendering

Sizes: 100-300 bars × up to 10 lanes; a part's notes in the hundreds to thousands, a whole song ~2,500 (median).

- **SVG** is comfortable up to a few thousand elements and gives hit testing, focus and test locators for free; it
  slows past ~10k nodes and on every zoom re-layout. Fine for the section strip and the lane blocks (~150 blocks).
- **Canvas 2D** draws a few thousand `fillRect`s in well under a millisecond (guess, typical); hit testing is a lookup
  in the layout the code already computed. Right for notes. It must not be the song's width: Chromium caps a canvas
  at 32,767 px a side and ~268 M px area (guess from memory, not checked), and a 300-bar song zoomed to 200 px a bar
  is 60,000 px. So a canvas the size of the visible box, inside a native scroll container whose content is a sized
  spacer; on `scroll` and zoom, redraw the visible tick range on the next frame.
- **DOM per note**: no; thousands of nodes re-laid out on zoom.
- **The playhead at 60 fps**: `render()` already runs each frame while playing (C/app.js:2895-2957) and updates the
  seek bar and meters; the editor adds one callback to it (`host.onTick`) and moves one element by transform, which is
  compositor-only. Follow-scrolling sets `scrollLeft` at most when the head leaves the view, and stops while the user
  scrolls. Budget: under 1 ms a frame for the editor while playing; a full redraw of the visible notes only on scroll,
  zoom, selection and a new song.
- **Libraries**: none. A framework would split the page in two styles (the rest is factories returning
  `{element, open, close, refresh}`, 01-facts-page §1); piano-roll widgets (webaudio-pianoroll and the like) bring
  their own model of notes and editing that the server-addressed model does not fit; D3 is not needed for a linear
  tick scale. The genre editor's `genre-charts.js` SVG helpers are reusable for the inspector's small charts.

### 3. Code organisation

app.js is 3,223 lines of module-level `let` state (C/app.js:112-224). The editor must not add to it.

- **The editor's state lives in its own store** (`editor/store.js`): the document stack, the selection, the zoom, the
  scroll. About 40 lines: a value, `change`, `undo`, `redo`, `subscribe`. No event bus; views subscribe to the store
  and to `host.onSong`.
- **app.js keeps the song's state** (seed, settings, channels, the player) and lends it through the host. The edits
  are part of `settings`, because the remake, the restore on failure, the newer-than-requested check, the URL and the
  list all already key off `settings` (C/app.js:1032-1189); a parallel `edits` variable would need each of those paths
  duplicated.
- **Small generalisations to app.js**, each testable on its own: the swap by place (§5), `render()` calling tick
  listeners, `generate` reading the JSON form. Extracting `requestSong`/the response reading into `song-source.js`
  would help both, but is optional.
- **Pure modules with no imports** (`document.js`, `timebase.js`) can be loaded into a test page from their source as
  `HarmonyTest` does with `harmony.js` (a blob URL cannot resolve relative imports).

### 4. The edit document

- **Shape** (the engine researcher owns the addresses; this is the container):
  `edits: { "<address>": { give: <value> } | { reroll: <salt> } }`, canonical (keys sorted), small integers, no
  floats. Keyed by address, so an edit replaces an earlier one at the same place and the order of making them does
  not matter: the canonical form is the identity, which is what `identityOf`, the LRU and the link need. Note-level
  edits, if any, are larger (`{ notes: [...] }` under a bar's address).
- **Size**: a reroll ~10-20 bytes canonical; twenty edits ~400 bytes; deflated and base64url, a few hundred
  characters. The settings are 74 characters (C/settings.js:79-87).
- **Where kept**:
  - the current draft in localStorage `rmg.edit-draft`, written as it changes, so a refresh restores the editor;
  - the URL `&edits=` when named (below), written by `rememberSong` as today (`replaceState`, never `pushState`:
    every edit is not a place to go back to; undo is the editor's);
  - the "So far" entry string gains a field `seed:settings[:genreKey][:edits]`, `IS_SONG` widened
    (C/storage.js:52, 164-182); 50 entries × ≤1.5 KB = 75 KB of localStorage at worst, well within it;
  - past the URL cap, kept by the server like a genre (canonical form, SHA-256 key, daily caps), **asked for only on
    Share or when the song enters the list**, not on each remake;
  - IndexedDB only if note editing makes documents large (the `rmg` database exists, C/storage.js:222-270).
- **Naming**: `isNamed()` (C/app.js:919-921) gains "and its edits are in the URL or kept". An edited song with its
  edits named gets a link, history, share and rating under its own name (`seed[.identity][~genre][!edits]`), so it is
  never rated as the unedited song (01-facts-page §9). The server's `SongSettings.Parse` and the analytics would have to
  read the edits too, or the page sends edited songs' events with the edits key only; owner's call.
- **Undo/redo**: snapshots of `{settings, edits}`, capped at ~100, kept in memory for the editor's session (and the
  draft persisted); a slider moved in the editor's mode is one step when released (`change`, not `input`).
- **Versions**: a document is made against a songs' version; under the next version it plays what that version makes
  of the same addresses, as a seed does today ("same seed, same song, in the same version"). An address the new
  version does not know should be reported and dropped, not fail the request (engine's call).

### 5. Latency and continuity

- **Make time** is the latency: 0.12-0.14 s a song warm on one core (CLI), 315 ms p50 / 1,285 ms p90 on the dev
  server, plus ~20-80 ms render (01-facts-engine §7). Plus the 200 ms debounce, transfer and spessasynth's parse.
  Expect ~0.5 s from a click to sound typically, 1.5 s at p90 (guess).
- **Rapid rerolls**: with abort-and-replace, clicking faster than the make time means only the last is heard; the
  server cancels the aborted ones between stages (Songs/SongQueue.cs:64-71, 92, 104-108), so their cost is small and
  the page never holds more than one remake in the queue. A musician auditioning rerolls listens for a few seconds
  each, so starvation is unlikely. If it shows, the fallback is "one in flight, latest pending" (no abort; at most two
  requests). Either keeps under 4 waiting per client.
- **Two paths would be worse**: an editor fetch beside `scheduleRegeneration` would race it, double the queue use and
  skip the restore and newer-settings logic.
- **The download refresh** asks the whole song again after a mix change (C/app.js:2817-2860); with the JSON form the
  remake's own MIDI is the download, and mix changes stay as they are.
- **Same bar, not same fraction** (today `share = currentTime / duration`, C/app.js:582-590). A reroll of the second
  chorus that changes its length would move every later fraction. Needed: each song's bar table (from `structure`)
  with each bar's appearance key and index within it. `placeAt(t)` in the old song → `secondsOf(place)` in the new
  one; if the place is gone (the form changed), the same bar number, clamped; then the fraction. The seek replays the
  song up to the place (01-facts-page §4), and the position reads stale for ~250 ms (`SETTLE_MS`), so the editor passes
  the target time to `render` as seeking does.
- **On the beat**: the swap can wait in `deliverPending` until the playing song crosses its next bar line (checked in
  the tick), then load and seek to the matching bar's start: the cut lands on a downbeat. At most a bar's wait (2 s at
  120 bpm in 4/4). Notes sounding at the cut are dropped by `loadNewSongList` (guess); a sustained pad is heard to stop.
  Whether this is worth it is a listening question.

### 6. Phones

At 360 px (PhoneTest.cs:11-35 asserts `scrollWidth == 360` and no button, input, select or **canvas** past the
right edge): every editor view sits in an `overflow-x: auto` box at most the viewport wide, and canvases are sized to
that box, so the assertion holds by construction. A lane header column of ~64 px leaves ~280 px for bars: 4-8 bars at
a readable zoom; the overview scrolls sideways. Touch: 44 px targets under `pointer: coarse` (C/app.css:1826-1847);
pinch to zoom on the overview via pointer events (two pointers) or zoom buttons only (simpler, recommended first).
The piano roll at 360 px shows ~2 bars; read-only there. A PhoneTest case per new view: open the editor at 360 px,
nothing past the edge, the inspector's reroll reachable.

### 7. Testing

- **Pure logic in the page from source** (HarmonyTest's pattern): `timebase.placeAt/secondsOf` against the structure
  of a real response; `document.js` canonical form and URL round trip; the layout function (`layout(model, view) →
  rects`) for a known song.
- **Views by DOM**: section blocks and lane blocks are elements with `data-appearance`, `data-part`; the inspector's
  controls are buttons with aria-labels. Canvas content is checked through the layout, not pixels: click at a rect's
  centre (from the layout) and assert the selection the inspector shows. Pixel or screenshot tests are slow and break
  on any style change.
- **Requests**: `SongPage.Answer` already records each generate's body and `x-song-settings`, can `Slow` and `Busy`
  (SongPage.cs:173-205). Tests: a reroll sends one request with the edit; three quick rerolls under `Slow` leave one
  request standing and play the last; undo after two rerolls sends nothing (LRU) and plays the first; a 429 retried.
  The recorder reads the response header; with the JSON form it needs to read the body's `report` instead (a small
  harness change).
- **Continuity**: seek to a bar, reroll a part, assert the new position is the same bar (from the time base), not the
  same fraction, with a seed whose reroll changes the length.
- **Budget**: 147 tests in ~40 s with 4 pages at once (Parallelism.cs). Each editor test is one or two generates
  (~0.3-1 s) plus browser work; 10-15 tests add roughly 5 s.

### 8. Bundle and load

`index.js` is 311 KB minified, 84 KB gzipped (built bundle in obj/client/bundle, measured with `gzip -c | wc -c`); 282
KB of the source is `genres.json` (C/genres.js:1). The editor would add perhaps 40-80 KB minified, 12-25 KB gzipped
(guess). Lazy loading keeps it off every first visit: `--splitting` with `--format=esm` and an `--outdir` (both already
set) turns a dynamic `import()` into a chunk beside `index.js` in the hashed assets folder, which the `immutable`
caching already covers. esbuild calls splitting "still a work in progress" with a known ordering issue for imports
across chunks ([esbuild docs](https://esbuild.github.io/api/#splitting)); the page has no side-effect-ordering
dependencies across modules that would hit it (guess). Not a separate entry point loaded by URL: that would bundle
`storage.js`, `text.js` and the rest twice, with two copies of their module state. CSS: add the editor's rules to
`app.css` (a few KB) rather than a lazily loaded stylesheet; esbuild does not inject CSS for a dynamic chunk (guess).

## Guesses and unverified

- The JSON structure size (~100 KB raw, 25-35 KB gzipped) is estimated from shapes, not measured.
- Canvas limits (32,767 px a side) and drawing cost are from general knowledge, not checked for current Chromium.
- That `loadNewSongList` cuts sounding notes at the swap, and how long spessasynth takes to parse and seek a 30 KB
  song, are not measured; the bar-line swap's value depends on them.
- That rapid rerolls under abort-and-replace do not starve in practice is a judgement about how people audition.
- That esbuild's splitting causes no ordering issue for this page's modules is not checked by building.
- Click-to-sound latency (0.5 s typical, 1.5 s p90) adds make times from a dev database to guessed overheads.
- Chromium's 256 KB header cap is from a 2016 change; current value not checked in source.
- That no compression sits in front of the live server (README's Caddyfile has none; the live deploy's was not read).

## Questions only the owner can answer

1. Should every song come as JSON (structure and base64 MIDI) once the editor exists, or only while it is open,
   which costs one extra make on opening?
2. Is the editor a mode of the main page (recommended) or something you want reachable on its own (`?edit` in a link
   opening straight into it)?
3. An edited song's identity: should it be rated and counted in analytics under its own name (server parsing of edits
   needed), or withheld from ratings and analytics like a song with skipped stages?
4. Sharing an edited song: is a long `&edits=` in the URL acceptable, or should every shared edited song go through a
   server-kept key (short links, a store that grows)?
5. Should a swap wait for the next bar line (musical, up to a bar late) or happen at once (immediate, mid-bar)?
6. On phones: is a viewer-plus-inspector (reroll, give, reset; no note editing) enough?
7. Undo across the editor's session only, or persisted with the draft across reloads?
