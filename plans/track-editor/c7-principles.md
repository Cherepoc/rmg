# Track editor, critique 7: principles and overengineering

Lens: `CLAUDE.md` (binding) against plan v7 (`plan.md`), `01-facts-engine.md` and `interaction.md`. Cited claims were
checked in `r5-form`, `r5-appearance`, `r6-form`, `r6-choices` and the code at `fe19afbe`. Nothing was built or run.
`C/` = `Rmg.Core/Composition/`.

**Count:** 0 blockers, 3 majors, 10 minors, 7 nitpicks.

What holds up, briefly, so the findings are read in proportion:
- **Phase 0, (b) and (c), stands on `CLAUDE.md` alone.** `SectionEnergy.GenerateSections` draws every section's
  `own` step from one shared `context`, iterating `.OrderBy(x => x.Key)` (`C/SectionEnergy.cs:88-115`). That breaks
  *Streams* ("Every stage, section and part draws from its own stream"). `PlaceKey` keys by
  `IndexAt(position)` (`Rmg.Core/Songs/SongMap.cs:114-118`), which breaks its own doc ("stays as it was where
  something before the section moves", `:108-111`). Bundling (a) into a commit that already changes 256 of 256 songs
  is what *Songs change on purpose* asks for ("the change is made deliberately instead").
- **The one base/order/identity rule** (plan §4) is a real generalisation: the shape test's exceptions (first, last,
  loops of the first) follow from it, so none is hand-listed. Coverage reading the base, with `LandTheUnheard`
  (`C/FillGenerator.cs:141-177`), is the simpler of the two options and correctly rejects a third exception.
- **A set replaces a draw, and the draw is still made.** That is how `SongOverrides` already works
  (`01-facts-engine.md` §4), and it satisfies *Streams*' "keeps the number of draws". A Values set as "the option's own
  value at the address, replacing what it inherits" (plan §7) is exact, so *Drawn or given*'s "used as given" and the
  round trip hold. Layers below still vary around it, as *Drawn or given* says sections stray around a given facet.
- **A set does not bypass `ByConvention` wrongly.** `Genre.Shift` reads only `Tuned` (`C/Genre.cs:258-262`), so a
  Values option carries no conventionality curve to bypass. For Pool and Chance entries the draw is weighed as today,
  then replaced. A set outside the pool is a given value, marked, which *Drawn or given* allows.
- **Two orders for two kinds** (plan §1) is right: a take chooses a seed and a set replaces a value, so there is no
  cross-kind rule to write. Take seeds as `Derive(Derive(S, TakeDomain), Key(entry, n))` with `S` the stream's own seed
  (`r5-form.md:165`) keep every stream separate.
- **The sizes add up.** Plan's table gives 87.5-117.5 (stated 88-118), and 0+1a+1b+2a+2b+RF gives 36.5-48.5 (stated
  37-49).

---

## Majors

### M1. Composite entries ("All drums") are moves, which re-introduce the offset semantics r6 rejected, and add a third combination rule

**Evidence.**
- Plan §7: "Only composite entries are moves." That is all `plan.md` says about them.
- `r6-choices.md:140-145` rejects r5's `Shift` verb because an offset "on top of whatever came before" meant "a
  different value in every genre", and makes a Values set exact instead. `r6-choices.md:309-311` then defines a
  composite as exactly that: "how far it moves its targets from what they otherwise play, in their own units".
- It needs its own precedence beside the set order (`r6-choices.md:319-323`): an own set at one address beats a move;
  a move *adds to* a broader own set; an own set at the same or a narrower address replaces it. `plan.md` §1's set
  order ("one appearance beats every appearance, and the narrower address beats the broader") does not contain this,
  and the annex defers it ("How a composite and a member set by itself combine is the registry's",
  `interaction.md:217-218`).
- Units and the edges are unspecified: what a move of +1 step does to a target already at 1.0, or to a one-sided
  setting (`Max(0, …)`, `Min(0, …)`, `r6-choices.md:187-190`), and whether the clipped part is reported as overridden.
  Without that, "used as given" has nothing to assert for a composite.
- `CLAUDE.md` *Lean, don't decide*: a value is leaned "around its middle by its skew" through `Tilt`; a composite is an
  added amount, then clamped, by hand. And *Generalization*: "one mechanism over a case each". The composite is the one
  case in the registry that is neither a set nor a lean.

**Fix (simpler).** Drop composites from the engine. "All drums: Speed" is a page control that writes one exact set per
drum role: each role's inherited value (already on the edit record from RF, plan "The edit record") plus the slider's
step, clamped on the page and shown on the role's own row. Removing the slider's edit removes the four sets. Then there
is no `Move` domain, no `Targets`, no composite precedence and no composite test, and every row's state is its own
set. If the engine composite is kept, `plan.md` must state its unit, its clamp, how a clamped move is reported, and the
composite precedence, and call it a lean through `Tilt`, not an offset.

### M2. A section's energy (and key, tempo) is "an offset from the song's" in the plan, but a move from the drawn value in the annex

**Evidence.**
- Plan §1: "A section's key, tempo and energy are offsets from the song's." Read with "Values are exact", that is a set
  of the section's offset, which replaces what the section drew.
- `interaction.md:31` and F4 (`:398-400`): "+0 → 6 here (the song chose 6)", then "+1 → 7". The unset row reads +0,
  so the +1 is measured from the *drawn* section energy, not from the song's. That is a move.
- Section energy is four layers: recurrence, arc, the own step (`C/SectionEnergy.cs:100-112`), plus the appearance
  step by place (`r6-form.md:33-37`). Neither document says which of them a set replaces.
- The difference is not cosmetic. Under a take of the section, or a form edit (the arc reads the base, the step the
  order), a set offset stays put and a move follows the new draw. *Drawn or given* ("a value supplied in its place is
  used as given") and plan §1's "a set replaces one value after the draw, whichever seed drew it" both require the
  set.

**Fix.** State in plan §1 and §7 (energy is the hand entry): a section energy set is the section's offset from the
song's energy, replacing recurrence, arc and own step; the appearance's place step still adds, as a place rule. The
annex row reads "Energy 7 here (+1 on the song's) · set by you (the song chose 6)", and F4 starts from "+1 → 6 (the
song chose 6)" where the drawn offset is +1. The same sentence fixes key and tempo.

### M3. Nothing keeps future code variant-aware or base/order-correct; the upkeep line and plan §6 omit it

**Evidence.**
- Plan §6 lists what becomes per variant: `_harmonies`, the 23 stage points, the hand-offs, `FirstPlays`, the energy
  read. It does not list the stages' 48-49 `SectionOf(id)` reads in 18 files (`grep -rn "SectionOf(" C/`: 49;
  `r5-appearance.md:29, 84, 356` plans them as `SectionAt(index)`). A builder following `plan.md` leaves them reading
  the base section, so a this-chorus rhythm or feel set (RF's state, made per variant in 2f) is not seen by, for
  example, `Figures` (10 reads) or `StopTime` (3).
- After 2f, a new device written in today's style keys by section id (`SectionOf`, `Stream(X, id)`, a dictionary by
  id). It then ignores one-appearance edits silently: no Not applied, no Overridden, no failing test unless a
  this-one edit of that device's concern happens to be in the 64 edited songs.
- The same holds for `Draw`: after 2a, a new per-section draw that reads `SectionIds` reads the order, which breaks
  the shape rule. Only the edited songs catch it, and those run on alternate days (plan "Edited songs").
- The upkeep line (plan "Keeping it complete") names concerns, `SetAt`, `SectionKey` and the edited count. It says
  nothing about variants or base/order, though both are the same kind of standing obligation. `CLAUDE.md` *Rules and
  calibrations* prefers a rule that fails on wrong code.

**Fix.** Make it structural, as `SectionKey` is for keys:
- in 2f, take `SectionOf` off `SongDecisions`' public face, so a stage can reach a section only through a span:
  `SectionAt(index)` and `VariantAt(index)`;
- in 2a, expose `Base` and `Order` on `SongDecisions` under those names, with no `SectionIds` left to read ambiguously;
- add plan §6's missing line ("the stages' `SectionOf` reads become `SectionAt`, about 49 in 18 files") and one clause
  to the upkeep line: "a stage reads a section by its appearance; a section's draw reads the base, a place rule the
  order".

---

## Minors

**m1. The throwing readers fail in production, not only in tests, and a type would do it statically.**
Plan §7: "The genre readers throw when a settable option is read outside its deciding call." `r6-choices.md:352-354`
admits it throws "the first time any song reaches it", which for a rare device in one genre may be a user's request
on the live site, not the day's corpus. It also needs a token overload threaded through every landing and the five
song-level reads (`SongTracks.cs:266`, `DrumRoles.cs:167, 250`, `SongDecisions.cs:237`, `GenreRhythm.cs:92`). *Fix:*
since `SetAt` becomes a required argument anyway, carry it in the choice's type (a `GenreChoice` of song scope versus
of a narrower scope), and give `Genre.Pool`/`Chance`/`Shift` only the song-scope overloads. Misuse is then a compile
error, the token disappears, and nothing throws at run time.

**m2. `SetAt` is a silent default between RF and 3c.** `r6-choices.md:398`: "`SetAt` only on the slice's choices for
now … The other choices get it in 'Every choice', where the field becomes required." Plan §7 states "Every genre choice
declares `SetAt`" with no phasing, and 3a adds entries over `keyChanges.sections`, `sectionKey`, `texture`,
`feelChances` before 3c. *No silent defaults*: "a missing argument or entry fails". *Fix:* make the argument required
in RF, with an explicit value such as `SetAt.Unaudited` written on every choice not yet audited (mechanical); the
static test rejects `Unaudited` on any option an entry names; 3c's audit replaces the rest.

**m3. The deferred list's reasons are wrong for two items, and 3c is sized with them in.** Plan §7: drum roles,
level, articulation and tremolo per section are deferred because "each needs a per-play lookup of a value drawn per
song". By `r6-choices.md:285-292`, drum roles are deferred for their inverted vocabulary and level is a cheap Layer;
only articulation and tremolo are per play. And `r6-choices.md:420` sizes "Every choice" (12-16) *with* the Play
landing, level and drum roles, which plan "Left out" calls deferred. *Fix:* either keep them in 3c and delete them
from "Left out", or take about 2-3 steps off 3c (and the total). Give each its own reason.

**m4. "The draw is still made, so no other draw moves" is overstated.** Plan §1. A set changes the drawn value, and
later draws on the same stream that depend on it (a figure's own details after `context.Pick` at `C/Figures.cs:381`, a
key step after the key gate) change in number. What holds is *Streams*' guarantee: no other stream moves. The tests
that lean on the stronger claim (the shape: "a section edit leaves … the other sections' bars") still pass, because
sections have their own streams. *Fix:* "no other stream moves; later draws on the same stream may".

**m5. Phase 0's three reasons are not equally `CLAUDE.md`'s, and the plan drops r6's ordering condition.** Plan §3
says all three "break `CLAUDE.md`'s own rules". `r6-form.md:256-258` calls (a) "the weakest … ids are a stable identity
within one form", and `:278` says it "pays only if D3 and F5 step 4 are rewritten". Also
`r6-form.md:287-288` ("lands after P1's open failures are traced, or with their seeds re-checked at the pre-phase-0
commit") is missing from the plan, though the 7 open older failures are on seeds whose songs phase 0 redraws. *Fix:* say
(a) is for the editor (takes surviving a re-laid form) at no extra corpus cost; copy the P1 re-check into §3's "In the
commit".

**m6. Form kept and Let the form change are built in 2a, where nothing needs them; and could be simpler.** Form kept is
`Base` and `Pass` without `Order`, needed only beside a non-form edit (2b on). In 2a, a form edit already gives the
base, and "Let the form change" equals "Restore the song's form" for a song with no other edits. *Fix:* move form kept,
the pinned offer and Let the form change / Keep the form to 2b. Consider also adding form kept at the first edit of
*every* song, not only one with a length target: genre, facet and experimental changes re-lay the form "in any song"
(plan §4), so the target-only rule leaves that re-lay path open on songs without a target. Then the only re-lay is the
user's explicit Let the form change, and "Not applied: the form has no bridge now" arises only there.

**m7. Which variant the hook intro and the loops quote, for the stages.** Plan §6: "What is made from notes quotes the
appearance". `CLAUDE.md` *A decision reads what it is about*: a part made from another "is treated by every stage as
its source is". The plan does not say that `VariantAt` of the intro's span is its quoted chorus's variant, so stages
keyed per variant would treat the intro as the base chorus while it plays the variant's notes. Separately, when every
appearance of the first section is a variant, loops quote a base first section that no appearance plays
(`r6-form.md:211`), which is not "what it quotes" as heard. *Fix:* one line each in §6: the intro's variant is its
source appearance's; a loop of an unheard base is shown as reach ("loops the chorus as the song drew it").

**m8. "Keep the chords too" changes kind in 3b.** Plan §1: it "keeps the chord draws, and from 3b it sets the chords
heard". A take 0 becoming a set is a meaning change of a stored edit, and the set's value ("the chords heard") is a
reference, not the exact `DecisionValue` plan §1 requires on the wire. *Fix:* from 3b, Keep the chords too writes an
ordinary chord set whose values the page copies from the pinned unedited answer; it is badged `●`, not `=`, and old
links keep their take 0 meaning.

**m9. A device set below the song under a song-level gate is unspecified.** `CLAUDE.md` *Conventionality*: "Where the
song decides a thing and its parts or notes then take it, such as an effect". 3c's "Effects and tricks" (plan §7,
annex §10: "Turn an effect off in the chorus") sets the part's share. Setting it *on* in a section of a song whose
gate drew off is neither defined nor listed as Overridden. *Fix:* a rule in §7: a narrower set of a gated device opens
the gate at its address only (the gate's draw unchanged), or is reported "overridden: the song plays no ‹effect›".
Either is data on the entry; pick one.

**m10. Edited songs: rules "as data" and alternate days weaken *Rules and calibrations*.** Plan "Edited songs":
"Which musical rules hold on a given form is data on each rule … After that they run on alternate days." `CLAUDE.md`:
"A test asserts a rule, what must hold of every song". An edited song is a song. *Fix:* limit the exemption data to
rules about the form itself (a rule about what the user may drop or repeat), list them, and require every note-level
rule (scale, range, coverage via landings) to hold on edited songs, every day, on a smaller sample if cost demands.

---

## Nitpicks

- **n1.** Plan §1's take seed names `S` without defining it; say "`S`, the stream's own seed" (`r5-form.md:165`).
- **n2.** "Entry" means a registry entry in §7 and the take's key in §1 ("`Key(entry, n)`", "The entry key folds the
  address"). Call the latter the take's target key.
- **n3.** Plan §1's take order ("bar pattern, then section, then a part across the song") omits part-in-section, which
  `r6-choices.md:315-317` lists; the "more fields" tie-break recovers it, but list it.
- **n4.** Plan §6's "Section-wide only" omits breakdown, coverage and the plays lean, which `r6-form.md:237` lists.
- **n5.** "Takes apply through one carrier … and three inline points" (plan §2) is one carrier plus three cases; name
  them as exceptions or fold them into the carrier.
- **n6.** `CLAUDE.md` *Commits*: "one summary line, no body". `r6-form.md:280-281` asks phase 0's message for "the
  reasons above, and the count per part"; keep it to one line ("Sections keyed by role, energy steps by section,
  places by appearance; 256 of 256 songs changed (…of 463 others)").
- **n7.** Phase P: the analytics item says what is counted but no decision it feeds. Under *Measure*, name the
  question (for example, which phases' controls are used) or drop the item.

## Could be cut, and what it saves

| Cut | Saves | Finding |
|---|---|---|
| Engine composites (page writes four sets) | the `Move` domain, `Targets`, composite precedence and its test, part of RF step 3 (about 0.5 step) | M1 |
| Token readers, for a typed scope | the token and its threading; no run-time throw | m1 |
| Form kept and Let the form change out of 2a | about 0.5-1 step of 2a, moved to 2b | m6 |
| Deferred items out of 3c's size | about 2-3 steps of the total | m3 |

Nothing else found overbuilt for the stated scope: the owner asked for every decision top to bottom (answer 5), every
appearance or one (answer 6) and a public audience (answer 2), and the registry, variants and phase P follow from
those. The smallest editor (37-49) contains only what its four user-facing promises need, with phase 0's (c) required by
2a and (a)/(b) at no extra corpus cost.
