# Critique 3: feasibility of plan v3

Lens: does each mechanism v3 relies on work as written, checked against the code at `fe19afbe`. `C/` =
`Rmg.Core/Composition/`, `P/` = `Rmg.WebApi/Client/`. Nothing was built or run.

**Counts:** 0 blockers, 5 majors, 13 minors, 6 nitpicks.

## Blockers

None found.

## Majors

### M1. The length lean "from the unedited song" costs more than "a second draw of the sections' harmony", and must not use the song's own `SectionGenerator`

**Evidence.**
- `NearestLean`'s closure (`C/SongDecisions.cs:393-405`) reads more than harmony:
  - each section's `DrawPlays`, which reads its `Length` stream and its facets (`Facets(id)`, the section's
    `Unconventionality` stream, `C/SectionGenerator.cs:666-676`);
  - `sectionMeters[id].Phrases` and `.PatternDuration`. These come from the song streams `SectionMeter`,
    `SectionPhrases` and `SectionPhraseBars`, placed by section (`:335-356`), which r3 tags All;
  - `Deceives`. It reads `HarmonyOf` → `DrawHarmony`, which reads the section's energy (`GetEnergy`, from
    `_sectionEnergies`) and the plan's meter. For the first section it also reads `DrawForm` for the loop head
    (`C/SectionGenerator.cs:560-573`);
  - `IntroDuration(plan, first meter, quoted chorus meter)`, and `hook = HookOf(…, sectionMeters)` (`:364`).

  An All take on a section, or a 3a energy or 3b meter set, changes inputs that the harmony re-draw does not cover.
- **The cache.** `HarmonyOf` caches in `_harmonies` and sets `_loopHead` on the generator instance. The cache is
  filled before the lean runs: `DrawDrums` → `BreaksDown(plan)` → `HarmonyOf` (`:377-385`, `SectionGenerator.cs:599,
  658`). So:
  - calling `Deceives` on the same generator returns the **edited** harmony;
  - running an edit-free draw first would leave **unedited** harmony in the cache for `Generate` (`:251`), changing
    the edited song.
- What holds:
  - It is deterministic, because `CreateContext` is pure (`Rmg.Core/Probabilities/GenerationContext.cs:43-46`).
  - It changes 0 songs when no edits are given.

**Fix.** Say what it is: an edit-free pre-section pass. It is a second `SectionGenerator` built with the drawn energies,
an edit-free carrier and no `Decide` overrides, with the section meters, phrases and phrase bars recomputed edit-free.
It runs under `StateTrace.Pause()` and outside the edit context, so it pollutes neither the view nor `Song.Edits`.
Put that in 2b's size. Add a rule test: an edit that touches no planning stream gives the same `playsLean` as no edit.

### M2. "Meter keeps the section ids" is false in most genre songs, and "tempo keeps the shape" rarely applies

**Evidence.**
- The song's meter enters the form through the length target. It is `meter.PatternDuration` in `SongLength`
  (`C/SongDecisions.cs:253-258`), then `SongForms.Generate(…, length, …)` (`:259`).
- The target is a given length **or the genre's `Length` range** (`:255-256`). 47 of the 50 presets in
  `P/genres.json` name a length range (counted).
- `r3-shape` §1's own table says Meter changes the form "only with a target". The plan dropped that condition:
  - "Meter keeps the section ids" appears under "keep";
  - the "may re-lay" list names only tempo and mood "with a length target".
- The same count makes "Tempo keeps the shape when there is no length target" true only for songs with no genre or one
  of the 3 presets without a length range.

**Fix.**
- Move meter to "may re-lay the form with a length target", beside tempo and mood, and offer "Keep the old form" for
  it.
- In the shape tests, measure the meter and tempo rules on songs with no target. Assert the re-lay path, or
  "Shape kept", on genre songs.
- Have the page take "has a target" from the answer, not assume it.

### M3. The fill's address contradicts the `Position` place it must match

**Evidence.**
- Plan §2 says a `Position` resolves to `(section, times, offset)`, with the offset in 1/96 beats (`r3-engine` §2,
  from `SongMap.PlaceKey`, `Rmg.Core/Songs/SongMap.cs:114-118`).
- Plan §4 says "a fill is (section, times, phrase), which survives meter edits".
- Matching needs "every place field the entry sets equals the stream's place" (`r3-engine` §3). An entry carrying a
  phrase never equals a place carrying an offset. An entry carrying an offset in beats does not survive a meter edit.
- Not every line is on a phrase:
  - a big ending has lines at `end` and at `end + held`, both resolving to the last appearance
    (`C/SongFormGenerator.cs:340-341, 365`);
  - an intro window line may come before the origin (`:289-309`), where `IndexAt` gives −1;
  - drum ornaments and loose figures sit at any position (`C/DrumOrnaments.cs:77`, `C/Figures.cs:549`).

**Fix.**
- Pick one place shape. Either:
  - resolve `Position` to `(section, times, bar, offset in bar)`, so that a fill line is `(section, times, bar)`,
    which survives a meter edit that keeps bar counts; or
  - keep the offset and drop "survives meter edits".
- State that intro lines take only a song-wide entry, and that the two ending lines share one address.

### M4. The round-trip rule cannot hold for section values that are drawn per appearance

**Evidence.**
- Among the 13 section values, several are drawn per appearance, not per section:
  - which parts play: the first appearance's rests are drawn, and each later one is drawn again
    (`Derive(ArrangementSeed, appearance)`, intersected with the rests before it, `C/SectionGenerator.cs:1329-1333`);
  - how they come in: the texture is drawn per appearance (`:1358`);
  - who solos: per appearance, from `SongStream.Solos` by `AppearanceKey` ("a later appearance played as a solo now
    and then", `C/SongDecisions.cs:477-512`);
  - a section's key lift and its tempo: appearance-keyed streams (`facts-engine` §3).
- A value set at the section address applies to every appearance (plan §5). It therefore cannot express "the second
  chorus is a solo, the first is not". "Every value the song drew, set back as edits, makes the identical MIDI" then
  fails for these values.
- "This chorus only" is left out, so there is no appearance address to set them at.

**Fix.** For each of these decisions, define the section-level value as one of two things, and state which:
- the first appearance's draw, with later appearances still drawing their own (rests only join, as today); or
- a list over the appearances.

Scope the round-trip rule to section-level draws, plus per-appearance draws where they are addressable.

### M5. `v=<version>-<fingerprint>` cannot warn when the meaning of edits changes

**Evidence.**
- The fingerprint is the corpus's unedited songs plus the hash of `genres.json` (`deploy.sh:179-183`).
- The plan requires every editor step to change 0 of 256 songs with no edits. So **no editor change ever moves the
  fingerprint**, including:
  - 2b tagging about 87 song streams, after which the same `edits=` link from 2a rolls more streams (a part's
    `MelodyFills`, `LineChords` and so on);
  - a change to precedence;
  - a new `Decide` site or a new tag.

  Such links play differently and open with no notice.

**Fix.** Fold an edits corpus into the fingerprint: N seeds, each with a fixed set of edits (a take per concern and
depth, a set per decision kind), hashed with the songs. Or keep a hand-bumped `EditsVersion` that a test checks
against that corpus. Then `v=` warns when edits drift.

## Minors

### m1. A section energy set moves every section's drums

**Evidence.** `MeanDistance` is computed over all sections' energies and passed to the section drums
(`C/SongDecisions.cs:309`, `C/SectionGenerator.cs:99`). Each section uses it in
`MoveChance(… |energy| − meanDistance …)` (`C/SectionEnergy.cs:141-151`). So one section's energy set in 3a changes
other sections' drums. That coupling is not listed.

**Fix.** Do one of two things:
- compute the mean distance from the drawn energies (as with the lean), so that the edit reads only what it is about;
  or
- list the coupling.

### m2. Swing and waltz move song-wide from a section meter set too, and the first section's meter is fixed

**Evidence.**
- `Groove.Generate` and `Groove.Waltz` read every section's meter (`C/SongDecisions.cs:359-362`, `Groove.cs:224-240`).
  A 3b meter set therefore moves swing song-wide, not only an All take.
- The first section always takes the song's meter (`C/SectionMeter.cs:40-43`).

**Fix.**
- Add "swing and waltz, from a section meter" to the couplings.
- Name the first-section rule as an override that 3b reports.

### m3. Nothing says how a request gets a trace, and the bar table is not on it

**Evidence.**
- Generate runs no trace today (`Rmg.WebApi/Songs/SongEndpoints.cs:92`). The plan does not say where one starts.
- Starting one works. The make runs inline in the request's async flow after `await queue.Enter`, and `IsRunning` is
  per flow (`Rmg.Core/Events/StateTrace.cs:50-78`), so concurrent requests are safe.
- The bar table (ticks, seconds, tempo) needs the `SongMap` and the rendered tempo timeline, as
  `SongDescriptions.Of(song, rendered, trace)` does (`C/SongDescriptions.cs:17-35`). It cannot be read off the trace.

**Fix.**
- State that the endpoint wraps `GenerateSong` in `StateTrace.Start(explains: false)` only for an `Accept: application/json` request.
- Make the view `SongViews.Make(song, rendered, trace)`.

### m4. The version stamp needs a build step, a value for local servers, and a phase

**Evidence.**
- The fingerprint is computed after the build (`deploy.sh:179-183`). Stamping it needs a `-p:` property on the AOT
  publish (`:220-227`), an `AssemblyMetadata` entry (as `SongsVersion`, `Rmg.Core/Rmg.Core.csproj:9-17`) and a
  `VersionResponse` field (`SongEndpoints.cs:192`).
- The page-test server and dev servers have no stamp. A silent default is barred (`CLAUDE.md`).
- "fingerprint 8" does not say over what. The first 8 characters of the songs' part would miss `genres.json` changes.
- No phase owns the stamp.

**Fix.**
- An explicit `unstamped` value, which the page treats as "never warn".
- 8 hex digits of a hash over the whole `songs-genres` value.
- Put the stamp in 2a with the link.

### m5. `madeOn` arrives in 2b, but 2a already ships section-addressed edits

**Evidence.**
- Sections are numbered by the form (`C/SongForms.cs:167-179`).
- In 2a, after a length, genre or facet change re-lays the form, edits resolve by id. In a free form every role is
  Free, so the `{id, role}` check cannot catch a mismatch, and an edit lands on another section silently.

**Fix.** Carry `madeOn` from 2a, orphaning on any changed form. Leave re-application by role to 2b.

### m6. The cache is cleared on the bare version, which the test site never moves

**Evidence.** `RMG_BUMP_VERSION=false` in `deploy-test.env` (read at `deploy.sh:39, 187`). A test deploy in mid-session
leaves answers from the old code in the cache, and Undo serves them.

**Fix.** Put version and fingerprint in the JSON answer, and use that pair as the cache's clear key.

### m7. JSON or `.mid`: plan and evidence disagree

**Evidence.**
- The plan says "the editor's requests carry Accept: application/json … Elsewhere the `.mid` is unchanged".
- `r3-page` M5 says every `generate()` asks for JSON, map open or not, for one commit path.
- The difference decides two things:
  - whether 1a's "resume at the same bar" works with the map closed;
  - whether the cache holds two kinds of answer.

**Fix.** Adopt `r3-page`: every `generate()` takes JSON, and only `exportMp3` and `refreshDownload` take `audio/midi`.

### m8. The take tests' cost is about 100 times "20 s"

**Evidence.** `r2-rolls`' collision test remakes each of 64 songs once per address and concern with takes 1-4. That is
hundreds of makes a song, about 10^4 makes at 0.1-0.2 s.

**Fix.**
- Prove the disjoint sets without making songs: apply `T` to every recorded seed.
- For "a take touches only its own seeds", draw one or two random addresses per song.

### m9. "A line naming the cause" has no data source, and the coupling list is short

**Evidence.**
- The view carries no causes.
- The list leaves out reach that facts-engine §9 records:
  - lines walking with the drums' runs (`C/SongStages.cs:479-485`);
  - drums bound to a lead;
  - bass under a driven riff;
  - kick-out bass;
  - rootless voicings;
  - the counter-melody avoiding the melody's walks;
  - call and response.

**Fix.** A static table from edit kind to possible causes, completed from §9. Where a cell's change is not in the
table, the page says "changed with the song", not a cause.

### m10. The Map button may break the phone layout test

**Evidence.** `PhoneTest` asserts that the first line at 360 px is exactly `generate`, `autoplay` and `seed`
(`Rmg.Tests.Page/PhoneTest.cs:43-50`). The plan cites only the overflow checks.

**Fix.** Place Map on phones explicitly (for example in the transport line), and update that test.

### m11. Part export through `writeMIDI` is unverified

**Evidence.**
- The page imports `spessasynth_core@4.3.22` (`P/index.html:15`). Its write API was not checkable from the repo.
- A part's MIDI must keep:
  - the system track: tempo, meters and the chord markers (`Rmg.Core/Midi.cs:507`);
  - the part's double, riser and twin channels.

**Fix.** Spike it in 1b's first step. The fallback is a server-side mix that mutes the other parts.

### m12. "Re-applied" takes are new draws

**Evidence.**
- A take's entry key mixes the section id (`r2-rolls` §2).
- The stream's own seed is `Derive(Derive(root, sectionId), stream)` (`C/SectionGenerator.cs:216-220`).
- After a form change, a take found by role is therefore another draw.

**Fix.** Report sets as "re-applied" and takes as "re-rolled on the new form", or orphan the takes.

### m13. Phase 1a is sized tight

**Evidence.** 5-7 steps must cover:
- the JSON answer;
- `SongViews` with new trace points for letters and fills per cell;
- compression;
- the full-width relayout, with the transport and status moved;
- the lanes and canvas glyphs from parsed MIDI;
- the playhead, seek and bar-aligned resume;
- the grid's keyboard.

**Fix.** Size it 7-9, or move the keyboard grid to 1b.

## Nitpicks

1. **"A take can never equal a stream's seed."** That holds only up to a 2^-64 chance. The test proves it over the
   corpus's seeds only. Say "never in the corpus; 2^-64 otherwise".
2. **"Shape take"** appears in the coupling list (drum coverage), but Shape was folded into All (§2's concerns). Say
   "Drums or All".
3. **"×1.02-1.03"**: `r3-engine` measured ×0.994 and ×1.029.
4. **The song-level classification** omits mode (`Scale`) and drum pieces. `r3-shape` §1 classes drum pieces as
   "keeps".
5. **The carrier's Track place.** `Drums`, `DrumStrokes` and `DrumRoles` are placed by track inside
   `SongTracks.Create`, before roles exist (`C/SongDecisions.cs:203-213`). "A Track place before roles throws" must
   exempt Song-tagged streams, or those three take a plain place kind.
6. **Fills are per appearance** (their address has `times`). That contradicts "an edit to the chorus is to every
   chorus" and "this chorus only is left out". State the fill exception.

## Checks passed

- **The form is drawn before any section.** `SongForms.Generate` runs at `C/SongDecisions.cs:259`, before the
  `SectionGenerator` is built (`:297`). No section edit moves the ids. The tail moves only through the last section's
  plays (`Fading`, `Repeats`, `:412-420`). The intro moves only through the first section's phrase bars, or the
  quoted chorus's meter (`HookOf`, `:364-369`).
- **Section meters are drawn per section.** Each is drawn from its own stream and facet (`C/SectionMeter.cs:25-50`),
  so one section's edit moves no other section's meter.
- **Precedence** (depth, then fields, then a named concern) has no ties, because each stream has one tag. It handles
  both worked examples.
- **Take 0** is `T(S,0)=S`.
  - A letter cannot be restored under a part roll: it derives from a draw made after the track-state draws
    (`C/PatternGenerator.cs:72-76`, `C/SectionGenerator.cs:794, 846`).
  - The melody contour can be restored: it is the first draw of `BarStates` (`C/BarStateGenerator.cs:163-164`).
- **The inline-point line references are right**: `C/SectionGenerator.cs:208-220`, `C/PatternGenerator.cs:75`,
  `C/FillGenerator.cs:130-131`, `C/BarStateGenerator.cs:163-164`.
- **`Position` can resolve without changing a seed.** `PlaceKey` is `Key(IndexAt(p+1e-9), offset×96)`, and the same
  index gives `(SectionId, TimesBefore)` (`Rmg.Core/Songs/SongMap.cs:101-118`). All four stage sites run after
  assembly, where the map exists (`LineFills.cs:113`, `KeyChange.cs:277`, `DrumOrnaments.cs:77`, `Figures.cs:549`).
- **Track to role.** `SongDecisions.Roles` gives the map (`:148`), and `SectionGenerator` holds `_tracks`. The pitched
  streams are per track (`:794`). The drums share one stream per section (`:331`).
- **Stream counts.** `SectionStream` has 76 members, and `SongStream` has 158.
- **Energy** shares the `Dynamics` stream (`C/SongDecisions.cs:262-267`), so it can be set but not rolled.
- **Key and swing.**
  - The key is replaced in the common state only (`:666-668`).
  - The given swing is applied only in `Groove.Generate` (`Groove.cs:238-239`).
  - Tempo reaches the form only through the length target (`:252-259`).
- **The trace.** It is per-flow and safe under concurrency. `StateTrace.Start` and `GenerateSong(seed, overrides,
  ct)` are public, as `SongDescriptions.Describe` uses them (`C/SongDescriptions.cs:16-22`).
- **JSON.**
  - `AppJsonContext` is source-generated (`Rmg.WebApi/AppJsonContext.cs:14-31`), so `DecisionValue` and the view
    records can be added. The server is `IsAotCompatible`.
  - `System.Text.Json` writes doubles that round-trip.
  - There is no response compression yet. It is new work, which the plan says.
- **`/api/version`** exists and returns `{version, commit}` (`SongEndpoints.cs:33, 192`). The test site does not bump
  the version (`deploy-test.env`).
- **The page.**
  - Requests are built at `P/app.js:387` (in-flight identity), `:1069` (generate), `:1672` (MP3) and `:2850`
    (download), which matches `r3-page`'s inventory.
  - `IS_SONG` is at `P/storage.js:52`, and `announce()` at `P/app.js:235`.
  - The transport is `.row.transport` and `#status` is in `.seed-row`, both in the song panel. They can be moved.
- **The MIDI** has one track per rendered track, after a system track (`Rmg.Core/Midi.cs:302-510`), so notes per part
  can be parsed on the page.
- **Device gates** are composite as `r3-engine` §8 says. Examples: `hasOwn = … && departs` (`C/SectionMeter.cs:41`),
  and the breakdown's `… && _departs && !looped` (`C/SectionGenerator.cs:606-607`). A given bool can replace the
  composite, with the structural rules after it.
