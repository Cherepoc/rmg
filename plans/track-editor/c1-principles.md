# Critique 1: the plan against the principles, and what could be smaller

Read: `CLAUDE.md`, `plan.md`, `01-facts-engine.md`, `01-facts-page.md`, and the code where a claim needed checking
(at `fe19afbe`). The `r1-*.md` files were not read. `C/` = `Rmg.Core/Composition/`.

Count: 2 blockers, 5 majors, 8 minors, 4 nitpicks.

## Blockers

### B1. A take per stream member cannot roll one part: the pitched parts share one member

**Evidence.** Plan, model 4: "Every `SectionStream` member ... gets a concern: harmony, drums, arrangement, or a
`TrackRole` ... The take is applied at the few places streams are made (`SectionGenerator.StreamSeed` ...)". But a
section's pitched parts all draw from **one** member, keyed by track after the member:
`Stream(sectionId, SectionStream.PitchedTracks, trackNumber)` (`C/SectionGenerator.cs:794`), which is
`Seeds.Derive(StreamSeed(sectionId, stream), place)` (`C/SectionGenerator.cs:214`). A take applied in `StreamSeed`
rolls the member, so "another melody for the chorus" rolls the chorus's chords, bass, pad, counter-melody, riff and
rhythm too. Other members are shared by every part as well and fit none of the four concerns: `Length`,
`PhraseScheme`, `Form`, `BarStates`, `SectionState`, `Unconventionality`, `Course` (`C/SectionGenerator.cs:1538-1620`).
Phase 2's headline roll cannot work as written.

**Fix.** Make the concern data on (member, place kind), not on the member alone. A member keyed by a track takes the
role of the track at that place (asked through `TrackRole`, never the number), and its take is applied after the place
key: `Derive(Derive(StreamSeed, track), take…)`. Add a fifth concern, "the section's shape" (length, phrases, scheme,
bar states, course), which rolls everything that hangs on it. State in the rule test that a keyed member is checked
for each place kind.

### B2. A take derived as `Seeds.Derive(streamSeed, take)` lands on other streams' seeds

**Evidence.** Plan, model 1: "the stream's seed is derived once more by it (`Seeds.Derive(streamSeed, take)`)". Places
are derived the same way: `Stream(id, member, place) = Derive(StreamSeed(id, member), place)`
(`C/SectionGenerator.cs:214`), and `Stream(s, place) = Derive(Derive(seed, s), place)`
(`C/SongGenerator.cs:110-113`, `C/SongDecisions.cs:126-129`). So take *k* of a stream that is also used with places
is the original stream of place *k*. A take applied at a section's root, for "roll this section", is worse:
`Derive(Derive(root, id), k)` is `StreamSeed(id, member k)`, so the rolled section's member *m* draws exactly what the
original section's member *k* drew at place *m*. For example, take 56 of a section gives every member the original
`PitchedTracks` stream of track *m*. CLAUDE.md, Streams: "a part's keyed by its role or track and never shared with
another part's". Takes 1-3, the ones actually pressed, collide with the low places and members (`Scale = 1`,
`DrumPresence = 2`, `Percussion = 3`).

**Fix.** Salt the take with a domain of its own, a number no stream or place uses. For example, reserve a
`SongStream` member `Takes` (166) and derive `Derive(Derive(streamSeed, (long)SongStream.Takes), take)`, or key it
with `Seeds.Key`. Add a rule test that no take seed equals any stream seed of the song.

## Majors

### M1. `Decide` duplicates the trace, for a reason that does not hold; the view duplicates `SongDescription`

**Evidence.** Plan, API: the view is "not read off the trace, which is several times slower with `explains`". The
trace records entries and their typed values without `explains`; only the per-layer contributions cost
(`Rmg.Core/Events/StateTrace.cs:116-119`: "the entries and their values are recorded either way").
`SongDescriptions.Describe` already uses `explains: false` (facts-engine §7). The plan then builds the map's facts
again "from `SongMap` and the state, as `SongDescription` reads them today", which is a second describer. There are
already 152 typed `TracePoints`, and `SongDescription` already has sections with bars, energy, density, texture,
parts, chords and key changes (facts-engine §6). CLAUDE.md, Generalization: "Prefer one mechanism that covers several
cases".

**Fix.** Make `Decide(at, decision, drawn)` apply the given value and **record the trace point**, one call in place of
`StateTrace.RecordSong`/record at each such draw. The view is then the trace (explains off), filtered to the decisions
and grouped by address, plus `SongDescription` extended with the bar table and plays per part. Measure the cost of a
trace with `explains: false` on 64 songs before ruling it out. The completeness test becomes: every section- or
part-scope `TracePoint` is either givable or listed as not givable.

### M2. "Deepest wins" fails for the instrument: the song's given instrument is a render mix that erases section changes

**Evidence.** Plan, phase 3 gives "a part's instrument in it [a section]" and model 1 says "part-in-section over
section over song". But the song-level instrument is not a decision. It is `SongMix`, render only
(`Rmg.Core/Rendering/SongMix.cs`), and a given one drops every program change of the track:
`ProgramChanges = x.Mix?.Instrument is null ? x.Track.ProgramChanges : []` (`Rmg.Core/Rendering/Render.cs:299`). The
page does the same live by locking the channel's program (facts-page §4, `setChannelInstrument`). So with a song
instrument given, a section's given instrument is silently not heard. The shallowest wins, and the rule "a choice is its
deepest layer's (`CreateLowestLayerWins`)" is broken.

**Fix.** Either give the part's instrument as state, at the track depth of the `Instrument` kind (which is
lowest-layer-wins, facts-engine §2), so that a section's own wins over it, with the mix left to volume and pan. Or
state that a section's instrument is offered only while the song's is drawn, and grey it with the reason otherwise.
The first is the general one.

### M3. A given section key, tempo or energy: an absolute value or the section's own amount? The plan does not say

**Evidence.** Plan, model 1: "The deepest address wins". That holds for lowest-layer-wins kinds only. Key offset,
tempo and energy are additive: "a deeper layer adds to, it does not replace, the value above" (facts-engine §2).
CLAUDE.md, Architecture: "only an amount that adds, a velocity or an offset, is additive". If a section's tempo is
given as an absolute bpm, a later song tempo edit leaves the bridge at its old bpm. That contradicts model 5 ("Tempo,
key ... the notes and the form stay"). If it is the section's own offset, the inspector must say so.

**Fix.** A given section value of an additive kind is the section's own amount (its offset from the song: a key lift,
a tempo step, an energy step), shown with the resulting absolute value beside it. A song edit then moves it with the
song. Add a "Used as given" rule case: song tempo given, then a section tempo given, then the song tempo changed
again.

### M4. The locality rule fails as written: spills the plan does not name

**Evidence.** Plan, tests: "a roll of a section's concern leaves every other section's state before `Realizer` as it
was, the spill named in the model excepted". The model names the voicing and register carries, reharmonisation, and
loops. The code also reads across sections before the Realizer:
- `DrumCoverage.Cover` spreads every song drum over all sections after each section's drums are drawn
  (`C/SongDecisions.cs:379-385`). Rolling the chorus's drums can move a drum into or out of the verse.
- A given length leans every section's plays by one lean, chosen over all of them (`NearestLean`,
  `C/SongDecisions.cs:395-405`). A section whose phrases or length are rolled moves every section's plays.
- Late entries read all the energies, and fills and lift cues read the next section's energy (facts-engine §9). A
  given section energy changes the section before it.

These are right by "what is made from it follows", but they are not in the list, so the rule fails on its first
corpus.

**Fix.** Split it. **Rule:** a roll changes no stream seed outside its address and concern. This is checkable
directly and is the "keeps the number of draws" guarantee. **Calibration:** what changed outside the target, by
cause, over 64+ songs with the roll on and off, with a wide bound and the range seen. If a named rule is wanted, list
the cross-reads above as data, each with its cause, rather than "the spill named in the model".

### M5. "Every value a section draws givable", enforced by a completeness rule, is far larger than phase 3

**Evidence.** Plan, "What it is": "every value a section draws givable". Plan, "Keeping it complete" and "Tests":
"no decision outside `Decide`". Phase 3 lists six decisions (energy, parts, key/tempo/meter, soloist, instrument).
The 75 section members draw many more values, each needing `Decide`, a domain of options, a `Check` range and an
address. As a rule, "no decision outside `Decide`" cannot be tested either: nothing can find a draw that never called
it. CLAUDE.md, Principles: "Algorithmic simplicity ... drop a realistic constraint when it costs special cases".

**Fix.** Keep completeness for **rolls**: it is cheap, since every stream gets a tag (with B1's fix), and it is what
makes every aspect reachable. For **givens**, start with phase 3's list and grow it on demand. Enforce it as in M1:
every traced section or part decision is either givable or listed as not givable. A test can check that, because the
trace points are an enumerated set.

## Minors

### m1. Given section values and the genre's pool: the plan does not say what the options are

**Evidence.** Plan, inspector: "the options it may take". CLAUDE.md: "A genre's pool keeps to the options it names".
Song-level givens today step outside the genre: a given meter skips the genre-weighted draw
(`overrides.Meter ?? Meter.Draw(..., genre)`, `C/SongDecisions.cs:241`), and `SongOverrides.Check` does not check the
genre at all (`C/Unconventionality.cs:170-205`). The pool rule governs draws, and "Drawn or given" says a supplied
value "is used as given". So stepping outside the pool is consistent with the rules, but the plan must choose it.

**Fix.** Offer the decision's whole domain, the same one `SongOverrides` accepts. Mark the options the genre's pool
names at any conventionality (`ByConvention.Filled` over the range) as the genre's, and the rest as "outside the
genre". Have `Check` reject a given value the later draws cannot play, so that it fails rather than producing an
empty part. State in the plan that a given value ignores the section's conventionality, as a song-level one does.

### m2. The form pinned by the page is a hidden given; the section could be addressed by what the page shows

**Evidence.** Plan, model 2: the first section edit silently adds `SongOverrides.Form`. After that, a tempo or length
edit behaves differently from the same edit on an unedited song. "Asks first ... a song-level edit that would change
the form (the length ...)" no longer applies once the form is given, so the sentence contradicts the pin.

**Fix.** Address sections by role and ordinal (Chorus, Bridge 2), which is what the page shows and what a
conventional form's one id per role means (`C/SongForms.cs:170-173`). Resolve it to the id at draw time, and orphan
only Free-form ids and roles that are gone. `SongOverrides.Form` then waits for phase 5, where it is needed. If the
pin is kept, show it as a chip "form kept by your edits", and drop the "asks first" sentence for length and tempo.
Either way, check that a given form makes, or skips, the `SongForm`, `Structure` and `SongEnds` draws
(`C/SongDecisions.cs:260`) so that round trips hold.

### m3. Parts made from another's line must not be rollable apart

**Evidence.** CLAUDE.md: "a part made from another's notes, a doubling, a soloist's track or a hook intro, takes ...
its source's choices only where it plays the source's line". The riff twin draws as the riff (`DrawsAs`,
`C/SongDecisions.cs:156`). The plan gives every `TrackRole` a concern, `RiffTwin` included.

**Fix.** Route a roll of `RiffTwin` to `Riff`, or offer none. Show doublings and the hook intro as following their
source, with the dice on the source.

### m4. One song, one name: canonicalise the edit list

**Evidence.** "Take 0 is the song's own", yet `{take: 0}` and no entry make the same song under two names. The same
holds for a given value equal to the drawn one and for an orphaned edit. The name and the ratings are keyed on the
edits ("its ratings are kept apart").

**Fix.** `Check` rejects take 0 and duplicate addresses. The name is built from the canonical list: sorted, and
without orphans (kept in the settings, not in the identity). A pin of a value equal to the drawn one stays a given,
because it is meant to survive versions.

### m5. Cut the 16-answer cache

**Evidence.** Plan, change list: "the last 16 answers are cached by their request, so undo is instant". A remake costs
0.1-0.3 s (facts-engine §7), and the page already keeps playing until it lands. The cache is a second path to a song
that must also be dropped when the version moves.

**Fix.** Undo is a remake. Add a cache only if the page tests or use show undo to be slow.

### m6. Cut "the page keeps the MIDI of the song as last heard"

**Evidence.** Plan, model 6. The page persists no MIDI today (facts-page §2, Storage), so this is new storage per
history entry. The same model accepts drift "as a seed does", and ratings are already keyed by version.

**Fix.** Treat an edited song like a seed: remake it under the new version and say it may differ when the stored
version is older. Drop the stored MIDI.

### m7. Defer "this chorus only" out of phase 3

**Evidence.** The per-appearance scope needs takes and givens at `AppearanceStream`/appearance keys
(`C/SongDecisions.cs:135-141`) as a second address kind. It also needs a scope switch in the inspector and its own
orphan cases (appearances move with the length). Owner question 3 is still open.

**Fix.** Phase 3 gives and rolls per section only. Add appearance scope as its own step once question 3 is answered.

### m8. Phase 6 duplicates phase 3 at the highest cost

**Evidence.** A genre choice per section or part ("~230 call sites", XL) is a second way to force what phase 3's
givens and phase 2's rolls already force at a section. CLAUDE.md: "Prefer one mechanism over a case each."

**Fix.** Drop phase 6 from the plan, or recast it as "a given value at a section for a decision a genre choice
drives", which phase 3's mechanism already carries. Keep the scope tag on genre choices only if that is the route.

### m9. Links break after a version that renames a decision

**Evidence.** API: "an unknown decision or a value out of range fails". Model 6 says given values survive versions,
and `&edits=` links persist. A renamed or removed decision makes an old link fail outright.

**Fix.** Give decisions and concerns stable names or numbers, never reused, the way `SongStream` is "never
renumbered". When the request's edits come from an older version, an unknown name is orphaned, not failed. It still
fails for a request of the current version (no silent defaults).

## Nitpicks

- **n1.** Model 1 says "No lock as a third kind" and then "the UI says what a lock keeps". Call it a pin throughout.
- **n2.** Key and tempo share `SongStream.Common`, so a key roll pins the tempo. The tempo chip then reads "set by
  you" for a value the user never set. Label it "kept while rolling the key", or say so in the change list.
- **n3.** The view's bar table repeats what the MIDI carries (tempo and meter events, which `harmony.js` already
  reads). Only section starts in bars are new. Keep it if it is simpler, but say why.
- **n4.** "Orphaned ... applied again if its target comes back": with the form pinned, this only happens through form
  edits (phase 5). Say so, so that nobody builds re-application in phase 2.

## Checks that passed

- **State decides, `Realizer` realizes.** Both edit kinds are decisions before the notes. No note patches, and the
  reason is given (doublings, the riff twin, the hook intro and reharmonisation read the state). The `Realizer` is
  untouched.
- **A decision after assembly** (fills by appearance and offset) is rolled at its stage's own seed (`FillGenerator`
  `PlaceKey`), not as a render flag.
- **Streams, absent edits.** No take means no derivation, so the corpus is unchanged (`CorpusFingerprintTest`, "0 of
  256" per step). Takes are 64-bit (`Seeds.Derive(ulong, long)`). A given value is drawn and then replaced, as
  `SongOverrides` does, so it moves no other draw (subject to B2's salt).
- **Drawn or given.** Givens follow the `SongOverrides` semantics (draw and replace, used as given). Report and inspector
  keep the drawn/given distinction already in `SongReport` (`Drawn<T>`).
- **Ask a track's role.** Parts are addressed by `TrackRole` (B1's fix keeps that for the keyed stream).
- **A decision reads what it is about.** Rolled chords leave the melody's draws and sing it again over them. The hook
  intro and loops follow their source.
- **Songs change on purpose.** The changes that would redraw songs (streams keyed by role in phase 5, a draw split off
  `Common`) are raised as owner questions rather than slipped in.
- **No silent defaults.** Orphaned edits are returned and shown, never dropped or applied elsewhere, and unknown
  decisions fail (see m9 for the version case).
- **Measure.** "Round trip" (every drawn value given back makes identical MIDI) and "Used as given" read typed trace
  values. These are good rules. The spill calibration is on 64 songs (see M4 for its shape).
- **The page tested in a browser.** About 10-15 Playwright tests, phone overflow included, and canvases clicked by
  computed coordinates.
- **Reuse.** Notes come from the MIDI already parsed by spessasynth rather than a second notes payload. Mutes and solos
  stay page-only. Remakes reuse `scheduleRegeneration`. One request makes the song once.
