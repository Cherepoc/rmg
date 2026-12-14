# c3: the user's critique of plan v3

Lens: the user. Each task in the brief was walked step by step through `plan.md` v3, the M7 wireframe in
`r3-page.md`, and the page as it is today at `fe19afbe` (`P/` = `Rmg.WebApi/Client/`). Nothing was run. Each finding
gives its grade, the task where it shows, what goes wrong and a proposed fix.

Count: **1 blocker, 14 major, 20 minor, 5 nitpick.**

## Blocker

### B1. "Original" is shown on a cell that is not playing its original, and "keep" has no control

**Task.** A hobbyist rolls the whole chorus but wants to keep its melody. Also: rolling the song's drums while keeping
the chorus's.

**Walk.**
1. They select the chorus column head and press the broadest die (an All take for the chorus). Every chorus changes,
   the melody included.
2. They select Melody × Chorus. The plan's model says "keep" is that cell's take 0 under the chorus's take
   (model 1, "Which take wins"). The cell has never been rolled, though. Its stepper's heard list is {Original}, and
   its row reads "Original, chosen by the song".
3. So there is nothing to press. ‹ and › have nowhere to go, and the die would roll a new melody. The plan has no
   "Keep" button ("No lock as a third kind"), and it never says how a take 0 is made on a cell already labelled
   Original.
4. The label is also false. The cell plays the chorus take's melody, not the song's.

The same happens to the chorus drums under a song-level drums roll, which is the plan's own second example. A
take 0 made *before* the broad roll is dropped as "uncovered" (API, canonical), so the user cannot keep it first and
roll second either. One of the plan's two headline examples has no path through the UI, and the state it shows is
wrong.

**Fix.**
- A cell under a broader take shows that take as its state: "From the chorus's take 2", with the badge in a
  hollow form (`⚄2` outlined) on the cell.
- Its row offers one explicit action, **"Keep the original"**, which writes the take 0. Once kept, the row reads
  "Original, kept" with its own badge and change-list row ("Melody in every chorus: kept as the song had it").
- The stepper's list for a covered cell is {From the chorus (take 2), Original, its own takes heard}.
- Optionally allow "Keep" before the broad roll: the take 0 is held in `songEdits` but left out of the request until
  something covers it, so the order of the two clicks does not matter.

## Major

### M1. ◀◀ and ▶▶ in the map's header leave the edited song

**Task.** Any task. The listener is on take 5 and wants to skip ahead in the song.

The header moves the page's `.row.transport` in whole (`P/index.html:61-85`). Its outer buttons are **Previous
song** and **Next song** (`P/app.js:1513-1526`), drawn ◀◀ ▶▶ in the wireframe. In an editor, those glyphs read as
rewind and fast-forward. Pressing ▶▶ makes a new song, or plays the next "So far" entry. That clears `songEdits` and
the undo stack with no confirmation. The lock screen's and headphones' next and previous (`createMediaControls`,
`P/app.js:1760-1775`), a "So far" click and "Generate Next" below the map do the same. "The song doesn't advance
while the map is open" covers autoplay only. The ✎ entry in "So far" brings back the edits but not Undo, and the user
does not know to look there.

**Fix.**
- While the map is open, the header shows play, stop and "previous section" / "next section" (seek by appearance),
  not Previous and Next song.
- Leaving an edited song from any path (Next, the media session, "So far", Generate) says in the status line "Left
  the edited song; it is in So far ✎. [Back]". [Back] replays it and restores its undo stack from memory for the
  life of the tab.

### M2. The song bar's chips edit every future song, inside an editor for this one

**Task.** The hobbyist changes tempo, then length, then experimental, to shape *this* song.

The plan makes the chips the page's settings, "kept to every song" (The page, Song bar; `r3-page` M2). In the map,
everything else the user touches belongs to this song. The tempo they set for this song is then the tempo of every
new song after it. They find out at the next Generate Next, or never if they don't read the "every song" tag. Two
further surprises follow:
- **"Hear unedited"** sets aside the edits but not the chips. After a tempo and a length change, the "unedited"
  song is still the new tempo and length, which is not "the song before I touched it".
- **The change list's "For every song" group** lists settings the user gave last week in the Composition panel as
  if they were changes to this song.

**Fix.**
- In the map, the chips set **this song's** values, as song-address set edits. "Kept as set" and exact values
  already cover them.
- Each chip has a secondary "Use for new songs too", which writes the setting.
- The Composition panel stays the "for every song" surface.
- "Hear unedited" then sets aside everything done in the map.

If the owner keeps chips as settings, at least: label the song bar "For every song" as a group, not per chip, and
make "Hear unedited" restore the settings the song was first made with.

### M3. "Keep the old form" after a length change: what the user hears and sees is not said

**Task.** Tempo, then length, then experimental, with section edits present.

1. **Tempo.** It "keeps the shape when there is no length target". The user cannot tell whether a length target
   exists: a drawn length is not a target, but nothing on the page says which. So the form may or may not re-lay, and
   nothing explains why one tempo change did and another didn't.
2. **Length 3:00.** The form re-lays and the new song plays. On a conventional form the edits are "re-applied" by
   role; on a free form they are orphaned and vanish from the map. "Keep the old form" is offered, but the plan
   doesn't say where (status line? change list? for how long?) or whether it is withdrawn by the next change.
3. **"Keep the old form."** It sets `Form` + `PlaysLean`, and "a length edit under it drops the lean and keeps the
   form". The chip still says 3:00. The song is now whatever length the old form at new passes gives, perhaps
   3:40. Nothing says which length wins or why the chip and the song disagree.
4. **Experimental.** Shape kept holds the form, so experimental's effect on the form is silently withheld. It is
   right by the model but invisible at the chip.

**Fix.**
- The offer is one status line plus a pinned row at the top of the change list until the next change: "The form
  changed with the length: 2 edits re-applied by role, 1 left out. [Keep the old form] [Fine]".
- Under Shape kept, the length chip shows the song's real length with "form kept" beside it, and the experimental
  and length chips get a small "form kept" mark.
- The tempo chip's help says "With a length set, a tempo change may re-lay the form".

### M4. A kept melody under rolled chords is sung again: "keep" does not keep what the user heard

**Task.** Roll the chorus, keep its melody.

With B1 fixed, the melody's take 0 holds its draws. But the chorus's All take rolls its harmony, and "the melody
keeps its draws and is sung again over them" (model 5). So the kept melody comes back with the same rhythm and
contour on other notes. The diff outlines the melody cell as changed. The user pressed "keep" and hears a different
tune, and the plan has no message for this.

**Fix.**
- The kept row says it: "Kept: its rhythm and shape. Its notes follow the new chords."
- The die menu offers "everything but harmony" as a cell-level choice (the All concern minus Harmony). Alternatively,
  make "keep the chorus's chords too" a one-click companion when a melody is kept under an All take.

### M5. Drum coverage moves the chorus's drums, and the user has no way to stop it

**Task.** Give the verse other drums but keep the chorus's.

1. The user rolls Drums × Verse. Coverage ("every drum is heard") moves a piece out of or into the chorus.
2. The chorus's drum cell is outlined with "a line naming the cause and Undo this edit".
3. The user's options: undo the verse roll, which is the thing they wanted, or roll again and hope.
4. A take 0 on the chorus drums would not help. The verse take doesn't cover it, so it is dropped, and coverage is
   not pinnable anyway.
5. The chorus cell still reads "Original, chosen by the song" (B1) while its kit has changed.

**Fix.**
- The reach line states the rule and the way out: "The chorus's drums changed: every drum the song has plays
  somewhere, and the verse let go of the ride. Roll the verse again, or undo."
- On a roll whose only reach is coverage, the next press of the same die tries the next take (cheap through the
  cache). Alternatively, offer "Roll until the chorus stays", capped at about 5 tries, shown as a busy state.
- The chorus cell's row says "Changed by the verse's drums (coverage)" in place of "Original".

### M6. A bar pattern's take under a roll of its part: the badge points at other bars, or at nothing

**Task.** Roll bar 5's pattern (the owner's 2a example), then roll the part.

The bar take is addressed (section, part, letter). After the part roll, the part's phrase scheme can change: AABA
can become ABAB, or lose letter C. So the take now acts on whichever bars carry that letter. The badge moves to other
bars, or the take orphans and vanishes from the map. The plan says only "The page says so": not when (before or
after the roll), where, or what happens to the bar's change-list row.

**Fix.**
- Before the part roll is sent, if the part has bar takes, its die's tooltip and the inspector say "Rolling the bass
  in every chorus replaces your take of bar 5's pattern".
- On the roll, drop those bar takes from `songEdits` explicitly. The summary says "Bar 5's pattern take 3 was
  replaced. Undo brings it back."
- Do not leave a letter-keyed take silently re-targeting new bars.

### M7. Cells are per appearance, edits are per section, and appearances differ anyway

**Task.** Leave the pad out of the verse. Make the chorus more energetic.

The grid draws a cell for every appearance. The plan names cells by appearance ("Drums in Chorus 2, take 3, plays",
Accessibility), while every edit reaches every chorus (model 5). Three problems follow:
- **The scope surprises the user.** A user who clicks the Chorus 2 cell and rolls expects that cell to change.
  Selecting a cell does not outline its other appearances; only a section selection does.
- **The plan contradicts itself.** `r3-page` M8's name is "Bass in every chorus…", but the plan's is "Drums in
  Chorus 2…".
- **Appearances vary on their own.** Rests and texture are redrawn per appearance (`ArrangementSeed` + appearance),
  so the pad may rest in verse 2 already, or a late entry may hold it back in verse 1. If the user sets "pad plays"
  in the verse, it can still be silent in one verse, and the edit looks like it failed. Nothing tells them why.

**Fix.**
- Selecting a cell outlines its cells in every appearance (as for sections), and the inspector's heading is "Pad
  in every verse".
- Use r3's name form throughout ("…in every chorus, the 2nd of 3 here").
- Where an appearance's own draw overrides a section value (texture rests, late entry), the cell shows it as a
  per-appearance note: "rests here: the verse thins out the 2nd time". This is the honest form of "This chorus only"
  being left out.

### M8. "Undo" means four things, and "undo only that" is not called that

**Task.** Set the bridge's chords to a named progression, then undo only that after making other changes.

The plan's words for going back:
- **Undo** walks snapshots of the whole song.
- **revert ↩** is on a change-list row.
- **"Undo this edit"** is on a reach line. Is that Undo, or the cause's revert?
- **"Let the song choose"** is on a setting.
- **"Undo brings it back"** in the take message means the global Undo.

A user who wants "only that" sees ↩ in a list that may be scrolled away (M14), and "Undo" everywhere else. If they
press Undo, they lose whatever came after the chords too. The Words table defines none of these.

**Fix.**
- **Undo / Redo:** the last change only, as in every app.
- **Remove:** a single edit, wherever it is offered: the change-list row, the reach line ("Remove the verse's drums
  take") and the inspector's revert. Remove is itself one undoable change.
- **Let the song choose:** settings only.
- Add all three to the Words table.
- The reach line names the edit it would remove.

### M9. "Download part" from a chorus cell gives the whole song's part

**Task.** A producer exports the bass of the chorus.

They select Bass × Chorus and press "Download part". The plan writes "the selected part's tracks" from the whole
song; a section range is phase 4. The selection is a chorus cell, so the file is not what was selected. The plan
also doesn't settle four details:
- whether the conductor track (tempo, meter) is included;
- whether the bass's double and riser channels are included;
- whether the mix (a changed instrument, heard through channel locks, not in the played bytes; facts-page §2) is
  included;
- where the button is.

**Fix.**
- Name the action by its content: "Bass, whole song (.mid)".
- Phase 4 adds "Bass in this chorus (.mid)", or better, bring the range cut into 1b: it is the same trimmed
  `writeMIDI` copy r3 M10 describes.
- State that the file holds the conductor track, the part's own channels only, and the mix as downloaded (use the
  refreshed download bytes, not the played ones).
- Place it in the inspector's part and cell rows.

### M10. Below 1040 px: no grid, and the list lacks the editor's undo-only-that, compare and changes

**Task.** A phone user opens a friend's edited link; a desktop user with the browser at half of a 1920 screen (960 px);
an iPad in landscape (1024 px).

Everything below 1040 px gets the phone list. That holds the sections lane, one section's chords and parts with dice,
steppers, mute, solo and Undo. It has:
- no change list, so no single revert and no orphans;
- no "Hear unedited";
- no reach lines;
- no "Keep the old form";
- no share popover state.

A friend opening "An edited song: 6 changes. [Open map]" on a phone cannot see what the six are. Half-screen desktops
and tablets, common for people working beside a DAW, lose the grid entirely. In phase 1a and 2a, before 2b's phone
layout, what the Map button does under 1040 px is not said.

**Fix.**
- The list gets "Hear unedited" and a "Changes (6)" sheet: the change list with Remove, orphans and "Keep the old
  form".
- Between 760 and 1039 px, show the grid with the inspector as a bottom sheet rather than the phone list.
- Until 2b, hide Map below 1040 px.

### M11. Keyboard: focus after a remake, the way to the inspector, and keys for the loop's actions

**Task.** A keyboard-only user rolls the melody five times and steps back to take 2.

- **Focus is lost on a rebuild.** After each remake the grid is rebuilt from the new view. If the form changed or
  the DOM was replaced, focus falls to `body`, and the user must Tab back from the top. The plan says nothing on
  focus across a remake.
- **The inspector is out of reach.** Only R is a shortcut. Stepping takes, Hear unedited, "Keep the original" and
  Remove are in the inspector. The plan gives no tab order (header, song bar, overview, grid, detail, inspector,
  change list) and no key into the inspector from a cell.
- **Hear unedited is not keyboard-safe.** r3 made it a held toggle (press A, release B). Holding a key is awkward
  and the plan's text is ambiguous.
- **The reach line's button is hard to reach.** "Undo this edit" sits in the status line, a live region at the top,
  far from the focus.

**Fix.**
- **Focus:** keep it on the same address after a remake (the same section and part), and otherwise on the nearest
  cell, with the announcement unchanged.
- **Grid keys:** `[` and `]` step the selection's takes, U holds Hear unedited as a toggle (press once, again to
  return; announced), I moves focus to the inspector's first row, and Esc from the inspector returns to the cell.
- **Tab order:** write it into the plan.
- **The reach line's action:** mirror it on the cell's inspector row.

### M12. Outlines carry five meanings

**Task.** Any roll, read by anyone, and especially a colour-blind user.

The lanes outline five things:
- the selection (╔═╗);
- the selected section's appearances;
- the diff's target, "strongly";
- the same section's other cells, "faintly" ("with it");
- cells that moved register, "dotted".

"Anything else" is outlined too, with a line. The target is usually the selection, so the strong diff outline and
the selection outline sit on the same cell. Faint versus strong is weight only, and transient versus persistent is
not said: do diff outlines fade, and when? "With it" and "register" are not words a listener knows.

**Fix.** Outline is selection only. The diff uses one other channel, a short-lived mark in the cell's top edge with a
pattern per class:
- solid: changed as asked;
- striped: changed by a coupling, named in the line;
- dots: same notes, played higher or lower.

The marks fade at the next change. The summary line names classes in words: "also changed: the bass in the bridge
(follows the chords); the pad moved octave". Drop "with it". The same section's cells that changed are simply
"changed", since the user rolled that section.

### M13. Phase 2a ships section edits without `madeOn`, so a chip change moves them silently

**Task.** On 2a: roll the chorus's bass, then change length.

`madeOn`, Shape kept and the role re-application are in 2b. On 2a, a section is addressed by id. A length change
re-lays the form, and the bass take lands on whatever section now has that id: a verse, or nothing. No notice is
given, because orphans by form are also 2b. The change list says "Bass, every chorus: take 2" while the verse's bass
changed.

**Fix.** Move `madeOn` and the "re-applied / orphaned" reporting into 2a. They are a field and a comparison.
Alternatively, in 2a, grey out the length, experimental and facet chips while section edits exist, with "Remove
your edits to change the form" as their help.

### M14. The inspector carries everything in 300 × ~500 px, and the change list sinks under it

**Task.** The hobbyist, by phase 3c.

A section selection's inspector holds a lot:
- breadcrumbs and the scope heading;
- the broad-to-narrow dice (whole, harmony, drums, arrangement, then each part: up to 13 dice rows);
- 13 section values;
- 20 devices;
- then the change list's two groups and "Keep a copy".

That is some 50 rows in a 300 px column of about 500 px. The change list, the only place to remove one edit, see
orphans and keep the shape, is always below the fold. Between 1040 and 1279 px it is inside a drawer that opens only
on selection.

**Fix.**
- Give the inspector two tabs, "This" and "Changes (n)". The tab's count updates on every change and the badge
  click opens it.
- Fold the dice into one die with a scope menu (Everything / Chords / Drums / Arrangement / a part), defaulting to
  the selection's own.
- Group the 20 devices under a folded "Devices (n on)".

## Minor

1. **Quick presses skip take numbers.** The listener presses the die four times fast and only take 4 is sent. The
   stepper then reads Original → Take 4, and the user wonders where takes 1-3 went. *Fix:* number takes by press
   but label by order heard ("Take 4 · 2nd heard"), or advance the number only when a take is heard.
2. **Rolling after stepping back is unspecified.** The listener is on take 2 (after 5) and presses the die. Is it take
   3 again or take 6? *Fix:* always the highest + 1, and say so in the die's tooltip.
3. **The heard list resets and hides takes.** After a tempo change, "Your take 3… now plays differently" resets the
   list to {Original, 3}. The takes 1, 2, 4 and 5 the listener was comparing disappear, though they can be heard
   again under the new tempo. *Fix:* keep the numbers and mark them "heard before the tempo changed".
4. **"Hear unedited" may miss the cache.** After 8 answers the unedited song is evicted, so every flip costs a round
   trip. That defeats the A/B purpose in a long session. *Fix:* pin the unedited answer (and the current one) outside
   the 8-entry LRU.
5. **"Hear unedited" while rolling is unspecified.** What happens when the user rolls while hearing the unedited song?
   *Fix:* any edit returns to the edited song first.
6. **No per-thing A/B.** The listener comparing take 5 with the original melody has "Hear unedited", which also drops
   every other edit, and the stepper, which is an undoable change each time. *Fix:* hold (or toggle) "Original" on a
   row: hear that thing's take 0 with everything else as is, served from the cache when heard before.
7. **The playhead jumps to the target.** Rolling chorus drums while listening in verse 1 jumps playback to the next
   chorus. That is unasked, not undoable, and unspecified while paused, while looping another section, or when no
   appearance is left. *Fix:* jump only while the selected section is looped or the user presses "Hear it", a
   per-roll button in the summary line. Otherwise resume at the same bar.
8. **The resume when the form changed.** "The same appearance, bar and beat" may not exist after a length change.
   *Fix:* state the fallback: the same role's nearest appearance, else the same fraction.
9. **Energy's display.** "Energy ●7 (song: 6)": is 7 the offset or the level? Is "song: 6" the song-wide energy or
   this section's drawn energy? Energy also varies per appearance. *Fix:* "Energy +1 → 7 here (the song chose 6)",
   or show the offset only and draw the effect on the energy lane.
10. **A set value and a take on one decision.** Bridge chords rolled (Harmony take 2), then set to "ii–V–I", then
    the set reverted: does take 2 come back? The badges would show `⚄2 ●` with no rule. *Fix:* say that a set value
    wins over a take on the same decision, and that removing the set value brings back the take. The inspector shows
    the take struck under the set value.
11. **Three ways to silence a part.** Mute (page only, not in the link or the files), the Parts panel's "plays" (for
    every song) and a section's "plays" (this song). The hobbyist who mutes the pad and shares hears it come back on
    the friend's side. *Fix:* the mute button's tooltip says "for listening only; not in the link or downloads". A
    part row's menu offers "Leave out of this song", which writes "plays off" in every section.
12. **The original song leaves "So far".** A remake replaces the entry with ✎, so the unedited song is gone from "So
    far" unless the user pressed "Keep a copy" first. *Fix:* the first edit of a song prepends its ✎ entry and leaves
    the original entry in place.
13. **"Keep a copy" is a hidden mode.** It "makes the next remake prepend". The user sees nothing until the next
    change. *Fix:* call it "Save as a new entry in So far" and act at once by duplicating the current entry.
14. **Ratings disappear silently.** On an edited song, like and dislike are disabled with no reason. A listener who
    finally likes take 5 cannot say so. *Fix:* the tooltip says "Ratings are for songs as RMG made them". Owner
    question 3 decides the rest.
15. **The version notice's direction.** "An earlier build" is wrong when a test-site link is opened on live, where
    live may be older. *Fix:* "another build".
16. **"Values set by its maker play as set" overclaims.** Set values can orphan across versions (a decision removed,
    a value out of range), and a link whose custom genre isn't kept on the other server (test versus live genre
    stores) opens "in no genre", where every take and value reads other pools. The page today already says "That
    link's genre is not kept here". *Fix:* the open line counts what was left out ("6 changes, 1 left out"), and the
    genre complaint and the edited notice share one line rather than overwrite each other.
17. **The friend sees edits they didn't make.** On a newer version, a link's orphans appear in the friend's change
    list with reasons. That is fine, but they look like the friend's own work. *Fix:* group them as "From the link,
    not used".
18. **Undo misses changes made while the map was closed.** Snapshots are pushed "while the map is open". A tempo
    changed in the Composition panel with the map closed is not in Undo when the map is reopened. *Fix:* push
    snapshots for every note-changing change of an edited song, map open or not.
19. **The first opening is not described.** The first-time user clicks "Map", and the plan doesn't say:
    - what is selected first;
    - what the detail view shows with no cell selected;
    - what the inspector shows at the song level: does it duplicate the chips?
    - whether the user learns that cells can be rolled.

    "Map" also doesn't say "edit". *Fix:* open with the song selected and the detail view on the part under the
    playhead. The inspector shows a three-line "How this works" (each value is chosen by the song or set by you; ⚄
    rolls another take; nothing leaves this song), dismissible and remembered. The button says "Map & edit" once 2a
    lands.
20. **The drawer hides the selection at 1040-1279 px.** The drawer opens "by selecting something" over the lanes'
    right edge, often over the cell just selected. *Fix:* scroll the lanes so the selection stays left of the drawer.

## Nitpick

1. **"Original" struck through.** The wireframe strikes "~~Original~~" under "Take 3". Original is not a value.
   Show "(was: Original)" or nothing.
2. **"Hear unedited" has two names.** The plan says "Hear unedited", and r3 says "Hear the unedited song" and
   announces "Unedited/Edited". Pick one.
3. **The name grows long.** With the 8-character edits hash, "Now playing" becomes
   `seed.identity~genreKey` plus the hash, about 40 characters in a field narrowed for Map on phones. *Fix:* show
   `seed ✎` and keep the full name in its title.
4. **The take number twice.** The inspector shows "Take 3 ‹ ⚄ › ⚄3" in one row. Drop the badge in the row.
5. **"Solo" is both a part and a button.** The solo part's row has a solo button. *Fix:* call the part "Soloist"
   on the page.

## Vocabulary: the Words table against the rest of the plan

The table has 5 rows. The plan and its wireframe use these user-facing words that are not in it, or are used two ways:
- **concern names:** "All", "Harmony", "Arrangement", "Part", "Song" (dice labels);
- **for going back:** undo, revert, "Undo this edit", "Let the song choose" (M8);
- **outlines:** "with it", "register" (M12);
- **the form:** "Shape kept" (the row) and "Keep the old form" (the offer);
- **set or given:** "given" (the Composition panel, "N given") and "set by you" (the map);
- **the dice:** "cell" in "the whole cell" (the dice order), where cell elsewhere means part × appearance;
- **appearances:** "appearance" is mapped to "every chorus / this chorus", but "this chorus" has no use, since
  "this chorus only" is left out, while the cell names use "Chorus 2" (M7);
- **solo:** "solo" (the button and the part).

*Fix:* extend the table:

| Instead of | The page says |
|---|---|
| All | everything |
| Arrangement | who plays |
| undo of one edit | Remove |
| Shape kept | the form kept |
| register | higher or lower |

Also adopt "set" on the Composition panel's heading ("N set"), and drop "with it".

## Phase 1a alone

Useful as a viewer. It shows where the chorus is, the chords and who plays, and seeking by section beats the
seek bar. But it moves the transport, hides the seek row and shows cells that do nothing on click except seek. The
1a map needs a one-line note that editing comes later, or no inspector column at all, so that the empty 300 px
column does not suggest controls that aren't there.

## What works well

- **Two kinds of edit, set and take, and nothing else.** Plus "chosen by the song / set by you": a model a listener
  can hold in their head.
- **Badges that differ in shape** (⚄n and ●) and live in accessible names. Colour-blind users can read the edit
  state.
- **The old song keeps playing while the new one is made,** with hatched targets and the swap at the same bar and
  beat. That is the right feel for 0.6-1.6 s.
- **The 8-answer cache** makes Undo, the stepper and "Hear unedited" instant in the common case.
- **"Your take 3 of the melody now plays differently. Undo brings it back."** It is honest after the fact, with no
  prediction that could be wrong.
- **The share popover** offers the file "for good" beside the link "until RMG's songs change". The words name a fact,
  not a warning.
- **Edits are the song's, never carried to the next seed,** and the ✎ entry plus the link survive a reload.
- **One transport and one live region,** moved rather than duplicated. Esc at the corner does not close the map.
- **The ARIA grid** with a roving tabindex, shortcuts scoped to focus, and full cell names.
- **Vertical slices,** each phase shippable. 2a is the owner's own example end to end.
- **Every request through one builder,** with a page test that the download and the MP3 equal the song heard. That
  closes a real "I exported something else" trap.
