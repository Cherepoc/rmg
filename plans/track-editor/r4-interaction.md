# r4: the interaction spec

What the user sees, presses and hears, for plan v3 and its successor. It resolves `c3-user` (B1, M1-M14, the minors
marked ✓ below), `c3-principles` M4, m4, m5 and m9, and `c3-scope` M3 and m8. Where it changes the plan, the plan
follows it. `P/` = `Rmg.WebApi/Client/`.

Decisions this spec takes (the lead or the owner may overturn them):
- **D1. Song-level values changed in the map are this song's edits** (c3-user M2). The Composition and Parts panels
  stay "for every song". See §6.
- **D2. Nothing moves** (c3-principles m9). The transport and `#status` stay in the song panel. The map opens directly
  below the song panel at the window's width. Its header has its own Play/Stop buttons, which call the same player,
  and a message line that mirrors the last map message with its buttons. The message line is not a live region:
  `announce()` still writes `#status`, which stays the one live region.
- **D3. On a form change, set values are re-applied by role and takes are not applied** (c3-principles m5). A take is
  "the draw you heard", and on another form it would be some other draw.
- **D4. What changed** shows the target and "n other cells changed", with Undo. Named causes come later, each as a
  typed value in the view, and only for couplings the reach calibration shows to be common (c3-principles M4).

## 1. States

### A cell (a part × a section, drawn once per appearance) and a decision row

Exactly one state holds for each address. It is computed from `songEdits` and the edits record the engine returns.

| State | When | Badge on the map | Row text in the inspector |
|---|---|---|---|
| **Chosen by the song** | no edit addresses or covers it | none | "Chosen by the song" (a value adds it: "Energy 6, chosen by the song") |
| **Set by you** | a value set here | `●` | "Energy +1 → 7 here · set by you (the song chose 6)" · Remove |
| **Your take n** | a take of its own | `⚄n`, solid | "Take n" ‹ › · ⚄ · Remove |
| **From ‹broader›'s take n** | a broader take covers it (the deepest winner only) | `⚄n`, hollow | "From the chorus's take 2" · [Keep the original] |
| **Kept original** | a take 0 here | `=` | "Original, kept" · Remove. Under a broader Harmony or All take it adds: "Its rhythm and shape are kept; its notes follow the new chords. [Keep the chords too]" |
| **Not applied** | an orphan | none: it has no place on the map | only in Changes: "Not applied: ‹reason›" · Remove |

The badges sit at the cell's top right. A bar-pattern edit's badge sits in the cell at that bar's x position, and in
the detail view's bar strip on every bar of its letter. A section's or part's own edit is badged on its column head or
row head. Its cells carry the hollow badge.

**Notes.** A note is a second line on the row, never a state and never a badge:
- **"Plays differently since your other edits":** the cell's notes differ from the unedited song's, and nothing
  addresses or covers it. The page compares the cell's bar hashes with the pinned unedited answer.
- **"Rests the 2nd time: the song thins out some appearances":** the section value says it plays, but this
  appearance's cell is empty.
- **"Follows the riff" / "Quotes the chorus":** the riff's twin and the hook intro. These have no dice and no
  values.
- **A set value and a take on one decision:** the set value wins (c3-user minor 10 ✓). Row: "Set by you", with
  "your take 2, set aside" struck through under it. Removing the set value brings the take back.
- **A value outside the genre's pool:** "not one of Rock's".
- **A set value a later rule overrode:** "Set by you · played as off: ‹rule label›".

### The song's values (the song bar and the corner)

| State | Chip shows | Row text |
|---|---|---|
| Chosen by the song | the value | "chosen by the song" |
| Your setting (Composition panel, every song) | the value | "your setting for every song" |
| Set by you (this song) | `●` value | "set by you (the song chose 120)" · Remove · Use for new songs too |
| Form kept | the song's real length, "· form kept" | on length, experimental, the facets, genre, mood and tempo: "form kept: [Let the form change]" |

## 2. Words: one name per control

This table replaces the plan's Words table. The plan and the page use only these names.

| The page says | Does | Key |
|---|---|---|
| **Another take** (die ⚄, with ▾ scope menu) | rolls the selection. The new number is the highest taken + 1, whatever is shown. A press during a remake queues one more, and further presses are absorbed, so every number is heard in order (minors 1, 2 ✓) | R |
| **Previous take / Next take** (‹ ›) | steps through this address's heard list: [From ‹broader› take n], Original, Take 1… It is one undoable change | [ ] |
| **Original** | take 0, the song's own draw | |
| **Keep the original** | writes take 0 under a covering take | K |
| **Keep the chords too** | writes the section's Harmony take 0 beside a kept melody (M4) | |
| **Undo / Redo** | the last change, the whole song's snapshot. "The last change" is every note-changing change to this song: map, chips, panels, Remove | Ctrl/⌘+Z, Shift+Ctrl/⌘+Z |
| **Remove** | takes away one edit, wherever it is offered: the change row, the inspector row. It is itself one undoable change | Delete (the selection's own edit) |
| **Let the song choose** | clears a setting for every song (the panels and the Changes tab's folded group only) | |
| **Use for new songs too** | copies this song's value into the settings for every song | |
| **Hear unedited** | toggle: the song with this song's edits set aside. Announces "Unedited" / "Edited". Any edit returns to the edited song first (minor 5 ✓) | U |
| **Keep the old form / Let the form change** | adds / removes the form-kept edit | |
| **Hear it** | jumps playback to the target's next appearance | |
| **Back** | returns to the edited song just left (§5) | |
| **Save a copy in So far** | duplicates the current entry at once (minor 13 ✓) | |
| **Loop** | loops the selected section | L |
| **Map** (1a, 1b) / **Map & edit** (2a on), **Close map** | opens / closes the region | |
| **Bass, whole song (.mid)** | the part export (§4) | |

Scope menu names: **Everything**, **Chords**, **Drums**, **Who plays**, then each part. Never All, Harmony,
Arrangement or cell. The solo part is the **Soloist**. A selection is named "Pad in every verse (the 2nd of 3 here)".
The words take, set by you, chosen by the song, every chorus and form kept are used everywhere. Gone from the page:
revert, ↩, "Undo this edit", "with it", register, given, Shape kept, "Keep a copy", "Hear the unedited song".

## 3. Visual encoding: one meaning per channel

| Channel | Meaning, and only that |
|---|---|
| **Outline** (2 px, accent) | the selection, drawn on every appearance of it (M7, M12) |
| **Focus ring** (`:focus-visible`, offset dashes) | keyboard focus, on one cell |
| **Glyph** in the cell | its notes; empty means it rests |
| **Dimmed glyph** | muted, for listening only. The mute's tooltip: "for listening only; not in the link or downloads" (minor 11 ✓) |
| **Hatch** | being remade |
| **Top-edge bar** | changed by the last change. It clears at the next change (a hover or the message line says which) |
| **Badge** `⚄n` solid / `⚄n` hollow / `=` / `●` | your take / from a broader take / kept original / set by you |
| **Hue** of a section block | its role |

No meaning rests on colour alone. The badges differ in shape, and each cell's accessible name carries its state and
its note.

## 4. The inspector

**Two tabs: "This" and "Changes (n)"** (M14). n counts the In this song rows plus the Not applied rows. The tab is
always reachable, whatever is selected.

**"This", top to bottom:**
1. **Breadcrumbs and name.** `Song › Chorus › Drums`, then "Drums in every chorus (3 times)".
2. **The take line.** The state text, ‹ Take 3 ›, and ⚄ Another take ▾. It defaults to the selection's own scope.
   The menu narrows it: at a section, Everything, Chords, Drums, Who plays, each part. Covered and kept actions and
   the notes (§1) follow. If the cell carries bar takes, the line warns: "Another take replaces your take of bar 5's
   pattern" (M6).
3. **The bar pattern** (cell only): its letters, "A A B A". Select a bar in the detail view to roll its pattern.
4. **Values** (3a on). The rows of §1, grouped under a folding heading that remembers its state.
5. **Devices (n on)** (3c), folded.
6. **Export** (part and cell selections): "Bass, whole song (.mid)". See below.

**At the corner** (the song), "This" holds the song's values as rows: genre, key, tempo, meter, mood, experimental,
length, then the facets folded. Each row has its state (§1) and the help text. The song bar's chips are a compact
read-out of these same rows: clicking a chip selects the corner and focuses its row. That makes one editor, shown
twice (scope m8). The genre row offers the page's genres for this song, and "Edit genres…" opens the genre editor,
which is for every song. The tempo row's help: "With a length set, a tempo change may re-lay the form." From 2a, a
dismissible three-line "How this works" sits on top. It is remembered once dismissed (minor 19 ✓): "Each value is
chosen by the song or set by you. ⚄ plays another take. Nothing here changes other songs."

**At a row head** (a part across the song): the take line, "Leave out of this song" (3a: plays off in every section,
minor 11 ✓), and Export.

**"Changes (n)", top to bottom:**
1. **A pinned offer** while one stands (§8 flow 5). It goes at the next change.
2. **In this song.** In place order: the song, then sections in form order, then parts across the song. Each row
   reads "Drums in every chorus: take 3". Clicking the row selects its target, and Remove sits on the row. Song-level
   rows add "Use for new songs too".
3. **Not applied.** The orphans, each with its reason and Remove (c3-principles m4). They stay in `songEdits` and are
   sent again until removed, so "Keep the old form" can bring them back. A link's orphans are grouped as "From the
   link, not used" (minor 17 ✓).
4. **Your settings for every song (n)**, folded. Each has "Let the song choose", and a note: "Change them in
   Composition below."
5. **Save a copy in So far.**

**Part export** (M9). "Bass, whole song (.mid)" writes:
- the conductor track (tempo, meter, markers);
- the part's own channels, its double, riser and twin included;
- the mix as the download has it (the refreshed download bytes, not the played ones).

"Bass in this chorus (.mid)" comes with phase 4's range cut.

## 5. Leaving the song (M1)

- **Nothing blocks.** Previous and Next song (the transport, above the map), the media session's keys, a "So far"
  click, Generate Next and Play seed all work as today.
- **The map's header** has Play and Stop, not Previous and Next, so it offers no glyph that reads as rewind.
- **After leaving an edited song,** the message line and `#status` say: "Left your edited song; it is in So far ✎.
  [Back]". Back replays it with its undo stack.
- **What is kept:**
  - The ✎ entry in "So far" (seed, settings, genre, edits) and the link: for good, as today. The first edit of a song
    adds its ✎ entry and leaves the original entry in place (minor 12 ✓).
  - The undo stack: in memory, keyed by the entry, for the tab's life. Reopening the entry from "So far" in the same
    tab brings it back. A reload loses it, and the entry then opens with its edits and an empty Undo.
- **While the map is open,** the song does not advance at its end: an edited song counts as asked-for.
- **Close map** does not leave the song: the edits stay, and the button reads "Map & edit ✎".
- **The name** shows `seed ✎`, with the full name in its title (nitpick 3 ✓).
- **Like and Dislike** are disabled with the title "Ratings are for songs as RMG made them" (minor 14 ✓).

## 6. What the request carries (D1)

- **The page keeps three things per song:**
  - `madeWith`: the settings and genre the song was made with. These are the page's settings at the time, plus any
    Composition or Parts change made while on this song.
  - `songValues`: the song-level values set in the map.
  - `songEdits`: the section, part, bar and fill edits.
- **The request** is `requestFor(seed, madeWith overlaid with songValues)` plus `edits` (`songEdits`, canonical) and
  `madeOn`. Song-level edits ride in today's `SongOverrides` fields, in their units today (the 0-61 steps for tempo,
  length, experimental, the facets and mood), so the wire and the engine need nothing new for them.
  - A step is not an exact value. So a chip writes only when the user moves it, and the round-trip rule covers
    section values only.
  - This song's value wins over the setting for every song (the deeper layer).
- **"Hear unedited"** sends `madeWith` with no `songValues` and no `edits`.
- **The link** keeps `settings=` and `genre=` as `madeWith`, so it opens the same unedited song as before. `edits=`
  (the page's own encoding) holds `songValues` and `songEdits`, and the page folds `songValues` into the request.
  The "So far" entry is `seed:settings:genre:edits` the same way.
- **A Composition or Parts change on an edited song** changes `madeWith` and the settings for every song, and remakes
  the song as today. It is an undoable change (minor 18 ✓), but not a row In this song.
- **Undo snapshots** hold `{madeWith, songValues, songEdits}`. The mix is not part of them.

## 7. Layouts by width

The map is the same at every width above 760 px. Only the inspector's place changes.

| Width | Layout |
|---|---|
| **≥ 1280** | The map below the song panel at the window's width. Header 44 · song bar 32 · overview 16 · lanes · detail 180, with the inspector docked right at 300 px. On open, the page scrolls the map's top to the viewport's top, so the whole map fits a 768 px laptop. |
| **1040-1279** | The same, with the inspector docked at 260 px. There is no drawer, so nothing covers the selection (minor 20 ✓). |
| **760-1039** | The grid and the detail view, the detail folded at first. The inspector is a bottom sheet. Collapsed, it is one 40 px bar that is always shown: breadcrumb, state, ‹ ⚄ ›, Changes (n). Expanded (I, or ▴), it takes 50% of the height, and the lanes scroll to keep the selection above it. |
| **< 760** | The parts list (2b). Header: Play, Undo, Hear unedited, Changes (n), Close. Then the section lane (tap to select), the selected section's chords, and its parts as rows: name, state text, ‹ ⚄ ›, mute, solo. Changes (n) opens a sheet with the full Changes tab: Remove, Not applied, Keep the old form (M10). Before 2b, Map is hidden below 760. |

## 8. Keyboard and focus (M11)

**Tab order:** the song panel, as today → the map's header (Play, Stop, Undo, Redo, Hear unedited, Loop, − Fit +,
Close map, then the message line's buttons) → the song bar's chips → the overview (one stop; the arrows move the
window) → the grid (one stop) → the detail view's bar strip (one stop) → the inspector's tabs → the inspector's rows →
the page below.

**In the grid** (handled on the grid only):

| Key | Does |
|---|---|
| Arrows, Home/End, Ctrl+Home | move focus. The selection is the focused cell |
| Enter | goes into the bar strip |
| Esc | bar strip → its cell; a cell or a head → the corner; the corner → Close map, without closing |
| R, [ ], K, Delete | Another take, Previous/Next take, Keep the original, Remove (§2) |
| U, L, Space | Hear unedited, Loop, Play/Pause |
| I | focuses the inspector's first row (and expands the sheet at 760-1039). Esc in the inspector returns to the cell |

Ctrl/⌘+Z and Shift+Ctrl/⌘+Z work anywhere in the map, except in an `input`, `select` or `textarea`.

**Focus across a remake.** Focus stays on the same address: the same part and section, and the same appearance
index. If that is gone, it goes to the same row at the nearest bar, and failing that, to the corner. Nothing extra is
announced. The message line's buttons are mirrored on the target's row ("Hear it" is there too), so they are never
only in the header.

## 9. Flows

Every remake follows the same steps:
1. The target's cells are hatched, and the old song plays on.
2. The new song resumes at the same appearance, bar and beat. If the form changed, it resumes at the same role's
   nearest appearance, failing that at the same fraction (minor 8 ✓). Playback never jumps to the target unasked
   (minor 7 ✓).
3. Changed cells get the top-edge bar.
4. The message is one of these:
   - "‹Target›: take 3. 2 other cells changed: bass in the bridge, pad in the outro. [Undo] [Hear it]". It names up to
     3 cells, else gives "n other cells changed".
   - "… plays the same notes. [Another take]".
   - "Your take 3 of the melody in every chorus now plays differently. Undo brings it back." This one comes after a
     remake from anything but a take. The heard list keeps its numbers and marks the earlier ones "heard before"
     (minor 3 ✓).
   - "1 edit not applied: see Changes."
  - "Your take 3 of bar 5's pattern was removed: another take of the bass replaces it. Undo brings it back." A take
    that covers a bar-pattern take removes it from `songEdits`, in the same change (M6). A letter-keyed take never
    re-targets other bars, and on a form change it is not applied (D3).

**F1. Roll and go back.**
1. Click Drums × Verse 1. Every verse's drum cell is outlined.
2. Press R. The message reads "Drums in every verse: take 1", and the badge `⚄1` appears.
3. R, R. Takes 2 and 3 play.
4. Press [ twice. Take 1 plays again, served from the cache.
5. Press R. It plays take 4, the highest + 1.
6. Undo steps back through 4, 1, 3… one change each. Remove (or Delete) returns the verse drums to Original.

**F2. Roll the chorus, keep the melody** (B1, M4).
1. Click the Chorus column head. ⚄ ▾ is set to Everything. Press R.
2. The message reads "Chorus: take 1". The head gets `⚄1`, and every chorus cell gets a hollow `⚄1`.
3. Click Melody × Chorus. Its row reads "From the chorus's take 1", with [Keep the original].
4. Press K. The badge becomes `=`, and the row reads "Original, kept. Its rhythm and shape are kept; its notes follow
   the new chords. [Keep the chords too]".
5. Optionally press Keep the chords too. The chorus gets a Harmony take 0, the melody plays as before, and the rest of
   the chorus stays rolled.
6. The keep stays in `songEdits` even when nothing covers it. Clicking the keep first and rolling the chorus second
   gives the same result. The request leaves an uncovered take 0 out.
7. **Variant: roll the song's drums, keep the chorus's.** Do the same from the Drums row head, then K on Drums ×
   Chorus.

**F3. Keep the chorus's drums while rolling the verse** (M5).
1. Press R on Drums × Verse.
2. The message reads "Drums in every verse: take 1. 1 other cell changed: drums in every chorus. [Undo] [Another
   take]".
3. The chorus drums' row: "Chosen by the song · plays differently since your other edits". Keep the original is not
   offered there, since nothing covers it. Some reach (every drum the song has is heard somewhere) cannot be kept.
4. The user presses R again until the chorus is untouched, or Undo.

**F4. Set a section's energy** (3a).
1. Click the Bridge head → This → Values → Energy: "+0 → 6 here (the song chose 6)".
2. Press +. The row reads "+1 → 7 here · set by you (the song chose 6)", and the energy lane shows the step.
3. The message reads "Bridge energy +1. 3 other cells changed…" (minor 9 ✓).
4. Remove brings it back to chosen by the song.

**F5. A tempo change re-lays the form → keep the old form** (M3, M13).
1. The song has Length 3:00 set by you, and takes in the chorus and bridge.
2. Set the Tempo chip to 140. The tempo row's help warned that this may re-lay the form.
3. The form changes. The message line, and a pinned offer atop Changes, read: "The form changed with the tempo: 2
   edits not applied. [Keep the old form] [Fine]". With set values, it adds "n re-applied by role" (D3).
4. The two takes are listed under Not applied: "the form changed: this is no longer the take you heard". The cells
   lose their badges.
5. Press Keep the old form. One change adds the form-kept edit. The old form plays at 140. The message reads "Form
   kept: 2 edits applied again", and the badges return.
6. The length chip shows "3:24 · form kept". The tempo, length, experimental, facet, genre and mood rows show "form
   kept: [Let the form change]". Changing one of them says: "The form is kept, so the length follows it."
7. [Fine] dismisses the offer, and the rows stay under Not applied until removed. Undo at any point steps back one
   change.

**F6. Share.**
1. Press Share. The popover offers "Link, until RMG's songs change" (`&edits=`, `&v=`) or "File, as you hear it, for
   good" (the .mid of the song heard, and the MP3).
2. The link copies as today.

**F7. Open a shared link after an update.**
1. The page compares `v=` with `/api/version`, remakes, and shows one line in `#status`: "An edited song, made on
   another build: 6 changes, 1 not applied. Takes may play differently. [Map & edit]" (minors 15, 16 ✓).
2. If the link's genre is not kept here, that is said on the same line.
3. Map & edit opens with Changes selected. The 1 is under "From the link, not used".

## 10. What each phase shows

| Phase | Shows | Owner tries (on the test site; the answers go in `ROADMAP.md` before the next phase: scope M3) |
|---|---|---|
| **1a** | "Map". The song bar read-only, with the states of §1 (chosen by the song, your setting); overview, sections, energy, chords, cells, playhead, click to seek, the grid keys for moving. **No inspector column**: the lanes take the width. Phones: Map hidden | Find the second chorus and play from it. Say which parts play in the bridge. Read the chords of the verse. |
| **1b** | The detail view, Loop, the cache. The inspector's "This" read-only: name, pattern letters, the section's facts, Export | Loop the chorus and look at its drum pattern. Download the bass and open it in a DAW. |
| **2a** | "Map & edit": Another take, the stepper, Original, the bar-pattern take, Undo/Redo, Remove, Hear unedited, badges, top-edge bars, messages, Changes, Back, `seed ✎`, link, ✎ entry, 760-1039 sheet. **M13:** a form change must not move section edits silently. Either `madeOn` and the Not applied reporting land in 2a (the engine's call), or 2a disables the form-moving settings (length, experimental, facets, genre; tempo and mood with a length set) in the chips and panels while section edits exist, with the help "Remove your edits to change the form" | Reroll the verse's drums only; go back to the take before; share it. Roll bar 5's bass pattern. Leave with Next and come Back. |
| **2b** | Every scope in ⚄ ▾, From ‹broader›, Keep the original, Keep the chords too, row-head takes, fills; chips as this song's values; the form changing, Keep the old form, form kept; the phones list | Roll the chorus, keep its melody. Roll the song's drums, keep the chorus's. Set a length, then a tempo; keep the old form. Open an edited link on a phone. |
| **3a** | Values: energy, passes, plays, entry, key, tempo, the drums' half or double time; "Leave out of this song" | Make the chorus more energetic. Leave the pad out of the verse. |
| **3b** | Chords (named, then numerals), meter, mode, instrument | Change the bridge's chords; after two other edits, remove only that. |
| **3c** | Devices (n on), Soloist | Turn a device off in the chorus. Pick who solos. |
| **4** | Form edits, "Bass in this chorus (.mid)" | Drop the second verse. Export the chorus's bass. |

## Not taken up

- c3-user minor 6: an A/B of one thing. The stepper and Undo cover it for now.
- The "roll until it stays" of M5.
- The die menu's "everything but the chords". Keep the chords too does that from the other side, at no engine cost.
- Named causes (D4).
- Each is cheap to add once the owner asks.
