# Track editor, research round 1: the musician's standpoint

What someone making a song with RMG wants to change, in what order and at what level; what they expect an edit to
carry into and what to leave alone; how "reroll until I like it, then lock it" works in other tools; what would make
them abandon the editor. Engine facts are cited from `01-facts-engine.md` (§n) and `01-facts-page.md` (page §n). The
web sources are listed at the end, numbered [S1]..[S20]. What I guessed is marked *(guess)* and collected in "Guesses".

---

## 1. Recommendations

### 1.1 The propagation rules

These rules hold for every edit below. They are what a musician will assume without being told.

1. **What you touch changes, what is made from it follows, and nothing else moves.** A thing "made from" another is
   something that would sound wrong if it stayed: the bass on a changed chord, a doubling of a rerolled melody, the
   hook intro quoting a rerolled chorus, the riff twin. Siblings stay as they were: the verse when the chorus is
   edited, the drums when the melody is rerolled, the other sections when the form grows. Breaking this rule is the
   failure every source below complains about.
2. **Content belongs to the section, arrangement belongs to the place.** An edit to *what is played* (chords, a
   part's pattern, the drum groove, the melody) applies to the section, so every chorus changes together. That is how
   musicians think of a song's "chorus", and RMG already makes a returning section the same section (§5). An edit to
   *who plays and how hard* (a part muted, more energy, a breakdown, a stop) applies to this appearance only, so that
   "drop the drums in the first chorus" leaves the last chorus alone. Each kind of edit offers the other scope as a
   one-click switch ("every chorus" / "this chorus only").
3. **Changing the frame keeps the picture.** Tempo, key, mode and instrument changes keep every note's identity: the
   same rhythm, the same scale degrees, the same form. A key change is a transposition by the nearest interval (at most
   six semitones), never a redraw.
4. **A musical intent may redraw inside its scope; a direct value may not.** "Busier drums in the verse" may give the
   verse a new groove, because that is what was asked for. "Set the chorus's third chord to IV" changes that chord and
   what follows from it (rule 1), and nothing else.
5. **Anything given stays given.** Every chord set, part locked or roll kept survives later edits elsewhere. If an
   edit makes a given value impossible (the bridge's given chords and a new mode), the editor says so and shows it.
   It does not drop the value silently.

### 1.2 Editing capabilities, in priority order

The ranking is by how often I expect each edit to be wanted, across the four users of section 2.1, weighted towards
the two most common (the listener and the hobbyist) *(guess, argued in 2.1)*. "Propagation" is what the musician
expects; "RMG today" notes where the engine already behaves that way and where it does not (§ references).

| # | Edit | Level | Expected propagation | RMG today |
|---|---|---|---|---|
| 1 | **Reroll a part** (melody, drums, bass, chords' pattern, riff), whole song | part | That part's notes change in every section. Its doublings, the riff twin and the hook intro (if it quotes this part) follow. Every other part keeps its notes. The counter-melody adapting to stay out of the new melody's way is acceptable if it is marked as "adapted". Chords must not change. | The melody is per section per track (§3), so "the melody" is every section's stream. Reharmonisation is decided under the melody (stage 15), so a melody reroll can change later chords. A musician would read that as a bug (see 3.2). |
| 2 | **Change a part's instrument** | part | Sound only. Every note stays. | Render-only, heard at once (page §2). Already fine. A per-section instrument (§stage 5) is rarer, rank 9. |
| 3 | **Mute or bring in a part in one place** | appearance | Only that part, only there. A fill or lead-in into the place may adapt. | Parts are in or out only song-wide (`SongOverrides.Parts`, §4). Per section, texture and arrangement are drawn per appearance (§5), but nothing injects a value there. |
| 4 | **Reroll a part in one section** ("another verse melody") | section × part | Every appearance of that section, that part only. The same part in other sections is untouched, *including its register*. | The per-section part stream exists (§3). But lines are placed over the whole song, so later notes' octave may move (§3, §9). That octave move is the one thing users notice *(guess)*; see Q3. |
| 5 | **Longer or shorter song** | form | Repeat or drop whole sections (another chorus at the end, one verse fewer). Every section that remains keeps its notes. | Length leans the form and every section's plays (§4). A new length can redraw the form, and with it the section ids, so the streams are re-keyed (§3) and *everything* changes. This needs a new mechanism: see 1.3. |
| 6 | **Change a section's chords**: reroll them, pick from alternatives, or set one chord | section | The bass, the chords part and the pad follow. The melody, counter-melody and riff **re-fit**: same rhythm and contour, pitches moved to the new chords. Every appearance of the section changes. Other sections stay, except where a section loops the first's chords. | Lines read the section's harmony state, so they re-fit by construction (§3). That matches what a backing-track maker expects. A songwriter who loves the melody wants the opposite (re-harmonise *under* the melody): see Q2. |
| 7 | **More or less energy, or busier or simpler, here** | appearance (or section) | Same notes where possible, with dynamics, density, drum intensity and parts in/out moved. "Busier" may redraw the pattern of that place. | Section energy and density are drawn (§1 "song and section energies", trace `AppearanceEnergy`). No per-place value can be given. |
| 8 | **Change the drum groove of a section** (reroll, or "busier/simpler") | section | Every appearance of the section changes. Fills stay unless asked. Other sections' grooves stay. | One drum stream per section, for all drum tracks (§3), which matches "the verse groove". Fills are song-wide and keyed by appearance *index*, so any form edit moves every later fill (§3). Fills need their own target and a stabler key. |
| 9 | **Reorder, add or remove a section** (add a bridge, swap verse 2 and chorus 2, cut the intro) | form | Every existing section stays itself. The new one is drawn fresh. Fills and transitions at the changed seams adapt. Energies may reshape, but notes do not. | Section ids are numbered in the order roles first play (§3, `SongForms.cs:170-173`). Inserting a pre-chorus before the first chorus renumbers the chorus and re-keys its streams. This needs keys by role and ordinal (see 1.3). |
| 10 | **Tempo** | song | Speed only. Same bars, same form, same notes, same feel. | The key and tempo overrides replace the value in common state (§4). But the form depends on tempo through the length target (§9 "form ← length, tempo, meter"). While editing, length must be held in bars, not seconds. |
| 11 | **Key** | song | Transposition by the nearest interval. Everything else stays. Each part's register stays near where it was. | The key is replaced in common state. The Realizer re-picks registers (§9); Hookpad users complain about octave jumps on key change [S10]. |
| 12 | **Mode** (major to minor, "darker") | song or section | The same tune in the other mode: scale degrees kept, chord qualities following. | `Scale` is given over drawn (§4). Whether degrees are kept is not verified. |
| 13 | **Mood** (darker or brighter, calmer or fiercer) as an intent | song or section | A "re-imagine": may change the scale, the chords' colour, the tempo and the kit. It should keep the form, the parts in and their instruments unless asked. | Mood is drawn *before* parts and instruments (§1), so a mood change today redraws the instruments and the parts in. That is more than a musician means by "darker". See 1.4. |
| 14 | **Genre** | song | A whole new song, or "this song as Funk". Users accept that most things change, but expect the form and length to stay. | Genre is consumed first (§1); everything follows from it. Accept it as a "restyle" that keeps only what is given. |
| 15 | **Make a section repeat or loop** (a game cue; "the outro twice") | form | Literal repetition of the same notes. | `Plays` and the last repeat exist (§5). |
| 16 | **Edit a single note or chord voicing** | note | Literal: only that note, kept through later edits elsewhere. It is lost or flagged if its bar is redrawn. | No layer below the song takes a value (§2). Recommend export rather than a piano roll at first (section 5). |

Cut-off *(guess)*: rows 1 to 6 are the editor a listener and a hobbyist need. Rows 7 to 11 make it a tool. Rows 12 to
16 are depth.

### 1.3 Two engine properties the musician's expectations require

These are not mine to design, but without them rules 1 and 3 fail on the commonest edits:

- **Section identity must survive form edits.** Key a section's streams by its role and its ordinal within that role
  ("the chorus", "the second verse section"), not by first-appearance order. Then adding a bridge, cutting the intro,
  or a longer length that adds a chorus leaves every existing section's draws as they were. Fills are keyed by
  appearance index (§3); key them by appearance key (section and times before), so a new section moves only its own
  seam's fills.
- **Length must not re-form a song being edited.** Once a song is being edited, its form is given. "Longer" means one
  more repeat or one more section; a tempo change does not re-plan the form.

### 1.4 Intents, the controls to offer

| User's words | RMG concept | Scope |
|---|---|---|
| busier / simpler (drums, melody, chords) | density, rhythm busyness, the part's figure; the Groove and Melody facets' plain end | part × section |
| more / less energy, build here, drop here | section and appearance energy, parts in or out, drops and builds | appearance |
| darker / brighter | darkness: the scale and the chords' colour, **not the instruments** | song or section |
| calmer / fiercer, heavier | intensity: tempo, kit, driven guitars | song |
| more / less adventurous chords | the Chords and Progression facets | song or section |
| plainer / stranger rhythm, odd time | the Feel and Groove facets | song or section |
| more / fewer fills | the Fills facet; the fill chance | song or seam |
| catchier / more repetitive melody | the phrase scheme (more repeated letters), the hook | section |
| longer / shorter | the form's plays (1.3) | song |

Logic's Drummer is the model: an XY pad of *simple ↔ complex* and *soft ↔ loud* that regenerates the region when
moved, plus a Fills slider [S1][S2]. It is the most widely used "intent" control on generated parts, and it maps onto
RMG's density (or the Groove facet's plain end) and energy almost one to one.

### 1.5 Must-haves around the edits

- **Takes per target, not just undo.** Every reroll of a target (verse melody, chorus chords) adds a numbered take.
  Arrows step back and forth through the takes, as Previous and Next already do through songs (page §2). A good roll
  is never more than one click away.
- **Audition in place.** A remake keeps the bar being heard and the playing state. Today the page keeps the same
  *fraction* of the song (page §2). After a form edit that lands in the wrong section; for an editor it must be the
  same bar of the same section. Better still, loop the edited section while choosing takes.
- **Show what changed.** After every edit, highlight the parts and places whose notes changed, so the user can see
  that rule 1 held, or see where it did not.
- **Given versus drawn is visible.** Anything the user set or locked is drawn differently from what the song drew.
  The page already distinguishes the two for song-level settings ("N given", page §1).
- **Edits survive a new RMG version, or say they won't.** Seeds are not stable across versions (README). For a casual
  listener a changed song is a curiosity; for someone who spent an hour editing it is a betrayal. At least, the
  editor warns before an edited song opens on another version, and its MIDI can always be downloaded.
- **Export that is useful in a DAW.** One MIDI track per part, named by its part. Tempo and meter map. Section markers
  by name (not only chord markers). A chosen section or range exported alone, for loops.

---

## 2. Reasoning

### 2.1 Who uses it, and what each changes in what order

**The listener who wants "this song but…"** arrives from autoplay or a shared link, likes a song, and wants one thing
different: "without that lead sound", "the drums are annoying", "the chorus should come back", "longer". Edits are
few, coarse and intent-shaped: an instrument, a part out, a part rerolled, the length, "less weird" (the facets).
They never touch a note. Order: notice something, fix it, keep listening, share. This user needs the top five rows
and nothing that looks like a DAW. Mubert sells exactly this to non-musicians: regenerate or remove drums, bass, lead
or FX, even inside one section [S15].

**The hobbyist making a backing track** (to practise over, jam with, or sing over) needs control of the frame first:
key, tempo, form and length, the chords of each section (ideally set by hand, as in Band-in-a-Box's chord chart
[S4]), the style; then a part out (the part they will play themselves); then feel and drum busyness. They care that
the chorus chords are *these* chords. Band-in-a-Box is this user's tool, and its loop is: type chords, pick a style,
generate, freeze the tracks you like, regenerate the rest, and F8 to "fix" a section of a track [S3][S4][S5]. Order:
frame → chords → parts in or out → regenerate until right → export or play along.

**The producer harvesting MIDI ideas** wants raw material for a DAW: a chord progression, a bass line, a drum
groove, a melody hook. They audition many songs quickly, find one with a good part, maybe reroll that part's section
a few times, and drag it out. They want key and tempo set to their project before harvesting, one part soloed, and
export per part and per section. They do their own note edits in the DAW; a piano roll in RMG is of little use to
them. Scaler's reviews complain mostly about export being inflexible or confusing, not about generation [S6][S7].
Hookpad's AI study found its users valued short, editable suggestions they could modify themselves over whole
generated songs [S11].

**The game developer wanting a cue** needs exact frame values (a tempo, a key, so cues match each other) and a
seamless loop: no intro or ending, a section played as a loop, a fixed bar count. Above all they want *intensity
variants of one cue*: the same music with layers added or removed (vertical layering), and stems sharing tempo and
length [S16][S17]. RMG's parts in or out per section and its energy are exactly this. "The same song at three
energies, as stems" is a strong, specific need that RMG is well placed to meet. Order: frame → loop region → layers
→ variants → export stems.

**Ranking.** The listener is the commonest user (the page's autoplay and share exist for them), then the hobbyist;
the producer and the game developer are fewer but use the editor more deeply *(guess: no analytics on intent; page
§ analytics record ratings and makes only)*. Hence the order of 1.2: part rerolls, instrument and mutes first
(everyone), then section chords and length (hobbyist), then intents and grooves (everyone who stays), then the frame
edits. The frame edits rank lower only because the existing Composition panel already covers them song-wide.

### 2.2 Propagation: where musicians expect smart, where literal

**Chords changed: does the melody follow?** Two camps exist, and each tool picks one:

- *Follow (re-fit).* Logic's Session Players follow the chord track [S8]. Band-in-a-Box regenerates every track from
  the chord chart [S4]. Hookpad's melody is written in scale degrees, so it moves with the key [S9]. A backing track
  that keeps the old melody over new chords is useless, so the hobbyist and the listener expect re-fit, and RMG does
  it by construction, since lines read the harmony state (§3).
- *Stay (re-harmonise under it).* Hookpad's Aria writes "chords for your melody" as well as "melody for your chords"
  [S12]. A songwriter whose melody is the keeper wants the chords to change under it.

Recommendation: re-fit is the default, because it is RMG's nature and the majority's expectation. "Keep the melody,
find new chords" is a separate intent, perhaps later (Q2). In both cases, nobody expects a clash to be left standing:
a literal edit producing wrong notes would be read as a bug.

**Drums rerolled in the verse: does the second verse change?** Yes. A song's verse groove is one groove. Logic's
Drummer regions are per region, so users there regenerate each verse region separately and complain about the
inconsistency *(guess, from the region model [S2])*. RMG's section identity gives the better default. "This verse
only" is a variation, wanted rarely, mostly for a last chorus or verse.

**Form changed (add a bridge): do the others stay?** Absolutely; this is the strongest expectation in the list.
Suno's Replace Section is documented as creating "a new whole song including the updated section" [S13]. One r/SunoAI
thread, "Fed Up with Replace Section" [S14], reports it singing nothing or another part of the song. The selling
point of ElevenLabs' and Udio's section editing is that "the rest of your track stays untouched" [S15][S18][S19].
The same expectation holds for a symbolic generator, and more strictly, since the user knows there is no excuse for
it.

**Tempo and key: what must not change.** The notes, the form, the feel, the instruments. A user who changes the
tempo from 120 to 100 and gets a different form will conclude the tool is random, not generative. The engine's
length lean is the one known trap (§9).

**Where smart is wanted:** a bass on changed chords; doublings and the twin of a rerolled line; the hook intro of a
rerolled chorus; the fill into a section that now comes after a different one; a lead-in into a part brought in.

**Where literal is wanted:** a set chord, a muted part, a given tempo or key, an instrument, a locked part, a single
note. Anything the user typed rather than asked for.

### 2.3 Reroll until I like it, then lock it

How it is done elsewhere:

- **Band-in-a-Box:** a snowflake freezes a track. Generate regenerates every unfrozen track. F8 (since 2023)
  regenerates a selected range of one track, as a "fix-it" tool [S3][S5]. Its forum shows the confusion when a
  setting that sounds like a lock ("simple") is not one: a user saw a soloist keep its variation with "simple" and
  freeze both on [S3]. Locks must be one visible, unambiguous state.
- **Logic Drummer:** moving the XY pad regenerates the region [S1]. The user cannot step back to a previous good
  roll except by undo. One user reported overly complex fills before choruses despite "no fills" and a simple setting
  [S20]. A control that does not visibly win is the fastest way to lose trust.
- **Ableton Live 12 generators:** a Seed parameter beside the pitch, duration and velocity controls; the user
  regenerates and adjusts the seed [S21]. A seed number makes a roll recoverable, but only if the user writes it down.
- **Hookpad Aria:** 318k suggestions generated, 74k accepted, so about one in four is kept [S11]. Rerolling is the
  normal case, not the exception, so each reroll must be fast and cheap to discard.
- **Suno and Udio:** each edit makes a new full version in the library; users "protect the keeper" by extending from
  a stable point rather than rebuilding [S13][S18].

What makes the loop satisfying:

- *Narrow scope.* Exactly the thing selected changes (rule 1).
- *Fast audition, at the place.* RMG's 0.1-0.3 s per song (§7) is fast enough for audition in place; the debounce
  and remake already exist (page §2).
- *Takes, not a single slot.* Step back to the third roll after trying a tenth.
- *An implicit lock.* Anything chosen or kept by the user is locked; rerolling a parent asks or skips it.

What makes it frustrating:

- *Everything changes at once* (Suno's whole-song regeneration [S13]).
- *Losing the good roll*: no takes, only undo, or undo lost after a reload.
- *Locks that leak* (Band-in-a-Box's soloist, Logic's fills).
- *The place lost*: playback jumping to another bar.
- *Silent drift*: a roll that looked like it only touched the verse also moved the bridge's melody an octave.

### 2.4 Intents versus direct values

Most users think in intents for **rhythm, density, energy and mood**, and in direct values for **chords, tempo, key,
instruments, form and parts in or out**. Musicians name chords ("make it a IV there") but rarely name a groove
pattern note by note; they say "busier", "half-time", "no hi-hat". Logic's Drummer and its Session Players are
controlled almost entirely through intent controls (complexity, intensity, fills) [S1][S8], and the hobbyists who use
them do so happily *(guess, from their prominence)*.

RMG's concepts map well:

- **Mood** (darkness, intensity) is already in the user's words ("darker", "calmer"). The page names its ends Bright
  and Dark, Calm and Fierce (app.js `SCALE_ENDS`). Scope it per section ("a darker bridge") if the engine can.
- **Energy and density** are what Logic calls loud and complex [S1]. They are the most wanted per-place intents
  ("build here", "drop here").
- **Parts in or out per appearance** is vertical layering, the game developer's main tool [S16][S17], and the
  listener's "without the…".
- **Unconventionality per facet** is the least familiar concept to users. As "plain ↔ experimental" per facet it
  reads well; the page already calls it "How experimental". Users would reach for it after the fact ("the chords are
  too weird"), so it belongs on the section and part, not only the song: "plainer chords here".
- **Genre choices** (189 of them, §8) are a power-user layer. A song-level "restyle" is the only genre edit most
  users want. Per-part choices are best surfaced as the intents above, not as the genre editor's lists.

### 2.5 Note-level editing

Generators that offer notes put the editing behind a door. Logic's Drummer has no note editing; you convert the
region to MIDI first, and converting back loses your edits [S2]. Band-in-a-Box regenerates rather than edits [S5].
AIVA has a piano roll, but its reviews describe it as a manual editor for imported or exported MIDI [S16-b]. Scaler's
complaints are about export, not about editing inside it [S6][S7]. The pattern is that a generator is for choosing
and shaping, and a DAW is for notes.

Recommendation: no piano-roll editing in the first editor. A **read-only** note view per part and section is useful
for *seeing* what changed and what a part plays. Single-note edits, if they come, are a "frozen" layer pinned to the
notes, with a clear warning when an edit upstream redraws their bar (Logic's model, with honesty about what is lost).

When users hit the generator's limits, they need:

1. Clean export: per part, named, with section markers and the tempo map; one section alone for a loop.
2. A lock that guarantees the rest stays while they keep shaping elsewhere.
3. A way back from the DAW is not expected (Scaler users ask for MIDI import [S7], but it is rare and out of RMG's
   model).

### 2.6 What would make a musician distrust or abandon it

1. An edit changing something not touched: the verse after a chorus edit, everything after adding a bridge, the form
   after a tempo change.
2. A lock that leaks.
3. Losing work: no takes, no undo after reload, a saved edited song playing differently after an RMG update with no
   warning.
4. A control that does not visibly win: "no fills" and fills still play [S20]; a given chord replaced by a substitute
   (reharmonisation, stage 2) without saying so.
5. Slow or disorienting audition: a wait of a few seconds, or playback landing in another section.
6. Clashes left standing after an edit, which read as bugs.
7. Jargon: "facet", "stream", "appearance" in the UI read as a developer's tool.
8. Opaque randomness: no explanation of why a part changed when its parent changed.
9. Export that loses the edit: the downloaded MIDI not matching what was heard (mix-only edits are a separate request
   today, page §2).

### 2.7 Vocabulary

| Codebase term | In the UI | Why |
|---|---|---|
| unconventionality | "experimental" (scale "Plain … Experimental"); the page's "How experimental" | already the page's word |
| facet | the facet's own name only ("Chords", "Groove"), under a heading such as "How experimental is each part of the music" | "facet" is meaningless to users |
| appearance | "this chorus", "the second chorus", "chorus 2"; scope switch "this chorus only / every chorus" | musicians number sections by occurrence |
| section (id) | "Verse", "Chorus", "Bridge"; a free-form section "Section A", "Section B" | letters are how players name unnamed sections |
| phrase scheme | "repetition" or "pattern" (A A B A shown as letters is fine for musicians) | AABA is familiar; "scheme" is not |
| stream, seed (per part), salt | "take" (take 3 of 7), "reroll", "new take" | the "take" is a studio word for one attempt among many |
| given / drawn | "set by you" / "chosen by the song" (or "auto") | plain |
| lock | "lock" or "keep" (a pin icon) | universal |
| energy | "energy" or "intensity", "louder/quieter, fuller/sparser" | "energy" is musicians' word; avoid a clash with the mood's "Intensity" |
| density | "busy … sparse" | |
| texture / arrangement | "who plays" | |
| realize, Realizer, voicing (as process) | not shown; "voicing" may appear for chords | |
| reharmonisation | "chord substitutions" | |
| stop time, kick-out, drops | "stops", "drum drop-outs", "drops" | those words are already musicians' |
| track (number), TrackRole | the part's name: Melody, Bass, Drums… | |
| genre choice, pool, ByConvention | not shown in the editor; the genre editor keeps its own | |

---

## 3. Guesses

- The ranking of edits in 1.2 is reasoned, not measured. RMG's analytics record ratings and makes, not intents. A
  cheap check: log which song-level settings users give today, by frequency.
- That listeners outnumber hobbyists, producers and game developers among RMG's users.
- That a melody's octave moving in a later section after an earlier section's edit would be noticed and disliked. It
  may be tolerated if the contour holds. Worth listening to a few cases once the editor can make them.
- That users prefer "content per section, arrangement per appearance" as defaults. This rests on how DAW arrangement
  views and Band-in-a-Box treat chords (per chart position) versus how Suno treats sections (per occurrence). It
  should be tried on users.
- That RMG's mode override keeps scale degrees (rule 3 for mode).
- That the counter-melody adapting after a melody reroll is acceptable if marked.
- That Logic Drummer users complain about per-region inconsistency between verses.
- That no user will miss a piano roll in the first editor if export is good.

## 4. Questions only the owner can answer

1. **Who is the editor for, first?** The listener ("this song but…"), the hobbyist (backing tracks, chords set by
   hand), the producer (harvesting MIDI), or the game developer (loops and layers)? Each moves the top of 1.2.
2. **Chords changed: does the melody re-fit (default) or stay, with chords found under it?** And should a set chord
   ever be reharmonised by the song in a later appearance, or does "set by you" switch reharmonisation off there?
3. **Is a register move in later sections, after an edit to an earlier one, acceptable?** If not, line placement must
   treat edited sections as boundaries.
4. **Should an edited song stay playable across RMG versions?** That would need storing the version and keeping old
   engines, or a snapshot of the notes. If not, is a warning before reopening enough?
5. **Is setting a chord by hand in scope,** or only rerolling and choosing among drawn alternatives? Setting one is
   the hobbyist's first wish; choosing among alternatives fits "the generator's taste" better.
6. **Does mood edit keep the instruments and parts?** Today mood is drawn before them, so "darker" can swap the lead
   sound.
7. **Is a per-part export (stems as MIDI tracks, a section alone, loop-ready) part of the editor's first phase?** For
   the producer and the game developer it matters more than any in-page edit.
8. **Should editing be a separate mode** (a song "opened for editing", its length held in bars and its form given),
   or apply to whatever is playing, with autoplay off once a song is edited?

---

## Sources

- [S1] Apple, Logic Pro help, Drummer Editor XY pad (simple/complex, soft/loud; regions regenerate when adjusted):
  https://help.apple.com/logicpro/mac/10.4/en.lproj/lgcp898c7532.html ; Sound On Sound, "Percussion in Logic Pro":
  https://www.soundonsound.com/techniques/perc-logic-pro-1032
- [S2] Apple, Logic Pro: convert Drummer regions to MIDI or pattern regions (edits lost on converting back):
  https://support.apple.com/ro-md/guide/logicpro/convert-drummer-regions-midi-pattern-lgcp51715d9c/10.8/mac/13.5 ;
  9to5Mac, "Drummer to MIDI": https://9to5mac.com/2015/06/28/logic-how-to-drummer-to-midi/
- [S3] Steel Guitar Forum, Band-in-a-Box soloist regenerating despite "simple" and freeze:
  https://bb.steelguitarforum.com/viewtopic.php?p=2974131
- [S4] PG Music, Band-in-a-Box manual (chord chart, freeze): https://www.pgmusic.com/manuals/bbw2023full/chapter9.htm
- [S5] PG Music, Band-in-a-Box 2023, partial track regeneration (F8 "fix-it"):
  https://www.pgmusic.com/bbw2023newfeatures1.htm
- [S6] MusicRadar, Plugin Boutique Scaler review (inflexible MIDI export):
  https://musicradar.com/reviews/plugin-boutique-scaler
- [S7] Scaler 2 on the App Store (export confusion), https://apps.apple.com/us/app/scaler-2/id1603180235 ; Scaler forum,
  "Scaler 3 MIDI capture like Scaler 2": https://forum.scalermusic.com/t/scaler-3-midi-capture-like-scaler-2/21132/13
- [S8] Sound On Sound, "Logic Pro: Session Players" (bass and keyboard follow the chord track):
  https://www.soundonsound.com/techniques/logic-pro-session-players ; Apple guide:
  https://support.apple.com/en-ae/guide/logicpro/lgcpbf624405/mac
- [S9] Hookpad 3 Getting Started (melody rows are scale degrees): https://www.hooktheory.com/hookpad-3-user-guide
- [S10] Hooktheory forum, key changes absolute, melody octave moves:
  https://forum.hooktheory.com/t/in-hooktheory-how-do-i-keep-melody-from-changing-when-i-change-underlying-key/827 ;
  https://forum.hooktheory.com/t/melody-octave-is-neither-predictable-nor-clearly-displayed/7172 ;
  https://forum.hooktheory.com/t/keep-scale-degrees-when-changing-modes/978
- [S11] Hooktheory's Aria paper (318k suggestions, 74k accepted; users value short, editable suggestions):
  https://arxiv.org/abs/2502.08122
- [S12] Hooktheory, "Generative AI songwriting" (Aria writes chords for a melody and a melody for chords):
  https://www.hooktheory.com/blog/generative-ai-songwriting/
- [S13] Suno help, "Can I replace a section of a song?" (a new whole song is created):
  https://help.suno.com/en/articles/3271873 ; guide on editing and "protecting the keeper":
  https://jackrighteous.com/blogs/guides-using-suno-ai-music-creation/suno-replace-section-guide
- [S14] r/SunoAI, "Fed Up with Replace Section" (March 2025):
  https://lr.us.psf.lt/r/SunoAI/comments/1j6w45w/fed_up_with_replace_section
- [S15] Mubert Render track editor (regenerate or remove a stem inside a section): https://mubert.com/render/track-editor ;
  ElevenLabs, "Composer: section by section song editing" (the rest stays untouched):
  https://elevenlabs.io/blog/composer-section-by-section-song-editing-in-elevenmusic
- [S16] Game Developer, Guy Jones on adaptive music (loopable stems):
  https://gamedeveloper.com/audio/composer-guy-jones-talks-adaptive-music-for-games ; (S16-b) Sonilo on AIVA's piano
  roll for imported MIDI: https://sonilo.com/blog/inspiration/aiva-ai-music-generator-video
- [S17] Berklee Online, adaptive music layering: https://online.berklee.edu/takenote/?p=14985 ; Game Developer, "A
  framework for generative music in video games": https://gamasutra.com/audio/deep-dive-generative-music-in-video-games
- [S18] Udio knowledge base, inpainting (regenerate a region keeping the rest):
  https://succ.gitbook.io/succ-udio-knowledge-base/udio-academy/udio-basics/quick-start-guides/inpainting-udios-swiss-army-knife
- [S19] AlternativeTo, Udio's revamped editing (Replace Section, Edit Lyrics):
  https://alternativeto.net/news/2024/10/udio-s-revamped-music-editing-tool-enhances-track-customization
- [S20] Apple Discussions, Drummer making overly complex fills despite "no fills":
  https://discussions.apple.com/thread/252295030 (or thread/253991113: a search summary quoted the thread, but both
  URLs now redirect, so which one it is was not confirmed)
- [S21] MusicRadar, Live 12 MIDI tools (generators, Seed): https://www.musicradar.com/how-to/live-12-midi-tools ; Sound
  On Sound, Live 12 MIDI generators: https://www.soundonsound.com/techniques/ableton-live-12-midi-generators

Caveat on the sources: much of the web material on AI music tools is vendor or third-party guide content. The forum
threads are single reports. The claims above rest on the documented behaviour of the tools more than on their
reviews.
