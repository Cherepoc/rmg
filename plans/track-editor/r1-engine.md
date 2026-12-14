# Research round 1: engine and edit model

Standpoint: the engine and what an edit is. Read from the code at `fe19afbe`; `C/` = `Rmg.Core/Composition/`. Builds
on `01-facts-engine.md` and `01-facts-page.md`, which are not repeated; what is new here is verified at file:line.

## Recommendations

1. **An edit is one of two things, both state given before the notes, never a patch on them.**
   - **Given** (`given ?? drawn`): a value supplied for a decision at an address (song, section, appearance, section ×
     part, appearance × part, fill line, pattern letter). It generalises `SongOverrides` below the song: the draw is
     still made, from the stream it is made from today, and then replaced, as every song-level override already is
     (`C/SongDecisions.cs:186-188, 228-229`; `C/SongDecisions.cs:666-668`). The deepest address wins (section × part over
     section over song), as `CreateLowestLayerWins` does for state.
   - **Reroll** (a salt): an integer per stream group at an address. Where a salt is present, the stream's seed is
     derived once more by it (`Seeds.Derive(streamSeed, salt)`). Where none is present, nothing changes, so the corpus
     fingerprint stays the same with no edits. Salt 1, 2, 3… are "next take"; going back to an earlier salt is undo.
   - **Locks are not a third kind.** "Keep X while I reroll the rest" is either (a) automatic, because X draws from
     streams the reroll does not salt, or (b) a **pin**: the page copies X's drawn value into the edit as given. That
     works for every decision that can be given, and only for those. A lock on the exact *pitches* of a part while its
     chords change is not offered (see 4).
   - **Note edits (a piano roll) are left out of the generator.** Export the MIDI to a DAW for that. Later, if the owner
     wants it, a *pattern* note edit (a scale step at a bar-pattern note, as state at Note depth) fits the architecture.
     A patch on the realized notes and a "frozen track" do not (see 6).
2. **Address by what a thing is, not by its number.** A section is its **role** in a conventional form (verse, chorus,
   preChorus, bridge, postChorus, intro, outro: exactly one section per role, `C/SongForms.cs:172-173`), and `free:<n>`
   in a free form (n = its id, which is its first-play order, `C/SongStructureGenerator.cs:63-77`). An appearance is
   (section, ordinal), which is exactly today's `AppearanceKey` (`C/SongDecisions.cs:141`). A part is its `TrackRole`,
   and a drum is its piece or group name. A bar is (appearance, bar). A pattern bar is (section, part, letter). A fill
   is (appearance, offset in 1/96 beats). An edit whose address does not resolve in the song as now made is **kept,
   not applied, and returned as orphaned**. The page greys it, and it applies again if its target comes back (the form
   is changed back). It never fails the song and it is never dropped silently.
3. **Re-key the section streams by role, deliberately, once.** Today a section's streams are keyed by its id
   (`C/SectionGenerator.cs:217-220`; song streams `SectionKey`, `SectionMeter`, `SectionPhrases`, `StopTime`,
   `InstrumentsOverTime` by id too). Ids follow the order in which roles first play, so a new form renumbers them, and
   "another form" remakes every section's chords, drums and melody even when the chorus is still a chorus. Keying by
   role (free sections by id) makes a form reroll keep each section's own draws. This changes almost every song (all
   conventional ones), so it is a commit of its own, made on purpose (owner's question 1).
4. **Reroll granularities follow the streams, grouped by a tag on each stream.** Give every `SectionStream` member
   (75, `C/SectionGenerator.cs:1542-1620`) and the section-keyed `SongStream` members a *concern*: harmony, melody,
   bass, riff, counter, chords, pad, rhythm, drums, arrangement, time, form. This is data on the enum, tested so that
   every member has one. "Another melody for the chorus" then salts every chorus stream tagged melody. Few stream splits
   are needed (see 3 below). The two that are: key and tempo share `SongStream.Common`
   (`C/SongDecisions.cs:659-665`), and song and section energies share `Dynamics` (`:262-266`). Both are better
   handled by "salt + pin the other" than by a split, which would change every song.
5. **When the chords are rerolled, the melody follows by default** (its draws are kept, so it keeps its rhythm and
   contour over the new chords). That is the cheap, principled "lock" and it is what stream isolation already gives.
   A true pitch lock that reharmonises under a fixed melody is a new mechanism (L). Keep it out.
6. **Versions: accept drift, keep the take.** Songs changed in 55 commits in the last month, 10 of them changing more
   than a quarter of the corpus (git log since 13 Nov). Pinning old builds server-side is out of proportion. An edited
   song is (seed, settings, genre, edit document, version). The page keeps the edited song's MIDI locally as the take.
   When the version moves, the page remakes the song and says so. Given values survive as given; salts become
   different but equally random draws, no worse than the seed itself does.
7. **API: one generate call, the edit document in the request, a structured "song view" in the response when asked.**
   The view is built from what the override mechanism records as it consumes decisions (address, drawn value, given
   or drawn, orphaned), not from the trace, so no `explains` and no trace cost. Notes for display come from the MIDI
   the page already has. Estimated at 20-60 KB of JSON, ~10 KB gzipped (a guess).
8. **Performance: regenerate the whole song on every edit.** That takes 0.12-0.3 s (facts §7), behind the page's
   existing 200 ms debounce and swap-at-same-place. Partial regeneration is not worth it: the Realizer, line placement
   and every stage work over the whole song, and the cascades they carry across sections are the music. Profile per
   stage first (the internal `observe` hook) if latency proves a problem.

## Reasoning

### 1. What is an edit

| Candidate | Fits CLAUDE.md? | Needed? |
|---|---|---|
| (a) Given value at a layer | Yes. "Drawn or given" already says a supplied value is used as given, its draw still made so the rest is as the seed made it. "A choice is its deepest layer's" gives the composition rule. | Yes, it is the core edit. |
| (b) Salt per stream key | Yes. "Every stage, section and part draws from its own stream", and a salt only changes the stream it names. No salt, no change (fingerprint kept). | Yes, it is the reroll. |
| (c) Patch on realized notes | No. It is a decision made after "Realizer realizes" that no state knows of. Doublings, reharmonisation under the melody, hook intro and call and response read the *state*, not the patched notes (`C/SongStages.cs:476-480`). A patched melody's doubling would play the old one. | No, not in the generator (see 6). |
| (d) Locks | Mostly they fall out of (b): what is not salted keeps its draws. Otherwise a lock is a pin, (a) with the drawn value. | Not as a mechanism of its own. |

**How (a) and (b) compose.** At one decision, a given value wins over the stream's draw, salted or not. The draw is
still made, so the stream's later draws are as they would be. Across layers, the deepest given wins. Salts at
different addresses compose freely because they touch different streams. A salt at a coarse address ("the whole
chorus") and one at a finer one ("the chorus's drums") both apply, derived in turn, so the finer reroll varies inside
the coarser one. The edit document is a set keyed by (address, decision), which makes it order-free and idempotent.
The page's undo is a stack of such documents.

**Where the salt goes in.** Streams are made at a handful of chokepoints:
- `SongGenerator.CreateStream(seed, stream[, place])` (`C/SongGenerator.cs:104-113`)
- `SongDecisions.Stream`/`AppearanceStream` (`C/SongDecisions.cs:120-138`)
- `SectionGenerator.StreamSeed` and `Stream(…, place)` (`C/SectionGenerator.cs:208-220`)
- the drum track streams passed to `SectionDrumGenerator` (`C/SectionDrumGenerator.cs:25, 94, 106, 222`)
- `PatternGenerator.DrawSeeds` (`C/PatternGenerator.cs:72-76`)
- `FillGenerator`'s per-line seeds (`C/FillGenerator.cs:126-133`)

The two static `CreateStream` overloads take only the seed. The clean way is a `Streams` value (seed + rerolls)
carried by `SongDecisions` and `SectionGenerator` instead of the bare `ulong seed` that `Draw` captures (some dozens of
call sites, mechanical). An ambient `AsyncLocal` like `StateTrace` would be smaller but hidden, which goes against "no
silent defaults". Cost M, fingerprint unchanged.

**One helper for given values, which also feeds the view.** Every decision that can be given goes through one call,
for example `decisions.Decide(at, Decision.Progression, drawn)`. It returns the given value or the drawn one, records
(address, decision, drawn, given), and marks the edit consumed. After generation, the edits not consumed are the
orphans. That one helper gives three things: the override, the drawn/given report for the page (as `SongReport` does
for song values, `Rmg.WebApi/Songs/SongReport.cs:112`), and orphan detection. None of them needs the trace.

### 2. Addressing

What exists (facts §5):
- **Section ids.** In a conventional form they are role first-play order (`C/SongForms.cs:172-173`). Intro and outro
  ids are max+1 and max+2 (`:177-179`). Free-form ids are in creation order (`C/SongStructureGenerator.cs:63-77`).
- **Appearances.** `Appear` takes `TimesBefore` (`C/SongDecisions.cs:523-524`), and per-appearance streams use
  `AppearanceKey(id, timesBefore)`.
- **Fills.** They are keyed by **appearance index** and offset (`Rmg.Core/Songs/SongMap.cs:114-118`), so an appearance
  added earlier moves every later fill's key.
- **`NoteKey`.** It is per bar-pattern note (`C/LinePattern.cs:104`) and the same in every repeat of the pattern, so it
  names a pattern note, not a note of the song. Drums and chords have none.

Proposed scheme, as path-like strings for the request and the URL:

| Target | Address | Stable when |
|---|---|---|
| song | `song` | always |
| section | `chorus`, `verse`, … / `free:2` | the role stays in the form (free: the same structure) |
| appearance | `chorus#2` (its 2nd time) | earlier appearances of *the same* section stay; others may come and go |
| part in a section | `chorus/melody`, `verse/drums`, `verse/drums:snare` | as section, and the part plays |
| part in an appearance | `chorus#3/melody` | as appearance |
| pattern bar | `verse/melody@B` (letter) | the section's phrase scheme keeps the letter |
| bar | `chorus#2:5` (5th bar of that appearance) | the appearance keeps its length |
| fill | `chorus#2>-1` (the line into it; offset in 1/96 beats) | the appearance exists |

**Why role, not id.** Role is exactly one section in a conventional form, it is what a musician says, and it survives
form changes and the renumbering a prechorus causes (verse 0, preChorus 1, chorus 2 versus verse 0, chorus 1).

**Why not "by appearance" for section edits.** A returning chorus *is* the same section (`generateSection` is cached by
id, `C/SongDecisions.cs:407-408`). An edit to its chords is an edit to every time it plays, which is what a musician
means. Appearance edits exist only for what is drawn per appearance: texture and rests, energy step, solo, key change,
section tempo, stop time, fills.

**Orphans.** Examples: `bridge/…` after a form without a bridge; `chorus#4` when the chorus now plays three times;
`/counterMelody` when the part is absent; `@C` when the scheme has no C. Each is kept in the document, reported back
under `orphaned`, shown greyed with "not in this song", and applied again if the target returns. Failing the request
would make "another form" unusable after any section edit. Dropping the edit would lose the user's work, and silently.

**Addresses and stream keys are separate questions.** Addresses can be by role today, mapped to the current id at
apply time, so given values survive a form change *now*. Salts survive it too, because the salt is looked up by
address. What does not survive is the *unedited* draws of a section, since its streams are keyed by id. Hence
recommendation 3. Re-keying fills by `AppearanceKey` instead of the appearance index is the same kind of change, and
smaller.

### 3. Rerolls: granularities, streams, cascades

Granularities the streams already give:
- song: a new seed
- a song stream (form, tempo and key together, instruments per role `PartTracks`, kit, room)
- a section (its root: `Derive(Derive(root, id), stream)`)
- a section stream
- section × track (`PitchedTracks` and `DrumTracks` by track)
- an appearance (`AppearanceKey` streams, the arrangement seed)
- a pattern letter (`Derive(Derive(seed, track), letter)`)
- a fill line (`Derive(lineSeed, placeKey)`)

| User says | Streams salted | Split needed? | Cascades into |
|---|---|---|---|
| "different form" | `SongForm`, `Structure`, `SongEnds` (`C/SongDecisions.cs:260`) | no | everything section-keyed by id (fixed by rec. 3); energies and plays legitimately (they read the form's places, `C/SectionEnergy.cs:89-114`, and the length lean, `C/SongDecisions.cs:395-405`) |
| "another tempo" (keep key) | `Common` + pin key | no, pin instead (`C/SongDecisions.cs:659-665` draws key and tempo from one stream) | form (the length lean reads the tempo, `:252-258`), swing |
| "new drums for the verse" | verse streams tagged drums: `Drums`, `DrumTracks`, `DrumPresence`, `Percussion`, `DrumStrokes`, `DrumRoles`, `Kit`, `KitCompanion`, `DrumBindings`, `DrumFeels` | no | that section's drum patterns in every appearance. Fills (`Fills` song stream) not, unless asked. Drum coverage may move a drum to another section (`DrumCoverage.Cover`, `C/SongDecisions.cs:379-385`) |
| "another snare in the verse" | `DrumTracks(verse, snare)` + a salt in `DrawSeeds` for that track | small: `DrawSeeds` takes the salt per track (`C/PatternGenerator.cs:72-76`); the shared group state stays | the snare only, unless bindings tie others to it |
| "another melody for the chorus" | chorus `PitchedTracks(melody)`, `MelodyAnswer`, `MelodyRhythms`, `MelodyLeading`, `RegisterFreedom`, `MelodyImprovisation`, `LineScale`, `SungEighths`, `TripletFlow` (`C/SectionGenerator.cs:794-975`) | no | chorus melody; the hook intro (it quotes the chorus); doublings; call and response; **the reharmonisation of later appearances** (decided under the placed melody, `C/SongStages.cs:476-480`); the bass and counter placed after (`:481-484`); later melody registers (one line for the song, `C/LinePattern.cs:107-117`) |
| "another bar here" (pattern) | that letter's seed for that track | no, a salt at the letter | every bar with that letter, in every appearance |
| "another chord progression for the bridge" | bridge streams tagged harmony: `Progression`, `Home`, `HarmonicRhythm`, `NamedProgression`, `ChordScales`, `ChordOwnScales`, `Mediants`, `MinorMediants`, `PassingChords`, `Planing`, `PlaningModes`, `Turnaround`, `CadenceRaise`, `DominantChords`, `HeldHome`, `Vamp`, `DeceptiveCadence`, `CadentialSixFour`, `ChordPool`, `BarStates` (`C/SectionGenerator.cs:247-545`) | no | the bridge's melody, bass and riff *notes* (same draws over new chords); voicings from the bridge on (`C/Realizer.cs:7-13`); later line registers; key-change chains into it; every looping section if the bridge is the first (`LinesFrom`) |
| "different fill here" | that line's salt under `Fills` (`C/FillGenerator.cs:126-133`) | no | lines walking with the drum run (`C/SongStages.cs:478`); the lift cue nearby |
| "another arrangement of chorus #2" | `Derive(ArrangementSeed, 2)` and its texture (`C/SectionGenerator.cs:1331, 1358`) | no | that appearance only (held and entering parts still rule) |
| "another solo" | `Solos`, `SoloLines`, … keyed by `AppearanceKey` | no | that appearance and its answers |

Things that the streams do not separate and that a user might ask for: **key vs tempo** (`Common`), **song energy vs
section energies** (`Dynamics`), **the scale vs the harmony's other draws** (`Harmony`), and **the drummer's own
draws vs the per-line fills** (`Fills`, `C/FillGenerator.cs:124-126`). For each, a pin of the value the user keeps plus
a salt on the shared stream gives the reroll without a split, so the corpus does not change. A split is a deliberate
all-songs change and is not worth it for these.

**Cascades that would surprise a user:**
- A chorus reroll changing the verse after it: chord voicings and line registers lead on across sections
  (`C/Realizer.cs:7-13`; `C/LinePattern.cs:107-117`). This is a register shift, not new material. The page should
  show "changed" bars by diffing (see 8), so the user sees that it is small.
- A melody reroll changing a later chorus's chords: reharmonisation is decided under the melody
  (`C/SongStages.cs:476-480`).
- Any section-level reroll changing other sections' plays when a length is given: the lean is computed over all
  sections (`C/SongDecisions.cs:395-405`).

### 4. Locks versus cascades

A melody's bar patterns draw scale steps above the chord's root, placed over the chord the Realizer works out
(`C/LinePattern.cs:107-117`, "kept as its scale step above its chord's root"). So when the chorus chords are rerolled
and the melody streams are not salted, the melody keeps its rhythm, contour and draws, and is re-sung over the new
chords. A musician would call that "the same tune, reharmonised", and in most cases it is the right default (the
musician standpoint should confirm this).

A small leak: draws whose *count* depends on the harmony, such as `DrawApproaches(…, harmonicRhythm.Count)`
(`C/SectionGenerator.cs:881, 929`), shift when the harmonic rhythm changes. The melody then changes somewhat more than
"re-sung". That is acceptable and needs no hand-kept draw order.

Keeping the exact pitches while the chords change is a freeze. It either clashes with the new chords or needs a
reharmoniser under a fixed melody (the existing `Reharmonisation` only substitutes chords in later appearances, from
a plan). That is L, and it sits awkwardly with "state decides". **Recommend: no pitch lock.** "Lock" in the UI means
pin (for values) and exclusion from a broader reroll (for parts), both described above.

### 5. Decisions that could take a given value

General observations:
- Song-level values already can (`SongOverrides`, `C/Unconventionality.cs:136-152`).
- Most section-level decisions are local variables in `SectionGenerator.Generate`/`GenerateTracks`, drawn in one line
  each, so `Decide(at, …, drawn)` is a one-line change. The cost is in what depends on the value and must stay
  consistent.
- `Pick` and `TestProbability` always consume exactly one draw, whatever the weights or the chance
  (`Rmg.Core/Probabilities/Generators.cs:9-33`, `GenerationContext.cs:34-41`). A value given after its draw therefore
  never moves another draw.

A cheap blanket mechanism worth weighing: **a genre overlay per section**. `SectionGenerator` asks `_genre` for every
section-level choice (`C/SectionGenerator.cs:84`, and some 50 distinct `GenreChoices` used across the section files, a
rough count). Replacing it with `GenreOf(sectionId)` (the song's genre with the section's patch over it) makes every
section-level genre choice settable per section at once. A pool of one gives the option, and a chance of 0 or 1 gives
"never" or "always". That is "one mechanism over many cases". The genre editor's tiles could be reused per section.
Cost:
- M for `SectionGenerator`
- L for the stages, which read `song.Genre` at positions, not sections

The overlay covers categorical and chance decisions. Structured values (degrees, plays, energy, instrument, soloists)
still need `Decide`.

Top ~30 decisions a user would want to set (S = a `Decide` call and a request field; M = dependents to keep consistent
or a stage to touch; L = new mechanism):

| # | Decision | Layer | Drawn at | Stream | Cost |
|---|---|---|---|---|---|
| 1 | Genre | song | `C/SongDecisions.cs:172` | — | exists |
| 2 | Tempo | song | `C/SongDecisions.cs:659-668` | `Common` | exists |
| 3 | Key | song | same | `Common` | exists |
| 4 | Meter | song | `C/SongDecisions.cs:241` | `Meter` | exists (option index) |
| 5 | Scale / mode | song | `C/SongDecisions.cs:228-229` | `Harmony` | exists |
| 6 | Swing | song | `C/SongDecisions.cs:357` | `Groove` | exists |
| 7 | Parts in or out | song | `C/SongDecisions.cs:198` | `Parts` by role | exists |
| 8 | Unconventionality + facets | song (section strays) | `C/SongDecisions.cs:176-179`; section `C/SectionGenerator.cs:675` | `Rhythm`, `Unconventionality`; section `Unconventionality` by facet | exists (song); S per section |
| 9 | Form (list of roles) | song | `C/SongForms.cs:150-174` via `C/SongDecisions.cs:260` | `SongForm`, `Structure` | M: given roles numbered as drawn ones; pass, riff section and length lean must accept it |
| 10 | Intro kind / ending kind | song | `formGenerator.Plan`, `C/SongDecisions.cs:332` | `Form`, `Intro` | M: `WithoutHook` and the window fix-ups (`:362-367`) |
| 11 | Instrument of a part (generation, not mix) | song × part | `SongTracks.Create`, `C/SongDecisions.cs:203` | `PartTracks` by role | M: ranges, articulations and insertion read it; the mix instrument today is render-only |
| 12 | Instrument of a part in a section | section × part | `C/SongStages.cs:704` | `InstrumentsOverTime` (section, track) | S |
| 13 | Drum kit sound | song | `C/SongGenerator.cs:84` | `Kit` | S |
| 14 | Drums in a section (pieces) | section | `C/SectionGenerator.cs:655` | `DrumPresence`… | M: `DrumCoverage.Cover` redistributes after (`C/SongDecisions.cs:379-385`) |
| 15 | Section energy | section | `C/SectionEnergy.cs:89-114`, `C/SongDecisions.cs:266` | `Dynamics` | M: additive kind, given means the summed value, so give the delta |
| 16 | Section plays (its length) | section | `C/SectionGenerator.cs:368, 666` | section `Length` | S-M: the length lean calls `DrawPlays` too (`C/SongDecisions.cs:398`); the given value must be used there as well |
| 17 | Section meter / phrases / phrase bars | section | `C/SongDecisions.cs:334-355` | `SectionMeter`, `SectionPhrases`, `SectionPhraseBars` by id | S |
| 18 | Chord progression (degrees) | section | `C/SectionGenerator.cs:448` | section `Progression` | M: count must fit the harmonic rhythm; home, named, raised step, deceptive, six-four and passing chords read it (`:440-545`) |
| 19 | Harmonic rhythm | section | `C/SectionGenerator.cs:444` | `HarmonicRhythm` | M: a given progression must match its count |
| 20 | Named progression (template) | section | `C/SectionGenerator.cs:453` | `NamedProgression` | S |
| 21 | Section scale | section | `C/SectionGenerator.cs:706-712` | section `Scale` | S |
| 22 | Section key (modulation) | section / appearance | `C/SongStages.cs:282-294` | `KeyChange`, `SectionKey` | M: preparation chains (`:299`) |
| 23 | Section tempo | appearance | `C/SongStages.cs:296` | `SectionTempo` by appearance | S |
| 24 | Half/double time; feel | section | `C/SectionGenerator.cs:257, 325` | `Feel`, `TimeFeel` | S |
| 25 | Which parts rest (arrangement) | appearance | `C/SectionGenerator.cs:228, 1331` | `Arrangement`, `ArrangementSeed`+appearance | M: held and entering parts and "never silent" override it after (`C/SongDecisions.cs:526-530`) |
| 26 | Breakdown / loop / vamp / turnaround | section | `C/SectionGenerator.cs:603, 524, 502, 462` | each its own | S each (loop M: lines from the first section) |
| 27 | Melody hook | section | `C/SectionGenerator.cs:640-645` | `Hook`, `HookMoves` | S |
| 28 | Chords part's arpeggio figure | section × part | `C/SectionGenerator.cs:1024` | `Arpeggio`/`RhythmArpeggio` | S |
| 29 | Melody line scale / busyness | section × part | `C/SectionGenerator.cs:983, 306` | `LineScale`, `MelodyBusyness` | S |
| 30 | Soloist of an appearance | appearance | `C/SongDecisions.cs:477-512` | `Solos` and friends by `AppearanceKey` | M: twins, trades, backgrounds and hits follow |
| 31 | Stop time in a section | section | `C/StopTime.cs:72` | `StopTime` by id | S |
| 32 | A fill on or off at a line | fill line | `C/FillGenerator.cs:126-133` | `Fills` per line | M: holds, lift cues and line walks read it |

Not settable without a new mechanism (L): a melody's or a bass line's notes, a drum pattern's hits (both are bar
patterns of drawn state, so only reroll, pin or the later pattern-note edit applies), voicings (the Realizer's), and
anything the stages after the notes decide from the notes (ornaments, pushes, ghosts), which can only be turned on or
off per section via the genre overlay.

### 6. Note-level editing

| Option | Compatible? | Cost | Verdict |
|---|---|---|---|
| Post-render patch keyed by note (track, appearance, position, pitch) | Against "state decides". Readers of the state (doublings, hook intro, call and response, reharmonisation, counter avoiding the melody) do not see the patch. Any upstream edit moves the notes under the patch, and there is no stable note id: `NoteKey` repeats with its pattern, and drums and chords have none. | M to build, a lasting source of wrong songs | No |
| Freeze a part into explicit notes (a last stage replacing a part's notes, with its doublings) | Works, but upstream edits stop reaching it. It is a different product (a DAW). It is never deterministic across versions without storing the notes. | L | Not now |
| Pattern note edit: state at Note depth on a bar-pattern event (a scale-step offset, a rest), addressed (section, part, letter, slot) | Fits: state before the Realizer, repeats with its pattern (what a pattern edit means), survives a chord change (relative step). Additive kinds add, so an offset composes. | L | Later phase, if wanted |
| Disallow; export the MIDI | Fits | 0 | **Yes for now** |

### 7. Determinism and versions

- `X-Song-Version` is `SongsVersion.Number`, bumped at deploy when the fingerprint moves
  (`Rmg.Core/Versions/SongsVersion.cs:6-17`).
- Only the current build serves (an inference from one process per deploy, see "Guessed").
- At the current pace (55 song-changing commits in 30 days) an edited song made on Monday is a different song by
  Friday.

| Option | For | Against |
|---|---|---|
| Pin the version server-side | exact | runs several builds; memory, deploy and queue complexity; a frozen build never gets fixes |
| Accept drift | free; the edit document is mostly given values, which mean the same in the next version | salts and unedited draws change |
| Store the rendered MIDI | exact take | page-side storage only (IndexedDB already holds the soundfont, `C/storage.js:222-270`); not shareable by link |

**Recommend: accept drift + store the take.** The page keeps the MIDI of each edited song it made, with the version.
When the page is opened on a newer version, it plays the kept take and offers "remake with this version". A link
carries the edit document and the version. Opened on another version, the link remakes the song and says it may
differ. Given values make an edit robust, which is a reason to prefer them, and pins, over long chains of salts.

### 8. API

**Request.** Add `edits` to `GenerateSongRequest`:

```json
{ "seed": "…", "...song-level as today...": 0,
  "edits": { "given": [ { "at": "chorus", "decision": "progression", "value": [1, 6, 4, 5] },
                        { "at": "verse/melody", "decision": "lineScale", "value": "pentatonic" } ],
             "rerolls": [ { "at": "verse/drums", "salt": 3 }, { "at": "chorus#2>-1", "salt": 1 } ] },
  "view": true }
```

- Every decision name and value is checked as `SongOverrides.Check` does, so a bad one fails with 400. An address
  that does not resolve is not an error; it is an orphan.
- The song name for links and analytics becomes seed + settings + genre + edits. Until the page encodes edits in its
  name, `isNamed()` must be false for an edited song (facts-page §9), so that ratings are not counted against the
  unedited song.

**Response.** When `view` is asked, return JSON `{ midi: base64, report, view }` rather than more headers. A view in
`X-Song-Settings` would outgrow header sizes, and proxy limits are unverified. Without `view`, the response is
unchanged.

The view holds:
- **form:** sections `{key, role, id}`; appearances
  `{section, ordinal, startBeat, startSeconds, bars, meter, key, tempo, energy, resting[], soloists[]}`; per section
  its phrase scheme letters per part (for bar-pattern rerolls)
- **bars:** start seconds of every bar (tempo ramps and rubato make them uneven, so do not compute them on the page)
- **chords:** at each change `{beat, seconds, numeral, name, key}`, which is today's markers plus numerals
- **decisions:** `[{at, decision, value, given}]` for every decision that went through `Decide`, and per stream group
  `{at, concern, salt}`
- **fills:** `[{at, beat}]` at each line
- **orphaned:** the edits not applied
- **notes:** none; the page reads them from the MIDI, with channels mapped to parts by `report.parts`

The options for each decision are static per version. Serve them from `GET /api/songs/decisions`, cached, as
`/api/genres/choices` is for genre choices.

**Size (estimate):** form ~3 KB, bars ~1.5 KB, chords ~8 KB, decisions 200-400 × ~60 B ≈ 12-24 KB, fills ~2 KB.
That is about 30-40 KB of JSON, ~8-12 KB gzipped, plus the base64 MIDI (~40 KB).

**The trace.** It can be avoided. The decisions come from `Decide`. Form, bars and chords come from `SongMap`
(`Song.Map`) and `SongHarmony.Of`. Energy and resting come from `GeneratedSection` (`C/SectionGenerator.cs:1215-1245`).
The trace with `explains: false` still records entries with their values (`Rmg.Core/Events/StateTrace.cs:116-119`) and
would do as a stopgap, the way `SongDescriptions` uses it (`C/SongDescriptions.cs:18`). Its cost was not measured.

**Changed bars.** "What changed after an edit" is best done on the page by diffing the previous and new MIDI per part
per bar. It costs nothing on the server and is exact.

### 9. Performance

- A whole song: 0.12-0.14 s warm on one core (CLI), 0.3 s median on the dev server (facts §7).
- With the page's 200 ms debounce, a reroll is heard in about 0.5-0.8 s. That is fine for an edit loop.
- Partial regeneration ideas:
  1. **Cache `GeneratedSection` by (section key, its inputs).** The inputs include song-level state, the plays lean
     and the energies, so the key is large and easy to get wrong, and the gain is only the pre-assembly share. That
     share is unknown, likely under half.
  2. **Skip stages** whose inputs did not change. Every stage reads the whole draft, so this is not sound.
  3. **Keep the `SongDecisions` of the last song per client.** Any edit invalidates it.

  None is worth its risk before a per-stage profile shows where the time goes.
- An "audition 4 takes" button would cost 4 songs against the 4-per-client queue (`Rmg.WebApi/Program.cs:67`). Prefer
  one take per click.

## Guessed or not verified

- The concern tags in the table in 3 are read from names and the code around `C/SectionGenerator.cs:228-1044`. Each of
  the 75 `SectionStream` members needs checking for what it really feeds. `BassLeading` (`:290`), for example, is a
  section state layer that may shape the harmony's approaches as well as the bass.
- That only the current build serves songs (no old builds kept running) is inferred from `SongsVersion` being one
  assembly constant. The deploy scripts were not read.
- The share of time spent before assembly versus in the stages and the Realizer was not measured, nor the cost of a
  trace with `explains: false`.
- The view's size is estimated from shapes, not measured.
- About 50 genre choices read in section generation is a grep count of `GenreChoices.*` names in section files, not a
  traced count of what is drawn per section.
- That a melody kept over rerolled chords sounds like "the same tune" is reasoned from "kept as its scale step above
  its chord's root" (`C/LinePattern.cs:107-117`), not listened to.
- That re-keying section streams by role changes essentially every conventional song follows from
  `Derive(Derive(root, id), stream)`. It was not measured.
- Whether the page can read per-channel notes from the MIDI through spessasynth's `BasicMIDI` (facts-page "Not
  verified") is assumed for the "notes from the MIDI" plan.

## Open questions for the owner

1. **Re-key section streams by role** (a deliberate change of nearly every song, so that "another form" keeps each
   section's material), or keep id keys and accept that a form change remakes every section?
2. **Given values outside the genre.** Should a given value be any valid value ("used as given"), or only those the
   song's genre allows at the section's conventionality? The page could show the allowed ones first either way.
3. **Versions:** is accept drift + keep the take locally acceptable, or must a shared edited song sound the same next
   week? That would mean storing MIDI server-side or running old builds.
4. **Note editing:** is "export to a DAW" enough for v1, with pattern-note edits as a later phase, or is a piano roll
   part of the editor's promise?
5. **Rerolled chords, melody:** is "the melody keeps its draws and is re-sung over the new chords" the right default,
   or should a chord reroll also reroll the melody unless it is pinned?
6. **A per-section genre overlay** (every genre choice settable per section through the genre editor's tiles): wanted
   as the main way to set section devices, or should the editor expose only named decisions?
