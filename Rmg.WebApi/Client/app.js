import { minutesAndSeconds, showStatus } from "./text.js";
import {
    DRUM_KITS,
    INSTRUMENT_FAMILIES,
} from "./instruments.js";
import { hideWork, showWork } from "./busy.js";
import { encodeMp3, renderSong } from "./export.js";
import { createMediaControls } from "./media-session.js";
import { getPlayer } from "./player.js";
import { mapPrograms } from "./midi-filter.js";
import { createPulse } from "./pulse.js";
import {
    askToPersist,
    forget,
    isAutoplaying,
    isKeeping,
    keep,
    keepHistory,
    keepGenre,
    keepAnyGenre,
    recallAnyGenre,
    keepGenreCopies,
    keepGenres,
    keepRating,
    keepSettings,
    recall,
    recallHistory,
    recallRating,
    recallGenre,
    recallGenreCopies,
    recallGenres,
    recallSettings,
    setAutoplaying,
    setKeeping,
} from "./storage.js";
import {
    DRUM_GROUPS,
    DRUM_PIECES,
    FACETS,
    formatSettings,
    fromStep,
    givenCount,
    identityOf,
    LAST_STEP,
    MIDDLE_STEP,
    parseSettings,
    PARTS,
    readSeed,
    readSongLink,
    toStep,
} from "./settings.js";
import { applyReport, defaultSettings, givenOnly, isEveryPartOff, noGenre, requestFor } from "./song-settings.js";
import { asGenre, byName, endsOf, hasAGenre, isSameGenre, nestedChoices, presetById, presetOf, PRESETS, sameName } from "./genres.js";
import { createGenreEditor } from "./genre-editor.js";
import { createGenreManager } from "./genre-manager.js";
import { since, tell, track } from "./tally.js";
import { harmonyAt, readHarmony } from "./harmony.js";
import { createMap } from "./map.js";
import { formRequest, placeAcross, rebuild } from "./order.js";
import { firstSentence, readSets, serve, servedEntries, setsRequest } from "./sets.js";
import { countValues, genreOfValue, genreValueOf, inOrder, isValuesRead, overlaid, overriddenBy, PARTS_VALUE, SONG_VALUES, usable, withoutValues, withPart } from "./song-values.js";
import { readTakes, takesRequest } from "./takes.js";
import { readNotes } from "./notes.js";
import { listenButton } from "./listen.js";
import { createListeningIndex, createListeningStrip, givenSettings, listeningQuestion, loadQuestions, patchedChoices } from "./listening.js";

const PLAY_ICON = "M8 5v14l11-7z";
const PAUSE_ICON = "M7 5h3.5v14H7zM13.5 5H17v14h-3.5z";

const elements = {
    soundFont: document.getElementById("soundfont"),
    soundFontName: document.getElementById("soundfont-name"),
    soundFontSummary: document.querySelector("#soundfont-panel > summary"),
    nowPlaying: document.querySelector(".now-playing"),
    libraryRow: document.getElementById("library-row"),
    library: document.getElementById("library"),
    libraryLicense: document.getElementById("library-license"),
    keep: document.getElementById("keep"),
    seed: document.getElementById("seed"),
    generate: document.getElementById("generate"),
    compositionState: document.getElementById("composition-state"),
    partsState: document.getElementById("parts-state"),
    allOff: document.getElementById("all-off"),
    songSettings: document.getElementById("song-settings"),
    genreRow: document.getElementById("genre-row"),
    seedInput: document.getElementById("seed-input"),
    generateSeeded: document.getElementById("generate-seeded"),
    history: document.getElementById("history"),
    clearHistory: document.getElementById("clear-history"),
    download: document.getElementById("download"),
    exportMp3: document.getElementById("export-mp3"),
    share: document.getElementById("share"),
    map: document.getElementById("map"),
    songPanel: document.querySelector(".song-panel"),
    shareLabel: document.getElementById("share-label"),
    bitrate: document.getElementById("bitrate"),
    previous: document.getElementById("previous"),
    next: document.getElementById("next"),
    play: document.getElementById("play"),
    stop: document.getElementById("stop"),
    seek: document.getElementById("seek"),
    elapsed: document.getElementById("elapsed"),
    total: document.getElementById("total"),
    harmony: document.getElementById("harmony"),
    sections: document.getElementById("seek-sections"),
    volume: document.getElementById("volume"),
    volumeValue: document.getElementById("volume-value"),
    autoplay: document.getElementById("autoplay"),
    songVolume: document.getElementById("song-volume"),
    songVolumeValue: document.getElementById("song-volume-value"),
    mixer: document.getElementById("mixer"),
    status: document.getElementById("status"),
    statusActions: document.getElementById("status-actions"),
    ratingsNote: document.getElementById("ratings-note"),
    version: document.getElementById("version"),
    like: document.getElementById("like"),
    dislike: document.getElementById("dislike"),
};

// how near the cursor the song is still at it, in seconds, which a second Stop takes to the song's start and the map's
// ruler hides the cursor's mark within
const AT_CURSOR = 0.05;

/** The map of the song (map.js), the page's editing view, playing it through the song panel's player. */
const map = createMap({
    back: () => leaveView(),
    playOrPause: () => playOrPause(),
    stop: () => elements.stop.click(),
    playFrom,
    seekTo,
    putCursor: setCursor,
    atCursor: AT_CURSOR,
    getForm: () => pageForm,
    getTakes: () => pageTakes,
    getSets: () => pageSets,
    getPoints: () => pagePoints,
    getValues: () => pageValues,
    getEvery: () => everySongSettings(),
    letChoose: (key) => letSongChoose(key),
    getChoices: () => genreChoices,
    getSectionOptions: servedEntries,
    getHeard: () => [pageTakes, songTakes, ...editHistory.undo.map((x) => x.state.takes), ...editHistory.redo.map((x) => x.state.takes)],
    getUnused: () => songUnused,
    getUnusedValues: () => songUnusedValues,
    getUnusedTakes: () => songUnusedTakes,
    getUnusedSets: () => songUnusedSets,
    change: (state, edit) => changeEdits(state, edit),
    removeUnused: (line) => removeUnused(line),
    saveCopy: () => saveCopy(),
    undo: () => stepHistory(true),
    redo: () => stepHistory(false),
    toggleUnedited: () => toggleUnedited(),
    getListen: (part) => ({ mute: muted.has(part), solo: soloed.has(part) }),
    toggleListen: (part, kind) => toggleListening(part, kind),
    tell: (text, actions = []) => sayWith(text, actions),
    // said for a while, then quiet again, never in place of an error the line shows
    announce: (text) => {
        if (!elements.status.classList.contains("error")) announce(text);
    },
});
elements.songPanel.after(map.element);

// the parts and drum groups muted or soloed here, which only this page hears, and every part's row of the mixer, by the part
const muted = new Set();
const soloed = new Set();
const rows = new Map();

// the settings every song is asked for with, and the one on the page heard with, its mix (song-settings.js): every value
// given, or as the song on the page drew it; kept in this browser for the next visit
let settings = restoreSettings();
/** Whether every new song is asked for in a preset drawn for it, the list's Any genre, which this browser keeps. */
let isAnyGenre = recallAnyGenre();

// the song on the page, as its seed, in letters and digits: null before the first
let songSeed = null;
// and the key its genre is kept by on the server, which a link to it carries: null for a song of no genre
let songGenreKey = null;
// and the settings it was made with, its mix as it arrived, which name it and its events while the page's change for the next
let songSettings = null;

// what the song on the page is made of, as the server said: the channel every part plays on in the file the player
// has, null where it is not written, whether each part is in the song, the drum groups it plays and its drum pieces
let channels = {};
/** The level each part's own channel plays at under the faders, as the file writes it (a doubled part's under 1). */
let levels = {};
// a part's other channels, its second take's and the riff's twin's, which follow its mix, each on its side
let others = {};
// the programs every part's own instrument sounds on, which an instrument given plays in place of, and the programs a
// second take plays on another (playedFile)
let sounds = {};
let secondTakes = {};
// the song's file as it came, which the player plays under the mix on the page (playedFile), and the instrument it was
// asked with for every part, null for its own
let songFile = null;
let fileInstruments = {};
let partsInSong = {};
let drumGroupsPresent = [];
let drumPiecesPlayed = [];

// every drum's MIDI note's group, as the server lists the pieces, and the hardest each group was struck since the last frame
const drumGroupOfNote = new Map();
const drumHits = new Map();

// the song asked for again with changed settings, while the one on the page plays on, and where it is to go on from
let regenerationTimer = null;
let regeneration = null;
// how the song swapped in goes on: false for a new song, from its start; true for one remade, from the same share of its
// length; or, for one remade by a change of its order, a function from where the old one was to where the new one is
let pendingSwap = false;

// your order (order.js) as the page has it now, which a remake asks with, and as the song on the page was made with,
// null for the song's own; the changes to the song in the map, the song's stack, each the state before it and its name,
// and those undone; the view the map shows, which a remake by a change of the order goes on from
let pageForm = null;
let songForm = null;
// your takes (takes.js) as the page has them now, and as the song on the page was made with, none for the song's own
let pageTakes = [];
let songTakes = [];
// your set values (sets.js) as the page has them now, and as the song on the page was made with, none for the song's own
let pageSets = [];
let songSets = [];
// your lanes' point lists (sets.js, daw §5), kept apart from the sets, as the page has them now and as the song on the page
// was made with, none for the song's own
let pagePoints = [];
let songPoints = [];
// this song's own values (song-values.js) as the page has them now, and as the song on the page was made with, none for the song's own
let pageValues = {};
let songValues = {};
let editHistory = { undo: [], redo: [] };
// the order an edited link held that the server could not use, which the song's edits keep under From the link, not used,
// unsent; null for none
let songUnused = null;
// and the song's own values it held that this version cannot use (song-values.js usable), kept the same way; none for none
let songUnusedValues = {};
// and the takes it held that this version cannot play (takes.js readTakes), kept as they were; none for none
let songUnusedTakes = [];
// and the set values it held that this version cannot play (sets.js readSets) or the server refused, kept the same way; none for none
let songUnusedSets = [];
// how many of the song's edits the server said it did not apply, as far as its view said
let songServerNotApplied = 0;
// whether the song on the page is heard as RMG made it, Hear unedited pressed in: asked for with its settings alone, its
// edits, its link, its ✎ entry and its changes to undo staying the edited song's
let isUnedited = false;
// the song's ✎ entry in So far, by its id, from its first edit on, kept while the song is on the page though D5 takes the
// entry out; null for a song never edited here
let songEntryId = null;
// every song's changes to undo, for the tab's life, by its ✎ entry's id, or, for a song unedited again, by its name, with
// the id of the ✎ entry its Undo brings back
const stacks = new Map();
// how many ✎ entries this tab has made, which numbers their ids
let entryIds = 0;

// what the page says of an edited song: left for another, and its link shared
const LEFT_EDITED = "Left your edited song; it is in So far ✎.";
const EDITED_LINK = "After RMG updates, this link may play a different-sounding song; your changes are kept, and your takes change most. The .mid keeps it as you hear it.";

/**
 *     The longest a link is that chat apps and mail keep whole, 2,000 characters, the bound links are commonly kept within,
 *     which an edited song's of some 20 changes passes (LinkLengthTest: about 1,300 at 10 changes, 3,600 at 30).
 */
const LINK_KEPT = 2000;

/**
 *     What an edited song's link handed over says of itself, and its buttons: that it may be cut where it is longer than links
 *     are kept (LINK_KEPT), with Save a copy, which keeps the song in this browser whatever becomes of the link; and how it
 *     may change.
 */
function sayLinkHanded(seed, link, done) {
    const isLong = link.length > LINK_KEPT;
    const long = isLong ? `It is long, ${link.length.toLocaleString("en")} characters, and a chat app or mail may cut it: Save a copy in So far keeps it in this browser. ` : "";
    sayWith(`Link to song ${seed} ✎ ${done}. ${long}${EDITED_LINK}`, isLong ? [{ label: "Save a copy", action: () => saveCopy() }] : []);
}
let shownView = null;
// the buttons the status line's message has where the map says it again, for the line they came with
let statusActions = { text: null, actions: [] };

// hasSoundFont and hasSong say that the bytes are here, not that the player has them: the page fetches
// both the moment it opens, and the audio stack cannot exist until the page has been interacted with
let hasSoundFont = false;

// the soundfont in use, by name and as a Blob, which the browser may keep on disk rather than in memory;
// an export or a later opt-in to keeping it reads it from here rather than fetching it again
let source = null;
// the soundfont the player last took, which one that will not load gives way back to
let played = null;
// the soundfont chosen last, by its count, which alone becomes the page's, and the download of the one it took over from,
// let go of when another is chosen
let soundFontChoice = 0;
let soundFontDownload = null;
let hasSong = false;
let pendingSoundFont = null;
let pendingSong = null;
let delivery = Promise.resolve();
let startedListening = null;
// the songs' version the song on the page was made by, which every event about the song carries: the same seed
// is another song in another version, and a page open across a deploy still plays the song it got
let songVersion = null;
// the songs' version the server makes now, as it says it, the edited songs' fingerprint beside it, and whether it edits
// songs, offering the map; null until it says
let serverVersion = null;
let serverEdited = null;
let serverEditor = null;
// where the next song made starts playing, a listening song's, as { from } in seconds, its own however many start there;
// none for its start
let startAt = null;
// the stages the song asked for next leaves out, as the listening mode hears one without a device; none otherwise
let skipped = [];
// and the stages the song on the page left out, which its remakes, its download and its MP3 leave out too
let songSkipped = [];
// the song's sections as its report gives them, where each starts in seconds, its role and its soloists, and its length
let songSections = [];
let songSeconds = 0;
// the song's chords where they change, and their keys, as its file marks them (harmony.js)
let songHarmony = [];
// the song's length as the player has it, once it does, which the bar's places are shares of; none before
let playedSeconds = 0;
// where the bar was let go of before the player had the song, which it starts at once it does; none for none
let pendingPlace = null;
// until when the bar, the time and the harmony show where the bar was let go of, rather than the player's position, which
// reads the old one for a moment after a seek
let settlesAt = 0;
const SETTLE_MS = 250;
// the cursor, where the song was last put, by the seek bar or the map's ruler, which Stop returns it to, in seconds: null
// until one is (daw §1); and where the song was last shown to be, by the ticks or put there
let cursor = null;
let shownAt = 0;
// the cursor of the song on the page and where it was carried to in the one on its way, which the playhead, stopped at the
// first, is put at in the second; null for none
let pendingCursor = null;

/** A share of the bar as a time in the song: of its length as the player has it, or as the server said until then. */
const timeAt = (share) => share * (playedSeconds > 0 ? playedSeconds : songSeconds);

/** The key, its mode and the chord playing at a time, and the tempo and the meter, shown beside the times. */
function showHarmony(seconds) {
    const playing = harmonyAt(songHarmony, seconds);
    elements.harmony.textContent = playing === null ? "" : `${playing.key} · ${playing.chord} · ${playing.bpm} BPM · ${playing.meter}`;
}
let isSeeking = false;
let seekedFrom = null;
let isExporting = false;

// the new song on its way: what it was asked for with, which an ask for the same leaves to come, and the settings of
// the song on the page, which a Stop puts back
let arrival = null;
// how many songs are on their way, new or remade, which the song on the page shows it is waiting for
let songsComing = 0;

// whether the song on the page was rolled here rather than asked for by seed, which is the only kind
// that leads to another when it ends, and which request to start a song once it arrives is the last one
let isSongRandom = false;
let playRequest = 0;
let isListening = false;
// whether the page asks a listening question, whose songs, with and without the device and the next, keep the mutes and solos pressed
let asksQuestion = false;
let downloadUrl = null;
let exportUrl = null;
let frame = null;
let downloadTimer = null;
let downloadRefresh = null;
let sayTimer = null;
let statusTimer = null;

function setStatus(message, isError = false) {
    clearTimeout(statusTimer);
    showStatus(elements.status, message, isError);
}

/**
 *     Says something went as asked, then lets the line go quiet again. What is still going on, what went
 *     wrong, and anything to be read and copied stay until something else is said.
 */
function announce(message) {
    setStatus(message);
    statusTimer = setTimeout(() => setStatus(""), 4000);
}

/** What the soundfont panel says while it is shut, which is all most visitors will ever see of it. */
function setSoundFontState(message, isError = false) {
    elements.soundFontName.textContent = message;
    elements.soundFontName.classList.toggle("error", isError);
}

/**
 *     A soundfont on its way, on the panel that names it and on Play, which waits for it: how much of it has arrived
 *     where its size is known, and the bar sweeping where it is not, or while it is read.
 */
function showSoundFontWork(name, fraction) {
    setSoundFontState(name);
    showWork(elements.soundFontSummary, `Loading ${name}`, fraction);
    showWork(elements.play, `Loading ${name}`, fraction);
}

function hideSoundFontWork() {
    hideWork(elements.soundFontSummary);
    hideWork(elements.play);
}

function updateTransport() {
    const isReady = hasSoundFont && hasSong;
    elements.play.disabled = !isReady;
    elements.stop.disabled = !isReady;
    elements.seek.disabled = !isReady;
    map.setReady(isReady);

    // an export is the song rendered through the soundfont, so it wants both of them as much as playing does; and the
    // song on the page, which the settings name again only once a new one on its way has come
    elements.exportMp3.disabled = !isReady || isExporting || arrival !== null;

    // sharing is only a seed, which the server has already answered with: no sound is needed to pass it on, but a song
    // no link names would be passed on as another (isNamed)
    elements.share.disabled = !hasSong || !isNamed() || arrival !== null;
    elements.share.title = hasSong && !isNamed() ? "No link names this song: its genre was not kept, or a stage was left out" : "";

    // nor is rating it, though it is mostly done while it plays; but an edited song, as the ratings are of the songs RMG makes
    const isEditedSong = hasSong && isEdited();
    elements.like.disabled = !hasSong || songVersion === null || !isNamed() || isEditedSong;
    elements.dislike.disabled = !hasSong || songVersion === null || !isNamed() || isEditedSong;
    elements.ratingsNote.hidden = !isEditedSong;
    for (const button of [elements.like, elements.dislike]) {
        if (isEditedSong) button.setAttribute("aria-describedby", "ratings-note");
        else button.removeAttribute("aria-describedby");
    }
}

/** The edits the song on the page is heard with: none while Hear unedited is pressed in, else its own. */
const heardEdits = () => (isUnedited ? { form: null, takes: [], sets: [], points: [], values: {} } : { form: songForm, takes: songTakes, sets: songSets, points: songPoints, values: songValues });

/** Whether the song on the page has changes of yours, its order, its takes, its set values, its own values or what a link held that could not be used. */
function isEdited() {
    return songForm !== null || songUnused !== null || countValues(songUnusedValues) > 0 || songUnusedTakes.length > 0 || songUnusedSets.length > 0 || songTakes.length > 0 || songSets.length > 0
        || songPoints.length > 0 || countValues(songValues) > 0;
}

/** The song on the page by its seed, marked ✎ where it has changes of yours, its full name in its title. */
function showName() {
    elements.seed.value = songSeed === null ? "" : isEdited() ? `${songSeed} ✎` : songSeed;
    elements.seed.title = songSeed !== null && isEdited() ? `Song ${currentSong()}, with your changes` : "";
    map.setName(elements.seed.value, elements.seed.title);
}

function setPlayIcon(isPlaying) {
    elements.play.querySelector("path").setAttribute("d", isPlaying ? PAUSE_ICON : PLAY_ICON);
    elements.play.setAttribute("aria-label", isPlaying ? "Pause" : "Play");
    map.setPlaying(isPlaying);
}

/**
 *     Runs <paramref name="action" /> against the audio stack, which is only built once the user
 *     has asked for something that needs it, because browsers block audio before a gesture.
 */
async function withPlayer(action, failureMessage) {
    try {
        const player = await getPlayer();
        if (!isListening) {
            isListening = true;
            listen(player);
        }

        return await action(player);
    } catch (error) {
        setStatus(`${failureMessage}: ${error.message}`, true);
        return null;
    }
}

function listen(player) {
    // the length is only known once the sequencer has taken the song, and a new song starts from the top
    player.onSongChange(() => {
        // or from where the bar was let go of while it was on its way
        const from = pendingPlace === null ? 0 : Math.min(pendingPlace, player.duration);
        pendingPlace = null;
        if (from > 0) player.currentTime = from;
        render(player, from);
        if (!player.paused) showMedia(player, from);
    });
    player.onSongEnded(() => {
        // the map's loop of the last section, which the song's end comes before the section's does
        const loop = map.loop;
        if (loop !== null && loopedFrom !== null && loopedFrom >= loop.start && loopedFrom <= loop.end) {
            playAt(loop.start);
            return;
        }
        setPlayIcon(false);
        reportListening();
        render(player);

        // one on its way keeps the controls playing across the gap, or a locked phone may let go of them; none while the
        // map is open, the song being worked on, which, as a song not going on to another, goes back to the cursor, as a
        // Stop takes it
        if (!map.isOpen && advance()) return;
        const to = Math.min(cursor ?? 0, player.duration);
        stopTicking();
        player.currentTime = to;
        settlesAt = performance.now() + SETTLE_MS;
        render(player, to);
        mediaControls.paused(elements.seed.value, to, player.duration);
    });
    // a drum struck lifts its group's pulse, as loud as it is struck, its group's volume in the file's velocity already,
    // which one channel's level cannot tell apart
    player.onNoteOn((channel, note, velocity) => {
        const group = drumGroupOfNote.get(note);
        if (channel !== channels.drum || group === undefined || isGroupSilenced(group)) return;
        const hit = velocity / 127;
        drumHits.set(group, Math.max(drumHits.get(group) ?? 0, hit));
    });
    player.masterGain = Number(elements.volume.value);
}

/**
 *     What a song running out leads to: another one, rolled and played where the last left off, the way
 *     a video site goes on to the next. Only a song rolled here leads anywhere. One asked for by seed, or
 *     arrived at by a link, is the song that was asked for, and it ends where it ends.
 */
function advance() {
    if (!isAutoplayOn() || !isSongRandom || arrival !== null) return false;
    if (isEveryPartOff(settings)) {
        setStatus("Every part is off, so no next song plays. Turn a part on in Parts.", true);
        return false;
    }

    playNew(null, "auto");
    return true;
}

/**
 *     Gets a song and starts it the moment it has reached the player: asking for a song is asking to hear
 *     it, whether by the button, by a seed, from the list, or by the song before it running out. The song is asked for
 *     with the settings given, which become the page's, and the latest ask is the one that plays. Whether the song came.
 */
async function playNew(seed, origin, asked = settings, { keepsPlace = false, edited = null } = {}) {
    // a new song of Any genre in a preset drawn for it, the page's settings taking it only once the song is on its way,
    // so that a Stop puts back the genre of the song on the page
    if (seed === null && asked === settings && isAnyGenre) asked = { ...settings, genre: drawAnyGenre() };
    // the same song asked for again is the one already on its way: asking anew would only cancel it for nothing
    if (arrival !== null && arrival.wanted === wantedOf(seed, asked, edited)) return false;

    const request = ++playRequest;
    const generated = await generate(seed, { asked, keepsPlace, edited });

    // the player has to have been handed the song before it can be started on it
    await delivery;
    if (!generated || request !== playRequest) return generated;

    await withPlayer((player) => startPlaying(player, origin), "Playback failed");
    return true;
}

/**
 *     Lets go of a song on its way to being started. Whatever was pressed since, Stop or Pause or another
 *     song, is the last word on what should be playing.
 */
function cancelPendingPlay() {
    playRequest++;
}

/** A request leaving out the stages given, as the listening mode's song without its device asks; as it is for none. */
function withSkip(request, skip) {
    return skip.length > 0 ? { ...request, skip } : request;
}

/**
 *     The request for a song (interaction §6), every path that asks for the song on the page asking by it: its seed, its
 *     settings, the stages it leaves out, your order, null for the song's own, and its own values over its settings. It
 *     fails where one is missing.
 */
function songRequest(seed, songSettings, { skip, form, takes, sets, points, values } = {}) {
    if (songSettings == null || skip === undefined || form === undefined || takes === undefined || sets === undefined || points === undefined || values === undefined)
        throw new Error("A song's request wants its settings, the stages it leaves out, its order, its takes, its set values, its point lists and its own values.");
    return withEdits(withSkip(requestFor(seed, overlaid(songSettings, values)), skip), form, takes, sets, points);
}

/** A request with your order, your takes and your set values, your point lists among them (sets.js setsRequest), each left out where it is none. */
function withEdits(request, form, takes, sets, points) {
    const sent = takesRequest(takes);
    const given = setsRequest(sets, points);
    return { ...request, ...(form === null ? {} : formRequest(form)), ...(sent.length === 0 ? {} : { takes: sent }), ...(given.length === 0 ? {} : { sets: given }) };
}

/**
 *     What a new song is asked for with, as the request says it, and its own values as its edits hold them, some of which
 *     it may not use (usable), which tells one ask for the same song from another.
 */
function wantedOf(seed, songSettings, edited = null) {
    return JSON.stringify({ ...withEdits(requestFor(seed, songSettings), edited?.form ?? null, edited?.takes ?? [], edited?.sets ?? [], edited?.points ?? []), values: edited?.values ?? {} });
}

/**
 *     A song's edits as the page writes them into a link and an entry of So far (interaction §6): its order, and what a
 *     link held that could not be used, as JSON in base64url, each left out where it is none, so that later phases add
 *     theirs beside them; an entry's with the version it was heard in (madeIn), which a link carries as its v; none, the
 *     song as RMG made it, null.
 */
function encodeEdits({ form, unused, unusedValues, unusedTakes, unusedSets, takes, sets, points, values, version = null }) {
    if (form === null && unused === null && countValues(unusedValues) === 0 && unusedTakes.length === 0 && unusedSets.length === 0 && takes.length === 0 && sets.length === 0
        && points.length === 0 && countValues(values) === 0) return null;
    const bytes = new TextEncoder().encode(JSON.stringify({
        ...(form === null ? {} : { form }), ...(unused === null ? {} : { unused }), ...(takes.length === 0 ? {} : { takes }), ...(sets.length === 0 ? {} : { sets }),
        ...(points.length === 0 ? {} : { points }),
        ...(countValues(values) === 0 ? {} : { values: inOrder(values) }), ...(countValues(unusedValues) === 0 ? {} : { unusedValues: inOrder(unusedValues) }),
        ...(unusedTakes.length === 0 ? {} : { unusedTakes }), ...(unusedSets.length === 0 ? {} : { unusedSets }), ...(version === null ? {} : { v: version }),
    }));
    let binary = "";
    for (const byte of bytes) binary += String.fromCharCode(byte);
    return btoa(binary).replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, "");
}

/** A song's edits as encodeEdits wrote them; null for text that is none, which a link or an entry then plays without. */
function decodeEdits(text) {
    try {
        const binary = atob(text.replace(/-/g, "+").replace(/_/g, "/"));
        const edits = JSON.parse(new TextDecoder().decode(Uint8Array.from(binary, (x) => x.charCodeAt(0))));
        const form = edits?.form ?? null;
        const unused = edits?.unused ?? null;
        // a link of an earlier phase, which held no takes, read as none; each take read on its own, one this version cannot
        // play kept unused, as those an earlier reading kept
        const read = Array.isArray(edits?.takes ?? []) ? readTakes(edits?.takes ?? []) : null;
        const takes = read?.takes ?? [];
        const unusedTakes = Array.isArray(edits?.unusedTakes ?? []) ? [...(edits?.unusedTakes ?? []), ...(read?.unused ?? [])] : null;
        // and one of an earlier phase still, which held no set values; each set read on its own, as a take is
        const readSet = Array.isArray(edits?.sets ?? []) ? readSets(edits?.sets ?? []) : null;
        const sets = readSet?.sets ?? [];
        // and one of an earlier phase still, which held no point lists, each read as a set is, one the page cannot play kept
        // unused among the sets, as the server is sent them
        const readPoints = Array.isArray(edits?.points ?? []) ? readSets(edits?.points ?? []) : null;
        const points = readPoints?.sets ?? [];
        const unusedSets = Array.isArray(edits?.unusedSets ?? []) ? [...(edits?.unusedSets ?? []), ...(readSet?.unused ?? []), ...(readPoints?.unused ?? [])] : null;
        // and one of an earlier phase still, which held none of the song's own values, nor any it could not use
        const values = edits?.values ?? {};
        const unusedValues = edits?.unusedValues ?? {};
        return isFormRead(form) && isFormRead(unused) && read !== null && unusedTakes !== null && readSet !== null && readPoints !== null && unusedSets !== null && isValuesRead(values)
            && isValuesRead(unusedValues)
            && (form !== null || unused !== null || takes.length > 0 || sets.length > 0 || points.length > 0 || countValues(values) > 0 || countValues(unusedValues) > 0 || unusedTakes.length > 0
                || unusedSets.length > 0)
            ? { form, unused, unusedValues, unusedTakes, unusedSets, takes, sets, points, values, version: typeof edits?.v === "string" ? edits.v : null }
            : null;
    } catch {
        return null;
    }
}

/** Whether a form read from a link or an entry is one: none, or a base of sections and roles and a list of changes the page knows. */
function isFormRead(form) {
    if (form === null) return true;
    const base = form?.base;
    const isId = (id) => Number.isInteger(id?.base) && Number.isInteger(id?.copy);
    const isPlace = (before) => before === "end" || isId(before);
    const isChange = (x) => (x?.kind === "drop" && isId(x.id)) || (x?.kind === "move" && isId(x.id) && isPlace(x.before))
        || (x?.kind === "another" && isId(x.source) && Number.isInteger(x.copy) && isPlace(x.before));
    return Array.isArray(base?.sectionIds) && base.sectionIds.every(Number.isInteger) && typeof base.roles === "object" && base.roles !== null
        && Number.isInteger(base.pass) && Array.isArray(form.changes) && form.changes.every(isChange);
}

/** The edits of the song on the page as encodeEdits writes them, a link's, or an entry's with the version it is heard in; null for none. */
function songEditsText(isEntry = false) {
    return encodeEdits({
        form: songForm, unused: songUnused, unusedValues: songUnusedValues, unusedTakes: songUnusedTakes, unusedSets: songUnusedSets, takes: songTakes, sets: songSets, points: songPoints,
        values: songValues, version: isEntry ? madeIn() : null,
    });
}

/**
 *     The version the song on the page is heard in, as an edited link's v and its ✎ entry keep it: the songs' number and,
 *     where the server has said it, the first 8 hex digits of the edited songs' fingerprint, "0.7.003-BB8C0C25"; null until
 *     the song says its number.
 */
function madeIn() {
    if (songVersion === null) return null;
    return serverEdited === null ? songVersion : `${songVersion}-${serverEdited.slice(0, 8)}`;
}

/**
 *     What may sound otherwise here in an edited song made in a version (madeIn): "song" where the songs changed since,
 *     "takes" where only the edited songs did, their fingerprint another; null where neither did, or it cannot say, as of a
 *     link or an entry that names none.
 */
function changedSince(version) {
    if (version === null || serverVersion === null) return null;
    const [number, edited] = version.split("-");
    const order = compareVersions(number, serverVersion);
    if (order < 0) return "song";
    return order === 0 && edited !== undefined && serverEdited !== null && edited !== serverEdited.slice(0, 8) ? "takes" : null;
}

/** How many changes a song's edits have, as Changes counts them, and how many of them were not applied. */
function countChanges({ form, unused, unusedValues, unusedTakes, unusedSets, takes, sets, points, values }, viewNotApplied = 0) {
    const offs = (x) => (x === null ? 0 : (x.intro === false ? 1 : 0) + (x.lastRepeat === false ? 1 : 0));
    const skipped = form === null ? 0 : rebuild(form).notApplied.length;
    const unusedCount = (unused === null ? 0 : unused.changes.length + offs(unused)) + countValues(unusedValues) + unusedTakes.length + unusedSets.length;
    const changes = (form === null ? 0 : form.changes.length + offs(form)) + unusedCount + takes.length + sets.length + points.length + countValues(values);
    return { changes, notApplied: skipped + unusedCount + (form === null && takes.length === 0 && sets.length === 0 && points.length === 0 ? 0 : viewNotApplied) };
}

// --- soundfont -------------------------------------------------------------

elements.keep.checked = isKeeping();

elements.soundFont.addEventListener("change", async () => {
    const file = elements.soundFont.files?.[0];
    if (!file) return;

    elements.library.value = "";
    showLicense(null);
    await useSoundFont(file.name, () => file, "file");
});

elements.library.addEventListener("change", async () => {
    const option = elements.library.selectedOptions[0];
    showLicense(option);
    if (!option?.value) return;

    elements.soundFont.value = "";
    await useSoundFont(option.dataset.name, (signal) => download(option.value, option.dataset.name, signal), "server");
});

elements.keep.addEventListener("change", async () => {
    setKeeping(elements.keep.checked);

    if (!elements.keep.checked) {
        await forget().catch(() => {});
        announce("Soundfont forgotten.");
        return;
    }

    // not waited for: whatever the browser says, the soundfont is saved the same way
    askToPersist();

    if (source === null) {
        announce("The next soundfont you load will be remembered.");
        return;
    }

    const saving = source;
    showWork(elements.soundFontSummary, `Saving ${saving.name}`);
    const problem = await store(saving.name, saving.blob);
    hideWork(elements.soundFontSummary);
    if (problem !== null) {
        setStatus(`Could not save ${saving.name}: ${problem}.`, true);
        return;
    }

    // unticked while it saved: forgotten again, as the untick's own forgetting came before the save ended
    if (!elements.keep.checked) {
        await forget().catch(() => {});
        return;
    }

    saving.isStored = true;
    announce(`${saving.name} will load next time.`);
});

/**
 *     The soundfont chosen last is the one the page takes: a choice made while another is still on its way lets go of
 *     the earlier one's download, and an earlier one that arrives all the same is not taken. The player's bank is never
 *     asked to take two at once, since deliver() hands it one at a time; <paramref name="read" /> is given the signal
 *     that lets go of it.
 */
function useSoundFont(name, read, origin, isStored = false) {
    const choice = ++soundFontChoice;
    soundFontDownload?.abort();
    const downloading = new AbortController();
    soundFontDownload = downloading;

    const isChosen = () => choice === soundFontChoice;
    return loadSoundFont(name, () => read(downloading.signal), origin, isStored, isChosen).catch((error) => {
        if (isChosen()) setSoundFontState(`Could not load ${name}: ${error.message}`, true);
    });
}

/**
 *     <paramref name="read" /> answers with the soundfont as a Blob or an ArrayBuffer. It is held as a
 *     Blob, and the player is handed a copy of its bytes, since loading detaches the buffer it is given.
 *     <paramref name="isChosen" /> says whether it is still the soundfont chosen last, which alone the page
 *     takes or says anything of.
 */
async function loadSoundFont(name, read, origin, isStored, isChosen) {
    showSoundFontWork(name, null);
    // how long it takes to arrive, from its own start, whenever it is chosen
    const started = performance.now();

    let blob;
    let soundFont;
    try {
        const data = await read();
        blob = data instanceof Blob ? data : new Blob([data]);
        soundFont = await blob.arrayBuffer();
    } catch (error) {
        // another chosen since, which is what the page shows now, and this one's failure no failure of it
        if (!isChosen()) return;
        hideSoundFontWork();
        setStatus(`Could not read ${name}: ${explain(error)}`, true);

        // one already loaded is still the one playing, so it is what the page goes on showing
        if (source === null) {
            clearSoundFont();
            setSoundFontState(`${name} could not be read`, true);
        } else {
            elements.soundFont.value = "";
            selectInLibrary(source.name);
            setSoundFontState(source.name);
        }

        // the byte count tells the two failures apart: nothing arrived, or the connection gave out partway
        track("soundfont_failed", { detail: error.name || "unreadable", bytes: error.got ?? null });
        return;
    }

    if (!isChosen()) return;
    hideSoundFontWork();

    // the page's soundfont now, the one the player took before kept to go back to should this one not load
    source = { name, blob, isStored };
    pendingSoundFont = soundFont;
    hasSoundFont = true;
    updateTransport();

    setSoundFontState(name);

    // the size and where it came from, never its name: a file of your own is yours, and its name can say
    // more about you than this has any business knowing
    track("soundfont_ready", { ms: Math.round(performance.now() - started), bytes: soundFont.byteLength, detail: origin });

    deliver();
}

/**
 *     Hands the player whatever has been fetched. A browser allows no audio before the page has been
 *     interacted with, and a synthesizer built any earlier never reports itself ready, so the song and
 *     the soundfont are fetched the moment the page opens and wait here for the first gesture.
 */
function deliver() {
    // caught here, so one delivery that throws cannot stop every delivery after it
    delivery = delivery
        .then(deliverPending)
        .catch((error) => setStatus(`The player could not take the song: ${error.message}`, true));
    return delivery;
}

async function deliverPending() {
    if (pendingSoundFont === null && pendingSong === null) return;

    await firstGesture();

    // a player that would not start is no fault of the song or the soundfont: both wait for the next try
    const player = await withPlayer((player) => player, "The player could not start");
    if (player === null) return;

    // taken only now, since loading detaches the buffers and a second delivery must not resend them; the song with how it
    // goes on and where its cursor goes, which a song coming while the soundfont loads has its own of
    const soundFont = pendingSoundFont;
    const loaded = source;
    const song = pendingSong;
    const swapping = pendingSwap;
    const carrying = pendingCursor;
    pendingSoundFont = null;
    pendingSong = null;
    pendingSwap = false;
    pendingCursor = null;

    if (soundFont !== null) {
        try {
            await player.loadSoundFont(soundFont);
        } catch (error) {
            setStatus(`Could not load ${loaded.name}: ${error.message}`, true);

            // a kept one that would not load would only fail again on the next visit; any other kept one
            // is still good, and stays
            if (loaded.isStored) await forget().catch(() => {});
            // the song never reached the player, so it waits for the next soundfont
            if (song !== null && pendingSong === null) {
                pendingSong = song;
                pendingSwap = swapping;
                pendingCursor = carrying;
            }
            if (source !== loaded) return;
            // the one the player played before back in its place, its blob still in hand, or none
            if (played === null || played === loaded) {
                clearSoundFont();
                return;
            }
            source = played;
            pendingSoundFont = await played.blob.arrayBuffer();
            elements.soundFont.value = "";
            selectInLibrary(played.name);
            setSoundFontState(played.name);
            return deliverPending();
        }

        played = loaded;

        // not waited for: saving hundreds of megabytes has no business holding up the first note
        if (isKeeping() && !loaded.isStored) keepLoaded(loaded);
    }

    try {
        if (song !== null) {
            // a song made again with changed settings goes on from the same share of its length, playing if it was
            const swap = swapping ? { at: player.currentTime, share: player.duration > 0 ? player.currentTime / player.duration : 0, wasPlaying: !player.paused, to: typeof swapping === "function" ? swapping : null } : null;
            // the cursor where it was carried, the old song's no longer; but one put since the song was asked for, which
            // stays; stopped at the cursor, as the page shows it, the playhead goes where the cursor went, the two never parting
            const isCarried = carrying !== null && cursor === carrying.from;
            const atCursor = isCarried && swap !== null && !swap.wasPlaying && carrying.to !== null && carrying.from !== null && Math.abs(shownAt - carrying.from) < AT_CURSOR
                ? carrying.to : null;
            if (isCarried) setCursor(carrying.to);
            // a listening song started where its question says to listen
            const from = startAt?.from ?? null;
            startAt = null;
            const loaded = player.nextSong();
            player.loadSong(song);
            applyMuting(player);
            // and the mix as the page has it now, a change made while the song was on its way, which its file was asked
            // for without, heard once the song is the player's
            loaded.then(() => applyMix(player));
            if (swap !== null) {
                await loaded;
                const target = Math.min(Math.max(atCursor ?? (swap.to === null ? swap.share * player.duration : swap.to(swap.at)), 0), player.duration);
                player.currentTime = target;
                settlesAt = performance.now() + SETTLE_MS;
                if (swap.wasPlaying && player.paused) await player.play();
                else if (!swap.wasPlaying && !player.paused) player.pause();
                render(player, target);
                showMedia(player, target);
            }
            if (from !== null) {
                await loaded;
                player.currentTime = Math.min(from, player.duration);
                render(player);
                showMedia(player);
            }
        } else if (soundFont !== null) {
            // a soundfont swapped under a song already playing: the bank took every channel back to
            // where it started, and the song will not say what it plays again until it comes round
            applyMix(player);
        }
    } catch (error) {
        setStatus(`The player could not take the song: ${error.message}`, true);
        return;
    }

    // how long the page waited for its first sound, once a page
    if (!isAudioReadyTold) track("audio_ready", { ms: since() });
    isAudioReadyTold = true;
}

// whether the page has told how long its first sound took
let isAudioReadyTold = false;

/** How many times a soundfont is asked for before giving up on it. */
const DOWNLOAD_ATTEMPTS = 4;

/**
 *     Fetches a soundfont a piece at a time, keeping what has arrived when the connection gives out and
 *     asking only for the rest. Tens of megabytes takes long enough on a phone to be interrupted by a
 *     lock screen, a lift, or changing masts, and one whole failed attempt is a poor answer to that. The rest is
 *     asked for only of the same file, so a file replaced between two attempts is sent whole rather than spliced onto
 *     the old one's start. It stops the moment <paramref name="signal" /> lets go of it, another soundfont chosen.
 */
async function download(file, name, signal) {
    const address = new URL(`soundfonts/${encodeURIComponent(file)}`, location.href);
    const pieces = [];

    let got = 0;
    let total = 0;
    // what names the file whose start has arrived, its strong entity tag or else when it was last changed
    let version = null;
    let failure = null;

    for (let attempt = 1; attempt <= DOWNLOAD_ATTEMPTS; attempt++) {
        try {
            const rest = got > 0 ? { Range: `bytes=${got}-`, ...(version === null ? {} : { "If-Range": version }) } : {};
            const response = await fetch(address, { signal, headers: rest });
            if (!response.ok) {
                const refusal = new Error(await describeFailure(response, false));

                // a server that says no will say no again; only a failing server is worth asking twice
                refusal.isFinal = response.status < 500;
                throw refusal;
            }

            // a server that took no notice of the range is starting over, so what was kept is not the start
            if (got > 0 && response.status !== 206) {
                pieces.length = 0;
                got = 0;
                total = 0;
            }
            if (got === 0) version = versionOf(response);

            // a missing length reads as 0, which would make whatever has arrived look like all of it
            const remaining = Number(response.headers.get("Content-Length"));
            if (total === 0 && remaining > 0) total = got + remaining;

            // read as it arrives, so an interruption keeps what came before it
            const reader = response.body.getReader();
            for (;;) {
                const { done, value } = await reader.read();
                if (done) break;

                pieces.push(value);
                got += value.length;
                showSoundFontWork(name, total > 0 ? got / total : null);
            }

            return new Blob(pieces);
        } catch (error) {
            if (signal.aborted) throw error;
            // the connection gave out after the last byte, which asking for the rest of would only be refused
            if (total > 0 && got === total) return new Blob(pieces);

            failure = error;
            if (attempt === DOWNLOAD_ATTEMPTS || error.isFinal) break;

            setSoundFontState(`${name}, trying again`);
            await pause(400 * attempt, signal);
        }
    }

    // how far it got says which kind of failure this was: nothing at all, or a connection that gave out
    failure.got = got;
    throw failure;
}

/**
 *     What a response names its file's version by for an If-Range: its entity tag where that is strong, as a range may
 *     only be asked of a strong one, or else when it was last changed; none where it names neither.
 */
function versionOf(response) {
    const tag = response.headers.get("ETag");
    if (tag !== null && !tag.startsWith("W/")) return tag;
    return response.headers.get("Last-Modified");
}

/** Waits, and stops waiting the moment the signal, if any, lets go, which it throws as the fetch it stands in for would. */
function pause(ms, signal = undefined) {
    return new Promise((resolve, reject) => {
        signal?.throwIfAborted();
        const timer = setTimeout(resolve, ms);
        signal?.addEventListener("abort", () => {
            clearTimeout(timer);
            reject(signal.reason);
        }, { once: true });
    });
}

/** Saves a soundfont the player has taken, and says so beside its name only if it could not. */
async function keepLoaded(loaded) {
    const problem = await store(loaded.name, loaded.blob);

    // switched off while the save was still going: what was asked last is the last word
    if (!isKeeping()) {
        await forget().catch(() => {});
        return;
    }

    if (problem === null) {
        loaded.isStored = true;
        return;
    }

    if (source === loaded) setSoundFontState(`${loaded.name}, not saved: ${problem}`);
}

async function store(name, soundFont) {
    try {
        await keep(name, soundFont);
        return null;
    } catch (error) {
        return error.name === "QuotaExceededError" ? "not enough space" : error.message;
    }
}

function clearSoundFont() {
    setSoundFontState("None loaded");
    elements.soundFont.value = "";
    elements.library.value = "";
    showLicense(null);
    source = null;
    pendingSoundFont = null;
    hasSoundFont = false;
    updateTransport();
}

/**
 *     Serving a soundfont is distributing it, and the licences they carry ask to travel with the file,
 *     so whatever notice the server holds next to the chosen one is linked rather than left in the
 *     directory. A soundfont with nothing beside it simply has no link.
 */
function showLicense(option) {
    const file = option?.dataset.license;
    elements.libraryLicense.hidden = !file;
    if (!file) return;

    elements.libraryLicense.href = new URL(`soundfonts/${encodeURIComponent(file)}`, location.href);
    // beside the soundfont's name, which says whose it is
    elements.libraryLicense.textContent = "Licence";
    elements.libraryLicense.setAttribute("aria-label", `Licence for ${option.dataset.name}`);
}

/** Fills the dropdown, and answers with the soundfont to load unasked, which the server names. */
async function listLibrary() {
    let soundFonts;
    try {
        const response = await fetch(new URL("api/soundfonts", location.href));
        if (!response.ok) return null;

        soundFonts = await response.json();
    } catch {
        return null; // a server with nothing to offer just leaves the page to a file of your own
    }

    if (soundFonts.length === 0) return null;

    // what the dropdown shows when the soundfont is not one of these, which is not itself a choice:
    // picking it would leave a soundfont playing under a dropdown that says there is none
    const choose = document.createElement("option");
    choose.value = "";
    choose.textContent = "Choose…";
    choose.disabled = true;
    choose.hidden = true;

    const options = soundFonts.map(describeSoundFont);
    elements.library.replaceChildren(choose, ...options);
    elements.libraryRow.hidden = false;

    return options.find((option) => option.dataset.isDefault === "true") ?? options[0];
}

function describeSoundFont(soundFont) {
    const option = document.createElement("option");
    option.value = soundFont.file;
    option.dataset.name = soundFont.name;
    if (soundFont.isDefault) option.dataset.isDefault = "true";
    if (soundFont.license) option.dataset.license = soundFont.license;
    option.textContent = `${soundFont.name} (${formatSize(soundFont.size)})`;
    return option;
}

function formatSize(bytes) {
    const megabytes = bytes / 1024 ** 2;
    return megabytes >= 1024 ? `${(megabytes / 1024).toFixed(1)} GB` : `${Math.max(1, Math.round(megabytes))} MB`;
}

/** What this browser kept from a previous visit, if it kept anything and will still say so. */
async function recallKept() {
    if (!isKeeping()) return null;

    try {
        return await recall();
    } catch {
        return null; // a browser that will not open the database simply has nothing kept
    }
}

function firstGesture() {
    return new Promise((resolve) => {
        if (navigator.userActivation?.hasBeenActive) {
            resolve();
            return;
        }

        // a touch only allows audio once the finger lifts, so pointerdown is too early on a phone: a player
        // built then is never ready. A click comes after the lift, whatever did the clicking.
        const options = { once: true, capture: true };
        const done = () => {
            document.removeEventListener("click", done, options);
            document.removeEventListener("keydown", done, options);
            resolve();
        };

        document.addEventListener("click", done, options);
        document.addEventListener("keydown", done, options);
    });
}

// --- generating ------------------------------------------------------------

// no seed at all, so the server rolls one and reports it back in X-Song-Seed
elements.generate.addEventListener("click", () => playNew(null, "generate"));

// the seed typed, with the settings as they are
elements.generateSeeded.addEventListener("click", () => {
    const text = elements.seedInput.value.trim();
    const seed = readSeed(text);
    if (seed === null) {
        setStatus(`'${text}' is not a seed. A seed is up to eleven letters and digits.`, true);
        return;
    }

    playNew(seed, "seed");
});

elements.seedInput.addEventListener("input", updateGenerateButtons);

elements.seedInput.addEventListener("keydown", (event) => {
    if (event.key === "Enter") elements.generateSeeded.click();
});

/**
 *     The song asked for in the address, as <c>?song=12Ab&settings=1…</c>: its seed and the settings it was heard with,
 *     and whether one was asked for at all. A link carrying something that is not a seed, or settings that cannot be
 *     read, is worth saying so about, rather than quietly playing a different song and letting whoever sent it wonder.
 *
 *     <c>wasRolled</c> tells a refresh from a link. The page writes the song it is playing into the address, so every
 *     refresh after the first arrives looking exactly like a song somebody asked for; what marks it as the page's own
 *     roll is the state left on the history entry, which a refresh keeps and a link followed from anywhere else does
 *     not have.
 */
function linkedSong() {
    const parameters = new URL(location.href).searchParams;
    const wasRolled = history.state?.rolled === true;
    const link = readSongLink(parameters);
    if (link.asked === null) return { seed: null, wasAsked: false, wasRolled, settings: null, isSettingsBad: false, genreKey: null, edits: null, isEditsBad: false, version: null };

    // an edited song's edits (encodeEdits), and the songs' version it was made in, in the fragment (songLink), or in the
    // query, as links before it held them
    const fragment = fragmentOf(location);
    const edited = fragment.has("edits") ? fragment : parameters;
    const editsText = edited.get("edits")?.trim() || null;
    const edits = editsText === null || link.seed === null ? null : decodeEdits(editsText);
    return {
        seed: link.seed, wasAsked: true, wasRolled, settings: link.settings, isSettingsBad: link.isSettingsBad, genreKey: link.genreKey,
        edits, isEditsBad: editsText !== null && edits === null, version: edited.get("v")?.trim() || null,
    };
}

/**
 *     An address's fragment read as its keys and values: an edited song's edits and the version it was made in (songLink),
 *     and edit, the editing view's mark, a key alone.
 */
const fragmentOf = (address) => new URLSearchParams(address.hash.slice(1));

/** An address with a fragment of these keys and values, each written as it is, a key with no value alone, "#edits=…&v=…&edit"; none for none. */
function withFragment(address, fragment) {
    const written = new URL(address);
    written.hash = [...fragment].map(([key, value]) => (value === "" ? key : `${key}=${encodeURIComponent(value)}`)).join("&");
    return written;
}

/** Whether an address is the editing view's: its fragment holds edit. */
const isEditHash = (address) => fragmentOf(address).has("edit");

/** An address as the editing view's, edit last in its fragment, or not, its edits kept either way. */
function withEditHash(address, isEditing) {
    const fragment = fragmentOf(new URL(address));
    fragment.delete("edit");
    if (isEditing) fragment.append("edit", "");
    return withFragment(address, fragment);
}

/**
 *     Keeps the address on the song being heard, as it is heard, so a refresh gives the same one back and the address
 *     bar is itself a shareable link. Replaced rather than pushed: every roll of the dice is not a place to go back to.
 *
 *     Whether the page rolled this one goes on the entry with it. The address cannot say so by itself: a song the page
 *     put there and a song somebody sent read the same, and a refresh of a rolled song is still a rolled song, so it
 *     should go on rolling when it ends.
 */
function rememberSong(wasRolled = history.state?.rolled === true) {
    // but a song no link names, a listening question's or one in a genre not kept, whose address would name another
    if (songSeed === null || !isNamed() || asksQuestion) return;

    try {
        // kept on the editing view's entry, while it is open, as the view's own address
        history.replaceState({ ...history.state, rolled: wasRolled }, "", withEditHash(songLink(), map.isOpen));
    } catch {
        // an address that cannot be rewritten costs nothing here; the share button reads the song itself
    }
}

/**
 *     Whether the song on the page is one its seed, its settings and its genre name, which a link, the list and a rating
 *     carry: not one with stages left out, a listening question's without, nor one in a genre the server did not keep.
 */
function isNamed() {
    return songSkipped.length === 0 && (songGenreKey !== null || !sendsAGenre(songSettings.genre));
}

/** Whether settings send a genre with the song: one naming a choice, as a genre of a name alone is sent as none. */
function sendsAGenre(genre) {
    return Object.keys(genre.choices).length > 0;
}

/**
 *     The link to the song on the page, which is this address with its seed and its settings, its mix as it is now; never
 *     the listening question the page may be asking, which would open its strip rather than the song. An edited song's
 *     edits and version in its fragment, which no server is sent, so that however many changes it holds the page asking
 *     for it is never refused for its length, nor its edits sent on as where a page came from; a link that held them in
 *     its query moved over.
 */
function songLink() {
    const address = new URL(location.href);
    address.hash = "";
    address.searchParams.delete("seed");
    address.searchParams.delete("listen");
    address.searchParams.set("song", songSeed);
    address.searchParams.set("settings", formatSettings(heardSettings()));
    if (songGenreKey === null) address.searchParams.delete("genre");
    else address.searchParams.set("genre", songGenreKey);
    // an edited song's edits, and the version it was made in, the songs' and the edited songs' (madeIn), which a page of a
    // later one says may sound otherwise
    const edits = songEditsText();
    const version = madeIn();
    address.searchParams.delete("edits");
    address.searchParams.delete("v");
    const fragment = new URLSearchParams();
    if (edits !== null) {
        fragment.set("edits", edits);
        if (version !== null) fragment.set("v", version);
    }

    return withFragment(address, fragment).toString();
}

/**
 *     The settings of the song on the page with the mix as the page has it now, which is heard at once: what a link, the
 *     address, an export and the download name and make. A change of what the song is made of is theirs only once its
 *     remake has come, as one still to come, or failed, is not the song being heard; so are the drum groups' volumes,
 *     which the server makes into the song.
 */
function heardSettings() {
    const heard = structuredClone(songSettings);
    heard.volume = settings.volume;
    for (const part of PARTS) {
        const { instrument, volume, pan } = settings.parts[part];
        heard.parts[part] = { ...heard.parts[part], instrument: { ...instrument }, volume, pan: { ...pan } };
    }
    return heard;
}

/**
 *     What every event about the song on the page carries: which song it is, and what it was heard with; none of it for a
 *     song no name names (isNamed), whose events would count towards the song of the same seed and settings, nor for an
 *     edited song as heard, which is told as edited, as editor use, and never as the seed's.
 */
function aboutSong(measurements = {}) {
    const isHeardEdited = isEdited() && !isUnedited;
    const named = songSeed !== null && isNamed() && !isHeardEdited;
    return {
        seed: named ? songSeed : null,
        version: songVersion,
        settings: named ? formatSettings(songSettings) : null,
        genre: named ? songGenreKey : null,
        ...(isHeardEdited ? { edited: true } : {}),
        ...measurements,
    };
}

/**
 *     A song as the page names it: its seed, and what of its settings names it too, and its genre's key, which the same
 *     seed is another song by.
 */
function songName(seed, songSettings, genreKey) {
    const identity = identityOf(songSettings);
    const named = identity === "" ? seed : `${seed}.${identity}`;
    return genreKey === null ? named : `${named}~${genreKey}`;
}

/** The song on the page, as the page names it; null before the first. */
function currentSong() {
    return songSeed === null ? null : songName(songSeed, songSettings, songGenreKey);
}

/** The name the song on the page is downloaded under: its name, as a link names it, its genre's key among it. */
function fileName() {
    return `song-${currentSong()}`;
}

const BUSY = "The server is busy. Trying again…";
// what a change of the song in the map says where its song could not be made, before why, which says to try again
const NOT_MADE = "Your change was not made";
const BUSY_RETRIES = 3;

/**
 *     Asks for a song, and again, a few times, while the server is too busy to make it, after as long as it says, and
 *     a little longer at random, so that the pages it turned away at once do not all come back at once.
 */
async function requestSong(song, signal = undefined, isViewed = false) {
    try {
        for (let attempt = 0; ; attempt++) {
            const response = await fetch(new URL("api/songs/generate", location.href), {
                method: "POST",
                // as JSON, with its view, for the map (readAnswer)
                headers: isViewed ? { "Content-Type": "application/json", Accept: "application/json" } : { "Content-Type": "application/json" },
                body: JSON.stringify(song),
                signal,
            });
            if ((response.status !== 503 && response.status !== 429) || attempt === BUSY_RETRIES) return response;

            setStatus(BUSY);
            const seconds = Math.min(Math.max(Number(response.headers.get("Retry-After")) || 1, 1), 10);
            await pause(seconds * 1000 * (1 + Math.random() / 2), signal);
        }
    } finally {
        // whatever came of it, the waiting is over
        if (elements.status.textContent === BUSY) setStatus("");
    }
}

/**
 *     A song's answer, whichever way it came: the MIDI file with what the song is in its headers, or, asked for the map, one
 *     JSON answer of the same and the song's view (the server's SongAnswer), its file in base64. Its file, its report
 *     (X-Song-Settings), its seed, its version, its genre's key and its view, none for a file.
 */
async function readAnswer(response, seed) {
    if (response.headers.get("Content-Type")?.startsWith("application/json")) {
        const answer = await response.json();
        const song = Uint8Array.from(atob(answer.midi), (x) => x.charCodeAt(0)).buffer;
        return { song, report: answer.report, seed: answer.seed, version: answer.version, genreKey: answer.genreKey ?? null, view: answer.view };
    }
    const song = await response.arrayBuffer();
    const headers = response.headers;
    return { song, report: JSON.parse(headers.get("X-Song-Settings")), seed: headers.get("X-Song-Seed") ?? seed, version: headers.get("X-Song-Version"), genreKey: headers.get("X-Genre-Key"), view: null };
}

/**
 *     Answers whether a song arrived, which is what tells a roll of the next one that it has something to play. A new
 *     song is asked for by its seed, null for a random one, with the settings as they are; <paramref name="isRolled" />
 *     says it was the page's own to roll rather than one asked for, which is what makes it lead to another when it
 *     ends, and a seed refreshed back into the address is still one the page rolled, so the caller is allowed to say
 *     so. A song remade (<paramref name="isRemade" />) is the one on the page asked for again with changed settings,
 *     which replaces it where it plays, and takes its place on the list, as one gone back to keeps its own
 *     (<paramref name="keepsPlace" />).
 */
async function generate(seed, { isRolled = seed === null, isRemade = false, keepsPlace = false, signal = undefined, asked = settings, edit = null, edited = null, goesOn = false, said = null } = {}) {
    if (isEveryPartOff(asked)) {
        showEveryPartOff();
        return false;
    }

    // a new song lets go of the one on its way, the latest ask being the one that plays, and keeps the settings of the
    // song on the page for a Stop to put back
    let ask = null;
    if (!isRemade) {
        ask = { controller: new AbortController(), wanted: wantedOf(seed, asked, edited), restore: arrival?.restore ?? settings };
        arrival?.controller.abort();
        arrival = ask;
        // the changes of the song left, whose song never came, with it
        unmade = null;
        signal = ask.controller.signal;
        if (asked !== settings) {
            settings = asked;
            keepCurrentSettings();
            showSettings();
        }

        updateGenerateButtons();
        updateTransport();
        cancelRegeneration();
        cancelDownloadRefresh();
        setStatus("");
    }

    songsComing++;
    showWork(elements.nowPlaying, "Making the song");
    // whether the song came and took the page's, which one that did not leaves to the song it has
    let isCommitted = false;
    try {
        // a new song's stages as asked, a remake's as its song's
        const skip = isRemade ? songSkipped : skipped;
        // the settings it is asked with, which name it when it comes, whatever is changed on the page meanwhile, a copy, as
        // a slider writes the page's in place
        const requested = structuredClone(settings);
        // a remake's order as the page has it, a new song's its own, or its edits' for an edited one, a ✎ entry's or a link's
        let form = isRemade ? pageForm : edited?.form ?? null;
        // and its takes
        let takes = isRemade ? pageTakes : edited?.takes ?? [];
        // and its set values, an edited song's read again once the server has served its entries, which a set of a device is
        // read by (sets.js readSets), those not in their domains kept unused, and where it could not serve them, every set of
        // a choice the page does not know by itself
        const fromSets = isRemade || edited === null ? null : (await optionsListed, readSets(edited.sets ?? [], { isFinal: true }));
        let sets = isRemade ? pageSets : fromSets?.sets ?? [];
        // and its point lists, read the same way, those not read kept unused among the sets
        const fromPoints = isRemade || edited === null ? null : readSets(edited.points ?? [], { isFinal: true });
        let points = isRemade ? pagePoints : fromPoints?.sets ?? [];
        // and its own values: a remake's as the page has them but those a change of the settings for every song gave
        // otherwise, which it takes out (interaction §6); an edited song's those this version can use, the others kept unused
        // (an undo or a redo puts back the settings and the values together, which no change of the settings takes out)
        const overridden = isRemade && !isUnedited && edit === null ? overriddenBy(pageValues, songSettings, requested) : [];
        const fromEdits = isRemade || edited === null ? null : usable(edited.values, await optionsListed);
        const values = isRemade ? withoutValues(pageValues, overridden) : fromEdits?.values ?? {};
        // the order an edited link held that this version cannot use, which the song plays without, and its takes
        let unusedForm = null;
        let refusedTakes = [];
        let refusedSets = [];
        // an edited link's song asked for with its view, which says whether its order was used
        const isViewed = map.isOpen || edited?.fromLink === true;
        // a remake heard unedited asked for with the settings alone, its edits kept as the song's
        const isPlain = isRemade && isUnedited;
        const asking = () => songRequest(seed, requested, isPlain ? { skip, form: null, takes: [], sets: [], points: [], values: {} } : { skip, form, takes, sets, points, values });
        let request = asking();
        // a song the map was shown before, as one gone back to on the list, taken as it was answered; another asked for
        let answer = map.isOpen && seed !== null ? keptView(request) : null;
        if (answer === null) {
            let response = await requestSong(request, signal, isViewed);
            // an order the server refuses, a link's, given up: the song's original order plays
            if (response.status === 400 && edited?.fromLink === true && form !== null && !signal?.aborted) {
                unusedForm = form;
                form = null;
                request = asking();
                response = await requestSong(request, signal, isViewed);
            }
            // and its takes, where the server refuses one the page read as one it can play: the song played without them
            if (response.status === 400 && edited?.fromLink === true && takes.length > 0 && !signal?.aborted) {
                refusedTakes = takes;
                takes = [];
                request = asking();
                response = await requestSong(request, signal, isViewed);
            }
            // and its set values, the same way
            if (response.status === 400 && edited?.fromLink === true && sets.length + points.length > 0 && !signal?.aborted) {
                refusedSets = [...sets, ...points];
                sets = [];
                points = [];
                request = asking();
                response = await requestSong(request, signal, isViewed);
            }
            if (!response.ok) {
                if (signal?.aborted) return false;
                setStatus(`${edit !== null ? edit.notMade ?? NOT_MADE : "Could not generate a song"}: ${await describeFailure(response, true)}`, true);
                track("song_failed", { detail: `http ${response.status}` });
                return false;
            }
            answer = await readAnswer(response, seed);
            if (answer.view !== null && seed !== null) keepView(request, answer);
        }
        // or one it made without it, as its view says
        if (edited?.fromLink === true && form !== null && (answer.view?.edits?.notApplied ?? []).some((x) => x.edit === "form")) {
            unusedForm = form;
            form = null;
        }
        const serverNotApplied = isPlain ? songServerNotApplied : form === null && takes.length === 0 && sets.length === 0 && points.length === 0 ? 0 : answer.view?.edits?.notApplied?.length ?? 0;
        // let go of once it was all here, which the reading no longer notices
        if (signal?.aborted) return false;

        const { song, report } = answer;

        // a song replaced while playing was listened to up to here, and the next one is from here
        if (!isRemade && startedListening !== null) {
            reportListening();
            startedListening = performance.now();
        }

        // a song made again into another, its settings or its genre named otherwise, or edited where it was not or the other
        // way round, listened to as the one it was up to here
        const heard = isRemade && startedListening !== null ? { about: aboutSong(), name: currentSong() } : null;
        // settings changed on the page while it came that make another song than it, by its name, or that the server makes
        // into it, the drum groups' volumes, put back once it is named and made again; a mix moved, which names no other
        // song and is heard at once, taken as it is
        const newer =
            identityOf(settings) !== identityOf(requested) ||
            !isSameGenre(settings.genre, requested.genre) ||
            JSON.stringify(settings.drumGroups) !== JSON.stringify(requested.drumGroups)
                ? settings
                : null;
        // only once the whole song is here: a body that fails halfway leaves the old song as it was
        const made = applyReport(newer === null ? settings : requested, report);
        ({ settings, channels, levels, others, own, sounds, secondTakes } = made);
        partsInSong = made.plays;
        drumGroupsPresent = made.drumGroups;
        drumPiecesPlayed = made.drumPieces;
        // the edited song left, by its ✎ entry, its changes to undo kept by it
        const left = isRemade ? null : leaveSong();
        songSeed = answer.seed;
        const settingsBefore = songSettings;
        const formBefore = songForm;
        const valuesBefore = songValues;
        songSettings = structuredClone(settings);
        songForm = form;
        songTakes = takes;
        songSets = sets;
        songPoints = points;
        songValues = values;
        isCommitted = true;
        if (!isRemade) {
            // a new song starts with its own order and takes, or its edits', and no changes to undo until its own are found (takeStack)
            pageForm = form;
            pageTakes = takes;
            pageSets = sets;
            pagePoints = points;
            pageValues = values;
            songUnused = unusedForm ?? edited?.unused ?? null;
            songUnusedValues = { ...(edited?.unusedValues ?? {}), ...(fromEdits?.unused ?? {}) };
            songUnusedTakes = [...(edited?.unusedTakes ?? []), ...refusedTakes];
            songUnusedSets = [...(edited?.unusedSets ?? []), ...(fromSets?.unused ?? []), ...(fromPoints?.unused ?? []), ...refusedSets];
            songEntryId = edited?.entryId ?? null;
            editHistory = { undo: [], redo: [] };
            // and is heard edited
            isUnedited = false;
            map.setUnedited(false);
        } else {
            // the song's own values the change of the settings took out, the page's too
            if (overridden.length > 0) pageValues = values;
            if (edit === null && (editHistory.undo.length + editHistory.redo.length > 0 || overridden.length > 0) && settingsBefore !== null
                && JSON.stringify(requestFor(songSeed, settingsBefore)) !== JSON.stringify(requestFor(songSeed, songSettings))) {
                // a change of the settings on a song changed in the map is one of its changes too, undone with the panel's
                // and with the song's own values it took out
                editHistory.undo.push({
                    state: {
                        settings: settingsBefore, form: formBefore, takes: songTakes, sets: songSets, points: songPoints, values: valuesBefore, unused: songUnused, unusedValues: songUnusedValues,
                        unusedTakes: songUnusedTakes, unusedSets: songUnusedSets,
                    },
                    label: "the change of the settings",
                });
                editHistory.redo = [];
            }
        }
        showHistory();
        songHarmony = readHarmony(song);
        playedSeconds = 0;
        pendingPlace = null;
        showHarmony(0);
        songSkipped = skip;
        // a preset by its id, which a link reads as it is, another genre by the key the server keeps it by; the server's
        // key that of the genre the song was asked in, its own value's where it has one, the key of the genre it was made
        // with is the one it had, or its link's or its entry's
        const keptKey = isRemade ? (isSameGenre(settingsBefore.genre, settings.genre) ? songGenreKey : null) : edited?.genreKey ?? null;
        songGenreKey = presetOf(settings.genre)?.id ?? (values.genre === undefined || isPlain ? answer.genreKey : keptKey);
        if (heard !== null && (heard.name !== currentSong() || heard.about.edited !== aboutSong().edited)) {
            reportListening(heard.about);
            startedListening = performance.now();
        }
        songVersion = answer.version;
        songServerNotApplied = serverNotApplied;
        showName();
        // the song's length before, which a remade song's cursor keeps its share of
        const secondsBefore = songSeconds;
        showSections(report);
        // kept too as the map asks for the song on the page, which a random song's request does not name
        if (answer.view !== null) keepView(songRequest(songSeed, songSettings, { skip: songSkipped, ...heardEdits() }), answer);
        // the map shows the song that came, its view with it, or asked for again with one, as a song asked for before
        // the map opened comes without
        // a remake by a change of the order going on from the same place in it as the old one was
        const swapTo = (edit !== null || goesOn) && shownView !== null && answer.view !== null ? placeAcross.bind(null, shownView, answer.view) : null;
        let shown = null;
        if (map.isOpen) {
            if (answer.view !== null) shown = showMap(answer, edit);
            else askForView();
        }
        // the cursor carried as the playhead is: by its place in the same appearance where the song goes on from it, by the
        // same share of the song for other settings, to the start of a new song; from where the song before this one,
        // still on its way, carried it. Put once the player has the song, the old one's kept until then, with where it
        // was, which the playhead, stopped there, goes from with it
        const carrying = pendingCursor?.to ?? cursor;
        const carried = !isRemade ? 0 : carrying === null ? null
            : swapTo !== null ? swapTo(carrying)
            : secondsBefore > 0 ? Math.min((carrying / secondsBefore) * report.seconds, report.seconds) : carrying;
        pendingCursor = { from: pendingCursor?.from ?? cursor, to: carried };

        // a new song is heard whole, a song made again as it was being heard, and a listening question's as the last was
        if (!isRemade && !asksQuestion) {
            muted.clear();
            soloed.clear();
        }
        showSettings();
        showRating(isEdited() ? null : recallRating(songVersion, currentSong()));
        // a song no link, list or rating could name is heard here alone (isNamed)
        if (isNamed() && !asksQuestion) {
            rememberSong(isRemade ? undefined : isRolled);
            addToHistory(isRemade, keepsPlace);
        }
        if (!isRemade) takeStack();
        showHistory();
        showMapButton();
        // offered for download first, and as a copy, so it stays usable whatever the audio stack does
        offerDownload(song);
        if (edit !== null) {
            sayEdit(edit, shown);
        } else if (said !== null) {
            setStatus(said);
        } else if (isRemade) {
            announce("The song is made again with the new settings.");
        } else {
            announce(`Generated song ${songSeed}.`);
            track("song_generated", aboutSong());
        }
        if (!isRemade && left !== null && left !== songEntryId) {
            sayWith(LEFT_EDITED, [{ label: "Back to your edited song", action: () => backToEdited(left) }]);
        }

        if (newer !== null) {
            settings = newer;
            keepCurrentSettings();
            showSettings();
            scheduleRegeneration();
        }

        songFile = song.slice(0);
        fileInstruments = Object.fromEntries(PARTS.map((part) => [part, requested.parts[part].instrument.isGiven ? requested.parts[part].instrument.value : null]));
        pendingSong = playedFile();
        pendingSwap = swapTo ?? isRemade;
        hasSong = true;
        if (!isRemade) isSongRandom = isRolled;
        updateTransport();
        deliver();

        return true;
    } catch (error) {
        // one let go of for a later change is not a failure: that change is asking for its own song
        if (signal?.aborted) return false;

        setStatus(`${edit !== null ? edit.notMade ?? NOT_MADE : "Could not generate a song"}: ${error.message}`, true);
        track("song_failed", { detail: error.name || "failed" });
        return false;
    } finally {
        if (--songsComing === 0) hideWork(elements.nowPlaying);

        // one let go of for a newer song leaves the page to that one, and one stopped or failed leaves it as it was,
        // with the settings of the song on it
        if (ask !== null && arrival === ask) {
            if (!isCommitted && settings !== ask.restore) {
                settings = ask.restore;
                keepCurrentSettings();
                showSettings();
                // and a remake or a download asked for a change made while it came, which the settings put back undo
                cancelRegeneration();
                cancelDownloadRefresh();
            }
            if (signal.aborted) setStatus("");
            arrival = null;
            updateGenerateButtons();
            updateTransport();
        }
    }
}

// how long the settings stay as they are, in milliseconds, before the song is asked for again with them: short, as a
// remake let go of frees the server at once
const REMAKE_WAIT = 200;

/**
 *     The song on the page asked for again, once the settings have stopped changing for a moment, with them, to replace
 *     it where it plays; one on its way is let go of for the newer change.
 */
function scheduleRegeneration() {
    cancelRegeneration();
    if (songSeed === null || isEveryPartOff(settings)) return;

    regenerationTimer = setTimeout(() => {
        regenerationTimer = null;

        // a new song on its way is the one to remake once it is here, not the one it replaces
        if (arrival !== null) {
            scheduleRegeneration();
            return;
        }

        cancelDownloadRefresh();
        regeneration = new AbortController();
        const signal = regeneration.signal;
        generate(songSeed, { isRemade: true, signal }).then((made) => {
            if (!signal.aborted) settleUnmade(made);
        }).finally(() => {
            if (regeneration?.signal === signal) regeneration = null;
        });
    }, REMAKE_WAIT);
}

function cancelRegeneration() {
    clearTimeout(regenerationTimer);
    regenerationTimer = null;
    regeneration?.abort();
    regeneration = null;
}

/**
 *     The buttons that ask for a song are disabled while every part is off, which leaves nothing to play, Generate while a
 *     song is on its way, as a second press would let go of a song for another just as random, unheard, and the seed's
 *     while none is typed. A seed, typed or from the list, is a song of its own asked for, which takes the place of the
 *     one on its way.
 */
function updateGenerateButtons() {
    elements.generate.disabled = arrival !== null || isEveryPartOff(settings);
    elements.generateSeeded.disabled = isEveryPartOff(settings) || elements.seedInput.value.trim() === "";
    updateWalkButtons();
}

/** Says, where the settings are and on the status line, that every part is off, and why nothing can be generated. */
const EVERY_PART_OFF = "Every part is off, so there is nothing to play. Turn a part on in Parts.";

function showEveryPartOff() {
    const isOff = isEveryPartOff(settings);
    elements.allOff.hidden = !isOff;
    updateGenerateButtons();
    if (isOff) setStatus(EVERY_PART_OFF, true);
    else if (elements.status.textContent === EVERY_PART_OFF) setStatus("");
}

/**
 *     Safari says "Load failed" and Chrome "Failed to fetch"; neither says what to do next. A soundfont
 *     is tens of megabytes, so the answer is usually to try it again or to take a smaller one.
 */
function explain(error) {
    if (error.name !== "TypeError") return error.message;

    return error.got > 0
        ? "the download stopped. Choose it again or pick a smaller one."
        : "the download would not start. Try again.";
}

/** A refusal in words, a song's or a soundfont file's, by what was asked for: a busy server or too many asks said as such. */
async function describeFailure(response, isSong) {
    if (response.status === 503) return isSong ? "the server is busy making other songs. Try again in a moment." : "the server is busy. Try again in a moment.";
    if (response.status === 429) return isSong ? "songs are being asked for faster than they can be made. Try again in a moment." : "files are being asked for faster than they can be sent. Try again in a moment.";
    try {
        const body = await response.json();
        return body.error ?? body.detail ?? body.title ?? response.statusText;
    } catch {
        return response.statusText || `HTTP ${response.status}`;
    }
}

function offerDownload(song) {
    if (downloadUrl) URL.revokeObjectURL(downloadUrl);

    downloadUrl = URL.createObjectURL(new Blob([song], { type: "audio/midi" }));
    elements.download.href = downloadUrl;
    elements.download.download = `${fileName()}.mid`;
    elements.download.removeAttribute("aria-disabled");
}

// the download is a plain anchor, so the click is the only place it can be noticed
elements.download.addEventListener("click", () => {
    track("download_mid", aboutSong());
});

// --- the settings kept -----------------------------------------------------

/** The settings and the genre this browser left last time, every value given as it was; none given on a first visit. */
function restoreSettings() {
    const kept = parseSettings(recallSettings());
    return { ...(kept === null ? defaultSettings() : givenOnly(kept)), genre: keptGenre(recallGenre()) };
}

/** The genre kept: a preset's as it is now, by its id, none for a preset gone since, or the copy kept. */
function keptGenre(kept) {
    if (kept === null) return noGenre();
    if (kept.preset === undefined) return kept;
    const preset = presetById(kept.preset);
    return preset === null ? noGenre() : asGenre(preset);
}

/** Keeps the settings for the next visit, and says how many of them change the song. */
function keepCurrentSettings() {
    // a listening question's songs leave the page's own settings and genre as they were
    if (!asksQuestion) {
        keepSettings(formatSettings(givenOnly(settings)));
        // a preset by its id, so that the next visit hears it as it is then, another genre whole
        const preset = presetOf(settings.genre);
        keepGenre(!sendsAGenre(settings.genre) ? null : preset !== null ? { preset: preset.id } : settings.genre);
    }
    showGiven();
}

/** How many of the settings change the song, as each panel's heading says: the composition's values, and the parts'. */
function showGiven() {
    const parts = PARTS.filter((part) => settings.parts[part].plays !== "random").length + (settings.drumPieces.isGiven ? 1 : 0);
    elements.compositionState.textContent = formatGiven(givenCount(settings));
    elements.partsState.textContent = formatGiven(parts);
}

function formatGiven(given) {
    return given === 0 ? "All drawn" : `${given} given`;
}

// --- the songs so far ------------------------------------------------------

/** How many songs the page keeps before the oldest is let go of, the ✎ entries, which are pinned, aside. */
const SONGS_KEPT = 50;

restoreHistory();

/**
 *     Puts back the list this browser kept, before a song is asked for, so the one this visit opens
 *     with goes on top of what came before rather than starting the list over.
 */
function restoreHistory() {
    // a song whose settings are of no format the page reads any more is let go of, rather than played with none, and an
    // edited one whose edits it cannot read
    let plain = 0;
    const entries = recallHistory()
        .filter((entry) => {
            const { seed, entrySettings, editsText, edits } = readEntry(entry);
            return seed !== null && entrySettings !== null && (editsText === null || edits !== null);
        })
        .filter((entry) => readEntry(entry).editsText !== null || plain++ < SONGS_KEPT);
    elements.history.append(...entries.map((entry) => createHistoryItem(entry)));
    elements.clearHistory.disabled = elements.history.children.length === 0;
}

/** The songs in the list, newest first, as the page keeps them: the buttons are the list, so it is read off them. */
function historyEntries() {
    return [...elements.history.children].map((item) => item.dataset.entry);
}

/**
 *     The list is this browser's to be rid of, as what says what anybody listened to, and with it the copies of the genres
 *     its songs were made in, and its ✎ entries. A song's rating stays, given rather than kept of what was heard, so that a
 *     song rated is still so when it comes again.
 */
elements.clearHistory.addEventListener("click", () => {
    elements.history.replaceChildren();
    elements.clearHistory.disabled = true;
    stacks.clear();
    keepHistory([]);
    keepGenreCopies({});
    updateWalkButtons();
});

/** A song's entry as the list keeps it: its seed, its settings, its genre's key, and its edits where it has any. */
function entryOf(seed, entrySettings, genreKey, editsText = null) {
    const named = `${seed}:${formatSettings(givenOnly(entrySettings))}`;
    if (editsText !== null) return `${named}:${genreKey ?? ""}:${editsText}`;
    return genreKey === null ? named : `${named}:${genreKey}`;
}

/** The song on the list now, marked as the one on the page; null where none is. */
function currentItem() {
    return [...elements.history.children].find((item) => item.getAttribute("aria-current") === "true") ?? null;
}

/** A ✎ entry of the list by its id; null where it is gone. */
function editedItem(id) {
    return id === null ? null : [...elements.history.children].find((item) => item.dataset.editedId === id) ?? null;
}

/** Whether an item of the list is a ✎ entry, an edited song's, which is pinned. */
function isEditedItem(item) {
    return item.dataset.editedId !== undefined;
}

/**
 *     Puts the song on the page on top of the list, however it came about: rolled, typed, followed from a link, rolled
 *     by the song before it running out, or pressed on the list itself. The list is the order songs were heard in, so a
 *     song heard again moves to the top, and wherever it was before is taken off; but a song gone back to with Previous
 *     keeps its place, so that Previous goes on back down the list, and a song remade with changed settings takes the
 *     place of the one it was made from, so that trying settings does not fill the list. An edited song has its ✎ entry
 *     instead (placeEdited).
 */
function addToHistory(isRemade, keepsPlace) {
    if (isEdited()) {
        placeEdited(isRemade);
    } else {
        const name = currentSong();
        const entry = entryOf(songSeed, songSettings, songGenreKey);
        const current = currentItem();
        // the song unedited again (D5): its live ✎ entry taken out, and the original it was made from the song on the page
        const wasEdited = isRemade && current !== null && isEditedItem(current);
        const earlier = [...elements.history.children].filter((item) => !isEditedItem(item) && (item.dataset.song === name || (isRemade && item === current)));
        const place = isRemade || keepsPlace ? (earlier.includes(current) ? current : earlier[0]) : undefined;

        // the keyboard follows a pressed song to its place, rather than being dropped with the button it was on
        const wasFocused = earlier.some((x) => x.contains(document.activeElement));
        const item = createHistoryItem(entry);
        if (place === undefined && wasEdited) {
            current.after(item);
            for (const other of earlier) other.remove();
        } else if (place === undefined) {
            for (const other of earlier) other.remove();
            elements.history.prepend(item);
            // the song on the page is the top of the list, so that is where the list is scrolled to
            elements.history.scrollTop = 0;
        } else {
            place.replaceWith(item);
            for (const other of earlier) other.remove();
            showInList(item);
        }
        if (wasEdited && current.dataset.copy === undefined) current.remove();
        if (wasFocused) item.focus({ preventScroll: true });
        markCurrent(item);
    }

    // the oldest songs let go of past the list's length, the ✎ entries kept
    const plain = [...elements.history.children].filter((item) => !isEditedItem(item));
    for (const item of plain.slice(SONGS_KEPT)) item.remove();

    keepHistory(historyEntries());
    keepGenreCopy(songGenreKey, settings.genre);
    elements.clearHistory.disabled = false;
}

/**
 *     The edited song's ✎ entry, made the song on the page: its own, by its id, with its edits as they are now, kept in its
 *     place; or, at its first edit, or an Undo bringing edits back after D5, a new one directly above the song it was made
 *     from, which stays; or, for a song not edited here, as an edited link's, the entry with the same edits, or a new one
 *     on top.
 */
function placeEdited(isRemade) {
    const entry = entryOf(songSeed, songSettings, songGenreKey, songEditsText(true));
    let item = editedItem(songEntryId);
    if (item === null && songEntryId === null && !isRemade)
        item = [...elements.history.children].find((x) => isEditedItem(x) && x.dataset.entry === entry) ?? null;
    if (item !== null) {
        const kept = createHistoryItem(item.dataset.copy === undefined ? entry : `${entry}:${item.dataset.copy}`, item.dataset.editedId);
        const wasFocused = item.contains(document.activeElement);
        item.replaceWith(kept);
        if (wasFocused) kept.querySelector(".history-open").focus({ preventScroll: true });
        songEntryId = kept.dataset.editedId;
        markCurrent(kept);
        return;
    }

    const made = createHistoryItem(entry, songEntryId ?? undefined);
    songEntryId = made.dataset.editedId;
    const current = currentItem();
    if (isRemade && current !== null) {
        current.before(made);
        showInList(made);
    } else {
        elements.history.prepend(made);
        elements.history.scrollTop = 0;
    }
    markCurrent(made);
}

/**
 *     What the song on the page leaves behind as another comes: its changes to undo, kept by its ✎ entry, or by its name
 *     where it is unedited again, for the tab's life; and its ✎ entry, where it is an edited song, which Back to your edited
 *     song returns to; null where it is not.
 */
function leaveSong() {
    if (songSeed === null) return null;
    const key = isEdited() && songEntryId !== null ? songEntryId : currentSong();
    if (editHistory.undo.length + editHistory.redo.length > 0) stacks.set(key, { undo: editHistory.undo, redo: editHistory.redo, entryId: songEntryId });
    else stacks.delete(key);
    return isEdited() ? songEntryId : null;
}

/** The song come's changes to undo, as it left them, by its ✎ entry, or by its name where it was unedited again. */
function takeStack() {
    const kept = stacks.get(isEdited() && songEntryId !== null ? songEntryId : currentSong());
    if (kept === undefined) return;
    editHistory = { undo: kept.undo, redo: kept.redo };
    if (!isEdited()) songEntryId = kept.entryId;
}

/** Returns to the edited song left, by its ✎ entry, with its changes to undo. */
function backToEdited(id) {
    const item = editedItem(id);
    if (item === null) {
        setStatus("That edited song is no longer in So far.", true);
        return;
    }
    playFromList(item, "history");
}

/** The edited song's ✎ entry duplicated at once, under it, saying when it was saved, pinned as every ✎ entry is. */
function saveCopy() {
    const item = editedItem(songEntryId);
    if (item === null || !isEdited()) return;
    const saved = Date.now().toString(36);
    const entry = item.dataset.copy === undefined ? item.dataset.entry : item.dataset.entry.slice(0, item.dataset.entry.lastIndexOf(":"));
    const copy = createHistoryItem(`${entry}:${saved}`);
    item.after(copy);
    showInList(copy);
    keepHistory(historyEntries());
    announce("Saved a copy in So far.");
    track("edited_saved");
}

/**
 *     Shows on a song of the list how this browser rated it, liked or not, in the version the page plays, as the
 *     song's own buttons do; nothing until the version is known, as the same seed is another song in another. An edited
 *     song has no rating.
 */
function showRatingInList(item) {
    if (isEditedItem(item)) return;
    const version = songVersion ?? serverVersion;
    const rating = version === null ? null : recallRating(version, item.dataset.song);
    item.textContent = rating === "up" ? `${item.dataset.text} ♥` : rating === "down" ? `${item.dataset.text} ✕` : item.dataset.text;
    item.setAttribute("aria-label", rating === "up" ? `${item.dataset.label}, liked` : rating === "down" ? `${item.dataset.label}, disliked` : item.dataset.label);
}

/** Shows every song of the list's rating, once the version is known. */
function showRatingsInList() {
    for (const item of elements.history.children) showRatingInList(item);
}

/** Marks the song on the page, which is where the list is being read from. */
function markCurrent(current) {
    for (const item of elements.history.children) {
        if (item === current) item.setAttribute("aria-current", "true");
        else item.removeAttribute("aria-current");
    }

    updateWalkButtons();
}

/**
 *     Scrolls the list, and the list alone, to show a song in it, as little as it takes: the page stays where it is, as
 *     whoever changed a setting further down is still there.
 */
function showInList(item) {
    const list = elements.history.getBoundingClientRect();
    const shown = item.getBoundingClientRect();
    if (shown.top < list.top) elements.history.scrollTop -= list.top - shown.top;
    else if (shown.bottom > list.bottom) elements.history.scrollTop += shown.bottom - list.bottom;
}

/** The song heard before the one on the page, the next down the list, null where there is none. */
function previousSong() {
    return currentItem()?.nextElementSibling ?? null;
}

/** The song heard after the one on the page, the next up the list, null where it is the latest. */
function nextSong() {
    return currentItem()?.previousElementSibling ?? null;
}

/** Previous wants a song before; Next, past the latest, a new one, which wants what Generate does. */
function updateWalkButtons() {
    elements.previous.disabled = previousSong() === null;
    elements.next.disabled = nextSong() === null && elements.generate.disabled;
}

/** A song of the list, asked for as it was heard, in its genre, keeping its place on it; a ✎ entry's with its edits. */
async function playFromList(item, origin) {
    const { seed, entrySettings, genreKey, edits } = readEntry(item.dataset.entry);
    const listed = await listedSettings(entrySettings, genreKey);
    if (listed === null) return;
    const edited = edits === null ? null
        : {
            form: edits.form, unused: edits.unused, unusedValues: edits.unusedValues, unusedTakes: edits.unusedTakes, unusedSets: edits.unusedSets, takes: edits.takes, sets: edits.sets, points: edits.points, values: edits.values, genreKey,
            entryId: item.dataset.editedId,
        };
    const isMade = await playNew(seed, origin, listed, { keepsPlace: true, edited });
    // a ✎ entry made with an earlier RMG says so once its song is here, as a link does (F7)
    if (edits !== null && isMade && songEntryId === item.dataset.editedId) sayEditedEntry(edits.version);
}

/**
 *     A listed song's settings in its genre; none, said, where its genre cannot be fetched, as asking for it in no
 *     genre would be another song.
 */
async function listedSettings(entrySettings, genreKey) {
    const listed = await withGenre(entrySettings, genreKey);
    if (genreKey === null || hasAGenre(listed.genre)) return listed;
    setStatus("That song's genre could not be fetched, so it is not played. Try again in a moment.", true);
    return null;
}

/**
 *     Keeps a copy of the genre a song of the list was made in, by its key, and lets go of those of songs no longer on
 *     it, so that a song played again from the list has its genre without asking the server.
 */
function keepGenreCopy(key, genre) {
    const keys = new Set(historyEntries().map((entry) => readEntry(entry).genreKey).filter((x) => x !== null));
    const copies = Object.fromEntries(Object.entries(recallGenreCopies()).filter(([kept]) => keys.has(kept)));
    if (key !== null && hasAGenre(genre)) copies[key] = asGenre(genre);
    keepGenreCopies(copies);
}

/**
 *     The genre kept by a key, as this browser kept a copy of it, as the preset of that id or as the server keeps it;
 *     null where none has it.
 */
async function genreOf(key) {
    // a preset's id the preset as it is now, never an older copy of it
    const preset = presetById(key);
    if (preset !== null) return asGenre(preset);
    // a copy kept by the key itself, never a member every object has, which a link's key may name
    const copies = recallGenreCopies();
    if (Object.hasOwn(copies, key)) return copies[key];
    try {
        const response = await fetch(new URL(`api/genres/${encodeURIComponent(key)}`, location.href));
        if (!response.ok) return null;
        const kept = await response.json();
        return { name: kept.name, choices: kept.choices };
    } catch {
        return null;
    }
}

/** Settings with the genre of a key, or with none where there is no key or none is found by it. */
async function withGenre(songSettings, genreKey) {
    const genre = genreKey === null ? null : await genreOf(genreKey);
    return { ...songSettings, genre: genre ?? noGenre() };
}

function playPrevious(origin = "previous") {
    const item = previousSong();
    if (item !== null) playFromList(item, origin);
}

/** The song heard after this one, or a new one from the latest, the way a song running out leads to one. */
function playNext(origin = "next") {
    const item = nextSong();
    if (item !== null) playFromList(item, origin);
    else if (!elements.generate.disabled) playNew(null, origin);
}

elements.previous.addEventListener("click", () => playPrevious());
elements.next.addEventListener("click", () => playNext());

/**
 *     A song of the list, as its entry keeps it: its seed, the settings it was asked for with, its genre's key, if it has
 *     one, and, for an edited song's ✎ entry, its edits (encodeEdits) and when a copy was saved; a seed, settings or edits
 *     the page cannot read null, which the list lets go of (restoreHistory).
 */
function readEntry(entry) {
    const [seedText, settingsText, genreText, editsText, saved] = entry.split(":");
    return {
        seedText,
        seed: readSeed(seedText),
        entrySettings: parseSettings(settingsText),
        genreKey: genreText || null,
        editsText: editsText ?? null,
        edits: editsText === undefined ? null : decodeEdits(editsText),
        saved: saved === undefined ? null : parseInt(saved, 36),
    };
}

/**
 *     One song to come back to: its seed, marked where it was asked for with settings that change it, which it is asked
 *     for with again, the settings becoming the page's. What comes back is the song as it was generated and heard, and
 *     it is the song that was asked for: it leads to no other when it ends. An edited song's is its ✎ entry
 *     (createEditedItem).
 */
function createHistoryItem(entry, editedId = undefined) {
    const { seedText, seed, entrySettings, genreKey, editsText } = readEntry(entry);
    if (editsText !== null) return createEditedItem(entry, editedId);
    const identity = identityOf(entrySettings);

    const button = document.createElement("button");
    button.type = "button";
    button.dataset.entry = entry;
    button.dataset.seed = seedText;
    button.dataset.song = songName(seed, entrySettings, genreKey);
    const isGiven = identity !== "" || genreKey !== null;
    button.dataset.text = isGiven ? `${seedText} ⚙` : seedText;
    button.dataset.label = isGiven ? `Song ${seedText}, with its settings` : `Song ${seedText}`;
    showRatingInList(button);

    button.addEventListener("click", async () => {
        const listed = await listedSettings(entrySettings, genreKey);
        if (listed !== null) playNew(seed, "history", listed);
    });

    return button;
}

/**
 *     An edited song's ✎ entry: "seed ✎", a copy's with the time it was saved, which plays it with its edits and keeps its
 *     place; and its own ✕, shown on hover and focus, and on a touch screen in its ⋯. Its id keys its changes to undo
 *     (stacks), for the tab's life.
 */
function createEditedItem(entry, editedId) {
    const { seedText, seed, entrySettings, genreKey, saved } = readEntry(entry);
    const item = document.createElement("div");
    item.className = "history-edited";
    item.dataset.entry = entry;
    item.dataset.seed = seedText;
    item.dataset.song = songName(seed, entrySettings, genreKey);
    item.dataset.editedId = editedId ?? `edited-${++entryIds}`;
    if (saved !== null) item.dataset.copy = saved.toString(36);
    const time = saved === null ? "" : new Date(saved).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" });

    const open = document.createElement("button");
    open.type = "button";
    open.className = "history-open";
    open.textContent = saved === null ? `${seedText} ✎` : `${seedText} ✎ ${time}`;
    open.setAttribute("aria-label", saved === null ? `Song ${seedText}, edited` : `Song ${seedText}, edited, a copy saved at ${time}`);
    open.addEventListener("click", () => playFromList(item, "history"));

    const remove = document.createElement("button");
    remove.type = "button";
    remove.className = "history-remove";
    remove.textContent = "✕";
    remove.setAttribute("aria-label", `Remove ${open.getAttribute("aria-label")} from So far`);
    remove.title = "Remove from So far";
    remove.addEventListener("click", () => removeEdited(item));

    // on a touch screen, with no hover, the ✕ is in the entry's ⋯, a menu
    const more = document.createElement("button");
    more.type = "button";
    more.className = "history-more";
    more.textContent = "⋯";
    more.setAttribute("aria-label", `More for ${open.getAttribute("aria-label")}`);
    more.setAttribute("aria-haspopup", "menu");
    more.setAttribute("aria-expanded", "false");
    more.addEventListener("click", () => (item.querySelector(".history-menu") === null ? openEditedMenu(item, more) : closeEditedMenu(item)));

    item.append(open, more, remove);
    return item;
}

/**
 *     A ✎ entry's ⋯ opened, on a touch screen: a menu under the entry, in the list, with Remove from So far; closed by its
 *     ⋯ again, Escape, or a press anywhere else, the arrow keys going through its items.
 */
function openEditedMenu(item, more) {
    for (const other of elements.history.querySelectorAll(".history-edited")) closeEditedMenu(other);
    const menu = document.createElement("div");
    menu.className = "history-menu";
    menu.setAttribute("role", "menu");
    menu.setAttribute("aria-label", more.getAttribute("aria-label"));
    const entry = (text, action) => {
        const button = document.createElement("button");
        button.type = "button";
        button.setAttribute("role", "menuitem");
        button.textContent = text;
        button.addEventListener("click", () => {
            closeEditedMenu(item);
            action();
        });
        return button;
    };
    menu.append(entry("Remove from So far", () => removeEdited(item)));
    menu.addEventListener("keydown", (event) => {
        const items = [...menu.querySelectorAll("button")];
        const at = items.indexOf(document.activeElement);
        if (event.key === "Escape") {
            closeEditedMenu(item);
            more.focus();
        } else if (event.key === "ArrowDown" || event.key === "ArrowUp") {
            items[(at + (event.key === "ArrowDown" ? 1 : items.length - 1)) % items.length]?.focus();
        } else return;
        event.preventDefault();
        event.stopPropagation();
    });
    const outside = (event) => {
        if (!menu.contains(event.target) && !more.contains(event.target)) closeEditedMenu(item);
    };
    menu.closing = () => document.removeEventListener("pointerdown", outside, true);
    document.addEventListener("pointerdown", outside, true);
    item.classList.add("is-open");
    more.setAttribute("aria-expanded", "true");
    item.append(menu);
    menu.scrollIntoView({ block: "nearest" });
    menu.querySelector("button").focus({ preventScroll: true });
}

/** A ✎ entry's menu closed, where it is open. */
function closeEditedMenu(item) {
    const menu = item.querySelector(".history-menu");
    if (menu === null) return;
    menu.closing();
    menu.remove();
    item.classList.remove("is-open");
    item.querySelector(".history-more").setAttribute("aria-expanded", "false");
}

/** A ✎ entry taken off the list by its ✕, its changes to undo with it; the song on the page, where it is its, stays as it is. */
function removeEdited(item) {
    const wasCurrent = item.getAttribute("aria-current") === "true";
    stacks.delete(item.dataset.editedId);
    item.remove();
    if (wasCurrent) updateWalkButtons();
    keepHistory(historyEntries());
    elements.clearHistory.disabled = elements.history.children.length === 0;
    announce("Removed from So far.");
}

// --- sharing ---------------------------------------------------------------

elements.share.addEventListener("click", share);

/**
 *     Hands over a link to the song on the page: on a touch screen by its share sheet, as a phone shares, and everywhere
 *     else by the clipboard, where a browser may offer a share sheet with nothing behind it, as one on Linux does, which
 *     fails as if it were closed; each falling back on the other, and on the link shown to copy by hand. The link is the
 *     seed and the settings, so what arrives is the song with the mix as it was left.
 */
async function share() {
    const seed = songSeed;
    const link = songLink();
    const isSheetFirst = navigator.share !== undefined && matchMedia("(pointer: coarse)").matches;

    // closing a phone's share sheet halfway is thinking better of it, not a failure worth reporting
    if (isSheetFirst && (await shareBySheet(seed, link)) !== "failed") return;

    if (await copy(link)) {
        say("Copied");
        // an edited song's link plays its changes on another version's song, which the .mid keeps as heard
        if (isEdited()) sayLinkHanded(seed, link, "copied");
        else announce(`Link to song ${seed} copied.`);
        track("shared", aboutSong({ detail: "clipboard" }));
        return;
    }

    if (!isSheetFirst && navigator.share !== undefined && (await shareBySheet(seed, link)) === "shared") return;

    // nothing worked, so the link goes where it can at least be read and copied by hand
    setStatus(link);
    say("Above");
}

/** The link handed to the share sheet: shared, the sheet closed, or failed. */
async function shareBySheet(seed, link) {
    try {
        await navigator.share({ title: `RMG song ${seed}`, url: link });
        track("shared", aboutSong({ detail: "sheet" }));
        if (isEdited()) sayLinkHanded(seed, link, "shared");
        return "shared";
    } catch (error) {
        return error.name === "AbortError" ? "closed" : "failed";
    }
}

async function copy(text) {
    try {
        await navigator.clipboard.writeText(text);
        return true;
    } catch {
        // the clipboard is refused outside a secure context, which is any plain http address but localhost
    }

    return copyTheOldWay(text);
}

/** The way it was done before there was a clipboard to ask, which still works where asking is refused. */
function copyTheOldWay(text) {
    const field = document.createElement("textarea");
    field.value = text;
    field.setAttribute("readonly", "");
    field.style.position = "fixed";
    field.style.opacity = "0";
    document.body.append(field);

    try {
        field.select();
        return document.execCommand("copy");
    } catch {
        return false;
    } finally {
        field.remove();
    }
}

/** Says so on the button itself, which is where the eye already is, and puts it back afterwards. */
function say(word) {
    elements.shareLabel.textContent = word;
    // where the button is only its icon, the word shows beside it for as long as it is said
    elements.share.classList.add("saying");

    // a second press starts the wait over, rather than the first one cutting the second short
    clearTimeout(sayTimer);
    sayTimer = setTimeout(() => {
        elements.shareLabel.textContent = "Share";
        elements.share.classList.remove("saying");
    }, 1600);
}

// --- exporting -------------------------------------------------------------

elements.exportMp3.addEventListener("click", exportMp3);

/**
 *     Renders the song as the mixer has it and encodes it as an MP3. Both are long stretches of work, so
 *     they say how far along they are, and the page stays its own the whole time.
 */
async function exportMp3() {
    const name = `${fileName()}.mp3`;

    // taken now: a soundfont that fails to load while the song is fetched takes `source` with it
    const exporting = source;

    isExporting = true;
    updateTransport();
    setStatus("");
    // the song fetched, then rendered through the soundfont for the first half and encoded for the second
    showWork(elements.exportMp3, `Exporting ${name}`);

    try {
        const response = await requestSong(songRequest(songSeed, heardSettings(), { skip: songSkipped, ...heardEdits() }));
        if (!response.ok) throw new Error(await describeFailure(response, true));

        const song = await response.arrayBuffer();
        const soundFont = await exporting.blob.arrayBuffer();

        const audio = await renderSong(song, soundFont, (progress) => showWork(elements.exportMp3, `Exporting ${name}`, progress / 2));

        const mp3 = await encodeMp3(audio, Number(elements.bitrate.value), (progress) =>
            showWork(elements.exportMp3, `Exporting ${name}`, 0.5 + progress / 2));

        offerExport(mp3, name);
        announce(`Exported ${name}, ${formatSize(mp3.size)}.`);
        track("export_mp3", aboutSong({ detail: `${elements.bitrate.value} kbps` }));
    } catch (error) {
        setStatus(`Could not export ${name}: ${error.message}`, true);
    } finally {
        hideWork(elements.exportMp3);
        isExporting = false;
        updateTransport();
    }
}

/** Hands the file over at once: it was asked for outright, rather than offered like the song is. */
function offerExport(mp3, name) {
    if (exportUrl) URL.revokeObjectURL(exportUrl);

    exportUrl = URL.createObjectURL(mp3);

    const link = document.createElement("a");
    link.href = exportUrl;
    link.download = name;
    link.click();
}

// --- transport -------------------------------------------------------------

// a switch pressed in or not, as the rating is
const isAutoplayOn = () => elements.autoplay.getAttribute("aria-pressed") === "true";

elements.autoplay.setAttribute("aria-pressed", String(isAutoplaying()));

elements.autoplay.addEventListener("click", () => {
    elements.autoplay.setAttribute("aria-pressed", String(!isAutoplayOn()));
    setAutoplaying(isAutoplayOn());
});

elements.play.addEventListener("click", () => playOrPause());

/**
 *     The play button, which toggles, and the lock screen's play and pause, which each only go one way:
 *     <paramref name="wanted" /> is true to play, false to pause, and left out to toggle.
 */
async function playOrPause(wanted) {
    cancelPendingPlay();

    // this click is very likely the gesture the fetched song and soundfont have been waiting for
    await deliver();

    await withPlayer(async (player) => {
        if (player.paused) {
            if (wanted !== false) await startPlaying(player);
            return;
        }

        if (wanted === true) return;

        stopTicking();
        player.pause();
        reportListening();
        setPlayIcon(false);
        render(player);
        showMedia(player);
    }, "Playback failed");
}

/** Starts the song, and everything that follows it while it plays. */
async function startPlaying(player, origin = null) {
    await player.play();
    startTicking(player);
    setPlayIcon(true);
    showMedia(player);
    startedListening = performance.now();
    track("play", aboutSong({ detail: origin }));
}

/**
 *     The lock screen and media keys, which drive the page the way its own buttons do, Previous and Next walking the
 *     list as theirs do.
 */
const mediaControls = createMediaControls({
    play: () => playOrPause(true),
    pause: () => playOrPause(false),
    stop: () => elements.stop.click(),
    next: () => playNext("lockscreen"),
    previous: () => playPrevious("lockscreen"),
    // a seek is a place, the cursor put there as the seek bar puts it
    seek: (time, offset) => withPlayer((player) => seekTo(Math.min(Math.max(time ?? player.currentTime + offset, 0), player.duration)), "Seeking failed"),
});

/** Tells the lock screen where the song is, and whether it is playing. */
function showMedia(player, position = player.currentTime) {
    const seed = elements.seed.value;
    if (player.paused) mediaControls.paused(seed, position, player.duration);
    else mediaControls.playing(seed, position, player.duration);
}

/**
 *     How long the last unbroken stretch of playing lasted. Reported when it stops rather than while it
 *     runs, so listening costs one event however long it goes on for.
 */
function reportListening(heard = aboutSong()) {
    if (startedListening === null) return;

    const seconds = (performance.now() - startedListening) / 1000;
    startedListening = null;

    // the song heard as it arrived, a remade one's as it was before it was made again
    if (seconds >= 1) track("listened", { ...heard, seconds });
}

elements.stop.addEventListener("click", async () => {
    // a song on its way is let go of: Stop is the last word on what plays, and the page keeps the song it has
    arrival?.controller.abort();
    cancelPendingPlay();
    reportListening();
    // back to the cursor, or, already there, to the song's start, the cursor with it, as a second Stop of a DAW's; to the
    // start where no cursor was put
    const isAtCursor = cursor === null || Math.abs(shownAt - cursor) < AT_CURSOR;
    if (isAtCursor && cursor !== null) setCursor(0);
    const to = isAtCursor ? 0 : cursor;

    await withPlayer((player) => {
        stopTicking();
        // to the start, nothing left to start at once the player has the song; to the cursor, paused and moved there once
        if (to === 0) {
            player.stop();
            pendingPlace = null;
        } else {
            player.pause();
            if (player.duration > 0) player.currentTime = to;
            else pendingPlace = to;
        }
        setPlayIcon(false);
        render(player, to);
        mediaControls.paused(elements.seed.value, to, player.duration);
    }, "Playback failed");
});

/** Puts the cursor at a time in the song, null for none, which the map's ruler shows. */
function setCursor(seconds) {
    cursor = seconds;
    map.setCursor(seconds);
}

/**
 *     Puts the song at a time in it, as the seek bar let go of and the map's ruler do: the cursor there, the player moved
 *     there, playing on where it plays, and the map's lanes following it again.
 */
async function seekTo(seconds) {
    setCursor(seconds);
    // shown at once, the ticks leaving it until the player is there
    map.follow();
    settlesAt = performance.now() + SETTLE_MS;
    showElapsed(minutesAndSeconds(seconds));
    showHarmony(seconds);
    await withPlayer((player) => {
        // where it was put, or where the song starts once the player has it, whenever that is
        if (player.duration > 0) player.currentTime = seconds;
        else pendingPlace = seconds;
        render(player, seconds);
        showMedia(player, seconds);
    }, "Seeking failed");
}

/** The time the song is at, under the bar, and the bar's own, which a screen reader says rather than its share. */
function showElapsed(text) {
    elements.elapsed.textContent = text;
    elements.seek.setAttribute("aria-valuetext", text);
    showTime();
}

/** The time and the song's length said again in the map's header. */
function showTime() {
    map.setTime(elements.elapsed.textContent, elements.total.textContent);
}

// a Tab away from the bar is let go of on the next element, so leaving the bar ends the seek too
elements.seek.addEventListener("pointerdown", () => {
    isSeeking = true;
    seekedFrom = { value: elements.seek.value, elapsed: elements.elapsed.textContent };
});
elements.seek.addEventListener("keydown", () => (isSeeking = true));
elements.seek.addEventListener("keyup", () => (isSeeking = false));
elements.seek.addEventListener("blur", () => (isSeeking = false));
window.addEventListener("pointerup", () => (isSeeking = false));

// a touch that turns into a scroll is cancelled rather than let go of, and no change follows it, so the
// bar goes back to where the song is rather than staying where the finger happened to leave it
elements.seek.addEventListener("pointercancel", () => {
    isSeeking = false;
    if (seekedFrom === null) return;

    elements.seek.value = seekedFrom.value;
    showElapsed(seekedFrom.elapsed);
    seekedFrom = null;
});

// a seek replays the song up to the new place, so dragging only shows where it would go, and the
// sequencer is moved once, when the bar is let go of
elements.seek.addEventListener("input", async () => {
    // where it would go, whether or not the player has the song yet
    showElapsed(minutesAndSeconds(timeAt(Number(elements.seek.value))));
    showHarmony(timeAt(Number(elements.seek.value)));
});

// the bar let go of puts the cursor where it was
elements.seek.addEventListener("change", () => seekTo(timeAt(Number(elements.seek.value))));

elements.volume.addEventListener("input", async () => {
    elements.volumeValue.textContent = formatPercent(Number(elements.volume.value));
    await withPlayer((player) => (player.masterGain = Number(elements.volume.value)), "Could not set the volume");
});

// --- the settings ----------------------------------------------------------

/** What every value is called on the page, and what it moves, by its key: the unconventionality or a facet. */
// every value's name and what it does, which is shown under the pointer rather than taking a line of its own
const SETTING_NAMES = {
    unconventionality: ["How experimental", "How far the whole song strays from convention. Every facet below is drawn around it, so that a song can be plain in one way and experimental in another; a facet given is set outright."],
    tempo: ["Tempo", "The song's tempo, in beats a minute: 40 at the left, 120 in the middle and 240 at the right. Its sections may change it, as its feel allows, and an ending may slow it."],
    key: ["Key", "The key the song starts in. Its key changes, as its scale allows, move on from it."],
    mode: ["Mode", "The scale the song starts in, on its key: major, minor, a mode or a stranger scale. Its sections may change it, as its scale allows."],
    meter: ["Meter", "The beats of the first section's bars. Its later sections may change the meter, as its feel allows."],
    swing: ["Swing", "How far its notes play off the grid: the second of every pair late, and in a meter of threes, such as 6/8, the second of every three late and the third a little, a jig's lilt; straight at the left, a triplet's swing at the right. A waltz, a bar of three beats with its second early, is drawn apart, and may play at any swing."],
    darkness: ["Darkness", "How dark the song's mood is: bright at the left, dark at the right. The darker, the likelier its genre's darker options, a minor or a Phrygian mode over a major or a Lydian one."],
    intensity: ["Intensity", "How intense the song's mood is: calm at the left, fierce at the right. The fiercer, the likelier its genre's fiercer options: a faster tempo, double time, driven guitars, chugs and the power kit."],
    length: ["Length", "How long the song plays, from half a minute to fifteen. Its form comes as near as it can, more and longer sections for a long song; a minute's song may run a little longer."],
    feel: ["Feel", "How the time moves: odd meters and meter changes, tuplets and polymeters, swing, and tempo changes between sections."],
    form: ["Form", "How the song is put together: its sections and their order, which parts play where, and its solos."],
    scale: ["Scale", "The notes the song draws on: modes beyond major and minor, key changes, and the scales its lines take."],
    progression: ["Progression", "How freely the chords move, from the common progressions to ones that wander."],
    chords: ["Chords", "The chords' colours, from plain triads to extended and altered ones, and how they are voiced."],
    melody: ["Melody", "How the lines move, their leaps, rhythms and ranges, and how freely the soloists play."],
    sound: ["Sound", "The instruments over the song, and how they play: articulation, bends and effects."],
    groove: ["Groove", "The drums' patterns, from the common beats to unusual ones."],
    fills: ["Fills", "The drums' fills between phrases and sections, and their solos."],
};

// a slider's two ends, where they are not the plain and the experimental
const SCALE_ENDS = { tempo: ["Slow", "Fast"], swing: ["Straight", "Triplet"], length: ["Short", "Long"], darkness: ["Bright", "Dark"], intensity: ["Calm", "Fierce"] };

const PART_NAMES = { melody: "Melody", chords: "Chords", bass: "Bass", pad: "Pad", counterMelody: "Counter-melody", drum: "Drums", riff: "Riff", rhythm: "Rhythm", solo: "Soloist" };

const DRUM_GROUP_NAMES = {
    kick: "Kick", snare: "Snare", timekeepers: "Timekeepers", toms: "Toms", accents: "Cymbals", percussion: "Percussion", calls: "Calls",
};



/** The values chosen from a list rather than on a slider. */
const CHOICES = ["key", "mode", "meter"];

const KEY_NAMES = ["C", "C♯", "D", "E♭", "E", "F", "F♯", "G", "A♭", "A", "B♭", "B"];

/** The list of genres and its editor's button, which wait for the choices a genre is written by, and the choices. */
let genreSelect = null;
/** The chosen genre's sentence, under the list: a preset's, or one of one's own's description. */
let genreAbout = null;
let genreManage = null;
let genreChoices = null;

/**
 *     How a genre file is read and written, the editor's and the window's alike: whether the server knows a choice and an
 *     option of it, a choice by its name, and a genre as a file writes it, its choices in families, in the server's order.
 */
const genreFiles = {
    knows: knowsChoice,
    choiceOf: (name) => genreChoices.find((x) => x.name === name),
    asFile: (genre) => ({ ...genre, choices: nestedChoices(genre.choices, genreChoices.map((x) => x.name)) }),
};

/** The editor of a genre of one's own (genre-editor.js), its draft played, kept here or let go of. */
const genreEditor = createGenreEditor({
    onPlay: (genre) => genre !== null && useGenre(genre),
    // in place of the genre it was opened from, renamed or not, and of any other of its name, which the editor has
    // asked about; the lists show them by name
    onSave: (genre, replacing) => {
        if (genre === null) return;
        keepGenres([...recallGenres().filter((x) => !(replacing !== null && sameName(x.name, replacing)) && !sameName(x.name, genre.name)), genre]);
        useGenre(genre);
    },
    onDelete: (name) => {
        keepGenres(recallGenres().filter((x) => !sameName(x.name, name)));
        genreEditor.close();
        showGenre();
    },
    isOwn: (name) => recallGenres().some((x) => sameName(x.name, name)),
    // every genre of a list kept, each under its name or the first number free after it; how many, in words
    onKeepAll: keepAllGenres,
    ...genreFiles,
});
document.body.append(genreEditor.element);

/** The window of every genre (genre-manager.js): one's own edited, duplicated or removed, a preset duplicated, one made new. */
const genreManager = createGenreManager({
    presets: () => PRESETS,
    own: () => recallGenres(),
    // the song's genre where it is neither a preset nor one's own
    current: () => hasAGenre(settings.genre) && presetOf(settings.genre) === null && !recallGenres().some((x) => isSameGenre(x, settings.genre)) ? settings.genre : null,
    onKeep: keepSongsGenre,
    // the editor in place of the window, which closing it leaves for the page
    onNew: () => {
        genreManager.close();
        genreEditor.open(noGenre(), genreChoices, false);
    },
    // a copy in the editor, kept only once it is saved; a preset's without its sentence, which says what the preset sets
    // and would no longer once the copy changes it
    onDuplicate: (genre) => {
        const isPreset = PRESETS.includes(genre);
        const copy = { name: freeName(genre.name), ...(genre.description && !isPreset ? { description: genre.description } : {}), choices: structuredClone(genre.choices) };
        genreManager.close();
        genreEditor.open(copy, genreChoices, false);
    },
    onEdit: (genre) => {
        genreManager.close();
        // one's own only where it is, the song's of the same name otherwise
        genreEditor.open(genre, genreChoices, recallGenres().some((x) => isSameGenre(x, genre)));
    },
    onRemove: (name) => {
        keepGenres(recallGenres().filter((x) => !sameName(x.name, name)));
        showGenre();
    },
    onKeepAll: keepAllGenres,
    ...genreFiles,
});
document.body.append(genreManager.element);

// every choice's row, by its key: the key, the mode and the meter, listed as the server lists them
const choiceRows = new Map();

// the tempos a song may be given, in beats a minute, and its lengths, in seconds, by their steps, as the server lists them
let tempos = [];
let lengths = [];
// how many modes and meters the server lists, { mode, meter }, once it has, null where it could not; a promise until then
let optionsListed = null;

/** A length in seconds as minutes and seconds, "2:49", rounded. */
const formatLength = (seconds) => minutesAndSeconds(Math.round(seconds));

/** What a setting's step shows: its tempo in beats a minute, its length in minutes, or its share. */
function settingText(key, step) {
    if (key === "tempo") return tempos.length > 0 ? `${Math.round(tempos[step])} bpm` : "";
    if (key === "length") return lengths.length > 0 ? formatLength(lengths[step]) : "";
    return formatPercent(fromStep(step));
}

// every value's row, by its key, and every drum group's
const settingRows = new Map();
const groupRows = new Map();

// the song's own instrument and pan of every part, whatever the mix plays, as the server said
let own = {};

buildSettings();

/** The Composition and Parts panels: the values that change the song, every part's row of the mixer, and the drums'. */
function buildSettings() {
    // the genre first, then in the order they are named, the key, the mode and the meter chosen from a
    // list and every other on a slider
    elements.genreRow.append(...createGenreRow(), createGenreAbout());
    elements.songSettings.append(...Object.keys(SETTING_NAMES).map((key) => (CHOICES.includes(key) ? createChoiceRow(key) : createSettingRow(key))));
    // the drums last, their groups under them, each with its pieces
    elements.mixer.append(...PARTS.filter((part) => part !== "drum").map(createPartRow), createPartRow("drum"), ...DRUM_GROUPS.map(createDrumGroupRow));

    showSettings();
    keepCurrentSettings();
    optionsListed = listChoices();
}

function settingOf(key) {
    return FACETS.includes(key) ? settings.facets[key] : settings[key];
}

function setSetting(key, setting) {
    if (FACETS.includes(key)) settings.facets[key] = setting;
    else settings[key] = setting;
}

/**
 *     A value that changes the song and is one of a list, the key, the mode or the meter: checked, it is given, and the list sets
 *     it; unchecked, the list shows what the song on the page drew.
 */
function createChoiceRow(key) {
    const [name, description] = SETTING_NAMES[key];
    const given = createGiven(name);

    const label = document.createElement("span");
    label.className = "setting-name";
    label.textContent = name;

    const select = document.createElement("select");
    select.setAttribute("aria-label", name);
    if (key === "key") select.append(...KEY_NAMES.map((x, i) => createOption(String(i), x)));

    given.addEventListener("change", () => {
        // what the song drew where the list has no options yet to show it, as before the server answers with them
        setSetting(key, { isGiven: given.checked, value: select.value === "" ? settingOf(key).value : Number(select.value) });
        showChoice(key);
        settingsChanged(true);
    });
    select.addEventListener("change", () => {
        setSetting(key, { isGiven: true, value: Number(select.value) });
        showChoice(key);
        settingsChanged(true);
    });

    select.setAttribute("aria-description", description);
    // where a slider's row has its ends and its value, nothing, so that the list is as wide as a slider
    const place = document.createElement("span");
    place.className = "setting-slider";
    const [end, otherEnd] = [0, 1].map(() => {
        const element = document.createElement("span");
        element.className = "end";
        element.setAttribute("aria-hidden", "true");
        return element;
    });
    place.append(end, select, otherEnd, emptyValue());
    const row = document.createElement("div");
    row.className = "setting";
    row.title = description;
    row.append(given, label, place);
    choiceRows.set(key, { given, select });
    return row;
}

function showChoice(key) {
    const row = choiceRows.get(key);
    const setting = settingOf(key);
    row.given.checked = setting.isGiven;
    row.select.disabled = !setting.isGiven;
    if (row.select.options.length > setting.value) row.select.value = String(setting.value);
}

// --- the genre ---------------------------------------------------------------


const GENRE_DESCRIPTION = "What the song's draws keep to: its tempo and feel, its harmony, its instruments, its drums and its rhythm. "
    + "A preset, or one you made; none for the songs as they are.";

/**
 *     The genre's row, on the song's panel under the transport: a list of none, the presets and the genres made here, and
 *     the song's own where it is none of them; the button acting on the genre chosen, and the window of every genre.
 */
function createGenreRow() {
    const label = document.createElement("label");
    label.className = "field genre-field";
    const name = document.createElement("span");
    name.textContent = "Genre";

    genreSelect = document.createElement("select");
    genreSelect.setAttribute("aria-label", "Genre");
    genreSelect.setAttribute("aria-description", GENRE_DESCRIPTION);
    genreSelect.title = GENRE_DESCRIPTION;
    genreSelect.disabled = true;
    genreSelect.addEventListener("change", () => chooseGenre(genreSelect.value));
    label.append(name, genreSelect);


    genreManage = document.createElement("button");
    genreManage.type = "button";
    genreManage.className = "genre-manage";
    genreManage.textContent = "Manage";
    genreManage.title = "Every genre: make one, duplicate any, edit or remove yours, import and export them";
    genreManage.disabled = true;
    genreManage.addEventListener("click", () => genreManager.open());
    return [label, genreManage];
}

/** The chosen genre's sentence, a line of its row's own under it: a preset's, or one of one's own's description. */
function createGenreAbout() {
    genreAbout = document.createElement("p");
    genreAbout.className = "genre-about";
    genreAbout.hidden = true;
    return genreAbout;
}

/** Every genre of a list kept among one's own, each under its name or the first number free after it; how many, in words. */
function keepAllGenres(genres) {
    for (const genre of genres) keepGenres([...recallGenres(), { ...genre, name: nameFree(genre.name.trim() || "Untitled") }]);
    showGenre();
    return genres.length === 1 ? "One genre" : `${genres.length} genres`;
}

/** The song's genre, a link's or a draft played, kept among one's own under its name or the first number free, the song as it is. */
function keepSongsGenre(genre) {
    const kept = { name: nameFree(genre.name.trim() || "Untitled"), choices: structuredClone(genre.choices) };
    keepGenres([...recallGenres(), kept]);
    settings.genre = asGenre(kept);
    keepCurrentSettings();
    showGenre();
}

/** A name as it is where no genre of one's own nor a preset has it, else with the first number free after it. */
function nameFree(name) {
    return [...recallGenres(), ...PRESETS].some((x) => sameName(x.name, name)) ? freeName(name) : name;
}

/** A name and the first number after it that no genre of one's own nor a preset has, whatever its case: "Rock 1", "Rock 2". */
function freeName(name) {
    const taken = new Set([...recallGenres(), ...PRESETS].map((x) => x.name.trim().toLowerCase()));
    let number = 1;
    while (taken.has(`${name} ${number}`.toLowerCase())) number++;
    return `${name} ${number}`;
}

/** Nothing where a slider's row shows its value, as wide, so that a list is as wide as a slider. */
function emptyValue() {
    const value = document.createElement("output");
    value.className = "percent";
    value.setAttribute("aria-hidden", "true");
    return value;
}

/** Asks for the song again in a genre the editor made. */
function useGenre(genre) {
    isAnyGenre = false;
    keepAnyGenre(false);
    settings.genre = asGenre(genre);
    track("genre_chosen", { detail: "own" });
    showGenre();
    settingsChanged(true);
}

/** A preset drawn for the next song, of Any genre, other than the song's where there is another. */
function drawAnyGenre() {
    const others = PRESETS.filter((x) => !isSameGenre(asGenre(x), settings.genre));
    return asGenre(others[Math.floor(Math.random() * others.length)]);
}

/** Every genre the list offers, by its value in it: the presets, then the genres made here, each by name; one's own by its place as kept. */
function listedGenres() {
    const byItsName = (first, second) => byName(first.genre, second.genre);
    return [
        ...PRESETS.map((preset) => ({ value: `preset:${preset.id}`, genre: asGenre(preset), group: "Presets", description: preset.description })).sort(byItsName),
        // one's own by its name, which no two share, so that another tab's list changing between leaves it its own
        ...recallGenres().map((genre) => ({ value: `own:${genre.name}`, genre: asGenre(genre), group: "Yours", description: genre.description ?? "" })).sort(byItsName),
    ];
}

/** The list as the settings have it: the genre chosen, or the song's own, as a link brought it, under its name. */
function showGenre() {
    if (genreSelect === null) return;

    const listed = listedGenres();
    const chosen = hasAGenre(settings.genre) ? listed.find((x) => isSameGenre(x.genre, settings.genre)) : null;
    const groups = new Map();
    for (const item of listed) {
        if (!groups.has(item.group)) {
            const group = document.createElement("optgroup");
            group.label = item.group;
            groups.set(item.group, group);
        }
        groups.get(item.group).append(createOption(item.value, item.genre.name || "Unnamed"));
    }
    const options = [createOption("none", "None"), createOption("any", "Any genre"), ...groups.values()];
    if (hasAGenre(settings.genre) && chosen === undefined) options.splice(2, 0, createOption("song", settings.genre.name || "This song's genre"));
    genreSelect.replaceChildren(...options);
    genreSelect.value = isAnyGenre ? "any" : !hasAGenre(settings.genre) ? "none" : chosen?.value ?? "song";
    // of Any genre, the preset this song plays
    const about = chosen?.description ?? "";
    genreAbout.textContent = isAnyGenre && hasAGenre(settings.genre) ? `This song: ${settings.genre.name}. ${about}` : about;
    genreAbout.hidden = genreAbout.textContent === "";
    genreManager.refresh();
}

/** Asks for the song again in the genre chosen, or in none. */
function chooseGenre(value) {
    if (value === "song") return;
    // a genre of one's own another tab took away since the list was shown: the list shown again as it is
    const listed = listedGenres().find((x) => x.value === value);
    if (!["any", "none"].includes(value) && listed === undefined) {
        showGenre();
        return;
    }
    isAnyGenre = value === "any";
    keepAnyGenre(isAnyGenre);
    settings.genre = isAnyGenre ? drawAnyGenre() : value === "none" ? noGenre() : asGenre(listed.genre);
    track("genre_chosen", { detail: value.startsWith("preset:") ? value.slice("preset:".length) : value.startsWith("own:") ? "own" : value });
    showGenre();
    settingsChanged(true);
}

/**
 *     The tempos, meters, drum pieces and scales a song may be given, from the server, which only it knows; how many modes
 *     and meters it lists, null where it could not be asked.
 */
async function listChoices() {
    try {
        const response = await fetch(new URL("api/songs/options", location.href));
        if (!response.ok) return null;

        const options = await response.json();
        tempos = options.tempos;
        lengths = options.lengths;
        serve(options.sectionValues, options.instruments, options.lanes);
        // a piece of a group the page shows no row for left off its chips, the lists after it filled all the same
        for (const piece of options.drumPieces) {
            groupRows.get(piece.group.toLowerCase())?.chips.append(createDrumPieceChip(piece));
            for (const note of piece.notes) drumGroupOfNote.set(note, piece.group.toLowerCase());
        }
        evenDrumGroupRows();
        showSettings();
        choiceRows.get("meter").select.append(...options.meters.map((x, i) => createOption(String(i), x)));
        choiceRows.get("mode").select.append(...options.modes.map((x, i) => createOption(String(i), x)));
        showSetting("tempo");
        showSetting("length");
        showChoice("meter");
        showChoice("mode");
        return { mode: options.modes.length, meter: options.meters.length };
    } catch {
        // without the lists, the tempo, the meter and the mode are the songs' own
        return null;
    }
}

/**
 *     A part's channels, its own and its others', whether each sits on the other side of the part's pan, the program of
 *     one that keeps its own, and the level it plays at under the faders.
 */
function channelsOf(part) {
    return [...(channels[part] == null ? [] : [{ channel: channels[part], mirrored: false, level: levels[part], sounds: sounds[part], isSecond: false }]), ...(others[part] ?? [])];
}

/** A pan step on the other side of the middle, as far from it. */
function mirrorPan(step) {
    return toStep(1 - fromStep(step));
}

/** A pan step as MIDI's, 64 in the middle, as the steps have theirs. */
function toMidiPan(step) {
    const amount = fromStep(step);
    return Math.round(amount <= 0.5 ? amount * 128 : 64 + (amount - 0.5) * 126);
}

/** Whether a value is overridden, rather than shown as the song drew it: "Override tempo". */
function createGiven(name) {
    const given = document.createElement("input");
    given.type = "checkbox";
    given.setAttribute("aria-label", `Override ${name.toLowerCase()}`);
    given.title = "Tick to set it yourself; untick to let the song choose it";
    return given;
}

/**
 *     A value that changes the song: checked, it is given, and the slider sets it; unchecked, the slider shows what the
 *     song on the page drew. A change asks for the song again once the slider is let go of.
 */
function createSettingRow(key) {
    const [name, description] = SETTING_NAMES[key];
    const [low, high] = SCALE_ENDS[key] ?? ["Plain", "Experimental"];
    const given = createGiven(name);

    const label = document.createElement("span");
    label.className = "setting-name";
    label.textContent = name;

    const range = document.createElement("input");
    range.type = "range";
    range.dataset.setting = key;
    range.min = "0";
    range.max = String(LAST_STEP);
    range.step = "1";
    // its middle, 50% or 120 beats a minute, which a double-click puts it back to
    range.dataset.default = String(MIDDLE_STEP);
    range.setAttribute("aria-label", `${name}, from ${low.toLowerCase()} to ${high.toLowerCase()}`);
    range.setAttribute("aria-description", description);

    const plain = document.createElement("span");
    plain.className = "end";
    plain.setAttribute("aria-hidden", "true");
    plain.textContent = low;
    const experimental = document.createElement("span");
    experimental.className = "end";
    experimental.setAttribute("aria-hidden", "true");
    experimental.textContent = high;

    const output = document.createElement("output");
    output.className = "percent";

    given.addEventListener("change", () => {
        setSetting(key, { isGiven: given.checked, value: Number(range.value) });
        showSetting(key);
        settingsChanged(true);
    });
    range.addEventListener("input", () => {
        setSetting(key, { isGiven: true, value: Number(range.value) });
        showSetting(key);
    });
    range.addEventListener("change", () => settingsChanged(true));

    const row = document.createElement("div");
    row.className = "setting";
    row.title = description;
    const slider = document.createElement("span");
    slider.className = "setting-slider";
    slider.append(plain, range, experimental, output);
    row.append(given, label, slider);
    settingRows.set(key, { given, range, output });
    return row;
}

function showSetting(key) {
    const row = settingRows.get(key);
    const setting = settingOf(key);
    row.given.checked = setting.isGiven;
    row.range.disabled = !setting.isGiven;
    row.range.value = String(setting.value);
    row.output.textContent = settingText(key, setting.value);
}

/**
 *     A part's row: given or as the song drew it, whether it plays, which changes the song, and its instrument and pan,
 *     which are heard at once; its volume, which the song never draws; and how loud it plays as it is heard.
 */
function createPartRow(part) {
    const name = PART_NAMES[part];

    const given = createGiven(name);
    given.addEventListener("change", () => setPartGiven(part, given.checked));

    const plays = document.createElement("input");
    plays.type = "checkbox";
    plays.setAttribute("aria-label", `The ${name.toLowerCase()} plays`);
    plays.addEventListener("change", () => {
        settings.parts[part].plays = plays.checked ? "on" : "off";
        showEveryPartOff();
        settingsChanged(true);
    });

    const instrument = document.createElement("select");
    instrument.setAttribute("aria-label", `Instrument of the ${name.toLowerCase()}`);
    if (part === "drum") instrument.append(...DRUM_KITS.map((kit) => createOption(String(kit.instrument), kit.name)));
    else fillInstruments(instrument);
    instrument.addEventListener("change", () => setPartInstrument(part, { isGiven: true, value: Number(instrument.value) }, true));

    const volume = createFader(`Volume of the ${name.toLowerCase()}`, (step) => setPartVolume(part, step));
    const pan = createFader(`Pan of the ${name.toLowerCase()}, from left to right`, (step) => setPartPan(part, { isGiven: true, value: step }), true);

    // every part a colour of its own, the same in every song, spread round the wheel
    const pulse = createPulse(Math.round((PARTS.indexOf(part) * 360) / PARTS.length));

    const heading = document.createElement("th");
    heading.scope = "row";
    heading.textContent = name;

    const row = document.createElement("tr");
    row.className = "part";
    // the drums sit in the middle, as a kit does, and have no pan
    const [mute, solo] = createListening(part, name);
    row.append(cellOf(given, "given"), heading, cellOf(plays, "on"), cellOf(instrument, "instrument"), cellOf(part === "drum" ? null : pan.field, "pan"), cellOf(volume.field, "volume"),
        cellOf(mute, "listen"), cellOf(solo, "listen"), cellOf(pulse.canvas, "pulse"));
    rows.set(part, { row, given, plays, instrument, volume, pan, mute, solo, pulse });
    return row;
}

/** Whether a part's row is given: its playing, instrument or pan, and the drums' pieces. */
function isPartGiven(part) {
    const mix = settings.parts[part];
    return mix.plays !== "random" || mix.instrument.isGiven || mix.pan.isGiven || (part === "drum" && settings.drumPieces.isGiven);
}

/**
 *     Gives a part's playing, instrument and pan together, as the song drew them, the drums' pieces and their groups'
 *     volumes with them, or lets the song have them again, its volumes at the fullest, as one switch has them all.
 */
function setPartGiven(part, isGiven) {
    const mix = settings.parts[part];
    const drawn = own[part] ?? { instrument: mix.instrument.value, pan: mix.pan.value };
    mix.plays = !isGiven ? "random" : partsInSong[part] === false ? "off" : "on";
    // the song's own volume, the fullest, once it is let go of
    if (!isGiven) setPartVolume(part, LAST_STEP);
    setPartInstrument(part, { isGiven, value: isGiven ? mix.instrument.value : drawn.instrument }, false);
    if (part === "drum") {
        // the pieces the song played, none given before a song has played any
        settings.drumPieces = { isGiven: isGiven && drumPiecesPlayed.length > 0, value: [...drumPiecesPlayed] };
        if (!isGiven) for (const group of DRUM_GROUPS) settings.drumGroups[group].volume = LAST_STEP;
    } else setPartPan(part, { isGiven, value: isGiven ? mix.pan.value : drawn.pan });
    showSettings();
    settingsChanged(true);
}

/** Puts a drum piece in the drums given, or takes it out, which makes the song again. */
function toggleDrumPiece(piece) {
    const pieces = settings.drumPieces.value;
    const next = pieces.includes(piece) ? pieces.filter((x) => x !== piece) : [...pieces, piece];
    settings.drumPieces = { isGiven: true, value: DRUM_PIECES.filter((x) => next.includes(x)) };
    showSettings();
    track("mix_changed", { detail: "drum piece" });
    settingsChanged(true);
}

/**
 *     A drum group's row, under the drums: its pieces, in the song or out, which the drums' switch gives with them, and how
 *     loud it plays, which the server makes; its pulse as its drums are struck.
 */
function createDrumGroupRow(group) {
    const name = DRUM_GROUP_NAMES[group];

    // the group's pieces, which come with the options the server lists, where a part has its instrument and its pan
    const chips = document.createElement("div");
    chips.className = "chips";
    chips.setAttribute("role", "group");
    chips.setAttribute("aria-label", `${name} pieces`);

    const volume = createFader(`Volume of the ${name.toLowerCase()}`, (step) => (settings.drumGroups[group].volume = step), false, () => settingsChanged(true));

    // every group a colour of its own, between the parts' round the wheel
    const pulse = createPulse(Math.round(((DRUM_GROUPS.indexOf(group) + 0.5) * 360) / DRUM_GROUPS.length));

    // its name over the column of whether a part plays, which a group has not, so that the parts' names can be narrower
    const heading = document.createElement("th");
    heading.scope = "row";
    heading.colSpan = 2;
    heading.textContent = name;

    const row = document.createElement("tr");
    row.className = "drum-group";
    const [mute, solo] = createListening(`drums:${group}`, name);
    const chipsCell = cellOf(chips, "pieces");
    chipsCell.colSpan = 2;
    row.append(cellOf(null, "given"), heading, chipsCell, cellOf(volume.field, "volume"), cellOf(mute, "listen"), cellOf(solo, "listen"), cellOf(pulse.canvas, "pulse"));
    groupRows.set(group, { row, volume, chips, mute, solo, pulse });
    return row;
}


/**
 *     A row's mute and solo, as icons pressed in, which only this page hears: a part's by its name, a drum group's as
 *     "drums:" and its own.
 */
function createListening(key, name) {
    return [listenButton("mute", name, false, () => toggleListening(key, "mute")), listenButton("solo", name, false, () => toggleListening(key, "solo"))];
}

/** A part's or a drum group's mute or solo ("mute", "solo") pressed in or out, by its key, here and in the map, and heard. */
function toggleListening(key, kind) {
    const set = kind === "mute" ? muted : soloed;
    if (set.has(key)) set.delete(key);
    else set.add(key);
    showListening();
    applyMuting();
    track("mix_changed", { detail: kind });
}

/** Every mute and solo pressed as it is, the mixer's and a phone's parts list's in the map. */
function showListening() {
    map.showListening();
    for (const [part, row] of rows) {
        row.mute.setAttribute("aria-pressed", String(muted.has(part)));
        row.solo.setAttribute("aria-pressed", String(soloed.has(part)));
    }
    for (const [group, row] of groupRows) {
        row.mute.setAttribute("aria-pressed", String(muted.has(`drums:${group}`)));
        row.solo.setAttribute("aria-pressed", String(soloed.has(`drums:${group}`)));
    }
}

/**
 *     Muted, or left out of a solo: a part where another is soloed and it is not, the drums with every group of theirs but
 *     where one of their groups is soloed, as that solo is the drums'.
 */
function isSilenced(part) {
    const soloedGroups = DRUM_GROUPS.some((group) => soloed.has(`drums:${group}`));
    const isSoloed = soloed.has(part) || (part === "drum" && soloedGroups);
    return muted.has(part) || (soloed.size > 0 && !isSoloed);
}

/** A drum group muted, or left out where another group of the drums is soloed, or with the drums silenced. */
function isGroupSilenced(group) {
    const key = `drums:${group}`;
    const soloedGroups = DRUM_GROUPS.some((other) => soloed.has(`drums:${other}`));
    return isSilenced("drum") || muted.has(key) || (soloedGroups && !soloed.has(key));
}

/** Puts the mutes and solos on the player: a part's channel, a drum group's notes on the drums'. */
function applyMuting(on = null) {
    const apply = (player) => {
        for (const part of PARTS) for (const { channel } of channelsOf(part)) player.setChannelMuted(channel, isSilenced(part));
        // a song's drums may be on another channel than the last's
        player.unmuteNotes();
        if (channels.drum == null) return;
        for (const [note, group] of drumGroupOfNote) if (isGroupSilenced(group)) player.muteNote(channels.drum, note);
    };
    if (on !== null) apply(on);
    else withPlayer(apply, "Could not silence the part");
}

/**
 *     Every drum group's row as high as the highest, whose pieces take the most lines, so that the groups read as a block;
 *     measured again when the page is narrowed or widened, and when the panel opens, as a closed one has no height.
 */
function evenDrumGroupRows() {
    const groups = [...groupRows.values()].map((x) => x.row);
    for (const row of groups) row.style.height = "";
    // a phone's rows are laid out on two lines each rather than as a table's, and are as high as they need
    if (groups.length === 0 || getComputedStyle(groups[0]).display !== "table-row") return;
    const highest = Math.max(...groups.map((row) => row.getBoundingClientRect().height));
    if (highest > 0) for (const row of groups) row.style.height = `${highest}px`;
}

window.addEventListener("resize", evenDrumGroupRows);
document.getElementById("parts-panel").addEventListener("toggle", evenDrumGroupRows);

/** A table cell holding a control, or nothing, of the column its class names, where it has one. */
function cellOf(content, column = "") {
    const cell = document.createElement("td");
    if (column !== "") cell.className = column;
    if (content !== null) cell.append(content);
    return cell;
}

/** A drum piece's switch in its group's row, in the song when pressed. */
function createDrumPieceChip(piece) {
    const chip = document.createElement("button");
    chip.type = "button";
    chip.className = "chip";
    chip.dataset.piece = piece.name;
    // its group's name left out of it, as its row says it: "Acoustic" among the snares
    chip.textContent = piece.label.split(" ").filter((word) => word !== piece.group).join(" ") || piece.label;
    chip.setAttribute("aria-pressed", "false");
    chip.addEventListener("click", () => toggleDrumPiece(piece.name));
    return chip;
}

/** A fader from 0 to 61, saying where it is as a share, or where a pan sits. */
function createFader(label, onInput, isPan = false, onChange = null) {
    const input = document.createElement("input");
    input.type = "range";
    input.min = "0";
    input.max = String(LAST_STEP);
    input.step = "1";
    input.className = "fader";
    input.setAttribute("aria-label", label);
    // a pan in the middle and a volume as loud as it is made, which a double-click puts it back to
    input.dataset.default = String(isPan ? MIDDLE_STEP : LAST_STEP);

    const output = document.createElement("output");
    output.className = "percent";
    const show = () => (output.textContent = isPan ? formatPan(Number(input.value)) : formatPercent(fromStep(Number(input.value))));
    input.addEventListener("input", () => {
        show();
        onInput(Number(input.value));
    });
    if (onChange !== null) input.addEventListener("change", onChange);

    const field = document.createElement("div");
    field.className = "fader-field";
    field.append(input, output);
    return { field, input, show };
}

/** A slider that has a default, and is set rather than showing what the song drew, which is left alone, as it is to a drag. */
function isResettable(target) {
    return target instanceof HTMLInputElement && target.type === "range" && target.dataset.default !== undefined && !target.disabled;
}

/** A slider back to its default, as if it were dragged there, so that its own handlers apply it. */
function resetSlider(slider) {
    slider.value = slider.dataset.default;
    slider.dispatchEvent(new Event("input", { bubbles: true }));
    slider.dispatchEvent(new Event("change", { bubbles: true }));
}

// a slider back to its default on a double-click
document.addEventListener("dblclick", (event) => {
    if (isResettable(event.target)) resetSlider(event.target);
});

// and on a double-tap, which a touch screen never makes a double-click of on a slider, its touches being drags: a second
// press of the same slider soon after the first and near it, the reset made once the press lets go, after the thumb's
// own move to where it touched
const DOUBLE_TAP_MS = 350;
const DOUBLE_TAP_REACH = 24;
let lastTap = null;
document.addEventListener("pointerdown", (event) => {
    if (event.pointerType !== "touch") return;
    const slider = event.target;
    const tap = { slider, time: event.timeStamp, x: event.clientX, y: event.clientY };
    const isDouble = lastTap !== null && lastTap.slider === slider && tap.time - lastTap.time < DOUBLE_TAP_MS
        && Math.hypot(tap.x - lastTap.x, tap.y - lastTap.y) < DOUBLE_TAP_REACH;
    lastTap = isDouble || !isResettable(slider) ? null : tap;
    if (!isDouble || !isResettable(slider)) return;
    // reset where the press lets go, not where it turns into a scroll, either ending the wait for the other
    const ended = new AbortController();
    slider.addEventListener("pointerup", () => {
        ended.abort();
        resetSlider(slider);
    }, { signal: ended.signal });
    slider.addEventListener("pointercancel", () => ended.abort(), { signal: ended.signal });
});

/** Puts the settings, and what the song on the page drew and is made of, on the panels. */
function showSettings() {
    showGenre();
    for (const key of settingRows.keys()) showSetting(key);
    for (const key of choiceRows.keys()) showChoice(key);

    for (const part of PARTS) {
        const row = rows.get(part);
        const mix = settings.parts[part];
        const isGiven = isPartGiven(part);
        row.given.checked = isGiven;
        row.plays.checked = mix.plays === "random" ? partsInSong[part] !== false : mix.plays === "on";
        row.instrument.value = String(mix.instrument.value);
        for (const control of [row.plays, row.instrument, row.volume.input, row.pan.input]) control.disabled = !isGiven;
        row.volume.input.value = String(mix.volume);
        row.volume.show();
        row.pan.input.value = String(mix.pan.value);
        row.pan.show();
        // a part the song does not play is still set here, for the songs after it
        row.row.classList.toggle("absent", channels[part] == null);
    }

    // the drums' groups and pieces are given with the drums, a piece kept while it is the last
    const areDrumsGiven = isPartGiven("drum");
    const pieces = settings.drumPieces.value;
    for (const group of DRUM_GROUPS) {
        const row = groupRows.get(group);
        row.volume.input.value = String(settings.drumGroups[group].volume);
        row.volume.input.disabled = !areDrumsGiven;
        row.volume.show();
        row.row.classList.toggle("absent", !drumGroupsPresent.includes(group));
        for (const chip of row.chips.children) {
            const isIn = pieces.includes(chip.dataset.piece);
            chip.setAttribute("aria-pressed", String(isIn));
            chip.disabled = !areDrumsGiven || (isIn && pieces.length === 1);
        }
    }

    showListening();
    elements.songVolume.value = String(settings.volume);
    showSongVolume();
    elements.allOff.hidden = !isEveryPartOff(settings);
    updateGenerateButtons();
}

/**
 *     After a change of the settings: kept for the next visit and in the address, and then either the song asked for
 *     again, for a change of what it is made of, or its file fetched again with the mix, for one only heard.
 */
function settingsChanged(isRemade) {
    showGiven();
    // kept, and the address, once a slider rests, as a browser takes only so many rewrites of it in a while, and a drag
    // need not write them at every step
    clearTimeout(rememberTimer);
    rememberTimer = setTimeout(rest, REMEMBER_WAIT);
    if (isRemade) scheduleRegeneration();
    else scheduleDownloadRefresh();
}

// how long the settings rest, in milliseconds, before they are kept and the address takes them, and the wait under way
const REMEMBER_WAIT = 250;
let rememberTimer = 0;

/** The settings kept and the address on them, once they rest. */
function rest() {
    rememberTimer = 0;
    keepCurrentSettings();
    // the address on the song on the page, which one on its way rewrites when it comes
    if (arrival === null) rememberSong();
}

// and at once where the page is left before they rest
window.addEventListener("pagehide", () => {
    if (rememberTimer === 0) return;
    clearTimeout(rememberTimer);
    rest();
});

/** A part's instrument set, a change of it told where somebody made one, not where giving the part set it. */
function setPartInstrument(part, instrument, isChange) {
    settings.parts[part].instrument = instrument;
    rows.get(part).instrument.value = String(instrument.value);
    if (isChange) track("mix_changed", { detail: "instrument" });
    settingsChanged(false);

    // the page and the download are right whatever the audio does, so the player is told separately: the drums' kit
    // throughout, any other part's instrument where it plays its own, its switches as they are, its file played again from
    // where it is; a riser keeps its own sound
    if (part === "drum") {
        for (const { channel } of channelsOf(part).filter((x) => x.program == null))
            withPlayer((player) => player.setChannelInstrument(channel, instrument.value, instrument.isGiven), "Could not set the instrument");
    } else if (isChange) replayMix();
}

/**
 *     The song's file as the player plays it under the mix on the page, as the download does (the server's Render): a
 *     part's instrument given in place of its own and its colours, the programs the report says its own sounds on, and of
 *     the instrument its file was asked with, wherever the part plays them, every other program it switches to, drawn or
 *     set, as the file has it, and its own given its colours as they are; its second take's on the second take's programs.
 */
function playedFile() {
    const programs = new Map();
    for (const part of PARTS) {
        const { isGiven, value } = settings.parts[part].instrument;
        const asked = fileInstruments[part];
        if (part === "drum" || !isGiven || value === asked) continue;
        for (const { channel, program, sounds: ownSounds, isSecond } of channelsOf(part)) {
            if (program != null) continue;
            const take = (x) => (isSecond ? secondTakes[x] ?? x : x);
            // its own instrument given plays its colours as they are, as no instrument given does
            const from = [...(value === ownSounds[0] ? [] : ownSounds), ...(asked === null ? [] : [asked])];
            programs.set(channel, { from: new Set(from.map(take)), to: take(value) });
        }
    }
    return programs.size === 0 ? songFile.slice(0) : mapPrograms(songFile, programs).buffer;
}

/** The song on the page played again under the mix's instruments, from where it is, playing if it was; a song on its way takes them when it comes. */
function replayMix() {
    if (songFile === null || arrival !== null) return;
    // one not yet the player's, waiting for the first gesture, goes on waiting as it was
    if (pendingSong === null) pendingSwap = true;
    pendingSong = playedFile();
    deliver();
}

function setPartVolume(part, step) {
    settings.parts[part].volume = step;
    applyVolume(part);
    settingsChanged(false);
}

function setPartPan(part, pan) {
    settings.parts[part].pan = pan;
    rows.get(part).pan.input.value = String(pan.value);
    rows.get(part).pan.show();
    settingsChanged(false);

    for (const { channel, mirrored } of channelsOf(part))
        withPlayer((player) => player.setChannelPan(channel, toMidiPan(mirrored ? mirrorPan(pan.value) : pan.value)), "Could not set the pan");
}

/** A part's volume under the song's, on the player. */
function applyVolume(part) {
    const volume = fromStep(settings.volume) * fromStep(settings.parts[part].volume);
    for (const { channel, level } of channelsOf(part))
        withPlayer((player) => player.setChannelVolume(channel, volume * level), "Could not set the volume");
}

function formatPercent(volume) {
    return `${Math.round(volume * 100)}%`;
}

/** Where a pan sits: in the middle, or how far left or right. */
function formatPan(step) {
    const pan = 2 * fromStep(step) - 1;
    if (pan === 0) return "C";
    return pan < 0 ? `L${Math.round(-pan * 100)}` : `R${Math.round(pan * 100)}`;
}

/** The General MIDI instruments, grouped by family and numbered by counting through them in order. */
function fillInstruments(select) {
    let instrument = 0;

    select.append(...INSTRUMENT_FAMILIES.map((family) => {
        const group = document.createElement("optgroup");
        group.label = family.name;
        group.append(...family.instruments.map((name) => createOption(String(instrument++), name)));
        return group;
    }));
}

function createOption(value, name) {
    const option = document.createElement("option");
    option.value = value;
    option.textContent = name;
    return option;
}

/**
 *     Puts the mix on the page onto the player, after a new sound bank and after every new song, whose file sets its own
 *     channels as written, carrying its instruments, volumes and pans. A bank resets every channel to the first program, so what the song
 *     asked for is as lost as what anybody picked, and the drum channel forgets it is one. Every channel is told what it
 *     plays, how loud and where, but only the drums' kit given is locked, as it plays throughout: a part's instrument
 *     given is in the file the player plays (playedFile), which sets it where the part plays its own and its switches
 *     elsewhere, so a channel is still the song's to set when it starts over.
 */
function applyMix(player) {
    for (const part of PARTS)
        for (const { channel, mirrored, program, level } of channelsOf(part)) {
            const mix = settings.parts[part];
            if (part === "drum") player.setChannelDrums(channel, true);
            player.setChannelInstrument(channel, program ?? mix.instrument.value, program == null && part === "drum" && mix.instrument.isGiven);
            player.setChannelVolume(channel, fromStep(settings.volume) * fromStep(mix.volume) * level);
            player.setChannelPan(channel, toMidiPan(mirrored ? mirrorPan(mix.pan.value) : mix.pan.value));
        }
}

elements.songVolume.addEventListener("input", () => {
    settings.volume = Number(elements.songVolume.value);
    showSongVolume();
    for (const part of PARTS) applyVolume(part);
    settingsChanged(false);
});

function showSongVolume() {
    elements.songVolumeValue.textContent = formatPercent(fromStep(settings.volume));
}

// --- the download ----------------------------------------------------------

/**
 *     A mix is heard at once, but the file offered for download is the one the server wrote, so it is
 *     fetched again with the mix on the page. The seed is the same, so the song is the same song.
 */
function scheduleDownloadRefresh() {
    cancelDownloadRefresh();
    downloadTimer = setTimeout(refreshDownload, 400);
}

function cancelDownloadRefresh() {
    // a file already on its way is for a song, or a choice, that is no longer the one on the page
    downloadRefresh?.abort();
    downloadRefresh = null;

    clearTimeout(downloadTimer);
    downloadTimer = null;
}

async function refreshDownload() {
    downloadTimer = null;
    if (songSeed === null) return;

    // a song on its way, new or remade, would replace the file this fetches with one of an older mix or another song
    if (arrival !== null || regeneration !== null) {
        scheduleDownloadRefresh();
        return;
    }

    const refresh = new AbortController();
    downloadRefresh = refresh;
    try {
        const response = await requestSong(songRequest(songSeed, heardSettings(), { skip: songSkipped, ...heardEdits() }), refresh.signal);
        if (!response.ok) throw new Error(await describeFailure(response, true));

        offerDownload(await response.arrayBuffer());
    } catch (error) {
        // one let go of for a later choice is not a failure: that choice is asking for its own file
        if (!refresh.signal.aborted) setStatus(`The download does not include your mix: ${error.message}`, true);
    } finally {
        if (downloadRefresh === refresh) downloadRefresh = null;
    }
}

// --- sections --------------------------------------------------------------

/** A section's name as the seek bar tells it: its role in words, a solo said, and where it starts. */
function sectionName(section) {
    const role = section.role.replace(/[A-Z]/g, (x) => `-${x.toLowerCase()}`);
    const solo = section.soloists.length > 0 ? `, a ${section.soloists.includes("drum") ? "drum " : ""}solo` : "";
    return `${role[0].toUpperCase()}${role.slice(1)}${solo}, ${minutesAndSeconds(section.start)}`;
}

/** The song's sections marked on the seek bar where each starts but the first, and its length shown before it plays, which playing keeps. */
function showSections(report) {
    songSections = report.sections;
    songSeconds = report.seconds;
    elements.sections.replaceChildren(...songSections.filter((x) => x.start > 0).map((section) => {
        const mark = document.createElement("span");
        mark.style.left = `${(100 * section.start) / songSeconds}%`;
        mark.dataset.name = sectionName(section);
        return mark;
    }));
    elements.total.textContent = minutesAndSeconds(songSeconds);
    showTime();
}

// how far in from the bar's ends its thumb's middle travels, in pixels, as the marks are set in (app.css)
const SEEK_INSET = 8;

// the bar named by the section under the pointer, as a hover shows it
elements.seek.addEventListener("pointermove", (event) => {
    const box = elements.seek.getBoundingClientRect();
    const at = Math.min(Math.max((event.clientX - box.left - SEEK_INSET) / (box.width - 2 * SEEK_INSET), 0), 1) * songSeconds;
    const section = songSections.findLast((x) => x.start <= at + 1e-6);
    elements.seek.title = section ? sectionName(section) : "";
});

// --- the map ---------------------------------------------------------------

// the song on the page asked for again with its view, for the map opened on it, which a newer ask or song lets go of
let viewAsk = null;

// the map's answers, by the request they answer as it is sent, the latest few, so that a song shown again, the map
// opened on it again or the song gone back to on the list, is shown without asking for it again
const VIEWS_KEPT = 8;
const viewAnswers = new Map();

/** Keeps an answer with its view, a copy of its file, as the player may take the one it plays. */
function keepView(request, answer) {
    const key = JSON.stringify(request);
    viewAnswers.delete(key);
    viewAnswers.set(key, { ...answer, song: answer.song.slice(0) });
    while (viewAnswers.size > VIEWS_KEPT) viewAnswers.delete(viewAnswers.keys().next().value);
}

/** The answer kept for a request, a copy of its file, the latest used kept longest; null for none. */
function keptView(request) {
    const key = JSON.stringify(request);
    const answer = viewAnswers.get(key);
    if (answer === undefined) return null;
    viewAnswers.delete(key);
    viewAnswers.set(key, answer);
    return { ...answer, song: answer.song.slice(0) };
}

// Map & edit opens the editing view, a place in the browser's history of its own, the song's address with edit in its
// fragment (withEditHash), which Back leaves
elements.map.addEventListener("click", () => {
    if (map.isOpen) return;
    history.pushState({ ...history.state, editing: true }, "", withEditHash(location.href, true));
    openView();
});

/**
 *     The editing view: the map, the page's whole window, everything else hidden; the song asked for again with its view,
 *     and the address the song's with edit in its fragment, as Forward may come back to a place whose song was another.
 */
function openView() {
    document.body.classList.add("editing");
    map.open();
    track("map_opened");
    rememberSong();
    map.say(elements.status.textContent, elements.status.classList.contains("error"), statusActions.text === elements.status.textContent ? statusActions.actions : []);
    if (songSeed !== null) askForView();
    showMapButton();
    window.scrollTo(0, 0);
}

/** The song page again, the editing view closed, its button focused; the address the song's, as edited in the view. */
function closeView() {
    viewAsk?.abort();
    viewAsk = null;
    // the song page has the edited song, heard unedited no more
    if (returnToEdited()) remakeHeard("Edited");
    map.close();
    rememberSong();
    document.body.classList.remove("editing");
    showMapButton();
    elements.map.focus();
}

/** ← Song: back past the editing view's place in the history, where the page made it, else that address without edit in its fragment. */
function leaveView() {
    if (history.state?.editing === true) {
        history.back();
        return;
    }
    history.replaceState({ ...history.state, editing: false }, "", withEditHash(location.href, false));
    closeView();
}

// Back and Forward in and out of the editing view, by its edit (isEditHash)
/**
 *     Another edited link given in this tab, which changes the address's fragment alone and so loads nothing by itself,
 *     opened as a link is; whether it was. Its place in the history is one the page did not make, with no state; Back and
 *     Forward to one the page made, whose edits may be older, leave the song as it is, the address written again with it.
 */
function openGivenLink() {
    if (history.state !== null || songSeed === null || (fragmentOf(location).get("edits") ?? null) === songEditsText()) return false;
    location.reload();
    return true;
}

window.addEventListener("hashchange", openGivenLink);

window.addEventListener("popstate", () => {
    if (openGivenLink()) return;
    const isEditing = isEditHash(location);
    if (isEditing && !map.isOpen && canEdit()) openView();
    else if (!isEditing && map.isOpen) closeView();
});

/** Whether the editing view can open: the server edits and a song is on the page. */
function canEdit() {
    return serverEditor === true && songSeed !== null;
}

/** The map's button: Map & edit, marked where the song has changes of yours. */
function showMapButton() {
    elements.map.textContent = !isEdited() ? "Map & edit" : "Map & edit ✎";
    elements.map.setAttribute("aria-expanded", String(map.isOpen));
}

/** Says a line on the status line, and with buttons where the map says it again. */
function sayWith(text, actions) {
    statusActions = { text, actions };
    setStatus(text);
}

// every line the status says, said again in the map's header while it is open, with its buttons, the status staying the
// one read out
new MutationObserver(() => {
    const text = elements.status.textContent;
    const actions = text !== "" && statusActions.text === text ? statusActions.actions : [];
    if (map.isOpen) map.say(text, elements.status.classList.contains("error"), actions);
    // and under the status line itself, which the map may be closed over
    elements.statusActions.replaceChildren(...actions.map(({ label, action }) => {
        const button = document.createElement("button");
        button.type = "button";
        button.textContent = label;
        button.addEventListener("click", action);
        return button;
    }));
    elements.statusActions.hidden = actions.length === 0;
}).observe(elements.status, { childList: true, characterData: true, subtree: true, attributes: true, attributeFilter: ["class"] });

/**
 *     The song on the page asked for again as the map asks, with its view: the same request it was made with, its seed,
 *     its settings, its genre and the stages it left out, only its view and its notes taken, the player keeping the song
 *     it has. The latest ask wins, and a song arriving meanwhile, which brings its own, lets go of it.
 */
async function askForView() {
    viewAsk?.abort();
    const request = songRequest(songSeed, songSettings, { skip: songSkipped, ...heardEdits() });
    const kept = keptView(request);
    if (kept !== null) {
        showMap(kept);
        return;
    }
    const ask = new AbortController();
    viewAsk = ask;
    try {
        const response = await requestSong(request, ask.signal, true);
        if (ask.signal.aborted) return;
        if (!response.ok) {
            setStatus(`Could not show the map: ${await describeFailure(response, true)}`, true);
            return;
        }
        const answer = await readAnswer(response, songSeed);
        if (ask.signal.aborted || answer.view === null) return;
        keepView(request, answer);
        showMap(answer);
    } catch (error) {
        if (!ask.signal.aborted) setStatus(`Could not show the map: ${error.message}`, true);
    } finally {
        if (viewAsk === ask) viewAsk = null;
    }
}

/** The names the map's corner gives the song's values where the panels' are longer. */
const VALUE_NAMES = { genre: "Genre", unconventionality: "Experimental" };

/** A value's name as the map says it: the genre, Experimental, or the panel's. */
const valueName = (key) => VALUE_NAMES[key] ?? SETTING_NAMES[key][0];

/** A list's options by their places: the twelve keys, or the server's modes or meters as the panel lists them. */
const listed = (key) => (key === "key" ? KEY_NAMES : [...(choiceRows.get(key)?.select.options ?? [])].map((x) => x.textContent));

/** A value in words, as the map says it: a genre (song-values.js) by its name, an option by its label, a step as the panel shows it. */
function valueText(key, value) {
    const percent = (step) => formatPercent(fromStep(step));
    return key === "genre" ? genreOfValue(value).name || "None"
        : CHOICES.includes(key) ? listed(key)[value] ?? ""
        : key === "tempo" || key === "length" ? settingText(key, value)
        : key === "darkness" ? `${percent(value)} dark`
        : key === "intensity" ? `${percent(value)} fierce`
        : percent(value);
}

/**
 *     Your settings for every song (interaction §4, Changes' folded group): each value the Composition panel gives, the
 *     genre where one is chosen, as { key, text }, in the panel's order.
 */
function everySongSettings() {
    const genre = hasAGenre(settings.genre) && !isAnyGenre ? [{ key: "genre", text: `Genre: ${settings.genre.name || "Unnamed"}` }] : [];
    return [
        ...genre,
        ...Object.keys(SETTING_NAMES).filter((key) => settingOf(key).isGiven).map((key) => ({ key, text: `${valueName(key)}: ${valueText(key, settingOf(key).value)}` })),
    ];
}

/** Let the song choose (interaction §2): a setting for every song cleared, the genre none, the song made again as by the panel. */
function letSongChoose(key) {
    if (key === "genre") {
        isAnyGenre = false;
        keepAnyGenre(false);
        settings.genre = noGenre();
        showGenre();
    } else setSetting(key, { isGiven: false, value: settingOf(key).value });
    showSettings();
    settingsChanged(true);
}

/**
 *     The song's values as the map shows them (interaction §1, §4): the song bar's chips, each with the values it reads
 *     out, and the corner's rows, each with what the song plays, what it chose where its own value was given in place of
 *     the draw, whether the setting for every song gave it, its words and its control, a list or a slider of its steps.
 */
function songValuesOf(report) {
    const textOf = (key) => (value) => valueText(key, value);
    const madeWith = (key) => (FACETS.includes(key) ? songSettings.facets[key] : songSettings[key]);
    const reportOf = (key) => (FACETS.includes(key) ? report.facets[key] : report[key]);
    // the song's genre, a preset by its id, as the page's list offers them, with None, and the genre editor for every song
    const genres = [
        { label: "None", value: genreValueOf(noGenre()) },
        ...listedGenres().map((x) => ({ label: x.genre.name || "Unnamed", group: x.group, value: genreValueOf(x.genre) })),
    ];
    const heard = heardEdits().values;
    const rows = SONG_VALUES.map((key) => {
        const name = valueName(key);
        const help = [firstSentence(key === "genre" ? GENRE_DESCRIPTION : SETTING_NAMES[key][1])];
        if (key === "tempo") help.push("With a length set, a tempo change may re-lay the sections.");
        const isFacet = FACETS.includes(key);
        if (key === "genre") {
            const made = genreValueOf(songSettings.genre);
            return {
                key, name, isFacet, help, text: textOf(key), reported: heard.genre ?? made, chose: made, isEvery: hasAGenre(songSettings.genre) && !isAnyGenre,
                control: { kind: "select", options: genres, same: (a, b) => isSameGenre(genreOfValue(a), genreOfValue(b)) },
                action: { label: "Edit genres…", run: () => genreManager.open() },
            };
        }
        const isEvery = madeWith(key).isGiven;
        const control = CHOICES.includes(key)
            ? { kind: "select", options: listed(key).map((label, value) => ({ label, value })) }
            : { kind: "range", last: LAST_STEP, ends: SCALE_ENDS[key] ?? ["Plain", "Experimental"] };
        return { key, name, isFacet, help, text: textOf(key), reported: reportOf(key).value, chose: isEvery ? madeWith(key).value : reportOf(key).chose ?? null, isEvery, control };
    });
    const textAt = (key) => rows.find((x) => x.key === key).text(rows.find((x) => x.key === key).reported);
    const chips = [
        { name: "Genre", value: textAt("genre"), keys: ["genre"] },
        { name: "Key", value: `${textAt("key")} ${textAt("mode")}`.trim(), keys: ["key", "mode"] },
        { name: "Tempo", value: textAt("tempo"), keys: ["tempo"] },
        { name: "Meter", value: textAt("meter"), keys: ["meter"] },
        { name: "Mood", value: `${textAt("darkness")}, ${textAt("intensity")}`, keys: ["darkness", "intensity"] },
        {
            name: "Length",
            value: `${minutesAndSeconds(report.seconds)}${songForm === null ? "" : songForm.changes.length === 0 && songForm.intro !== false && songForm.lastRepeat !== false ? " · sections kept" : " · your order"}`,
            title: songForm !== null && songForm.changes.length === 0 ? "The song's length follows its sections" : undefined,
            keys: ["length"],
        },
    ];
    // and each part's plays as the corner's rows have their values: whether the song plays it, what it chose, or your setting
    // for every song gives, where its own value took their place, whether your setting gives it, and why leaving it out of
    // this song could not be asked for, every part then out
    const parts = Object.fromEntries(PARTS.map((part) => {
        const given = songSettings.parts[part].plays;
        const isEvery = given !== "random";
        const leavesNone = isEveryPartOff(overlaid(songSettings, withPart(songValues, part, "off"))) ? "every part would be left out, with nothing to play" : null;
        return [part, { reported: report.parts[part].plays.value, chose: isEvery ? given === "on" : report.parts[part].plays.chose ?? null, isEvery, leavesNone }];
    }));
    // and the song's tempo in beats a minute, which a section's tempo is a ratio to; null without the server's tempos
    return { chips, rows, parts, bpm: tempos.length > 0 ? tempos[report.tempo.value] : null };
}

/**
 *     The map of a song's answer, its view and its notes, with the song's values and its parts' instruments as the page has
 *     them, and your order it was made with; for one made by a change of the order, what else it changed and where to
 *     hear it (map.show).
 */
function showMap({ song, report, view }, edit = null) {
    viewAsk?.abort();
    viewAsk = null;
    const values = songValuesOf(report);
    // a part's instrument as it is heard, its own or the one given it, the riff's twin's its own
    const instruments = Object.fromEntries(Object.keys(report.parts).map((part) => [part, songSettings.parts[part]?.instrument.value ?? report.parts[part].instrument]));
    shownView = view;
    const shown = map.show({ view, notes: readNotes(song), report, harmony: songHarmony, values, instruments, file: song, fileName: fileName(), seed: songSeed, genre: settings.genre, form: heardEdits().form, edit });
    showMapButton();
    return shown;
}

// --- changing the song in the map ---------------------------------------------

/** What the page keeps of a song's changes to undo one: the settings for every song, your order, your takes, and what a link held unused. */
const editState = () => ({
    settings: structuredClone(settings), form: structuredClone(pageForm), takes: structuredClone(pageTakes), sets: structuredClone(pageSets), points: structuredClone(pagePoints),
    values: structuredClone(pageValues),
    unused: structuredClone(songUnused), unusedValues: structuredClone(songUnusedValues), unusedTakes: structuredClone(songUnusedTakes),
    unusedSets: structuredClone(songUnusedSets),
});

/**
 *     A change of the song made in the map, its order or its takes: the state before it kept to undo it, your order and your
 *     takes the page's, and the song made again by them, the message saying what it did once it comes.
 */
function changeEdits({ form, takes, sets, points, values, every }, edit) {
    const kind = editKind({ form, takes, sets, points, values });
    const before = beforeChange();
    returnToEdited();
    const pushed = { state: editState(), label: edit.message.replace(/\.$/, "") };
    editHistory.undo.push(pushed);
    editHistory.redo = [];
    // Use for new songs too: a value of the song's own given for every song, in the panel and kept for the next visit
    if (every !== null) {
        if (every.key === "genre") {
            isAnyGenre = false;
            keepAnyGenre(false);
            settings.genre = genreOfValue(every.value);
            showGenre();
        } else if (every.key === PARTS_VALUE) {
            // a part's plays, given as the Parts panel gives it
            settings.parts[every.part].plays = every.value;
            showEveryPartOff();
        } else setSetting(every.key, { isGiven: true, value: every.value });
        keepCurrentSettings();
        showSettings();
        showGiven();
    }
    pageForm = form;
    pageTakes = takes;
    pageSets = sets;
    pagePoints = points;
    pageValues = values;
    remakeEdited(edit, kind, before, () => {
        editHistory.undo = editHistory.undo.filter((x) => x !== pushed);
    });
}

/**
 *     What a change of the song puts back where its song cannot be made (putBack): its undo and redo, the settings for every
 *     song, what a link held unused, and Hear unedited.
 */
const beforeChange = () => ({ history: { undo: [...editHistory.undo], redo: [...editHistory.redo] }, state: editState(), isAnyGenre, isUnedited });

/**
 *     What kind of change of the song a change in the map is, which the analytics count it by, and nothing of what it
 *     changed: a take, a keep (a take 0, the song's own, kept under another), a set (a set value, a point list, or a song's own value),
 *     or else its order.
 */
function editKind({ takes, sets, points, values }) {
    const kept = (x) => x.filter((take) => take.take === 0).length;
    if (JSON.stringify(takes) !== JSON.stringify(pageTakes)) return kept(takes) > kept(pageTakes) ? "keep" : "take";
    if (JSON.stringify(sets) !== JSON.stringify(pageSets) || JSON.stringify(points) !== JSON.stringify(pagePoints) || JSON.stringify(values) !== JSON.stringify(pageValues)) return "set";
    return "form";
}

/** Undoes the last change of the song, or redoes the last undone, its state the page's again and the song made by it. */
function stepHistory(isUndo) {
    const from = isUndo ? editHistory.undo : editHistory.redo;
    const to = isUndo ? editHistory.redo : editHistory.undo;
    if (from.length === 0) return;
    const before = beforeChange();
    const step = from.pop();
    const wasUnedited = returnToEdited();
    const moved = { state: editState(), label: step.label };
    to.push(moved);
    const isSettings = JSON.stringify(step.state.settings) !== JSON.stringify(settings);
    settings = structuredClone(step.state.settings);
    if (isSettings) {
        keepCurrentSettings();
        showSettings();
    }
    pageForm = step.state.form;
    pageTakes = step.state.takes ?? [];
    pageSets = step.state.sets ?? [];
    pagePoints = step.state.points ?? [];
    pageValues = step.state.values ?? {};
    const message = `${isUndo ? "Undone" : "Redone"}: ${step.label.charAt(0).toLowerCase() + step.label.slice(1)}.`;
    // what a link held unused is no part of the song made, so a step of it alone remakes nothing
    const isUnused = JSON.stringify(step.state.unused ?? null) !== JSON.stringify(songUnused) || JSON.stringify(step.state.unusedValues ?? {}) !== JSON.stringify(songUnusedValues)
        || JSON.stringify(step.state.unusedTakes ?? []) !== JSON.stringify(songUnusedTakes) || JSON.stringify(step.state.unusedSets ?? []) !== JSON.stringify(songUnusedSets);
    songUnused = step.state.unused ?? null;
    songUnusedValues = step.state.unusedValues ?? {};
    songUnusedTakes = step.state.unusedTakes ?? [];
    songUnusedSets = step.state.unusedSets ?? [];
    if (isUnused && JSON.stringify(pageForm) === JSON.stringify(songForm) && JSON.stringify(pageTakes) === JSON.stringify(songTakes)
        && JSON.stringify(pageSets) === JSON.stringify(songSets) && JSON.stringify(pagePoints) === JSON.stringify(songPoints) && JSON.stringify(pageValues) === JSON.stringify(songValues)
        && !isSettings && !wasUnedited) {
        showUnusedChange(message);
        return;
    }
    // one whose song cannot be made is not undone or redone, the step back where it was
    remakeEdited({ message, target: null, join: null, notMade: isUndo ? "Not undone" : "Not redone" }, null, before, () => {
        const [undo, redo] = [editHistory.undo.filter((x) => x !== moved), editHistory.redo.filter((x) => x !== moved)];
        editHistory = isUndo ? { undo: [...undo, step], redo } : { undo, redo: [...redo, step] };
    });
}

/**
 *     A line of what a link held that could not be used taken out, by its ✕ under From the link, not used: one change of
 *     the song, undone as any, which remakes nothing, as the song never played it.
 */
function removeUnused(line) {
    if (line.set !== undefined) {
        if (line.set >= songUnusedSets.length) return;
        editHistory.undo.push({ state: editState(), label: `Removed: ${line.text}` });
        editHistory.redo = [];
        songUnusedSets = songUnusedSets.filter((_, i) => i !== line.set);
        showUnusedChange(`Removed: ${line.text}.`);
        return;
    }
    if (line.take !== undefined) {
        if (line.take >= songUnusedTakes.length) return;
        editHistory.undo.push({ state: editState(), label: `Removed: ${line.text}` });
        editHistory.redo = [];
        songUnusedTakes = songUnusedTakes.filter((_, i) => i !== line.take);
        showUnusedChange(`Removed: ${line.text}.`);
        return;
    }
    if (line.value !== undefined) {
        if (!(line.value in songUnusedValues)) return;
        editHistory.undo.push({ state: editState(), label: `Removed: ${line.text}` });
        editHistory.redo = [];
        songUnusedValues = Object.fromEntries(Object.entries(songUnusedValues).filter(([key]) => key !== line.value));
        showUnusedChange(`Removed: ${line.text}.`);
        return;
    }
    if (songUnused === null) return;
    editHistory.undo.push({ state: editState(), label: `Removed: ${line.text}` });
    editHistory.redo = [];
    const next = structuredClone(songUnused);
    if (line.what !== undefined) delete next[line.what];
    else next.changes.splice(line.index, 1);
    songUnused = next.changes.length === 0 && next.intro !== false && next.lastRepeat !== false ? null : next;
    showUnusedChange(`Removed: ${line.text}.`);
}

/** A change of what a link held unused shown: the song's name, its ✎ entry, its ratings and link, the map, and what it did. */
function showUnusedChange(message) {
    showName();
    showRating(isEdited() ? null : recallRating(songVersion, currentSong()));
    showHistory();
    if (isNamed() && !asksQuestion) {
        rememberSong();
        addToHistory(true, false);
    }
    updateTransport();
    showMapButton();
    map.refresh();
    sayWith(message, editHistory.undo.length > 0 ? [{ label: "Undo", action: () => stepHistory(true) }] : []);
}

/**
 *     The song made again with your order as the page has it, as a remake of the settings is, the one before it let go of;
 *     a change of a kind (editKind) told once its song comes, an undo or a redo not. A change whose song cannot be made, the
 *     server too busy after its tries (requestSong) or refusing it, is taken back (putBack): never shown as made, nor in
 *     Changes or the undo, the song as it was, and the line saying it was not made and why. Its own entries of the history
 *     are taken out by <paramref name="takeOut" /> where another has changed the history since.
 */
function remakeEdited(edit, kind, before, takeOut) {
    showHistory();
    map.refresh();
    if (songSeed === null) return;
    cancelRegeneration();
    cancelDownloadRefresh();
    regeneration = new AbortController();
    const signal = regeneration.signal;
    // carried with those before it whose songs never came, to before the first of them
    unmade = {
        kinds: [...(unmade?.kinds ?? []), ...(kind === null ? [] : [kind])],
        before: unmade?.before ?? before,
        takeOuts: [...(unmade?.takeOuts ?? []), takeOut],
        tops: [editHistory.undo.at(-1), editHistory.redo.at(-1)],
    };
    generate(songSeed, { isRemade: true, signal, edit }).then((made) => {
        if (!signal.aborted) settleUnmade(made);
    }).finally(() => {
        if (regeneration?.signal === signal) regeneration = null;
    });
}

/**
 *     The changes whose song could not be made taken back: the page's changes as they were before the first of them
 *     (beforeChange), their undo and redo, the settings for every song, what a link held unused, and Hear unedited; where
 *     something has changed the history since without letting go of their song, such as a line of what a link held taken
 *     out, their own entries alone taken out of it, by what each is, and the rest of it kept. The song's own order, takes,
 *     sets and values the page's again.
 */
function putBack({ before: { history, state, isAnyGenre: wasAnyGenre, isUnedited: wasUnedited }, takeOuts, tops }) {
    const isHistorySame = editHistory.undo.at(-1) === tops[0] && editHistory.redo.at(-1) === tops[1];
    if (isHistorySame) {
        editHistory = history;
        songUnused = state.unused;
        songUnusedValues = state.unusedValues;
        songUnusedTakes = state.unusedTakes;
        songUnusedSets = state.unusedSets;
    } else for (const takeOut of [...takeOuts].reverse()) takeOut();
    setUnedited(wasUnedited);
    if (JSON.stringify(state.settings) !== JSON.stringify(settings) || wasAnyGenre !== isAnyGenre) {
        settings = structuredClone(state.settings);
        isAnyGenre = wasAnyGenre;
        keepAnyGenre(isAnyGenre);
        keepCurrentSettings();
        showGenre();
        showSettings();
        showGiven();
        showEveryPartOff();
    }
    map.notRemaking();
    pageForm = songForm;
    pageTakes = songTakes;
    pageSets = songSets;
    pagePoints = songPoints;
    pageValues = songValues;
    showName();
    showMapButton();
    showHistory();
    map.refresh();
}

/**
 *     The changes of the song on the page whose song has not come, carried by the remake to come where one is let go of for
 *     another, whose song has them too: their kinds (editKind), each told once it comes, and, to take them back where it
 *     cannot be made (putBack), the page before the first of them (beforeChange), each one's way to take its own entries
 *     out of the history, and the history's ends as the last left them; null for none.
 */
let unmade = null;

/** A remake of the song on the page ended, not let go of: the changes it carried told where its song came, taken back where it did not, and forgotten. */
function settleUnmade(made) {
    const changes = unmade;
    unmade = null;
    if (changes === null) return;
    if (made) for (const kind of changes.kinds) track("edit", { detail: kind });
    else putBack(changes);
}

/**
 *     Hear unedited pressed in or out (interaction §2), the map's button with it; a listen going on told up to here as the
 *     song it was heard as, edited or not (aboutSong), and the next from here.
 */
function setUnedited(value) {
    if (value === isUnedited) return;
    const heard = aboutSong();
    isUnedited = value;
    map.setUnedited(value);
    if (startedListening !== null && heard.edited !== aboutSong().edited) {
        reportListening(heard);
        startedListening = performance.now();
    }
}

/**
 *     Hear unedited (interaction §2): the song on the page made again as RMG made it, with its settings alone, going on from
 *     the same place, your changes kept; pressed again, made with them again. A song with no changes says so.
 */
function toggleUnedited() {
    if (songSeed === null) return;
    if (!isUnedited && songForm === null && songTakes.length === 0 && songSets.length === 0 && songPoints.length === 0 && countValues(songValues) === 0) {
        setStatus("No changes: this is the song as RMG made it");
        return;
    }
    setUnedited(!isUnedited);
    remakeHeard(isUnedited ? "Unedited — your changes are kept. U or Hear unedited to go back." : "Edited");
}

/** Back to the edited song from Hear unedited, as a change or ← Song does first, the remake to come asking with the edits; whether it was unedited. */
function returnToEdited() {
    if (!isUnedited) return false;
    setUnedited(false);
    return true;
}

/** The song on the page made again as Hear unedited has it, going on from the same place, the line saying which it is once it comes; pressed back where it cannot be made. */
function remakeHeard(said) {
    cancelRegeneration();
    cancelDownloadRefresh();
    regeneration = new AbortController();
    const signal = regeneration.signal;
    const wanted = isUnedited;
    generate(songSeed, { isRemade: true, signal, goesOn: true, said }).then((made) => {
        if (signal.aborted) return;
        if (!made && isUnedited === wanted) setUnedited(!wanted);
        settleUnmade(made);
    }).finally(() => {
        if (regeneration?.signal === signal) regeneration = null;
    });
}

/** Undo and Redo, offered while there is a change to take back or to take again. */
function showHistory() {
    map.setHistory({ canUndo: editHistory.undo.length > 0, canRedo: editHistory.redo.length > 0 });
}

/** What a change did, said once the song made by it comes: what else plays otherwise, with Undo and Hear it. */
function sayEdit(edit, shown) {
    const others = shown?.others ?? [];
    const named = others.length === 0 ? "" : others.length <= 3 ? ` ${others.length} other ${others.length === 1 ? "place" : "places"} changed: ${others.join(", ")}.` : ` ${others.length} other places changed.`;
    const actions = [];
    // a take whose places play as they did, which says so and offers another
    const isSame = shown?.same === true && edit.again !== undefined;
    if (editHistory.undo.length > 0) actions.push({ label: "Undo", action: () => stepHistory(true) });
    if (isSame) actions.push({ label: "Another take", action: () => edit.again() });
    else if (shown?.hear != null) actions.push({ label: "Hear it", action: () => playFrom(shown.hear) });
    // and a note the change brings, appended, never in the message's place, with its own buttons
    for (const action of edit.noteActions ?? []) actions.push(action);
    const said = isSame ? `${edit.message.replace(/\.$/, "")} plays the same notes.` : edit.message;
    sayWith(`${said}${named}${edit.note === undefined ? "" : ` ${edit.note}`}`, actions);
}

// Ctrl+Z undoes and Ctrl+Shift+Z or Ctrl+Y redoes anywhere on the page while the song has changes to step through, but in
// a field of text or while a window is open over the page; read by where the key is, whatever the keyboard's layout
document.addEventListener("keydown", (event) => {
    if (!(event.ctrlKey || event.metaKey) || event.altKey) return;
    const isUndo = event.code === "KeyZ" && !event.shiftKey;
    const isRedo = (event.code === "KeyZ" && event.shiftKey) || (event.code === "KeyY" && !event.shiftKey && !event.metaKey);
    if (!isUndo && !isRedo) return;
    if (editHistory.undo.length + editHistory.redo.length === 0) return;
    const target = event.target;
    const isText = target instanceof HTMLTextAreaElement || target?.isContentEditable
        || (target instanceof HTMLInputElement && !["range", "checkbox", "radio", "button", "submit", "color", "file"].includes(target.type));
    if (isText || document.querySelector("dialog[open]") !== null) return;
    event.preventDefault();
    stepHistory(isUndo);
});

/** Plays the song from a time in it, as the map's Play from here and Hear it ask: the cursor put there, the player moved there, and playing. */
async function playFrom(seconds) {
    if (!hasSoundFont || !hasSong) return;
    setCursor(seconds);
    await playAt(seconds);
}

/** Plays the song from a time in it, the cursor left where it is, as the loop's own restart does. */
async function playAt(seconds) {
    map.follow();
    cancelPendingPlay();
    await deliver();
    await withPlayer(async (player) => {
        settlesAt = performance.now() + SETTLE_MS;
        if (player.duration > 0) player.currentTime = seconds;
        else pendingPlace = seconds;
        render(player, seconds);
        if (player.paused) await startPlaying(player);
        else showMedia(player, seconds);
    }, "Playback failed");
}

// --- ticking ---------------------------------------------------------------

/**
 *     The sequencer applies a new position in the worklet, so reading it straight back after a
 *     stop or a seek still gives the old one: callers that just moved it pass the position instead.
 */
function render(player, given = null) {
    const duration = player.duration;
    if (duration > 0) playedSeconds = duration;
    elements.total.textContent = minutesAndSeconds(duration > 0 ? duration : songSeconds);
    showTime();
    let time = given ?? player.currentTime;

    // the map's loop: the song gone on past the end of the section looped, from before it, back to its start
    const loop = map.loop;
    const isSettled = performance.now() >= settlesAt;
    if (given === null && isSettled && loop !== null && !player.paused && loopedFrom !== null && loopedFrom < loop.end && time >= loop.end) {
        player.currentTime = loop.start;
        settlesAt = performance.now() + SETTLE_MS;
        given = time = loop.start;
    }
    if (given !== null || isSettled) loopedFrom = time;

    // the bar and the time under it are the seek's own while it lasts, and a moment after, while the player gets there,
    // but a position given, which is the player's now
    if (!isSeeking && (given !== null || performance.now() >= settlesAt)) {
        if (duration > 0) elements.seek.value = String(time / duration);
        shownAt = time;
        showElapsed(minutesAndSeconds(time));
        showHarmony(time);
        map.tick(time);
    }

    // every part's level, the loudest of its channels, rising at once and falling back steadily, as a meter's does
    const now = performance.now();
    const elapsed = (now - lastRendered) / 1000;
    lastRendered = now;
    for (const [part, row] of rows) {
        const level = player.paused ? 0 : Math.max(0, ...channelsOf(part).map(({ channel }) => player.getLevel(channel)));
        const reading = level > 0 ? Math.min(1, Math.max(0, (20 * Math.log10(level) - METER_FLOOR) / (METER_TOP - METER_FLOOR))) : 0;
        row.shown = player.paused ? 0 : Math.max(reading, (row.shown ?? 0) - (METER_FALL * elapsed) / (METER_TOP - METER_FLOOR));
        row.pulse.update(row.shown, !player.paused, now / 1000);
    }
    // and every drum group's, by its hits, falling back as the parts' do
    for (const [group, row] of groupRows) {
        const hit = player.paused ? 0 : drumHits.get(group) ?? 0;
        row.shown = player.paused ? 0 : Math.max(hit, (row.shown ?? 0) - (METER_FALL * elapsed) / (METER_TOP - METER_FLOOR));
        row.pulse.update(row.shown, !player.paused, now / 1000);
    }
    drumHits.clear();
}

// the quietest and the loudest a part's meter shows, in decibels under full scale, a channel's own output before reverb
// playing at about -40, and how fast it falls back, in decibels a second
const METER_FLOOR = -60;
const METER_TOP = -18;
const METER_FALL = 24;
let lastRendered = performance.now();

// where the song was last seen, by the ticks or put by a seek, which tells the loop it went past the end of its section
let loopedFrom = null;

function startTicking(player) {
    if (frame !== null) return;

    const tick = () => {
        if (player.paused) {
            frame = null;
            setPlayIcon(false);
            render(player);
            return;
        }

        render(player);
        frame = requestAnimationFrame(tick);
    };

    frame = requestAnimationFrame(tick);
}

function stopTicking() {
    if (frame === null) return;

    cancelAnimationFrame(frame);
    frame = null;
}

// closing the tab is the commonest way listening ends, and the last event is the one worth having
window.addEventListener("pagehide", () => reportListening());

/**
 *     The song rated, liked or not, which is what tells one version of the songs from another better than how long
 *     they were listened to. Pressing the pressed one takes the rating back. Sent as the change from the rating this
 *     browser had, whether the page counts or not, since pressing it is saying so on purpose.
 */
function rate(rating) {
    const song = currentSong();
    // but a song its seed, settings and genre do not name, or an edited one, as ratings are for the songs RMG makes
    if (song === null || songVersion === null || !isNamed() || isEdited()) return;

    const current = recallRating(songVersion, song);
    const next = current === rating ? null : rating;
    keepRating(songVersion, song, next);
    showRating(next);
    showRatingsInList();
    // the change, rather than the rating, since the server has no one to tell today's rating from yesterday's by, and
    // with the settings it was heard with, which say what of them names the song
    tell("rated", aboutSong({ detail: `${current ?? "none"}>${next ?? "none"}` }));
    announce(next === null ? "Rating taken back." : next === "up" ? "Liked." : "Disliked.");
}

function showRating(rating) {
    elements.like.setAttribute("aria-pressed", String(rating === "up"));
    elements.dislike.setAttribute("aria-pressed", String(rating === "down"));
}

elements.like.addEventListener("click", () => rate("up"));
elements.dislike.addEventListener("click", () => rate("down"));

// --- wiring ----------------------------------------------------------------

updateTransport();
setPlayIcon(false);
start();

/**
 *     The listening mode where the address asks a question (listening.js): each of its songs in its genre, made with its
 *     device or without, the stages and the genre's choices the one without leaves out, and a verdict on it told; the
 *     index of the questions where it asks none, or one not asked. Whether the address asks for the listening mode,
 *     whose questions then come as they are fetched.
 */
function startListening() {
    const asked = new URL(location.href).searchParams.get("listen");
    if (asked === null) return false;
    loadQuestions().then((questions) => askQuestion(questions, asked)).catch(() => setStatus("Could not load the listening questions", true));
    return true;
}

/** The question asked of the questions, or their index where it is none of them. */
function askQuestion(questions, asked) {
    const question = listeningQuestion(questions, asked);
    if (question === null) {
        showListeningIndex(questions);
        return;
    }

    asksQuestion = true;
    const strip = createListeningStrip(question, {
        play: (seed, isWithout, from) => {
            const preset = question.genre === null ? null : presetById(question.genre);
            const genre = preset === null ? noGenre() : asGenre(preset);
            skipped = isWithout ? question.without.skip : [];
            const choices = patchedChoices(genre.choices, (isWithout ? question.without : question.with).genre);
            // the song as the question picked it, of the settings as by default but its genre and those its side gives, the
            // volume as heard; read as the song is asked for, before generate waits on anything, and its own, as the two sides of a
            // question start at the same place
            const place = { from };
            startAt = place;
            const given = givenSettings(isWithout ? question.without : question.with);
            const arrived = generate(seed, { isRolled: false, asked: { ...defaultSettings(), ...given, volume: settings.volume, genre: { name: genre.name, choices } } });
            skipped = [];
            // and played at once, from where to listen, the button pressed the gesture the player waits for; a song that
            // never arrives leaves no place to start the next one from
            arrived.then((isThere) => {
                if (isThere) playOrPause(true);
                else if (startAt === place) startAt = null;
            });
        },
        // the version of the song heard, or, of one not heard yet, the server's, which makes it
        verdict: (seed, choice) => tell("verdict", { seed, version: songSeed === seed && songVersion !== null ? songVersion : serverVersion, detail: `${question.id}:${choice}` }),
    });
    document.querySelector("main").prepend(strip);
    sayWhereVerdictsGo(strip);
}

/** Says on the strip where the server keeps no verdicts, as only the test instance's listens. */
async function sayWhereVerdictsGo(strip) {
    let keeps = false;
    try {
        keeps = (await fetch(new URL("api/listening/verdicts", location.href))).ok;
    } catch {
        // a server out of reach keeps none either
    }
    if (keeps) return;
    const note = document.createElement("p");
    note.textContent = "This server keeps no verdicts: answer on the test instance.";
    strip.append(note);
}

/** The index of the questions, with their verdicts as the server that listens counts them, none where it does not. */
async function showListeningIndex(questions) {
    let verdicts = null;
    try {
        const response = await fetch(new URL("api/listening/verdicts", location.href));
        if (response.ok) verdicts = await response.json();
    } catch {
        // the index as a server that does not listen shows it
    }
    document.querySelector("main").prepend(createListeningIndex(questions, verdicts, (id) => presetById(id)?.name ?? id));
}

/**
 *     The page is worth something the moment it opens: a song and a soundfont are both fetched straight
 *     away and at the same time, since neither waits on the other. Playing them is all that needs a
 *     gesture, and pressing play is one.
 */
async function start() {
    // the choices a genre may name, which its editor needs, and a kept genre's first song waits for, so that one naming a
    // choice since taken out is asked for without it
    const choicesListed = listGenreChoices();
    // the listening mode asks for its own songs, none rolled as the page opens
    const isListening = startListening();

    const linked = linkedSong();
    // the editing view's address, edit in its fragment, before the song's own takes its place
    const isEditLink = isEditHash(location);
    track("page_open", { detail: linked.edits !== null ? "edited link" : linked.wasAsked ? "link" : "fresh" });
    const versionShown = showVersion();

    // a linked song is asked for with the settings it was heard with, which become the page's; a song rolled here
    // with the settings this browser kept
    if (linked.settings !== null) {
        settings = givenOnly(await withGenre(linked.settings, linked.genreKey));
        keepCurrentSettings();
        showSettings();
    }

    if (sendsAGenre(settings.genre)) await choicesListed;

    // said afterwards, since the generating itself has the status line until it is done with it, and
    // only once a song has arrived: a failure has the status line to itself
    // a fresh visit of Any genre in a preset drawn for its first song, as every new song of it is
    const asked = linked.seed === null && isAnyGenre ? { ...settings, genre: drawAnyGenre() } : settings;
    // an edited link's song made with its edits where the server edits, which its version says
    if (linked.edits !== null) await versionShown;
    const isEditedLink = linked.edits !== null && serverEditor === true;
    const edited = isEditedLink
        ? {
            form: linked.edits.form, unused: linked.edits.unused, unusedValues: linked.edits.unusedValues, unusedTakes: linked.edits.unusedTakes, unusedSets: linked.edits.unusedSets, takes: linked.edits.takes,
            sets: linked.edits.sets, points: linked.edits.points, values: linked.edits.values,
            genreKey: linked.genreKey, entryId: null, fromLink: true,
        }
        : null;
    const generating = isListening ? Promise.resolve(false) : generate(linked.seed, { isRolled: linked.seed === null || linked.wasRolled, asked, edited });
    const complaint = linked.wasAsked && linked.seed === null
        ? "That link has no valid song, so here is a random one."
        : linked.isSettingsBad
            ? "That link's settings could not be read, so here is its song with the settings you had."
            : linked.settings !== null && linked.genreKey !== null && !hasAGenre(settings.genre)
                ? "That link's genre is not kept here, so here is its song in no genre."
                : linked.isEditsBad
                    ? "That link's changes could not be read, so here is its song as RMG made it."
                    : linked.edits !== null && !isEditedLink
                        ? "This server does not edit songs, so here is the link's song as RMG made it, without its changes."
                        : null;
    if (complaint !== null)
        generating.then((isGenerated) => {
            if (isGenerated) setStatus(complaint, true);
        });
    else if (isEditedLink)
        generating.then((isGenerated) => {
            if (isGenerated) sayEditedLink(linked);
        });
    // a link to the editing view opens its song in it, where the server edits
    if (isEditLink)
        Promise.all([generating, versionShown]).then(([isGenerated]) => {
            if (isGenerated && !map.isOpen && canEdit()) openView();
        });

    // listed whatever is loaded, so the dropdown is ready for anyone who opens the panel, and asked for
    // together, since neither needs the other
    const [offered, kept] = await Promise.all([listLibrary(), recallKept()]);

    if (kept) {
        // the dropdown still points at it when what this browser kept is one the server offers too
        selectInLibrary(kept.name);

        // a Blob out of IndexedDB is backed by the disk, so holding it costs no memory until it is read
        await useSoundFont(kept.name, () => kept.soundFont, "kept", true);
        return;
    }

    if (offered === null) {
        setSoundFontState("None — choose one");
        return;
    }

    selectInLibrary(offered.dataset.name);
    await useSoundFont(offered.dataset.name, (signal) => download(offered.value, offered.dataset.name, signal), "server");
}

/**
 *     What an edited link opened says once its song is here (interaction F7): its changes counted, and those not applied;
 *     made with an earlier RMG, that the song itself may sound different, or its takes where only the edited songs changed;
 *     its order refused, that the song's own plays; with Map & edit, opening on Changes, or on a phone on its parts list.
 */
function sayEditedLink(linked) {
    sayEdited(changedSince(linked.version), linked.edits.form !== null && songForm === null);
}

/** What a ✎ entry played from So far says once its song is here, where it was made with an earlier RMG, as a link's line; nothing where it was not. */
function sayEditedEntry(version) {
    const changed = changedSince(version);
    if (changed !== null) sayEdited(changed, false);
}

/** The edited song on the page said (F7): what may sound different since it was made ("song", "takes", null), its changes, and its order refused. */
function sayEdited(changed, isRefused) {
    const { changes, notApplied } = countChanges(
        { form: songForm, unused: songUnused, unusedValues: songUnusedValues, unusedTakes: songUnusedTakes, unusedSets: songUnusedSets, takes: songTakes, sets: songSets, points: songPoints,
            values: songValues },
        songServerNotApplied);
    const counted = `${changes} ${changes === 1 ? "change" : "changes"}${notApplied > 0 ? `, ${notApplied} not applied` : ""}`;
    const what = { song: "the song itself", takes: "its takes" }[changed];
    const text = changed !== null
        ? `An edited song, made with an earlier RMG: ${what} may sound different. ${counted}.${isRefused ? "" : songForm !== null ? " Its order plays as given." : ""}`
        : `An edited song: ${counted}.`;
    sayWith(`${text}${isRefused ? " Its order could not be used: the song's original order plays." : ""}`, [{ label: "Map & edit", action: () => openMapOnChanges() }]);
}

/** Two songs' versions by their parts, as the server compares them (SongsVersion.Compare): below 0 where the first is earlier. */
function compareVersions(first, second) {
    const parts = (text) => text.split(".").map(Number);
    const [a, b] = [parts(first), parts(second)];
    for (let i = 0; i < Math.min(a.length, b.length); i++) if (a[i] !== b[i]) return a[i] < b[i] ? -1 : 1;
    return a.length - b.length;
}

/** The map opened, where it is not, on its Changes tab, as an edited link's Map & edit opens it. */
function openMapOnChanges() {
    if (!map.isOpen) elements.map.click();
    map.openChanges();
}

/** The choices a genre may weigh, from the server, which only it knows; none where it cannot say. */
async function listGenreChoices() {
    try {
        const response = await fetch(new URL("api/genres/choices", location.href));
        if (!response.ok) return null;
        const choices = await response.json();
        genreChoices = choices;
        genreSelect.disabled = genreManage.disabled = false;
        pruneKeptGenres();
        return choices;
    } catch {
        return null;
    }
}

/** Whether the server knows a choice, and an option of it where one is named. */
function knowsChoice(name, option) {
    return genreChoices.some((x) => x.name === name && (option === undefined || x.options.some((y) => y.name === option)));
}

/** A genre without the choices and options the server no longer knows, renamed or taken out since it was kept. */
function pruned(genre) {
    // a choice left with none of the options it named, a pool with none that weighs, or a range without both its ends, left
    // out, its songs playing it as the songs have it, as the server leaves it; one the genre named with none kept as it is
    const isRange = (options) => "from" in options || "to" in options;
    const isPool = (choice) => genreChoices.find((x) => x.name === choice).kind === "pool";
    const weighs = (amount) => endsOf(amount).some((x) => typeof x === "number" && x > 0);
    const kept = (choice, before, after) => Object.keys(before).length === 0
        || Object.keys(after).length > 0 && (!isRange(before) || "from" in after && "to" in after)
        && (!isPool(choice) || Object.values(after).some(weighs));
    const choices = Object.fromEntries(Object.entries(genre.choices).filter(([choice]) => knowsChoice(choice))
        .map(([choice, options]) => [choice, options, Object.fromEntries(Object.entries(options).filter(([option]) => knowsChoice(choice, option)))])
        .filter(([choice, before, after]) => kept(choice, before, after))
        .map(([choice, , after]) => [choice, after]));
    return { ...genre, choices };
}

/**
 *     Drops from the genres this browser kept, its own, the list's copies and the one it asks in, the choices and options
 *     the server no longer knows, which it would refuse every song of, and says so once.
 */
function pruneKeptGenres() {
    const changed = (genre) => JSON.stringify(pruned(genre).choices) !== JSON.stringify(genre.choices);
    const copies = recallGenreCopies();
    const isAnyChanged = recallGenres().some(changed) || Object.values(copies).some(changed) || changed(settings.genre);
    if (!isAnyChanged) return;
    keepGenres(recallGenres().map(pruned));
    keepGenreCopies(Object.fromEntries(Object.entries(copies).map(([key, genre]) => [key, pruned(genre)])));
    settings = { ...settings, genre: pruned(settings.genre) };
    keepCurrentSettings();
    setStatus("A genre kept here named choices this version no longer has; they were left out.");
}

/** Points the dropdown at a soundfont by name, and at nothing when the server offers no such thing. */
function selectInLibrary(name) {
    const option = [...elements.library.options].find((candidate) => candidate.dataset.name === name);

    elements.library.value = option?.value ?? "";
    showLicense(option ?? null);
}

/**
 *     RMG's version in the footer: the songs' number, which goes up when the songs change, and the commit. Best
 *     effort, as nothing else on the page depends on it.
 */
async function showVersion() {
    try {
        const response = await fetch(new URL("api/version", location.href));
        if (!response.ok) return;

        const { version, edited, commit, editor } = await response.json();
        serverVersion = version;
        serverEdited = edited;
        serverEditor = editor === true;
        // the map, where the server makes songs with their view
        elements.map.hidden = editor !== true;
        showRatingsInList();
        elements.version.textContent = commit ? `RMG ${version} (${commit.slice(0, 7)})` : `RMG ${version}`;
        elements.version.hidden = false;
    } catch {
        // a footer without its version is a footer all the same
    }
}
