# Track editor, critique 4: feasibility of plan v4 against the code

Lens: can v4 (`plan.md` and `interaction.md`) be built as written at `fe19afbe`? Every finding was checked in the code.
`C/` = `Rmg.Core/Composition/`, `P/` = `Rmg.WebApi/Client/`. r3/r4 were opened only to check a claim.

**Counts:** 0 blockers, 4 majors, 14 minors, 9 nitpicks.

## Blockers

None found.

## Majors

### M1. The lean hold lands in 2c, but section takes ship in 2a, so in 2a and 2b a section take moves every section's passes

- **Evidence.**
  - Plan 2a offers "Another take on a cell or a section", built on "the section stream points". The hold ("form kept
    and the lean hold") and the `Plan` split come in 2c.
  - An Everything take on a section reaches its `Length` stream (`DrawPlays`, `C/SectionGenerator.cs:666-670`). It
    also reaches its facets, `Stream(id, SectionStream.Unconventionality, facet)` (`:672-675`), which `DrawPlays`
    reads, and its harmony (`HarmonyOf`, `:559-572`), which `Deceives` reads.
  - The lean closure sums every section's `DrawPlays` with `Deceives` (`C/SongDecisions.cs:395-405`). So the take
    changes the lean, and through it every other section's `DrawPlays(id, role, lean, …)` (`C/SectionGenerator.cs:368`).
  - Most songs have a target: 47 of 50 presets, and r4 §5 gives 61 of the 64 edited songs.
  - So from 2a to 2c, "roll the chorus" can change how often the verse plays. That breaks plan §3 ("no section edit
    moves it") and the shape rule. Every bar-position address depends on the passes too.
  - The edited corpus also lands in 2a, and it reads its addresses "from `Plan`" (r4 §5). That split is not in 2a
    either.
- **Fix.** Move the `Plan` split and the edit-free second run into 2a, about 1.5 steps:
  - The second run needs only "no takes, no edit context". In 2a that is the section stream points with no takes.
    `SongStreams.Unedited` does not have to exist yet.
  - Keep "Form kept" in 2c.
  - Add the shape rule test to 2a.

### M2. The shape rule fails for any section that loops the first

- **Evidence.**
  - Plan §Tests: "A section edit leaves the form, and every other section's bars and meters, as they were."
  - A looping section plays the head's harmony: `looped ? Head.Harmony : harmony` (`C/SectionGenerator.cs:549-552`).
    It plays a pass more when that harmony deceives: `harmony.Deceptive is { } run && plays >= 2` → `plays++`
    (`:372-376`).
  - So a take on the first section that turns its deceptive cadence on or off changes the passes and bar count of
    every section looping it.
  - The first section's meter decides whether others loop at all (`Head.Meter.Equals(meter)`, `:549`). That meter
    comes from the song stream `SectionMeter` by id, and the first section's feel facet feeds it
    (`C/SongDecisions.cs:335-343`). So an Everything take on the first section, or a meter set (3b), can stop a
    section looping, and it then draws its own harmony and passes.
  - The plan lists "loops" as reach, but states the rule as one for every song, and puts it in the test list. The
    corpus has looping songs, IDM among them after `77c85b5f`.
- **Fix.** State the rule as "…every other section's passes and meters, except a section that loops the first's (its
  harmony, and so its deceptive pass, is the first's)". The test then skips sections whose trace has `LinesFrom`, or
  whose `SectionHarmony` is looped. Put "a loop's passes" in the reach list beside "loops".

### M3. "Keep the original" and "Keep the chords too" keep seeds, not notes

- **Evidence.**
  - A part's take 0 restores the part's own streams (r3 §1). Its notes also read the section's shared streams, and an
    Everything take on the section still rolls those:
    - **The facets.** `Facets(sectionId)` comes from `SectionStream.Unconventionality` (`C/SectionGenerator.cs:672-675`).
      The melody reads `facets[Facet.Melody]` for the twin lead, the riff hook, hooks, hook moves, triplets, answers,
      sequences and sung eighths (`:339, 361, 641, 645, 805, 824, 842, 974, 1004`).
    - **The rhythm and energy coupling.** `RhythmOf(facets)` and `GetEnergy(id, rhythm)` (`:247-249`).
    - **The passes.** These come from the `Length` stream. The melody's question and answer run across the passes
      (`:1405-1425`).
  - The harmony reads them too. `HarmonyOf` draws with the section's facets and its energy
    (`Facets`, `RhythmOf`, `GetEnergy`, `:564-567`). So a Chords take 0 beside a rolled chorus does not bring its chords
    back unless the facets are kept as well.
  - This is the plan's lead flow:
    - F2 step 5 says "the melody plays as before".
    - Plan §1 says "With Keep the chords too, a Chords take 0 beside it keeps the melody's notes as they were".
  - As tagged today, both are false on most songs. No test in the plan would catch it: "a take touches only its own
    seeds" checks seeds, not notes.
- **Fix.** Pick one and say so in plan §1 and §2:
  - **(a) Keep the shared inputs too.** Have the section's character streams (`Unconventionality`, `Length`, the
    phrase streams) follow a keep. Keep the original writes take 0 on them as well as on the part. Keep the chords
    too then really keeps the chords and the melody.
  - **(b) Weaken the promise.** The row reads "its own draws are kept; it follows the chorus's new character", and F2
    step 5 drops "plays as before".

  Either way, add a rule test: on the edited corpus, `(All, {S}) n` plus the part's take 0 plus Chords take 0 leaves
  that part's notes in S identical (option a), or the reach report measures how often they differ (option b).

### M4. Plan and annex disagree on the default for "Form kept", and neither says how the page applies it

- **Evidence.**
  - Plan §3: "**Form kept by default.** While section edits exist, a song value that would re-lay the form keeps it."
  - `interaction.md` F5 (binding, and "the plan follows it") does the opposite:
    - The tempo change re-lays the form.
    - Takes go to Not applied.
    - The user then presses **Keep the old form**.
  - Other parts of the annex follow F5:
    - §2 "Keep the old form / Let the form change adds / removes the form-kept edit".
    - The tempo row's help: "a tempo change may re-lay the form".
    - §4's "pinned offer".
  - Whatever the default, the page cannot tell beforehand whether a value "would re-lay" the form. r4 §2: "The page
    detects a re-lay; it does not predict it". So "by default" means one of two things:
    - The page adds `Form` + `PlaysLean` to every length, tempo, meter, experimental, facet, genre or mood change while
      section edits exist.
    - Or it makes the song twice.
  - To add it, the page needs `PlaysLean` from the answer. The view's list (plan §The view) does not carry it, nor
    `SongStructure.Pass` (`C/SongForms.cs:47`).
  - The annex also leaves the meter out. §1's form-kept rows and F5 step 6 name length, experimental, the facets,
    genre, mood and tempo, but not the meter. The meter re-lays the form in 48% of songs with a target (plan §3 table).
- **Fix.**
  - Choose the default, and rewrite the other document to match. If kept by default:
    - F5 becomes "the chip changes; the form is kept; [Let the form change]".
    - The tempo help changes to match.
    - The pinned offer is used only after Let the form change.
  - Specify that the page adds Form kept to every form-moving song-level change while section edits exist, from the
    view's form and `PlaysLean`.
  - Add `playsLean` and the form's `pass` to the view.
  - Add the meter to the annex's form-kept rows.

## Minors

1. **"Form kept holds under every song-level edit" needs a definition.**
   - `Form` + `PlaysLean` given fixes the section ids and the lean.
   - Under a genre, facet or experimental edit, the passes still move:
     - `DrawPlays` reads the section's form facet and the genre (`C/SectionGenerator.cs:668`).
     - The phrases read the genre's pool and the facet (`C/SongDecisions.cs:342-346`).
   - The ending and intro kinds come from `formGenerator.Plan` with the genre (`:333`), and the last-repeat chance
     reads the genre (`:391`). So the appearances and the intro can change too.
   - Under tempo and meter, passes and bar counts do hold (r4 §2: 0 of 41).
   - **Fix:** the test asserts the form's ids and the lean under every edit, and the passes and bar counts only under
     tempo, meter, key and mood.
2. **A length set under Form kept is neither played nor reported.**
   - With `Form` and `PlaysLean` given, `Length` reaches nothing. Interaction F5 step 6 says "the length follows it".
   - The "Used as given" rule reads "played, or reported as overridden". `Overridden` exists only for `Decide`d
     values, and the length rides in `SongOverrides`.
   - r4 §1 proposed the other behaviour (drop the lean, report it).
   - **Fix:** report `Length` overridden by Form kept in `Song.Edits`, or state that the rule covers `Decision<T>`
     values only.
3. **Form kept needs new engine inputs that the annex says are not needed.**
   - Annex §6 says song-level edits "ride in today's `SongOverrides` fields … the wire and the engine need nothing new".
   - Form kept needs new `SongOverrides.Form` and `PlaysLean` fields (r4 §1's `overrides.PlaysLean`).
   - The annex also does not say whether Form kept lives in `songValues` or `songEdits`, so where it goes in the
     undo snapshot and in `edits=` is open.
   - **Fix:** name the two fields in plan §3, and name the store (`songEdits` at the song address fits "a visible
     edit").
4. **The request builder has no `madeOn`.**
   - `songRequest(seed, settings, {skip, edits})` (plan §The page; r3-page) cannot send `madeOn`, which plan §API
     requires from 2a.
   - **Fix:** `{skip, edits, madeOn}`, all required. Hear unedited and new songs pass `null` explicitly.
5. **Only the map asks for JSON, but an edited link needs the edits' record.**
   - F7 shows "6 changes, 1 not applied" in `#status` on opening a link, before the map is opened. That record comes
     only in the JSON answer.
   - **Fix:** any request that carries edits asks for JSON, and so does any request while the map is open.
6. **The tags land after the takes that need them.**
   - 2a's cell and section takes must know which `SectionStream` members are a part's, the drums', or the whole
     section's. They also need the track-to-role map.
   - The plan puts "the 234 tags with their tests" in 2c.
   - **Fix:** tag the 76 `SectionStream` members, with their test, in 2a, and the 158 `SongStream` members in 2c.
7. **"Everything a section … draws can be taken again" overstates it.**
   - Several draws stay under their parent song streams, tagged Song, and no section take reaches them (r3 §2):
     - the drops, drop kinds and build rolls (`C/SongFormGenerator.cs:425-428`);
     - pinches and bends (`C/Expression.cs:975, 1008, 1044`);
     - each part's tone and tape (`:843, 847`).
   - **Fix:** list them in plan §What it is, or in Left out, as song-only.
8. **A fill is addressed to the section it leads into, and the page note was lost.**
   - `PlaceKey` uses `IndexAt(position + 1e-9)` (`Rmg.Core/Songs/SongMap.cs:116`). So the fill heard at the end of the
     verse resolves to `{Chorus, bar 0}`, and a Drums take on the chorus rolls a fill heard in the verse's cell.
   - r3 §2's "Note for the page" is in neither v4 document.
   - **Fix:** add it to plan §2 Positions and to the annex's fill row. Draw the fill at the end of the previous cell;
     address it to the next.
9. **The `RMG_EDITOR` flag has no plumbing.**
   - `deploy.sh` forwards each `RMG_*` setting by name (`LISTENING` at `:59`, `:463`, `:492`). A new flag needs the
     same three edits and a `ServerSettings` field.
   - The page learns listening from `?listen=`, not from the server. Nothing says how it learns the editor flag.
   - **Fix:** add an `editor` field to `/api/version`, or a build-time substitution like `{{version}}`, and name the
     `deploy.sh` lines.
10. **The annex uses the old phase numbers.**
    - §10 maps them in a header, but the table rows and §§1-9 still use the old ones:
      - the 2a row lists Hear unedited, badges, messages, the bar-pattern take and the sheet, which are plan 2b;
      - §7 says "< 760 … (2b)" and "Before 2b, Map is hidden", meaning plan 2c.
    - A builder reading the binding annex will put things in the wrong phase.
    - **Fix:** renumber the annex to v4's phases.
11. **The "section-scope device" test has no data to read.**
    - `GenreChoices.Devices` is every Chances choice plus every pool with a "none" option (`C/GenreChoices.cs:1000-1001`).
      Nothing marks which of them a section draws.
    - A hand list of "the 20" contradicts "names no device".
    - **Fix:** derive section scope from where the choice is drawn, for example a section-scope trace point per device,
      or add a scope field to `GenreChoice`.
12. **2c is too big at 8-10 steps.**
    - `SongStreams` replaces about 170 call sites: 35 `CreateStream(`, 97 `Stream(SongStream…`, and 37
      `AppearanceStream(`.
    - Each site must declare its place's kind: section, appearance, track, role or position.
    - 2c also holds:
      - the positions (9 sites, 2 signatures) and the 158 song-stream tags;
      - Form kept (new overrides, page flow, F5);
      - keeps and every scope;
      - the chips as song values;
      - the phones list, a separate layout.
    - **Fix:** split 2c into engine (carrier, positions, tags) and page (scopes, keeps, Form kept, phones), or size it
      at 12-15 steps.
13. **The edited group raises the live songs' version on changes that are editor-only.**
    - `deploy.sh:172-193` bumps `VERSION` whenever `--fingerprint` changes. Putting the edited group in `Compute` makes
      every editor step that changes edited songs bump the live version, although no unedited song changed and the
      editor is flagged off there.
    - Per-version ratings (`rmg.song-ratings`, `version:songName`) and analytics then split.
    - **Fix:** this is the owner's call. Either accept it, or keep the edited group out of the bump and put its own
      short hash in `v=`.
14. **Some page state has no specified home.**
    - **Undo across a Composition change.** The change alters `madeWith` and the settings for every song (annex §6),
      but the undo snapshot holds only `madeWith`.
    - **The unedited answer.** "Plays differently since your other edits" needs a pinned unedited answer (annex §1).
      The cache is 8 answers, and an eviction would drop it.
    - **Fix:** say whether Undo restores the global settings, and keep the unedited answer outside the 8-entry cache.

## Nitpicks

1. **The cost line overstates the bound.** "At most 5.3 ms a song (4.2%)" is the mean over an upper-bound window (r4:
   mean 5.3, median 4.7). Single songs exceed it. Say "about 5 ms on average, an upper bound".
2. **`S` is not defined.** In the take seed `Derive(Derive(S, TakeDomain), Key(entry, n))`, `S` is the stream's own
   seed, member and place (r4 §3). Say so, or a builder may use the song seed and give every stream under an entry
   the same seed.
3. **The drums are not after `Plan` today.** `Plan` is a clean cut only once the drums and coverage
   (`C/SongDecisions.cs:371-385`) move below `lastRepeatDrawn` and the lean (`:388-405`). The move is safe: both
   places fill the harmony cache in `sectionIds.Distinct()` order, first section first, so the loop head is set before
   any loop. r4 says they "stay where they are, after `Plan`", which reads as no change needed.
4. **The annex uses banned names in its own text.** It has "Harmony or All take" (§1) and "a Harmony take 0" (F2
   step 5), though §2 bans those names on the page. Use Chords and Everything.
5. **A settled question still reads as open.** The annex §10 2a row keeps M13's "Either … or" alternative, though the
   header says it is settled.
6. **Free forms are not covered.** Re-applying set values by role on a free form, where every role is Free, is
   unspecified. Say "not applied: free form".
7. **A passes set meets the deceptive cadence.** A set passes value meets `plays++` (`C/SectionGenerator.cs:372-376`).
   Say whether the set counts the extra pass, and report it if not.
8. **A fill take reaches the intro.** A fill take with no `Times` also reaches the intro's lines (`Times = -1`) where
   the intro plays as that section. Name it as reach.
9. **The `v=` stamp is underspecified.** The deploy's fingerprint is `<16 hex>-<genres 8>` (`deploy.sh:180-183`). Say
   which 8 characters go into `v=`, and how the publish receives them (an MSBuild property, like the commit's
   informational version, `SongsVersion.cs:67-70`).

## Checks passed

- **The `Plan` split is clean** once the drums move (nitpick 3). Its other properties:
  - `StateTrace.Pause` exists and nests through a counter (`Rmg.Core/Events/StateTrace.cs:84-94`).
  - `HarmonyOf` already pauses itself.
  - Section streams are fresh contexts from `StreamSeed` (`C/SectionGenerator.cs:208-220`).
  - The caches (`_harmonies`, `_loopHead`) are per instance.
  - So a second `Plan` with no takes and no edit context is deterministic, and its one used output is the lean.
- **The form is drawn before any section** (`C/SongDecisions.cs:260`), so no section edit moves it.
- **Form plus lean, given, holds the form's ids and the passes under tempo and meter.** `DrawPlays`, the phrases and
  the phrase bars read no meter or tempo (`C/SectionGenerator.cs:666-670`, `C/SongDecisions.cs:342-356`).
- **Section energies** share the `Dynamics` context with the song (`C/SongDecisions.cs:264-269`), so "set, not taken"
  is right.
- **There are 234 stream members:** 158 `SongStream` and 76 `SectionStream`. `01-facts-engine` says 75; the plan's
  234 is right.
- **Positions resolve beside the hash.**
  - `PlaceKey` is `Key(index, offset·96)` (`SongMap.cs:114-118`).
  - Every listed site runs after assembly, with the map in hand.
  - Resolving `{section, times, bar}` from the same `IndexAt` changes no seed.
  - The intro is index −1; the ending is the last index.
- **The fills' seeds** are `Derive(lineSeed, PlaceKey)` (`C/FillGenerator.cs:128-132`), so a fill take is an inline
  point, as the plan says.
- **The JSON answer is buildable.**
  - `GenerateSong` runs in the request's flow inside the queue's turn (`Rmg.WebApi/Songs/SongEndpoints.cs:92`), so a
    `StateTrace.Start` around it works.
  - `RenderedSong` has `Meters`, `TempoTimeline` and `SecondsAt` (`Rmg.Core/Rendering/RenderedSong.cs:54-65`) for the
    bar table.
  - The trace has `Section length`, `Phrase scheme`, `Bar pattern`, `Fill`, `Line fill`, `Arrangement` and `Texture`
    points for the view.
- **The fingerprint structure fits an edited group.**
  - `ComputeBySong` lists named groups after the corpus.
  - `commit-measured.sh` splits by line (`:46-48`), so an `edits/` filter is a two-line change.
- **The 12 request paths** match r3-page's inventory and `P/app.js:387, 1069, 1672, 2850`.
- **The re-lay table** in plan §3 matches r4 §2's measurements.
- **The trace runs only for JSON**, and the view takes `(song, rendered, trace)`. That is consistent with r4 §8 and
  the endpoint's shape.
