# Track editor, research 2: given values, pins, the form and the view

Checked against the code at `fe19afbe`. Nothing built or run. `C/` = `Rmg.Core/Composition/`. Each finding below was
re-read in the code before it was used; where a critique's claim was wrong or incomplete, that is said.

## Summary of the resolutions

1. **Pin the arrangement, not just the form.** At the editor's first edit of any kind, the page gives back the form
   (`SongStructure`) and every section's **passes** (plays as heard). Then the length target is never read, a tempo
   edit keeps every bar, and a pin never needs a step value. This closes feasibility B1 (length), M4, and user M7 and M8.
2. **Exact values everywhere the editor goes.** The view reports drawn values exactly; `edits.given` takes exact
   values; the step sliders stay a separate, lossy path (B1).
3. **Address sections by role and ordinal**, resolved against the form in force. Never by id.
4. **Locality becomes three rules and one calibration.** A given equal to the drawn value changes nothing. A take
   changes only its own seeds. Under the pin, the bar table changes only where a section's shape was edited. The
   **reach** of an edit, outside its target and by cause, is the calibration.
5. **`Decide` writes the trace.** The view is the trace (with `explains` off) plus a `SongView` built beside
   `SongDescriptions`. Completeness is a table over `TracePoints`.
6. **Additive things are given as the section's own amount**, an offset from the song. Lowest-layer things are given
   as absolute values.
7. **Phase 3 is about 13 decisions.** A section's progression joins it (from templates, then numerals), and so do
   devices on or off, given as the decision's own bool rather than as a genre patch.

---

## Findings

### Feasibility B1: steps vs exact values; length is rendered seconds, while a given length is a target

**Verified.**
- `SongReport` maps every amount to a step:
  - base and facets: `StepScale.ToStep`, `Rmg.WebApi/Songs/SongReport.cs:63-66`
  - tempo: `TempoScale.StepOf(draws.Tempo)`, `:79`
  - swing: `:83`
  - length, from the **rendered** seconds: `LengthScale.StepOf(rendered.Seconds)`, `:84`
  - mood: `:85-86`
- The meter is reported as an option index (`Meter.OptionOf`, `:81`). But a drawn meter is `Meter(Groups)`
  (`C/Meter.cs:13`), and `Meter.Draw` draws the groups' order inside an option (`C/Meter.cs:61`). The index alone does
  not round-trip.
- The request turns steps back into amounts (`GenerateSongRequest.cs:214-227`).
- A drawn tempo is a dyadic multiplier (`SongGenerator.TempoGenerator`, `C/SongGenerator.cs:18-23`), or a whole bpm in
  a genre's range (`TempoIn`, `:131-135`). Neither is on the step grid.
- The length target is `overrides.Length ?? genre range ?? null` (`C/SongDecisions.cs:255-256`). It is read only by
  `SongForms.Generate` (`:260`) and the plays lean (`:393-405`). It is not kept on `SongDecisions` or `SongDraws`.

**Resolution.**
- The view reports exact values:
  - base, facets, darkness and intensity: doubles
  - tempo: the `Tempo` state value, a multiple of `Meter.BaseTempo`
  - meter: its groups
  - scale: its name
  - swing: `SongDraws.SwingAmount`
  - the length target: its seconds, or "none"
- `edits.given` takes exact values, and a pin copies them. The sliders keep their steps. Where the page shows a value
  the slider set, it shows the step.
- **Length needs no round trip at all.** The pin (next finding) gives the form and every section's passes. With both
  given, the target is read nowhere:
  - `SongForms.Generate` is skipped. Its three streams are fresh contexts, so skipping them moves nothing
    (`C/SongDecisions.cs:260`; streams are created per call, facts §3).
  - `NearestLean` is skipped. `DrawPlays` makes fresh streams, so the lean's trial draws consume nothing.

  This removes the "a genre without a length range" case (3 of 50 presets): no `SongOverrides` value for "no target"
  is needed.
- Drum pieces: whether giving the drawn pieces back rebuilds the same set is unverified (`C/DrumPieces.cs:46-55`
  re-derives the setup from the pieces). If the round-trip test fails, drum pieces are listed as "not pinnable", and a
  pin leaves them drawn.

**Phase.** Exact values in the view: phase 1. `edits.given` with exact values and the round-trip rule: phase 2, with
the pin.

### Feasibility M4, user M7 and M8: what a tempo edit moves, what must be pinned, how sections are addressed

**Verified: what tempo reaches.**
- Before assembly:
  - the form and every section's plays, only through a length target (`SecondsOf(tempo)`, `C/SongDecisions.cs:251-253,
    393-405`)
  - swing: the swung period (8ths or 16ths) and the heaviest amount allowed (`Groove.SwungPeriod`, `Heaviest`,
    `C/Groove.cs:217, 225-243`)
  - the waltz (`C/Groove.cs:288-330`)
- After assembly, these read seconds per beat: articulation choices, articulations, ornaments, drum ornaments, drum
  solos, broken pulse, fills, pocket, solo lines, rubato, the hook intro's slide and expression (files listed by
  `grep SecondsPerBeat|StateKinds.Tempo`; `C/SongStages.cs:862, 886`).
- Section meters, phrases, phrase bars, short bars, the form plan (intro, ending) and the last repeat read no tempo
  (`C/SongDecisions.cs:317-356, 390, 615-617`).

**Verified: what fixes the played list.** It is `played = sectionIds + last repeat + fading` (`:418-420`):
- fading depends only on the ending (from the `Form` stream) and on the **last section's plays** (`Fading`, `:387`)
- the last repeat is drawn from its own stream (`:390`), and is gated by the fades (`Repeats`, `:388`)

So form plus each section's plays fix the played list. Pinning the list itself is unnecessary.

**Resolution: the arrangement pin.**
- **What is pinned.** At the editor's first edit **of any kind** (user M7), the page adds one edit:

  ```
  arrangement: { form: SongStructure, passes: { "<role>#<ordinal>": n } }
  ```

  - `n` is the passes heard: `SectionLength` plus one for a deceptive cadence.
  - New `SongOverrides` fields: `Form` and `Passes`.
- **How a given count of passes is applied.** In `Generate`, a given `n` replaces `DrawPlays` (drawn all the same).
  Where the section's harmony deceives and `n >= 3`, the deceptive cadence takes the last two passes (`drawn = n - 1`).
  Otherwise there is no deceptive cadence, and the trace says it was overridden.
  - Round trip: drawn `d` with a deceptive cadence gives `n = d + 1`, so `d` comes back exactly.
  - This makes "the map stays" hold even when a harmony take turns a deceptive cadence on or off.
- **What follows from it.**
  - The length target is not read, so a pin needs no length.
  - A tempo edit keeps every section, bar and appearance. The page says what plays differently at the new tempo:
    swing's subdivision and ceiling, the waltz, fills, ornaments, articulations, pocket and drum solos. "The notes
    stay" was wrong, and the plan should drop it.
  - The length chip shows the derived length, in actual seconds (user M8).
- **A length edit under the pin** replaces the pin's `passes` with a target, keeping the `form`. `NearestLean` then
  leans the sections whose passes the user did not set. A user-given count of passes is a separate edit, deeper, and
  kept. Result: "make it longer" plays more passes of the same sections, and no edit is orphaned.
  - A new form is a separate action: "Let the song choose its form". It drops the form pin and lists the section
    edits that will be re-resolved or orphaned, with Cancel as the default.
- **The pin is visible.** A song-bar chip reads "Form: kept (V C V C B C)", with its own revert. This settles
  principles m2's "hidden given".
- **Song-level edits under the pin.** Experimental, a facet, the genre and the mood keep the arrangement. A form-facet
  edit then changes the sections' own shape draws (meters, phrases, short bars), but not the form or the passes.
- **The form pin may become invalid.** If a song edit makes the form unplayable (a riff-section form after the riff is
  given out, `C/SongForms.cs:180-193`), `Check` reports the form pin as orphaned: the form is drawn, and the edits are
  re-resolved by role. A form the genre's pool leaves out stays given, marked "outside the genre" (see m1).

**Resolution: addressing.**
- A section edit is stored as `{role, ordinal}`. The ordinal is the section's place among the distinct sections of
  that role, in order of first appearance. It is resolved against the form in force at draw time:
  - Conventional forms have one id per role (`C/SongForms.cs:170-173`), so the ordinal is always 1 and "Chorus" is
    exact.
  - Free forms are all `Free`, and ordinals tell them apart.
  - Intro, outro and a riff section have their own roles.
- An appearance is `{role, ordinal, timesBefore}`, the same pair as `AppearanceKey` (`C/SongDecisions.cs:141`).
- Under the pin, resolution is exact.
- After a form change:
  - A given value keeps its meaning: "the Chorus at energy +0.4" lands on the new Chorus.
  - A take does not, because the new Chorus's id, and with it its streams, may differ. A take there is "another
    random chorus". The page marks re-resolved takes "re-applied to the new form".
  - A role that is gone orphans the edit (user M8: nothing silently lands on the pre-chorus).
- Ids never appear in an edit, so phase 5 (form edits) needs no id migration.

**Phase.** The pin and role addressing: phase 2. Takes need them, and the first take is the first edit.

### Feasibility M1, principles M4: locality

**Verified couplings, before the `Realizer`.**

| Cause | What it reaches |
|---|---|
| `DrumCoverage.Cover`: one stream over every section's kit (`C/DrumCoverage.cs:22-62`, `C/SongDecisions.cs:378-385`) | A section's drums can add a drum to another section's kit |
| `NearestLean`: one lean over every section's plays (`:393-405`) | Every section's plays. **Gone under the pin.** |
| Section energies feed `SectionEnergy.MeanDistance` (`:306`), which leans every section's drum moves (`C/SectionGenerator.cs:99`) and every section's instrument switch (`C/InstrumentsOverTime.cs:206`) | A given section energy moves other sections' drums and instruments |
| Late entries: one stream over every appearance's energy (`:439-445`) | Which parts enter when |
| `SoloistSolo`: one stream over every appearance (`Solos.WithSoloist`, `:477-485`) | Which appearance the soloist takes |
| An appearance's rests are intersected with the previous appearance's (`C/SectionGenerator.cs:1332-1333`) | Later appearances of the same section (only at appearance scope) |
| `LiftsInto` reads the next appearance's energy (`C/SongDecisions.cs:56`), used by lift cues, ensemble hits and fills; stop time's chance is energy-tilted (`C/StopTime.cs:69-70`) | The section before an edited section |
| Key preparation chains (`KeyChange.Prepare`, `C/SongStages.cs:301-312`) | The chords before a key change |
| Section tempo modulation reads the previous appearance's tempo (`C/SectionTempo.cs:85`), and ramps ease over the bar before (`:110+`) | The next and previous sections' tempo |
| Swing reads every section meter (`C/SongDecisions.cs:359`) | A section's meter edit changes the song's swing and lilt |
| The intro reads the first section's phrase bars and hook (`:363-371`) | The intro, from the first section |
| Loops take the first section's chords, lines and devices (`C/SectionGenerator.cs:246-282, 1180+`) | Loop sections, from the first |
| Reharmonisation is decided under the melody (`C/SongStages.cs:476-481`) | A later appearance's chords, from a melody edit |
| `Realizer` voicings and line registers carry across sections | Later octaves |

**Resolution: the rule as three rules plus a calibration.** "Leaves every other section's state as it was" is not a
property the engine has, and should not have: these couplings are what "made from it follows" means.

- **Rule 1, draw-neutral givens.** For each givable decision, over 64 songs, giving the drawn value alone at its
  address makes identical MIDI. This is the observable form of "a given moves no other draw", and it catches any
  given path that changes the number of draws. Its full form is the round trip: every decision at once, plus the
  arrangement pin.
- **Rule 2, takes stay at their address.** The take table changes the seed only for (member, key) pairs at its
  address and concern. This is a unit test on the table, plus the completeness test that every stream goes through it.
  It belongs to the rolls cluster (`r2-rolls.md`).
- **Rule 3, the map stays.** Under the pin, an edit changes the bar table (bars, meters, positions in beats) only
  within sections whose shape it edits: meter, phrases, phrase bars, passes, short bar. It also changes the intro, if
  the first section's shape changed, and the ending, if the last's passes changed (fading). A tempo edit changes
  seconds only.
- **Calibration, reach** (an explicit report test). For each edit kind, on 64 songs with the edit on and off,
  measure the share of other (appearance key, part) cells whose notes changed. Compare per (appearance key, bar in
  appearance), so that shifting spans do not count. The changes are split by cause:
  - **register only:** same rhythm and pitch classes, a different octave
  - **follows:** cells the plan's propagation names, such as a section's melody after its chords
  - **coupled:** a trace decision at another address differs. Grouped by trace point, this names the coupling:
    `Kit` for drum coverage, `Arrangement`, `LateEntries`, `Solo`, `Fill`, `LiftCue`, `StopTime`, `KeyPreparation`,
    `Reharmonisation`, `InstrumentOverTime`, `SectionTempo`, `Swing`
  - **unexplained:** none of the above. Its share should be near 0, and the report lists the songs it comes from.

  The test bound is wide (for example, unexplained under 5% of other cells, with the range seen written beside it). The
  target table lives in the report. The table above is kept as data, one row per coupling with its cause. The page's
  diff can use it to say "fill into the chorus changed: follows the chorus's energy" (user minors 12 and 6).
- **Not to cut:** `DrumCoverage` on per-section streams. Its reach is its purpose ("every drum the song has is heard",
  `C/DrumCoverage.cs:6-12`), and cutting it changes every song.

**Phase.** Rules 1 and 3 and the calibration: phase 2 for takes, extended in phase 3 for every new given.

### Feasibility M5: "which parts play"

**Verified.** In `Appear` (`C/SectionGenerator.cs:1311-1399`), the resting set comes from:
1. the drawn rests, intersected with the previous appearance's
2. the parts still held back, and those entering
3. a breakdown's rests and plays
4. the section form's leaves and plays
5. `KeepingHarmony`
6. three never-silent fallbacks
7. a drum solo, a pitched solo making room, and a solo's background
8. the texture's phrase rests

After that, stop time, drops, kick-out bass and call and response silence spans inside a part that plays.

**Resolution.** What is given honestly is **the section's arrangement**: the set of parts resting, before the solo and
the texture.
- **The given set replaces** rules 1-5: the drawn rests and their intersection, held parts and entries, the
  breakdown's and the form's rests, and `KeepingHarmony` (user m11: the given value wins, and is not "kept in").
  - This is the deepest-wins reading: the section's own choice over the song's late entries and over its own drawn
    form.
- **Never silent still applies.** If the given set leaves nothing with notes, the fallback plays the parts, and the
  trace records the override: "plays the X, the section had nothing else". `Check` cannot know which parts have notes
  in advance; the page greys "rest every part" anyway.
- **Solo and texture are their own decisions.** They act after the given set, and are givable in the same inspector:
  "Solo: none / by X" and "Comes in: steady / as drawn". A solo's room-making ("the pad rests for the solo") is shown
  as that decision's effect, not as an override.
- **Devices that silence spans** (stop time, drops, kick-out, call and response) are not "rests". A part given as
  playing plays in that section, with those devices' gaps. "Used as given" is tested on the notes:
  - a part given as resting starts no note inside the appearance's span (a carry from before excepted)
  - a part given as playing has notes there, unless a recorded override says otherwise
- **Unverified:** whether a doubling writes a resting part's notes into its own track (`LineDoubling` copies a source
  into the doubler's track). The rule test will show it. If it happens, the doubling keeps out of a part given as
  resting.
- **Scope.** Section scope only ("every chorus"). Appearance scope ("this chorus only") needs the intersection with
  the previous appearance's rests to read the draws without the given, or a given rest in chorus 1 spills into
  chorus 2. It waits with the rest of appearance scope (principles m7).

**Phase.** 3.

### Principles M2: a given instrument per section is not heard under the song's given instrument

**Verified.**
- The song-level instrument is `SongMix`. Where it is set, the renderer drops every program change of the track:
  `ProgramChanges = x.Mix?.Instrument is null ? x.Track.ProgramChanges : []` (`Rmg.Core/Rendering/Render.cs:299`).
- Section instruments are `InstrumentsOverTime.Plan`, one `SectionInstrument` per (appearance, track), from streams
  keyed by (section id, track) (`C/InstrumentsOverTime.cs:189-275`). They are written as program changes.
- The part's own instrument (`PitchInstrumentTrack.InstrumentCode`) is drawn in `SongTracks.Create` from `PartTracks`
  by role (`C/SongDecisions.cs:203-207`). It is read before the notes: by the arpeggio vocabulary (`:287`), the
  soloist (`:584`), registers and articulations.

**Resolution.**
- The editor gives a part's instrument as **a decision**: `SongOverrides.Instruments[role]`, applied in
  `SongTracks.Create` after the draw.
  - A section's instrument is a given `SectionInstrument` in `Plan`, with `Switches = true` and `Program = given`. It
    is applied where `PlanOf` returns, so the apart logic of parts planned after it moves them, and never it.
  - Deepest wins: section over song.
  - What follows is honest: registers, arpeggios and articulations are made for the instrument.
  - Overrides are recorded: a section form's held programs (`SectionForm.Programs`, `Keeps`,
    `C/InstrumentsOverTime.cs:44-48`) and a soloist's notes.
- **The mixer's instrument stays** as it is: live and render-only, outside the editor. Where it is set, the editor's
  instrument rows say "the mixer plays every note of the bass on X", and the section instrument rows are greyed with
  that reason.
- Owner question 3: retire the mixer's instrument into the decision?

**Phase.** 3 (late in it), with the song-level decision first.

### Principles M3: additive kinds, absolute or offset

**Verified.**
- A section's key is `ownKeys[id]`, in semitones from the song's key, the first section's always 0. Key lifts are
  added per pattern on top (`C/KeyChange.cs:117-157`).
- A section's tempo is a **factor** of the song's, per appearance (`C/SectionTempo.cs:62-94`).
- A section's energy is its layers (recurrence, arc, own) against the song's (`C/SectionEnergy.cs:89-115`), plus a
  per-appearance step (`AppearanceStep`, `:39-42`).

**Resolution.** A given section value of an additive kind is **the section's own amount**:
- key: semitones from the song's key, -5..+6
- tempo: a factor of the song's. Options: `SectionTempo.Factors` and 1, shown as the bpm it makes.
- energy: the amount against the song's, replacing the three layers with one

The inspector shows the resulting absolute value beside it ("+2: in D" / "x0.9: 108 bpm"), and a song edit moves it
along.

Lowest-layer-wins and categorical decisions are absolute: meter, scale, progression, instrument, parts, devices.

Rule test ("used as given"): song tempo given, then a section tempo factor given, then the song tempo changed. The
section plays at factor times the new tempo. The same for the key.

**Phase.** 3.

### Principles M1, feasibility M6: `Decide`, the trace and the view

**Verified.**
- The trace records entries and typed values with `explains` off ("the entries and their values are recorded either
  way", `Rmg.Core/Events/StateTrace.cs:116-119`). `SongDescriptions.Describe` uses exactly that
  (`C/SongDescriptions.cs:16-22`).
- From the trace it reads appearance energies, rests, textures, solos, time feels, feels, progressions, harmonic
  rhythms and homes (`:44-70`).
- There are 152 points. By call: 92 `RecordSection`, 48 `RecordSong`, 4 `Record`, 1 `Recorded`.
- Several song-wide entries carry per-section values as dictionaries or arrays: `SectionMeter`, `SectionTempo`,
  `ShortBars`, `KeyChange`, `Polymeter`, `LateEntries`.
- `TracePoints` is internal, and the WebApi cannot read it.

**Resolution.**
- **`Decide`:** `Decide<T>(point, address, drawn)`, in Core. It:
  - returns the given value at the address, or the drawn one
  - records the trace entry, with the drawn value beside the one used (`StateTraceEntry` gains `Drawn` and `IsGiven`)
  - marks the edit as consumed
- **Orphans** are the edits left unconsumed when the song is made.
- **One mechanism.** `Decide` replaces `RecordSection` at each givable point.
- **Per-section points.** Where a point is recorded song-wide with per-section values, a per-section point is added
  beside it, and the old one is kept, so no test reading its value breaks.
- **The view** is `SongView.Of(song, rendered, trace, edits)` in Core, beside `SongDescriptions`, sharing its trace
  readers (refactor them into one internal helper). It returns:
  - the decisions: entries of the decision points, grouped by address, each with drawn, used, given, overridden-by,
    and its options
  - the map: bar table, sections and appearances, chords per change, energy per appearance, and plays per part per
    appearance, from `Song.Notes` per span
  - the orphans

  `SongDescription` stays the admin's text.
- **Cost (a guess).** Under 10% of a make. The interpolated descriptions are already built at every call site whether
  or not a trace runs; running one adds list appends and boxing. To measure: 64 songs with the trace on and off, CLI,
  before phase 1 commits to it.
- **Completeness.** A table `Decisions.All`, one row per trace point:
  - its scope: song, section, appearance, part in section, bar, note, or information (for example, `SongStage`)
  - givable, or not givable with a reason
  - for a givable one: its domain (`Options(song, address)`), its kind (absolute, or offset of what), and the point
    that records what was played, where rules come after it

  Rule tests:
  1. every constant in `TracePoints` (by reflection) has a row
  2. over 64 songs, every entry of a givable point came through `Decide`
  3. the round trip (Rule 1) over every givable point

  This is enumerable, and it settles feasibility M6.

**Phase.**
- Phase 1: the view read off the trace, with no `Decide` yet. The completeness table starts here, with everything
  "not givable yet".
- Phase 3: `Decide` per point as it becomes givable.

### Principles M5: "every value a section draws givable" vs phase 3's six

**Resolution.** Drop "every value a section draws givable" from "What it is". Say instead:
- every **stream** is rollable: complete, by the concerns' rule test
- every **traced decision** is listed, givable or not with a reason: complete, by the table's rule test
- givens grow on demand, starting with the list below

The page shows non-givable decisions read-only, with their reason ("rolled with the section's drums"), so nothing is
silently absent.

### Scope M1: chords given

**Verified.**
- The engine draws no alternatives: one progression per section (`DrawHarmony`, `C/SectionGenerator.cs:430-470`).
- Named templates exist. `Progressions.Named(name, scale, home, count)` returns null where the section's scale does not
  make the template's intervals, or the chord count is not a multiple of its length (`C/Progressions.cs:105-125`).
- The progression is drawn **before** the bar states and every pitched part (`C/SectionGenerator.cs:248-251, 279-281,
  363`), so the melody, bass and riff are made over whatever progression the section has.

**Resolution.**
- **A given progression** at a section is one of:
  - **(a) a template name**, offered where `Named` plays it in this section. The others are greyed: "not in this
    scale", "the chords change N times".
  - **(b) numerals per chord slot.** These are the degrees above the section's home that `TracePoints.Progression`
    records. The page shows them in the key, and converts using the section's home, which is a decision of its own.
    Numerals are given together with the harmonic rhythm (the slots), since their count must match it.
- **How it is applied:** replace `progression` after the template step. The draws are made all the same.
- **The progression is the base layer.** Turnaround, cadence raise, passing chords, planing, six-four and the
  deceptive cadence still apply. They are separate decisions, each givable as a device.
- **What follows:** the melody, bass and riff are sung again over the chords, the same rule as a roll.
- **Overrides** are reported in two cases:
  - **a section that loops the first's chords**: "plays the first section's chords: set Loop off"
  - **reharmonisation** of a later appearance
- **Orphans.** A given numeral list whose slot count no longer fits (meter, phrases or harmonic rhythm changed) is
  orphaned, not fitted.
- Typed chord symbols (any quality, free durations) stay out. The reason is the stages that rewrite chords, not the
  melody.

**Phase.** 3: templates are S, numerals M with the slot picker.

### Scope M2: devices on and off per section

**Verified.**
- `GenreChoices.Devices` covers every Chances choice and every pool with "none" (`C/GenreChoices.cs:1000-1001`).
- Of the 111 distinct `genre.Chance(choice, option)` reads, 20 options are literally named `"sections"`: alternating
  bass, breakdown, cadence raise, cadential six-four, call and response, deceptive cadence, ensemble hits, ghosts, key
  changes, loop, mutation, octave bass, planing, polymeter, push, solo answers, solos, stop time, turnaround and vamp.
- Most of these are a single section-keyed bool, already traced:
  - `Pushes`: `song.Stream(SongStream.Pushes, id).TestProbability(...)`, `C/Pushes.cs:20`, traced at `:62`
  - `StopTime.Phrases`: `stopping[id]`, `C/StopTime.cs:66-73`
  - section bools in `Generate`: `TwinLead`, `AlternatingBass`, `Boogie`, `Drone`, `RiffHook`, `Breakdown`
    (`C/SectionGenerator.cs:318-342`)

**Resolution.**
- A device on or off at a section is **that decision's bool given** through `Decide`. It is not a per-section genre
  patch (feasibility m10's route), because:
  - a genre chance only leans: many sites multiply it by a role's contrast, an energy tilt or a song gate
    (`&& stops`, `&& departs`), so "on" would not mean on
  - the patch route touches the ~30 `_genre` reads and every stage
- **The given bool replaces the drawn one, song gate included.** "Stop time in the chorus" plays in a song whose
  `Stops` drew false. Rules that come after (a solo, a texture that builds, nothing to carry the stop, holds) may still
  keep it out, and each such case is a recorded override: "on, but not played: the chorus is a solo here".
- **The list is data.** It is the rows of the decisions table with a bool value at section scope. No hand-written
  device list on the page.
- **Cost.** One `Decide` per site, about 25 sites, each S: about M-L in all (4-8 steps), done in groups. First:
  stop time, pushes, breakdown, turnaround, call and response, polymeter.
- **What does not exist:** "swing this verse only". Swing is song-wide (`C/SongDecisions.cs:359`). The section's own
  feel change (`Feels.DrawChange`) and time feel (half or double time) do exist, and are givable. A section's swing
  would be a new device: listed as "Left out".
- **Phase 6** (genre choices per section) then shrinks to the chances that are not decisions at a section. Keep it
  deferred.

**Phase.** 3c, or a phase of its own between 3 and 4 (owner question 6).

### Principles m1: may a given value step outside the genre's pool?

**Verified.** Song-level givens already do:
- `overrides.Meter ?? Meter.Draw(...)` (`C/SongDecisions.cs:241`)
- `SongOverrides.Check` reads no genre (`C/Unconventionality.cs:170-205`)
- CLAUDE.md "Drawn or given": "a value supplied ... is used as given"

**Resolution.**
- Yes. The inspector offers the decision's whole domain. The options the genre's pool allows at some conventionality
  (`ByConvention.Filled` over the range) are marked as the genre's, the rest "outside the genre".
- A given value ignores the section's conventionality.
- `Check` rejects only what the engine cannot play: a meter with no groups, a template the scale cannot play, an
  instrument outside the role's list. It does not reject what the genre would not draw.

**Phase.** 3.

### User minor 11: rules that override a given value

**Resolution.**
- An override site calls `StateTrace.Overridden(point, address, reason)`, where `reason` is a small enum per rule:
  NeverSilent, LoopsFirst, Reharmonised, InSolo, NothingCarries, FormHoldsProgram, SoloKeepsProgram, NoDeceptiveRoom,
  and so on.
- The view shows: "set by you: X · played: Y · because <reason>".
- **Rule test, used as given or reported:** for every given, the decision's played-as point equals it, or an
  `Overridden` entry names it.
- An override is never silent and never fails the song.

**Phase.** 3, with each given.

---

## The phase 3 list: 13 givens at a section

Scope: "every <section>" only. "This one only" comes later, with appearance scope (principles m7). Sizes are in
implementation-loop steps (S = 1, M = 2-3), including `Decide`, the table row, options, the rule cases and the
inspector row. Shared groundwork (`Decide`, the `Overridden` entries, `SongView`'s decisions, the address resolver) is
about M, before the first given.

| # | Given | Absolute or offset | How it is applied | May spill into | Size |
|---|---|---|---|---|---|
| 1 | **Energy** | Offset: the section's amount against the song's energy | Replaces the section's three layers in `sectionEnergies[id]` after `GenerateSections` (draws made) | Its own draws re-leaned (its patterns change, "louder" ≠ "the same, louder"); `MeanDistance`, so every section's drum moves and instrument switches; late entries; lift cues, fills and ensemble hits into it; stop time's chance | S |
| 2 | **Passes** (times its pattern plays) | Absolute: 1, 2, 3, 4 or 8, as its phrases allow | Replaces `DrawPlays`; a deceptive cadence takes the last two where `n >= 3`. Also the pin's field | Later positions; if the last section's, the fade's passes and so the appearance count | S |
| 3 | **Parts playing** | Absolute: the set resting | Replaces rules 1-5 in `Appear`; never silent reported | The texture draw's input; doublings; rootless voicings and the bass under a riff, which read the bass; the solo's background | M |
| 4 | **How the parts come in** (texture) | Absolute: steady or as drawn (later: build, alone) | Replaces the drawn texture in `Appear` | Stop time (a building appearance stops nothing, `C/StopTime.cs:83`) | S |
| 5 | **Key** | Offset: semitones from the song's key | Replaces `ownKeys[id]` in `KeyChange.Generate`. The first section stays at 0 unless given, and the given value wins | Key preparation chains in the section before; key lifts after; voicings | S |
| 6 | **Tempo** | Offset: a factor of the song's tempo | Replaces every appearance's factor in `SectionTempo.Generate` (no keeps or modulation for it) | The next appearance's metric modulation; ramps over the bar before; seconds (bars stay) | S |
| 7 | **Meter** (with phrase bars optional) | Absolute: groups | Replaces `sectionMeters[id]` before phrases | The song's swing and lilt (every meter is read); the waltz; the intro if first; the bar table of its own appearances | M |
| 8 | **Chords** | Absolute: a template, or numerals with slots, above the section's home | Replaces `progression` after the template step | Its melody, bass and riff sung again; loops of the first section; later reharmonisation; key chains; voicings | M (templates S) |
| 9 | **Mode** (the section's scale) | Absolute | Replaces `PickScale`; the first section's is the song's | Its chords (a template may no longer fit, so the template is orphaned); its lines | S |
| 10 | **Solo** | Absolute: none, or by a part | "None" nulls `drawnSolos[i]` for the section's appearances; "by X" sets the soloists of the drawn plan, drawn with the chance at 1 where none was drawn | The soloist's draw over the other appearances (`WithSoloist`); the parts making room; stop time and pushes kept out of it | M |
| 11 | **Instrument of a part** | Absolute: a program of the role's list | A given `SectionInstrument` in `Plan`; needs the song-level instrument as a decision first (+S) | Parts keeping apart; articulation variants; registers | M |
| 12 | **Devices on or off** | Absolute: a bool | `Decide` at the section's existing bool; wins over the song gate | Per device: stop time over the hits and fills; pushes over walk-ups; breakdown over rests, texture and course... reported overrides | M-L (6 first, about 25 in all) |
| 13 | **Drums' time** (half, double, as written) | Absolute | Replaces `timeFeel` in `Generate` | Its fills; feel turns | S |

Not in the list, and why:
- **Home chord:** a numeral shift is clearer through #8.
- **Harmonic rhythm alone:** comes with #8's numerals.
- **Phrase scheme:** this is pattern territory, phase 4.
- **Late entries:** a song decision, rolled.
- **Swing per section:** no such decision.
- **Doubling per part:** a part-in-section decision; add after #12 if asked.

Total, with groundwork: about 20-28 steps. Feasibility m8's "L to XL" is right. Proposed split:
- **3a:** groundwork, #1-#6 and #13 (the hobbyist's "bigger" and "drop the pad", user M12)
- **3b:** #7-#9 and #11 (chords, meter, mode, instrument)
- **3c:** #10 and #12 (solo, devices)

## Guesses (unverified)

- A trace with `explains` off costs under 10% of a make. Measure it before phase 1 relies on it.
- Drum pieces given back rebuild the same set. The round-trip test settles it.
- A doubling never writes into a part given as resting. The "parts playing" rule test settles it.
- `Appear` with a given set and every rule but never silent bypassed leaves no stage expecting a harmony part (rootless
  voicings, bass under riff). Test on 64 songs with chords, pad and rhythm given as resting.
- The solo "by X" with no drawn plan can be made by calling `Solos.Draw` with its chance at 1. Its signature was not
  read.
- Free-form ordinals by first appearance are unique and stable under the pin. This was read off `SongStructureGenerator`
  only roughly.

## Questions for the owner

1. **Pin.** Keep the sections and their passes at the editor's first edit of any kind, including experimental, a
   facet or the genre? The alternative is to pin only at a section edit, which lets an early tempo change re-lay the
   song.
2. **Length under the pin.** Re-lean the passes and keep the form (proposed), with a separate "let the song choose its
   form"? Or should a length edit always offer a new form?
3. **Instrument.** In the editor, is a part's instrument a decision (registers and articulations made for it, section
   switches heard under it), with the mixer's live instrument kept outside the editor? Or retire the mixer's?
4. **Outside the genre.** May a given value be one the genre would never draw, marked as such (proposed)?
5. **Parts playing.** Should the given set override everything but "never silent", `KeepingHarmony` and the late
   entries included (proposed)? Or should `KeepingHarmony` win and be shown?
6. **Devices.** On or off per section: inside phase 3 (as 3c), or a phase of its own before patterns? Which devices
   first?
7. **Chords.** Templates first and numerals later, or both in 3b?
8. **Takes re-applied after a form change.** They become "another random chorus". Keep them re-applied and marked
   (proposed), or orphan every take when the form changes?
