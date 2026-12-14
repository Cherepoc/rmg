# Track editor, research 3: the engine's plumbing

Cluster: take 0 and keeping, hashed-position streams, the concerns, track to role and the solo part, the trace's cost
and the edit context, descriptions, wire values, and device bools under song gates. Read from the code at `fe19afbe`;
`C/` = `Rmg.Core/Composition/`. Every finding cited below was checked in the code. Where a finding was wrong or
incomplete, that is said. One thing was built and run: a throwaway timing program in the scratchpad (section 5). The
tree is unchanged.

## Summary of the resolutions

| # | Finding | Resolution | Size |
|---|---|---|---|
| 1 | user B1, principles M3/M4, feasibility m3 | Take 0 is the seed as the song drew it, and it wins wherever it ranks deepest. Precedence is by address depth first (the `StateDepths` order), then by the number of fields set, then a named concern over All. Canonical form drops duplicates, a take 0 under no nonzero take, and every letter take 0. It never drops a set value. The server canonicalizes too, and reports what it drops as orphans, never as a 400. | in 2a, no extra step |
| 2 | feasibility M2 | A `Position` place kind. The carrier takes the position, and resolves it through the map to `{Section, Times, Offset}` beside the `PlaceKey` it hashes, so no seed changes. Nine sites. | S, inside 2a step 2 |
| 3 | principles m1, m2 | `Concern { All, Harmony, Drums, Arrangement, Part, Song }`. Shape and Fills are folded away. Tags go only on streams with a take place (all 76 section streams, about 87 song streams); the rest are Song. | smaller than planned |
| 4 | principles M5, feasibility m4, principles m11 | The role map is `SongTracks.Definitions` (`SongDecisions.Roles`), handed to the carrier after `SongTracks.Create`. A Track place before that throws. The solo part has dice: its answers, and the solos it plays. A pitched solo's line streams take the soloist's role from the call. | S |
| 5 | feasibility M3, m9, m10; principles m5, m6, m12 | **Measured:** a trace with `explains` off costs 0-3% of a make (+0.9 MB of 70 MB allocated); `explains` costs ×9.4; reading the description costs about 5% more. `Decide` records on an edit context that is always present, not on the trace. The view is one trace reader, and `SongDescription` is rendered from it, not extended. Public API: `SongViews.Make`, the view's records, `SongEdit`, `DecisionValue`, `Decisions.All`. | phase 1 +1 step |
| 6 | feasibility M4, scope M3, principles M2 | One `Decision<T>` object per givable decision, carrying its label and help. Decide takes the object, so a missing row cannot compile. 13 rows have their own text. The 20 device rows borrow the genre choice's `Label` and `GenreChoiceDescriptions` text. There are 4 concern rows. About 34 new strings. | S, one step |
| 7 | feasibility M5 | `DecisionValue`, one flat record of 7 optional fields (number, integer, bool, name, names, integers, form), with exactly one set. Each decision gets a codec from one of 7 adapters. The view is typed records, no `object`. Doubles round-trip exactly (checked). | S (2a), then a line per decision |
| 8 | feasibility m6 | A section's given bool replaces the composite `draw && songGate`, so "on" plays in a song whose gate is off (the deepest layer's). Structural rules after it still apply, and each one reports an override. | per site, in 3c |

---

## 1. Take 0, keeping, and the canonical form

**Verified.**
- The plan contradicts itself, as the three critiques say. Model 1 says "keep its melody" is the melody's take 0 given,
  and the API says "canonical (sorted, no take 0)" (`plan.md`). `r2-rolls` §2.4 accepts take 0 only where a broader
  entry covers it.
- `r2-rolls` §2.1 ranks precedence "first by concern (a named concern over `All`), then by place". Under that rule a
  song-wide `(Drums, {})` take beats `(All, {Chorus})` in the chorus's drums (principles m3). A take 0 for "keep the
  whole chorus as it was" while the song's drums are rolled then does nothing.
- **Nested points.** The bar letters derive from the part stream's own draw:
  `DrawSeeds(context, …)` → `context.GenerateSeed()` → `Derive(Derive(seed, track), letter)`
  (`C/PatternGenerator.cs:72-76`). That draw comes after a variable number of `TrackStateMap` draws from the same
  context (`C/SectionGenerator.cs:794-846`). The original letter seed under a rolled part cannot be recomputed without
  replaying the original draws. So **a letter take 0 under a roll of its part, or of its section, can never bring back
  the original bar**. It gives the new part's letter. The finding missed this.
- The melody sub-streams (point 7) are different. They derive from the **first** draw of the `BarStates` stream
  (`var seed = context.GenerateSeed()`, `C/BarStateGenerator.cs:101`; the sub-streams at `:153-164`). The original is
  one draw from the unrolled stream, so it is computable.

**Resolution.**
- **Take 0 is a seed, not a lock.** `T(S, 0) = S`. `Apply` has one rule: take the winner among the covering entries,
  and return `T(S, winner.Number)`. An explicit take 0 means "this stream as the song drew it, here", and it acts only
  where it wins.
- **Precedence is the engine's own** ("a choice is its deepest layer's", CLAUDE.md). Among the entries covering a
  stream, the winner is chosen by these keys, in order:
  1. the place's depth, in the `StateDepths` order (`Rmg.Core/Events/StateKinds.cs:194-205`): a letter is 3; a place
     with a section, times or offset is 2; a role alone is 1; none is 0
  2. then, the number of fields set
  3. then, a named concern over All

  Two distinct canonical entries never tie, because a Role is set exactly when the concern is Part (see "Check" below).
  The plan's cases under this order:
  - `(All, {Chorus}) 3` with `(Part, {Chorus, Melody}) 0`: the melody's take 0 wins on the melody's streams (depth 2,
    more fields), so the chorus is rolled and its melody kept. Its letters keep too, because their parent stream is
    unrolled.
  - `(Drums, {}) 2` with `(All, {Chorus}) 0`: depth 2 beats depth 0, so the chorus keeps its drums while the song's
    other drums are rolled.
  - `(Part, {Bass}) 2` with `(All, {Chorus}) 3`: depth 2 beats depth 1, so rolling the whole chorus also rolls its
    bass, as "the whole chorus" says. This reverses `r2-rolls`' order, which kept the song's bass take there.
- **Point 7 always starts from the original.** The melody sub-streams derive from the unrolled `BarStates` first draw,
  `new GenerationContext(rawSeed).GenerateSeed()`, and then apply their own winner. A harmony roll therefore keeps the
  contour, as `r2-rolls` §2.2 promises, and a melody take 0 under `(All, {Chorus})` restores it. With no takes the raw
  draw equals today's draw, so no song changes.
- **Canonical** (one function in Core, `SongEdits.Canonical`, used by both the page and the server):
  1. Sort by (address, decision or concern).
  2. For exact duplicates (same address, and same decision or concern), keep the last.
  3. Drop a take 0 that no nonzero entry ranks below while overlapping it. "Overlapping" means the other entry's place
     fields are a subset of the take 0's, and the concerns are equal or one of them is All.
  4. Drop every letter take 0, because it can never restore (see "Verified" above).
  5. **Never drop a set value**, including one equal to the drawn value (principles M4). Setting the value the song
     already has means "keep this while I change other things". It is kept, shown as set by you, and removed only by
     its revert.

  A redundant take 0, such as one under another take 0, may stay. It is harmless, and canonical form only needs to be
  deterministic, not minimal.
- **Check** rejects only malformed edits, with a 400. These are:
  - a Role on a concern other than Part, or a Part with no Role
  - Times without a Section
  - Offset without Times
  - a Letter without a Section and a Role
  - an `(All, {})` take, since rolling the whole song is "Next"

  What canonical drops is returned among the orphans, with its reason ("changes nothing here"). It is not a 400. This
  keeps the plan's rule that only a malformed request fails, and a hand-made link never fails the song.
- **The page's states for a cell under a broader take** (user B1). The view carries each cell's winning entry for its
  part point, computed by the same `Takes.Winner`. The cell then shows one of three states:
  - "Follows the chorus (take 3)": the winner is broader
  - "Original (kept)": the winner is its own take 0
  - "Take n"

  "Keep the original" writes the take 0. It is offered wherever a broader nonzero take covers the cell, except on a
  letter.
- **A set value next to a take** of its concern: the set value wins, because it is applied after the draw. Both are
  kept.

## 2. Streams placed by a hashed position (feasibility M2)

**Verified, and the list is a little longer than the finding's.** `SongMap.PlaceKey(position) = Key(appearance index,
offset × 96)` (`Rmg.Core/Songs/SongMap.cs:114-118`) is hashed before any stream sees it. It is used at these sites:

| Site | Stream | Today |
|---|---|---|
| `C/LineFills.cs:113` via `C/SongStages.cs:479-518` | `MelodyFills`, `BassFills`, `CounterFills`, `CounterRuns`, `RiffTurnarounds`, `WalkUps` | `Func<long, IGenerationContext>` given `PlaceKey(run.Line)` |
| `C/KeyChange.cs:277` via `C/SongStages.cs:305` | `KeyPreparation` | `Func<long, …>` given `PlaceKey(change)` |
| `C/DrumOrnaments.cs:77` | `DrumOrnaments` | `Stream(m, track, PlaceKey(position))` |
| `C/Figures.cs:549` | `LooseFigures` | `Stream(m, PlaceKey(bar), track)` |
| `C/FillGenerator.cs:130` | the fill lines | already point 6 |
| `C/SongFormGenerator.cs:425` | drops, drop kinds, build rolls | inline under the `Drops`, `DropKind` and `BuildRoll` song streams |
| `C/Expression.cs:975, 1008, 1044` | pinches, a note's bends | inline under the part's sound seed (`PartSound`, by track) |
| `C/InnerLines.cs:315` | `Suspensions` | `(sectionId, PatternPlaceKey)`: the section is the first place, so it is already reachable |
| `C/Ornaments.cs:83` | `Ornaments` | keyed by `NoteKey`, which derives from the bar-pattern seed (`C/LinePattern.cs:496-500`), so it **follows a part roll by itself** |

**Resolution: a `Position` place kind**, not Song-only.
- **The carrier** gets `song.Stream(member, position)` and `song.Stream(member, position, other)` overloads, taking a
  `double` position. These compute today's `Form.Map.PlaceKey(position)` for the seed and hand the takes
  `{Section = Sections[index].SectionId, Times = TimesBefore(index), Offset = round(offset × 96)}`, from the same
  `IndexAt(position + 1e-9)`. A position in the intro (index −1) has no section, so only a song-wide entry reaches it.
- **The changes.** `LineFills.Apply` and `KeyChange.Prepare` take `Func<double, IGenerationContext>` and call
  `streams(run.Line)` and `streams(change)`, not `streams(map.PlaceKey(…))`. `DrumOrnaments` and `LooseFigures` call
  the new overload. That is 9 call sites and 2 signatures. The seeds are unchanged.
- **The rule test** is the existing one from `r2-rolls`: a placed call's kind matches its tag. A long passed where a
  `Position` member is tagged fails.
- **A walk or a fill belongs to the section it leads into.** `IndexAt(position + 1e-9)` puts a line's draw at offset 0
  of the next section, as the drum fill already is (`C/FillGenerator.cs:130`). So "another walk-up here" on the
  chorus's first line is the walk-up *into* the chorus. The page has to draw the walk at the end of the previous cell
  but address it to the next one. **Note for the page.**
- **The inline derivations** (drops, pinches, bends) stay under their parent streams, which are tagged Song. They are
  not rolled below the song. Rolling "another drop here" would need an inline point like point 6. That is not planned.
- **What Song-only would have cost the user.** A part or section roll would keep these yes/no draws where they were:
  - whether the line walks into a section
  - whether a key change is prepared
  - where the snare flams and drags
  - which loose figure onsets are thinned

  The walk's notes follow the new line in either case. The loss is small. But Position costs one overload, and it
  keeps "an address covers what is under it" true with no list of exceptions. It is the simpler rule to state and
  test.

## 3. The concerns (principles m1, m2)

**Verified.**
- Shape is offered only inside "the whole section" in `r2-rolls` §2.3, but plan phase 2b offers "shape" as its own
  roll. The plan names no Song concern.
- 99 of the 158 song streams are used with a place (grep of `Stream`, `AppearanceStream` and `CreateStream(seed, …,
  place)`). About 12 of those are placed by facet, part or drum track at song level (`Unconventionality`, `Parts`,
  `Pins`, `PartTracks`, `PartFeel`, and `Drums`, `DrumStrokes`, `DrumRoles` by track, `ArpeggioVocabulary`…). These
  are song-level, and no section take reaches them.

**Resolution.**
```
enum Concern { All, Harmony, Drums, Arrangement, Part, Song }
```
- **All.** On an entry, it is the whole place ("the whole chorus"). As a tag, it marks a stream that only an All entry
  reaches. Today's Shape members (`Length`, `PhraseScheme`, `SectionState`, `Form`, `Course`, the section meters and
  phrases…) take it. "Another shape" is then not a die of its own, and comes back if asked for.
- **Song.** A tag only: no take ever reaches the stream. It is the default for a stream with no take place.
- **Drums** absorbs Fills. A drum fill's point (6) and `FillFeet` are tagged Drums. The song-wide `Fills` stream (the
  drummer, `lineSeed`) is Song, so a fill point never nests under a rolled parent, and a fill's take 0 restores. Under
  this tagging:
  - "Other drums here" includes the fills into and inside the section.
  - "Another fill here" is `(Drums, {Section, Times, Offset})`.
  - **Lost:** "fills across the song", unless the owner wants it (question 1).
- **Part.** A part's concern for a drum track is Drums. A track-placed stream on a drum, such as `DrumOrnaments`, is
  reached by a Drums entry.
- **Matching.** An entry covers a stream when all of these hold:
  - the stream's tag is not Song
  - the entry's concern is All, or it equals the stream's tag
  - every place field the entry sets equals the stream's place
- **Which streams take tags** (principles m2, with one correction):
  - **Section streams:** all 76 have a section place, so all 76 are tagged.
  - **Song streams:** only those called with a take place are tagged. A take place is a section, an appearance, a
    position, a track or a role. That is about 87 streams.
  - **The rest:** facet, song part, effect or none default to Song. That is about 71 streams with no tag.
  - **A placeless stream** may still carry a tag. A role-fixed song stream such as `MelodyImprovisation` can be tagged
    Part(Melody) if a song-wide melody roll should reach it.

  The rule test fails on a stream called with a take place but having no tag. The saving is about 30%, not "roughly
  half": 163 tags rather than 234.
- **The page shows four concerns:** the whole section (All), Chords (Harmony), Drums, and Who plays when
  (Arrangement). Each part gets one die by its role.

## 4. Track to role, and the solo part (principles M5, feasibility m4, principles m11)

**Verified.**
- `SongTracks.Create` runs at `C/SongDecisions.cs:203`. Before it, only song-level streams keyed by facet, part, role
  or drum track are drawn (`:177-222`). The drum-track keys are `Drums`, `DrumStrokes` and `DrumRoles` by track, all
  song sound choices, so they are Song.
- The map exists: `SongDecisions.Roles => Tracks.Definitions.ToDictionary(x => x.Key, x => x.Value.Role)`
  (`C/SongDecisions.cs:148`). `TrackRoles.TrackOf` gives the inverse (`Rmg.Core/Songs/TrackRole.cs:53`). A drum
  definition's role is `Drum` (`Rmg.Core/Songs/PercussionInstrumentTrack.cs:21`). `SectionGenerator` already asks
  `_tracks.Definitions[trackNumber].Role` everywhere (`C/SectionGenerator.cs:782-870`).
- `TrackRoles.Source` maps only `RiffTwin` to `Riff` (`TrackRole.cs:50`). The Solo part has no notes of its own in a
  section (`HasNotesOfItsOwn`, `:41`).
- A pitched solo's lines come from `AppearanceStream(SoloLines | SoloChords | SoloMotifs | SoloPickups, index[,
  place])`, where `place` is the turn in a trade, not a track (`C/SongStages.cs:603-606`). They are called inside
  `LineOf(TrackRole soloist, int place)` (`C/Solos.cs:401-404`). The soloist can be any line part. The solo part's
  answers are `SoloAnswers`, `SoloAnswerVoicings` and `SoloAnswerMotifs` by appearance (`C/SongStages.cs:634`).

**Resolution.**
- **The map is built from the definitions.** The carrier is made at the top of `Draw` with no roles. After
  `SongTracks.Create` it becomes `streams.WithRoles(tracks.Definitions)`. A Track place asked of a carrier without roles
  throws, so there is no silent default. The section generator's points 1, 2 and 5 resolve the role from
  `_tracks.Definitions`. No constant track number is read.
- **The solo part has dice.**
  - The Solo part's die, `(Part, {Section[, Times], Role = Solo})`, rolls its answers there and any solo it plays there.
  - A pitched solo's line streams are tagged Part, with the role taken **from the call**: `LineOf` passes `soloist` to
    the stream function, as a take place field that is not hashed.
  - So the melody's die in a bridge where the melody solos rolls that solo, and the riff's die does the same where the
    riff solos.
  - Who solos remains Arrangement (`Solos`, `SoloTrades`, `Soloist`).
  - Only the riff's twin (`Source()`) and the hook intro follow a source and have no dice. The plan's address rule
    should say so.

## 5. The trace's cost, measured; `Decide` and the view

### Measurement

- **Method.** A throwaway console program referenced the Release `Rmg.Core.dll` of `fe19afbe`, built as instructed. It
  is in the scratchpad (`tracecost/`), outside the tree. All runs were on one pinned core (`taskset`), 64 songs, seeds
  0-63, `SongOverrides.None`:
  - six warm-up songs in each mode first
  - then each seed made in every mode, with the order rotated per seed so that drift falls on every mode alike
  - a full GC before each song, and allocation read per thread
- **The modes:**
  - **none:** `GenerateSong`
  - **trace:** inside `StateTrace.Start(explains: false)`
  - **explains:** inside `StateTrace.Start(explains: true)`
  - **render:** `GenerateSong` + `Render.RenderSong`
  - **describe:** `SongDescriptions.Describe`, which is a trace with `explains` off, then the make, the render, and
    `Of`
- **Results.** Three runs. The machine's speed halved between run 1 and runs 2-3, probably the WSL host's clock, so
  compare within a run.

| Run | none, mean / median ms | trace (explains off) | explains on | render | describe (trace + render + `Of`) |
|---|---|---|---|---|---|
| 1 | 105.8 / 91.3 | 105.2 / 86.6 (**×0.994**) | 991.7 / 696.5 (**×9.38**) | — | 125.6 / 98.7 (×1.19) |
| 2 | 222.0 / 186.7 | 228.4 / 194.1 (**×1.029**) | — | 232.7 (×1.048) | 251.2 (×1.131) |
| 3 | 203.3 / 167.4 | 209.2 / 179.4 (**×1.029**) | — | 221.2 (×1.088) | 231.4 (×1.138) |

- **The trace with `explains` off, paired per song:**
  - median ratio ×1.02-1.03; p10 ×0.93-0.98; p90 ×1.06-1.11
  - **1541 entries per song** on average
  - allocation 70.0 → 70.9 MB per song (+1.3%)
- **`explains` on:** 3.34 GB allocated per song.
- **`Of` (describe minus render):** about 10-20 ms, about 5% of a make.
- **Why the trace is nearly free.** The interpolated descriptions are built at every record call whether or not a
  trace runs (`StateTrace.RecordSong(TracePoints.Mood, $"…", mood)`, `C/SongDecisions.cs:189`). That cost is in the
  baseline already. Running a trace adds only list appends, the boxing of values, and the five `IsRunning` blocks
  (153 record sites, 5 guarded).
- **Conclusion.** A trace with `explains` off costs about 0-3%. A view read off it adds about 5%. Serializing it is
  unmeasured, and guessed at a few ms.
- **Which requests carry it.** JSON only while the editor is open. Opening Map makes the same song once more. That
  remake is identical (same seed and edits), so the page keeps playing the MIDI it has and takes only the view. The
  shared queue pays nothing for songs nobody maps. If the owner prefers the view on every song, the cost is about 10%
  of a make (question 3).

### `Decide` records on an edit context, not on the trace

**Verified.**
- `StateTrace.Start` throws where a trace already runs (`Rmg.Core/Events/StateTrace.cs:122-123`).
- `Pause()` blocks recording during later appearances' line work. There are 4 sites, in `C/SectionGenerator.cs` and
  `C/Solos.cs`.
- No page or `.mid` request runs a trace today.

**Resolution.**
- **The edits in.** `SongOverrides.Edits` (an immutable list of `SongEdit`) is the input. Edits are values supplied in
  place of draws, as the other overrides are, and `Check()` validates their form.
- **The context.** `Draw` builds an internal `EditContext` from them. It is held on `SongDecisions` and handed to
  `SectionGenerator` and to the stages through `song`, as everything else is. It holds:
  - the `Takes`, which the carrier reads
  - the givens, by (decision, address)
  - an append-only record of what was decided: `(decision, address, drawn, used, given?)`, the first record per
    address winning, because a paused repeat may decide again
  - the override reasons
- **The calls.** `Decide<T>(Decision<T> d, Address at, T drawn) → T` returns the given value or the drawn one, and
  records. `Overridden(d, at, reason)` is called by a rule after it.
- **Independent of the trace.** It works with no trace, under a pause, and on the `.mid` path. It costs a dictionary
  lookup per givable site, a few hundred per song.
- **The result.** It ends on the song as `Song.Edits` (`EditOutcome`: decided, overridden, orphans), as `SongDraws`
  does. The orphans are the givens never consumed, plus what canonical dropped, plus addresses that do not resolve.
- **What the trace keeps.** It records nothing of the edits. The view reads decisions from `Song.Edits`, not from the
  trace. So `StateTraceEntry` needs no `Drawn` field (feasibility m10 withdrawn), and paused regions do not matter
  (feasibility m9 settled).

### The view: one reader, not an extended `SongDescription`

- **`SongDescription` stays as it is** (principles m12 partly declined). Its fields are words chosen for a listener:
  `Energy: "loud"`, `Texture`, `Density`, chords as numeral strings (`Rmg.Core/Songs/SongDescription.cs`). The view
  needs exact values, bar positions in ticks and addresses. Extending the record would mix the two.
- **The view is the one reader.** `SongView.Of` reads the trace. `SongDescriptions.Of` reads from the view the facts
  both use, and turns them into words: appearance energies, rests, textures, solos, time feels, progressions, homes and
  section scales (`C/SongDescriptions.cs:33-70`). It keeps its own reads only for what the view does not carry: the
  melody's range and the fastest run.
- The description tests (`Rmg.Tests/Descriptions`) guard the refactor. 0 of 256 songs change.
- This leaves one reader of the trace to keep, which is what principles m12 asks for, without merging a word record
  with a value record. It is phase 1, about one step.

### The public Core API the WebApi needs

`TracePoints` and `SongDescriptions.Of` stay internal, and `InternalsVisibleTo` stays Tests-only
(`Rmg.Core/Assembly.cs:3`). New public API:

- `SongViews.Make(ulong seed, SongOverrides overrides, SongMix mix, CancellationToken) → SongMade(Song Song,
  RenderedSong Rendered, SongView View)`: runs the trace with `explains` off around the make, as `Describe` does.
- `SongView` and its records, all of primitives, strings and `DecisionValue`: bars, appearances, chords, energies,
  cells, letters, fills, decisions, the winning take per cell, and orphans.
- `SongEdit(Address At, string? Decision, DecisionValue? Set, string? Concern, long? Take)` and `Address(int? Section,
  int? Times, string? Role, int? Letter, long? Offset)`. Names are strings on the wire.
- `SongEdits.Canonical` and `SongEdits.Check`.
- `Decisions.All` (section 6), served once by `GET /api/decisions`, as the genre choices are.
- `Song.Edits` (`EditOutcome`), so the `.mid` path can send an orphan count header. This covers principles m7's
  silent-drop concern on the download path.

The WebApi registers `SongView`, `IReadOnlyList<DecisionResponse>` and the request's edits in `AppJsonContext`.

## 6. Descriptions (feasibility M4, scope M3, principles M2)

**Verified.**
- `TracePoints` is `internal static class` with 152 `const string` names. The descriptions are XML comments, absent at
  run time (`C/TracePoints.cs:1-30`).
- `GenreChoiceDescriptions` is a public runtime table of one or two sentences per genre choice
  (`C/GenreChoiceDescriptions.cs`).
- Exactly 20 device chances have a `"sections"` option, counted by grep:
  - AlternatingBass, Breakdown, CadenceRaise, CadentialSixFour, CallAndResponse
  - DeceptiveCadence, EnsembleHits, Ghosts, KeyChanges, Loop
  - Mutation, OctaveBass, Planing, Polymeter, Push
  - SoloAnswers, Solos, StopTime, Turnaround, Vamp

**Resolution.**
- **Labels only for what the page shows:** the givable decisions and the concerns. A non-givable traced point is not
  an inspector row. It is reached by its concern's die. So nothing about the 152 points is written, and the
  152-row table and its upkeep are dropped (principles M2).
- **A decision is an object, and its own row.**
  ```
  public sealed record Decision<T>(string Name, string Label, string Help, DecisionScope Scope, ValueKind Kind,
                                   Func<T, DecisionValue> ToWire, Func<DecisionValue, T?> FromWire, string? Gate = null);
  public static class Decisions { public static ImmutableArray<IDecision> All { get; } }
  ```
  `Decide` takes the `Decision<T>`, so a givable site without a row does not compile. The test is a reflection check
  in the test project that every static `Decision` field is in `All`, plus a check that each has a non-empty label and
  help. Names are never reused.
- **The rows.**
  - **13 with text of their own:** a section's energy, passes, parts playing, texture, key, tempo, meter, chords, mode,
    solo, a part's instrument, and the drums' time. The song's form, the pin's, is the thirteenth.
  - **20 device rows** made by `Decision.Device(GenreChoices.StopTime)`. Their label is the choice's `Label`, their
    help `GenreChoiceDescriptions`' sentence, and their name `device.<choice>`. They need no new text, and the device
    list is data.
  - **4 concern rows**, each a label and a sentence: the whole section, Chords, Drums, Who plays when. A part's die is
    labelled by `TrackRoles.LabelOf`.
- **Size.** About 34 new strings: 17 labels and 17 helps. One step (S), counted in phase 2a for the concerns and the
  form, and in 3a for the rest. It grows by a row per givable decision, not per trace point.

## 7. Wire values (feasibility M5)

**Verified.**
- `AppJsonContext` is source-generated, with Web defaults (`Rmg.WebApi/AppJsonContext.cs:17-31`). Both projects are
  `IsAotCompatible`.
- Trace values are `object?`, including value tuples: `AppearanceEnergy` is `(int Index, double Energy)` and `Solo` is
  `(int, SoloPlan)` (`C/SongDescriptions.cs:46, 53`). These would serialize as `{}`.
- `Meter` is `record Meter(ImmutableArray<int> Groups)` (`C/Meter.cs:13`). `SongStructure(ImmutableArray<int>
  SectionIds, ImmutableDictionary<int, SectionRole> Roles, int Pass)` (`C/SongForms.cs:47`).
- **Checked:** `System.Text.Json` round-trips doubles bit for bit. 1,000,000 random doubles were serialized and read
  back, with 0 differences. JavaScript's `JSON.parse` and `JSON.stringify` are shortest round-trip too. Exact values on
  the wire therefore need no strings.

**Resolution.**
```
public sealed record DecisionValue(double? Number = null, long? Integer = null, bool? Bool = null, string? Name = null,
                                   ImmutableArray<string>? Names = null, ImmutableArray<long>? Integers = null,
                                   FormValue? Form = null);   // exactly one set, checked
public sealed record FormValue(ImmutableArray<int> Sections, ImmutableArray<string> Roles, int Pass);
```
- **Flat, not polymorphic.** One flat record needs no discriminator or converter, and the source generator writes it
  as `{"number": 1.25}` or `{"names": ["Pad", "Bass"]}`.
- **Seven adapters cover every planned decision.** Each `Decision<T>`'s `ToWire` and `FromWire` come from one of them:

| Adapter | Decisions |
|---|---|
| number | energy offset, tempo factor |
| integer | passes, key offset, instrument program |
| bool | the 20 devices |
| name (an enum by name, or a scale's name) | texture, mode, drums' time, solo ("none" or a role), a named progression |
| names | parts playing (roles resting) |
| integers | meter groups, chord numerals |
| form | the pin |

- **A wrong value is an orphan.** `FromWire` returns null for a wrong kind or an out-of-range value, and the edit is
  orphaned with its reason.
- **The view has no `object`.** Its map fields are typed records. A decision's drawn and used values go out as
  `DecisionValue` through the same codec. A non-givable point is not sent.
- **Size.**
  - The records, the seven adapters, and the round-trip test (every decision in `All`, its drawn value set back, gives
    identical MIDI on 64 songs, which is the plan's round-trip rule) are S, in phase 2a with the form and passes.
  - Each later decision adds one line choosing its adapter.

## 8. Device bools under a song gate (feasibility m6)

**Verified.**
- `StopTime.Phrases`: `song.Stream(StopTime, id).TestProbability(chance) && stops`, where `stops` is
  `Stops(song)`, the song's draw (`C/StopTime.cs:37-38, 66-73`). The draw is made for every section either way ("in a
  song that stops at all, every section drawn all the same").
- Other gates of the same shape:
  - ensemble hits: `&& stops`, `:116-118`
  - mutations: `&& mutates`, `C/Mutations.cs:100`
  - breakdown: `&& _departs && !looped`, `C/SectionGenerator.cs:603`
  - a section's tempo and modulation, its meter, and short bars: `&& departs`, `C/SectionTempo.cs:78, 81`,
    `C/SectionMeter.cs:42`, `C/ShortBars.cs:26`
  - the time feel: 0 where `!departs`, `C/Groove.cs:386`
- After the composite, structural rules keep a stop out of some places. They act on the result, not on the bool:
  - an entries intro over the first section
  - a solo
  - a thinned texture
  - no louder section after, or a drop into it (for hits)

  These are at `C/StopTime.cs:76-104, 119-129`.

**Resolution.**
- **A section's given bool replaces the composite `draw && songGate`.** The section's value is the deeper layer, and
  the song's gate is the layer above it. So "stop time in the chorus: on" plays in a song whose `Stops` drew false,
  and the other sections still follow `draw && gate`. "Off" keeps the chorus out in a song that stops.
- **The call.** `Decide(device.stopTime, {Section}, drawn: draw && stops)`. The draw is still made, so no stream moves.
- **Structural conditions stay after `Decide`.** Examples are `!looped` for a breakdown, a solo, and a built intro.
  Where one keeps a given "on" from playing, it calls `Overridden(…, reason)`, and the inspector says "on, but not
  played: the chorus is a solo here". They are rules, not gates: a looped section never breaks down, whatever the
  user sets.
- **The drawn value shown** is the composite, because that is what the section played. A row whose gate is off can
  say why without the page naming a device. The `Decision`'s optional `Gate` names the song-level decision (the
  traced `Stops` or `TimeChanges`), and the page shows "off: the song plays none" from it.
- **Count.** At least four of the 20 device sites combine a song gate: stop time, ensemble hits, mutation and
  breakdown. Grep may miss gates written another way, so each site is checked as it is made givable in 3c.

---

## Guesses (not verified)

- About 87 tagged song streams and 71 untagged: from a grep of call shapes, less the roughly 12 that are placed by
  facet, part or drum track at song level. A member used with two place kinds (`Drums`, bare and by track) needs a
  kind per arity, as `r2-rolls` guessed.
- The view's JSON serialization and size are unmeasured. A guess: a few ms, and tens of KB before compression.
- The halved machine speed between timing runs is assumed to be the host's clock. The ratios within each run agree,
  which is what the conclusion rests on.
- `LooseFigures`' track may be pitched or a drum. The role map resolves either. Whether any loose figure plays on the
  Solo track was not checked.
- That no `Decide` site is reached twice at one address with different drawn values, apart from paused repeats, was
  not checked. The first-record rule assumes the first is the one heard.

## Owner questions

1. **Fills folded into Drums.** "Another fill here" and "other drums here, fills included" stay, and "fills across the
   whole song" goes. Acceptable?
2. **A section's device "on" in a song whose gate is off** plays there (the deepest layer's). Is that what "on" should
   mean, rather than "on where the song allows it"?
3. **The view only while the editor is open** (one identical remake when Map opens), or on every song (about 10% more
   per make, measured)?
4. **A bar letter cannot be kept under a roll of its part or its section.** It always follows the new part, and
   keeping it would need a stream split that changes every song. Acceptable, with the letter's "Keep" not offered?
5. **No "another shape" die.** Shape is rolled only with the whole section. Acceptable for phase 2?
