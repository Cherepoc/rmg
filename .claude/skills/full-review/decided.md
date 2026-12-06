# Decided in earlier reviews

Findings raised before and decided against, or kept on purpose, with the reason. A reviewer does not raise one again
unless the code it names has changed since in a way that undoes the reason, and then says so. Added to as findings are
rejected while fixing: the place, what was decided, why.

## Standing

- No machine learning: no model trained on data and no corpus of other music. The generator is rules a person can
  follow, leaned by data; a proposal of another model proposes rules (16 October 2026, the owner).

## From the review of 9 October 2026

### Generation
- `SongFormGenerator`: a build's snare roll over a breakdown is kept; a build over a breakdown is idiomatic.
- `LateEntries`: a part entering at a last chorus's repeat is left as it is; marginal.
- `GenerateInt(min, max)` with `min == max`: kept, an empty range spends its draw so that the draws are as many; documented.
- `HatRolls`, `Ghosts`: reading the song's drum roles, not a section's redrawn ones, is kept; a note's state may not carry the section's role after realizing. Documented.
- `InstrumentsOverTime` ties: a part whose notes are alike (a chug) has no accents; taking a share by order switched a chugging riff's first notes (slow chugs in chords 87% to 68%). Rejected, documented.
- `RhythmicUnconventionality.GrooveHold` defaulting to none: kept, documented as none for a groove as the songs move it; the songs' own uses take no genre's hold.
- `SoloLines` pause weights, `SongLength` weights: weights scaled, not chances multiplied; kept.
- `DrumSolos`' many parameters and its tracks by number: left for when a stage takes the song's decisions whole (named streams, decided against in the roadmap).
- The octave bass and the alternating bass kept as two mechanisms: the two genre choices stay for presets and kept genres, so a merge saves a field and a stream, and a bass playing both (the fifth on strong beats, octaves off them) is a sound worth keeping.
- Kept apart as more code to merge than they save, or a risk to the fingerprint's floating order: the line devices as one table; the pitched parts' definitions; a section's trace helper; the parts' role labels; line notes' chords and the empty tracks over another's state; beats a second; streams in `SongTracks.Create`; a triad's quality (`Progressions` against `ChordNames`); `DrawRests` predicted twice; `TrackGroup`; the line notes' pitch writes (some snap to the scale, some keep the alteration); one-line twins in the lines and the server.
- `Generators.Int()`: kept, its 31-bit seeds feed three generators' draws, which a change would move.
- `DyadicTimelineDescriptor`'s period-and-phase constructor: kept as the tests' way of building a descriptor directly.
- `TimelineEdits`' context: left; constant states, no draws.
- `DrumSounds`' literals in `LiftCues` and `DrumDefinitions`: left as the drums' own note numbers.

### Core foundation and render
- `Midi.cs` writing a GS reset at tick 0: rejected; the page's synth would take the reset too, over the page's live instrument and mix settings.
- `TrackEventStateTimelineMap` keeping emptied tracks: rejected; callers index a resting part's track. Documented.

### Page and server
- The page reading a link's meter or mode past the options: left; the server refuses such settings with a 400 the page shows.
- Visually-hidden copies in the phone query: left; merging them moved the share button's label before the rules that place it (a phone layout test failed).
- The dialogs' shared styles and the editor's choice names written twice: left for a page refactor of their own.
- The phone's `.genre-row` margin: kept; the CSS merge broke a phone layout test.

### Tests
- `SoloTest`'s motif bound 0.42: kept; it separates no answers (0.38) from answers (0.47), and a wider bound would not tell the mechanism off from on.
- `FillGrooveTest`'s tuplet grid kept to halvings to an 8th, documented; telling straight from triplet needs the grid's tuplet class.
- `SongGeneratorSeedTest`'s random seed: kept; the overload's point is a random seed, and a crashing seed shows in the corpus tests.
- `TestCorpus` caching songs with values supplied, by seed and overrides: rejected; thousands of them at about 5 MB each would pass the 3 GB cap (`test.sh`).
- `GenrePresetsTest.APreset_MakesSongs` left apart from the intro's pass: its own seeds and checks.
- The clash measure kept twice: `ChordScalesReportTest` on rendered offsets, `InnerLineReportTest` split by moved notes; different inputs and outputs.
- `TestCorpus.FillLines` and `DrumsFrom` kept as the tests' own statement of the rule rather than calling `FillGenerator`, which would make the fill tests agree with the code by construction.
- A tempo's expression in beats a minute left inline in tests; its few copies differ in where they read the tempo.
- Every song at the sound facet's wild end playing a strong effect is no rule: a strong effect no part may carry is not played; the share stays a calibration.

### Put off to the roadmap, not findings
- The stages' reads and writes declared by each stage; tests that check less than their names (the louder and quieter forms per appearance, a breakdown's chugs, a solo's approach off the beat, the passing kinds' shapes, the melody's joins at every pattern, the busyness reports' facets, the MIDI file's program changes, the stages' hand-offs).

## From the session of 10 October 2026

- `Polymeter`: a copied note takes its new place's chord shape from any pitched part's note in that chord, every part sharing it; a chord's pool index is gone by that stage.
- `SongMap.MeterAt` gives a short last bar its own meter, while `PatternBarAt` and `BeatInBar` count by the section's: deliberate, so that the bar before a section is the bar there is.
- `Solos.WithSoloist` is not gated by a genre's `solos.sections`: gating it would scale one chance by another by hand, or cut the songs' own soloist solos fivefold; a preset that keeps solos rare sets `parts.solo` low instead.
- Jazz's plainest song passes no chord (`PassingChordTest.ThePlainestSongs_PassNoChord`); its turnaround at the plain end is the preset's.
- A pedal wins over a doubling: a bass note a pedal holds is the pedal's, no longer the doubled line's.
- A hook intro quotes its chorus's notes only where the chorus plays in the intro's key and tempo; elsewhere the lines' quote alone.
- Black metal inheriting the songs' ornaments: measured nearly inaudible under its distorted band (0.02 heard difference over 24 songs), so neither a question nor a change.
- The fingerprint's determinism checked only within one process (SongsVersionTest): a second process would need a CLI run of the whole corpus, and a per-process drift would show at once as a version raised on every deploy.
- Performance findings of single paths (Realizer's scans, Solos realizing every track, Chugs, LinePattern's chord lookups, StateMap.With, TimelineEdits, ExpressionRender, Polymeter's ShapeAt, Line's scale notes, EventTimeline's resort, StateMap.Aggregate, StateTimelineMap.Create, Unroll): a profile of 384 songs (2026-10-10) shows none above about 2% of generation, the time spread over allocation and GC; a buffer for StateMap.FromOrderedStates, the largest allocator, measured no gain (20.4 s against 20.0 s). Server GC in the CLI took 20 s to 12 s. Reopen with a profile showing a path above 5%.
- Tests making the same overridden songs again (SoloTest, ExpressionTest, FiguresTest, GenreMelodyRangeTest, StrumTest's GetSwing, ListeningQuestionsTest.Write measuring 128 seeds): left, as a cache of traced songs would press the 3 GB cap (`test.sh`) and the suite's 3m40s is not spent in any one class.
- The page's faders writing the settings on every input event (app.js): left to the page packages, 24.
- genres.db not pruned (GenreStore): a genre is kept for the links that name it, which have no end; its growth is bounded by the 10,000 new genres a day and 20 MB of them (a genre naming every program in every pool is some 27 KB, a preset's about 4), and one network keeps 200 a day at most, so that no client takes the day's genres from the others (the review of 22 October 2026, #374); honest use far below.
- An imported genre's options, amounts and name are not checked on the page (genre-editor): the server reads every request's genre and its refusal reaches the page; a second validator in the page would only drift from it.
- The audio worklet (spessasynth_processor) and the MP3 worker's encoder load from the CDN with no integrity hash: addModule and a worker's static import take none; the import map's three modules carry theirs. Self-hosting them is the remedy if the CDN is ever in doubt.
- Listening mode's sides are named, the song with the device first and the one without second on every song (listening.js): the owner asked to hear what they compare (7 December 2026), as the listener is the operator; kept.
- DyadicRankTimeline.Generate kept though only tests call it: it is how a dozen tests read a rhythm as a timeline.
- The thinning texture (Texture, TextureKind.Thin) may drop the melody among the parts, its order drawn: kept on listening (Synthwave IrBYcTV7F1B's second verse ending on four bars without it), a band's instrumental breath.
- Medieval's raised cadence (cadenceRaise at the songs' own) kept on listening, 5 of 6: the leading tone raised at a cadence is medieval practice (musica ficta, the double leading-tone cadence); only its full major triad on the fifth is later.
- Funk's key changes and pushes, Nu metal's half time, Techno's half and double time and Djent's polymeter kept on listening (10–11 October 2026).
- Per-section chances that stop short of 1 at the wild end (a short bar, a metric modulation, a section's tempo, pushes): a share of a song's sections, which its many sections make near-certain in a wild song but not everywhere; not a song-level chance that must reach 1 (decided 11 October 2026).
- A half count-in, an ending's ritardando and a tempo ramp drawn alike at every end: a song's style, neither plainer nor wilder, as the parts a song has are (decided 11 October 2026).
- A chord soloist's approach asserted off the beat: not testable from the notes, as a stacked note's line may be another soloist's (decided 11 October 2026).

## From the review of 11 October 2026

- The tension (`tension`, a line's strong beat held on a tension) kept to Djent (and Metal's and Nu metal's counter-melody as named): its question heard 3 better, 4 worse and 5 not told apart of 12 (8 October); Black metal's taken out. Not a cut candidate again unless Djent's is heard worse.
- The polymeter's frame (`polymeterFrame`), the melody's inversion (`inversion`) and the pinch's squeal (`pinchSound`) cut on listening: not told apart, heard worse in 5 of 6, and General MIDI's harmonics preferred. Not proposed again.
- A part's tone closes 16 steps at its deepest (`Expression.ToneReach`), short of the filter's reach of 24, as the brightness's floor at 40 is where instruments fall nearly silent: not raised to 24, though listening on 8 October asked for more, which would leave a deep tone no room for a filter; whether the tone earns its place is a listening question (#28).
- 12/8's backbeat is the meter's half-cycle-late cycle (`Meter.Backbeats`), dotted quarters 2, 3 and 4; the heavy figure's added backbeat follows it, as the snare's own backbeat does, until the cycle is measured (roadmap).

## From the review of 16 October 2026

- A part's rhythm leaned by a leader's onsets (foundations proposal #99): rejected for now. It would order the pitched
  parts' generation within a section for a lean that a figure followed at a loose strictness gives, once figures are
  chances (the roadmap's experiment); taken up again only if that experiment is built and an interlocking part is still
  out of reach, with a measure of onsets struck together.
- A genre's fineness moves a part coarser alone (`GenreRhythm.Of`, documented); a value above the middle is not
  refused, the presets' 100s taken out (#61, #339).
- The heavy presets' half and double time as their records tuned them (Heavy metal, Thrash, Symphonic, Black metal):
  the kick's steady figure plays through them; only the descriptions set right (#367, #369, #398).
- Walks of stretches that are no map unit kept by hand: a polymeter's frames (whole sections or several patterns),
  stop time's phrases, the fill lines of `FillGenerator.GetSectionLines` (fill sections, which have no spans); and the
  map-less place of `TimelineEdits` and `Song`, which the fill tests' songs without a map need (#48, #106, #164,
  #170, #171).
- Tests counting a section's bars, phrases or patterns from its start in its own meter, which the map answers alike,
  left as they are where they hold for a short last bar too (#221, #244, #247, #264, #273, #278, #288, #303).
- A drummer's stickings (`sticking`, #341) kept on listening: the eighth round (19 October 2026) heard the songs with
  the genre's stickings preferred 5 to 1 over the songs' own strokes. Not a cut candidate again.
- The shared solo played together (`soloShare.together`, #136) kept beside the twin solo (`solos.twins`): the drawn
  songs' twin chance is 0, so the share is their only way to play a solo together; the twin no longer sets a solo of
  several soloists together over the share, joining a soloist alone (19 October 2026). Not a cut candidate again.
- The inner line over a vamp's marks (#73 of 16 October, #57 of 22 October) left as it is: measured, a held chord run
  across a vamp's marks of the same root plays the line no more often (Dark jazz 8% to 5% of its sections), as the line
  keeps to a held triad or power chord and the presets that name it play sevenths there; the line itself was kept on
  listening (18 October 2026). Not raised again.
- Generation's time measured (the review of 22 October 2026, #246): a song 164 ms at ea7cd3f, 187 ms at 542a12a and
  186 ms after its fixes (AllocationReportTest, 16 songs), 14% more, not the suite's 46%, which more tests and a
  larger cached corpus account for. The one stage grown past 5% of a song is Expression (7.6 ms to 22.6, 12%), its
  time spread across its notes' draws (a chord's classes, a bend's scale distance, the tempo's timeline each under 1%
  of generation in a profile of the fingerprint): three such fixes measured no gain beyond the noise and were left out.
  The mood factor's lookups (#47, #79) and the previews' weighing (#373) appear in no profile above 1%; the page's
  range drag (#298) is not visibly slow. Not raised again until a profile names a path above 5%.
- A hold naming the tracks it holds (#126 of 22 October 2026) not built: 7 of the 10 kinds are the whole band's by
  nature, so a track list would say little the kind does not; package 07 kept each stage out by its own kinds instead,
  and `HoldsTest` reads each stage's kinds against the song's whole holds, which keeps the class closed. Not raised
  again unless a hold of some parts alone is needed.
- A copied part's source as a lookup of its own (#103 of 22 October 2026, `SourceOf(sectionId, role)`) not built: a
  looping section's and a verse over the intro's riff's draws are keyed by `GeneratedSection.LinesFrom` where they
  decide the copied part (the key, the pedal, the polymeter, the figures; package 08, 6c4964d), the one copy the
  generator makes; a lookup by role waits for a copy of another kind.
- Fills given the song's drawn stops (#130 of 22 October 2026) land a drum heard only there elsewhere for nothing,
  harmless; left as it is. Not raised again.
- The lifts walked by the sections, not the plays (#144 of 22 October 2026): a lift is between two sections' energies,
  which an intro's window (its section's first bars) and the ending (its last's) never raise. Not raised again.
- The break on the tune quoting a silent drop's bar or a surf drop's slide (#117 of 22 October 2026): a silent drop's
  bar is rested by the form's edits before the stages run, so the quote cannot hold it; a surf drop is drawn after the
  solos, in a song of instrumental breaks, its bar the melody's. Not raised again.
- Funk's major chords by darkness (#321 of 22 October 2026): counted with their sevenths (645eddb) they fall with
  darkness, 91/42/13%; the reversal was the report's. Not raised again.
- Ambient's narrow tempo range (#333 of 22 October 2026), 69-76 bpm, is its style's; its density by intensity is the
  foundations proposal #76's (ROADMAP). Not raised again.
- The drum solo's double kick and bossa feet (`drumSoloFeet`, #19 of 22 October 2026) kept: each is its style's, a metal
  drummer's 16ths under a solo and a bossa drummer's kick, rare only as their presets seldom solo the drums (Metal's and
  Thrash's drums near the wild end alone), which is their style too; data alone, and too rare to be asked. Not a cut
  candidate again.
- The glide's share (`glideRate`, #29 of 22 October 2026, #35 of 16 October) kept beside the glide's chance: the chance
  decides whether a part slides, the share how many of its changes, an 808's few (Trap's 20, Hip-hop's 30) against a
  lead's half; without it a gliding Trap bass would slide into half its notes. Not a cut candidate again.
- Hip-hop's verses resting the melody (`voice.verses`, #314 of 22 October 2026) kept, heard 6-0 with them on 24 October:
  a beat tape's room for a voice, not an empty verse. Not a question again.
- The Blues riff's power chords (`riff.powerChords`, #92 of 22 October 2026) kept, heard 6-0 against single notes on 24
  October; the fifth over a strong note on the chord's third not changed, as nothing was heard wrong with it.
- Ska's strong effect at the songs' own pool (#350 of 22 October 2026) kept, heard 5-0 against none on 24 October, the
  echo off the bass since (an echo never on the bass, whose low notes it blurs).
- Folk's fuller tune (`rhythm.melody` speed 60, fullness 65, #326 of 22 October 2026) taken, heard 6-0 against the songs'
  own on 24 October, after 2-2 the round before.
- The articulation variants (`articulationModes`, #59 of 22 October 2026) kept, heard 6-0 in Funk against none on 24
  October: a bass slapped on its accents, a guitar muted for a bar, a player's touch. Not a cut again.
- Surf's tremolo-picked lead (`articulation.tremolo`, #352 of 22 October 2026) kept, heard 6-0 against none on 25
  October. Not a question again.
- Surf's beat, the kick on 1 and 3 and the snare on 2, the 2-and and 4 (`oneAndThree`, `surf`), the owner's
  convention for the genre, given on 25 October 2026, beside the train beat and, wilder, the drums' own. Not a finding.
- Jazz's AABA as a cycle (`vvbv+`, #122 of 22 October 2026), heard 6-0 against AABA once and twice on 26 October
  and taken into its pool. Not a question again.
- A Soul song's later chorus reharmonised (`harmonyDevices.reharmonised`, #94 of 22 October 2026) kept, heard 5-0, two
  unsure, on 26 October. Not a cut again.
- Black metal's tremolo carried through its line's rests (`articulation.tremoloThrough` 100), the owner's convention
  given on 25 October 2026: a picked line runs on as one wave, its rests within a phrase filled. Not a question.
- `blackmetal-tremolo` asked a section's long notes picked against none, which the owner did not mean: the device is a
  line heard plain and again picked in one song, built on 25 October 2026 as the tremolo following the energy and asked
  again under the same id from the plain hearing (`ROADMAP.md`, *A tremolo through the song*). Its round 4 answers say
  nothing of that device.
- A part's darker tone (`effects.tone`, #28) kept on listening, 4 to none, two the same (`jazz-tone`, 27 October 2026): not a cut candidate again.
- The metal family's rhythm part an octave down in power chords (`register.rhythm` 0, `OpenChords`) kept on listening, 5 to 1 twice (`metal-rhythm-low`, 27 and 28 October 2026): not a cut candidate again.
- A genre's tuning (`tuning`, Djent's drawn from E to an octave down) kept on listening, 6 to none twice (`djent-tuning`, 27 and 28 October 2026): not a cut candidate again.
- Funk's rhythm guitar open on the clean guitar, its dead notes on the muted one (the muted guitar out of the funk family's rhythm pools) kept on listening, 6 to none (`funk-guitar`, 29 October 2026): not a cut candidate again.
- A part's other sound on its accents (`articulationModes.accents`, a Funk bass slapped) kept on listening, 5 to none, one unsure on a swelling bass (`funk-slap`, 29 October 2026): not a cut candidate again.
- The tempo at a phrase's edges (`rubato`, Cinematic piano's) kept on listening, 6 to none (`film-rubato`, 29 October 2026): not a cut candidate again.
- A heavy appearance's clean guitars driven where it comes back louder (`louderForms.guitars`, Post-rock's) kept on listening, 6 to none (`postrock-heavy-return`, 1 November 2026): not a cut candidate again.
- A heavy appearance's held strings bowed in tremolo (`louderForms.strings`, Cinematic piano's) kept on listening, 5 to none, one the same (`film-bowed`, 1 November 2026): not a cut candidate again.
- Doom tuned down to C (`tuning`, Doom's 42-33-25) kept on listening, 6 to none (`doom-tuning`, 2 November 2026): not a cut candidate again.
- Jazz's walking bass (`figure.bass`'s walk) kept on listening, 6 to none (`jazz-walk`, 2 November 2026): not a cut candidate again.
- Rock's I–♭VII–IV–I (`progression`'s rockLoop) kept on listening, 6 to none (`rock-loop`, 2 November 2026): not a cut candidate again.
- The cadenza (`ending`'s cadenza, Cinematic piano's 20-30-40), its last chord held its bar by the whole band, kept on listening, 6 to none (`film-cadenza`, 5 November 2026), after its button's uneven last hit was fixed: not a cut candidate again.
- Pop's axis, I–V–vi–IV (`progression`'s axis, 70-50-30) kept on listening, 6 to none (`pop-axis`, 5 November 2026): not a cut candidate again.
- Trance's axis in minor, i–♭VI–♭III–♭VII (`progression`'s minorAxis, 50-40-30) kept on listening, 6 to none (`trance-minor-axis`, 5 November 2026): not a cut candidate again.
- Surf's Andalusian cadence, i–♭VII–♭VI–V (`progression`'s andalusian, 70-50-40) kept on listening, 6 to none (`surf-andalusian`, 5 November 2026): not a cut candidate again.

## From the review of 3 November 2026

- `LineProfile.GenerateStep`'s leap chance, `(1 - stepwiseness) * MaxLeapChance` (#68): kept. The stepwiseness is a share of
  the line's moves, not a lean of a choice, so the leaps taking the rest of the share is a proportion rather than a chance
  multiplied by hand; a tilt would make a wholly stepwise line leap now and then, against `LineTest`'s rule that it never
  does, and redraw every song for it.
- Orchestral's drum marks at its own amounts (`marks`, often 55, swells 70) kept on listening against the songs' own, 6 to none (`orchestral-marks`, 5 November 2026): not a cut candidate again.
- Techno's mutating groove (`mutation.bars`, 0-5-15) kept on listening, 5 to none, one the same (`techno-mutation`, 5 November 2026): not a cut candidate again.
- A riff landing on a chord at a section's start (`lineChords.riff`, 50) kept on listening in Funk, 6 to none (`funk-riff-chord`, 5 November 2026): not a cut candidate again.
- Disco's counter-melody run into a section (`lineRun.counterMelody`) kept on listening, 6 to none (`disco-run`, 5 November 2026): not a cut candidate again.
- A solo's run landing on the change (`soloLanding.runs`) kept on listening in Jazz, 6 to none (`jazz-landing`, 5 November 2026), after Rock's was not told apart: not a cut candidate again.
- Jazz's solos each a line of their own (`solos.own` 100) preferred on listening to half replaying the head, 6 to none (`jazz-solo-own`, 5 November 2026): own raised to 0-85-100 in every preset whose solos improvise, the folk presets' kept (2a398569, 20 November 2026).
- The songs' own instrument switches (`instrumentSwitches.sections`) kept on listening in Rock, 6 to none (`rock-switch`, 5 November 2026): not a cut candidate again.
- A swung Soul song shuffling its 8ths (`feelValues.sixteenths` 0) preferred on listening to its 16ths swung, 6 to none (`soul-shuffle`, 5 November 2026); made in 56da4232.
- Chiptune's lead gliding (`glide.lead` 0-10-20) preferred on listening to none, 6 to none (`chiptune-glide`, 5 November 2026); made in 0184638a, the 16-bit game's 0-5-15.
- A genre's drum stroke at a Values 0 (`drumStrokes.crossStick` 0) leans the stroke to its least odds, never out: Dungeon synth's cross-stick 5% of its snare notes and Orchestral's 4% kept (#277 of 20 November 2026), as a Values choice leans and does not decide (CLAUDE.md).
- The soloist's patterns as a choice (`soloPatterns`, every option at 1-1-1, named by no preset) kept (#87 of 20 November 2026): the choice a listening question asks each pattern by, against itself off, and a genre's to lower.
- The bass's fill under a driven riff (`LineDoubling`, 71c8e7da) cut on 21 November 2026 (b3d3f30d) as dead in 719 songs at offset 0, and brought back on 24 November (d359a5c5) as a stage of its own after the instruments are planned (`Bass under a driven riff`, `LineDoubling.UnderDrivenRiff`), as Nu metal's seed 118 at 7800000000 rested its own line through a phrase of the riff's: rare, and the rule `DrivenRiffBassTest` asserts needs it. Not a cut candidate for its rarity.
- The louder forms' program lists kept beside the section's sound by its energy (#71 of 20 November 2026, 21 November): the rule moves a part only within its pool, which the song starts from at every conventionality, and most pools leave a form's sound out (Post-rock's driven guitars and bowed strings, the heavy presets' clean and acoustic guitars), so replacing the lists would lose postrock-heavy-return, film-bowed and doom-calm-lead; a set of sounds a section may move to apart from the pool would be new genre data (LouderFormsByRuleReportTest).
- The band's stutter into every drop, the snare rolling there or not (#3 of 27 November 2026, kept 29 November): Djent's drops roll at 0 and its guitars build into them (`TremoloTest`'s djent case); writing `Hold.Build` for every drop instead would keep the stages that keep out of a build out of drops with no build heard.
