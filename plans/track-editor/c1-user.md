# c1: the plan through the user's eyes

A review of `plan.md` (version 1) by its users: the plan's UI walked through concrete tasks, step by step. It reads
`plan.md`, `01-facts-page.md`, `01-facts-engine.md` (skimmed) and the README's page and song description; not the
`r1-*.md` files. Tasks are named by a short tag: **Melody** (a listener replaces the melody and goes back), **Bigger**
(chorus bigger than verse), **Pad** (pad out of the verse only), **Drums** (new verse drums, chorus drums kept),
**Chords** (the bridge's chords rolled, the melody follows), **Tempo/Length** (edits, then tempo, then length),
**Share** (a friend opens it next week), **Producer** (the chorus bass as MIDI), **Phone**, **First** (a first-time
user).

Counts: 2 blockers, 15 majors, 17 minors, 4 nitpicks.

## Blockers

### B1. Edits ride along to the next random song (Melody, Share, every task)
`settings.edits` lives in the settings "so that the remake path, the URL, 'So far' and the name carry them". But the
settings are also what the page keeps for the *next* song: `rmg.settings` holds the given settings and a new seed is
made with them (facts-page §2, storage table). Nothing in the plan clears the edits on a new seed. Walk it: the user
rolls the chorus melody to take 3 and presses Generate Next (or the song ends and autoplay makes one). The new song
arrives with a pinned form from the old song (every new song now has the old song's form), "Chorus melody: take 3"
applied to whatever section id 2 is there, and the rest of the edits half-orphaned. Every later song is silently
edited.
**Fix.** Bind the edits to the seed they were made on: a new seed, a "So far" entry of another seed or a typed seed
starts with no edits, and `rmg.settings` never stores them (they are stored with the song's "So far" entry). Say what
happens to the song-level values the editor gives (tempo, key): today they carry to the next song, which in an editor
reads as "this song's tempo". Either keep today's rule and show it ("Keeps for new songs" on the chip) or make
editor-given song values per song as well. Add a page test: edit, Generate Next, no `edits` in the request.

### B2. A shared edited song plays something else after an update (Share)
The edits of phase 2 are almost all takes, and the plan accepts that "takes become other, equally random draws" when
the version moves, which at 55 song-changing commits a month is within days. The friend opening the link next week
hears a different melody, different drums, different bridge chords from the ones the sender chose, and has no way to
hear what was meant. "The page says it may differ" is noise to the friend, who never heard the original. The plan
also does not put the version in the link (`?song&settings&genre&edits` has none), so the page cannot tell the friend
anything; and "the page keeps the MIDI of the song as last heard" names no store (today only the current song's bytes
exist, in memory, facts-page §2), and could only help the sender's own browser.
**Fix.** Put the version in the link (`&v=`). Make the curated result durable: on Share of an edited song, keep its
MIDI server-side under a key (limited per network like `GenreStore.Keep`) and put the key in the link, so an old link
plays the kept MIDI with a line "Made with an older version; Edit remakes it with this one and may change it"; without
a server store, at least offer Share with the `.mid`/`.mp3` attached in the share sheet and say in the share dialog
that the link is a recipe. In the sender's own "So far", keep the MIDI of edited entries in IndexedDB.

## Majors

### M1. A take is heard late, or not at all where it matters (Melody, Drums, Chords)
The new song "resumes at the same appearance, bar and beat". Rolling the Bridge's chords while the first verse plays
means the result is heard a minute later, after two unchanged choruses, by which time the user has forgotten the
before. A section loop, the natural tool for comparing takes, arrives only in phase 4.
**Fix.** In phase 2: after a roll whose target is not under the playhead, play from the target's first appearance (a
setting "Jump to what changed", on by default), and bring the section loop forward to phase 2. With the 16 cached
answers, offer **A/B**: one key flips between the previous answer and the current at the same bar.

### M2. No way back to "the one I liked" except counting takes; no original to compare (Melody)
The listener rolls the melody five times; take 2 was best. Takes are bare numbers, quick presses skip takes never
heard, and the stepper is the only memory. Nothing compares with the song as it first came (take 0 is not named as
such), and nothing marks a favourite.
**Fix.** Name take 0 "Original"; show a strip of the takes heard per concern (not the skipped ones), with a star to
mark one; a "Compare with original" toggle that plays the unedited song at the same bar (it is one cached answer).
Prior art does this: Suno and Udio keep each variation as a starred clip, Logic's Session Players and Ableton's
variation tools keep a list, not a counter.

### M3. "Melody: take 3" stops meaning what was heard once its chords are rolled (Chords, Melody)
The melody "keeps its draws and is sung again over the new chords". A user who chose melody take 3, then rolls the
Bridge's chords, hears a different melody while the inspector still says "take 3", and stepping back to take 3 gives
not the melody they chose. The plan's rule "going back to take 3 rebuilds it exactly" holds only with everything else
equal, which the user cannot see.
**Fix.** Before rolling something others follow, say so on the dice's tooltip and in the result ("The melody is sung
again over the new chords: same rhythm and shape, new notes"); mark a take whose basis changed ("take 3, over new
chords"). Show the chords roll's own revert as the way back to the melody heard.

### M4. What a broader roll does to narrower takes is not said (Melody, Drums)
There are dice at the song's parts, the section, the section's harmony or drums, and a part in a section. If the user
keeps chorus melody take 3 and then rolls "Chorus", or rolls "the song's melody", does take 3 survive? The plan does
not say, and the pin cannot help: a take is not a value, so it cannot be pinned.
**Fix.** A rule and its display: a broader roll rolls only what has no edit of its own; what it keeps is listed under
the dice ("Keeps: melody take 3") with a lock glyph, and a second action "Roll all, including my takes". Also say what
"Roll the song's parts" is: one take for a part in every section at once, or something else.

### M5. Two "mutes" that mean different things (Pad, Producer)
The part rows carry mute and solo in their headers; they are page-only (facts-page §4), whole-song, not in the MIDI,
the MP3 or the link. Leaving the pad out of the verse is a different thing: the section's "which parts play", a given
value of phase 3 reached by selecting a cell and finding a row in the inspector. The hobbyist will press the row mute
in the verse, hear the pad gone everywhere, download, and find it back.
**Fix.** Make the listening controls look like listening (headphone icons, "Listen: mute / solo", grouped apart), and
give each cell a direct action "Leave out of every verse" / "Leave out of this verse" (if per appearance), shown as a
struck cell. Warn on download while listen-mutes are on, or offer "Download as heard".

### M6. The diff mixes what follows with what spilled, and may light up half the map (Chords, Drums)
The plan outlines "strongly the edit's own target, faintly anything changed outside it" by a per-bar note hash. After
rolling the Bridge's chords, the Bridge's melody, bass and pad change by design, yet show as "also changed", and voice
leading moves later choruses an octave, which a hash counts as changed. "Also changed: melody in Bridge, bass in
Bridge, pad in Bridge, chords in Chorus 3, Outro" reads as an accident.
**Fix.** Three kinds: the target; what follows from it, by the plan's own propagation rules ("follows: melody, bass,
pad"), not outlined as a surprise; and what moved outside, split into "moved register" (same pitch classes and
rhythm) and "new notes". Cap the summary at three items with "and N more", each a jump to its cell.

### M7. A tempo change before the first section edit remakes the whole song (Tempo/Length)
The form is drawn from length, tempo and meter and pinned only "at the first edit below the song". A user who opens
the editor and first changes the tempo (or whose only edit is a song-wide part roll, if that is song-level) gets a
new form and new sections, against the plan's own "Tempo, key, mode, instrument: the notes and the form stay".
**Fix.** Pin the form at the first edit of any kind made in the editor, or when the editor opens.

### M8. After a length change, a kept edit can land on another section (Tempo/Length)
Sections are named by id under the pinned form; ids of a conventional form are numbered by first appearance. If a
length change makes a new form with a pre-chorus first, id 2 is no longer the Chorus, and "Chorus drums: take 3" is
"applied again because its target came back" to the pre-chorus, silently. Also, with the form pinned, the length chip
says 3:00 while a slower tempo makes the song 4:10.
**Fix.** Store an edit's address with its role and ordinal; apply it only where both match, otherwise orphan it (and
offer "apply to the new Chorus" when one role matches). The confirmation before a form change lists the edits by
name, with Cancel as default. With the form pinned, show the length as the song's actual length, derived, and treat a
length change as the form change it is.

### M9. The song ends and autoplay leaves the editor (every task)
Today a rolled song that ends leads to the next random song when autoplay is on (facts-page §4). In the editor this
replaces the song being edited (and with B1 drags the edits along).
**Fix.** In the editor, at the end: stop, or loop the selection/song; autoplay is suspended while editing.

### M10. On a phone, the dice's target moves under the thumb, and there is no way back (Phone)
The phone shows "the chords of the section played and the parts as a list with dice, pin, mute and solo". If the list
follows the playhead, a tap as the verse turns into the chorus rolls the chorus. There are no take steppers, no change
list and no undo listed, so a bad roll cannot be taken back. What "pin" on a part row keeps is not said.
**Fix.** Tap a block in the section lane to select it (the list shows that section, with its name over it; "follows
the song" only as an explicit mode); give each row back/forward takes, and an Undo in the transport bar; drop pin on
phones or say what it keeps.

### M11. A producer cannot take out the chorus bass (Producer)
The plan leaves note editing to "the MIDI in a DAW", yet gives no way to take part of the song there: the `.mid` is
the whole song, and solo/mute are not in it. The notes are already parsed on the page for the cells.
**Fix.** "Download selection as .mid" from the selected cell, row, section or appearance range, written on the page
from the parsed notes with the tempo map, tracks named by part; drag a cell out as a file where the browser allows.
Small, and the most natural bridge to "Left out: editing single notes".

### M12. Phase 2 gives the hobbyist dice only (Bigger, Pad)
Two of the three hobbyist tasks need given values (a section's energy, which parts play), which wait for phase 3, and
phase 3 waits behind takes. Rolling until the pad happens to drop out of the verse is the only path in phase 2.
**Fix.** Bring "which parts play" and the section's energy into phase 2 (they are single decisions with obvious
widgets), or say in the phase table that phase 2 alone does not serve these tasks.

### M13. Every edit floods "So far" (Melody)
"An edited song is its own song; it has a place in So far." Twenty rolls are twenty new songs in a 50-entry list,
pushing out the songs the listener actually heard.
**Fix.** One entry per seed while editing, updated in place, showing "edited (N)"; its undo history is not the list.

### M14. An old link with a renamed or removed decision fails outright (Share)
Edits are checked "SongOverrides.Check's way: an unknown decision or a value out of range fails". After an update
that renames a decision or narrows its range, the friend's link answers 400 and plays nothing.
**Fix.** Fail only on requests of the current version; for a link of another version, orphan what does not read
(clamp or orphan an out-of-range value) and play the rest, with the orphans listed.

### M15. While the remake is on its way, the old music sounds like the new take (Melody, Drums)
The plan estimates 0.1-0.3 s to make and about 0.5 s to sound; the dev server's make p90 is 1.3 s and max 2.5 s
(facts-engine §7), with the queue's waits on top. "The song keeps playing until the remake lands" means the user
judges the old drums as the new take, then hears a swap mid-phrase.
**Fix.** A clear pending state on the transport and the target ("Take 4 coming…"), and swap at the next bar line (or
the next phrase when the target is under the playhead); measure the swap on the deployed server, not the CLI.

## Minors

1. **The map is too narrow for a whole song (First, visualisation).** A 3-minute song of some 90 bars in about 700 px
   (1040 minus the inspector) is about 8 px a bar: a 2-bar intro is 16 px, `V1` and chord names do not fit, a note
   glyph in a cell is noise. Fix: fit-to-width by default with horizontal zoom and scroll (Ctrl+wheel, pinch); below a
   width per bar, cells show a density strip and the phrase letters, not notes; the chord lane shows names only when a
   chord has room, otherwise on hover. Say whether the editor breaks out of the page's 1000 px layout.
2. **Too tall for a laptop (First).** Song bar + three lanes + nine rows + detail view + change list exceed ~760 px;
   the detail view and its playhead fall below the fold. Fix: the detail view opens in the place of the lanes it
   zooms (or a resizable split), the change list folds into a count in the toolbar.
3. **Two colour systems, and hues alone (accessibility).** Sections are coloured by section and parts by nine hues 40°
   apart; melody (0°), bass (80°) and pad (120°) are close for red-green colour blindness, and a section's identity
   rests on its colour where its label is cut. Fix: section identity by letter and label first (colour a tint only);
   part hue only in notes, rows always labelled; diff and selection by line style (solid, dashed, hatched), never by
   colour.
4. **Keyboard and screen readers (accessibility).** The plan gives Enter, Esc, arrows and R, but not: an ARIA grid with
   a roving tabindex over ~150 cells; a text name per canvas cell ("Bass, Chorus 1: plays, 8 bars, A A B A"); an
   `aria-live` line for "Take 3 arrived; also changed …"; what Esc does at the song level (leave the editor?); R
   swallowed in text inputs. Fix: specify these, and test one in the page tests.
5. **Words.** "Pin" is a programmer's word for "keep this"; say **Keep**. Take 0 is **Original**. "Orphaned" → "Not
   applied: its section is gone". "Bridge 2" (a section by ordinal) and "C2" (the second chorus played) collide; use
   one scheme: sections by role (or a letter in a free form, whose sections all have the role Free, an unsolved
   label), appearances by number, "Chorus, 2nd time".
6. **First open has no empty state (First).** What is selected, what the inspector shows, and how one learns R/Enter/Esc
   are not said. Fix: open with the song selected, its inspector listing the song's values; a one-line hint ("Click a
   section or a part; the dice makes a new take"); the detail view and change list hidden until used.
7. **The form becomes "set by you" by itself (First).** After the first section edit the form chip turns given
   without the user touching it. Fix: label it "kept while you edit sections", with its revert explaining what it
   would orphan.
8. **No sign of how far a decision reaches (Bigger, First).** Experimental, a facet, the genre or the energy re-lean
   every later draw; a user expecting a nudge gets a different song. Fix: each inspector row says its reach ("changes
   this section's parts", "changes the whole song").
9. **"Bigger" is not "the same, louder" (Bigger).** A given section energy re-leans the section's draws, so the chorus
   comes back with other patterns. Fix: say so in its description; point to the part volumes for "louder only".
10. **A failed remake leaves the inspector lying (every task).** "The inspector changes at once"; on 429/503 after
    retries or a 400, the song did not change. Fix: the edit row shows "not made: busy, retrying / failed", with
    retry; the inspector reverts on failure.
11. **A given value that a rule overrides (Pad).** Leaving the pad and chords out of a verse may meet the arrangement's
    "keeps harmony" rule. Say whether given wins or the rule, and if the rule, show "kept in: the verse needs a
    harmony part".
12. **Fills at a boundary (Drums).** Rolling the verse drums may change the fill into the chorus or its first crash;
    the user who wanted the chorus drums kept sees the chorus outlined. Fix: attribute a fill to the section it plays
    in and say "fill into the chorus changed" as its own diff item.
13. **The friend's first sight (Share).** Opening a link with edits, the friend should see "Edited song: 6 changes" with
    "Hear the original" and "Open the editor"; the plan only says the page may warn.
14. **A cell selects, the ruler seeks, the section lane is unsaid (First).** Say what a click on a section block does;
    let double-click (or a play button on the selection) play from it.
15. **Undo across songs and modes.** Whether undo survives leaving the editor, switching songs in "So far" and coming
    back is unsaid. Fix: an undo history per song entry, kept for the session.
16. **Skipped takes in the stepper.** "Quick presses send only the last roll": takes 1 and 2 were never heard but are
    stepped through. Fix: step through heard takes only, or mark the unheard.
17. **"Every chorus" by default surprises from a C2 cell (Drums).** The user selects the second chorus and rolls its
    drums; all three choruses change. The outline of every appearance helps; the dice's tooltip should say "New drums
    for every chorus", and "this chorus" rows should be visibly the only per-appearance ones.

## Nitpicks

1. Question 7: **New take** with a dice icon, matching "take" in the stepper; "Roll" for the keyboard hint only.
2. The song's own value struck through under a given one reads as "wrong"; "Song's choice: 120 bpm" in muted text is
   gentler.
3. Breadcrumb "Bar 5 (A)" → "Bar 5, pattern A".
4. "Experimental" on the chip and "Plainest / Middling / Experimental" in the genre editor agree; keep it so in the
   inspector's option lists.

## What works well

- **A song is a seed and its edits.** No note patching keeps every edit honest to the engine, and makes undo, links and
  "go back to take 3" cheap and exact (within a version).
- **"Set by you / chosen by the song"** is the clearest given/drawn wording; the bold-with-revert row (Unity's prefab
  overrides) is a proven pattern, and it continues the genre editor's Override tiles users already know.
- **Takes instead of seeds**: a counter with back and forward is the right mental model for "another one".
- **Keeping the music playing** through a remake and resuming at the same bar, not the same fraction, is what makes the
  editor a listening tool; the 16 cached answers make undo instant and would make A/B free.
- **Orphans kept, not dropped**, and a form change that asks first with the edits it would orphan.
- **Selection as zoom** with breadcrumbs, and selecting an appearance outlining every appearance of its section,
  teaches "every chorus" by showing it.
- **Phone as a viewer with part dice** is a sensible scope; the phase order delivers something useful at phase 1
  (the map) before any editing.
- **Completeness from the engine's lists**: the user never meets a device the editor forgot.
