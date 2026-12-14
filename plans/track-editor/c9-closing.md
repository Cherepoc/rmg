# Critique 9: closing read of plan v9 and `interaction.md`

One reviewer across all four lenses: feasibility against the code at `fe19afbe`, `CLAUDE.md`, the public user's tasks
(`interaction.md` §9-10), and scope and phasing. Read: `CLAUDE.md`, `plan.md` v9, `interaction.md`, `c8-*.md`,
`r8-annex.md`, `log.md` (loop 8), and code in `C/` (`SongDecisions.cs`, `SongFormGenerator.cs`, `SongForms.cs`,
`Figures.cs`, `Arpeggios.cs`, `SectionGenerator.cs`, `GenreChoices.cs`).

**Count: 0 blockers. Of 19 c8 majors, 18 are resolved and 1 partly. 2 new majors.**

## 1. The c8 majors

| c8 | Finding | v9 | Where |
|---|---|---|---|
| feas M1 | The loop head is written in planning | resolved | plan:116-118 (`IsFirst` reads the order everywhere; planning loops start at the order's first) |
| feas M2 | The intro cannot be dropped through `GivenForm` | resolved | plan:108-109, 235 (`Intro` bool); annex:87-90, 107 (a bracket with an on/off row) |
| feas M3 | Tempo has no section offset; first-section rules | resolved | plan:51-54, 206-207; annex:59-66, F4.4 |
| feas M4 | "A moved appearance keeps its melody" cannot hold | resolved | plan:129-130, 115 (improvisation is a place rule) |
| princ M1 | A set feel holding goes against *Drawn or given* | resolved | plan:198-201; annex:67-68 |
| princ M2 | `Peek` is not compiler-enforced | resolved | plan:188-191 (a static test bans `Peek` in `C/`; RF +1 step) |
| princ M3 | "Offset plus place step" is false for tempo | resolved | plan:49-54 |
| princ M4 | `line.Appear`'s key is shaped to the fingerprint | resolved | plan:87, 124-128 (`Key(identity, pair)` in phase 0(d)) |
| user M1 | The outline lies on the lane | resolved | annex:150, F8.1 (519), page test (558) |
| user M2 | A clicked cell has no mark | resolved | annex:151, 182-183, page test (558); plan:255-256 |
| user M3 | "Repeat" names two things | resolved | annex:104, 108, 136-144, 278, F8.3 |
| user M4 | The ✎ entry's place in So far | resolved | annex:307-311, page test (562) |
| user M5 | "Keep the melody" does not keep it in 2b | resolved | annex:39, F2.4-5, §10 2b try-out (544) |
| user M6 | A deploy mid-session | resolved | annex §9.5 (440-444); plan:229 |
| user M7 | F6 and F7 misstate an update | resolved | annex F6 (500-502), F7 (505-509); plan:228 |
| scope M1 | No public milestone; P's Needs both ways | resolved | plan:338 (P needs RF), 344-345; annex:554 |
| scope M2 | Per-section choices deferred with no phase | resolved | plan:209-210, 336 (3c 12-16); annex:552 |
| scope M3 | Triage sized by guess; standing cost unasked | resolved | plan:300-303, 377-378 |
| scope M4 | Not ready for `ROADMAP.md` | **partly** | `00-process.md`:92-93 sets the hand-off on acceptance. But plan:110 ("listed in `r6-form`"), 161-162 ("tabled in `r6-form` §4") and 209 (`r6-choices` §1.5) still defer normative detail to untracked research files, and no step commits `plans/` before the loop's worktrees need it. **Fix:** before the loop, commit `plan.md`, `interaction.md`, `r6-form.md` and `r6-choices.md`, or inline the three tables. |

## 2. New majors

### N1. "Arpeggio pattern under an arpeggiated Figure" does not match the code, and the RF try-out can fail

**Where.** plan:173 ("an arpeggio pattern under an arpeggiated figure"); annex:239-242, §10 RF row (545), page test
(565: "Arpeggio pattern only under an arpeggiated figure").

**The code.**
- **Two separate draws.** A section's arpeggio is its own draw per section and part, for every part that plays chords:
  `Arpeggios.Draw` from `SectionStream.Arpeggio` or `RhythmArpeggio` (`C/SectionGenerator.cs:1020-1035`). It is whole
  (`ArpeggioPattern.None`) or a pattern of the song's vocabulary.
- **The rhythm figure is a different choice.** It is `GenreChoices.Figures[player]`, `C/Figures.cs:308-312`, whose
  default is "Its own rhythm".
- **How they meet.** A chords figure that is not `Broken` strikes its bars whole over the section's arpeggio
  (`C/Figures.cs:569`, `StruckWhole` at BarPattern depth). Under "Its own rhythm" (`Own`) and under `arpeggio16`, the
  section's arpeggio plays. Even `arpeggio16` plays whole-chord "stabs" when the drawn arpeggio is whole (`:260`).
- **The rhythm part has no figure.** `FigurePlayer` has no `Rhythm` (`C/Figures.cs:9-20`). Yet `PartArpeggios` covers
  `TrackRole.Rhythm` (`C/GenreChoices.cs:380`).

**What goes wrong.**
- A builder following the annex hangs the arpeggio row under Figure. So it is never shown for the rhythm part, and not
  under the default "Its own rhythm", which is where most arpeggios play.
- "Make the verse's guitar arpeggiate" (the RF try-out) then has no control that does it. Setting Figure to
  `arpeggio16` over a whole draw plays stabs, and the rhythm part's guitar has no Figure at all.
- The refining relation is the wrong way round. The figure does not enable the arpeggio; a non-broken figure masks
  it.

**Fix.**
- Make **Arpeggio** a row of its own (Whole, or a pattern) for every chord-playing part.
- Where the part's figure strikes whole, the row shows "set by you · not heard: the figure strikes whole chords", the
  form the annex already uses for an unheard refining row.
- Keep "refines" for real refinements, such as the arpeggio's rhythm and colour under a broken pattern.
- Change plan:173, annex:239-242, the RF row and the page test to match.

### N2. "The intro" names two things, and one kind of intro has no span to bracket

**Where.** plan:108-109; annex:82, 87-90, 107, F8.5, the 2a try-out (543: "switch the intro off").

**The code.** The form generator's intro (`IntroKind`: Cold, CountIn, Entries, Hook; `C/SongFormGenerator.cs:101-123`)
is one thing. An `Intro`-role section is another (`C/SongForms.cs:177-196`), drawn independently, which is a block in
`Base`. A song can have both. Blocks are "labelled by their role" (annex:82), so the lane can show an **Intro** block
whose Selected tab has **The intro plays**, which does not touch that block.

`IntroKind.Entries` with `!Window.IsBefore` lies over the first section's first phrase
(`C/SongDecisions.cs:369-370`, `C/StopTime.cs:77`). It has no span before the first block for a bracket to mark.

**What goes wrong.**
- The 2a try-out "switch the intro off" is ambiguous on a song with an Intro block. Switching the row off leaves the
  Intro block playing, and dropping the block leaves a count-in or hook playing.
- A builder has no rule for bracketing the entries intro.
- The annex's own rule, one name per control, is broken by its words.

**Fix.**
- Name the row and the bracket by the intro's kind, in `SongDescriptions`' words (`C/SongDescriptions.cs:320-322`):
  "The count-in plays", "The chorus's hook opens it", "The band comes in part by part". In Changes they read "no
  count-in ✕" and so on.
- Draw the entries intro over the first phrase as a bracket inside the first block, not before it.
- Say that an Intro-role section is an ordinary block, dropped like any other.

## 3. Minors and nitpicks

1. Q2 (plan:379-380) still quotes 55-71 and 38-50; the plan's own sums are 57-73 and 40-52 (plan:341-343).
2. The 1b row's "a read-only 'This'" (plan:326) uses the 2f switch's word; the annex's 1b has "Selected" read-only.
3. Plan:261 "Choices in plain words" names no page heading; the annex's are Values and How it plays.
4. The last repeat and the fades are appearances with cells and reach, yet the annex makes them a bracket (annex:87-89). Whether they get grid columns and outlines is unsaid.
5. The edited songs' fingerprint is compared in annex §9.5 and F7, but the plan's JSON answer (plan:242) and `/api/version` do not list it.
6. Plan:53-54 "a set on the section the order plays first is the song's tempo, and is reported as overridden" reads two ways; say "plays at the song's tempo", as annex:65 does.
7. The take order (plan:67-69) still skips part-in-section (c8-principles m7).
8. "passes" is gone from public text (annex:143), but 3a offers a passes value (annex:550) with no public label named.
9. Texture is a 3a value at plan:171, but neither 3a row (plan:334, annex:550) lists it (c8-scope n2).
10. The accessor for 2f's by-id base reads (`LinesFrom`, the per-id dictionaries) is still unnamed (plan:157; c8-feasibility m4).
11. "Rhythm" names both the group and its slider row ("Rhythm: longer notes ↔ shorter notes", annex:237, 263).
12. "49 `SectionOf` reads in 18 files" (plan:157) counts `SongDecisions.cs:57`, which is not a stage (c8-feasibility n5).

## Checked, nothing found

- **Sums.** 92-122; smallest 40-52, with 2d and 2f 57-73; public 42-55 and 59-76.
- **Phase order and Needs** agree between plan:322-338 and annex §10: P needs RF; 2c owns the bar-letters point; 1a
  needs 0 and keys the view by `SectionKey`.
- **Sections kept.** Plan:104 and annex §6 (337-339), F5 and F8.6 agree on when it is added, kept by Restore and
  removed.
- **The ✎ entry** matches across plan:259-263, annex D5 and §5.
- **All drums** matches across plan:183, 196 and annex:246-252.
- **Tempo, energy and key sets** match across plan:49-56 and 206-207 and annex §1 and F4.
- **`LastRepeat`'s gate** (`Repeats`, `C/SongDecisions.cs:388-389`) fits "shown where the song plays it twice".
- **Keys** in annex §2 and §8 agree.
- **Versions** match across plan §9 and annex §6, §9.5, F6 and F7.
