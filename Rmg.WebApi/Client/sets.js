import { degreesOf as degreesIn, readNumerals as numeralsIn } from "./degrees.js";
import { INSTRUMENT_FAMILIES } from "./instruments.js";
import { isKeyedByOption, optionKey } from "./lanes.js";
import { appearanceField, appearanceOf, appearanceOfEdit, byAppearance, isAppearanceRead, isSameAppearance } from "./takes.js";

/**
 *     Your set values (interaction §1, §4 How it plays): a part's rhythm, feel or figure, or a chords part's arpeggio, set
 *     in a section, the section by its key as the song's view gives it, wherever it plays. A set names a genre choice
 *     (/api/genres/choices) and an option of it: a rhythm setting's value from 0 to 1, 0.5 as the songs have it, or the
 *     option a pool plays, its value none. A set may be of one appearance of its section alone, as a take may (takes.js),
 *     winning there over the set of every appearance. One set at most an address: the section, the choice, for a rhythm
 *     setting the setting, and the appearance. A section is set values of its own too, at its head: its energy, its bars,
 *     how its parts come in, its drums' time, its key and its tempo (sectionValueEntries); and at a part's cell whether the part
 *     plays there or rests (PLAYS), a switch keyed by the part as its option, 1 plays and 0 rests. Nothing here asks for a
 *     song: the page sends the sets (setsRequest) and the map shows them.
 */

export { playsAs } from "./degrees.js";

/**
 *     The entries the server serves (/api/songs/options, its SectionValueOption), every one a section may be set: the values
 *     of a section's own in the order its head lists them, who plays, each part's instrument, each part's rhythm, feel,
 *     figure and arpeggio and the devices, each its kind, its domain, its rows' words and the part whose cell shows them;
 *     which the page builds its rows from and reads a link's sets by; null until it has. The page names none of their
 *     domains or words.
 */
let served = null;

/** The General MIDI instruments as a part's instrument names them, its options, by their programs, as the server serves them; none until it has. */
let programs = [];

/** The lanes the server draws (/api/songs/options, its LaneOption), each its name, words, unit and adjustment, which the map draws a song's playing lanes by; none until served. */
let lanes = [];

/**
 *     The entries the server serves, its instruments by their programs and its lanes, kept as the page builds rows and reads
 *     sets by them (served) and draws a song's playing lanes; lanes not served fail.
 */
export function serve(entries, instruments, servedLanes) {
    if (!Array.isArray(servedLanes)) throw new Error("The server's options serve no lanes.");
    served = entries;
    programs = instruments;
    lanes = servedLanes;
}

/** The lanes the server draws (lanes), every one; none until served. */
export const servedLanes = () => lanes;

/** The entries the server serves (served), every one; null until it has, or where it could not be asked. */
export const servedEntries = () => served;

/** An entry the server serves, by its choice: its kind, options, range, group, part and words; undefined for another choice or until served. */
export const entryOf = (choice) => served?.find((x) => x.name === choice);

/** An entry's row's words at its option (the server's SetWords): a setting's and a switch's the option's own, another's its one. */
export const wordsOf = (entry, option) => entry.words[["setting", "switch"].includes(entry.kind) ? entry.options.indexOf(option) : 0];

/** Whether a part plays or rests in a section, set at its cell: the part its option, its value 1 to play and 0 to rest (the server's SongSets.Plays). */
export const PLAYS = "section.plays";

/** Whether a choice is who plays (PLAYS), a part's switch rather than a value of the section's own or a part's choice. */
export const isPlays = (choice) => choice === PLAYS;

/**
 *     The values of a section's own set at its head (interaction §4, Values at a section), the server's in the order it
 *     serves them: its entries of no group and no part but who plays; none until served.
 */
export const sectionValueEntries = () => (served ?? []).filter((x) => x.group == null && x.part == null && !isPlays(x.name));

/** A section value's entry by its choice (sectionValueEntries); undefined for another choice or until served. */
export const sectionValueOf = (choice) => sectionValueEntries().find((x) => x.name === choice);

/** Whether a choice is a value of a section's own, set at its head, rather than a part's (sectionValueOf). */
export const isSectionValue = (choice) => sectionValueOf(choice) !== undefined;

/** A section's own chords' entry, its degrees' domain, { min, max, maxCount }, as the server serves it; undefined until served. */
export const degreesEntry = () => sectionValueEntries().find((x) => x.kind === "degrees");

/** The degrees an option of a section's own chords gives, in the served domain (degrees.js degreesOf); null where it gives none so, or until served. */
export const degreesOf = (option) => (degreesEntry() === undefined ? null : degreesIn(option, degreesEntry()));

/** Numerals typed as a section's own chords, in the served domain (degrees.js readNumerals). */
export const readNumerals = (text) => numeralsIn(text, degreesEntry());

/** The choice a part's instrument is set by in an appearance, its served entry's, one with its role's own options; null for a part with none or until served. */
export const instrumentChoice = (part) => (served ?? []).find((x) => x.roleOptions != null && x.part === part)?.name ?? null;

/** The part a choice sets the instrument of, null for another choice or until served. */
export const instrumentPartOf = (choice) => (entryOf(choice)?.roleOptions == null ? null : entryOf(choice).part);

/** Whether a choice is a part's instrument in an appearance, a value of its cell's rather than of How it plays. */
export const isInstrument = (choice) => instrumentPartOf(choice) !== null;

/** An instrument's name by its option, as the page names its program (instruments.js); the option itself where the server serves no such instrument. */
export const instrumentLabel = (option) => INSTRUMENT_FAMILIES.flatMap((x) => x.instruments)[programs.indexOf(option)] ?? option;

/** The kinds of a part's line's values, as their entries' names begin (the server's SongSets.LineValues): "stepwiseness.melody", "dynamics.bass". */
export const LINE_VALUES = ["stepwiseness", "dynamics"];

/** Whether a choice is a value of a part's line the server serves, set at its part's cell: its stepwiseness or its dynamics (LINE_VALUES). */
export const isLineValue = (choice) => LINE_VALUES.includes(kindOf(choice)) && entryOf(choice) !== undefined;

/** The values of a part's line the server serves, in its order (isLineValue); none until served. */
export const servedLineValues = (part) => (served ?? []).filter((x) => isLineValue(x.name) && x.part === part);

/** Whether a choice is set at a part's cell as one of its Values: who plays, the part's instrument, whether it solos (group "solos"), its line's values and its effects (group "partEffects"). */
export const isCellValue = (choice) => isPlays(choice) || isInstrument(choice) || isLineValue(choice) || ["solos", "partEffects"].includes(deviceOf(choice)?.group);

/** The grid's row a set is shown on, none for the section's effects and tricks, shown at its head, whichever part they are of: who plays' its part, its option; an instrument's its part; a device's its part's (devicePartOf); another's its choice's (rowOf). */
export const rowOfSet = (set) => (isEffect(set.choice) ? null : isPlays(set.choice) ? set.option : instrumentPartOf(set.choice) ?? (isDevice(set.choice) ? devicePartOf(deviceOf(set.choice), set.option) : rowOf(set.choice)));

/** The part or the drum role a set is of: who plays' its part, its option; an instrument's its part; a device's its part's (devicePartOf); another's its choice's (subjectOf). */
export const subjectOfSet = (set) => (isPlays(set.choice) ? set.option : instrumentPartOf(set.choice) ?? (isDevice(set.choice) ? devicePartOf(deviceOf(set.choice), set.option) : subjectOf(set.choice)));

/** A device the server serves (/api/songs/options, an entry with a group), by its choice: its kind, options, range, group, part and words; undefined for another choice or until served. */
export const deviceOf = (choice) => {
    const entry = entryOf(choice);
    return entry?.group == null ? undefined : entry;
};

/** Whether a choice is a device the server serves (deviceOf). */
export const isDevice = (choice) => deviceOf(choice) !== undefined;

/** Whether a choice is one of the section's own effects and tricks, shown at its head (group "effects"). */
export const isEffect = (choice) => deviceOf(choice)?.group === "effects";

/** Whether a choice is set at a section's head: one of its own values (sectionValueOf) or its effects and tricks. */
export const isHeadValue = (choice) => isSectionValue(choice) || isEffect(choice);

/** The devices of a group the server serves, in its order; none until served. */
export const servedDevices = (group) => (served ?? []).filter((x) => x.group === group);

/** The part a device's row at an option is at: the option itself where its options are parts (the server's OptionsAre), a level's and who solos', else the device's; null for the section's. */
export const devicePartOf = (device, option) => (device.optionsAre === "parts" ? option : device.part);

/** Whether a device is a drum's role, its options the drums' roles (the server's OptionsAre), its row in the Drums cell's tab of the role the drum plays. */
export const isDrumRole = (device) => device.optionsAre === "drumRoles";

/**
 *     The rows of a group's devices the server serves, each { device, option }: a switch's and a setting's one for each
 *     option, a pool's one, its option null; a part's of them where one is given, by the part each row is at (devicePartOf);
 *     in their order, none until served.
 */
export const servedRows = (group, part = null) => servedDevices(group)
    .flatMap((device) => (device.kind === "pool" ? [null] : device.options).map((option) => ({ device, option })))
    .filter(({ device, option }) => part === null || devicePartOf(device, option) === part);

/** The key a device's row is given its value by in the view, a pool's its name, another's its option's after a dot: "push.changes" (lanes.js optionKey). */
export const deviceKey = optionKey;

/**
 *     Whether a choice's sets are keyed by their option too, each option its own: a setting's and a switch's, a rhythm's
 *     settings, who plays' parts and a device's (the server's Settable.ByOption); until the entries are served, any choice, so
 *     that a link's sets of it are each kept until they are read by their entries.
 */
const isByOption = (choice) => !isPointsChoice(choice) && (served === null || (entryOf(choice) !== undefined && isKeyedByOption(entryOf(choice))));

/**
 *     The drums' roles, each a tab of the Drums cell, in the order the server serves them, a drum's role's options (the
 *     server's OptionsAre); none until served. A role's name is its rhythm part's, as the server names its entries, "ground"
 *     in rhythm.ground, so that a role's choices are its subject's (choicesOf).
 */
export const drumRoles = () => (served ?? []).find((x) => x.optionsAre === "drumRoles")?.options ?? [];

/**
 *     The engine's step of a drum role's rhythm, a quarter of the scale, as the server words the first role's settings that
 *     move in steps (their words' step), which All drums moves its roles by and a move is said in; undefined until served.
 */
export const rhythmStep = () => (drumRoles().length === 0 ? undefined : entryOf(choicesOf(drumRoles()[0]).rhythm).words.find((x) => x.step != null)?.step);

/** A choice's kind by its name: "rhythm", "feel", "figure" or "arpeggio". */
export const kindOf = (choice) => choice.slice(0, choice.indexOf("."));

/** The part or the drum role a choice is of, by its name: "bass" for feel.bass, "ground" for rhythm.ground. */
export const subjectOf = (choice) => choice.slice(choice.indexOf(".") + 1);

/** The grid's row a choice's set is shown on: its served entry's part, the drums for a drum role's; null for none or until served. */
export const rowOf = (choice) => entryOf(choice)?.part ?? null;

/** Whether a choice's sets are rhythm settings, one an option, rather than an option a pool plays. */
export const isRhythm = (choice) => kindOf(choice) === "rhythm";

/**
 *     The choices a part or a drum role is set by, each by its kind, those the server serves of it, null for a kind it serves
 *     none of: figure, arpeggio, rhythm and feel; null where it serves none, or until served.
 */
export function choicesOf(subject) {
    const ofKind = (kind) => (entryOf(`${kind}.${subject}`) === undefined ? null : `${kind}.${subject}`);
    const choices = { figure: ofKind("figure"), arpeggio: ofKind("arpeggio"), rhythm: ofKind("rhythm"), feel: ofKind("feel") };
    return Object.values(choices).every((x) => x === null) ? null : choices;
}

/**
 *     Whether a set is at an address: its section, its choice, its option where the choice is keyed by it, a rhythm's setting
 *     or who plays' part, and its appearance; a point list in a bracket (BRACKETS) by its bracket and its choice alone.
 */
const isAt = (set, section, choice, option, at, bracket = null) =>
    (set.bracket ?? null) === bracket && (bracket !== null || set.section === section) && set.choice === choice && (!isByOption(choice) || set.option === option)
    && isSameAppearance(appearanceOfEdit(set), at);

/** Whether two sets are at one address (isAt). */
const isSameAddress = (set, other) => isAt(set, other.section, other.choice, other.option, appearanceOfEdit(other), other.bracket ?? null);

/** The set at an address, one appearance's by it; undefined for none. */
export const setAt = (sets, section, choice, option = null, at = null) => sets.find((x) => isAt(x, section, choice, option, at));

/** The intro and the ending, a point list's places in place of an appearance (daw §5, the server's Bracket): a point list in one has its bracket and no section. */
export const BRACKETS = ["intro", "ending"];

/** A lane's point list in a bracket, by its choice; undefined for none. */
export const bracketListAt = (points, bracket, choice) => points.find((x) => isAt(x, undefined, choice, null, null, bracket));

/** A point list in a bracket as the page keeps it: its bracket, its choice and its points. */
export const bracketListOf = (bracket, choice, option) => ({ bracket, choice, option, value: null });

/** The set that plays at an address: one appearance's own, else every appearance's; undefined for none. */
export const setPlaying = (sets, section, choice, option = null, at = null) => (at === null ? undefined : setAt(sets, section, choice, option, at)) ?? setAt(sets, section, choice, option);

/** The sets in one order, by their section, their choice, their option and their appearance, every appearance's first, so that one set of them asks one way. */
export function canonical(sets) {
    return [...sets].sort((a, b) => (a.bracket ?? "").localeCompare(b.bracket ?? "") || (a.section ?? 0) - (b.section ?? 0) || a.choice.localeCompare(b.choice)
        || (a.option ?? "").localeCompare(b.option ?? "") || byAppearance(a, b));
}

/** A set as the page keeps it, of one appearance where one is given: its section, choice, option, value and role. */
export const setOf = ({ section, choice, option, value, role }, at) => ({ section, choice, option, value, role, ...appearanceField(at) });

/** The sets with one at its address, in place of any there, kept with its section's role, which names it. */
export const withSet = (sets, set) => canonical([...sets.filter((x) => !isSameAddress(x, set)), set]);

/** The sets without those at the addresses of the ones given. */
export const withoutSets = (sets, gone) => sets.filter((x) => !gone.some((y) => isSameAddress(x, y)));

/**
 *     What the page sends of its sets (the server's SetRequest): each by its section, its choice, its option, its value and the
 *     appearance it is of; its point lists among them, kept apart from them everywhere else (daw §5, The page), one in a bracket
 *     by its bracket in place of a section.
 */
export const setsRequest = (sets, points = []) => canonical([...sets, ...points]).map(({ section, choice, option, value, appearance, bracket }) => ({
    ...(bracket === undefined ? { section } : { bracket }), choice, option, value, ...(appearance === undefined ? {} : { appearance: appearanceOf(appearance) }),
}));

/**
 *     Whether a value set of an entry is in its served domain (entryOf): of every appearance where it is set so only; an
 *     amount's a value from its least to its most, whole where it must be, with no option; degrees' by their option alone, one
 *     to its most count of whole numbers from its least to its most; a pool's, a switch's and a setting's one of its options,
 *     a switch's 1 or 0, a setting's a value from its least to its most, a pool's none.
 */
function isEntryRead(entry, { option, value, appearance }) {
    if (entry.kind === "points") return value === null && typeof option === "string" && pointsOf(option, entry.lane) !== null;
    if (appearance !== undefined && entry.everyAppearanceOnly) return false;
    if (entry.kind === "amount") return option === null && Number.isFinite(value) && value >= entry.min && value <= entry.max && (!entry.whole || Number.isInteger(value));
    if (entry.kind === "degrees") return value === null && degreesIn(option, entry) !== null;
    if (!entry.options.includes(option)) return false;
    if (entry.kind === "switch") return value === 0 || value === 1;
    if (entry.kind === "setting") return typeof value === "number" && value >= entry.min && value <= entry.max;
    return value === null;
}

/**
 *     Whether a set read from a link or an entry is one the page plays: a section, a choice, a role and the appearance it is
 *     of, in its entry's served domain (isEntryRead); before the entries are served, any choice with an option none or a name
 *     and a value none or a number, kept until they are, and read by them then (readSets), unless the page has asked and could
 *     not be served them (isFinal).
 */
function isSetRead(x, isFinal) {
    // a point list in a bracket: its bracket, no section, role nor appearance, and its points
    if (x?.bracket !== undefined) {
        if (!BRACKETS.includes(x.bracket) || x.section !== undefined || x.role !== undefined || x.appearance !== undefined || !isPointsChoice(x.choice)) return false;
        if (served === null) return !isFinal && typeof x.option === "string" && x.value === null;
        return laneOf(x.choice) !== null && isEntryRead({ kind: "points", lane: laneOf(x.choice).entry }, x);
    }
    if (!Number.isInteger(x?.section) || typeof x.choice !== "string" || typeof x.role !== "string" || (x.appearance !== undefined && !isAppearanceRead(x.appearance))) return false;
    if (served === null) return !isFinal && (x.option === null || typeof x.option === "string") && (x.value === null || Number.isFinite(x.value));
    if (isPointsChoice(x.choice)) return laneOf(x.choice) !== null && isEntryRead({ kind: "points", lane: laneOf(x.choice).entry }, x);
    const entry = entryOf(x.choice);
    return entry !== undefined && isEntryRead(entry, x);
}

/**
 *     Sets read from a link or an entry, each on its own, as takes are (takes.js readTakes): those the page plays, one at
 *     an address, and the others, kept unused as they were, which the song plays without. Read before the server serves its
 *     entries, a set is kept, and read again once it has (served); read once the page has asked for them
 *     (<paramref name="isFinal" />) where it could not be, it is unused, as the page knows none of their domains.
 */
export function readSets(sets, { isFinal = false } = {}) {
    const read = [];
    const unused = [];
    for (const x of sets) (isSetRead(x, isFinal) && !read.some((y) => isSameAddress(y, x)) ? read : unused).push(x);
    return { sets: read, unused };
}

/**
 *     How far a value is from another in words, toward the end its row's words (wordsOf) move it to: "a step toward shorter
 *     notes", "2 steps toward fuller", "a little toward fuller", "as the song plays" where they are the same; a step a quarter
 *     of the scale.
 */
export function moveWords(words, value, from) {
    const shift = value - from;
    if (Math.abs(shift) < 1e-9) return "as the song plays";
    const end = words.ends[shift > 0 ? 1 : 0];
    const steps = Math.round(Math.abs(shift) / rhythmStep());
    return steps === 0 ? `a little toward ${end}` : steps === 1 ? `a step toward ${end}` : `${steps} steps toward ${end}`;
}

/**
 *     How far All drums moves a setting in a section, or one appearance of it: the step every role that plays there is set
 *     by from its own value, held at the scale's ends, each role's set the one that plays there, at one appearance its own
 *     or else every appearance's (setPlaying); 0 where none is set, and null where they are set otherwise ("set per drum").
 */
export function drumStep(sets, section, setting, playing, inheritedOf, at = null) {
    const setOfRole = (role) => setPlaying(sets, section, choicesOf(role).rhythm, setting, at);
    const set = drumRoles().map(setOfRole).filter((x) => x !== undefined);
    if (set.length === 0) return 0;
    if (set.some((x) => !playing.includes(subjectOf(x.choice)))) return null;
    for (let step = -4; step <= 4; step++) {
        const shift = step * rhythmStep();
        if (playing.every((role) => {
            const found = setOfRole(role);
            return found !== undefined && Math.abs(found.value - clamped(inheritedOf(role) + shift)) < 1e-9;
        })) return shift;
    }
    return null;
}

/** A value held to the scale, 0 to 1. */
export const clamped = (value) => Math.min(Math.max(value, 0), 1);

/** A description's first sentence, the rest behind "more". */
export function firstSentence(text) {
    const at = text.search(/[.:]\s/);
    return at < 0 ? text : text.slice(0, at + 1).replace(/:$/, ".");
}


// --- the lanes' points (daw §5, Points are sets) ----------------------------------------------------------------------------

/** What a lane's point lists' choices start with, its name after it, a part's lane's its part after that: "lane.velocity.bass". */
const POINTS_PREFIX = "lane.";

/** Whether a choice is a lane's, whose set is a point list, kept apart from the sets (the server's SongSets.IsPoints). */
export const isPointsChoice = (choice) => typeof choice === "string" && choice.startsWith(POINTS_PREFIX);

/** A lane's point lists' choice, by its name and its part, none for the song's: "lane.tempo", "lane.velocity.bass" (the server's LaneEntries.ChoiceOf). */
export const pointsChoice = (name, part) => (part === null ? `${POINTS_PREFIX}${name}` : `${POINTS_PREFIX}${name}.${part}`);

/**
 *     The lane a point list's choice names, { entry, part }, its entry one of the served lanes that takes points (not a
 *     read-only kind's), a song's of no part and a part's of a part it is for, a lane of choices' of one whose instrument may
 *     be set (instrumentChoice); null for any other choice, or until the lanes are served.
 */
export function laneOf(choice) {
    const match = /^lane\.([^.]+)(?:\.([^.]+))?$/.exec(choice);
    const entry = match === null ? undefined : lanes.find((x) => x.name === match[1]);
    if (entry === undefined || entry.readOnly) return null;
    const part = match[2] ?? null;
    if (isChoices(entry) && instrumentChoice(part) === null) return null;
    return (entry.owner === "song" ? part === null : part !== null && !entry.notFor.includes(part)) ? { entry, part } : null;
}

/** Whether a lane's points are choices, each an option held to the next, rather than adjustments: a part's instrument's (the server's LaneEntry.IsChoice). */
export const isChoices = (entry) => entry.join === "choice";

/** What a point of choices names in place of an option for the appearance's own, what it plays with no list (the server's SongSets.OwnChoice). */
export const OWN = "own";

/** A point of choices: its place, as an adjustment's, and its option, "5:1:drawbarOrgan", "7:1:own" (pointsOf). */
const CHOICE_POINT = /^([0-9]{1,6}):([0-9]{1,4}(?:\.[0-9]{1,6})?):([^:]+)$/;

/** A point's place and adjustment: its bar from 1 and its beat from 1 in quarters within its appearance, "3:2.25" the 2nd beat's second 16th. */
const POINT = /^([0-9]{1,6}):([0-9]{1,4}(?:\.[0-9]{1,6})?):([+-]?)([0-9]{1,6}(?:\.[0-9]{1,9})?)(g?)$/;

/**
 *     The points a list's option gives (the server's SongSets.PointsOf), each { bar, beat, value, glide }, in its order: each
 *     bar:beat:adjustment, spaced, a glide's ending in g, an added lane's adjustment signed or not, a multiplied one's a plain
 *     factor; each adjustment from the lane's least to its most; a lane of choices' each bar:beat:option, its value an
 *     instrument or the appearance's own (OWN), none gliding; and one point at a place. Null where it gives none so.
 */
export function pointsOf(option, entry) {
    const points = [];
    for (const text of option.split(" ")) {
        const point = (isChoices(entry) ? choiceOf : adjustmentOf)(text, entry);
        if (point === null || point.bar < 1 || point.beat < 1) return null;
        if (points.some((x) => isSamePlace(x, point))) return null;
        points.push(point);
    }
    return points;
}

/** A point of a lane of adjustments, { bar, beat, value, glide }, from its text; null for none in its lane's reach. */
function adjustmentOf(text, entry) {
    const match = POINT.exec(text);
    if (match === null || (entry.join === "multiply" && match[3] !== "")) return null;
    const value = Number(`${match[3]}${match[4]}`);
    return value < entry.least - 1e-9 || value > entry.most + 1e-9 ? null : { bar: Number(match[1]), beat: Number(match[2]), value, glide: match[5] === "g" };
}

/** A point of a lane of choices, { bar, beat, value, glide }, its value its option, from its text; null for none of an instrument's or OWN. */
function choiceOf(text) {
    const match = CHOICE_POINT.exec(text);
    return match === null || (match[3] !== OWN && !programs.includes(match[3])) ? null : { bar: Number(match[1]), beat: Number(match[2]), value: match[3], glide: false };
}

/** Whether two points are at one place, their bar and their beat. */
export const isSamePlace = (a, b) => a.bar === b.bar && Math.abs(a.beat - b.beat) < 1e-6;

/** A number as a list writes it, to six decimals, as few as it needs. */
const written = (value) => String(Number(value.toFixed(6)));

/**
 *     A list's option of its points (pointsOf), in their order along the appearance: each bar:beat:adjustment, an added lane's
 *     signed, "+0.3", "-0.25", a multiplied one's a plain factor, "1.1", g after a glide's; a lane of choices' its option.
 */
export const pointsOption = (points, entry) => [...points].sort((a, b) => a.bar - b.bar || a.beat - b.beat)
    .map((x) => `${x.bar}:${written(x.beat)}:${isChoices(entry) ? x.value : adjustmentWritten(x, entry)}`).join(" ");

/** A point's adjustment as a list writes it (pointsOption). */
const adjustmentWritten = (x, entry) => `${entry.join === "multiply" || x.value < 0 ? "" : "+"}${written(x.value)}${x.glide ? "g" : ""}`;
