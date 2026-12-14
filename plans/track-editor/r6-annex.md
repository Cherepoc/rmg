# r6: the annex rewritten (interaction.md, after c6)

`interaction.md` is rewritten in place as one self-consistent text. §11 is gone: its parts are folded into §1-§10,
so no section overrides another. What changed, by finding:

- **Takes after a form change** (c6-user M3, c6-scope M2, c6-principles M1, c6-feasibility M2). D3 now says that edits
  apply by key on any form. F5 step 4 and §9's bar-pattern bullet follow it. Not applied is kept only for an edit whose
  section, appearance or bar-pattern letter is gone, and that edit comes back when its target does.
- **Form edits one at a time** (c6-user M1).
  - The Form row lists each change with its own ✕. The page keeps the changes as a list of operations on appearance
    identities, and `Order` is rebuilt from that list.
  - Taking out a Play again also takes out the later changes that name its copy.
  - A dropped appearance is shown as a ghost block with **Put back**. The ghost is a new channel in §3.
- **Visible form controls** (c6-user M2).
  - A selected lane block gets Move earlier, Move later, Play again and Drop as buttons in "This", from 2a.
  - Each block has a ⋯ with the same four actions. It is always shown on touch, and shown on hover or focus with a
    mouse.
  - Blocks are not dragged on touch. The hover ✕ is gone, so ✕ now means only Remove.
- **The form in the song's state** (c6-user M4, minor 17). §6 adds a fourth kept thing,
  `songForm {base, pass, playsLean?, changes}`. It is part of the undo snapshot, the link's `edits=` and the So far
  entry, and the builder's `form` is made from it. F7 says that an old link's form "plays as given; its sections may
  sound different". If the server cannot use the form, F7 says so, and the form's changes are listed under From the
  link, not used.
- **Choices in plain words** (c6-user M5, minor 2).
  - Rows use short public labels from the engine's registry. Their help is the description's first sentence, with the
    full text behind "more".
  - There are four generic control kinds: select, on/off/as drawn, a slider with worded ends, and composite rows such
    as "Drums: simpler ↔ busier" on a new **All drums** tab.
  - A set value reads in the slider's own words.
  - The drum tabs carry the registry's labels.
  - Devices are renamed **Effects and tricks**.
  - Figure comes first in Rhythm (minor 4).
  - A choice the song left off still has its row (minor 15, feasibility minor 8).
- **Delete and Backspace** (c6-user M6, feasibility nitpick 8).
  - On the lane, Delete and Backspace drop the block. In the grid and the inspector they remove.
  - Form keys act on the lane only, so a column head has no double meaning.
  - Backspace is Delete's twin everywhere, and ⌘ stands for Ctrl on a Mac.
  - Delete on a cell with nothing to remove says so.
- **Lane keys and Alt+←/→** (c6-user minor 7, feasibility minor 9).
  - The lane is its own tab stop, with roving focus over its blocks and ghosts.
  - Move is Shift+←/→ and Play again is P. The map binds no Alt+arrow, which stays the browser's Back and Forward.
  - Page tests check that the lane is a tab stop and that Alt+← moves nothing.
- **The switch** (c6-user minors 1, 12, 13, 22).
  - Section-wide rows look like any row at Every. At This they read "every chorus only".
  - Take numbers count over both scopes.
  - At Every the take line names the appearance that keeps its own take.
  - The switch is remembered per (section, part), and "This" is always the clicked appearance.
- **Precedence** (c6-principles M2, c6-user minor 18).
  - A set value and a take no longer compete: a take picks seeds and a set replaces a value.
  - "Set aside" is gone. Rows now read "your take 2 plays the rest of this part" and "Take 4, this chorus only (every
    chorus: take 2)".
- **Phases** (c6-user minors 5, 9; c6-principles M6; c6-scope m5; feasibility minor 7).
  - The names are v6's. §10 is in the next revision's order, with **Rhythm and feel** after 2b.
  - Every control in §2 and §4 is marked with its phase.
  - Own edits through form changes now belong to 2f: they follow identity, a copy starts with none, and a drop shows
    them as Not applied until Put back.
  - Phones are 2e, not 2d.
  - The "How this works" text grows by phase and names only the controls that exist.
  - The top-edge bar and Hear it move to 2a, where the first remakes are. Covered cells (From ‹broader›) are 2b.
- **Folding** (c6-user minor 6, nitpicks 2 and 4).
  - The Words table (§2) now has every name, with its key and phase.
  - §4 has one list per selection: cell, section, ghost, row head and corner.
  - §8 has the lane's keys and A.
  - Wrong references are fixed, and the opening names the c6 and r5 sources.
- **Other minors taken up.**
  - Restore with no length target removes the Form, and Let the form change is offered only with a target (minors 10,
    21).
  - Places are named by the current lane, with "(played again)" and "(dropped)" (minor 11).
  - Not applied rows are grouped by reason, and the link's group is separate (minor 16).
  - The message "the 3rd chorus keeps its own energy" (minor 19).
  - "Played the chorus again, with its own small variations" (minor 20).
  - The instrument shown under the role on row heads (minor 3).
  - Phones get the ⋯ on their lane, and Values and Choices are said to be absent there (minor 8).
  - Use in every chorus is tested on state before the Realizer, not on bar hashes (feasibility minor 4).
- **Not taken up**, listed at the annex's end with reasons:
  - a `beforeunload` prompt;
  - moving a dropped appearance's edits;
  - the "Colour" label clash;
  - testing with someone new (a try-out step, not a page behaviour);
  - the older three (A/B, roll until it stays, named causes).
- **For the plan, not done here.**
  - Plan Q4 can be reworded: "the figures are the kinds; is that enough?" (minor 4).
  - The plan's phase table, its "Rhythm and feel" phase, and 2b's reach measurement (F3) need to follow §10.
