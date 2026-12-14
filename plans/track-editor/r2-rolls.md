# Research 2: how a roll (a take) works in the engine

Cluster: principles B1, B2, m3; feasibility M2, M3 and minor 1; scope M2, M3; the bar-pattern seeds. Read from the
code at `fe19afbe`. Nothing was built or run. `C/` = `Rmg.Core/Composition/`.

## 1. The findings, checked

### principles B1: the pitched parts share one member. **Agree, slightly overstated.**

`Stream(sectionId, SectionStream.PitchedTracks, trackNumber)` (`C/SectionGenerator.cs:794`) is
`Derive(StreamSeed(id, member), place)` (`:214`, `:217-220`). A take applied inside `StreamSeed` therefore rolls the
member, and so every pitched part's track state and bar-pattern seeds in the section (`DrawSeeds(context, ...)`, `:846`).
It does **not** roll the harmony: "the chorus's chords" in the finding means the Chords part, not the progression,
which draws from its own members (`Progression`, `HarmonicRhythm`, ..., `:440-541`).

The finding also misses a second fact that matters for the fix. A part draws from more than its `PitchedTracks` place.
About 25 members belong to one role and take no place:
- melody: `MelodyAnswer`, `MelodyRhythms`, `MelodyLeading`, `RegisterFreedom`, `MelodyImprovisation`, `LineScale`,
  `SungEighths`, `TripletFlow`, `Hook`, `HookMoves`, `MelodyBusyness` (`:304-306, 640-645, 804-834, 912-936, 973-983`)
- bass: `BassImprovisation`, `BassLeading`, `OctaveBass`, `AlternatingBass`, `Boogie`
- riff: `Riff`, `RiffLeading`, `RiffImprovisation`, `RiffLineScale`, `RiffHook`, `PowerChords`, `Chugs`, `Drone`,
  `TwinLead`
- counter-melody: `CounterLeading`, `CounterImprovisation`
- chords: `Arpeggio`; rhythm part: `RhythmArpeggio` (`:1022-1024`)

Two members are keyed by a track as well: `CalmArpeggio` and `ArpeggioOrder` (`:1030, 1044`).

A role is one track in a song (`SongDecisions.Track(role)` is a `Single`, `C/SongDecisions.cs:153`), so a role-fixed
member is effectively a per-part stream.

**Fix.** A stream's concern is data on (member, place kind), as the finding says. It takes two shapes:
- **role-fixed:** the tag names the role, for example `MelodyLeading → Part(Melody)`;
- **by place:** for `PitchedTracks`, `CalmArpeggio` and `ArpeggioOrder`, the role is read from the place's track.

The take is applied where the concern becomes known. For a member without a place that is `StreamSeed`; for a placed
member it is after the place derivation. See §2.1.

### principles B2 and feasibility minor 1: take seeds collide with place seeds. **Agree.**

`Seeds.Derive(seed, stream) = Mix(seed + φ·(stream+1))` (`Rmg.Core/Probabilities/Seeds.cs:10-13`), and places use the
same function. Two collisions follow:
- `Derive(StreamSeed, k)` is the place-*k* stream of the same member.
- Take 1 of `Arrangement` is appearance 1's rests seed, `Derive(ArrangementSeed, appearance)`
  (`C/SectionGenerator.cs:1331`).

A take applied at `Derive(root, id)` would remap whole members, as B2 says.

**Fix.** There are two parts:
- **A reserved domain.** A take is mixed through a reserved 64-bit domain constant (`TakeDomain`) and a key of its entry:
  `T(S, entry) = Derive(Derive(S, TakeDomain), Key(entryKey, take))`. No stream or place is `TakeDomain`. Places are
  small integers, section ids, track numbers, role or facet numbers, or 64-bit `Seeds.Key` hashes, and a hash hitting a
  fixed constant has odds of 2^-64. So `Derive(S, TakeDomain)` is a seed nothing else derives. The constant must not be
  a small integer like 166: a 64-bit constant such as `0x5441_4B45_0000_0001` cannot collide with a small place by
  construction, whereas a reserved `SongStream` number can.
- **The entry key in the mix.** `entryKey` = `Seeds.Key` chained over (concern, role, section, times, letter, offset).
  It keeps "the chorus, take 2" and "the chorus's harmony, take 2" apart. Without it they would give the same chords
  wherever the harmony entry wins (§4), and a narrower roll would sometimes "do nothing".

Takes are never applied at the section root or the song seed, only at member and place points.

**Rule test (collision).** Add a test-only recorder: a `[ThreadStatic]` set that `Seeds.Derive` adds its output to when
it is set. On 64 songs:
- make each song plainly, recording every seed;
- make it again with a take at every phase-2 (address, concern), takes 1-4, recording each `T(...)` output;
- assert that the two sets are disjoint and that no `T` output repeats.

A second assertion: `Seeds.Derive` is never called with `TakeDomain` outside `Takes`.

### feasibility M2: song-level streams are not reachable from a section take. **Agree on the facts. The fix is one carrier, not ~30 sites.**

The counts, checked:

| Path | Where | Count |
|---|---|---|
| static `SongGenerator.CreateStream` | `C/SongGenerator.cs:104-113`, its wrappers `C/SongGenerator.cs:72` and `C/SongDecisions.cs:123,126,171` | 33 call lines, 2 of them wrappers (the finding says 35) |
| 3-argument `SongDecisions.Stream` | `C/SongDecisions.cs:129`, which bypasses `CreateStream` | 1 |
| `AppearanceStream`, hashed place `Seeds.Key(section, timesBefore)` | `:135-141` | 35 calls |
| solo-chain `CreateStream(..., AppearanceKey(played, index))` | `:479-511` | 6 more appearance-keyed sites |
| other `Stream(SongStream.X ...)` in the stages | | about 90 |
| inline `Seeds.Derive` | | 48 lines |

Most inline derivations need no take point, because they derive from a seed that an upstream stream already made: the
bar states' sub-streams, the pattern seeds' feel and accent, `NoteKey`, the arpeggio order, a line's improvisation per
appearance, the solo answers' per-index seeds, and expression by `DrawsAs`. Rolling the upstream rolls them.

A take point is needed only where a roll is meant to be finer than the stream:

| Point | Where | Rolls |
|---|---|---|
| bar letter | `C/PatternGenerator.cs:75`, pitched and drums | another bar pattern (letter) |
| fill line | `C/FillGenerator.cs:131-132` | another fill here |
| bar states' melody sub-streams | contour, contour period, phrase end, half rest (`C/BarStateGenerator.cs:163-164`) | keeps the melody's contour with the melody, not the chords (§2.2) |
| later | drops `C/SongFormGenerator.cs:426-428`, appearance rests `C/SectionGenerator.cs:1331` | |

**Fix.** Replace the static `CreateStream` with one instance carrier, `SongStreams(seed, takes, roleOfTrack)`:
- Its methods are `Stream(member)`, `Stream(member, place)`, `Stream(member, place, other)` and
  `Appearance(member, played, index[, other])`.
- It is made at the top of `SongDecisions.Draw` and held by `SongDecisions`. Its `Stream` and `AppearanceStream`
  delegate to it.
- `Appearance(...)` hands the take lookup the structured place (section, times before) **before** hashing. The hash
  stays the stream's place, so the seeds are unchanged.
- The 6 solo sites become `Appearance(...)` calls.

The change is mechanical and changes 0 of 256 songs: with no takes every seed is bit-identical. `SectionGenerator`
gets the same `Takes`.

### feasibility M3: concerns are not one tag per member. **Agree, with two corrections.**

- **The part is the place:** agreed; see B1.
- **"Many members decide for every part":** agreed for `Unconventionality`, `PhraseScheme`, `SectionState`,
  `SectionPool`, `Feel`, `Form`, `Breakdown`, `Course`, `Length`, `Loop` and `VerseOverRiff`. These get their own
  concern, **shape** (§2.2).
- **Correction 1, `MelodyBusyness`.** It is melody-only: it is read only at `C/SectionGenerator.cs:968`, inside the
  melody branch of `TrackStateMap`. It is tagged `Part(Melody)`.
- **Correction 2, `BarStates`.** It is a real share. One seed feeds sub-streams for chord shapes, resets and bass
  leading (harmony) and for the melody's contour and phrase ends (`C/BarStateGenerator.cs:135-164`). They are derived
  inline by constants, so the share is split **for rolling** by a take point at the sub-derivation. That is not a stream
  split and changes no song. Only a share drawn *sequentially* from one context needs a real split.
- **`TimeFeel`.** It is the drums' half and double time (`:325`, the drums' `TimeStep`). It goes under drums, not shape.
- **`Arrangement`.** It seeds the first rests and every later appearance's rests and texture
  (`:228, 382, 1331, 1358`). It is the arrangement concern as one unit. A per-appearance roll of the rests is possible
  at the inline point for appearances after the first, but not for the first without a split. It is deferred with
  "this chorus only".

### principles m3: parts made from another's line are not rollable apart. **Agree; it falls out of the data.**

`RiffTwin` and `Solo` draw nothing in a section (`HasNotesOfItsOwn`, `Rmg.Core/Songs/TrackRole.cs:41`;
`C/SectionGenerator.cs:780-790`), and expression draws the twin as the riff (`DrawsAs`, `C/SongDecisions.cs:156`). So
no section stream is tagged `Part(RiffTwin)`, and the page offers dice only for (address, concern) pairs that have a
tagged stream.

The resolver maps a part address through `role.Source()` (`TrackRole.cs:50`), so the twin's row rolls the riff, and
the page says so. Two more cases follow their sources:
- the hook intro is copied from the chorus's notes after assembly (`C/SongStages.cs:827-`), so it follows the chorus;
  its dice route to the chorus;
- doublings are appearance-keyed arrangement devices (`LineDoubling`, `TwinTimbres`), rolled with the arrangement.

### scope M2: fills and appearance-keyed streams in phase 2. **Agree for fills and for appearance-keyed streams under a section roll. Defer per-appearance addresses.**

With `SongStreams` and the tag table, an appearance-keyed member tagged, say, `KeyChange → Harmony` is rolled by
"other chords in the chorus" at every chorus appearance, at no extra cost (§2.1, "an address covers what is under
it").

A fill take is one point (`FillGenerator.cs:131`). Its address is (appearance index, offset in 1/96 beats)
(`Rmg.Core/Songs/SongMap.cs:114-118`): the index, not the appearance key, so it is stable only under the pinned form.

The engine side of "this chorus only" (an address with `Times`) is free. What is deferred is its page and its owner
question, as principles m7 says.

### scope M3: pattern rolls per letter in phase 2. **Agree.**

Bar seeds are `Derive(Derive(seed, track), letter)` from one `GenerateSeed()` of the part's stream
(`C/PatternGenerator.cs:72-76`). The drums use the same function through `GenerateBars(context=Drums stream)`
(`C/SectionDrumGenerator.cs:258`, `PatternGenerator.cs:64`).

A take point inside `DrawSeeds`, keyed (section, role, letter), rolls that letter's bars and nothing else of the part,
with 0 songs changed. `DrawSeeds` gets a `Func<int track, int letter, ulong, ulong>` from its two callers.

The real cost is elsewhere:
- **The view must carry each part's letters.** They are stored nowhere today (feasibility minor 2). The scheme is
  per part: the riff has its own (`:835`), a melody letter may borrow another's rhythm (`Borrowed`), a hook's scheme is
  unvaried, and the drums use the section's.
- **Spill.** A melody letter that borrows another letter's rhythm follows the letter rolled (feasibility minor 11).
- **Drums.** A letter take on the drums is all drums' letter. A per-drum letter would need the address to carry the
  drum (the group, `DrumGroups.GetDrum`), never the track number. It is possible but not offered in phase 2.

### The bar-pattern seeds: the facts hold

The seed is drawn once per part per section, then derived per letter. Repeats of a letter share it. Per-note draws key
off `NoteKey` from the bar seed (`C/LinePattern.cs:331, 496-500`). The bar's feel change and the drums' accents derive
from it (`PatternGenerator.cs:172, 237`). So a letter take moves exactly what a letter is.

## 2. The design

### 2.1 One mechanism: a take table consulted where a seed is made

```
enum Concern { All, Shape, Harmony, Drums, Arrangement, Fills, Part }   // Part's role is in the place
record TakePlace(int? Section, int? Times, TrackRole? Role, int? Letter, long? Offset);
record Take(Concern Concern, TakePlace At, long Number);
sealed class Takes { ulong Apply(ulong seed, Concern concern, TakePlace place); }   // identity when empty
```

**Matching.** An entry covers a stream if both hold:
- its concern is `All` or equal to the stream's;
- every field its place sets equals the stream's place.

**Choosing among entries.** Of the covering entries, the most specific wins: first by concern (a named concern over
`All`), then by place (more fields set).

**Applying.** `Apply` returns `T(S, winner)`, or `S` when there is no winner. A `Part` entry without a `Role` is
rejected by `Check`.

**Where `Apply` is called.** Exactly at these points:

| # | Point | Place passed |
|---|---|---|
| 1 | `SectionGenerator.StreamSeed(id, member)` (`:217`), for members whose tag has no place | `{Section=id}`, plus the tag's role if role-fixed |
| 2 | `SectionGenerator.Stream(id, member, place)` (`:214`), after `Derive(raw, place)`, for placed members | the role of the track (`PitchedTracks`, `CalmArpeggio`, `ArpeggioOrder`; the drum members `DrumTracks`, `DrumStrokes`, `DrumRoles`, `DrumPresence`, `DrumBindings`, `DrumFeels` give `Role=Drum`); `Unconventionality` places by facet and adds no field. The drum generator's two delegates (`:98`) are these same methods. |
| 3 | `SongStreams.Stream(member[, place[, other]])` | the tag's place kind decides the field: `Section` → `Section`; `Role` → `Role`; `Track` → `Role` by the static role of the track (`SongTracks`' constant track numbers, drums by `DrumGroups`); `SongPart` / `Facet` / `Effect` / none → no field |
| 4 | `SongStreams.Appearance(member, played, index[, other])` | `{Section=played[index], Times=timesBefore}` |
| 5 | `PatternGenerator.DrawSeeds` per (track, letter) | `{Section, Role, Letter}` |
| 6 | `FillGenerator.Generate` per line | `{Section, Times, Offset}` from the line's appearance |
| 7 | `BarStateGenerator.Generate`'s four melody sub-streams | `Part(Melody)` at `{Section}` |

**An address covers what is under it.** A roll at the chorus reaches:
- the chorus's section streams;
- the section-keyed song streams at its id;
- the appearance-keyed streams at every chorus appearance;
- the fills and letters inside it.

Each of these is reached through its own tag's concern. Nothing else is reached, because every point applies a take
only to a place that its entry covers.

**The tag table** is data beside each enum: `SectionStreams.Tags` (75 entries) and `SongStreams.Tags` (158), each
`(Concern, TrackRole? fixedRole, PlaceKind)`.

**Rule tests:**
- every enum member has a tag;
- every placed call's kind matches its tag, checked by a recording `Takes` on 64 songs: section places are ids of the
  form, track places are track numbers, and a placeless member is never given a place;
- **locality:** with one take, the set of (member, place) streams whose seed differs from the plain song's is exactly
  the set its entry covers. Read off the same recorder: it is the "changes no stream seed outside its address and
  concern" rule of principles M4. The note-level spill stays a calibration.

### 2.2 The concern taxonomy as data

| Concern | Section members | Song members (place kind) |
|---|---|---|
| **Shape** (what every part of the section hangs on) | `Unconventionality` (by facet), `Length`, `PhraseScheme`, `SectionState`, `SectionPool`, `Feel`, `Form`, `Breakdown`, `Course`, `Loop`, `VerseOverRiff` | `SectionMeter`, `SectionPhrases`, `SectionPhraseBars`, `ShortBars` (Section) |
| **Harmony** | `Scale`, `HarmonicRhythm`, `Home`, `Progression`, `NamedProgression`, `Turnaround`, `CadenceRaise`, `DominantChords`, `ChordScales`, `ChordOwnScales`, `Mediants`, `MinorMediants`, `HeldHome`, `PassingChords`, `Vamp`, `Planing`, `PlaningModes`, `ChordPool`, `DeceptiveCadence`, `CadentialSixFour`, `BarStates` (less its melody sub-streams) | `KeyChange`, `KeyPreparation`, `SectionKey`, `MelodyChords`, `LineChords`, `BlockHarmony`, `Reharmonisation`, `Suspensions`, ... (Appearance or Section) |
| **Drums** | `Drums`, `Kit`, `KitCompanion`, `Percussion`, `TimeFeel`, and by track `DrumTracks`, `DrumStrokes`, `DrumRoles`, `DrumPresence`, `DrumBindings`, `DrumFeels` | `DrumMarks`, `HatRolls`, `DrumSolo*` (Appearance) |
| **Fills** | none | `Fills` (song: the drummer and every line), `FillFeet` (Section), the line point (§2.1, #6) |
| **Arrangement** | `Arrangement` | `Solos`, `SoloTrades`, `LineDoubling`, `TwinTimbres`, `LateEntries`, `StopTime`, `Drops` ... (Appearance) |
| **Part(role)** | role-fixed members (B1 list); `MelodyBusyness`; by track `PitchedTracks`, `CalmArpeggio`, `ArpeggioOrder`; the bar states' melody sub-streams | `SoloLines`, `SoloChords`, `SoloMotifs`, ... → `Part(Solo)` (Appearance) |
| **Song** (not rollable below the song) | `-1` register freedom shift (`:95`) | everything song-wide without a section place: `Common`, `Dynamics`, `Harmony`, `PartTracks`, `PartFeel`, `Drums`/`DrumStrokes`/`DrumRoles` by drum track, `Arpeggio*` vocabulary, `Soloist`, `DrumCoverage`, ... |

**Shared streams, and how each is handled:**
- **`BarStates`.** Split for rolling at its inline sub-derivations; no song changes. A chord roll keeps the melody's
  contour, as model 5 promises.
- **`Arrangement`.** Rolled as one unit.
- **`Dynamics`** (the song's energy, then every section's, drawn in sequence: `C/SongDecisions.cs:264-269`). No
  per-section energy roll. A split would change every song, and a given energy (phase 3) serves the user better. Song
  only.
- **`Common`** (key, tempo). Song only. That is outside this cluster; plan model 4 stands.
- **`DrumCoverage`, the length lean, late entries, the soloist's solo.** These are cross-section reads, not shares.
  They stay as spill, measured (feasibility M1, principles M4).
- **`PartTracks`** (instrument, register, level of a part, chosen "apart" from the parts picked before it:
  `C/SongTracks.cs:115-124`). Tagged Song in phase 2, so a part roll keeps its instrument; see Q1. Rolling it would
  move other parts' instruments through `Apart`.

**No phase-2 roll needs a stream split.** Every split above is either free (an inline sub-derivation) or declined.

The table's exact rows for the ~130 device song streams are filled in the step that adds `SongStreams.Tags`. The rule
is the stream's subject: a pitched line's device goes under its part, the drums' under drums, a chord device under
harmony, who plays when under arrangement, and anything without a section or appearance place under Song.

### 2.3 The user's rolls on the mechanism

| Roll | Entry | Points reached | Songs changed (no edit) | Cost |
|---|---|---|---|---|
| Another melody, bass, riff, ... in this section | `(Part, {Section, Role})` | #1 role-fixed, #2 `PitchedTracks`, #5 its letters, #7 for the melody | 0 | cheap |
| Other drums here | `(Drums, {Section})` | #1, #2 drum members, #5 drum letters, #4 drum devices at its appearances | 0 | cheap |
| Other chords here | `(Harmony, {Section})` | #1 harmony members, #3/#4 harmony devices at its id and appearances | 0 | cheap; spills by design into lines over the chords and later voicings |
| Another arrangement (rests, texture, solos, doublings) | `(Arrangement, {Section})` | #1 `Arrangement`, #4 | 0 | cheap |
| Another shape | `(Shape, {Section})` | #1, #3 section meters and phrases | 0 | cheap to build; spills widely (plays lean, coverage); offered only inside "the whole section" in phase 2 |
| The whole section | `(All, {Section})` | all of the above | 0 | cheap |
| Another fill here | `(Fills, {Section, Times, Offset})` | #6 | 0 | one point; the view must list fill lines |
| Another bar pattern (letter) | `(Part, {Section, Role, Letter})` | #5 | 0 | one point; the view must carry letters per part |
| A part across the song | `(Part, {Role})` | the same as a part in a section, in every section; not `PartTracks` (Q1) | 0 | cheap |
| Fills across the song | `(Fills, {})` | #3 `Fills` member | 0 | cheap |
| This chorus only (later) | `{Section, Times}` | #4 and #6 | 0 | engine free; page and Q3 deferred |
| A section's energy | none | `Dynamics` is shared in sequence | split: every song | declined; give it (phase 3) |

### 2.4 What a broader roll does to narrower takes

Two cases, both reproducible, because a take is pure in (seed, edits):

1. **The same point** (a section `All` take with a melody take in the same section, or a song-wide bass take with the
   chorus rolled). The more specific concern wins at each stream, so the melody keeps its own draws while the rest is
   rolled, and it is sung again over the new chords. This is the plan's "keep this while I roll the rest" without a
   lock, and it follows CLAUDE.md's "a choice is its deepest layer's".
   - To keep the song's *own* melody under a section roll, the page writes a melody take 0 entry. `Check` accepts take
     0 only where a broader entry covers it, and drops it otherwise (principles m4's canonical list).
2. **A nested point** (a letter take under a part roll; a fill take under a song-wide fills roll). The narrower point
   derives from the broader stream's output, so the take composes: it survives as an entry, but it now means "the
   n-th other bar of the new part".
   - Recommendation: when a broader take changes, the page drops the narrower entries nested under the same concern,
     with undo, because the user asked for a new whole. Entries of other concerns stay (case 1).

## 3. Size

| Step | Work | Songs changed |
|---|---|---|
| 1 | `Takes` (entry key, `TakeDomain`, matching), points #1-#2, `SectionStreams.Tags`, the tag rule and the collision rule (with the `Seeds.Derive` recorder) | 0 |
| 2 | `SongStreams` replacing the static `CreateStream` (33 calls), the 3-argument `Stream` and `AppearanceStream` (35 + 6 solo sites), `SongStreams.Tags` (158), the place-kind rule | 0 |
| 3 | Points #5-#7 (letters for pitched and drums, fill lines, melody sub-streams), each with a rule that only its bars or fill change | 0 |
| 4 | The locality rule on the stream recorder, and the spill calibration report (64 songs, roll on and off, by cause) | 0 |
| 5 | Resolving edits to takes: section by id under the pinned form, role through `Source()`, fills by appearance index and offset, orphans, `Check` (take 0, duplicates) | 0 |

That is **5 steps** for the engine half of rolls, perhaps 6 if step 2 is split for review. The view's letters per part
and fill lines are about 1 more step in phase 1's view. The page is not counted here.

## 4. Guesses (not verified)

- `TimelineEdits.Hit` draws nothing from the fills' shared context: it builds fixed-velocity states. If it does draw,
  fills are sequentially coupled through `_context` and a fill take moves later lines' hits. Step 3's rule settles it.
- `LineRegister` and `MelodyPhraseEnd` are read by other lines than the melody (6 files name them). If the bass or
  counter-melody reads the contour, a melody roll moves them slightly; that is spill, measured.
- Some `SongStream` members are used with two place kinds: `Drums` is used both bare and by track
  (`C/SongDecisions.cs:204, 209`), so the tag needs a kind per arity. The place-kind rule finds the rest.
- The hook intro's section, if drawn under its own id, has section streams the quote overwrites, so its own dice would
  roll nothing heard. It is routed to the chorus here; the intro's id handling was not read.

## 5. Owner questions

1. **"Another bass for the whole song":** its lines only, keeping its instrument and register (planned), or also its
   sound (`PartTracks`), which can move other parts' instruments?
2. **A broader roll over narrower takes:** drop the nested ones (planned) or keep them as "take n of the new"?
3. **Per-drum rolls** (only the kick, only the hats), at no corpus cost: wanted in phase 2, or later?
4. **A section's energy rollable** would change every song (a stream split). Is giving it enough (planned)?
