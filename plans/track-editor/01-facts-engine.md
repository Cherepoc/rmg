# Track editor: ground truth, engine half

Read from the code at `fe19afbe` (13 Dec 2026). Paths are relative to the repo root; `C/` = `Rmg.Core/Composition/`.
Facts only; anything inferred rather than read is in "Not verified" at the end.

## 1. Pipeline: seed + `SongOverrides` to MIDI

Entry: `SongGenerator.GenerateSong(seed, overrides, skipped, observe, cancellation)` (`C/SongGenerator.cs:64`).

1. `overrides.Check()` validates every given value (`C/Unconventionality.cs:173-205`).
2. **`SongDecisions.Draw`** (`C/SongDecisions.cs:166-640`, called at `C/SongGenerator.cs:70`) decides everything
   before assembly, in this order (each from its own stream, see section 3):
   genre (given or `Genre.None`) → unconventionality base and 9 facets (`:176-179`) → `genre.AtSong` → mood
   (`:186-188`) → `genre.AtMood` → absent parts (`:198`) → pinned drum parts (`:201`) → **tracks and instruments**
   (`SongTracks.Create`, `:203`) → harmonic unconventionality, scale (`:228-229`) → song feel (`:232`) → song state map
   (`:234`) → melody busyness → meter (`:241`) → tempo band (`:246`) → common state: key and tempo (`:250`,
   `CreateCommonStateMap` `:657-669`) → length target (`:255`) → **form/structure** (`SongForms.Generate`, `:260`) →
   song and section energies (`:264-269`) → drum job (`:275`) → whether it departs its time (`:279`) → course readers
   → each chord part's arpeggio vocabulary (`:287`) → `SectionGenerator` built (`:297`) → `SongFormGenerator` (intro,
   ending, drops plan, `:317-333`) → section meters, phrases, phrase bars (`:335-356`) → swing, waltz (`:359-362`) →
   hook/entries intro fix-ups → every section's drums + `DrumCoverage` (`:377-385`) → last repeat chance, plays lean
   for a length (`:393-405`) → **sections generated once each** (`generateSection`, cached, `:407-411`) →
   improvisation (`:413`) → fading/last repeat → `played` list (`:420`) → breakdown chorus → late entries (`:441`) →
   head-out → **solos** drawn per appearance (`:477-512`) → **every appearance** made by `GeneratedSection.Appear`
   (`:518-560`) → soloists (`:574-610`) → short bars (`:617`) → **assembly** `formGenerator.Assemble` (`:619`) → song
   effects (`Expression.DrawSound`, `:624`).
3. Assembly result `SongAssembly` (`C/SongFormGenerator.cs:860-869`): `Map` (SongMap), `Blocks` (one timeline per
   intro/appearance/ending), `Lines` (fill lines), `Edits` (`TimelineEdits`, form's clears/cuts/stops), `SongState`,
   `Drops`, `FilteredDrops`, `Builds`. The draft starts as `form.Edits.ApplyTo(form.Blocks.Unroll())`
   (`C/SongGenerator.cs:74`): a flat per-track timeline of the whole song.
4. **`SongStages.Run`** (`C/SongStages.cs:907-925`) applies the 50 stages of `SongStages.All` (`:216-268`) in order,
   each `(SongDecisions, SongDraft) → SongDraft`. `SongDecisions` is read-only to them; `SongDraft`
   (`C/SongStages.cs:17-118`) carries the timeline, then the notes, and hand-offs (runs, chains, figures,
   polymeters, held spans, instrument plan, doublings, expression plan, reharmonisation plan, stopped spans).
5. After the stages: drum kit, reverb room, insertion effect drawn (`C/SongGenerator.cs:79-95`) and `new Song(...)`
   with `SongDraws` (`:97-100`).
6. Render: `Render.RenderSong(song, mix)` (`Rmg.Core/Rendering/Render.cs:94`) → `RenderedSong.Write` (MIDI). `SongMix`
   (`Rmg.Core/Rendering/SongMix.cs:13`) is render-only: volume, per-part instrument/volume/pan, per-drum-group volume.
   The MIDI carries a label text event and a marker "Key Mode: Chord" at every chord change (`Rmg.Core/Midi.cs:362-363`,
   from `SongHarmony.Of`, `Render.cs:318`).

### Stages (`C/SongStages.cs:216-268`), in order

`Skip` = `CanSkip` (a test/listening run may leave it out; `SongGenerator.SkippableStages`, `C/SongGenerator.cs:51`).
Stages 1-33 edit **state** (before the Realizer); 34 is the **Realizer**; 35-50 edit **notes**.

| # | Stage | Skip | What it decides / does |
|---|---|---|---|
| 1 | Key changes | no | Key changes (lift for a last chorus, a section's own key), section tempos, tempo ramps, rubato, chains of chords into a key change; merges song state, common state, swing (`:276-322`) |
| 2 | Reharmonisation | yes | Plans which later appearance's chords may be substituted; decided under the melody in "Lines" (`:331`) |
| 3 | Inner lines | yes | Chromatic line inside a held chord (cliché), as state (`C/InnerLines.cs:53`) |
| 4 | Polymeter | yes | A section's figure run across bar lines, per section (`:382`) |
| 5 | Instrument plan | no | Every pitched part's instrument per appearance (`InstrumentsOverTime.Plan`, `:695`) |
| 6 | Feel turns | yes | Section course's time-feel reader: half/double-time bars by course (`C/SectionCourses.cs:72`) |
| 7 | Figures | yes | Players' figures (ground, backbeat, riff, claves, chords, bass, time, comp) in place of own rhythm (`C/Figures.cs:333`) |
| 8 | Arpeggio slots | yes | Arpeggio figure slots fitted to hand/strings (`C/ArpeggioSlots.cs:21`) |
| 9 | Broken pulse | yes | Broken chord played in a steady pulse where its own rhythm is too sparse |
| 10 | Mutations | yes | Drum groove mutating (shift/drop/double/ratchet hits) |
| 11 | Suspensions | yes | Suspension inside a held chord (`C/InnerLines.cs:72`) |
| 12 | Fills | no | Drum fills at every form line, kick-outs, runs handed to lines (`:424-453`) |
| 13 | Lift cues | yes | Hi-hat opening/snare head into a louder section (`:456`) |
| 14 | Drum solos | yes | Drum solo turns (`C/DrumSolos.cs:232`) |
| 15 | Lines | no | Places melody, bass, counter-melody, riff over the whole song; their walks/fills with drum runs; reharmonisation decided under the melody (`:465-499`) |
| 16 | Walk-ups | yes | Bass walk-ups (`:507`) |
| 17 | Doubling | yes | Who doubles whom where (`LineDoubling.Plan`, `:531`) |
| 18 | Call and response | yes | Verse call/answer split (`C/CallAndResponse.cs:21`) |
| 19 | Line chords | yes | Riff landing on a chord; melody double stops (`:584`) |
| 20 | Chugs | yes | How a chugging riff plays its chords (`C/Chugs.cs:19`) |
| 21 | Octave up | yes | Last heavy return's melody an octave up (`C/OctaveUp.cs:27`) |
| 22 | Doubled lines | no | Copies the doubled lines after the line edits (`:563`) |
| 23 | Octave lines | yes | A line in octaves by its own part (`:577`) |
| 24 | Pedal | yes | Section pedals, pedal into key change (`C/SectionPedals.cs:21`) |
| 25 | Solos | yes | Every pitched solo's line (`:593`) |
| 26 | Solo answers | yes | Solo part answering (`:619`) |
| 27 | Instrument choices | no | Instrument switches per note (`:718`) |
| 28 | Bass under a driven riff | yes | Bass follows a driven riff (`:676`) |
| 29 | Articulation choices | yes | Parts' articulations chosen as state before notes (`Articulations.Choose`) |
| 30 | Expression choices | no | Song and parts' expression plan (tone, tape, pinch, bends) (`:645`) |
| 31 | Filtered drops | no | Filter closing on a filtered drop's bar (`C/MixFilter.cs:39`) |
| 32 | Mix filter | yes | Mix filter devices (`C/MixFilter.cs:45`) |
| 33 | Rootless voicings | yes | Where a bass sounds, which rootless chords leave the root to (`C/RootlessVoicings.cs:19`) |
| 34 | **Notes** | no | `Realizer.Realize` + `form.Edits.CutNotes` (`:641-642`) |
| 35 | Drum marks | yes | Drums marking the form (when `DrumJob.Marks`) |
| 36 | Stop time | yes | Band hits first beat, rests the bar (`C/StopTime.cs:147`) |
| 37 | Pushes | yes | Chord changes pushed an eighth early |
| 38 | Hat rolls | yes | Trap hi-hat rolls (`C/HatRolls.cs:81`) |
| 39 | Ghosts | yes | Snare ghost notes (`C/Ghosts.cs:52`) |
| 40 | Drum ornaments | yes | Flams in fills, drags into backbeats (`C/DrumOrnaments.cs:48`) |
| 41 | Instruments | yes | Notes played on the planned instruments (`:812`) |
| 42 | Ornaments | yes | Grace notes, turns, trills on melody/counter (`C/Ornaments.cs:59`) |
| 43 | Articulation | yes | Notes' articulations played (`C/Articulations.cs:164`) |
| 44 | Surf drops | yes | Surf slide into a louder section (`C/SurfDrops.cs:43`) |
| 45 | Timing | yes | Pocket: laid back / rushing (`C/Pocket.cs:56`) |
| 46 | Kick-out bass | yes | Bass leaves with the kick (`:783`) |
| 47 | Expression | yes | Expression played on notes (`:873-896`) |
| 48 | Hook intro | yes | Copies the first chorus's first phrase's **notes** over the intro (`:827-870`) |
| 49 | Silent start | yes | No silent opening (`C/SilentStart.cs:18`) |
| 50 | Risers | yes | Reverse cymbal into drops (`C/Risers.cs:26`) |

`StateTrace` records a `SongStage` entry after each stage with per-track event/note counts (`C/SongStages.cs:916-922`).
An `observe(stageName, draft)` callback exists but is `internal` (tests) (`C/SongGenerator.cs:64`).

## 2. Layers and state kinds

- **State** = `StateMap` (immutable sorted set of `IState`, `Rmg.Core/Events/StateMap.cs:12`), each state a
  `State<T>` of a `StateKind<T>`. Merging two maps aggregates same-kind states with the kind's aggregate function
  (`StateMap.MergeWith`, `StateMap.cs:226-260`).
- **Kind factories** (`Rmg.Core/Events/StateKinds.cs`): `CreateAdditive` (sum, `:82`), `CreateMultiplicative`
  (product, `:99`), `CreateLowestLayerWins` (`:130-155`), `CreateCollection` (concatenated, sorted if comparable,
  `:157`). `StateScope.Composition` (generation only) vs `StateScope.Render` (read by Realizer/Render)
  (`StateKind.cs:7-15`). `isShared` = every track must see the same (checked for per-track layers,
  `StateMapBuilder.cs:22-26`).
- **CreateLowestLayerWins**: values are `LayerValue<T>(Depth, Value)` (`StateKinds.cs:228`); aggregate keeps the
  set value of greatest depth; two different values at the same depth throw (`:144-150`). Depths: Song 0, Track 1,
  Section 2, BarPattern 3, Note 4 (`StateDepths`, `StateKinds.cs:194-205`).
- `CompositionStateKinds` (`C/CompositionStateKinds.cs`, 505 lines): 99 additive, 2 multiplicative, 14 lowest-layer-wins,
  3 collection kinds, plus nested families (`RhythmStateKinds`, `FillStateKinds`, `PeriodStateKinds`, `PoolStateKinds<T>`,
  `:335-505`). The 14 lowest-layer-wins: AccentScale/Top/Period/Phase, OrnamentStep, Arpeggio, ArpeggioOrder,
  ArpeggioRhythm, ArpeggioSlots, Colour, Articulation, Instrument, DrumRole, and the rhythm families' Feel (`:31-34,
  126, 230-247, 291, 295, 327, 402`). Core `StateKinds` adds DrumStroke and ScaleAlterations (`StateKinds.cs:51,63`).
  **Everything else (chord root, key offset, velocity, scale step, tempo...) is additive or multiplicative**: a deeper
  layer adds to, it does not replace, the value above.
- **Layer names** (trace labels only, `Rmg.Core/Events/Layers.cs`): Song, Section, Track, Section track, Drum group,
  Section drum group, Bar pattern, Progression, Section recurrence, Section arc, Song mood. A `StateMapBuilder(layer,
  perTrack)` builds a layer's map, drawing its generators from a given stream (`StateMapBuilder.cs:10-70`).
- **Where layers live physically**: a song's state is a `TrackEventStateTimelineMap<StateMap>`
  (`Rmg.Core/Events/TrackEventStateTimelineMap.cs:5`): a common `StateTimelineMap` (song-wide, e.g. tempo, key, chord
  changes) + per track an `EventStateTimelineMap` (state timelines over time + an event timeline whose events are
  `StateMap`s, i.e. notes-to-be with their own state). A track definition also carries a song-level `StateMap`. A note's
  effective state = its own event state ∪ its track's state at its position ∪ the definition's ∪ common, aggregated
  (`Realizer.GetNoteStates`/`Merged`, `C/Realizer.cs:59-75`).
- After assembly the timeline is flat: sections are not objects any more, only spans in `SongMap`; per-section state
  survives only as state values over positions.
- **Injecting a value as a layer**: mechanically `MergeStateMap`/`MergeStateTimelineMap`/`With` exist on all timeline
  maps (`EventStateTimelineMap.cs:123-131`, `TrackEventStateTimelineMap.cs:132-141`). For a lowest-layer-wins kind, a
  value at depth Note (4) would win over drawn ones (but equal depth with a different value throws). For additive
  kinds, merging adds: there is no "replace" except `StateMap.With(kind, value)` on a single map (used for key/tempo
  overrides, `C/SongDecisions.cs:666-668`). **No mechanism today injects state from outside below the song level.**
  The only outside inputs are `SongOverrides` (song-level), `Genre` (song-level pools/chances), `skipped` stages
  (listening server only, `Rmg.WebApi/Songs/SongEndpoints.cs:50`), and `SongMix` (render only).

## 3. Streams

- `Seeds.Derive(seed, long stream) = SplitMix64(seed + φ·(stream+1))` (`Rmg.Core/Probabilities/Seeds.cs:10-13`);
  `Seeds.Key(key, place)` the same for keys (`:19-22`). `GenerationContext` = Xoshiro256 (`GenerationContext.cs`).
  Streams are created fresh each call: two calls with the same key give the same sequence.
- **Song streams**: `SongStream` enum, 158 members numbered 1-165 (`C/SongGenerator.cs:163-331`), never renumbered.
  Forms: `Stream(s)` = Derive(seed, s); `Stream(s, place)`; `Stream(s, place, other)`
  (`C/SongDecisions.cs:123-129`, `C/SongGenerator.cs:104-113`).
- **Appearance key** = `Seeds.Key(sectionId, timesThatSectionPlayedBefore)` (`C/SongDecisions.cs:141`):
  `AppearanceStream(s, index[, other])` (`:135-138`), stable when an appearance is added before it.
- **Section streams**: section root = Derive(seed, `SongStream.Sections`) (`C/SongDecisions.cs:299`); a decision's =
  Derive(Derive(root, sectionId), `SectionStream`) [+ place] (`C/SectionGenerator.cs:208-220`). `SectionStream` has
  75 members (`C/SectionGenerator.cs:1542`).
- **Part streams**: pitched part in a section: `Stream(sectionId, SectionStream.PitchedTracks, trackNumber)`
  (`C/SectionGenerator.cs:794`) for its track state and bar-pattern seeds; drums of a section: one
  `SectionStream.Drums` stream for all drum tracks (`:331`). Song-level per part: `PartTracks`/`PartFeel` by role,
  `Drums`/`DrumStrokes`/`DrumRoles` by drum track (`C/SongDecisions.cs:203-221`), arpeggio vocabulary by track (`:287`),
  soloist by role (`:574+`), expression `PartSound`/`Expression` by track via `DrawsAs` (riff twin draws as the riff,
  `C/SongDecisions.cs:156`; `C/SongStages.cs` ExpressionChoices).
- **Bar patterns**: per track, one `GenerateSeed()` from the part's stream, then per letter of the phrase scheme
  `Derive(Derive(seed, track), letter)` (`C/PatternGenerator.cs:72-76`). A bar pattern's seed is stored as state
  `ValueSeed` (`C/CompositionStateKinds.cs:14`, `C/PatternGenerator.cs:219-220`). Each line note has `NoteKey` =
  Key(barPatternSeed, beat source, slot) (`C/LinePattern.cs:496-500`); per-note line draws (tension, goal, pedal,
  appoggiatura) derive from `NoteKey` (`C/LinePattern.cs:331`), so a repeated bar pattern repeats its notes.
- **Fills**: one song stream `SongStream.Fills`; the drummer and edits draw from it, then `lineSeed`; each line's fill
  is Derive(lineSeed, `map.PlaceKey(position)`) where PlaceKey = Key(**appearance index**, offset in 1/96 beats)
  (`C/FillGenerator.cs:124-133`, `Rmg.Core/Songs/SongMap.cs:114-118`). Section-keyed: fill feet by section id.
- **Appearance-keyed streams** (examples): key changes, section tempo, tempo ramps, rubato, solos/trades/rolls/twins/
  backgrounds/hits, solo lines/chords/motifs/pickups, solo answers, line doubling, twin timbres, block harmony, line
  chords, melody chords (`C/SongStages.cs`, `C/SongDecisions.cs:477-512`).
- **Appearance texture/rests**: first appearance = section's drawn rests; later = Derive(ArrangementSeed, appearance)
  and texture Derive(Derive(ArrangementSeed, appearance), 1000) (`C/SectionGenerator.cs:1331,1358`).
- **Reroll facts**: there is no reroll/salt input today. A stream's seed depends only on (song seed, stream number,
  keys). Changing one stream's seed changes that decision; whether others change depends on downstream reads:
  - a section-level stream (e.g. its `Progression`) changes that section's chords, hence its melody/bass/riff notes
    (they read the section's harmony state), the Realizer's chord voicing from there on through the song (voicing
    leads from the chord before across sections, `C/Realizer.cs:1-10`), and line placement after it (lines are placed
    as one line over the whole song, `C/LinePattern.cs:107-117`); sections that loop the first section's chords and
    lines (`LinesFrom`, `C/SectionGenerator.cs:364,420`; `GeneratedSection.LinesFrom`) change with the first;
  - a part's `PitchedTracks` stream in one section changes only that part's state and patterns in that section
    (its own stream per section and track), but its realized register can move later notes of the same line;
  - the drums of a section share one stream, so a drum-only reroll is per section, not per drum;
  - the fills stream is song-wide: rerolling it changes every fill; and fill keys use appearance index, so inserting
    an appearance moves the keys of every later fill;
  - section ids come from the form (`C/SongForms.cs:170-173`: "numbered in the order the roles first play"; intro/outro
    ids after, `:178-179`); a different form renumbers sections and so re-keys every section stream.
- Seeds are `ulong`, keys `long` (CLAUDE.md "Streams"); a new decision must take a new stream number so the corpus is
  unchanged (`CorpusFingerprintTest`).

## 4. `SongOverrides` (`C/Unconventionality.cs:136-206`)

| Field | Consumed at | How |
|---|---|---|
| `Genre` | `C/SongDecisions.cs:172` | `overrides.Genre ?? Genre.None`, then `AtSong`, `AtMood` |
| `Base` | `:176` | used as is in place of `DrawBase(Stream(Rhythm))` |
| `Facets` | `:178-179` | facets drawn around the base, then given ones `SetItems` over them (sections still stray ±, `Unconventionality.cs:83-86`; at 0/1 none, `:102-106`) |
| `Darkness`, `Intensity` | `:186-188` | mood drawn first, then replaced ("drawn when given too") |
| `Parts` | `:198` → `SongParts.DrawAbsent` (`C/SongParts.cs:74,87`) | given in/out over drawn; riff twin follows riff |
| `DrumPieces` | `:214-215` | pieces given make the setup and the drum set |
| `DrumSetup` | `:214` | over `DrumSetups.Pick` (not exposed by the web request) |
| `Scale` | `:228-229` | drawn, then replaced |
| `Meter` / `MeterOption` | `:241` | exact meter over draw; option index passed into `Meter.Draw` (groups' order drawn). Request exposes only `MeterOption` |
| `Length` | `:255-258` | target seconds; leans the form and every section's plays (`NearestLean`, `:395-405`) |
| `Key`, `Tempo` | `:657-669` | drawn in common state, then `With` replaced |
| `Swing` | `:359` → `Groove.Generate` | given amount |

The web request maps its steps to these at `Rmg.WebApi/Songs/GenerateSongRequest.cs:213-227`. "Used as given" is
implemented by drawing the value from its own stream anyway (or skipping a stream nothing else uses) and replacing
it, so no other stream's draws move. `SongReport` marks each as given or drawn (`Drawn<T>(Value, IsGiven)`,
`Rmg.WebApi/Songs/SongReport.cs:112`). All overrides are **song-level**; none addresses a section, part, bar or note.

## 5. Structure and addressing

- **Sections**: `SongStructure(SectionIds, Roles, Pass)` (`C/SongForms.cs:47`): `SectionIds` is the form as a list of
  ints, `Roles` id→`SectionRole` (Free, Verse, PreChorus, Chorus, Bridge, Intro, Outro, PostChorus; `C/SongForms.cs:7-24`).
  Conventional form: one id per role, numbered by first appearance (`:172-173`); free form: ids from
  `SongStructureGenerator` with role Free (`:167`). `played` = form + optional last repeat + fade repeats
  (`C/SongDecisions.cs:420`).
- **A returning section is the same section**: `generateSection` is cached by id (`C/SongDecisions.cs:407-408`), made
  once where it first plays; every appearance is `GeneratedSection.Appear(...)` (`C/SectionGenerator.cs:1311-1399`):
  same harmony, drums and patterns; per appearance redrawn: rests/texture (from `ArrangementSeed` + appearance), energy
  step, solo, late entries; lines re-placed with improvisation growing by place (`Appear(int, double)`, `:1401+`,
  `SectionLine.Place`). Later stages vary appearances further (key lift, reharmonisation, stop time, pushes...).
- **Section pattern**: a section's pattern = `Meter.PatternBarCount = PhraseBars × Phrases` bars
  (`C/Meter.cs:124-161`), played `Plays` times (`GeneratedSection.Plays`). Within it a `PhraseScheme` of letters
  (e.g. AABA) (`C/PhraseSchemes.cs:13-55`): bars with the same letter share bar-pattern seeds, so bars repeat; a riff
  has its own scheme, a melody's letters may borrow another's rhythm (`C/SectionGenerator.cs:833-845`). A melody plays
  question and answer across plays (`:1405-1425`).
- **Map** (`Rmg.Core/Songs/SongMap.cs`): `SongMap(Meter, IntroSpan, Sections: SectionSpan[], EndingSpan)` (`:13`);
  `SectionSpan(SectionId, Start, Duration, Meter, Cut)` (`:239`) with `Bars`, `Phrases`, `Patterns` spans;
  `Place(Bar, PatternBar, Beat, Meter, PatternBeat)` (`:186`); `TimesBefore` (`:104`); `PlaceKey` (`:114`);
  `PatternPlaceKey` (`:124`). Positions are doubles in beats.
- **Tracks**: fixed numbers for pitched parts: Chords 4, Melody 5, Bass 6, Pad 7, CounterMelody 8, Riff 9, Rhythm 10,
  RiffTwin 11, Solo 12 (`C/SongTracks.cs:15-23`); drums one track per drum definition, fixed number per drum
  (`C/DrumGroups.cs:203-206`). `TrackRole` enum (`Rmg.Core/Songs/TrackRole.cs`): Chords, Melody, Bass, Pad,
  CounterMelody, Drum, Riff, Rhythm, RiffTwin, Solo. Code asks the role, never the number (CLAUDE.md).
- **Drums**: `DrumGroups` Kick, Snare, Timekeepers, Toms, Accents, Percussion, Calls (`C/DrumGroups.cs:50-173`);
  `DrumRole` Ground, Backbeat, Time, Colour (`C/DrumRoles.cs:19-32`), a lowest-layer-wins state, song-drawn and moved
  per section by energy; `DrumPieces` named for requests (`C/DrumPieces.cs:9-15`).
- **Stable identifiers that exist**: song seed (ulong, Base62 on the page); section id (int, stable only for the same
  form); appearance index and `AppearanceKey(sectionId, timesBefore)`; track number / `TrackRole`; bar via
  `SongMap.PlaceOf`; bar-pattern seed (`ValueSeed`) and letter index within a section; `NoteKey` per line note;
  `PlaceKey` (appearance index + offset). No GUID-like ids for patterns, bars or notes.

## 6. Trace and what reaches the client

- `StateTrace.Start(explains)` (`Rmg.Core/Events/StateTrace.cs:120`) records, in the current async flow,
  `StateTraceEntry(Point, Track, Section, Bar, Position, StateMap, Phrase, Value)` (`:23-32`). Song-wide entries use
  `Track = -3` (`:132`), section-wide `-2` (`C/SectionGenerator.cs:16`). `explains: true` records each layer's
  contribution (`StateContribution`) and makes generation "several times slower" (`:116-119`). Off by default.
- `TracePoints` (`C/TracePoints.cs`, `internal`): 152 named points, each documenting its typed `Value`; tests read
  `Value` not text (CLAUDE.md). Examples: SongForm (SongStructure), Progression (int[] degrees), HarmonicRhythm,
  SectionHome, SectionScale, Arrangement, Texture, Solo, AppearanceEnergy, KeyChange, SectionTempo, Polymeter,
  KickOuts, SongStage, ArpeggioVocabulary.
- `SongDraws` (`Rmg.Core/Songs/SongDraws.cs`): unconventionality+facets, parts, drum setup, drum pieces, scale, swing,
  kit, room, insertion, appearances (role, soloists), mood, tempo. Always on `Song.Draws`.
- `SongDescription` (`Rmg.Core/Songs/SongDescription.cs`, built by `SongDescriptions.Describe/Of` from the trace,
  `C/SongDescriptions.cs:16-25`): seconds, bars, bpm, time signature, feel, swing, key, key changes, facets, parts and
  instruments, drums, intro, ending, per section (place, name, bars, energy, density, key/meter/bpm/feel if different,
  drums, texture, parts, soloists, chords as numerals+names, fastest run), melody range/density.
- `SongHarmony.Of` (`Rmg.Core/Songs/SongHarmony.cs`): chord at every change with key/mode, written into the MIDI as
  marker events.
- **Sent to the page today**: the MIDI (with harmony markers and a label) and the `X-Song-Settings` header =
  `SongReport` JSON (`Rmg.WebApi/Songs/SongEndpoints.cs:168`, `SongReport.cs:30-108`): unconventionality, facets,
  parts (plays, channel, double/riser channel, level, instrument, pan), drum pieces/groups, tempo, key, meter, mode,
  swing, length, darkness, intensity, seconds, and **sections** (start seconds, role, soloists). Also `X-Song-Seed`,
  `X-Song-Version`, `X-Genre-Key`. `SongDescription` only via admin `GET {Admin}/api/songs/describe`
  (`Rmg.WebApi/Admin/SongDescriptionEndpoints.cs:9,54`). Nothing else of the trace (progressions, patterns, per-part
  decisions, stream keys) reaches the client.

## 7. Cost

- CLI, Release build, this machine (WSL, sequential, one core), seed 1A: 1 song 1.87 s wall (process start + JIT
  included); 20 songs 4.56 s; 100 songs 13.9 s → **about 0.12-0.14 s per song warm**, generation + render + MIDI write.
  MIDI ~30 KB per song.
- Server measures per request (`SongEndpoints.cs:91-99`, logged to analytics `songs.make_ms/render_ms`). Local
  `Rmg.WebApi/state/analytics.db`, last 200 songs (versions 0.6-0.7, Oct 2026, dev server): make p50 315 ms, p90 1285
  ms, max 2.5 s; render p50 20 ms, p90 81 ms; ~2500 notes median.
- Server concurrency: `SongQueue(running, waiting, waitingPerClient)` (`Rmg.WebApi/Songs/SongQueue.cs:13`), cancellation
  between stages and sections.
- A trace with `explains: true` is several times slower (`StateTrace.cs:116-119`); `explains: false` is what
  `SongDescriptions.Describe` uses.
- Generation is all-or-nothing: no partial regeneration, no cache of `SongDecisions` or drafts between calls.

## 8. Genre and the catalogue of choices

- `Genre(Choices: name → option → ByConvention)` (`C/Genre.cs:96`). A choice is `GenreChoice(Name, Label, Kind,
  Options)` (`:69`) of kind Pool, Chances, Values or Range (`:8-35`). Draws ask `genre.Pool<T>(choice)`,
  `genre.Chance(choice, option)`, `genre.Range(choice, conventionality)`, `genre.Shift(...)` (`:114-275`) and weigh with
  `ByConvention.Weigh(options, conventionality, pool)` (`Rmg.Core/Probabilities/ByConvention.cs:44-79`); `ByConvention(
  Plain, Tuned, Wild).At(u)` interpolates by conventionality (`:19-35`). A pool naming one option plays it always; an
  option a pool leaves out never plays (`Genre.cs:10-15`).
- `GenreChoices.All` (`C/GenreChoices.cs:981-993`): **189 choices** = 141 named song-wide ones + 8 instrument pools
  (one per pitched part) + Kit + Parts, DrumSetup, DrumPieces + 11 rhythms (per `RhythmPart`: Melody, Chords, Bass,
  Pad, CounterMelody, Riff, Rhythm, Ground, Backbeat, Time, Colour) + 8 figures (per `FigurePlayer`) + 2 part arpeggios
  (Chords, Rhythm) + 11 part feels + 4 drum roles. `Devices` = every Chances choice and every pool with a "none" option
  (`:1000-1001`). The page groups by name families "instrument.", "drumRole.", "rhythm.", "feel." (`:3-8`).
- Order in `All` roughly: tempo/length/mood → meter/feel/swing → scale/chords/voicing/arpeggio → progression devices
  (root motion, degrees, cadences, chord scales, harmonic rhythm, turnaround, passing, planing, pedal, loop) → lines
  (line scale, range, sung, ornaments, bass) → sound (effects, bends, articulation, levels) → drums (pins, hat rolls,
  ghosts, rudiments, pocket, fills, kick-out) → form devices (drops, mutation, filter, breakdown, stop time, pushes,
  key changes, hook, riff, solos) → intro/ending → mix (echo, room, insertion, pan) → form (forms, section length,
  phrases, texture, course) → polymeter, call and response, doubling... → per-part families.
- `GenreChoiceDescriptions` (`C/GenreChoiceDescriptions.cs`): one or two sentences per choice for the genre editor.
- A genre is **song-wide only**: it shapes every section's draws alike; it cannot say "this section" or "this part's
  pattern". It is the existing way to force a choice (pool of one / chance 0 or 1).

## 9. Cascades and cross-reads an editor meets

- Decided after assembly as stages (section 1 table): fills (from `form.Lines`, energies, stop time and drum solos),
  lift cues, stop time and ensemble hits (phrases computed lazily on `SongDecisions`, `C/SongDecisions.cs:67,87`),
  pushes, ghosts, hat rolls, surf drops (planned lazily on `SongDecisions`, `:90-99`), doubling, call and response, hook intro, key changes, section tempos.
  `Holds` (`C/SongStages.cs:109-196`) make later stages keep out of spans earlier ones claimed (fill, stop, solo,
  cut, call/answer, kick-out, build, polymeter, final chord, cadenza).
- One part reading another's result: lines walk with the drums' fill runs (`C/SongStages.cs:479-485`); the counter-melody
  avoids where the melody walks; reharmonisation decided under the placed melody (`:481`); riff twin = riff's notes
  moved (`TrackRole.RiffTwin`); doublings copy a source's line; hook intro copies the chorus's notes; bass under a driven
  riff; kick-out bass follows the kick; rootless voicings read where the bass sounds; drums bound to a lead
  (`GeneratedSection.Bindings`); section texture keeps harmony (`Arrangement.KeepingHarmony`).
- Song-level dependencies at decision time: form ← length, tempo, meter; section plays ← length lean over all
  sections; drum coverage spreads every song drum across sections (`DrumCoverage.Cover`, `C/SongDecisions.cs:379-385`);
  appearance energy ← place in the song; late entries ← all energies; solos ← section facets and parts present;
  every looping section ← the first section's harmony and lines.
- Realizer (`C/Realizer.cs:28-56`) realizes every track over the whole song in order: chord voicings lead from the
  previous chord across sections; lines are placed before it (`LinePlacement`). Changing anything earlier can move
  registers later.

## What an editor could hook into (facts)

- `SongOverrides` already carries song-level values "as given" with stream isolation; `SongReport` already reports
  given vs drawn per value.
- `Genre` already overrides any of 189 named choices song-wide, and is sent by the page and stored (`X-Genre-Key`).
- Every pre-assembly decision is a value on `SongDecisions` or `GeneratedSection` (records with `with`), and most are
  traced with a typed `Value` (152 trace points), so they can be listed per song, per section, per appearance.
- Streams are keyed by (seed, stream number, section id / appearance key / track / place); a per-key salt input would
  be new.
- `SongStages.All` is an ordered list with names and `CanSkip`; `SongDraft` is the single hand-off between stages.
- Lowest-layer-wins kinds accept a deeper (Note) layer value by construction; additive kinds do not replace.
- A whole song costs about 0.12-0.14 s on one warm core (CLI) and 0.3 s median on the dev server; there is no partial
  regeneration.
- The page sees the MIDI (with chord markers), `SongReport` (incl. section starts and roles), seed and version; not
  progressions, patterns, or per-part decisions.

## Not verified

- One-line descriptions of stages Figures, Broken pulse, Mutations, Drum marks, Pushes, Ornaments, Drum solos,
  Instruments, Timing, Kick-out bass come from class docs and names, not their bodies.
- That changing a section's chords moves *later* sections' realized chord voicings and line registers: read from doc
  comments (`Realizer` "a section that comes back plays on from where the song is"; `LinePattern.Place` "one line for
  the whole song"), not traced in code.
- That a drum-only reroll is per section: inferred from one `SectionStream.Drums` stream per section
  (`C/SectionGenerator.cs:331`); drum tracks' bar seeds are derived per track from one draw, so per-drum
  independence within a section may partly hold.
- Analytics timings are from a local dev database (likely Debug builds, versions 0.6-0.7), not the live server.
- The count of 189 choices was computed from the `All` list's terms and enum sizes, not by running code.
- That `Pick` from a one-option pool still consumes its draw (relevant to stream stability when a genre forces a
  choice) was not checked.
- Whether `Appear` re-places lines for the first appearance identically to generation (improvisation 0 at place 0)
  was not checked.
