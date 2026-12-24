import { DRUM_KITS, INSTRUMENT_FAMILIES } from "./instruments.js";
import { changesOf, DEFAULT_LANES, defaultLanes, SECTION_LANES, isKeyedByOption, isLaneEntry, isSameLaneValue, laneValue, optionKey, songLanes } from "./lanes.js";
import { listenButton } from "./listen.js";
import { keepChannels, keepRange } from "./midi-filter.js";
import {
    AT_EDGE, adjustmentAt, adjustmentAtY, adjustmentText, adjustmentY, defaultPlaying, DRAWN_WIDTH, laneDescription, laneValueText, linePath, neutralOf, PLAYING_HEIGHT, PLAYING_HIGHEST,
    PLAYING_LOWEST, playingKey as laneKey, playingKeyOf, playingLanes, pointsPath, quartersBetween, rangeText, roundedAdjustment, scaleOf, stemsPath, stepAt, stepsWithin,
    takesPoints, timeAfterQuarters,
} from "./playing.js";
import { PARTS } from "./settings.js";
import { partPlays, PARTS_VALUE, withPart } from "./song-values.js";
import { minutesAndSeconds } from "./text.js";
import {
    addAnother, capitalised, drop, identityOf, keyOf, laneOf, lineOf, move, nameOf, normalised, ordinal, orderText, putBack, rebuild, removeChange, ROLE_NAMES, roleOf,
    startForm, barBefore, barSpan,
} from "./order.js";
import {
    choicesOf, clamped, degreesEntry, degreesOf, deviceKey, deviceOf, drumRoles, drumStep, entryOf, firstSentence, instrumentChoice, instrumentLabel, isCellValue, isDevice, isEffect,
    isHeadValue, isInstrument, isLineValue, isPlays, isRhythm, isSectionValue, kindOf, moveWords, PLAYS, playsAs, readNumerals, rowOfSet, sectionValueEntries, sectionValueOf, servedDevices,
    servedLineValues, servedRows,
    bracketListAt, bracketListOf, isChoices, isDrumRole, isSamePlace, laneOf as pointsLane, OWN, pointsChoice, pointsOf, pointsOption, servedEntries, servedLanes, setAt, setOf, setPlaying, rhythmStep, subjectOf,
    subjectOfSet, withoutSets, withSet, wordsOf,
} from "./sets.js";
import {
    acrossName, appearanceOf, appearanceOfEdit, CONCERN_NAMES, CONCERNS, concernOfTake, coverOf, fillOfTake, hasDice, heardAt, isAcross, isSameAppearance, letterOfTake,
    lettersCovered, nextTake, reachOf, sectionsOf, sectionWord, stateAt, takeAt, takeText, targetName, withoutTake, withTake,
} from "./takes.js";

/**
 *     The song as a map, the page's editing view, in the whole window: a header that plays it, the song's values as a bar of
 *     chips, the whole song as a thin strip, its sections on a lane in the order they play, their energy and their chords
 *     under them, and a grid of the parts that play in it, a row each, a cell for each part in each section, its notes
 *     drawn in it and none where it rests; under them the detail of what is selected, its notes larger and its bars by
 *     their patterns, and what is selected said in words, with its part's export. It only shows the song the page has
 *     (app.js), from its view and its notes, and plays it through the page's player, looping a section where asked;
 *     nothing in it changes the song.
 */

/** A concern's take's badge's mark, before its take on its section's head: C for Chord changes, W for Who plays. */
const CONCERN_MARKS = { chords: "C", plays: "W" };

/** A concern's take as a block's ⋯ offers it. */
const CONCERN_TAKES = { chords: "Another take of the chord changes", plays: "Another take of who plays" };

/** Why the only block left playing cannot be dropped, as its ⋯'s Drop and Delete on it say. */
const ONE_SECTION = "Drop: a song needs one section";

/**
 *     Where your choice of lanes is kept in this browser: { shown, hidden, heights }, keys each, a value lane's its view key,
 *     a playing lane's "lane:<name>" or "lane:<name>:<part>", and a playing lane's height by its key.
 */
const LANES_KEY = "rmg.map.lanes";

/** Where the lanes the song opened with are kept while its tab is open, { song, keys }, so that a reload after an edit shows the same. */
const OPENED_KEY = "rmg.map.lanes.opened";

/** The lanes a song last opened with in this tab (OPENED_KEY), of no song where none are kept or they are not of their shape. */
function keptOpened() {
    try {
        const { song, keys } = JSON.parse(sessionStorage.getItem(OPENED_KEY));
        if (typeof song === "string" && Array.isArray(keys)) return { song, keys };
    } catch {
        // none
    }
    return { song: null, keys: [] };
}

/** Where the owners whose lanes are folded away are kept, a list of parts, and SONG_LANES for the song's and its sections'. */
const FOLDED_KEY = "rmg.map.lanes.folded";

/** The song's and its sections' lanes' owner, as a part is its own lanes'. */
const SONG_LANES = "song";

/** A section's energy's entry, which the Energy lane sets. */
const ENERGY = "section.energy";

/** How far a pointer goes over an amount's least to its most, in pixels, as it is dragged on its lane, whatever its lane's height. */
const AMOUNT_DRAG = 120;
// and how far, in pixels, before it is dragged: a step of an energy and more, as a click that slips edits nothing
const AMOUNT_FROM = 8;

/** How far a curve drawn on a playing lane may be from the points it is set as, in hundredths of the lane's axis (fewestPoints). */
const CURVE_WITHIN = 4;

/** How long after a letter the next one goes on the word that finds an option in a lane's values, in milliseconds (openValues). */
const TYPED_WITHIN = 1000;

// how near the edge of the lanes in sight a value or a curve drawn scrolls them, in pixels, and how far a frame, at the
// least and at the most
const EDGE = 8;
const EDGE_SLOWEST = 3;
const EDGE_FASTEST = 24;

/** How much a key on a playing lane's resize edge makes it taller or shorter, in pixels. */
const LANE_HEIGHT_STEP = 8;

/** The intro and the ending as a lane's cell names them, by the intro's kind; "the intro" for any other. */
const INTRO_WORDS = { countIn: "the count-in", hook: "the hook intro" };

/**
 *     Where a song's ending plays, { start, end }: its own span, or, where the song's order ends in a tail (the last section
 *     played again, <paramref name="tail" />, its appearances after the order), from the tail's start to the later of the
 *     two ends, as its bracket on the Sections lane and its cell in the lanes grid hold it.
 */
const endingSpan = (view, tail) => (tail.length === 0 ? { start: view.ending.start, end: view.ending.end }
    : { start: tail[0].start, end: Math.max(view.ending.end, tail.at(-1).end) });

/** How long, in milliseconds, typed numerals rest before what they make is said in the message line. */
const NUMERALS_SAID_AFTER = 300;

/** Whose a song value's box is, as its popover says it at the corner (daw §3, The corner's song values). */
const THIS_SONG_ONLY = "Override sets it for this song only; Composition sets it for every song.";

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

/** The lanes' scales, in pixels a second of the song, from the narrowest to the widest, − and + stepping along them. */
const SCALES = [4, 8, 16, 32, 64];

/** Where the lanes' scale is kept: one of the scales, or "fit" for the song's whole length in the window's room. */
const SCALE_KEY = "rmg.map.scale";

/** The scale kept in this browser, 16 pixels a second where none is or it is not one of the scales. */
function keptScale() {
    const kept = localStorage.getItem(SCALE_KEY);
    if (kept === "fit") return "fit";
    return SCALES.includes(Number(kept)) ? Number(kept) : 16;
}

/**
 *     Where the inspector's width is kept, docked beside the map, in pixels: no narrower than its rows read at, no wider
 *     than the window less the room the map keeps, 360 where none is, and a press of ← or → widening or narrowing it by a step.
 */
const INSPECTOR_KEY = "rmg.map.inspector";
const INSPECTOR_NARROWEST = 320;
const INSPECTOR_ROOM = 480;
const INSPECTOR_WIDTH = 360;
const INSPECTOR_STEP = 16;

/** The inspector's width kept in this browser, the default where none is; one that is not a number replaced by it, and said in the console. */
function keptInspectorWidth() {
    const kept = localStorage.getItem(INSPECTOR_KEY);
    if (kept === null) return INSPECTOR_WIDTH;
    if (kept.trim() !== "" && Number.isFinite(Number(kept))) return Number(kept);
    console.warn(`The inspector's width kept in this browser, "${kept}", is not a number: ${INSPECTOR_WIDTH} pixels in its place.`);
    localStorage.setItem(INSPECTOR_KEY, String(INSPECTOR_WIDTH));
    return INSPECTOR_WIDTH;
}

/**
 *     Your choice of lanes kept in this browser (LANES_KEY), read against the entries and the lanes the server serves: a key
 *     it does not know (<paramref name="isKnown" />) dropped, and a height that is not a number of pixels within a playing
 *     lane's bounds; one not of its shape replaced by none, and said in the console. Kept again where anything was dropped
 *     or replaced.
 */
function keptLanes(isKnown) {
    const none = { shown: [], hidden: [], heights: {} };
    const kept = localStorage.getItem(LANES_KEY);
    if (kept === null) return none;
    let read = null;
    try {
        read = JSON.parse(kept);
    } catch {
        // read as one not of its shape
    }
    const isKeys = (x) => Array.isArray(x) && x.every((y) => typeof y === "string");
    const isObject = (x) => typeof x === "object" && x !== null && !Array.isArray(x);
    if (!isObject(read) || !isKeys(read.shown) || !isKeys(read.hidden) || !isObject(read.heights)) {
        console.warn(`The lanes kept in this browser, ${JSON.stringify(kept)}, are not a choice of lanes: none in their place.`);
        localStorage.setItem(LANES_KEY, JSON.stringify(none));
        return none;
    }
    // heights a playing lane's alone, a value lane's height fixed
    const heights = Object.fromEntries(Object.entries(read.heights)
        .filter(([key, x]) => playingKeyOf(key) !== null && isKnown(key) && Number.isFinite(x) && x >= PLAYING_LOWEST && x <= PLAYING_HIGHEST));
    const known = { shown: read.shown.filter(isKnown), hidden: read.hidden.filter(isKnown), heights };
    if (JSON.stringify(known) !== JSON.stringify({ shown: read.shown, hidden: read.hidden, heights: read.heights })) localStorage.setItem(LANES_KEY, JSON.stringify(known));
    return known;
}

/** The owners whose lanes are folded away in this browser (FOLDED_KEY), none where it keeps none or something else. */
function keptFolded() {
    try {
        const kept = JSON.parse(localStorage.getItem(FOLDED_KEY) ?? "[]");
        return new Set(Array.isArray(kept) ? kept.filter((x) => typeof x === "string") : []);
    } catch {
        return new Set();
    }
}

/** How near the visible part's right edge the playhead comes, as a share of it, before the lanes follow it, and how far in from the left they put it. */
const FOLLOW_EDGE = 0.95;
const FOLLOW_AT = 0.25;

/** How much room a bar's number on the ruler takes, in pixels, which numbers no closer than that. */
const RULER_NUMBER_ROOM = 28;

/** How near a bar's start ← on the ruler goes to the bar before, in seconds. */
const BAR_BACK = 0.25;

/**
 *     How wide a canvas is drawn, in its own pixels, at most, its scale lowered along a lane longer than that: a long song
 *     at the widest scale, whose lane is wider than a browser draws a canvas.
 */
const CANVAS_WIDEST = 16384;

/** Where "How this works" was dismissed, by the phase whose lines it had. */
const HOW_KEY = "rmg.map.how";
const HOW_PHASE = "lanes";

/**
 *     The map, its element placed by the page under the song panel, hidden until it is opened, and the page then shows it
 *     alone: <paramref name="back" /> goes back to the song page, <paramref name="playOrPause" />
 *     and <paramref name="stop" /> the song panel's own, <paramref name="playFrom" /> plays the song from a time in it, and
 *     <paramref name="seekTo" /> puts it there, the cursor with it, playing on where it plays, as the seek bar does,
 *     <paramref name="putCursor" /> puts the cursor alone, the song playing on, and <paramref name="atCursor" /> says how
 *     near the cursor, in seconds, the playhead is still at it.
 *     The order and the takes are the page's: <paramref name="getForm" /> gives your order as the page has it now, null for
 *     the song's own, <paramref name="getTakes" /> your takes (takes.js), <paramref name="getSets" /> your set values (sets.js), <paramref name="getPoints" /> your lanes' point lists (sets.js, daw §5), kept apart from them,
 *     <paramref name="getValues" /> this song's own values (song-values.js), <paramref name="getUnusedValues" /> those a link held that this
 *     version cannot use, <paramref name="getUnusedTakes" /> and the takes, as they were, <paramref name="getUnusedSets" /> and the set values, <paramref name="getEvery" /> your settings for every song, each { key, text }, and
 *     <paramref name="letChoose" /> clears one of them, the song choosing it,
 *     <paramref name="getChoices" /> the genre choices the server lists, which name them, <paramref name="getSectionOptions" /> the values
 *     of a section's own the server lists (/api/songs/options), null until it has, <paramref name="getHeard" /> the takes of every
 *     state of the song's changes, which number the next take, <paramref name="change" /> takes them changed, with what
 *     the change did (its message, the appearance or the take it changed, and where a drop joined), <paramref name="undo" />
 *     and <paramref name="redo" /> step through the changes, <paramref name="getListen" /> says whether a part is muted
 *     and soloed on the page, { mute, solo }, which only the page hears, and <paramref name="toggleListen" /> presses one in
 *     or out, by "mute" or "solo", the parts panel's own, and <paramref name="tell" /> says something on the status line, with buttons where given ({ label, action }), and <paramref name="announce" /> for a while, never in place
 *     of an error it shows.
 */
export function createMap({
    back, playOrPause, stop, playFrom, seekTo, putCursor, atCursor, getForm, getTakes, getSets, getPoints, getValues, getEvery, letChoose, getChoices, getSectionOptions, getHeard, getUnused, getUnusedValues, getUnusedTakes,
    getUnusedSets, change, removeUnused, saveCopy, undo, redo, toggleUnedited, getListen, toggleListen, tell, announce,
}) {
    const region = html("section", "map");
    region.id = "map-region";
    region.setAttribute("aria-label", "Map of the song");
    region.hidden = true;

    // --- the header: back to the song page, the song, playing it, and what the page says ----------------------------------

    const leaving = html("button", "map-close", "← Song");
    leaving.type = "button";
    leaving.title = "Back to the song page (closes the editor)";
    leaving.addEventListener("click", () => back());
    // the song by the name the song panel shows, ✎ where it has changes of yours
    const name = html("span", "map-name");
    // where the song is, and its length, as the song panel says them
    const time = html("span", "map-time", "0:00 / 0:00");
    const play = iconButton("Play", PLAY_ICON, () => playOrPause());
    const fromHere = html("button", "map-from-here", "▶ Play from here");
    fromHere.type = "button";
    fromHere.title = "Play from the start of the section selected";
    fromHere.addEventListener("click", () => playFromHere());
    const stopping = iconButton("Stop", STOP_ICON, () => stop());
    stopping.classList.add("map-stop");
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
    // the song as RMG made it heard while it is pressed in, your changes kept for when it is not
    const unediting = html("button", "map-unedited", "Hear unedited");
    unediting.type = "button";
    unediting.title = "Hear the song as RMG made it, your changes kept (U)";
    unediting.setAttribute("aria-pressed", "false");
    unediting.setAttribute("aria-keyshortcuts", "U");
    unediting.addEventListener("click", () => toggleUnedited());
    // what the status line says, while the map is open, out of sight behind it; only said there, with its buttons
    const message = html("p", "map-message");
    const messageText = html("span", "map-message-text");
    message.append(messageText);
    // on a phone, Changes as a sheet over the parts list, and the switch of the section selected, which governs the list's takes
    const changesOpening = html("button", "map-phone-changes", "Changes (0)");
    changesOpening.type = "button";
    changesOpening.setAttribute("aria-expanded", "false");
    changesOpening.setAttribute("aria-controls", "map-inspector");
    changesOpening.addEventListener("click", () => openSheet(!region.classList.contains("is-sheet")));
    const phoneReach = html("div", "map-phone-reach");
    const header = html("div", "map-header");
    header.append(leaving, name, play, fromHere, stopping, time, undoing, redoing, unediting, changesOpening, looping, message, phoneReach);

    // --- the song's values, its whole length, its lanes and its parts ---------------------------------------------------

    const songBar = html("div", "map-song-bar");
    songBar.setAttribute("role", "list");
    songBar.setAttribute("aria-label", "The song");

    const overview = html("div", "map-overview");
    overview.setAttribute("aria-hidden", "true");
    const overviewSections = html("div", "map-overview-sections");
    // what the lanes below show of the song, all of it while they fit the width; a click scrolls them to its place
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
    // a pointer's alone, its row in the section's Values and its value lane the keys'
    energyLane.setAttribute("aria-hidden", "true");
    energyLane.append(html("div", "map-lane-head", "Energy"), energyTrack);

    const chordsTrack = html("div", "map-track");
    chordsTrack.setAttribute("role", "list");
    chordsTrack.setAttribute("aria-label", "Chords");
    const chordsLane = html("div", "map-lane map-chords");
    chordsLane.append(html("div", "map-lane-head", "Chords"), chordsTrack);

    const grid = html("div", "map-grid");
    grid.setAttribute("role", "grid");
    grid.setAttribute("aria-label", "Parts in each section, and their lanes");

    lanes.append(sectionLane, energyLane, chordsLane, grid, playhead);
    // the lanes as wide as the song is long at its scale, scrolled across, their heads staying on the left
    const scroller = html("div", "map-scroller");
    scroller.append(lanes);

    // the ruler over the lanes (daw §1): the bars by their numbers, the sections' starts by their names, the playhead, and
    // the cursor, where Play starts and Stop returns, while the playhead is elsewhere; a click, a drag or a key on it puts
    // the cursor there. Under the header as the page scrolls, while the lanes are in sight, its marks moved with them
    const rulerMarks = html("div", "map-ruler-marks");
    const rulerCursor = html("div", "map-ruler-cursor");
    rulerCursor.hidden = true;
    const rulerPlayhead = html("div", "map-ruler-playhead");
    const rulerContent = html("div", "map-ruler-content");
    rulerContent.append(rulerMarks, rulerCursor, rulerPlayhead);
    const rulerTrack = html("div", "map-ruler-track");
    rulerTrack.tabIndex = 0;
    rulerTrack.setAttribute("role", "slider");
    rulerTrack.setAttribute("aria-label", "Position");
    rulerTrack.setAttribute("aria-valuemin", "0");
    rulerTrack.setAttribute("aria-valuemax", "0");
    rulerTrack.setAttribute("aria-valuenow", "0");
    rulerTrack.title = "Click or drag to put the cursor there; ← → by bar, Home and End";
    rulerTrack.append(rulerContent);
    // its head the lanes' choice, Lanes ▾, saying how many of the song's change, which opens a list of them to tick
    const lanesCount = html("span", "map-lanes-count");
    const lanesButton = html("button", "map-lanes-button");
    lanesButton.type = "button";
    lanesButton.append("Lanes ▾", lanesCount);
    lanesButton.title = "Choose lanes";
    lanesButton.setAttribute("aria-haspopup", "dialog");
    lanesButton.setAttribute("aria-expanded", "false");
    const lanesAbout = html("span", null, "Choose lanes");
    lanesAbout.id = "map-lanes-about";
    lanesAbout.hidden = true;
    lanesButton.setAttribute("aria-describedby", lanesAbout.id);
    const rulerHead = html("div", "map-ruler-head");
    rulerHead.append(lanesButton, lanesAbout);
    const ruler = html("div", "map-ruler");
    ruler.append(rulerHead, rulerTrack);
    // the lanes' scale: half as wide, the song's whole length in the room, and twice as wide
    const narrower = html("button", "map-zoom-out", "−");
    narrower.type = "button";
    narrower.title = "Zoom out (−)";
    narrower.setAttribute("aria-label", "Zoom out");
    narrower.addEventListener("click", () => zoom(-1));
    const fitting = html("button", "map-fit", "Fit");
    fitting.type = "button";
    fitting.title = "Fit the whole song in the window (0)";
    fitting.setAttribute("aria-pressed", "false");
    fitting.addEventListener("click", () => setScale("fit"));
    const wider = html("button", "map-zoom-in", "+");
    wider.type = "button";
    wider.title = "Zoom in (+)";
    wider.setAttribute("aria-label", "Zoom in");
    wider.addEventListener("click", () => zoom(1));
    // the scroll row under the lanes (daw §2): the scale's buttons in its head, and in its track the lanes' bar, theirs hidden
    // (app.css), as wide as their tracks and kept in step with them, so that it scrolls only what it shows; the lanes are
    // scrolled by keys, so it is no stop of Tab's and nothing a screen reader is told of. On the window's bottom as the page
    // scrolls, while the lanes are in sight
    const scrollHead = html("div", "map-scroll-head");
    scrollHead.append(narrower, fitting, wider);
    const scrollContent = html("div", "map-scroll-content");
    const scrollBar = html("div", "map-scroll-bar");
    scrollBar.tabIndex = -1;
    scrollBar.setAttribute("aria-hidden", "true");
    scrollBar.append(scrollContent);
    const scrollRow = html("div", "map-scroll-row");
    scrollRow.append(scrollHead, scrollBar);
    // the ruler, the lanes and the scroll row together, so that the ruler stays under the header and the scroll row on the
    // window's bottom only as long as the lanes are in sight
    const lanesBox = html("div", "map-lanes-box");
    lanesBox.append(ruler, scroller, scrollRow);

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
    inspector.id = "map-inspector";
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
    // the sheet's way back to the parts list, on a phone
    const sheetClosing = html("button", "map-sheet-close", "Close Changes");
    sheetClosing.type = "button";
    sheetClosing.addEventListener("click", () => openSheet(false));
    inspector.append(sheetClosing, tabs, selectedPanel, changesPanel);
    // Esc closes the sheet from anywhere on the page
    document.addEventListener("keydown", (event) => {
        if (event.key !== "Escape" || !region.classList.contains("is-sheet")) return;
        event.preventDefault();
        openSheet(false);
    });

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

    // on a phone, under the lane in place of the lanes and the grid (interaction §7): the selected section's chords and its
    // parts, a row each
    const phoneList = html("div", "map-phone");

    // the song's bar, its whole length, the lanes and the detail, the inspector under them or, where the window is wide, beside them
    const main = html("div", "map-main");
    main.append(songBar, overview, lanesBox, phoneList, detail);
    // the inspector's width, where it is docked beside the map: a handle on its left edge, dragged or moved by ← and →
    const inspectorHandle = html("div", "map-inspector-handle");
    inspectorHandle.tabIndex = 0;
    inspectorHandle.setAttribute("role", "separator");
    inspectorHandle.setAttribute("aria-orientation", "vertical");
    inspectorHandle.setAttribute("aria-label", "Inspector width");
    inspectorHandle.setAttribute("aria-controls", "map-inspector");
    inspectorHandle.setAttribute("aria-valuemin", String(INSPECTOR_NARROWEST));
    const body = html("div", "map-body");
    body.append(main, inspectorHandle, inspector);
    region.append(header, body);

    // the inspector's width as it was set, which the window's own clamps where it is narrower
    let inspectorWidth = keptInspectorWidth();

    /** The inspector's width set as far as the window has room for it, its handle saying it; the width it is. */
    function showInspectorWidth() {
        const widest = Math.max(window.innerWidth - INSPECTOR_ROOM, INSPECTOR_NARROWEST);
        const width = Math.round(Math.min(Math.max(inspectorWidth, INSPECTOR_NARROWEST), widest));
        region.style.setProperty("--inspector", `${width}px`);
        inspectorHandle.setAttribute("aria-valuemax", String(widest));
        inspectorHandle.setAttribute("aria-valuenow", String(width));
        inspectorHandle.setAttribute("aria-valuetext", `${width} pixels`);
        return width;
    }

    /** Sets the inspector's width, within the window's room, and keeps it in this browser where <paramref name="isKept" />. */
    function setInspectorWidth(width, isKept) {
        inspectorWidth = width;
        inspectorWidth = showInspectorWidth();
        if (isKept) localStorage.setItem(INSPECTOR_KEY, String(inspectorWidth));
    }
    showInspectorWidth();
    window.addEventListener("resize", showInspectorWidth);

    // a drag of the handle sets the width under the pointer, kept once it is let go of; ← widens the inspector, on the
    // window's right, and → narrows it
    let inspectorDrag = null;
    inspectorHandle.addEventListener("pointerdown", (event) => {
        if (event.button !== 0) return;
        event.preventDefault();
        inspectorHandle.setPointerCapture(event.pointerId);
        inspectorDrag = { x: event.clientX, width: showInspectorWidth() };
    });
    inspectorHandle.addEventListener("pointermove", (event) => {
        if (inspectorDrag !== null) setInspectorWidth(inspectorDrag.width + inspectorDrag.x - event.clientX, false);
    });
    for (const type of ["pointerup", "pointercancel"]) {
        inspectorHandle.addEventListener(type, () => {
            if (inspectorDrag === null) return;
            inspectorDrag = null;
            setInspectorWidth(inspectorWidth, true);
        });
    }
    inspectorHandle.addEventListener("keydown", (event) => {
        if (event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
        const step = event.key === "ArrowLeft" ? INSPECTOR_STEP : event.key === "ArrowRight" ? -INSPECTOR_STEP : null;
        if (step === null) return;
        event.preventDefault();
        setInspectorWidth(showInspectorWidth() + step, true);
    });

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
    // each column's name, "the 2nd chorus", as its head says it
    let columnNames = [];
    // and its label, "Chorus 2", as its block on the lane shows it
    let columnLabels = [];
    // the selections whose switch is at This, the selected appearance alone, by their keys (switchKey); every other at Every
    const atThis = new Set();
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
    // the lanes' scale, pixels a second or "fit"; the width their tracks were laid out at, and the song's length then
    let scale = keptScale();
    let laid = { width: 0, seconds: 0 };
    // whether the song plays, and whether the lanes follow its playhead, until a scroll of yours; where the lanes were last
    // scrolled to by the map, which a scroll elsewhere is yours
    let isPlaying = false;
    let isFollowing = true;
    let scrolledTo = 0;
    // where the playhead is, a share of the song
    let playedShare = 0;
    // the last line that said a row is below the lanes (tellBelow)
    let toldBelow = null;
    // where the lanes last put the scroll row's bar, which a scroll of it elsewhere is yours
    let barScrolledTo = 0;
    // the cursor, the page's, null until one is put; where the playhead is; whether it is dragged along the ruler, which the
    // ticks leave alone until it is let go of; and the song's length and where it is, as the header says them
    let cursorAt = null;
    let playheadAt = 0;
    let isScrubbing = false;
    let total = "0:00";
    let elapsedShown = "0:00";
    // the frame the ruler's marks and the scroll row's bar are moved with the lanes in, once a scroll of them has come
    let scrollFrame = null;
    // whether the song shown is the one RMG made, heard while Hear unedited is pressed in, which a change is not compared with
    let isUnedited = false;
    // the song's changes of chord, each its chord, its key and where it starts, which the chords lane and a phone's list show;
    // and every change the file marks, of the chord, the tempo or the meter, each its tempo and meter, which a playing lane's
    // 16ths and beats are read by
    let chordChanges = [];
    let tempoChanges = [];
    // a phone's width, where the editing view is the parts list (interaction §7)
    const phone = window.matchMedia("(max-width: 759px)");
    // below 1280 px the inspector sits under the detail, where the window scrolls to its rows; at and above it is docked
    // beside the map and scrolls them itself
    const inspectorUnder = window.matchMedia("(max-width: 1279px)");

    /** How wide the lanes' heads are. */
    const headWidth = () => parseFloat(getComputedStyle(region).getPropertyValue("--head"));

    /** How wide the part of the lanes' tracks the window shows is: the scroller's, but its heads. */
    const visibleWidth = () => Math.max(scroller.clientWidth - headWidth(), 0);

    /** The pixels a second the scale is: its own, or for "fit" the song's whole length in the room. */
    const pixelsPerSecond = () => (scale === "fit" ? visibleWidth() / song.view.seconds : scale);

    /** Scrolls the lanes so that a place along their tracks, in pixels, is at the visible part's left edge, as the map's own scroll. */
    function scrollLanes(x) {
        scroller.scrollLeft = Math.min(Math.max(x, 0), scroller.scrollWidth - scroller.clientWidth);
        scrolledTo = scroller.scrollLeft;
        showWindow();
        showScrolled();
    }

    /** The lanes' playhead hidden where they are scrolled past it, by more than a scroll's rounding, as it would show between their heads. */
    function showPlayheadInSight() {
        lanes.classList.toggle("is-past-playhead", playedShare * laid.width < scroller.scrollLeft - 1);
    }

    /** The ruler's marks moved across with the lanes, as far as they are scrolled, and the scroll row's bar put where they are. */
    function showScrolled() {
        rulerContent.style.transform = `translateX(${-scroller.scrollLeft}px)`;
        showPlayheadInSight();
        if (Math.abs(scrollBar.scrollLeft - scroller.scrollLeft) > 1) scrollBar.scrollLeft = scroller.scrollLeft;
        barScrolledTo = scrollBar.scrollLeft;
    }

    /**
     *     The ruler's marks for the song at the lanes' width: a bar's number at its start, as many as there is room for, by
     *     every one, every 2nd, 4th and so on, and a divider at each section's start, named where its name fits before the next.
     */
    function showRuler() {
        const { bars, seconds, appearances } = song.view;
        const width = laid.width;
        rulerContent.style.width = `${width}px`;
        const x = (time) => (time / seconds) * width;
        let step = 1;
        while (step < bars.length && (width / bars.length) * step < RULER_NUMBER_ROOM) step *= 2;
        let last = -Infinity;
        const numbers = [];
        bars.forEach((start, i) => {
            if (i % step !== 0 || x(start) - last < RULER_NUMBER_ROOM) return;
            last = x(start);
            const number = html("span", "map-ruler-bar", String(i + 1));
            number.style.left = `${last}px`;
            numbers.push(number);
        });
        const dividers = appearances.map((a) => {
            const divider = html("span", "map-ruler-section");
            divider.style.left = `${x(a.start)}px`;
            const name = html("span", "map-ruler-name", capitalised(ROLE_NAMES[a.role] ?? a.role));
            name.style.width = `${Math.max(x(a.end) - x(a.start) - 4, 0)}px`;
            divider.append(name);
            return divider;
        });
        rulerMarks.replaceChildren(...dividers, ...numbers);
        // a name that does not fit its section is left out, rather than cut
        for (const name of rulerMarks.querySelectorAll(".map-ruler-name")) name.hidden = name.scrollWidth > name.clientWidth;
        showScrolled();
        showPosition();
        showCursor();
    }

    /** A time in the song as the ruler's value says it: "1:05, bar 33". */
    function positionText(seconds) {
        const index = Math.max(song.view.bars.findLastIndex((x) => x <= seconds + 1e-6), 0);
        return `${minutesAndSeconds(seconds)}, bar ${index + 1}`;
    }

    /** The ruler's value, the cursor's, its start where none is put: set as the cursor is moved, never by the ticks. */
    function showPosition() {
        if (song === null) return;
        const at = cursorAt ?? 0;
        rulerTrack.setAttribute("aria-valuemax", String(Math.round(song.view.seconds * 100) / 100));
        rulerTrack.setAttribute("aria-valuenow", String(Math.round(at * 100) / 100));
        rulerTrack.setAttribute("aria-valuetext", positionText(at));
    }

    /** The cursor's mark on the ruler, while the playhead is elsewhere. */
    function showCursor() {
        if (song === null) return;
        const share = cursorAt === null ? 0 : Math.min(Math.max(cursorAt / song.view.seconds, 0), 1);
        rulerContent.style.setProperty("--cursor", String(share));
        rulerCursor.hidden = cursorAt === null || Math.abs(playheadAt - cursorAt) < atCursor;
    }

    /** The playhead at a time, over the lanes, the overview, the ruler and the detail, the lanes following it while the song plays where <paramref name="follows" />. */
    function showPlayhead(seconds, follows) {
        const share = Math.min(Math.max(seconds / song.view.seconds, 0), 1);
        lanes.style.setProperty("--at", String(share));
        playedShare = share;
        showPlayheadInSight();
        overview.style.setProperty("--at", String(share));
        rulerContent.style.setProperty("--at", String(share));
        // the lanes following it while it plays, where it has left what they show or nears its right edge
        const x = share * laid.width;
        const visible = visibleWidth();
        if (follows && isPlaying && isFollowing && (x < scroller.scrollLeft || x > scroller.scrollLeft + FOLLOW_EDGE * visible)) scrollLanes(x - FOLLOW_AT * visible);
        // and over the detail, where its span has the time
        if (detailSpan !== null) {
            const inside = seconds >= detailSpan.start && seconds <= detailSpan.end;
            detailHeadPlay.hidden = !inside;
            detailTrack.style.setProperty("--at", String(inside ? (seconds - detailSpan.start) / (detailSpan.end - detailSpan.start) : 0));
        }
    }

    /** The time in the song under the pointer on the ruler. */
    function rulerTime(event) {
        const box = rulerTrack.getBoundingClientRect();
        return Math.min(Math.max((event.clientX - box.left + scroller.scrollLeft) / laid.width, 0), 1) * song.view.seconds;
    }

    /** The playhead and the header's time where the ruler is dragged to, the song playing on where it was until it is let go of. */
    function scrub(seconds) {
        showPlayhead(seconds, false);
        time.textContent = `${minutesAndSeconds(seconds)} / ${total}`;
    }

    /**
     *     Lays the lanes out at the scale: their tracks as wide as the song is long, never narrower than the room the window
     *     leaves, a time kept where it is in their visible part, <paramref name="kept" />'s ({ at, x }, the seconds and the
     *     pixels from its left edge), else the time at its left edge. Whether the width changed, which the notes are drawn
     *     again at.
     */
    function layOut(kept = null) {
        if (song === null || region.hidden) return false;
        const seconds = song.view.seconds;
        const room = visibleWidth();
        const { at, x } = kept ?? { at: laid.width > 0 ? (scroller.scrollLeft / laid.width) * laid.seconds : 0, x: 0 };
        const width = Math.floor(scale === "fit" ? room : Math.max(room, seconds * scale));
        const isChanged = width !== laid.width;
        laid = { width, seconds };
        lanes.style.width = `${headWidth() + width}px`;
        // the scroll row's bar as wide as the tracks, its track as wide as their visible part, so that both scroll as far
        scrollContent.style.width = `${width}px`;
        scrollLanes((at / seconds) * width - x);
        showRuler();
        showZoom();
        return isChanged;
    }

    /** The overview's window over the part of the song the lanes show. */
    function showWindow() {
        if (laid.width === 0) return;
        const share = (x) => `${(100 * Math.min(Math.max(x, 0), laid.width)) / laid.width}%`;
        window_.style.left = share(scroller.scrollLeft);
        window_.style.width = `calc(${share(scroller.scrollLeft + visibleWidth())} - ${share(scroller.scrollLeft)})`;
    }

    /** − and + where there is a scale further each way, Fit pressed while it is the scale. */
    function showZoom() {
        fitting.setAttribute("aria-pressed", String(scale === "fit"));
        if (song === null) return;
        const now = pixelsPerSecond();
        narrower.disabled = !SCALES.some((x) => x < now);
        wider.disabled = !SCALES.some((x) => x > now);
    }

    /** Sets the lanes' scale, kept in this browser, and lays them out at it, <paramref name="kept" /> where it is as layOut keeps it. */
    function setScale(next, kept = null) {
        scale = next;
        localStorage.setItem(SCALE_KEY, String(next));
        if (layOut(kept)) drawNotes();
        showZoom();
    }

    /**
     *     The next scale narrower (−1) or wider (1) than the one now, Fit's by the pixels a second it comes to, the cursor
     *     kept where it is in the lanes' visible part, or where it is out of it, the time at its middle.
     */
    function zoom(direction) {
        if (song === null) return;
        const now = pixelsPerSecond();
        const next = direction < 0 ? SCALES.findLast((x) => x < now) : SCALES.find((x) => x > now);
        if (next === undefined) return;
        const visible = visibleWidth();
        const left = scroller.scrollLeft;
        const cursor = cursorAt === null || laid.width === 0 ? null : (cursorAt / laid.seconds) * laid.width - left;
        const x = cursor !== null && cursor >= 0 && cursor <= visible ? cursor : visible / 2;
        setScale(next, { at: laid.width > 0 ? ((left + x) / laid.width) * laid.seconds : 0, x });
    }

    /** Scrolls the lanes, where a span of the song is out of their visible part, the least that brings it in, its start first. */
    function revealSpan(start, end) {
        const visible = visibleWidth();
        const [left, right] = [(start / laid.seconds) * laid.width, (end / laid.seconds) * laid.width];
        const at = scroller.scrollLeft;
        if (right - left > visible || left < at) scrollLanes(left);
        else if (right > at + visible) scrollLanes(right - visible);
        else scrollLanes(at);
    }

    /** The appearance selected, by its place in the song; none for the song, a part across it or a ghost. */
    const selectedAppearance = () => (selected === null || selected.kind === "corner" || selected.kind === "row" || selected.kind === "ghost" ? null : selected.column);

    /** Plays from the start of the section selected, or of its bar selected in the detail. */
    function playFromHere() {
        const at = selectedAppearance();
        if (song === null || at === null || !isReady) return;
        const appearance = song.view.appearances[at];
        playFrom(bar === null ? appearance.start : barSpan(song.view, appearance, bar).start);
    }

    function toggleLoop() {
        isLooping = !isLooping;
        looping.setAttribute("aria-pressed", String(isLooping));
    }

    function showFromHere() {
        fromHere.disabled = !isReady || selectedAppearance() === null;
    }

    /**
     *     The cursor put where a thing of the map clicked starts (daw §1): the playhead with it while the song is stopped or
     *     paused, so that Play starts from what was clicked; the cursor alone while it plays, playing on, Stop returning
     *     there. None from a click on a badge or a control inside the thing.
     */
    function placeAt(seconds, event) {
        if (song === null || !isReady) return;
        if (event.target.closest(".map-badge, .map-set-badge, .map-head-badges, button, input, select, textarea, label, a") !== null) return;
        if (isPlaying) putCursor(seconds);
        else seekTo(seconds);
    }

    /** Selects a thing of the map, marking it, and the column head of a cell selected. */
    function select(next) {
        for (const element of region.querySelectorAll(".is-selected")) {
            element.classList.remove("is-selected");
            if (element.hasAttribute("aria-selected")) element.setAttribute("aria-selected", "false");
        }
        selected = next;
        linkedRow = null;
        const marked = next.kind === "block" ? [blocks[next.column]]
            : next.kind === "ghost" ? [laneItems.find((x) => x.isGhost && keyOf(x.id) === next.key).element]
            : next.kind === "head" ? [heads[next.column]]
            : next.kind === "cell" ? [cells[next.row][next.column], heads[next.column]]
            : next.kind === "row" ? [rowHeads[next.row]]
            : [corner];
        // and a lane's cell it was selected by
        const lane = next.lane === undefined ? -1 : shownLanes.findIndex((x) => x.key === next.lane);
        if (lane >= 0 && cellOf(lane, next.laneColumn ?? next.column) !== undefined) marked.push(cellOf(lane, next.laneColumn ?? next.column));
        for (const element of marked) {
            element.classList.add("is-selected");
            element.setAttribute("aria-selected", "true");
        }
        // and a playing lane's point it was selected with
        markSelectedPoint();
        // the loop follows the section selected; a bar selected is of the selection it was selected in
        const at = selectedAppearance();
        if (at !== null) loopAt = at;
        // in view along the lanes, where it is a section's
        if (laid.width > 0 && next.kind === "ghost") {
            const ghostAt = laneItems.find((x) => x.element === marked[0]).at;
            revealSpan(ghostAt, ghostAt);
        } else if (laid.width > 0 && next.column !== undefined) revealSpan(song.view.appearances[next.column].start, song.view.appearances[next.column].end);
        else scrollLanes(scroller.scrollLeft);
        bar = null;
        barAt = 0;
        showFromHere();
        showDetail();
        showSelected();
        showReach();
    }

    /** Brings the first line of what is selected into view where it is below the window, at the widths it sits under the detail, for a selection made by the keys. */
    function reveal() {
        if (!inspectorUnder.matches) return;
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

    /** The grid's one tab stop, its own element or a lane's cell, every other's taken off. */
    function stopAt(element) {
        for (const x of grid.querySelectorAll("[tabindex='0']")) x.tabIndex = -1;
        element.tabIndex = 0;
        isInLanes = inLanes(element);
    }

    /** Whether an element is in one of the grid's boxes of lanes. */
    const inLanes = (element) => grid.contains(element) && element.closest(".map-value-lanes") !== null;

    /** Moves the grid's focus, its one tab stop, to a place, selecting what is there. The lanes stay in sight: the inspector under them is not scrolled to. */
    function focusGrid(at) {
        gridAt = at;
        const element = gridElement(at);
        stopAt(element);
        element.focus();
        select(gridSelection(at));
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
     *     section selected, L loops it, U hears the song unedited or edited again, read by where the key is, whatever the
     *     keyboard's layout.
     */
    function playingKey(event) {
        if (event.ctrlKey || event.metaKey || event.altKey) return false;
        if (event.code === "KeyL" && !event.shiftKey) {
            toggleLoop();
            return true;
        }
        if (event.code === "KeyU" && !event.shiftKey) {
            toggleUnedited();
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
    function settle(form, edits) {
        const before = getForm();
        const own = normalised(form);
        const editsBefore = getTakes().length + getSets().length + getPoints().length;
        if (edits === 0) return { form: own, note: own === null && isKept(before) && editsBefore > 0 ? "removed" : null };
        if (own !== null) return { form: own, note: null };
        if (song === null || !song.view.hasTarget) return { form: null, note: null };
        if (form !== null) return { form: keptOf(form), note: null };
        if (before !== null) return { form: keptOf(before), note: null };
        if (editsBefore === 0) return { form: startForm(song.view), note: "added" };
        return { form: null, note: null };
    }

    /**
     *     A change of the song made, its order, its takes, its set values, its point lists or its own values, those not given as they are: the page takes them and remakes the song, which selects
     *     <paramref name="select" />'s appearance when it comes; sections kept settled first but where the change is
     *     exactly what the user asked of them (Let the sections change, Keep the sections); a note of its own said after
     *     its message, before sections kept's; a take's or a set's section, part and appearance, none for every one, which
     *     its targets are by.
     */
    function commit({ form, takes, sets = getSets(), points = getPoints(), values = getValues(), every = null }, { message, target = null, targets = [target], join = null, select: next = null, section, part, at = null, fill = false, again, offer: offered = null, noteActions = [], isExact = false, note: own }) {
        const settled = isExact ? { form, note: null } : settle(form, takes.length + sets.length + points.length);
        const notes = [
            own,
            settled.note === "added" ? "The song's length now follows its sections." : settled.note === "removed" ? "Its sections are no longer kept: the song's length may change." : undefined,
        ].filter((x) => x !== undefined);
        const note = notes.length === 0 ? undefined : notes.join(" ");
        const actions = settled.note === "added" ? [{ label: "Let the sections change", action: () => letSectionsChange() }, ...noteActions] : noteActions;
        wanted = { key: next, hadFocus: blocksBox.contains(document.activeElement) };
        offer = offered;
        if (section === undefined) sectionLane.classList.add("is-remaking");
        else markRemaking(section, part, at, fill);
        change({ form: settled.form, takes, sets, points, values, every }, { message, target, targets, join, section, part, at, fill, again, note, noteActions: actions });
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
        if (index < 0) return;
        if (count <= 1) {
            tell(ONE_SECTION);
            return;
        }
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
        changed(next, { message: `Added another ${role}${after}, with small variations.`, target: keyOf(added), select: keyOf(added) });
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

    /** The column an appearance of a section plays in, by its ordinal and copy; -1 where the song plays it nowhere now. */
    const appearanceColumn = (section, at) => song.view.appearances.findIndex((x) => x.section === section && isSameAppearance(appearanceOf(x), at));

    /** An appearance's name, as its column's head says it, "the 2nd chorus"; by its ordinal where the song plays it nowhere now. */
    function appearanceName(section, at, role) {
        const column = appearanceColumn(section, at);
        return column >= 0 ? columnNames[column] : `the ${ordinal(at.ordinal + 1)} ${sectionWord(role)}`;
    }

    /**
     *     A take's target in words: "Drums in every verse", "Chorus"; by the role the take keeps where the song plays the
     *     section nowhere now; a bar pattern's with its letter, "Bass in the chorus, bar pattern B"; one appearance's by its
     *     name, "Drums in the 2nd verse"; a concern's by its name, "Chord changes in every chorus"; a part's across the song,
     *     "Drums across the song"; the fill's, "The fill into every chorus".
     */
    function takeName(section, part, role = null, letter = null, at = null, concern = null, fill = false) {
        if (section === null) return acrossName(PART_NAMES[part] ?? part);
        const known = sectionOf(section);
        const name = targetName(known.role ?? role, known.times, part, PART_NAMES[part] ?? part, at === null ? null : appearanceName(section, at, known.role ?? role), concern, fill);
        return letter === null ? name : `${name}, bar pattern ${letterOf(letter)}`;
    }

    /** Where an edit of a section plays, as a name says it: "every chorus", "the bridge", "the 2nd chorus". */
    function whereOf(edit) {
        const at = appearanceOfEdit(edit);
        const known = sectionOf(edit.section);
        return at === null ? reachOf(known.role ?? edit.role, known.times) : appearanceName(edit.section, at, known.role ?? edit.role);
    }

    /** A name as it reads mid-sentence: "drums in every verse". */
    const lowered = (text) => text.replace(/^[A-Z]/, (x) => x.toLowerCase());

    /**
     *     Where a selection takes its takes: a cell's part in its section, a section's every draw at its head or its block, a
     *     part across the song, of no section, at its row head; null for none. Each with the appearance it reaches alone where
     *     its switch is at This, else null, every appearance, and no concern, which a block's ⋯ and a concern's row name.
     */
    function addressOf(at) {
        if (song === null || at === null) return null;
        if (at.kind === "row") {
            const { part } = rows[at.row];
            return hasDice(part) ? { section: null, part, concern: null, column: null, role: null, at: null } : null;
        }
        const reach = (column) => (isThis(at) ? appearanceOf(song.view.appearances[column]) : null);
        if (at.kind === "cell") {
            const part = rows[at.row].part;
            const appearance = song.view.appearances[at.column];
            return hasDice(part) && appearance.plays.includes(part) ? { section: appearance.section, part, concern: null, column: at.column, role: appearance.role, at: reach(at.column) } : null;
        }
        if (at.kind === "head" || at.kind === "block") {
            const appearance = song.view.appearances[at.column];
            return { section: appearance.section, part: null, concern: null, column: at.column, role: appearance.role, at: reach(at.column) };
        }
        return null;
    }

    // --- the switch: every appearance, or this one ----------------------------------------------------------------------

    /** A selection's key the switch is remembered by: its part, none for a section's, and its column's identity. */
    const switchKey = (at) => `${at.kind === "cell" ? rows[at.row].part : ""}|${columnKeys[at.column]}`;

    /**
     *     Whether a selection offers the switch: a section, or a part in it that takes takes, or whose who plays or instrument
     *     the view offers, where it rests too, whose section plays more than once; the intro and the hook intro are no appearance,
     *     and the riff's twin has no dice.
     */
    function offersSwitch(at) {
        if (song === null || at === null || !["cell", "head", "block"].includes(at.kind)) return false;
        if (at.kind === "cell" && !(hasDice(rows[at.row].part) && song.view.appearances[at.column].plays.includes(rows[at.row].part))
            && !hasCellValues(at.column, rows[at.row].part, appearanceOf(song.view.appearances[at.column]))) return false;
        return sectionOf(song.view.appearances[at.column].section).times > 1;
    }

    /**
     *     Whether a selection's switch is at This, which its edits then reach alone: a value lane's selection by its own
     *     (reach), which the switch's memory does not keep, so that the block and the head keep theirs (daw §4, Selecting).
     */
    const isThis = (at) => offersSwitch(at) && (at.reach === undefined ? atThis.has(switchKey(at)) : at.reach === "this");

    /** The switch set at the selection, Every or This, the panel and the outline showing it; said where the selection has none. A value lane's selection's kept with it alone. */
    function setSwitch(isOn) {
        if (!offersSwitch(selected)) {
            tell("Every or this one is for a section that plays more than once, or a part in it");
            return;
        }
        if (selected.reach !== undefined) selected = { ...selected, reach: isOn ? "this" : "every" };
        else if (isOn) atThis.add(switchKey(selected));
        else atThis.delete(switchKey(selected));
        showSelected();
        showReach();
        markBars();
    }

    /** The switch's line, under the breadcrumbs: "Every chorus | This chorus (2nd of 3)", A toggling it in the grid. */
    function switchLine() {
        const appearance = song.view.appearances[selected.column];
        const { columns } = sectionOf(appearance.section);
        const word = sectionWord(appearance.role);
        const isOn = isThis(selected);
        const group = html("div", "map-reach");
        group.setAttribute("role", "group");
        group.setAttribute("aria-label", "What an edit reaches");
        const option = (text, isThisOne, focusKey) => {
            const button = html("button", "map-reach-option", text);
            button.type = "button";
            button.setAttribute("aria-pressed", String(isOn === isThisOne));
            button.setAttribute("aria-keyshortcuts", "A");
            button.title = `${text} (A)`;
            button.dataset.focusKey = focusKey;
            button.dataset.reach = isThisOne ? "this" : "every";
            button.addEventListener("click", () => setSwitch(isThisOne));
            return button;
        };
        group.append(
            option(`Every ${word}`, false, "reach:every"),
            option(`This ${word} (${ordinal(columns.indexOf(selected.column) + 1)} of ${columns.length})`, true, "reach:this"),
        );
        return group;
    }

    /** The outline, the reach: what the next edit reaches, every appearance of the section selected at Every, the one selected at This; a section's by their heads. */
    function showReach() {
        for (const element of grid.querySelectorAll(".is-reached")) element.classList.remove("is-reached");
        if (song === null || selected === null || (selected.kind !== "cell" && selected.kind !== "head")) return;
        // a cell's where it rests too, whose who plays its Values set
        const address = addressOf(selected) ?? playsAddress(selected);
        if (address === null) return;
        const columns = address.at === null ? sectionOf(address.section).columns : [address.column];
        for (const c of columns) (selected.kind === "cell" ? cells[selected.row][c] : heads[c]).classList.add("is-reached");
    }

    /** Where the bar selected in the detail takes its takes: its part's bar pattern, by its letter, in the cell's section; null where no bar of a part with patterns is. */
    function letterAddress() {
        if (song === null || selected?.kind !== "cell" || bar === null) return null;
        const address = addressOf(selected);
        const letter = address === null ? undefined : song.view.appearances[selected.column].letters?.[address.part]?.[bar];
        return letter === undefined ? null : { ...address, letter, bar };
    }

    /** Where the take keys and Remove act: the pattern of the bar selected, else the selection. */
    const keyAddress = () => letterAddress() ?? addressOf(selected);

    /** A take of the drums' fill into a column's appearance, its own before every appearance's; undefined for none. */
    function fillTakeInto(column) {
        const { section } = song.view.appearances[column];
        return takeAt(getTakes(), section, "drum", null, appearanceOf(song.view.appearances[column]), null, true) ?? takeAt(getTakes(), section, "drum", null, null, null, true);
    }

    /**
     *     The song's bars the drums' fill into a column's appearance spans, by the view's fills, from the bar it starts in to
     *     the appearance, the end left out; the bar before the appearance alone where no fill plays into it now but a take of
     *     yours is of it, which a take may draw, so that it stays where it can be stepped back; null otherwise.
     */
    function fillBars(column) {
        const { fill, firstBar } = song.view.appearances[column];
        if (fill != null) return { start: fill.bar, end: Math.max(firstBar, fill.bar + 1) };
        return firstBar > 0 && fillTakeInto(column) !== undefined ? { start: firstBar - 1, end: firstBar } : null;
    }

    /** The column whose drums' fill spans a song's bar (fillBars); -1 for none. */
    const fillInto = (songBar) => song.view.appearances.findIndex((x, c) => {
        const bars = fillBars(c);
        return bars !== null && songBar >= bars.start && songBar < bars.end;
    });

    /** The column a song's bar is in; -1 for none. */
    const columnOfBar = (songBar) => song.view.appearances.findIndex((x) => songBar >= x.firstBar && songBar < x.firstBar + x.barCount);

    /** The key a fill's switch is remembered by, of its own: the appearance it leads into, by its column's identity. */
    const fillSwitchKey = (into) => `fill|${columnKeys[into]}`;

    /**
     *     Where the fill a bar selected of a Drums cell is in takes its takes: the drums' fill into the appearance it leads
     *     into, of every appearance of its section, or of that appearance alone where the fill's own switch is at This, which
     *     a section it leads into that plays more than once offers; null where no fill is in the bar.
     */
    function fillAddress() {
        if (song === null || selected?.kind !== "cell" || bar === null) return null;
        const address = addressOf(selected);
        if (address === null || address.part !== "drum") return null;
        const into = fillInto(song.view.appearances[selected.column].firstBar + bar);
        if (into < 0) return null;
        const target = song.view.appearances[into];
        const isThis_ = sectionOf(target.section).times > 1 && atThis.has(fillSwitchKey(into));
        return { section: target.section, part: "drum", concern: null, column: into, role: target.role, at: isThis_ ? appearanceOf(target) : null, fill: true };
    }

    /**
     *     The column a fill's take is heard in first: its appearance's, for one of one; else the first of its section's whose
     *     fill the bars show (fillBars); undefined for none.
     */
    function fillColumnOf(take) {
        if (appearanceOfEdit(take) !== null) {
            const column = appearanceColumn(take.section, appearanceOfEdit(take));
            return column >= 0 && fillBars(column) !== null ? column : undefined;
        }
        return sectionOf(take.section).columns.find((c) => fillBars(c) !== null);
    }

    /** The target cells of a take hatched while the song is made again. */
    function markRemaking(section, part, at, fill = false) {
        rows.forEach((row, r) => cells[r].forEach((cell, c) => {
            if (isTakeTarget(section, part, row.part, c, at, fill)) cell.classList.add("is-remaking");
        }));
    }

    /**
     *     Whether a part in a column is a take's: its section's, its part's or every part's, the riff's twin with the riff; in
     *     its one appearance where it is of one; a part's across the song in every column; the fill's the drums leading into
     *     its section and landing there.
     */
    function isTakeTarget(section, part, rowPart, column, at, fill = false) {
        const isPart = part === null || rowPart === part || (part === "riff" && rowPart === "riffTwin");
        if (section === null) return isPart;
        const isOf = (c) => {
            const appearance = song.view.appearances[c];
            return appearance?.section === section && (at === null || isSameAppearance(appearanceOf(appearance), at));
        };
        return fill ? rowPart === "drum" && (isOf(column) || isOf(column + 1)) : isOf(column) && isPart;
    }

    /**
     *     What a broader take that covers an address is called: "From the chorus's take 2", "From the 2nd chorus's take 3", "From
     *     every chorus: take 2", "From the song's drums take 2".
     */
    function coveredLabel(cover, role, section) {
        if (cover.isAcross) return `From the song's ${PART_NAMES[cover.part].toLowerCase()} take ${cover.take}`;
        if (cover.part !== null || cover.concern !== null) return `From every ${sectionWord(role)}: take ${cover.take}`;
        return cover.appearance === null ? `From ${sectionsOf(role)} take ${cover.take}` : `From ${appearanceName(section, cover.appearance, role)}'s take ${cover.take}`;
    }

    /**
     *     Takes a take's state at an address, as one change, its message saying it: "Drums in every verse: take 3"; a take of
     *     a part or of a section taking with it the bar patterns' takes it covers, whose draws it changes, which its note
     *     says.
     */
    function changeTake(address, takes, text, again = undefined) {
        const { section, part, column, at } = address;
        const letter = address.letter ?? null;
        const concern = address.concern ?? null;
        const fill = address.fill ?? false;
        const covered = letter === null && !fill ? lettersCovered(getTakes(), section, part, at, concern) : [];
        const kept = takes.filter((x) => !covered.includes(x));
        commit({ form: getForm(), takes: kept }, {
            message: `${takeName(section, part, address.role, letter, at, concern, fill)}: ${text}${section === null && text.startsWith("take") ? acrossKept(kept, part) : ""}.`,
            target: columnKeys[column] ?? null,
            section,
            part,
            at,
            fill,
            again,
            note: covered.length === 0 ? undefined : coveredNote(covered, address, text.startsWith("take")),
        });
    }

    /**
     *     What a change of a part's or a section's take says of the bar patterns' takes it took with it: "Your take 3 of bar
     *     5's pattern was removed: another take of the bass replaces it. Undo brings it back."
     */
    function coveredNote(covered, { part, role }, isTake) {
        const by = part === null ? `the ${sectionWord(role)}` : `the ${PART_NAMES[part].toLowerCase()}${role === null ? " across the song" : ""}`;
        const replacing = `${isTake ? "another take of" : "the change of"} ${by}`;
        if (covered.length > 1) return `Your takes of ${covered.length} bar patterns were removed: ${replacing} replaces them. Undo brings them back.`;
        const [x] = covered;
        const pattern = part === null ? `bar ${x.bar + 1}'s ${PART_NAMES[x.part].toLowerCase()} pattern` : role === null ? `bar ${x.bar + 1}'s pattern in ${whereOf(x)}` : `bar ${x.bar + 1}'s pattern`;
        return `Your take ${x.take} of ${pattern} was removed: ${replacing} replaces it. Undo brings it back.`;
    }

    /** Another take at an address, the highest it has had and one more; a bar pattern's kept with the bar it was taken at. */
    function roll(address) {
        const { section, part, role, at } = address;
        const letter = address.letter ?? null;
        const concern = address.concern ?? null;
        const fill = address.fill ?? false;
        const take = nextTake(getHeard(), section, part, letter, concern, fill);
        changeTake(address, withTake(getTakes(), section, part, take, role, letter, address.bar ?? null, at, concern, fill), `take ${take}`, () => {
            if (song !== null) roll(address);
        });
    }

    /** The take before or after at an address, among those heard (‹ ›), one change; nothing past either end. */
    function stepTake(address, delta) {
        const { section, part, role, at: reach } = address;
        const letter = address.letter ?? null;
        const concern = address.concern ?? null;
        const fill = address.fill ?? false;
        const takes = getTakes();
        const { list, at } = heardAt(takes, getHeard(), section, part, letter, reach, concern, fill);
        const entry = list[at + delta];
        if (entry === undefined) {
            tell(delta < 0 ? "No take before this one" : "No take after this one: press R for another");
            return;
        }
        const state = stateAt(takes, section, part, letter, reach, concern, fill);
        if (entry.kind === "covered") changeTake(address, withoutTake(takes, section, part, letter, reach, concern, fill), lowered(coveredLabel(state.cover, role, section)));
        else if (entry.kind === "original") {
            const isCovered = letter === null && !fill && (part !== null || concern !== null) && state.covering !== null;
            changeTake(address, isCovered ? withTake(takes, section, part, 0, role, null, null, reach, concern) : withoutTake(takes, section, part, letter, reach, concern, fill), isCovered ? "original kept" : "original");
        } else changeTake(address, withTake(takes, section, part, entry.take, role, letter, address.bar ?? null, reach, concern, fill), `take ${entry.take}`);
    }

    /** Keep the original: a part's take 0 under a broader take, where one covers it; nothing covers a bar's pattern. */
    function keepOriginal(address) {
        const { section, part, role, at } = address;
        const state = part === null || section === null || (address.letter ?? null) !== null || (address.fill ?? false) ? null : stateAt(getTakes(), section, part, null, at);
        if (state === null || state.covering === null) {
            tell("Nothing covers it: it plays as the song made it");
            return;
        }
        if (state.kind === "kept") return;
        changeTake(address, withTake(getTakes(), section, part, 0, role, null, null, at), "original kept");
    }

    /**
     *     Whether a section's chords are kept at an appearance, or at every one for null: its Chord changes take 0 there, or at
     *     one appearance with no take of its own of the chords or of everything, every appearance's.
     */
    function chordsKept(section, at) {
        const takes = getTakes();
        const own = takeAt(takes, section, null, null, at, "chords");
        if (own !== undefined) return own.take === 0;
        if (at === null || takeAt(takes, section, null, null, at) !== undefined) return false;
        return takeAt(takes, section, null, null, null, "chords")?.take === 0;
    }

    /**
     *     What Keep the chords too does at an address, the button's and Shift+K's alike: under a section's take that covers its
     *     chords, the section's Chord changes take 0 at the address's reach ("chords"), with a part's original kept where the
     *     take covers the part ("both"), a part with a take of its own or its original kept left as it is; a part's original
     *     alone where the chords are kept already ("part"); else why it does nothing ("why").
     */
    function keepChordsPlan(address) {
        const { section, part, role, at } = address;
        const takes = getTakes();
        const partState = part === null ? null : stateAt(takes, section, part, null, at);
        const isPartCovered = partState !== null && partState.kind === "covered";
        if (chordsKept(section, at)) return isPartCovered ? { kind: "part" } : { kind: "why", why: `${capitalised(sectionsOf(role))} chords are kept already` };
        if (coverOf(takes, section, null, at, "chords") === null) {
            return { kind: "why", why: partState !== null && partState.covering !== null ? "No take of the section covers its chords: K keeps the original" : "Nothing covers it: it plays as the song made it" };
        }
        return { kind: isPartCovered ? "both" : "chords" };
    }

    /** Whether Keep the chords too is offered at an address: where it writes the section's Chord changes take 0. */
    const offersKeepChords = (address) => address.section !== null && ["chords", "both"].includes(keepChordsPlan(address).kind);

    /**
     *     Keep the chords too (F2.5), as keepChordsPlan says, one change: the section's Chord changes take 0, said of the chord
     *     changes, the part's takes left as they are; or with a part's original kept, said of the part; or the part's
     *     original alone where the chords are kept already. Said where it does nothing.
     */
    function keepChords(address) {
        if (address === null || address.section === null) {
            tell("Select a section, or a part in a section, to keep its chords");
            return;
        }
        const { section, part, role, at } = address;
        const plan = keepChordsPlan(address);
        if (plan.kind === "why") {
            tell(plan.why);
            return;
        }
        const takes = getTakes();
        const kept = plan.kind === "chords" ? takes : withTake(takes, section, part, 0, role, null, null, at);
        if (plan.kind === "part") changeTake(address, kept, "original kept");
        else if (plan.kind === "chords") changeTake({ ...address, part: null, concern: "chords" }, withTake(kept, section, null, 0, role, null, null, at, "chords"), "original kept");
        else changeTake(address, withTake(kept, section, null, 0, role, null, null, at, "chords"), `original kept, with ${sectionsOf(role)} chords`);
    }

    /**
     *     Remove at a selection: a bar pattern's take or a fill's; a cell's own take, its set values and its bar patterns'
     *     takes; a part's across the song at its row head, with the bar patterns' takes it covers; or a section's own take,
     *     its parts' own staying but their bar patterns' takes, whose draws it changes; said where it has none.
     */
    function removeAt(address) {
        const letter = address?.letter ?? null;
        const fill = address?.fill ?? false;
        if (letter !== null || fill) {
            const { section, part, at } = address;
            if (takeAt(getTakes(), section, part, letter, at, null, fill) === undefined) {
                tell("Nothing changed here to remove");
                return;
            }
            commit({ form: getForm(), takes: withoutTake(getTakes(), section, part, letter, at, null, fill) }, {
                message: `Removed the take of ${lowered(takeName(section, part, address.role, letter, at, null, fill))}.`, target: columnKeys[address.column] ?? null, section, part, at, fill,
            });
            return;
        }
        const at = address?.at ?? null;
        const concern = address?.concern ?? null;
        const isSection = address !== null && address.part === null && concern === null;
        const sets = address === null || address.part === null ? [] : getSets().filter((x) => x.section === address.section && rowOfSet(x) === address.part && isSameAppearance(appearanceOfEdit(x), at));
        const take = address === null ? undefined : takeAt(getTakes(), address.section, address.part, null, at, concern);
        const covered = address === null || ((address.part === null || address.section === null) && take === undefined) ? [] : lettersCovered(getTakes(), address.section, address.part, at, concern);
        // a section's takes of its concerns, at its head, with its own
        const concerns = isSection ? getTakes().filter((x) => x.section === address.section && concernOfTake(x) !== null && isSameAppearance(appearanceOfEdit(x), at)) : [];
        if (take === undefined && sets.length === 0 && covered.length === 0 && concerns.length === 0) {
            tell("Nothing changed here to remove");
            return;
        }
        const { section, part } = address;
        const takes = withoutTake(getTakes(), section, part, null, at, concern).filter((x) => !covered.includes(x) && !concerns.includes(x));
        const own = isSection ? takes.filter((x) => x.section === section && isSameAppearance(appearanceOfEdit(x), at)).length : 0;
        const stays = own > 0 ? `; ${own === 1 ? "the edit" : "the edits"} to single parts ${own === 1 ? "stays" : "stay"}` : "";
        const name = isSection ? (at === null ? reachOf(address.role, sectionOf(section).times) : appearanceName(section, at, address.role)) : lowered(takeName(section, part, address.role, null, at, concern));
        const patterns = part !== null && covered.length > 0 ? ` and ${take === undefined && sets.length === 0 ? "the" : "its"} bar ${covered.length === 1 ? "pattern's take" : "patterns' takes"}` : "";
        const concernsSaid = `${concerns.map((x) => CONCERN_NAMES[concernOfTake(x)].toLowerCase()).join(" and ")} ${concerns.length === 1 ? "take" : "takes"}`;
        const what = take === undefined && concerns.length > 0 ? `your ${concernsSaid} of ${name}`
            : concerns.length > 0 ? `the take of ${name} and its ${concernsSaid}`
            : take === undefined && sets.length === 0 ? `your takes of ${name}'s bar patterns`
            : take === undefined ? `your set ${sets.length === 1 ? "value" : "values"} of ${name}${patterns}`
            : `the take of ${name}${sets.length > 0 ? ` and its set ${sets.length === 1 ? "value" : "values"}` : ""}${patterns}`;
        commit({ form: getForm(), takes, sets: withoutSets(getSets(), sets) }, {
            message: `Removed ${what}${stays}.`, target: columnKeys[address.column] ?? null, section, part, at,
            note: (part === null || section === null) && covered.length > 0 ? coveredNote(covered, address, false) : undefined,
        });
    }

    /** One take taken out by its ✕ in Changes; a part's or a section's taking the bar patterns' takes it covers with it. */
    function removeTake(take) {
        const letter = letterOfTake(take);
        const at = appearanceOfEdit(take);
        const concern = concernOfTake(take);
        const fill = fillOfTake(take);
        const text = `${takeName(take.section, take.part, take.role, letter, at, concern, fill)}: ${takeText(take.take)}`;
        const column = firstColumnOf(take);
        const covered = letter === null && !fill ? lettersCovered(getTakes(), take.section, take.part, at, concern) : [];
        commit({ form: getForm(), takes: withoutTake(getTakes(), take.section, take.part, letter, at, concern, fill).filter((x) => !covered.includes(x)) }, {
            message: `Removed: ${text}.`, target: column === undefined ? null : columnKeys[column], section: take.section, part: take.part, at, fill,
            note: covered.length === 0 ? undefined : coveredNote(covered, take, false),
        });
    }

    /**
     *     A take's target selected, from its row in Changes: its section's head, or its part's cell in the section's first
     *     column, and a bar pattern's bar there, the one it was taken at where it still plays that pattern; a part's across
     *     the song its row head; a fill's bar, in the Drums cell it starts in.
     */
    function selectTake(take) {
        if (isAcross(take)) {
            const row = rows.findIndex((x) => x.part === take.part);
            if (row < 0) return;
            showTab(false);
            focusGrid({ row: row + 1, column: 0 });
            return;
        }
        const row = take.part === null ? -1 : rows.findIndex((x) => x.part === take.part);
        // a fill's in the Drums cell it starts in, its own switch at This for one appearance's
        const into = fillOfTake(take) ? fillColumnOf(take) : undefined;
        const bars = into === undefined ? null : fillBars(into);
        if (bars !== null && row >= 0 && columnOfBar(bars.start) >= 0) {
            const from = columnOfBar(bars.start);
            showTab(false);
            if (appearanceOfEdit(take) !== null) atThis.add(fillSwitchKey(into));
            else atThis.delete(fillSwitchKey(into));
            focusGrid({ row: row + 1, column: from + 1 });
            focusBar(bars.start - song.view.appearances[from].firstBar);
            return;
        }
        const column = firstColumnOf(take);
        if (column === undefined) return;
        showTab(false);
        atSwitch(take.part === null || row < 0 ? { kind: "head", column } : { kind: "cell", row, column }, appearanceOfEdit(take) !== null);
        focusGrid(row < 0 ? { row: 0, column: column + 1 } : { row: row + 1, column: column + 1 });
        const letter = letterOfTake(take);
        if (letter === null || row < 0) return;
        const letters = song.view.appearances[column].letters?.[take.part] ?? [];
        const at = letters[take.bar] === letter ? take.bar : letters.indexOf(letter);
        if (at >= 0) focusBar(at);
    }

    /** A take's place among its section's in Changes: the section's own first, then its concerns', then its parts' by their rows, the fill after the drums'. */
    const placeInSection = (take) => (take.part !== null ? ROW_PARTS.indexOf(take.part) + (fillOfTake(take) ? 0.5 : 0)
        : concernOfTake(take) === null ? -1 - CONCERNS.length : CONCERNS.indexOf(concernOfTake(take)) - CONCERNS.length);

    /**
     *     The column an edit is first heard in: its appearance's, for one of one, else its section's first; undefined where the
     *     song plays it nowhere now, and for a part's across the song, which is of no section.
     */
    function firstColumnOf(edit) {
        if (edit.section === null) return undefined;
        const at = appearanceOfEdit(edit);
        if (at === null) return sectionOf(edit.section).columns[0];
        const column = appearanceColumn(edit.section, at);
        return column < 0 ? undefined : column;
    }

    /** The switch kept at a selection, before it is selected: at This, or at Every. */
    function atSwitch(at, isOn) {
        if (isOn) atThis.add(switchKey(at));
        else atThis.delete(switchKey(at));
    }

    /** Where a bar pattern's take is first heard: the start of the first bar of its letter in the first appearance of its section that plays it, in seconds; null where none does. */
    function patternStart(take) {
        const first = firstColumnOf(take);
        for (const column of appearanceOfEdit(take) === null ? sectionOf(take.section).columns : first === undefined ? [] : [first]) {
            const appearance = song.view.appearances[column];
            const at = appearance.letters?.[take.part]?.indexOf(take.letter) ?? -1;
            if (at >= 0) return barSpan(song.view, appearance, at).start;
        }
        return null;
    }

    /**
     *     Where a take is first heard, which its Hear it plays from, in seconds: a bar pattern's first bar of its letter
     *     (patternStart), a fill's start; else its appearance's start, its own for one of one, for every appearance its
     *     section's first, a part's the first of them its part plays in, of every section for a part's across the song;
     *     null where the song plays none.
     */
    function takeStart(take) {
        if (letterOfTake(take) !== null) return patternStart(take);
        if (fillOfTake(take)) return song.view.appearances[fillColumnOf(take)]?.fill?.start ?? null;
        const own = firstColumnOf(take);
        const columns = isAcross(take) ? song.view.appearances.map((x, c) => c)
            : appearanceOfEdit(take) !== null ? (own === undefined ? [] : [own])
            : sectionOf(take.section).columns;
        const column = columns.find((c) => take.part === null || song.view.appearances[c].plays.includes(take.part)) ?? columns[0];
        return column === undefined ? null : song.view.appearances[column].start;
    }

    /**
     *     Why the song did not play a take, as its answer says, null where it did: the server's reason told of its section,
     *     its part, its letter and its appearance, such as a bar pattern its part no longer plays, or an appearance no longer
     *     played.
     */
    function takeNotApplied(take) {
        return (song.view.edits?.notApplied ?? []).find((x) => x.edit === "take" && (x.section ?? null) === take.section && (x.part ?? null) === take.part
            && (x.letter ?? null) === letterOfTake(take) && (x.concern ?? null) === concernOfTake(take) && (x.fill ?? false) === fillOfTake(take)
            && isSameAppearance(x.appearance ?? null, appearanceOfEdit(take)))?.reason ?? null;
    }

    /**
     *     What a part's take across the song leaves to the sections' own (F2.7), as the engine weighs the takes: each section
     *     and appearance whose own take of the part or of everything wins there, " · the chorus keeps its own take 1", " · the
     *     2nd verse keeps its original"; none where none does.
     */
    function acrossKept(takes, part) {
        const said = [];
        const kept = (take) => (take.take === 0 ? "keeps its original" : `keeps take ${take.take}`);
        const seen = new Set();
        song.view.appearances.forEach((appearance, c) => {
            const { section, role } = appearance;
            const { columns, times } = sectionOf(section);
            if (!seen.has(section) && columns.some((x) => song.view.appearances[x].plays.includes(part))) {
                const every = takeAt(takes, section, part) ?? takeAt(takes, section, null);
                if (every !== undefined) said.push(`${reachOf(role, times)} ${kept(every)}`);
            }
            seen.add(section);
            const at = appearanceOf(appearance);
            const here = appearance.plays.includes(part) ? takeAt(takes, section, part, null, at) ?? takeAt(takes, section, null, null, at) : undefined;
            if (here !== undefined) said.push(`${columnNames[c]} ${kept(here)}`);
        });
        return said.map((x) => ` · ${x}`).join("");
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

    // --- this song's own values ------------------------------------------------------------------------------------------

    // whether the corner's facets are unfolded, kept across selections, and Changes' settings for every song
    let isFacetsOpen = false;
    let isEveryOpen = false;

    /** The corner's row of a value, as the page gives it (song.values.rows). */
    const valueRowOf = (key) => song.values.rows.find((x) => x.key === key);

    /** A value of this song's own as Changes lists it: "Tempo: 132 bpm, overridden". */
    const valueChangeText = (row, value) => `${row.name}: ${row.text(value)}, overridden`;

    /** Selects the song, the corner, and focuses a value's row, as a chip or a row of Changes does. */
    function selectValue(key) {
        if (song === null) return;
        if (valueRowOf(key)?.isFacet === true) isFacetsOpen = true;
        showTab(false);
        gridAt = { row: 0, column: 0 };
        stopAt(corner);
        select({ kind: "corner" });
        selectedPanel.querySelector(`[data-focus-key="${CSS.escape(`value:${key}`)}"]`)?.focus();
    }

    /** A value set as this song's own, in place of what the song chose or the setting for every song, as one change. */
    function setValue(row, value) {
        const isKeptLength = row.key === "length" && isKept(getForm());
        commit({ form: getForm(), takes: getTakes(), values: { ...getValues(), [row.key]: value } }, {
            message: `${row.name}: ${row.text(value)}, overridden.`,
            // the length of a song whose sections are kept follows them (F5.3)
            note: isKeptLength ? "The sections are kept, so the length follows them." : undefined,
            noteActions: isKeptLength ? [{ label: "Let the sections change", action: () => letSectionsChange() }] : [],
        });
    }

    /** A value of this song's own taken out, the song choosing it again, as one change. */
    function removeValue(row) {
        const values = { ...getValues() };
        delete values[row.key];
        commit({ form: getForm(), takes: getTakes(), values }, { message: `${row.name}: override removed.` });
    }

    /**
     *     Use for new songs too (interaction §2): a value of the song's own given for every song in its place, the song's own
     *     taken out, as one change, which Undo takes back whole.
     */
    function useForNewSongs(row) {
        const values = { ...getValues() };
        const value = values[row.key];
        delete values[row.key];
        commit({ form: getForm(), takes: getTakes(), values, every: { key: row.key, value } }, { message: `${row.name}: ${row.text(value)}, for new songs too.` });
    }

    /** A value's Use for new songs too, on its row and its line in Changes. */
    function useForNewButton(row) {
        const button = html("button", "map-use-new", "Use for new songs too");
        button.type = "button";
        button.title = `Give every new song this ${lowered(row.name)}, in Composition`;
        button.addEventListener("click", () => useForNewSongs(row));
        return button;
    }

    /**
     *     Changes' folded group of your settings for every song (interaction §4): each with Let the song choose, which
     *     clears it in the panel; none where the panels give none.
     */
    function everyGroup() {
        const every = getEvery();
        if (every.length === 0) return null;
        const group = html("details", "map-every");
        group.open = isEveryOpen;
        group.addEventListener("toggle", () => (isEveryOpen = group.open));
        group.append(html("summary", null, `Your settings for every song (${every.length})`));
        const list = html("ul", "map-lines");
        for (const { key, text } of every) {
            const item = html("li", "map-line map-every-row");
            const button = html("button", "map-let-choose", "Let the song choose");
            button.type = "button";
            button.title = `Clear ${lowered(text.slice(0, text.indexOf(":")))} for every song, the songs choosing it`;
            button.addEventListener("click", () => letChoose(key));
            item.append(html("span", null, text), button);
            list.append(item);
        }
        group.append(list, html("p", "map-note", "Change them in Composition below."));
        return group;
    }

    /** A value's control, a list or a slider of its steps, showing the value, which a change sets. */
    function valueControl(row, value) {
        if (row.control.kind === "select") {
            const select = document.createElement("select");
            select.className = "map-set-select";
            const same = row.control.same ?? ((a, b) => JSON.stringify(a) === JSON.stringify(b));
            const options = [...row.control.options];
            // a value none of the list's, as a link's genre, listed by its name first
            if (!options.some((x) => same(x.value, value))) options.unshift({ label: row.text(value), value });
            const groups = new Map();
            options.forEach((option, i) => {
                const element = new Option(option.label, String(i));
                if (option.group === undefined) select.append(element);
                else {
                    if (!groups.has(option.group)) {
                        const group = document.createElement("optgroup");
                        group.label = option.group;
                        groups.set(option.group, group);
                        select.append(group);
                    }
                    groups.get(option.group).append(element);
                }
            });
            select.value = String(options.findIndex((x) => same(x.value, value)));
            select.addEventListener("change", () => setValue(row, options[Number(select.value)].value));
            return { control: select, shown: select };
        }
        // an amount, its value beside it as a section's is (rangeOf), its steps the panel's
        const { input, shown } = rangeOf({
            id: `value-${row.key}`, min: 0, max: row.control.last, step: 1, value, tick: row.chose ?? row.reported, ends: row.control.ends,
            valueText: row.text(value), changed: (x) => setValue(row, x), said: (x) => ({ text: row.text(x), short: row.text(x) }),
        });
        return { control: input, shown };
    }

    /**
     *     What a value of the song's says on its second line (interaction §1): "132 bpm, overridden" where it is this song's
     *     own; else nothing, its box its state, or "your setting for every song". The value as <paramref name="row" /> says
     *     it (text), with whether your setting gives it.
     */
    const songValueState = (row, value, isOwn) => (isOwn ? `${row.text(value)}, overridden` : row.isEvery ? "Your setting for every song" : "");

    /**
     *     What the song chose of a value of its own, its popover's, read out with its box: "the song chose 120 bpm", or "your
     *     setting for every song: 120 bpm" where your setting gave it; at <paramref name="value" /> where it is not its own,
     *     which plays the choice; none where it is and the song says none.
     */
    function songValueChose(row, value, isOwn) {
        const chose = isOwn ? row.chose : value;
        if (chose === null) return null;
        return row.isEvery ? `your setting for every song: ${row.text(chose)}` : `the song chose ${row.text(chose)}`;
    }

    /**
     *     A value's row at the corner (interaction §1, §4; daw §3, The corner's song values): its control, and its state,
     *     "132 bpm, overridden" with Use for new songs too where it is this song's own, its box ticked, which ticking gives
     *     the value shown and unticking takes out; else nothing, or your setting for every song. Its popover says what the
     *     song chose or your setting gave, and that the box is for this song only, Composition for every song.
     */
    function valueRow(row) {
        const values = getValues();
        const isOwn = row.key in values;
        const value = isOwn ? values[row.key] : row.reported;
        const { control, shown } = valueControl(row, value);
        const head = html("span", "map-value-control");
        head.append(shown);
        if (row.action !== undefined) {
            const button = html("button", "map-value-action", row.action.label);
            button.type = "button";
            button.title = row.action.label;
            button.addEventListener("click", () => row.action.run());
            head.append(button);
        }
        const state = songValueState(row, value, isOwn);
        const help = html("div", "map-set-help");
        for (const line of row.help) help.append(html("p", null, line));
        const element = setRow({
            label: row.name, control, shown: head, state, help, tick: () => setValue(row, value), remove: isOwn ? () => removeValue(row) : null,
            chose: songValueChose(row, value, isOwn), whose: THIS_SONG_ONLY, actions: isOwn ? [useForNewButton(row)] : [], focusKey: `value:${row.key}`,
        });
        element.classList.add("map-value");
        element.dataset.value = row.key;
        return element;
    }

    /** The corner's rows: the song's values, then its facets, folded, remembering whether they are unfolded. */
    function valueRows() {
        const box = html("div", "map-values");
        const facets = html("details", "map-facets");
        facets.open = isFacetsOpen;
        facets.addEventListener("toggle", () => (isFacetsOpen = facets.open));
        const own = song.values.rows.filter((x) => x.isFacet && x.key in getValues()).length;
        facets.append(html("summary", null, own === 0 ? "Facets" : `Facets (${own} overridden)`));
        for (const row of song.values.rows) (row.isFacet ? facets : box).append(valueRow(row));
        box.append(facets);
        return box;
    }

    // --- your set values --------------------------------------------------------------------------------------------------

    // whether How it plays is unfolded, and the Drums cell's tab, "all" for All drums or a role's, kept across selections
    let isHowOpen = false;
    let drumTab = "all";

    /** A genre choice the server lists, by its name; undefined for one it does not, or before they are listed. */
    const choiceOf = (name) => (getChoices() ?? []).find((x) => x.name === name);

    /** An option's label, as the server lists it, by its choice and its name; its name where it lists none. */
    const optionLabel = (choice, option) => choiceOf(choice)?.options.find((x) => x.name === option)?.label ?? option;

    /** A part's or a drum role's name, as a set's row says it: "Bass", "Ground (kick)". */
    const subjectName = (subject) => (drumRoles().includes(subject) ? choiceOf(choicesOf(subject).rhythm)?.label ?? capitalised(subject) : PART_NAMES[subject] ?? subject);

    /** A rhythm setting's row's words, as the server words its entry's option (sets.js wordsOf). */
    const settingWords = (choice, setting) => wordsOf(entryOf(choice), setting);

    /** A rhythm setting's label, as the server words it. */
    const settingLabel = (choice, setting) => settingWords(choice, setting).label;

    /** The value a rhythm setting inherits where it is not set, its genre's, as the view says: 0.5 where it says none. */
    const inheritedOf = (choice, setting) => song.view.rhythms?.[choice]?.[setting] ?? 0.5;

    /**
     *     The column a section's rows read what it plays from: at one appearance its own; at every appearance the first that
     *     plays the section itself, with no edit of its own that makes it a variant, else the first; undefined where the song
     *     plays it nowhere now.
     */
    function columnRead(section, at) {
        const { columns } = sectionOf(section);
        const hasOwn = (c) => [...getTakes(), ...getSets()].some((x) => x.section === section && isSameAppearance(appearanceOfEdit(x), appearanceOf(song.view.appearances[c])));
        const own = at === null ? -1 : appearanceColumn(section, at);
        return own >= 0 ? own : columns.find((c) => !hasOwn(c)) ?? columns[0];
    }

    /** The drum roles that play in a section, as its feels say, at the column its rows read (columnRead). */
    function rolesPlaying(section, at) {
        const column = columnRead(section, at);
        const chosen = column === undefined ? {} : song.view.appearances[column].chosen ?? {};
        return drumRoles().filter((role) => `feel.${role}` in chosen);
    }

    /**
     *     What a set does, in words: its label as the server words it, lowered, "note lengths", "figure", "energy", "push",
     *     none for who plays, whose value names what it is of; and its value, "a step toward shorter notes", "a pulse in even
     *     8ths", "+1.0", "Violin", "changes on the beat", "rests".
     */
    function setWords(set) {
        const value = valueText(valueKey(set.choice, set.option), set, firstColumnOf(set));
        if (isPlays(set.choice)) return { label: null, value };
        if (isSectionValue(set.choice)) return { label: lowered(sectionValueLabel(set.choice)), value };
        return { label: lowered(wordsOf(entryOf(set.choice), set.option).label), value };
    }

    /**
     *     The key the view gives an entry's value by at an option: a switch's and a setting's its name and the option after a
     *     dot, "push.changes", "section.plays.bass", another's its name alone, "section.energy", "feel.bass" (sets.js deviceKey).
     */
    const valueKey = (choice, option) => (entryOf(choice) === undefined ? choice : optionKey(entryOf(choice), option));

    /** A view key's entry and option (valueKey): the entry of its name, or the entry and the option after its last dot; null for a key the server serves no entry of. */
    function keyEntry(key) {
        const own = entryOf(key);
        if (own !== undefined) return { entry: own, option: null };
        const at = key.lastIndexOf(".");
        const entry = at < 0 ? undefined : entryOf(key.slice(0, at));
        return entry === undefined || !isKeyedByOption(entry) || !entry.options.includes(key.slice(at + 1)) ? null : { entry, option: key.slice(at + 1) };
    }

    /**
     *     A value of a view key in words (daw §4), as a set's or as the view gives it ({ option, value }), the rows' and the
     *     lanes' alike: a section value's as sectionValueText says it, "+1.0", "Dorian", at a column for its own chords; who
     *     plays' "plays" or "rests"; a device's as the server words its row, "changes pushed", "35% of free bars"; an
     *     instrument's name, "Violin"; a rhythm setting's move from what it inherits, "a step toward shorter notes"; a line's
     *     value, "70%", "×1.5" (lineValueText); a feel's, a figure's or an arpeggio's option as the server labels it, "a pulse
     *     in even 8ths".
     */
    function valueText(key, { option, value }, column) {
        const { entry } = keyEntry(key);
        const choice = entry.name;
        if (isSectionValue(choice)) return sectionValueText(choice, { option, value }, column);
        if (isPlays(choice)) return playsWord(value);
        if (isDevice(choice)) return deviceValueText(entry, { option, value });
        if (isLineValue(choice)) return lineValueText(choice, value);
        if (isInstrument(choice)) return instrumentLabel(option);
        if (isRhythm(choice)) return moveWords(wordsOf(entry, option), value, song === null ? 0.5 : inheritedOf(choice, option));
        return lowered(optionLabel(choice, option));
    }

    /**
     *     A set's target in words: "Bass in every chorus", "Ground (kick) in the bridge"; by the role it keeps where the song
     *     plays its section nowhere now; one appearance's by its name, "Bass in the 2nd chorus".
     */
    const setTarget = (section, subject, role, at = null) => `${subjectName(subject)} in ${setWhere(section, role, at)}`;

    /** Where a set plays in words: "every chorus", "the bridge", "the 2nd chorus"; by the role it keeps where the song plays its section nowhere now. */
    function setWhere(section, role, at) {
        const known = sectionOf(section);
        return at === null ? reachOf(known.role ?? role, known.times) : appearanceName(section, at, known.role ?? role);
    }

    /** A section value's target in words: "Every chorus", "The bridge", "The 2nd chorus". */
    const sectionTarget = (section, role, at = null) => capitalised(setWhere(section, role, at));

    /** A name as what it has, as the server words its own labels (Sets.cs, the levels'): "Bass'", "Chords'", "Melody's". */
    const possessive = (name) => (name.endsWith("s") ? `${name}'` : `${name}'s`);

    /**
     *     What a set overrides in words, its label and where: "Energy in every chorus", "Push in every chorus", "Chords'
     *     instrument in the bridge"; a device's whose options are its parts or its drums by its label alone, which names
     *     them, "Bass' level in every chorus", "Hi-hat's role in every chorus"; a part's who plays by its part, "Pad in every
     *     chorus".
     */
    function overrideTarget(set) {
        const { label } = setWords(set);
        const where = setWhere(set.section, set.role, appearanceOfEdit(set));
        const subject = subjectName(subjectOfSet(set));
        if (label === null) return `${subject} in ${where}`;
        return isHeadValue(set.choice) || deviceOf(set.choice)?.optionsAre != null ? `${capitalised(label)} in ${where}` : `${possessive(subject)} ${label} in ${where}`;
    }

    /** A set's target and its value, as Changes and a change's message say them: "Bass's figure in every chorus: a pulse in even 8ths", "Energy in the bridge: +1.0". */
    const setLine = (set) => `${overrideTarget(set)}: ${setWords(set).value}`;

    /** A set as a change's message says it: "Energy in every chorus: +1.0, overridden." */
    const overriddenText = (set) => `${setLine(set)}, overridden.`;

    /** All drums' target in words: "Drums in every chorus", "Drums in the 2nd chorus". */
    const drumsTarget = (section, role, at) => `Drums in ${setWhere(section, role, at)}`;

    /** What All drums' setting overrides in words: "Drums' note lengths in every chorus". */
    const drumsOverrideTarget = (section, role, at, setting) => `Drums' ${lowered(settingLabel(choicesOf(drumRoles()[0]).rhythm, setting))} in ${setWhere(section, role, at)}`;

    /**
     *     What the server said of a set at its address, its section, its choice, who plays' part, its option, and the
     *     appearance it is of (none for every appearance): the rules the song played it otherwise by ("set"), or its notes
     *     ("note"); none where it said nothing.
     */
    const setOverridden = (section, choice, at, what = "set", option = null) => (song?.view.edits?.overridden ?? [])
        .filter((x) => x.what === what && x.section === section && x.choice === choice && (option === null || x.option == null || x.option === option) && isSameAppearance(x.appearance ?? null, at))
        .map((x) => x.rule);

    /** The option a set's rules and notes are told by (setOverridden): who plays' part, a device's switch's or setting's option; none for another set's. */
    const optionTold = (set) => (isPlays(set.choice) || ["switch", "setting"].includes(deviceOf(set.choice)?.kind) ? set.option : null);

    /** Why the song did not apply a set, at its section and its choice: its section gone, or the server's reason; null where it applied. */
    function setNotApplied(set) {
        if (sectionOf(set.section).columns.length === 0) return `the song has no ${ROLE_NAMES[set.role] ?? "such section"} now`;
        return (song.view.edits?.notApplied ?? []).find((x) => x.edit === "set" && x.section === set.section && x.choice === set.choice
            && (!isPlays(set.choice) || x.part == null || x.part === set.option) && isSameAppearance(x.appearance ?? null, appearanceOfEdit(set)))?.reason ?? null;
    }

    /** Sets changed at a cell as one change, its message saying it, and the cell's part hatched while the song is made again. */
    function changeSets(address, sets, message) {
        commit({ form: getForm(), takes: getTakes(), sets }, { message, target: columnKeys[address.column] ?? null, section: address.section, part: address.part, at: address.at });
    }

    /** A value set at a cell, in the appearances it reaches: one set, in place of any at its address. */
    function putSet(address, choice, option, value) {
        const set = setOf({ section: address.section, choice, option, value, role: address.role }, address.at);
        changeSets(address, withSet(getSets(), set), overriddenText(set));
    }

    /** Sets taken out at a cell, as one change: a row's Remove, or All drums' over every role, its message naming what they overrode, <paramref name="target" />. */
    function removeSets(address, gone, target) {
        const own = gone.filter((x) => getSets().some((y) => y.section === x.section && y.choice === x.choice && y.option === x.option && isSameAppearance(appearanceOfEdit(y), appearanceOfEdit(x))));
        if (own.length === 0) {
            tell("Nothing changed here to remove");
            return;
        }
        changeSets(address, withoutSets(getSets(), own), `${target}: override removed.`);
    }

    /**
     *     All drums moved: one exact set per drum role that plays in the section, its own value and the step, held at the
     *     scale's ends; as one change.
     */
    function putDrumStep(address, setting, shift) {
        let sets = getSets();
        for (const role of rolesPlaying(address.section, address.at)) {
            const choice = choicesOf(role).rhythm;
            sets = withSet(sets, setOf({ section: address.section, choice, option: setting, value: clamped(inheritedOf(choice, setting) + shift), role: address.role }, address.at));
        }
        const sample = choicesOf(drumRoles()[0]).rhythm;
        changeSets(address, sets, `${drumsOverrideTarget(address.section, address.role, address.at, setting)}: ${moveWords(settingWords(sample, setting), shift, 0)}, overridden.`);
    }

    /** Every drum role's set of a setting in a section, or one appearance of it, as All drums' Remove takes them out. */
    const drumSets = (section, setting, at) => drumRoles().map((role) => setAt(getSets(), section, choicesOf(role).rhythm, setting, at)).filter((x) => x !== undefined);

    /** A set's target selected, from its row in Changes: its part's cell in its appearance's column, or its section's first, How it plays unfolded at its tab. */
    function selectSet(set, tab = null) {
        const column = firstColumnOf(set);
        if (isHeadValue(set.choice)) {
            if (column === undefined) return;
            openRowOf(set, tab);
            atSwitch({ kind: "head", column }, appearanceOfEdit(set) !== null);
            focusGrid({ row: 0, column: column + 1 });
            return;
        }
        const row = rows.findIndex((x) => x.part === rowOfSet(set));
        if (column === undefined || row < 0) return;
        openRowOf(set, tab);
        atSwitch({ kind: "cell", row, column }, appearanceOfEdit(set) !== null);
        focusGrid({ row: row + 1, column: column + 1 });
    }

    /**
     *     A set's row's fold opened, the Selected tab shown: a section value's at its head's Values, or its effects and
     *     tricks; who plays and an instrument at its cell's Values; another set at How it plays, the Drums cell's at its tab
     *     (<paramref name="tab" />, else drumTabOf's).
     */
    function openRowOf(set, tab = null) {
        if (isHeadValue(set.choice)) {
            if (isEffect(set.choice)) isEffectsOpen = true;
            else isValuesOpen = true;
        } else if (isCellValue(set.choice)) isValuesOpen = true;
        else {
            isHowOpen = true;
            if (rowOfSet(set) === "drum") drumTab = tab ?? drumTabOf(set);
        }
        showTab(false);
    }

    /**
     *     The Drums cell's tab a set of the drums is shown in: a drum role's choice's its role's; a drum's role the role the
     *     drum plays, as the view gives it at the column its section's rows read, else the one it is set; a style device's, its
     *     level, All drums; another device's, after the tabs, the one open.
     */
    function drumTabOf(set) {
        if (!isDevice(set.choice)) return subjectOf(set.choice);
        const device = deviceOf(set.choice);
        if (!isDrumRole(device)) return device.group === "style" ? "all" : drumTab;
        const column = columnRead(set.section, null);
        return (column === undefined ? undefined : song.view.appearances[column].values?.[deviceKey(device, null)]?.used.option) ?? set.option;
    }

    /** Whether a cell has a set of its own: one of its part's choices, or its drum roles', in its section, of every appearance or of one. */
    const hasSetAt = (section, part, at = null) => getSets().some((x) => x.section === section && rowOfSet(x) === part && isSameAppearance(appearanceOfEdit(x), at));

    /**
     *     A row's set and what it says (interaction §2): the set of the appearances the row reaches, its own, which ticks its
     *     box and unticking it takes out; and the set that plays there, its own or, at This, every appearance's, which the row shows.
     */
    function setsOfRow(address, choice, option = null) {
        const own = setAt(getSets(), address.section, choice, option, address.at);
        return { own, playing: own ?? setPlaying(getSets(), address.section, choice, option, address.at) };
    }

    /**
     *     What a row's second line says of a set of every appearance that plays at This, where it has none of its own, its box
     *     unticked, which ticking makes the appearance's own: "Every chorus: clean".
     */
    const everyLine = (address, value) => `Every ${sectionWord(address.role)}: ${value}`;

    /** An amount at the nearest of its steps from <paramref name="min" />, held between its ends: a value the song drew off them overridden there. */
    const nearestStep = (value, step, min, max) => Math.min(max, Math.max(min, min + Math.round((value - min) / step) * step));


    /**
     *     What a set's row says of the other reach's set at its address (r5 §5, Rows): at This, of its own, "this chorus
     *     only", and the set of every appearance it sets aside there; at Every, each appearance that plays its own, "the
     *     2nd chorus plays its own: busier"; each set said by <paramref name="said" />.
     */
    function setPrecedence(address, own, choice, option, said) {
        const word = sectionWord(address.role);
        if (address.at !== null) {
            if (own === undefined) return "";
            const every = setAt(getSets(), address.section, choice, option);
            return `, this ${word} only${every === undefined ? "" : ` · every ${word}: ${said(every)}, set aside here`}`;
        }
        return sectionOf(address.section).columns
            .map((c) => ({ c, set: setAt(getSets(), address.section, choice, option, appearanceOf(song.view.appearances[c])) }))
            .filter((x) => x.set !== undefined)
            .map(({ c, set }) => ` · ${columnNames[c]} is set separately: ${said(set)}`).join("");
    }

    /**
     *     A state in words whose first part may say nothing, as a row not overridden or a line with no take: the separator its
     *     next part starts with dropped and that part capitalised; none where it says nothing.
     */
    function stateText(text) {
        const rest = text.replace(/^(?: · |, )/, "");
        return rest === text || rest === "" ? rest : capitalised(rest);
    }

    /** A section's word in the plural: "choruses", "verses". */
    const plural = (word) => (word.endsWith("s") ? `${word}es` : `${word}s`);

    /**
     *     Where a value the view gives each appearance differs among a section's at Every, what the row notes: "varies: 2 of
     *     3 choruses play straight", by the one selected's value, over the appearances that have one, undefined where it has
     *     none, as where its part does not play; none at This, or where they agree.
     */
    function variesOf(address, valueOf, said) {
        if (address.at !== null) return [];
        const mine = valueOf(song.view.appearances[address.column]);
        const values = sectionOf(address.section).columns.map((c) => valueOf(song.view.appearances[c])).filter((x) => x !== undefined);
        if (mine === undefined || values.every((x) => x === mine)) return [];
        const where = values.length < sectionOf(address.section).columns.length ? " it plays in" : "";
        return [`varies: ${values.filter((x) => x === mine).length} of the ${values.length} ${plural(sectionWord(address.role))}${where} play ${said(mine)}`];
    }

    /**
     *     Use in every chorus at a row, moving its sets of this appearance alone to every appearance, said in the change as
     *     of <paramref name="target" />; none at Every, or where it has none.
     */
    const useOf = (address, own, target) => (address.at === null || own.length === 0 ? null : {
        run: () => useSetsInEvery(address, own, target), label: `Use in every ${sectionWord(address.role)}`, why: null,
        what: `Every ${sectionWord(address.role)} plays ${own.length === 1 ? "this value" : "these values"}, this one the same here`,
    });

    /**
     *     The button that moves an appearance's own edit to every appearance of its section, its title what it does, or,
     *     disabled, why it would not play the same there.
     */
    function useButton({ run, label, why, what }, focusKey) {
        const button = html("button", "map-use-every", label);
        button.type = "button";
        button.dataset.focusKey = `use:${focusKey}`;
        button.disabled = why !== null;
        button.title = why ?? what;
        button.addEventListener("click", run);
        return button;
    }

    /**
     *     Use in every chorus for sets (r5 §5): an appearance's own sets moved to every appearance, in place of every
     *     appearance's at their addresses, its own taken out, as one change; the appearance plays the same values, as its
     *     own won there; the change said target first as every appearance's override, "Energy in every chorus: +1.0, from the
     *     2nd chorus", several by <paramref name="target" />, a choice's subject or All drums.
     */
    function useSetsInEvery(address, own, target) {
        let sets = withoutSets(getSets(), own);
        for (const x of own) sets = withSet(sets, setOf(x, null));
        const where = appearanceName(address.section, address.at, address.role);
        // one set said as its every appearance's override, target first; several by the row's target
        const message = own.length === 1 ? `${setLine(setOf(own[0], null))}, from ${where}.` : `${target}: ${own.length} values, from ${where}.`;
        commit({ form: getForm(), takes: getTakes(), sets }, {
            message,
            target: columnKeys[address.column] ?? null, section: address.section, part: address.part, at: null,
        });
    }

    // a row's (?) or ! open, its popover shown under it, { button, box }; one at a time, none while every one is closed
    let about = null;

    /** The open popover closed, its button saying so, focus back on it where <paramref name="refocus" /> asks. */
    function closeAbout(refocus = false) {
        if (about === null) return;
        const { button, box } = about;
        about = null;
        box.hidden = true;
        button.setAttribute("aria-expanded", "false");
        document.removeEventListener("pointerdown", outsideAbout, true);
        if (refocus) button.focus();
    }

    /** A press outside the open popover and its button, which closes it, focus where the press puts it. */
    function outsideAbout(event) {
        if (about !== null && !about.box.contains(event.target) && !about.button.contains(event.target)) closeAbout();
    }

    /** A row's popover opened by its (?) or its !, any other closed. */
    function openAbout(button, box) {
        closeAbout();
        about = { button, box };
        box.hidden = false;
        button.setAttribute("aria-expanded", "true");
        document.addEventListener("pointerdown", outsideAbout, true);
        // the popover in view, the last row's under the inspector's fold included
        box.scrollIntoView({ block: "nearest" });
    }

    /**
     *     A row's (?), "About ‹label›", or, where a rule plays the value otherwise (<paramref name="otherwise" />, why, ""
     *     where none does), its !, "‹label›: played otherwise", and the popover it opens under the row: why it plays
     *     otherwise, the help and what may vary under it, what the song chose (<paramref name="chose" />), the notes that
     *     explain the value (<paramref name="notes" />), and whose its box is (<paramref name="whose" />, null for none),
     *     which says nothing of the value and is not read out with the box. Escape closes it, focus back on its button; a press outside it
     *     closes it. The popover stays in the page closed, so that the box and the control are described by what it says.
     */
    function aboutOf({ label, otherwise, help, chose, notes, whose, id, focusKey }) {
        const isOtherwise = otherwise !== "";
        const button = html("button", `map-set-about${isOtherwise ? " is-otherwise" : ""}`, isOtherwise ? "!" : "?");
        button.type = "button";
        button.dataset.focusKey = `about:${focusKey}`;
        const name = isOtherwise ? `${label}: played otherwise` : `About ${lowered(label)}`;
        button.setAttribute("aria-label", name);
        button.title = name;
        const box = html("div", "map-set-popover");
        box.id = `${id}-about`;
        box.hidden = true;
        // focusable by a press in it, so that its keys are its own and a remake finds the focus was in it
        box.tabIndex = -1;
        button.setAttribute("aria-expanded", "false");
        button.setAttribute("aria-controls", box.id);
        if (isOtherwise) box.append(html("p", "map-set-why", otherwise));
        if (help !== null) {
            help.id = `${id}-help`;
            box.append(help);
        }
        const chosen = html("p", "map-set-chose", chose === null ? "" : capitalised(chose));
        chosen.id = `${id}-chose`;
        chosen.hidden = chosen.textContent === "";
        box.append(chosen);
        const explained = notes.map((note, i) => {
            const element = html("p", "map-note", note);
            element.id = `${id}-about-${i}`;
            return element;
        });
        box.append(...explained);
        if (whose !== null) box.append(html("p", "map-note map-set-whose", whose));
        button.addEventListener("click", () => (about?.button === button ? closeAbout() : openAbout(button, box)));
        // Escape on the button or in the popover closes it, not the inspector's own Escape
        const escape = (event) => {
            if (event.key !== "Escape" || about?.box !== box) return;
            event.preventDefault();
            event.stopPropagation();
            closeAbout(true);
        };
        button.addEventListener("keydown", escape);
        box.addEventListener("keydown", escape);
        const described = [...(chosen.hidden ? [] : [chosen.id]), ...(help === null ? [] : [help.id]), ...explained.map((x) => x.id)];
        return { button, box, described };
    }

    /**
     *     A value's row (daw §3, A row): one line of a grid of four columns every row shares, its box, "Override ‹label›",
     *     ticked where it is overridden at the row's reach, which ticking overrides with the value shown (<paramref
     *     name="tick" />, null where none can be, the box then off while unticked) and unticking removes (<paramref
     *     name="remove" />, null where it is not overridden); its label, cut where it is long, whole in its title; its
     *     control, enabled while unticked and muted, a change to it overriding; and its (?), or its ! where a rule plays it
     *     otherwise (<paramref name="otherwise" />), opening a popover of the help, what the song chose (<paramref
     *     name="chose" />), the notes that explain it (<paramref name="about" />) and whose the box is (<paramref name="whose" />),
     *     and why it plays otherwise first (aboutOf), in the row's flow under its line.
     *     A second line only where it says something the user must see: its state (nothing where it is not overridden, the
     *     box being its state, else "overridden", what a rule played instead, why it was not applied), its notes, its
     *     <paramref name="actions" /> and Use in every chorus. The second line, what the song chose and the help describe
     *     the box and the control; Delete and Backspace on the row untick it, or say it is not overridden (<paramref
     *     name="unticked" />). A row of points (daw §5) names its box itself (<paramref name="box" />, { name, title }).
     */
    function setRow({ label, control, shown = control, state, notes = [], about: explained = [], whose = null, otherwise = "", help = null, tick, remove = null, use = null, chose = null, actions = [], focusKey, box: named = null, unticked = "Not overridden" }) {
        const isTicked = remove !== null;
        const row = html("div", `map-set${isTicked ? " is-overridden" : ""}`);
        row.dataset.focusKey = `row:${focusKey}`;
        const head = html("div", "map-set-head");
        control.id = `map-set-${focusKey.replace(/[^\w-]/g, "-")}`;
        control.dataset.focusKey = focusKey;
        const box = document.createElement("input");
        box.type = "checkbox";
        box.className = "map-set-box";
        box.id = `${control.id}-box`;
        box.dataset.focusKey = `box:${focusKey}`;
        box.checked = isTicked;
        box.disabled = !isTicked && tick === null;
        box.setAttribute("aria-label", named?.name ?? `Override ${lowered(label)}`);
        box.title = named?.title ?? "Tick to set it yourself; untick to let the song choose it";
        box.addEventListener("change", () => (box.checked ? tick() : remove()));
        const name = html("label", "map-set-label", label);
        // a button named by its own words, not its row's label
        if (!(control instanceof HTMLButtonElement)) name.htmlFor = control.id;
        name.title = label;
        shown.classList.add("map-set-control");
        // a closed list's choice cut where it is long, whole in its title
        if (control instanceof HTMLSelectElement) control.title = control.selectedOptions[0]?.text ?? "";
        const popover = aboutOf({ label, otherwise, help, chose, notes: explained, whose, id: control.id, focusKey });
        head.append(box, name, shown, popover.button);
        // a row not overridden says nothing of it, where it says nothing else
        const second = html("div", "map-set-second");
        const said = html("p", "map-set-state", stateText(state));
        said.hidden = said.textContent === "";
        said.id = `${control.id}-state`;
        second.append(said);
        const described = [said.id];
        notes.forEach((note, i) => {
            const element = html("p", "map-note", note);
            element.id = `${control.id}-note-${i}`;
            described.push(element.id);
            second.append(element);
        });
        // its buttons kept focused across a remake, a note among them, as "set it at the song", read out with the box
        actions.forEach((element, i) => {
            if (element.matches("button")) element.dataset.focusKey = `action:${focusKey}:${i}`;
            if (!element.matches(".map-note")) return;
            element.id = `${control.id}-action-${i}`;
            described.push(element.id);
        });
        second.append(...actions);
        if (use !== null) second.append(useButton(use, focusKey));
        second.hidden = said.hidden && second.childElementCount === 1;
        // the state, then what the song chose, the help and the notes the popover holds, from the box and the control alike
        const description = [...described, ...popover.described].join(" ");
        box.setAttribute("aria-describedby", description);
        if (!control.hasAttribute("aria-describedby")) control.setAttribute("aria-describedby", description);
        row.addEventListener("keydown", (event) => {
            if ((event.key !== "Delete" && event.key !== "Backspace") || event.ctrlKey || event.metaKey || event.altKey) return;
            event.preventDefault();
            event.stopPropagation();
            if (isTicked) remove();
            else tell(unticked);
        });
        row.append(head, popover.box, second);
        return row;
    }

    /**
     *     The head of the rows' box column, "Override", once over each group of rows, above its first, "Points" over the
     *     Playing block's (daw §5); the boxes named by themselves, it is not read out.
     */
    function overrideHeads(panel) {
        for (const parent of new Set([...panel.querySelectorAll(".map-set")].map((x) => x.parentElement))) {
            const head = html("div", "map-set-columns", parent.matches(".map-playing-block") ? "Points" : "Override");
            head.setAttribute("aria-hidden", "true");
            parent.querySelector(":scope > .map-set").before(head);
        }
    }

    /**
     *     A row's help, as the server words it (sets.js wordsOf): its first sentence, the rest behind "more", then what may
     *     still vary under a set, none where it says nothing of it, as a section value's.
     */
    function helpOf({ help: description, varies }) {
        const help = html("div", "map-set-help");
        const first = firstSentence(description ?? "");
        if (first !== "") help.append(html("p", null, first));
        if ((description ?? "").length > first.length) {
            const more = html("details", "map-set-more");
            more.append(html("summary", null, "more"), html("p", null, description));
            help.append(more);
        }
        if (varies !== "") help.append(html("p", "map-set-varies", varies));
        return help;
    }

    /**
     *     A select of a pool's options, the genre's, what the song drew shown where nothing is set, which ticking its box
     *     overrides with, or what plays where the view serves no draw of it, as of a part's feel, figure and arpeggio; its box
     *     off where nothing of it plays, said so; labelled and helped as the server words it.
     */
    function poolRow(address, choice, kind, extraNotes = []) {
        const known = choiceOf(choice);
        if (known === undefined) return null;
        const words = wordsOf(entryOf(choice), null);
        const { chosen = {}, values = {} } = song.view.appearances[address.column];
        const playing = chosen[choice] ?? (kind === "figure" ? "own" : null);
        // what the song drew, where the view serves it; else what plays, the view telling a pool's choice only as it plays
        const drawn = values[choice]?.drawn.option ?? playing;
        const { own, playing: set } = setsOfRow(address, choice);
        const select = document.createElement("select");
        select.className = "map-set-select";
        for (const option of known.options) select.append(new Option(option.label, option.name));
        select.value = set?.option ?? drawn ?? "";
        select.addEventListener("change", () => putSet(address, choice, select.value, null));
        const said = (option) => valueText(choice, { option, value: null }, null);
        const playingLabel = playing === null ? "nothing" : said(playing);
        const overridden = set === undefined ? [] : setOverridden(address.section, choice, appearanceOfEdit(set));
        const reason = set === undefined ? null : setNotApplied(set);
        const by = own === undefined && set !== undefined ? everyLine(address, said(set.option)) : "Overridden";
        const otherwise = set === undefined || reason !== null || overridden.length === 0 ? "" : `played otherwise: ${playingLabel} (${overridden.join("; ")})`;
        const state = (set === undefined
            ? ""
            : reason !== null ? `${by} · not applied: ${reason}`
            : otherwise !== "" ? `${by} · ${otherwise}`
            : by) + setPrecedence(address, own, choice, null, (x) => said(x.option));
        const remove = own === undefined ? null : () => removeSets(address, [own], overrideTarget(own));
        // what each appearance of the section plays of it, where they differ, before it is overridden, which pins them all,
        // over the appearances that play it, which the view gives a value
        const varies = set !== undefined ? [] : variesOf(address, (appearance) => (appearance.plays.includes(address.part) ? appearance.values?.[choice]?.drawn.option ?? appearance.chosen?.[choice] : undefined),
            (x) => (kind === "figure" && x === "own" ? "their usual rhythm" : said(x)));
        // nothing shown to override with where nothing of it plays here, which its line says
        const isNone = select.value === "";
        return setRow({
            label: words.label, control: select, state, notes: [...extraNotes, ...varies, ...(isNone ? ["Nothing of it plays here; pick one to override"] : [])],
            otherwise: otherwise === "" ? "" : capitalised(otherwise), help: helpOf(words),
            tick: isNone ? null : () => putSet(address, choice, select.value, null), remove, chose: `the song plays ${playingLabel}`,
            use: useOf(address, own === undefined ? [] : [own], setTarget(address.section, subjectOf(choice), address.role)), focusKey: choice,
        });
    }

    /**
     *     A slider, stepped, its value said (aria-valuetext), a tick where the song plays it with none set, between its ends in
     *     words; a rhythm setting's (sliderRow), a device's (deviceRow) and a section's amount's (sectionValueRow). It commits
     *     on its change, a release or a key, once. An amount's (daw §3, Amounts are sliders) has beside it an output, one width
     *     whatever it says, the true value as <paramref name="said" /> words it ({ text, short }), a drawn one off the steps
     *     too, the slider at its nearest step: in short, its number and unit, so that it is never cut, its words whole in its
     *     title and the value said; both following the slider as it moves, before it commits; its ends the slider's title.
     *     None (null) for a slider whose value its row says in words of its own, a rhythm setting's.
     */
    function rangeOf({ id, min, max, step, value, tick, ends, valueText, changed, said }) {
        const input = document.createElement("input");
        input.type = "range";
        input.className = "map-set-slider";
        input.min = String(min);
        input.max = String(max);
        input.step = String(step);
        input.value = String(step > 0 ? nearestStep(value, step, min, max) : value);
        input.setAttribute("aria-valuetext", valueText);
        input.addEventListener("change", () => changed(Number(input.value)));
        const shown = html("span", "map-set-range");
        const ticks = document.createElement("datalist");
        ticks.id = `map-set-ticks-${id}`.replace(/[^\w-]/g, "-");
        ticks.append(new Option("", String(tick)));
        input.setAttribute("list", ticks.id);
        if (said === null) shown.append(html("span", "map-set-end", ends[0]), input, html("span", "map-set-end", ends[1]), ticks);
        else {
            // an amount's ends its slider's title, its output taking their room
            input.title = `${ends[0]} ↔ ${ends[1]}`;
            shown.append(input, ticks);
            const output = html("output", "map-set-amount");
            const show = ({ text, short }) => {
                output.textContent = short;
                output.title = text;
                input.setAttribute("aria-valuetext", text);
            };
            show(said(value));
            input.addEventListener("input", () => show(said(Number(input.value))));
            shown.append(output);
        }
        return { input, shown };
    }

    /** A slider of a rhythm setting, its ends in words, centred on as the song plays, stepped as the server steps it, the engine's steps or smoothly. */
    function sliderRow(address, choice, setting) {
        const words = settingWords(choice, setting);
        const inherited = inheritedOf(choice, setting);
        const { own, playing: set } = setsOfRow(address, choice, setting);
        const { input, shown: control } = rangeOf({
            id: `${choice}-${setting}`, min: 0, max: 1, step: words.step ?? entryOf(choice).step, value: set?.value ?? inherited, tick: inherited, ends: words.ends,
            valueText: set === undefined ? "as the song plays" : moveWords(words, set.value, inherited), changed: (x) => putSet(address, choice, setting, x), said: null,
        });
        const label = words.label;
        const reason = set === undefined ? null : setNotApplied(set);
        const moved = set === undefined ? "" : `${moveWords(words, set.value, inherited)}${set.value <= 0 || set.value >= 1 ? ", at its end" : ""}`;
        const state = (set === undefined ? ""
            : `${own === undefined ? everyLine(address, moved) : `${capitalised(moved)}, overridden`}${reason === null ? "" : ` · not applied: ${reason}`}`)
            + setPrecedence(address, own, choice, setting, (x) => moveWords(words, x.value, inherited));
        // which way it changes how it plays, explained in its popover
        const explained = words.only == null ? [] : [`Only toward ${words.ends[words.only]} changes how it plays.`];
        const remove = own === undefined ? null : () => removeSets(address, [own], overrideTarget(own));
        const step = Number(input.step);
        return setRow({ label, control: input, shown: control, state, about: explained, remove, chose: "as the song plays",
            tick: () => putSet(address, choice, setting, step > 0 ? nearestStep(set?.value ?? inherited, step, 0, 1) : set?.value ?? inherited),
            use: useOf(address, own === undefined ? [] : [own], setTarget(address.section, subjectOf(choice), address.role)), focusKey: `${choice}.${setting}` });
    }

    /** The rhythm and feel of a part or a drum role: Rhythm (its figure, its arpeggio under it, its sliders), then Feel. */
    function subjectRows(address, subject) {
        const choices = choicesOf(subject);
        const lines = [];
        lines.push(html("h5", "map-set-group", "Rhythm"));
        const chosen = song.view.appearances[address.column].chosen ?? {};
        if (choices.figure !== null) lines.push(poolRow(address, choices.figure, "figure"));
        if (choices.arpeggio !== null) {
            const figure = choices.figure === null ? "own" : setsOfRow(address, choices.figure).playing?.option ?? chosen[choices.figure] ?? "own";
            const notes = figure === "own" ? [] : ["Not heard with this figure unless it breaks the chords."];
            lines.push(poolRow(address, choices.arpeggio, "arpeggio", notes));
        }
        // the rhythm's help once above its sliders, every setting's alike
        if (choices.rhythm !== null) {
            const rhythm = entryOf(choices.rhythm);
            lines.push(helpOf(rhythm.words[0]));
            for (const option of rhythm.options) lines.push(sliderRow(address, choices.rhythm, option));
        }
        if (choices.feel !== null) {
            lines.push(html("h5", "map-set-group", "Feel"));
            lines.push(poolRow(address, choices.feel, "feel"));
        }
        return lines.filter((x) => x !== null);
    }

    /** All drums: one slider per rhythm setting, moving every role that plays here by a step from its own value. */
    function allDrumsRows(address) {
        const lines = [];
        const playing = rolesPlaying(address.section, address.at);
        // the settings every role's rhythm has, as the first role's, worded so
        const sample = drumRoles().length === 0 ? undefined : entryOf(choicesOf(drumRoles()[0]).rhythm);
        if (sample === undefined) return lines;
        // a role that plays nowhere here gets no set, which is said once above the sliders
        const absent = drumRoles().filter((role) => !playing.includes(role)).map((role) => `${subjectName(role).match(/\(([^)]+)\)/)?.[1] ?? role}: not played here`);
        if (absent.length > 0) lines.push(html("p", "map-note", capitalised(absent.join("; "))));
        for (const setting of sample.options) {
            const words = settingWords(sample.name, setting);
            const shift = drumStep(getSets(), address.section, setting, playing, (role) => inheritedOf(choicesOf(role).rhythm, setting), address.at);
            const own = drumSets(address.section, setting, address.at);
            // and those that play here, at This every appearance's where the appearance has none of its own
            const heard = address.at === null || own.length > 0 ? own : drumSets(address.section, setting, null);
            const input = document.createElement("input");
            input.type = "range";
            input.className = "map-set-slider";
            input.min = String(-4 * rhythmStep());
            input.max = String(4 * rhythmStep());
            input.step = String(rhythmStep());
            input.value = String(shift ?? 0);
            input.disabled = playing.length === 0;
            input.setAttribute("aria-valuetext", heard.length === 0 ? "as the song plays" : shift === null ? "set per drum" : moveWords(words, shift, 0));
            input.addEventListener("change", () => putDrumStep(address, setting, Number(input.value)));
            const control = html("span", "map-set-range");
            control.append(html("span", "map-set-end", words.ends[0]), input, html("span", "map-set-end", words.ends[1]));
            // and, at Every, the appearances with drum sets of their own of the setting
            const others = address.at !== null ? [] : sectionOf(address.section).columns.filter((c) => drumSets(address.section, setting, appearanceOf(song.view.appearances[c])).length > 0);
            // at This, its own sets beside every appearance's: those of every appearance set aside where its own are of each
            // of their drums, else it plays partly its own, the rest every appearance's
            const word = sectionWord(address.role);
            const every = address.at === null || own.length === 0 ? [] : drumSets(address.section, setting, null);
            const isAside = every.every((x) => own.some((y) => y.choice === x.choice));
            const reach = address.at === null || own.length === 0 ? ""
                : every.length === 0 ? `, this ${word} only`
                : isAside ? `, this ${word} only · what is set for every ${word} is not used here`
                : `, some drums set for this ${word} only · the others as in every ${word}`;
            const state = (heard.length === 0 ? "" : shift === null ? "Set per drum: set each in its role's tab to override it"
                : own.length === 0 ? everyLine(address, moveWords(words, shift, 0)) : `${capitalised(moveWords(words, shift, 0))}, overridden`)
                + reach + others.map((c) => ` · ${columnNames[c]} is set separately`).join("");
            const remove = own.length === 0 ? null : () => removeSets(address, own, drumsOverrideTarget(address.section, address.role, address.at, setting));
            // no tick where no drum plays here, nor where the drums are set apart, which a step would set alike
            lines.push(setRow({ label: `Drums: ${lowered(words.label)}`, control: input, shown: control, state, remove, chose: "as the song plays",
                notes: playing.length === 0 ? ["No drum plays here to override"] : [],
                tick: playing.length === 0 || shift === null ? null : () => putDrumStep(address, setting, shift ?? 0),
                use: useOf(address, own, drumsTarget(address.section, address.role, null)), focusKey: `drums.${setting}` }));
        }
        return lines;
    }

    // --- the devices the server serves: a part's style, the drums' and the section's effects and tricks --------------------

    // whether a section's effects and tricks are unfolded, kept across selections
    let isEffectsOpen = false;

    /**
     *     A device's value in words, as the server words its row (its SetWords): a switch's its end, "changes pushed", "no
     *     octaves"; a pool's its option's, "root and fifth"; a setting's its share, of what where the server says, "30% of
     *     free bars".
     */
    function deviceValueText(device, { option, value }) {
        const words = wordsOf(device, option);
        if (device.kind === "switch") return words.ends[value === 1 ? 1 : 0];
        if (device.kind === "pool") return words.ends[device.options.indexOf(option)] ?? option;
        return `${shareShort(value)}${words.of == null ? "" : ` of ${words.of}`}`;
    }

    /** A device setting's share in short, as its output beside its slider says it: "35%"; its words whole as deviceValueText says them. */
    const shareShort = (value) => `${Math.round(100 * value)}%`;

    /** A line's value in words (sets.js isLineValue): its dynamics a factor on the part's own, "×1.5", "×0", its stepwiseness a share, "70%"; another fails, worded by none. */
    function lineValueText(choice, value) {
        switch (kindOf(choice)) {
            case "dynamics":
                return `×${Math.round(value * 100) / 100}`;
            case "stepwiseness":
                return shareShort(value);
            default:
                throw new Error(`A line's value ${choice} has no words.`);
        }
    }

    /**
     *     A device set, at a cell or a section's head, in the appearances it reaches: one set, in place of any at its address,
     *     as one change; one set for every appearance only, at This, said so, as the meter's is: "Hi-hat's role in every
     *     chorus: colour, overridden (it cannot differ between choruses)."
     */
    function putDevice(address, device, option, value) {
        const set = setOf({ section: address.section, choice: device.name, option, value, role: address.role }, address.at);
        const word = sectionWord(sectionOf(address.section).role ?? address.role);
        const message = address.isEveryOnly === true
            ? `${wordsOf(device, option).label} in every ${word}: ${valueText(deviceKey(device, option), set, null)}, overridden (it cannot differ between ${plural(word)}).`
            : overriddenText(set);
        changeSets(address, withSet(getSets(), set), message);
    }

    /**
     *     A device's row (interaction §4, How it plays, Effects and tricks), built from the server's entry (sets.js deviceOf),
     *     and a line's value's (sets.js isLineValue): a switch's on and off, each by its words, a pool's options, a setting's
     *     slider between its worded ends, and a line's value's alike; showing what
     *     the song drew at the column its section's rows read (columnRead), its box ticking which overrides with the value
     *     shown, a setting's at its nearest step; its state, "Changes on the beat, overridden", what the
     *     song chose in its popover, where it is set, its box ticked, which unticking removes, else nothing; where it plays otherwise, the server's
     *     rule, its notes of what else it reaches, and where the appearances drew it otherwise. A value a rule of the column
     *     would play otherwise, as the view offers it, off, marked by why in short, its whole reason its title; one its genre
     *     never draws marked "not one of Rock's" (genreOptionsOf). None where the view gives it no value there, as where its
     *     part rests throughout. A device set for every appearance only, a drum's role, writes every appearance's at This too,
     *     labelled "every chorus only", reading the selected appearance, as the meter does (sectionValueRow). A drum moved to
     *     another role opens that role's tab, where its row then is.
     */
    function deviceRow(selection, device, option) {
        const isPool = device.kind === "pool";
        const key = deviceKey(device, option);
        const isEveryOnly = device.everyAppearanceOnly && selection.at !== null;
        const address = isEveryOnly ? { ...selection, at: null, isEveryOnly } : selection;
        const column = columnRead(address.section, selection.at);
        const value = column === undefined ? undefined : song.view.appearances[column].values?.[key];
        if (value === undefined) return null;
        const words = wordsOf(device, option);
        const { own, playing: set } = setsOfRow(address, device.name, isPool ? null : option);
        const said = (x) => valueText(key, x, null);
        // what a rule of the column would play otherwise were it set, and whether its genre draws it, a switch's on and a
        // setting's share, a pool's option
        const refusedOf = (x) => song.view.appearances[column].offers?.options.find((o) => o.choice === device.name && o.option === x.option && (o.value ?? null) === x.value);
        const named = genreOptionsOf(device.name);
        const isNamed = (x) => named === undefined || (!isPool && x.value === 0) || named.includes(x.option);
        const notes = [];
        let control;
        let shown;
        // a setting's slider, and a line's value's, an amount of a part's alone (sets.js isLineValue)
        const isSlider = device.kind === "setting" || device.kind === "amount";
        if (isSlider) {
            const most = refusedOf({ option, value: device.max });
            ({ input: control, shown } = rangeOf({
                id: key, min: device.min, max: device.max, step: device.step, value: set?.value ?? value.drawn.value, tick: value.drawn.value, ends: words.ends,
                valueText: said(set ?? value.drawn), changed: (x) => putDevice(address, device, option, x),
                said: (x) => ({ text: said({ option, value: x }), short: device.kind === "amount" ? said({ option, value: x }) : shareShort(x) }),
            }));
            // a share a rule keeps at none marked why, its control enabled as every row's is, what it plays said where it plays otherwise
            if (most !== undefined) {
                const off = html("span", "map-set-off", most.short);
                off.title = most.misfit;
                shown.append(off);
            }
            if (!isNamed({ option, value: device.max })) notes.push(`Not one of ${genreOwn()}.`);
        } else {
            const select = document.createElement("select");
            select.className = "map-set-select";
            const choices = isPool ? device.options.map((x) => ({ option: x, value: null })) : [1, 0].map((x) => ({ option, value: x }));
            for (const x of choices) {
                const refused = refusedOf(x);
                const item = new Option(`${capitalised(said(x))}${isNamed(x) ? "" : ` · not one of ${genreOwn()}`}${refused === undefined ? "" : ` · ${refused.short}`}`, isPool ? x.option : String(x.value));
                if (refused !== undefined) {
                    item.disabled = true;
                    item.title = refused.misfit;
                }
                select.append(item);
            }
            select.value = isPool ? set?.option ?? value.drawn.option : String(set?.value ?? value.drawn.value);
            select.addEventListener("change", () => {
                if (isDrumRole(device)) drumTab = select.value;
                if (isPool) putDevice(address, device, select.value, null);
                else putDevice(address, device, option, Number(select.value));
            });
            control = select;
            shown = select;
        }
        const told = isPool ? null : option;
        const { state, otherwise } = valueState({
            address, choice: device.name, option: told, set, own, drawn: value.drawn, used: value.used, said,
            otherwise: () => playedOtherwise(address, device.name, set, own, { key, said }),
        });
        if (set !== undefined) notes.push(...setOverridden(set.section, device.name, appearanceOfEdit(set), "note", told).map(capitalised));
        else notes.push(...variesOf({ ...address, column }, (x) => (x.values?.[key] === undefined ? undefined : said(x.values[key].drawn)), (x) => x));
        const remove = own === undefined ? null : () => removeSets(address, [own], overrideTarget(own));
        const target = address.part === null ? sectionTarget(address.section, address.role) : setTarget(address.section, address.part, address.role);
        // the value shown overridden, a setting's at its nearest step, said where the song drew it off them
        const shownValue = set ?? value.drawn;
        const stepped = isSlider ? nearestStep(shownValue.value, device.step, device.min, device.max) : shownValue.value;
        if (set === undefined && isSlider && said(shownValue) !== said({ option, value: stepped }))
            notes.push(`The song's ${said(shownValue)}; ticking sets ${said({ option, value: stepped })}`);
        const tick = () => (isPool ? putDevice(address, device, shownValue.option, null) : putDevice(address, device, option, stepped));
        const row = setRow({
            label: isEveryOnly ? `${words.label} · every ${sectionWord(address.role)} only` : words.label, control, shown, state, notes, otherwise,
            help: helpOf(words), tick, remove, chose: `the song chose ${said(value.drawn)}`, use: useOf(address, own === undefined ? [] : [own], target), focusKey: key,
        });
        row.classList.add("map-device");
        row.dataset.value = key;
        if (isEveryOnly) row.dataset.everyOnly = "true";
        return row;
    }

    /**
     *     The rows of a group's devices the server serves (sets.js servedRows), a cell's those at its part: a row for each
     *     option of a switch or a setting, one for a pool, each at its option's part where its options are parts, a level's
     *     and who solos'; those that <paramref name="fits" />, and the view gives a value.
     */
    const deviceRows = (address, group, fits = () => true) => servedRows(group, group === "effects" ? null : address.part)
        .filter(fits)
        .map(({ device, option }) => deviceRow(address, device, option))
        .filter((x) => x !== null);

    /** A part's Style at its cell (interaction §4, How it plays): its devices' rows under their heading, its level's among them; none where it has none. */
    function styleRows(address) {
        const rows = deviceRows(address, "style");
        return rows.length === 0 ? [] : [html("h5", "map-set-group", "Style"), ...rows];
    }

    /** The Drums cell's devices of the section's (interaction §4, the Drums cell), after its tabs: ghost notes and hat rolls, as the server serves them; not the drums' roles, in their tabs. */
    function drumDeviceRows(address) {
        const rows = deviceRows(address, "drums", ({ device }) => !isDrumRole(device));
        if (rows.length === 0) return [];
        const box = html("div", "map-drum-devices");
        box.append(...rows);
        return [box];
    }

    /**
     *     A role's tab's drums (interaction §4, the Drums cell): the row of each drum that takes the role in the section, as
     *     the view gives the drum's role at the column the rows read, or that is set to it, so that a drum just moved stays in
     *     view, its control focused, while the song is made again, and one a rule plays otherwise shows in both; each a
     *     select of the roles that moves it to another, its label naming its drum; none where no drum takes it.
     */
    function drumRoleRows(address, role) {
        const column = columnRead(address.section, address.at);
        return deviceRows(address, "drums", ({ device, option }) => isDrumRole(device)
            && (song.view.appearances[column]?.values?.[deviceKey(device, option)]?.used.option === role || setsOfRow({ ...address, at: device.everyAppearanceOnly ? null : address.at }, device.name).playing?.option === role));
    }

    /**
     *     A section's Effects and tricks at its head (interaction §4), folded, remembering whether they are unfolded: a row for
     *     each of its own devices the server serves; how many of its switches play at the column its rows read, and of its
     *     pools how many play an option other than their first, which is a pool's off among them, as the pedal's none, counted
     *     in its summary, and how many are overridden at the address, which the head's ● marks, "Effects and tricks (2 on, 1
     *     overridden)"; none where the view gives none of them.
     */
    function effectsAndTricks(address) {
        const rows = deviceRows(address, "effects");
        if (rows.length === 0) return null;
        const column = columnRead(address.section, address.at);
        const values = song.view.appearances[column]?.values ?? {};
        const switches = servedDevices("effects").filter((device) => device.kind === "switch").flatMap((device) => device.options.map((option) => ({ device, option })));
        const pools = servedDevices("effects").filter((device) => device.kind === "pool");
        const on = switches.filter(({ device, option }) => values[`${device.name}.${option}`]?.used.value === 1).length
            + pools.filter((device) => values[device.name] !== undefined && values[device.name].used.option !== device.options[0]).length;
        const mine = servedDevices("effects").flatMap((device) => (device.kind === "pool" ? [null] : device.options).map((option) => setsOfRow(address, device.name, option).own))
            .filter((x) => x !== undefined).length;
        const box = html("details", "map-effects");
        box.open = isEffectsOpen;
        box.addEventListener("toggle", () => (isEffectsOpen = box.open));
        const summary = html("summary", null, `Effects and tricks (${on} on${mine === 0 ? "" : `, ${mine} overridden`})`);
        summary.dataset.focusKey = "effects";
        box.append(summary, ...rows);
        return box;
    }

    /**
     *     How it plays at a cell (interaction §4): a part's rhythm and feel in its section, for every appearance of it, then
     *     its Style, its level among it, folded; the Drums cell's tabs, All drums, its sliders and the drums' Style, their
     *     level, and a role each, the drums taking the role listed above its rhythm and feel, then the section's drum devices.
     *     None for a part without choices of its own here.
     */
    function howItPlays(address) {
        const isDrums = address.part === "drum";
        const isServed = getSectionOptions() !== null;
        if (isServed && !isDrums && choicesOf(address.part) === null) return null;
        const box = html("details", "map-how-plays");
        box.open = isHowOpen;
        box.addEventListener("toggle", () => (isHowOpen = box.open));
        const summary = html("summary", null, "How it plays");
        summary.dataset.focusKey = "how";
        box.append(summary);
        // nothing of it known where the server could not serve its entries, which word and bound every row
        if (!isServed) {
            box.append(html("p", "map-note", "How it plays needs the song's options, which could not be fetched."));
            return box;
        }
        if (getChoices() === null) {
            box.append(html("p", "map-note", "How it plays needs the genre choices, which could not be fetched."), ...styleRows(address), ...(isDrums ? drumDeviceRows(address) : []));
            return box;
        }
        if (!isDrums) {
            box.append(...subjectRows(address, address.part), ...styleRows(address));
            return box;
        }
        const strip = html("div", "map-drum-tabs");
        strip.setAttribute("role", "tablist");
        strip.setAttribute("aria-label", "Drums");
        const tabsOf = [["all", "All drums"], ...drumRoles().map((role) => [role, subjectName(role)])];
        for (const [tab, label] of tabsOf) {
            const button = html("button", "map-drum-tab", label);
            button.type = "button";
            button.setAttribute("role", "tab");
            button.setAttribute("aria-selected", String(tab === drumTab));
            button.tabIndex = tab === drumTab ? 0 : -1;
            button.dataset.focusKey = `tab:${tab}`;
            button.dataset.tab = tab;
            button.addEventListener("click", () => {
                drumTab = tab;
                showSelected();
            });
            strip.append(button);
        }
        strip.addEventListener("keydown", (event) => {
            if (event.key !== "ArrowLeft" && event.key !== "ArrowRight") return;
            event.preventDefault();
            const at = tabsOf.findIndex(([tab]) => tab === drumTab);
            drumTab = tabsOf[(at + (event.key === "ArrowRight" ? 1 : tabsOf.length - 1)) % tabsOf.length][0];
            showSelected();
            selectedPanel.querySelector(`[data-focus-key="tab:${drumTab}"]`)?.focus();
        });
        const panel = html("div", "map-drum-panel");
        panel.setAttribute("role", "tabpanel");
        panel.append(...(drumTab === "all" ? [...allDrumsRows(address), ...styleRows(address)] : [...drumRoleRows(address, drumTab), ...(rolesPlaying(address.section, address.at).includes(drumTab)
            ? subjectRows(address, drumTab)
            : [html("p", "map-note", `${subjectName(drumTab)}: not played here`)])]));
        box.append(strip, panel, ...drumDeviceRows(address));
        return box;
    }

    /**
     *     The rows Changes lists of your sets that the song plays: a drum setting moved alike over every role that plays
     *     as one row (All drums), every other set a row of its own; each with its text, its target and its Remove.
     */
    function setChangeRows(sets) {
        const listed = [];
        const done = new Set();
        for (const set of sets) {
            if (done.has(set)) continue;
            const subject = subjectOf(set.choice);
            const at = appearanceOfEdit(set);
            if (isRhythm(set.choice) && drumRoles().includes(subject)) {
                const playing = rolesPlaying(set.section, at);
                const shift = drumStep(sets, set.section, set.option, playing, (role) => inheritedOf(choicesOf(role).rhythm, set.option), at);
                if (shift !== null && playing.length > 1) {
                    const group = sets.filter((x) => x.section === set.section && x.option === set.option && isRhythm(x.choice) && drumRoles().includes(subjectOf(x.choice))
                        && isSameAppearance(appearanceOfEdit(x), at));
                    for (const x of group) done.add(x);
                    const target = drumsOverrideTarget(set.section, set.role, at, set.option);
                    listed.push({ set, text: `${target}: ${moveWords(settingWords(set.choice, set.option), shift, 0)}, overridden`, target, gone: group, tab: "all" });
                    continue;
                }
            }
            done.add(set);
            listed.push({ set, text: `${setLine(set)}, overridden`, target: overrideTarget(set), gone: [set], tab: null });
        }
        return listed;
    }

    /** Sets taken out by a row's ✕ in Changes. */
    function removeSetRow({ set, target, gone }) {
        const column = firstColumnOf(set);
        commit({ form: getForm(), takes: getTakes(), sets: withoutSets(getSets(), gone) }, {
            message: `${target}: override removed.`,
            target: column === undefined ? null : columnKeys[column],
            section: set.section,
            part: isHeadValue(set.choice) ? null : rowOfSet(set),
            at: appearanceOfEdit(set),
        });
    }

    // --- a section's values ---------------------------------------------------------------------------------------------

    // whether a section's Values are unfolded, kept across selections
    let isValuesOpen = false;

    /** A section value's row's words, as the server words its entry: its label, "Energy", "Bars", its help and its ends. */
    const sectionValueWords = (choice) => wordsOf(sectionValueOf(choice), null);

    /** A section value's row label: "Energy", "Bars". */
    const sectionValueLabel = (choice) => sectionValueWords(choice).label;

    /** An energy against the song's in words, as a block's title says it: "+0.25", "+0.4", "−1.0". */
    const energyText = (energy) => {
        // to two places, one kept where the second is 0: "+0.25", "+0.4", "+1.0"; signed as it is said, so that −0.001 is "+0.0"
        const rounded = Math.sign(energy) * Math.round(Math.abs(energy) * 100) / 100;
        return `${rounded >= 0 ? "+" : "−"}${Math.abs(rounded).toFixed(2).replace(/(\.\d)0$/, "$1")}`;
    };

    /** A tempo option's factor, the ratio it names, 5/4 for "5:4". */
    const factorOf = (option) => {
        const [faster, slower] = option.split(":").map(Number);
        return faster / slower;
    };

    /** A key in semitones from the song's in short, by its name and its offset: "G (+2)", "E" for the song's. */
    function keyShort(offset) {
        const row = valueRowOf("key");
        const name = row.text((((row.reported + offset) % 12) + 12) % 12);
        return offset === 0 ? name : `${name} (${offset > 0 ? "+" : "−"}${Math.abs(offset)})`;
    }

    /** A key in semitones from the song's, by its name and its offset: "G (+2)", "E, the song's key". */
    const keyText = (offset) => (offset === 0 ? `${keyShort(0)}, the song's key` : keyShort(offset));

    /** An amount of a section's in short, as its output beside its slider says it: "+0.25", "G (+2)", "E"; its words whole as sectionValueText says them. */
    const sectionAmountShort = (choice, value) => (choice === "section.key" ? keyShort(value) : valueText(choice, { option: null, value }, null));

    /** A tempo against the song's, in beats a minute and its ratio: "150 bpm, ×5/4", "120 bpm, the song's tempo"; a ratio none of the options' by its factor. */
    function tempoText({ option, value }) {
        const factor = option === null ? value : factorOf(option);
        const ratio = Math.abs(factor - 1) < 1e-9 ? "the song's tempo" : option === null ? `×${factor.toFixed(2)}` : `×${option.replace(":", "/")}`;
        return song.values.bpm === null ? capitalised(ratio) : `${Math.round(song.values.bpm * factor)} bpm, ${ratio}`;
    }

    /**
     *     A section value in words, as a set or as the view gives it ({ option, value }): "+1.0", "its pattern twice", "half
     *     time", "G (+2)", "Dorian", "the song's own", "I–♭VII–IV–I, rock's loop"; a section's own chords by their numerals in
     *     the mode and the key of the column given, "I–vi–IV–V (C–Am–F–G)", by their degrees where none is; "none" for a pool's none.
     */
    function sectionValueText(choice, { option, value }, column) {
        if (choice === "section.energy") return energyText(value);
        if (choice === "section.key") return keyText(value);
        if (choice === "section.tempo") return tempoText({ option, value });
        if (option === null) return "none";
        // a pool whose options the server words, the drums' time's
        const { options, words: [{ ends }] } = sectionValueOf(choice);
        if (ends.length > 0 && options.includes(option)) return lowered(ends[options.indexOf(option)]);
        if (choice === "section.mode") return optionLabel("scale", option);
        if (choice === "section.meter") return option;
        if (choice === "progression") return option === "drawn" ? "the song's chords" : optionLabel(choice, option);
        if (choice === "section.chords") return numeralsText(option, column);
        return lowered(optionLabel(choice, option));
    }

    /**
     *     Each degree's chord at a column as the server names it (the view's offers), 1 to 7, { numeral, chord }, in its mode as
     *     it plays, or as it drew it; null where the view names none.
     */
    function degreeNames(column, isDrawn = false) {
        const offers = column === undefined ? undefined : song?.view.appearances[column]?.offers;
        return (isDrawn ? offers?.drawnDegrees : offers?.degrees) ?? null;
    }

    /**
     *     Degrees in words, as numerals and their chords at a column as the server names them, "I–vi–IV–V (C–Am–F–G)", in its
     *     mode as it plays or as it drew it; by their degrees, "1–6–4–5", where it names none.
     */
    function numeralsText(option, column, isDrawn = false) {
        const degrees = degreesOf(option) ?? option.split(" ").map(Number);
        const names = degreeNames(column, isDrawn);
        if (names === null) return degrees.join("–");
        return `${degrees.map((x) => names[x - 1].numeral).join("–")} (${degrees.map((x) => names[x - 1].chord).join("–")})`;
    }

    /** Whether two section values are the same: their options, and their values where both have one, an amount's or a switch's, 1 or 0. */
    const isSameValue = (a, b) => (a.option ?? null) === (b.option ?? null) && (a.value == null || b.value == null || Math.abs(a.value - b.value) < 1e-9);

    /** A section value's option, a tempo by its factor where the song drew none of the options' names; null where none names it. */
    const optionOf = (choice, options, { option, value }) => option
        ?? (choice === "section.tempo" && value !== null ? options.find((x) => Math.abs(factorOf(x) - value) < 1e-9) ?? null : null);

    /**
     *     A select of a section value's options, the drawn's shown where nothing is set; one the song drew
     *     none of the options' of, by its value, first; each marked as <paramref name="markOf" /> marks it, its words after its
     *     own, and one that cannot play there disabled.
     */
    function optionSelect(address, choice, options, drawn, set, markOf = () => ({ text: "", isOff: false })) {
        const select = document.createElement("select");
        select.className = "map-set-select";
        const drawnOption = optionOf(choice, options, drawn);
        if (drawnOption === null && set === undefined) {
            const own = new Option(capitalised(valueText(choice, drawn, null)), "");
            own.disabled = true;
            select.append(own);
        }
        for (const option of options) {
            const { text, isOff, title = "" } = markOf(option);
            const element = new Option(`${capitalised(valueText(choice, { option, value: null }, null))}${text}`, option);
            element.disabled = isOff && option !== set?.option;
            if (title !== "") element.title = title;
            select.append(element);
        }
        select.value = set?.option ?? drawnOption ?? "";
        select.addEventListener("change", () => putSectionValue(address, choice, select.value, null));
        return { control: select, shown: select };
    }

    /**
     *     A section value set at its head, in the appearances it reaches: one set, in place of any at its address, as one
     *     change; one set for every appearance only, at This, said so: "Meter in every chorus: 3/4, overridden (it cannot
     *     differ between choruses)."
     */
    function putSectionValue(address, choice, option, value) {
        const set = setOf({ section: address.section, choice, option, value, role: address.role }, address.at);
        const word = sectionWord(sectionOf(address.section).role ?? address.role);
        const message = address.isEveryOnly === true
            ? `${sectionValueLabel(choice)} in every ${word}: ${valueText(choice, set, null)}, overridden (it cannot differ between ${plural(word)}).`
            : overriddenText(set);
        changeSets(address, withSet(getSets(), set), message);
    }

    /** The genre's name as an option outside its pool is marked by: "Rock's", or "the usual ones" for a song of no genre. */
    function genreOwn() {
        const row = valueRowOf("genre");
        const name = row === undefined ? "None" : row.text(row.reported);
        return name === "None" ? "the usual ones" : `${name}'s`;
    }

    /** The options of a section value its song's genre names (the view's genreOptions); undefined where the view names none. */
    const genreOptionsOf = (choice) => song.view.genreOptions?.[choice];

    /** What an option of a value would do set at a column, as the view offers it: { chords, misfit, short }; undefined where it offers none. */
    const offerAt = (column, choice, option) => song.view.appearances[column]?.offers?.options.find((x) => x.choice === choice && x.option === option);

    /**
     *     A value's options as its row offers them, its genre's first, in their order, and the others after, each marked "not
     *     one of Rock's"; and one that does not fit at the column, as the view offers it, off, marked by why in short, its
     *     whole reason its title.
     */
    function genreMarked(choice, options, column) {
        const named = genreOptionsOf(choice) ?? options;
        const ordered = [...options.filter((x) => named.includes(x)), ...options.filter((x) => !named.includes(x))];
        const markOf = (option) => {
            const offer = offerAt(column, choice, option);
            const outside = named.includes(option) ? "" : ` · not one of ${genreOwn()}`;
            return { text: `${outside}${offer?.short == null ? "" : ` · ${offer.short}`}`, isOff: offer?.misfit != null, title: offer?.misfit ?? "" };
        };
        return { options: ordered, markOf };
    }

    /** The columns a set of a section value reaches: its own appearance's, or, of every appearance, each of its section's that sets none of its own at the address. */
    function reachedBy(set) {
        const at = appearanceOfEdit(set);
        if (at !== null) return [appearanceColumn(set.section, at)].filter((c) => c >= 0);
        return sectionOf(set.section).columns.filter((c) => setAt(getSets(), set.section, set.choice, set.option, appearanceOf(song.view.appearances[c])) === undefined);
    }

    /**
     *     What a row's second line says of where a set that reaches it plays otherwise (interaction §2), one way at This and
     *     at Every, only what applies at the selection: at This, "played otherwise: 120 bpm, the song's tempo (<rule>)" where
     *     the appearance plays otherwise, or "played otherwise (<rule>)" for a set of its own a rule played otherwise where
     *     it is not heard; at Every, each appearance it reaches that plays otherwise by name, "played otherwise in the 1st
     *     verse: … (<rule>)", or the rules where none of them does, as one that leaves it unheard. The server names a set's
     *     rules, not the appearances they played in, so that the appearances are read from what each plays. Who plays' read
     *     by its part's key in the view (<paramref name="key" />) and said by <paramref name="said" />, what an appearance
     *     plays by <paramref name="saidAt" />, what it plays the set by <paramref name="same" />.
     */
    function playedOtherwise(address, choice, set, own, {
        key = choice, said = (x) => valueText(key, x, null), saidAt = (c, x) => said(x), same = isSameValue,
    } = {}) {
        const rules = setOverridden(set.section, choice, appearanceOfEdit(set), "set", optionTold(set));
        const usedAt = (c) => song.view.appearances[c].values?.[key]?.used;
        const differs = (c) => usedAt(c) !== undefined && !same(usedAt(c), set);
        const why = rules.length === 0 ? "" : ` (${rules.join("; ")})`;
        if (address.at !== null) {
            if (differs(address.column)) return ` · played otherwise: ${saidAt(address.column, usedAt(address.column))}${why}`;
            return own !== undefined && rules.length > 0 ? ` · played otherwise${why}` : "";
        }
        const otherwise = reachedBy(set).filter(differs);
        if (otherwise.length === 0) return rules.length === 0 ? "" : ` · played otherwise${why}`;
        return otherwise.map((c) => ` · played otherwise in ${columnNames[c]}: ${saidAt(c, usedAt(c))}${why}`).join("");
    }

    /**
     *     What a row of a section's value or a cell's who plays says (interaction §2), { state, otherwise }: on its second
     *     line, nothing where nothing is set, its box its state, but "played otherwise: −5" where what plays (<paramref
     *     name="used" />, none where the row does not say it) is not what the song drew, which its control shows; "+1.0,
     *     overridden" where it is overridden, what the song chose in its popover, at This under every appearance's set "Every
     *     chorus: +1.0", then why it was not applied or where it plays otherwise (<paramref name="otherwise" />); and the
     *     other reach's set at its address. And why it plays otherwise, its !'s popover's first words, "" where it plays as
     *     shown or as set. Each value said by <paramref name="said" />, the first capitalised by <paramref name="capital" />
     *     and followed by <paramref name="aside" />, as the chords' "· vamped"; the other reach's said by <paramref
     *     name="precedence" /> where the row words it itself.
     */
    function valueState({ address, choice, option = null, set, own, drawn, used = undefined, said, otherwise, capital = capitalised, precedence = undefined, aside = "" }) {
        const reason = set === undefined ? null : setNotApplied(set);
        const after = reason !== null ? ` · not applied: ${reason}` : set === undefined ? "" : otherwise();
        // what plays said otherwise than what the song drew, as a tempo by its option and its factor alike are not
        const drift = set === undefined && used !== undefined && said(used) !== said(drawn) ? ` · played otherwise: ${said(used)}` : "";
        const state = (set === undefined ? `${aside}${drift}`
            : own === undefined ? `${everyLine(address, said(set))}${aside}${after}`
            : `${capital(said(set))}${aside}, overridden${after}`)
            + (precedence ?? setPrecedence(address, own, choice, option, said));
        // a draw played otherwise, which the view does not say why, said as what plays; a set's, by its rules
        const why = drift !== "" ? `The song plays it as ${said(used)} here` : reason === null ? stateText(after) : "";
        return { state, otherwise: why };
    }

    /**
     *     Where a section value plays the song's own at an address, { isFirstSections, isSongs, isOff, what }: the song's
     *     first appearance in the song's key and at its tempo, whatever is set it, and its first section in its mode and its
     *     meter, every time (isSongs), what of the song's it plays (what); and whether a set there reaches no other
     *     appearance, so that its row is off, a mode or a meter set there none at all (isOff).
     */
    function songsOwn(address, choice) {
        const { columns, times } = sectionOf(address.section);
        const isFirstSections = choice === "section.mode" || choice === "section.meter";
        const isSongs = ((choice === "section.key" || choice === "section.tempo") && columns[0] === 0 && (address.at === null || address.column === 0))
            || (isFirstSections && columns[0] === 0);
        const isOff = isSongs && (times === 1 || address.at !== null || isFirstSections);
        const what = { "section.key": "key", "section.tempo": "tempo", "section.mode": "mode", "section.meter": "meter" }[choice];
        return { isFirstSections, isSongs, isOff, what };
    }

    /**
     *     A section value's row (interaction §4, Values at a section): its control, a slider of an amount or a select of its
     *     options, showing what the song drew there, its box ticking which overrides with the value shown, an amount at its
     *     nearest step, a tempo none of the options names leaving it off; its state, "+1.0, overridden", what the song chose in its popover,
     *     where it is set, its box ticked, which unticking removes, else nothing; where it plays otherwise, its notes, its place's step for energy, the song's first
     *     appearance's key and tempo the song's, and where the appearances drew it otherwise. At Every it reads the section's
     *     first appearance that is no variant (columnRead). A value set for every appearance only, the meter, reads and writes
     *     every appearance's at This too, labelled "every chorus only", as the first section's mode and meter are the song's.
     */
    function sectionValueRow(selection, choice) {
        const entry = sectionValueOf(choice);
        const words = sectionValueWords(choice);
        const isAmount = entry.kind === "amount";
        // a value set for every appearance only set so at This too, which its row and its change say (the server's EveryAppearanceOnly)
        const isEveryOnly = entry.everyAppearanceOnly && selection.at !== null;
        const address = isEveryOnly ? { ...selection, at: null, isEveryOnly } : selection;
        const { times } = sectionOf(address.section);
        const column = columnRead(address.section, selection.at);
        const appearance = song.view.appearances[column];
        const value = appearance.values?.[choice];
        const options = entry.options;
        // none where the view gives it none
        if (value === undefined) return null;
        const { own, playing: set } = setsOfRow(address, choice);
        // a mode's and a pace's options their genre's first, those that cannot play here marked why
        const marked = choice === "section.mode" || choice === "harmonicRhythm" ? genreMarked(choice, options, column) : { options, markOf: undefined };
        const said = (x) => valueText(choice, x, null);
        // an amount a slider, its true value beside it, as the song drew it off its steps too
        const slider = !isAmount ? null : rangeOf({
            id: choice, min: entry.min, max: entry.max, step: entry.step, value: (set ?? value.drawn).value, tick: value.drawn.value, ends: words.ends,
            valueText: said(set ?? value.drawn), changed: (x) => putSectionValue(address, choice, null, x), said: (x) => ({ text: said({ option: null, value: x }), short: sectionAmountShort(choice, x) }),
        });
        const { control, shown } = isAmount ? { control: slider.input, shown: slider.shown } : optionSelect(address, choice, marked.options, value.drawn, set, marked.markOf);
        const { isFirstSections, isSongs, isOff, what } = songsOwn(address, choice);
        control.disabled = isOff;
        const { state, otherwise } = valueState({ address, choice, set, own, drawn: value.drawn, used: value.used, said, otherwise: () => playedOtherwise(address, choice, set, own) });
        const notes = set === undefined ? [] : setOverridden(set.section, choice, appearanceOfEdit(set), "note");
        // an appearance's energy is its section's and a step by its place, explained in its popover
        const explained = [];
        if (choice === "section.energy" && Math.abs(appearance.energy - value.used.value) >= 0.05)
            explained.push(`${capitalised(columnNames[column])} plays ${energyText(appearance.energy)}: its place in the song adds ${energyText(appearance.energy - value.used.value)}`);
        if (set === undefined) notes.push(...variesOf({ ...address, column }, (x) => (x.values?.[choice] === undefined ? undefined : said(x.values[choice].drawn)), (x) => x));
        // the value shown overridden: an amount at its nearest step, said where the song drew it off them; an option by its
        // name, a tempo by the option of its factor, none where no option names it, which a pick of one overrides
        const shownValue = set ?? value.drawn;
        const stepped = isAmount ? nearestStep(shownValue.value, entry.step, entry.min, entry.max) : null;
        if (set === undefined && isAmount && said(shownValue) !== said({ option: null, value: stepped }))
            notes.push(`The song's ${said(shownValue)}; ticking sets ${said({ option: null, value: stepped })}`);
        const option = isAmount ? null : shownValue.option ?? (control.value === "" ? null : control.value);
        if (!isAmount && option === null && set === undefined && !isOff) notes.push(`The song's ${said(value.drawn)}, none of the options; pick one to override`);
        const tick = isOff ? null : isAmount ? () => putSectionValue(address, choice, null, stepped) : option === null ? null : () => putSectionValue(address, choice, option, null);
        const remove = own === undefined ? null : () => removeSets(address, [own], overrideTarget(own));
        // the song's first appearance's key and tempo, and its first section's mode and meter, the song's: set it at the song
        const actions = [];
        if (isSongs) {
            const note = html("p", "map-note map-song-value", `${address.at === null && times > 1 && !isFirstSections ? `${capitalised(columnNames[0])} plays` : "Plays"} in the song's ${what}: `);
            const link = html("button", "map-song-value-link", "set it at the song");
            link.type = "button";
            link.title = `Select the song's ${what}`;
            link.addEventListener("click", () => selectValue(what));
            note.append(link);
            actions.push(note);
        }
        const row = setRow({
            label: isEveryOnly ? `${words.label} · every ${sectionWord(address.role)} only` : words.label, control, shown, state, notes, about: explained, otherwise,
            help: helpOf(words), tick, remove, chose: `the song chose ${said(value.drawn)}`, actions,
            use: useOf(address, own === undefined ? [] : [own], sectionTarget(address.section, address.role)), focusKey: choice,
        });
        row.classList.add("map-section-value");
        row.dataset.value = choice;
        if (isEveryOnly) row.dataset.everyOnly = "true";
        return row;
    }

    /** A template in words as the chords row offers it at a column: its chords there, its name and its numerals, "Bm–A–Em–Bm, rock's loop (I–♭VII–IV–I)"; its label where the view gives no chords. */
    function templateText(option, column) {
        const label = optionLabel("progression", option);
        const chords = offerAt(column, "progression", option)?.chords ?? null;
        const split = label.indexOf(", ");
        return chords === null || split < 0 ? capitalised(label) : `${chords}, ${label.slice(split + 2)} (${label.slice(0, split)})`;
    }

    /**
     *     Your own chords set at a section's head, in the appearances it reaches: one set of its degrees, in place of a
     *     progression set at its address, which they would play over, as one change.
     */
    function putOwnChords(address, degrees, progression) {
        const set = setOf({ section: address.section, choice: "section.chords", option: degrees.join(" "), value: null, role: address.role }, address.at);
        changeSets(address, withSet(withoutSets(getSets(), progression === undefined ? [] : [progression]), set), overriddenText(set));
    }

    /** A progression set at a section's head, the song's own or a template, in place of your own chords set at its address, as one change. */
    function putProgression(address, option, chords) {
        const set = setOf({ section: address.section, choice: "progression", option, value: null, role: address.role }, address.at);
        changeSets(address, withSet(withoutSets(getSets(), chords === undefined ? [] : [chords]), set), overriddenText(set));
    }

    /**
     *     Your own chords' field (interaction §4, Chords): numerals typed 1-7 or I-VII, prefilled with those the section plays,
     *     shown, as it is typed, as numerals with their chords as the server names them at the column, and Set, offered only
     *     for a count the server says fits, the counts that do said (the view's offers); a numeral that is none said, and set
     *     aside; a flat or a sharp typed that the mode does not make there said, as the mode makes it. Its preview and its
     *     counts describe the field; the preview, as it changes, said in the message line (daw §3, The second line).
     */
    function ownChordsField(address, column, given, progression) {
        const box = html("div", "map-chords-own");
        const field = document.createElement("input");
        field.type = "text";
        field.className = "map-chords-field";
        field.spellcheck = false;
        field.autocomplete = "off";
        field.setAttribute("aria-label", "Your chords, as numerals");
        field.dataset.focusKey = "section.chords";
        // the degrees' domain as the server serves it, a section's own chords'
        const degrees = degreesEntry();
        field.dataset.min = String(degrees.min);
        field.dataset.max = String(degrees.max);
        field.dataset.maxCount = String(degrees.maxCount);
        const names = degreeNames(column);
        field.value = (degreesOf(given) ?? []).map((x) => (names === null ? String(x) : names[x - 1].numeral)).join(" ");
        const button = html("button", "map-chords-set", "Set");
        button.type = "button";
        const shown = html("p", "map-note map-chords-shown");
        shown.id = "map-chords-shown";
        // the counts that fit, as the server counts them, the most first, its chords' own
        const counts = song.view.appearances[column]?.offers?.counts ?? [];
        const said = counts.length < 2 ? counts.join("") : `${counts.slice(0, -1).join(", ")} or ${counts.at(-1)}`;
        const fits = html("p", "map-note map-chords-counts", counts.length === 0 ? "" : `${counts[0]} chords here: give ${said}.`);
        fits.id = "map-chords-counts";
        fits.dataset.counts = counts.join(" ");
        field.setAttribute("aria-describedby", `${shown.id} ${fits.id}`);
        const mode = optionLabel("scale", song.view.appearances[column]?.values?.["section.mode"]?.used.option ?? "");
        const read = () => {
            const { degrees, accidentals, words, wrong } = readNumerals(field.value);
            const isFitting = degrees !== null && counts.includes(degrees.length);
            button.disabled = !isFitting;
            if (degrees === null) {
                shown.textContent = wrong === "" ? "Type the chords as numerals, 1-7 or I-VII." : `${wrong} is no numeral: type 1-7 or I-VII.`;
                return null;
            }
            // a flat or a sharp typed where the mode makes the degree otherwise
            const unlike = names === null ? [] : degrees.map((x, i) => ({ word: words[i], typed: accidentals[i], numeral: names[x - 1].numeral }))
                .filter((x) => x.typed !== "" && !x.numeral.startsWith(x.typed));
            shown.textContent = `${numeralsText(degrees.join(" "), column)}${isFitting ? "" : ` · ${degrees.length} ${degrees.length === 1 ? "chord does" : "chords do"} not fit here`}`
                + unlike.map((x) => ` · ${x.word}: ${mode} makes ${x.numeral} there`).join("");
            return isFitting ? degrees : null;
        };
        const put = () => {
            const degrees = read();
            if (degrees !== null) putOwnChords(address, degrees, progression);
        };
        // its keys its own, not the row's or the grid's, Enter setting them
        field.addEventListener("keydown", (event) => {
            event.stopPropagation();
            if (event.key !== "Enter") return;
            event.preventDefault();
            put();
        });
        // what is typed said in the message line once it rests a moment, and only where it says something new, rather than
        // by a live region of the row's own
        let saying = 0;
        let lastSaid = shown.textContent;
        field.addEventListener("input", () => {
            read();
            clearTimeout(saying);
            saying = setTimeout(() => {
                if (!field.isConnected || shown.textContent === lastSaid) return;
                lastSaid = shown.textContent;
                announce(lastSaid);
            }, NUMERALS_SAID_AFTER);
        });
        button.addEventListener("click", put);
        read();
        const line = html("div", "map-chords-line");
        line.append(field, button);
        box.append(line, shown, fits);
        return box;
    }

    /** The two values a section's chords are set by, as one at an address: your own chords, which beat a progression where both reach an appearance. */
    const CHORD_VALUES = ["section.chords", "progression"];

    /**
     *     A section's chords sets at an appearance, or at every one: { chords, progression }, each the appearance's own over
     *     every appearance's, as the song resolves each (setPlaying); at every appearance, those of every appearance.
     */
    const chordSetsAt = (section, at) => Object.fromEntries(CHORD_VALUES.map((x) => [x === "section.chords" ? "chords" : "progression", setPlaying(getSets(), section, x, null, at)]));

    /** The chords set at an address, its own, your own chords over a progression; undefined for none. */
    const ownChordsAt = (section, at) => CHORD_VALUES.map((x) => setAt(getSets(), section, x, null, at)).find((x) => x !== undefined);

    /**
     *     What the chords' row says of the other reach's sets (interaction §2, Rows), its two values as one: at This, of its
     *     own, "this verse only", and every appearance's it sets aside, or, where its own is a template, "your own chords in
     *     every verse beat this template"; at Every, each appearance that plays its own, or whose own template these chords
     *     beat; and a template beaten by own chords at the same reach.
     */
    function chordsPrecedence(address, said) {
        const word = sectionWord(address.role);
        const every = chordSetsAt(address.section, null);
        if (address.at !== null) {
            const own = ownChordsAt(address.section, address.at);
            if (own === undefined) return "";
            if (own.choice === "progression" && every.chords !== undefined) return `, this ${word} only · the chords you typed for every ${word} play instead of this template`;
            const aside = own.choice === "section.chords" ? every.chords ?? every.progression : every.progression;
            return `, this ${word} only${aside === undefined ? "" : ` · every ${word}: ${said(aside)}, set aside here`}`;
        }
        const beaten = every.chords !== undefined && every.progression !== undefined ? " · the chords you typed play instead of the template set here" : "";
        return beaten + sectionOf(address.section).columns.map((c) => {
            const own = ownChordsAt(address.section, appearanceOf(song.view.appearances[c]));
            if (own === undefined) return "";
            return own.choice === "progression" && every.chords !== undefined
                ? ` · these chords play instead of the template set for ${columnNames[c]}`
                : ` · ${columnNames[c]} is set separately: ${said(own)}`;
        }).join("");
    }

    /**
     *     A section's chords' row (interaction §4, Chords): a select of the song's own, the genre's progressions, then the others that fit here, grouped as "Not one of Rock's", each named by
     *     its chords from the section's home, off with why in short where it cannot play here, its whole reason its title, and
     *     Your own…, which opens a field of numerals (ownChordsField); its state, "I–vi–IV–V (C–Am–F–G), overridden", what the
     *     song chose in its popover, the song's chords named in the mode it drew, "vamped" or "planing" beside what plays where the section holds its
     *     chords, where it plays otherwise as the server words it, its box ticked by the sets at its address, which unticking
     *     removes, ticking overriding with the chords shown; this appearance's own template beaten by your own chords in every
     *     appearance said as its override, set aside. Its two values are
     *     one: either set at an address takes the other's place there, your own chords beat a template where both reach, and the
     *     row shows the set that plays and names the ones it beats or that beat it. At Every it reads the section's first
     *     appearance that is no variant.
     */
    function chordsRow(address) {
        const column = columnRead(address.section, address.at);
        const appearance = song.view.appearances[column];
        const values = { progression: appearance.values?.progression, chords: appearance.values?.["section.chords"] };
        if (values.progression === undefined || values.chords === undefined) return null;
        // what plays here, your own chords over a template, and the sets of this reach, which unticking its box takes out
        const playing = chordSetsAt(address.section, address.at);
        const set = playing.chords ?? playing.progression;
        const owns = CHORD_VALUES.map((x) => setAt(getSets(), address.section, x, null, address.at)).filter((x) => x !== undefined);
        const own = owns.find((x) => x === set);
        const drawn = values.progression.drawn.option;
        const select = document.createElement("select");
        select.className = "map-set-select";
        const progressionOption = (value, text, isOff = false, title = "") => {
            const element = new Option(text, value);
            element.disabled = isOff;
            if (title !== "") element.title = title;
            return element;
        };
        // a set and what the song drew in words, the drawn its chords in the mode it drew, and its template where it drew one
        const drawnText = `${numeralsText(values.chords.drawn.option, column, true)}${drawn === "drawn" ? "" : `, ${optionLabel("progression", drawn).split(", ").at(-1)}`}`;
        select.append(progressionOption("drawn", `The song's chords${drawn === "drawn" ? `: ${drawnText}` : ""}`));
        // the genre's templates, each off with why in short where it does not fit here, then, in a group, the others that fit, and one set or drawn
        const named = genreOptionsOf("progression") ?? [];
        const isOffered = (x) => named.includes(x) || x === drawn || x === playing.progression?.option || (offerAt(column, "progression", x)?.misfit === null);
        const templates = genreMarked("progression", sectionValueOf("progression").options, column).options.filter((x) => x !== "drawn" && isOffered(x));
        const others = document.createElement("optgroup");
        others.label = `Not one of ${genreOwn()}`;
        for (const option of templates) {
            const offer = offerAt(column, "progression", option);
            (named.includes(option) ? select : others).append(progressionOption(option, `${templateText(option, column)}${offer?.short == null ? "" : ` · ${offer.short}`}`,
                offer?.misfit != null && option !== set?.option, offer?.misfit ?? ""));
        }
        if (others.children.length > 0) select.append(others);
        select.append(progressionOption("own", "Your chords…"));
        select.value = set === undefined ? drawn : set.choice === "section.chords" ? "own" : set.option;
        const field = ownChordsField(address, column, playing.chords?.option ?? values.chords.used.option, owns.find((x) => x.choice === "progression"));
        field.hidden = select.value !== "own";
        select.addEventListener("change", () => {
            if (select.value === "own") {
                field.hidden = false;
                field.querySelector(".map-chords-field").focus();
                return;
            }
            putProgression(address, select.value, owns.find((x) => x.choice === "section.chords"));
        });
        const setSaid = (x) => (x.choice === "section.chords" ? numeralsText(x.option, column) : valueText("progression", x, null));
        const said = (x) => (x === values.progression.drawn ? drawnText : setSaid(x));
        const choice = set?.choice ?? "progression";
        const otherwise = () => playedOtherwise(address, choice, set, own, {
            said: setSaid,
            saidAt: (c, x) => (choice === "section.chords" ? numeralsText(x.option, c) : valueText("progression", x, null)),
            same: choice === "section.chords" ? (used, given) => playsAs(given.option, used.option) : isSameValue,
        });
        // numerals in their case, which says a chord minor or major
        const capital = (text) => (/^[♭♯]?[ivIV]/.test(text) ? text : capitalised(text));
        // its chords held on its home, whatever plays, beside what plays
        const held = { vamp: "vamped", planing: "planing" }[appearance.offers?.held] ?? null;
        // this appearance's own template set aside by your own chords in every appearance said as its override, which the
        // second line says is beaten, as a set beaten by another is said; else the set that plays
        const aside = held === null ? "" : ` · ${held}`;
        const { state, otherwise: why } = own === undefined && owns.length > 0
            ? { state: `${capital(setSaid(owns[0]))}${aside}, overridden${chordsPrecedence(address, setSaid)}`, otherwise: "" }
            : valueState({ address, choice, set, own, drawn: values.progression.drawn, said, otherwise, capital, precedence: chordsPrecedence(address, setSaid), aside });
        const notes = set === undefined ? [] : setOverridden(set.section, set.choice, appearanceOfEdit(set), "note").map(capitalised);
        // the selected template's whole reason, where it cannot play here; another's is its option's title
        const selected = offerAt(column, "progression", select.value)?.misfit ?? null;
        if (selected !== null) notes.push(`Not here: ${selected}`);
        if (set === undefined) notes.push(...variesOf({ ...address, column }, (x) => x.values?.["section.chords"]?.drawn.option, (x) => numeralsText(x, column, true)));
        // where its own reach has none, the box overrides with what it shows: the set every appearance's that plays here, or what the song drew
        const remove = owns.length === 0 ? null : () => removeSets(address, owns, owns.map(overrideTarget).join("; "));
        const tick = () => putSectionValue(address, set?.choice ?? "progression", set?.option ?? drawn, null);
        const row = setRow({
            label: sectionValueLabel("progression"), control: select, state, notes, otherwise: why, help: helpOf(sectionValueWords("progression")), tick, remove,
            chose: `the song chose ${drawnText}`, use: useOf(address, owns, sectionTarget(address.section, address.role)), focusKey: "progression",
        });
        row.classList.add("map-section-value", "map-chords");
        row.dataset.value = "progression";
        row.querySelector(".map-set-head").after(field);
        return row;
    }

    /** A section's Values at its head or its block (interaction §4), folded, remembering whether they are unfolded: a row for each value of its own. */
    function sectionValues(address) {
        const box = html("details", "map-section-values");
        box.open = isValuesOpen;
        box.addEventListener("toggle", () => (isValuesOpen = box.open));
        const own = getSets().filter((x) => x.section === address.section && isSectionValue(x.choice) && isSameAppearance(appearanceOfEdit(x), address.at)).length;
        const summary = html("summary", null, own === 0 ? "Values" : `Values (${own} overridden)`);
        summary.dataset.focusKey = "values";
        box.append(summary);
        if (getSectionOptions() === null) box.append(html("p", "map-note", "Values need the song's options, which could not be fetched."));
        else if (getChoices() === null) box.append(html("p", "map-note", "The options of bars, how the parts come in, the chords and their pace show by their names: their words need the genre choices, which could not be fetched."));
        // a row for each the server serves, in its order, a section's own chords on the progression's row
        box.append(...sectionValueEntries().filter((x) => x.kind !== "degrees").map((x) => (x.name === "progression" ? chordsRow(address) : sectionValueRow(address, x.name)))
            .filter((x) => x !== null));
        return box;
    }

    /** A set's badge, ● at a cell's or a head's top right, after its take's, named "overridden" as its place's name says it; boxed for one appearance's own. */
    function setBadge(isBoxed) {
        const mark = html("span", `map-set-badge${isBoxed ? " is-boxed" : ""}`, "●");
        mark.setAttribute("aria-hidden", "true");
        mark.title = "overridden";
        if (isBoxed) mark.dataset.boxed = "true";
        return mark;
    }

    // --- who plays at a cell ---------------------------------------------------------------------------------------------

    /** Who plays' value in words, as the server words it, every part's alike: "plays" for 1, "rests" for 0. */
    const playsWord = (value) => entryOf(PLAYS).words[0].ends[value === 1 ? 1 : 0];

    /**
     *     What the view gives a part's who plays in an appearance, { drawn, used }: what it plays with nothing set, and what
     *     it plays; undefined where the server offers none, a part without notes of its own, as the riff's twin or the
     *     soloist, or one the song leaves out.
     */
    const playsValueAt = (column, part) => song.view.appearances[column]?.values?.[`${PLAYS}.${part}`];

    /** Whether the view offers a part Values at a cell, of every appearance or of one (<paramref name="at" />): who plays, its instrument, or whether it solos. */
    const hasCellValues = (column, part, at) => playsValueAt(column, part) !== undefined || instrumentValueAt(column, part) !== undefined || hasSolosAt(column, part, at);

    /** Whether the view gives a part's rows of who solos (group "solos") a value at the column they read at a cell (columnRead, as deviceRow does). */
    function hasSolosAt(column, part, at) {
        const read = columnRead(song.view.appearances[column].section, at);
        return read !== undefined && servedRows("solos", part).some(({ device, option }) => song.view.appearances[read].values?.[deviceKey(device, option)] !== undefined);
    }

    /**
     *     The address a cell's Values set who plays and the instrument at: its section, its part, its column and its section's
     *     role, and its appearance at This; a cell that rests too. Null where the view offers its part neither there.
     */
    function playsAddress(at) {
        if (song === null || at?.kind !== "cell") return null;
        const { part } = rows[at.row];
        const appearance = song.view.appearances[at.column];
        const appearanceAt = isThis(at) ? appearanceOf(appearance) : null;
        if (!hasCellValues(at.column, part, appearanceAt)) return null;
        return { section: appearance.section, part, concern: null, column: at.column, role: appearance.role, at: appearanceAt };
    }

    /** Who plays set at a cell, in the appearances it reaches: one set, in place of any at its address, as one change. */
    function putPlays(address, value) {
        const set = setOf({ section: address.section, choice: PLAYS, option: address.part, value, role: address.role }, address.at);
        changeSets(address, withSet(getSets(), set), overriddenText(set));
    }

    /** A list in words: "2nd", "1st and 3rd", "1st, 2nd and 4th". */
    const listedWords = (words) => (words.length < 2 ? words.join("") : `${words.slice(0, -1).join(", ")} and ${words.at(-1)}`);

    /**
     *     Where the song's own draws rest a part in some of a section's appearances and play it in others, what a cell's row
     *     notes at Every: "Rests the 2nd time: the song leaves it out some times"; none at This, or where they agree.
     */
    function playsVaries(address) {
        if (address.at !== null) return [];
        // over the appearances the view offers it in, each by its place among the section's
        const drawn = sectionOf(address.section).columns.map((c, i) => ({ value: playsValueAt(c, address.part)?.drawn.value, place: i + 1 })).filter((x) => x.value !== undefined);
        if (drawn.every((x) => x.value === drawn[0].value)) return [];
        const rests = drawn.filter((x) => x.value === 0).map((x) => ordinal(x.place));
        return [`Rests the ${listedWords(rests)} ${rests.length === 1 ? "time" : "times"}: the song leaves it out some times`];
    }

    /**
     *     A cell's row of who plays, Plays here (interaction §4, Values at a cell): plays or rests, showing what the song drew there,
     *     what the song drew, and its state, "Rests, overridden", what the song chose in its popover, where it is set, its box ticked, which
     *     unticking removes, else nothing;
     *     where it plays otherwise and why, its notes, and where the song's own draws rest it some times. It reads the cell's
     *     own appearance.
     */
    function playsRow(address) {
        const option = address.part;
        const value = playsValueAt(address.column, option);
        const { own, playing: set } = setsOfRow(address, PLAYS, option);
        const select = document.createElement("select");
        select.className = "map-set-select";
        const key = valueKey(PLAYS, option);
        const said = (x) => valueText(key, x, null);
        for (const x of [1, 0]) select.append(new Option(capitalised(said({ option, value: x })), String(x)));
        select.value = String(set?.value ?? value.drawn.value);
        select.addEventListener("change", () => putPlays(address, Number(select.value)));
        const { state, otherwise } = valueState({
            address, choice: PLAYS, option, set, own, drawn: value.drawn, used: value.used, said,
            otherwise: () => playedOtherwise(address, PLAYS, set, own, { key, said }),
        });
        // what the song drew where the appearances differ, before it is overridden, which pins them all
        const notes = set === undefined ? playsVaries(address) : setOverridden(set.section, PLAYS, appearanceOfEdit(set), "note", option).map(capitalised);
        const remove = own === undefined ? null : () => removeSets(address, [own], overrideTarget(own));
        const words = wordsOf(entryOf(PLAYS), option);
        const row = setRow({
            label: words.label, control: select, state, notes, otherwise, help: helpOf(words), tick: () => putPlays(address, (set ?? value.drawn).value), remove,
            chose: `the song chose ${said(value.drawn)}`, use: useOf(address, own === undefined ? [] : [own], setTarget(address.section, option, address.role)), focusKey: `${PLAYS}.${option}`,
        });
        row.classList.add("map-plays");
        row.dataset.value = PLAYS;
        return row;
    }

    // --- a part's instrument at a cell ----------------------------------------------------------------------------------------

    /**
     *     What the view gives a part's instrument in an appearance, { drawn, used }, each by its option, the instrument's name:
     *     undefined where the server offers none, a part with no instrument of its own to set, as the drums, the riff's twin or
     *     the soloist, or one the song leaves out.
     */
    const instrumentValueAt = (column, part) => (instrumentChoice(part) === null ? undefined : song.view.appearances[column]?.values?.[instrumentChoice(part)]);

    /** A part's instrument's options as the server serves them (/api/songs/options): { options, own }, every General MIDI instrument and the role's own, those it lists first. */
    function instrumentOptions(part) {
        const served = entryOf(instrumentChoice(part));
        return { options: served.options, own: served.roleOptions };
    }

    /** A select of a part's instruments, its role's own by name first, then every other (instrumentOptions), after <paramref name="first" />'s. */
    function instrumentSelect(part, first = []) {
        const { options, own: listed } = instrumentOptions(part);
        const select = document.createElement("select");
        select.className = "map-set-select";
        const group = (label, list) => {
            const element = document.createElement("optgroup");
            element.label = label;
            element.append(...list.map((x) => new Option(instrumentLabel(x), x)));
            return element;
        };
        const others = options.filter((x) => !listed.includes(x));
        select.append(...first, ...(listed.length === 0 ? [group("Instruments", others)] : [group(`${PART_NAMES[part]} instruments`, listed), group("Other instruments", others)]));
        return select;
    }

    /**
     *     What an instrument's row says and does where a choice point of the list it reaches starts the appearance (daw §5),
     *     its setRow's fields: the point's instrument, the set it hides, and what the song left out of the list or plays it over;
     *     ticked where the list is the row's own, an untick removing the point, a tick copying every appearance's.
     */
    function startState(address, points, target, set) {
        const list = setAt(getPoints(), target.section, choiceOfLane(points), null, target.isCopied ? null : target.at);
        const text = `${instrumentLabel(startIn(target.points).value)}, by a point at its start`;
        const isEvery = address.at === null && sectionOf(address.section).times > 1;
        const whole = isEvery ? pointsNotApplied(list) : null;
        const left = isEvery ? (whole?.isWhole === true ? [whole.reason] : []) : toldAt(list, address.column).left.filter((x) => isToldOf(x, startIn(target.points))).map((x) => x.text);
        return {
            state: `${target.isCopied ? everyLine(address, text) : text}${set === undefined ? "" : ` · hides ${valueText(set.choice, set, null)}, set`}${left.length === 0 ? "" : ` · not applied: ${left.join("; ")}`}`,
            notes: [...(isEvery ? listNotes(list) : toldAt(list, address.column).notes).map((x) => x.text), ...alongNote(address)], tick: () => ownPoints(points, address, list), remove: target.isCopied ? null : () => putStart(points, target, null),
            unticked: target.isCopied ? removeAtEvery(address.column, address.role, address.section) : undefined,
        };
    }

    /** That choice points after its start change a part's instrument along the appearance a cell's row reads, where its lane, which shows them, is not selected; none for none. */
    function alongNote(address) {
        const lane = instrumentPoints(address.part);
        const count = selected.lane === lane.key ? 0 : targetAt(lane, address.column, appearanceOf(song.view.appearances[address.column])).points.filter((x) => !isAtStart(x)).length;
        return count === 0 ? [] : [`${capitalised(pointsCount(count))} ${count === 1 ? "changes" : "change"} it along ${columnNames[address.column]}, on its lane.`];
    }

    /** An instrument set at a cell, in the appearances it reaches: one set, in place of any at its address, as one change. */
    function putInstrument(address, option) {
        const set = setOf({ section: address.section, choice: instrumentChoice(address.part), option, value: null, role: address.role }, address.at);
        changeSets(address, withSet(getSets(), set), overriddenText(set));
    }

    /**
     *     A cell's row of the part's instrument (interaction §4, Values at a cell): the role's instruments by name first, then
     *     every other, showing what the song drew there, and its state, "Violin, overridden", what the song chose in its popover,
     *     where it is set, its box ticked, which unticking removes, else nothing, one outside the role's list "not in the list"; where a form holds
     *     the part to another, as the server words it. It reads the cell's own appearance; the row head keeps the part's own.
     *     Where a choice point starts the appearance, the row is the point's (startState), as it is what is heard.
     */
    function instrumentRow(address) {
        const choice = instrumentChoice(address.part);
        const value = instrumentValueAt(address.column, address.part);
        const { own, playing: set } = setsOfRow(address, choice);
        const { own: listed } = instrumentOptions(address.part);
        // the choice point the appearance starts on at the row's reach, which is heard and the set under it is not
        const points = instrumentPoints(address.part);
        const target = targetAt(points, address.column, address.at);
        const start = startIn(target.points);
        const select = instrumentSelect(address.part);
        select.value = start?.value ?? set?.option ?? value.drawn.option;
        select.addEventListener("change", () => (start === undefined ? putInstrument(address, select.value) : putStart(points, target, select.value)));
        const said = (x) => `${valueText(choice, x, null)}${listed.length === 0 || listed.includes(x.option) ? "" : " · not in the list"}`;
        const { state, otherwise } = valueState({ address, choice, set, own, drawn: value.drawn, used: value.own ?? value.used, said, otherwise: () => playedOtherwise(address, choice, set, own, { said }) });
        const setNotes = set === undefined ? [] : setOverridden(set.section, choice, appearanceOfEdit(set), "note").map(capitalised);
        const remove = own === undefined ? null : () => removeSets(address, [own], overrideTarget(own));
        const words = wordsOf(entryOf(choice), null);
        const row = setRow({
            label: words.label, control: select, help: helpOf(words), chose: `the song chose ${said(value.drawn)}`, focusKey: choice,
            ...(start === undefined ? {
                state, notes: [...setNotes, ...alongNote(address)], otherwise, tick: () => putInstrument(address, (set ?? value.drawn).option), remove,
                use: useOf(address, own === undefined ? [] : [own], setTarget(address.section, address.part, address.role)),
            } : startState(address, points, target, set)),
        });
        row.classList.add("map-instrument-value");
        row.dataset.value = choice;
        return row;
    }

    /** A cell's Values (interaction §4), folded as a section's are, remembering whether they are unfolded: who plays, Solos here beside it, the part's instrument, with its points where its lane is selected, its line's values and its Effects, each where the view offers it. */
    function cellValues(address) {
        const box = html("details", "map-cell-values");
        box.open = isValuesOpen;
        box.addEventListener("toggle", () => (isValuesOpen = box.open));
        const own = getSets().filter((x) => x.section === address.section && isCellValue(x.choice) && rowOfSet(x) === address.part && isSameAppearance(appearanceOfEdit(x), address.at)).length;
        // its instrument by the point its appearance starts on, where no set of it is counted
        const choice = getSectionOptions() === null ? null : instrumentChoice(address.part);
        const target = choice === null || setAt(getSets(), address.section, choice, null, address.at) !== undefined ? undefined : targetAt(instrumentPoints(address.part), address.column, address.at);
        const count = own + (target !== undefined && !target.isCopied && startIn(target.points) !== undefined ? 1 : 0);
        const summary = html("summary", null, count === 0 ? "Values" : `Values (${count} overridden)`);
        summary.dataset.focusKey = "values";
        box.append(summary);
        // none of its rows known where the server could not serve its entries, which word and bound them
        if (getSectionOptions() === null) {
            box.append(html("p", "map-note", "Values need the song's options, which could not be fetched."));
            return box;
        }
        if (playsValueAt(address.column, address.part) !== undefined) box.append(playsRow(address));
        box.append(...deviceRows(address, "solos"));
        if (instrumentValueAt(address.column, address.part) !== undefined) {
            box.append(instrumentRow(address));
            // and its choice points, where its lane is selected
            const at = selected.lane === instrumentChoice(address.part) ? selectedPoints() : null;
            if (at !== null) box.append(playingBlock(at.lane, at.column));
        }
        box.append(...lineValueRows(address));
        box.append(...effectRows(address));
        return box;
    }

    /** A part's line's values at its cell's Values (daw.md §5, step E4): its stepwiseness and its dynamics, each a slider as a device's setting is; none where the view gives none, as where the part rests throughout. */
    const lineValueRows = (address) => servedLineValues(address.part).map((entry) => deviceRow(address, entry, null)).filter((x) => x !== null);

    /** A part's Effects at its cell's Values (daw.md §5): each effect switched on or off, a filter's, an echo, a gate, under their heading; none where the view gives none. */
    function effectRows(address) {
        const rows = deviceRows(address, "partEffects");
        return rows.length === 0 ? [] : [html("h5", "map-set-group", "Effects"), ...rows];
    }

    // --- the parts this song leaves out ------------------------------------------------------------------------------------

    /** A part's plays this song gives of its own ("off" where it leaves it out), undefined where it gives none (song-values.js). */
    const ownPlays = (part) => partPlays(getValues(), part);

    /** A part's plays of this song's own in words: "left out of this song", "plays in this song". */
    const ownPlaysText = (plays) => (plays === "off" ? "left out of this song" : "plays in this song");

    /** A part's plays of this song's own as Changes lists it: "Pad: left out of this song, overridden". */
    const partChangeText = (part) => `${PART_NAMES[part]}: ${ownPlaysText(ownPlays(part))}, overridden`;

    /** A part this song leaves out of its own, its value parts (song-values.js), the Parts panel's plays given out for it alone, as one change. */
    const leaveOut = (part) => keepPlays(part, "off");

    /** A part's plays given as this song's own, "on" or "off", its value parts (song-values.js), as one change: "Pad: left out of this song, overridden." */
    function keepPlays(part, plays) {
        commit({ form: getForm(), takes: getTakes(), values: withPart(getValues(), part, plays) }, { message: `${PART_NAMES[part]}: ${ownPlaysText(plays)}, overridden.` });
    }

    /** A part's plays of this song's own taken out, the song choosing again whether it plays, which brings a part left out back, as one change. */
    function bringBack(part) {
        commit({ form: getForm(), takes: getTakes(), values: withPart(getValues(), part, undefined) }, { message: `${PART_NAMES[part]} in this song: override removed.` });
    }

    /** Use for new songs too for a part's plays: given in the Parts panel for every song in place of this song's own, as one change. */
    function partForNewSongs(part) {
        const value = ownPlays(part);
        commit({ form: getForm(), takes: getTakes(), values: withPart(getValues(), part, undefined), every: { key: PARTS_VALUE, part, value } }, {
            message: `${PART_NAMES[part]}: ${value === "off" ? "left out of every new song too" : "plays in every new song too"}.`,
        });
    }

    /** A part's Use for new songs too, on its row head's row and its line in Changes. */
    function partForNewButton(part) {
        const button = html("button", "map-use-new", "Use for new songs too");
        button.type = "button";
        button.title = `Give every new song the ${PART_NAMES[part].toLowerCase()} so, in Parts`;
        button.addEventListener("click", () => partForNewSongs(part));
        return button;
    }

    /** The row head selected, from its line in Changes. */
    function selectRow(part) {
        const row = rows.findIndex((x) => x.part === part);
        if (row < 0) return;
        showTab(false);
        focusGrid({ row: row + 1, column: 0 });
    }

    /**
     *     A part's row at its row head (interaction §4, Leave out of this song): Leave out of this song, which gives this song
     *     its plays out of its own, its box ticking which gives the song its plays as shown; and its state, "Left out of this
     *     song, overridden", what the song chose in its popover, with its box ticked, which unticking brings it back, and Use for new songs
     *     too where it is this song's own; else nothing, or your setting for every song.
     */
    function partRow(part) {
        const plays = ownPlays(part);
        const given = song.values.parts[part];
        const button = html("button", "map-leave-out", "Leave out of this song");
        button.type = "button";
        button.title = "Leave the part out of this song; other songs keep it";
        // its own name, not its row's label's
        button.setAttribute("aria-label", "Leave out of this song");
        // none where every part would then be out, which the server refuses, said why
        const refused = plays === undefined ? given.leavesNone : null;
        button.disabled = plays === "off" || refused !== null;
        if (refused !== null) button.title = `Cannot be left out: ${refused}`;
        button.addEventListener("click", () => leaveOut(part));
        // said as the corner says a value (songValueState), the song's plays, what it chose or your setting for every song gives
        const value = { text: (x) => (x ? "plays" : "left out of this song"), chose: given.chose, isEvery: given.isEvery };
        const shown = plays === undefined ? given.reported : plays === "on";
        const isOwn = plays !== undefined;
        const said = songValueState(value, shown, isOwn);
        const state = said === "" ? "" : capitalised(said);
        const help = html("div", "map-set-help");
        help.append(html("p", null, "Whether the part is in this song: left out, it plays nowhere in it, the song made again without it. Other songs keep it."));
        const element = setRow({
            label: "In this song", control: button, state, notes: refused === null ? [] : [`Cannot be left out: ${refused}.`], help,
            tick: () => keepPlays(part, shown ? "on" : "off"), remove: plays === undefined ? null : () => bringBack(part),
            chose: songValueChose(value, shown, isOwn), actions: plays === undefined ? [] : [partForNewButton(part)], focusKey: `part:${part}`,
        });
        element.classList.add("map-part-value");
        element.dataset.part = part;
        return element;
    }

    /**
     *     A take's badge, at a cell's or a head's top right: ⚄n filled for its own take, unfilled for one covering it, = for
     *     its original kept; boxed for one appearance's own.
     */
    function badge(state, isBoxed = false) {
        const element = html("span", `map-badge ${state.kind}${isBoxed ? " is-boxed" : ""}`, state.kind === "kept" ? "=" : `⚄${state.take}`);
        element.setAttribute("aria-hidden", "true");
        element.dataset.state = state.kind;
        if (isBoxed) element.dataset.boxed = "true";
        return element;
    }

    /**
     *     The takes' badges on the grid and the cells' and heads' names saying their states, as the page has the takes now:
     *     an appearance's own edit boxed, on its cell or its head alone, in place of the edit of every appearance it sets
     *     aside there, and said "this chorus only"; a part's across the song filled on its row head, unfilled on its cells
     *     where it plays and nothing nearer wins; a fill's, F⚄n, on the Drums cell at the bar it starts in.
     */
    function showBadges() {
        if (song === null) return;
        const takes = getTakes();
        for (const element of grid.querySelectorAll(".map-badge, .map-head-badges")) element.remove();
        const only = (role) => `, this ${sectionWord(role)} only`;
        for (const element of grid.querySelectorAll(".map-row-head > .map-set-badge")) element.remove();
        rowHeads.forEach((head, r) => {
            const { part } = rows[r];
            const own = hasDice(part) ? takeAt(takes, null, part) : undefined;
            // and its plays of this song's own, a part left out
            const plays = ownPlays(part);
            head.setAttribute("aria-label", `${head.dataset.label}${own === undefined ? "" : `, your take ${own.take} across the song`}${plays === undefined ? "" : `, ${ownPlaysText(plays)}, overridden`}`);
            if (own !== undefined) head.append(badge({ kind: "own", take: own.take }));
            if (plays !== undefined) head.append(setBadge(false));
        });
        heads.forEach((head, c) => {
            const appearance = song.view.appearances[c];
            const { section, role } = appearance;
            const at = appearanceOf(appearance);
            const here = takeAt(takes, section, null, null, at);
            const own = here ?? takeAt(takes, section, null);
            // its concerns' takes, the appearance's own boxed, else every appearance's where the appearance's take of everything does not play over it
            const concerns = CONCERNS.flatMap((concern) => {
                const ownHere = takeAt(takes, section, null, null, at, concern);
                const take = ownHere ?? (here === undefined ? takeAt(takes, section, null, null, null, concern) : undefined);
                return take === undefined ? [] : [{ concern, take: take.take, isHere: ownHere !== undefined }];
            });
            const concernsSaid = concerns.map((x) => `, ${CONCERN_NAMES[x.concern].toLowerCase()}: ${x.take === 0 ? "original kept" : `your take ${x.take}`}${x.isHere ? only(role) : ""}`).join("");
            // and a value of the section's own set, this appearance's boxed
            const isValueHere = getSets().some((x) => x.section === section && isHeadValue(x.choice) && isSameAppearance(appearanceOfEdit(x), at));
            const isValue = isValueHere || getSets().some((x) => x.section === section && isHeadValue(x.choice) && appearanceOfEdit(x) === null);
            const valueSaid = isValue ? `, overridden${isValueHere ? only(role) : ""}` : "";
            head.setAttribute("aria-label", `${head.dataset.label}${own === undefined ? "" : `, your take ${own.take}${here === undefined ? "" : only(role)}`}${concernsSaid}${valueSaid}`);
            if (own === undefined && concerns.length === 0 && !isValue) return;
            // the concerns' badges before the section's, each marked by its concern's letter, a shape and not a colour
            const marks = html("span", "map-head-badges");
            for (const x of concerns) {
                const mark = badge({ kind: x.take === 0 ? "kept" : "own", take: x.take }, x.isHere);
                mark.classList.add("map-concern-badge");
                mark.dataset.concern = x.concern;
                mark.textContent = `${CONCERN_MARKS[x.concern]}${mark.textContent}`;
                marks.append(mark);
            }
            if (own !== undefined) marks.append(badge({ kind: "own", take: own.take }, here !== undefined));
            if (isValue) marks.append(setBadge(isValueHere));
            head.append(marks);
        });
        for (const element of grid.querySelectorAll(".map-cell > .map-set-badge")) element.remove();
        rows.forEach(({ part }, r) => cells[r].forEach((cell, c) => {
            const appearance = song.view.appearances[c];
            const { section, role } = appearance;
            const at = appearanceOf(appearance);
            // its own take here, boxed; else what its section's take here covers it with; else as every appearance has it
            const isHere = hasDice(part) && takeAt(takes, section, part, null, at) !== undefined;
            const drawn = !hasDice(part) ? { kind: "song" }
                : isHere || takeAt(takes, section, null, null, at) !== undefined ? stateAt(takes, section, part, null, at)
                : stateAt(takes, section, part);
            // a part's across the song, on the cells it plays in alone
            const state = drawn.kind === "covered" && drawn.cover.isAcross && !appearance.plays.includes(part) ? { kind: "song" } : drawn;
            const said = state.kind === "own" ? `, your take ${state.take}` : state.kind === "covered" ? `, ${lowered(coveredLabel(state.cover, role, section))}` : state.kind === "kept" ? ", original kept" : "";
            // and the set badge after the take's, where the cell has a set of its own, boxed where it is this appearance's
            const isSetHere = hasSetAt(section, part, at);
            const isSet = isSetHere || hasSetAt(section, part);
            // and a bar pattern's take at its first bar of the cell's, where the part plays it there, this appearance's own boxed
            const ownPatterns = hasDice(part) ? lettersCovered(takes, section, part, at).filter((x) => appearance.letters?.[part]?.includes(x.letter)) : [];
            const patterns = [
                ...ownPatterns.map((x) => ({ take: x, isHere: true })),
                ...(hasDice(part) ? lettersCovered(takes, section, part).filter((x) => appearance.letters?.[part]?.includes(x.letter) && !ownPatterns.some((y) => y.letter === x.letter)) : [])
                    .map((x) => ({ take: x, isHere: false })),
            ];
            const patternsSaid = patterns.map(({ take: x, isHere: own }) => `, your take ${x.take} of bar pattern ${letterOf(x.letter)}${own ? only(role) : ""}`).join("");
            cell.setAttribute("aria-label", `${cell.dataset.label}${said}${isHere ? only(role) : ""}${isSet ? `, overridden${isSetHere ? only(role) : ""}` : ""}${patternsSaid}`);
            cell.classList.toggle("has-set", isSet);
            if (state.kind !== "song") cell.append(badge(state, isHere));
            if (isSet) cell.append(setBadge(isSetHere));
            for (const { take: x, isHere: own } of patterns) {
                const mark = badge({ kind: "own", take: x.take }, own);
                mark.classList.add("map-bar-badge");
                const { start } = barSpan(song.view, appearance, appearance.letters[part].indexOf(x.letter));
                mark.style.left = `${(100 * (start - appearance.start)) / (appearance.end - appearance.start)}%`;
                cell.append(mark);
            }
            // and the fills' takes the drums play from a bar of the cell, into the appearance after, where they play in it; beside
            // a pattern's badge at the same bar
            if (part !== "drum" || !appearance.plays.includes(part)) return;
            const fills = fillsIn(c);
            const patternBars = patterns.map(({ take: x }) => appearance.letters[part].indexOf(x.letter));
            for (const { into, index, take: x, isHere: own } of fills) {
                const mark = badge({ kind: "own", take: x.take }, own);
                mark.classList.add("map-bar-badge", "map-fill-badge");
                if (patternBars.includes(index)) mark.classList.add("is-beside");
                mark.textContent = `F${mark.textContent}`;
                const { start } = barSpan(song.view, appearance, index);
                mark.style.left = `${(100 * (start - appearance.start)) / (appearance.end - appearance.start)}%`;
                cell.append(mark);
                cell.setAttribute("aria-label", `${cell.getAttribute("aria-label")}, your take ${x.take} of the fill into ${columnNames[into]}${own ? " only" : ""}`);
            }
        }));
        markBars();
    }

    /**
     *     The fills the drums play from a column's bars, each by the column it leads into and the place in the column of the
     *     bar it starts in, with its take, that appearance's own (isHere) before every appearance's; those with no take left out.
     */
    function fillsIn(column) {
        const appearance = song.view.appearances[column];
        return song.view.appearances.flatMap((x, into) => {
            const bars = fillBars(into);
            const take = fillTakeInto(into);
            if (bars === null || take === undefined || columnOfBar(bars.start) !== column) return [];
            return [{ into, index: bars.start - appearance.firstBar, take, isHere: appearanceOfEdit(take) !== null }];
        });
    }

    /**
     *     The detail's bars whose pattern has a take of yours, a cell's, marked ⚄n, every bar of its letter, and said in their
     *     names; and on a Drums cell the bars a fill into the next appearance spans, the one it starts in marked "fill", its
     *     take F⚄n there.
     */
    function markBars() {
        if (song === null || selected?.kind !== "cell") return;
        const appearance = song.view.appearances[selected.column];
        const part = rows[selected.row].part;
        const letters = appearance.letters?.[part];
        const at = appearanceOf(appearance);
        const fills = part === "drum" && appearance.plays.includes(part) ? fillsIn(selected.column) : [];
        barBoxes().forEach((box, i) => {
            for (const element of box.querySelectorAll(".map-badge")) element.remove();
            const letter = letters?.[i];
            const here = letter === undefined || !hasDice(part) ? undefined : takeAt(getTakes(), appearance.section, part, letter, at);
            const own = here ?? (letter === undefined || !hasDice(part) ? undefined : takeAt(getTakes(), appearance.section, part, letter));
            box.classList.toggle("has-take", own !== undefined);
            const said = own === undefined ? "" : `, your take ${own.take}${here === undefined ? "" : `, this ${sectionWord(appearance.role)} only`}`;
            // a fill into the next appearance from this bar, with its take
            const into = part === "drum" && appearance.plays.includes(part) ? fillInto(appearance.firstBar + i) : -1;
            const isStart = into >= 0 && fillBars(into).start === appearance.firstBar + i;
            const fill = fills.find((x) => x.index === i);
            const fillSaid = into < 0 ? "" : `, the fill into ${columnNames[into]}${fill === undefined ? "" : `, your take ${fill.take.take}${fill.isHere ? " only" : ""}`}`;
            box.classList.toggle("has-fill", into >= 0);
            box.setAttribute("aria-label", `Bar ${i + 1}${letter === undefined ? "" : `, pattern ${letterOf(letter)}`}${said}${fillSaid}`);
            if (own !== undefined) box.append(badge({ kind: "own", take: own.take }, here !== undefined));
            // its mark drawn by the style, the bar's text its letter alone
            if (isStart) box.dataset.fill = "start";
            else delete box.dataset.fill;
            if (fill !== undefined) {
                const mark = badge({ kind: "own", take: fill.take.take }, fill.isHere);
                mark.classList.add("map-fill-badge");
                mark.textContent = `F${mark.textContent}`;
                box.append(mark);
            }
        });
    }

    /** A button of a take line, its keys in its title. */
    function takeButton(text, className, run, { label = null, keys = null, disabled = false, focusKey = null } = {}) {
        const element = html("button", className, text);
        element.type = "button";
        if (focusKey !== null) element.dataset.focusKey = focusKey;
        if (label !== null) element.setAttribute("aria-label", label);
        if (keys !== null) {
            element.setAttribute("aria-keyshortcuts", keys);
            element.title = `${label ?? text} (${keys})`;
        }
        element.disabled = disabled;
        element.addEventListener("click", run);
        return element;
    }

    /**
     *     What a take's line says of the other reach's take at its address (r5 §5, Rows), as the engine weighs the takes
     *     (coverOf): at This, of its own, "this chorus only", and the take it sets aside there, the one that would play
     *     without it; at Every, each appearance that plays its own, a part's or, over a part's take of every appearance, its
     *     section's.
     */
    function takePrecedence(address, state, letter = null) {
        const { section, part, role, at } = address;
        const concern = address.concern ?? null;
        const fill = address.fill ?? false;
        const word = sectionWord(role);
        const takes = getTakes();
        if (section === null) return acrossKept(takes, part);
        if (at !== null) {
            if (state.kind !== "own" && state.kind !== "kept") return "";
            const { cover } = state;
            const aside = cover === null ? ""
                : cover.isAcross ? `${acrossName(PART_NAMES[part]).toLowerCase()}: ${takeText(cover.take)}`
                : cover.part !== null || cover.concern !== null ? `every ${word}: ${takeText(cover.take)}`
                : `everything in ${cover.appearance === null ? `every ${word}` : `this ${word}`}: take ${cover.take}`;
            return `, this ${word} only${aside === "" ? "" : ` · ${aside}, set aside here`}`;
        }
        return sectionOf(section).columns.map((c) => {
            const appearance = appearanceOf(song.view.appearances[c]);
            const own = takeAt(takes, section, part, letter, appearance, concern, fill);
            if (own !== undefined) return ` · ${columnNames[c]} ${own.take === 0 ? "keeps its original" : `plays take ${own.take}`}`;
            // a part's or a concern's line, where the appearance's take of everything wins over the take of every appearance
            const ofSection = (part === null && concern === null) || letter !== null || fill ? undefined : takeAt(takes, section, null, null, appearance);
            return ofSection === undefined ? "" : ` · ${columnNames[c]} plays take ${ofSection.take} of its section`;
        }).join("");
    }

    /**
     *     Why an appearance's own take, moved to every appearance, would not sound the same there, as the engine weighs the
     *     takes (coverOf): a part's or a concern's under its section's take of the appearance, which wins over every
     *     appearance's; a section's over a part's or a concern's take of every appearance, which wins over its take of every
     *     appearance, where the part or the concern has none of its own at the appearance, which wins over both. Null where it
     *     would.
     */
    function useBlocked({ section, part, role, at, letter = null, concern = null, fill = false }) {
        if (letter !== null || fill) return null;
        const takes = getTakes();
        if (part !== null || concern !== null) return takeAt(takes, section, null, null, at) === undefined ? null : `${capitalised(appearanceName(section, at, role))}'s take of everything would play over it there`;
        const over = takes.filter((x) => x.section === section && (x.part !== null || concernOfTake(x) !== null) && letterOfTake(x) === null && !fillOfTake(x) && appearanceOfEdit(x) === null
            && takeAt(takes, section, x.part, null, at, concernOfTake(x)) === undefined);
        const named = (x) => (x.part === null ? CONCERN_NAMES[concernOfTake(x)] : PART_NAMES[x.part]).toLowerCase();
        return over.length === 0 ? null
            : `Your ${over.map(named).join(", ")} ${over.length === 1 ? "take" : "takes"} in every ${sectionWord(role)} would play over it there`;
    }

    /**
     *     Use in every chorus (r5 §5): an appearance's own take moved to every appearance of its section, in place of every
     *     appearance's at its address, its own taken out, as one change; the appearance plays the same take, as a take's
     *     number names one draw whichever appearance it is of, its notes at the onsets they had, though their pitches and
     *     velocities may move, as each appearance follows on from what those before it play, which now play the take too.
     */
    function useInEvery(address) {
        const { section, part, role, at } = address;
        const letter = address.letter ?? null;
        const concern = address.concern ?? null;
        const fill = address.fill ?? false;
        const own = takeAt(getTakes(), section, part, letter, at, concern, fill);
        if (own === undefined || useBlocked(address) !== null) return;
        const takes = withTake(withoutTake(getTakes(), section, part, letter, at, concern, fill), section, part, own.take, role, letter, own.bar ?? null, null, concern, fill);
        commit({ form: getForm(), takes }, {
            message: `${takeName(section, part, role, letter, null, concern, fill)}: ${takeText(own.take)}, from ${appearanceName(section, at, role)}.`,
            target: columnKeys[address.column] ?? null, section, part, at: null, fill,
        });
    }

    /** Use in every chorus at a take line, where it has its own take at This. */
    function useTakeButton(address, state, focusKey) {
        if (address.at === null || (state.kind !== "own" && state.kind !== "kept")) return null;
        const word = sectionWord(address.role);
        return useButton({
            run: () => useInEvery(address), label: `Use in every ${word}`, why: useBlocked(address),
            what: `Every ${word} plays ${state.take === 0 ? "its original" : `take ${state.take}`}, this one the same take here`,
        }, focusKey);
    }

    /**
     *     A take line's state in words, as the take line and a phone's part row say it: "Take 3", "From every chorus: take 2",
     *     "Original, kept: …", nothing where it has no take, and what the other reach's takes play (takePrecedence).
     */
    function takeStateText(address, state) {
        const { section, part, role, at: reach } = address;
        const the = `the ${ROLE_NAMES[role] ?? "section"}`;
        const text = state.kind === "own" ? `Take ${state.take}`
            : state.kind === "covered" ? coveredLabel(state.cover, role, section)
            : state.kind === "kept" ? (state.covering === null ? "Original, kept: plays as the song made it"
                : state.cover.isAcross ? `Original, kept: plays as the song made it here, ${lowered(acrossName(PART_NAMES[part]))} plays take ${state.cover.take}`
                : chordsKept(section, reach) ? `Original, kept: this part as first made, over what ${the} shares (its feel and energy) · chords kept; the new style may still change them`
                : `Original, kept: this part as first made, over what ${the} shares (its chords, feel and energy)`)
            : "";
        // nothing where it has no take but what the other reach's play
        return stateText(`${text}${takePrecedence(address, state)}`);
    }

    /**
     *     The take line of a selection (interaction §4, item 3): its state in words, nothing where it has no take, ‹ the take ›
     *     through those heard, ⚄ Another take of the selection, Remove where it has its own, Keep the original where its
     *     section's take covers it; at a row head, a part's across the song, the sections whose own take wins said, and why
     *     the song did not play it.
     */
    function takeLine(address, isFromLane) {
        const { section, part, role, at: reach } = address;
        const takes = getTakes();
        const state = stateAt(takes, section, part, null, reach);
        const box = html("div", "map-take");
        box.setAttribute("role", "group");
        box.setAttribute("aria-label", `Takes of ${lowered(takeName(section, part, role, null, reach))}`);
        const said = html("p", "map-take-state", takeStateText(address, state));
        said.hidden = said.textContent === "";
        box.append(said);

        const { list, at } = heardAt(takes, getHeard(), section, part, null, reach);
        const labelOf = (entry) => (entry.kind === "covered" ? coveredLabel(state.cover, role, section) : entry.kind === "original" ? "Original" : `Take ${entry.take}`);
        const button = takeButton;
        const controls = html("div", "map-take-controls");
        controls.append(
            button("‹", "map-take-previous", () => stepTake(address, -1), { label: "Previous take", keys: "[", disabled: at <= 0 }),
            html("span", "map-take-current", labelOf(list[at])),
            button("›", "map-take-next", () => stepTake(address, 1), { label: "Next take", keys: "]", disabled: at >= list.length - 1 }),
        );
        controls.append(button("⚄ Another take", "map-take-roll", () => roll(address), { keys: "R" }));
        if (state.kind === "own" || state.kind === "kept") controls.append(button(`Remove · ${isFromLane ? "Delete in the grid" : "Delete"}`, "map-take-remove", () => removeAt(address), { keys: "Delete" }));
        if (state.kind === "covered" && part !== null) controls.append(button("Keep the original", "map-take-keep", () => keepOriginal(address), { keys: "K" }));
        if (offersKeepChords(address)) controls.append(button("Keep the chords too", "map-take-keep-chords", () => keepChords(address), { keys: "Shift+K" }));
        const use = useTakeButton(address, state, "take");
        if (use !== null) controls.append(use);
        box.append(controls);
        // a part that plays in some of its section's appearances alone
        if (part !== null && section !== null) {
            for (const note of variesOf(address, (x) => x.plays.includes(part), (x) => (x ? `the ${PART_NAMES[part].toLowerCase()}` : "without it"))) box.append(html("p", "map-note", note));
        }
        // the bar patterns' takes another take of it would take with it
        const covered = lettersCovered(takes, section, part, reach);
        if (covered.length === 1) box.append(html("p", "map-note", `Another take replaces your take of ${part === null ? `bar ${covered[0].bar + 1}'s ${PART_NAMES[covered[0].part].toLowerCase()} pattern` : `bar ${covered[0].bar + 1}'s pattern`}`));
        else if (covered.length > 1) box.append(html("p", "map-note", `Another take replaces your takes of ${covered.length} bar patterns`));
        // a part's across the song the song did not play, with why
        const reason = section === null && state.kind === "own" ? takeNotApplied(takeAt(takes, null, part)) : null;
        if (reason !== null) box.append(html("p", "map-note", `Not applied: ${reason}`));
        return box;
    }

    /**
     *     The take line of the fill a bar selected of a Drums cell starts (P4): "The fill into the chorus: take 2", ‹ the take
     *     › through those heard, ⚄ Another fill, Remove, Use in every chorus at This, no key of its own, R staying the bar's
     *     pattern's; and that it is a fill of the drums as they play there, nested in their take, which plays another fill of
     *     the same number, never taken out by it.
     */
    function fillLine(address) {
        const { section, part, role, at: reach } = address;
        const takes = getTakes();
        const state = stateAt(takes, section, part, null, reach, null, true);
        const name = takeName(section, part, role, null, reach, null, true);
        const key = "fill";
        const box = html("div", "map-take map-fill-take");
        box.setAttribute("role", "group");
        box.setAttribute("aria-label", `Takes of ${lowered(name)}`);
        // its own switch, of the section it leads into, where that plays more than once
        const { columns } = sectionOf(section);
        if (columns.length > 1) {
            const group = html("div", "map-reach map-fill-reach");
            group.setAttribute("role", "group");
            group.setAttribute("aria-label", "What the fill's take reaches");
            const word = sectionWord(role);
            const option = (text, isThisOne) => {
                const button = html("button", "map-fill-reach-option", text);
                button.type = "button";
                button.setAttribute("aria-pressed", String((reach !== null) === isThisOne));
                button.dataset.focusKey = `fill-reach:${isThisOne ? "this" : "every"}`;
                button.dataset.reach = isThisOne ? "this" : "every";
                button.addEventListener("click", () => {
                    if (isThisOne) atThis.add(fillSwitchKey(address.column));
                    else atThis.delete(fillSwitchKey(address.column));
                    showSelected();
                });
                return button;
            };
            group.append(option(`Every ${word}`, false), option(`This ${word} (${ordinal(columns.indexOf(address.column) + 1)} of ${columns.length})`, true));
            box.append(group);
        }
        // its name alone where it has no take
        const text = state.kind === "own" ? `: ${takeText(state.take)}` : state.kind === "covered" ? `: ${lowered(coveredLabel(state.cover, role, section))}` : "";
        box.append(html("p", "map-take-state", `${name}${text}${takePrecedence(address, state)}`));
        const { list, at } = heardAt(takes, getHeard(), section, part, null, reach, null, true);
        const labelOf = (entry) => (entry.kind === "covered" ? coveredLabel(state.cover, role, section) : entry.kind === "original" ? "Original" : `Take ${entry.take}`);
        const controls = html("div", "map-take-controls");
        controls.append(
            takeButton("‹", "map-take-previous", () => stepTake(address, -1), { label: "Previous take", disabled: at <= 0, focusKey: `previous:${key}` }),
            html("span", "map-take-current", labelOf(list[at])),
            takeButton("›", "map-take-next", () => stepTake(address, 1), { label: "Next take", disabled: at >= list.length - 1, focusKey: `next:${key}` }),
            takeButton("⚄ Another fill", "map-take-roll", () => roll(address), { focusKey: `roll:${key}` }),
        );
        if (state.kind === "own") controls.append(takeButton("Remove", "map-take-remove", () => removeAt(address), { label: `Remove ${lowered(name)}`, focusKey: `remove:${key}` }));
        const use = useTakeButton(address, state, key);
        if (use !== null) controls.append(use);
        box.append(controls);
        // the drums it is a fill of, as they play in the appearance it leads into
        const drums = stateAt(takes, section, part, null, reach ?? appearanceOf(song.view.appearances[address.column]));
        const drumsSaid = drums.kind === "own" ? `, their take ${drums.take}` : drums.kind === "covered" ? `, ${lowered(coveredLabel(drums.cover, role, section))}` : "";
        box.append(html("p", "map-note", `A fill of these drums${drumsSaid}: a take of the drums plays another fill here${state.kind === "own" ? ", your take of the fill staying" : ""}`));
        if (song.view.appearances[address.column].fill == null) box.append(html("p", "map-note", "No fill plays into it now"));
        const reason = state.kind === "own" ? takeNotApplied(takeAt(takes, section, part, null, reach, null, true)) : null;
        if (reason !== null) box.append(html("p", "map-note", `Not applied: ${reason}`));
        return box;
    }

    /**
     *     A concern's take line, at a selection in its section where it has a take of its own there, or at This one of every
     *     appearance's (interaction §4, Chord changes and Who plays): "Chord changes in every chorus: take 2", ‹ the take ›
     *     through those heard, ⚄ Another take, Remove, and Use in every chorus at This; null where it has none.
     */
    function concernLine(address) {
        const { section, role, at: reach, concern } = address;
        const takes = getTakes();
        const state = stateAt(takes, section, null, null, reach, concern);
        if (state.kind === "song" || (state.kind === "covered" && state.cover.concern === null)) return null;
        const key = `concern:${concern}`;
        const name = takeName(section, null, role, null, reach, concern);
        const box = html("div", "map-take map-concern-take");
        box.dataset.concern = concern;
        box.setAttribute("role", "group");
        box.setAttribute("aria-label", `Takes of ${lowered(name)}`);
        const text = state.kind === "own" ? takeText(state.take)
            : state.kind === "covered" ? lowered(coveredLabel(state.cover, role, section))
            : concern === "chords" ? "original kept; the new style may still change them" : "original kept";
        box.append(html("p", "map-take-state", `${name}: ${text}${takePrecedence(address, state)}`));
        const { list, at } = heardAt(takes, getHeard(), section, null, null, reach, concern);
        const labelOf = (entry) => (entry.kind === "covered" ? coveredLabel(state.cover, role, section) : entry.kind === "original" ? "Original" : `Take ${entry.take}`);
        const controls = html("div", "map-take-controls");
        controls.append(
            takeButton("‹", "map-take-previous", () => stepTake(address, -1), { label: "Previous take", disabled: at <= 0, focusKey: `previous:${key}` }),
            html("span", "map-take-current", labelOf(list[at])),
            takeButton("›", "map-take-next", () => stepTake(address, 1), { label: "Next take", disabled: at >= list.length - 1, focusKey: `next:${key}` }),
            takeButton("⚄ Another take", "map-take-roll", () => roll(address), { focusKey: `roll:${key}` }),
        );
        if (state.kind === "own" || state.kind === "kept") controls.append(takeButton("Remove", "map-take-remove", () => removeAt(address), { label: `Remove ${lowered(name)}`, focusKey: `remove:${key}` }));
        const use = useTakeButton(address, state, key);
        if (use !== null) controls.append(use);
        box.append(controls);
        const reason = state.kind === "covered" ? null : takeNotApplied(takeAt(takes, section, null, null, reach, concern));
        if (reason !== null) box.append(html("p", "map-note", `Not applied: ${reason}`));
        return box;
    }

    /**
     *     The take line of the bar selected's pattern (interaction §4, item 4): its letter and the bars of the appearance that
     *     play it, every bar of a letter taken together, as a band plays a pattern; ‹ the take ›, ⚄ Another take, Original
     *     and Remove, which take it out; and its notes.
     */
    function letterLine(address) {
        const { section, part, letter, bar: at, column, role, at: reach } = address;
        const takes = getTakes();
        const state = stateAt(takes, section, part, letter, reach);
        const name = letterOf(letter);
        // each box's controls kept by its letter, as a render puts focus back where it was
        const key = `letter:${name}`;
        const bars = song.view.appearances[column].letters[part].flatMap((x, i) => (x === letter ? [i + 1] : []));
        const playing = bars.length === 1 ? `bar ${bars[0]} plays it` : `bars ${bars.slice(0, -1).join(", ")} and ${bars.at(-1)} play it`;
        const heading = part === "drum" ? `Drums' bar pattern ${name} (every drum)` : `Bar ${at + 1}'s pattern (${name})`;
        const box = html("div", "map-take map-letter-take");
        box.setAttribute("role", "group");
        box.setAttribute("aria-label", `Takes of ${heading}`);
        // nothing where it has no take but what the other reach's play
        const stateLine = html("p", "map-take-state", stateText(`${state.kind === "own" ? `Take ${state.take}` : state.kind === "covered" ? coveredLabel(state.cover, role, section) : ""}${takePrecedence(address, state, letter)}`));
        stateLine.hidden = stateLine.textContent === "";
        box.append(html("h4", "map-letter-name", `${heading} — ${playing}`), stateLine);
        const { list, at: now } = heardAt(takes, getHeard(), section, part, letter, reach);
        const labelOf = (entry) => (entry.kind === "covered" ? coveredLabel(state.cover, role, section) : entry.kind === "original" ? "Original" : `Take ${entry.take}`);
        const controls = html("div", "map-take-controls");
        controls.append(
            takeButton("‹", "map-take-previous", () => stepTake(address, -1), { label: "Previous take", keys: "[", disabled: now <= 0, focusKey: `previous:${key}` }),
            html("span", "map-take-current", labelOf(list[now])),
            takeButton("›", "map-take-next", () => stepTake(address, 1), { label: "Next take", keys: "]", disabled: now >= list.length - 1, focusKey: `next:${key}` }),
            takeButton("⚄ Another take", "map-take-roll", () => roll(address), { keys: "R", focusKey: `roll:${key}` }),
        );
        // Original where taking it out plays the song's own, not the take of every appearance the pattern has
        if (state.kind === "own" && state.covering === null) {
            controls.append(takeButton("Original", "map-take-original", () => changeTake(address, withoutTake(getTakes(), section, part, letter, reach), "original"), { focusKey: `original:${key}` }));
        }
        if (state.kind === "own") controls.append(takeButton("Remove · Delete", "map-take-remove", () => removeAt(address), { keys: "Delete", focusKey: `remove:${key}` }));
        const use = useTakeButton(address, state, key);
        if (use !== null) controls.append(use);
        box.append(controls);
        if (part === "drum") box.append(html("p", "map-note", "Keeps where the drums sit out and their strokes."));
        const reason = state.kind === "own" ? takeNotApplied(takeAt(takes, section, part, letter, reach)) : null;
        if (reason !== null) box.append(html("p", "map-note", `Not applied: ${reason}`));
        if (sectionOf(section).times > 1 && reach === null) box.append(html("p", "map-note", `Every ${sectionWord(role)} plays it.`));
        return box;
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

    /**
     *     A set a link held that the page or the server could not use, as Changes names it: by its served label at its option,
     *     "energy in the bridge", "chugs in the verse", "a set value" where it reads no further.
     */
    const unusedSetText = (set) => {
        const entry = typeof set?.choice === "string" ? entryOf(set.choice) : undefined;
        const isByOption = entry !== undefined && isKeyedByOption(entry);
        const label = entry === undefined || (isByOption && !entry.options.includes(set.option)) ? undefined : wordsOf(entry, set.option).label;
        return label !== undefined && Number.isInteger(set.section) && typeof set.role === "string"
            && (set.appearance === undefined || (Number.isInteger(set.appearance?.ordinal) && Number.isInteger(set.appearance.copy)))
            ? `${lowered(label)} in ${sectionOf(set.section).columns.length > 0 ? setWhere(set.section, set.role, appearanceOfEdit(set)) : `the ${sectionWord(set.role)}`}`
            : "a set value";
    };

    /**
     *     A take a link held that this version cannot play in words, as far as it reads: "a take of the bass", "a take of
     *     \"kazoo\"", "a take".
     */
    const unusedTakeText = (take) => (typeof take?.part === "string" ? `a take of ${PART_NAMES[take.part] === undefined ? `"${take.part}"` : `the ${PART_NAMES[take.part].toLowerCase()}`}` : "a take");

    /** What an order a link held that could not be used lists, under From the link, not used: each change, the intro and the last repeat where off. */
    function unusedLinesOf(unused) {
        if (unused === null) return [];
        const lines = unused.changes.map((x, index) => ({ index, text: lineOf(unused.base, x) }));
        if (unused.intro === false) lines.push({ what: "intro", text: "no intro" });
        if (unused.lastRepeat === false) lines.push({ what: "lastRepeat", text: `the last ${lastRole(unused)} plays once` });
        return lines;
    }

    // the lane: the arrows along it, ghosts among the blocks; Shift and an arrow, N and Delete the order's actions; Enter
    // a ghost's Put back or a block's ⋯; the take keys only said to be the grid's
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
            if (event.code === "KeyK") {
                event.preventDefault();
                tell(phone.matches ? "Takes are on each part's row: press ↓" : "Takes are on the grid: press ↓");
                return;
            }
            if (event.key !== "ArrowLeft" && event.key !== "ArrowRight") return;
            event.preventDefault();
            if (!item.isGhost) moveBy(item.id, event.key === "ArrowLeft" ? -1 : 1);
            return;
        }
        if (event.key in moves) {
            focusLane(Math.min(Math.max(moves[event.key], 0), last));
        } else if (event.key === "ArrowDown") {
            // on a phone, into the list's rows, the grid hidden
            if (phone.matches) phoneList.querySelector("button:not(:disabled)")?.focus();
            else if (!item.isGhost) focusGrid({ row: 0, column: item.column + 1 });
        } else if (event.key === "Delete" || event.key === "Backspace") {
            if (!item.isGhost) dropIt(item.id);
        } else if (event.code === "KeyN") {
            if (!item.isGhost) addAnotherOf(item.id);
        } else if (event.key === "Enter") {
            // a ghost's Put back; a block's ⋯, its order's actions and its concerns' takes
            if (item.isGhost) putBackIt(item.id);
            else openMenu(item.element, item);
        } else if (phone.matches && event.code === "KeyA") {
            // on a phone, the header's switch, the list's rows' reach
            setSwitch(!isThis(selected));
        } else if (["KeyR", "KeyK", "KeyA"].includes(event.code) || event.key === "[" || event.key === "]") {
            tell(phone.matches ? "Takes are on each part's row: press ↓" : "Takes are on the grid: press ↓");
        } else {
            return;
        }
        event.preventDefault();
    });

    // a block's or a ghost's ⋯ by a right click, the ContextMenu key or Shift+F10, as its ⋯ opens it, the block selected
    blocksBox.addEventListener("contextmenu", (event) => {
        const item = laneItems.find((x) => x.element.contains(event.target));
        if (song === null || item === undefined) return;
        event.preventDefault();
        if (selectLaneItem(item.element)) openMenu(item.element, item);
    });

    grid.addEventListener("keydown", (event) => {
        if (song === null || inLanes(event.target) || event.target.closest(".map-lanes-tools") !== null) return;
        if (playingKey(event)) {
            event.preventDefault();
            return;
        }
        if (takeKey(event)) return;
        // A the switch, every appearance or this one, by where the key is
        if (event.code === "KeyA" && !event.altKey && !event.shiftKey && !event.ctrlKey && !event.metaKey) {
            event.preventDefault();
            setSwitch(!isThis(selected));
            return;
        }
        if (foldingKey(event, ownerOf(gridAt.row))) return;
        // C a section's chords to choose from, as a click on one of them opens them
        if (event.code === "KeyC" && gridAt.row === 0 && gridAt.column > 0 && !event.altKey && !event.shiftKey && !event.ctrlKey && !event.metaKey) {
            event.preventDefault();
            const column = gridAt.column - 1;
            revealChords(column);
            openValues({ key: "progression", column });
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
        else if (event.key === "ArrowDown" && column > 0 && lanesOf(ownerOf(row)).length > 0) {
            // down from a column head or a cell is its row's first lane, at the same appearance, the song's tail at the ending;
            // from a row's head, the next row's
            event.preventDefault();
            focusValue({ key: lanesOf(ownerOf(row))[0].key, column: Math.min(column - 1, endingColumn()) });
            return;
        } else if (event.key === "ArrowDown") next = { row: Math.min(row + 1, lastRow), column };
        else if (event.key === "Home") next = { row, column: 0 };
        else if (event.key === "End") next = { row, column: lastColumn };
        else if (event.key === "ArrowUp") {
            // up from a cell is the last lane of the row above it, where it shows one; from a column head the lane, at its
            // section; from the corner, nowhere
            const above = row > 0 && column > 0 ? lanesOf(ownerOf(row - 1)) : [];
            if (above.length > 0) {
                event.preventDefault();
                focusValue({ key: above.at(-1).key, column: Math.min(column - 1, endingColumn()) });
                return;
            }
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

    /**
     *     The take keys of the grid and the bar strip, at the pattern of the bar selected where one is, else at the
     *     selection: [ and ] by the character, AltGr's among them, or by where they are where that key gives a letter; R and
     *     K by where they are, whatever the keyboard's layout, Shift+K Keep the chords too at the selection; Delete and
     *     Backspace Remove (the lane's Delete drops). Whether it was one.
     */
    function takeKey(event) {
        const isLetter = /^\p{L}$/u.test(event.key);
        const bracket = event.key === "[" || (isLetter && event.code === "BracketLeft") ? -1 : event.key === "]" || (isLetter && event.code === "BracketRight") ? 1 : 0;
        const isPlain = !event.ctrlKey && !event.metaKey && !event.altKey && !event.shiftKey;
        const isRemove = isPlain && (event.key === "Delete" || event.key === "Backspace");
        if (event.shiftKey && !event.ctrlKey && !event.metaKey && !event.altKey && event.code === "KeyK") {
            event.preventDefault();
            keepChords(addressOf(selected));
            return true;
        }
        if (bracket === 0 && !isRemove && !(isPlain && (event.code === "KeyR" || event.code === "KeyK"))) return false;
        event.preventDefault();
        const address = keyAddress();
        // Delete at a cell its part rests in, its who plays set among what it removes
        if (isRemove) removeAt(address ?? playsAddress(selected));
        else if (address === null) tell("Select a section, or a part in a section, to take another");
        else if (bracket !== 0) stepTake(address, bracket);
        else if (event.code === "KeyR") roll(address);
        else keepOriginal(address);
        return true;
    }

    // the bar strip: the arrows along it, each bar focused selected, the take keys at its pattern, Escape back to the grid's
    // place it came from, the bar let go of
    const barBoxes = () => [...barStrip.children];

    function focusBar(index) {
        const boxes = barBoxes();
        boxes[barAt].tabIndex = -1;
        barAt = index;
        boxes[index].tabIndex = 0;
        boxes[index].focus();
        selectBar(index);
    }

    /** Selects a bar of the detail, none for null, its pattern's take line shown under the cell's bar pattern. */
    function selectBar(index) {
        bar = index;
        barBoxes().forEach((x, i) => {
            x.classList.toggle("is-selected", i === index);
            x.setAttribute("aria-selected", String(i === index));
        });
        // its place along the lanes in view
        if (index !== null) {
            const { start, end } = barSpan(song.view, song.view.appearances[selectedAppearance()], index);
            revealSpan(start, end);
        }
        showSelected();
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
        if (takeKey(event)) return;
        if (event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
        const last = boxes.length - 1;
        const moves = { ArrowLeft: barAt - 1, ArrowRight: barAt + 1, Home: 0, End: last };
        if (event.key in moves) {
            focusBar(Math.min(Math.max(moves[event.key], 0), last));
        } else if (event.key === "Escape") {
            // back to what the bars are of: its block on the lane, or its place in the grid, the take keys its again
            selectBar(null);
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

    /**
     *     The song bar's chips, a compact read-out of the corner's rows: each its value, marked ● where one of its values is
     *     this song's own; a click selects the corner and focuses its row.
     */
    function showSongBar(chips) {
        const values = getValues();
        songBar.replaceChildren(...chips.map(({ name, value, title, keys }) => {
            const chip = html("span", "map-chip");
            chip.setAttribute("role", "listitem");
            const button = html("button", "map-chip-button");
            button.type = "button";
            button.dataset.value = keys[0];
            const isOwn = keys.some((x) => x in values);
            button.title = `${title === undefined ? "" : `${title}. `}${isOwn ? "Overridden. " : ""}Select the song to change it`;
            button.append(html("span", "map-chip-name", name), " ");
            if (isOwn) {
                const mark = html("span", "map-chip-own", "●");
                mark.setAttribute("aria-hidden", "true");
                button.append(mark, html("span", "visually-hidden", "overridden:"), " ");
            }
            button.append(html("span", "map-chip-value", value));
            button.addEventListener("click", () => selectValue(keys[0]));
            chip.append(button);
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
            block.addEventListener("click", (event) => {
                if (selectLaneItem(block)) placeAt(x.start, event);
            });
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
        const ending = { kind: view.ending.kind, ...endingSpan(view, tail) };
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
            bracket.dataset.start = String(span.start);
            bracket.title = `${name}, ${minutesAndSeconds(span.start)} to ${minutesAndSeconds(span.end)}`;
            place(bracket, span.start, span.end, view.seconds);
            // a click selects the block nearest it and puts the cursor at the bracket's own start
            bracket.addEventListener("click", (event) => {
                if (selectLaneItem(laneItems[nearest].element)) placeAt(span.start, event);
            });
            bracket.addEventListener("dblclick", () => playFrom(span.start));
            return bracket;
        }));
    }

    /** Selects a lane's item clicked, its block or its ghost, which becomes the lane's tab stop; whether it did, which the click that ends a drag does not. */
    function selectLaneItem(element) {
        if (justDragged) return false;
        const index = laneItems.findIndex((x) => x.element === element);
        if (index < 0) return false;
        laneAt = index;
        rove(laneItems.map((x) => x.element), index);
        select(laneSelection(laneItems[index]));
        return true;
    }

    // --- the ⋯ of a block or a ghost, and dragging a block ------------------------------------------------------------------

    let menu = null;
    // the place whose values the press under way closed, which its click does not open again
    let pressedShut = null;
    document.addEventListener("pointerdown", () => (pressedShut = null), true);

    function closeMenu() {
        if (menu?.isLanes === true) menu.owner.setAttribute("aria-expanded", "false");
        menu?.remove();
        menu = null;
        document.removeEventListener("pointerdown", outside, true);
        document.removeEventListener("scroll", placeMenu, true);
        window.removeEventListener("resize", placeMenu);
    }

    /**
     *     The open menu by what opened it, a block's ⋯, held to the window rather than to the lanes or the
     *     inspector, whose scrollers would clip it: under it, or above it where the window has no room below, and within the
     *     window under the view's bar, which is over the menus, as a page or the lanes scroll.
     */
    function placeMenu() {
        if (menu === null) return;
        const box = menu.owner.getBoundingClientRect();
        const [width, height] = [menu.offsetWidth, menu.offsetHeight];
        const least = Math.max(header.getBoundingClientRect().bottom, 0);
        const top = box.bottom + height <= window.innerHeight || box.top - height < least ? box.bottom : box.top - height;
        // a lane's by where it was pressed, or where its segment comes into sight
        const left = menu.values === undefined ? box.left : menu.values.x ?? Math.max((menu.values.key === "progression" ? heads[menu.values.column].getBoundingClientRect() : box).left, scroller.getBoundingClientRect().left + corner.offsetWidth);
        menu.style.left = `${Math.max(Math.min(left, document.documentElement.clientWidth - width), 0)}px`;
        menu.style.top = `${Math.max(Math.min(top, window.innerHeight - height), least)}px`;
    }

    function outside(event) {
        pressedShut = menu !== null && !menu.contains(event.target) ? menu.values ?? null : null;
        // a press on what opened a list of lanes left to its click, which closes it
        if (menu !== null && !menu.contains(event.target) && !(menu.isLanes === true && menu.owner.contains(event.target))) closeMenu();
    }

    /**
     *     A block's ⋯: Play from here, the moves, Add another and Drop, disabled on the only block left playing, said why;
     *     then another take of each of its section's concerns, at its address and its switch's reach, the block selected; a
     *     ghost's: Put back.
     */
    function openMenu(element, item) {
        closeMenu();
        if (item === undefined) return;
        menu = html("div", "map-menu");
        menu.setAttribute("role", "menu");
        // one off with a reason kept in the arrows' cycle, its reason its description, doing nothing (APG); else off
        const entry = (text, action, disabled = false, why = "") => {
            const button = html("button", null, text);
            button.type = "button";
            button.setAttribute("role", "menuitem");
            const isExplained = disabled && why !== "";
            button.disabled = disabled && !isExplained;
            if (isExplained) {
                button.setAttribute("aria-disabled", "true");
                button.title = why;
            }
            button.addEventListener("click", () => {
                if (isExplained) return;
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
                entry("Drop", () => dropIt(item.id), count <= 1, count <= 1 ? ONE_SECTION : ""),
            );
            const address = addressOf({ kind: "block", column: item.column });
            if (address !== null) for (const concern of CONCERNS) menu.append(entry(CONCERN_TAKES[concern], () => roll({ ...address, concern })));
        }
        menu.addEventListener("keydown", (event) => menuKey(event, () => element.focus()));
        showMenu(element, sectionTrack);
    }

    /** A key in an open menu of buttons: ↑ ↓ through them, Home and End to its ends, Escape closing it, focus <paramref name="back" />. */
    function menuKey(event, back) {
        const items = [...menu.querySelectorAll("button:not(:disabled)")];
        const at = items.indexOf(document.activeElement);
        const to = { ArrowDown: (at + 1) % items.length, ArrowUp: (Math.max(at, 0) + items.length - 1) % items.length, Home: 0, End: items.length - 1 }[event.key];
        if (event.key === "Escape") {
            closeMenu();
            back();
        } else if (to !== undefined) items[to]?.focus();
        else return;
        event.preventDefault();
        event.stopPropagation();
    }

    /**
     *     The values a row of the inspector offers, opened as a menu at what was pressed on a lane, a segment or a chord, its
     *     place in the lanes <paramref name="at" />, { key, column, x }, x the pointer's, none for a key: every option of the
     *     row's list, as the row has it, its groups, the one shown marked, one off saying why; then its override removed, where
     *     it has one, and the row itself. An option picked is the row's own list's, so that a value is set in one way wherever
     *     it is picked. False where the row offers no list there: an amount, or a value that is the song's.
     */
    function openValues(at) {
        const listIn = () => {
            const control = laneRowOf(at.key)?.querySelector(`[data-focus-key="${CSS.escape(at.key)}"]`);
            return control instanceof HTMLSelectElement && !control.disabled ? control : null;
        };
        const list = listIn();
        const owner = pressedOn(at);
        if (list === null || owner === undefined) return false;
        closeMenu();
        const back = () => (at.key === "progression" ? revealChords(at.column) : focusValue({ key: at.key, column: at.column }));
        const name = valueLaneList.find((x) => x.key === at.key)?.name ?? laneRowOf(at.key).querySelector(".map-set-label").textContent;
        const label = `${name} in ${selected.reach === "every" ? setWhere(song.view.appearances[at.column].section, song.view.appearances[at.column].role, null) : columnNames[at.column]}`;
        menu = html("div", "map-menu map-values-menu");
        menu.setAttribute("role", "menu");
        menu.setAttribute("aria-label", label);
        menu.values = at;
        const items = html("div", "map-values-list");
        const entry = (text, action, role = "menuitem") => {
            const button = html("button", null, text);
            button.type = "button";
            button.setAttribute("role", role);
            button.addEventListener("click", () => {
                if (button.getAttribute("aria-disabled") === "true") return;
                closeMenu();
                back();
                action();
            });
            return button;
        };
        const optionEntry = (option) => {
            const { value } = option;
            const isShown = value === list.value;
            const button = entry(option.text, () => {
                const now = listIn();
                if (isShown || now === null) return;
                now.value = value;
                now.dispatchEvent(new Event("change"));
            }, "menuitemradio");
            button.dataset.value = value;
            button.setAttribute("aria-checked", String(isShown));
            if (option.disabled) button.setAttribute("aria-disabled", "true");
            if (option.title !== "") button.title = option.title;
            return button;
        };
        for (const child of list.children) {
            if (!(child instanceof HTMLOptGroupElement)) {
                items.append(optionEntry(child));
                continue;
            }
            const group = html("div");
            group.setAttribute("role", "group");
            group.setAttribute("aria-label", child.label);
            group.append(html("p", "map-lanes-kind", child.label), ...[...child.children].map(optionEntry));
            items.append(group);
        }
        const others = html("div", "map-values-others");
        const box = laneRowOf(at.key).querySelector(".map-set-box");
        if (box.checked) others.append(entry("Remove the override", () => laneRowOf(at.key)?.querySelector(".map-set-box")?.click()));
        others.append(entry("Go to its row", () => {
            const row = laneRowOf(at.key);
            if (row !== null) focusRow(row, at.key);
        }));
        const title = html("p", "map-values-title", label);
        title.setAttribute("aria-hidden", "true");
        menu.append(title, items, others);
        // the letters typed find an option by its start, as a list's do, forgotten after a rest
        let typed = "";
        let typedAt = 0;
        menu.addEventListener("keydown", (event) => {
            if (event.key.length !== 1 || event.ctrlKey || event.metaKey || event.altKey || (event.key === " " && (typed === "" || event.timeStamp - typedAt > TYPED_WITHIN))) {
                // Enter and Space press the item, Tab leaves the menu, and no key of the map's is taken
                event.stopPropagation();
                if (event.key === "Tab") {
                    event.preventDefault();
                    closeMenu();
                    back();
                    return;
                }
                menuKey(event, back);
                return;
            }
            event.preventDefault();
            event.stopPropagation();
            typed = event.timeStamp - typedAt > TYPED_WITHIN ? event.key : typed + event.key;
            typedAt = event.timeStamp;
            [...items.querySelectorAll("button")].find((x) => x.textContent.toLowerCase().startsWith(typed.toLowerCase()))?.focus();
        });
        menu.addEventListener("focusout", (event) => {
            if (menu !== null && event.relatedTarget !== null && !menu.contains(event.relatedTarget)) closeMenu();
        });
        showMenu(owner, region);
        const shown = items.querySelector("[aria-checked='true']");
        shown?.scrollIntoView({ block: "nearest" });
        shown?.focus({ preventScroll: true });
        return true;
    }

    /** What an item of a menu of values is: its option, or what it does. */
    const itemOf = (item) => item.dataset.value ?? item.textContent;

    /** What is pressed on a lane at a place (openValues): a value lane's segment, or, for a section's chords, the Chords lane; undefined where it is not shown. */
    const pressedOn = ({ key, column }) => (key === "progression" ? chordsTrack : cellOf(shownLanes.findIndex((x) => x.key === key), column));

    /** A place's values opened by a press, or left closed by the press that closed them (outside). */
    function toggleValues(at) {
        const wasOpen = pressedShut?.key === at.key && pressedShut.column === at.column;
        pressedShut = null;
        return wasOpen || openValues(at);
    }

    /** The menu made shown by what opened it, in a box of the map, held to the window (placeMenu), its first item focused. */
    function showMenu(owner, box) {
        menu.owner = owner;
        box.append(menu);
        placeMenu();
        document.addEventListener("pointerdown", outside, true);
        document.addEventListener("scroll", placeMenu, { capture: true, passive: true });
        window.addEventListener("resize", placeMenu);
        menu.querySelector("button:not(:disabled)")?.focus({ preventScroll: true });
    }

    // a block dragged by a mouse to a place between the others, its place marked as it goes; let go off the lane, nothing
    let drag = null;
    let justDragged = false;
    const dropMark = html("div", "map-drop-at");
    dropMark.hidden = true;

    function startDrag(event, block) {
        // a phone's lane, its blocks in lines rather than along the song's time, is ordered by their ⋯ alone
        if (event.button !== 0 || event.pointerType === "touch" || phone.matches || event.target.closest(".map-more")) return;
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

    /** Where an energy is drawn on its lane, in hundredths from its top. */
    const energyY = (energy) => 50 - (45 * Math.min(Math.max(energy, -ENERGY_REACH), ENERGY_REACH)) / ENERGY_REACH;

    function showEnergy(view) {
        const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
        svg.setAttribute("viewBox", "0 0 1000 100");
        svg.setAttribute("preserveAspectRatio", "none");
        const y = energyY;
        const x = (seconds) => (1000 * seconds) / view.seconds;
        // a step for each section as it plays, the song's own level a line through the middle
        const steps = view.appearances.map((a) => `M${x(a.start).toFixed(1)} ${y(a.energy).toFixed(1)}H${x(a.end).toFixed(1)}`).join("");
        const bars = view.appearances.map((a) => `M${x(a.start).toFixed(1)} 50V${y(a.energy).toFixed(1)}H${x(a.end).toFixed(1)}V50Z`).join("");
        svg.innerHTML = `<path class="map-energy-middle" d="M0 50H1000" /><path class="map-energy-fill" d="${bars}" /><path class="map-energy-line" d="${steps}" />`;
        energyTrack.replaceChildren(svg, ...laneAppearances().map((appearance, c) => energyCell(appearance, c)));
    }

    /** An appearance's energy as its row has it, its section's or its own, without the step its place in the song adds. */
    const sectionEnergy = (appearance) => appearance.values?.[ENERGY]?.used.value ?? appearance.energy;

    /** An appearance's energy on the Energy lane: pressed, its section's row in the inspector; dragged up or down, its energy set there. */
    function energyCell(appearance, column) {
        const cell = html("div", "map-energy-cell");
        cell.dataset.column = String(column);
        const [set, played] = [energyText(sectionEnergy(appearance)), energyText(appearance.energy)];
        cell.title = `${capitalised(columnNames[column])}: energy ${set}${played === set ? "" : `; plays at ${played}, as its place in the song adds ${energyText(appearance.energy - sectionEnergy(appearance))}`}. Drag up or down to change it, across sections to draw it, or click for its row`;
        place(cell, appearance.start, appearance.end, song.view.seconds);
        const word = html("span", "map-value-word");
        word.append(html("span", "map-value-text", played));
        cell.append(word);
        cell.addEventListener("click", (event) => {
            const press = () => {
                focusGrid({ row: 0, column: column + 1 });
                revealRow(ENERGY, column);
            };
            press();
            tellBelow("Energy", column, press);
            placeAt(appearance.start, event);
        });
        drawsValues(cell, ENERGY, column, true);
        return cell;
    }

    /**
     *     Where the inspector is under the lanes, and nothing scrolls to it, says that a row pressed for is there, with a
     *     button that goes to it, pressed for again (<paramref name="press" />) as something else may be selected by then.
     */
    function tellBelow(label, column, press) {
        if (!inspectorUnder.matches) return;
        // a lane that is only read has no row
        if (selectedPanel.querySelector(".is-highlighted") === null) {
            if (messageText.textContent === toldBelow) tell("");
            return;
        }
        toldBelow = `${label} in ${laneColumnName(column)}: its row is highlighted below the lanes.`;
        tell(toldBelow, [{
            label: "Go to it",
            action: () => {
                press();
                const row = selectedPanel.querySelector(".is-highlighted");
                if (row !== null) focusRow(row, (row.dataset.focusKey ?? "").replace(/^row:/, ""));
            },
        }]);
    }

    function showChords(view, harmony) {
        // a change of the key or the chord, not of the tempo or the meter alone, which the file marks beside them
        const changes = harmony.filter((x, i) => i === 0 || x.chord !== harmony[i - 1].chord || x.key !== harmony[i - 1].key);
        chordChanges = changes;
        chordsTrack.replaceChildren(...changes.map((x, i) => {
            const chord = html("span", "map-chord", x.chord);
            chord.setAttribute("role", "listitem");
            chord.title = `${x.key}: ${x.chord}, ${minutesAndSeconds(x.seconds)}`;
            place(chord, x.seconds, changes[i + 1]?.seconds ?? view.seconds, view.seconds);
            chord.title += ". Click to change its section's chords";
            // the section pressed in, as a chord may be held from one into the next
            chord.addEventListener("click", (event) => {
                const track = chordsTrack.getBoundingClientRect();
                const column = chordsColumnAt((view.seconds * (event.clientX - track.left)) / track.width);
                revealChords(column);
                const { start } = view.appearances[column];
                const isOpen = toggleValues({ key: "progression", column, x: event.clientX });
                if (!isOpen) tellBelow("Chords", column, () => revealChords(column));
                placeAt(start > x.seconds && start < (changes[i + 1]?.seconds ?? view.seconds) ? start : x.seconds, event);
            });
            return chord;
        }));
    }

    /** The appearance whose section's chords play at a time: a hook intro's the first chorus's, which it quotes, any other's the first's. */
    function chordsColumnAt(seconds) {
        const column = laneColumnAt(seconds);
        const chorus = song.view.appearances.findIndex((x) => x.role === "chorus");
        return column < 0 && song.view.intro.kind === "hook" && chorus >= 0 ? chorus : nearestColumn(column);
    }

    /** The chords of an appearance's section shown in the inspector, at This, their row highlighted, and in view where it is docked. */
    function revealChords(column) {
        focusGrid({ row: 0, column: column + 1 });
        openRowOf({ choice: "progression" });
        select({ kind: "head", column, reach: "this" });
        linkedRow = "progression";
        showSelected();
        if (!inspectorUnder.matches) scrollToRow(laneRowOf("progression"));
    }

    /**
     *     The rows of the grid: a part that plays in the song each, its notes, the channels its export takes, from 0, its
     *     own and its partner's (PARTNERS), and its own channel's notes, its first take's, which its Velocity lane's stems are.
     */
    function rowsOf(view, report, notes, instruments) {
        // and a part this song leaves out of its own, its cells empty, so that it can be brought back at its row head
        const playing = new Set([...view.appearances.flatMap((x) => x.plays), ...PARTS.filter((part) => ownPlays(part) === "off")]);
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
            own: report.parts[part]?.channel == null ? [] : notes.filter((x) => x.channel === report.parts[part].channel - 1),
        }));
    }

    function showGrid(view, names) {
        const columns = view.appearances;
        laneBoxes = new Map([SONG_LANES, ...rows.map((x) => x.part)].map((owner) => [owner, lanesBoxOf(owner)]));
        corner = html("div", "map-corner");
        corner.append(html("span", null, "Song, sections"), laneBoxes.get(SONG_LANES).tools);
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
            head.dataset.label = `${PART_NAMES[part]} · ${instrument}`;
            head.title = head.dataset.label;
            head.dataset.part = part;
            head.append(laneBoxes.get(part).tools);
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
        // each row's lanes under it, the song's and its sections' under the column heads
        grid.replaceChildren(headRow, laneBoxes.get(SONG_LANES).box, ...rowElements.flatMap((row, r) => [row, laneBoxes.get(rows[r].part).box]));

        // every element of the grid reached by its keys, a click and a double-click on it, which play from its section
        const all = [[corner, ...heads], ...rowHeads.map((head, r) => [head, ...cells[r]])];
        all.forEach((line, row) => line.forEach((element, column) => {
            element.tabIndex = -1;
            element.setAttribute("aria-selected", "false");
            element.addEventListener("click", (event) => {
                gridAt = { row, column };
                stopAt(element);
                select(gridSelection(gridAt));
                // a column head or a cell puts the cursor at its appearance's start; the corner and a row head do not
                if (column > 0) placeAt(columns[column - 1].start, event);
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
        const ratio = window.devicePixelRatio || 1;
        const seconds = song.view.seconds;
        for (const [r, { part, notes }] of rows.entries()) {
            const canvas = grid.querySelectorAll("canvas.map-notes")[r];
            const { width, height } = canvas.getBoundingClientRect();
            if (width === 0 || height === 0) continue;
            // across, no wider than a canvas is drawn
            const across = Math.min(ratio, CANVAS_WIDEST / width);
            canvas.width = Math.round(width * across);
            canvas.height = Math.round(height * ratio);
            const context = canvas.getContext("2d");
            context.scale(across, ratio);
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

    // --- the lanes grid: the value lanes (daw §4) and the playing lanes (daw §5) -------------------------------------------

    // the song's value lanes in Lanes ▾'s order, the song's, then each part's in the grid's order, each { key, part, entry,
    // option, name, label, group, changes, isOverridden }; its playing lanes, each { key, name, part, entry, steps, reason,
    // label, group, isPlaying }; those shown, both kinds, in Lanes ▾'s order (allLanes), and each one's cells, the intro's,
    // an appearance's each and the ending's (cellOf); each playing lane's head's value; and the lane's cell last focused, by
    // its lane's key and its column
    let valueLaneList = [];
    let playingLaneList = [];
    let shownLanes = [];
    let segments = [];
    let playingHeads = [];
    let valueAt = { key: null, column: 0 };
    // whether the grid's one tab stop is a lane's cell, rather than an element of its rows
    let isInLanes = false;
    // each owner's lanes under its row, by SONG_LANES or its part: { box, tools, toggle, picker } (lanesBoxOf)
    let laneBoxes = new Map();
    // every lane chosen, those of an owner folded away among them, which shownLanes leaves out
    let chosenLanes = [];

    /** The lanes shown unless you say otherwise, and the song they were chosen for, by its seed, its genre and its values. */
    let openedLanes = { song: null, keys: [] };
    // while the lanes drawn again take back the focus they had, which selects nothing
    let isRefocusing = false;
    // a playing lane's resize edge dragged: its lane's key, its height when pressed, the pointer's y then, and its height now
    let resizing = null;
    // a number for each playing lane drawn, which its description's and its clip's ids are made unique by
    let laneIds = 0;

    /** The appearances the value lanes have values in: the song's order, not its tail, which is its ending, blank as the intro is. */
    const laneAppearances = () => song.view.appearances.filter((_, c) => !columnKeys[c].startsWith("tail"));

    /**
     *     The lanes grid's columns: the intro's -1, each appearance of the song's order its own, and the ending's after them,
     *     the song's tail inside it, as its bracket holds it; this the ending's.
     */
    const endingColumn = () => laneAppearances().length;

    /** A shown lane's cell at a column of the lanes grid, by the lane's place among those shown (segments, the intro's first). */
    const cellOf = (l, column) => segments[l]?.[column + 1];

    /** Where a column of the lanes grid plays, { start, end }: an appearance's span, the intro's, or the ending's with the song's tail in it, as its bracket. */
    function laneSpan(column) {
        const { appearances, intro } = song.view;
        const last = endingColumn();
        if (column < 0) return { start: intro.start, end: intro.end };
        if (column < last) return appearances[column];
        return endingSpan(song.view, appearances.slice(last));
    }

    /** A column of the lanes grid in words: its appearance's, "the 2nd chorus"; the intro's by its kind, "the count-in"; "the ending". */
    const laneColumnName = (column) => (column < 0 ? INTRO_WORDS[song.view.intro.kind] ?? "the intro" : column >= endingColumn() ? "the ending" : columnNames[column]);

    /**
     *     Where a playing lane's points are placed at a column of the lanes grid (daw §5, the brackets), its bars counted from its
     *     start, { start, end, firstBar, barCount, bracket }: an appearance of the song's order, or a bracket, the intro before
     *     the first appearance, or the ending's final chord after the song's last, its tail's appearances before it; null for a
     *     bracket the song does not play, a cold start's or a fade's.
     */
    function pointsPlace(column) {
        const { appearances, intro, ending, bars } = song.view;
        if (column >= 0 && column < endingColumn()) return appearances[column];
        if (appearances.length === 0) return null;
        if (column < 0) return intro.end > intro.start + 1e-6 ? { start: intro.start, end: intro.end, firstBar: 0, barCount: appearances[0].firstBar, bracket: "intro" } : null;
        const firstBar = appearances.at(-1).firstBar + appearances.at(-1).barCount;
        return ending.end > ending.start + 1e-6 ? { start: ending.start, end: ending.end, firstBar, barCount: bars.length - firstBar, bracket: "ending" } : null;
    }

    /** A bracket in words, as its column names it: "the count-in", "the hook intro", "the intro"; "the ending". */
    const bracketWords = (bracket) => laneColumnName(bracket === "intro" ? -1 : endingColumn());

    /** The appearance a column of the lanes grid selects: its own, or the block nearest the intro or the ending, the song's first or last. */
    const nearestColumn = (column) => Math.min(Math.max(column, 0), endingColumn() - 1);

    /** The lanes grid's column a time in the song is in: the intro's before the song's first appearance, the ending's from its last's end. */
    function laneColumnAt(seconds) {
        const order = laneAppearances();
        if (order.length > 0 && seconds < order[0].start - 1e-6) return -1;
        const column = order.findIndex((x) => seconds < x.end - 1e-6);
        return column < 0 ? order.length : column;
    }

    /** Whose a lane is: its part, or the song's and its sections' (SONG_LANES). */
    const laneOwner = (lane) => lane.part ?? SONG_LANES;

    /** The lanes shown of an owner, in their order; none where they are folded away. */
    const lanesOf = (owner) => shownLanes.filter((x) => laneOwner(x) === owner);

    /** The owner of the lanes under a row of the grid, the column heads' the song's. */
    const ownerOf = (row) => (row === 0 ? SONG_LANES : rows[row - 1].part);

    /** An owner's row in the grid, which its lanes are under. */
    const rowOfOwner = (owner) => (owner === SONG_LANES ? 0 : rows.findIndex((x) => x.part === owner) + 1);

    /** An owner's lanes in words: "Bass lanes", "Song and section lanes". */
    const lanesNameOf = (owner) => (owner === SONG_LANES ? "Song and section lanes" : `${PART_NAMES[owner]} lanes`);

    /**
     *     The box an owner's lanes are shown in under its row, and the buttons in its row's head: one folding them away or
     *     opening them, or, where it shows none, opening its list; and one opening its list, to choose which it shows. Neither
     *     a stop of Tab's, V and Shift+V their keys (foldingKey).
     */
    function lanesBoxOf(owner) {
        const box = html("div", "map-value-lanes");
        box.setAttribute("role", "rowgroup");
        box.setAttribute("aria-label", lanesNameOf(owner));
        box.dataset.owner = owner;
        if (owner !== SONG_LANES) box.style.setProperty("--hue", String(hueOf(owner)));
        box.hidden = true;
        const button = (className, run) => {
            const element = html("button", className);
            element.type = "button";
            element.tabIndex = -1;
            // the head under it not selected by it
            element.addEventListener("click", (event) => {
                event.stopPropagation();
                run();
            });
            return element;
        };
        const toggle = button("map-lanes-toggle", () => foldLanes(owner));
        const picker = button("map-lanes-pick", () => toggleLanesList(picker, owner));
        picker.textContent = "☰";
        picker.title = `Choose ${lowered(lanesNameOf(owner))} (Shift+V)`;
        picker.setAttribute("aria-label", `Choose ${lowered(lanesNameOf(owner))}`);
        picker.setAttribute("aria-haspopup", "dialog");
        picker.setAttribute("aria-expanded", "false");
        picker.addEventListener("focusout", leaveLanes);
        picker.addEventListener("keydown", tabIntoList);
        const tools = html("span", "map-lanes-tools");
        tools.append(toggle, picker);
        return { box, tools, toggle, picker };
    }

    /** An owner's lanes folded away, or opened; its list opened where it has none chosen. Focus in them goes to their row. */
    function foldLanes(owner) {
        if (!chosenLanes.some((x) => laneOwner(x) === owner)) {
            if (menu?.owner !== laneBoxes.get(owner).picker) openLanes(laneBoxes.get(owner).picker, owner);
            return;
        }
        const folded = keptFolded();
        const isFolding = !folded.has(owner);
        if (isFolding) {
            folded.add(owner);
            if (laneBoxes.get(owner).box.contains(document.activeElement)) focusGrid({ row: rowOfOwner(owner), column: nearestColumn(valueAt.column) + 1 });
            else if (isInLanes && laneOwner(shownLanes.find((x) => x.key === valueAt.key)) === owner) stopAt(gridElement(gridAt));
        } else folded.delete(owner);
        localStorage.setItem(FOLDED_KEY, JSON.stringify([...folded]));
        showLanesGrid();
        tell(`${lanesNameOf(owner)} ${isFolding ? "hidden" : "shown"}.`);
    }

    /** V on a row, or on its lanes: folded away or opened; Shift+V its list of lanes. Whether it was one. */
    function foldingKey(event, owner) {
        if (event.code !== "KeyV" || event.altKey || event.ctrlKey || event.metaKey) return false;
        event.preventDefault();
        if (event.shiftKey) openLanes(laneBoxes.get(owner).picker, owner);
        else foldLanes(owner);
        return true;
    }

    /** A lane's place by its owner, Lanes ▾'s and the lanes grid's order: the song's -1, before every part's, a part's its row in the grid. */
    const laneOrder = (lane) => (lane.part === null ? -1 : rows.findIndex((x) => x.part === lane.part));

    /** Every lane of the song, value and playing, in Lanes ▾'s order: the song's, then each part's in the grid's order, its values before its playing lanes. */
    const allLanes = () => [...valueLaneList, ...playingLaneList].sort((a, b) => laneOrder(a) - laneOrder(b) || Number(a.isPlaying === true) - Number(b.isPlaying === true));

    /**
     *     Whether a key is a lane's, whether this song has it or not: a value lane's by the entries the server serves (keyEntry,
     *     lanes.js isLaneEntry), a playing lane's by its lanes, the song's of no part and a part's of one of the grid's.
     */
    const isLaneKey = (key) => {
        const playing = playingKeyOf(key);
        if (playing !== null) {
            const entry = servedLanes().find((x) => x.name === playing.name);
            return entry !== undefined && (entry.owner === "song" ? playing.part === null : ROW_PARTS.includes(playing.part));
        }
        const found = keyEntry(key);
        return found !== null && isLaneEntry(found.entry, servedLanes());
    };

    /**
     *     A lane's name, as its head and its segments say it: a section's by its label, "Energy", "Push"; a part's by its
     *     subject's, "Chords' instrument", "Ground (kick)'s feel", "Bass plays here"; one whose options are the drums by its
     *     label, which names its drum, "Hi-Hat's role", and one whose options are parts and whose words name each, "Bass'
     *     level", by its label too.
     */
    function laneNameOf(entry, option, part) {
        const label = wordsOf(entry, option).label;
        const isNamed = (isPlays(entry.name) || entry.optionsAre === "parts") && new Set(entry.words.map((x) => x.label)).size > 1;
        if (part === null || isDrumRole(entry) || isNamed) return label;
        const subject = subjectName(subjectOfSet({ choice: entry.name, option }));
        return isPlays(entry.name) || entry.optionsAre === "parts" ? `${subject} ${lowered(label)}` : `${possessive(subject)} ${lowered(label)}`;
    }

    /**
     *     The song's value lanes (daw §4), as lanes.js lists them (songLanes), the grid's parts': a lane for every view key of
     *     the entries that have them and a value in the song; its head's label the entry's own words where the lane is its
     *     part's own, "Instrument", else its name, "Ground (kick)'s feel"; how many times it changes, as the song drew it;
     *     whether you have overridden it, by a set or a point; and, a part's instrument's, the lane its choice points are
     *     edited by (instrumentPoints), none for any other.
     */
    function listLanes() {
        const entries = servedEntries();
        if (song === null || entries === null) return [];
        const appearances = laneAppearances();
        const overridden = new Set([...getSets().map((x) => valueKey(x.choice, x.option)), ...getPoints().map(listKey)]);
        return songLanes(appearances, entries, servedLanes(), rows.map((x) => x.part), PLAYS).map((lane) => {
            const name = laneNameOf(lane.entry, lane.option, lane.part);
            const isOwn = lane.part !== null && subjectOfSet({ choice: lane.entry.name, option: lane.option }) === lane.part;
            return {
                ...lane, name, label: isOwn ? wordsOf(lane.entry, lane.option).label : name, group: lane.part === null ? "Song" : PART_NAMES[lane.part],
                isOverridden: overridden.has(lane.key), changes: changesOf(appearances, lane, "drawn"),
                points: isInstrument(lane.entry.name) ? instrumentPoints(lane.part) : null,
            };
        });
    }

    /**
     *     The song's playing lanes (daw §5), as playing.js lists them from its view's lanes and the server's (playingLanes), the
     *     grid's parts': its head's label the entry's own, "Velocity", under its part's name, its name the part's and the
     *     entry's, "Bass velocity", a song's its label alone.
     */
    function listPlayingLanes() {
        if (song === null) return [];
        return playingLanes(song.view.lanes, servedLanes(), rows.map((x) => x.part)).map((lane) => ({
            ...lane, isPlaying: true, label: lane.entry.label, group: lane.part === null ? "Song" : PART_NAMES[lane.part],
            name: lane.part === null ? lane.entry.label : `${PART_NAMES[lane.part]} ${lowered(lane.entry.label)}`,
        }));
    }

    /** What of the lanes has focus: a cell, or a lane's resize edge, by its lane's key; taken before the grid is drawn again, which takes focus away. */
    function laneFocus() {
        const element = document.activeElement;
        return {
            hadFocus: inLanes(element) && element.closest("[role=gridcell]") !== null,
            edgeKey: inLanes(element) && element.closest(".map-lane-resize") !== null ? element.closest("[role=row]").dataset.key : null,
        };
    }

    /** A playing lane's bottom edge, by the lane's key; null where it is not shown. */
    const edgeOf = (key) => (key === null ? null : grid.querySelector(`[role=row][data-key="${CSS.escape(key)}"] .map-lane-resize`));

    /**
     *     The lanes shown, value and playing, each under its owner's row, but those folded away: those you ticked, and those the song shows unless you say otherwise that you did
     *     not untick, the value lanes' (lanes.js defaultLanes) and the playing lanes' (playing.js defaultPlaying); how many of
     *     its value lanes change said on Lanes ▾. The grid's tab stop kept on its lane and its column where it is in the
     *     lanes, and its focus where it had it.
     */
    function showLanesGrid({ hadFocus, edgeKey } = laneFocus()) {
        if (song === null) return;
        valueLaneList = listLanes();
        playingLaneList = servedEntries() === null ? [] : listPlayingLanes();
        const kept = servedEntries() === null ? { shown: [], hidden: [], heights: {} } : keptLanes(isLaneKey);
        // chosen as the song opens, or is another by its genre or a value of the whole song's, so that no edit of a section
        // swaps them; and those your edits have a value on
        if (servedEntries() !== null && openedLanes.song !== song.made) openedLanes = keptOpened();
        if (servedEntries() !== null && openedLanes.song !== song.made) {
            openedLanes = { song: song.made, keys: [...SECTION_LANES, ...defaultLanes(laneAppearances(), valueLaneList.map((x) => ({ ...x, isOverridden: false })), DEFAULT_LANES)] };
            try {
                sessionStorage.setItem(OPENED_KEY, JSON.stringify(openedLanes));
            } catch {
                // kept for this view only
            }
        }
        const defaults = new Set([...openedLanes.keys, ...defaultLanes(laneAppearances(), valueLaneList, 0), ...defaultPlaying(playingLaneList, laneAppearances(), getSets(), getPoints().map((x) => ({ lane: listKey(x) })))]);
        chosenLanes = allLanes().filter((x) => kept.shown.includes(x.key) || (defaults.has(x.key) && !kept.hidden.includes(x.key)));
        const folded = keptFolded();
        shownLanes = chosenLanes.filter((x) => !folded.has(laneOwner(x)));
        const changing = valueLaneList.filter((x) => x.changes > 0).length;
        lanesCount.textContent = ` ${changing} change`;
        lanesButton.setAttribute("aria-label", `Lanes, ${changing} change`);
        segments = [];
        playingHeads = [];
        const elements = new Map(shownLanes.map((lane) => [lane, lane.isPlaying ? playingRow(lane, kept.heights[lane.key] ?? PLAYING_HEIGHT) : laneRow(lane)]));
        for (const [owner, { box, toggle }] of laneBoxes) {
            const own = lanesOf(owner);
            box.replaceChildren(...own.map((x) => elements.get(x)));
            box.hidden = own.length === 0;
            const count = chosenLanes.filter((x) => laneOwner(x) === owner).length;
            const name = lowered(lanesNameOf(owner));
            // where none is chosen there is nothing to fold, and ☰ chooses
            toggle.hidden = count === 0;
            toggle.textContent = own.length > 0 ? "▾" : "▸";
            const verb = own.length > 0 ? "Hide" : "Show";
            toggle.setAttribute("aria-label", `${verb} ${name}`);
            toggle.setAttribute("aria-expanded", String(own.length > 0));
            toggle.title = `${verb} ${name} (V)`;
            const head = toggle.closest(".map-corner, .map-row-head");
            head.setAttribute("aria-keyshortcuts", "V Shift+V");
            if (count === 0) head.removeAttribute("aria-expanded");
            else head.setAttribute("aria-expanded", String(own.length > 0));
        }
        // the cell selected marked again, where its lane is shown
        const marked = selected?.lane === undefined ? undefined : cellOf(shownLanes.findIndex((x) => x.key === selected.lane), selected.laneColumn ?? selected.column);
        if (marked !== undefined) {
            marked.classList.add("is-selected");
            marked.setAttribute("aria-selected", "true");
        }
        markSelectedPoint();
        // the list's ticks, while it is open, as the lanes are shown
        if (menu?.isLanes === true) for (const box of menu.querySelectorAll("input[type=checkbox]")) box.checked = chosenLanes.some((x) => x.key === box.value);
        showLaneValues();
        if (!isInLanes) {
            edgeOf(edgeKey)?.focus({ preventScroll: true });
            return;
        }
        if (shownLanes.length === 0) {
            stopAt(gridElement(gridAt));
            if (hadFocus || edgeKey !== null) gridElement(gridAt).focus({ preventScroll: true });
            return;
        }
        // the lane gone: its owner's first left, or its owner's row
        const owner = laneOwner(allLanes().find((x) => x.key === valueAt.key) ?? shownLanes[0]);
        const l = [shownLanes.findIndex((x) => x.key === valueAt.key), shownLanes.findIndex((x) => laneOwner(x) === owner)].find((x) => x >= 0) ?? -1;
        if (l < 0) {
            gridAt = { row: rowOfOwner(owner), column: nearestColumn(valueAt.column) + 1 };
            stopAt(gridElement(gridAt));
            if (hadFocus) focusGrid(gridAt);
            return;
        }
        valueAt = { key: shownLanes[l].key, column: Math.min(Math.max(valueAt.column, -1), endingColumn()) };
        stopAt(cellOf(l, valueAt.column));
        const edge = edgeOf(edgeKey);
        if (edge !== null) {
            edge.focus({ preventScroll: true });
            return;
        }
        if (!hadFocus && edgeKey === null) return;
        isRefocusing = true;
        cellOf(l, valueAt.column).focus({ preventScroll: true });
        isRefocusing = false;
    }

    /**
     *     A cell at the intro's or the ending's column of a lane (daw §5, Cells), empty: blank, a value lane's, as nothing is
     *     decided there; focusable, so that ↑ and ↓ always have a cell to go to. A click on it puts the cursor at its start, focus
     *     on it. One of no length is drawn narrow at the song's start or end.
     */
    function edgeCell(lane, column, className) {
        const cell = html("div", className);
        cell.setAttribute("role", "gridcell");
        cell.setAttribute("aria-selected", "false");
        cell.tabIndex = -1;
        cell.dataset.column = String(column);
        cell.dataset.place = column < 0 ? "intro" : "ending";
        const span = laneSpan(column);
        placeCell(cell, span, column);
        const name = `${lane.name} in ${laneColumnName(column)}: no value`;
        cell.setAttribute("aria-label", name);
        cell.title = name;
        cell.addEventListener("click", (event) => {
            focusValue({ key: lane.key, column });
            placeAt(span.start, event);
        });
        return cell;
    }

    /** A cell placed along its lane at its span, as the blocks are; one of no length narrow at its place, the ending's ending at the song's end. */
    function placeCell(cell, { start, end }, column) {
        place(cell, start, end, song.view.seconds);
        if (end - start > 1e-6) return;
        cell.classList.add("is-none");
        cell.style.width = "4px";
        if (column >= 0) cell.style.left = `calc(${(100 * start) / song.view.seconds}% - 4px)`;
    }

    /**
     *     A value lane: its head, and a segment for each appearance, placed as the blocks are, what plays there: an amount's
     *     as a step line, a pool's or a switch's as a bar, its value's words where it changes from the appearance before that
     *     has one, a faint tick at the start of each other; empty, a dotted line along it, where the song decided none or the
     *     part has no notes; and a blank cell for the intro and one for the ending, the song's tail in it. ● where you overrode
     *     it, boxed for this appearance alone; ! where
     *     a rule plays it otherwise than what was set or drawn. A segment's words cut where they do not fit, whole in its
     *     title and its name, "Chords' instrument in the 2nd chorus: Clean, overridden"; a click on it puts the cursor at its
     *     start (daw §1), focus on it, which selects it and no point. A part's instrument's choice points (daw §5) are ticks along
     *     it, each named with the instrument from there (showChoices), but one at its start, which the segment itself is.
     */
    function laneRow(lane) {
        const { seconds } = song.view;
        const appearances = laneAppearances();
        const head = html("div", "map-lane-head map-value-head", lane.label);
        head.setAttribute("role", "rowheader");
        head.setAttribute("aria-label", lane.name);
        head.title = lane.name;
        const track = html("div", "map-track");
        const isAmount = ["amount", "setting"].includes(lane.entry.kind);
        const steps = [];
        let before;
        // the run of appearances its last words hold for
        let run = null;
        // each appearance's choice points and their list, where it plays one, a part's instrument's
        const listed = appearances.map((_, c) => (lane.points === null ? undefined : listAt(lane.points, c)));
        const cells = appearances.map((appearance, c) => {
            const points = lane.points === null ? [] : cellPoints(lane.points, c);
            const segment = html("div", "map-value");
            segment.setAttribute("role", "gridcell");
            segment.setAttribute("aria-selected", "false");
            segment.tabIndex = -1;
            segment.dataset.column = String(c);
            place(segment, appearance.start, appearance.end, seconds);
            const used = laneValue(appearance, lane, "used");
            const where = `${lane.name} in ${columnNames[c]}`;
            let name;
            if (used === undefined) {
                segment.classList.add("is-empty");
                name = `${where}: ${lane.restsBy !== null && !appearance.plays.includes(lane.part) ? "rests" : "no value"}${points.length === 0 ? "" : `, ${pointsCount(points.length)}`}`;
            } else {
                const text = valueText(lane.key, used, c);
                const start = startOf(lane, c);
                const set = start === undefined ? setPlaying(getSets(), appearance.section, lane.entry.name, lane.option, appearanceOf(appearance)) : listed[c].list;
                // what was set or drawn, the drawn value read where it plays, whether the song drew its part resting there or not
                const meant = laneMeant(lane, c);
                const isOtherwise = (meant !== undefined && text !== valueText(lane.key, meant, c)) || (points.length > 0 && toldAt(listed[c].list, c).left.length > 0);
                const isChange = before === undefined || !isSameLaneValue(before, used);
                if (isAmount) steps.push({ c, value: used.value });
                else segment.classList.add(isChange ? "is-change" : "is-run");
                // its words where they change and after a rest, along the appearances they hold for, so that they stay in sight as
                // the song is scrolled; an appearance with points its own, as another value may play at its end
                if (points.length > 0 || run?.column !== c - 1 || (isAmount ? run.text !== text : isChange)) {
                    const word = html("span", "map-value-word");
                    word.append(html("span", "map-value-text", capitalised(text)));
                    segment.append(word);
                    run = { word, text, start: appearance.start, length: appearance.end - appearance.start };
                } else run.word.style.width = `calc(${(100 * (appearance.end - run.start)) / run.length}% - 6px)`;
                if (points.length > 0) run = null;
                else run.column = c;
                // what it plays at its end, its last point's, which the next one's is a change from
                before = points.length === 0 ? used : { option: choiceSounds(lane.points, points.at(-1).value, c), value: null };
                if (set !== undefined) segment.append(setBadge(appearanceOfEdit(set) !== null));
                if (isOtherwise) {
                    const mark = html("span", "map-value-otherwise", "!");
                    mark.setAttribute("aria-hidden", "true");
                    segment.append(mark);
                }
                name = `${where}: ${text}${set === undefined ? "" : ", overridden"}${points.length === 0 ? "" : `, ${pointsCount(points.length)}`}${isOtherwise ? ", played otherwise" : ""}`;
            }
            const ticks = points.filter((x) => !isAtStart(x));
            for (const point of ticks) segment.append(pointHandle(lane.points, c, point, listed[c].isOwn, null));
            if (ticks.length > 0) showChoices(segment, lane.points, c, ticks);
            segment.setAttribute("aria-label", name);
            // the first section's key and mode are the song's, and no edit of it takes them
            const { isOff, what } = used !== undefined && isSectionValue(lane.entry.name) ? songsOwn(laneAddress(lane, c), lane.entry.name) : { isOff: false };
            segment.title = used === undefined ? name
                : `${name}. ${isOff ? `It plays in the song's ${what}: click for its row, which leads to the song's` : isAmount ? "Drag up or down to change it, across sections to draw it, or click for its row" : "Click to choose it, or drag it over the sections beside it"}`;
            if (used !== undefined && !isOff) drawsValues(segment, lane.key, c);
            segment.addEventListener("click", (event) => {
                if (event.target.closest(".map-playing-handle") !== null) return;
                pressLaneCell(lane.key, c);
                markPoint(null);
                if (used === undefined || !toggleValues({ key: lane.key, column: c, x: event.clientX })) tellBelow(lane.name, c, () => pressLaneCell(lane.key, c));
                placeAt(appearance.start, event);
            });
            return segment;
        });
        const edges = [edgeCell(lane, -1, "map-value is-blank"), edgeCell(lane, appearances.length, "map-value is-blank")];
        segments.push([edges[0], ...cells, edges[1]]);
        // the intro's and the ending's under the appearances', which a click at their meeting reaches
        track.append(...edges, ...cells);
        if (isAmount) track.prepend(stepLine(lane.entry, steps));
        const row = html("div", "map-lane map-value-lane");
        row.setAttribute("role", "row");
        row.dataset.key = lane.key;
        row.append(head, track);
        return row;
    }

    /** How far down its lane an amount's value is drawn, in hundredths: between its least and its most, in the middle where the two are one. */
    const amountY = ({ min, max }, value) => (max === min ? 50 : 85 - 70 * Math.min(Math.max((value - min) / (max - min), 0), 1));

    // values drawn on a lane by a mouse: its lane's key and whether it is the Energy lane's, the section it started in and the
    // one it is in, by their identity, where it was pressed, the value it started from and the one it draws now, each
    // section's drawn, whether it has moved, and its marks; null for none. Followed over the whole page, as what it is on may
    // be drawn again under it
    let drawing = null;

    /**
     *     A section's value on a lane made one a mouse draws from (daw §4, Drawing): an amount by dragging it up or down, its
     *     level and its value shown as it goes; and any value by dragging it across, over the sections it passes, an
     *     amount's each at the level it is passed at, another's what the first one has, as far as it is dragged. One
     *     change, on its release, each section's as its row sets it, at This; Escape sets nothing, and a press that does not
     *     move is a click.
     */
    function drawsValues(element, key, column, isEnergy = false) {
        const isAmount = isEnergy || ["amount", "setting"].includes(valueLaneList.find((x) => x.key === key)?.entry.kind);
        if (isAmount) element.classList.add("is-draggable");
        focusInPlace(element);
        element.addEventListener("pointerdown", (event) => {
            if (event.button !== 0 || event.pointerType === "touch" || event.target.closest(".map-playing-handle") !== null) return;
            const lane = valueLaneList.find((x) => x.key === key);
            const meant = lane === undefined ? undefined : laneMeant(lane, column);
            const from = meant === undefined ? null : laneSetOf(lane, meant);
            if (from === null || (isAmount && !Number.isFinite(from.value))) return;
            // an amount the song drew off its steps as it is, until it is moved
            const value = isAmount ? { ...from, value: meant.value } : from;
            drawing = { key, isEnergy, isAmount, seed: song.seed, start: columnKeys[column], at: columnKeys[column], x: event.clientX, y: event.clientY, from: value, to: value, drawn: new Map(), isMoving: false, marks: [] };
            drawnBy = event;
        });
    }

    /** A lane's cell focused by a press where it is: the browser, and its selection, would scroll the lanes to its section's start, under what is drawn from there. */
    function focusInPlace(element) {
        element.addEventListener("mousedown", (event) => {
            if (event.button !== 0 || !element.hasAttribute("tabindex")) return;
            event.preventDefault();
            const at = scroller.scrollLeft;
            element.focus({ preventScroll: true });
            scrollLanes(at);
        });
    }

    /** The lane values are drawn on, its track and each section's cell on it; null where the song has it no more, or it is not shown. */
    function drawnOn() {
        const lane = valueLaneList.find((x) => x.key === drawing.key);
        const shown = shownLanes.findIndex((x) => x.key === drawing.key);
        if (lane === undefined || (!drawing.isEnergy && shown < 0)) return null;
        const cellAt = (column) => (drawing.isEnergy ? energyTrack.querySelector(`.map-energy-cell[data-column="${column}"]`) : cellOf(shown, column));
        return { lane, cellAt, track: cellAt(0).parentElement };
    }

    /** Where the lanes' tracks in sight begin and end, in the window. */
    function tracksInSight() {
        const left = scroller.getBoundingClientRect().left + headWidth();
        return { left, right: left + visibleWidth() };
    }

    /** The pointer's place across the window, held to the tracks in sight, so that nothing is drawn where it is not seen. */
    function heldInSight(clientX) {
        const { left, right } = tracksInSight();
        return Math.min(Math.max(clientX, left), right);
    }

    // where the pointer last was as it draws, and the frame the lanes scroll in while it is at their edge
    let drawnBy = null;
    let edgeFrame = null;

    /** Draws on to where the pointer is: values (moveDrawing) or a curve (moveCurve). */
    function drawTo(event) {
        drawnBy = event;
        if (drawing !== null) moveDrawing(event);
        else if (curve !== null) moveCurve(event);
        edgeFrame ??= requestAnimationFrame(scrollAtEdge);
    }

    /** The lanes scrolled on while what is drawn is held at an edge of what is in sight or past it, faster the farther past. */
    function scrollAtEdge() {
        edgeFrame = null;
        const drawn = drawing ?? curve;
        if (drawn === null) return;
        const { left, right } = tracksInSight();
        const past = Math.max(drawnBy.clientX - (right - EDGE), 0) + Math.min(drawnBy.clientX - (left + EDGE), 0);
        if (past === 0 || Math.abs(drawnBy.clientX - drawn.x) < AMOUNT_FROM) return;
        isFollowing = false;
        scrollLanes(scroller.scrollLeft + Math.sign(past) * Math.min(EDGE_SLOWEST + Math.abs(past) / 4, EDGE_FASTEST));
        drawTo(drawnBy);
    }

    /** The words of what is drawn put beside the pointer, held to the tracks in sight. */
    function sayAtPointer(said) {
        const { left, right } = tracksInSight();
        const at = Math.max(Math.min(drawnBy.clientX + 8, right - said.offsetWidth - 4), left + 4);
        said.style.left = `${at - said.parentElement.getBoundingClientRect().left}px`;
    }

    /** The section the pointer is in along a lane, AMOUNT_FROM past the edge of the one it was in, so that a drag up or down that slips stays in it. */
    function drawnInto(track, before, pointerX) {
        const clientX = heldInSight(pointerX);
        const box = track.getBoundingClientRect();
        const { seconds, appearances } = song.view;
        const column = nearestColumn(laneColumnAt((seconds * (clientX - box.left)) / box.width));
        if (column === before) return before;
        const edge = box.left + (box.width * (column > before ? appearances[before].end : appearances[before].start)) / seconds;
        return Math.abs(clientX - edge) < AMOUNT_FROM ? before : column;
    }

    /**
     *     What is drawn as it would be set: { column, value } for each section it changes, in their order, and why a section
     *     is left out, where its row would not take the value (refusalOf); and same, those that have it already. One without
     *     a value there, as where the part rests, is passed over.
     */
    function drawnEdits(lane) {
        const edits = [];
        const same = [];
        let refused = null;
        for (const [key, drawn] of [...drawing.drawn].sort((a, b) => columnKeys.indexOf(a[0]) - columnKeys.indexOf(b[0]))) {
            const column = columnKeys.indexOf(key);
            if (column < 0 || laneShown(lane, column) === undefined) continue;
            const value = laneSetOf(lane, drawn);
            const meant = laneMeant(lane, column);
            if (meant !== undefined && isSameLaneValue(drawn, meant)) {
                same.push({ column, value });
                continue;
            }
            const why = refusalOf(lane, laneAddress(lane, column), value);
            if (why === null) edits.push({ column, value });
            else refused ??= `Not in ${columnNames[column]}, ${why}`;
        }
        return { edits, same, refused };
    }

    /** Draws what is drawn so far: each section's value in words, or an amount's level, and beside the last the amount, where it plays otherwise, and how far it reaches. */
    function showDrawing() {
        if (drawing?.isMoving !== true) return;
        for (const mark of drawing.marks) mark.remove();
        drawing.marks = [];
        const on = drawnOn();
        if (on === null) return;
        const { lane, cellAt } = on;
        const { edits, same } = drawnEdits(lane);
        const at = columnKeys.indexOf(drawing.at);
        const said = edits.some((x) => x.column === at) || edits.length === 0 ? at : edits.at(-1).column;
        // a value shown in every section it is drawn over, one that has it already too
        const shown = !drawing.isAmount ? (drawing.drawn.size > 1 ? [...edits, ...same] : []) : edits.some((x) => x.column === said) ? edits : [...edits, { column: said, value: drawing.to }];
        for (const { column, value } of shown) {
            const cell = cellAt(column);
            if (cell == null) continue;
            const mark = html("div", drawing.isAmount ? "map-amount-level" : "map-drawn-value");
            const appearance = song.view.appearances[column];
            // an energy where it plays, its place's step with it
            const played = drawing.isEnergy ? value.value + appearance.energy - sectionEnergy(appearance) : null;
            if (drawing.isAmount) mark.style.top = `${drawing.isEnergy ? energyY(played) : amountY(lane.entry, value.value)}%`;
            const text = capitalised(valueText(lane.key, value, column));
            if (!drawing.isAmount) mark.textContent = text;
            else if (column === said) {
                const plays = drawing.isEnergy && energyText(played) !== energyText(value.value) ? `, plays at ${energyText(played)}` : "";
                const reach = edits.length > 1 ? `, ${edits.length} sections` : laneAddress(lane, column).at === null ? "" : ", here only";
                mark.append(html("span", "map-amount-value", `${text}${plays}${reach}`));
            }
            cell.append(mark);
            if (mark.firstElementChild !== null) sayAtPointer(mark.firstElementChild);
            drawing.marks.push(mark);
        }
    }

    /** What is being drawn let go of, a value's or a curve, setting nothing. */
    function endDrawing() {
        for (const mark of drawing?.marks ?? []) mark.remove();
        drawing = null;
        curve?.mark.remove();
        curve = null;
    }

    /** The click a drag ends with selects nothing more. */
    function muteClick() {
        const mute = (event) => event.stopImmediatePropagation();
        document.addEventListener("click", mute, { capture: true, once: true });
        setTimeout(() => document.removeEventListener("click", mute, { capture: true }), 0);
    }

    /** Values drawn on as the pointer moves (drawsValues). */
    function moveDrawing(event) {
        const on = drawnOn();
        const before = columnKeys.indexOf(drawing.at);
        const start = columnKeys.indexOf(drawing.start);
        if (on === null || before < 0 || start < 0) {
            endDrawing();
            return;
        }
        const column = drawnInto(on.track, before, event.clientX);
        const moved = drawing.y - event.clientY;
        if (!drawing.isMoving && column === start && (!drawing.isAmount || Math.abs(moved) < AMOUNT_FROM)) return;
        drawing.isMoving = true;
        if (drawing.isAmount) {
            const { min, max, step } = on.lane.entry;
            // back where it started is as it was, off the steps or not
            const to = Math.abs(moved) < AMOUNT_FROM ? drawing.from.value : nearestStep(drawing.from.value + (moved * (max - min)) / AMOUNT_DRAG, step, min, max);
            drawing.to = { ...drawing.from, value: to };
        } else drawing.drawn.clear();
        // every section passed since, or, of a value that is no amount, every one from where it started
        const [first, last] = [drawing.isAmount ? before : start, column].sort((a, b) => a - b);
        for (let c = first; c <= last; c++) if (!drawing.isAmount || c !== before || column === before) drawing.drawn.set(columnKeys[c], drawing.to);
        drawing.at = columnKeys[column];
        showDrawing();
    }

    /** What is drawn set, as one change, where it changes anything: one section's as its row sets it, more of them together (putDrawn). */
    function releaseDrawing() {
        const { key, isEnergy, isMoving, start } = drawing;
        const lane = valueLaneList.find((x) => x.key === key);
        const column = columnKeys.indexOf(start);
        const { edits, same, refused } = isMoving && lane !== undefined ? drawnEdits(lane) : { edits: [], same: [], refused: null };
        const isOver = drawing.drawn.size > 1 && !drawing.isAmount;
        endDrawing();
        if (!isMoving) return;
        muteClick();
        if (lane === undefined || column < 0) return;
        const at = edits.length === 1 ? edits[0].column : column;
        if (isEnergy) focusGrid({ row: 0, column: at + 1 });
        else if (edits.length > 0) focusValue({ key, column: at });
        revealRow(key, at);
        if (edits.length === 0) {
            if (refused !== null) tell(`${lane.name}: nothing set. ${refused}.`);
            else if (isOver) tell(same.length > 1 ? `${lane.name}: ${valueText(key, same[0].value, column)} there already.` : `${lane.name}: nothing to set there, it does not play.`);
        } else if (edits.length > 1 || refused !== null) putDrawn(lane, edits, refused);
        else if (startOf(lane, at) !== undefined) putStart(lane.points, pointsTarget(lane.points, at), edits[0].value.option);
        else putLaneValue(laneAddress(lane, at), lane, edits[0].value);
    }

    /**
     *     A lane's values set in several sections as one change, each at its lane's address (laneAddress), or, where a choice
     *     point starts the section, in that point, which is heard; its message the first and the last of them, and its note
     *     why one is left out, and that a value one section has every time is set in each.
     */
    function putDrawn(lane, edits, refused) {
        let [sets, points] = [getSets(), getPoints()];
        const everywhere = new Set();
        for (const { column, value } of edits) {
            if (startOf(lane, column) !== undefined) {
                const target = targetAt(lane.points, column, appearanceOf(song.view.appearances[column]));
                const start = startIn(target.points);
                points = withSet(points, listOf(lane.points, target, [...target.points.filter((x) => x !== start), { ...start, value: value.option }]));
                continue;
            }
            const address = laneAddress(lane, column);
            if (address.isEveryOnly === true) everywhere.add(sectionWord(sectionOf(address.section).role ?? address.role));
            sets = withSet(sets, setOf({ section: address.section, choice: lane.entry.name, option: value.option, value: value.value, role: address.role }, address.at));
        }
        const texts = new Set(edits.map((x) => valueText(lane.key, x.value, x.column)));
        const [first, last] = [columnNames[edits[0].column], columnNames[edits.at(-1).column]];
        const where = edits.length === 1 ? `in ${first}` : `from ${first} to ${last}`;
        const notes = [refused === null ? null : `${refused}.`, everywhere.size === 0 ? null : `Set in every ${listedWords([...everywhere])}, as it cannot differ between them.`].filter((x) => x !== null);
        commit({ form: getForm(), takes: getTakes(), sets, points }, {
            message: `${lane.name} ${where}: ${texts.size === 1 ? [...texts][0] : `drawn in ${edits.length} sections`}, overridden.`,
            note: notes.length === 0 ? undefined : notes.join(" "), target: columnKeys[edits[0].column], targets: edits.map((x) => columnKeys[x.column]),
        });
    }

    document.addEventListener("pointermove", (event) => {
        if (drawing !== null || curve !== null) drawTo(event);
    });
    // and as a wheel scrolls the lanes under it
    scroller.addEventListener("scroll", () => {
        if (drawing !== null || curve !== null) drawTo(drawnBy);
    });
    document.addEventListener("pointerup", () => {
        if (drawing !== null) releaseDrawing();
        else if (curve !== null) releaseCurve();
    });
    document.addEventListener("pointercancel", endDrawing);
    document.addEventListener("keydown", (event) => {
        if (event.key !== "Escape" || !(drawing?.isMoving === true || curve?.isMoving === true)) return;
        event.preventDefault();
        event.stopPropagation();
        endDrawing();
        document.addEventListener("pointerup", muteClick, { capture: true, once: true });
    }, true);

    // --- a curve drawn on a playing lane (daw §5, Drawing) -----------------------------------------------------------------

    // a curve drawn by a mouse: its lane's key, where it was pressed, its path so far, each { at, value } at a time in the
    // song, in their order, the last one's time, whether it has moved, and its mark; null for none
    let curve = null;

    /** A playing lane's shown row's track and its height; null where it is not shown. */
    function curveOn() {
        const lane = shownLanes.find((x) => x.key === curve.key);
        const track = lane === undefined ? null : grid.querySelector(`[role=row][data-key="${CSS.escape(curve.key)}"] .map-track`);
        return track === null ? null : { lane, track, height: track.clientHeight };
    }

    /** A playing lane's cell made one a mouse draws a curve from, where its lane takes points: on its adjustment's axis, along the song, set as points on its release. */
    function drawsCurve(cell, lane) {
        focusInPlace(cell);
        cell.addEventListener("pointerdown", (event) => {
            if (event.button !== 0 || event.pointerType === "touch" || event.target.closest(".map-playing-handle") !== null) return;
            curve = { key: lane.key, x: event.clientX, y: event.clientY, path: [], last: null, isMoving: false, mark: html("div", "map-curve") };
            drawnBy = event;
            addToCurve(event);
        });
    }

    /** Where the pointer is added to the curve, in place of what was drawn between it and where it was. */
    function addToCurve(event) {
        const { lane, track, height } = curveOn();
        const at = timeAlong(track, { clientX: heldInSight(event.clientX) });
        const value = adjustmentAtY(lane.entry, height, event.clientY - track.getBoundingClientRect().top, event.ctrlKey || event.metaKey);
        const [low, high] = [Math.min(at, curve.last ?? at), Math.max(at, curve.last ?? at)];
        const kept = curve.path.filter((x) => x.at < low - 1e-6 || x.at > high + 1e-6 || (x.at === curve.last && at !== curve.last));
        curve.path = [...kept, { at, value }].sort((a, b) => a.at - b.at);
        curve.last = at;
    }

    function moveCurve(event) {
        if (!curve.isMoving && Math.hypot(event.clientX - curve.x, event.clientY - curve.y) < AMOUNT_FROM) return;
        if (curveOn() === null) {
            endDrawing();
            return;
        }
        curve.isMoving = true;
        addToCurve(event);
        showCurve();
    }

    /** Draws the curve so far, and its adjustment where the pointer is in words. */
    function showCurve() {
        if (curve?.isMoving !== true) return;
        const on = curveOn();
        if (on === null) return;
        const { lane, track, height } = on;
        const { seconds } = song.view;
        const points = curve.path.map((x) => `${((DRAWN_WIDTH * x.at) / seconds).toFixed(1)},${adjustmentY(lane.entry, height, x.value).toFixed(1)}`).join(" ");
        curve.mark.innerHTML = `<svg viewBox="0 0 ${DRAWN_WIDTH} ${height}" preserveAspectRatio="none" aria-hidden="true"><polyline points="${points}" /></svg>`;
        const now = curve.path.find((x) => x.at === curve.last);
        const said = html("span", "map-amount-value", adjustmentText(lane.entry, now.value));
        said.style.top = `${adjustmentY(lane.entry, height, now.value)}px`;
        curve.mark.append(said);
        track.append(curve.mark);
        sayAtPointer(said);
    }

    /**
     *     The curve being drawn moved along as the song is made again, from its view <paramref name="before" />: each of its
     *     times at the same share of the same section; let go of where the sections are others.
     */
    function moveCurveInto(before, isSameSections) {
        if (curve === null) return;
        if (!isSameSections) {
            endDrawing();
            return;
        }
        const joins = ({ appearances, seconds }) => [0, ...appearances.map((x) => x.start), appearances.at(-1).end, seconds];
        const [was, is] = [joins(before), joins(song.view)];
        const moved = (at) => {
            const i = Math.min(Math.max(was.findLastIndex((x) => x <= at), 0), was.length - 2);
            return is[i] + (was[i + 1] > was[i] ? (at - was[i]) / (was[i + 1] - was[i]) : 0) * (is[i + 1] - is[i]);
        };
        curve.path = curve.path.map((x) => ({ ...x, at: moved(x.at) }));
        curve.last = moved(curve.last);
    }

    /** The curve's adjustment at a time, in a straight line on the lane's axis between where the pointer was; held at its ends. */
    function curveAt(path, entry, at) {
        const after = path.findIndex((x) => x.at >= at - 1e-6);
        if (after <= 0) return path.at(after < 0 ? -1 : 0).value;
        const [a, b] = [path[after - 1], path[after]];
        const share = (at - a.at) / (b.at - a.at);
        return entry.join === "multiply" ? a.value * (b.value / a.value) ** share : a.value + (b.value - a.value) * share;
    }

    /** As few of a curve's points as keep it within CURVE_WITHIN of its axis, its first and its last among them, by the farthest from the line between them. */
    function fewestPoints(points, entry) {
        if (points.length < 3) return points;
        const y = (x) => adjustmentY(entry, 100, x);
        const [first, last] = [points[0], points.at(-1)];
        const off = points.map((x) => Math.abs(y(x.value) - (y(first.value) + ((y(last.value) - y(first.value)) * (x.at - first.at)) / (last.at - first.at))));
        const far = off.indexOf(Math.max(...off));
        return off[far] <= CURVE_WITHIN ? [first, last] : [...fewestPoints(points.slice(0, far + 1), entry), ...fewestPoints(points.slice(far), entry).slice(1)];
    }

    /**
     *     A curve's points in a column of its lane, { points, drawn }: its adjustment at each beat it passes, as few as keep its
     *     shape, each gliding from the one before, the first stepping to it; the column's own points under it gone, and what
     *     plays before and after it in the column as it was: a glide it cuts into held to the beat before it, and what was in
     *     force at the beat after it put back. Null where it passes no beat of the column.
     */
    function curvePoints(lane, column, path) {
        const place = pointsPlace(column);
        const [from, to] = [Math.max(path[0].at, place.start), Math.min(path.at(-1).at, place.end)];
        if (to < from) return null;
        const places = Array.from({ length: place.barCount }, (_, bar) => pointGrid(lane, place, bar, false).map((x) => pointAt(bar, x))).flat()
            .map((x) => ({ ...x, at: pointSeconds(place, x) })).filter((x) => x.at < place.end - 1e-6);
        const near = (time) => places.reduce((a, b) => (Math.abs(b.at - time) < Math.abs(a.at - time) ? b : a), places[0]);
        const [first, last] = [near(from), near(to)];
        if (first === undefined) return null;
        const passed = places.filter((x) => x.at >= first.at && x.at <= last.at).map((x) => ({ ...x, value: roundedAdjustment(lane.entry, curveAt(path, lane.entry, x.at)) }));
        const drawn = fewestPoints(passed, lane.entry).map((x, i) => ({ ...x, glide: i > 0 }));
        const playing = placedPoints(lane, place, listAt(lane, column).list);
        const next = path.at(-1).at < place.end - 1e-6 ? places.find((x) => x.at > last.at + 1e-6) : undefined;
        const back = next === undefined || playing.some((x) => isSamePlace(x, next)) ? [] : [{ ...next, value: roundedAdjustment(lane.entry, adjustmentAt(lane.entry, place.start, playing, next.at)), glide: false }];
        const before = places.findLast((x) => x.at < first.at - 1e-6);
        const isCut = before !== undefined && playing.find((x) => x.at >= first.at - 1e-6)?.glide === true && !playing.some((x) => x.at >= before.at - 1e-6 && x.at < first.at - 1e-6);
        const kept = isCut ? [{ ...before, value: roundedAdjustment(lane.entry, adjustmentAt(lane.entry, place.start, playing, before.at)), glide: true }] : [];
        const isUnder = (point) => playing.some((x) => isSamePlace(x, point) && x.at >= first.at - 1e-6 && x.at <= last.at + 1e-6);
        return { isUnder, points: [...kept, ...drawn, ...back].map(({ bar, beat, value, glide }) => ({ bar, beat, value, glide })), drawn };
    }

    /** A curve let go of set as its lane's points, a list for each section it passes, as one change; a section its part rests in, or that takes none, passed over. */
    function releaseCurve() {
        const { path, isMoving } = curve;
        const on = curveOn();
        endDrawing();
        if (!isMoving) return;
        muteClick();
        if (on === null) return;
        const { lane } = on;
        const columns = Array.from({ length: endingColumn() + 2 }, (_, i) => i - 1)
            .filter((c) => noPointsWhy(lane, c) === null && (lane.part === null || c < 0 || c === endingColumn() || song.view.appearances[c].plays.includes(lane.part)))
            .map((column) => ({ column, made: curvePoints(lane, column, path) })).filter((x) => x.made !== null);
        if (columns.length === 0) {
            tell(`${lane.name}: no points here`);
            return;
        }
        let points = getPoints();
        let count = 0;
        const copied = [];
        for (const { column, made } of columns) {
            const isBracket = column < 0 || column === endingColumn();
            // each section's own, as a value drawn sets it at This
            const target = isBracket ? pointsTarget(lane, column) : targetAt(lane, column, appearanceOf(song.view.appearances[column]));
            points = withSet(points, listOf(lane, target, [...target.points.filter((x) => !made.isUnder(x)), ...made.points]));
            count += made.drawn.length;
            if (target.isCopied) copied.push(columnNames[column]);
        }
        const [first, last] = [columns[0].column, columns.at(-1).column];
        focusValue({ key: lane.key, column: first });
        markPoint(null);
        commit({ form: getForm(), takes: getTakes(), points }, {
            message: `${lane.name} ${first === last ? `in ${laneColumnName(first)}` : `from ${laneColumnName(first)} to ${laneColumnName(last)}`}: drawn, ${pointsCount(count)}.`,
            note: copied.length === 0 ? undefined : `${capitalised(listedWords(copied))}: points set here only.`, target: columnKeys[nearestColumn(first)], targets: columns.map((x) => columnKeys[nearestColumn(x.column)]),
        });
    }

    /** An amount's step line along its lane, a step for each appearance that has a value, between its least and its most, joined where they meet; along the middle where the two are one. */
    function stepLine(entry, steps) {
        const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
        svg.setAttribute("viewBox", "0 0 1000 100");
        svg.setAttribute("preserveAspectRatio", "none");
        svg.setAttribute("aria-hidden", "true");
        svg.classList.add("map-value-line");
        const { appearances, seconds } = song.view;
        const y = (value) => amountY(entry, value).toFixed(1);
        const x = (time) => ((1000 * time) / seconds).toFixed(1);
        const path = steps.map(({ c, value }, i) => {
            const { start, end } = appearances[c];
            return i > 0 && steps[i - 1].c === c - 1 ? `V${y(value)}H${x(end)}` : `M${x(start)} ${y(value)}H${x(end)}`;
        }).join("");
        svg.innerHTML = `<path d="${path}" />`;
        return svg;
    }

    /**
     *     A playing lane (daw §5, Drawn), <paramref name="height" /> pixels tall: its head, its label and its value at the
     *     playhead or the cursor (showLaneValues), its name the part's and the entry's, "Bass velocity", what it is or why it
     *     takes no points its description, its bottom edge a handle that makes it taller (resizeEdge); its track the lane's
     *     drawing (playingDrawing) and a cell for the intro, each appearance and the ending, each named by the range it plays
     *     there, "Bass velocity in the bridge: 64–80 MIDI, 2 points", "rests" where the part rests, with a dotted line along it,
     *     and the handles of your points in it (pointHandle). A click on a cell puts the cursor at the nearest beat (daw §1),
     *     focus on the cell, which selects it and no point; a double click adds a point there (addPoint).
     */
    function playingRow(lane, height) {
        const description = laneDescription(lane);
        const head = html("div", "map-lane-head map-value-head map-playing-head");
        head.setAttribute("role", "rowheader");
        head.setAttribute("aria-label", lane.name);
        head.title = `${lane.name}: ${description}`;
        const about = html("span", null, description);
        about.id = `map-lane-about-${++laneIds}`;
        about.hidden = true;
        head.setAttribute("aria-describedby", about.id);
        const value = html("span", "map-playing-value");
        head.append(html("span", "map-playing-label", lane.label), value, about, resizeEdge(lane, height));
        playingHeads.push({ lane, value });
        const track = html("div", "map-track");
        track.style.height = `${height}px`;
        const appearances = laneAppearances();
        const cells = [-1, ...appearances.keys(), appearances.length].map((column) => {
            const cell = html("div", "map-playing-cell");
            cell.setAttribute("role", "gridcell");
            cell.setAttribute("aria-selected", "false");
            cell.tabIndex = -1;
            cell.dataset.column = String(column);
            const span = laneSpan(column);
            placeCell(cell, span, column);
            const isEdge = column < 0 || column === appearances.length;
            if (isEdge) cell.dataset.place = column < 0 ? "intro" : "ending";
            const rests = !isEdge && lane.part !== null && !appearances[column].plays.includes(lane.part);
            if (rests) cell.classList.add("is-empty");
            // your points there, the list it plays, its own filled and its section's for every appearance hollow, a bracket's its own
            const listed = noPointsWhy(lane, column) !== null ? null : listAt(lane, column);
            const points = listed === null ? [] : placedPoints(lane, pointsPlace(column), listed.list);
            for (const point of points) cell.append(pointHandle(lane, column, point, listed.isOwn, height));
            const count = points.length === 0 ? "" : `, ${pointsCount(points.length)}`;
            const name = `${lane.name} in ${laneColumnName(column)}: ${rests ? "rests" : rangeText(lane.entry, stepsWithin(lane.steps, span.start, span.end))}${count}`;
            cell.setAttribute("aria-label", name);
            cell.title = rests || noPointsWhy(lane, column) !== null ? name : `${name}. Drag to draw it, double-click to add a point, or click for its row`;
            if (noPointsWhy(lane, column) === null && !rests) drawsCurve(cell, lane);
            cell.addEventListener("click", (event) => {
                if (event.target.closest(".map-playing-handle") !== null) return;
                pressLaneCell(lane.key, column);
                markPoint(null);
                tellBelow(lane.name, column, () => pressLaneCell(lane.key, column));
                placeAt(nearestBeat(timeAlong(track, event)), event);
            });
            cell.addEventListener("dblclick", (event) => {
                if (event.target.closest(".map-playing-handle") === null) addPoint(lane, column, timeAlong(track, event), event.shiftKey);
            });
            return cell;
        });
        segments.push(cells);
        track.append(playingDrawing(lane, height), ...cells);
        const row = html("div", "map-lane map-playing-lane");
        row.setAttribute("role", "row");
        row.dataset.key = lane.key;
        if (!takesPoints(lane)) row.classList.add("is-read-only");
        row.append(head, track);
        return row;
    }

    /** The time in the song under the pointer along a lane's track. */
    function timeAlong(track, event) {
        const box = track.getBoundingClientRect();
        return Math.min(Math.max((event.clientX - box.left) / box.width, 0), 1) * song.view.seconds;
    }

    /**
     *     The beat nearest a time in the song: its bar's meter as the file sets it, its count of beats, eighths in a /8 meter,
     *     placed evenly through the quarters the bar plays, as the Tempo lane's steps place them, a ritardando's beats longer
     *     as it slows.
     */
    function nearestBeat(seconds) {
        const { bars } = song.view;
        const bar = Math.max(bars.findLastIndex((x) => x <= seconds + 1e-6), 0);
        const [start, end] = [bars[bar], bars[bar + 1] ?? song.view.seconds];
        const meter = tempoChanges.findLast((x) => x.seconds <= start + 1e-6)?.meter;
        if (meter === undefined) throw new Error(`The song's file sets no meter by ${start} s.`);
        const tempo = tempoSteps();
        const beat = quartersBetween(tempo, start, end) / Number(meter.split("/")[0]);
        return Math.min(timeAfterQuarters(tempo, start, Math.round(quartersBetween(tempo, start, seconds) / beat) * beat), song.view.seconds);
    }

    /** The song's Tempo lane's steps, [seconds, BPM], which the view serves every song. */
    function tempoSteps() {
        const tempo = song.view.lanes.find((x) => x.name === "tempo" && x.part === null);
        if (tempo === undefined) throw new Error("The song serves no Tempo lane.");
        return tempo.steps;
    }

    /** A 16th's length in seconds at a time in the song, by its Tempo lane there. */
    function sixteenth(seconds) {
        const step = stepAt(tempoSteps(), seconds);
        if (step === undefined) throw new Error(`The song's Tempo lane has no value at ${seconds} s.`);
        return 15 / step[1];
    }

    /**
     *     A playing lane's drawing, once for the song at any scale, stretched along its track (daw §5, Drawn): its played value
     *     as a step line on its own scale, held for the song, a run of steps no farther apart than a 16th a line through them
     *     (playing.js linePath); a velocity's notes, its part's own take's, as stems on the same scale, in MIDI (its entry's
     *     mapping, the velocity's alone, says its value is MIDI); and a lane that takes points (takesPoints) the
     *     adjustment's axis, its none or ×1 along the middle, logarithmic for one that multiplies; where your points change it, the
     *     line as it would play without them, faint under it, on the same scale, and over it your points' adjustment on the axis
     *     (pointsPath). Where the part rests nothing but your points is drawn. Its scale
     *     on it, as data-low and data-high, which its points and a test read it by.
     */
    function playingDrawing(lane, height) {
        const { seconds } = song.view;
        const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
        svg.setAttribute("viewBox", `0 0 ${DRAWN_WIDTH} ${height}`);
        svg.setAttribute("preserveAspectRatio", "none");
        svg.setAttribute("aria-hidden", "true");
        svg.classList.add("map-playing-drawing");
        const notes = lane.entry.mapping == null || lane.part === null ? [] : rows.find((x) => x.part === lane.part)?.own ?? [];
        // the line as it would play without your points, where they change it, on the same scale, faint under it
        const unadjusted = lane.unadjusted ?? [];
        const scale = scaleOf(lane.steps, [...notes.map((x) => x.velocity), ...unadjusted.map((x) => x[1])], height);
        svg.dataset.low = String(scale.low);
        svg.dataset.high = String(scale.high);
        const x = (time) => ((DRAWN_WIDTH * time) / seconds).toFixed(1);
        // where it is drawn: the whole song but the appearances its part rests in
        const rests = lane.part === null ? [] : laneAppearances().filter((a) => !a.plays.includes(lane.part));
        let from = 0;
        const spans = [];
        for (const rest of rests) {
            if (rest.start > from) spans.push(`<rect x="${x(from)}" y="0" width="${x(rest.start - from)}" height="${height}" />`);
            from = Math.max(from, rest.end);
        }
        if (from < seconds) spans.push(`<rect x="${x(from)}" y="0" width="${x(seconds - from)}" height="${height}" />`);
        const clip = `map-lane-clip-${++laneIds}`;
        const axis = takesPoints(lane) ? adjustmentY(lane.entry, height, lane.entry.join === "multiply" ? 1 : 0) : null;
        if (axis !== null) svg.dataset.axis = lane.entry.join === "multiply" ? "log" : "linear";
        svg.innerHTML = `<defs><clipPath id="${clip}">${spans.join("")}</clipPath></defs>`
            + `<g clip-path="url(#${clip})">`
            + (axis === null ? "" : `<path class="map-playing-axis" d="M0 ${axis.toFixed(1)}H${DRAWN_WIDTH}" />`)
            + (notes.length === 0 ? "" : `<path class="map-playing-stems" d="${stemsPath(notes, scale, height, seconds)}" />`)
            + (unadjusted.length === 0 ? "" : `<path class="map-playing-unadjusted" d="${linePath(unadjusted, scale, height, seconds, sixteenth)}" />`)
            + `<path class="map-playing-line" d="${linePath(lane.steps, scale, height, seconds, sixteenth)}" /></g>`
            + (takesPoints(lane) ? `<path class="map-points-line" d="${pointsPath(lane.entry, pointSpans(lane), height, seconds)}" />` : "");
        return svg;
    }

    /**
     *     A playing lane's bottom edge, a handle that makes it taller or shorter (daw §5, Drawn), between 40 and 200 pixels: a
     *     drag, the lane following the pointer and drawn again when let go of, or ↑ ↓ by 8 pixels, Home and End to its least
     *     and most, once it has focus; the height kept in this browser (rmg.map.lanes's heights), said as "40 pixels".
     */
    function resizeEdge(lane, height) {
        const edge = html("div", "map-lane-resize");
        edge.setAttribute("role", "separator");
        edge.setAttribute("aria-orientation", "horizontal");
        edge.setAttribute("aria-label", `${lane.name}'s height`);
        edge.setAttribute("aria-valuemin", String(PLAYING_LOWEST));
        edge.setAttribute("aria-valuemax", String(PLAYING_HIGHEST));
        edge.tabIndex = -1;
        edge.title = "Drag to make the lane taller or shorter; Shift+↑ Shift+↓ on its cells";
        showHeight(edge, height);
        edge.addEventListener("pointerdown", (event) => {
            if (event.button !== 0) return;
            event.preventDefault();
            edge.focus({ preventScroll: true });
            edge.setPointerCapture(event.pointerId);
            const now = Number(edge.getAttribute("aria-valuenow"));
            resizing = { key: lane.key, from: now, y: event.clientY, height: now };
        });
        edge.addEventListener("pointermove", (event) => {
            if (resizing?.key !== lane.key) return;
            resizing.height = Math.round(Math.min(Math.max(resizing.from + event.clientY - resizing.y, PLAYING_LOWEST), PLAYING_HIGHEST));
            resizeLane(lane, resizing.height, false);
        });
        const release = () => {
            if (resizing?.key !== lane.key) return;
            const { height: to } = resizing;
            resizing = null;
            resizeLane(lane, to, true);
        };
        edge.addEventListener("pointerup", release);
        edge.addEventListener("pointercancel", release);
        edge.addEventListener("keydown", (event) => {
            const now = Number(edge.getAttribute("aria-valuenow"));
            const to = { ArrowUp: now - LANE_HEIGHT_STEP, ArrowDown: now + LANE_HEIGHT_STEP, Home: PLAYING_LOWEST, End: PLAYING_HIGHEST }[event.key];
            if (to === undefined || event.altKey || event.ctrlKey || event.metaKey) return;
            event.preventDefault();
            event.stopPropagation();
            resizeLane(lane, Math.min(Math.max(to, PLAYING_LOWEST), PLAYING_HIGHEST), true);
        });
        return edge;
    }

    /** A resize edge's value, its lane's height, said as "40 pixels". */
    function showHeight(edge, height) {
        edge.setAttribute("aria-valuenow", String(height));
        edge.setAttribute("aria-valuetext", `${height} pixels`);
    }

    /**
     *     A playing lane made <paramref name="height" /> pixels tall in place, its drawing stretched; where it is
     *     <paramref name="isKept" />, drawn again at it and the height kept in this browser.
     */
    function resizeLane(lane, height, isKept) {
        const row = [...grid.querySelectorAll(".map-playing-lane")].find((x) => x.dataset.key === lane.key);
        if (row === undefined) return;
        const track = row.querySelector(".map-track");
        track.style.height = `${height}px`;
        showHeight(row.querySelector(".map-lane-resize"), height);
        for (const handle of row.querySelectorAll(".map-playing-handle")) handle.style.top = `${adjustmentY(lane.entry, height, Number(handle.dataset.value))}px`;
        if (!isKept) return;
        track.querySelector(".map-playing-drawing").replaceWith(playingDrawing(lane, height));
        const kept = keptLanes(isLaneKey);
        localStorage.setItem(LANES_KEY, JSON.stringify({ ...kept, heights: { ...kept.heights, [lane.key]: height } }));
    }

    // --- a part's instrument's choice points (daw §5, Choice points) -----------------------------------------------------

    /**
     *     The lane a part's instrument's points are edited by, as a playing lane's are, { key, part, name, entry, reason, pairs },
     *     its key its value lane's, on which they are drawn, and its entry the one the server serves whose points are choices
     *     (sets.js isChoices). No playing lane itself: it has no steps.
     */
    function instrumentPoints(part) {
        const entry = servedLanes().find(isChoices);
        if (entry === undefined) throw new Error("The server serves no lane of choices, a part's instrument's.");
        const choice = instrumentChoice(part);
        return { key: choice, part, name: laneNameOf(entryOf(choice), null, part), entry, reason: null, pairs: null };
    }

    /** Whether a point is at its appearance's start, bar 1 beat 1. */
    const isAtStart = (point) => isSamePlace(point, { bar: 1, beat: 1 });

    /**
     *     The point of a list that gives its appearance an instrument from its start, which is what is heard there and the set
     *     under it is not, so that a segment and its row act on it (daw §5); none where it names the appearance's own.
     */
    const startIn = (points) => points.find((x) => isAtStart(x) && x.value !== OWN);

    /** The choice point a value lane's appearance starts on (startIn), of the list it plays; undefined for none, or a lane of none. */
    const startOf = (lane, column) => (lane.points === null || column < 0 || column >= endingColumn() ? undefined : startIn(cellPoints(lane.points, column)));

    /** A part's instrument in an appearance without its points, by its option: its set's or the song's, which a point back to the appearance's own plays (the view's own where a point at its start hides it). */
    function ownInstrument(lane, column) {
        const value = instrumentValueAt(column, lane.part);
        return (value?.own ?? value?.used)?.option ?? null;
    }

    /** The instrument a choice point's value plays in an appearance, by its option: its own, or the appearance's (ownInstrument). */
    const choiceSounds = (lane, value, column) => (value === OWN ? ownInstrument(lane, column) : value);

    /** What a point of a lane gives, in words: an adjustment, "+0.3"; or a choice's instrument, "Drawbar Organ", the appearance's own with what it plays there, "the section's instrument (Piano)", where a column is given. */
    function pointValueText(lane, value, column = null) {
        if (!isChoices(lane.entry)) return adjustmentText(lane.entry, value);
        if (value !== OWN) return instrumentLabel(value);
        const own = column === null ? null : ownInstrument(lane, column);
        return `the section's instrument${own === null ? "" : ` (${instrumentLabel(own)})`}`;
    }

    /**
     *     An appearance's choice points' instruments beside their ticks along its segment, each cut at the next one's, and the
     *     segment's own at the first; as a drag moves them too.
     */
    function showChoices(segment, lane, column, points) {
        const { start, end } = laneSpan(column);
        const along = (point) => (100 * (point.at - start)) / (end - start);
        const until = (i) => (points[i] === undefined ? "3px" : `calc(${100 - along(points[i])}% + 5px)`);
        for (const word of segment.querySelectorAll(".map-choice-word")) word.remove();
        const own = segment.querySelector(".map-value-word");
        if (own !== null) Object.assign(own.style, { width: "auto", right: until(0) });
        segment.append(...points.map((point, i) => {
            const word = html("span", "map-value-word map-choice-word");
            word.append(html("span", "map-value-text", instrumentLabel(choiceSounds(lane, point.value, column) ?? point.value)));
            word.setAttribute("aria-hidden", "true");
            Object.assign(word.style, { left: `calc(${along(point)}% + 4px)`, width: "auto", right: until(i + 1) });
            return word;
        }));
    }

    /** What the server noted of a point list the song plays, that it plays over a form or beside another part on its instrument, each { text, points, appearance }, its points' places at that appearance. */
    const listNotes = (list) => (song.view.edits?.overridden ?? [])
        .filter((x) => x.what === "note" && x.at !== undefined && x.section === list.section && x.choice === list.choice && isSameAppearance(x.appearance ?? null, appearanceOfEdit(list)))
        .map((x) => ({ text: capitalised(x.rule), points: x.at.points, appearance: x.at.appearance }));

    /**
     *     What came of a point list at a column that plays it, { left, notes }, each { text, points }: why points of it are not
     *     applied there and what they play over, by the appearance and the points the server gives each (LeftPoints, PointsAt),
     *     points null for the whole list (isToldOf).
     */
    function toldAt(list, column) {
        const left = pointsNotApplied(list);
        const isHere = (x) => x.appearance === null || x.appearance === column;
        return {
            left: left === null ? [] : left.at === null ? [{ text: left.reason, points: null }] : left.at.filter(isHere).map((x) => ({ text: x.reason, points: x.points })),
            notes: listNotes(list).filter(isHere),
        };
    }

    /** Whether what the server told of a list at an appearance (toldAt) is of a point of it. */
    const isToldOf = (told, point) => told.points === null || told.points.some((x) => isSamePlace(x, point));

    /** The instrument at an appearance's start written on the point there, in the list <paramref name="target" /> writes (targetAt), or that point removed, <paramref name="value" /> null; none selected. */
    function putStart(lane, target, value) {
        const start = startIn(target.points);
        const others = target.points.filter((x) => x !== start);
        if (value === null) putPoints(lane, target, others, start, "point removed", false);
        else putPoints(lane, target, [...others, { ...start, value }], { ...start, value }, "point changed", false);
    }

    // --- the playing lanes' points (daw §5, Points are sets, Editing with the mouse) -------------------------------------

    // a handle dragged: its lane, its column, its lane's height, its point as pressed and where it is now, where the pointer
    // was pressed, and whether it has moved; null for none
    let dragging = null;

    /** How far a handle is pressed and moved before it is dragged, in pixels. */
    const DRAG_FROM = 3;

    /** A number of a point's place as its list writes it, to four decimals, as few as it needs: a beat of "2.25". */
    const placeText = (value) => String(Number(value.toFixed(4)));

    /** A number of points in words: "a point", "3 points". */
    const pointsCount = (count) => (count === 1 ? "a point" : `${count} points`);

    /**
     *     Why a playing lane's cell takes no points, said where an edit is asked of it: a lane that takes none its description,
     *     "Melody legato: Read-only: …"; a bracket where the song plays none of its list, by the server's reason, "Tempo: the song
     *     has no intro now", "Melody velocity: the intro plays as the first section: its points are its", "Tempo: the hook intro
     *     plays its chorus's tempo"; a part's instrument's in either bracket, which no song plays a list of choices in; the
     *     swing's where the appearance's meter holds no pair, by the server's reason; null where it takes them.
     */
    function noPointsWhy(lane, column) {
        if (!takesPoints(lane)) return `${lane.name}: ${laneDescription(lane)}`;
        if (column >= 0 && column < endingColumn()) return lane.pairs?.[column + 1].length === 0 ? `${lane.name}: ${lane.noPairs}` : null;
        if (isChoices(lane.entry)) return `${lane.name}: ${laneColumnName(column)} takes no points, the sections do`;
        const why = lane.brackets[column < 0 ? "intro" : "ending"];
        if (why !== null) return `${lane.name}: ${why}`;
        return pointsPlace(column) === null ? `${lane.name}: the song has no ${column < 0 ? "intro" : "final chord"} now` : null;
    }

    /** What an edit at This says where it would leave an appearance that plays its section's every-appearance list with none of its own: "The 2nd chorus plays every chorus' points: remove them at Every". */
    const removeAtEvery = (column, role, section) => `${capitalised(columnNames[column])} plays ${possessive(reachOf(role, sectionOf(section).times))} points: remove them at Every`;

    /** A playing lane's point lists' choice: "lane.tempo", "lane.velocity.bass". */
    const choiceOfLane = (lane) => pointsChoice(lane.entry.name, lane.part);

    /** A point list's lane's key, a playing lane's, "lane:velocity:bass", or a list of choices' its value lane's; null for a list of no lane that takes points. */
    function listKey(list) {
        const lane = pointsLane(list.choice);
        if (lane === null) return null;
        return isChoices(lane.entry) ? instrumentChoice(lane.part) : laneKey(lane.entry.name, lane.part);
    }

    /** A point list's playing lane, { entry, part }, which every list the page keeps has, as it reads them by it (sets.js readSets). */
    function laneOfList(list) {
        const lane = pointsLane(list.choice);
        if (lane === null) throw new Error(`A point list of no lane served: ${list.choice}.`);
        return lane;
    }

    /** A point list's points, as its lane reads them, which every list the page keeps parses to (sets.js readSets). */
    function pointsOfList(list) {
        const points = pointsOf(list.option, laneOfList(list).entry);
        if (points === null) throw new Error(`A point list its lane does not read: ${list.choice} "${list.option}".`);
        return points;
    }

    /** A point list's lane in words, as its lane's name says it: "Bass velocity", "Tempo", "Chords' instrument". */
    function listLaneName(list) {
        const lane = laneOfList(list);
        if (isChoices(lane.entry)) return instrumentPoints(lane.part).name;
        if (lane.part === null) return lane.entry.label;
        const part = PART_NAMES[lane.part];
        if (part === undefined) throw new Error(`No name for the part ${lane.part}.`);
        return `${part} ${lowered(lane.entry.label)}`;
    }

    /** Where a point of an appearance plays, in seconds: its bar's start, its beat's quarters on, by the Tempo lane. */
    function pointSeconds(appearance, { bar, beat }) {
        const start = song.view.bars[appearance.firstBar + bar - 1] ?? appearance.end;
        return timeAfterQuarters(tempoSteps(), start, beat - 1);
    }

    /**
     *     A list's points as a lane draws them in an appearance, each { bar, beat, value, glide, at }, at, its seconds, in
     *     their order along it; those past their bar's end or the appearance's left out, as the song leaves them out.
     */
    function placedPoints(lane, appearance, list) {
        const points = list === undefined ? [] : pointsOfList(list);
        const fits = (point) => {
            if (point.bar > appearance.barCount) return false;
            const { start, end } = barSpan(song.view, appearance, point.bar - 1);
            return point.beat - 1 < quartersBetween(tempoSteps(), start, end) - 1e-6;
        };
        return points.filter(fits).map((x) => ({ ...x, at: pointSeconds(appearance, x) })).filter((x) => x.at < appearance.end - 1e-6).sort((a, b) => a.at - b.at);
    }

    /**
     *     The list a playing lane plays at an appearance's column (daw §5, Addressing), { list, isOwn }: its own, else its
     *     section's for every appearance, undefined for none; isOwn where it is its own, or its section plays once; a bracket's
     *     its one list, its own.
     */
    function listAt(lane, column) {
        const choice = choiceOfLane(lane);
        // a bracket's one list, its own
        if (column < 0 || column >= endingColumn()) {
            const place = pointsPlace(column);
            return { list: place === null ? undefined : bracketListAt(getPoints(), place.bracket, choice), isOwn: true };
        }
        const appearance = song.view.appearances[column];
        const own = setAt(getPoints(), appearance.section, choice, null, appearanceOf(appearance));
        return { list: own ?? setAt(getPoints(), appearance.section, choice), isOwn: own !== undefined || sectionOf(appearance.section).times < 2 };
    }

    /** Each appearance's points along a playing lane, and each bracket's, { start, end, points }, <paramref name="moved" />'s column's its points given, as a drag shows them. */
    const pointSpans = (lane, moved = null) => [-1, ...laneAppearances().keys(), endingColumn()].filter((column) => noPointsWhy(lane, column) === null)
        .map((column) => ({ column, place: pointsPlace(column) })).map(({ column, place }) => ({
            start: place.start, end: place.end, points: moved?.column === column ? moved.points : placedPoints(lane, place, listAt(lane, column).list),
        }));

    /**
     *     Which list an edit of a lane's points at a column writes (daw §5, Which list an edit writes): the appearance's own
     *     where it has one, whatever the selection's switch; else its section's for every appearance at Every, and at This a
     *     new one of its own, copied from its section's where it plays that; the one list of a section that plays once. Its
     *     address, { section, role, column, at }, its points as they are, and whether they are copied from every appearance's; a
     *     bracket's its one list, by its bracket, { bracket, column }.
     */
    function pointsTarget(lane, column) {
        const choice = choiceOfLane(lane);
        if (column < 0 || column >= endingColumn()) {
            const { bracket } = pointsPlace(column);
            const list = bracketListAt(getPoints(), bracket, choice);
            return { bracket, column, at: null, points: list === undefined ? [] : pointsOfList(list), isCopied: false };
        }
        const appearance = song.view.appearances[column];
        const isOwn = setAt(getPoints(), appearance.section, choice, null, appearanceOf(appearance)) !== undefined;
        return targetAt(lane, column, !isOwn && selected?.reach === "every" && selected.lane === lane.key ? null : appearanceOf(appearance));
    }

    /**
     *     The list an edit writes at an appearance (pointsTarget): its own, or <paramref name="at" /> null its section's for every
     *     appearance, the one list of a section that plays once; and the points it starts from.
     */
    function targetAt(lane, column, at) {
        const choice = choiceOfLane(lane);
        const appearance = song.view.appearances[column];
        const isEvery = at === null || sectionOf(appearance.section).times < 2;
        const own = isEvery ? undefined : setAt(getPoints(), appearance.section, choice, null, at);
        const every = setAt(getPoints(), appearance.section, choice);
        const from = own ?? every;
        return {
            section: appearance.section, role: appearance.role, column, at: isEvery ? null : at, points: from === undefined ? [] : pointsOfList(from),
            isCopied: !isEvery && own === undefined && every !== undefined,
        };
    }

    /** A lane's points as the list an edit writes (pointsTarget, targetAt), <paramref name="points" /> its points, none the list to take out. */
    function listOf(lane, target, points) {
        const [choice, option] = [choiceOfLane(lane), points.length === 0 ? null : pointsOption(points, lane.entry)];
        return target.bracket !== undefined ? bracketListOf(target.bracket, choice, option) : setOf({ section: target.section, choice, option, value: null, role: target.role }, target.at);
    }

    /**
     *     A lane's points written as one change (pointsTarget), the list with <paramref name="points" />, none taking it out,
     *     its message naming the point and what was done to it, its bar within its appearance, "Bass velocity in the bridge,
     *     bar 3 beat 1: +0.3, point added", and where it copied its section's list for every appearance, saying so ("The 2nd
     *     chorus: its own points, from every chorus's."); <paramref name="point" /> selected where it is kept.
     */
    function putPoints(lane, target, points, point, said, isKept = true) {
        // the last point of the section's list for every appearance taken out at This: no list of its own is empty
        if (points.length === 0 && target.isCopied) {
            tell(removeAtEvery(target.column, target.role, target.section));
            return;
        }
        const isBracket = target.bracket !== undefined;
        const list = listOf(lane, target, points);
        const next = points.length === 0 ? withoutSets(getPoints(), [list]) : withSet(getPoints(), list);
        const where = isBracket ? bracketWords(target.bracket) : setWhere(target.section, target.role, target.at);
        const note = target.isCopied ? `${capitalised(columnNames[target.column])}: points set here only, copied from ${possessive(reachOf(target.role, sectionOf(target.section).times))}.` : undefined;
        markPoint(isKept ? point : null);
        commit({ form: getForm(), takes: getTakes(), points: next }, {
            message: `${lane.name} in ${where}, bar ${point.bar} beat ${placeText(point.beat)}: ${pointValueText(lane, point.value, target.column)}, ${said}.`,
            note, target: isBracket ? null : columnKeys[target.column] ?? null, section: target.section, part: lane.part, at: target.at,
        });
    }

    /**
     *     The place nearest a time in an appearance a lane's point is put at (daw §5), of those its bars give (pointGrid), written
     *     in quarters from 1; within the appearance, a place at a bar's end its next bar's first, the appearance's last bar's last
     *     at most.
     */
    function pointPlace(lane, appearance, seconds, isFine) {
        const { bars } = song.view;
        let bar = 0;
        while (bar + 1 < appearance.barCount && bars[appearance.firstBar + bar + 1] <= seconds + 1e-6) bar++;
        // the bar's places and those of the bars beside it, the later of two as near
        const far = (at) => Math.abs(quartersBetween(tempoSteps(), Math.min(at, seconds), Math.max(at, seconds)));
        const near = [bar - 1, bar, bar + 1].filter((x) => x >= 0 && x < appearance.barCount)
            .flatMap((x) => pointGrid(lane, appearance, x, isFine).map((quarters) => pointAt(x, quarters)))
            .map((place) => ({ place, far: far(pointSeconds(appearance, place)) }));
        return near.reduce((a, b) => (b.far <= a.far + 1e-6 ? b : a)).place;
    }

    /** A bar of an appearance, from 0, and how far into it, in quarters, as a point's place, { bar, beat }, both from 1. */
    const pointAt = (bar, quarters) => ({ bar: bar + 1, beat: Number((quarters + 1).toFixed(4)) });

    /**
     *     Where a lane's points may be placed in a bar of an appearance, from 0 (daw §5), in quarters from its start: its beats,
     *     the meter's, eighths in a /8 meter, or with <paramref name="isFine" /> (Shift) its 16ths; the swing's the starts of its
     *     pairs, each swung as one (the server's LaneView.Pairs).
     */
    function pointGrid(lane, appearance, bar, isFine) {
        const { start, end } = barSpan(song.view, appearance, bar);
        const meter = tempoChanges.findLast((x) => x.seconds <= start + 1e-6)?.meter;
        if (meter === undefined) throw new Error(`The song's file sets no meter by ${start} s.`);
        const length = quartersBetween(tempoSteps(), start, end);
        const { pairs } = lane;
        if (pairs !== null) {
            const swung = appearance.bracket === "intro" ? pairs[0] : appearance.bracket === "ending" ? pairs.at(-1) : pairs[song.view.appearances.indexOf(appearance) + 1];
            return swung.filter((x) => x < length - 0.01);
        }
        const grid = isFine ? 0.25 : length / Number(meter.split("/")[0]);
        return Array.from({ length: Math.max(1, Math.ceil(length / grid - 0.01)) }, (_, i) => i * grid);
    }

    /**
     *     A point of a cell edited, in the list an edit writes there (pointsTarget), as one change said <paramref name="said" />:
     *     <paramref name="edit" /> makes the list's points, { points, point }, the point then selected, none (null) for one
     *     removed; where the point is not in that list, said so, nothing changed, and false.
     */
    function editPoint(lane, column, point, edit, said) {
        const target = pointsTarget(lane, column);
        if (!target.points.some((x) => isSamePlace(x, point))) {
            tell("This point is not in the list your edits write here");
            return false;
        }
        const { points, point: kept } = edit(target.points);
        putPoints(lane, target, points, kept ?? point, said, kept !== null);
        return true;
    }

    /**
     *     A point's handle in its cell (daw §5, The points): at its place along the appearance and its adjustment on the lane's
     *     axis, filled where the list is the appearance's own and hollow where it is its section's for every appearance, its
     *     title its bar, beat and adjustment and the played value there, "Bar 3 beat 1: ×0.90 (100 BPM here)". A press
     *     focuses its cell and selects it, placing no cursor, and a drag moves it (pressHandle); a double click removes it.
     *     A choice point's a tick across its lane, of no height, its title the instrument from there. Either's title says why the
     *     song left the point out, or what it plays it over (toldAt).
     */
    function pointHandle(lane, column, point, isOwn, height) {
        const handle = html("div", `map-playing-handle${isOwn ? "" : " is-hollow"}${isChoices(lane.entry) ? " is-choice" : ""}`);
        handle.setAttribute("aria-hidden", "true");
        const { left, notes } = toldAt(listAt(lane, column).list, column);
        const of = (told) => told.filter((x) => isToldOf(x, point)).map((x) => x.text);
        handle.dataset.column = String(column);
        handle.dataset.told = [...of(left).map((x) => `Not applied: ${x}`), ...of(notes)].map((x) => ` · ${x}`).join("");
        showHandle(handle, lane, laneSpan(column), point, height);
        handle.addEventListener("pointerdown", (event) => pressHandle(event, lane, column, point, handle, height));
        handle.addEventListener("pointermove", (event) => dragHandle(event, handle));
        handle.addEventListener("pointerup", () => releaseHandle(handle));
        handle.addEventListener("lostpointercapture", () => {
            if (dragging?.handle === handle) cancelDrag();
        });
        handle.addEventListener("dblclick", (event) => {
            event.stopPropagation();
            removePoint(lane, column, point);
        });
        return handle;
    }

    /** A handle at a point's place and adjustment along its cell's span, { start, end }, its title saying them and the played value there. */
    function showHandle(handle, lane, span, point, height) {
        handle.dataset.bar = String(point.bar);
        handle.dataset.beat = placeText(point.beat);
        handle.dataset.value = String(point.value);
        handle.style.left = `${(100 * (point.at - span.start)) / (span.end - span.start)}%`;
        if (isChoices(lane.entry)) {
            handle.title = `Bar ${point.bar} beat ${placeText(point.beat)}: ${pointValueText(lane, point.value, Number(handle.dataset.column))} from here${handle.dataset.told}`;
            return;
        }
        handle.style.top = `${adjustmentY(lane.entry, height, point.value)}px`;
        // the step the point itself makes, served to the millisecond, so a hair after its place reckoned here
        const played = stepAt(lane.steps, point.at + AT_EDGE);
        handle.title = `Bar ${point.bar} beat ${placeText(point.beat)}: ${adjustmentText(lane.entry, point.value)}${played === undefined ? "" : ` (${laneValueText(lane.entry, played[1])} here)`}`
            + `${point.glide ? ", gliding to it" : ""}${handle.dataset.told}`;
    }

    /** A point selected with its lane's cell, by its bar and beat, kept with the selection (daw §5); none, null, clearing it. */
    function markPoint(point) {
        if (selected === null) return;
        selected = { ...selected, point: point === null ? undefined : { bar: point.bar, beat: point.beat } };
        markSelectedPoint();
    }

    /** The selected point's handle marked, where its lane and its cell are shown, and its line in the Playing block; any other's not. */
    function markSelectedPoint() {
        for (const handle of grid.querySelectorAll(".map-playing-handle.is-selected")) handle.classList.remove("is-selected");
        for (const line of selectedPanel.querySelectorAll(".map-point-line")) line.classList.toggle("is-selected", isSelectedPoint(line.dataset));
        if (selected?.point === undefined || selected.lane === undefined) return;
        const cell = cellOf(shownLanes.findIndex((x) => x.key === selected.lane), selected.laneColumn ?? selected.column);
        const handle = [...(cell?.querySelectorAll(".map-playing-handle") ?? [])].find((x) => isSamePlace({ bar: Number(x.dataset.bar), beat: Number(x.dataset.beat) }, selected.point));
        handle?.classList.add("is-selected");
    }

    /** Whether a place, { bar, beat } as numbers or their text, is the selected point's. */
    const isSelectedPoint = ({ bar, beat }) => selected?.point !== undefined && isSamePlace({ bar: Number(bar), beat: Number(beat) }, selected.point);

    /** The point selected in a playing lane's cell, as its lane plays it there; null where none is, or the selection is another cell's. */
    function selectedPoint(lane, column) {
        if (selected?.point === undefined || selected.lane !== lane.key || (selected.laneColumn ?? selected.column) !== column) return null;
        return cellPoints(lane, column).find((x) => isSamePlace(x, selected.point)) ?? null;
    }

    /** A press on a handle: focus on its cell, which selects it, the point selected, no cursor placed; held, it is dragged (dragHandle). */
    function pressHandle(event, lane, column, point, handle, height) {
        if (event.button !== 0 || song === null) return;
        event.stopPropagation();
        roveValue({ key: lane.key, column });
        cellOf(shownLanes.findIndex((x) => x.key === lane.key), column).focus({ preventScroll: true });
        markPoint(point);
        handle.setPointerCapture(event.pointerId);
        dragging = { lane, column, height, handle, from: point, to: point, x: event.clientX, y: event.clientY, isMoved: false };
    }

    /**
     *     A handle dragged (daw §5): up or down for its adjustment alone, rounded to its step's decimals or, with Ctrl or Cmd,
     *     to its steps; along the lane for its place, snapped to the beat, with Shift to the 16th, the swing's to its pairs, within its appearance and
     *     held between its neighbours, a choice point's for its place alone; shown on the page, its lane's points' path or its
     *     instruments' words with it, and nothing asked of the server
     *     until it is let go of.
     */
    function dragHandle(event, handle) {
        if (dragging?.handle !== handle) return;
        const { lane, column, height, from } = dragging;
        const [dx, dy] = [event.clientX - dragging.x, event.clientY - dragging.y];
        if (!dragging.isMoved && Math.hypot(dx, dy) < DRAG_FROM) return;
        dragging.isMoved = true;
        const appearance = pointsPlace(column);
        const track = handle.closest(".map-track");
        const seconds = from.at + (dx / track.getBoundingClientRect().width) * song.view.seconds;
        const value = isChoices(lane.entry) ? from.value : adjustmentAtY(lane.entry, height, adjustmentY(lane.entry, height, from.value) + dy, event.ctrlKey || event.metaKey);
        const place = pointPlace(lane, appearance, Math.min(Math.max(seconds, appearance.start), appearance.end), event.shiftKey);
        const others = placedPoints(lane, appearance, listAt(lane, column).list).filter((x) => !isSamePlace(x, from));
        const at = pointSeconds(appearance, place);
        const before = others.findLast((x) => x.at < from.at);
        const after = others.find((x) => x.at > from.at);
        // held between its neighbours, where it was last if it would reach one
        const isBetween = (before === undefined || at > before.at + 1e-6) && (after === undefined || at < after.at - 1e-6) && at < appearance.end - 1e-6;
        dragging.to = isBetween ? { ...from, ...place, value, at } : { ...dragging.to, value };
        showHandle(handle, lane, laneSpan(column), dragging.to, height);
        const points = [...others, dragging.to].sort((a, b) => a.at - b.at);
        if (isChoices(lane.entry)) {
            showChoices(handle.closest(".map-value"), lane, column, points.filter((x) => x === dragging.to || !isAtStart(x)));
            return;
        }
        handle.closest(".map-track").querySelector(".map-points-line")?.setAttribute("d", pointsPath(lane.entry, pointSpans(lane, { column, points }), height, song.view.seconds));
    }

    /** A dragged handle let go of: its point moved, one change, where it moved; else nothing. */
    function releaseHandle(handle) {
        if (dragging?.handle !== handle) return;
        const { lane, column, from, to, isMoved } = dragging;
        dragging = null;
        if (!isMoved || (isSamePlace(from, to) && from.value === to.value)) return;
        const moved = { bar: to.bar, beat: to.beat, value: to.value, glide: from.glide };
        if (!editPoint(lane, column, from, (points) => ({ points: [...points.filter((x) => !isSamePlace(x, from)), moved], point: moved }), "point moved")) cancelled(handle, lane, column, from);
    }

    /** A drag let go of without moving a point, its handle and its lane's path as they were. */
    function cancelDrag() {
        const { handle, lane, column, from } = dragging;
        dragging = null;
        cancelled(handle, lane, column, from);
    }

    /** A handle put back at its point as it was, <paramref name="from" />, and its lane's points' path redrawn without the drag. */
    function cancelled(handle, lane, column, from) {
        if (isChoices(lane.entry)) {
            showHandle(handle, lane, laneSpan(column), from, null);
            showChoices(handle.closest(".map-value"), lane, column, cellPoints(lane, column).filter((x) => !isAtStart(x)));
            return;
        }
        const height = Number(handle.closest(".map-track").querySelector(".map-playing-drawing").viewBox.baseVal.height);
        showHandle(handle, lane, laneSpan(column), from, height);
        handle.closest(".map-track").querySelector(".map-points-line")?.setAttribute("d", pointsPath(lane.entry, pointSpans(lane), height, song.view.seconds));
    }

    /**
     *     A double click on a playing lane's empty part (daw §5): a point added there, snapped as a drag is, at the adjustment in
     *     force, gliding where a point comes before it in its appearance or the next one glides, and selected; one already
     *     there selected. A lane that takes none, a bracket the song does not play and the hook intro's tempo, swing and parts, say
     *     why, and so does the song's tail in the ending's cell, whose points are its appearances'.
     */
    function addPoint(lane, column, seconds, isFine) {
        if (song === null) return;
        const why = noPointsWhy(lane, column);
        if (why !== null) {
            tell(why);
            return;
        }
        const appearance = pointsPlace(column);
        // the ending's points on its final chord, not the song's tail before it in its cell, which is its appearances'
        if (seconds < appearance.start - 1e-6 && laneSpan(column).start < appearance.start - 1e-6) {
            tell(`${capitalised(laneColumnName(column))} takes points on its last chord, from ${minutesAndSeconds(appearance.start)}`);
            return;
        }
        const place = pointPlace(lane, appearance, seconds, isFine);
        const target = pointsTarget(lane, column);
        const there = target.points.find((x) => isSamePlace(x, place));
        if (there !== undefined) {
            markPoint(there);
            return;
        }
        const at = pointSeconds(appearance, place);
        const playing = placedPoints(lane, appearance, listAt(lane, column).list);
        // gliding where a point comes before it, or where the next glides, so that a point added under a ramp leaves it as it was
        const next = playing.find((x) => x.at > at + 1e-6);
        const glide = !isChoices(lane.entry) && (playing.some((x) => x.at < at - 1e-6) || next?.glide === true);
        // a choice in force the one of the point before, the appearance's own with none
        const value = isChoices(lane.entry) ? playing.findLast((x) => x.at < at - 1e-6)?.value ?? OWN : roundedAdjustment(lane.entry, adjustmentAt(lane.entry, appearance.start, playing, at));
        const point = { ...place, value, glide };
        putPoints(lane, target, [...target.points, point], point, "point added");
    }

    /** A point removed from the list an edit writes there (pointsTarget), by a double click on its handle or Delete; the selection's point with it. */
    function removePoint(lane, column, point) {
        editPoint(lane, column, point, (points) => ({ points: points.filter((x) => !isSamePlace(x, point)), point: null }), "point removed");
    }

    /** G on a playing lane: the selected point's glide turned on or off (daw §5); said where none is selected. */
    function glidePoint(lane, column) {
        const point = selectedPoint(lane, column);
        if (point === null) tell(noPointSelected(lane, column));
        else toggleGlide(lane, column, point);
    }

    /** A point's glide turned on or off, by G or its line's Glide, in the list an edit writes there (pointsTarget). */
    function toggleGlide(lane, column, point) {
        const glided = { bar: point.bar, beat: point.beat, value: point.value, glide: !point.glide };
        editPoint(lane, column, point, (points) => ({ points: points.map((x) => (isSamePlace(x, point) ? glided : x)), point: glided }), glided.glide ? "glides" : "holds");
    }

    /** Delete on a playing lane: the selected point removed (daw §5); said where none is selected. */
    function deletePoint(lane, column) {
        const point = selectedPoint(lane, column);
        if (point === null) tell(noPointSelected(lane, column, true));
        else removePoint(lane, column, point);
    }

    /** What Delete and G say where no point is selected: how to select one, where the cell has points, and for Delete how to remove them all. */
    function noPointSelected(lane, column, isDelete = false) {
        const points = cellPoints(lane, column);
        if (points.length === 0) return "No point selected";
        // a choice point at its start is its segment, with nothing to press
        if (isChoices(lane.entry) && points.every(isAtStart)) return "No point selected: PageDown selects the one at its start";
        return `No point selected: press one, or double click it to remove it${isDelete ? ", or untick the row to remove them all" : ""}`;
    }

    /** The points a playing lane's cell plays, as its handles show them (placedPoints); none where it takes none (noPointsWhy). */
    const cellPoints = (lane, column) => (noPointsWhy(lane, column) !== null ? [] : placedPoints(lane, pointsPlace(column), listAt(lane, column).list));

    /** A point list in words, as Changes lists it: "Bass velocity in the bridge: 3 points"; one of choices with them, "Chords' instrument in the bridge: 2 points (Drawbar Organ, the section's own)". */
    function pointsLine(list) {
        const [lane, points] = [laneOfList(list), pointsOfList(list)];
        return `${listLaneName(list)} in ${listWhere(list)}: ${pointsCount(points.length)}${isChoices(lane.entry) ? ` (${points.map((x) => pointValueText(lane, x.value)).join(", ")})` : ""}`;
    }

    /** Where a point list plays in words: its appearance's, its section's, or its bracket's, "the count-in", "the ending". */
    const listWhere = (list) => (list.bracket !== undefined ? bracketWords(list.bracket) : setWhere(list.section, list.role, appearanceOfEdit(list)));

    /**
     *     What the song left out of a point list, { reason, points, isWhole, at }: its section gone, every point of it, or what the
     *     server said, how many of its points play in no appearance, whole where that is all of them, and where each is left out,
     *     null for a list left out as any set is; null where it applied it whole.
     */
    function pointsNotApplied(list) {
        const count = pointsOfList(list).length;
        if (list.bracket === undefined && sectionOf(list.section).columns.length === 0) return { reason: `the song has no ${ROLE_NAMES[list.role] ?? "such section"} now`, points: count, isWhole: true, at: null };
        // a bracket's said by the server on its bracket, as a section's other reasons are
        const told = (song.view.edits?.notApplied ?? []).find((x) => x.edit === "set" && x.choice === list.choice
            && (list.bracket !== undefined ? x.bracket === list.bracket : x.section === list.section && isSameAppearance(x.appearance ?? null, appearanceOfEdit(list))));
        if (told === undefined) return null;
        // the server counts the points its notes leave out (LanePoints); a list its section or appearance is gone for it
        // leaves out whole, as any set, with no count (SongDecisions)
        if (told.points === null) return { reason: told.reason, points: count, isWhole: true, at: null };
        if (typeof told.points !== "number") throw new Error(`The song's left-out list of ${list.choice} has no count of its points.`);
        return { reason: told.reason, points: told.points, isWhole: told.points >= count, at: told.at };
    }

    /** What a list's row says of what the song left out of it (pointsNotApplied), after its count: how many of its points play nowhere, where some do, and why; "" where nothing is left out. */
    const leftText = (list, left) => (left === null ? "" : ` · ${left.isWhole || left.points === 0 ? "" : `${left.points} of ${pointsCount(pointsOfList(list).length)} `}not applied: ${left.reason}`);

    /** The lanes grid's column a point list plays first at: its first appearance's, or its bracket's; undefined for none. */
    const listColumn = (list) => (list.bracket === "intro" ? -1 : list.bracket === "ending" ? endingColumn() : firstColumnOf(list));

    /** A point list's lane shown and its first appearance's cell focused, or its bracket's, from Changes. */
    function selectPoints(list) {
        const key = listKey(list);
        const column = listColumn(list);
        if (key === null || column === undefined) return;
        if (!shownLanes.some((x) => x.key === key)) keepLanes([key], true);
        if (shownLanes.some((x) => x.key === key)) focusValue({ key, column });
    }

    /** A point list taken out by its row's ✕ in Changes: "Bass velocity in the bridge: points removed." */
    function removePoints(list) {
        const column = listColumn(list);
        commit({ form: getForm(), takes: getTakes(), points: withoutSets(getPoints(), [list]) }, {
            message: `${listLaneName(list)} in ${listWhere(list)}: points removed.`,
            target: column === undefined || list.bracket !== undefined ? null : columnKeys[column], section: list.section, part: pointsLane(list.choice)?.part ?? null, at: appearanceOfEdit(list),
        });
    }

    // --- the inspector's Playing block (daw §5, Editing with the keyboard and the inspector) --------------------------------

    /** The playing lane selected and its cell's column, { lane, column }; null where the selection is no playing lane's. */
    function selectedPlaying() {
        const lane = selected?.lane === undefined ? undefined : playingLaneList.find((x) => x.key === selected.lane);
        return lane === undefined ? null : { lane, column: selected.laneColumn ?? selected.column };
    }

    /** The lane of points selected and its cell's column, { lane, column }: a playing lane (selectedPlaying), or a part's instrument's value lane's (instrumentPoints); null where the selection is neither's. */
    function selectedPoints() {
        const lane = selected?.lane === undefined ? undefined : valueLaneList.find((x) => x.key === selected.lane);
        return lane === undefined || lane.points === null ? selectedPlaying() : { lane: lane.points, column: selected.laneColumn ?? selected.column };
    }

    // the key of the value entry's row the Playing block's link revealed, which Escape in it leaves for the playing lane's
    // cell, until another thing is selected; null for none
    let linkedRow = null;

    /**
     *     A slider of a point's adjustment (daw §5): between the lane's least and most, by its step, none or ×1 its tick, the
     *     adjustment said beside it, "+0.3", "×0.90"; a change rounded as a drag rounds it (roundedAdjustment).
     */
    function adjustmentSlider(lane, id, value, changed) {
        const { entry } = lane;
        const said = (x) => ({ text: adjustmentText(entry, x), short: adjustmentText(entry, x) });
        return rangeOf({
            id, min: entry.least, max: entry.most, step: entry.step, value, tick: neutralOf(entry), ends: [adjustmentText(entry, entry.least), adjustmentText(entry, entry.most)],
            valueText: adjustmentText(entry, value), said, changed: (x) => changed(roundedAdjustment(entry, x)),
        });
    }

    /**
     *     The Playing block (daw §5), at the inspector's top, the same for every playing lane, for the lane and the cell
     *     selected: under its column's head, "Points", the row, its box "Points set here: Bass velocity", ticked where the appearance
     *     has its own points at This, or every appearance has points at Every, which ticking makes so from the list in force
     *     there (ownPoints) and unticking, or Delete on the row, takes out; its second line counting them, "Every chorus: 2
     *     points" under This, and at Every whose the points below are where they are not every appearance's, and the other
     *     appearances that play their own; its slider while no list plays there, a change adding a point at the
     *     appearance's start, ticked in the same change; then a line for each point (pointLine); Add a point at the cursor,
     *     off with its reason where the cursor is elsewhere; and the link to the value entry that sets the same thing
     *     (valueEntryLink). A lane that takes no points, a bracket the song does not play and the hook intro's tempo, swing and parts
     *     say why (noPointsWhy); a bracket's has no This and Every (bracketBlock). A part's instrument's is beside its row
     *     (cellValues), which is its slider: its row has none, a tick with no list starting one with the appearance's own.
     */
    function playingBlock(lane, column) {
        const block = html("div", "map-playing-block");
        block.dataset.lane = lane.key;
        const why = noPointsWhy(lane, column);
        if (why !== null) {
            block.append(html("p", "map-note", why));
            return block;
        }
        if (column < 0 || column >= endingColumn()) {
            block.append(...bracketBlock(lane, column));
            return block;
        }
        const appearance = song.view.appearances[column];
        const choice = choiceOfLane(lane);
        const { times, columns } = sectionOf(appearance.section);
        const word = sectionWord(appearance.role);
        const isOnce = times < 2;
        // the box's list: the appearance's own at This, every appearance's at Every, the one list of a section that plays once
        const at = isOnce || selected.reach === "every" ? null : appearanceOf(appearance);
        const address = { section: appearance.section, role: appearance.role, column, at };
        const own = setAt(getPoints(), appearance.section, choice, null, at);
        // the list in force here, which the lines below are and ticking copies: its own, else every appearance's
        const { list } = listAt(lane, column);
        const points = placedPoints(lane, appearance, list);
        const counted = (x) => pointsCount(pointsOfList(x).length);
        const told = list === undefined ? { left: [], notes: [] } : toldAt(list, column);
        // at Every, the appearances that play their own list in place of every appearance's, this one's the points below
        const owning = at !== null || isOnce ? [] : columns.filter((c) => setAt(getPoints(), appearance.section, choice, null, appearanceOf(song.view.appearances[c])) !== undefined);
        const others = owning.filter((c) => c !== column);
        const below = owning.includes(column) ? ` · the points below are set for ${columnNames[column]} only` : "";
        const varies = others.length === 0 ? "" : ` · set separately: ${others.map((c) => columnNames[c]).join(", ")}`;
        const state = (own !== undefined ? `${capitalised(counted(own))}${leftText(own, pointsNotApplied(own))}`
            : at !== null && list !== undefined ? `${everyLine(address, counted(list))}${told.left.length === 0 ? "" : ` · not applied: ${told.left.map((x) => x.text).join("; ")}`}`
            : at === null && !isOnce ? `No points for every ${word}` : "") + below + varies;
        // the row's slider while no list plays here, a change a point at the appearance's start, its box ticked with it
        const slider = list !== undefined || isChoices(lane.entry) ? null : adjustmentSlider(lane, lane.key, neutralOf(lane.entry), (value) => {
            const point = { bar: 1, beat: 1, value, glide: false };
            putPoints(lane, pointsTarget(lane, column), [point], point, "point added");
        });
        const control = slider?.input ?? html("span");
        // Delete on the row unticked: at This on every appearance's list, where to remove it
        const unticked = isOnce ? "No points here" : at === null ? `No points for every ${word}` : list !== undefined ? removeAtEvery(column, appearance.role, appearance.section) : "No points set here only";
        const title = isOnce ? "Tick to add a point at its start; untick to remove them all"
            : at === null ? `Tick to give every ${word} points, starting from those that play here; untick to remove every ${word}'s`
            : `Tick to set points for this ${word} only, starting from those that play here; untick to remove them`;
        const row = setRow({
            label: lane.name, control, shown: slider?.shown ?? control, state, help: html("div", "map-set-help", laneDescription(lane)), tick: () => ownPoints(lane, address, list),
            notes: list === undefined ? [] : (at === null && !isOnce ? listNotes(list) : told.notes).map((x) => x.text),
            // its value lane's row, beside it, has the lane's key
            remove: own === undefined ? null : () => removePoints(own), focusKey: isChoices(lane.entry) ? `points:${lane.key}` : lane.key, unticked, box: { name: `Points set here: ${lane.name}`, title },
        });
        // a row with points has no control of its own: each point has its line
        if (slider === null) control.removeAttribute("data-focus-key");
        block.append(row, ...points.map((point, i) => pointLine(lane, column, point, i)), ...addAtCursor(lane, column));
        const link = valueEntryLink(lane);
        if (link !== null) block.append(link);
        return block;
    }

    /**
     *     A bracket's Playing block (daw §5, the brackets): its row, its box "Points set here: Tempo", ticked where it has its list, which
     *     ticking starts with a point at its start at none or ×1, and unticking, or Delete on the row, takes out; its second line
     *     counting them, and what the song left out of them; its slider while it has none; a line for each point; Add a point at
     *     the cursor. No This and Every, as a bracket is no section's, and no value entry's link, as none sets it.
     */
    function bracketBlock(lane, column) {
        const place = pointsPlace(column);
        const where = laneColumnName(column);
        const { list } = listAt(lane, column);
        const points = placedPoints(lane, place, list);
        const counted = list === undefined ? "" : capitalised(pointsCount(pointsOfList(list).length));
        const state = `${counted}${list === undefined ? "" : leftText(list, pointsNotApplied(list))}`;
        const started = (value) => {
            const point = { bar: 1, beat: 1, value, glide: false };
            putPoints(lane, pointsTarget(lane, column), [point], point, "point added");
        };
        const slider = list !== undefined ? null : adjustmentSlider(lane, lane.key, neutralOf(lane.entry), started);
        const control = slider?.input ?? html("span");
        const row = setRow({
            label: lane.name, control, shown: slider?.shown ?? control, state, help: html("div", "map-set-help", laneDescription(lane)), tick: () => started(neutralOf(lane.entry)),
            remove: list === undefined ? null : () => removePoints(list), focusKey: lane.key, unticked: `No points in ${where}`,
            box: { name: `Points set here: ${lane.name}`, title: `Tick to add a point at the start of ${where}; untick to remove them all` },
        });
        if (slider === null) control.removeAttribute("data-focus-key");
        return [row, ...points.map((point, i) => pointLine(lane, column, point, i)), ...addAtCursor(lane, column)];
    }

    /**
     *     The Playing block's box ticked (daw §5): the list in force at the cell (<paramref name="inForce" />) copied to the
     *     box's, the appearance's own at This, from every appearance's, and every appearance's at Every, from this one's own;
     *     with none in force, a point at the appearance's start at none or ×1, of choices the appearance's own; one change.
     */
    function ownPoints(lane, address, inForce) {
        const { section, role, column, at } = address;
        if (inForce === undefined) {
            const point = { bar: 1, beat: 1, value: isChoices(lane.entry) ? OWN : neutralOf(lane.entry), glide: false };
            putPoints(lane, { section, role, column, at, points: [], isCopied: false }, [point], point, "point added");
            return;
        }
        const list = setOf({ section, choice: choiceOfLane(lane), option: inForce.option, value: null, role }, at);
        const reach = reachOf(role, sectionOf(section).times);
        commit({ form: getForm(), takes: getTakes(), points: withSet(getPoints(), list) }, {
            message: at === null ? `${lane.name} in ${reach}: points from ${possessive(columnNames[column])}.` : `${lane.name} in ${columnNames[column]}: points set here only, copied from ${possessive(reach)}.`,
            target: columnKeys[column] ?? null, section, part: lane.part, at,
        });
    }

    /**
     *     A point's line in the Playing block (daw §5, Its points): "Bar 3 (57), beat 1", its bar within its appearance and the
     *     song's, as the ruler numbers it; its place stepper, a beat earlier or later, with Shift a 16th, the swing's a pair (stepPoint); its
     *     adjustment's slider, its Glide and its Remove; focusing it selects its point, and Delete or Backspace in it removes it.
     *     Its controls are kept focused across a remake by the point's place in its list, which a step never changes. A choice
     *     point's has its instrument's select in place of the slider, the appearance's own first, and no Glide.
     */
    function pointLine(lane, column, point, index) {
        const { entry } = lane;
        const appearance = pointsPlace(column);
        const line = html("div", `map-point-line${isSelectedPoint(point) ? " is-selected" : ""}`);
        line.setAttribute("role", "group");
        const place = `Bar ${point.bar} (${appearance.firstBar + point.bar}), beat ${placeText(point.beat)}`;
        line.setAttribute("aria-label", `${place}: ${pointValueText(lane, point.value, column)}${point.glide ? ", gliding to it" : ""}`);
        line.dataset.bar = String(point.bar);
        line.dataset.beat = placeText(point.beat);
        const keyed = (element, control) => {
            element.dataset.focusKey = `point:${index}:${control}`;
            return element;
        };
        const step = (by, text, name) => {
            const button = keyed(html("button", "map-point-step", text), by < 0 ? "earlier" : "later");
            button.type = "button";
            button.setAttribute("aria-label", name);
            button.title = `${name}, snapped ${lane.pairs !== null ? "to a pair's start as a drag is" : "to the beat as a drag is (Shift: a 16th)"}`;
            button.addEventListener("click", (event) => stepPoint(lane, column, point, by, event.shiftKey));
            return button;
        };
        const controls = [];
        if (isChoices(entry)) {
            const select = instrumentSelect(lane.part, [new Option(capitalised(pointValueText(lane, OWN, column)), OWN)]);
            select.value = point.value;
            select.addEventListener("change", () => setPointValue(lane, column, point, select.value));
            keyed(select, "value").setAttribute("aria-label", "Instrument from here");
            controls.push(select);
        } else {
            const { input, shown } = adjustmentSlider(lane, `${lane.key}-${index}`, point.value, (value) => setPointValue(lane, column, point, value));
            keyed(input, "value").setAttribute("aria-label", "Adjustment");
            const glide = keyed(document.createElement("input"), "glide");
            glide.type = "checkbox";
            glide.checked = point.glide;
            glide.title = "Glide to it from the point before, or the appearance's start (G on its lane)";
            glide.addEventListener("change", () => toggleGlide(lane, column, point));
            const glided = html("label", "map-point-glide");
            glided.append(glide, "Glide");
            controls.push(shown, glided);
        }
        const remove = keyed(html("button", "map-point-remove", "Remove"), "remove");
        remove.type = "button";
        remove.addEventListener("click", () => removePoint(lane, column, point));
        const unit = lane.pairs !== null ? "pair" : "beat";
        line.append(html("span", "map-point-place", place), step(-1, "◂", `A ${unit} earlier`), step(1, "▸", `A ${unit} later`), ...controls, remove);
        line.addEventListener("focusin", () => {
            if (!isSelectedPoint(point)) markPoint(point);
        });
        line.addEventListener("keydown", (event) => {
            if ((event.key !== "Delete" && event.key !== "Backspace") || event.shiftKey || event.ctrlKey || event.metaKey || event.altKey) return;
            event.preventDefault();
            event.stopPropagation();
            removePoint(lane, column, point);
        });
        return line;
    }

    /**
     *     A point moved a beat earlier or later by its line's stepper, with <paramref name="isFine" /> (Shift) a 16th, the swing's a
     *     pair: to the place before or after it of those a drag snaps to (pointGrid), its bar's or the next's, within its
     *     appearance and held between its neighbours, which is said where it cannot move.
     */
    function stepPoint(lane, column, point, by, isFine) {
        const appearance = pointsPlace(column);
        const placesOf = (bar) => (bar >= 0 && bar < appearance.barCount ? pointGrid(lane, appearance, bar, isFine) : []);
        const [bar, here] = [point.bar - 1, point.beat - 1];
        const inBar = by < 0 ? placesOf(bar).findLast((x) => x < here - 1e-4) : placesOf(bar).find((x) => x > here + 1e-4);
        const beyond = by < 0 ? placesOf(bar - 1).at(-1) : placesOf(bar + 1)[0];
        const place = inBar !== undefined ? pointAt(bar, inBar) : beyond !== undefined ? pointAt(bar + by, beyond) : point;
        const at = pointSeconds(appearance, place);
        const others = cellPoints(lane, column).filter((x) => !isSamePlace(x, point));
        const isBetween = !others.some((x) => (by < 0 ? x.at < point.at - 1e-6 && x.at >= at - 1e-6 : x.at > point.at + 1e-6 && x.at <= at + 1e-6));
        if (isSamePlace(place, point) || !isBetween || at >= appearance.end - 1e-6) {
            tell(isBetween ? `Held in ${laneColumnName(column)}` : "Held between its neighbours");
            return;
        }
        const moved = { bar: place.bar, beat: place.beat, value: point.value, glide: point.glide };
        editPoint(lane, column, point, (points) => ({ points: [...points.filter((x) => !isSamePlace(x, point)), moved], point: moved }), "point moved");
    }

    /** A point's adjustment set by its line's slider, or its instrument by its select, in the list an edit writes there (editPoint). */
    function setPointValue(lane, column, point, value) {
        const moved = { bar: point.bar, beat: point.beat, value, glide: point.glide };
        editPoint(lane, column, point, (points) => ({ points: points.map((x) => (isSamePlace(x, point) ? moved : x)), point: moved }), isChoices(lane.entry) ? "point changed" : "point moved");
    }

    /**
     *     Why the cursor, or the playhead where none is put, cannot add a point in a column's appearance or bracket: "The cursor is
     *     not in the bridge", "The cursor is not in the ending" in its tail; null where it can.
     */
    function cursorElsewhere(column) {
        const at = cursorAt ?? playheadAt;
        const place = pointsPlace(column);
        return place !== null && at >= place.start - 1e-6 && at < place.end - 1e-6 ? null : `The cursor is not in ${laneColumnName(column)}`;
    }

    /**
     *     Add a point at the cursor (daw §5): a point where the cursor is, at the adjustment in force there, as a double click
     *     adds it (addPoint), selected, focus on its line; off where the cursor is not in the cell's appearance (showAddAt),
     *     and, where the cursor has moved since, saying so. The button and its reason, hidden, which describes it while it is off.
     */
    function addAtCursor(lane, column) {
        const button = html("button", "map-points-add", "Add a point at the cursor");
        button.type = "button";
        button.dataset.focusKey = "points:add";
        const reason = html("span", "map-points-add-why");
        reason.id = `map-points-add-why-${++laneIds}`;
        reason.hidden = true;
        button.dataset.reason = reason.id;
        button.addEventListener("click", () => {
            const why = cursorElsewhere(column);
            if (why !== null) {
                tell(why);
                return;
            }
            addPoint(lane, column, cursorAt ?? playheadAt, false);
            selectedPanel.querySelector(".map-point-line.is-selected [data-focus-key$=':value']")?.focus();
        });
        showAddAt(button, reason, lane, column);
        return [button, reason];
    }

    /** Add a point at the cursor on where the cursor is in its cell's appearance (cursorElsewhere); else off, its reason its title and its description. */
    function showAddAt(button, reason, lane, column) {
        const why = cursorElsewhere(column);
        button.disabled = why !== null;
        reason.textContent = why ?? "";
        button.title = why ?? `Add a point where the cursor is, at the ${isChoices(lane.entry) ? "instrument" : "adjustment"} there`;
        if (why !== null) button.setAttribute("aria-describedby", reason.id);
        else button.removeAttribute("aria-describedby");
    }

    /** The Playing block's Add a point at the cursor shown as the cursor is now. */
    function showAddAtCursor() {
        const at = song === null ? null : selectedPoints();
        const button = selectedPanel.querySelector(".map-points-add");
        if (at === null || button === null) return;
        showAddAt(button, document.getElementById(button.dataset.reason), at.lane, at.column);
    }

    /**
     *     The link from the Playing block to the row of the value entry that sets the same thing (daw §5), its row's label and
     *     what plays at the selection's This or Every in its words, "Tempo: ×1.10 ↗", "Melody's level: 0.6 ↗", the arrow not
     *     read out, revealing its row (revealValueRow); none where the lane has no value entry or the view gives it no value here.
     */
    function valueEntryLink(lane) {
        const choice = lane.entry.valueEntry;
        const address = addressOf(selected);
        if (choice == null || address === null) return null;
        // a part's entry at its part, as the levels' options are the parts; the song's none
        const option = isSectionValue(choice) ? null : lane.part;
        const key = valueKey(choice, option);
        const read = columnRead(address.section, address.at);
        const value = read === undefined ? undefined : song.view.appearances[read].values?.[key];
        if (value === undefined) return null;
        const set = setsOfRow(address, choice, option).playing;
        const label = isSectionValue(choice) ? sectionValueLabel(choice) : wordsOf(entryOf(choice), option).label;
        const button = html("button", "map-points-link", `${label}: ${valueText(key, set ?? value.used, null)} `);
        const arrow = html("span", null, "↗");
        arrow.setAttribute("aria-hidden", "true");
        button.append(arrow);
        button.type = "button";
        button.dataset.focusKey = "points:link";
        button.title = `Show ${lowered(label)}'s row`;
        button.addEventListener("click", () => revealValueRow({ choice, option, section: address.section }, key));
        return button;
    }

    /**
     *     A value entry's row shown, its fold opened, highlighted and in view, its control focused (focusRow), as Enter on a
     *     value lane's segment does; never a copy of it. Escape in it goes back to the playing lane's cell (linkedRow).
     */
    function revealValueRow(set, key) {
        openRowOf(set);
        linkedRow = key;
        showSelected();
        const row = selectedPanel.querySelector(`[data-focus-key="${CSS.escape(`row:${key}`)}"]`);
        if (row === null) {
            tell("Its row is not shown here");
            return;
        }
        focusRow(row, key);
    }

    /**
     *     Enter on a playing lane's cell (daw §5): focus on the selected point's line in the Playing block, else on its row,
     *     its slider where it shows one, else its box; a lane that takes no points, the intro and the ending say why.
     */
    function enterPoints(lane, column) {
        const why = noPointsWhy(lane, column);
        if (why !== null) {
            tell(why);
            return;
        }
        if (isChoices(lane.entry)) unfoldRow(lane.key, column);
        else showTab(false);
        const block = selectedPanel.querySelector(`.map-playing-block[data-lane="${CSS.escape(lane.key)}"]`);
        const line = block?.querySelector(".map-point-line.is-selected") ?? null;
        const row = block?.querySelector(".map-set") ?? null;
        const target = line?.querySelector("[data-focus-key$=':value']") ?? row?.querySelector("input[type=range]") ?? row?.querySelector(".map-set-box");
        if (target == null) return;
        scrollToRow(line ?? row);
        target.focus({ preventScroll: !inspectorUnder.matches });
    }

    /** PageUp / PageDown on a playing lane's cell (daw §5): its previous or next point selected, the first or the last where none is, and said; where it has none, said so. */
    function selectNextPoint(lane, column, by) {
        const points = cellPoints(lane, column);
        if (points.length === 0) {
            tell("No points here");
            return;
        }
        const now = selectedPoint(lane, column);
        const index = now === null ? (by > 0 ? 0 : points.length - 1) : Math.min(Math.max(points.findIndex((x) => isSamePlace(x, now)) + by, 0), points.length - 1);
        const point = points[index];
        markPoint(point);
        tell(`${lane.name} in ${laneColumnName(column)}, bar ${point.bar} beat ${placeText(point.beat)}: ${pointValueText(lane, point.value, column)}${point.glide ? ", gliding to it" : ""}`);
    }

    /**
     *     Each playing lane's head's value (daw §5, The head): its played value at the playhead while the song plays, at the
     *     cursor otherwise, "rests" where its part rests, "–" before its first step; nothing else redrawn as the playhead moves.
     */
    function showLaneValues() {
        if (song === null || playingHeads.length === 0) return;
        const at = isPlaying ? playheadAt : cursorAt ?? playheadAt;
        const column = laneColumnAt(at);
        const appearance = column >= 0 && column < endingColumn() ? song.view.appearances[column] : null;
        for (const { lane, value } of playingHeads) {
            const step = stepAt(lane.steps, at);
            const text = appearance !== null && lane.part !== null && !appearance.plays.includes(lane.part) ? "rests" : step === undefined ? "–" : laneValueText(lane.entry, step[1]);
            if (value.textContent !== text) value.textContent = text;
        }
    }

    /** The grid's one tab stop moved to a lane's cell, by the lane's key and its column. */
    function roveValue(at) {
        valueAt = at;
        stopAt(cellOf(shownLanes.findIndex((x) => x.key === at.key), at.column));
    }

    /** Moves the lanes grid's focus, its one tab stop, to a lane's cell, by the lane's key and its column, its span brought into view along the lanes; focus selects it. */
    function focusValue(at) {
        roveValue(at);
        cellOf(shownLanes.findIndex((x) => x.key === at.key), at.column).focus();
        const { start, end } = laneSpan(at.column);
        revealSpan(start, end);
    }

    /**
     *     A lane's segment pressed, by the mouse or by the message that told of its row: focused and selected, its row's tab and
     *     fold opened where it was selected already, the switch you set at it kept; nothing where its lane is gone.
     */
    function pressLaneCell(key, column) {
        if (!shownLanes.some((x) => x.key === key)) return;
        const wasSelected = selected?.lane === key && (selected.laneColumn ?? selected.column) === column;
        focusValue({ key, column });
        if (!wasSelected) return;
        const lane = valueLaneList.find((x) => x.key === key);
        if (lane === undefined) showTab(false);
        else openRowOf(laneRowSet(lane, nearestColumn(column)));
        showSelected();
    }

    /** Focus on the inspector's first control, its tab's where it has none. */
    function focusInspector() {
        const panel = selectedPanel.hidden ? changesPanel : selectedPanel;
        (panel.querySelector("button:not(:disabled), input:not(:disabled), select:not(:disabled), textarea:not(:disabled), [tabindex='0']") ?? (selectedPanel.hidden ? changesTab : selectedTab)).focus();
    }

    /**
     *     A value lane's segment selected (daw §4, Selecting): its appearance's cell for a part's key, its column head for a
     *     section's, with the switch at This, which the switch's memory does not keep; the inspector at the key's row, its
     *     fold and its drum tab open, highlighted (highlightRow) and, where the inspector is docked, scrolled into its view
     *     by its own scroll, the window left where it is, as below 1280 px, where Enter scrolls the window to it (enterRow);
     *     focus left where it is.
     */
    function revealRow(key, laneColumn) {
        const lane = valueLaneList.find((x) => x.key === key);
        if (song === null || lane === undefined) return;
        const column = nearestColumn(laneColumn);
        const set = laneRowSet(lane, column);
        const row = rows.findIndex((x) => x.part === rowOfSet(set));
        openRowOf(set);
        select(isHeadValue(set.choice) || row < 0 ? { kind: "head", column, lane: key, laneColumn, reach: "this" } : { kind: "cell", row, column, lane: key, laneColumn, reach: "this" });
        if (!inspectorUnder.matches) scrollToRow(laneRowOf(key));
    }

    /** A value lane's appearance as a set's address, by which its row is opened (openRowOf). */
    const laneRowSet = (lane, column) => {
        const appearance = song.view.appearances[column];
        return { choice: lane.entry.name, option: lane.option, section: appearance.section, at: appearanceOf(appearance) };
    };

    /** The inspector shown at a value lane's row, its fold opened where you closed it, as Enter on its segment needs it. */
    function unfoldRow(key, column) {
        openRowOf(laneRowSet(valueLaneList.find((x) => x.key === key), nearestColumn(column)));
        showSelected();
    }

    /**
     *     A lane's cell selected (daw §5, Selecting): a value lane's as revealRow selects it; a playing lane's its
     *     appearance's cell for a part's lane, its column head for the song's, at This, the intro's and the ending's the block
     *     nearest them; focus left where it is.
     */
    function selectLaneCell(key, laneColumn) {
        const lane = playingLaneList.find((x) => x.key === key);
        if (lane === undefined) {
            revealRow(key, laneColumn);
            return;
        }
        const column = nearestColumn(laneColumn);
        const row = lane.part === null ? -1 : rows.findIndex((x) => x.part === lane.part);
        select(row < 0 ? { kind: "head", column, lane: key, laneColumn, reach: "this" } : { kind: "cell", row, column, lane: key, laneColumn, reach: "this" });
    }

    /** The inspector's row of a value lane's key, as the selection shows it; null where it shows none. */
    const laneRowOf = (key) => selectedPanel.querySelector(`[data-focus-key="${CSS.escape(`row:${key}`)}"]`);

    /** A row of the inspector brought into view: by the docked inspector's own scroll, never the window's; below 1280 px by the window's. */
    function scrollToRow(row) {
        if (row === null) return;
        if (inspectorUnder.matches) {
            row.scrollIntoView({ block: "nearest" });
            return;
        }
        const box = row.getBoundingClientRect();
        const frame = inspector.getBoundingClientRect();
        if (box.top < frame.top) inspector.scrollTop -= frame.top - box.top;
        else if (box.bottom > frame.bottom) inspector.scrollTop += Math.min(box.bottom - frame.bottom, box.top - frame.top);
    }

    /**
     *     The row of the value lane's segment selected highlighted, and, where Same as before would change it (sameAsBefore),
     *     its button on its second line, "Same as before (Clean)", its title what it writes.
     */
    function highlightRow(key, column) {
        const row = laneRowOf(key);
        if (row === null) return;
        row.classList.add("is-highlighted");
        const same = sameAsBefore(key, column);
        if (same?.run === undefined) return;
        const said = valueText(key, same.before, column);
        const button = html("button", "map-same-before", `Same as before (${capitalised(said)})`);
        button.type = "button";
        button.dataset.focusKey = `same:${key}`;
        button.title = `Make it the same as in ${columnNames[same.column]}: ${said} (Shift+Delete on its lane)`;
        button.addEventListener("click", () => same.run());
        const second = row.querySelector(".map-set-second");
        second.append(button);
        second.hidden = false;
    }

    /** A value lane's segment in words, as its name says it: "Chords' instrument in the 2nd chorus". */
    const segmentName = (lane, column) => `${lane.name} in ${columnNames[column]}`;

    /** What a value lane shows at a column, as it plays: undefined where it has no value, as at the intro and the ending. */
    const laneShown = (lane, column) => (column < 0 || column >= endingColumn() ? undefined : laneValue(song.view.appearances[column], lane, "used"));

    /** What a value lane plays at a column as set or drawn: the choice point it starts on (startOf), the set that plays there, else what the song drew, whether it drew its part resting there or not. */
    const laneMeant = (lane, column) => {
        const start = startOf(lane, column);
        if (start !== undefined) return { option: start.value, value: null };
        const appearance = song.view.appearances[column];
        return setPlaying(getSets(), appearance.section, lane.entry.name, lane.option, appearanceOf(appearance)) ?? laneValue(appearance, { ...lane, restsBy: null }, "drawn");
    };

    /**
     *     Where a value lane's edits at a column reach: its appearance alone where its section plays more than once, every
     *     appearance of an entry set for every appearance only, as the meter, which its change says (isEveryOnly); its part's
     *     cell's, or its section's head's for a section's value.
     */
    function laneAddress(lane, column) {
        const appearance = song.view.appearances[column];
        const choice = lane.entry.name;
        const isOnce = sectionOf(appearance.section).times < 2;
        const isEveryOnly = lane.entry.everyAppearanceOnly === true && !isOnce;
        return {
            section: appearance.section, part: isHeadValue(choice) ? null : rowOfSet({ choice, option: lane.option }), concern: null, column, role: appearance.role,
            at: isOnce || isEveryOnly ? null : appearanceOf(appearance), ...(isEveryOnly ? { isEveryOnly } : {}),
        };
    }

    /**
     *     Delete on a value lane's segment (daw §4, Editing): the override that plays there removed at its reach, "Chords'
     *     instrument in the bridge: override removed", as its row's box unticked does, the choice point it starts on first,
     *     which hides it; where none does, said so.
     */
    function removeAtLane({ key, column }) {
        const lane = valueLaneList.find((x) => x.key === key);
        if (startOf(lane, column) !== undefined) {
            putStart(lane.points, pointsTarget(lane.points, column), null);
            return;
        }
        if (laneShown(lane, column) === undefined) {
            tell("No value here");
            return;
        }
        const set = setPlaying(getSets(), song.view.appearances[column].section, lane.entry.name, lane.option, appearanceOf(song.view.appearances[column]));
        if (set === undefined) {
            const points = lane.points === null ? [] : cellPoints(lane.points, column);
            const hint = points.length === 0 ? "" : ` at its start; ${points.every(isAtStart) ? "PageDown selects the point there" : "press a tick to remove it"}`;
            tell(`Not overridden${hint}; Shift+Delete makes it the same as before`);
            return;
        }
        removeSets({ ...laneAddress(lane, column), at: appearanceOfEdit(set) }, [set], overrideTarget(set));
    }

    /**
     *     Same as before at a value lane's segment (daw §4, Editing), where the value the lane shows there differs from the
     *     nearest earlier appearance's that has one: { before, column, run }, the earlier's own value, its set or what it
     *     drew, never what it plays, its column, and what makes it so (makeSame); or, where it would change nothing it can,
     *     { message } saying why: the earlier one played otherwise by a rule, so that its own is not what it plays, or this
     *     one's own already as before, a rule playing it otherwise here. Null where nothing differs, or there is no earlier
     *     value. Values are compared as the row's box writes them (laneSetOf), a tempo by its option, an amount at its step.
     */
    function sameAsBefore(key, column) {
        const lane = valueLaneList.find((x) => x.key === key);
        const shown = lane === undefined ? undefined : laneShown(lane, column);
        if (shown === undefined) return null;
        let earlier = column - 1;
        while (earlier >= 0 && laneShown(lane, earlier) === undefined) earlier--;
        if (earlier < 0) return null;
        const played = laneShown(lane, earlier);
        const before = laneMeant(lane, earlier);
        const meant = laneMeant(lane, column);
        if (isSameLaneValue(played, shown) || before === undefined || meant === undefined) return null;
        const where = segmentName(lane, column);
        const said = (value) => valueText(key, value, column);
        if (!isSameSet(lane, played, before)) return { message: `${where}: ${columnNames[earlier]} plays ${said(played)} by a rule, though ${said(before)} was chosen for it.` };
        if (isSameSet(lane, meant, before)) return isSameSet(lane, shown, meant) ? null : { message: `${where}: already as before; a rule plays it otherwise here.` };
        return { before, column: earlier, run: () => makeSame(lane, column, before) };
    }

    /** Whether two values of a lane are one as its row's box writes them (laneSetOf), as they are where it writes neither. */
    const isSameSet = (lane, a, b) => isSameLaneValue(laneSetOf(lane, a) ?? a, laneSetOf(lane, b) ?? b);

    /** Same as before at a segment, by Shift+Delete or its row's button (makeSame); why not where it changes nothing it can, "No change here" where nothing differs. */
    function sameAtLane({ key, column }) {
        const same = sameAsBefore(key, column);
        if (same === null) tell("No change here");
        else if (same.run === undefined) tell(same.message);
        else same.run();
    }

    /**
     *     A value lane's segment made what the earlier appearance plays (sameAsBefore): where its own override is the change,
     *     that override removed; else it overridden to <paramref name="before" /> as its row's box would write it, an amount
     *     at its nearest step, a tempo by its option, by the row's own way of setting it (putLaneValue). A value its row would
     *     not offer there is not written, said why: one that does not fit, one none of the options names, or the song's own
     *     where its row is off. A choice point it starts on, which hides its set, is what is changed (putStart), removed where
     *     the instrument under it is the earlier one's, unless it is every appearance's list's one point, at This.
     */
    function makeSame(lane, column, before) {
        if (startOf(lane, column) !== undefined) {
            const target = pointsTarget(lane.points, column);
            // removed but where that would leave a list of its own empty, every appearance's playing on (putPoints)
            const isRemoved = ownInstrument(lane.points, column) === before.option && !(target.isCopied && target.points.length === 1);
            putStart(lane.points, target, isRemoved ? null : before.option);
            return;
        }
        const address = laneAddress(lane, column);
        const choice = lane.entry.name;
        const where = segmentName(lane, column);
        const own = setAt(getSets(), address.section, choice, lane.option, address.at);
        const appearance = song.view.appearances[column];
        // what plays without its own override: every appearance's, else what the song drew
        const without = (address.at === null ? undefined : setAt(getSets(), address.section, choice, lane.option)) ?? laneValue(appearance, { ...lane, restsBy: null }, "drawn");
        if (own !== undefined && without !== undefined && isSameSet(lane, without, before)) {
            removeSets(address, [own], overrideTarget(own));
            return;
        }
        const said = valueText(lane.key, before, column);
        const value = laneSetOf(lane, before);
        if (value === null) {
            tell(`${where}: ${said} is none of the options, so it is not set.`);
            return;
        }
        const refused = refusalOf(lane, address, value);
        if (refused !== null) {
            tell(`${where}: ${said} is not set, ${refused}.`);
            return;
        }
        putLaneValue(address, lane, value);
    }

    /**
     *     A value as a lane's row's box writes it, { option, value }: an amount's at its nearest step, a switch's and a
     *     setting's at the lane's option, a pool's by its option, a tempo's by the option of its factor; null where none
     *     names it.
     */
    function laneSetOf(lane, before) {
        const { entry } = lane;
        if (entry.kind === "amount" || entry.kind === "setting") return { option: lane.option, value: nearestStep(before.value, entry.step, entry.min, entry.max) };
        if (entry.kind === "switch") return { option: lane.option, value: before.value };
        const option = optionOf(entry.name, entry.options, before);
        return option === null ? null : { option, value: null };
    }

    /**
     *     Why a lane's row would not offer a value at an address, null where it would: a section value its row has off, the
     *     song's own there; an option that does not fit there, as the view offers it, a section value's or a device's switch
     *     or pool.
     */
    function refusalOf(lane, address, { option, value }) {
        const choice = lane.entry.name;
        const offers = song.view.appearances[address.column].offers?.options ?? [];
        if (isSectionValue(choice)) {
            const { isOff, what } = songsOwn(address, choice);
            if (isOff) return `as it plays in the song's ${what}: set it at the song`;
            const misfit = offers.find((x) => x.choice === choice && x.option === option)?.misfit;
            return misfit == null ? null : `as it cannot play here: ${misfit}`;
        }
        if (!isDevice(choice) || lane.entry.kind === "setting") return null;
        const refused = offers.find((x) => x.choice === choice && x.option === option && (x.value ?? null) === value);
        return refused === undefined ? null : `as it cannot play here: ${refused.misfit}`;
    }

    /** A value set at a lane's address, by its row's own way of setting it: a section value's, who plays', an instrument's, a device's or a pool's of a part. */
    function putLaneValue(address, lane, { option, value }) {
        const choice = lane.entry.name;
        if (isSectionValue(choice)) putSectionValue(address, choice, option, value);
        else if (isPlays(choice)) putPlays(address, value);
        else if (isInstrument(choice)) putInstrument(address, option);
        else if (isDevice(choice)) putDevice(address, lane.entry, option, value);
        else putSet(address, choice, option, value);
    }

    /**
     *     Enter on a value lane's segment: focus on its row's control, the row scrolled into view, by the docked inspector's
     *     own scroll, below 1280 px by the window's; its box where the control is off. An empty segment offers nothing, and
     *     a row not shown is said so.
     */
    function enterRow({ key, column }) {
        if (laneShown(valueLaneList.find((x) => x.key === key), column) === undefined) {
            tell("No value here");
            return;
        }
        unfoldRow(key, column);
        const row = laneRowOf(key);
        if (row === null) {
            tell("Its row is not shown here");
            return;
        }
        focusRow(row, key);
    }

    /** A row of the inspector scrolled into view (scrollToRow) and its control of <paramref name="key" /> focused, its box where the control is off. */
    function focusRow(row, key) {
        scrollToRow(row);
        const control = row.querySelector(`[data-focus-key="${CSS.escape(key)}"]`);
        const target = control !== null && !control.disabled ? control : row.querySelector(".map-set-box:not(:disabled)") ?? row.querySelector(".map-song-value-link") ?? control;
        target?.focus({ preventScroll: !inspectorUnder.matches });
    }

    // a cell focused, by a key, a click or Tab, selected, the grid's tab stop on it; not as the lanes drawn again take back their focus, nor again where it is selected
    grid.addEventListener("focusin", (event) => {
        const segment = inLanes(event.target) ? event.target.closest("[role=gridcell]") : null;
        if (isRefocusing || song === null || segment === null) return;
        const at = { key: segment.closest("[role=row]").dataset.key, column: Number(segment.dataset.column) };
        if (!isInLanes || at.key !== valueAt.key || at.column !== valueAt.column) roveValue(at);
        // the cell already selected keeps its selection, as the switch you set at it
        if (selected?.lane !== at.key || (selected.laneColumn ?? selected.column) !== at.column) selectLaneCell(at.key, at.column);
    });

    // the lanes grid's keys, value and playing lanes alike: ↑ ↓ between lanes, up from a row's first into the row and down
    // from its last into the next, at the same appearance, the intro's at the first and the ending's at the last; ← → Home End along the intro, the
    // appearances and the ending; Escape to the corner, I to the inspector; on a value lane Enter to the segment's row and
    // Delete and Backspace removing its override, with Shift Same as before; on a part's instrument's, with a choice point
    // selected, Delete removing it, Enter to its line, and PageUp PageDown selecting them; on a playing lane Enter to the selected point's
    // line in the Playing block, or its row, PageUp PageDown selecting the cell's points, Delete removing the cell's
    // selected point and G turning its glide on or off, each saying where none is, with Shift Delete that there is no
    // change, Shift+↑ Shift+↓ making it 8 pixels
    // shorter or taller, kept as a drag of its edge is; the take keys say where takes are; and the keys of playing
    grid.addEventListener("keydown", (event) => {
        if (song === null || !inLanes(event.target) || event.target.closest(".map-lane-resize") !== null) return;
        if (playingKey(event)) {
            event.preventDefault();
            return;
        }
        if (event.altKey || event.ctrlKey || event.metaKey) return;
        const l = shownLanes.findIndex((x) => x.key === valueAt.key);
        const lane = shownLanes[l];
        const owner = laneOwner(lane);
        if (foldingKey(event, owner)) return;
        const { column } = valueAt;
        // a part's instrument's lane's choice points, and the one selected
        const choices = lane.points ?? null;
        const picked = choices === null ? null : selectedPoint(choices, column);
        const last = endingColumn();
        const across = { ArrowLeft: column - 1, ArrowRight: column + 1, Home: -1, End: last };
        if ((event.key === "Delete" || event.key === "Backspace") && lane.isPlaying) {
            if (event.shiftKey) tell("No change here");
            else deletePoint(lane, column);
        } else if (event.code === "KeyG" && !event.shiftKey && !event.ctrlKey && !event.metaKey && !event.altKey && lane.isPlaying) glidePoint(lane, column);
        else if (event.code === "KeyG" && !event.shiftKey && choices !== null) tell(picked === null ? noPointSelected(choices, column) : "A choice point holds");
        else if ((event.key === "Delete" || event.key === "Backspace") && !event.shiftKey && picked !== null) removePoint(choices, column, picked);
        else if (event.key === "Delete" || event.key === "Backspace") {
            if (event.shiftKey) sameAtLane(valueAt);
            else removeAtLane(valueAt);
        } else if (["KeyR", "KeyK", "KeyA"].includes(event.code) || event.key === "[" || event.key === "]") tell("Takes are on the grid: press ↑");
        else if (event.shiftKey && (event.key === "ArrowUp" || event.key === "ArrowDown") && lane.isPlaying) {
            const now = Number(grid.querySelector(`[role=row][data-key="${CSS.escape(lane.key)}"] .map-lane-resize`).getAttribute("aria-valuenow"));
            const to = now + (event.key === "ArrowUp" ? -LANE_HEIGHT_STEP : LANE_HEIGHT_STEP);
            resizeLane(lane, Math.min(Math.max(to, PLAYING_LOWEST), PLAYING_HIGHEST), true);
        } else if (event.shiftKey) return;
        else if (event.key in across) focusValue({ key: valueAt.key, column: Math.min(Math.max(across[event.key], -1), last) });
        else if (event.key === "ArrowDown" || event.key === "ArrowUp") {
            // the owner's next lane that way, else the row that way: its own above its first, the next below its last
            const isDown = event.key === "ArrowDown";
            const beside = shownLanes[l + (isDown ? 1 : -1)];
            const row = rowOfOwner(owner) + (isDown ? 1 : 0);
            if (beside !== undefined && laneOwner(beside) === owner) focusValue({ key: beside.key, column });
            else if (row <= rowHeads.length) focusGrid({ row, column: Math.min(Math.max(column, 0), song.view.appearances.length - 1) + 1 });
        }
        else if (event.key === "Escape") focusGrid({ row: 0, column: 0 });
        else if (event.key === "Enter" && lane.isPlaying) enterPoints(lane, column);
        else if (event.key === "Enter" && picked !== null) enterPoints(choices, column);
        else if ((event.key === "PageUp" || event.key === "PageDown") && (lane.isPlaying || choices !== null)) selectNextPoint(choices ?? lane, column, event.key === "PageDown" ? 1 : -1);
        else if (event.key === "Enter") {
            // its values where its row lists them, else its row
            if (laneShown(lane, column) !== undefined) unfoldRow(lane.key, column);
            if (laneShown(lane, column) === undefined || !openValues({ key: lane.key, column })) enterRow(valueAt);
        }
        else if (event.code === "KeyI") focusInspector();
        else return;
        event.preventDefault();
    });

    // Escape in the row a value lane's segment selected, or in the Playing block of a playing lane's cell, back to the cell
    selectedPanel.addEventListener("keydown", (event) => {
        if (event.key !== "Escape" || event.defaultPrevented || selected?.lane === undefined) return;
        const at = { key: selected.lane, column: selected.laneColumn ?? selected.column };
        const key = CSS.escape(at.key);
        // and in the row a playing lane's link revealed
        const linked = linkedRow === null || selectedPlaying() === null ? "" : `, [data-focus-key="${CSS.escape(`row:${linkedRow}`)}"]`;
        if (!event.target.closest(`[data-focus-key="${CSS.escape(`row:${at.key}`)}"], .map-playing-block[data-lane="${key}"]${linked}`) || !shownLanes.some((x) => x.key === at.key)) return;
        event.preventDefault();
        focusValue(at);
    });

    /** Your choice of lanes changed: <paramref name="keys" /> shown, or hidden, kept in this browser, and the lanes shown as it is. */
    function keepLanes(keys, isShown) {
        const kept = keptLanes(isLaneKey);
        const added = (list) => [...list, ...keys.filter((x) => !list.includes(x))];
        const dropped = (list) => list.filter((x) => !keys.includes(x));
        const next = { shown: isShown ? added(kept.shown) : dropped(kept.shown), hidden: isShown ? dropped(kept.hidden) : added(kept.hidden), heights: kept.heights };
        localStorage.setItem(LANES_KEY, JSON.stringify(next));
        // a lane shown opens its owner's where they are folded away
        if (isShown) {
            const opened = new Set(allLanes().filter((x) => keys.includes(x.key)).map(laneOwner));
            localStorage.setItem(FOLDED_KEY, JSON.stringify([...keptFolded()].filter((x) => !opened.has(x))));
        }
        showLanesGrid();
    }

    /**
     *     Lanes ▾'s list (daw §4, Which; §5, Which are shown): a filter, focused, matching a lane's whole path by its words,
     *     "bass velocity" Bass › Playing › Velocity; Show all that change, of the value lanes the filter shows, and Hide all,
     *     of every lane it shows; then the song's lanes, then each part's, under its name, its Values, each with how many times
     *     it changes, then its Playing, each with the range it plays; each ticked where it is shown, a tick showing it and an
     *     untick hiding it, kept in this browser. Escape in a filter with words clears it, and elsewhere closes the list,
     *     focus back on Lanes ▾, or where the
     *     key that opened it was pressed. An owner's list (<paramref name="only" />), opened by the button in its row's head,
     *     has its lanes alone.
     */
    function openLanes(opener = lanesButton, only = null) {
        closeMenu();
        if (song === null) return;
        const back = grid.contains(document.activeElement) ? document.activeElement : opener;
        menu = html("div", "map-menu map-lanes-menu");
        menu.setAttribute("role", "dialog");
        menu.setAttribute("aria-label", only === null ? "Choose lanes" : `Choose ${lowered(lanesNameOf(only))}`);
        menu.isLanes = true;
        const filter = html("input", "map-lanes-filter");
        filter.type = "search";
        filter.placeholder = "Filter";
        filter.setAttribute("aria-label", "Filter lanes");
        const showing = html("button", "map-lanes-show", "Show all that change");
        showing.type = "button";
        const hiding = html("button", "map-lanes-hide", "Hide all");
        hiding.type = "button";
        const actions = html("div", "map-lanes-actions");
        actions.append(showing, hiding);
        const list = html("div", "map-lanes-list");
        const items = [];
        let group = null;
        let section = null;
        for (const lane of allLanes().filter((x) => only === null || laneOwner(x) === only)) {
            const kind = lane.isPlaying ? "Playing" : "Values";
            if (group?.dataset.group !== lane.group) {
                group = html("div", "map-lanes-group");
                group.setAttribute("role", "group");
                group.setAttribute("aria-label", lane.group);
                group.dataset.group = lane.group;
                group.append(html("p", "map-lanes-group-name", lane.group));
                list.append(group);
                section = null;
            }
            // its values, then its playing lanes, each under its kind's name
            if (section?.dataset.kind !== kind) {
                section = html("div", "map-lanes-section");
                section.dataset.kind = kind;
                section.append(html("p", "map-lanes-kind", kind));
                group.append(section);
            }
            const box = document.createElement("input");
            box.type = "checkbox";
            box.value = lane.key;
            box.checked = chosenLanes.includes(lane);
            box.addEventListener("change", () => keepLanes([lane.key], box.checked));
            const item = html("label", "map-lanes-item");
            item.append(box, html("span", "map-lanes-name", lane.label));
            if (lane.isPlaying) item.append(html("span", "map-lanes-range", rangeText(lane.entry, lane.steps)));
            else if (lane.changes > 0) item.append(html("span", "map-lanes-changes", `changes ${lane.changes} ${lane.changes === 1 ? "time" : "times"}`));
            const path = `${lane.group} › ${kind} › ${lane.label}`;
            item.title = path;
            section.append(item);
            items.push({ lane, item, path: path.toLowerCase() });
        }
        // what the filter shows: the lanes whose path has every one of its words, the kinds and the groups that have any
        const applyFilter = () => {
            const words = filter.value.trim().toLowerCase().split(/\s+/).filter((x) => x !== "");
            for (const x of items) x.item.hidden = !words.every((word) => x.path.includes(word));
            for (const x of list.querySelectorAll(".map-lanes-section, .map-lanes-group")) x.hidden = [...x.querySelectorAll(".map-lanes-item")].every((y) => y.hidden);
        };
        filter.addEventListener("input", applyFilter);
        const filtered = () => items.filter((x) => !x.item.hidden).map((x) => x.lane);
        showing.addEventListener("click", () => keepLanes(filtered().filter((x) => !x.isPlaying && x.changes > 0).map((x) => x.key), true));
        hiding.addEventListener("click", () => keepLanes(filtered().map((x) => x.key), false));
        menu.append(filter, actions, list);
        const dialog = menu;
        // Escape clears the filter's words, or closes it, focus back on Lanes ▾; Shift+Tab from its filter back to Lanes ▾, as if the list followed it
        dialog.addEventListener("keydown", (event) => {
            if (event.key === "Tab" && event.shiftKey && event.target === filter) {
                event.preventDefault();
                opener.focus();
                return;
            }
            if (event.key !== "Escape") return;
            event.preventDefault();
            event.stopPropagation();
            if (event.target === filter && filter.value !== "") {
                filter.value = "";
                applyFilter();
                return;
            }
            closeMenu();
            // a lane's cell drawn again since, by a tick: the tab stop, which is the same cell or its nearest
            (back.isConnected ? back : grid.querySelector("[tabindex='0']"))?.focus();
        });
        dialog.addEventListener("focusout", leaveLanes);
        showMenu(opener, region);
        opener.setAttribute("aria-expanded", "true");
        filter.focus({ preventScroll: true });
    }

    /** Focus leaving a list of lanes, or what opened it while it is open, for anywhere but the two closes the list. */
    function leaveLanes(event) {
        const to = event.relatedTarget;
        if (menu?.isLanes !== true || to === null || menu.contains(to) || to === menu.owner) return;
        closeMenu();
    }

    lanesButton.addEventListener("focusout", leaveLanes);

    /** Tab from what opened a list of lanes, while it is open, into its filter, as if the list followed it. */
    function tabIntoList(event) {
        if (event.key !== "Tab" || event.shiftKey || menu?.isLanes !== true || menu.owner !== event.currentTarget) return;
        event.preventDefault();
        menu.querySelector(".map-lanes-filter").focus();
    }

    lanesButton.addEventListener("keydown", tabIntoList);

    /** A list of lanes opened by its button, or closed where it is open. */
    function toggleLanesList(opener, only = null) {
        if (menu?.owner === opener) closeMenu();
        else openLanes(opener, only);
    }

    lanesButton.addEventListener("click", () => toggleLanesList(lanesButton));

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
            const { start, end } = barSpan(song.view, appearance, i);
            box.style.left = `${(100 * (start - appearance.start)) / (appearance.end - appearance.start)}%`;
            box.style.width = `${(100 * (end - start)) / (appearance.end - appearance.start)}%`;
            box.addEventListener("click", (event) => {
                barBoxes()[barAt].tabIndex = -1;
                barAt = i;
                box.tabIndex = 0;
                selectBar(i);
                placeAt(start, event);
            });
            box.addEventListener("dblclick", () => playFrom(start));
            return box;
        });
        barStrip.replaceChildren(...boxes);
        markBars();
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

    // how early a note may sound and still be its appearance's, in seconds: one its timing or a grace note plays ahead of the
    // appearance's first beat, not a pushed 8th
    const SOUNDS_AHEAD = 0.05;

    /** Each cell's notes as one text, by its part and its appearance's identity, the tail's by its place in it, times from the appearance's start. */
    function hashesOf(view) {
        const hashes = new Map();
        for (const { part, notes } of rows) {
            view.appearances.forEach((x, c) => {
                const inside = notes.filter((n) => n.start >= x.start - SOUNDS_AHEAD && n.start < x.end - SOUNDS_AHEAD);
                hashes.set(`${part}|${columnKeys[c]}`, inside.map((n) => `${n.pitch},${(n.start - x.start).toFixed(2)},${(n.end - n.start).toFixed(2)},${n.velocity}`).join(";"));
            });
        }
        return hashes;
    }

    // --- what is selected, in words ---------------------------------------------------------------------------------------

    /** A section's role as a label says it, "Chorus", "Pre-chorus". */
    const roleLabel = (role) => capitalised(ROLE_NAMES[role] ?? role);

    /**
     *     A section's name for what of it is selected, as the switch has it: "every chorus (3 times)" for a section that plays
     *     more than once, "the 2nd chorus" for the one selected alone, else "the chorus".
     */
    function sectionName(appearance) {
        const times = song.view.appearances.filter((x) => x.id === appearance.id).length;
        const role = ROLE_NAMES[appearance.role] ?? appearance.role;
        if (isThis(selected)) return columnNames[selected.column];
        return times > 1 ? `every ${role} (${times} times)` : `the ${role}`;
    }

    /** The Selected tab's lines for what is selected: where it is, its name, Play from here, its bar pattern, its export, and the song's values at the corner. */
    function showSelected() {
        if (song === null || selected === null) return;
        // the control focused in the panel, found again by its key once the panel is drawn again; in a row's open popover,
        // which a remake closes, its (?) or its !
        const focusKey = about?.box.contains(document.activeElement) ? about.button.dataset.focusKey
            : selectedPanel.contains(document.activeElement) ? document.activeElement.dataset.focusKey : undefined;
        closeAbout();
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
        if (offersSwitch(selected)) lines.push(switchLine());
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
        // and, for a playing lane's cell, its Playing block
        const playing = selectedPlaying();
        if (playing !== null) lines.push(playingBlock(playing.lane, playing.column));
        const ends = selected.kind === "block" ? formSwitches(idOf(columnKeys[selected.column])) : null;
        if (ends !== null) lines.push(ends);
        const address = addressOf(selected);
        if (address !== null) {
            lines.push(takeLine(address, selected.kind === "block"));
            // and the section's concerns' takes, each a line of its own
            for (const concern of address.section === null ? [] : CONCERNS) {
                const line = concernLine({ ...address, part: null, concern });
                if (line !== null) lines.push(line);
            }
            // and, at a section's head or its block, its values
            if (address.section !== null && address.part === null) lines.push(sectionValues(address));
            // and its effects and tricks
            const effects = address.section !== null && address.part === null ? effectsAndTricks(address) : null;
            if (effects !== null) lines.push(effects);
        }
        // and, at a cell, its Values, who plays, where it rests too
        const playsAt = playsAddress(selected);
        if (playsAt !== null) lines.push(cellValues(playsAt));
        const plays = selected.kind === "cell" && address !== null ? howItPlays(address) : null;

        const letters = selected.kind === "cell" ? appearance.letters?.[row.part] : undefined;
        if (letters !== undefined) {
            const pattern = html("div", "map-selected-row");
            pattern.append(html("h4", null, "The bar pattern"), html("p", "map-letters", letters.map(letterOf).join(" ")));
            const at = letterAddress();
            if (at !== null) pattern.append(letterLine(at));
            else if (address !== null) pattern.append(html("p", "map-note", `Select a bar in the detail to take another of its pattern${address.part === "drum" ? ", or its fill where a bar is marked fill" : ""}.`));
            lines.push(pattern);
        }
        // the fill the bar selected starts, of a Drums cell
        const fill = fillAddress();
        if (fill !== null) lines.push(fillLine(fill));
        if (selected.kind === "corner") lines.push(valueRows());
        if (plays !== null) lines.push(plays);
        // and, at a row head, whether the part is in this song
        if (selected.kind === "row" && PARTS.includes(row.part)) lines.push(partRow(row.part));
        // and the part's export, none for a part left out, which plays nowhere
        if (row !== null && ownPlays(row.part) !== "off") {
            const exporting = html("button", "map-export", `${PART_NAMES[row.part]}, whole song (.mid)`);
            exporting.type = "button";
            exporting.title = `Download ${PART_NAMES[row.part].toLowerCase()} alone over the whole song, as a MIDI file`;
            exporting.addEventListener("click", () => exportPart(row));
            lines.push(exporting);
            // and, at a cell it plays in, the part in that appearance alone, the cell's own at Every too
            if (selected.kind === "cell" && appearance.plays.includes(row.part)) {
                const word = sectionWord(appearance.role);
                const range = html("button", "map-export-range", `${PART_NAMES[row.part]} in this ${word} (.mid)`);
                range.type = "button";
                range.title = `Download ${PART_NAMES[row.part].toLowerCase()} alone in this ${word}, as a MIDI file`;
                const column = selected.column;
                range.addEventListener("click", () => exportPart(row, column));
                lines.push(range);
            }
        }
        selectedPanel.replaceChildren(...lines);
        overrideHeads(selectedPanel);
        if (selected.lane !== undefined) highlightRow(selected.lane, selected.laneColumn ?? selected.column);
        // and the row a playing lane's link revealed
        if (linkedRow !== null) selectedPanel.querySelector(`[data-focus-key="${CSS.escape(`row:${linkedRow}`)}"]`)?.classList.add("is-highlighted");
        // a Remove gone with what it removed leaves its row's control focused
        const focusOf = (key) => selectedPanel.querySelector(`[data-focus-key="${CSS.escape(key)}"]`);
        // and a row's Use in every chorus or its other buttons, as Use for new songs too, or Same as before, gone with the
        // override they moved, its box
        const found = focusKey === undefined ? null : focusOf(focusKey) ?? (focusKey.startsWith("remove:") ? focusOf(focusKey.slice("remove:".length))
            : focusKey.startsWith("use:") ? focusOf(`box:${focusKey.slice("use:".length)}`)
            : focusKey.startsWith("same:") ? focusOf(`box:${focusKey.slice("same:".length)}`)
            : focusKey.startsWith("action:") ? focusOf(`box:${focusKey.slice("action:".length, focusKey.lastIndexOf(":"))}`)
            // and a point's line gone with its point, the next one's, else the one before's, else its row's box; the row's
            // slider gone with the point it added, that point's
            : focusKey.startsWith("point:") ? focusOf(`point:${Number(focusKey.split(":")[1]) - 1}:value`) ?? selectedPanel.querySelector(".map-playing-block .map-set-box")
            : focusKey.startsWith("lane:") ? focusOf("point:0:value") : null);
        found?.focus();
        showPhone();
    }

    // --- a phone's parts list (interaction §7) --------------------------------------------------------------------------------

    /**
     *     On a phone, a section selected as its block, which the parts list shows: the block of the appearance selected, the
     *     last block for one of the song's tail, else the first; a ghost stays selected, the list saying how to put it back.
     *     The rule of a phone's switch: the list's rows follow the header's switch, which is the block's, as a block's is at
     *     every width (switchKey); a cell's own switch, set at a wider width, is not the rows', and the block's stays when
     *     the width crosses 760 either way.
     */
    function selectForPhone() {
        if (!phone.matches || song === null || selected === null || selected.kind === "block" || selected.kind === "ghost") return;
        const column = selectedAppearance();
        const index = column === null ? laneItems.findIndex((x) => !x.isGhost) : laneIndexOf(column);
        if (index < 0) return;
        laneAt = index;
        rove(laneItems.map((x) => x.element), index);
        select(laneSelection(laneItems[index]));
    }

    /**
     *     Changes as a sheet over a phone's parts list, under the header, a dialog while it is open, the list and the lane
     *     under it inert; opened or closed, the focus going into it, or back to its button where <paramref name="refocus" />.
     */
    function openSheet(isOpen, refocus = true) {
        region.classList.toggle("is-sheet", isOpen);
        changesOpening.setAttribute("aria-expanded", String(isOpen));
        main.inert = isOpen;
        if (isOpen) {
            inspector.setAttribute("role", "dialog");
            inspector.setAttribute("aria-label", "Changes");
        } else {
            inspector.removeAttribute("role");
            inspector.removeAttribute("aria-label");
        }
        if (isOpen) {
            showTab(true);
            sheetClosing.focus();
        } else if (refocus) changesOpening.focus();
    }

    /**
     *     A phone's parts list: the switch in the header, where the section selected plays more than once, governing the
     *     list's takes; the section's name, its chords and its parts, a row each (phoneRow). Empty at a wider width, which
     *     has the grid and the inspector instead.
     */
    function showPhone() {
        if (!phone.matches || song === null || selected === null) {
            phoneReach.replaceChildren();
            phoneList.replaceChildren();
            return;
        }
        const focusKey = phoneList.contains(document.activeElement) ? document.activeElement.dataset.focusKey : undefined;
        const reachKey = phoneReach.contains(document.activeElement) ? document.activeElement.dataset.focusKey : undefined;
        phoneReach.replaceChildren(...(offersSwitch(selected) ? [switchLine()] : []));
        if (reachKey !== undefined) phoneReach.querySelector(`[data-focus-key="${CSS.escape(reachKey)}"]`)?.focus();
        const column = selectedAppearance();
        if (column === null) {
            phoneList.replaceChildren(html("p", "map-note", selected.kind === "ghost" ? "This section is dropped: its ⋯ puts it back." : "Select a section to see its parts."));
            return;
        }
        const appearance = song.view.appearances[column];
        // its chords: the one it starts on, though it changed to it before, and each change in it
        const first = chordChanges.findLastIndex((x) => x.seconds <= appearance.start + 0.01);
        const chords = chordChanges.filter((x, i) => i === first || (x.seconds > appearance.start + 0.01 && x.seconds < appearance.end - 0.01));
        const chordList = html("ul", "map-phone-chords");
        chordList.setAttribute("aria-label", "Chords");
        chordList.append(...chords.map((x) => {
            const chord = html("li", "map-chord", x.chord);
            chord.title = `${x.key}: ${x.chord}, ${minutesAndSeconds(x.seconds)}`;
            return chord;
        }));
        const parts = html("ul", "map-phone-parts");
        parts.setAttribute("aria-label", `Parts in ${sectionName(appearance)}`);
        rows.forEach((row, r) => {
            if (appearance.plays.includes(row.part)) parts.append(phoneRow(r, column));
        });
        phoneList.replaceChildren(html("h3", "map-phone-name", capitalised(sectionName(appearance))), chordList, parts);
        if (focusKey !== undefined) phoneList.querySelector(`[data-focus-key="${CSS.escape(focusKey)}"]`)?.focus();
    }

    /**
     *     A part's row in a phone's list: its name, its take's state as the take line says it, ‹ ⚄ › as the take line's, at
     *     the header's switch, and its mute and solo, the parts panel's, for listening only; the riff's twin's takes are the
     *     riff's, and its mute and solo too.
     */
    function phoneRow(r, column) {
        const { part, instrument } = rows[r];
        const name = PART_NAMES[part];
        const item = html("li", "map-phone-part");
        item.dataset.part = part;
        item.setAttribute("aria-label", name);
        const title = html("span", "map-phone-part-name", name);
        title.title = instrument;
        item.append(title);
        const cell = addressOf({ kind: "cell", row: r, column });
        if (cell === null) item.append(html("p", "map-take-state", `Plays the ${PART_NAMES[PARTNERS[part]].toLowerCase()}'s takes`));
        else {
            const address = { ...cell, at: isThis(selected) ? appearanceOf(song.view.appearances[column]) : null };
            const takes = getTakes();
            // nothing where it has no take, hidden as the take line's
            const said = html("p", "map-take-state", takeStateText(address, stateAt(takes, address.section, part, null, address.at)));
            said.hidden = said.textContent === "";
            item.append(said);
            const { list, at } = heardAt(takes, getHeard(), address.section, part, null, address.at);
            const of = `of the ${name.toLowerCase()}`;
            const controls = html("div", "map-take-controls");
            controls.append(
                takeButton("‹", "map-take-previous", () => stepTake(address, -1), { label: `Previous take ${of}`, disabled: at <= 0, focusKey: `${part}:previous` }),
                takeButton("⚄", "map-take-roll", () => roll(address), { label: `Another take ${of}`, focusKey: `${part}:roll` }),
                takeButton("›", "map-take-next", () => stepTake(address, 1), { label: `Next take ${of}`, disabled: at >= list.length - 1, focusKey: `${part}:next` }),
            );
            item.append(controls);
        }
        const key = part === "riffTwin" ? "riff" : part;
        const pressed = getListen(key);
        const listen = html("div", "map-phone-listen");
        for (const kind of ["mute", "solo"]) {
            const button = listenButton(kind, name, pressed[kind], () => toggleListen(key, kind));
            button.dataset.focusKey = `${part}:${kind}`;
            listen.append(button);
        }
        item.append(listen);
        return item;
    }

    // a phone's width reached or left: the list or the grid, the section selected as a block for the list, Changes' rows
    // as each width offers them; the sheet closed, the focus it had going to the section selected, or the map
    phone.addEventListener("change", () => {
        if (song === null) return;
        if (!phone.matches && region.classList.contains("is-sheet")) {
            const hadFocus = inspector.contains(document.activeElement);
            openSheet(false, false);
            if (hadFocus) {
                const column = selectedAppearance();
                const element = column === null ? laneItems[laneAt]?.element : blocks[column] ?? laneItems[laneAt]?.element;
                (element ?? region).focus();
            }
        }
        selectForPhone();
        showPhone();
        showChanges();
    });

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
            html("p", null, `${coarse ? "Use a section's ⋯ to move it" : "Drag a section to move it, or use its ⋯"}. On the lane, Delete drops it. Every change is listed in Changes and can be undone. Nothing here changes other songs, except Use for new songs too and Edit genres.`),
            html("p", null, "⚄ plays another take of what you select."),
            html("p", null, "How it plays sets a part's rhythm and feel in a section."),
            ...(window.matchMedia("(max-width: 759px)").matches ? [] : [html("p", null, `▾ beside a part shows its lanes and ☰ chooses them. ${coarse ? "Tap a value or a chord on a lane to choose another." : "Click a value or a chord on a lane to choose another. Drag along a lane to draw over several sections, and up or down where it is a number."}`)]),
            html("p", null, `Every section or This section${coarse ? "" : " (A)"} chooses how far a change reaches.${coarse ? "" : " On a part's row, V shows or hides its lanes and Shift+V chooses them. On a section, C chooses its chords."}`),
            html("p", null, "Each value plays as the song made it unless you override it."),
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
     *     A block's switches of the song's ends, the order's actions being its ⋯'s and the lane's keys: the first's The intro
     *     plays, the last's The last chorus plays twice; null where it has neither.
     */
    function formSwitches(id) {
        const form = formNow();
        const view = song.view;
        const { index, count } = placeOf(id);
        const group = html("div", "map-order");
        group.setAttribute("role", "group");
        group.setAttribute("aria-label", `${capitalised(nameOf(form.base, id))}: the song's ends`);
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
        return group.childElementCount === 0 ? null : group;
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
        const sets = getSets();
        const values = getValues();
        // this song's own values, in the corner's order, and the parts it plays or leaves out of its own, in the rows' order
        const valuesSet = song.values.rows.filter((x) => x.key in values);
        const partsSet = ROW_PARTS.filter((part) => partPlays(values, part) !== undefined);
        // and the song's own values a link held that this version cannot use, by their names
        const unused = [
            ...unusedLinesOf(getUnused()),
            ...song.values.rows.filter((x) => x.key in getUnusedValues()).map((x) => ({ value: x.key, text: `its ${lowered(x.name)}` })),
            ...getUnusedTakes().map((x, take) => ({ take, text: unusedTakeText(x) })),
            ...getUnusedSets().map((x, set) => ({ set, text: unusedSetText(x) })),
        ];
        const { lines, notApplied } = linesOf(form);
        // the takes the song plays, by the place each is first heard, an appearance's own in its appearance, and those of a
        // section it plays nowhere now
        const firstOf = (edit) => (edit.section === null ? Number.MAX_SAFE_INTEGER : firstColumnOf(edit) ?? -1);
        const isGone = (take) => !isAcross(take) && sectionOf(take.section).columns.length === 0;
        // and a take the song did not play, a bar pattern's or an appearance's, with why
        const takesRefused = takes.filter((x) => !isGone(x)).map((take) => ({ take, reason: takeNotApplied(take) })).filter((x) => x.reason !== null);
        const applied = takes.filter((x) => !isGone(x) && !takesRefused.some((y) => y.take === x)).sort((a, b) => firstOf(a) - firstOf(b) || placeInSection(a) - placeInSection(b));
        const takesSkipped = takes.filter(isGone);
        // and your sets, those the song plays by the same places, then their parts, and those it did not apply, with why
        const setsSkipped = sets.map((set) => ({ set, reason: setNotApplied(set) })).filter((x) => x.reason !== null);
        const setsApplied = setChangeRows(sets.filter((x) => !setsSkipped.some((y) => y.set === x)));
        // and your point lists, a row each, those the song applied none of under Not applied, with why (daw §5, Messages and Changes)
        const points = getPoints().map((list) => ({ list, text: pointsLine(list), left: pointsNotApplied(list) }));
        const pointsApplied = points.filter((x) => x.left === null || !x.left.isWhole);
        const pointsSkipped = points.filter((x) => x.left !== null && x.left.isWhole);
        const isEdited = form !== null || takes.length > 0 || sets.length > 0 || points.length > 0 || valuesSet.length > 0 || partsSet.length > 0;
        const fromServer = (song.view.edits?.notApplied ?? []).filter((x) => x.edit !== "take" && x.edit !== "set");
        const serverSkipped = isEdited ? fromServer : [];
        const count = lines.length + notApplied.length + serverSkipped.length + unused.length + takes.length + setsApplied.length + setsSkipped.length + points.length + valuesSet.length
            + partsSet.length;
        changesTab.textContent = `Changes (${count})`;
        changesOpening.textContent = changesTab.textContent;
        const parts = [];
        // a row's target, which selects it; on a phone, whose list has no grid to select it in, its text alone, the row
        // offering only ✕ and Hear it
        const targetOf = (text, title, run) => {
            if (phone.matches) return html("span", "map-take-target", text);
            const target = html("button", "map-take-target", text);
            target.type = "button";
            target.title = title;
            target.addEventListener("click", run);
            return target;
        };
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
        // your settings for every song, which a phone's sheet leaves out, as a phone offers no values (interaction §7); the
        // sheet keeps the section-level buttons, of the order, the sections kept and Save a copy, as the tab has them
        const every = phone.matches ? null : everyGroup();
        if (!isEdited && unused.length === 0) {
            parts.push(html("p", "map-no-changes", "No changes: this is the song as RMG made it"));
            if (every !== null) parts.push(every);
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
            if (applied.length + setsApplied.length + pointsApplied.length + valuesSet.length + partsSet.length > 0) {
                const inSong = html("section", "map-takes");
                inSong.append(html("h4", null, "In this song"));
                // the song's own values first, each selecting its row
                const valueList = html("ul", "map-lines");
                for (const row of valuesSet) {
                    const text = valueChangeText(row, values[row.key]);
                    const item = html("li", "map-line map-value-row");
                    item.append(targetOf(text, `Select the song's ${lowered(row.name)}`, () => selectValue(row.key)), remove(text, () => removeValue(row)));
                    if (!phone.matches) item.append(useForNewButton(row));
                    valueList.append(item);
                }
                for (const part of partsSet) {
                    const text = partChangeText(part);
                    const item = html("li", "map-line map-value-row map-part-row");
                    item.append(targetOf(text, `Select the ${PART_NAMES[part].toLowerCase()}'s row`, () => selectRow(part)), remove(text, () => bringBack(part)));
                    if (!phone.matches) item.append(partForNewButton(part));
                    valueList.append(item);
                }
                if (valuesSet.length + partsSet.length > 0) inSong.append(valueList);
                // the takes and the sets in place order: by their section's first place, its every appearance's first, then each
                // appearance's own by its place; within them the section's own take first, its concerns', then by part, a part's take before its sets;
                // the parts' across the song last
                const sectionFirst = (edit) => (edit.section === null ? Number.MAX_SAFE_INTEGER : sectionOf(edit.section).columns[0] ?? -1);
                const placeOf = (edit) => (appearanceOfEdit(edit) === null ? -1 : firstOf(edit));
                const items = [
                    ...applied.map((take) => ({ first: sectionFirst(take), place: placeOf(take), part: placeInSection(take), kind: 0, take })),
                    ...setsApplied.map((row) => ({ first: sectionFirst(row.set), place: placeOf(row.set), part: isHeadValue(row.set.choice) ? -1 : ROW_PARTS.indexOf(rowOfSet(row.set)), kind: 1, row })),
                    // a bracket's list before every section's or after it
                    ...pointsApplied.map((listed) => ({
                        first: listed.list.bracket === "intro" ? -2 : listed.list.bracket === "ending" ? Number.MAX_SAFE_INTEGER : sectionFirst(listed.list), place: placeOf(listed.list), part: ROW_PARTS.indexOf(pointsLane(listed.list.choice)?.part ?? null), kind: 2, listed,
                    })),
                ].sort((a, b) => a.first - b.first || a.place - b.place || a.part - b.part || a.kind - b.kind);
                const list = html("ul", "map-lines");
                for (const { take, row, listed } of items) {
                    if (listed !== undefined) {
                        const item = html("li", "map-line map-points-row");
                        item.append(targetOf(listed.text, `Select ${lowered(listed.text.slice(0, listed.text.lastIndexOf(":")))}`, () => selectPoints(listed.list)),
                            remove(listed.text, () => removePoints(listed.list)));
                        if (listed.left !== null) item.append(html("span", "map-note", `not applied: ${listed.left.reason}`));
                        list.append(item);
                        continue;
                    }
                    if (take !== undefined) {
                        const name = takeName(take.section, take.part, take.role, letterOfTake(take), appearanceOfEdit(take), concernOfTake(take), fillOfTake(take));
                        const text = `${name}: ${takeText(take.take)}`;
                        const item = html("li", "map-line map-take-row");
                        item.append(targetOf(text, `Select ${lowered(name)}`, () => selectTake(take)), remove(text, () => removeTake(take)));
                        const from = takeStart(take);
                        if (from !== null) {
                            const hear = html("button", "map-hear-it", "Hear it");
                            hear.type = "button";
                            hear.title = `Play from where ${lowered(name)} is first heard`;
                            hear.addEventListener("click", () => playFrom(from));
                            item.append(hear);
                        }
                        list.append(item);
                        continue;
                    }
                    const item = html("li", "map-line map-set-row");
                    item.append(targetOf(row.text, `Select ${lowered(row.target)}`, () => selectSet(row.set, row.tab)), remove(row.text, () => removeSetRow(row)));
                    for (const rule of setOverridden(row.set.section, row.set.choice, appearanceOfEdit(row.set), "set", optionTold(row.set))) item.append(html("span", "map-note", `played otherwise: ${rule}`));
                    list.append(item);
                }
                inSong.append(list);
                parts.push(inSong);
            }
            if (notApplied.length + serverSkipped.length + unused.length + takesSkipped.length + takesRefused.length + setsSkipped.length + pointsSkipped.length > 0) {
                const skipped = html("section", "map-not-applied");
                skipped.append(html("h4", null, "Not applied"));
                const reasons = new Map();
                for (const x of notApplied) reasons.set(x.reason, [...(reasons.get(x.reason) ?? []), { text: x.text, run: () => removeLine(x) }]);
                for (const x of serverSkipped) reasons.set(x.reason, [...(reasons.get(x.reason) ?? []), { text: x.edit === "form" ? "your order" : x.edit, run: () => restoreOrder() }]);
                for (const take of takesSkipped) {
                    const reason = `the song has no ${ROLE_NAMES[take.role] ?? "such section"} now`;
                    const text = `${takeName(take.section, take.part, take.role, letterOfTake(take), appearanceOfEdit(take), concernOfTake(take), fillOfTake(take))}: ${takeText(take.take)}`;
                    reasons.set(reason, [...(reasons.get(reason) ?? []), { text, run: () => removeTake(take) }]);
                }
                for (const { take, reason } of takesRefused) {
                    const text = `${takeName(take.section, take.part, take.role, letterOfTake(take), appearanceOfEdit(take), concernOfTake(take), fillOfTake(take))}: ${takeText(take.take)}`;
                    reasons.set(reason, [...(reasons.get(reason) ?? []), { text, run: () => removeTake(take) }]);
                }
                for (const { set, reason } of setsSkipped) {
                    const text = setLine(set);
                    reasons.set(reason, [...(reasons.get(reason) ?? []), { text, run: () => removeSetRow({ set, target: overrideTarget(set), gone: [set] }) }]);
                }
                for (const { list, text, left } of pointsSkipped) reasons.set(left.reason, [...(reasons.get(left.reason) ?? []), { text, run: () => removePoints(list) }]);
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
            if (every !== null) parts.push(every);
            // the song as it is now kept in So far beside the one changes go on in
            const copy = html("button", "map-save-copy", "Save a copy in So far");
            copy.type = "button";
            copy.addEventListener("click", () => saveCopy());
            parts.push(copy);
        }
        changesPanel.replaceChildren(...parts);
    }

    /**
     *     Downloads a part alone: the song's file with its channels and the conductor's track only, over the whole song, or,
     *     given a column, over its appearance, its notes the appearance's as a cell counts them (SOUNDS_AHEAD). The file is
     *     named by the song, the part and, for an appearance, its label as its block shows it, "…-bass-chorus-2.mid".
     */
    function exportPart({ part, channels }, column = null) {
        const appearance = column === null ? null : song.view.appearances[column];
        const file = appearance === null ? keepChannels(song.file, new Set(channels))
            : keepRange(song.file, new Set(channels), appearance.start, appearance.end, SOUNDS_AHEAD);
        if (file === null) return;
        const range = appearance === null ? "" : `-${columnLabels[column].toLowerCase().replace(/ /g, "-")}`;
        const url = URL.createObjectURL(new Blob([file], { type: "audio/midi" }));
        const link = document.createElement("a");
        link.href = url;
        link.download = `${song.fileName}-${part.replace(/[A-Z]/g, (x) => `-${x.toLowerCase()}`)}${range}.mid`;
        link.click();
        setTimeout(() => URL.revokeObjectURL(url), 60_000);
    }

    // a scroll of the lanes the map did not make is yours, which stops them following the playhead; the overview's window
    // follows them either way
    scroller.addEventListener("scroll", () => {
        if (Math.abs(scroller.scrollLeft - scrolledTo) > 1) isFollowing = false;
        scrolledTo = scroller.scrollLeft;
        showWindow();
        // and the ruler's marks and the scroll row's bar with them, once a frame
        if (scrollFrame === null) {
            scrollFrame = requestAnimationFrame(() => {
                scrollFrame = null;
                showScrolled();
            });
        }
    });

    // the scroll row's bar dragged, or scrolled by a wheel over it, scrolls the lanes as yours, as the overview's click does,
    // before a tick can follow the playhead from where they were; where it is where the lanes last put it, nothing, though
    // they have been scrolled on since
    scrollBar.addEventListener("scroll", () => {
        if (Math.abs(scrollBar.scrollLeft - barScrolledTo) <= 1) return;
        isFollowing = false;
        scrollLanes(scrollBar.scrollLeft);
    });

    // a press on the ruler shows the playhead under the pointer, and a drag moves it, the song put there once, when it is
    // let go of
    rulerTrack.addEventListener("pointerdown", (event) => {
        if (song === null || !isReady || laid.width === 0 || event.button !== 0) return;
        rulerTrack.setPointerCapture(event.pointerId);
        isScrubbing = true;
        scrub(rulerTime(event));
    });
    rulerTrack.addEventListener("pointermove", (event) => {
        if (isScrubbing) scrub(rulerTime(event));
    });
    rulerTrack.addEventListener("pointerup", (event) => {
        if (!isScrubbing) return;
        isScrubbing = false;
        seekTo(rulerTime(event));
    });
    // a drag cancelled, by a touch turning into a scroll, leaves the song where it is
    rulerTrack.addEventListener("pointercancel", () => {
        if (!isScrubbing) return;
        isScrubbing = false;
        showPlayhead(playheadAt, false);
        time.textContent = `${elapsedShown} / ${total}`;
    });

    // the ruler's keys, from the playhead while the song plays and from the cursor otherwise: → the next bar's start, ← the
    // bar's own, or the one before within a moment of its start, Home and End the song's; and the keys of playing
    rulerTrack.addEventListener("keydown", (event) => {
        if (song === null) return;
        if (playingKey(event)) {
            event.preventDefault();
            return;
        }
        if (event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
        const { bars, seconds } = song.view;
        const from = isPlaying ? playheadAt : cursorAt ?? playheadAt;
        const at = Math.max(bars.findLastIndex((x) => x <= from + 1e-6), 0);
        const to = event.key === "ArrowRight" ? bars[at + 1] ?? seconds
            : event.key === "ArrowLeft" ? (from - bars[at] < BAR_BACK ? bars[Math.max(at - 1, 0)] : bars[at])
            : event.key === "Home" ? 0
            : event.key === "End" ? seconds
            : null;
        if (to === null) return;
        event.preventDefault();
        if (isReady) seekTo(to);
    });

    // a click on the overview scrolls the lanes to its time, a quarter in from the left of what they show, as yours
    overview.addEventListener("click", (event) => {
        if (song === null || laid.width === 0) return;
        const box = overview.getBoundingClientRect();
        const share = Math.min(Math.max((event.clientX - box.left) / box.width, 0), 1);
        isFollowing = false;
        scrollLanes(share * laid.width - FOLLOW_AT * visibleWidth());
    });

    // the scale's keys, wherever the map has focus but in a field: − narrower, = or + wider, 0 the song's whole length
    region.addEventListener("keydown", (event) => {
        if (event.ctrlKey || event.metaKey || event.altKey || event.target.closest("input, select, textarea, [contenteditable]")) return;
        if (event.key === "-") zoom(-1);
        else if (event.key === "=" || event.key === "+") zoom(1);
        else if (event.key === "0") setScale("fit");
        else return;
        event.preventDefault();
    });

    // the lanes laid out again, and the notes drawn again, to the width the window leaves them as it changes; the inspector
    // kept under the header, whatever its height
    let lastWidth = 0;
    const resized = new ResizeObserver(() => {
        region.style.setProperty("--header-height", `${header.offsetHeight}px`);
        // the page's own scrolling to a cell or a block, a focus's or a click's, stops short of the header and the ruler
        // stuck under it, and of the scroll row on the window's bottom, rather than leaving what it scrolled to behind them
        document.documentElement.style.setProperty("--map-covered", `${header.offsetHeight + ruler.offsetHeight}px`);
        document.documentElement.style.setProperty("--map-covered-bottom", `${scrollRow.offsetHeight}px`);
        const width = scroller.clientWidth;
        if (width !== lastWidth) {
            lastWidth = width;
            layOut();
            drawNotes();
            drawDetail();
        }
    });

    return {
        element: region,
        get isOpen() {
            return !region.hidden;
        },
        open() {
            region.hidden = false;
            resized.observe(scroller);
            resized.observe(header);
            layOut();
            drawNotes();
            drawDetail();
            selectForPhone();
        },
        close() {
            endDrawing();
            // no row below the lanes once they are closed
            if (messageText.textContent === toldBelow) tell("");
            region.hidden = true;
            openSheet(false, false);
    changesOpening.setAttribute("aria-controls", "map-inspector");
            resized.disconnect();
        },
        /**
         *     Shows a song: its view (the server's), its notes (notes.js), its report (X-Song-Settings), its harmony
         *     (harmony.js), the values its bar shows, each a name and a value, each part's instrument, by its program, and its
         *     file and the name it is downloaded under, which a part's export is made from and named by, its seed and its genre, as asked for. Focus
         *     and the selection stay where they were, as far as the song has them; a song of another seed opens every
         *     switch at Every.
         */
        show({ view, notes, report, harmony, values, instruments, file, fileName, seed, genre, form = null, edit = null }) {
            if (seed === undefined) throw new Error("The map shows a song by its seed.");
            const hadFocus = region.contains(document.activeElement)
                ? (blocksBox.contains(document.activeElement) ? "lane" : inLanes(document.activeElement) ? null : grid.contains(document.activeElement) ? "grid" : barStrip.contains(document.activeElement) ? "bars" : null)
                : null;
            const lanesFocused = laneFocus();
            // a lane's values open stay open, at the same section, where the song made again has them
            const open = menu?.values === undefined || song?.seed !== seed ? null : { ...menu.values, was: columnKeys[menu.values.column], focused: menu.contains(document.activeElement) ? itemOf(document.activeElement) : null };
            closeMenu();
            sectionLane.classList.remove("is-remaking");
            // how many songs it has shown, which a test waits on
            region.dataset.shown = String(Number(region.dataset.shown ?? 0) + 1);
            const keysBefore = columnKeys;
            const seedBefore = song?.seed;
            const viewBefore = song?.view;
            if (song?.seed !== seed) {
                atThis.clear();
                endDrawing();
            }
            // what it was made from but for the edits of its sections, by which another song is told from an edit of this one
            song = { view, file, fileName, values, form, seed, report, made: JSON.stringify([seed, genre, getValues(), getEvery()]) };
            tempoChanges = harmony;
            const names = namesOf(view);
            let tails = 0;
            columnKeys = names.map((x) => (x.id === null ? `tail.${tails++}` : x.key));
            columnNames = names.map((x) => x.name);
            columnLabels = names.map((x) => x.label);
            moveCurveInto(viewBefore, keysBefore.join() === columnKeys.join());
            // the lanes grid's tab stop at the same appearance, by its identity, else at its lane's first; at the intro, or the
            // ending, still there
            const valueKeyBefore = keysBefore[valueAt.column];
            const endingBefore = keysBefore.filter((x) => !x.startsWith("tail")).length;
            const isEndingBefore = valueAt.column === endingBefore;
            if (isEndingBefore) valueAt = { key: valueAt.key, column: columnKeys.filter((x) => !x.startsWith("tail")).length };
            else if (valueKeyBefore !== undefined) valueAt = { key: valueAt.key, column: Math.max(columnKeys.indexOf(valueKeyBefore), 0) };
            rows = rowsOf(view, report, notes, instruments);
            showSongBar(values.chips);
            showOverview(view);
            showSections(view, names, form);
            showEnergy(view);
            showChords(view, harmony);
            showGrid(view, names);
            gridAt = { row: Math.min(gridAt.row, rowHeads.length), column: Math.min(gridAt.column, heads.length) };
            showLanesGrid(lanesFocused);
            layOut();
            // the playhead and the cursor where they were last put, along the song's new length, until the player has the song
            if (!region.hidden && !isScrubbing) showPlayhead(playheadAt, false);
            showCursor();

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
                    const isTarget = isTake ? isTakeTarget(edit.section, edit.part, part, c, edit.at ?? null, edit.fill ?? false) : (edit.targets ?? [edit.target]).includes(key);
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
            // the song as RMG made it, heard unedited, is not what the next change is compared with
            if (!isUnedited) lastHashes = hashes;
            const columnOf = (key) => columnKeys.indexOf(key);
            const lastColumn = laneItems.findLast((x) => !x.isGhost)?.column;
            const hear = edit === null ? null
                : edit.join === "end" && lastColumn !== undefined ? barBefore(view, view.appearances[lastColumn].end)
                : edit.join !== null && columnOf(edit.join) >= 0 ? barBefore(view, view.appearances[columnOf(edit.join)].start)
                // a fill's from where it starts, before the appearance it leads into
                : edit.fill && edit.target !== null && view.appearances[columnOf(edit.target)]?.fill != null ? view.appearances[columnOf(edit.target)].fill.start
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
            // a lane's cell selected at the intro still the intro's, at the ending the new ending's, at an appearance its own
            if (next.laneColumn !== undefined) next = { ...next, laneColumn: next.laneColumn < 0 ? -1 : next.laneColumn >= endingBefore ? endingColumn() : next.column };
            const isLaneFocused = hadFocus === "lane" || (wanted?.hadFocus ?? false);
            wanted = null;
            laneAt = Math.min(laneAt, Math.max(laneItems.length - 1, 0));
            if (laneItems.length > 0) rove(lanes_, laneAt);
            if (!isInLanes) stopAt(gridElement(gridAt));
            // the map opens with the song selected
            const fits = (next.column === undefined || next.column < heads.length) && (next.row === undefined || next.row < rowHeads.length);
            const barKept = bar;
            select(fits ? next : { kind: "corner" });
            selectForPhone();
            // and the bar selected in it, where it is the same place's and the section still has it
            const isBarKept = barKept !== null && selected.kind === was.kind && selected.kind === "cell" && barKept < barBoxes().length;
            if (isBarKept) {
                barBoxes().forEach((x, i) => (x.tabIndex = i === barKept ? 0 : -1));
                barAt = barKept;
                selectBar(barKept);
            }
            if (loopAt !== null && loopAt >= view.appearances.length) loopAt = null;
            // a lane's cell focused again, where its lane or its appearance is gone another, selected
            if (inLanes(document.activeElement) && (selected.lane !== valueAt.key || (selected.laneColumn ?? selected.column) !== valueAt.column)) selectLaneCell(valueAt.key, valueAt.column);
            if (isLaneFocused && laneItems.length > 0) laneItems[laneAt].element.focus();
            if (hadFocus === "bars" && isBarKept) barBoxes()[barAt].focus();
            else if (hadFocus === "grid" || hadFocus === "bars") gridElement(gridAt).focus();
            showChanges();
            showBadges();
            lastWidth = 0;
            drawNotes();
            showDrawing();
            showCurve();
            // on the item the keys had come to
            if (open !== null && columnOf(open.was) >= 0 && openValues({ key: open.key, column: columnOf(open.was), x: open.x })) {
                [...menu.querySelectorAll("button")].find((x) => itemOf(x) === open.focused)?.focus();
            }
            return { others, hear, same };
        },
        /** Shows your order as the page has it now, in Changes and Selected, before the song made by it comes. */
        refresh() {
            if (song === null) return;
            showSongBar(song.values.chips);
            showLanesGrid();
            showDrawing();
            showCurve();
            showChanges();
            showSelected();
            showBadges();
        },
        /** The song no longer being made again, its marks taken off, as a change it could not be made with leaves it as it was. */
        notRemaking() {
            sectionLane.classList.remove("is-remaking");
            for (const row of cells) for (const cell of row) cell.classList.remove("is-remaking");
        },
        /** Whether a change can be taken back, and one taken back taken again. */
        setHistory({ canUndo, canRedo }) {
            undoing.disabled = !canUndo;
            redoing.disabled = !canRedo;
        },
        /** Shows every part's mute and solo as the page has them, in a phone's list. */
        showListening() {
            showPhone();
        },
        /** Whether the song is heard as RMG made it, Hear unedited pressed in, your changes kept for when it is not. */
        setUnedited(unedited) {
            isUnedited = unedited;
            unediting.setAttribute("aria-pressed", String(unedited));
            region.classList.toggle("is-unedited", unedited);
        },
        /** Shows the Changes tab, as an edited link opens it. */
        openChanges() {
            showTab(true);
        },
        /** Moves the playhead, over the lanes and the strip, to a time in the song. */
        tick(seconds) {
            playheadAt = seconds;
            if (song === null || region.hidden) return;
            showCursor();
            // left where the ruler is dragged to, until it is let go of
            if (!isScrubbing) showPlayhead(seconds, true);
            showLaneValues();
        },
        /** Puts the cursor, where Play starts and Stop returns, at a time in the song, null for none; the ruler shows it. */
        setCursor(seconds) {
            cursorAt = seconds;
            showPosition();
            showAddAtCursor();
            showCursor();
            showLaneValues();
        },
        /** The span the loop plays, in seconds, while it is on and a section has been selected; none otherwise. */
        get loop() {
            if (!isLooping || song === null || loopAt === null) return null;
            const { start, end } = song.view.appearances[loopAt];
            return { start, end };
        },
        /** The song's name as the song panel shows it, ✎ where it has changes of yours, and its full name in its title. */
        setName(text, title) {
            name.textContent = text;
            name.title = title;
        },
        /** Where the song is and its length, as the song panel shows them under its bar. */
        setTime(elapsed, length) {
            total = length;
            elapsedShown = elapsed;
            // the ruler's time shown while it is dragged
            if (!isScrubbing) time.textContent = `${elapsed} / ${length}`;
        },
        /** What the page's status line says, said again in the header. */
        say(text, isError, actions = []) {
            messageText.textContent = text;
            // whole where it is cut
            messageText.title = text;
            message.replaceChildren(messageText, ...actions.map(({ label, action }) => {
                const button = html("button", "map-message-action", label);
                button.type = "button";
                button.addEventListener("click", action);
                return button;
            }));
            message.classList.toggle("error", isError);
        },
        /** Whether the song plays, which Play shows as Pause; played again, the lanes follow it again. */
        setPlaying(playing) {
            if (playing && !isPlaying) isFollowing = true;
            isPlaying = playing;
            showLaneValues();
            play.querySelector("path").setAttribute("d", playing ? PAUSE_ICON : PLAY_ICON);
            play.setAttribute("aria-label", playing ? "Pause" : "Play");
        },
        /** The song played from a time in it, by Play from here or a seek: the lanes follow the playhead again. */
        follow() {
            isFollowing = true;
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
