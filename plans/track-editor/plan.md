# Track editor: the plan

Version 9. The loop so far:

| Loop | Critique | Research |
|---|---|---|
| 1 | `c1` | `r1`, `r2` |
| 2 | `c2` | `r3` |
| 3 | `c3` | `r4` |
| 4 | `c4`, then the closing read `c5` | settled without research |
| 5 | the owner's answers | `r5` |
| 6 | `c6` | `r6`, with `interaction.md` rewritten |
| 7 | `c7` | fixes applied in place (`r7-annex`) |
| 8 | `c8` | fixes applied in place (`r8-annex`) |

What the user sees, presses and hears is specified in **`interaction.md`**, which is part of this plan and binding. Its
words are the only names the page uses.

The facts are in `01-facts-engine.md` and `01-facts-page.md`; the evidence for each decision is in the research file
named beside it. `C/` = `Rmg.Core/Composition/`, `P/` = `Rmg.WebApi/Client/`.

## What it is

"Map & edit" is a region of the song page, opened under the song panel. It shows the song as a map: sections over
time, energy, chords, a cell per part and appearance with its notes, and a playhead.

Every decision it reaches is shown as **chosen by the song** or **set by you**. A decision is changed by setting a
value, or by taking **another take** of its draw, and either applies to every appearance of a section or to one. A
section's appearances can be dropped, moved and played again. The song is remade from the same seed with the edits, and
heard at once, from where it was playing.

**"Every aspect, top to bottom"** (a track is the song) is every decision the engine names, down to a part's bar
pattern and a fill:
- **Song values** are settable as this song's own.
- **The form** can be edited.
- **Section values** are settable.
- **A part's own character** in a section is settable: its rhythm, busyness, figure, feel and style.
- **Takes.** Everything a section, a part, a bar pattern or a fill draws can be taken again.
- **Notes** are seen, heard and exported, but not edited one by one (*Left out*).

A song is its seed, its settings and its edits; never its notes.

## The model of an edit

1. **Two kinds of edit, both state decided before the notes, never competing.**
   - **Set.** An entry of the registry (7) takes a value at an address in place of the drawn or inherited one. The
     draw is still made, so no other stream moves.
     - Values are exact, carried on the wire as `DecisionValue`.
     - **Section energy and key.** A set replaces the section's offset from the song's value. The appearance's place
       step still adds, so a section set to the song's +1 still rises in its last chorus as drawn.
     - **Section tempo.** It is drawn per appearance (`C/SectionTempo.cs:63-92`), as a factor, a chance to keep an
       earlier tempo, and modulations from the previous appearance. A set replaces the factor of every appearance it
       reaches; all the draws are still made. A set on the section the order plays first is the song's tempo, and is
       reported as overridden there.
     - A set value equal to the drawn one stays set.
     - A value outside the genre's pool is allowed, and marked.
     - Song values set in the map are this song's edits, sent in today's `SongOverrides` fields.
   - **Take.** A number at an address, for a concern. Take 0 is the song's own ("Original").
     - **Its seed** is `Derive(Derive(S, TakeDomain), Key(entry, n))`. The entry key folds the address without its
       appearance, and the concern. A take number therefore names one draw, and the appearance only says where it
       plays. Numbers count across both scopes, so no draw repeats. A test proves take seeds disjoint from the song's.
     - **Keeping.** A covered take 0 is **Keep the original**: the part keeps its own streams and still follows what
       its section shares. **Keep the chords too** keeps the chord draws, and from 3b it sets the chords heard.
   - **Two orders, one for each kind** (`r6-choices` 5). Each order decides only its own kind: seeds by the take
     order, values by the set order. A stream draws from its winning take's seed, then each decision on it takes the
     winning set.
     - **The take order.** An edit for one appearance beats one for every appearance. Then the deeper address wins:
       bar pattern, then section, then a part across the song. Then the edit with more fields wins, then a named
       concern beats Everything.
     - **The set order.** One appearance beats every appearance, and the narrower address beats the broader.

2. **Concerns are data on every stream.**
   - The concerns are Everything, Chord changes, Who plays, Part and Song.
   - All 233 stream members are tagged explicitly. A Part stream finds its role through the track definitions.
   - Takes apply through one carrier, `SongStreams`, the section stream points, and three inline points (bar letters,
     fill lines, contour).
   - A hashed position resolves to `{section, appearance, bar}` beside its hash.

3. **Phase 0: sections keyed by what they are** (`r5-form` 1-2, `r6-form` 8-9). One commit, which changes every song
   on purpose (256 of 256, measured), fixes three places where today's code breaks `CLAUDE.md`'s own rules:
   - **(a) Section keys.** A section's streams and the 24 song streams placed by section are keyed by the section's
     role, or its id for a `Free` section, behind a `SectionKey` type, with explicit `SectionRole` numbers. Today they
     are keyed by an id numbered by first play, which breaks *a decision reads what it is about*.
   - **(b) Energy steps.** Each section's energy step comes from a stream of its own. Today every section's step is
     drawn from one shared context in id order (`SectionEnergy.cs:89-110`), which breaks *Streams*.
   - **(c) Places.** `PlaceKey` is keyed by the appearance, as its own doc says, not by the appearance's index.
   - **(d) Lines.** A line's appearance seed is `Key(identity, pair)` (4, *A line's placement*).
   - **Drum coverage and energy** still order by id (`DrumCoverage.cs:32-33`, `SectionEnergy.cs:94`). With `Base`
     carried exactly, the ids are the drawn ones, so the order holds on any form.
   - **What each buys.** Form edits need only (c). Takes that survive a re-laid form need all three: 80-86% of shared
     sections then keep every decision, against 32% today. Since (b) and (c) change every song anyway, (a) costs no
     further change.
   - **Triage.** One step of triage for the rule failures the redraw meets, counted over several offsets.
   - **In the commits.** One commit per part, each with the report numbers before and after (a count of 256 of 256
     verifies nothing by itself). The listening questions are written again, it lands when no round is deployed, and
     the P1 seeds open that day are checked against it.

4. **The form** (`r5-form`, `r6-form`).
   - **What moves it.** A song value re-lays the form only through a length target: tempo ±10% re-lays it in 18-23% of
     songs with a target, meter in 48%. Length, experimental, the facets and the genre may re-lay it in any song.
   - **The given form.** `GivenForm(Base, Order?)`, with `PlaysLean`, as new `SongOverrides` fields.
     - **`Base`** carries the drawn `SongStructure` exactly, ids, roles and passes included. The page echoes it and
       never renumbers, so the round trip holds.
     - **Form kept** (the page's "sections kept") is `Base` alone. From 2b, the page adds it, visibly, at the first section edit of a song with a
       length target.
     - **A form edit** sets `Order`, a list of `{base index, copy}`: an appearance dropped, moved, or played again (a
       new appearance of the same section).
     - **`LastRepeat` and `Intro`** are plain `SongOverrides` bools: the last repeat and the generated intro (a
       count-in, entries or the hook) are the form generator's, outside `Base`, so they are switched off rather than
       dropped. A section whose role is Intro is in `Base`, and dropped like any other.
     - **Malformed forms** are rejected with a 400, listed in `r6-form`. An empty `Order` is among them.
   - **One rule for what reads what.** A section's draw reads the base. A rule about a place (first, last, before,
     after, index arithmetic) reads the order. An appearance's draw reads its identity. About 12 lines of `Draw` read
     the base; every stage reader already reads the order, so 2a changes no stage file.
     - The exceptions fall out of the rule: the first section (scale, meter, key, breakdown, the loop source), the
       last (the tonic home), the sections looping the first, and how much a line improvises (`SongDecisions.cs:525`).
     - **Planning reads the order's first.** `_loopHead` is written inside `HarmonyOf` (`C/SectionGenerator.cs:568`),
       which planning calls before any section is made (`C/SongDecisions.cs:377-398`). So `IsFirst` reads the order
       everywhere, and every planning loop starts at the order's first section.
     - **Drum coverage** reads the base. A drum the edited form leaves out is landed once by `LandTheUnheard`, which
       the coverage rule test accepts.
   - **Identity and place.** Draws follow an appearance's identity; first, last, before and after follow its place.
     `Appear` takes an identity seed and an `isFirst` place flag. A section's first rests go to whichever appearance
     plays first.
     - **A line's placement.** `line.Appear` takes a seed key and `improvises = !(isFirst && pair == 0)`, in place of
       today's `int appearance`, which is at once a seed, a "first time as made" test and ordinal arithmetic
       (`C/SectionGenerator.cs:1392-1425`, `C/LinePattern.cs:572-597`). The key is `Key(identity, pair)` for every
       appearance, copies included, so a line's seed no longer depends on the section's passes. It changes every
       song, so it lands in phase 0.
     - **A rule test** checks that a moved appearance keeps its line's seed key and draws. How much it improvises
       follows its place.
     - **Bar rhythms.** Today key 0 means "not redrawn"; it becomes "the appearance the order plays first", so a first
       appearance moved later still redraws its rhythm.

5. **Addresses.**
   - A section is its key.
   - An appearance is `{section, base ordinal, copy}`.
   - A part is its `TrackRole`, and a drum role (kick, snare, hats, toms) within the drums.
   - A bar pattern is `(section, appearance?, part, letter)`.
   - A position is `{section, appearance, bar}`.
   - **Edits apply by key on any form.** An edit whose section, appearance or letter is gone is **not applied**, and
     comes back when its target does. Only a malformed request fails.

6. **Every appearance or one** (`r5-appearance`, `r6-form` 6-7).
   - **Layering.** An edit without an appearance is for every appearance. One with an appearance wins in that
     appearance, and later every-appearance edits still reach it where it has none of its own (the owner: yes, as layers).
   - **Variants.** An appearance with edits of its own is made as a **variant** of its section, cached by (section, its
     own edits), keeping the section's id. Without own edits it is the very same object, so no song changes.
   - **What becomes per variant:**
     - `_harmonies`, keyed by (id, variant);
     - the 23 stage points (19, plus `Expression`, `InstrumentsOverTime`, `InstrumentFamilies` and `FigureSounds`);
     - the hand-offs by id (`Figures`, `Polymeters`, `Pushing`, `Ghosts`, the two `StopTime` dictionaries,
       `BrokenPulse`);
     - `FirstPlays`;
     - the energy read at `SongStages.cs:702`.
   - **Loops.** `_loopHead` and `_loopSource` are written only by the section the order plays first, made first as
     itself, never as a variant. Sections looping the first follow it.
   - **Stages see variants.** In 2f the stages' 49 `SectionOf(id)` reads in 18 files go through `SectionAt` or
     `VariantAt`, and `SectionOf` is taken out of what a stage can call. A device written later then cannot ignore a
     one-appearance edit. From 2a, stages see only the order, never `Base`.
   - **What a variant is quoted as.** What is made from notes quotes the appearance (the hook intro quotes the first
     chorus as heard). What is made from state quotes the section (loops follow the section, not a variant). Which
     one-appearance edits are honoured is tabled in `r6-form` §4. For example, a chord take on chorus 1 alone plays
     there, while a bridge looping the first section keeps the section's chords.
   - **Section-wide only.** Meter, phrases, phrase bars, the short bar and the drum kit are set for every appearance
     only.

7. **The registry: everything settable below the song** (`r6-choices`). One list, `Settables`, replaces both 3a's
   hand-made decisions and 3c's genre options.
   - **An entry** is one draw or one state layer a user can set below the song. It names the genre options that lean
     it.
     - Most of 3a's values are such draws: key, half or double time, texture, passes, tempo.
     - Energy is the one hand-made entry, beside the domains no option has (the tempo factor, the resting parts).
     - One draw is one row. An entry heard only under some values of another is marked so, as data. The arpeggio is
       its own entry, drawn per section and part for the chords and the rhythm part (`C/SectionGenerator.cs:1020-1035`),
       and heard unless the figure strikes whole chords (`C/Figures.cs:569`).
   - **Scope.** An entry names the genre options it covers (`Names`) and its landing; rows are listed by the entries a
     part or section has, not by what a song drew, so a figure row exists though songs never draw one. No `SetAt`
     field on the genre choices (the owner, 18 December 2026).
   - **Landing.** Each entry says how a set lands: replaced after the draw, as state at a new **`SectionTrack`** depth,
     or looked up per play after assembly.
     - `SectionTrack` is depth 3, between Section and BarPattern, which become 4 and 5. This changes no song: every
       use names the constant, and no depth feeds a seed.
   - **A Values option.** It is set as the option's own 0..1 value at the address, replacing what it inherits. Setting
     back the inherited value changes nothing, so the round trip and "used as given" hold. There are no composite
     entries: a control that moves several values at once, such as All drums, is the page writing one exact set each.
   - **Completeness, structural.** None of these checks can fail by the day's songs.
     - **The audit** (the owner, 18 December 2026). One frozen classification table in a test: every option of
       `GenreChoices.All` is named by an entry, or listed as `AwaitingEntry` (its entry due later in 3c), `Later`
       (deferred, with its reason) or `SongWide` with a reason word (song, lean, finer, mix, form). A new choice or
       option fails the test until it is classed. 3c's first step writes it, reading every read site.
     - **The guard against a set skipped** (the owner, 18 December 2026). A static source test lists, for each choice
       an entry covers or awaits, the files of `C/` allowed to name it; a new reader fails until it routes through
       `Decide` or is allowed. A corpus rule: every entry but RF's part entries, which keep their own points, records its
       drawn and used value wherever it is drawn.
       `Decide` stays the one resolver, with a small switch helper over a bool draw. No typed choices, no `Peek`, no
       further verbs. An option read at both song and section level (`Scale`, `Meter`) is a song value and a section
       entry.
     - A static test: every entry has a landing that agrees with where its draw is made.
     - The corpus coverage share is a printed report.
   - **Words.** Each entry carries a public label, worded slider ends ("longer notes ↔ shorter notes", kept beside
     `GenreRhythm.Settings` so the genre editor shares them) and a one-sentence help. Option labels stay the genre's.
     "All drums" is a tab on the page that writes each role's set: the registry serves each entry's step and ends, and
     the edit record each role's inherited value.
   - **Deeper layers stray around a set.** This is one rule for every entry, as with energy and *Drawn or given*. A set
     is the value at its address. What deeper layers draw or replace (a bar's own feel change,
     `C/PatternGenerator.cs:236-238`; a lead's feel; a melody's triplet bars; a fill) still plays around it. "Used as
     given" reads the value at the set's address, and the view shows the deeper layers as reach.
   - **A set below a song gate.** Whether a set on can open a device the song drew off is data on the entry. Where it
     can, the gated device's parameters are drawn whether the gate is open or not, so a set opens it with the song's
     own parameters, which a test checks. A structural condition (ghost notes needing drums that keep time) is a flag
     on the entry, and a set that fails it is reported as overridden.
   - **Key.** The first section's key is forced to 0 (`KeyChange.cs:123`), a +7 wraps to −5, and a looping section
     takes its source's key. Each is reported as overridden where it applies.
   - **Swing and the waltz** stay the song's: they are rendered from its start (the owner: no new devices).
   - **Per section in 3c:** drum roles, level, articulation and tremolo (`r6-choices` §1.5). **Deferred:** pocket per
     section; and, by the owner's smaller 3c (18 December 2026), the doublings but the twin lead, a mutating section,
     the cadence raise, the cadential six-four, chordal dominants, surf drops, and as settings planing's modes, a hook's
     moves and a polymeter's closing cycle; the section's structure (breakdown, loop, the section's forms, course,
     phrases, phrase bars and scheme, the short bar, drops, rubato, a verse over the intro's riff); and, found in step
     1's audit, drawn below the song, deferred: a section's change of feel, the lines' and the riff's scales, a
     section's fill feet, a drum solo's feet, a melody's rests at half a phrase and its bar in triplets, and the mix
     dipping before a section; each the classification table's `Later`. Pocket per part is dropped: there is no draw
     and no option to set.

8. **What follows what.** What is touched changes, and what is made from it follows. These couplings past the target
   are shown as reach, never prevented:
   - drum coverage;
   - the Soloist and swing;
   - the intro, through the first section or the quoted chorus;
   - loops;
   - voicings and registers;
   - reharmonisation under the melody;
   - instrument switches and late entries;
   - the sections looping the first;
   - swing and waltz, from a section's meter;
   - rests carried into the next appearance.

9. **Versions.**
   - **Two fingerprints.** The songs' fingerprint alone bumps `VERSION`. The edited songs' fingerprint covers 64
     preset songs with drawn edits: takes, sets, a form edit, and form kept where the page adds it.
   - **The link's tag** `v=` carries both fingerprints. A remake answered at another version is not credited to the
     last edit: the page fetches the unedited song again and says RMG was updated.
   - **An older link** is remade, with a notice. Set values survive it; takes redraw.
   - **Nothing is kept on the server.**

## The engine's API

- **The request.** `POST /api/songs/generate` takes `edits`, `GivenForm`, `PlaysLean`, `LastRepeat` and `Intro`.
  - The edits are canonical: sorted, an exact duplicate dropped, and two sets at one address an error.
  - An uncovered take 0 is held by the page, not sent.
  - Every edit the server drops comes back as not applied, with its reason.
- **The edit record**, on `Song.Edits`, comes from 2a in a minimal form: not applied and overridden, with reasons.
  From the registry phase on, it also carries each address's drawn and used values.
- **The JSON answer.** A request with `Accept: application/json` gets:
  - the seed, version, genre key and report;
  - the MIDI in base64;
  - the edit record;
  - the **view**, from `SongViews.Make(song, rendered, trace)`: the form with identities, the bar table, chords,
    energy, passes, `PlaysLean`, the target flag, and per appearance × part its plays, letters, fills and variant.

  Its trace runs with explains off, which costs ×1.02-1.03. Only the map asks for JSON.
- **Notes** are parsed on the page from the MIDI.
- **Compression** is switched on for the answer.

## The page

`interaction.md` is the specification, and the only source of the page's words and keys. In short:
- **States and channels.** Six states, one meaning per visual channel. The selected appearance (a block or a cell) has
  its own mark, apart from the outline of what an edit reaches. A dropped appearance is a ghost block.
- **The lane's form controls** are visible on a selected block from 2a, with a ⋯ menu on touch. Each form change is
  one line in Changes, named by the appearance as the song made it, with its own ✕; a ghost has Put back.
- **An empty Changes is the unedited song:** no ✎, ratings back, a plain link.
- **The switch** "Every chorus | This chorus" (2f).
- **Choices** in plain words, one row per musical idea; All drums writes each role's set.
- **What the page keeps.** `songForm` (with `lastRepeat` and `intro`), the edits, values and settings, in undo snapshots, the link and So far, where
  edited songs are pinned.
- **One request builder** on every path; edited songs out of the ratings; the test-site flag `RMG_EDITOR`.

## Keeping it complete

The page renders from what the engine keeps, and names no device:
- every stream member has a concern;
- every genre option is classed in the audit's table, and every one drawn below the song belongs to a settable entry,
  read through `SongSets.Decide`, or is classed `Later` with its reason;
- the view is what the trace recorded.

The upkeep goes into `CLAUDE.md` with the phases that add its tests, a clause at a time:

> A new stream member gets a concern; a new genre choice's narrower options belong to a settable entry; a section's streams are keyed by its `SectionKey`; a stage reaches a section through `SectionAt`, and
> what it plays reads the order, what a section draws the base; the edited songs are counted beside the 256.

## Tests and measures

**Corpus changes.**
- Phase 0 changes every song once, on purpose, counted.
- Every later step changes 0 of the 256.
- A step that changes what an edit does changes the edited songs, and is counted.

**Rules:**
- **Round trip.** The given form, and every value drawn set back at its address, make the identical MIDI.
- **Used as given.** A set value is played, or reported as overridden.
- **Takes.** A take touches only its own seeds; take seeds are disjoint from the song's.
- **Variants.** An appearance without own edits is its section's object.
- **The shape.**
  - A section edit leaves the form and the other sections' bars.
  - Under form kept, tempo, meter, darkness and intensity move no passes.
  - Under a form edit, each kept appearance keeps its section's own decisions. The place rules (the first, the last,
    the loops of the first) are the exceptions.
- **Registry completeness.** The static tests above.
- **Not applied.** Each kind comes back with its reason.
- **Determinism.** The same request makes the same song.
- **Edited songs.**
  - Which musical rules hold on a given form is data on each rule. "Holds" is the default, and an exemption has a test
    showing the edit it names really breaks the rule.
  - 2a's first step runs the edited songs over several offsets and counts the failures. The triage is sized from that
    count, two steps until then.
  - After that they run on alternate days.

**Calibrations:**
- the reach;
- a variant's cost;
- the payload, and click-to-sound time;
- the link's length, from 2a;
- `r5-form`'s 100% kept, measured again under the rule in 2a's first step.

**Page tests:** one per new behaviour, about 45-55.

**Try-outs:** the owner tries each user-facing phase on the test site.

## Phases

Each phase is a vertical slice and shippable. Sizes are in implementation-loop steps. *Needs* names the phases a phase
cannot come before.

| # | Phase | The user gets | Needs | Steps |
|---|---|---|---|---|
| 0 | Keys | Nothing visible. Sections, energy steps, places and lines keyed by what they are; every song changes once, one commit per part, with a step of triage. Lands when no listening round is deployed, after the P1 seeds open that day are checked against it | — | 4-5 |
| 1a | Map | The song as a map, playhead, seek, playing from a section; the JSON answer, the view (sections by their `SectionKey`), compression, flag, fingerprint stamp | 0 | 7-9 |
| 1b | Detail | Piano roll or drum grid, letters, Loop, the cache, a read-only Selected, part export | 1a | 4-6 |
| 2a | The form | Drop, move or add another of an appearance, each change undoable, Put back, Restore the song's order; the intro and the last repeat switched off. The pipeline: request builder, Changes, Undo and Redo, Remove, messages, Back, ✎ entry, link, edited songs and their fingerprint, the minimal edit record. Engine: `GivenForm`, the base/order rule, identity and place, `line.Appear`, `LastRepeat`. Includes 2 steps of edited-form triage | 0, 1b | 13-16 |
| 2b | First takes | Another take on a cell or section, the stepper, Original, badges, covered cells, Keep the original; sections kept and Let the sections change; `TakeDomain`, section points and tags, the drums' reach measured | 2a | 6-8 |
| RF | Rhythm and feel | A part's rhythm (busyness, figure) and its feel in a section, every appearance; the drums by role and All drums. Engine: the registry core, `SectionTrack`, the rhythm layer (`SetAt` and `Peek` replaced by 3c's classification table and allowed readers, the owner, 18 December 2026) | 2b | 6-8 |
| 2d | Every stream | Engine: `SongStreams`, positions, every tag | 2b | 6-8 |
| 2f | This one | The switch, one-appearance takes and sets, Use in every chorus, own edits through form changes; variants, `SectionAt` for the 49 stage reads, the 23 points per variant | 2d, RF | 11-13 |
| 2c | Hearing takes | Hear unedited, the bar-pattern take with its bar-letters take point, the 760-1039 px sheet | 2b | 3-5 |
| 2e | Every take | Chord changes and Who plays, Keep the chords too, row-head and fill takes, chips as this song's values, the phones list | 2d | 5-7 |
| 3a | Section values | Energy, passes, who plays, entry, key, tempo, half or double time, as registry entries, for every appearance or one | RF, 2f | 6-8 |
| 3b | Chords and sound | Chords (named, then numerals), meter, mode, instrument | 3a | 6-9 |
| 3c | Every choice | The rest of the registry: style, devices ("Effects and tricks"), the Soloist; drum roles, level, articulation and tremolo per section; the audit of the 189 choices | 3a | 12-16 |
| 4 | Range export | A section's part as a range | 1b | 1 |
| P | Public | The flag off when the owner says; a load test of rerolls; 429/503 handled in the map; editor use counted in the analytics as edited, not as the seed's; the link's length measured | the owner, RF | 2-3 |

- **Total:** about 92-122 steps.
- **The smallest editor worth having** is 0, 1a, 1b, 2a, 2b and RF, about 40-52 steps: the map, form edits, first
  takes, and a part's rhythm and feel, for every appearance. With 2d and 2f, so that an edit can go to one appearance,
  it is about 57-73 (the owner: later).
- **The smallest public editor** is that and P, about 42-55 (or 59-76). Phones then get the song panel and a notice
  until 2e (the owner: kept).
- **Each phase** updates the README and `ROADMAP.md`. Sizes leave no slack for try-out fixes; the loop adds them as
  found.

## Left out, and why

- **Editing notes one by one.** Maybe in the future, as note edits keyed by `NoteKey` before the Realizer.
- **Swing or waltz per section or part.** It would be a new device; the owner wants none (second set, answer 6).
- **Pocket per part.** There is no draw to set.
- **Pocket per section,** for now.
- **Holding couplings.** Reach is shown instead.
- **Also left out:** a loop export; keeping a take's MIDI across versions; new material (a section of a new role);
  multi-song projects; collaboration; audio editing; partial regeneration.

## The owner's answers (14 December 2026)

1. **Site:** test only, behind its flag. The priority question is reframed below.
2. **Audience:** the public, so phase P is planned (the owner: kept).
3. **Ratings:** edited songs are out of the ratings. The analytics still count editor use.
4. **Takes across deploys:** accepted.
5. **The bottom:** a track is the song. A part's own rhythm and feel per section are wanted, as phase RF and the
   registry. Single notes may come in the future.
6. **The form and appearances:** sections are dropped and rearranged, a part is edited, and edits go to every
   appearance or one (2a, 2f).
7. **Keyed by role:** yes, as phase 0.

## The owner's answers (14 December 2026, second set)

1. **Time against P1:** the editor comes first.
2. **One appearance in the smallest editor:** later. The smallest editor is 0, 1a, 1b, 2a, 2b and RF (40-52 steps);
   2d and 2f follow.
4. **Add another:** a new appearance of its section, with its own small variations.
3. **A chorus with its own change, then a change to every chorus:** later every-chorus edits still reach it wherever
   it has no change of its own (layers).
5. **Rhythm:** set by its figure and the rhythm sliders, the exact notes left to takes.
6. **Swing, and new devices generally:** only what the code supports today; no new devices. Swing and the waltz stay
   the song's. Pocket per section stays left out.
7. **Phones:** the phones list stays (2e).

No questions are open.


