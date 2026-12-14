# Critique 2: the user's lens

Plan version 2, read against `01-facts-page.md`, `01-facts-engine.md`, the README's description of the page and the
client code (`index.html`, `app.js`, `export.js`). Each finding names the task where it shows, what the user meets,
and a proposed fix. Grades: blocker (a core task cannot be done, or misleads badly), major (painful or confusing in a
core task), minor, nitpick.

## Blockers

### B1. "Roll the chorus but keep its melody" has no path on the page, and the model contradicts itself

*Task: the hobbyist rolls the whole chorus and wants to keep its melody.*

The plan says this is "the chorus's take with the melody's take 0 given" (model 1), but the request is canonical with
"no take 0" (API). One of the two must give: either take 0 is stripped and the melody follows the chorus roll, or it is
kept and the canonical form is wrong. On the page it is worse. After the chorus roll, the melody-in-chorus cell's
stepper already reads "Original", because its own take is 0. Stepping to "Original" is a no-op, and there is no lock
("No lock as a third kind"). The user sees a cell that says Original but plays a new melody, and has no control that
brings the old one back. The order matters too. If the user rolled the chorus's melody *before* rolling the chorus, the
narrower take wins and the melody stays put, which the user didn't ask for and isn't told.

Fix:
- Give a narrower cell under a broader take three visible states: "Follows the chorus (Take 3)", "Original (kept)" and
  "Take n".
- Add a "Keep the original" action on the cell. It writes an explicit take 0 where a broader take covers the address,
  and the canonical form keeps take 0 only there.
- When a broad roll leaves a narrower take in place, the summary line says so: "Chorus: take 4. The melody kept your
  take 2."

## Majors

### M1. The shape pin is invisible, and it quietly turns some controls dead

*Task: set several things, then change tempo, length and form. Also: a first-time user's first edit.*

The form and passes are pinned "at the first edit of any kind", but nothing on the page shows that the pin exists.
After it:
- Length no longer redraws the form, only the passes.
- The "form" chip changes nothing visible. It is ambiguous anyway: "form" is also one of the nine facet names (C
  settings.js `FACETS`).
- A genre with other forms keeps the old form.

This contradicts what the page promises today: "Changing one remakes the song from the same seed" (README). If the user
reverts every edit, the pin may stay. The change list is then empty, the song is still marked ✎ and unrated, and length
still doesn't redraw the form. The same slider in Composition behaves one way before the first edit and another way
after it.

Fix:
- Show the pin as the first row of the change list ("Shape kept: Intro, Verse, Chorus ×3…"), with its own revert ("Let
  the song choose its shape again").
- Drop the pin when it is the only edit left.
- Grey a chip while the pin holds it, or label it "keeps the shape".
- Name the facet chip "form (experimental)", or leave it out of the song bar until phase 4.

### M2. The song-bar chips are settings, not edits: they carry to the next song and undo skips them

*Task: set several things, then change tempo; press Undo.*

The chips are "bound to the same settings as the Composition and Parts panels". So a tempo set in the map:
- carries to the next song, while section edits don't ("nothing carries to the next seed");
- isn't a row in the change list;
- isn't reached by Undo, which "walks the edit list's snapshots".

The user changes the tempo, presses Undo, and loses their last chord edit while the tempo stays. Both kinds read "set
by you" with nothing to tell them apart.

Fix:
- While the map is open, make the snapshots include the settings, so that Undo reverts a chip too.
- In the song bar, mark chips "for every song" (a small pin or "kept for new songs" in their help), or make
  map-originated song values edits of this song and leave carrying to the Composition panel.

### M3. A kept take silently becomes another take when a song value changes

*Task: the listener finds a melody they like (Take 3), then nudges "experimental", the mood or the genre.*

A take is a seed for a stream. Every take is redrawn under the new settings, and so is the Original. The melody the user
chose is gone, the stepper still says "Take 3", and there is no way back other than Undo (and see M2: Undo may not
cover the chip). The plan says so only for versions ("takes become other draws, as seeds do"), not for settings within a
version.

Fix:
- Before a song-value change that would redraw takes, show one line with Undo: "Your 3 takes will play differently;
  values you set stay." Or keep the previous song in memory (M4) so that Undo is instant.
- Teach "set it to keep it" where a decision can be set ("Keeping it" already hints at this). Show it in the inspector
  of a take: "This take lasts while the song's values stay as they are."

### M4. A/B listening costs a round trip each way, and two variants can't be kept side by side

*Task: the listener compares a new melody with the original and goes back. The hobbyist compares two versions of the
chorus.*

"Hear original" and stepping between takes each remake the song on the server: 0.6 s p50, 1.6 s p90, and "nothing is
cached". The comparison becomes hear, wait, hear a different place, wait. A one-second gap and a seek blur the
difference, and the 4-per-client queue makes fast toggling refuse. On top of that, the "So far" entry of an edited song
is replaced on every remake, so the user can't keep "chorus take 3" and "chorus take 5" as two songs to compare later.

Fix:
- Keep the MIDI of the last N heard edit states in memory, keyed by canonical edits plus settings. Determinism makes
  this safe: at about 30 KB a song, 20 of them cost 600 KB. This is a cache for the session, not persistence, so it
  doesn't touch "no MIDI kept".
- Make "Hear original" a held toggle (A/B), swapped at the same bar from memory.
- Add "Keep a copy" to the change list. It adds a second ✎ entry to "So far", with an optional name.

### M5. "Keep the chorus's drums" can't be honoured when a coupling moves them

*Task: the hobbyist gives the verse other drums while keeping the chorus's.*

Drum coverage spreads every song drum across the sections (`DrumCoverage.Cover`). A new verse kit can move a piece into
or out of the chorus. The plan shows this ("Also changed: …") but gives the user no remedy: setting the chorus's drums to
take 0 doesn't help, because coverage is a coupling, not the chorus's stream. The user said "keep" and the page says
"we changed it anyway". The same holds for late entries, the soloist, voicings led across sections, and fills reading
the next section's energy.

Fix:
- Where a coupling is itself a decision (coverage, late entries, soloist), pin it at the first edit the way the shape is
  pinned, so it stays put unless its own section is edited.
- Where it can't be pinned (voicings, registers), say so in the summary as a property of the music ("the chords are
  voiced from what comes before"), not as a side effect to fix.
- Give each "also changed" entry an "Undo this edit" link, so that the trade is one click.

### M6. Where the user's edits are isn't marked on the map

*Task: after ten edits, the hobbyist looks at the map to see what they changed; is it rolled or set?*

The diff outlines are transient (and their lifetime isn't stated). The inspector distinguishes set from rolled, but only
for the selected thing. The map shows no persistent sign of which cells, sections or bars carry an edit, and a rolled
cell looks the same as a set one. The change list is the only place, and it is a list, not the map.

Fix: mark every edited address permanently on the map, in the corner of its cell or block. Use a die for a take ("T3")
and a dot or pin for a set value, both in shape as well as colour. A broader edit marks its section block or row
header.

### M7. The map is too dense at 1040 px for a 4-minute song

*Task: open Map on a laptop for a 4-minute song with 9 parts and the drums.*

The budget is 1040 px, less the inspector (about 280 px) and the row headers (about 110 px). That leaves about 650 px
for 100-130 bars, about 5-6 px a bar:
- A 4-bar intro is about 22 px: "Pre-chorus 2" doesn't fit, and a glyph of its notes is noise.
- The chord lane needs about 30 px per chord name ("Dm7", "Bbmaj7") at one or two changes a bar, so it can't be read.

Vertically, the page stacks:
- the song bar;
- the section lane, the energy line and the chord lane;
- ten part lanes;
- the detail view;
- the existing song panel with its transport above all of these.

On a 768-900 px-high laptop the detail view falls below the fold. The `.layout` today is max 1000 px with `main` at
760 px (`app.css`), so the mode must also break out of the page's grid, and the plan doesn't say so.

Fix:
- Give the mode its own full-width layout, with a compact transport strip in place of the song panel.
- Give lanes a horizontal zoom (fit, or a set px per bar) with a horizontal scroll and a minimum block width, and abbreviate labels ("C2", full name on hover and
  in the breadcrumbs).
- Show the chord lane per bar at the zoom it fits, otherwise as the selected section's chords above the detail view.
- Let the inspector fold to a drawer.
- Give the detail view a resizable split.

### M8. No keyboard focus model, screen-reader text or announcements

*Task: a keyboard-only user, or a screen-reader user, rolls the bass in the verse and finds out what changed.*

The plan gives Enter, Esc, the arrow keys and R. It doesn't say:
- where focus lives (one `role=grid` with a roving tabindex, or 150 tab stops);
- what Esc does at the song level (leave the map? It also closes dialogs);
- that R and the arrows must not fire while a slider, the seek bar or the seed input has focus (WCAG 2.1.4, character
  key shortcuts);
- what a canvas cell says to a screen reader.

The hatch, the outlines and the "what changed" result are visual only. Today's page is careful here: aria-labels,
`role=status`, `aria-valuetext` and the WAI-ARIA tabs.

Fix:
- Make the lanes a `role=grid` with a roving tabindex. Give each cell an accessible name ("Bass, chorus, every time: plays,
  8 bars, A A B A, take 2").
- Scope the shortcuts to the grid. Esc at the song level returns focus to the Map button and doesn't close the mode.
- Put the one-line summary ("Chorus drums: take 3. Also changed: …") in an `aria-live=polite` region, and announce
  "making…" while a remake is pending.
- Label each die as the thing it rolls ("Another take of the drums in every chorus").
- Add a page test for each of these.

### M9. The sharer isn't told that the link is perishable

*Task: share the result; a friend opens it a week later on live, after an update.*

The friend gets a line saying the song "may differ". By then nothing can recover what was shared: takes became other
draws and the server keeps no MIDI. The sharer learns this only if they read the README. "Download is the durable result
and is offered as such" isn't concrete: where, when and in what words? On the test site the notice never shows, though
test deploys do change songs (commits say "N of 256 songs changed") under the same version label. So a link from live
opened on test can differ silently. The friend also doesn't see that the song is edited or what was changed, unless the
map opens.

Fix:
- At Share for an edited song, show two choices: "Link (plays this song until the next update)" and "Send the file
  (.mp3 or .mid)", the file via the share sheet where `navigator.canShare({files})` allows.
- Put the link text into the MIDI's label event, so that a downloaded file leads back to the editable song.
- On opening, show "Edited: 6 changes · Open map" and, under another version, "Made in 0.7.012; this is 0.7.015: takes
  play differently, values you set stay".
- Let the notice compare the commit, not only the version, so that the test site shows it too.

### M10. The game developer's chorus loop can't be had, and the planned export isn't a loop

*Task: a game dev wants a loop of the chorus.*

Phases 1-3 offer only playback looping, and the section's time range is exported in phase 4. Even then:
- A time range of a chorus isn't a loop. It ends with the fill and lift cue into the next section, and its notes ring
  over the boundary.
- It may start without its pickup, carried from the bar before.
- A playback loop built on seeking replays the song up to the place (spessasynth), so the jump back may gap.
- There is no MP3 of a range, which is what most game devs want.

Fix:
- Offer "Loop" as an export of the chosen appearance, preferring one that isn't followed by a fill (or with the fill-out
  left out by the stage's state).
- Cut notes at the boundary, keep the conductor track, and render an MP3 of it through the existing offline render.
- Move this ahead of the form work (phase 4): it needs a time range, not a new form.

### M11. The most likely first action, rolling a part across the song, has no selection level

*Task: the listener hates the melody and wants a better one.*

The four selection levels are song, section, part in a section, and bar pattern. "Melody across the song" isn't one of
them, yet phase 2b lists "Roll a part across the song" first. Its die can sit only in the row header, beside mute and
solo, with no inspector, breadcrumb or stepper context. A listener who clicks a melody cell and presses R rolls the
melody of one section and hears the rest unchanged. They also have to find "Map" first: the plan doesn't say where it is.

Fix:
- Add a part-in-the-song level: clicking a row header selects it, the breadcrumb reads `Song › Melody`, and the
  inspector shows its takes.
- Order the dice in the inspector from broad to narrow: "this part everywhere", "in every chorus", "bar 5's pattern".
- Place "Map" in the song panel's actions row, next to Share. Mind `PhoneTest`'s five-line check.
- Keep the instrument on a part roll (owner question 6). The listener dislikes the notes, and changing the sound as well
  spoils the comparison.

## Minors

- **m1. Takes numbering after a step back** (listener, going back). The plan doesn't say what the die does when the user
  has stepped back from Take 5 to Take 2: Take 6, or Take 3? Nor what forward past the last heard take does. "Quick
  presses send only the last roll" also leaves Takes 1-4 unheard, so the stepper skips them. Fix: the die always makes
  max+1, the stepper walks only heard takes, and forward past the last one is the die.
- **m2. A failed remake.** After a 503 or 429 has been retried three times, the plan doesn't say what the hatched cells
  and the new change-list row show. Fix: the row reads "not heard: retry", the hatch clears, and the song is the last
  one that played.
- **m3. Orphans are returned but not shown** (tempo, then length, then form; the friend on a later version). Fill edits
  keyed by (appearance, offset) orphan when a length change re-leans the passes. Fix: orphaned rows stay in the change
  list, struck, with the reason and "Remove". The one-line summary counts them.
- **m4. A length change against a set passes value** (set, then length). The plan says length "re-leans the passes" but
  not whether a pass count the user set wins. Fix: set values win, and the inspector of the length chip says "2
  sections keep the passes you set".
- **m5. "Hear original" with a changed shape.** If the length changed under the pin, the original has another form, so
  "the same appearance, bar and beat" may not exist in it. Fix: map by section role and time played, and fall back to
  the same section's start.
- **m6. Jumping to the target's next appearance moves the playhead under the user** on every roll of something not
  playing (busy editing). Fix: jump only when the target's next appearance is more than about 15 s away, or make it a
  switch in the transport strip, "Go to what I change".
- **m7. Chords change, and the melody is "sung again"** (the bridge's named progression). The plan covers what is
  intended, but the user may have liked that melody. Fix: before applying, the chord picker says "The melody, bass and
  riff in the bridge follow the new chords", and the summary names them as followers, not as "also changed".
- **m8. Mute versus leaving a part out** (the pad out of the verse only). The row header's mute (listening only, not in
  the download) sits next to the inspector's "plays in this section" (in the song). A user who mutes the pad hears what
  they want, downloads, and gets the pad. Fix: the mute's help says "only while listening here". When a part is muted
  in the map, show "Leave it out of the song?" beside it as a one-click edit.
- **m9. The selection outline and the diff outlines share one visual language** (roll with a section selected). The
  selected section's appearances are outlined, and the strong, faint and dotted change outlines then land on the same
  cells. "Anything else that changed" has no stated style at all. The faint "with it" outline on the other choruses
  suggests they changed less, though they changed exactly as much. Fix:
  - Selection stays an outline.
  - Changes become a fading tint or corner badge in three kinds (this edit, follows from it, register only).
  - The other appearances of the target count as the target.
  - The lifetime is stated: until the next edit, or 8 s.
- **m10. Part export scope and contents** (the producer exports the bass). The plan doesn't say whether "Download part"
  with a chorus cell selected exports the chorus or the whole song. Nor whether it includes the conductor track (tempo,
  meter, chord markers), the program change and the part's double and riser channels. Without the tempo map the bass
  plays at the wrong times in a DAW. The full `.mid` already has a track per channel but no track names. Fix: always
  the whole song for a part, with the conductor track, the program and the part's double, named "Bass". A range waits
  for M10. Name every track in the page's `writeMIDI` copy of the whole song too.
- **m11. Every request path must carry the edits.** `refreshDownload` remakes the file on any mix change with
  `requestFor(songSeed, heardSettings())` plus `songSkipped`, and the settings-change remake, history replay and Next
  build requests the same way. If `songEdits` isn't threaded through each, changing an instrument after editing offers
  a download of the unedited song, and nothing tells the user. Fix: name these paths in the plan, and add a page test
  that changes the mix after an edit and checks the download request's edits.
- **m12. Ratings disappear without a word** on an edited song (`isCounted`). Fix: the disabled like and dislike say
  "Edited songs aren't rated yet".
- **m13. The phone list can't revert one edit or show what changed.** Phones get only Undo, with no change list and no
  outlines. Fix: give phones the change list as a fold and the one-line summary. Check that a row of die, stepper (2),
  mute and solo at 44 px each, plus the name, fits in 360 px with `PhoneTest`.
- **m14. Colour-blind users.**
  - Sections coloured by section and parts by hues 40° apart are both labelled, so that is fine.
  - The strong versus faint outline is a contrast difference only, and the hatch and selection rely on the accent
    `#4c5bd4`.
  - Fix: tell the diff kinds apart by shape or pattern (solid, dashed, dotted, badge), never by intensity alone, and
    check the section colours' contrast against the glyphs in both themes.
- **m15. Phase 1 alone needs a way to play a section.** "Clicking a cell only selects", and only the ruler seeks, so a
  first-time user who clicks the bridge block hears nothing different. Fix: a double click or a "Play from here" on
  the selection, and section looping moved into phase 1. That makes phase 1 a useful listening map for the game dev and
  the curious listener alike.
- **m16. A first-time user meets the letters, "with it", Take and the outlines with no key.** Fix: a one-time, dismissable legend in the mode:
  - "Bars with the same letter play the same pattern."
  - "Bold = set by you; a die = a take."
  - The three change marks.

  Help on the breadcrumbs: "Chorus (3×): an edit here is heard every time it plays".
- **m17. Free-form songs and ordinals.** Sections of role Free would be labelled "Free 1", "Free 3". "Bridge 2"
  (a second distinct bridge) reads like the bridge's second time. Fix: distinct sections by letter ("Section B") or by
  role with a letter ("Bridge B"), and appearances as "2nd time".

## Nitpicks

- **n1.** The plan says "dice" for one; the control is a die. Use "die", or "Roll" as the label, and keep "dice" for
  the icon in prose.
- **n2.** The "Original" of take 0 and "Hear original" for the whole song without edits are two meanings of one word.
  Call the second "Hear the unedited song".
- **n3.** The words table lists "this chorus", but "this chorus only" isn't offered. Keep the word out of the page
  until it is, so that no label promises it.
- **n4.** The plan doesn't say what Undo's shortcut is. Use Ctrl/⌘+Z and Shift+Ctrl/⌘+Z, scoped to the mode and never
  in a text field.
- **n5.** A die where nothing can come out differently (fills in a section with none, a part that rests throughout)
  should be disabled with a reason, rather than answer "changes nothing" after a round trip.

## What works well

- **Take and Original as the core vocabulary**, with "chosen by the song / set by you" in place of drawn and given. The
  words fit a non-programmer, and the struck-through song value under a set one shows plainly what was replaced.
- **The editor is a mode that keeps the music playing.** Hearing the remake from the same appearance, bar and beat
  instead of the same fraction is a real improvement over today's swap, and it reaches every user, edits or not.
- **The latency handling is honest.** The old song keeps playing, the target is hatched, the newest edit wins, and an
  edit that changes nothing says so.
- **Edits belong to the song.** Generate and Next start clean, a ✎ entry in "So far" brings an edited song back, and
  autoplay doesn't leave it. That covers the accidental Generate.
- **Orphans are never dropped silently**, and set values survive versions.
- **A change list with a jump and a revert per row**, alongside Undo. This lets the hobbyist undo only the chords when
  they were changed several edits ago.
- **The "what changed" summary names couplings rather than hiding them.** It needs M5's remedy, but it is the right
  stance.
- **Mute and solo shared with the page's existing ones**, so there is one listening model.
- **The phone scope is cut deliberately** to the parts list with dice, which is the one task that suits a thumb.
- **Phase 1 is worth shipping alone** as a map of sections, chords, energy and notes, once it can play a section (m15)
  and fits the screen (M7).
