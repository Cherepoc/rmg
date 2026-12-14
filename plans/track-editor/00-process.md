# Track editor: how the plan is made

The feature: a visual editor on the page in which every aspect of a song, from the top (genre, form, tempo, key) to the
bottom (a part's patterns, a bar's notes), can be seen and changed, a part's or a pattern's draw rerolled among them,
with a visualisation and a UI that is usable and intuitive.

The plan is made in loops: research from several standpoints, consolidate into one plan, critique it with reviewers
not anchored on it, research again only what the critique found, until the critique finds nothing but nitpicks.

## Files

All under `plans/track-editor/`, kept out of commits until the owner says otherwise.

| File | What |
|---|---|
| `00-process.md` | this |
| `01-facts.md` | the ground truth every researcher reads: how a song is made, what is decided where, from which stream, what the page and API do today |
| `r1-<standpoint>.md` | a research round's findings, one per standpoint |
| `plan.md` | the consolidated plan, rewritten each loop; its decisions, its open questions, its phases |
| `c<N>-<lens>.md` | loop N's critique, one per lens, every finding graded |
| `log.md` | each loop: what the critique found, what was researched, what changed in the plan |

## Phase 0: ground truth (once)

Two agents read the code and write `01-facts.md` in two halves, so that no researcher guesses at the engine:

- **Engine:** the pipeline (`SongGenerator`, `SongStages`), the layers (song, section, track, bar, note) and
  `CreateLowestLayerWins`, the streams (`SongStream`, `Seeds.Derive`) and what each is keyed by, `SongOverrides` and
  how a supplied value is used, the trace (`StateTraceEntry`, `TracePoints`), the decisions a song makes listed by
  layer with their streams, how long a song takes to make, what a change upstream cascades into.
- **Page and API:** `app.js` and its modules, how settings remake a song from the seed, the URL, `X-Song-Settings`,
  the genre editor (the nearest thing to an editor today), the player and its seeking, storage, the page tests'
  harness, what the server returns and could.

## Phase 1: research (each loop's first half)

Researchers in parallel, each with `CLAUDE.md` and `01-facts.md`, each writing its own file, each asked to answer
the questions of its standpoint with evidence (code read, prior art found) and to say what it guessed:

1. **Engine and model.** What an edit is: a value given in place of a draw at a layer (an override), a stream's seed
   rerolled, a note edited after the fact. How an edit is addressed so it survives other edits (a section by what,
   a bar by what), what it cascades into, which decisions can take a value given and which cannot without a new
   mechanism, determinism and the songs' versions, the API.
2. **Interaction and visualisation.** Prior art: DAW arrangement and piano-roll views, generative and assisted tools
   (Hookpad, Scaler, Band-in-a-Box, Orb, Magenta Studio, AIVA, Suno's and Udio's editors, Captain plugins, Ableton's
   clip view and Live's generators), how they show and let one change structure, harmony, patterns, and rerolls;
   how to show a layered, generated thing so that one sees what was drawn and what was given; the selection, the
   inspector, lock and reroll, undo, what changed after an edit.
3. **The musician.** What someone making a song with RMG wants to change, in what order, at what level; which edits
   a musician expects to propagate (a chord changed: does the melody follow?) and which to stay; the workflows of
   "reroll until I like it, then lock it"; what must not happen (a change to the chorus remaking the verse).
4. **The page's engineering.** Building it in the page as it is (plain modules, esbuild, no framework): rendering
   (SVG, canvas), the playhead and seeking, latency of remaking a song per edit, the size and keeping of an edit
   (the URL, local storage, export), phones, the page tests.
5. **Scope and risk.** What is the smallest editor worth having, what each phase buys, what it costs to keep as the
   generator changes weekly, its interplay with the listening rounds, the analytics and sharing, what to leave out.

## Phase 2: consolidation

I merge the findings into `plan.md`: the model of an edit, the views, the interactions, the API, the phases with what
each delivers and how it is tested, the decisions made with their reasons and the alternatives turned down, and the
questions that are the owner's. Conflicts between standpoints are decided there, with the reason, not averaged.

## Phase 3: critique

Fresh reviewers, given `CLAUDE.md`, `01-facts.md` and `plan.md` but not the research or my reasons, each through one
lens, each finding graded **blocker** (the plan cannot work as written), **major** (it works but wrongly or at a
needless cost), **minor** (worth changing) or **nitpick** (wording, taste), with the evidence (a file and line, a
source) and a proposed fix, and "none found" rather than invented:

- **Feasibility:** checked against the code; does each mechanism exist or is it costed.
- **Principles:** `CLAUDE.md` (state decides, streams, songs change on purpose, no silent defaults, simplicity) and
  overengineering.
- **The user:** walks the plan's UI through concrete tasks (make the chorus bigger, reroll the drums of the verse
  only, change the bridge's chords, share the result) and finds where they get stuck.
- **Scope:** whether the phases are the right cuts, what could go, what is missing.

## Phase 4: the loop

For each blocker, major and minor finding: verify it (a finding is a claim), then research it, narrowly, by one agent
per cluster of findings rather than a whole new round; revise `plan.md`; record the loop in `log.md`; critique again
with fresh reviewers. Stop when a critique round finds only nitpicks; or, after four loops, stop and report what is
left with the reason it did not converge. A question that only the owner can answer (taste, scope, cost) is collected,
not researched, and asked once at the end, unless it blocks the loop, when it is asked then.

## Cost

About five agents a research round, four a critique round, fewer in later loops as the findings narrow: some fifteen
to twenty-five agents in all. One build at a time; the research is read-only.

## The result

`plan.md`, converged, with its open questions answered, put into `ROADMAP.md` as the editor's plan (under *Open
work*) when the owner accepts it; then built by the implementation loop, phase by phase.
