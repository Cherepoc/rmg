# r2: the page — an edited song's identity, persistence and the user's edit loop

Loop 2 research for one cluster of critique 1's findings. Every claim below was checked against the code at `fe19afbe`
(`P/` = `Rmg.WebApi/Client/`, `W/` = `Rmg.WebApi/`). Nothing was built or run. Guesses are marked **Guess** and
gathered at the end, with the owner's questions.

## The one decision the cluster turns on

**An edit list is the song's, not the page's settings.** The page already has the model for this: the stages a song
leaves out. `skipped` is what the page asks for, `songSkipped` is what the song on the page was made with. A remake
reuses `songSkipped` and a new song takes `skipped` (`P/app.js:1065`, `:1121`). Edits work the same way:

- `songEdits` is the canonical edit list of the song on the page. It is set when an answer is committed, next to
  `songSkipped` (`P/app.js:1121`).
- `wantedEdits` is what the editor asks the next remake for. The editor writes it, and `scheduleRegeneration` sends it.
- `generate(seed, { edits })` defaults to `wantedEdits` for a remake and to **`[]` for anything else**. The link, the
  "So far" entry and the listening mode pass their own list explicitly.
- `settings` and its 74-character format B never hold edits. `requestFor(seed, settings, edits)`
  (`P/song-settings.js:54-75`) takes the edits as a third argument.

Everything below follows from this. The plan's sentence "the edits live in the settings (`settings.edits`), so the
existing remake path, the URL, the So far list and the song's name all carry them" is withdrawn. It was the cause of
B1, and the carriers have to change either way (feasibility M7).

**Song-level and per-song values.**
- The song-level values the editor shows (key, tempo, meter, mood, experimental, length) stay **settings**, the same
  keys the Composition panel writes. As today they carry over to the next song (`P/app.js:1306-1307`; storage
  `rmg.settings`).
- Everything addressed below the song is in **edits**: a section, a part in a section, a take, and the pinned form.
  None of it can mean anything on another seed, so it never carries over.

## Findings

### user B1: edits carried to the next seed

**Verified.**
- `playNew(null)` asks with `settings` (`P/app.js:355-363`). `advance()` calls `playNew(null, "auto")`
  (`:339-348`). `keepCurrentSettings` writes `givenOnly(settings)` to `rmg.settings` (`:1302-1308`).
- So anything inside `settings` reaches every new song and the next visit.

**Resolution.** The model above. Edits are cleared by construction rather than by a clearing step:
- A new song is asked for with `edits: []` by default: Generate, Next past the latest, autoplay, a typed seed.
- `rmg.settings` cannot hold edits, because format B has no place for them.
- A "So far" entry and a link bring their own edits.
- A listening question passes `[]` (`P/app.js:3037`).

**Three places in `generate` learn about edits:**
- **The in-flight comparison.** "Settings changed while it came" (`P/app.js:1094-1099`) also compares
  `canonical(wantedEdits)` with the edits requested, so an edit made while a remake is on its way is sent once that
  remake lands.
- **Stop or failure.** A new song's Stop or failure puts back `ask.restore` (`:1172-1183`). It also puts back
  `wantedEdits = songEdits`.
- **A failed remake.** The edit's row shows "not made" with a retry (user minor 10), and `wantedEdits` keeps the edit.

**The pinned form is an edit.** It is a `form` field in the edit list, not a `SongOverrides` value in settings, so it
never reaches another seed.

**Phase 2b.**

**Page tests:**
1. Roll an edit, press Generate: the request has no `edits`.
2. The same through Next and through autoplay at the song's end.
3. Roll an edit, play another "So far" entry and come back: the edits come back with the entry.

### user M9: autoplay replaces the song being edited

**Verified.** `advance()` runs on `onSongEnded` (`P/app.js:315-321`) when `isSongRandom` is set. `isSongRandom` is set
only when `!isRemade` (`:1156`), so a rolled song keeps leading to the next random one through any number of remakes.

**Resolution: two one-line rules.**
- **An edited song is an asked-for song.** On the first commit with a non-empty `songEdits`, set
  `isSongRandom = false` and `history.state.rolled = false`. This is the existing rule: "One asked for by seed, or
  arrived at by a link, is the song that was asked for, and it ends where it ends" (`P/app.js:335-338`). A refresh of
  an edited song then does not roll on either.
- **While the editor is open, `advance()` returns false.** With a section loop on (below), the end of the loop seeks
  back instead.

**Phase:** 1 for the editor-open rule (the map already shows a song that must not vanish), 2b for the edited rule.
**Page test:** with the editor open, a song that ends does not ask for another.

### user B2, scope M5, principles m6: a shared edited song after a generator update

**Verified.**
- Links carry no version (`songLink`, `P/app.js:932-941`), and no MIDI is persisted (`P/storage.js:1-13`; only the
  current song's blob, `P/app.js:1273-1283`). The plan's "the page keeps the MIDI as last heard" names no store.
- **New fact.** The version moves less often than "55 song-changing commits a month" suggests:
  - `deploy.sh:172-193` bumps `VERSION` only on a live deploy. A test deploy keeps it (`RMG_BUMP_VERSION`, `:37-39`).
  - `VERSION` has had 11 commits in all, the last on 2 October (`0.7.003`, `git log -- VERSION`).
  - So the public link drifts once per live deploy that changes songs.
  - On the test instance songs change under an unchanged number, so a version in the link cannot detect drift there.

**Options weighed.**

| Option | Cost | Who it helps | Verdict |
|---|---|---|---|
| Server keeps the MIDI of a shared edited song under a key (user B2) | New store, per-network limits like `GenreStore.Keep`, retention, a second kind of song that is notes and not a recipe, against "a song is a seed and its edits" | the friend | Out: a new subsystem for an edge, and it contradicts the model |
| IndexedDB keeps the MIDI of each edited "So far" entry, by name and version (scope M5) | New store, eviction, a second play path ("kept MIDI" plus view), bounded like `SONGS_KEPT` | the sender only, after a live deploy | Not in phase 2. Owner question 3 |
| `&v=` in the link, the page saying when it is older | One parameter, one status line | the friend, honestly | **In, phase 2b** |
| Download `.mid` / `.mp3` prominent in edit mode; the share text says a link is a recipe | Copy, no code | anyone who wants it fixed | **In, phase 2b** |

**Design.**
- **The link.** `songLink` adds `v=<songVersion>` when `songEdits` is non-empty.
- **Opening an older link.** When `v` is older than the server's version (`SongsVersion.Compare`'s rule, ported or
  compared on `api/version`), `start()` adds a complaint the way it does for unreadable settings (`P/app.js:3105-3112`):
  "Edited with songs 0.7.003; these are 0.7.005, so its new takes may sound different. Its set values are kept."
- **What is played.** The remake in this version is simply what is played. There is no "remake in this version"
  button, because there is nothing else to play.
- **Takes and givens.** Takes become other draws; given values survive (plan model 6, kept).
- **Sharing.** For an edited song the share action keeps the link. The editor's toolbar shows **Download .mid** with
  the title "The notes as you hear them now; a link remakes them".

**Phase:** 2b. The kept-MIDI option is an owner question. The plan's model 6 sentence "The page keeps the MIDI of the
song as last heard" is removed, as principles m6 says.

### feasibility M7, scope M6: every carrier of a song's identity

**Inventory.**

| # | Carrier | Where | Change |
|---|---|---|---|
| 1 | Settings text, format B, 74 characters | `P/settings.js:79-87`; server `W/Songs/SongSettings.cs:499-605` | **none.** Edits are not settings |
| 2 | `rmg.settings` | `P/app.js:1302-1308`; `P/storage.js:7` | **none**, by construction |
| 3 | The request | `requestFor` `P/song-settings.js:54-75`; `wantedOf` `P/app.js:386-388` (same-song dedupe) | add `edits` (and `form`). `wantedOf` then tells two edit lists apart by itself |
| 4 | The link | `songLink` `P/app.js:932-941`; `readSongLink` `P/settings.js:135-147`; `linkedSong` `P/app.js:888-895`; `start` `:3098-3112` | add `&edits=` and `&v=`. `readSongLink` returns `editsText`; `start` decodes it (async inflate is fine there) and passes `edits` to `generate`; an unreadable one gets a complaint like `isSettingsBad` |
| 5 | The history entry | `addToHistory` `P/app.js:1374-1376`; `readEntry` `:1525-1528`; `createHistoryItem` `:1541-1560`; `IS_SONG` `P/storage.js:52`; `restoreHistory` `P/app.js:1336-1345` | entry `seed:settings[:genre[:edits]]`, the genre possibly empty when edits follow. `IS_SONG` becomes `^seed:settings(:[0-9A-Za-z_-]{0,32}(:[0-9A-Za-z_-]{1,2048})?)?$`. Old entries read as before. An edited entry is marked `✎` beside the existing `⚙` and labelled "with your edits" |
| 6 | The name | `songName` `P/app.js:979-983`; `currentSong` `:986-988`; `fileName` `:991-993` | name `seed[.identity][~genre]` plus `!` plus an 8-character Base62 hash of the canonical edits text (FNV-1a 64 in BigInt, synchronous, because `createHistoryItem` is). A hash and not the text, because `fileName` uses the name and edits run to hundreds of characters |
| 7 | Ratings, local | `recallRating`/`keepRating` `P/storage.js:189-207` (key `version:name`); `rate` `P/app.js:2974-2988`; the buttons `:277-278` | follows from the name. **Withheld in phase 2** (below) |
| 8 | Events | `aboutSong` `P/app.js:964-973`; server parse `W/Analytics/AnalyticsEndpoints.cs:64`; stored identity `W/Analytics/EventStore.cs:269-272`; summary by (version, seed, identity, genre) `W/Analytics/EventStore.Summary.cs:250-290` | **Withheld in phase 2**: no server change |
| 9 | `isNamed` | `P/app.js:919-921`, gating share `:273-274`, the address `:906`, history `:1132`, rating `:2977` | unchanged. An edited song is named: it has a link, a history entry and Share |
| 10 | Admin describe | `P/admin.js:22-31, 43`; `W/Admin/SongDescriptionEndpoints.cs:22-60` | phase 2b: `admin.js` says "The link's edits are left out: this describes the song without them", as it does for unreadable settings (`P/admin.js:62-64`). Describing with edits waits until `SongDescription` reads the view (r2-givens) |
| 11 | Listening mode | `askQuestion` `P/app.js:3025-3043`; `asksQuestion` gates `:906, 1125, 1132, 1306` | passes `edits: []`. No editor controls under `?listen=` in phase 2; the map is shown read-only (scope m4) |
| 12 | Mutes cleared on a new song | `P/app.js:1127-1130` | none. A remake keeps them; a new song with edits is a new song |
| 13 | Autoplay state | `isSongRandom` `P/app.js:1156`; `history.state.rolled` `:909` | the M9 rule |

**Withholding.** Phase 2 withholds ratings and analytics from edited songs until the owner answers plan question 2,
as scope M6 proposes.
- A new predicate `isCounted() = isNamed() && songEdits.length === 0` gates the like and dislike buttons
  (`P/app.js:277-278`, with the title "Edited songs are not rated yet") and the three fields of `aboutSong`
  (`:965-970`).
- Events of an edited song then still count as page activity with `seed: null`, as a song in a genre that was not
  kept does today. They never count towards the unedited seed.
- **Server: no change in phase 2** except `GenerateSongRequest.edits`.
- Counting edited songs under their own name, and an `edited` event, are a later step sized when the owner answers.
  It would add an `edits` column, or the hash, to the event store and the summary key.

**Size.** Rows 3-6, 9-13 and the withholding are about one implementation step of page work plus its page tests, not
"L+". The server's part of the request belongs to 2a.

### user M13: each edit adds a "So far" entry

**Not as stated.**
- An edit is a remake, and `addToHistory(isRemade)` **replaces the current entry in place** (`P/app.js:1374-1390`):
  "a song remade with changed settings takes the place of the one it was made from, so that trying settings does not
  fill the list."
- Twenty rolls are therefore one entry, holding the latest edits. Undo and stepping through takes are remakes too.

**Resolution.**
- No change but the `✎` mark (carrier 5).
- **Consequence to state in the plan.** The unedited seed's entry is replaced by the edited one, as a settings change
  replaces it today. The original stays reachable through "Original" (below), or through the same seed typed or from
  a link, which gets an entry of its own because its name differs (carrier 6).
- **Phase 2b.** Page test: three rolls leave one entry, marked `✎`.

### user M14, principles m9: an old link with a renamed decision

**Verified, the precedent.**
- The page already meets a genre naming choices the server no longer knows. It prunes them and says so once (`pruned`
  and `pruneKeptGenres`, `P/app.js:3163-3196`: "A genre kept here named choices this version no longer has; they were
  left out").
- A link with unreadable settings plays with a complaint, not an error (`:3105-3112`).

**Resolution.**
- **Names are stable.** Decisions and concerns get names never reused, as `SongStream` members are never renumbered
  (principles m9).
- **The server orphans what it cannot apply, with a reason.** An unknown decision or concern, or a value out of its
  range, is answered as an orphan (`{edit, reason: "unknown" | "out of range" | "target gone"}`). A **malformed**
  request (not the schema, a duplicate address, take 0) is still a 400.
- **The page** lists the orphans in the change list as "Not applied: this version has no such choice", and on a
  link's first song says "N of the link's edits could not be applied in this version".
- **The page's own mistakes still fail a test.** A page test asserts that every edit the page sends comes back with
  no `unknown` or `out of range` orphans. That keeps CLAUDE.md's "no silent defaults" for the page's own wiring.
  Nothing is silent to the user: an orphan is shown, never dropped.
- **Why not "strict for the current version, lenient for an older `v`" (user M14, principles m9).** It needs the
  version in every request, and it fails on the test instance, whose number never moves (above). One lenient,
  reported rule is simpler. Owner question 4 offers the strict variant.

**Phase:** 2a (the server's orphan reasons), 2b (the page's display and the test).

### user M1, M2, M3, M4, M15: hearing a take

#### Where the new take is heard (M1)

The plan resumes at the same appearance, bar and beat.

**Resolution:**
- If the edit's target **plays in the appearance under the playhead**, resume there, at the same bar (the plan).
- Otherwise start at the bar the target's next appearance begins, after the playhead, or its first appearance if
  none follows.
- This is a pure function in `timebase.js` from the old and new bar tables and the edit's address. There is no
  setting: a roll's point is hearing it.

**Phase 2b.**

#### A section loop (M1)

**Bring it into phase 2b.**
- It is one check in the existing per-frame `render` (`startTicking`, `P/app.js:2941-2957`): past the loop's end, set
  `currentTime` to its start. That is the same seek the resume uses (`P/player.js:95-101`).
- The loop is the selected section, or appearance, with the "Loop" toggle on.
- Pressing a dice while looping keeps the loop, and the new take arrives inside it.

**Guess:** the seek replays the song up to the place (facts-page §4), so a loop point may stutter. Measure it in the
step. If it stutters audibly, loop at the next bar after the end instead of exactly at it.

#### A/B with the original (M1, M2)

**Original.** Take 0 is called **Original** in the stepper and the change list (user minor 5).

**Hear original.** A toggle in the editor's toolbar remakes the song with `edits: []`.
- The edit list is kept aside, and nothing is lost.
- Toggling back remakes with the list. Both resume at the same bar (`timebase.js`).
- While it is on, the dice and rows are disabled and a banner says "Original: your N edits are set aside".

**No answer cache** (principles m5, accepted).
- A flip costs one make: p50 0.3 s, p90 1.3 s (facts-engine §7).
- A cache would mean splitting `generate`'s commit path (`P/app.js:1076-1160`) into a `commit(answer)` that can be
  replayed, plus eviction on a version change.
- Phase 1 builds a `commit(answer)` for the JSON answer anyway, so keeping **one** previous answer for an instant flip
  is cheap later. Add it only if use shows the flip is slow.

#### A favourite take (M2)

- **No stars or strip.** The kept take is the one applied. The stepper walks **only the takes heard**: "quick presses
  send only the last roll" (plan), so a skipped number is never shown (user minor 16).
- The editor's store keeps the heard takes per (address, concern) for the session.

**Phase 2b.**

#### The label after its context changed (M3)

- "Take 3" is still exactly take 3 of the melody's draws; what changed is its chords. Determinism holds for the whole
  edit list (plan, Determinism), so nothing is mislabelled. The user simply cannot see the dependency.
- **Resolution, two pieces of data and no rule on the page:**
  - The concern's description, from the engine as the page's labels are (plan "Keeping it complete"), says what
    follows it, for example harmony: "New chords; the parts play over them."
  - The later roll's diff lists "Bridge: melody, bass, pad" as changed with it (M6 below), which tells the user the
    melody moved.
- The chords' own revert, a row in the change list, is the way back to the melody heard.
- No "over new chords" mark: it would need the page to know dependencies between concerns.

**Phase 2b.**

#### Broader and narrower takes (M4)

Not this cluster; it is the rolls cluster's rule (`r2-rolls.md`). The page shows whatever that rule decides in the
dice's tooltip.

#### Latency and what sounds while waiting (M15)

**Verified.**
- A make takes p50 315 ms and p90 1,285 ms on the dev server (facts-engine §7). The plan's "0.1-0.3 s, about 0.5 s
  click to sound" is the median at best.
- The remake path already shows a progress bar on the now-playing line (`showWork(elements.nowPlaying, "Making the
  song")`, `P/app.js:1061`).

**Resolution:**
- **State the numbers in the plan.** Edit to sound is about 0.6 s at p50 and about 1.6 s at p90: the 200 ms
  `REMAKE_WAIT` (`P/app.js:1193`), plus the make, plus the transfer and parse.
- **While waiting, the target says so.** The dice spins, the stepper reads "Take 4 coming…", the target's cells are
  hatched (plan), and the existing now-playing bar is shown. What plays is visibly the old take.
- **The swap waits for the next bar line of the old song**, at most one bar, then loads and seeks to the
  corresponding bar of the new song.
  - Today's swap is immediate and by fraction (`P/app.js:585-596`). The new code awaits, in `deliverPending`, the
    frame where `player.currentTime` passes the old song's next bar start from the bar table.
  - **Guess:** `loadNewSongList` plus a seek costs tens of milliseconds or more, which would blur the bar line. Measure
    it on the deployed test server. If the gap exceeds about 100 ms, keep the immediate swap, as aligning would not be
    heard.
- **A failed remake.** On 429 or 503 after the existing retries (`P/app.js:995-1021`), or on a 400, the edit row
  shows "not made" and the inspector shows the song's values again (user minor 10).

**Phase 2b.** Measure with a page-side mark from click to `songChange`, printed by a page test that uses `Slow`.

### user M5: listening mute versus "leave the part out here"

**Verified.**
- The Parts panel's mute and solo are page-only Sets keyed by part (`muted` and `soloed`, `createListening`,
  `P/app.js:2477-2497`), already titled "…, here only".
- Neither the MIDI download nor the MP3 export honours them (`P/export.js` reads no mute; the download is the
  server's file).
- Leaving a part out of a section is a given value of phase 3. Leaving it out of the whole song is the Parts panel's
  plays switch, a given in the song's identity (`identityOf`, `P/settings.js:274-284`).

**Resolution:**
- **The editor's row header reuses `createListening(key, name)`** with the same `muted` and `soloed` Sets, and
  `showListening` updates both rows: one state, two places (scope M4). Its icons sit in a group labelled "Listen",
  with the title "Mute the bass while listening; the song is unchanged". This is the existing icon with clearer words.
- **"Leave out" is a cell action** of the phase in which "which parts play here" becomes givable. It is shown as a
  struck cell, never in the row header.
- **Download as heard.** When any mute or solo is on, the download offers "as heard". That is the page-written subset
  of M11 below, with the silenced parts' tracks removed, so the mutes finally reach a file.

**Phase:** 1 (the row header with the reused listen controls), 2b (download as heard, with M11).

### user M6, feasibility minor 3: the diff

**Can the page tell the classes apart from the MIDI alone?** Mostly yes, with the edit's own address as the only extra
fact.

| Class | Told by | Source |
|---|---|---|
| **The target** | the cells the edit addresses: (section or appearance, part) | the page's own edit |
| **With it** (follows by design) | any changed cell in the **same section** as the target, outside the target | MIDI hash plus the address. Under "the chorus's content is one for all its appearances" (plan model 5), everything inside the edited section that changed is the edit's own business: chords re-sung, the bass over new roots. These cells are outlined faintly and not called surprises |
| **Moved register** | a changed cell elsewhere whose hash over (onset, length, **pitch class**) is unchanged while its hash over pitches changed | MIDI alone |
| **New notes elsewhere** (spill) | a changed cell elsewhere whose pitch-class hash changed | MIDI alone |

**What the MIDI misses, and its fix (feasibility minor 3).**
- **Instrument edits.** The cell hash includes the program in force in the cell (the channel's program changes).
  Otherwise an instrument edit reports "changed nothing".
- **Double and riser channels** are left out of cells and hashes (`Render.cs:228-252`).
- **Keys.** Hash per (appearance key, bar in appearance, part), relative to the bar's start in ticks. Map channels
  through each song's own report, the old song's for the old hashes, since channels shift when a part falls silent
  (`Midi.cs:426-437`).

**The summary.** At most three items plus "and N more", each a jump. In order: "Chorus drums: take 3. With it: fill
into the bridge. Also changed: Chorus 3 bass (new notes). Moved register: 2 cells."

**No server-side reach report.** It would need the song made twice, or the state diffed before `Realizer`, for a
distinction the table already draws. Revisit only if the "with it" rule is too broad in use, for example a whole-section
roll.

**Phase 2b**, as `diff.js`, pure and unit-tested on two parsed songs.

### user M10, M11, M12: phones, exporting a part, phase 2 dice only

#### Phones (M10)

**Resolution:**
- **The list does not follow the playhead.** It shows the **selected** section: tapping a block in the section lane
  selects it, and it opens on the section playing when the editor opens. Its name is over the list.
- **Each part row** has the dice and back and forward through heard takes.
- **Undo** sits in the editor's bar on the phone.
- **No pin on phones** (pins are phase 3 anyway).
- `PhoneTest`'s overflow checks hold.

**Phase 2b**, plus one phone page test: tap a section, roll a part, undo.

#### Exporting a part or a section (M11)

**Verified feasible on the page.**
- The song's MIDI is format 1: a system track, then one track per channel (`Rmg.Core/Midi.cs:507-510`).
- spessasynth_core 4.3.22, already loaded (`P/export.js:1`), declares:
  - `BasicMIDI.tracks: MIDITrack[]`
  - `MIDITrack.events` and `MIDITrack.channels: Set<number>`
  - `BasicMIDI.writeMIDI(): ArrayBuffer`
  - `midiTicksToSeconds` / `secondsToMIDITicks`
  - and a `MIDIBuilder`

  (read from `cdn.jsdelivr.net/npm/spessasynth_core@4.3.22/dist/index.d.ts`).

**A part, whole length.**
- Parse a copy of the song (`BasicMIDI.fromArrayBuffer` of the download blob, as `export.js:16` does), keep the system
  track and the tracks whose channels are the part's (its own, double, riser and riff twin by the report), then
  `writeMIDI()`.
- About 30 lines. The same function with a set of parts is "Download as heard" (M5).
- **Guess:** removing entries from `tracks` before `writeMIDI` is enough, with no other count to update. Check it in
  the step.

**A section or time range.**
- It cuts notes held across the edges and must restate the program, tempo and meter at the cut. About twice the code.
- Defer it to phase 4, with the detail view. A DAW trims a whole-length part in one action.

**Phase 2b** for a part (the row header's menu) and as heard. Phase 4 for a range.

#### Phase 2 is dice only (M12)

Not this cluster's to resolve. "Which parts play" is not one drawn value (feasibility M5), which is r2-givens' question.

What the plan should say either way: in the phase table, phase 2 alone does not serve "make the chorus bigger" or "pad
out of the verse".

### scope M4: coexistence with the Composition and Parts panels

**Verified.**
- Both panels render from one `settings` through `showSettings()` (`P/app.js:2645-2660`).
- Every change goes through `settingsChanged(isRemade)` (`:2693-2701`): remake, or mix-only download refresh.
- The mute and solo Sets are module-level (`:112-113`).

**Resolution, one source of truth and no new panel:**
- **`settings` is the truth** for song-level values. The editor's song chips are views of the same keys: they call the
  same setters and `settingsChanged`, and `showSettings()` redraws the chips with the panels. Neither wins, because
  there is one value.
- **The panels stay where they are**, under the editor, in and out of edit mode. The Song inspector lists the eight
  chips and links "All values" to the open Composition panel.
  - That leaves out the 9 facets, swing, drum pieces and the parts' plays and mix, which the panels have.
  - Copying their rows into the inspector would be a second component for the same values, for a gain the link gives.
- **Mute and solo** are one pair of Sets, shown in the Parts mixer and the editor's rows (M5).
- **The form-change question is asked in one place.** A guard in `settingsChanged(true)` checks
  `songEdits.form !== undefined` and whether the changed key can change the form (the length, and any key the engine
  marks as reaching it). Panel slider and chip both pass through it.
- **Page test:** move the Composition panel's length with a section edit present, and the question appears.

**Phase 1** for the chips as views, **2b** for the guard.

### principles m4: the canonical edit list

**Accepted.**
- `canonical(edits)` lives in `edits.js`, pure, and is used for the name hash, the link text, the history entry and
  `wantedOf`. It:
  - sorts by address, then decision or concern
  - keeps one edit per (address, decision or concern), the last
  - drops take 0, which is the Original, so a step back to Original removes the edit
  - drops a given value equal to the drawn one, **unless** it is a pin. A pin's value is meant to survive versions, so
    it stays and is marked `pin`
- **Orphans stay in the list**, so they apply again if the target comes back, but are **left out of the name**. Their
  set changes when the form does, and the song does not.
- The server's `Check` rejects take 0 and duplicate addresses (400), so a page bug cannot name one song twice.

**Phase 2a** (`Check`), **2b** (`edits.js`).

### principles m5: the 16-answer cache

**Cut**, as under M1 and M2 above. Undo and redo are remakes of snapshots of (`settings`, `wantedEdits`). One kept
previous answer is the fallback if A/B or undo prove slow in use.

## What changes in the plan's text

- **Model 6** becomes: an edited song is (seed, settings, genre, edits) remade in whatever version plays it. The link
  carries `v`, and the page says when the link's version is older. No MIDI is kept. Download is the durable result.
- **API:** orphans come back with a reason, and only a malformed request fails. Decision and concern names are never
  reused.
- **The page, Code:** edits are `songEdits` / `wantedEdits` beside `songSkipped`, never in `settings`.
  `requestFor(seed, settings, edits)`.
- **Links:** `&edits=` plus `&v=`. History entry `seed:settings[:genre[:edits]]`. Name `…!hash8`.
- **"An edited song is its own song":** it has a name, a link and a "So far" entry, replaced in place by its remakes.
  Ratings and analytics are withheld until owner question 2 is answered.
- **What changed:** target, with it, moved register, new notes. Programs hashed, doubles and risers left out.
- **Latency:** p50 and p90 stated. A pending state on the target. The swap waits for the bar line if measured to help.
  The next appearance of the target is played when it is not under the playhead.
- **Playback:** the section loop moves to phase 2b. Autoplay is suspended in the editor, and an edited song is an
  asked-for song.
- **The cache is cut.** "Hear original" is a remake with the edits set aside.
- **Mute and solo** are the existing listen controls, reused. "Leave out" is a cell action of the phase that gives
  plays.
- **Phase 2b's page work** gains: the identity carriers (one step), the diff module, "Download part / as heard", and
  the phone list.

## Guesses

1. `loadNewSongList` plus a seek, during playback, takes long enough (around 100 ms or more) to blur a bar-aligned
   swap. Unmeasured.
2. A loop by seeking back in `render` stutters at most slightly. Unmeasured; the plan's phase 4 note asked for the
   same measurement.
3. Removing tracks from a parsed `BasicMIDI` and calling `writeMIDI()` writes a valid format 1 file. Signatures read,
   behaviour not run.
4. "With it = anything changed in the same section" is narrow enough. A whole-section roll makes the whole section
   "with it", which is true. A fill into the next section counts as "elsewhere" unless fills are attributed to the
   section they lead out of (user minor 12): left to the diff step.
5. The live instance's version moves rarely enough (11 bumps since 30 September, none since 2 October) that an older
   `v` will be uncommon. This assumes live deploys stay infrequent.

## Owner questions

1. **Ratings and analytics of edited songs** (plan question 2). Until you answer, they are withheld: the like buttons
   are disabled on an edited song and its events carry no song. Counting them under their own name means a server
   change to the event store and the summary key.
2. **The version line on old links.** Say "made with an older version, may sound different" only for edited links
   (proposed), or for every link, seeds included, which drift the same way and say nothing today?
3. **Keep the MIDI of edited songs?** In this browser's IndexedDB, by name and version, so that after a live deploy
   your own "So far" plays the song as you made it rather than a remake. Not proposed for phase 2; Download covers it
   by hand.
4. **Old links and renamed decisions.** Proposed: always apply what can be applied and list the rest as "not applied".
   The alternative is to refuse a request of the current version that names an unknown decision, which needs the
   version in every request and fails on the test instance, whose version number never moves.
