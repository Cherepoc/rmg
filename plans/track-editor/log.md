# Loop log

## Loop 1

Research: five standpoints (`r1-*.md`). Plan v1 consolidated. Critique 1 (`c1-*.md`):

| Lens | Blocker | Major | Minor | Nitpick |
|---|---|---|---|---|
| Feasibility | 1 | 6 | 11 | 5 |
| Principles | 2 | 5 | 8 | 4 |
| User | 2 | 15 | 17 | 4 |
| Scope | 0 | 6 | 8 | 2 |

Verified by hand: principles B1 (every pitched track's stream is `Derive(StreamSeed(section, PitchedTracks), track)`,
`SectionGenerator.cs:214, 794`, so a take at `StreamSeed` rolls every part) and B2 (`Seeds.Derive(seed, take)` is the
place derivation, `Seeds.cs:10-12`).

Narrow research, three clusters: rolls (`r2-rolls.md`), givens, pins and the view (`r2-givens.md`), the page's
identity, persistence and the user's loop (`r2-page.md`).

Plan v2. What changed:
- Takes are seeded through a 64-bit `TakeDomain` (B2). The concern is data on each stream and its place kind, applied where it is known: seven points behind one `SongStreams` carrier (principles B1, feasibility M2, M3).
- At the first edit, the form and each section's passes are pinned and every value is exact. Sections are addressed by role and ordinal (feasibility B1, M4; user M7, M8; principles m2).
- Edits belong to the song, not the settings. The link carries the version, and no MIDI is kept (user B1, B2; scope M5).
- The view is read off the trace with `explains` off. `Decide` writes the trace, and completeness is a table over the trace points (principles M1, M5; feasibility M6).
- The locality rule is replaced by three rules and a reach calibration (feasibility M1, principles M4).
- Phases:
  - The detail view moves into phase 1.
  - Pattern, fill and section-loop rolls move into phase 2.
  - Phase 3 splits into 3a, 3b and 3c: chords given, devices per section, and the instrument as a decision (scope M1, M2, M3; principles M2).
  - Phase 6 is dropped.
- On the page: Original, hear original, jump to the target, a diff by class, part export, one mute and solo, and `isCounted` (user M1-M6, M9-M15; scope M4, M6).
- Owner questions cut from 8 to 6; the plan answers the rest itself.

## Loop 2

Critique 2 (`c2-*.md`) of plan v2:

| Lens | Blocker | Major | Minor | Nitpick |
|---|---|---|---|---|
| Feasibility | 0 | 6 | 10 | 2 |
| Principles | 0 | 5 | 12 | 4 |
| User | 1 | 11 | 17 | 5 |
| Scope | 0 | 5 | 9 | 3 |

Blockers went from 5 to 1: user B1, where keeping the melody under a chorus roll contradicts "no take 0". Principles M3 and feasibility m3 found the same.

Conflicts to settle:
- **The pin.** Principles M1 wants less of it. Feasibility M1 finds it does not hold under song-level edits. User M1 notes it is invisible.
- **Addressing.** Feasibility M6: role and ordinal equals the id under the pin, and is wrong in free forms.

Narrow research, three clusters:
- the shape and its addressing (`r3-shape.md`)
- the engine's plumbing, with the trace's cost measured (`r3-engine.md`)
- the user's loop on the page (`r3-page.md`)

I decide the phasing myself: vertical slices and sizes (scope M1, M2), and note patches as a costed phase (scope M4).

Plan v3 changes:
- **No automatic pin** (principles M1, feasibility M1, user M1):
  - The length lean is computed from the unedited song.
  - "Shape kept" is an explicit edit row, offered after a form change.
  - Sections are addressed as `{id, role}` with `madeOn`: found by role on a changed conventional form, orphaned on a free one (feasibility M6).
  - Couplings are shown as reach rather than pinned (user M5).
- **Takes** (user B1, principles M3, M4; feasibility M2; principles M5):
  - Take precedence runs deepest address first, with take 0 kept only where covered.
  - Set values are never dropped.
  - Hashed-position streams get a `Position` place kind.
  - Concerns are cut to six.
  - Track→role goes through the track definitions.
- **The trace measured** (feasibility M3): ×1.02–1.03 with explains off. `Decide` records on an always-present edit context, not the trace.
- **Labels and values** (feasibility M4, M5; scope M3; principles M2):
  - Labels and help live on `Decision<T>`, replacing the 152-row table.
  - `DecisionValue` is the wire union.
- **The page** (user M2–M4, M6–M11; scope M5):
  - The song bar's chips stay settings, and the change list gets a second group for them.
  - An 8-answer cache brings back A/B listening.
  - Badges mark edited cells.
  - The map is a full-width mode with an overview, 24 px a bar.
  - The map is an ARIA grid.
  - The version tag carries the fingerprint, and the share popover offers the file.
  - A row head selects a part across the song.
  - One request builder serves every path.
- **Phases** (scope M1, M2, M4):
  - Cut as vertical slices: 1a, 1b, 2a (the owner's pattern example end to end), 2b, 3a–3c, 4, and a costed note-patch phase 5.
  - Sizes raised to 52–70.
- Owner questions: 9.

## Loop 3

Critique 3 (`c3-*.md`) of plan v3:

| Lens | Blocker | Major | Minor | Nitpick |
|---|---|---|---|---|
| Feasibility | 0 | 5 | 13 | 6 |
| Principles | 0 | 4 | 9 | 6 |
| User | 1 | 14 | 20 | 5 |
| Scope | 0 | 5 | 13 | 5 |

The blocker is the user lens's B1: there is no "keep" control, and a covered cell reads "Original". The engine's majors are narrower than last round's:
- the lean's real inputs;
- the length target reaching through tempo and meter in 47 of 50 presets;
- fill and Position addresses;
- the round trip of per-appearance values;
- edited songs outside the fingerprint;
- notes as state, not a patch.

The user lens keeps finding interaction detail the plan doesn't fix. Research:
- an interaction spec (`r4-interaction.md`);
- the engine's remaining points (`r4-engine.md`).

I settle the phasing (scope M1-M5).

Plan v4 changes:
- `interaction.md` (from `r4-interaction`) becomes a binding annex. It covers the cell and row states, one word per control and one meaning per visual channel, the inspector's tabs, the layouts by width, the keyboard model, the flows and the try-outs. It resolves user B1 and M1-M14.
- Song values changed in the map are this song's edits (user M2). Nothing moves out of the song panel (principles m9). "What changed" is the target plus n others (principles M4).
- **The lean hold.** An edit-free second run of `Plan` (5.3 ms) is named as the one automatic hold (feasibility M1, principles M1).
- **Form kept by default** while section edits exist. Measured: tempo ±10% re-lays 18-23% of songs with a length target (feasibility M2).
- **Positions.** Positions are `{section, times, bar}`, and fills are positions (feasibility M3).
- **Takes.** Takes are not applied on a changed form, and set values are re-applied by role. `madeOn` moves into 2a (user M13).
- **Round trip.** It is restated at each decision's recorded address (feasibility M4).
- **Edited corpus.** 64 edited preset songs join the fingerprint, and the rules run over them (principles M3, feasibility M5, scope M5).
- **Tags.** All 234 stream members are tagged explicitly, with no default (principles m).
- **Note editing.** Left out, with its proper design noted (principles M2).
- **Phases.** Re-cut so 2a is the first take end to end and 2b shows the takes. Each phase ends with an owner try-out. There is a test-site flag. Questions are cut to seven, with question 4 on takes across deploys new (scope M1-M5).

## Loop 4

Critique 4 (`c4-*.md`) of plan v4:

| Lens | Blocker | Major | Minor | Nitpick |
|---|---|---|---|---|
| Feasibility | 0 | 4 | 14 | 9 |
| Principles | 0 | 2 | 10 | 6 |
| User | 1 | 7 | 16 | 9 |
| Scope | 0 | 3 | 11 | 5 |

The blocker (user B1), with principles M1 and feasibility M4, is one contradiction I introduced. The plan kept the form by default; the annex's F5 still re-laid it. Every major was a decision or a consistency fix, so this loop was settled without research.

Plan v5 changes:
- **Form kept** is added by the page at the first section edit when the song has a length target. It is visible, removable and exact. The edit-free second run is dropped (principles M2, feasibility M1, M4, scope M3). F5 is rewritten to match, and it lands in 2a.
- **The shape rule** exempts the sections that loop the first. They count as reach (feasibility M2).
- **A keep** holds the part's own streams, not its notes. The page says so, and a rule test covers it (feasibility M3, user M3). Keep the chords too gets Shift+K.
- **Scope names:** Everything, Chord changes, Who plays, then each part, so no name means two things (user M2).
- **Stepping to Original** removes an uncovered take rather than writing a keep (user M4).
- **Drum coverage reach** is measured first in 2a, and its try-out asks what else changed (user M5).
- **"So far"** ✎ entries store the fingerprint (user M6).
- **One home per value:** the last hand wins between chip and panel (user M7).
- **Two fingerprints.** Edited songs never bump `VERSION` (feasibility minor).
- **`madeOn`** is in the request builder. Canonical drops come back as not applied (principles m2).
- **Phases** are re-cut:
  - 2a: takes with their feedback and identity, 10-12 steps.
  - 2b: hearing takes.
  - 2c: every stream (engine).
  - 2d: every take (page).
  - 3c starts with an inventory.
  - Total 59-80 (scope M2, feasibility minors).
- **The annex's phase table** is rewritten to match the plan (user M1).
- **Owner questions:** question 5 is new, on the bottom of "top to bottom" and what "track" means (scope M1, principles m10). The loops question moves to Left out. Questions 4 and 7 are to be measured before asking.
- **Page tests:** 30-40 (principles m5). Try-outs stop the loop for a test deploy.

That is four loops, the cap. A last read follows (`c5-closing.md`): whether v5 resolves round 4's blocker and majors, and whether the two documents agree.

## Closing

`c5-closing.md` of plan v5: 0 blockers, 3 majors, 11 minors, 6 nitpicks. Every round-4 blocker and major was resolved or partly resolved.

The three majors were fixed in place:
- **R1.** Keep the chords too keeps the chord draws, not the chords, until 3b, where it sets the chords heard.
- **N1.** The edited songs carry form kept wherever the page would add it.
- **N2.** Form kept holds passes under tempo, meter, darkness and intensity only. Under genre, facets and experimental, the passes are reach.

The four disagreements between the documents were also fixed:
- the phones list goes in 2d;
- the view carries the passes, `PlaysLean` and the target flag;
- an uncovered keep is held by the page, not sent;
- covered cells come in 2a.

Of the closing minors, these were taken up:
- re-adding form kept after Let the form change;
- `Song.Edits` reporting form kept;
- the two fingerprints' plumbing named in 2a;
- 2a at 12-15 steps.

These are left to the implementation loop's own planning:
- the panel's display while a chip value stands;
- form kept for a song without a target that later gets a length or genre.

**Stopped at the cap of four loops.** The last critique found no blockers. Its three majors were exact and are fixed in place. No further critique round was run, so the convergence to "nitpicks only" is unverified by a fresh reader.

## Loop 5 (the owner's answers, 14 December 2026)

The owner answered the questions (plan.md, *The owner's answers*). Three answers add scope:
- per-appearance edits of content: a part in one appearance only;
- per-section and per-part genre choices (rhythm, feel);
- form editing (remove, rearrange) promoted, with section streams keyed by role.

Research: `r5-appearance.md`, `r5-choices.md`, `r5-form.md`. Plan v6 follows, then critique 5.

Plan v6 takes in `r5-appearance`, `r5-choices` and `r5-form`:
- **Phase 0, role keys.** 256 of 256 songs change, measured. `madeOn` is dropped.
- **`GivenForm`** with `Order`, for form edits in 2a. Energies are read from the base form, and appearance identities are `{section, base ordinal, copy}`.
- **Variants** for edits to one appearance, in 2f. The take seed leaves the appearance out.
- **"Choices here"** replaces 3c's devices: `Decide` keyed by the genre's choice and option, with scope as data on every option.
- **Phases.** The order is 0, 1a, 1b, 2a (form), 2b (first takes), 2c, 2d, 2e, 2f (this one), 3a, 3b, 3c, 4. The total is 82-110 steps.
- **The annex.** It gains §11 (form, one appearance, choices) and a v6 phase table.
- **Owner questions.** Five are open: priority, layering, swing, rhythm by kind, and Play again.

Critique 5 (`c5-*.md`) follows, on v6.

Critique of v6 (`c6-*.md`):

| Lens | Blocker | Major | Minor | Nitpick |
|---|---|---|---|---|
| Feasibility | 0 | 5 | 10 | 9 |
| Principles | 0 | 7 | 10 | 3 |
| User | 0 | 6 | 22 | 4 |
| Scope | 0 | 5 | 9 | 4 |

Majors that recur across lenses:
- **Annex D3/F5 against plan §3** (takes after a form change): scope M2, user M3, principles M1, feasibility M2.
- **The variant guard covers writes only:** feasibility M3, principles M3.
- **"Choices here" can't set song-wide part reads per section; 3a and 3c overlap:** feasibility M5, principles M4.
- **The owner's named asks come last:** scope M1, principles M7.

Others:
- the form's readers split between the base and the order (feasibility M1);
- 2a needs `Decide` (feasibility M4);
- set and take precedence (principles M2);
- a structural completeness test (principles M5);
- form undo per change, visible form buttons, form state in snapshots and the link, "busier drums", Delete and Backspace (user M1, M2, M4-M6);
- a public phase, rule failures on odd forms, readiness for the roadmap (scope M3-M5).

Loop 6 research:
- `r6-form.md`: base versus order, the variants' reads, ids and the round trip;
- `r6-choices.md`: one registry, per-section part reads, completeness, set versus take;
- `interaction.md` rewritten clean (`r6-annex` notes).

I take the phasing and the questions.

Plan v7 takes in `r6-form`, `r6-choices` and the rewritten annex (`r6-annex`):
- **Phase 0** is justified by `CLAUDE.md`'s rules, (a)+(b)+(c).
- **One rule** decides what reads what (base, order, identity), with `Base` carrying the drawn structure exactly.
- **`LastRepeat`** is a `SongOverrides` bool, with the minimal edit record in 2a.
- **Variants** cover every per-section cache and the 23 points.
- **The `Settables` registry** has `SetAt`, the `SectionTrack` depth, Values sets and structural completeness. It
  replaces 3a's hand decisions and 3c's options.
- **Two orders** decide seeds and values, with no cross-kind rule.
- **Phase RF** comes after 2b, and a *Needs* column is added.
- **Phase P** takes the editor public.
- **Q1** is reframed as taking turns with P1.
- **Totals:** 88-118 steps; the smallest editor is 37-49.

Critique 7 (`c7-*.md`) follows.

Critique of v7 (`c7-*.md`):

| Lens | Blocker | Major | Minor | Nitpick |
|---|---|---|---|---|
| Feasibility | 0 | 2 | 8 | 6 |
| Principles | 0 | 3 | 10 | 7 |
| User | 0 | 10 | 22 | 7 |
| Scope | 0 | 2 | 9 | 4 |

Every major names its fix, so loop 7 applies them without new research:
- **The plan, v8:**
  - phase order and Needs;
  - composites written by the page;
  - one definition of section energy;
  - stages reaching sections only through `SectionAt`;
  - `line.Appear`;
  - a set feel against the bars' feel changes;
  - the minors.
- **The annex:** the user's majors, by an agent.
- **Plan v8 written.**
  - Phase order 0, 1a, 1b, 2a, 2b, RF, 2d, 2f, 2c, 2e, 3a, 3b, 3c, 4, P, with the Needs corrected.
  - 1a and 1b may come before phase 0.
  - Energy, key and tempo sets replace the section's offset, and the place step adds.
  - No composites. Stages go through `SectionAt`, which the upkeep line names.
  - `line.Appear` takes a seed key and `improvises`; a set feel holds over the bars' feel draws.
  - Settable options are typed, with no throwing readers; `SetAt` is required, with `Unaudited`.
  - `GivenForm(Base, Order?)`.
  - Form kept moves to 2b.
  - Seven owner questions, each with the phase it blocks.
  - Total 88-117 steps; the smallest editor is 38-50 steps, or 55-71 with one-appearance edits.
- **The annex, by `r7-annex`.** All ten user majors are fixed, and the annex is aligned with v8. The plan follows its
  words: sections kept, Add another (N), a row refining another, the link's length, `songForm.lastRepeat`.

Critique 8 (`c8-*.md`) follows: the four lenses again, fresh, on v8.

Critique of v8 (`c8-*.md`):

| Lens | Blocker | Major | Minor | Nitpick |
|---|---|---|---|---|
| Feasibility | 0 | 4 | 10 | 5 |
| Principles | 0 | 4 | 8 | 4 |
| User | 0 | 7 | 21 | 13 |
| Scope | 0 | 4 | 9 | 5 |

Plan v9, applied in place:
- **Principles.**
  - A set feel and bars stray around it (*Drawn or given*).
  - `Peek` banned inside `C/` by a static test.
  - Tempo sets replace each reached appearance's factor.
  - A line's key is `Key(identity, pair)`, as phase 0(d).
  - Phase 0 is one commit per part, with its report numbers.
  - A drum role in addresses.
  - Gate opening is data.
  - Unaudited choices are a frozen list.
  - Rule exemptions are tested.
- **Scope.**
  - 3c takes drum roles, level, articulation and tremolo back (12-16).
  - RF is 6-8.
  - There is a smallest public editor (41-54).
  - P needs RF.
  - Q7 is due before 2e, Q6 before RF, and Q1 names the lasting failure source.
  - 2a measures its triage first.
- **Total:** 91-121 steps.
- **Feasibility.**
  - Planning reads the order's first: `IsFirst` everywhere, the loops from the order's first.
  - `Intro` is a bool beside `LastRepeat`.
  - Key overrides are reported.
  - The moved-melody test checks the seed key and draws; improvisation is a place rule.
  - A bar rhythm's key 0 is the order's first.
  - One rule: deeper layers stray around any set.
  - Gate conditions are flagged.
  - Phase 0 gets a step of triage (4-5).
  - The view uses `SectionKey` from 1a.
  - 2c owns the bar-letters point.
- **Total:** 92-122 steps. The smallest editor is 40-52 steps (57-73 with one appearance); the smallest public one is
  42-55.
- **The annex:** the seven user majors, by an agent (`r8-annex`).
- **The annex, by `r8-annex`.**
  - The seven user majors are fixed, along with the cheap minors.
  - The annex takes in the plan's v9 decisions: the intro and the last chorus as on/off rows, tempo sets, and
    "another".
  - The plan is aligned with the annex: `Intro`, the selected mark, sections kept, All drums, and `v=` with a remake
    at another version.

Closing check, critique 9: one fresh reviewer across all four lenses. It is asked only for blockers and majors, and
to check that each c8 major is resolved.
- **Closing check (`c9-closing.md`).**
  - Of v8's 19 majors, 18 are resolved; one is partly resolved: readiness, because the plan cites untracked research.
  - Two new majors were fixed in place:
    - the Arpeggio is a row of its own, heard unless the figure strikes whole chords;
    - the generated intro is named by its kind, and an Intro-role section is an ordinary block.
  - The 12 minors and nitpicks stay in `c9-closing.md`, for the steps' own planning.
- **The loop ends here:** no blockers, and no majors open bar readiness. Readiness needs the cited files committed
  (`r5-form`, `r5-appearance`, `r6-form`, `r6-choices`, the facts), with the owner's leave, and Q1 answered.
