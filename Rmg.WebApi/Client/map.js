import { DRUM_KITS, INSTRUMENT_FAMILIES } from "./instruments.js";
import { keepChannels } from "./midi-filter.js";
import { PARTS } from "./settings.js";
import { minutesAndSeconds } from "./text.js";
import {
    addAnother, capitalised, drop, identityOf, keyOf, laneOf, lineOf, move, nameOf, normalised, ordinal, orderText, putBack, rebuild, removeChange, ROLE_NAMES, roleOf,
    startForm, barBefore,
} from "./order.js";
import { hasDice, heardAt, nextTake, reachOf, sectionsOf, stateAt, takeAt, takeText, targetName, withoutTake, withTake } from "./takes.js";

/**
 *     The song as a map, under the song panel at the window's width: a header that plays it, the song's values as a bar of
 *     chips, the whole song as a thin strip, its sections on a lane in the order they play, their energy and their chords
 *     under them, and a grid of the parts that play in it, a row each, a cell for each part in each section, its notes
 *     drawn in it and none where it rests; under them the detail of what is selected, its notes larger and its bars by
 *     their patterns, and what is selected said in words, with its part's export. It only shows the song the page has
 *     (app.js), from its view and its notes, and plays it through the page's player, looping a section where asked;
 *     nothing in it changes the song.
 */

/** The parts a row is shown for, in the mixer's order, the riff's twin beside the riff. */
const ROW_PARTS = ["melody", "chords", "bass", "pad", "counterMelody", "drum", "riff", "riffTwin", "rhythm", "solo"];

const PART_NAMES = {
    melody: "Melody", chords: "Chords", bass: "Bass", pad: "Pad", counterMelody: "Counter-melody", drum: "Drums", riff: "Riff", riffTwin: "Riff's twin",
    rhythm: "Rhythm", solo: "Soloist",
};

/** Every part's colour, the mixer's, the riff's twin the riff's, which it plays the line of. */
const hueOf = (part) => Math.round((PARTS.indexOf(part === "riffTwin" ? "riff" : part) * 360) / PARTS.length);

/** Every role a colour of its own, apart from the parts', round the wheel; a free section's grey. */
const ROLE_HUES = { verse: 205, preChorus: 165, chorus: 25, bridge: 285, intro: 120, outro: 55, postChorus: 335 };

/** The intro before the first section, by its kind, as its bracket and its row name it; none for a cold start. */
const INTRO_NAMES = { countIn: "The count-in plays", hook: "The hook intro plays", entries: "The parts come in one by one" };

/** The ending after the last section, by its kind, as its bracket names it; none for one that stops where the section does. */
const ENDING_NAMES = {
    button: "The band ends on one last hit",
    ringOut: "The last chord rings out",
    stop: "The band stops, then hits the last chord",
    fade: "The last section plays again and fades",
    strip: "The last section plays again, the parts leaving one by one",
    big: "The drums roll round the last chord, then the last hit",
    cadenza: "The melody runs alone, then the last chord",
};

/** How far apart the energy lane's lowest and highest steps are, either side of the song's, as the view counts them. */
const ENERGY_REACH = 2.5;

const PLAY_ICON = "M8 5v14l11-7z";
const PAUSE_ICON = "M7 5h3.5v14H7zM13.5 5H17v14h-3.5z";
const STOP_ICON = "M6 6h12v12H6z";

/** The reason Not applied groups what a link held and this version could not use under. */
const FROM_THE_LINK = "from the link, not used";

/** A part played with another as one, whose export takes the other's channels too: the riff and its twin. */
const PARTNERS = { riff: "riffTwin", riffTwin: "riff" };

/** How far the detail's notes keep from its edges, and each part's band from the next where it shows several. */
const DETAIL_INSET = 4;

/** The page's side of the window: what it leaves free of the map either side, as its body does. */
const GUTTER = 16;

/** A General MIDI program's name, the drums' kit's for the drums. */
function instrumentName(part, program) {
    if (part === "drum") return `${DRUM_KITS.find((x) => x.instrument === program)?.name ?? "Standard"} kit`;
    return INSTRUMENT_FAMILIES.flatMap((x) => x.instruments)[program] ?? "";
}

function html(tag, className, text) {
    const element = document.createElement(tag);
    if (className) element.className = className;
    if (text !== undefined) element.textContent = text;
    return element;
}

function iconButton(label, icon, action) {
    const element = html("button", "icon");
    element.type = "button";
    element.setAttribute("aria-label", label);
    element.innerHTML = `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="${icon}" /></svg>`;
    element.addEventListener("click", action);
    return element;
}

/** Where a span of the song sits along a track, as shares of its length. */
function place(element, start, end, seconds) {
    element.style.left = `${(100 * start) / seconds}%`;
    element.style.width = `${(100 * Math.max(end - start, 0)) / seconds}%`;
}

/** Where "How this works" was dismissed, by the phase whose lines it had. */
const HOW_KEY = "rmg.map.how";
const HOW_PHASE = "2b";

/**
 *     The map, its element placed by the page under the song panel, hidden until it is opened: <paramref name="playOrPause" />
 *     and <paramref name="stop" /> the song panel's own, and <paramref name="playFrom" /> plays the song from a time in it.
 *     The order and the takes are the page's: <paramref name="getForm" /> gives your order as the page has it now, null for
 *     the song's own, <paramref name="getTakes" /> your takes (takes.js), <paramref name="getHeard" /> the takes of every
 *     state of the song's changes, which number the next take, <paramref name="change" /> takes them changed, with what
 *     the change did (its message, the appearance or the take it changed, and where a drop joined), <paramref name="undo" />
 *     and <paramref name="redo" /> step through the changes, and <paramref name="tell" /> says something on the status line.
 */
export function createMap({ playOrPause, stop, playFrom, getForm, getTakes, getHeard, getUnused, change, removeUnused, saveCopy, undo, redo, tell }) {
    const region = html("section", "map");
    region.id = "map-region";
    region.setAttribute("aria-label", "Map of the song");
    region.hidden = true;

    // --- the header: playing, and what the page says ---------------------------------------------------------------------

    const play = iconButton("Play", PLAY_ICON, () => playOrPause());
    const fromHere = html("button", "map-from-here", "▶ Play from here");
    fromHere.type = "button";
    fromHere.title = "Play from the start of the section selected";
    fromHere.addEventListener("click", () => playFromHere());
    const stopping = iconButton("Stop", STOP_ICON, () => stop());
    // the section selected played again and again while it is pressed in, the page's alone: the song is as it was
    const looping = html("button", "map-loop", "Loop");
    looping.type = "button";
    looping.title = "Loop the section selected (L)";
    looping.setAttribute("aria-pressed", "false");
    looping.addEventListener("click", () => toggleLoop());
    // the last change taken back, and taken again
    const undoing = html("button", "map-undo", "Undo");
    undoing.type = "button";
    undoing.title = "Undo the last change (Ctrl+Z)";
    undoing.disabled = true;
    undoing.addEventListener("click", () => undo());
    const redoing = html("button", "map-redo", "Redo");
    redoing.type = "button";
    redoing.title = "Redo the change undone (Ctrl+Shift+Z)";
    redoing.disabled = true;
    redoing.addEventListener("click", () => redo());
    // what the status line says, while the map is open, which may be scrolled out of sight above it; only said there, with
    // its buttons
    const message = html("p", "map-message");
    const messageText = html("span", "map-message-text");
    message.append(messageText);
    const header = html("div", "map-header");
    header.append(play, fromHere, stopping, undoing, redoing, looping, message);

    // --- the song's values, its whole length, its lanes and its parts ---------------------------------------------------

    const songBar = html("div", "map-song-bar");
    songBar.setAttribute("role", "list");
    songBar.setAttribute("aria-label", "The song");

    const overview = html("div", "map-overview");
    overview.setAttribute("aria-hidden", "true");
    const overviewSections = html("div", "map-overview-sections");
    // what the lanes below show of the song, all of it while they fit the width
    const window_ = html("div", "map-window");
    const overviewHead = html("div", "map-playhead");
    overview.append(overviewSections, window_, overviewHead);

    const lanes = html("div", "map-lanes");
    const playhead = html("div", "map-playhead");

    const sectionLane = html("div", "map-lane map-sections");
    const brackets = html("div", "map-brackets");
    const blocksBox = html("div", "map-blocks");
    blocksBox.setAttribute("role", "listbox");
    blocksBox.setAttribute("aria-label", "Sections");
    blocksBox.setAttribute("aria-orientation", "horizontal");
    const sectionTrack = html("div", "map-track");
    sectionTrack.append(brackets, blocksBox);
    sectionLane.append(html("div", "map-lane-head", "Sections"), sectionTrack);

    const energyTrack = html("div", "map-track");
    const energyLane = html("div", "map-lane map-energy");
    energyLane.setAttribute("aria-hidden", "true");
    energyLane.append(html("div", "map-lane-head", "Energy"), energyTrack);

    const chordsTrack = html("div", "map-track");
    chordsTrack.setAttribute("role", "list");
    chordsTrack.setAttribute("aria-label", "Chords");
    const chordsLane = html("div", "map-lane map-chords");
    chordsLane.append(html("div", "map-lane-head", "Chords"), chordsTrack);

    const grid = html("div", "map-grid");
    grid.setAttribute("role", "grid");
    grid.setAttribute("aria-label", "Parts in each section");

    lanes.append(sectionLane, energyLane, chordsLane, grid, playhead);

    // --- the detail of what is selected, and what it is in words ---------------------------------------------------------

    const detailHead = html("div", "map-lane-head map-detail-head");
    const barStrip = html("div", "map-bar-strip");
    barStrip.setAttribute("role", "listbox");
    barStrip.setAttribute("aria-label", "Bars");
    barStrip.setAttribute("aria-orientation", "horizontal");
    const detailCanvas = html("canvas", "map-detail-notes");
    detailCanvas.setAttribute("aria-hidden", "true");
    const detailHeadPlay = html("div", "map-playhead");
    const detailTrack = html("div", "map-detail-track");
    detailTrack.append(barStrip, detailCanvas, detailHeadPlay);
    const detail = html("div", "map-detail");
    detail.append(detailHead, detailTrack);

    const inspector = html("section", "map-inspector");
    const tabs = html("div", "map-tabs");
    tabs.setAttribute("role", "tablist");
    const selectedTab = html("button", "map-tab", "Selected");
    selectedTab.type = "button";
    selectedTab.id = "map-selected-tab";
    selectedTab.setAttribute("role", "tab");
    selectedTab.setAttribute("aria-selected", "true");
    selectedTab.setAttribute("aria-controls", "map-selected");
    const changesTab = html("button", "map-tab", "Changes (0)");
    changesTab.type = "button";
    changesTab.id = "map-changes-tab";
    changesTab.setAttribute("role", "tab");
    changesTab.setAttribute("aria-selected", "false");
    changesTab.setAttribute("aria-controls", "map-changes");
    changesTab.tabIndex = -1;
    tabs.append(selectedTab, changesTab);
    const selectedPanel = html("div", "map-selected");
    selectedPanel.id = "map-selected";
    selectedPanel.setAttribute("role", "tabpanel");
    selectedPanel.setAttribute("aria-labelledby", "map-selected-tab");
    const changesPanel = html("div", "map-changes");
    changesPanel.id = "map-changes";
    changesPanel.setAttribute("role", "tabpanel");
    changesPanel.setAttribute("aria-labelledby", "map-changes-tab");
    changesPanel.hidden = true;
    inspector.append(tabs, selectedPanel, changesPanel);

    /** Shows one of the inspector's tabs, Selected or Changes, the other hidden. */
    function showTab(isChanges) {
        selectedTab.setAttribute("aria-selected", String(!isChanges));
        changesTab.setAttribute("aria-selected", String(isChanges));
        selectedTab.tabIndex = isChanges ? -1 : 0;
        changesTab.tabIndex = isChanges ? 0 : -1;
        selectedPanel.hidden = isChanges;
        changesPanel.hidden = !isChanges;
    }
    selectedTab.addEventListener("click", () => showTab(false));
    changesTab.addEventListener("click", () => showTab(true));
    tabs.addEventListener("keydown", (event) => {
        if (event.key !== "ArrowLeft" && event.key !== "ArrowRight") return;
        event.preventDefault();
        const isChanges = event.target === selectedTab;
        showTab(isChanges);
        (isChanges ? changesTab : selectedTab).focus();
    });

    region.append(header, songBar, overview, lanes, detail, inspector);

    // --- what is shown, and selected ------------------------------------------------------------------------------------

    // the song shown: its view, its file, the name it is downloaded under and the values its bar shows
    let song = null;
    // the blocks of the lane by their column, none for one of the song's tail, which its ending's bracket holds; the lane's
    // items in its order, each block and each ghost of an appearance dropped, with its identity; the grid's column heads,
    // its row heads, its cells by row and column, its corner, and each row's notes, which its canvas draws
    let blocks = [];
    let laneItems = [];
    let heads = [];
    let rowHeads = [];
    let cells = [];
    let corner = null;
    let rows = [];
    // the lane's item its focus is on, and the grid's place, its row and column, the corner 0 and 0: each one tab stop
    let laneAt = 0;
    let gridAt = { row: 0, column: 0 };
    // what is selected: the song (the corner), a section (a block or a column head), a part (a row head), a part in a
    // section (a cell), or an appearance dropped (a ghost, by its identity); its appearance, which Play from here plays
    // from, where it has one
    let selected = null;
    // each column's identity, by its key, "tail" for one of the song's tail; and the identity to select once the song made
    // by a change of its order comes, with whether the lane had focus
    let columnKeys = [];
    let wanted = null;
    // the cells' notes of the song before, by their part and identity, which the cells of the next are compared with, and
    // the change the next was made by, which its message names
    let lastHashes = null;
    let isReady = false;
    // the bar of the detail's strip selected, by its place in the section, none until one is; the bar strip's tab stop
    let bar = null;
    let barAt = 0;
    // whether the loop is on, and the section it plays, the last one selected
    let isLooping = false;
    let loopAt = null;
    // the detail's span of the song, which its playhead is placed along
    let detailSpan = null;

    /** The appearance selected, by its place in the song; none for the song, a part across it or a ghost. */
    const selectedAppearance = () => (selected === null || selected.kind === "corner" || selected.kind === "row" || selected.kind === "ghost" ? null : selected.column);

    /** Where a bar of an appearance starts and ends, in seconds, the last ending where the appearance does. */
    function barSpan(appearance, index) {
        const bars = song.view.bars;
        const start = bars[appearance.firstBar + index];
        return { start, end: index + 1 < appearance.barCount ? bars[appearance.firstBar + index + 1] : appearance.end };
    }

    /** Plays from the start of the section selected, or of its bar selected in the detail. */
    function playFromHere() {
        const at = selectedAppearance();
        if (song === null || at === null || !isReady) return;
        const appearance = song.view.appearances[at];
        playFrom(bar === null ? appearance.start : barSpan(appearance, bar).start);
    }

    function toggleLoop() {
        isLooping = !isLooping;
        looping.setAttribute("aria-pressed", String(isLooping));
    }

    function showFromHere() {
        fromHere.disabled = !isReady || selectedAppearance() === null;
    }

    /** Selects a thing of the map, marking it, and the column head of a cell selected. */
    function select(next) {
        for (const element of region.querySelectorAll(".is-selected")) {
            element.classList.remove("is-selected");
            if (element.hasAttribute("aria-selected")) element.setAttribute("aria-selected", "false");
        }
        selected = next;
        const marked = next.kind === "block" ? [blocks[next.column]]
            : next.kind === "ghost" ? [laneItems.find((x) => x.isGhost && keyOf(x.id) === next.key).element]
            : next.kind === "head" ? [heads[next.column]]
            : next.kind === "cell" ? [cells[next.row][next.column], heads[next.column]]
            : next.kind === "row" ? [rowHeads[next.row]]
            : [corner];
        for (const element of marked) {
            element.classList.add("is-selected");
            element.setAttribute("aria-selected", "true");
        }
        // the loop follows the section selected; a bar selected is of the selection it was selected in
        const at = selectedAppearance();
        if (at !== null) loopAt = at;
        bar = null;
        barAt = 0;
        showFromHere();
        showDetail();
        showSelected();
    }

    /** Brings the first line of what is selected into view where it is below the window, at the widths it sits under the detail, for a selection made by the keys. */
    function reveal() {
        if (!window.matchMedia("(max-width: 1039px)").matches) return;
        const first = selectedPanel.firstElementChild;
        if (first === null) return;
        const box = first.getBoundingClientRect();
        if (box.top < 0 || box.bottom > window.innerHeight) first.scrollIntoView({ block: "nearest" });
    }

    /** The grid's element at a row and a column: the corner, a column head, a row head or a cell. */
    function gridElement({ row, column }) {
        if (row === 0) return column === 0 ? corner : heads[column - 1];
        return column === 0 ? rowHeads[row - 1] : cells[row - 1][column - 1];
    }

    function gridSelection({ row, column }) {
        if (row === 0) return column === 0 ? { kind: "corner" } : { kind: "head", column: column - 1 };
        return column === 0 ? { kind: "row", row: row - 1 } : { kind: "cell", row: row - 1, column: column - 1 };
    }

    /** Moves the grid's focus, its one tab stop, to a place, selecting what is there. */
    function focusGrid(at) {
        gridElement(gridAt).tabIndex = -1;
        gridAt = at;
        const element = gridElement(at);
        element.tabIndex = 0;
        element.focus();
        select(gridSelection(at));
        reveal();
    }

    /** What selecting a lane's item selects: its block's appearance, or its ghost. */
    const laneSelection = (item) => (item.isGhost ? { kind: "ghost", key: keyOf(item.id) } : { kind: "block", column: item.column });

    /** Moves the lane's focus, its one tab stop, to an item, a block or a ghost, selecting it. */
    function focusLane(index) {
        laneItems[laneAt].element.tabIndex = -1;
        laneAt = index;
        laneItems[index].element.tabIndex = 0;
        laneItems[index].element.focus();
        select(laneSelection(laneItems[index]));
        reveal();
    }

    /** The lane's item of a column's block, by its place along the lane; the last block's for one of the tail. */
    function laneIndexOf(column) {
        const index = laneItems.findIndex((x) => !x.isGhost && x.column === column);
        return index >= 0 ? index : laneItems.findLastIndex((x) => !x.isGhost);
    }

    /**
     *     The keys the lane, the grid and the bar strip take alike: Space plays or pauses, Shift+Space plays from the
     *     section selected, L loops it, read by where the key is, whatever the keyboard's layout.
     */
    function playingKey(event) {
        if (event.ctrlKey || event.metaKey || event.altKey) return false;
        if (event.code === "KeyL" && !event.shiftKey) {
            toggleLoop();
            return true;
        }
        if (event.key !== " ") return false;
        if (event.shiftKey) playFromHere();
        else playOrPause();
        return true;
    }

    // --- your order ---------------------------------------------------------------------------------------------------------

    /** Your order as the page has it now, or the song's own as a form of yours with no change yet; null before a song. */
    const formNow = () => getForm() ?? (song === null ? null : startForm(song.view));

    /** An appearance's identity by its key. */
    const idOf = (key) => {
        const [base, copy] = key.split(".").map(Number);
        return { base, copy };
    };

    /** What the order actions can do to an appearance now: its place among those that play, and how many play. */
    function placeOf(id) {
        const { order } = rebuild(formNow());
        return { index: order.findIndex((x) => keyOf(x) === keyOf(id)), count: order.length, order };
    }

    // the offer the last change left standing, Keep the sections with the form it puts back, pinned in Changes until the
    // next change; null for none
    let offer = null;

    /** Whether a form is sections kept (F5): the song's form as drawn, no change of yours to its order, its intro or its ending. */
    const isKept = (form) => form !== null && form.changes.length === 0 && form.intro !== false && form.lastRepeat !== false;

    /** Sections kept on a form's base. */
    const keptOf = (form) => ({ base: form.base, playsLean: form.playsLean, changes: [] });

    /**
     *     The form a change leaves, with sections kept as the takes need them (interaction §6, F5): added at the first take
     *     of a song with a length target, kept while a take is, Restore and a change's ✕ leaving them, and taken out with
     *     the last take; and the note that says it was added or taken out. Let the sections change takes them out while
     *     takes stay, and they come back by themselves only once every take is gone and a new one made.
     */
    function settle(form, takes) {
        const before = getForm();
        const own = normalised(form);
        if (takes.length === 0) return { form: own, note: own === null && isKept(before) && getTakes().length > 0 ? "removed" : null };
        if (own !== null) return { form: own, note: null };
        if (song === null || !song.view.hasTarget) return { form: null, note: null };
        if (form !== null) return { form: keptOf(form), note: null };
        if (before !== null) return { form: keptOf(before), note: null };
        if (getTakes().length === 0) return { form: startForm(song.view), note: "added" };
        return { form: null, note: null };
    }

    /**
     *     A change of the song made, its order or its takes: the page takes them and remakes the song, which selects
     *     <paramref name="select" />'s appearance when it comes; sections kept settled first but where the change is
     *     exactly what the user asked of them (Let the sections change, Keep the sections).
     */
    function commit({ form, takes }, { message, target = null, join = null, select: next = null, section, part, again, offer: offered = null, noteActions = [], isExact = false }) {
        const settled = isExact ? { form, note: null } : settle(form, takes);
        const note = settled.note === "added" ? "The song's length now follows its sections."
            : settled.note === "removed" ? "Its sections are no longer kept: the song's length may change."
            : undefined;
        const actions = settled.note === "added" ? [{ label: "Let the sections change", action: () => letSectionsChange() }, ...noteActions] : noteActions;
        wanted = { key: next, hadFocus: blocksBox.contains(document.activeElement) };
        offer = offered;
        if (section === undefined) sectionLane.classList.add("is-remaking");
        else markRemaking(section, part);
        change({ form: settled.form, takes }, { message, target, join, section, part, again, note, noteActions: actions });
        showChanges();
        showSelected();
        showBadges();
    }

    /** A change of the order made, the takes as they are. */
    function changed(form, options) {
        commit({ form, takes: getTakes() }, options);
    }

    function moveBy(id, delta) {
        const { index, count } = placeOf(id);
        const place = index + delta;
        if (index < 0 || place < 0 || place >= count) return;
        moveTo(id, place);
    }

    function moveTo(id, place) {
        const form = formNow();
        const { index } = placeOf(id);
        if (index < 0 || index === place) return;
        const next = move(form, id, place);
        const after = rebuild(next).order;
        const following = after[after.findIndex((x) => keyOf(x) === keyOf(id)) + 1];
        const name = nameOf(form.base, id);
        changed(next, { message: `Moved ${name}: ${following === undefined ? "now last" : `now before ${nameOf(form.base, following)}`}.`, target: keyOf(id), select: keyOf(id) });
    }

    function dropIt(id) {
        const { index, count, order } = placeOf(id);
        if (index < 0 || count <= 1) return;
        const form = formNow();
        const following = order[index + 1] ?? null;
        const name = nameOf(form.base, id);
        changed(drop(form, id), {
            message: id.copy > 0 ? `Took out ${name}.` : `Dropped ${name}.`,
            join: following === null ? "end" : keyOf(following),
            select: keyOf(following ?? order[index - 1]),
        });
    }

    function addAnotherOf(id) {
        const form = formNow();
        const { form: next, id: added } = addAnother(form, id);
        const role = ROLE_NAMES[roleOf(form.base, id)] ?? "section";
        const source = nameOf(form.base, { base: id.base, copy: 0 });
        const after = source === `the ${role}` ? "" : ` after ${source.replace(` ${role}`, "")}`;
        changed(next, { message: `Added another ${role}${after}, with its own small variations.`, target: keyOf(added), select: keyOf(added) });
    }

    function putBackIt(id) {
        const form = formNow();
        changed(putBack(form, id), { message: `Put back ${nameOf(form.base, id)}.`, target: keyOf(id), select: keyOf(id) });
    }

    /** The intro or the last repeat switched off, or back to the song's. */
    function switchOff(what, isOff, name) {
        const form = formNow();
        const next = { ...form };
        if (isOff) next[what] = false;
        else delete next[what];
        const role = name;
        const message = what === "intro" ? (isOff ? "No intro." : "The intro plays again.") : isOff ? `The last ${role} plays once.` : `The last ${role} plays twice again.`;
        changed(next, { message, select: selected?.kind === "block" ? columnKeys[selected.column] : null });
    }

    function restoreOrder() {
        changed(null, { message: "Restored the song's order." });
    }

    /** One change taken out, by its place among the changes, or the intro or the last repeat back to the song's. */
    function removeLine(line) {
        const form = formNow();
        if (line.what !== undefined) {
            const next = { ...form };
            delete next[line.what];
            changed(next, { message: `Removed: ${line.text}.` });
            return;
        }
        const { form: next, removed } = removeChange(form, line.index);
        changed(next, { message: `Removed: ${line.text}${removed.length > 0 ? `, and with it: ${removed.join(", ")}` : ""}.` });
    }

    // --- your takes --------------------------------------------------------------------------------------------------------

    /** A section by its key: its role, the columns it plays in and how many times it plays. */
    function sectionOf(section) {
        const columns = song.view.appearances.map((x, i) => i).filter((i) => song.view.appearances[i].section === section);
        return { role: columns.length > 0 ? song.view.appearances[columns[0]].role : null, columns, times: columns.length };
    }

    /** A take's target in words: "Drums in every verse", "Chorus"; by the role the take keeps where the song plays the section nowhere now. */
    function takeName(section, part, role = null) {
        const known = sectionOf(section);
        return targetName(known.role ?? role, known.times, part, PART_NAMES[part] ?? part);
    }

    /** A name as it reads mid-sentence: "drums in every verse". */
    const lowered = (text) => text.replace(/^[A-Z]/, (x) => x.toLowerCase());

    /** Where a selection takes its takes: a cell's part in its section, a section's every draw at its head or its block; null for none. */
    function addressOf(at) {
        if (song === null || at === null) return null;
        if (at.kind === "cell") {
            const part = rows[at.row].part;
            const appearance = song.view.appearances[at.column];
            return hasDice(part) && appearance.plays.includes(part) ? { section: appearance.section, part, column: at.column, role: appearance.role } : null;
        }
        if (at.kind === "head" || at.kind === "block") {
            const appearance = song.view.appearances[at.column];
            return { section: appearance.section, part: null, column: at.column, role: appearance.role };
        }
        return null;
    }

    /** The target cells of a take hatched while the song is made again. */
    function markRemaking(section, part) {
        rows.forEach((row, r) => cells[r].forEach((cell, c) => {
            if (isTakeTarget(section, part, row.part, c)) cell.classList.add("is-remaking");
        }));
    }

    /** Whether a part in a column is a take's: its section's, its part's or every part's, the riff's twin with the riff. */
    function isTakeTarget(section, part, rowPart, column) {
        return song.view.appearances[column]?.section === section && (part === null || rowPart === part || (part === "riff" && rowPart === "riffTwin"));
    }

    /** Takes a take's state at an address, as one change, its message saying it: "Drums in every verse: take 3". */
    function changeTake(address, takes, text, again = undefined) {
        const { section, part, column } = address;
        commit({ form: getForm(), takes }, {
            message: `${takeName(section, part, address.role)}: ${text}.`,
            target: columnKeys[column] ?? null,
            section,
            part,
            again,
        });
    }

    /** Another take at an address, the highest it has had and one more. */
    function roll(address) {
        const { section, part, role } = address;
        const take = nextTake(getHeard(), section, part);
        changeTake(address, withTake(getTakes(), section, part, take, role), `take ${take}`, () => {
            if (song !== null) roll(address);
        });
    }

    /** The take before or after at an address, among those heard (‹ ›), one change; nothing past either end. */
    function stepTake(address, delta) {
        const { section, part, role } = address;
        const takes = getTakes();
        const { list, at } = heardAt(takes, getHeard(), section, part);
        const entry = list[at + delta];
        if (entry === undefined) {
            tell(delta < 0 ? "No take before this one" : "No take after this one: press R for another");
            return;
        }
        if (entry.kind === "covered") changeTake(address, withoutTake(takes, section, part), `from ${sectionsOf(role)} take ${entry.take}`);
        else if (entry.kind === "original") {
            const isCovered = part !== null && takeAt(takes, section, null) !== undefined;
            changeTake(address, isCovered ? withTake(takes, section, part, 0, role) : withoutTake(takes, section, part), isCovered ? "original kept" : "original");
        } else changeTake(address, withTake(takes, section, part, entry.take, role), `take ${entry.take}`);
    }

    /** Keep the original: a part's take 0 under its section's take, where one covers it. */
    function keepOriginal(address) {
        const { section, part, role } = address;
        if (part === null || takeAt(getTakes(), section, null) === undefined) {
            tell("Nothing covers it: it plays as the song made it");
            return;
        }
        if (stateAt(getTakes(), section, part).kind === "kept") return;
        changeTake(address, withTake(getTakes(), section, part, 0, role), "original kept");
    }

    /** Remove at a selection: a cell's own take, or a section's own, its parts' own staying; said where it has none. */
    function removeAt(address) {
        if (address === null || takeAt(getTakes(), address.section, address.part) === undefined) {
            tell("No edit of its own here");
            return;
        }
        const { section, part } = address;
        const takes = withoutTake(getTakes(), section, part);
        const own = part === null ? takes.filter((x) => x.section === section).length : 0;
        const stays = own > 0 ? `; the parts' own ${own === 1 ? "edit stays" : "edits stay"}` : "";
        commit({ form: getForm(), takes }, { message: `Removed the take of ${part === null ? reachOf(address.role, sectionOf(section).times) : lowered(takeName(section, part, address.role))}${stays}.`, target: columnKeys[address.column] ?? null, section, part });
    }

    /** One take taken out by its ✕ in Changes. */
    function removeTake(take) {
        const text = `${takeName(take.section, take.part, take.role)}: ${takeText(take.take)}`;
        const column = sectionOf(take.section).columns[0];
        commit({ form: getForm(), takes: withoutTake(getTakes(), take.section, take.part) }, { message: `Removed: ${text}.`, target: column === undefined ? null : columnKeys[column], section: take.section, part: take.part });
    }

    /** A take's target selected, from its row in Changes: its section's head, or its part's cell in the section's first column. */
    function selectTake(take) {
        const column = sectionOf(take.section).columns[0];
        if (column === undefined) return;
        const row = take.part === null ? -1 : rows.findIndex((x) => x.part === take.part);
        showTab(false);
        focusGrid(row < 0 ? { row: 0, column: column + 1 } : { row: row + 1, column: column + 1 });
    }

    /** Let the sections change (F5): sections kept taken out, with your order if any, which the message names, the takes staying; Keep the sections offered. */
    function letSectionsChange() {
        const form = getForm();
        if (form === null) return;
        const removed = isKept(form) ? [] : linesOf(form).lines.map((x) => x.text);
        commit({ form: null, takes: getTakes() }, {
            message: `The sections may change now: the song's length follows its settings${removed.length > 0 ? `. Your order went: ${removed.join(", ")}` : ""}.`,
            offer: form,
            noteActions: [{ label: "Keep the sections", action: () => keepSections(form) }],
            isExact: true,
        });
    }

    /** Keep the sections: the form Let the sections change took out, put back as it was, your order included. */
    function keepSections(form) {
        commit({ form, takes: getTakes() }, { message: isKept(form) ? "Sections kept: the song's length follows its sections." : "Sections kept, with your order.", isExact: true });
    }

    /** A take's badge, at a cell's or a head's top right: ⚄n filled for its own take, unfilled for one covering it, = for its original kept. */
    function badge(state) {
        const element = html("span", `map-badge ${state.kind}`, state.kind === "kept" ? "=" : `⚄${state.take}`);
        element.setAttribute("aria-hidden", "true");
        element.dataset.state = state.kind;
        return element;
    }

    /** The takes' badges on the grid and the cells' and heads' names saying their states, as the page has the takes now. */
    function showBadges() {
        if (song === null) return;
        const takes = getTakes();
        for (const element of grid.querySelectorAll(".map-badge")) element.remove();
        heads.forEach((head, c) => {
            const own = takeAt(takes, song.view.appearances[c].section, null);
            head.setAttribute("aria-label", `${head.dataset.label}${own === undefined ? "" : `, your take ${own.take}`}`);
            if (own !== undefined) head.append(badge({ kind: "own", take: own.take }));
        });
        rows.forEach(({ part }, r) => cells[r].forEach((cell, c) => {
            const { section, role } = song.view.appearances[c];
            const state = hasDice(part) ? stateAt(takes, section, part) : { kind: "song" };
            const said = state.kind === "own" ? `, your take ${state.take}` : state.kind === "covered" ? `, from ${sectionsOf(role)} take ${state.take}` : state.kind === "kept" ? ", original kept" : "";
            cell.setAttribute("aria-label", `${cell.dataset.label}${said}`);
            if (state.kind !== "song") cell.append(badge(state));
        }));
    }

    /**
     *     The take line of a selection (interaction §4, item 3): its state in words, ‹ the take › through those heard,
     *     ⚄ Another take with its ▾ of every address of the section, Remove where it has its own, Keep the original where
     *     its section's take covers it.
     */
    function takeLine(address, isFromLane) {
        const { section, part, role } = address;
        const takes = getTakes();
        const state = stateAt(takes, section, part);
        const the = `the ${ROLE_NAMES[role] ?? "section"}`;
        const box = html("div", "map-take");
        box.setAttribute("role", "group");
        box.setAttribute("aria-label", `Takes of ${lowered(takeName(section, part, role))}`);
        const text = state.kind === "own" ? `Take ${state.take}`
            : state.kind === "covered" ? `From ${sectionsOf(role)} take ${state.take}`
            : state.kind === "kept" ? (state.covering !== null ? `Original, kept: its own part, over what ${the} shares (its chords, feel and energy)` : "Original, kept: plays as the song made it")
            : "Chosen by the song";
        box.append(html("p", "map-take-state", text));

        const { list, at } = heardAt(takes, getHeard(), section, part);
        const labelOf = (entry) => (entry.kind === "covered" ? `From ${sectionsOf(role)} take ${entry.take}` : entry.kind === "original" ? "Original" : `Take ${entry.take}`);
        const button = (text, className, run, { label = null, keys = null, disabled = false } = {}) => {
            const element = html("button", className, text);
            element.type = "button";
            if (label !== null) element.setAttribute("aria-label", label);
            if (keys !== null) {
                element.setAttribute("aria-keyshortcuts", keys);
                element.title = `${label ?? text} (${keys})`;
            }
            element.disabled = disabled;
            element.addEventListener("click", run);
            return element;
        };
        const controls = html("div", "map-take-controls");
        controls.append(
            button("‹", "map-take-previous", () => stepTake(address, -1), { label: "Previous take", keys: "[", disabled: at <= 0 }),
            html("span", "map-take-current", labelOf(list[at])),
            button("›", "map-take-next", () => stepTake(address, 1), { label: "Next take", keys: "]", disabled: at >= list.length - 1 }),
        );
        const another = button("⚄ Another take", "map-take-roll", () => roll(address), { keys: "R" });
        const more = button("▾", "map-take-menu", () => openTakeMenu(more, address), { label: "Another take of…" });
        more.setAttribute("aria-haspopup", "menu");
        controls.append(another, more);
        if (state.kind === "own" || state.kind === "kept") controls.append(button(`Remove · ${isFromLane ? "Delete in the grid" : "Delete"}`, "map-take-remove", () => removeAt(address), { keys: "Delete" }));
        if (state.kind === "covered") controls.append(button("Keep the original", "map-take-keep", () => keepOriginal(address), { keys: "K" }));
        box.append(controls);
        return box;
    }

    /** The die's ▾: Everything in every chorus, then each part that plays in it, each rolling its own address. */
    function openTakeMenu(anchor, address) {
        closeMenu();
        const appearance = song.view.appearances[address.column];
        const { times } = sectionOf(address.section);
        menu = html("div", "map-menu map-take-options");
        menu.setAttribute("role", "menu");
        const entry = (text, target) => {
            const item = html("button", null, text);
            item.type = "button";
            item.setAttribute("role", "menuitem");
            item.addEventListener("click", () => {
                closeMenu();
                roll(target);
            });
            return item;
        };
        menu.append(entry(`Everything in ${reachOf(appearance.role, times)}`, { ...address, part: null }));
        for (const { part } of rows) if (hasDice(part) && appearance.plays.includes(part)) menu.append(entry(PART_NAMES[part], { ...address, part }));
        menu.addEventListener("keydown", (event) => {
            const items = [...menu.querySelectorAll("button")];
            const at = items.indexOf(document.activeElement);
            if (event.key === "Escape") {
                closeMenu();
                anchor.focus();
            } else if (event.key === "ArrowDown" || event.key === "ArrowUp") {
                items[(at + (event.key === "ArrowDown" ? 1 : items.length - 1)) % items.length]?.focus();
            } else return;
            event.preventDefault();
            event.stopPropagation();
        });
        anchor.parentElement.append(menu);
        document.addEventListener("pointerdown", outside, true);
        menu.querySelector("button")?.focus();
    }

    /** The last block's role, as the last repeat's row names it. */
    const lastRole = (form) => ROLE_NAMES[roleOf(form.base, rebuild(form).order.at(-1))] ?? "section";

    /**
     *     What the Order row and Not applied list: each change applied in words, the intro and the last repeat where off; and
     *     each not applied, by its reason, the server's among them.
     */
    function linesOf(form) {
        if (form === null) return { lines: [], notApplied: [] };
        const { notApplied } = rebuild(form);
        const skipped = new Map(notApplied.map((x) => [x.index, x.reason]));
        const lines = form.changes.map((x, index) => ({ index, text: lineOf(form.base, x) })).filter((x) => !skipped.has(x.index));
        if (form.intro === false) lines.push({ what: "intro", text: "no intro" });
        if (form.lastRepeat === false) lines.push({ what: "lastRepeat", text: `the last ${lastRole(form)} plays once` });
        return { lines, notApplied: notApplied.map((x) => ({ index: x.index, text: lineOf(form.base, form.changes[x.index]), reason: x.reason })) };
    }

    /** What an order a link held that could not be used lists, under From the link, not used: each change, the intro and the last repeat where off. */
    function unusedLinesOf(unused) {
        if (unused === null) return [];
        const lines = unused.changes.map((x, index) => ({ index, text: lineOf(unused.base, x) }));
        if (unused.intro === false) lines.push({ what: "intro", text: "no intro" });
        if (unused.lastRepeat === false) lines.push({ what: "lastRepeat", text: `the last ${lastRole(unused)} plays once` });
        return lines;
    }

    // the lane: the arrows along it, ghosts among the blocks; Shift and an arrow, N and Delete the order's actions; Enter
    // a ghost's Put back or the inspector's first row; the take keys only said to be the grid's
    blocksBox.addEventListener("keydown", (event) => {
        if (song === null || laneItems.length === 0) return;
        const last = laneItems.length - 1;
        const item = laneItems[laneAt];
        const moves = { ArrowLeft: laneAt - 1, ArrowRight: laneAt + 1, Home: 0, End: last };
        if (playingKey(event)) {
            event.preventDefault();
            return;
        }
        if (event.altKey || event.ctrlKey || event.metaKey) return;
        if (event.shiftKey) {
            if (event.key !== "ArrowLeft" && event.key !== "ArrowRight") return;
            event.preventDefault();
            if (!item.isGhost) moveBy(item.id, event.key === "ArrowLeft" ? -1 : 1);
            return;
        }
        if (event.key in moves) {
            focusLane(Math.min(Math.max(moves[event.key], 0), last));
        } else if (event.key === "ArrowDown") {
            if (!item.isGhost) focusGrid({ row: 0, column: item.column + 1 });
        } else if (event.key === "Delete" || event.key === "Backspace") {
            if (!item.isGhost) dropIt(item.id);
        } else if (event.code === "KeyN") {
            if (!item.isGhost) addAnotherOf(item.id);
        } else if (event.key === "Enter") {
            if (item.isGhost) putBackIt(item.id);
            else {
                showTab(false);
                selectedPanel.querySelector(".map-order button:not(:disabled), .map-order input:not(:disabled)")?.focus();
            }
        } else if (["KeyR", "KeyK", "KeyA"].includes(event.code) || event.key === "[" || event.key === "]") {
            tell("Takes are on the grid: press ↓");
        } else {
            return;
        }
        event.preventDefault();
    });

    grid.addEventListener("keydown", (event) => {
        if (song === null) return;
        if (playingKey(event)) {
            event.preventDefault();
            return;
        }
        // the take keys: [ and ] by the character, AltGr's among them, or by where they are where that key gives a letter;
        // R and K by where they are, whatever the keyboard's layout
        const isLetter = /^\p{L}$/u.test(event.key);
        const bracket = event.key === "[" || (isLetter && event.code === "BracketLeft") ? -1 : event.key === "]" || (isLetter && event.code === "BracketRight") ? 1 : 0;
        const isPlain = !event.ctrlKey && !event.metaKey && !event.altKey && !event.shiftKey;
        if (bracket !== 0 || (isPlain && (event.code === "KeyR" || event.code === "KeyK"))) {
            event.preventDefault();
            const address = addressOf(selected);
            if (address === null) {
                tell("Select a section, or a part in a section, to take another");
                return;
            }
            if (bracket !== 0) stepTake(address, bracket);
            else if (event.code === "KeyR") roll(address);
            else keepOriginal(address);
            return;
        }
        // Alt and the arrows are the browser's Back and Forward
        if (event.altKey || event.shiftKey) return;
        const [lastRow, lastColumn] = [rowHeads.length, heads.length];
        const { row, column } = gridAt;
        const isControl = event.ctrlKey || event.metaKey;
        let next = null;
        if (isControl) {
            if (event.key === "Home") next = { row: 0, column: 0 };
            else if (event.key === "End") next = { row: lastRow, column: lastColumn };
        } else if (event.key === "ArrowLeft") next = { row, column: Math.max(column - 1, 0) };
        else if (event.key === "ArrowRight") next = { row, column: Math.min(column + 1, lastColumn) };
        else if (event.key === "ArrowDown") next = { row: Math.min(row + 1, lastRow), column };
        else if (event.key === "Home") next = { row, column: 0 };
        else if (event.key === "End") next = { row, column: lastColumn };
        else if (event.key === "ArrowUp") {
            // up from a column head is the lane, at its section; from the corner, nowhere
            if (row > 0) next = { row: row - 1, column };
            else if (column > 0) {
                event.preventDefault();
                focusLane(laneIndexOf(column - 1));
                return;
            } else next = gridAt;
        } else if (event.key === "Escape") {
            // a cell or a head goes back to the song, the corner; the corner stays
            if (row === 0 && column === 0) return;
            next = { row: 0, column: 0 };
        } else if ((event.key === "Delete" || event.key === "Backspace") && !isControl) {
            // Remove: the selection's own take; the lane's Delete drops
            event.preventDefault();
            removeAt(addressOf(selected));
            return;
        } else if (event.key === "Enter" && !isControl) {
            // into the detail's bar strip, where the selection has bars
            if (barBoxes().length === 0) return;
            event.preventDefault();
            focusBar(barAt);
            return;
        }
        if (next === null) return;
        event.preventDefault();
        focusGrid(next);
    });

    // the bar strip: the arrows along it, each bar focused selected, Escape back to the grid's place it came from
    const barBoxes = () => [...barStrip.children];

    function focusBar(index) {
        const boxes = barBoxes();
        boxes[barAt].tabIndex = -1;
        barAt = index;
        boxes[index].tabIndex = 0;
        boxes[index].focus();
        selectBar(index);
    }

    function selectBar(index) {
        bar = index;
        barBoxes().forEach((x, i) => {
            x.classList.toggle("is-selected", i === index);
            x.setAttribute("aria-selected", String(i === index));
        });
    }

    // a bar reached by Tab is selected as one reached by the arrows is
    barStrip.addEventListener("focusin", (event) => {
        const index = barBoxes().indexOf(event.target);
        if (index < 0 || index === bar) return;
        barBoxes().forEach((x, i) => (x.tabIndex = i === index ? 0 : -1));
        barAt = index;
        selectBar(index);
    });

    barStrip.addEventListener("keydown", (event) => {
        const boxes = barBoxes();
        if (song === null || boxes.length === 0) return;
        if (playingKey(event)) {
            event.preventDefault();
            return;
        }
        if (event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
        const last = boxes.length - 1;
        const moves = { ArrowLeft: barAt - 1, ArrowRight: barAt + 1, Home: 0, End: last };
        if (event.key in moves) {
            focusBar(Math.min(Math.max(moves[event.key], 0), last));
        } else if (event.key === "Escape") {
            // back to what the bars are of: its block on the lane, or its place in the grid
            if (selected?.kind === "block") laneItems[laneIndexOf(selected.column)].element.focus();
            else gridElement(gridAt).focus();
        } else {
            return;
        }
        event.preventDefault();
    });

    // --- drawing a song ---------------------------------------------------------------------------------------------------

    /** Each appearance's name as the song made it, "the 2nd chorus", or "the bridge" for a role it plays once. */
    function namesOf(view) {
        const base = view.form;
        return view.appearances.map((x) => {
            const id = identityOf(base, x);
            const role = ROLE_NAMES[x.role] ?? x.role;
            if (id === null) return { name: `the ${role} played again`, label: capitalised(role), key: "tail", id };
            const isOnce = base.sectionIds.filter((y) => base.roles[String(y)] === x.role).length === 1;
            const n = base.sectionIds.slice(0, id.base + 1).filter((y) => base.roles[String(y)] === x.role).length;
            const label = isOnce ? capitalised(role) : `${capitalised(role)} ${n}`;
            return { name: nameOf(base, id), label: id.copy > 0 ? `Another ${label.toLowerCase()}` : label, key: keyOf(id), id };
        });
    }

    function roleHue(element, role) {
        if (role in ROLE_HUES) element.style.setProperty("--hue", String(ROLE_HUES[role]));
        else element.classList.add("free");
    }

    function showSongBar(values) {
        songBar.replaceChildren(...values.map(({ name, value, title }) => {
            const chip = html("span", "map-chip");
            chip.setAttribute("role", "listitem");
            if (title !== undefined) chip.title = title;
            chip.append(html("span", "map-chip-name", name), " ", html("span", "map-chip-value", value));
            return chip;
        }));
    }

    function showOverview(view) {
        overviewSections.replaceChildren(...view.appearances.map((x) => {
            const segment = html("span");
            place(segment, x.start, x.end, view.seconds);
            roleHue(segment, x.role);
            return segment;
        }));
        place(window_, 0, view.seconds, view.seconds);
    }

    /**
     *     The lane: a block for each appearance of the order, in its role's colour, and a ghost, thin, after the one each
     *     appearance dropped followed; the intro and the ending, the song's tail inside it, as brackets at its ends.
     */
    function showSections(view, names, form) {
        const order = view.appearances.map((x, i) => i).filter((i) => names[i].id !== null);
        // where a role's appearance plays now, by its place among the role's that play, which a live label adds where it differs
        const seen = new Map();
        const now = new Map(order.map((i) => {
            const role = view.appearances[i].role;
            seen.set(role, (seen.get(role) ?? 0) + 1);
            return [i, seen.get(role)];
        }));
        blocks = view.appearances.map((x, i) => {
            if (names[i].id === null) return null;
            const block = html("div", "map-block");
            block.append(html("span", "map-block-name", names[i].label));
            block.setAttribute("role", "option");
            block.setAttribute("aria-selected", "false");
            block.tabIndex = -1;
            block.dataset.role = x.role;
            block.dataset.start = String(x.start);
            block.dataset.key = names[i].key;
            const isOnce = seen.get(x.role) === 1 && view.form.sectionIds.filter((y) => view.form.roles[String(y)] === x.role).length === 1;
            const moved = names[i].id.copy === 0 && !isOnce && names[i].name !== `the ${ordinal(now.get(i))} ${ROLE_NAMES[x.role] ?? x.role}` ? ` (now ${ordinal(now.get(i))})` : "";
            const name = `${capitalised(names[i].name)}${moved}, ${minutesAndSeconds(x.start)} to ${minutesAndSeconds(x.end)}`;
            block.setAttribute("aria-label", name);
            block.title = `${name}, bars ${x.firstBar + 1} to ${x.firstBar + x.barCount}; energy ${x.energy >= 0 ? "+" : "−"}${Math.abs(x.energy).toFixed(1)} on the song's`;
            place(block, x.start, x.end, view.seconds);
            roleHue(block, x.role);
            const more = html("button", "map-more", "⋯");
            more.type = "button";
            more.tabIndex = -1;
            more.setAttribute("aria-label", `More for ${names[i].name}`);
            more.setAttribute("aria-haspopup", "menu");
            more.addEventListener("click", (event) => {
                event.stopPropagation();
                selectLaneItem(block);
                openMenu(block, laneItems.find((y) => y.element === block));
            });
            block.append(more);
            block.addEventListener("click", () => selectLaneItem(block));
            block.addEventListener("dblclick", (event) => {
                if (!more.contains(event.target)) playFrom(x.start);
            });
            block.addEventListener("pointerdown", (event) => startDrag(event, block));
            return block;
        });

        // the lane's items: the blocks in their order, each ghost after the one it followed, as your order has them where it
        // is the song's, else the blocks alone
        const byKey = new Map(order.map((i) => [names[i].key, i]));
        const items = form === null ? null : laneOf(form);
        const fits = items !== null && items.filter((x) => !x.isGhost).length === order.length && items.every((x) => x.isGhost || byKey.has(keyOf(x.id)));
        laneItems = fits
            ? items.map((x) => (x.isGhost ? { id: x.id, isGhost: true, column: null } : { id: x.id, isGhost: false, column: byKey.get(keyOf(x.id)) }))
            : order.map((i) => ({ id: names[i].id, isGhost: false, column: i }));
        // a ghost where the one before it ends, or the first starts, side by side where several are
        let at = order.length > 0 ? view.appearances[order[0]].start : 0;
        let row = 0;
        for (const item of laneItems) {
            if (!item.isGhost) {
                item.element = blocks[item.column];
                at = view.appearances[item.column].end;
                row = 0;
                continue;
            }
            const name = `${capitalised(nameOf(view.form, item.id))} (dropped)`;
            const ghost = html("div", "map-ghost");
            ghost.setAttribute("role", "option");
            ghost.setAttribute("aria-selected", "false");
            ghost.setAttribute("aria-label", name);
            ghost.title = `${name}: Put back (Enter)`;
            ghost.tabIndex = -1;
            ghost.dataset.key = keyOf(item.id);
            ghost.style.left = `calc(${(100 * at) / view.seconds}% + ${row * 12 - 5}px)`;
            const more = html("button", "map-more", "⋯");
            more.type = "button";
            more.tabIndex = -1;
            more.setAttribute("aria-label", `More for ${name}`);
            more.setAttribute("aria-haspopup", "menu");
            more.addEventListener("click", (event) => {
                event.stopPropagation();
                selectLaneItem(ghost);
                openMenu(ghost, item);
            });
            ghost.append(more);
            ghost.addEventListener("click", () => selectLaneItem(ghost));
            item.element = ghost;
            item.at = at;
            item.row = row++;
        }
        blocksBox.replaceChildren(...laneItems.map((x) => x.element));

        // the intro before the first section and the ending after the last, the song's tail in it, a bracket each, at the
        // lane's ends, by its kind; a click selects the block nearest it and a double-click plays from its start
        const tail = view.appearances.filter((_, i) => names[i].id === null);
        const lastRole = ROLE_NAMES[view.appearances[order.at(-1)]?.role] ?? "section";
        const ending = tail.length === 0 ? view.ending : { kind: view.ending.kind, start: tail[0].start, end: Math.max(view.ending.end, tail.at(-1).end) };
        const endingName = ENDING_NAMES[view.ending.kind] ?? (tail.length > 0 ? `The last ${lastRole} plays twice` : undefined);
        const firstBlock = laneItems.findIndex((x) => !x.isGhost);
        const lastBlock = laneItems.findLastIndex((x) => !x.isGhost);
        const spans = [
            { span: view.intro, name: INTRO_NAMES[view.intro.kind], kind: "intro", nearest: firstBlock },
            { span: ending, name: endingName, kind: "ending", nearest: lastBlock },
        ].filter((x) => x.name !== undefined && x.span.end > x.span.start && firstBlock >= 0);
        brackets.replaceChildren(...spans.map(({ span, name, kind, nearest }) => {
            const bracket = html("div", `map-bracket ${kind}`, name);
            bracket.dataset.kind = span.kind;
            bracket.title = `${name}, ${minutesAndSeconds(span.start)} to ${minutesAndSeconds(span.end)}`;
            place(bracket, span.start, span.end, view.seconds);
            bracket.addEventListener("click", () => laneItems[nearest].element.click());
            bracket.addEventListener("dblclick", () => playFrom(span.start));
            return bracket;
        }));
    }

    /** Selects a lane's item clicked, its block or its ghost, which becomes the lane's tab stop. */
    function selectLaneItem(element) {
        if (justDragged) return;
        const index = laneItems.findIndex((x) => x.element === element);
        if (index < 0) return;
        laneAt = index;
        rove(laneItems.map((x) => x.element), index);
        select(laneSelection(laneItems[index]));
    }

    // --- the ⋯ of a block or a ghost, and dragging a block ------------------------------------------------------------------

    let menu = null;

    function closeMenu() {
        menu?.remove();
        menu = null;
        document.removeEventListener("pointerdown", outside, true);
    }

    function outside(event) {
        if (menu !== null && !menu.contains(event.target)) closeMenu();
    }

    /** A block's ⋯: Play from here, the moves, Add another and Drop; a ghost's: Put back. */
    function openMenu(element, item) {
        closeMenu();
        if (item === undefined) return;
        menu = html("div", "map-menu");
        menu.setAttribute("role", "menu");
        const entry = (text, action, disabled = false) => {
            const button = html("button", null, text);
            button.type = "button";
            button.setAttribute("role", "menuitem");
            button.disabled = disabled;
            button.addEventListener("click", () => {
                closeMenu();
                action();
            });
            return button;
        };
        if (item.isGhost) menu.append(entry("Put back", () => putBackIt(item.id)));
        else {
            const { index, count } = placeOf(item.id);
            const role = ROLE_NAMES[song.view.appearances[item.column].role] ?? "section";
            menu.append(
                entry("Play from here", () => playFrom(song.view.appearances[item.column].start), !isReady),
                entry("Move earlier", () => moveBy(item.id, -1), index <= 0),
                entry("Move later", () => moveBy(item.id, 1), index < 0 || index >= count - 1),
                entry(`Add another ${role}`, () => addAnotherOf(item.id)),
                entry("Drop", () => dropIt(item.id), count <= 1),
            );
        }
        menu.addEventListener("keydown", (event) => {
            const items = [...menu.querySelectorAll("button:not(:disabled)")];
            const at = items.indexOf(document.activeElement);
            if (event.key === "Escape") {
                closeMenu();
                element.focus();
            } else if (event.key === "ArrowDown" || event.key === "ArrowUp") {
                items[(at + (event.key === "ArrowDown" ? 1 : items.length - 1)) % items.length]?.focus();
            } else return;
            event.preventDefault();
            event.stopPropagation();
        });
        const box = element.getBoundingClientRect();
        const lane = sectionTrack.getBoundingClientRect();
        menu.style.left = `${Math.max(box.left - lane.left, 0)}px`;
        sectionTrack.append(menu);
        document.addEventListener("pointerdown", outside, true);
        menu.querySelector("button:not(:disabled)")?.focus();
    }

    // a block dragged by a mouse to a place between the others, its place marked as it goes; let go off the lane, nothing
    let drag = null;
    let justDragged = false;
    const dropMark = html("div", "map-drop-at");
    dropMark.hidden = true;

    function startDrag(event, block) {
        if (event.button !== 0 || event.pointerType === "touch" || event.target.closest(".map-more")) return;
        const item = laneItems.find((x) => x.element === block);
        if (item === undefined || item.isGhost) return;
        drag = { item, x: event.clientX, isMoving: false, place: null };
        block.setPointerCapture(event.pointerId);
    }

    /** The place a block dragged would go, among the blocks that play but it, nearest the pointer, and where its mark is drawn. */
    function dropPlace(clientX) {
        const others = laneItems.filter((x) => !x.isGhost && x !== drag.item).map((x) => song.view.appearances[x.column]);
        const box = sectionTrack.getBoundingClientRect();
        const seconds = ((clientX - box.left) / box.width) * song.view.seconds;
        const joins = [...others.map((x) => x.start), others.at(-1)?.end ?? 0];
        let place = 0;
        for (let i = 1; i < joins.length; i++) if (Math.abs(joins[i] - seconds) < Math.abs(joins[place] - seconds)) place = i;
        return { place, at: joins[place] };
    }

    blocksBox.addEventListener("pointermove", (event) => {
        if (drag === null) return;
        if (!drag.isMoving && Math.abs(event.clientX - drag.x) < 6) return;
        drag.isMoving = true;
        drag.item.element.classList.add("is-dragged");
        const { place, at } = dropPlace(event.clientX);
        drag.place = place;
        dropMark.hidden = false;
        dropMark.style.left = `${(100 * at) / song.view.seconds}%`;
        if (dropMark.parentElement !== sectionTrack) sectionTrack.append(dropMark);
    });

    function endDrag(event, isCancelled) {
        if (drag === null) return;
        const { item, isMoving, place } = drag;
        drag = null;
        dropMark.hidden = true;
        item.element.classList.remove("is-dragged");
        if (!isMoving) return;
        // the click a drag ends with selects nothing more
        justDragged = true;
        setTimeout(() => (justDragged = false), 0);
        const box = sectionLane.getBoundingClientRect();
        const isOnLane = event !== null && event.clientY >= box.top && event.clientY <= box.bottom && event.clientX >= box.left && event.clientX <= box.right;
        if (!isCancelled && isOnLane && place !== null) moveTo(item.id, place);
    }

    blocksBox.addEventListener("pointerup", (event) => endDrag(event, false));
    blocksBox.addEventListener("pointercancel", () => endDrag(null, true));
    document.addEventListener("keydown", (event) => {
        if (event.key === "Escape" && drag?.isMoving) endDrag(null, true);
    });

    function showEnergy(view) {
        const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
        svg.setAttribute("viewBox", "0 0 1000 100");
        svg.setAttribute("preserveAspectRatio", "none");
        const y = (energy) => 50 - (45 * Math.min(Math.max(energy, -ENERGY_REACH), ENERGY_REACH)) / ENERGY_REACH;
        const x = (seconds) => (1000 * seconds) / view.seconds;
        // a step for each section, the song's own level a line through the middle
        const steps = view.appearances.map((a) => `M${x(a.start).toFixed(1)} ${y(a.energy).toFixed(1)}H${x(a.end).toFixed(1)}`).join("");
        const bars = view.appearances.map((a) => `M${x(a.start).toFixed(1)} 50V${y(a.energy).toFixed(1)}H${x(a.end).toFixed(1)}V50Z`).join("");
        svg.innerHTML = `<path class="map-energy-middle" d="M0 50H1000" /><path class="map-energy-fill" d="${bars}" /><path class="map-energy-line" d="${steps}" />`;
        energyTrack.replaceChildren(svg);
    }

    function showChords(view, harmony) {
        // a change of the key or the chord, not of the tempo or the meter alone, which the file marks beside them
        const changes = harmony.filter((x, i) => i === 0 || x.chord !== harmony[i - 1].chord || x.key !== harmony[i - 1].key);
        chordsTrack.replaceChildren(...changes.map((x, i) => {
            const chord = html("span", "map-chord", x.chord);
            chord.setAttribute("role", "listitem");
            chord.title = `${x.key}: ${x.chord}, ${minutesAndSeconds(x.seconds)}`;
            place(chord, x.seconds, changes[i + 1]?.seconds ?? view.seconds, view.seconds);
            return chord;
        }));
    }

    /**
     *     The rows of the grid: a part that plays in the song each, its notes, and the channels its export takes, from 0, its
     *     own and its partner's (PARTNERS).
     */
    function rowsOf(view, report, notes, instruments) {
        const playing = new Set(view.appearances.flatMap((x) => x.plays));
        const partOf = new Map();
        const channelsOf = new Map();
        for (const part of ROW_PARTS) {
            const reported = report.parts[part];
            if (reported === undefined) continue;
            // a part's channels, from 1, as the report numbers them: its own, its second take's and its riser's
            const channels = [reported.channel, reported.double, reported.riser].filter((x) => x != null).map((x) => x - 1);
            for (const channel of channels) partOf.set(channel, part);
            channelsOf.set(part, channels);
        }
        return ROW_PARTS.filter((part) => playing.has(part)).map((part) => ({
            part,
            instrument: instrumentName(part, instruments[part] ?? report.parts[part]?.instrument ?? 0),
            notes: notes.filter((x) => partOf.get(x.channel) === part),
            channels: [...(channelsOf.get(part) ?? []), ...(channelsOf.get(PARTNERS[part]) ?? [])],
        }));
    }

    function showGrid(view, names) {
        const columns = view.appearances;
        corner = html("div", "map-corner", "Song");
        corner.setAttribute("role", "columnheader");
        corner.setAttribute("aria-label", "The song");
        heads = columns.map((x, i) => {
            const head = html("div", "map-head", minutesAndSeconds(x.start));
            head.setAttribute("role", "columnheader");
            head.setAttribute("aria-label", capitalised(names[i].name));
            head.dataset.label = capitalised(names[i].name);
            head.title = `${capitalised(names[i].name)}, ${minutesAndSeconds(x.start)}`;
            place(head, x.start, x.end, view.seconds);
            return head;
        });
        const headTrack = html("div", "map-track");
        headTrack.append(...heads);
        // a dropped appearance's column, narrow and empty, where its ghost is
        for (const item of laneItems.filter((x) => x.isGhost)) {
            const column = html("div", "map-head-ghost");
            column.setAttribute("aria-hidden", "true");
            column.style.left = `calc(${(100 * item.at) / view.seconds}% + ${item.row * 12 - 5}px)`;
            headTrack.append(column);
        }
        const headRow = html("div", "map-row map-heads");
        headRow.setAttribute("role", "row");
        headRow.append(corner, headTrack);

        rowHeads = [];
        cells = [];
        const rowElements = rows.map(({ part, instrument }, r) => {
            const head = html("div", "map-row-head");
            head.setAttribute("role", "rowheader");
            head.style.setProperty("--hue", String(hueOf(part)));
            head.append(html("span", "map-part", PART_NAMES[part]), html("span", "map-instrument", instrument));
            head.setAttribute("aria-label", `${PART_NAMES[part]} · ${instrument}`);
            head.dataset.part = part;
            rowHeads.push(head);
            const track = html("div", "map-track");
            const canvas = html("canvas", "map-notes");
            canvas.setAttribute("aria-hidden", "true");
            track.append(canvas);
            cells.push(columns.map((x, c) => {
                const plays = x.plays.includes(part);
                const cell = html("div", plays ? "map-cell" : "map-cell rests");
                cell.setAttribute("role", "gridcell");
                cell.dataset.part = part;
                cell.dataset.plays = String(plays);
                const name = `${PART_NAMES[part]} in ${names[c].name}${plays ? "" : ", rests"}`;
                cell.setAttribute("aria-label", name);
                cell.dataset.label = name;
                cell.title = name;
                place(cell, x.start, x.end, view.seconds);
                track.append(cell);
                return cell;
            }));
            const row = html("div", "map-row");
            row.setAttribute("role", "row");
            row.style.setProperty("--hue", String(hueOf(part)));
            row.append(head, track);
            return row;
        });
        grid.replaceChildren(headRow, ...rowElements);

        // every element of the grid reached by its keys, a click and a double-click on it, which play from its section
        const all = [[corner, ...heads], ...rowHeads.map((head, r) => [head, ...cells[r]])];
        all.forEach((line, row) => line.forEach((element, column) => {
            element.tabIndex = -1;
            element.setAttribute("aria-selected", "false");
            element.addEventListener("click", () => {
                gridElement(gridAt).tabIndex = -1;
                gridAt = { row, column };
                element.tabIndex = 0;
                select(gridSelection(gridAt));
            });
            if (column > 0) element.addEventListener("dblclick", () => playFrom(columns[column - 1].start));
        }));
    }

    /** Makes one of the elements the tab stop, the others reached by the keys. */
    function rove(elements, index) {
        elements.forEach((x, i) => (x.tabIndex = i === index ? 0 : -1));
    }

    /** Draws every row's notes on its canvas, at the width it has now: a pitched part's as a piano roll, the drums' as hits. */
    function drawNotes() {
        if (song === null || region.hidden) return;
        const scale = window.devicePixelRatio || 1;
        const seconds = song.view.seconds;
        for (const [r, { part, notes }] of rows.entries()) {
            const canvas = grid.querySelectorAll("canvas.map-notes")[r];
            const { width, height } = canvas.getBoundingClientRect();
            if (width === 0 || height === 0) continue;
            canvas.width = Math.round(width * scale);
            canvas.height = Math.round(height * scale);
            const context = canvas.getContext("2d");
            context.scale(scale, scale);
            context.fillStyle = `hsl(${hueOf(part)} 65% 48%)`;
            if (notes.length === 0) continue;
            const [low, high] = notes.reduce(([low, high], x) => [Math.min(low, x.pitch), Math.max(high, x.pitch)], [127, 0]);
            const span = high - low + 1;
            const inset = 3;
            const step = (height - 2 * inset) / span;
            const tall = Math.max(step, 1.5);
            for (const note of notes) {
                const x = (width * note.start) / seconds;
                // a drum's hit as a tick, however long its note is written
                const wide = part === "drum" ? 1.5 : Math.max((width * (note.end - note.start)) / seconds, 1);
                const y = inset + (high - note.pitch) * step + (step - tall) / 2;
                context.globalAlpha = 0.45 + (0.55 * note.velocity) / 127;
                context.fillRect(x, y, wide, tall);
            }
        }
    }

    // --- the detail of what is selected ------------------------------------------------------------------------------------

    /**
     *     What the detail shows of the selection: the parts, their span of the song and the appearance it is, if one. A cell
     *     its part over its section, a section every part that plays in it, a part's row the part over the whole song, and
     *     the song every part.
     */
    function detailOf() {
        const view = song.view;
        const whole = { start: 0, end: view.seconds, appearance: null };
        if (selected.kind === "corner" || selected.kind === "ghost") return { ...whole, parts: rows };
        if (selected.kind === "row") return { ...whole, parts: [rows[selected.row]] };
        const appearance = view.appearances[selected.column];
        const parts = selected.kind === "cell" ? [rows[selected.row]] : rows.filter((x) => appearance.plays.includes(x.part));
        return { start: appearance.start, end: appearance.end, appearance, parts };
    }

    /** A bar pattern's letter, A for the first. */
    const letterOf = (index) => String.fromCharCode(65 + (index % 26));

    /** The bar strip and the head of the detail, for what is selected; its notes drawn (drawDetail). */
    function showDetail() {
        if (song === null || selected === null) return;
        const shown = detailOf();
        detailSpan = shown;
        const label = selected.kind === "corner" || selected.kind === "ghost" ? "Song" : selected.kind === "row" ? PART_NAMES[shown.parts[0].part]
            : selected.kind === "cell" ? `${PART_NAMES[shown.parts[0].part]}, ${roleLabel(shown.appearance.role)}` : roleLabel(shown.appearance.role);
        detailHead.textContent = label;

        // a box for each bar of the section, by its pattern's letter where a part is selected that has patterns, else by
        // its number, every bar of a letter looking alike
        const appearance = shown.appearance;
        const letters = selected.kind === "cell" ? appearance.letters?.[shown.parts[0].part] : undefined;
        const boxes = appearance === null ? [] : Array.from({ length: appearance.barCount }, (_, i) => {
            const letter = letters?.[i];
            const box = html("div", "map-bar", letter === undefined ? String(i + 1) : letterOf(letter));
            box.setAttribute("role", "option");
            box.setAttribute("aria-selected", "false");
            box.setAttribute("aria-label", letter === undefined ? `Bar ${i + 1}` : `Bar ${i + 1}, pattern ${letterOf(letter)}`);
            box.tabIndex = i === 0 ? 0 : -1;
            if (letter !== undefined) {
                box.dataset.letter = letterOf(letter);
                box.style.setProperty("--letter-hue", String((200 + letter * 67) % 360));
                box.classList.add("lettered");
            }
            const { start, end } = barSpan(appearance, i);
            box.style.left = `${(100 * (start - appearance.start)) / (appearance.end - appearance.start)}%`;
            box.style.width = `${(100 * (end - start)) / (appearance.end - appearance.start)}%`;
            box.addEventListener("click", () => {
                barBoxes()[barAt].tabIndex = -1;
                barAt = i;
                box.tabIndex = 0;
                selectBar(i);
            });
            box.addEventListener("dblclick", () => playFrom(start));
            return box;
        });
        barStrip.replaceChildren(...boxes);
        barStrip.hidden = boxes.length === 0;
        detail.classList.toggle("has-bars", boxes.length > 0);
        drawDetail();
    }

    /**
     *     Draws the detail's notes: one part's large, a pitched part's as a piano roll, a row a pitch, the drums' as a grid,
     *     a row a drum played, a hit a mark; several parts each in a band of its own; the bars ruled under them, a section's
     *     start more strongly over the whole song.
     */
    function drawDetail() {
        if (song === null || region.hidden || detailSpan === null) return;
        const scale = window.devicePixelRatio || 1;
        const { width, height } = detailCanvas.getBoundingClientRect();
        if (width === 0 || height === 0) return;
        detailCanvas.width = Math.round(width * scale);
        detailCanvas.height = Math.round(height * scale);
        const context = detailCanvas.getContext("2d");
        context.scale(scale, scale);
        const { start, end, parts } = detailSpan;
        const x = (seconds) => (width * (seconds - start)) / (end - start);
        const ink = getComputedStyle(region).getPropertyValue("--border").trim() || "#888";

        context.fillStyle = ink;
        context.globalAlpha = 0.6;
        for (const at of song.view.bars) if (at > start + 1e-6 && at < end - 1e-6) context.fillRect(Math.round(x(at)), 0, 1, height);
        context.globalAlpha = 1;
        for (const a of song.view.appearances) if (a.start > start + 1e-6 && a.start < end - 1e-6) context.fillRect(Math.round(x(a.start)) - 1, 0, 2, height);

        let drawn = 0;
        const band = height / Math.max(parts.length, 1);
        parts.forEach(({ part, notes }, i) => {
            const shown = notes.filter((n) => n.start >= start - 1e-6 && n.start < end - 1e-6);
            drawn += shown.length;
            const top = i * band + (parts.length > 1 ? 1 : 0);
            const bottom = (i + 1) * band - (parts.length > 1 ? 1 : 0);
            if (parts.length > 1 && i > 0) {
                context.fillStyle = ink;
                context.fillRect(0, Math.round(i * band), width, 1);
            }
            if (shown.length === 0) return;
            // the rows: every pitch from the lowest to the highest, or the drums each one played
            const pitches = part === "drum" ? [...new Set(shown.map((n) => n.pitch))].sort((p, q) => q - p) : null;
            const [low, high] = shown.reduce(([l, h], n) => [Math.min(l, n.pitch), Math.max(h, n.pitch)], [127, 0]);
            const count = pitches === null ? high - low + 1 : pitches.length;
            const inset = Math.min(DETAIL_INSET, (bottom - top) / 4);
            const step = (bottom - top - 2 * inset) / count;
            const rowOf = (pitch) => (pitches === null ? high - pitch : pitches.indexOf(pitch));
            const tall = Math.max(Math.min(step - (step > 4 ? 1 : 0), 14), 1);
            context.fillStyle = `hsl(${hueOf(part)} 65% 48%)`;
            for (const note of shown) {
                const left = x(note.start);
                const wide = part === "drum" ? Math.min(Math.max(tall, 2), 5) : Math.max(x(note.end) - left, 1.5);
                const y = top + inset + rowOf(note.pitch) * step + (step - tall) / 2;
                context.globalAlpha = 0.45 + (0.55 * note.velocity) / 127;
                context.fillRect(left, y, wide, tall);
            }
            context.globalAlpha = 1;
        });
        // how many notes it shows, which a test reads
        detail.dataset.notes = String(drawn);
    }

    /** Each cell's notes as one text, by its part and its appearance's identity, the tail's by its place in it, times from the appearance's start. */
    function hashesOf(view) {
        const hashes = new Map();
        for (const { part, notes } of rows) {
            view.appearances.forEach((x, c) => {
                const inside = notes.filter((n) => n.start >= x.start - 1e-6 && n.start < x.end - 1e-6);
                hashes.set(`${part}|${columnKeys[c]}`, inside.map((n) => `${n.pitch},${(n.start - x.start).toFixed(2)},${(n.end - n.start).toFixed(2)},${n.velocity}`).join(";"));
            });
        }
        return hashes;
    }

    // --- what is selected, in words ---------------------------------------------------------------------------------------

    /** A section's role as a label says it, "Chorus", "Pre-chorus". */
    const roleLabel = (role) => capitalised(ROLE_NAMES[role] ?? role);

    /**
     *     A section's name for what of it is selected: "every chorus (3 times; from the 2nd)" for a section that plays more
     *     than once, by the one selected, else "the chorus".
     */
    function sectionName(appearance) {
        const times = song.view.appearances.filter((x) => x.id === appearance.id).length;
        const role = ROLE_NAMES[appearance.role] ?? appearance.role;
        return times > 1 ? `every ${role} (${times} times; from the ${ordinal(appearance.ordinal + 1)})` : `the ${role}`;
    }

    /** The Selected tab's lines for what is selected: where it is, its name, Play from here, its bar pattern, its export, and the song's values at the corner. */
    function showSelected() {
        if (song === null || selected === null) return;
        const view = song.view;
        const appearance = selectedAppearance() === null ? null : view.appearances[selected.column];
        const ghost = selected.kind === "ghost" ? idOf(selected.key) : null;
        const row = selected.kind === "cell" || selected.kind === "row" ? rows[selected.row] : null;
        const role = appearance?.role ?? (ghost === null ? null : roleOf(view.form, ghost));
        const crumbs = ["Song", ...(role === null ? [] : [roleLabel(role)]), ...(row === null ? [] : [PART_NAMES[row.part]])];
        const name = selected.kind === "corner" ? "The song"
            : selected.kind === "ghost" ? `${capitalised(nameOf(view.form, ghost))} (dropped)`
            : selected.kind === "row" ? `${PART_NAMES[row.part]}, whole song`
            : selected.kind === "cell" ? `${PART_NAMES[row.part]} in ${sectionName(appearance)}`
            : capitalised(sectionName(appearance));

        const lines = [];
        const how = howItWorks();
        if (how !== null) lines.push(how);
        const where = html("nav", "map-crumbs", crumbs.join(" › "));
        where.setAttribute("aria-label", "Where");
        lines.push(where);
        const title = html("div", "map-selected-title");
        title.append(html("h3", "map-selected-name", name));
        if (appearance !== null) {
            const button = html("button", "map-from-here", "▶ Play from here");
            button.type = "button";
            button.disabled = !isReady;
            button.addEventListener("click", () => playFromHere());
            title.append(button);
        }
        if (ghost !== null) {
            const button = html("button", "map-put-back", "Put back");
            button.type = "button";
            button.addEventListener("click", () => putBackIt(ghost));
            title.append(button);
        }
        lines.push(title);
        if (selected.kind === "block") lines.push(orderActions(idOf(columnKeys[selected.column])));
        const address = addressOf(selected);
        if (address !== null) lines.push(takeLine(address, selected.kind === "block"));

        const letters = selected.kind === "cell" ? appearance.letters?.[row.part] : undefined;
        if (letters !== undefined) {
            const pattern = html("div", "map-selected-row");
            pattern.append(html("h4", null, "The bar pattern"), html("p", "map-letters", letters.map(letterOf).join(" ")));
            lines.push(pattern);
        }
        if (selected.kind === "corner") {
            const values = html("dl", "map-values");
            for (const { name: key, value } of song.values) values.append(html("dt", null, key), html("dd", null, value));
            lines.push(values);
        }
        if (row !== null) {
            const exporting = html("button", "map-export", `${PART_NAMES[row.part]}, whole song (.mid)`);
            exporting.type = "button";
            exporting.title = `Download ${PART_NAMES[row.part].toLowerCase()} alone over the whole song, as a MIDI file`;
            exporting.addEventListener("click", () => exportPart(row));
            lines.push(exporting);
        }
        selectedPanel.replaceChildren(...lines);
    }

    /** "How this works", at the top of Selected until it is dismissed, which is remembered for the lines it had. */
    function howItWorks() {
        try {
            if (localStorage.getItem(HOW_KEY) === HOW_PHASE) return null;
        } catch {
            // a browser that keeps nothing shows it every time
        }
        const box = html("div", "map-how");
        const coarse = window.matchMedia("(pointer: coarse)").matches;
        box.append(
            html("h4", null, "How this works"),
            html("p", null, `${coarse ? "Use a section's ⋯ to move it" : "Drag a section to move it, or use its ⋯"}. On the lane, Delete drops it. Every change is listed in Changes and can be undone. Nothing here changes other songs.`),
            html("p", null, "⚄ plays another take of what you select."),
        );
        const dismiss = html("button", "map-how-dismiss", "✕");
        dismiss.type = "button";
        dismiss.setAttribute("aria-label", "Dismiss How this works");
        dismiss.addEventListener("click", () => {
            try {
                localStorage.setItem(HOW_KEY, HOW_PHASE);
            } catch {
                // kept for this view only
            }
            box.remove();
        });
        box.append(dismiss);
        return box;
    }

    /** A rule the song played a value of yours otherwise by, where it applies: the intro's, the last repeat's, the length's. */
    const overriddenOf = (what) => (song?.view.edits?.overridden ?? []).filter((x) => x.what === what).map((x) => x.rule);

    /** Whether the song plays its last section twice, a tail past its order that is no fade. */
    const playsTwice = (view) => view.appearances.some((x) => identityOf(view.form, x) === null) && !["fade", "strip"].includes(view.ending.kind);

    /**
     *     The order's actions on a block: "The 2nd chorus: [Move earlier · Shift+←] [Move later · Shift+→] [Add another
     *     chorus · N] [Drop · Delete]", the moves disabled at the ends and Drop on the only block that plays; the first's The
     *     intro plays, the last's The last chorus plays twice.
     */
    function orderActions(id) {
        const form = formNow();
        const view = song.view;
        const { index, count } = placeOf(id);
        const group = html("div", "map-order");
        group.setAttribute("role", "group");
        const label = `${capitalised(nameOf(form.base, id))}:`;
        group.setAttribute("aria-label", `${label} its place in the order`);
        group.append(html("span", "map-order-name", label));
        const action = (text, keys, shortcut, run, disabled, why = "") => {
            const button = html("button", "map-order-action", text);
            button.type = "button";
            button.append(html("span", "map-key", ` · ${keys}`));
            button.lastChild.setAttribute("aria-hidden", "true");
            button.setAttribute("aria-keyshortcuts", shortcut);
            button.disabled = disabled;
            if (why !== "") button.title = why;
            button.addEventListener("click", run);
            return button;
        };
        const role = ROLE_NAMES[roleOf(form.base, id)] ?? "section";
        group.append(
            action("Move earlier", "Shift+←", "Shift+ArrowLeft", () => moveBy(id, -1), index <= 0),
            action("Move later", "Shift+→", "Shift+ArrowRight", () => moveBy(id, 1), index < 0 || index >= count - 1),
            action(`Add another ${role}`, "N", "N", () => addAnotherOf(id), index < 0),
            action("Drop", "Delete", "Delete", () => dropIt(id), index < 0 || count <= 1, count <= 1 ? "A song needs one section" : ""),
        );
        if (count <= 1) {
            const why = html("p", "map-note", "A song needs one section");
            group.append(why);
        }
        const toggle = (text, isOn, onChange, notes) => {
            const line = html("label", "map-switch");
            const box = document.createElement("input");
            box.type = "checkbox";
            box.checked = isOn;
            box.addEventListener("change", () => onChange(box.checked));
            line.append(box, ` ${text}`);
            group.append(line);
            for (const note of notes) group.append(html("p", "map-note", note));
        };
        const introKind = form.intro === false ? form.base.intro : view.intro.kind;
        if (index === 0 && INTRO_NAMES[introKind] !== undefined) toggle(INTRO_NAMES[introKind], form.intro !== false, (isOn) => switchOff("intro", !isOn), overriddenOf("intro"));
        if (index === count - 1 && index >= 0 && (form.lastRepeat === false || playsTwice(view))) {
            const last = lastRole(form);
            toggle(`The last ${last} plays twice`, form.lastRepeat !== false, (isOn) => switchOff("lastRepeat", !isOn, last), overriddenOf("lastRepeat"));
        }
        return group;
    }

    /**
     *     The Changes tab: a pinned offer while one stands (Keep the sections); In this song, sections kept or your order, its
     *     lines each with its ✕, Restore the song's order and Let the sections change, then your takes in the order's
     *     sequence, each selecting its target and with its ✕; what was not applied, by its reason, each with its ✕; none,
     *     the song as RMG made it. Its count in its tab, sections kept not among it.
     */
    function showChanges() {
        if (song === null) return;
        const form = getForm();
        const takes = getTakes();
        const unused = unusedLinesOf(getUnused());
        const { lines, notApplied } = linesOf(form);
        // the takes the song plays, by the place their section first plays, and those of a section it plays nowhere now
        const firstOf = (take) => sectionOf(take.section).columns[0] ?? -1;
        const applied = takes.filter((x) => firstOf(x) >= 0).sort((a, b) => firstOf(a) - firstOf(b) || (a.part === null ? -1 : b.part === null ? 1 : ROW_PARTS.indexOf(a.part) - ROW_PARTS.indexOf(b.part)));
        const takesSkipped = takes.filter((x) => firstOf(x) < 0);
        const isEdited = form !== null || takes.length > 0;
        const fromServer = (song.view.edits?.notApplied ?? []).filter((x) => x.edit !== "take");
        const serverSkipped = isEdited ? fromServer : [];
        const count = lines.length + notApplied.length + serverSkipped.length + unused.length + takes.length;
        changesTab.textContent = `Changes (${count})`;
        const parts = [];
        const remove = (text, run) => {
            const button = html("button", "map-remove", "✕");
            button.type = "button";
            button.setAttribute("aria-label", `Remove ${text}`);
            button.title = `Remove ${text}`;
            button.addEventListener("click", run);
            return button;
        };
        if (offer !== null) {
            const pinned = html("section", "map-offer");
            const keep = html("button", "map-keep-sections", "Keep the sections");
            keep.type = "button";
            const kept = offer;
            keep.addEventListener("click", () => keepSections(kept));
            pinned.append(html("p", null, "The sections may change now."), keep);
            parts.push(pinned);
        }
        if (!isEdited && unused.length === 0) {
            parts.push(html("p", "map-no-changes", "No changes: this is the song as RMG made it"));
        } else {
            const letThem = (text) => {
                const button = html("button", "map-let-sections", text);
                button.type = "button";
                button.addEventListener("click", () => letSectionsChange());
                return button;
            };
            if (isKept(form)) {
                const kept = html("section", "map-sections-kept");
                kept.append(html("p", null, "Sections kept: the song's length follows its sections"), letThem("Let the sections change"));
                parts.push(kept);
            }
            if (lines.length > 0) {
                const order = html("section", "map-order-row");
                order.append(html("h4", null, "Your order"), html("p", "map-order-text", `Order: yours. ${orderText(form)}`));
                const list = html("ul", "map-lines");
                for (const line of lines) {
                    const item = html("li", "map-line");
                    item.append(html("span", null, line.text), remove(line.text, () => removeLine(line)));
                    list.append(item);
                }
                order.append(list);
                for (const rule of overriddenOf("length")) order.append(html("p", "map-note", rule));
                const restore = html("button", "map-restore", "Restore the song's order");
                restore.type = "button";
                restore.addEventListener("click", () => restoreOrder());
                order.append(restore);
                if (song.view.hasTarget) order.append(letThem("Let the sections change (your order goes)"));
                parts.push(order);
            }
            if (applied.length > 0) {
                const inSong = html("section", "map-takes");
                inSong.append(html("h4", null, "In this song"));
                const list = html("ul", "map-lines");
                for (const take of applied) {
                    const text = `${takeName(take.section, take.part, take.role)}: ${takeText(take.take)}`;
                    const item = html("li", "map-line map-take-row");
                    const target = html("button", "map-take-target", text);
                    target.type = "button";
                    target.title = `Select ${lowered(takeName(take.section, take.part, take.role))}`;
                    target.addEventListener("click", () => selectTake(take));
                    item.append(target, remove(text, () => removeTake(take)));
                    list.append(item);
                }
                inSong.append(list);
                parts.push(inSong);
            }
            if (notApplied.length + serverSkipped.length + unused.length + takesSkipped.length > 0) {
                const skipped = html("section", "map-not-applied");
                skipped.append(html("h4", null, "Not applied"));
                const reasons = new Map();
                for (const x of notApplied) reasons.set(x.reason, [...(reasons.get(x.reason) ?? []), { text: x.text, run: () => removeLine(x) }]);
                for (const x of serverSkipped) reasons.set(x.reason, [...(reasons.get(x.reason) ?? []), { text: x.edit === "form" ? "your order" : x.edit, run: () => restoreOrder() }]);
                for (const take of takesSkipped) {
                    const reason = `the song has no ${ROLE_NAMES[take.role] ?? "such section"} now`;
                    const text = `${takeName(take.section, take.part, take.role)}: ${takeText(take.take)}`;
                    reasons.set(reason, [...(reasons.get(reason) ?? []), { text, run: () => removeTake(take) }]);
                }
                // what a link held that this version could not use, kept in the song's edits until taken out
                if (unused.length > 0) reasons.set(FROM_THE_LINK, unused.map((x) => ({ text: x.text, run: () => removeUnused(x) })));
                for (const [reason, items] of reasons) {
                    skipped.append(html("p", "map-reason", capitalised(reason)));
                    const list = html("ul", "map-lines");
                    for (const { text, run } of items) {
                        const item = html("li", "map-line");
                        item.append(html("span", null, text), remove(text, run));
                        list.append(item);
                    }
                    skipped.append(list);
                }
                parts.push(skipped);
            }
            // the song as it is now kept in So far beside the one changes go on in
            const copy = html("button", "map-save-copy", "Save a copy in So far");
            copy.type = "button";
            copy.addEventListener("click", () => saveCopy());
            parts.push(copy);
        }
        changesPanel.replaceChildren(...parts);
    }

    /** Downloads a part alone over the whole song: the song's file with its channels and the conductor's track only. */
    function exportPart({ part, channels }) {
        const file = keepChannels(song.file, new Set(channels));
        if (file === null) return;
        const url = URL.createObjectURL(new Blob([file], { type: "audio/midi" }));
        const link = document.createElement("a");
        link.href = url;
        link.download = `${song.fileName}-${part.replace(/[A-Z]/g, (x) => `-${x.toLowerCase()}`)}.mid`;
        link.click();
        setTimeout(() => URL.revokeObjectURL(url), 60_000);
    }

    /** Puts the map at the window's width under whatever is above it, and tells its parent where it starts, so that what sits beside that keeps clear of it. */
    function fit() {
        if (region.hidden) return;
        const parent = region.parentElement;
        if (parent === null) return;
        const width = document.documentElement.clientWidth;
        region.style.width = `${width - 2 * GUTTER}px`;
        region.style.marginLeft = `${GUTTER - parent.getBoundingClientRect().left}px`;
        parent.style.setProperty("--map-top", `${region.offsetTop}px`);
    }

    // the map at the window's width as the window changes, and what is above it, which moves it down; its notes drawn
    // again to the width they have
    let lastWidth = 0;
    const resized = new ResizeObserver(() => {
        fit();
        const width = lanes.getBoundingClientRect().width;
        if (width !== lastWidth) {
            lastWidth = width;
            drawNotes();
            drawDetail();
        }
    });
    window.addEventListener("resize", fit);

    return {
        element: region,
        get isOpen() {
            return !region.hidden;
        },
        open() {
            region.hidden = false;
            resized.observe(document.body);
            resized.observe(lanes);
            fit();
            drawNotes();
            drawDetail();
        },
        close() {
            region.hidden = true;
            resized.disconnect();
            region.parentElement?.style.removeProperty("--map-top");
        },
        /**
         *     Shows a song: its view (the server's), its notes (notes.js), its report (X-Song-Settings), its harmony
         *     (harmony.js), the values its bar shows, each a name and a value, each part's instrument, by its program, and its
         *     file and the name it is downloaded under, which a part's export is made from and named by. Focus and the
         *     selection stay where they were, as far as the song has them.
         */
        show({ view, notes, report, harmony, values, instruments, file, fileName, form = null, edit = null }) {
            const hadFocus = region.contains(document.activeElement)
                ? (blocksBox.contains(document.activeElement) ? "lane" : grid.contains(document.activeElement) ? "grid" : barStrip.contains(document.activeElement) ? "bars" : null)
                : null;
            closeMenu();
            sectionLane.classList.remove("is-remaking");
            // how many songs it has shown, which a test waits on
            region.dataset.shown = String(Number(region.dataset.shown ?? 0) + 1);
            const keysBefore = columnKeys;
            song = { view, file, fileName, values, form };
            const names = namesOf(view);
            let tails = 0;
            columnKeys = names.map((x) => (x.id === null ? `tail.${tails++}` : x.key));
            rows = rowsOf(view, report, notes, instruments);
            showSongBar(values);
            showOverview(view);
            showSections(view, names, form);
            showEnergy(view);
            showChords(view, harmony);
            showGrid(view, names);

            // the places that play otherwise than before the change, by their part and appearance, their top edges marked,
            // those but the ones the change was made to named, a part changed in every appearance of a section named once
            // ("drums in every chorus"); whether a take's own places play as they did; and where Hear it plays from
            const hashes = hashesOf(view);
            const changed = [];
            const isTake = edit !== null && edit.section !== undefined;
            let isTargetChanged = false;
            if (edit !== null && lastHashes !== null) {
                rows.forEach(({ part }, r) => columnKeys.forEach((key, c) => {
                    if (hashes.get(`${part}|${key}`) === lastHashes.get(`${part}|${key}`)) return;
                    cells[r][c].classList.add("is-changed");
                    const isTarget = isTake ? isTakeTarget(edit.section, edit.part, part, c) : key === edit.target;
                    if (isTarget) isTargetChanged = true;
                    else if (cells[r][c].dataset.plays === "true") changed.push({ part, column: c });
                }));
            }
            const others = [];
            const named = new Set();
            for (const { part, column } of changed) {
                const { section, role } = view.appearances[column];
                const group = `${part}|${section}`;
                if (named.has(group)) continue;
                const every = view.appearances.map((x, c) => c).filter((c) => view.appearances[c].section === section);
                const all = every.length > 1 && every.every((c) => changed.some((x) => x.part === part && x.column === c));
                if (all) {
                    named.add(group);
                    others.push(`${PART_NAMES[part].toLowerCase()} in ${reachOf(role, every.length)}`);
                } else others.push(`${PART_NAMES[part].toLowerCase()} in ${names[column].name}`);
            }
            const same = isTake && lastHashes !== null && !isTargetChanged;
            lastHashes = hashes;
            const columnOf = (key) => columnKeys.indexOf(key);
            const lastColumn = laneItems.findLast((x) => !x.isGhost)?.column;
            const hear = edit === null ? null
                : edit.join === "end" && lastColumn !== undefined ? barBefore(view, view.appearances[lastColumn].end)
                : edit.join !== null && columnOf(edit.join) >= 0 ? barBefore(view, view.appearances[columnOf(edit.join)].start)
                : edit.target !== null && columnOf(edit.target) >= 0 ? view.appearances[columnOf(edit.target)].start
                : null;

            // the same places as before, by what they are where the song has them, else by where they were; the one a change
            // of the order asked for, where it has it
            const was = selected ?? { kind: "corner" };
            const keyBefore = was.column === undefined ? null : keysBefore[was.column];
            const sameColumn = keyBefore === null ? -1 : columnOf(keyBefore);
            const lanes_ = laneItems.map((x) => x.element);
            let next = was;
            if (wanted !== null && wanted.key !== null && laneItems.some((x) => keyOf(x.id) === wanted.key)) {
                const index = laneItems.findIndex((x) => keyOf(x.id) === wanted.key);
                laneAt = index;
                next = laneSelection(laneItems[index]);
            } else if (was.kind === "ghost") {
                const index = laneItems.findIndex((x) => x.isGhost && keyOf(x.id) === was.key);
                next = index >= 0 ? was : { kind: "corner" };
                if (index >= 0) laneAt = index;
            } else if (was.column !== undefined) {
                next = { ...was, column: sameColumn >= 0 ? sameColumn : was.column };
                if (was.kind === "block" && blocks[next.column] == null) next = { kind: "corner" };
                if (next.kind === "block") laneAt = laneIndexOf(next.column);
            }
            const isLaneFocused = hadFocus === "lane" || (wanted?.hadFocus ?? false);
            wanted = null;
            laneAt = Math.min(laneAt, Math.max(laneItems.length - 1, 0));
            if (laneItems.length > 0) rove(lanes_, laneAt);
            gridAt = { row: Math.min(gridAt.row, rowHeads.length), column: Math.min(gridAt.column, heads.length) };
            gridElement(gridAt).tabIndex = 0;
            // the map opens with the song selected
            const fits = (next.column === undefined || next.column < heads.length) && (next.row === undefined || next.row < rowHeads.length);
            select(fits ? next : { kind: "corner" });
            if (loopAt !== null && loopAt >= view.appearances.length) loopAt = null;
            if (isLaneFocused && laneItems.length > 0) laneItems[laneAt].element.focus();
            if (hadFocus === "grid" || hadFocus === "bars") gridElement(gridAt).focus();
            showChanges();
            showBadges();
            lastWidth = 0;
            drawNotes();
            return { others, hear, same };
        },
        /** Shows your order as the page has it now, in Changes and Selected, before the song made by it comes. */
        refresh() {
            if (song === null) return;
            showChanges();
            showSelected();
            showBadges();
        },
        /** Whether a change can be taken back, and one taken back taken again. */
        setHistory({ canUndo, canRedo }) {
            undoing.disabled = !canUndo;
            redoing.disabled = !canRedo;
        },
        /** Shows the Changes tab, as an edited link opens it. */
        openChanges() {
            showTab(true);
        },
        /** Moves the playhead, over the lanes and the strip, to a time in the song. */
        tick(seconds) {
            if (song === null || region.hidden) return;
            const share = Math.min(Math.max(seconds / song.view.seconds, 0), 1);
            lanes.style.setProperty("--at", String(share));
            overview.style.setProperty("--at", String(share));
            // and over the detail, where its span has the time
            if (detailSpan !== null) {
                const inside = seconds >= detailSpan.start && seconds <= detailSpan.end;
                detailHeadPlay.hidden = !inside;
                detailTrack.style.setProperty("--at", String(inside ? (seconds - detailSpan.start) / (detailSpan.end - detailSpan.start) : 0));
            }
        },
        /** The span the loop plays, in seconds, while it is on and a section has been selected; none otherwise. */
        get loop() {
            if (!isLooping || song === null || loopAt === null) return null;
            const { start, end } = song.view.appearances[loopAt];
            return { start, end };
        },
        /** What the page's status line says, said again in the header. */
        say(text, isError, actions = []) {
            messageText.textContent = text;
            message.replaceChildren(messageText, ...actions.map(({ label, action }) => {
                const button = html("button", "map-message-action", label);
                button.type = "button";
                button.addEventListener("click", action);
                return button;
            }));
            message.classList.toggle("error", isError);
        },
        /** Whether the song plays, which Play shows as Pause. */
        setPlaying(isPlaying) {
            play.querySelector("path").setAttribute("d", isPlaying ? PAUSE_ICON : PLAY_ICON);
            play.setAttribute("aria-label", isPlaying ? "Pause" : "Play");
        },
        /** Whether the player has the song and a soundfont, which playing wants. */
        setReady(ready) {
            isReady = ready;
            play.disabled = !ready;
            stopping.disabled = !ready;
            showFromHere();
            for (const button of selectedPanel.querySelectorAll(".map-from-here")) button.disabled = !ready;
        },
    };
}
