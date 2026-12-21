# daw.md review log

## Round 1 (v1 → v2)

Critical (C), user walk (U), conventions (K), feasibility (F).

- F1/C1/U1 [blocker] scroll row sticky inside the scroller cannot pin, wrong width → fixed: sibling after the scroller, sticky bottom, synced with guard.
- U1/F10/C8 ruler sticky inside the scroller scrolls away → fixed: ruler a sibling before it, sticky top, content shifted by scrollLeft.
- F2 [blocker] lane = view key, values only where decided → fixed: lane per key, sources named, hatched where undefined, intro/ending blank.
- C2 [major] overview as the scroll bar → rejected: the owner points at the bar under the tracks; the overview is out of sight when scrolled down. Logged under Alternatives.
- C3 [major] "state timelines" decided silently → fixed: interpretation stated; question to the owner.
- C4 [major] lane only a locator → fixed: popover on the segment with the same row builder.
- C5 [major] every-only entries at This → fixed: at Every, This not offered.
- C6/U9/K5/F9 [minor] Home/End clash → fixed: on the ruler only.
- C7/U4/K14/F5 [major] Stop to cursor contradicts, scope → fixed: dropped; the playhead is the cursor; Stop unchanged.
- C9 [minor] Lanes button in the corner → fixed: in the ruler's head cell.
- C10 [minor] cell ⚄ still chooses a track → regraded nit / asked: selecting a cell is how every cell edit is chosen; question to the owner.
- C11/K1 [major] ticking writes a set at the drawn value → fixed: ticking enables only; the first change writes.
- C12/F8 [major] steps underestimated → fixed: C split into C1-C3, D into D1-D2, test churn named.
- C13/U14 [nit] words too long in segments → fixed: cut with …, title and name.
- U2 [major] Space after a ruler click → fixed: ruler focusable slider with playingKey.
- U3 [major] drag seeks each move → fixed: seek on release.
- U5 [major] unchanged run hides appearances → fixed: ticks at edges; the walk adds the bass lane via the row's ▾.
- U6/K7 [major] empty lane space has none → fixed: only the ruler seeks.
- U7/F6/K5 [major] Delete drops sections → fixed: own selection kind, focusable segments, Delete removes override or says Not overridden.
- U8 [major] part lanes in the grid's arrows → fixed: outside role=grid, one Tab stop each.
- U10 [minor] what a part lane selects → fixed: the popover holds the row; selection kind value.
- U11/F7 [minor] slider remakes every pixel → fixed: commit on change.
- U12/K2/F12 [minor/major] checked dimmed box → fixed: unticked with "every chorus: value" on the second line.
- U13/K8 [minor] sources of feel etc. → fixed.
- U15 [minor] reach for a block selection → fixed in the walk (Every).
- U16 [nit] Fit on resize → fixed.
- U17 [nit] Space pauses → fixed: said unchanged.
- K3 [major] one-line row loses states/notes → fixed: second line's list, popover for explanations.
- K4 [major] words beyond replaced sections; Original merges Kept original → fixed: replaced sections named; Original, kept stays.
- K6 [major] corner values → fixed: own subsection.
- K9 [minor] slider snaps drawn off-step → fixed: output true value until a move.
- K10 [minor] tests not listed → fixed: per step.
- K11 [minor] lanes storage key/format → fixed: rmg.map.lanes, unknown dropped, malformed replaced and logged.
- K12 [minor] a11y description lost → fixed: hidden state description, (?) and ! names.
- K13 [nit] genre marks stay on options → fixed.
- F3 [major] Energy lane ≠ section.energy → fixed: Energy lane kept; section.energy a lane of its own.
- F4 [major] removing ▾ drops concern takes → fixed: said explicitly, tests named.
- F11 [minor] seekTo exists in the seek bar handler → fixed: extracted.
- F13 [minor] per-part is two mechanisms → fixed.
- F14 [minor] checkbox name → fixed: "Override ‹label›", app.js's keeps its own.
- F15-17 [nit] → fixed (switch is a select of two; part named in flat list; wheel scrolls page).

Round 1: blockers 2, majors ~18, minors ~14, nits ~6.

## Round 2 (v2 → v3)

- C1/K3/K13/F2 [major] Override tick writes nothing: departs from Parts and Settings, a ticked non-override looks like one, rebuilds lose it → fixed by reversing R1-K1: ticking overrides with the value shown (as the owner's named model), varies said before ticking, an off-step value at its nearest step said. New argument: the owner named the model, and the page-only state is lost on every rebuild (map.js:696, show()).
- C2 [major] Delete on a drawn change does nothing → fixed: overrides to the previous appearance's value.
- C3/U8 [major] default none → fixed: every key that changes shown until the list is changed.
- C4/U2/F1 [major] two editing surfaces, popover cannot survive a commit → fixed by reversing R1-C4: the segment selects the cell/block and brings the row to the top of the docked inspector; no popover.
- C5 [major] concern takes removed unasked → fixed: concern lines always at a section head; question kept.
- C6 [minor] form-held instruments → fixed: walk names a drawn switch; held programs played otherwise show ! as any rule.
- C7/K2 [minor/major] row head ▾ duplicate, unreachable → fixed: dropped; one Lanes ▾.
- C8 [minor] Play from here a second start → rejected: an explicit command, as a DAW's play selection; said in §1.
- C9/U9 [minor] 320 px too narrow, long selects → fixed: default 360, two lines below 360, selects cut with title.
- C10 [nit] wheel/resize tests → added to B.
- K1/U3/F7 [major] Tab order, part lanes inside role=grid → fixed: §8 Tab order written; part lanes are grid rows, section lanes listboxes.
- K4 [major] unticked disabled control hides state → fixed: the box's aria-describedby.
- K5 [major] focus/popover after commit → moot (no popover); focus by key after a remake stated.
- K6 [major] words disagree → fixed: Override everywhere, list of places, Changes target first.
- K7 [major] replaced sections incomplete → fixed: list extended, ROADMAP note.
- K8 [minor] ! new mark → fixed: in §3's legend (rows and lanes).
- K9 [minor] Backspace, lane keys → fixed: key table.
- K10 [minor] notes moved to popover → fixed: varies, plays differently, not one of Rock's on the second line.
- K11 [minor] every-only in lane popover → fixed: the inspector's existing behaviour.
- K12 [minor] tests missing → fixed: per step.
- K14 [minor] second live region → fixed: aria-live dropped.
- K15 [nit] Original vs Original, kept → fixed: no take says nothing.
- K16 [nit] corner box reach → fixed: popover line.
- U1/F4 [major→minor] Loop claim false → fixed: Loop left as a seek leaves it. Regraded minor: one wrong sentence.
- U4 [minor] popover while playing → moot.
- U5/F5 [minor] drag overwritten by tick → fixed: scrubbing flag.
- U6 [minor] ruler playhead mark, arrows mid-bar → fixed.
- U7 [minor] Delete at Every reach → fixed: message names reach.
- U10 [nit] Key is a section's → fixed.
- U11 [nit] zoom anchor → not applied (not asked).
- F3 [major] C2 size → fixed: C2a/b/c.
- F6 [minor] overlay scrollbars, headless → fixed: styled bar, fixed height, tests drive scrollLeft.
- F8 [minor] plays key → fixed: section.plays.<part> via values, plays only for hatching.
- F9 [minor] no page code claim → fixed: scoped; valueText named.
- F10 [minor] TakeTest cases undercounted → fixed: listed with reseeding.
- F11 [nit] phones, gap, ruler overflow/z-index → fixed.

Round 2: blockers 0, majors 15, minors ~17, nits 5.

## Round 3 (v3 → v4)

- U1 [major] disabled control cannot tick itself; Facts misdescribe Parts → fixed: enabled while unticked, a change ticks and overrides (Parts' select); Facts name both.
- U2 [major] stored list freezes lanes across songs → fixed: {shown, hidden} deltas over a per-song default.
- U3/C3/F3 [major] default floods (dozens of keys) → fixed: default = keys whose drawn value changes rarely (share measured in D1's report test) plus overridden keys; chords' keys excluded; lane height 20 px.
- F2 [major] default recomputed on used values makes lanes vanish → fixed: drawn values decide; overridden keys always shown.
- U4 [minor] Delete cycles → fixed: Shift+Delete removes a drawn change; Delete only removes overrides.
- U5/K-m7 [minor] three lines below 360 → fixed: min width 320, control column shrinks, never wraps.
- U6/F6 [minor] "to the top" ambiguous, rows cannot reorder → fixed: reveal by selectSet, scroll, highlight, own order.
- U7 [minor] ruler without sections → fixed: dividers and names.
- U8/K-m5 [nit/minor] scroll bar Tab stop → fixed: tabindex -1, aria-hidden, out of Tab order.
- U9 [nit] Lanes ▾ size → fixed: ruler 24 px.
- C1 [major] Stop throws the cursor away (new argument: the plan cites Ableton, which remembers) → fixed, reversing R1: Stop in the editor returns to the cursor, then 0; asked whether the song panel too.
- C2 [major] "anywhere" narrowed → fixed: while not playing, an object click also places the cursor at its bar.
- C4 [major] complexity → partly: ● dropped from rows; Delete simplified; C2 kept as three commits (F asked the split in R2).
- C5 [minor] concern lines always shown add lines → fixed: concerns in the block's ⋯ menu, lines only once a take exists. F7 moot.
- C6 [minor] spacing lost when stuck → fixed: own padding and border.
- C7/F5 [minor] Delete around undefined/! → fixed: nearest earlier defined, refusals with reasons.
- C8 [nit] second scroller trade → fixed: in Alternatives.
- K-M1 [major] Tab vs Enter disagree → fixed: Enter to the row, Escape back.
- K-M2 [major] focus vs select → fixed: focus selects.
- K-M3 [major] lane selects at This vs switch default → fixed: in the replace list.
- K-M4 [major] inspector below 1280 → fixed: Enter scrolls to it, Escape returns.
- K-M5 [major] hatching means remaking → fixed: dotted baseline.
- K-m1 [minor] Energy/Chords not stops → fixed.
- K-m2 [minor] lanes many stops → fixed: one region, one stop.
- K-m3 [minor] row Delete → fixed: unticks.
- K-m4 [minor] focus keys → fixed.
- K-m6 [minor] message patterns → fixed: one pattern.
- K-m8 [minor] missing tests → fixed per step.
- K-m9 [minor] lane keys → fixed: table, take keys' message.
- K-n1 [nit] ROADMAP:572 → fixed. K-n2 [nit] → asked.
- F1 [major] part lanes as grid rows break index addressing → fixed by moving all lanes to one region under the grid (DAW controller-lane convention), the grid untouched.
- F4 [major] shown value not always a valid set (tempo ratio, degrees) → fixed: per-kind rule; degrees not lanes.
- F8 [nit] Shift+Space on ruler → stated (plays the selection, as elsewhere).
- F9 [nit] C2a churn → listed.

Round 3: blockers 0, majors 13, minors ~16, nits ~5.

## Round 4 (v4 → v5)

- C1 [major] object click placing the cursor breaks pause-edit-resume → fixed by reversing R3-C2: only the ruler and starts from a place set it; asked. (Re-raised twice from opposite sides: put to the owner.)
- C2/U [major→minor] Same-as-before had no mouse path → fixed: button on the highlighted row's second line. Regraded minor: a key existed.
- C3/K-n/U [minor] walk depends on the share; instrument alternations hidden → fixed: default is the N rarest-changing keys (at least once), N a calibration; walk states its assumption.
- C4/K2 [minor] "rarely" includes never → fixed: at least once.
- C5/K5/U [minor] cursor place two ways → moot (object clicks do not place).
- C6/U [minor] ruler keys while playing → fixed: seek and play on.
- C7 [nit] scroll track inset alternative → added to Alternatives.
- C8 [nit] scope → not applied (settled R3-C4).
- K1/U [minor/nit] cursor invisible → fixed: cursor mark on the ruler.
- K3/F5 [minor] chosen keys have no drawn → fixed: what plays.
- K4/F10 [minor] D1 report reimplements the rule in C# → fixed: an explicit Rmg.Tests.Page report over the page's own function, plus a guard with a wide bound.
- K6/U [minor] "press ↑" leads nowhere → fixed: ↑/↓ cross between the grid and the region.
- K7 [minor] "Remove the change" breaks Remove's meaning; new names not in §2 → fixed: "Same as before"; §2's names table in the replace list.
- K8 [minor] message pattern → fixed.
- K9 [minor] the control loses its description → fixed: both box and control.
- K10 [minor] slider role covers the button → fixed: the track cell only.
- K11 [minor] segment names, §7 ≥1280 row, ROADMAP row → fixed.
- K12 [nit] ruler U/L, label ●, … → partly: ruler L, U; rest left.
- U-M [major] cursor in seconds → fixed: a place (appearance, bar, beat), reset on another song or a gone appearance.
- U [minor] Stop flips → fixed: Stop at the cursor sets it to 0.
- U [minor] aria-valuenow chatter → fixed: updated by the user's moves only.
- U [minor] Shift+Delete on drawn vs used → fixed: compares what the lane shows; own override removed.
- U [minor] Shift+Backspace → fixed.
- U [nit] label cut, region placement, playhead → fixed.
- F1 [major] concerns in ⋯ menu unreachable by keyboard; Enter on a block targets nothing → fixed: Enter/ContextMenu/Shift+F10 open the ⋯ menu on desktop; entries at the block's address.
- F2 [major] starts from a place do not set the cursor → fixed: the map's playFrom sets it.
- F3 [minor] lane This written to atThis → fixed: transient.
- F4 [minor] selectSet moves focus, needs a set → fixed: revealRow.
- F6 [minor] region placement → fixed: last lane in .map-lanes.
- F7 [minor] bracket synthetic click → moot.
- F8 [nit] tempo option mapping → fixed. F9 [nit] z-index → fixed. F11 [nit] overview not a stop → fixed. F12 [nit] stopTo → fixed.

Round 4: blockers 0, majors 4, minors ~20, nits ~8.

## Round 5 (v5 → v6), the cap

- C1 [major] tick pins `used`, so a rule acting on a set acts twice; Same as before the same → fixed: the value shown is the reaching set or the drawn value (as map.js:2561 today); "played otherwise" on the second line; Same as before writes the earlier appearance's set or drawn value.
- F1 [major] cursor and playhead resolved differently across a remake; the map cannot tell undo from a settings remake → fixed: one resolution (placeAcross, the share for settings), app.js tells the map, swaps the playhead to the cursor when it was there.
- U1 [minor] song end → fixed: returns to the cursor.
- U2 [minor] beat snap → moot (time into the appearance); "beat" dropped from the value text, 0.25 s threshold.
- U3/C3 [minor] changes across gaps → fixed: counted between consecutive appearances with a value.
- C2/F2 [minor] tail key → fixed: placeAcross's keys.
- F3 [minor] sayEdit's Hear it → fixed.
- F4 [minor] "a song needs one section" lost → fixed: disabled Drop's reason, Delete's message.
- F5 [minor] D1 cannot import map.js → fixed: lanes.js import-free; songs from the API.
- K1 [minor] replace list incomplete → fixed.
- K2 [minor] tests missing → fixed.
- K3 [minor] separator ARIA → fixed. K4 [minor] slider valuetext → fixed.
- K5 [minor] guard bounds the definition → fixed: calibration on the share of songs whose default shows a changing instrument; a rule test apart.
- Nits applied: U4 (as drawn), U5 (inspector scrollTop), U6/C5 (rAF, looked at once), U7 (walk Tab), C4 (instrument baseline in the report), C6 (Beyond the owner's words), K6 (Esc, I, L/U as in the grid), K8 (rowheader), K9 (one phrasing), K10 (legend), K11 (message), N1 (one wrapper), N2 (contextmenu), N3 (lock screen seconds). Left: K7 (A's message, inherited).

Round 5: blockers 0, majors 2, minors 13, nits ~14. Stopped at the cap.

| Round | Blockers | Majors | Minors | Nits |
|---|---|---|---|---|
| 1 | 2 | ~18 | ~14 | ~6 |
| 2 | 0 | 15 | ~17 | 5 |
| 3 | 0 | 13 | ~16 | ~5 |
| 4 | 0 | 4 | ~20 | ~8 |
| 5 | 0 | 2 | 13 | ~14 |

## v7: the owner's answers (21 December 2026), not reviewed

- Q1, the engine's render timelines, editable → §5 playing lanes, `LaneKinds` registry, points as adjustments, steps
  E1–E4; every state kind listed in `daw-states.md` (146: 115 render, 31 generation).
- Q2 yes → unchanged.
- Q3, Stop to the cursor in the song panel too → the cursor moved to app.js; `stopTo` dropped; the page's one Stop does it.
- Q4, a click places the cursor → §1, reversing R4's decision; keys still only select.
- Q5, Override in Parts and Settings → §3 Words, step C1.
- The owner's report of the song panel's missing gap → step 0 (cause: `#ratings-note` between the two rows breaks
  `.song-panel .row + .row`).
- Generation kinds as lanes, yes → stepwiseness and note dynamics as settable amounts per appearance (read per bar pattern, so no points), step E5.
- Q1 elaborated; the owner chose adjustments (the engine's layer model) → decided in §5, the question closed.

## Round 6 (v7 → v8): user, feasibility, conventions, critic

- R6-crit-1 / R6-feas-1 [blocker] part effect kinds overwritten per note after "Notes" (Expression, Articulation, Timing) → fixed: a third landing "Note points" after Expression, notes lanes served from the realized notes; on/off, delay and encoded kinds classed shown.
- R6-crit-2 / R6-feas-2 [blocker→major] velocity "+12 MIDI steps" false (tanh sum) → fixed: the sum as unit, bounded ±1, words give the MIDI velocity, lane drawn on 1–127 with the stems. Regraded: the mechanism works, only its unit and test were wrong.
- R6-user-1 / R6-crit-3 / R6-conv-8 [blocker] the return point leaks on a form edit → fixed: points scoped to their appearance; each appearance starts unadjusted; ticking is one point at its start.
- R6-crit-4 / R6-conv-17 [major] two lanes for Tempo, Key, loudness → fixed: one lane, its value entry (`section.tempo`, `section.key`, `levels`) the appearance's row, points finer.
- R6-crit-5 [major] ~35 lanes mostly meaningless → partly fixed: flags, delays, chances' encodings reclassed shown; ~25 lanes. Rejected the cut to five: the owner asked for all, editable; E1 checks the list.
- R6-crit-6 [major] E1 before C/D → fixed: E1 runs second, after 0. Rejected splitting the plan.
- R6-crit-7 / R6-conv-3 / R6-feas-12 [major] hook intro: points stop its quote, intro points lost → fixed: reported; part points at a hook intro not applied; the hook plays its chorus's points.
- R6-crit-8 [minor] change counts meaningless for playing lanes → fixed: ranges; default only lanes with points (also R6-conv-12's hardcoded Tempo default).
- R6-crit-9 / R6-conv-6 / R6-feas-10 [major] E5 dynamics added vs multiplicative, Amount vs Setting, "that part only" → fixed: two Settings with part options, dynamics a factor, stepwiseness clamped, what is made from the line changes, 2f's variant test.
- R6-crit-10 [minor] crescendo across a join → fixed: stated.
- R6-crit-11 / R6-feas-4 [minor] riser, drum solos, stop time claims → fixed in §5 and Facts.
- R6-user-2 / R6-conv-9 [major] glide start undefined → fixed: from the previous point in the appearance or its start.
- R6-user-3 [major] point selection, press placing the cursor, Delete → fixed.
- R6-user-4 / R6-conv-19 [major] inspector lane row undefined → fixed: the Playing block, value entry row or point-at-start box, untick removes all, change ticks, no Every reach.
- R6-user-5 [major] scale of flat lanes → fixed: widened by the adjustment's range, held while points exist.
- R6-user-6 [major] ending and tail repeats have no cell or place → fixed: cells and `LanePlace` for intro, ending, tail by tag.
- R6-user-7 / R6-conv-20 [minor] Tempo shown by default in the walk → fixed (walk rewritten).
- R6-user-8 [minor] swing refusal → fixed: no handles, reason in the head's title; Check fails a point on it.
- R6-user-9 [minor] 150-lane checklist → fixed: grouped by owner, filter.
- R6-user-10 [minor] ruler keys from cursor or playhead → fixed.
- R6-user-11 [minor] which clicks place → fixed: listed.
- R6-user-12 [minor] point place by keyboard, Add outside appearance → fixed: place stepper, disabled with reason.
- R6-user-13, 14, 15 [nit] → 14 and 15 applied; 13 kept as is (the 16th on Shift is a finer grid, said).
- R6-conv-1 / R6-feas-7 [major] multi-kind lanes and swing ×0 → fixed: one kind per lane, others shown beside it; LaneKindsTest checks the aggregate.
- R6-conv-2 [major] on/off lanes → fixed: shown.
- R6-conv-4 [major] editKind, isEdited, EditKinds, §6, LinkLengthTest → fixed (E3b, What it replaces).
- R6-conv-5 [major] edited corpus ignored → fixed: DrawPoint, DrawSet, counts.
- R6-conv-7 [major] ROADMAP "No new devices" contradicted → fixed in What it replaces.
- R6-conv-10 / R6-feas-5 [minor] landing inside Key changes → fixed: a stage "Song points" after it; key points not prepared, said.
- R6-conv-11 / R6-feas-8 [minor] GetSwing's other readers, span origins → fixed in E5.
- R6-conv-13 [minor] lane words served → fixed.
- R6-conv-14 [minor] stepwiseness hand list → fixed: derived.
- R6-conv-15, 16 [minor] E4 calibration shape and page test → fixed.
- R6-conv-18 [minor] region named "Value lanes", order, Shift+Delete → fixed.
- R6-conv-21 [minor] interaction.md parts replaced → fixed.
- R6-conv-22, 23, 24 [nit] → applied (E renumbered in order: E4 stepwiseness/dynamics, E5 swing).
- R6-feas-3 [major] doublings take the wrong part's points → fixed: Doubled notes take the source's.
- R6-feas-6 [minor] daw-states missing ScaleStep, Alteration; Echo description → fixed.
- R6-feas-9 [minor] ritardando comparison → fixed: removed.
- R6-feas-11 [minor] cellValues placement → fixed in E4.
- R6-feas-13 [minor] step sizes → fixed: A split into A1/A2, E3a into E3a1/E3a2.
- R6-feas-14 [nit] line refs drifted → left; refreshed at implementation.

| Round | Blockers | Majors | Minors | Nits |
|---|---|---|---|---|
| 6 | 4 (3 after merging duplicates; 1 regraded) | ~19 | ~27 | ~8 |

## Round 7 (v8 → v9)

- R7-crit-1 / R7-feas-2 [blocker] a Vibrato point crashes the render (ExpressionRender.cs:177), Filter/Chorus coupled, drum sends song-wide → fixed: "where it plays" on the entry (only notes where the kind is off its default, or every note), drums out of Reverb/Chorus, the span rule test over 64 songs for every lane.
- R7-crit-2 [major] line kinds and VoiceLeading leak past the appearance → fixed: shown.
- R7-crit-3 / R7-conv-M2 / R7-feas-4 [major] doubled notes get the doubling part's points under a timeline layer → fixed: velocity lands on the realized notes at "Points", doubled notes by their source; the Part landing removed (two landings).
- R7-crit-4 [major] points as a new record → fixed: points are sets with Beat, Glide, Span; Every reach for free; no new edit kind.
- R7-crit-5 / R7-user-M2 [major] value entry merged into the Playing block: three units, a copied row → fixed: the block is the same for every lane; the value entry is a link revealing its row.
- R7-user-M1 / R7-conv-M1 [major] value entries also value lanes → fixed: excluded from value lanes from E2; step 3 adjusted.
- R7-user-M3 / R7-feas-9 [major→minor] intro, ending, tail cells → fixed: tail repeats are Appearances (Takes.cs:66-71); Span for intro and ending; their cells select the bracket's nearest block.
- R7-user-M4 [major] point selection model → fixed: handle press focuses the cell, selection kept by lane/part/appearance/beat, Alt+←/→, double click selects.
- R7-feas-1 [major] MixClosed rewritten by "Mix filter" → fixed: lands at "Points".
- R7-feas-3 [major] Strum signed → fixed: shown.
- R7-feas-5 [major] layers cannot clamp → fixed: the stage writes the clamped difference; Length (read at Notes, bounced) shown.
- R7-crit-6 / R7-feas-14 [minor] E2, E3b oversized → fixed: E2a/E2b, E3b1/E3b2.
- R7-crit-7 [minor] cursor carried by seconds → fixed: by bar and beat.
- R7-crit-8 / R7-feas-15 [minor] circular notes-lane test → fixed: against the MIDI controllers and notes.
- R7-crit-9 [minor] landings disagree with daw-states → fixed: one list.
- R7-crit-10 / R7-conv-m4 [minor] velocity test false on rescaled notes → fixed: asserted right after the stage.
- R7-crit-11 [nit] → applied (Appearance).
- R7-user-m1 / R7-conv-m10 [minor] walk's cursor premise → fixed (ruler click at 0:20).
- R7-user-m2 [minor] filter matching → fixed.
- R7-user-m3 [minor] slope vs steps → fixed: steps closer than a 16th drawn as a line.
- R7-user-m4 [minor] velocity per bar → fixed (median per bar).
- R7-user-m5 [minor] Delete with nothing selected → fixed: a message.
- R7-user-m6 [minor] Swing reason a title only → fixed: description and second line; walk ticks Swing.
- R7-user-m7 [minor] outro vs ending → fixed: the walk works in the outro.
- R7-user nits 1–6 → applied.
- R7-conv-m1 [minor] chances capped by hand → fixed: chances shown; stepwiseness used as given.
- R7-conv-m2 [minor] SectionValueRules, EveryEntryRecorded → fixed.
- R7-conv-m3 [minor] DrawSet widened moves draws → fixed: DrawLaneSet on its own stream.
- R7-conv-m5 [minor] risers → fixed: take the carrier note's velocity, left out of the lanes.
- R7-conv-m6 [minor] hook intro: song-timeline points, still points → fixed.
- R7-conv-m7 [minor] default for value-entry edits → fixed.
- R7-conv-m8 [minor] lane order → fixed: one order.
- R7-conv-m9 [minor] stored keys → fixed: `lane:` keys; Show all/Hide all on Values.
- R7-conv-m11 [minor] velocity mapping on the page → fixed: served mapping.
- R7-conv nits 1–7 → applied (n7: DrawPoint from E3a2 only).
- R7-feas-7 [minor] E4 layer sites, root-only bass → fixed.
- R7-feas-8 [minor] editKind's throw → moot: points are sets.
- R7-feas-10 [minor] swing spans' origin, glides by pairs → fixed.
- R7-feas-11 [minor] no aggregation type → fixed: `Aggregation` on StateKind.
- R7-feas-12 [minor] velocity line vs stems → fixed: line the bar's median.
- R7-feas-13 [minor] Length's landing → fixed: shown.
- R7-feas-16 [nit] refs → GetSwing and Spans refreshed; the rest at implementation.

| Round | Blockers | Majors | Minors | Nits |
|---|---|---|---|---|
| 7 | 1 | ~12 (after merging) | ~30 | ~15 |

## Round 8 (v9 → v10)

- R8-user-1 / R8-crit-1 / R8-conv-B / R8-feas-1 [blocker] a set's address has no beat: a second point replaces the first or the request throws → fixed: one set per (lane, part, appearance or every) of `SetKind.Points`, its option the point list (as Degrees); addresses unchanged; Span with Section nullable; lane choices resolved from LaneKinds.
- R8-user-2 / R8-feas-2 [major] own vs every precedence → fixed: an appearance's own list replaces its section's, as any set; "every chorus: n points" and "varies".
- R8-user-3 / R8-conv [major] Alt+arrows are Back/Forward (interaction.md §8) → fixed: PageUp/PageDown; Add selects its point and focuses its line.
- R8-user-4 / R8-crit-5 [major] drag mapping on the played scale → fixed: handles on the adjustment's own axis (trim automation), played line on its own scale.
- R8-user-5 [major] the Playing block bound to focus → fixed: the lane kept with the selection.
- R8-crit-2 / R8-conv / R8-feas-3 [major] Key leaks (voicing from the chord before) → fixed: Key a value lane only (`section.key`).
- R8-crit-3 [major] "shown" kinds shown nowhere → fixed: every kind that carries values is drawn, read-only where it takes no points.
- R8-crit-4 / R8-feas-5 [major] dead lanes → fixed: a part's lane served only where its kind plays; a point where it does not is not applied; parts not for (drums' expression, driven doubles' auto-pan).
- R8-crit-6 / R8-conv / R8-feas-6 [major] a beat outside its span cannot be checked → fixed: bar and beat within the appearance; past its end not applied; Check refuses only bad numbers.
- R8-conv [major] span rule false by design for clamped and gated lanes → fixed: asserts a change only where the clamped result differs and the kind plays.
- R8-feas-4 [major] controllers sent on change break the rule → fixed: compares the controllers, bend and velocity in force at each note's onset, in beats.
- R8-conv [major] doubled notes take the source's sound too → fixed: each lane follows "the line" or "the sound".
- R8-conv / R8-feas-9 [major] stepwiseness "as given" on an additive kind → fixed: the given value less the layers above, as SongSets.Of does for rhythm; per-part entries with Part set; dynamics test reworded.
- R8-user-6 [minor] velocity scale → fixed: line and stems on the notes' range; lane heights draggable.
- R8-user-7 [minor] hold by default → fixed: a point after another glides by default.
- R8-user-8 [minor] double click on a handle → fixed: removes it.
- R8-user-9 [minor] Escape in the filter → fixed.
- R8-user-10 / R8-conv [minor] song bar numbers → fixed: bar within the appearance.
- R8-user-11 [minor] which lanes listed → fixed: song lanes always, a part's where it plays.
- R8-user-12 [minor] the ritardando's shape → fixed: four steps in the last bar; the walk and E2b say so.
- R8-user-13 [minor] the box's meaning → fixed: "this appearance has its own points"; untick removes the set.
- R8-user nits 14–16 → 14, 15 applied; 16 moot (value entries excluded from D1).
- R8-crit-7 [minor] instrument at a bar → asked the owner.
- R8-crit-8 / R8-conv [minor] E2 leftovers → fixed.
- R8-crit-9 [minor] D1 builds lanes E2b removes → fixed: excluded from D1 by E1's registry.
- R8-crit-10 [minor] Silent start → fixed.
- R8-crit-11 [nit] default hides the tempo ramp → fixed: data default (a song lane moving inside an appearance).
- R8-conv [minor] song-lane points at a hook intro → fixed.
- R8-conv [minor] "drawn" in public text → fixed.
- R8-conv [minor] ROADMAP rewrites timing and phase rows → fixed: step 0 rows; pocket at E3a2, swing at E5.
- R8-conv [minor] grid columns differ → fixed: empty focusable intro/ending cells in value lanes.
- R8-conv nits (E1 report wording, two "Lanes" names, Out of bounds, link format) → applied.
- R8-feas-7 [minor] independent test infeasible for folded controllers → fixed: Reverb, Chorus, Velocity vs MIDI; the rest vs render input.
- R8-feas-8 [minor] Timing and Pocket's holds, unit → fixed.
- R8-feas-10 [minor] Swing's landing, gate, song.Swing → fixed.
- R8-feas nits 11–14 → applied (clamp steps, Whole flag, refs, the span rule's size: 16 songs per lane, explicit).

| Round | Blockers | Majors | Minors | Nits |
|---|---|---|---|---|
| 8 | 1 (four reviewers) | ~13 | ~25 | ~12 |

## Round 9 (v10 → v11)

- R9-crit-1 / R9-feas-1 [major] only 2 of ~14 `Settable[...]` sites named; SectionValuesOverridden throws on any point → fixed: `SongSets.Points` holds lane lists apart from `All`; the sites that meet them named (Check, FormEdits.AddressOf/Edit, HasOwn, not-applied).
- R9-crit-2 / R9-feas-2 / R9-feas-11 [major] nullable Section ripples through ~25 sites and collides with "the song's" → fixed: intro and ending brackets take no points in this plan (read-only cells), asked the owner; E3a1 shrinks.
- R9-crit-3 [major] effect lanes only scale what the song drew → asked the owner (switch effects on per section?); the plan says so, E1 prints each lane's share.
- R9-crit-4 / R9-conv-4 / R9-feas-3 [major] span rule explicit only, rare lanes missed → fixed: a rule test in the suite on two seeds per lane found by scanning (fails if none in 200), explicit 16-song run beside; "nothing writes after a landing" rule test; checks before the span too.
- R9-conv-2 [major] span rule's quantity wrong for Tempo/Swing/Timing → fixed: onsets in seconds for those; pitches and onsets in beats outside.
- R9-conv-3 [major] not-applied and Changes per point → fixed: per set ("1 of 3 points past…"); Changes a row per list, the message per point.
- R9-user-1 [major] which list a mouse edit writes → fixed: the list the cell plays; first edit at This copies every chorus's; hollow inherited handles.
- R9-user-2 / R9-crit-5 / R9-conv-1 [major→minor: one word] `section.key` excluded from value lanes → fixed.
- R9-user-3 [minor] rescaling → fixed: unadjusted range widened by reach; faint unadjusted line drawn.
- R9-user-4 [minor] axis for multiplicative → fixed: log, reciprocal least/most.
- R9-user-5 [minor] click doesn't move grid focus → fixed; G/Delete act only in the focused cell's lane.
- R9-user-6 / R9-conv-7 [minor] slider/tick/Enter/Add underspecified; Override column → fixed: own "Points" column, box "Own points: …", tick copies list in force, slider edits the start point, Enter to selected point, Add at adjustment in force.
- R9-user-7 [minor] Swing after E5 in a straight song → fixed: served without handles, "This song does not swing".
- R9-user-8 [minor] "+12 MIDI here" needs a formula → fixed: Velocity's unadjusted sums served.
- R9-user-9 / R9-conv-18 [minor] `section.level.bass` → fixed: `levels.bass`.
- R9-user-10 / R9-conv-14 [minor] names → fixed: "Lanes grid"; button "Lanes, 14 change", description "Choose lanes"; menu focuses its filter.
- R9-user-11 / R9-conv-13 [minor] heights format → fixed.
- R9-conv-5 [minor] MixClosed landed after Realizer → fixed: "Mix points" after "Mix filter" (a state landing, not v8's part landing).
- R9-conv-6 [minor] E5 / later lanes move edited draws → fixed: per-lane streams; E5 counts edited.
- R9-conv-8 [minor] twin's line lanes inert → fixed: read-only, "follows the riff's".
- R9-conv-9 / R9-feas-8 [minor] E4 drawn values, test target → fixed.
- R9-conv-10 [minor] untested page behaviours → fixed: added to E2b, E3a1, E3a2.
- R9-conv-11 [minor] engine tests a page default → fixed: E3a1 tests `g`, E3b1 the default.
- R9-conv-12 [minor] part lanes accepted before E3a2 → fixed: "not yet" until E3a2.
- R9-conv-15 [minor] faint drawn line → fixed: drawn.
- R9-conv-16 [minor] daw-states default → fixed.
- R9-crit-6 [minor] one predicate wrong for Reverb, Tone → fixed: served predicates per lane.
- R9-crit-7 [minor] Timing unit → fixed: conversion as data, the one exception.
- R9-crit-8 [minor] DrawPoint mostly not applied → fixed: share applied printed.
- R9-feas-4 [minor] Detune signed → fixed: read-only; 14 lanes.
- R9-feas-5 [minor] wide vibrato → fixed.
- R9-feas-6 [minor] swing gate → fixed: SwingDelay > 0.
- R9-feas-7 [minor] RegistryTest Section branch → fixed.
- R9-feas-9 [minor] served entries in the section values list; laneOf → fixed: separate `lanes` array, `laneOf`.
- R9-feas-10 [minor] absent part's reason → fixed.
- Nits applied: grammar (crit-9), StateAt (feas-13), "Tremolo depth" (feas-14), copy's place (feas-12), Ctrl fine values, Hide all with filter, first focus, ending snap noted, step 6 example, leftovers (conv-17), Tab order overview, Add's words, CanSkip, "Steps 0 and A1–D2". Left: RealizedNote stale comment (crit-10, for the implementer); §10 Owner-tries content (conv-25).

| Round | Blockers | Majors | Minors | Nits |
|---|---|---|---|---|
| 9 | 0 | 9 (after merging) | ~30 | ~20 |

## Round 10 (v11 → v12), the cap

- R10-conv-1 / R10-crit-5 / R10-feas-1 [major] hook intro is the intro bracket, yet takes points → fixed: bullets and tests removed; only the chorus-side Tempo case kept.
- R10-feas-2 [major] page `getSets()` readers meet point lists (setChangeRows throws) → fixed: a `points` array beside `sets` in the page's edit state, joined in `setsRequest`.
- R10-user-1 [major] Every unreachable by mouse → fixed: a press in the selected cell keeps the switch.
- R10-user-2 [major] scale flattens the ritardando → fixed: widened by the points the song has, padded, rescaled on commit, min 2 px step tested.
- R10-crit-1 [major] Tempo re-composes the section (BrokenPulse.cs:97, verified) → fixed: span rule leaves out the section's other appearances for Tempo and Swing, a named test shows it.
- R10-crit-2 / R10-feas-4 [major] guard and hook mark not implementable → fixed: notes compared by track, onset, pitches; added/removed notes out; hook window by place.
- R10-crit-3 / R10-feas-3 [major] Mix filter "always" switches a filter on → fixed: predicate MixClosed > 0; "most songs" corrected.
- R10-crit-4 [major] effect lanes depend on an open owner answer → fixed: read-only until answered; step E3c; E1 threshold (a tenth of parts).
- R10-conv minors: Mix filter takes points from E3a1; D1/registry → exclusion moved to E2b; CanSkip read right; names table; streams keyed by lane and part; Points precedence via `PointsAt`/`At`; E1's share → all fixed.
- R10-user minors: Velocity scale one rule; glide wording; Delete on a point line; both bar numbers; zoom keeps the cursor; click snaps as Add; points held between neighbours, duplicates refused; meter beats; selection clears the lane; drag precision → fixed.
- R10-crit minors: doubled notes left out of line predicates with a reason; risers out of the span rule; `placeAcross` carries by seconds today (order.js:236, verified) → A2 names the change.
- R10-feas minors: not-applied path on SongDraft; unadjusted base recorded by the landings; FormEdits/HasOwn described right → fixed.
- Nits applied: E5 edited count, guard wording, Swing reason, drum role, Tab order ends, take keys, Enter in the table, Add's describedby, one start slider, step 6 example, Fade by default, first take medians, a held tempo point writes no item. Left: R10-crit-9 (levels gap) answered by moving the exclusion to E2b; R10-user-18 intro in the test form (a section, "intro" role).

| Round | Blockers | Majors | Minors | Nits |
|---|---|---|---|---|
| 10 | 0 | 8 (after merging) | ~25 | ~20 |

## The owner's answers after round 10 (v12 → v13)

- Effects switched on: "yes. If a user wants to do something we usually don't then they should be able to" → E3c: `effect.<name>.<part>` switches and `effect.mixFilter`; the six effect lanes take points where on.
- Intro and ending points: "do we have those in the engine? If yes then yes" → yes (IntroKind, EndingKind) → E3d: reserved `SectionKey.Intro`/`Ending` (feasibility's R9 alternative), not a nullable section.
- Instrument at a bar: "isn't an instrument a state? If so I should be able to add a point at any time" → yes (`Instrument`, lowest layer wins, render scope; program changes per note already) → E6: choice points (set outright, holding), a `choice` class in LaneKinds, landing before "Notes".
- Not reviewed since: v13's three additions (E3c, E3d, E6) have had no review round.

## Round 11 (v13 → v14), on E3c, E3d and E6 only

- R11-feas-1 [blocker] / R11-walk-M1 / R11-crit-9 choice points written to the Instrument timeline change the register, not the program ("Instruments" plays `draft.Planned`, `ProgramOf` reads Program) → fixed: `SectionInstrument.Points` set in `InstrumentPlan`, read by `StateOf`, "Instrument choices", `ProgramAt` and `Apply`; the plan's rules hold for points; no new stage; daw-states' "Program follows Instrument" corrected.
- R11-feas-2 [major] wrong stage citation and placement → fixed with the above.
- R11-feas-3 / R11-walk-M3 / R11-crit-10 [major] voice leaders per range persist song-long → fixed: the choice span rule compares other parts whole and this part's onsets, velocities and programs, not its pitches; the key stays read-only.
- R11-walk-M2 / R11-crit-11 [major] two editing models on the Instrument lane → fixed: segments keep the value lane's mouse and keys; ticks selected and dragged; points added from the Playing block; a keys-table row.
- R11-crit-4 [major] depth-only kinds can simply start from 0 (verified: ExpressionRender reads Tremolo, Pump, AutoPan, Tone depth alone) → fixed: Tremolo depth, Pump, Auto-pan, Tone, Mix filter, Reverb, Chorus "always"; no entries for them.
- R11-crit-1 / R11-feas-8 [major] the six were lanes, not the engine's effects → fixed: one `section.effect.<part>` Switch for devices needing more than a depth (filter kinds, vibrato, echo, gate, tape detune).
- R11-crit-2 / R11-feas-7 / R11-walk-m1 [major→minor] "settings at their middle" → fixed: the part's drawn settings.
- R11-crit-3 / R11-feas-4 [major] gates undefined → fixed: suitability yields, musical gates not applied with reasons.
- R11-feas-5 [major] `effect.mixFilter` meaningless → fixed: dropped; Mix filter a lane from nothing.
- R11-feas-6 / R11-walk-M4 [major] the fade's tail has two addresses → fixed: the ending bracket is the final chord; a tail's points are its appearance's.
- R11-crit-7 [major] reserved SectionKeys a hack → fixed: a typed place on point lists only (they are kept apart from sets already).
- R11-walk-M5 / R11-crit-8 / R11-feas-11 [major→minor] Tempo at the hook intro drops the quote → fixed: Tempo, Swing and part points there not applied.
- Minors fixed: entries intro (its points are the first section's), no bracket ("the song has no count-in now"), names from interaction §1, collision with tremolo picking ("Effect" row), Effects group in `cellValues`, twin follows the riff's, variants none in a point's span, "the appearance's own" option and 1:1 refused, `Aggregation` third value, lane served off `Program`, leftovers (scope, corpus list, ROADMAP rows, read-only bracket cells, E3a1 test), steps reordered after E3b2.
- Rejected: none.

| Round | Blockers | Majors | Minors | Nits |
|---|---|---|---|---|
| 11 (additions) | 1 | ~11 (after merging) | ~15 | ~4 |

## Round 12 (v14 → v15), on E6 and the lanes from nothing only

- R12-crit-4 [major] points beside the section set are two mechanisms → fixed: `given` a (beat, program) list per appearance, `SectionInstrument` a list of stretches, the set the stretch at 1:1; nothing refused.
- R12-crit-1 / R12-feas-2 [major] readers asking at the appearance's start (Figures, OctaveUp, Bass under a driven riff, ArticulationChoices' SetAt) and two guards → fixed: each asks where it decides; named in E6; the insertion effect judged without points.
- R12-crit-2 / R12-feas-1 [major] keeping apart undefined → fixed: the pointed part plays, no other part moves (no draws), the clash reported. (Feasibility preferred refusing; rejected for the owner's "do what we usually don't".)
- R12-crit-5 [major] a form's hold beating the user's deeper layer → fixed: the point plays, reported.
- R12-crit-3 [major] span rule vs twin and copies → fixed: compared outside the span; re-voicing share in an explicit report (crit-7).
- R12-feas-3 [major] ending play and entries intro → fixed: stretches per play; the ending keeps the stretch in force at the end; the entries window plays its source's.
- R12-crit-8 [major] depth vs switch split by renderer needs → fixed: one rule (settings drawn for every part start from a point; a choice of kind is switched); Vibrato depth starts from nothing; tremolo picking relabelled.
- R12-crit-9 [major] one Switch per part can't hold several effects; echo's interplay → fixed: one entry per device and part; an echo plays the part straight, said.
- Minors fixed: "the appearance's own" restores variants (feas-6); lane served from stretches, not note programs (crit-6); drawn settings kept on PartExpression, echo lean (crit-10, feas-9); "16th tremolo of the point's depth" (crit-11, feas-8); landing after Expression justified (crit-12); Pump note and Reverb/Chorus wording (nits).
- Recommendation: stop here; the remaining risk is in implementation detail each step's own review will meet.

| Round | Blockers | Majors | Minors | Nits |
|---|---|---|---|---|
| 12 (E6, from nothing) | 0 | ~9 (after merging) | ~8 | ~4 |
