# 01 facts, the page and API half

These facts come from reading the code at `fe19afbe`. Nothing was run. Paths are relative to the repo root, and
`C/` stands for `Rmg.WebApi/Client/`. Anything inferred instead of read is in the last section, "Not verified".

## 1. Page architecture

| Fact | Where |
|---|---|
| No framework. Plain ES modules, with the DOM built by `document.createElement`. A component is a factory closure that returns `{ element, open, close, refresh }`, for example `createGenreEditor`, `createGenreManager`, `createGenreTune`, `createListeningStrip` and `createPulse` | C/genre-editor.js:35, C/genre-manager.js:11, C/genre-tune.js:39, C/pulse.js |
| Bundled by esbuild 0.28.2. The binary is pinned and checked against an integrity hash. The entry points are `index=app.js index=app.css dashboard=… admin=… mp3-worker=…` with `--bundle --minify --sourcemap --format=esm`. spessasynth_lib, spessasynth_core, stb-vorbis and `https://*` stay external: they come from the CDN through the import map in index.html | Rmg.WebApi/Client.targets:22-27, :71; C/index.html:11-24 |
| The bundle goes to `wwwroot/assets/<sha256-8hex>/`, served `immutable` for a year. The HTML is served `no-cache`. `{{assets}}` and `{{version}}` are substituted into the pages at build time | Client.targets:132-182; Program.cs:142-154 |
| `genres.json` (the presets) is imported into the bundle as JSON. `listening.json` is copied beside the page and fetched only in listening mode | C/genres.js:1,12; Client.targets:96; C/listening.js:13 |
| `app.js` is 3,223 lines and holds the whole page: one module with module-level `let` state (`settings`, `songSeed`, `songSettings`, `channels`, `levels`, `others`, `partsInSong`, `songSections`, `songHarmony`, `arrival`, and so on) and sections marked `// --- name ---`: soundfont 390, generating 854, the settings kept 1287, the songs so far 1326, sharing 1564, exporting 1651, transport 1707, the settings 1868, the genre 2086, the download 2817, sections 2862, ticking 2895, wiring 2998 | C/app.js:112-224, markers by grep |
| Module sizes: genre-editor.js 639, genre-tune.js 664, genre-charts.js 228, genre-manager.js 122, settings.js 284, song-settings.js 133, storage.js 270, player.js 228, listening.js 178, export.js 79, harmony.js 76, pulse.js 67, tally.js 67, busy.js 31, dialog-parts.js 36, media-session.js 138, instruments.js 134, app.css 2,418 lines | `wc -l` |
| Modules talk through imports and callbacks passed into the factories (`onPlay`, `onSave`, `onDelete`, `knows`, `choiceOf`, `asFile`). There is no event bus and no store. app.js owns the state and calls `showSettings()` and `settingsChanged()` to redraw and act | C/app.js:1927-1981, 2645, 2693 |
| CSS is one global stylesheet with custom properties on `:root` (section 10) and BEM-less class names. No CSS modules and no preprocessor | C/app.css:1-27 |
| Layout: `.layout` is a grid, max 1000 px, of `main` (max 760 px) plus a 220 px side column. The "So far" list `.side` is absolutely positioned to the right of `main`. Panels in `main`: the song panel (`section.panel.song-panel`) is always open. Composition, Parts and Soundfont are `<details class="panel">` that fold, with a summary saying "All drawn" or "N given" | C/app.css:87-113, 508-514; C/index.html:28-210 |
| Dialogs are native `<dialog>` with `showModal()`: `.genre-manager`, `.genre-dialog` (the editor, 720 px wide), `.genre-tune` (1040 px, opened over the editor). The page is locked while one is open (`html:has(dialog:modal){overflow:hidden}`). The backdrop is `rgb(0 0 0/.5)` | C/genre-editor.js:53,633; C/genre-tune.js:659; C/app.css:816-847, 1849-1865 |
| Reusable bits: `dialog-parts.js` (`button(text,title,action,class)`, `downloadJson`, `jsonFileInput`), `busy.js` (`showWork(host,label,fraction)` / `hideWork`, a progress bar on any element), `text.js` (`minutesAndSeconds`, `showStatus`), `pulse.js` (a canvas level dot per part, in a hue) | C/dialog-parts.js:1-36; C/busy.js:6-31; C/pulse.js |

## 2. The song lifecycle on the page

**Request.** `requestFor(seed, settings)` builds the JSON (C/song-settings.js:54-75). It is POSTed to
`api/songs/generate` by `requestSong`, which retries a 503 or 429 up to 3 times after `Retry-After`, clamped to 1–10 s,
times 1 to 1.5 at random (C/app.js:995-1021). `generate()` (C/app.js:1032-1189) does the following:
- aborts the previous new-song ask (`arrival.controller.abort()`). The latest ask wins (`playRequest` counter, :355-370)
- reads the body as an `ArrayBuffer` and parses the headers:
  - `X-Song-Settings`: the JSON `SongReport`, every value drawn or given (:1086)
  - `X-Song-Seed`: Base62, the seed actually used (:1110)
  - `X-Song-Version`: the songs' version number (:1123)
  - `X-Genre-Key`: the server-kept genre key, or none for a preset or none kept (:1119)
- `applyReport(settings, report)` merges the drawn values into the settings, leaving the given ones as given, and returns
  the channel map (C/song-settings.js:85-127)
- `readHarmony(song)` parses the markers (:1114). `showSections(report)` draws the section marks (:1125)
- it adds the song to the history, rewrites the URL, and offers a blob URL for `.mid` download (:1131-1137)
- it sets `pendingSong` and calls `deliver()`, which hands the song to the player after the first user gesture
  (:1153-1158, 527-624)

**Remake "from the same seed going on from the same place".** A setting that changes the notes calls
`settingsChanged(true)`, which calls `scheduleRegeneration()` (C/app.js:2693-2701):
- a debounce of `REMAKE_WAIT = 200 ms` (:1191-1217), then `generate(songSeed, { isRemade: true })` with the same seed
  and the new settings
- the remake replaces the old song where it plays. `pendingSwap = true` (:1155) makes `deliverPending` record
  `share = currentTime / duration` and `wasPlaying`, load the new song, then set
  `currentTime = share * newDuration` and resume (:580-596)
- the place kept is therefore **the same fraction of the song**, not the same bar or second
- a remake keeps its place in the "So far" list (:1374-1402)
- settings changed while a song is on its way are compared by identity, genre and drum-group volumes. Those that differ
  are put back and remade once it lands (:1096-1103, 1141-1146)

**Mix-only changes** (instrument, volume, pan, the song's volume) are heard at once through the player's channel locks
(`settingsChanged(false)`, :2723-2804). Separately, the server is asked again for the `.mid` with the mix after 400 ms
(`refreshDownload`, :2817-2860). That is a whole second generate request through the same queue.

**URL.** `?song=<seed>&settings=<text>&genre=<key or preset id>`, written by `history.replaceState({ rolled }, …)`, never
pushed (C/app.js:904-942). `?listen=<question id>` enters listening mode (:3010). Old `?seed=` is deleted (:934).
`readSongLink` reads the link (C/settings.js:135-147); an old 64-digit seed is read by `readLinkedSeed` (:124).
- The settings text is format `B`: 1 format character + 70 fixed characters + 3 mood characters = **74 Base62
  characters** (C/settings.js:79-87, computed). It holds 39 step values (0–61) a character each, then packed bits: the
  given flags, key, meter, mode, each part's plays, pan-given and 7-bit program, the drum pieces given and 23 piece
  bits. Mirrored server-side by `SongSettings.Format/Parse` (Songs/SongSettings.cs:499-605).
- A song's **name** is `seed[.identity][~genreKey]`. `identityOf` packs only what changes the notes: the given flags,
  the given values, the parts' plays, the drum pieces, the mood (C/settings.js:274-284; server
  `SongSettings.Identity` :646-661). Mix values are not in the identity.
- `isNamed()` = no stages skipped, and (a genre key exists, or no genre is sent) (C/app.js:919-921). A song that is not
  named gets no URL rewrite, no history entry, no share and no rating (:904-906, 1129, 274-279, 2974-2977).

**"So far" list.** These are `<button data-entry>` elements in `#history`, newest first, `SONGS_KEPT = 50`
(C/app.js:1326-1562). Each entry string is `seed:settingsText[:genreKey]` (:1376). It is stored in localStorage
`rmg.songs` and checked against `IS_SONG` (C/storage.js:52, 164-182). Clicking an entry replays it with its settings and
genre; Previous and Next walk the list (:1441-1526). A genre is found by its key through a preset id, then the local
copy, then `GET api/genres/{key}` (:1490-1505).

**Storage.** Keys in localStorage (C/storage.js:1-13):

| Key | Holds |
|---|---|
| `rmg.settings` | the given settings only, format B text |
| `rmg.genre` | `{preset:id}` or a whole genre |
| `rmg.genres` | own genres, an array |
| `rmg.genre-copies` | genres of the listed songs by key |
| `rmg.anyGenre` | the "Any genre" flag |
| `rmg.songs` | the history, as above |
| `rmg.song-ratings` | `version:songName → up/down`, max 500 |
| `rmg.keep-soundfont`, `rmg.autoplay`, `rmg.genre-principles` | opt-out flags |

IndexedDB database `rmg`, store `soundfonts`, key `current`: the soundfont blob only (:222-270). The MIDI bytes are
not persisted. Only the current song's bytes live in memory and in a blob URL (C/app.js:1273-1283).

## 3. What the page knows of a song's structure

| Known | Source | Where |
|---|---|---|
| Sections: `start` (seconds), `role` ("verse", "chorus", …), `soloists` | server, `SongReport.Sections` | Songs/SongReport.cs:373-376, 391; C/app.js:2872-2882 |
| Song length in seconds | server `report.seconds`, then the player's `duration` once loaded | C/app.js:194, 2874 |
| Chords: `{seconds, key ("A Dorian"), chord ("Dm7" or "N.C."), bpm, meter}` at each change | **parsed from the MIDI**: first-track meta markers `"Key Mode: Chord"`, tempo (0x51), meter (0x58) | C/harmony.js:16-71, 74-76 |
| Parts: per role, `plays` (drawn or given), `channel`/`double`/`riser` (1-based), `level`, own `instrument` (GM program), own `pan` (step) | server `SongReport.Parts`, for all 10 roles including `riffTwin` | Songs/SongReport.cs:350-361, 407; C/song-settings.js:92-126 |
| Drum groups present, drum pieces played | server report | C/song-settings.js:124-125 |
| Drum note to group map, tempo and length steps, meter and mode names | server `GET api/songs/options` | C/app.js:2236-2260 |
| Every drawn or given scalar (unconventionality, 9 facets, tempo step, key, meter, mode, swing, length, darkness, intensity) | server report, each as `{value, isGiven}` | Songs/SongReport.cs:311-327, 395 |

Not on the page: bars, beats, a bar grid, per-section chords or patterns, section energy or density, notes per track,
key changes (except as they show in the markers), per-section tempo or meter (except through markers and tempo
events). The MIDI is otherwise parsed only by spessasynth: the sequencer for playback, and `BasicMIDI.fromArrayBuffer`
in export.js:16 for the duration. The richer `SongDescription` (sections with bars, energy, density, texture, key, bpm,
drums; parts with instruments; key changes) exists only behind the admin endpoint (section 6).

## 4. The player (C/player.js)

- **spessasynth_lib 4.3.14** from the CDN: a `WorkletSynthesizer` on an `AudioContext`, then a limiter
  (`DynamicsCompressorNode`, threshold -3, ratio 20), then the speakers. One `AnalyserNode` per MIDI channel (16)
  reads levels. A `Sequencer` plays the file (:211-227, 20-22).
- **The audio stack is built lazily** on the first gesture (`getPlayer`, :202). The song and the soundfont are fetched
  at page open and wait in `pendingSong` and `pendingSoundFont` (C/app.js:522-535).
- **Loading:**
  - `loadSong(buffer)` unlocks every channel's preset, volume and pan, then calls
    `sequencer.loadNewSongList([{binary}])` (:62-71). The whole song is replaced; there is no partial update.
  - `nextSong()` resolves on the sequencer's `songChange`, or after 5 s at most (:47-50).
  - After the load, app.js reapplies the mix (`applyMix`, C/app.js:2795-2804), the mutes (:2528-2542), and the place
    for a remake (section 2).
  - Swap latency is therefore the server's generate time, plus the transfer, plus spessasynth parsing. No figure is
    measured on the page.
- **Seeking:**
  - `currentTime` set on the sequencer (:95-101). A seek replays the song up to the place, so app.js moves the
    sequencer only on the seek bar's `change`, not on `input` (C/app.js:1845-1866).
  - Reading the position straight after a set still gives the old value: callers pass the position, and there is a
    `SETTLE_MS = 250` grace before the bar trusts the player (:190-191, 2896-2913).
  - A seek before the player has the song goes into `pendingPlace` (:1862).
- **The playhead has no event.** A `requestAnimationFrame` loop (`startTicking`, :2941-2957) polls
  `player.currentTime` every frame while the song plays and calls `render()`, which updates the seek bar, the times,
  the harmony readout and the meters.
- **Events exposed:**
  - `onSongChange`, `onSongEnded` (sequencer events) (:185-191)
  - `onNoteOn(channel, midiNote, velocity)` (synth `noteOn`) (:194-196). It is used today only to pulse the drum
    groups (C/app.js:324-329).
- **Looping:** none. grep finds nothing for "loop" in app.js or player.js. A song that ends leads to the next random
  song if autoplay is on and the song was rolled (C/app.js:339-348).
- **Muting and soloing are page-only:**
  - Two Sets, `muted` and `soloed`, keyed by a part name or `drums:<group>` (C/app.js:112-113, 2477-2542).
  - A part is muted by `synth.midiChannels[ch].setSystemParameter("isMuted")` on each of its channels (its own, its
    double, its riser, the riff's twin).
  - A drum group is muted per note: `keyModifierManager.addModifier(ch, note, {gain:0})`.
  - The mutes are cleared on a new song, not on a remake (:1128-1131).
  - Neither the server nor the URL knows of mutes.
- **Mix on the player:**
  - `setChannelInstrument`, `setChannelVolume`, `setChannelPan` each lock the controller, so that the song's own
    events do not override them (:112-157).
  - `channelsOf(part)` lists a part's channels with `mirrored` and `level` (C/app.js:2266-2268).
- **Other users of the same stack:**
  - MP3 export renders through a separate `OfflineAudioContext` synth (C/export.js).
  - The lock screen controls use a looping silent `<audio>` (C/media-session.js:1-12).

## 5. The genre editor: the nearest thing to an editor

- **Structure.** A modal `<dialog class="genre-dialog">` (C/genre-editor.js:53).
  - Header: name input, description textarea.
  - Body: folding `<details class="genre-section">` sections (:115-125). Each holds **tiles**, one per choice (:153-244).
    A tile has a title, the count of options kept, an **Override** checkbox, a one-line description, an **SVG graph
    button** (520×120 viewBox), and a line for each of the three ends: Plainest, Middling, Experimental.
  - **Tabs** per part or role (`role=tablist` with arrow, Home and End keys), where tabs of the same panel share one set
    of tiles rebound to the tab's part (:263-321). `.named::after` marks a tab whose choices the draft names (C/app.css:1159).
  - Footer: problem text, import, export, Delete, Save as…, Save, **Play** (primary) (:503-543).
- **Model.** `draft = {name, description, choices: {choiceName: {option: amount | [plain, middle, wild]}}}`.
  - Override unchecked deletes the choice from the draft and remembers it in `unchecked` for re-checking (:170-177).
    "Given vs drawn" is explicit per choice.
  - `prune()` keeps the dependent choices consistent, for example the drum pieces against the setups and role drums
    (:350-372).
- **Graphs.**
  - After each change, a debounced (`PREVIEW_WAIT_MS = 150`) `POST api/genres/previews` with the whole draft. Only the
    latest answer is drawn, through a counter (:558-589).
  - How each kind is drawn (C/genre-charts.js:87-206):
    - a pool as stacked shares (`drawShares`)
    - chances and values as lines (`drawLines`)
    - a range as a band (`drawBand`)
  - Colours are greys (`COLOURS`) with the accent kept for the selection (C/genre-charts.js:13).
  - Each response holds 21 points of conventionality, from 0 to 1 (Genres/GenrePreview.cs:117).
- **Fine-tune window** (`createGenreTune`): a second modal over the editor.
  - Left: an option list with picks to add and tabs to remove options.
  - Main: a chart with **three draggable handles per option** (plain, middle, wild), moved by pointer drag, the arrow
    keys or number fields (:546-603). While a handle is dragged, only the handles follow (lines straight between them);
    the whole chart is redrawn on release (:213-228, 434-442).
  - Per change it calls `POST api/genres/preview` for that one choice (:244).
  - **Done** returns the amounts to the editor. Closing with unsaved changes asks `confirm` (:152-186).
  - On ≤640 px it is full screen (C/app.css:2342-2400).
- **Applying edits.**
  - The editor never generates by itself. Play, Save and Save as call `onPlay(genre)` / `onSave(genre)`, which run
    `useGenre` → `settings.genre = …` → `settingsChanged(true)` → a remake of **the same seed** in the new genre, from
    the same fraction (C/app.js:1927-1946, 2167-2175).
  - The "preview" is the chart, not audio; hearing a change means pressing Play.
  - Leaving with unsaved changes asks `confirm()` (:99-101).
- **Reusable for a track editor:**
  - the tile with Override (given/drawn) and graph pattern
  - the tabs-per-part with shared panel pattern
  - the three-handle end chart and drag handling
  - `genre-charts.js` drawing helpers (`svg()`, `drawShares`, `drawLines`, `drawBand`, `endsInWords`)
  - the debounced latest-answer-wins fetch pattern
  - `dialog-parts.js`
  - the modal and full-screen-on-phone CSS
- **Tests.** GenreEditorTest.cs is 1,446 lines, the largest page test (Rmg.Tests.Page/GenreEditorTest.cs).

## 6. API surface

| Method and path | Request | Response | Notes |
|---|---|---|---|
| POST `/api/songs/generate` | `GenerateSongRequest` JSON | `audio/midi` body + headers `X-Song-Seed`, `X-Song-Version`, `X-Song-Settings` (SongReport JSON), `X-Genre-Key`? ; filename `SongFile.GetName(seed)` | queued; 400 `{error}`; 429/503 + `Retry-After: 1`; 500 problem. Songs/SongEndpoints.cs:19-20, 43-171 |
| GET `/api/songs/options` | — | `SongOptions{tempos[bpm], lengths[s], meters[names], drumPieces[{name,group,notes}], modes[names]}` | SongEndpoints.cs:24-30, 189 |
| GET `/api/version` | — | `{version, commit}` | :33, 192 |
| GET `/api/genres/choices` | — | `GenreChoiceResponse[]` {name,label,kind pool/chances/values/range, options[{name,label,short,own[3],tags,description}], scale?, description} | Genres/GenreEndpoints.cs:12, 59-100 |
| POST `/api/genres/preview` | `{choice, options}` | `{conventionality[21], curves, shares?}` | **not queued** :15-17 |
| POST `/api/genres/previews` | whole genre's choices | `{conventionality, choices{name:{curves?,shares?}}}` | **not queued** :20-21 |
| GET `/api/genres/{key}` | — | kept genre canonical JSON `{name, choices}` pruned to known choices; 404 | :25-27 |
| GET `/api/soundfonts` | — | soundfont list | SoundFonts/SoundFontEndpoints.cs:7 |
| POST `/api/tally` | `EventRequest{name,ms,bytes,seconds,seed,detail,version,settings,genre}` | always 204 | only when analytics on. Analytics/AnalyticsEndpoints.cs:35-70 |
| GET `/api/listening/verdicts` | — | verdicts | only where `IsListening`. :30-31 |
| GET `/admin/api/summary?days=` | — | analytics summary | admin basic auth. :72 |
| GET `/admin/api/songs/describe?song=&settings=&genre=` | — | `SongDescriptionResponse{songsVersion, seed, settings, description: SongDescription, text}` | admin only; **queued** like a song. Admin/SongDescriptionEndpoints.cs:15-69; Rmg.Core/Songs/SongDescription.cs:26-80 |

- **`GenerateSongRequest`** (Songs/GenerateSongRequest.cs:58-77). Every field is optional:
  - `seed` (Base62)
  - steps 0–61: `unconventionality`, `volume`, `swing`, `length`, `darkness`, `intensity`
  - `facets{name:step}`
  - `parts{role:{plays?, instrument? 0–127, volume? step, pan? step}}`
  - `drumGroups{group:{volume}}`
  - `tempo` (step 0–61, where 31 = 120 bpm)
  - `key` 0–11
  - `meter`, `mode` (indexes into options)
  - `drumPieces[names]`
  - `genre{choice:{option: int | [p,m,w]}}`
  - `genreName` (≤63 bytes, one line)
  - `skip[stage]`, accepted only where `IsListening` (SongEndpoints.cs:50-51)

  `TryRead` turns these into `SongOverrides` (song-level only: Base, Facets, Parts, DrumPieces, MeterOption, Tempo,
  Key, Scale, Swing, Genre, Length, Darkness, Intensity) plus a `SongMix` (:214-229). **There is no section-, track-,
  bar- or note-level override in the request today.**
- **`SongReport`** (Songs/SongReport.cs:311-327):
  - `unconventionality`, `facets{}`, `tempo`, `key`, `meter`, `mode`, `swing`, `length`, `darkness`, `intensity`, each a
    `Drawn<int>{value,isGiven}`
  - `parts{role: PartReport{plays:Drawn<bool>, channel?, double?, riser?, level, instrument, pan}}`
  - `drumPieces: Drawn<string[]>`
  - `drumGroups[]`
  - `seconds`
  - `sections[{start, role, soloists[]}]`

  It is serialized with `JsonSerializerDefaults.Web` (camelCase) (AppJsonContext.cs:14).
- **`SongSettings`** is the link and event format. Its server side is used only to parse settings in tally and in the
  admin describe endpoint (Analytics/AnalyticsEndpoints.cs:64; Admin/SongDescriptionEndpoints.cs:29). Its `ToRequest`
  rebuilds a request (Songs/SongSettings.cs:611-637).
- **Concurrency (`SongQueue`).**
  - It is built as `new SongQueue(ProcessorCount, 4*ProcessorCount, 4)` (Program.cs:67): as many songs made at once as
    there are cores, 4×cores waiting in total, and **4 waiting per client**. A client is an IPv4 address or an IPv6 /64
    (Songs/SongQueue.cs:130).
  - Clients take turns round-robin, one song each per round (:92-113).
  - When the queue is full, the newest of the longest line is displaced in favour of a client with fewer (:51-59).
  - Refusals: **429** for the client's own limit, **503** when full, both with `Retry-After: 1`
    (SongEndpoints.cs:174-180).
  - A song whose request is aborted is cancelled while waiting or while being made, through `RequestAborted`
    (:64-71, 92, 104-108).
  - `ThreadPool.SetMinThreads` gets +cores more threads (Program.cs:85-86).
- **Rate limits.** There is no ASP.NET rate limiter; grep finds no `RequireRateLimiting`. The limits that exist:
  - the queue, above
  - request body ≤ 1 MiB (Program.cs:44, 184)
  - `GenreStore.Keep`: 10,000 new genres and 20 MB a day in all; **200 new genres and 400 KB a day per network**
    (Genres/GenreStore.cs:37-47). Above these, `Keep` returns null, so the song comes back with **no `X-Genre-Key`**,
    and the page treats it as not named (no link, history, share or rating) (SongEndpoints.cs:121-131; C/app.js:919-921).
  - Every generate sent with a genre that is new in canonical form spends one of those 200.
  - tally: per-visitor events per day × 8 visitors per network, with deliberate events (ratings, verdicts) counted
    apart (AnalyticsEndpoints.cs:18, 43).
- **The `X-Song-Settings` header.** Nothing caps it in code: Kestrel has no response-header limit configured
  (Program.cs:34-45). Its size grows with the number of sections. Estimated at 2.5–4 KB for a typical song (see "Not
  verified").
- **Each generate makes and renders the whole song.** `SongGenerator.GenerateSong(seed, overrides, skipped, ct)`, then
  `Render.RenderSong`, then `SongReport.Of`, then `Write` (SongEndpoints.cs:92-99, 140). The `SongLog` keeps the wait,
  make and render milliseconds per song (`SongMeasurement`) (:58-59).

## 7. Phones

- **Breakpoints:**
  - ≤1040 px: one column of max 760 px; the "So far" list moves under the song panel and wraps horizontally, max
    124 px tall (C/app.css:1492-1520)
  - ≤640 px: the genre dialogs and the tune window go full screen (`100vw × 100dvh`); the tune window's option list
    becomes a strip, and its axis and value columns are hidden (:1163ff, 2342-2400)
  - ≤560 px: tighter panel padding; settings rows fit on one line with their end words hidden; the mixer rows go
    two-line (:1522ff; C/app.js:2544-2551)
  - `pointer: coarse`: 44 px targets for the history buttons and tune controls, 22 px checkboxes (:1826-1847)
- **`PhoneTest` asserts at 360×780** (mobile, touch) (Rmg.Tests.Page/PhoneTest.cs; SongPage.cs:118-123):
  - `scrollWidth == 360` with every panel open, and no control past the right edge (:11-35)
  - each `.setting` on one line
  - the song panel's controls in five specific lines (:38-54)
  - Share as an icon with a transient label (:56-69)
  - Share by the share sheet (:71-81)
  - the genre editor exactly 360 px wide with nothing past the edge (:84-100)
- **Double-tap** resets a slider on touch: `DOUBLE_TAP_MS = 350`, `DOUBLE_TAP_REACH = 24` (C/app.js:2621-2644).

## 8. Page tests (Rmg.Tests.Page)

- **Harness:**
  - **Playwright 1.64.1 + TUnit 1.81.16** with a headless Chromium shell installed on the first run
    (Rmg.Tests.Page.csproj; Site.cs:31-41).
  - `Site` starts the **published server as a real process** on a free port, with:
    - `RMG_LISTENING=true`, analytics on
    - an admin token
    - the small soundfont `TimGM6mb.sf2`
    - a temp state directory
    - `RMG_PAGE_SERVER` set optionally to an AOT build

    (Site.cs:96-142)
  - Fonts are pinned (Liberation Sans through `fonts.conf`) and the Vulkan layers are off under WSL (:43-78).
  - Shared per test session (`[ClassDataSource<Site>(Shared = PerTestSession)]`).
- **`SongPage`** (SongPage.cs):
  - a fresh browser context per test; phone mode 360×780 (:113-139)
  - CDN modules served from a disk cache (`Cdn`, Cdn.cs) and routed `listening.json` (:135, 167)
  - every `api/songs/generate` routed through `Answer`, which records the body, can delay it (`Slow`) or answer
    503 (`Busy`), and records the `x-song-settings` of each response (:173-205, 141-165)
  - Helpers: `Until(cond, what, seconds=10)` polling every 25 ms (:216-226), `Settled`, `FirstSong`, `Generate`,
    `SetSetting(key, value)` (fires input+change on `input[data-setting=key]`, :262-264), `Manager`/`FromManager`/
    `NewGenre` for the dialogs (:273-307), `PastRemake = 500 ms` (:65)
  - Tests drive the DOM through locators and `EvaluateAsync`, and assert `page.Errors` is empty (console errors and
    page errors).
- **Parallelism and duration:**
  - `ParallelLimiter` = 4 pages at once, because the server keeps 4 waiting per address (Parallelism.cs).
  - Run with `./test.sh --page`, "some 40 s" (test.sh header); the csproj says "half a minute".
  - 147 `[Test]`s across 26 files (grep).
- **Flakiness.** KNOWN_ISSUES.md:3-5 says "None known". The earlier timeouts and the flaky `GenreEditorTest` came from
  CDN fetches; the `Cdn` cache fixed them, with 34 runs passing (8 October 2026).
- **CLAUDE.md requires** that a change to `Rmg.WebApi/Client/` runs these tests and that a new page behaviour gets one.
- **Examples:**
  - `SeekSectionsTest` checks the marks' `style.left` increasing in (0, 100) and the hover title naming the section
    (SeekSectionsTest.cs:8-33).
  - `HarmonyTest` imports `harmony.js` into the page and compares the readout with the markers (HarmonyTest.cs:14-55).
  - `SongSettingsTest` uses `Slow` to change a setting mid-flight and asserts the remake (SongSettingsTest.cs:51-73).

## 9. Analytics, ratings, listening

- **Events** (Analytics/AnalyticsEvent.cs:9-55):
  - the names are a closed set: `page_open`, `song_generated`, `song_failed`, `soundfont_ready`, `soundfont_failed`,
    `audio_ready`, `play`, `listened`, `mix_changed`, `download_mid`, `export_mp3`, `shared`, `genre_chosen`, `rated`,
    `verdict`
  - an unknown name is dropped (204)
  - **adding an event name for an editor needs a server change**
- **What every song event carries.** `aboutSong()` gives `{seed, version, settings: formatSettings(songSettings),
  genre: songGenreKey}`, and **all null when `!isNamed()`** (C/app.js:964-973). The server parses `settings` through
  `SongSettings.Parse`, drops it if unreadable, and keeps the event (AnalyticsEndpoints.cs:64).
- **Ratings:**
  - Kept locally by `version:seed[.identity][~genreKey]` (C/storage.js:189-207; C/app.js:979-983).
  - Sent as `rated` with the detail `"from>to"` through `tell()`, which ignores the opt-out (C/app.js:2974-2988;
    C/tally.js:46-48).
  - Summarised server-side by (version, seed, identity, genre) (Analytics/EventStore.Summary.cs:250-324).
  - So a song is identified **only** by seed + song-level settings identity + genre key + version.
  - Today an edit that is not representable in those would be rated and counted as the unedited song. The existing
    escape is `isNamed()`, which already withholds events, links and ratings for songs no name can reproduce (skipped
    stages, genre not kept).
- **Opt-out.** `track()` is a no-op under Global Privacy Control or DNT; `tell()` (ratings, verdicts) always sends.
  Events go through `sendBeacon`, or `fetch` keepalive (C/tally.js:18-66).
- **Listening mode** (C/listening.js; C/app.js:3010-3083):
  - `?listen=<id>` loads `listening.json`, which `ListeningQuestionsTest.Write` writes; it is currently `[]`.
  - A question is played with and without a device by `generate(seed, {asked: {...defaultSettings(), ...given,
    genre: patched}})`, with `skipped` stages set.
  - `asksQuestion = true` stops the settings being kept, the URL being rewritten and the song being added to the
    history (:1306, 906, 1129).
  - Verdicts go to `tell("verdict", {seed, version, detail: "id:with/without/same/unsure"})`, are accepted only where
    the server `IsListening`, and are validated by `IsVerdict` (AnalyticsEndpoints.cs:39, 124-126).
  - The listening mode relies on `skip` (stages left out) and genre patches. Both are song-level request fields.

## 10. Visual style

- **Theme variables** (C/app.css:1-27), dark through `prefers-color-scheme` only (no toggle), with `color-scheme: light
  dark` so that native controls follow:

  | | `--bg` | `--panel` | `--text` | `--muted` | `--border` | `--accent` | `--accent-text` | `--danger` | `--radius` |
  |---|---|---|---|---|---|---|---|---|---|
  | Light | #f5f5f7 | #ffffff | #16161a | #6b6b76 | #dcdce3 | #4c5bd4 | #fff | #b3261e | 10px |
  | Dark | #16161a | #1e1e24 | #ececf0 | #9a9aa6 | #32323c | #7d8bf0 | #16161a | #f2b8b5 | |

- **Type:** `system-ui` stack, 16px/1.5 (:66-72). Panel headings are 13px, 600 weight, uppercase,
  letter-spacing .08em, muted (:150-168).
- **Components:**
  - `.panel`: white card, 1px border, radius 10, padding 18×20 (:122-127)
  - buttons: 1px border, radius 8, padding 9×16, 15px, accent border on hover (:242-262)
  - `.primary`: accent fill (:276-288)
  - `button.icon`: 20px SVG (:289-299); `aria-pressed=true` styled (:496)
  - `.chip` toggles (:1397-1413)
  - `.tab-strip` (:1141-1162)
  - the `.work` progress bar (:302-350)
  - selects match the buttons (:38-55)
- **Part colours:** each part has a fixed hue `PARTS.indexOf(part) * 360 / 9` (melody 0°, chords 40°, bass 80°, pad
  120°, counterMelody 160°, drum 200°, riff 240°, rhythm 280°, solo 320°); drum groups sit between them
  (C/app.js:2385-2386, 2452). Drawn by `pulse.js` canvases.
- **Charts:** greys (`#8f93a3 #c4c7d3 #a9adbb #e3e4ea #787c8c #d4d6df`) with the accent for the selection; ends
  labelled "Plainest / Middling / Experimental" (C/genre-charts.js:13-16). A tile that is not overridden is dashed,
  on `--bg`, with its graph at 55% opacity (C/app.css:986-994).
- **Motion:** `prefers-reduced-motion` is honoured (:365, 962; C/pulse.js:17-18).
- **Accessibility:**
  - every control has an aria-label
  - tabs follow the WAI-ARIA pattern
  - `role=status`/`alert` for messages
  - `aria-valuetext` on the seek bar
  - `.visually-hidden` labels

## What an editor could hook into (facts only)

These are existing mechanisms, not proposals:

- **Remaking a song:**
  - `generate(seed, {isRemade:true})` + `scheduleRegeneration()` (200 ms debounce, aborts the in-flight remake)
    already remake the same seed with new settings and **swap it in at the same fraction**, keeping play or pause
    (C/app.js:1032, 1197, 580-596).
  - `settingsChanged(true|false)` is the single entry point for "changes notes" or "changes only the mix"
    (C/app.js:2693).
  - `pendingPlace` / `startAt.from` already let a new song start at a given second (C/app.js:187, 589, 597-602).
- **Data already on the page:**
  - `applyReport` already distinguishes given from drawn for every song-level value (`{value, isGiven}`), the model of
    "given vs drawn" that the composition panel shows with a checkbox per row (C/song-settings.js:85-90;
    C/app.js:2282-2289).
  - Section times and roles (`songSections`), chord changes with key, bpm and meter (`songHarmony`, `harmonyAt`), part
    to channel maps (`channelsOf`), per-channel live levels (`player.getLevel`), and per-note `onNoteOn` events are
    available on the page now.
- **The player:**
  - The playhead is polled each animation frame in `render()`; there is no push event.
  - Seeking is `player.currentTime = s`, and the reported position lags about 250 ms (`SETTLE_MS`).
  - Mutes and solos are page-only Sets applied per channel or per drum note, with no server round trip.
- **The genre editor:**
  - It is a working pattern for choice tiles with a given/drawn Override, graphs fed by a debounced latest-wins POST,
    per-part tabs sharing one panel, a three-handle chart and modal dialogs that go full screen on phones.
  - Its edits reach the song only through `settings.genre`, followed by a same-seed remake.
- **The server:**
  - It already has a structured song description, `SongDescription`, with sections with bars, energy, density and
    texture, and parts with their instruments, but serves it only under `/admin`, through the song queue.
  - The request accepts song-level overrides only. Section, track, bar and note addressing would be new API.
- **Links and analytics:**
  - The URL, history entries, ratings and analytics identify a song by seed + 74-character settings + genre key +
    version.
  - `isNamed()` is the existing switch that withholds link, history, share, rating and analytics from a song those
    cannot reproduce.
- **Server limits:**
  - 4 waiting songs per client; the page retries 503 and 429 three times.
  - 200 new kept genres a day per network.
  - Each mix change also triggers a background whole-song re-request for the download.
- **Page tests:**
  - `SongPage` can intercept, delay or answer busy every generate, and records each request body and its
    `X-Song-Settings`.
  - A new view gets a Playwright test in the same style.
  - `PhoneTest` will check any new panel or dialog at 360 px for overflow.

## Not verified (inferred, not read or run)

- **The `X-Song-Settings` header is 2.5–4 KB** for a typical song. This is estimated from the record shapes: about 10
  parts at about 120 bytes, about 9 facets at about 45, about 10–20 sections at about 55. It was not measured.
- **Proxy limits.** Whether a deployed reverse proxy (Caddy, per README.md:368) limits response header size. Caddy's
  defaults were not checked.
- **Swap latency.** How long the swap from request to sound takes. It depends on generate time, which the engine half
  covers, plus spessasynth parse. No page-side measurement exists in the code.
- **Parsing notes on the page.** Whether `BasicMIDI` (spessasynth_core, already loaded by export.js) exposes per-track
  notes in a form usable for a piano roll. Only its `fromArrayBuffer` and `duration` are used today.
- **The page-test runtime** ("some 40 s" or "half a minute") is quoted from comments, not timed.
- **Rating summary keys.** That the server summary groups ratings by (version, seed, identity, genre) is read from
  comment and `Select` lines in EventStore.Summary.cs:250-324, not traced fully.
- **Whether spessasynth's `sequencer.currentTime` set during playback is sample-accurate** for a looping or
  section-repeat feature. No looping exists to show it.
