# c4: the user lens (plan v4 + interaction.md)

Read: `plan.md` v4, `interaction.md`, `01-facts-page.md`, README's song description, and the client where today's
behaviour mattered (`app.js` part names, `song-settings.js` `applyReport`, `index.html` transport, `app.css` layout).
Each finding names the task where it shows, what the user meets, and a fix.

Counts: **1 blocker, 7 major, 16 minor, 9 nitpick.**

## Blocker

### B1. A song value changed with section edits: the plan keeps the form, the binding annex re-lays it

*Task: the hobbyist with takes in the chorus and bridge sets the tempo (or length, or experimental).*

- `plan.md` 3: "**Form kept by default.** While section edits exist, a song value that would re-lay the form keeps
  it ... with **Let the form change**."
- `interaction.md` F5, written for the older model, does the opposite: the form changes, the two takes go to Not
  applied, the cells lose their badges, and a pinned offer reads "[Keep the old form] [Fine]". The 2b try-out ("Set a
  length, then a tempo; keep the old form") is built on F5.
- `interaction.md` says it is binding and that "where it changes the plan, the plan follows it". Taken at its word,
  the annex restores what plan v4 replaced. The try-out cannot be done as written under the plan's default, since
  there is nothing to keep.

Neither document says the following about the default:
- **When the form-kept edit appears.** It might be written at the song-value change, in the same undoable change, or
  at the first section edit.
- **What the user is told.** With "Length 3:00" set, the song now runs 3:24. The only sign is the chip's
  "3:24 · form kept". No message says the length was not honoured, or why.
- **What the length control does.** While the form is kept it is inert ("The form is kept, so the length follows
  it"). A user drags Length to 4:00 and hears no change.
- **Whether it stays.** Nothing says whether form kept stays after the last section edit is removed. If it stays,
  removing every edit leaves a song that is not the song.
- **Whether the panels count.** Nothing says whether a Composition-panel change (for every song) also keeps the form,
  or silently orphans the takes.

**Fix.** Rewrite F5 and the 2b try-out for the default:
1. The song-value change and the form-kept edit are one undoable change.
2. The message reads: "Tempo 140. Your edits keep the form, so the song runs 3:24, not 3:00. [Let the form change]
   [Undo]".
3. Let the form change: the takes go to Not applied, the set values are re-applied by role, and they are counted in
   the message.
4. Form kept is removed with the last section edit, in the same change.
5. The length chip and slider show "kept by the form" and are disabled while it holds.
6. Say whether panel changes take the same path. They should, since the plan's rule speaks of "a song value".
7. Keep "Keep the old form" only as the way back after Let the form change, or drop it and rely on Undo.

## Major

### M1. The phases in `plan.md` and `interaction.md` §10 disagree, and plan 2a has no home for Back

*Task: the owner's 2a try-out; a first-time user at 2a.*

- The §10 prose says plan 2a is the table's 2a without the badges, top-edge bars, Hear unedited, messages, the
  bar-pattern take and the 760-1039 sheet. The table's 2a row still lists all of them.
- The 2a row's try-out still includes "Roll bar 5's bass pattern", which the prose moves to 2b.
- The 2a row keeps the M13 either/or that the prose calls settled.
- The heading says "numbered as in plan.md v4", but the table's 2b is the plan's 2c. The plan puts the phones list in
  2c, and §7 puts it in 2b.
- **In the plan's 2a without messages:**
  - "Back" has no place: it lives in the message line ("Left your edited song ... [Back]").
  - "1 edit not applied: see Changes" is a message too.
  - "Reroll the verse's drums *only*" cannot be checked: without the top-edge bar or "n other cells changed", the user
    cannot tell what else moved.
  - With no badges, the only sign that a cell is edited is the Changes tab. The user rolls and sees nothing on the
    map but the stepper.

**Fix.**
1. Renumber §10 to the plan's phases, with one row per phase and its try-out.
2. Move the message line, at least for Back, not-applied and "n other cells changed", and the solid `⚄n` badge into
   2a.
3. Leave Hear unedited, the top-edge bar, the bar-pattern take and the sheet in 2b.

### M2. "Chords" and "Drums" each name two things in the scope menu

*Task: the hobbyist rolls the chorus's chords.*

- The menu lists "Everything, Chords, Drums, Who plays, then each part" (§2).
- The parts' names on the page are `Chords` and `Drums` (`PART_NAMES`, `app.js:1896`). So the menu at a section shows
  "Chords" twice: the progression (the Harmony concern) and the comping part.
- It also shows "Drums" twice: the Drums concern with fills, and the drum part.
- The two do different things with different seeds, under one word. That breaks "one name per control", and the user
  cannot predict which one re-rolls the progression.
- A third "Chords" is the Composition facet.

**Fix.** Name the concerns for what they roll, for example "The chords (progression)" or "Harmony" against the part
"Chords". Alternatively, drop the concern entries where a part entry does the same, which may be so for Drums. Then
check the menu, the messages and Changes rows for each word.

### M3. "Keep the original" on the melody gives "Original, kept" while its notes change

*Task: "roll the chorus, keep its melody" (F2, the 2b try-out).*

- After K, the badge is `=` and the row says "Original, kept". The melody plays other pitches, because it follows the
  new chords.
- The user asked to keep the melody and hears a different tune under a sign saying it was kept.
- The fix needs a second control, Keep the chords too. It has no key, so a keyboard user's K stops halfway, and it is
  offered only in the inspector, not in the message or on the phone list.
- The badge channel (`=` meaning kept original) is wrong for this case.

**Fix.** Either of these:
- On a melody (or any line over the chords) under a take that reaches the chords, K keeps the chords too by default,
  so the melody plays as heard. "Let its notes follow the new chords" is then the alternative.
- Keep today's behaviour, but give the state its own text and badge ("Rhythm kept, notes follow the chords"), and put
  [Keep the chords too] in the K message with a key (Shift+K).

### M4. Stepping back to "Original" leaves a keep that later blocks a broader take

*Task: the listener rolls the verse drums, steps back to Original, and later rolls the song's drums from the row
head.*

- "Original" in the stepper writes take 0 at the address. §1 makes that "Kept original `=`", and F2.6 says a keep
  "stays in `songEdits` even when nothing covers it".
- Weeks of edits later, the user rolls the Drums row: every section's drums change except the verse's. The cause is an
  `=` they never meant as a keep.
- Remove (F1.6) and Original look alike ("returns the verse drums to Original") but leave different states, a Changes
  row and a badge.
- A K left behind after its covering take is removed acts the same way.
- A keep that covers nothing is not sent, but it shows as `=`, a Changes row and a count in "Changes (n)".

**Fix.**
1. The stepper's "Original" at an address that nothing covers removes the edit (state Chosen by the song). Only K, or
   Original under a covering take, writes a keep.
2. When a covering take is removed, its keeps go in the same change, with Undo, or are listed as "Kept, covers
   nothing now".

### M5. "Reroll the verse's drums only" may not be possible

*Task: the 2a try-out, and F3.*

- F3 shows the chorus drums changing with a verse Drums take ("drum coverage"). The only remedies offered are "press R
  again until the chorus is untouched, or Undo". Keep the original is not offered, because nothing covers the chorus.
- If coverage reach is common, which the reach calibration has not yet measured, the owner's first editing try-out
  fails on its own wording. Rolling R in the hope of an untouched chorus is slot-machine behaviour, and each roll costs
  a remake.

**Fix.**
1. Measure the share of section Drums takes that reach another section before 2a. The reach calibration belongs in 2a,
   not after it.
2. If the share is common, either:
   - move drum coverage so that a section's drums take does not redraw it, for example by drawing it at song level
     before the sections; or
   - let K pin a reached cell.
3. Otherwise reword the try-out and F3, so that the message says why ("the song keeps every drum it uses heard
   somewhere").

### M6. Your own ✎ songs change silently after a deploy

*Task: the hobbyist reopens yesterday's edited song from "So far".*

- Links carry `v=` and get F7's notice. The "So far" ✎ entry is `seed:settings:genre:edits`, with no version.
- Takes redraw on "most weeks'" deploys (owner question 4). The user's own carefully rolled song plays differently,
  with its badges intact and no word of why.
- That is worse than for a shared link, since the user remembers it.

**Fix.**
1. Store the fingerprint in the ✎ entry.
2. On opening under another fingerprint, show F7's line ("Made on another build: takes may play differently"), with
   the not-applied count.
3. Consider marking such entries in the list.

### M7. Two homes for each song value, with different reach, and the panel shows the wrong value

*Task: "change the tempo" on an edited song. "Set a length" in the 2b try-out.*

- D1 makes a chip change this song's, while the Composition panel, open right below, changes every song (§6). The
  familiar control is the panel, and its Length and Tempo are where a user goes first.
- Using it silently changes every future song. It is "not a row In this song", and Hear unedited includes it.
- Once a chip value is set, the panel's slider does nothing audible, because this song's value wins.
- Today's `applyReport` (`song-settings.js:85-90`) fills every not-given setting with the reported value. The panel
  would then show the chip's 140 as the value "drawn" for the song, which is wrong on both counts.
- **Fix.** While the map is open on an edited song:
  - the panel rows that have a this-song value show it ("140 for this song · set in the map"), with the panel's
    control for every song beside it;
  - a panel change says in the message line "for every song, and this one";
  - `applyReport` never merges `songValues` into the panel's settings.
- Name the try-out's control ("Set the length chip").

## Minor

1. **Click to seek (1a) against click to select (2a).** 1a's cells seek on click. In 2a, a click selects (F1.1). If
   it also seeks, playback jumps on every selection, against §9's "never jumps to the target unasked".
   *Fix:* say that the overview and the section lane's time ruler seek, and that cells select (with Hear it to
   play).
2. **Several edits on one head or cell.**
   - A head can carry an Everything take, a Drums take, a Chords take 0 (from Keep the chords too) and, from 3a, a set
     energy. A cell can carry a take and a set "plays".
   - §1 gives one state per *address*, but a head or a cell holds several decisions. How their badges stack, and which
     wins the cell's accessible name, is unsaid.
   - Which cells a *concern* take marks hollow is also unsaid: a Chords take at the chorus covers the Chords part
     cell, but does it cover the melody, which only follows it?
   - *Fix:* one badge per kind in a fixed order, at most two shown plus "+n". Also add a table of which cells each
     concern marks as covered.
3. **"Leave the pad out of the verse" has no named control** (3a try-out).
   - §4 names "Leave out of this song" at a row head only. The Values rows of a cell are not listed, and the words
     table has no word for leaving a part out of a section.
   - *Fix:* "Plays in every verse: on/off" on the cell's Values, with its word in §2.
4. **Energy "here" against "every chorus".**
   - The row reads "Energy +1 → 7 here", but the selection is every chorus, and energy may differ per appearance.
   - The plan says the offset is from *the song's* value, while the row reads like an offset from the section's
     drawn value.
   - *Fix:* show each appearance's value ("7, 8, 8") and say what + adds to.
5. **Keyboard in the bar strip.**
   - R, [ ], K and Delete are "handled on the grid only", and the bar strip is a separate stop. Rolling a bar's
     pattern by keyboard (a 2a/2b try-out) is unspecified.
   - Mac keyboards have no Delete key (Backspace is labelled "delete").
   - `[ ]` need AltGr on German and other layouts.
   - *Fix:* the strip takes the same keys, Backspace aliases Delete, and the keys match on `event.code` or have
     alternatives (`,` `.`).
6. **Selected and just changed.**
   - The cell you just rolled is both outlined (accent, 2 px, all edges) and marked by the top-edge bar. The bar
     disappears into the outline, so the channel fails exactly where it matters most.
   - *Fix:* draw the top-edge bar inside the outline, in another weight or pattern.
7. **Phones.**
   - The parts list has no K, no scope menu and no Keep the chords too, so F2 cannot be done on a phone. That is fine
     if said; say it.
   - At 360 px, a row of name + state text ("From the chorus's take 1") + ‹ ⚄ › + mute + solo at 44 px targets does
     not fit on one line.
   - Before the list lands, a phone opening an edited link gets F7's "[Map & edit]", which points at a hidden map.
   - *Fix:* two-line rows; K in a row's overflow; the F7 line on phones without the button before the list.
8. **Layout.**
   - "Below the song panel at the window's width" breaks out of `main` (760 px). Today the "So far" column `.side` is
     absolutely positioned beside `main`, as tall as `main` (`app.css:508-514`), so it would overlap the map or be
     pushed. The messages point to "So far ✎", so it must stay findable.
   - Scrolling the map's top to the viewport's top hides Share, Download and the seek bar. F6 starts with "Press
     Share".
   - *Fix:* say where "So far" goes while the map is open, and add Share to the map's header or the Changes tab.
9. **What is selected on open.**
   - The initial selection is unspecified.
   - R at the corner is undefined. The plan lists a "Song" concern, which the menu lacks.
   - "How this works" shows only at the corner, so a first-time user who lands on a cell never sees it.
   - *Fix:* open with the corner selected and its help shown. At the corner, R is disabled with the title "Generate
     Next makes another song".
10. **Hear unedited, and what the map shows.** The badges might sit over the unedited notes, or the map might show the
    unedited view, and the spec does not say which. *Fix:* show the unedited view greyed, with a banner "Unedited · U to
    return".
11. **Undo of a panel change.**
    - Snapshots hold `madeWith`, but the panel change also wrote the settings for every song. Undo restores the song
      and leaves the panel showing the new value.
    - *Fix:* undo restores the every-song setting too, or the change is not undoable from the map and says so.
12. **Save a copy.**
    - Two ✎ entries of a seed both read "seed ✎", with the hash only in the title.
    - Nothing says which entry later edits and the undo stack belong to.
    - *Fix:* number copies ("seed ✎2"), and say that the current entry stays the one being edited.
13. **The stepper's details.**
    - F1.6 says "Undo steps back through 4, 1, 3". The two [ presses were two changes, so it is 4, 1, 2, 3.
    - Rapid [ ] during a remake has no queue rule, unlike R.
    - "Highest taken + 1" after Remove might replay a rejected take 1. *Fix:* keep the counter per address for the tab.
14. **A bar pattern is named by a bar but changes its letter.** "Bar 5's pattern" changes every bar of letter B in every
    verse. *Fix:* name it "Bass pattern B in every verse (bars 5, 7)", and outline every bar of the letter.
15. **Rolling a part across the song under a section take.** The chorus's Everything take wins over the bass row's take,
    so the chorus bass does not change, and nothing says why. *Fix:* the message adds "the bass in every chorus follows
    the chorus's take 1".
16. **760-1039 px before the sheet.** In 1b and the plan's 2a the inspector (This, Changes) has no place at those
    widths. *Fix:* hide the inspector's content behind a full-width panel under the map until the sheet lands, or hide
    Map & edit there as below 760.

## Nitpick

1. The map's header has Play and Stop, while Space in the grid is Play/Pause. Use the transport's names.
2. A selection is named two ways: §2 "Pad in every verse (the 2nd of 3 here)" against §4 "Drums in every chorus (3
   times)".
3. The interaction.md header says "for plan v3 and its successor".
4. While the map is open, the song never advances, even an unedited 1a song. Say so beside the autoplay toggle.
5. Loop at a row head or the corner, and which appearance of "every chorus" loops, are unsaid. Use the focused one.
6. The phone rows' solo is a control, and maybe a channel, that is not in §3.
7. Delete with several own edits at the selection (a take and a set value) is unsaid.
8. "Kept as set": + then − leaves "set by you" at the drawn value. The row says so, which is enough.
9. Part export pressed before the refreshed download bytes land: wait or disable, and say which.

## What works well

- **Leaving never blocks.** The "Left your edited song ... [Back]" line, with the undo stack kept per entry for the
  tab, settles the old fear of losing work by pressing Next.
- **The states table.** It gives one row text per state, with "the song chose 6" beside every set value. A user can
  always tell what they did from what the song did.
- **Remakes.** The hatch with the old song playing on, the resume at the same appearance and bar, and focus kept by
  address make rolling feel immediate and non-destructive.
- **Not applied.** It is never silent: reasons, Remove, "From the link, not used", and the orphans kept so they can
  come back.
- **Share is honest.** It offers a link that lasts until the songs change, or a file that lasts for good.
- **The words table and its banned list,** and badges that differ in shape: colour never carries meaning alone.
- **Changes in place order,** with Remove on every row. "Remove only the bridge's chords after two other edits" (3b) is
  one click.
- **Try-outs per phase,** answered in `ROADMAP.md` before the next phase. Most of the findings above would surface
  there; fixing them in the spec first saves a phase.
