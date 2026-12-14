# Track editor: feasibility review of plan v1 (c1)

Checked against the code at `fe19afbe`. Nothing was built or run. `C/` = `Rmg.Core/Composition/`, `P/` =
`Rmg.WebApi/Client/`. Counts: 1 blocker, 6 major, 11 minor, 5 nitpick.

## Blocker

### B1. The round-trip rule and the pin fail on today's song values
The plan's rule is "every value the song drew, given back as edits, makes the identical MIDI", and a pin "copies the drawn
value in as given". But the page only ever sees song values as 0-61 steps:
- `SongReport` reports base, facets, tempo, swing, length and mood as `StepScale`/`TempoScale` steps
  (`Rmg.WebApi/Songs/SongReport.cs:63-89`), and `GenerateSongRequest` reads steps back
  (`Rmg.WebApi/Songs/GenerateSongRequest.cs:214-227`).
- The values drawn are not on the step grid. Tempo is a whole bpm over `BaseTempo` (`C/SongGenerator.cs:131-135`), while a
  tempo step is a geometric multiplier (`Rmg.WebApi/Songs/TempoScale.cs:18-23`). Base, facets, mood and swing are doubles.
  A pinned tempo or facet therefore moves the song.
- Length is reported as the rendered seconds (`SongReport.cs:87`), but a given `Length` is a **target**. That target leans
  the form and every section's plays (`C/SongDecisions.cs:255-258, 394-405`). Giving a song's rendered length back
  either changes its target, or switches length-leaning on for a song that had none (a genre without a `length` range;
  3 of the 50 presets).

Fix:
- The view reports every givable value exactly: doubles, the length **target** (or "none"), the `Meter` itself rather
  than its option index.
- `edits.given` takes exact values, never steps, and a pin copies the exact value.
- The round-trip test covers the `edits` path. The step sliders stay a separate, lossy path, and the page says so where
  it shows a song value as given by the slider.
- Unverified risk, which the round-trip test will settle: giving the drawn drum pieces back. The setup is then
  re-derived from the pieces (`C/DrumPieces.cs:46-55`, `C/SongDecisions.cs:213-215`), and pieces name groups of drums, so
  it may not rebuild the same drum set.

## Major

### M1. The locality rule fails: sections are coupled through shared song streams the plan does not name
"A roll of a section's concern leaves every other section's state before `Realizer` as it was, the spill named in the
model excepted". That holds for the realizer and the loops, which the plan names. These couplings are not named:
- **Drum coverage.** `DrumCoverage.Cover` draws from one song stream over every section's drums, and joins a missing
  drum to some other section (`C/DrumCoverage.cs:22-62`, `C/SongDecisions.cs:378-385`). A chorus drums take can
  therefore add a drum to the verse.
- **The length lean of plays.** With a length target, which 47 of 50 presets have, `NearestLean` picks one lean over
  every section's `DrawPlays` (`C/SongDecisions.cs:394-405`), and the deceptive cadence adds a play there (`:397-398`).
  A harmony take that turns a deceptive cadence on or off, or any take of `SectionStream.Length`, changes every
  section's plays. That moves bar counts, the fading count (`:385, 415`) and so the number of appearances.
- **Late entries** draw from one stream over every appearance's energy (`C/SongDecisions.cs:439-445`).
- **The soloist's solo** comes from one stream over all appearances (`C/SongDecisions.cs:477-485`).
- **Appearance rests** intersect the previous appearance's (`C/SectionGenerator.cs:1332-1333`).

Fix:
- Name these in the model's spill list, and measure them in the calibration.
- Either pin the drawn plays per section with the form (see M4) or keep plays out of the locality rule.
- Compare the state per (appearance key, offset), not by absolute position, since spans shift.
- Alternatively, cut `DrumCoverage` onto per-section streams. That is an on-purpose change of songs (owner question 5).

### M2. "The few places streams are made" holds for sections only; song-level takes need many more sites
`SectionGenerator.StreamSeed` (`C/SectionGenerator.cs:217-220`) is a real single chokepoint: 63 uses, and the drum
generator gets it through delegates (`:98-99`, `C/SectionDrumGenerator.cs:24-56`). The section-keyed, appearance-keyed
and part-keyed song streams the plan also tags are different:
- **No access to edits.** They are made by the static `SongGenerator.CreateStream(seed, stream[, place])`
  (`C/SongGenerator.cs:103-112`, 35 calls). That method has no access to edits.
- **A bypass.** `SongDecisions.Stream(stream, place, other)` builds its own `GenerationContext` around both
  (`C/SongDecisions.cs:129`).
- **Hashed places.** `AppearanceStream` (37 calls) passes a hashed `Seeds.Key(section, timesBefore)`, so the maker
  cannot tell a section from the place it is given.
- **Inline derivations.** About 30 places draw one seed from a song stream and then derive per place inline, outside
  any maker:
  - fills (`C/FillGenerator.cs:131-132`)
  - drops (`C/SongFormGenerator.cs:426-428`)
  - expression per part and per note (`C/Expression.cs:843-1044`)
  - texture order (`C/Texture.cs:118`)
  - solo answers (`C/SoloAnswers.cs:125-126`)
  - a bar's feel and presence (`C/PatternGenerator.cs:172, 237`)

  "Roll the song's parts" alone reaches `PartTracks` and `PartFeel` by role, the drum streams by track, arpeggio
  vocabulary by track, `Soloist` by role and the expression seeds by `DrawsAs`.

Fix:
- Build the take table up front, keyed by (stream member, place key). Address to key is computable
  (`AppearanceKey(section, timesBefore)`, role or track numbers).
- Carry the table on `SongDecisions`, and route `CreateStream` and the three-argument `Stream` through it.
- List the inline derivation sites per concern, each with a rule test.
- Phase 2 should roll section streams and a named list of song streams only. Size the rest separately: it is closer to
  L than "a few places".

### M3. Concerns are not one tag per stream member
- **The part is the place, not the member.** Per-track streams are one member each:
  - `PitchedTracks` (`C/SectionGenerator.cs:794`)
  - `DrumTracks`, `DrumRoles`, `DrumStrokes`, `DrumPresence`, `DrumBindings`, `DrumFeels`
    (`C/SectionDrumGenerator.cs:94-225`)
  - `CalmArpeggio`, `ArpeggioOrder` (`C/SectionGenerator.cs:1030, 1044`)

  A static `TrackRole` tag on the member cannot say "bass in the chorus".
- **Many members decide for every part of the section:**
  - `Unconventionality`: the section's facets, read by every draw (`:673-675`) and by the song's section meters,
    phrases and short bars (`C/SongDecisions.cs:336-356, 617`)
  - `PhraseScheme`: every part's bar letters (`:304`)
  - `SectionState`, `SectionPool`, `BarStates`, `Form`, `TimeFeel`, `Feel`, `Breakdown`, `Course`, `Length`,
    `MelodyBusyness`
- **One seed for every appearance.** `Arrangement`'s seed also seeds every appearance's rests and texture
  (`:382, 1331, 1358`).

Fix:
- Concerns: harmony, drums, arrangement, **section** (the shared ones) and **part**, where "part" is resolved by the
  stream's place (track number) at `Stream(sectionId, member, place)`.
- The tag says "per place = track" for those members.
- The rule test checks that every member has a concern and that every per-track member is used only with a track
  place.

### M4. "Tempo, key: the notes and the form stay" is wrong, even with the form pinned
Tempo is read by more than the form:
- **Swing and waltz.** Drawn swing depends on tempo (`C/Groove.cs:217, 254, 315`, called at
  `C/SongDecisions.cs:359-362`).
- **The plays lean.** Every section's plays are leaned through `SecondsOf(tempo)` (`C/SongDecisions.cs:251-253,
  394-405`), and with them bar counts, fading and the appearances.
- **Stages.** Some stages read seconds per beat (`C/SongStages.cs:862, 886`).

So a tempo edit on a song with a length target changes section lengths and the appearance list. The form pin, which is
section ids only (`SongStructure(SectionIds, Roles, Pass)`, `C/SongForms.cs:47`), does not hold them.

Fix: pin the **arrangement in time** at the first section edit: the structure, each section's plays and the played list
(`C/SongDecisions.cs:421`). Then tempo and length edits keep the bars, and only a length edit that unpins asks first.
Otherwise, say in the model that a tempo edit re-lays the sections.

### M5. "Which parts play" is not one drawn value that can be given
An appearance's resting parts are the drawn rests passed through about 8 rules (`C/SectionGenerator.cs:1328-1393`):
- intersected with the previous appearance's rests
- the parts still held back, and those entering
- a breakdown's rests and plays
- the form's leaves and plays
- `KeepingHarmony`
- three never-silent fallbacks
- a solo's rests, then the texture's rests

Later stages silence parts again (stop time, drops, kick-out bass, call and response). A given set has two options, and
neither is free:
- **It passes through the rules.** Then "used as given" fails: a part given as playing is still left out by a rule.
- **It bypasses them.** Then a section can fall silent or lose its harmony.

The intersection with the appearance before also makes a "this chorus only" rest spill into later appearances.

Fix: decide it per rule. The plan should say which rules a given plays set overrides, probably all but "never silent".
"Used as given" for plays is then tested after the stages, on the notes.

### M6. "No decision outside `Decide`" cannot be tested as written, and the reason given for not using the trace is wrong
- **No registry of draws.** There are hundreds of draw sites; 152 trace points (`C/TracePoints.cs`) record only some of
  them. "Completeness: no decision outside `Decide`" therefore has nothing to enumerate. The page renders what
  `Decide` reports, so a draw left out of `Decide` is silently absent from the editor, which the plan says must never
  happen.
- **The trace is cheap without `explains`.** The plan rejects the trace as "several times slower with `explains`".
  But `explains: false` keeps every entry and its typed value cheaply (`Rmg.Core/Events/StateTrace.cs:116-119`).
  `SongDescriptions.Describe` uses exactly that (`C/SongDescriptions.cs:18`), and reads appearance energy, rests,
  texture, solos, progressions and phrase schemes from it (`:46-60`).

Fix:
- `Decide` records a trace entry, so there is one call and not two mechanisms.
- Completeness becomes "every trace point whose value is a decision is a `Decide` or is listed as not givable". That is
  enumerable from `TracePoints`.
- Phase 1's map can be read off a trace with `explains: false`, as `SongDescription` already does, with no `Decide`
  yet.

### M7. "The edits live in the settings, so the URL, the history and the name all carry them" needs every carrier changed
- **Settings text.** It is the fixed format B, 74 Base62 characters (`P/settings.js:79-87, 176-`).
- **History entries.** They must match `IS_SONG` (`P/storage.js:52`).
- **Name.** `identityOf` packs only song-level values (`P/settings.js:274-284`).
- **Server.** Analytics and ratings parse the same format (`Rmg.WebApi/Songs/SongSettings.cs:499-661`, used at
  `Rmg.WebApi/Analytics/AnalyticsEndpoints.cs:64`) and group by (version, seed, identity, genre).

Until all of these change, an edited song is stored, linked, rated and counted as its seed's unedited song. None of
this is in phase 2's columns.

Fix:
- Add to phase 2's page and server work: the edits as a separate field (`&edits=`, a history entry's 4th part),
  `IS_SONG`, `identityOf` and its server mirror, and the tally parse.
- Or withhold naming from edited songs through `isNamed()` until then.
- Phase 2 then grows to L+ or splits.

## Minor

1. **Take seeds collide with place seeds.** `Seeds.Derive(S, take)` equals `Seeds.Derive(S, place)` when take = place
   (`Rmg.Core/Probabilities/Seeds.cs:10-13`). For example, take 1 of a section's `Arrangement` draws its first rests
   from exactly the seed take 0's second appearance drew its rests from (`C/SectionGenerator.cs:228, 382, 1331`).
   Takes are then correlated with the song's own draws. Fix: `Seeds.Derive(Seeds.Derive(S, TakeSalt), take)` with a
   reserved salt.
2. **The view's facts are not "from `SongMap` and the state, as `SongDescription` reads them".**
   - `SongDescription` reads the trace (M6).
   - Appearance energy is on `SongDecisions`' sections (`C/SongDecisions.cs:539-545`), not on the map or the
     realized state.
   - `Song` carries the map, the notes and the draws but not `SongDecisions` (`Rmg.Core/Songs/Song.cs:9-28`), so
     `GenerateSong` must hand the view out.
   - "Plays" is best read from `Song.Notes` per span, which is what is heard.
   - Phrase letters differ by part (the riff's own scheme, melody letters borrowing rhythm, a hook unvaried,
     `C/SectionGenerator.cs:835-845`) and are stored on no `GeneratedSection` field. Record them per part where
     `DrawSeeds` is called (`:846`, `C/SectionDrumGenerator.cs:258`).
3. **The diff by note hashes says too little in some cases and too much in others.**
   - An instrument edit changes program changes, not notes, so the diff would say "changed nothing".
   - The double-tracked second take is its own channel of the same notes, moved late (`Rmg.Core/Rendering/Render.cs:241-252`),
     and the riser is a single swelling note (`:228-236`). Both should be left out of cells and hashes.
   - Hash per (appearance key, bar in appearance, part), relative to the bar's start in ticks, since bar counts can
     shift (M1, M4).
4. **Drum cells.** Every drum shares channel 10 (`Rmg.Core/Midi.cs:13, 426-437`), so a cell per drum group needs the
   note-to-group map (`/api/songs/options`). The orchestra kit rewrites pitches (`Render.cs:126-128`), so that map
   misreads it. Send the group per drum note in the view instead.
5. **Channels move between remakes.** A track with no notes is not written (`Render.cs:122-123`) and channels are given
   in order (`Midi.cs:426-437`), so a roll that silences a part renumbers later channels. Always map with the song's own
   report, including the old song's when diffing, and keep mutes by part, not by channel.
6. **A pinned form can become invalid after a later song edit.**
   - A riff section whose riff is then given out (`C/SongForms.cs:180-193`).
   - A genre whose form pool excludes the pinned form.

   `Check` the given form against the song, and report the pin as orphaned, not failed.
7. **Opening the editor costs a second make.** The view comes only with the JSON answer, but the song playing was made
   as MIDI. Say so, or have the page ask for JSON whenever the editor's code is loaded.
8. **Phase sizes.**
   - Phase 1 at M is small for a new mode, canvas cells, a playhead, a JSON path, resuming by bar table and about 10
     page tests: L.
   - Phase 3 touches about 8 files with downstream rules: `SectionEnergy`, `Arrangement`/`Appear`, `KeyChange`
     (`C/KeyChange.cs:121`, `C/SongStages.cs:285-296`), `SectionTempo`, `SectionMeter` and phrases
     (`C/SongDecisions.cs:336-356`), the solo chain (`:477-512`) and `InstrumentsOverTime.Plan`. With M5 it is L to
     XL.
9. **Latency.** The dev server measured make p50 315 ms and p90 1.3 s (facts, engine §7). Add `REMAKE_WAIT` of 200 ms,
   building the view and the seek. "0.1-0.3 s to make, about 0.5 s click to sound" holds only at the median on a fast
   machine; state p90.
10. **Phase 6 route.** Section draws read one `_genre` field (30 reads in `C/SectionGenerator.cs` and
    `C/SectionDrumGenerator.cs`). A section-scoped genre can be passed in per section (`Genre` with its choices
    patched) rather than changing the 228 call sites. Stages then need `song.SectionOf(id).Genre`.
11. **A bar-pattern take spills into other letters.** A melody letter that borrows another's rhythm (`Borrowed`), or a
    hook's unvaried scheme, follows the letter rolled (`C/SectionGenerator.cs:835-845`). Name this in phase 4.

## Nitpick

1. "61 call sites behind one method": `StreamSeed` is behind 63 `Stream(sectionId, …)` uses and 3 direct calls, plus
   the drum generator's delegates. The figure is right in spirit.
2. "The form is drawn from the length, tempo and meter" is true only with a length target (given, or a genre's range).
   Without one, `SongForms.Generate` reads no tempo (`C/SongDecisions.cs:255-260`). And since conventional ids are
   numbered by role in order of first appearance (`C/SongForms.cs:170-173`), many form changes keep Verse 0 and Chorus
   1. Only intro and outro ids (max+1, max+2) shift, so orphaning is partial.
3. **esbuild splitting.** A plain extra entry (`editor=editor/index.js`), loaded with `import()` from `{{assets}}`, does
   it without `--splitting`. Splitting would also chunk the `mp3-worker` entry (`Rmg.WebApi/Client.targets:71`).
4. **JSON size.** About 30 KB of MIDI is about 40 KB as base64 before the view, and base64 gzips worse than the
   estimate assumes. Measure it.
5. **The parser.** spessasynth_core is loaded statically (`P/export.js:1`, `P/app.js:7`, the import map in
   `P/index.html`). That `BasicMIDI` 4.3.22 exposes per-track events and a ticks-to-seconds conversion was not checked
   here. `P/harmony.js:16-` already has a small parser of its own that could read every track instead.

## Checks that passed

- **(1) Section chokepoint.** Every section draw, including those made before generation (`Facets`, `DrawPlays`,
  `DrawDrums`, `Deceives`, `BreaksDown`, `C/SectionGenerator.cs:575-675`), goes through `StreamSeed`. A take applied
  there reaches all of a section's own draws, and the appearances' rests and texture through `ArrangementSeed`.
- **(2) Form round trip.** `SongStructure` is a plain value (ids, roles, pass; `C/SongForms.cs:47`). Its three streams
  (`SongForm`, `Structure`, `SongEnds`) are drawn only at `C/SongDecisions.cs:260`, so a given form reproduces the
  song exactly. What still moves with length and tempo is M4.
- **(5) Channel collisions.** None found. Every rendered track gets its own channel (`Midi.cs:426-437`). The double
  take and the riser have channels of their own, reported as `double` and `riser`. The riff twin and the solo part are
  their own roles. Doublings write into the doubler's own track. The parser is in the loaded bundle.
- **(6) Resuming at the same bar.** Feasible. The bar table comes from `SongMap` (sections, bars, meters, cuts) and the
  rendered tempo timeline (`C/SongDescriptions.cs:31-33`). `pendingPlace`/`startAt.from` already start a song at a given
  second (`P/app.js:187, 589, 597-602`). Clamp to the new appearance's length.
- **(7) Exact values round-trip.** Given back exactly, tempo, key, meter, base, facets, mood, swing (`C/Groove.cs:238-239`)
  and the length target all reproduce. Only the reported steps do not (B1).
- **Pattern takes (phase 4).** `DrawSeeds` gives one seed per (track, letter) for pitched parts and drums
  (`C/PatternGenerator.cs:72-76`; `C/SectionGenerator.cs:846`; `C/SectionDrumGenerator.cs:258`). That is the right place
  for a letter's take.
- **A section is made once per id** (`C/SongDecisions.cs:407-411`), so "an edit to the chorus is to every chorus" is
  what the engine does.
- **Corpus unchanged with no edits.** A null `Form` and an empty take table leave every seed as it was.
- **Response compression** is not configured today (`Rmg.WebApi/Program.cs`). The plan switching it on is new work,
  correctly listed.
