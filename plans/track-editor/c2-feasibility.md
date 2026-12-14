# Critique 2: feasibility, checked against the code

Lens: does every mechanism `plan.md` (version 2) relies on exist, or can it be built as described, at the cost stated?
Read from the code at `fe19afbe`. Nothing was built or run. `C/` = `Rmg.Core/Composition/`, `P/` = `Rmg.WebApi/Client/`.
`r2-*.md` was opened only to check a claim the plan cites.

Count: **0 blockers, 6 majors, 10 minors, 2 nitpicks.**

## Blockers

None found.

## Majors

### M1. The pin does not hold under the song-level edits the plan says it holds under

The plan says the shape is pinned "at the first edit of any kind" by giving back `Form` and `Passes`, and states a
rule: "under the pin, the bar table changes only where a section's shape was edited". The page relies on this to
resume at the same appearance, bar and beat. `r2-givens` §M4 adds that "Experimental, a facet, the genre and the mood
keep the arrangement". The code does not support that. With `Form` and `Passes` given, all of the following are still
drawn, and they all lean by the song's form facet and its genre:

- **Section meters, phrases, phrase bars:** `SectionMeter.Generate`, `SectionPhrases`, `PhraseLengths.Draw`, each by
  `sectionGenerator.Facets(id)[Facet.Form]` (`C/SongDecisions.cs:335-356`). These change every bar's length and the
  count of bars in a pass.
- **Short bars:** `ShortBars.Draw(..., Facets(id)[Facet.Form], genre, departs)` (`C/SongDecisions.cs:615-616`).
- **The intro and the ending:** `SongFormGenerator.Plan` picks both by `_songRhythm` (the form facet) and the genre
  (`C/SongFormGenerator.cs:101-104`). The intro kind sets the intro's bars (`IntroDuration`). The ending sets `fading`
  (`Fading`, `C/SongDecisions.cs:387`), and fading appends 1 or 2 appearances to `played` (`:420`).
- **The last repeat:** a chance by the form facet and the genre (`:390`) appends an appearance (`:420`).
- **The hook intro:** dropped where the song has no chorus to quote (`:364-366`). Whether a riff section's intro role
  plays also depends on parts (`C/SongForms.cs:180`).

So an "experimental", genre, mood or parts chip edit under the pin can add or remove appearances and change bar counts.
Then the appearance indices shift, and with them every fill address (`PlaceKey` is keyed by appearance index,
`Rmg.Core/Songs/SongMap.cs:114-118`). `r2-givens` itself says that "form plus each section's plays fix the played list",
and that is false once the ending or the last repeat is redrawn.

**Fix.** Pin the whole shape, not just its two inputs. That means the played list, including the last repeat and the
fade count; the `FormPlan` intro and ending kinds; and each section's `Meter` (groups, phrases, phrase bars) and short
bar. All of these are already traced (`SectionMeter`, `ShortBars`, `LastRepeat`, `OpeningAlone`). Each would be a given
value drawn and replaced, like the rest. Otherwise, narrow the rule to "section edits and tempo", and have the page say
that a song-level edit may move the map.

### M2. Song streams keyed by a hashed position cannot be reached by a section or appearance take

The plan says an address "covers what is under it" (`r2-rolls` §2.1). It also says the carrier's `Stream` learns its
section from the tag's place kind (Section, Role, Track, SongPart, Facet, Effect, none). But at least nine song streams
are placed by `SongMap.PlaceKey` or `PatternPlaceKey`. These are `Seeds.Key(appearance index, offset)` hashes, already
hashed before `Stream` sees them:

- `MelodyFills`, `BassFills`, `CounterFills`, `CounterRuns`, `RiffTurnarounds` and `WalkUps`, through `LineFills.Apply`
  (`streams(map.PlaceKey(run.Line))`, `C/LineFills.cs:113`; `C/SongStages.cs:479-518`)
- `KeyPreparation` (`C/SongStages.cs:305`)
- `DrumOrnaments` (`track, map.PlaceKey(position)`, `C/DrumOrnaments.cs:77`)
- `LooseFigures` (`PlaceKey(bar), track`, `C/Figures.cs:549`)

The plan offers no place kind for these, so two things follow:
- The planned rule "a placeless member is never given a place / kinds match" fails on them, unless they are tagged
  Song.
- If they are tagged Song, "other drums here" keeps the drum ornaments' draws, and "the whole section" keeps the line
  fills, turnarounds and walk-ups.

`AppearanceStream` gets a structured hand-off before hashing (`C/SongDecisions.cs:135-141`), but these streams do not.

**Fix.** Add a `Position` place kind. The carrier gets `SongStreams.At(member, position[, other])`, which resolves the
position to `{Section, Times, Offset}` through the map before it computes `PlaceKey`, so no seed changes. Route the
nine sites through it. Alternatively, list them in the concern table as Song-only, with a reason, and drop "covers what
is under it" from the plan.

### M3. "The view is read off the trace with explains off, which costs little" is unmeasured, and the trace does not run today

- No page or `.mid` generate runs a trace. `StateTrace.Start` is called only by `SongDescriptions.Describe`
  (`C/SongDescriptions.cs:18`), the admin endpoint, and by tests.
- The cited lines (`Rmg.Core/Events/StateTrace.cs:116-119`) say only that `explains: true` is "several times slower".
  They say nothing about the cost with it off. `r2-givens` (line 481) calls "under 10%" a guess and says to measure it.
- A running trace does real work beyond appending:
  - a `Chord` entry with two `Subset`/`MergeWith` maps for each chord pick (`C/PatternGenerator.cs:413-424`)
  - per-track note counts after each of the 50 stages (`C/SongStages.cs:915-921`)
  - the echo-gap sums (`C/Expression.cs:807-813`)
  - the struck bars (`C/StopTime.cs:221-225`)
  - every entry's interpolated description string
- The plan also leaves open which requests carry the trace. Phase 1 promises "the remake resumes at the same bar" and
  a map for any song. If every generate asks for JSON, the trace runs on every song on the shared `SongQueue`.
- `Decide` "writes the trace entry with both values". It must therefore work with no trace running (the `.mid` path).
  It cannot rely on the trace to tell which edits were consumed (orphans, "overridden").

**Fix.**
- Before phase 1, measure make time with and without `StateTrace.Start(explains: false)` over the corpus, then decide.
- Ask for JSON only while the editor is open, or when Map is opened (one extra remake), not on every song.
- Keep the record of consumed and overridden edits on an edit context that is always present, not in the trace.

### M4. "Its labels and help are the engine's (… the trace points' descriptions)": no such runtime text exists

`TracePoints` is an `internal static class` of `const string` names. Its descriptions are XML doc comments
(`C/TracePoints.cs:1-30`; 261 `///` lines, no table), which are absent at run time. They are also written for
developers, for example "(a `<see cref="SongEffects" />`)". `GenreChoiceDescriptions` exists for choices, but nothing
like it exists for decisions.

**Fix.** Add a `DecisionDescriptions` table, a label and one or two sentences per givable or rollable decision in the
page's words. Have a test that fails on a trace point without a row, in place of the 152-row "givable or not" table or
merged into it. Count it in phase 1 or 3a.

### M5. Exact values in JSON, both ways, need a codec per decision type, and source-generated JSON cannot do it implicitly

The view sends "the value drawn and the value used, exact" for each decision, and `edits: [{at, set}]` sends values
back. But trace values are `object?` of many types:
- records: `SongStructure`, `Meter`, `Swing`, `HarmonicRhythm`, `Polymeter.Plan`, `FillDecision`
- immutable dictionaries and arrays
- value tuples, such as `AppearanceEnergy`'s `(int Index, double Energy)` (`C/SongDecisions.cs:545`) and `Solo`'s
  `(int, SoloPlan)`

The WebApi serializes only through the source-generated `AppJsonContext` (`Rmg.WebApi/AppJsonContext.cs:14-31`; both
projects are `IsAotCompatible`, `Rmg.WebApi.csproj:5`). That context cannot serialize an `object` of an unregistered
runtime type. It also writes a `ValueTuple` as `{}`, because the items are fields and `IncludeFields` is off. The
cost is not in any phase.

**Fix.**
- Define a wire form for each givable decision: a small closed union such as `number`, `int`, `bool`, `name`, `meter
  {groups}`, `progression {name | numerals}` and `form`.
- Convert to and from it in Rmg.Core.
- Send other decisions as a description string only.
- Count the codec and its round-trip test in phase 2a (the pin's `Form`, `Passes`, meter, tempo) and phase 3a.

### M6. Role and ordinal addressing is the section id under the pin, and wrong in free forms

- Conventional forms give each role exactly one id ("a section for every role", `C/SongForms.cs:170-173`). So
  "Bridge 2" in the plan cannot occur, and the ordinal is always 1.
- Free forms give every section the role `Free` (`C/SongForms.cs:167`). Their ids are numbered in the order of
  creation, not of first appearance (`C/SongStructureGenerator.cs:63-79`, then reordered by `brush.Paint`).
- Under the pin, the form is fixed, so role and ordinal resolve to exactly the id. The resolver buys something only
  across a new form (phase 4, or the riff-section form pin orphaned, per `r2-givens`). There, in a free form, "Free 2"
  silently lands on an unrelated section. That contradicts the plan's "a role that is gone orphans its edit rather than
  landing on another section".

**Fix.** Address sections by id under the pin through phases 1-3; the id is stable there. When the form changes,
resolve conventional roles by role, and orphan every edit to a `Free` section, saying so. Drop "Bridge 2" from the
plan.

## Minors

1. **Section streams: 76, not 75.** `enum SectionStream` has 76 members (1-78 with gaps, `C/SectionGenerator.cs`, the
   enum at the end). The song count of 158 is right (`C/SongGenerator.cs:163-331`). Fix the number, and let the tag
   test count it.
2. **The "seven points" sentence leaves out the two that matter most.** It names the carrier (`CreateStream`, the
   3-argument `Stream`, `AppearanceStream`) and three inline points. It omits `SectionGenerator.StreamSeed` and
   `Stream(id, member, place)` (`C/SectionGenerator.cs:208-220`), through which every section, part, drum and harmony
   roll goes (`r2-rolls` §2.1, points 1-2). State them.
3. **Take 0 contradicts itself.** Model 1 says "keep its melody" is "the melody's take 0 given". The API says edits are
   canonical with "no take 0". Say that take 0 is kept where a broader take covers it, as `r2-rolls` §2.4 does.
4. **The solo part does not resolve to a source.** `TrackRole.Source()` maps only `RiffTwin` to `Riff`
   (`Rmg.Core/Songs/TrackRole.cs:50`). The solo part's lines come from its own `Part(Solo)` appearance streams
   (`SoloLines`, `SoloChords`, `SoloMotifs`, per `r2-rolls` §2.2). So it does have dice; only the twin and the hook
   intro follow a source. Correct the address rule.
5. **The first section's tempo and mode are the song's.** `SectionTempo.Generate` fixes the first section's factor at
   1 in every appearance (`C/SectionTempo.cs:86`). The first section's scale is the song's
   (`C/SectionGenerator.cs:437`). A section's tempo is also per appearance: later appearances may keep a factor or
   modulate from the one before (`:79-88`). So "a section's tempo as a factor" needs a Decide inside this loop for all
   of the section's appearances. For the first section, the inspector should route to the song's tempo and scale.
6. **"A device on or off as the section's own bool" is often a composite with a song gate.** For example, stop time is
   `Stream(StopTime, id).TestProbability(chance) && stops` (`C/StopTime.cs:72`, song gate `:39`). A section's own tempo
   is `... && departs` (`C/SectionTempo.cs:78`). Decide has to replace the composite after the gate, or "on" does
   nothing in a song whose gate is off. The "~25 sites" figure is not checked here; count it from `GenreChoices.Devices`
   (`C/GenreChoices.cs:1000-1001`) before phase 3c is sized.
7. **Edits must ride every request that remakes the song, and the history format needs its regex.**
   - The plan puts `songEdits` beside `songSkipped`. But the MP3 export (`P/app.js:1672`) and the background
     `.mid` refresh after a mix change (`P/app.js:2850`) both regenerate with `withSkip(...)`. Without the edits, the
     download is the unedited song.
   - `IS_SONG` (`P/storage.js:52`) rejects a fourth segment and an empty genre segment. An edited song with no genre
     key needs `seed:settings::edits`.
8. **Fill addresses cannot come from the trace.** `FillDecision` records the section id and the pattern bar
   (`C/FillGenerator.cs:435-443`). It does not record the appearance index or the line's position, which the fill's
   take point keys by (`:129-131`). Read the fill lines from `SongAssembly.Lines` (`C/SongFormGenerator.cs:860-869`) to
   build the view. The bar letters, by contrast, are in the trace: `BarPattern` is recorded per track and bar with its
   scheme (`C/PatternGenerator.cs:249`), contrary to `r2-rolls` ("stored nowhere").
9. **Paused regions record nothing.** Later appearances' line work runs under `StateTrace.Pause()`
   (`C/SectionGenerator.cs:563, 862, 928`; `C/Solos.cs:403`). A `Decide` inside them writes no entry. The "every set
   value is played or reported" rule therefore needs the edit context of M3, not the trace.
10. **The view needs a public Core API and a second value on the entry.**
    - `TracePoints` and `SongDescriptions.Of` are `internal` (`C/TracePoints.cs:4`, `C/SongDescriptions.cs:26`).
      `InternalsVisibleTo` names only `Rmg.Tests` (`Rmg.Core/Assembly.cs:3`).
    - `StateTraceEntry` has one `Value` (`Rmg.Core/Events/StateTrace.cs:23-32`).
    - So a public `SongViews.Of(song, rendered, trace)` in Rmg.Core, and a `Drawn` field on the entry, are phase-1
      work. The plan lists neither.

## Nitpicks

1. "A take can never equal any stream's or place's seed" is true only by probability (`Seeds.Derive` is a hash,
   `Rmg.Core/Probabilities/Seeds.cs:10-13`). `r2-rolls` says 2^-64 per pair. Write "with odds of 2^-64".
2. "The song's shape is pinned" by passes "as heard" works only with `r2-givens`' deceptive-cadence rule: a given
   `n >= 3` over a deceiving harmony keeps the cadence as the last two passes. Otherwise the `plays++` at
   `C/SectionGenerator.cs:374-375` double-counts. Put the rule in `plan.md`, as it is what makes the round trip hold.

## Checks passed

- **TakeDomain formula.** `Derive(Derive(S, TakeDomain), Key(entry, n))` is buildable on `Seeds.Derive(ulong, long)`
  and `Seeds.Key(long, long)` (`Rmg.Core/Probabilities/Seeds.cs:10-22`). A 64-bit constant fits the `long`. A
  disjointness test needs a `[ThreadStatic]` recorder in `Derive`. Generation is synchronous, with no
  `Parallel`/`Task.Run` inside `Rmg.Core` outside `SongFingerprint`, so a thread-static recorder sees the whole song.
  Its per-call cost on a hot path should be kept test-only.
- **158 song streams.** Confirmed.
- **The carrier changes no seed.** `CreateStream` (`C/SongGenerator.cs:104-113`) is used on 35 lines across
  `SongDecisions` and `SongGenerator` only. The 3-argument `Stream` bypasses it (`C/SongDecisions.cs:129`).
  `AppearanceStream` hashes `Key(section, timesBefore)` before calling `Stream` (`:135-141`), so the structured place is
  available before hashing. Section streams have a single root (`StreamSeed`, `C/SectionGenerator.cs:217-220`). The one
  other inline song-seed derivation is the register-freedom shift (`:95`). No stage reads `song.Seed` directly.
- **The three inline points.**
  - `C/PatternGenerator.cs:75` (per-letter seeds from one `GenerateSeed`)
  - `C/FillGenerator.cs:131-132` (per-line contexts from `lineSeed` and `PlaceKey`; `TimelineEdits` draws nothing from
    the shared fills context, as its hits are constant states)
  - `C/BarStateGenerator.cs:163-164` (contour, contour period, phrase end, half rest)
- **The length target is unread once `Form` and `Passes` are given.** It is read only by `SongForms.Generate` (with
  `WrittenForm.Played` and `SongStructureGenerator`) and by `NearestLean` (`C/SongDecisions.cs:255-260, 393-405`;
  `C/SongForms.cs:36-42`; `C/SongStructureGenerator.cs:102`).
- **A tempo edit keeps bars.** Tempo reaches the form only through `SecondsOf` in the length lean. Section meters,
  phrases, short bars, the form plan and the last repeat read no tempo. Swing and the waltz do (`C/SongDecisions.cs:359-362`).
- **Two sections never share a role in a conventional form; free forms are all `Free`.** See M6 for what follows.
- **Notes from the MIDI by channel.** There is one MIDI track per rendered track, each on its own channel, with all
  drums on one percussion track (`Rmg.Core/Midi.cs:426-444, 507-508`).
- **spessasynth `writeMIDI`.** `BasicMIDI.writeMIDI()` exists in spessasynth_core 4.3.22, the version in the import
  map (`P/index.html:15`). It writes `midi.tracks[*].events` (dist `index.js`, `writeMIDIInternal`), so a part export by
  removing tracks is feasible.
- **The bar-table resume.** It is feasible on the page's existing `currentTime` and swap path (`P/app.js:580-596`).
  Seconds per position already come from the rendered tempo timeline (`SongDescriptions.Of` uses
  `rendered.TempoTimeline`).
- **Offsets.**
  - A section's energy is an additive layer against the song's (`SectionEnergy.GenerateSections`,
    `C/SongDecisions.cs:268-271`).
  - A section's key is drawn by id (`SongStream.SectionKey`, `C/SongStages.cs:286`).
  - The tempo factor is set per appearance (see minor 5).
- **Progressions by name or numerals.** A name goes through `Progressions.Named(name, scale, home, drawnCount)`, which
  may return null where the scale cannot play it (`C/SectionGenerator.cs:453-457`), so it is "reported overridden".
  Numerals fit the `int[]` progression before the turnaround, passing chords, held home, vamp and planing edit it. A
  looping section takes the first's chords (`:518-523`), also "overridden".
- **A part's instrument as a decision.** `InstrumentsOverTime.Plan` draws by (section id, `DrawsAs(track)`)
  (`C/SongStages.cs:704`, `C/InstrumentsOverTime.cs:238-255`). The mixer's instrument is render-only (`SongMix`).
- **The identity changes.**
  - `songSkipped` exists (`P/app.js:178`), and `isNamed()` gates link, history, rating and share
    (`P/app.js:919-921, 273-278, 906, 1132, 2977`).
  - Adding `songEdits` and `isCounted()` beside them is straightforward, apart from minor 7.
- **152 trace points.** Confirmed: 152 `public const string` in `C/TracePoints.cs`.
- **The trace does not change the song.** The `IsRunning` branches only record (`C/Expression.cs:807`,
  `C/StopTime.cs:221`, `C/SongStages.cs:915`, `C/PatternGenerator.cs:413`).
- **Response compression.** It is not configured (`Rmg.WebApi/Program.cs`, no `AddResponseCompression`), and it is
  straightforward to add.
- **Phase sizes.** Phases 2a and 2b are consistent with `r2-rolls` §3 (5-6 engine steps). Phase 1 at 5-7 steps omits
  M3's measurement, M4's table and minor 10's public view API. Expect 7-9. Phase 3a omits M5's codec.
