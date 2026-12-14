import { DRUM_KITS, INSTRUMENT_FAMILIES } from "./instruments.js";
import { keepChannels } from "./midi-filter.js";
import { PARTS } from "./settings.js";
import { minutesAndSeconds } from "./text.js";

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

/** A section's role in words, as a name says it mid-sentence. */
const ROLE_NAMES = {
    free: "section", verse: "verse", preChorus: "pre-chorus", chorus: "chorus", bridge: "bridge", intro: "intro", outro: "outro", postChorus: "post-chorus",
};

/** Every role a colour of its own, apart from the parts', round the wheel; a free section's grey. */
const ROLE_HUES = { verse: 205, preChorus: 165, chorus: 25, bridge: 285, intro: 120, outro: 55, postChorus: 335 };

/** The intro before the first section, by its kind, as its bracket names it; none for a cold start. */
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

/** A part played with another as one, whose export takes the other's channels too: the riff and its twin. */
const PARTNERS = { riff: "riffTwin", riffTwin: "riff" };

/** How far the detail's notes keep from its edges, and each part's band from the next where it shows several. */
const DETAIL_INSET = 4;

/** The page's side of the window: what it leaves free of the map either side, as its body does. */
const GUTTER = 16;

/** 1st, 2nd, 3rd, 4th…, 11th, 12th, 13th, 21st. */
function ordinal(n) {
    const tens = n % 100;
    const suffix = tens >= 11 && tens <= 13 ? "th" : ["th", "st", "nd", "rd"][n % 10] ?? "th";
    return `${n}${suffix}`;
}

const capitalised = (text) => `${text[0].toUpperCase()}${text.slice(1)}`;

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

/**
 *     The map, its element placed by the page under the song panel, hidden until it is opened: <paramref name="playOrPause" />
 *     and <paramref name="stop" /> the song panel's own, and <paramref name="playFrom" /> plays the song from a time in it.
 */
export function createMap({ playOrPause, stop, playFrom }) {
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
    // what the status line says, while the map is open, which may be scrolled out of sight above it; only said there
    const message = html("p", "map-message");
    const header = html("div", "map-header");
    header.append(play, fromHere, stopping, looping, message);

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
    tabs.append(selectedTab);
    const selectedPanel = html("div", "map-selected");
    selectedPanel.id = "map-selected";
    selectedPanel.setAttribute("role", "tabpanel");
    selectedPanel.setAttribute("aria-labelledby", "map-selected-tab");
    inspector.append(tabs, selectedPanel);

    region.append(header, songBar, overview, lanes, detail, inspector);

    // --- what is shown, and selected ------------------------------------------------------------------------------------

    // the song shown: its view, its file, the name it is downloaded under and the values its bar shows
    let song = null;
    // the blocks of the lane, the grid's column heads, its row heads, its cells by row and column, its corner, and each
    // row's notes, which its canvas draws
    let blocks = [];
    let heads = [];
    let rowHeads = [];
    let cells = [];
    let corner = null;
    let rows = [];
    // the block the lane's focus is on, and the grid's place, its row and column, the corner 0 and 0: each one tab stop
    let laneAt = 0;
    let gridAt = { row: 0, column: 0 };
    // what is selected: the song (the corner), a section (a block or a column head), a part (a row head), or a part in a
    // section (a cell); its appearance, which Play from here plays from, where it has one
    let selected = null;
    let isReady = false;
    // the bar of the detail's strip selected, by its place in the section, none until one is; the bar strip's tab stop
    let bar = null;
    let barAt = 0;
    // whether the loop is on, and the section it plays, the last one selected
    let isLooping = false;
    let loopAt = null;
    // the detail's span of the song, which its playhead is placed along
    let detailSpan = null;

    /** The appearance selected, by its place in the song; none for the song or a part across it. */
    const selectedAppearance = () => (selected === null || selected.kind === "corner" || selected.kind === "row" ? null : selected.column);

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

    /** Moves the lane's focus, its one tab stop, to a block, selecting it. */
    function focusLane(index) {
        blocks[laneAt].tabIndex = -1;
        laneAt = index;
        blocks[index].tabIndex = 0;
        blocks[index].focus();
        select({ kind: "block", column: index });
        reveal();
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

    blocksBox.addEventListener("keydown", (event) => {
        if (song === null || blocks.length === 0) return;
        const last = blocks.length - 1;
        const moves = { ArrowLeft: laneAt - 1, ArrowRight: laneAt + 1, Home: 0, End: last };
        if (playingKey(event)) {
            event.preventDefault();
            return;
        }
        if (event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
        if (event.key in moves) {
            focusLane(Math.min(Math.max(moves[event.key], 0), last));
        } else if (event.key === "ArrowDown") {
            focusGrid({ row: 0, column: laneAt + 1 });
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
                focusLane(column - 1);
                return;
            } else next = gridAt;
        } else if (event.key === "Escape") {
            // a cell or a head goes back to the song, the corner; the corner stays
            if (row === 0 && column === 0) return;
            next = { row: 0, column: 0 };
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
            if (selected?.kind === "block") blocks[selected.column].focus();
            else gridElement(gridAt).focus();
        } else {
            return;
        }
        event.preventDefault();
    });

    // --- drawing a song ---------------------------------------------------------------------------------------------------

    /** Each appearance's name as the song made it, "the 2nd chorus", or "the bridge" for a role it plays once. */
    function namesOf(appearances) {
        const counts = new Map();
        for (const x of appearances) counts.set(x.role, (counts.get(x.role) ?? 0) + 1);
        const seen = new Map();
        return appearances.map((x) => {
            const n = (seen.get(x.role) ?? 0) + 1;
            seen.set(x.role, n);
            const role = ROLE_NAMES[x.role] ?? x.role;
            const isOnce = counts.get(x.role) === 1;
            return { name: isOnce ? `the ${role}` : `the ${ordinal(n)} ${role}`, label: isOnce ? capitalised(role) : `${capitalised(role)} ${n}` };
        });
    }

    function roleHue(element, role) {
        if (role in ROLE_HUES) element.style.setProperty("--hue", String(ROLE_HUES[role]));
        else element.classList.add("free");
    }

    function showSongBar(values) {
        songBar.replaceChildren(...values.map(({ name, value }) => {
            const chip = html("span", "map-chip");
            chip.setAttribute("role", "listitem");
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

    function showSections(view, names) {
        blocks = view.appearances.map((x, i) => {
            const block = html("div", "map-block", names[i].label);
            block.setAttribute("role", "option");
            block.setAttribute("aria-selected", "false");
            block.tabIndex = -1;
            block.dataset.role = x.role;
            block.dataset.start = String(x.start);
            const name = `${capitalised(names[i].name)}, ${minutesAndSeconds(x.start)} to ${minutesAndSeconds(x.end)}`;
            block.setAttribute("aria-label", name);
            block.title = `${name}, bars ${x.firstBar + 1} to ${x.firstBar + x.barCount}; energy ${x.energy >= 0 ? "+" : "−"}${Math.abs(x.energy).toFixed(1)} on the song's`;
            place(block, x.start, x.end, view.seconds);
            roleHue(block, x.role);
            block.addEventListener("click", () => {
                laneAt = i;
                rove(blocks, i);
                select({ kind: "block", column: i });
            });
            block.addEventListener("dblclick", () => playFrom(x.start));
            return block;
        });
        blocksBox.replaceChildren(...blocks);

        // the intro before the first section and the ending after the last, a bracket each, at the lane's ends, by its kind;
        // a click selects the block nearest it and a double-click plays from its start
        const spans = [
            { span: view.intro, name: INTRO_NAMES[view.intro.kind], kind: "intro", nearest: 0 },
            { span: view.ending, name: ENDING_NAMES[view.ending.kind], kind: "ending", nearest: blocks.length - 1 },
        ].filter((x) => x.name !== undefined && x.span.end > x.span.start && blocks.length > 0);
        brackets.replaceChildren(...spans.map(({ span, name, kind, nearest }) => {
            const bracket = html("div", `map-bracket ${kind}`, name);
            bracket.dataset.kind = span.kind;
            bracket.title = `${name}, ${minutesAndSeconds(span.start)} to ${minutesAndSeconds(span.end)}`;
            place(bracket, span.start, span.end, view.seconds);
            bracket.addEventListener("click", () => blocks[nearest].click());
            bracket.addEventListener("dblclick", () => playFrom(span.start));
            return bracket;
        }));
    }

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
            head.title = `${capitalised(names[i].name)}, ${minutesAndSeconds(x.start)}`;
            place(head, x.start, x.end, view.seconds);
            return head;
        });
        const headTrack = html("div", "map-track");
        headTrack.append(...heads);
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
        if (selected.kind === "corner") return { ...whole, parts: rows };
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
        const label = selected.kind === "corner" ? "Song" : selected.kind === "row" ? PART_NAMES[shown.parts[0].part]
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
        const row = selected.kind === "cell" || selected.kind === "row" ? rows[selected.row] : null;
        const crumbs = ["Song", ...(appearance === null ? [] : [roleLabel(appearance.role)]), ...(row === null ? [] : [PART_NAMES[row.part]])];
        const name = selected.kind === "corner" ? "The song"
            : selected.kind === "row" ? `${PART_NAMES[row.part]}, whole song`
            : selected.kind === "cell" ? `${PART_NAMES[row.part]} in ${sectionName(appearance)}`
            : capitalised(sectionName(appearance));

        const lines = [];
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
        lines.push(title);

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
        show({ view, notes, report, harmony, values, instruments, file, fileName }) {
            const hadFocus = region.contains(document.activeElement)
                ? (blocksBox.contains(document.activeElement) ? "lane" : grid.contains(document.activeElement) ? "grid" : barStrip.contains(document.activeElement) ? "bars" : null)
                : null;
            song = { view, file, fileName, values };
            const names = namesOf(view.appearances);
            rows = rowsOf(view, report, notes, instruments);
            showSongBar(values);
            showOverview(view);
            showSections(view, names);
            showEnergy(view);
            showChords(view, harmony);
            showGrid(view, names);

            // the same places as before, as far as this song has them
            laneAt = Math.min(laneAt, Math.max(blocks.length - 1, 0));
            if (blocks.length > 0) rove(blocks, laneAt);
            gridAt = { row: Math.min(gridAt.row, rowHeads.length), column: Math.min(gridAt.column, heads.length) };
            gridElement(gridAt).tabIndex = 0;
            // the map opens with the song selected
            const was = selected ?? { kind: "corner" };
            const fits = (was.column === undefined || was.column < heads.length) && (was.row === undefined || was.row < rowHeads.length);
            select(fits ? was : { kind: "corner" });
            if (loopAt !== null && loopAt >= view.appearances.length) loopAt = null;
            if (hadFocus === "lane" && blocks.length > 0) blocks[laneAt].focus();
            if (hadFocus === "grid" || hadFocus === "bars") gridElement(gridAt).focus();
            lastWidth = 0;
            drawNotes();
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
        say(text, isError) {
            message.textContent = text;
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
