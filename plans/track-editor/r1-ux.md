# Research round 1: interaction design and visualisation

Standpoint: how the editor looks and behaves. Read with `01-facts-engine.md` and `01-facts-page.md`; facts from those
are cited as (engine §n) and (page §n). Prior art is cited by number to the sources list in part B. What is guessed is
in part C, and what only the owner can decide is in part D.

---

## A. Recommendations

### A0. The ideas the rest hangs on

1. **The song is a seed plus a short list of edits, and the page shows that list.** An edit is "this choice, at this
   place, given as X" or "this draw, at this place, rolled for the nth time". The notes are never the document. This
   matches how the page already treats settings (given or drawn, page §2) and makes undo, history, sharing and diffs
   cheap. The engine researcher decides the mechanism. This document only assumes that each edit has an address and
   that a roll is a small number.
2. **Every value shows where it comes from.** It is drawn (by the song), given (by you), or inherited (from the song,
   the genre, or the section above). The styling is the same at every level, taken from Unity's prefab overrides
   (bold value and a coloured bar at its left, [U1]) and from the devtools cascade (the inherited value shown struck
   through under the one that wins, [D1]). The page already has a weaker form of this: dashed tiles that are not
   overridden, and "All drawn / N given" summaries (page §5, §10).
3. **A returning section is one object with several appearances.** In the engine it is the same section
   (`generateSection` is cached by id, and each appearance is `Appear`, engine §5), so the UI says the same. An edit
   to a section applies to every appearance by default. "This time only" is an explicit, visible scope, and it is
   offered only for what really varies per appearance (texture, rests, energy, solo, key lift). This is FL Studio's
   default, where pattern clips are shared until made unique ([F1]), and Unity's prefab and instance split ([U1]).
   Ableton's lack of linked clips has been a top complaint for 15+ years ([A3]).
4. **Rolling is cheap, reversible and stepwise.** Each roll target has a roll counter: dice to go forward, arrows to
   step back through earlier rolls, and a lock. Coolors' spacebar-and-lock ([C1]), Band-in-a-Box's partial regenerate
   with up to 40 distinct variations ([B1]), Hookpad Aria's "browse suggestions indefinitely, then accept" ([H2]) and
   Logic's Regenerate ([L2]) are all versions of this. RMG can do better than all of them, because a roll is a number:
   going back to roll 3 rebuilds it exactly, so nothing needs to be cached.
5. **The audio is the preview.** The editor is not modal, and the song keeps playing while you edit. The genre editor
   today is modal and previews a chart rather than sound (page §5); the track editor should not follow it in that.

### A1. Information architecture

**Views, one screen (desktop ≥ 1040 px):**

| Zone | What | Data needed (new unless noted) |
|---|---|---|
| **Song bar** (top) | Chips for genre, form, key, tempo, meter, mood (darkness and intensity), unconventionality, length, each in the drawn or given style. One "Roll song" dice and a lock per chip | `SongReport` (exists, page §6) |
| **Section lane** | Blocks per appearance, width proportional to bars, labelled by role and number (`V1 C1 V2 C2 B C3`) and coloured by section id, so that the same section has the same colour. An edit badge (count of given values) | sections with bars (`SongDescription` has them, admin only, engine §6) |
| **Energy curve** | A thin line under the section lane, energy per appearance | `AppearanceEnergy` trace (engine §6) |
| **Chord lane** | Chord symbols per change, with a toggle between numerals and names | chords: the MIDI markers (exist, page §3); numerals: `SongDescription` |
| **Part lanes** | One row per pitched part present, plus Drums (expandable into its groups). Each cell (part × appearance) is a mini-glyph of its notes in the part's hue (page §10 hues). An empty cell means the part rests. Mute and solo are in the row header | per-track notes per bar: parse the MIDI on the page (page "Not verified": spessasynth `BasicMIDI`) or have the server send them |
| **Detail editor** | Opens under the lanes for the selected cell: a piano roll (pitched) or a drum grid (drums), a bar ruler with phrase letters (`A A B A`), and chords above it | bar-pattern letters (`PhraseScheme`, engine §5) |
| **Inspector** (right, 300 px) | What the selection is, its choices grouped by the layer that draws them, and its roll and lock | decisions per section, part and appearance with drawn or given, options, and weights (new API) |
| **Changes** (folding, under the inspector) | The edit list: each edit is a row with a jump link and a revert button; Undo and Redo | client-side |

**Zoom is semantic, not only geometric.** There are four levels, each a selection, shown as breadcrumbs:
`Song › Chorus (3×) › Bass › Bar 5 (A)`.

| Level | Click target | Inspector shows | Lanes show |
|---|---|---|---|
| Song | the song bar, or empty space | song choices (the facets, the parts in or out, the form) | everything |
| Section | a section block | that section's choices for all its appearances, plus a "this appearance" tab | the section's appearances outlined |
| Part in section | a cell | that part's choices in this section (rhythm, figure, arpeggio, instrument, articulation, register) | the detail editor opens on it |
| Bar or bar pattern | a bar in the detail editor | the bar pattern (letter) and every bar that shares it | the bars with the same letter highlighted |
| (Note) | a note | read-only at first: pitch, time, velocity, and where it came from | see D-questions |

Enter or double-click goes down a level. Esc goes up. The arrow keys move along the same level (the next section, the
next part). Geometric zoom (Ctrl+wheel, pinch) only widens bars.

**The returning chorus.** Selecting `C2` outlines `C1`, `C2` and `C3` with a chain mark, the same as hovering any
appearance does. The inspector heads its choices with a scope switch:

```
 Chorus  — plays 3 times (C1 C2 C3)
 [ All 3 choruses ]  [ This one: C2 ]          <- segmented control, "All" default
```

Under "All", only section-level decisions are listed. Under "This one", only the per-appearance ones are listed
(texture and rests, energy step, solo, late entries, key lift, reharmonisation). They are labelled "varies each time"
and show the value for each appearance in a small row (`C1 full · C2 sparse · C3 full+lift`). This mirrors the
engine (section made once, appearances drawn) and so gives no false promise: the UI never offers "give C2 its own
chords" unless the engine gains a "make unique" (a section copied under a new id). That would be the FL Studio "make
unique" gesture ([F1]) and is a D-question.

The same rule applies one level down: **bars that share a phrase letter are one bar pattern.** Editing bar 5 (A) edits
bars 1, 2 and 5 of that section in every appearance. The ruler shows the letters, so this is never a surprise.

### A2. Wireframe: main layout (desktop)

```
+------------------------------------------------------------------------------------------------------+
| RMG  [> Play] 1:12 / 3:04   Song 7fQ2a  [Undo][Redo]   [Roll song]  [Changes (4)]  [Share]           |
+------------------------------------------------------------------------------------------------------+
| Genre: Surf (given)  Form: V C V C B C (drawn)  Key: E minor  120 bpm  4/4  Mood: dark/driving       |
|  Unconventionality 0.31 (drawn)   Length 3:04                         each chip: value [roll] [lock] |
+--------------------------------------------------------------------------+---------------------------+
|        |Intro| V1      | C1      | V2      | C2      |  B    | C3      |Out| INSPECTOR                 |
| ruler  |0    |4        |12       |20       |28       |36     |42       |50 |                           |
|                    ^ playhead (line through every lane)                   | (see A4)                  |
| energy |  .  | __/     | ‾‾‾‾\   | __/     | ‾‾‾‾\   | _/    | ‾‾‾‾‾‾  |\  |                           |
| chords |Em   |Em C G D |C G D Em |Em C G D |C G D Em |Am B7  |C G D Em |Em |                           |
|--------+-----+---------+=========+---------+=========+-------+=========+---|                           |
| Melody |     | ..:.:.. |:..:.:.:.|..:.:..  |:..:.:.:.|       |:..:.:.:.|   |                           |
| Chords |  .. | . . . . |.:.:.:.:.| . . . . |.:.:.:.:.|. . .  |.:.:.:.:.|.  |                           |
| Bass   |     | _ _ _ _ |_-_-_-_-_| _ _ _ _ |_-_-_-_-_|_ _ _  |_-_-_-_-_|_  |                           |
| Riff   |     |         |#[sel]###|         |########|        |########|   |                           |
| Drums >|  x  | x x x x |xxxxxxxxx| x x x x |xxxxxxxxx| x x   |xxxxxxxxx|x  |                           |
|  M S   |     |         |         |         |         |       |         |   |                           |
+--------------------------------------------------------------------------+                           |
| DETAIL: Riff in Chorus (C1, C2, C3)   bars: A  A  B  A   [piano roll | drum grid]  [loop C2]        |
|  E5 |   ##    ##   |   ##    ##   |  ####  ##    |   ##    ##   |                                    |
|  B4 | ##   ##      | ##   ##      |##    ##      | ##   ##      |                                    |
|  G4 |              |              |              |              |                                    |
|     chords: C     G     D      Em                                                                     |
+------------------------------------------------------------------------------------------------------+
  ===== = the selected section's appearances, outlined (linked)     [sel] = selected cell
```

### A3. Selection and inspector

**One row anatomy for every choice** (reusing the genre editor's tile vocabulary at a smaller size, page §5):

```
 | Rhythm            sparse-syncopated   (drawn)        [<] roll 1 [>]  [dice]  [lock]   [v]
 ^ bar shows given (accent) / absent when drawn                                          ^ options
```

- **Value** in plain words. The `GenreChoiceDescriptions` sentence is in the tooltip (engine §8).
- **Provenance**: `drawn` (muted text and a dice glyph), `given` (bold, an accent bar at the left, and an `x` to
  revert, [U1]), `from song` or `from genre` when a deeper layer did not draw it itself. When a section value overrides
  the song's, the song's value is shown struck through under it ([D1]).
- **Roll controls**: `[<] roll n [>]` steps through earlier rolls, and the dice adds roll n+1. The lock pins the roll.
  The state is a number, so it is free to keep.
- **Options** (`[v]`): the choice's options as a horizontal share bar at this section's conventionality, with what
  was drawn marked. Click an option to give it. This is the genre editor's `drawShares` at one point (page §5). It
  teaches a non-musician what the song could have done and how unusual its pick was ("a 1-in-8 pick"). Whether the
  engine can report weights per place is an engine question (C-list).

**Groups in the inspector follow the layers**, top to bottom, each folding: *This section* (chords, harmonic rhythm,
phrases, meter or key if its own), *Parts here*, *Varies each time* (per appearance), *Ornament and sound*. A
heading's summary repeats the page's "All drawn / N given" (page §1).

**Wireframe: a section selected (Chorus, scope All).**

```
+---------------------------------------------+
| CHORUS                     plays 3x  [loop] |
| [ All 3 choruses ] [ This one: C2 ]         |
|---------------------------------------------|
| Whole section            [dice all] [lock]  |
|---------------------------------------------|
| v This section                    1 given   |
| | Chords      C G D Em    given  [x]  [v]   |
|   Harmonic rh. 1 per bar  drawn [<]1[>][d][l]|
|   Phrases     A A B A     drawn [<]1[>][d][l]|
|   Length      8 bars x2   drawn         [v] |
| > Parts here                   All drawn    |
|     Melody  on   [d][l]   Bass   on [d][l]  |
|     Chords  on   [d][l]   Riff   on [d][l]  |
|     Drums   on   [d][l]   Pad    off [+]    |
| > Feel and energy              All drawn    |
|---------------------------------------------|
| Changed by the last edit: chords here,      |
| melody, bass, riff here; voicings in B, C3  |
+---------------------------------------------+
```

**Wireframe: a part in a section selected (Bass in Verse).**

```
+---------------------------------------------+
| BASS in VERSE (V1, V2)   [mute][solo][loop] |
|---------------------------------------------|
| This part here       [dice] roll 3 [<][>]   |
|                      [lock]  "new bass line"|
|---------------------------------------------|
| Plays          yes            from song     |
| Instrument     Fingered bass  drawn  [v]    |
| Rhythm         walking 8ths   drawn [d][v]  |
| Register       low            drawn  [v]    |
| Articulation   ~~~ legato~~~  from song     |
|                staccato       given  [x]    |
| Walk-ups       into C         drawn  [v]    |
|---------------------------------------------|
| Follows: Verse chords (change them and the  |
| line follows; its roll is kept)             |
+---------------------------------------------+
```

The "Follows" footer states the cascade honestly. The engine reads harmony into the lines (engine §3, §9), so locking
the bass keeps its *draw*, not its notes, when the chords change. A lock that seems to promise more than it keeps is an
anti-pattern; Logic's Drummer locks, for example, only protect a knob when the preset changes ([L1]).

**Wireframe: a bar selected (Melody, bar 5 of Verse, letter A).**

```
+---------------------------------------------+
| MELODY  Verse  bar 5  pattern A             |
| Same pattern in bars 1, 2, 5  (both verses) |
|---------------------------------------------|
| Pattern A            [dice] roll 1 [<][>]   |
|                      [lock]                 |
| Rhythm from     A (own)       drawn  [v]    |
| Contour         rising        drawn         |
| Answer bar      B             drawn         |
|---------------------------------------------|
| Notes: 7   range B4-E5   on chord: Em       |
| [ Make this bar its own pattern ]  (later?) |
+---------------------------------------------+
```

### A4. Roll, lock, variants, diff, undo

**Roll targets, from wide to narrow:** the song (everything not locked, the Coolors gesture), a section (all its
draws), a part in a section, a bar pattern (a letter), and a single choice. Each has a dice. Rolling a wide target
leaves the locked narrower ones alone, and the inspector says so ("2 locked parts kept").

**History per target.** Each dice press is roll n+1. `[<] [>]` walk back and forth, and the song is remade at that
roll. The roll strip is per target, not global, so "go back to the drums I had three rolls ago" works after other
edits. Global Undo and Redo (Ctrl+Z, Ctrl+Shift+Z) walk the edit list, rolls included. Ableton 12's MIDI tools undo
only note changes, not parameter changes ([A1]); here every edit is undoable.

**"Try 4" (the design gallery).** Marks et al.'s Design Galleries let the user recognise good results instead of
specifying them ([M1]). Midjourney's grid with V1-V4 is the mass-market form ([M2]), and Band-in-a-Box offers up to
40 tries per selection ([B1]). For a part or a section: `[Try 4]` makes rolls n+1..n+4 as four cards, each with a
mini-glyph of the part's bars in that section:

```
 Bass in Verse — 4 tries                       playing: B  (looping V1)
 +---------+ +---------+ +---------+ +---------+
 |A _-_ -_ | |B _ _-__ | |C -_-_-_ | |D __ - _ |
 | [1]     | | [2] >   | | [3]     | | [4]     |
 +---------+ +---------+ +---------+ +---------+
 [Keep B]   [4 more]   [Cancel: back to roll 3]
```

The keys 1-4 switch which try plays, at the same musical place, with the section looping. Enter keeps one. The tries
are whole-song remakes, so four of them fill the client's queue of 4 waiting songs (page §6). They should be asked for
one after another, or through a batch endpoint (an engineering question).

**What changed (diff).** After any remake, the page compares the new song with the old per track, per bar (a hash of
the bar's notes). It then marks:
- *intended* changes, in the target's cells: an accent outline that stays until the next edit
- *ripples*, cells that changed outside the target: a fainter outline
- a one-line summary in the inspector footer, for example "Changed: chords in Chorus; then melody, bass and riff in
  Chorus; voicings in B and C3"

This turns the engine's cascades (engine §9) into something one sees and learns. A toggle `[Show changes]` keeps the
highlight on. Nothing in the prior art found does this for generated music. Suno makes a whole new song per section
replace and tags it ([S1]); Logic regenerates in place ([L2]).

**The Changes panel** is the edit list in words: `Chorus chords given C G D Em [x]`, `Bass in Verse roll 3 [x]`.
Each line has a jump link and an individual revert. Figma's long-standing gap is that it has a "reset all" which
wipes everything, and no per-override list ([F2]).

### A5. Playback

- **One playhead** runs through the section lane, the chord lane, the part lanes and the detail editor. It is polled
  per frame as today (page §4).
- **Seeking vs selecting.** A click on the *ruler* (or the energy or chord lane) seeks. A click on a *block or cell*
  selects and does not seek. A double-click on a block plays from its start. This keeps selection from interrupting
  listening. Seek on release, not on drag, as the page already does (page §4: a seek replays the song up to the
  place).
- **Loop a section appearance.** `[loop]` in the inspector, or `L`. Looping does not exist today (page §4). It can be
  done by seeking back at the appearance's end, and must be tested for the seek glitch (C-list). Looping is the
  default while auditioning tries.
- **Mute and solo** in the lane headers, reusing the page-only Sets (page §4). They survive remakes, as today.
- **A remake keeps the musical place, not the fraction.** Today a remake resumes at the same *fraction* of the song
  (page §2). When an edit changes the form or a section's length, that jumps. Resume instead at the same appearance and
  bar (or the nearest one, if the appearance is gone), and fall back to the fraction otherwise.
- **Audition before accept** is the variant strip above. For a single roll, the previous roll is one key away (`[`),
  so A/B is `[` and `]` while looping.

### A6. Latency (0.1-1 s per remake)

- **Keep playing the old song** until the new one has arrived, then swap at the musical place. The page already swaps
  in the remake on arrival (page §2).
- **Show it at once, optimistically, where it is cheap:** the inspector updates the value, the roll counter and the
  given style at the moment of the click. The target cells are hatched ("pending"), and the dice icon turns while the
  request is out.
- **Debounce dragging** (a value slider) with the existing 200 ms wait and latest-wins (page §2). Clicks are not
  debounced, but a fast series of dice presses goes out as one request for the last roll (latest wins). Each roll
  stays in the history, so the user can step back to one never heard.
- **Never block the UI.** Edits made while a remake is out stack on the edit list and go in the next request.
- **On failure** (429 or 503 after the retries), revert the optimistic state and say so in a `role=status` line.
- **Over 1 s** the hatched pending state is enough, and no spinner over the lanes is needed. Measure on the page
  (no swap figure exists, page §4 and "Not verified").

### A7. Phones (360 px)

Usable on a phone, with these limits: **listen, see the structure, roll and lock, change song-level and section-level
choices, mute and solo, and loop.** The full grid and note editing are not offered there.

```
+------------------------------+
| > 1:12/3:04  [Roll] [Undo]   |
| Surf · E min · 120 · 3:04    |
|------------------------------|
| [I][V1][C1][V2][C2][B][C3][O]|  <- section strip, scrolls; tap = select
|  ^ playhead                  |
| chords: C  G  D  Em          |  <- current appearance's chords only
|------------------------------|
| CHORUS (3x)  [All|C2] [loop] |  <- bottom sheet, drag up for more
| Melody  on  [d] [l] [M][S]   |
| Chords  on  [d] [l] [M][S]   |
| Bass    on  [d] [l] [M][S]   |
| Riff    on  [d] [l] [M][S]   |
| Drums   on  [d] [l] [M][S]   |
| > This section (chords...)   |
+------------------------------+
```

- The part lanes become a list in the bottom sheet. A tap on a part opens its inspector rows full width. The detail
  editor is view-only, a horizontally scrolling roll at the minimum.
- Targets are 44 px under `pointer: coarse` (page §7). Swipe left or right on the section strip moves the selection.
- No hover, so linked appearances are always outlined when one is selected.
- `PhoneTest` already checks 360 px overflow (page §7). The new view meets it.

### A8. Progressive disclosure

Three depths, with the same objects and different amounts shown:

1. **Play** (the default, non-musician): the song bar, the section lane and part rows with **dice, lock, mute and
   solo only**, plus "Try 4". The labels are plain ("new drums for the chorus"). No numerals, no letters, no options.
2. **Shape** (opened by selecting anything): the inspector with plain-word values and the options bar. Chord names,
   energy curve, the Changes panel.
3. **Detail** (a toggle, "Show everything", kept in local storage): numerals as well as names, phrase letters, the
   piano roll and drum grid, every traced choice of the selection (the long tail of the 189 choices, engine §8), and
   the roll numbers. A musician lives here.

The genre editor stays as it is, the song-wide "taste" editor. The track editor links to it from the genre chip ("edit
this genre"), but does not merge with it. The track editor is about *this* song's draws; the genre is about every
song's odds.

### A9. Interaction list

| Gesture | Effect |
|---|---|
| Click a section block | Select the section (scope: all appearances); outline the linked appearances |
| Click a cell (part × appearance) | Select that part in that section; open the detail editor |
| Double-click a block or cell | Play from its start |
| Click the ruler, energy or chord lane | Seek (on release) |
| Enter / Esc | Down / up a level (song › section › part › bar) |
| Arrow keys | Next or previous item at the same level |
| Space | Play / pause (as today) |
| `R` or the dice | Roll the selection (n+1) |
| `[` / `]` or the roll arrows | Previous / next roll of the selection |
| `Shift+R` or "Roll song" | Roll everything not locked |
| `K` or the lock | Lock / unlock the selection's roll |
| `T` or "Try 4" | Four tries of the selection, looping its section |
| `1`-`4` in tries | Audition that try at the same place; Enter keeps, Esc cancels |
| `L` | Loop the selected appearance |
| `M` / `S` | Mute / solo the selected part |
| Click an option in the options bar | Give that value (accent bar appears) |
| Click the `x` on a given value | Revert to drawn |
| Ctrl+Z / Ctrl+Shift+Z | Undo / redo the last edit |
| Click a row in Changes | Jump to and select its target |
| Toggle "Show changes" | Keep the last remake's diff highlighted |
| Scope switch "All / This one" | Edit the section or this appearance's varying choices |
| Phone: tap a strip block | Select; the bottom sheet shows its parts |
| Phone: swipe the strip | Next or previous section |

### A10. What to avoid (anti-patterns seen in the prior art)

- **Replacing without a way back.** Regenerating in place with only global undo (Logic's Regenerate, [L2], as far
  as the docs say) loses the good take found three tries ago. Keep a roll history per target.
- **A hidden linkage, or no linkage.** FL Studio's shared clips surprise people who edit one ([F1]). Ableton's missing
  linked clips force copy-edit chores ([A3]). Show the linkage (outlines, "plays 3x") and make the scope explicit.
- **Reset all with no per-item revert** (Figma, [F2]).
- **Every variant becomes a new song in the library** (Suno's Replace Section makes a new whole song each time,
  [S1]). Tries live inside the draft and never in "So far" until kept.
- **Parameter changes that cannot be undone** (Ableton 12 MIDI tools, [A1]).
- **A modal editor whose preview is not sound** (the genre editor today, page §5). The track editor is a pane, and the
  music keeps playing.
- **Locks that promise more than they keep** (Logic Drummer locks hold only across preset changes, [L1]). Say what
  the lock keeps ("its roll; it still follows the chords").
- **A silent cascade.** Changing the verse chords moves the melody and later voicings (engine §3, §9). Show the
  ripples instead of hiding them.
- **Seeking on every drag or click into content.** Selection must not interrupt listening.
- **A wall of knobs up front** (189 choices). Show them only at the third depth.
- **Rolling the form silently dropping section edits.** Section ids renumber with a new form (engine §3). Warn
  before, or carry the edits by role (an engine question).

---

## B. Prior art, with sources

| # | Tool | What it shows the editor | Source |
|---|---|---|---|
| L1 | **Logic Pro Drummer Editor** | A library of drummers and presets on the left, settings on the right. An **XY pad** (right = more complex, up = louder) regenerates the region's performance. Per-piece pattern-variation sliders, kit pieces toggled on and off, Follow (kick and snare follow another track), Fills and Swing knobs, each with a **lock** that "keeps the setting from changing when you switch presets or drummers". A Details button for Feel, Ghost notes, Hi-hat, Humanize and Phrase Variation. **Edits apply to the selected region only, not the whole track**. Lesson: a generated part edited by a few high-level macros, scoped to a region (≈ RMG's section) | [Logic Drummer Editor (Mac 10.4)](https://help.apple.com/logicpro/mac/10.4/en.lproj/lgcp898c7532.html); [10.2.1](https://help.apple.com/logicpro/mac/10.2.1/en.lproj/lgcp898c7532.html); [iPad guide](https://support.apple.com/en-us/guide/logicpro-ipad/lpipe98d2feb/1.0/ipados/16.0) |
| L2 | **Logic Session Players** (bass, keys, synth) | A **Regenerate** button gives "a new performance without changing any settings"; Complexity and Intensity sliders; Fill Amount and Fill Complexity. The player follows the region's chords, or the global Chord track, and "the performances adapt" when the chords change. Lesson: rolling and parameters are separate, and parts follow a shared chord lane | [Session Player editor (iPad)](https://support.apple.com/guide/logicpro-ipad/lpipdc3bba32/ipados); [regenerate](https://support.apple.com/ar-eg/guide/logicpro-ipad/lpip6efdfca1/3.0/ipados/26); [chords on Mac](https://support.apple.com/guide/logicpro/lgcp87927044/mac) |
| L3 | **Logic arrangement track** | Moving or copying an arrangement marker moves or copies every region in the section across all tracks. Later sections close the gap. Lesson: a section is a first-class block over all lanes | [Edit arrangement markers](https://support.apple.com/guide/logicpro/lgcpf7c0a3d7/mac) |
| A1 | **Ableton Live 12 MIDI Tools** | Generators and Transformations in the clip view. **Auto Apply** (on: notes change live; off: Apply commits). The scope is the time selection, the note selection, or the clip loop. **Undo covers note changes only, not parameter changes**. Per-tool randomness (Reseed in LFO, Shuffle in Recombine), but no global seed | [Live 12 manual, MIDI Tools](https://www.ableton.com/live-manual/12/midi-tools); [SOS on generators](https://www.soundonsound.com/techniques/ableton-live-12-midi-generators) |
| A3 | **Ableton (no linked clips)** | Users have asked for alias or linked clips since 2006; a forum poll ran 91% yes; still missing in Live 12 by user report | [Ableton forum FR](https://www.ableton.com/forum/viewtopic.php?p=1766088); [ghost/alias clips](https://forum.ableton.com/viewtopic.php?p=562388); [Elektronauts on Live 12](https://www.elektronauts.com/t/ableton-live-12/203153?page=97) |
| F1 | **FL Studio pattern clips** | Clips in the playlist are instances of one pattern, so editing one edits all. "Make unique" clones it into a new pattern | [FL playlist manual](https://www.image-line.com/fl-studio-learning/fl-studio-online-manual/html/playlist.htm); [forum on make unique](https://forum.image-line.com/viewtopic.php?p=2067672) |
| G1 | **GarageBand iOS** | Live Loops grid: cells by rows (instruments) and columns (sections); one cell per row plays; a column trigger plays a "section". Drummer regions sit in cells; there is a link between the grid and Tracks view. Lesson: the parts × sections grid works on a phone | [GarageBand iPhone Live Loops](https://support.apple.com/guide/garageband-iphone/chsd95b06794/ios) |
| CU | **Cubase / Studio One arranger** | Sections are dragged on an arranger lane, and moving one moves its events. Cubase's chain is a list with repeat counts | [Cubase arranger chain](https://steinberg.help/nuendo/v8/en/cubase_nuendo/topics/arranger_track/arranger_track_arranger_chain_editing_c.html); [Studio One arranger](https://fenderstudiopromanual.fender.com/en/Content/Arranging_Topics/ArrangerTrack.htm) |
| B1 | **Band-in-a-Box 2023** | Highlight bars on the chord sheet, then Ctrl+F8 regenerates only that range of a RealTrack, playing from a bar before. **Up to 40 different variations**, each meant to differ. An Undo button in the Regeneration window; "Alternate RealTrack" swaps the player for the range. RealBand: tracks can be **frozen** to leave them out of "Generate All" (= lock) | [BiaB 2023 partial regeneration](https://www.pgmusic.com/bbw2023newfeatures1.htm); [RealBand manual ch.8](https://www.pgmusic.com/manuals/rb2021full/chapter8.htm) |
| H1 | **Hookpad 3** | Sections with views Sections / All / Arrangement. A measure strip, then the melody staff, the chord staff and the band staff on one timeline. The melody rows are scale degrees with chord tones coloured. A "Magic" chord palette scores each suggestion 1-100 by how common it is. Lesson: show the options with how common they are | [Hookpad 3 user guide](https://www.hooktheory.com/hookpad-3-user-guide); [chord palettes](https://www.hooktheory.com/blog/hookpad-chord-progressions/) |
| H2 | **Hookpad Aria** | Select a span, choose melody, chords or both, then Generate. Users "browse these suggestions indefinitely" and then explicitly accept and edit | [Hooktheory blog](https://www.hooktheory.com/blog/generative-ai-songwriting/); [arXiv 2502.08122](https://arxiv.org/abs/2502.08122) |
| SC | **Scaler 3** | Scenes: chord clips and motions arranged on its own timeline, each playable alone; chord sets by mood, artist and genre | [SOS review](https://www.soundonsound.com/reviews/scaler-music-scaler-3); [Plugin Boutique](https://www.pluginboutique.com/products/14563-Scaler-3) |
| CP | **Captain Plugins Epic** | Captain Chords sets the key and chords; Melody and Deep follow them. Song sections as tabs, synced between the plugins. Chords, Rhythm and Velocity tabs under a canvas | [Mixed In Key how-to](https://mixedinkey.com/captain-epic-tutorials/captain-chords-epic-how-to-guide/); [SOS review](https://www.soundonsound.com/reviews/mixed-key-captain-plug-ins) |
| OR | **Orb Producer Suite** | Per module: complexity, density, polyphony knobs and a big randomise button | [rekkerd](https://rekkerd.org/?p=202360); [LANDR](https://landr.com/plugins/producer-suite-3) |
| MG | **Magenta Studio** | Generate, Continue, Interpolate, Groove, Drumify; a temperature slider; Generate asks for a number of variations | [Magenta Studio](https://magenta.tensorflow.org/studio/ableton-live/); [Ableton blog](https://www.ableton.com/zh-cn/blog/magenta-studio-free-ai-tools-ableton-live/) |
| S1 | **Suno Song Editor** | Select a region, then Replace Section (and Quick Replace to audition); the result is a **new whole song** tagged "Section". Crop, extend via `+`; the newer editor reorders sections without regenerating | [Suno help: replace section](https://help.suno.com/en/articles/3271873); [Suno blog](https://about.suno.com/blog/songeditor); [release note](https://suno.com/release-notes/replace-section) |
| UD | **Udio inpainting** | Select a portion and regenerate it "based on the surrounding context", with a context window around the selection | [Udio blog](https://www.udio.com/blog/introducing-subscriptions-and-inpainting); [Tom's Guide](https://www.tomsguide.com/how-to-extend-a-song-in-udio) |
| C1 | **Coolors** | The spacebar generates; a lock per colour column keeps it while the rest regenerate | [Coolors help](https://coolors-help.zendesk.com/hc/en-us/articles/360010581980); [webfx](https://www.webfx.com/blog/web-design/color-palette-in-seconds) |
| SD | **Stable Diffusion WebUI** | A seed field with a dice (random) and a recycle (reuse last) button; a variation seed with a strength | [deepwiki on seeds](https://deepwiki.com/AUTOMATIC1111/stable-diffusion-webui-feature-showcase/2.4-seed-management-and-variations); [A1111 features](https://github.com/AUTOMATIC1111/stable-diffusion-webui/wiki/Features) |
| M2 | **Midjourney** | A grid of 4; V1-V4 vary one; Vary Subtle or Strong; Vary Region | [Midjourney docs: variations](https://docs.midjourney.com/docs/variations) |
| M1 | **Design Galleries** (Marks et al., SIGGRAPH 97) | Generate perceptually different outputs and arrange them; the user only has to recognise good ones | [Harvard VCG](https://vcg.seas.harvard.edu/publications/19970101-design-galleries-a-general-approach-to-setting-parameters-for-computer-graphics-and-animation); [MERL TR97-14](https://merl.com/publications/TR97-14) |
| U1 | **Unity prefab overrides** | An overridden property is in **bold with a blue line to its left**; an Overrides dropdown with Apply All and Revert All, or Apply and Revert per property by right-click | [Unity manual: instance overrides](https://docs.unity3d.com/Manual/PrefabInstanceOverrides.html) |
| F2 | **Figma instance overrides** | "Reset all changes" wipes everything. A per-property reset exists in places, but users have asked for years for a list of overrides with a reset per item | [Figma forum](https://forum.figma.com/suggest-a-feature-11/show-me-the-overrides-per-component-instance-and-give-me-the-option-to-reset-them-individually-32767); [expand reset overrides](https://forum.figma.com/suggest-a-feature-11/expand-reset-overrides-15494) |
| D1 | **Chrome DevTools styles** | Overridden declarations are struck through; inherited ones are grouped under "Inherited from …"; Computed shows the winner first | [Chrome: overridden CSS](https://developer.chrome.com/docs/devtools/css/overrides) |

**Patterns that recur across them:**
- **Macro controls over a generated part, scoped to a region**: the XY pad and sliders (Logic), knobs (Orb).
- **Separate "regenerate with the same settings"** (Logic Regenerate, BiaB Ctrl+F8, Coolors space).
- **Lock or freeze** a part against bulk regeneration (Coolors, RealBand freeze, Logic locks).
- **A shared chord lane that the parts follow** (Logic Chord track, Captain, Hookpad's chord staff).
- **A section lane as a block over all lanes** (Logic arrangement, Studio One, Cubase).
- **Browse many, accept one** (Aria, BiaB 40, Midjourney 4, Design Galleries).

RMG's extra, which none of these has: **every roll is reproducible by number**, so history and sharing cost nothing.

---

## C. Guessed or unverified

- **Logic's Regenerate keeps no history of earlier takes beyond undo.** The Mac page's text was not readable; the
  iPad pages only say "a new performance".
- **Ableton Live 12 still has no linked clips.** Based on a user forum report, not on Ableton's docs.
- **Whether the engine can report each option's weight at a given section and part** (the "options bar" with "a
  1-in-8 pick"). `ByConvention.Weigh` computes the weights (engine §8), but they are not traced. If not, the options
  bar shows the options without shares.
- **Whether per-bar diffs can be computed on the page from the MIDI** (spessasynth `BasicMIDI` track access, page
  "Not verified"). The fallback is the server sending per-track, per-bar note hashes.
- **Whether looping by seeking back is clean enough.** A spessasynth seek replays from the start (page §4), so it may
  stutter on long songs. An alternative is a server-rendered loop of the appearance, which costs a remake.
- **Whether "lock" can survive a song-level roll** (a new seed re-keys every stream, engine §3). The UX above assumes
  a locked part keeps its draw when other things are rolled. Whether a lock can hold the stream's own seed value
  rather than a roll offset is for the engine researcher. If it cannot, "Roll song" must say "keeps given values;
  locked rolls are lost".
- **The phone subset's usefulness** is a judgement, not tested with users.
- **Latency:** 0.3 s median and 1.3 s p90 on the dev server (engine §7). Swapping on arrival feels fine to me at that
  speed; not measured on the page.
- **Part-row glyphs** at 2,500 notes a song drawn as SVG: assumed fast enough (one `<path>` per cell).

---

## D. Open questions for the owner (taste)

1. **Word for the action:** "Roll" (dice, gamers), "New take" (musicians), "Regenerate" (DAWs), or "Shuffle"?
2. **Note editing at all?** Editing single notes after the engine is a different kind of edit: it breaks when anything
   upstream changes. Leave it out (the editor edits *decisions*), allow it as a final "touch-up" layer that warns
   when detached, or allow it only after "freeze this part"?
3. **"Make unique":** may a returning chorus appearance get its own chords or patterns (a copy of the section under a
   new id), or are appearances only ever varied by what the engine varies per appearance?
4. **Where it lives:** the editor as a mode of the existing page (the song panel grows into the lanes), or a separate
   page (`editor.html`) opened from a song? A separate page frees the 760 px column limit (page §1).
5. **Default depth:** open at "Play" (dice and lock only) for everyone, or remember the last depth?
6. **Edited songs and ratings / "So far" / links:** is an edited song a named song (shareable link, rated, in "So
   far"), or a draft until exported? (`isNamed()` is the current gate, page §9.)
7. **Show the odds?** Showing "a 1-in-8 pick" and the options' shares exposes the generator's taste. Is that welcome,
   or should the editor show only the options?
8. **Colours by section id** (the same section, the same colour) or by role (all choruses one colour, as DAWs do)?
   They differ only in free forms (role Free, engine §5).
