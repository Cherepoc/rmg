import { DEGREES, degreesOf } from "./degrees.js";
import { INSTRUMENT_FAMILIES } from "./instruments.js";
import { appearanceField, appearanceOf, appearanceOfEdit, byAppearance, isAppearanceRead, isSameAppearance } from "./takes.js";

/**
 *     Your set values (interaction §1, §4 How it plays): a part's rhythm, feel or figure, or a chords part's arpeggio, set
 *     in a section, the section by its key as the song's view gives it, wherever it plays. A set names a genre choice
 *     (/api/genres/choices) and an option of it: a rhythm setting's value from 0 to 1, 0.5 as the songs have it, or the
 *     option a pool plays, its value none. A set may be of one appearance of its section alone, as a take may (takes.js),
 *     winning there over the set of every appearance. One set at most an address: the section, the choice, for a rhythm
 *     setting the setting, and the appearance. A section is set values of its own too, at its head: its energy, its bars,
 *     how its parts come in, its drums' time, its key and its tempo (SECTION_VALUES); and at a part's cell whether the part
 *     plays there or rests (PLAYS), a switch keyed by the part as its option, 1 plays and 0 rests. Nothing here asks for a
 *     song: the page sends the sets (setsRequest) and the map shows them.
 */

/** The drums' time feels in words, by the options the server names them. */
export const TIME_FEELS = { half: "Half time", written: "As written", double: "Double time" };

/** A section's tempos, as ratios to the song's, the slower's first, the server's nine (SongSets.Tempo). */
export const TEMPOS = ["2:3", "3:4", "4:5", "9:10", "1:1", "10:9", "5:4", "4:3", "3:2"];

export { DEGREES, degreesOf, playsAs, readNumerals } from "./degrees.js";

/** The modes a section is set, the server's thirteen scales by their names (SongSets.Mode), in its order. */
export const MODES = ["naturalMinor", "major", "dorian", "mixolydian", "harmonicMinor", "phrygian", "lydian", "melodicMinor", "harmonicMajor", "locrian", "phrygianDominant",
    "hungarianMinor", "doubleHarmonicMajor"];

/** The meters a section is set, the server's by their names (SongSets.Meter), in its order. */
export const METERS = ["4/4", "3/4", "6/8", "5/4", "7/8", "5/8", "2+2+2+3/8", "7/4", "11/8", "13/16", "15/16", "12/8", "9/8", "13/8"];

/**
 *     The values of a section's own set at its head (interaction §4, Values at a section), in the order its Values group
 *     lists them, each by its entry's name as a set names it, with its row's label and its domain, the server's
 *     (/api/songs/options, SongSets.ByHand): an amount's least, most and step, energy on the lane's scale in quarters
 *     and the key in whole semitones from the song's; a pool's options, none for the length's, the texture's, the
 *     progression's and the chords' pace's, which are the genre's (/api/genres/choices); degrees' range and most count, a
 *     section's own chords', shown on the progression's row (<c>shownWith</c>), as both are its chords; and whether it is
 *     set for every appearance only (<c>everyOnly</c>, the server's EveryAppearanceOnly), the meter's, which a link is read
 *     by before the server lists its options, the row reading the served one once it has; tested against it.
 */
export const SECTION_VALUES = [
    { choice: "section.energy", label: "Energy", amount: { min: -2, max: 2, step: 0.25, whole: false }, options: null, ends: ["Less energy", "More energy"] },
    { choice: "sectionLength", label: "Bars", amount: null, options: null },
    { choice: "texture", label: "How the parts come in", amount: null, options: null },
    { choice: "section.timeFeel", label: "Drums in half or double time", amount: null, options: Object.keys(TIME_FEELS) },
    { choice: "section.key", label: "Key", amount: { min: -5, max: 6, step: 1, whole: true }, options: null, ends: ["Lower key", "Raise key"] },
    { choice: "section.tempo", label: "Tempo", amount: null, options: TEMPOS },
    { choice: "section.mode", label: "Mode", amount: null, options: MODES },
    { choice: "progression", label: "Chords", amount: null, options: null },
    { choice: "section.chords", label: "Chords", amount: null, options: null, degrees: DEGREES, shownWith: "progression" },
    { choice: "harmonicRhythm", label: "Chords' pace", amount: null, options: null },
    { choice: "section.meter", label: "Meter", amount: null, options: METERS, everyOnly: true },
];

/** A section value's entry (SECTION_VALUES) by its choice; undefined for a part's choice. */
export const sectionValueOf = (choice) => SECTION_VALUES.find((x) => x.choice === choice);

/** Whether a choice is a value of a section's own, set at its head, rather than a part's (SECTION_VALUES). */
export const isSectionValue = (choice) => sectionValueOf(choice) !== undefined;

/** Whether a section value set is in its domain: an amount's value within its range, whole where it must be, with no option; degrees' by their option alone (degreesOf); a pool's one of its options, a genre's any name, with no value. */
function isInDomain({ choice, option, value }) {
    const { amount, options, degrees } = sectionValueOf(choice);
    if (amount !== null) return option === null && Number.isFinite(value) && value >= amount.min && value <= amount.max && (!amount.whole || Number.isInteger(value));
    if (degrees !== undefined) return value === null && degreesOf(option) !== null;
    return value === null && typeof option === "string" && (options === null || options.includes(option));
}

/** Whether a part plays or rests in a section, set at its cell: the part its option, its value 1 to play and 0 to rest (the server's SongSets.Plays). */
export const PLAYS = "section.plays";

/** The parts who plays is set of, those with notes of their own, by their names, the server's (SongSets.Plays's options): not the riff's twin, nor the soloist. */
export const PLAYS_PARTS = ["chords", "melody", "bass", "pad", "counterMelody", "drum", "riff", "rhythm"];

/** Whether a choice is who plays (PLAYS), a part's switch rather than a value of the section's own or a part's choice. */
export const isPlays = (choice) => choice === PLAYS;

/**
 *     The parts an instrument is set of in an appearance, the server's (SongSets.Instruments): those with notes of their own
 *     but the drums, not the riff's twin, and the solo part. Kept here, as INSTRUMENTS is, as a link is read before the server
 *     lists its options (/api/songs/options); tested against them.
 */
export const INSTRUMENT_PARTS = ["melody", "chords", "bass", "pad", "counterMelody", "riff", "rhythm", "solo"];

/** The choice a part's instrument is set by in an appearance: "section.instrument.bass". */
export const instrumentChoice = (part) => `section.instrument.${part}`;

/** The part a choice sets the instrument of, null for another choice. */
export const instrumentPartOf = (choice) => (INSTRUMENT_PARTS.find((x) => instrumentChoice(x) === choice) ?? null);

/** Whether a choice is a part's instrument in an appearance, a value of its cell's rather than of How it plays. */
export const isInstrument = (choice) => instrumentPartOf(choice) !== null;

/**
 *     Every General MIDI instrument as a part's instrument names it, its option, by its program, the server's
 *     (SongSets.Instruments: GeneralMidi.Programs by GenreChoices.Name), each with its name, its label (instruments.js).
 *     Kept here, as a link's sets are read before the server lists its options, and its names labelled where it could not;
 *     the cell's row offers the served ones; tested against them.
 */
export const INSTRUMENTS = [
    "acousticGrandPiano", "brightAcousticPiano", "electricGrandPiano", "honkyTonkPiano", "electricPiano1", "electricPiano2", "harpsichord", "clavinet", "celesta",
    "glockenspiel", "musicBox", "vibraphone", "marimba", "xylophone", "tubularBells", "dulcimer", "drawbarOrgan", "percussiveOrgan", "rockOrgan", "churchOrgan",
    "reedOrgan", "accordion", "harmonica", "tangoAccordion", "acousticGuitarNylon", "acousticGuitarSteel", "electricGuitarJazz", "electricGuitarClean",
    "electricGuitarMuted", "overdrivenGuitar", "distortionGuitar", "guitarHarmonics", "acousticBass", "electricBassFinger", "electricBassPick", "fretlessBass",
    "slapBass1", "slapBass2", "synthBass1", "synthBass2", "violin", "viola", "cello", "contrabass", "tremoloStrings", "pizzicatoStrings", "orchestralHarp", "timpani",
    "stringEnsemble1", "stringEnsemble2", "synthStrings1", "synthStrings2", "choirAahs", "voiceOohs", "synthVoice", "orchestraHit", "trumpet", "trombone", "tuba",
    "mutedTrumpet", "frenchHorn", "brassSection", "synthBrass1", "synthBrass2", "sopranoSax", "altoSax", "tenorSax", "baritoneSax", "oboe", "englishHorn", "bassoon",
    "clarinet", "piccolo", "flute", "recorder", "panFlute", "blownBottle", "shakuhachi", "whistle", "ocarina", "lead1Square", "lead2Sawtooth", "lead3Calliope",
    "lead4Chiff", "lead5Charang", "lead6Voice", "lead7Fifths", "lead8BassAndLead", "pad1NewAge", "pad2Warm", "pad3Polysynth", "pad4Choir", "pad5Bowed", "pad6Metallic",
    "pad7Halo", "pad8Sweep", "rainFX1", "soundtrackFX2", "crystalFX3", "atmosphereFX4", "brightnessFX5", "goblinsFX6", "echoesFX7", "sciFiFX8", "sitar", "banjo",
    "shamisen", "koto", "kalimba", "bagpipe", "fiddle", "shanai", "tinkleBell", "agogo", "steelDrums", "woodblock", "taikoDrum", "melodicTom", "synthDrum",
    "reverseCymbal", "guitarFretNoise", "breathNoise", "seashore", "birdTweet", "telephoneRing", "helicopter", "applause", "gunshot",
].map((option, program) => ({ option, label: INSTRUMENT_FAMILIES.flatMap((x) => x.instruments)[program] }));

/** An instrument's name by its option, the option itself where it is none of them. */
export const instrumentLabel = (option) => INSTRUMENTS.find((x) => x.option === option)?.label ?? option;

/** Whether a choice is set at a part's cell as one of its Values: who plays, the part's instrument, and whether it solos (group "solos"). */
export const isCellValue = (choice) => isPlays(choice) || isInstrument(choice) || deviceOf(choice)?.group === "solos";

/** The grid's row a set is shown on: who plays' its part, its option; an instrument's its part; a device's its part's (devicePartOf); another's its choice's (rowOf). */
export const rowOfSet = (set) => (isPlays(set.choice) ? set.option : instrumentPartOf(set.choice) ?? (isDevice(set.choice) ? devicePartOf(deviceOf(set.choice), set.option) : rowOf(set.choice)));

/** The part or the drum role a set is of: who plays' its part, its option; an instrument's its part; a device's its part's (devicePartOf); another's its choice's (subjectOf). */
export const subjectOfSet = (set) => (isPlays(set.choice) ? set.option : instrumentPartOf(set.choice) ?? (isDevice(set.choice) ? devicePartOf(deviceOf(set.choice), set.option) : subjectOf(set.choice)));

/**
 *     The entries the server serves (/api/songs/options, its SectionValueOption), which the page builds the rows of those
 *     with a group from (servedDevices), and reads a link's sets of them by; null until it has. The page names none of them.
 */
let served = null;

/** The entries the server serves, kept as the page builds rows and reads sets by them (served). */
export function serve(entries) {
    served = entries;
}

/** The entries the server serves (served), every one, the page's own values' and its devices'; null until it has, or where it could not be asked. */
export const servedEntries = () => served;

/** A device the server serves (/api/songs/options, an entry with a group), by its choice: its kind, options, range, group, part and words; undefined for another choice or until served. */
export const deviceOf = (choice) => served?.find((x) => x.name === choice && x.group != null);

/** Whether a choice is a device the server serves (deviceOf). */
export const isDevice = (choice) => deviceOf(choice) !== undefined;

/** Whether a choice is one of the section's own effects and tricks, shown at its head (group "effects"). */
export const isEffect = (choice) => deviceOf(choice)?.group === "effects";

/** Whether a choice is set at a section's head: one of its own values (SECTION_VALUES) or its effects and tricks. */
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

/** The key a device's row is given its value by in the view, a pool's its name, another's its option's after a dot: "push.changes". */
export const deviceKey = (device, option) => (device.kind === "pool" ? device.name : `${device.name}.${option}`);

/** A device's row's words at its option (the server's SetWords): a setting's and a switch's the option's own, a pool's its one. */
export const deviceWords = (device, option) => device.words[device.kind === "pool" ? 0 : device.options.indexOf(option)];

/** Whether a choice is none the page knows by itself, a device or a choice of a later version, read by its served entry once the server has served them. */
const isOther = (choice) => !isSectionValue(choice) && !isPlays(choice) && !isInstrument(choice) && !/^(rhythm|feel|figure|arpeggio)\.[A-Za-z]+$/.test(choice);

/**
 *     Whether a choice's sets are keyed by their option too, each option its own: a rhythm's settings, who plays' parts and a
 *     device's switches and settings (the server's Settable.ByOption); until the entries are served, any choice the page
 *     does not know by itself, so that a link's sets of them are each kept until they are read by their entries.
 */
const isByOption = (choice) => isRhythm(choice) || isPlays(choice) || ["switch", "setting"].includes(deviceOf(choice)?.kind) || (served === null && isOther(choice));

/** The drums' roles, each a tab of the Drums cell, in the order the genre editor shows them. */
export const DRUM_ROLES = ["ground", "backbeat", "time", "colour"];

/** The players a figure is set for here; the claves and the snare's comping are not offered yet. */
const FIGURED = ["chords", "bass", "riff", "ground", "backbeat", "time"];

/** The parts whose section's arpeggio is set: the chords and the rhythm part. */
const ARPEGGIATED = ["chords", "rhythm"];

/** The grid's parts whose rhythm and feel are set at their cell, the drums by their roles' tabs. */
const PITCHED = ["melody", "chords", "bass", "pad", "counterMelody", "riff", "rhythm"];

/**
 *     The rhythm settings in words (r6-choices §5, interaction §4): each its ends, at 0 and at 1, whether it moves in
 *     quarters of the scale (the engine's steps) or smoothly, and, for one that moves only one way from the middle, the
 *     end it moves toward. Speed is named by its notes, as speed and faster on a part's row would be the song's tempo.
 */
export const RHYTHM_WORDS = {
    speed: { label: "Note lengths", ends: ["longer notes", "shorter notes"], isStepped: true, only: null },
    offbeat: { label: null, ends: ["on the beat", "off it"], isStepped: true, only: 1 },
    fineness: { label: null, ends: ["coarser", "finer"], isStepped: true, only: 0 },
    syncopation: { label: null, ends: ["strong beats", "weaker beats"], isStepped: true, only: 1 },
    fullness: { label: null, ends: ["sparser", "fuller"], isStepped: false, only: null },
    repetition: { label: null, ends: ["varied", "repeated"], isStepped: false, only: null },
    busyness: { label: null, ends: ["calmer", "busier"], isStepped: false, only: null },
};

/** A quarter of the scale, the engine's step, which All drums moves its roles by. */
export const STEP = 0.25;

/** What may still vary under a set, by its kind (interaction §1, "Deeper layers stray around a set"). */
export const VARIES = {
    figure: "A rule of the section may still play another figure here.",
    arpeggio: "Heard only where the part breaks its chords: under its own rhythm, or a figure that breaks them.",
    rhythm: "Each bar may still vary around it.",
    feel: "A bar or a lead may still change it here and there.",
};

/** A choice's kind by its name: "rhythm", "feel", "figure" or "arpeggio". */
export const kindOf = (choice) => choice.slice(0, choice.indexOf("."));

/** The part or the drum role a choice is of, by its name: "bass" for feel.bass, "ground" for rhythm.ground. */
export const subjectOf = (choice) => choice.slice(choice.indexOf(".") + 1);

/** The grid's row a choice's set is shown on: its part, the drums for a drum role. */
export const rowOf = (choice) => (DRUM_ROLES.includes(subjectOf(choice)) ? "drum" : subjectOf(choice));

/** Whether a choice's sets are rhythm settings, one an option, rather than an option a pool plays. */
export const isRhythm = (choice) => kindOf(choice) === "rhythm";

/** The choices a part or a drum role is set by, each by its kind, none where it has none: figure, arpeggio, rhythm and feel. */
export function choicesOf(subject) {
    if (!PITCHED.includes(subject) && !DRUM_ROLES.includes(subject)) return null;
    return {
        figure: FIGURED.includes(subject) ? `figure.${subject}` : null,
        arpeggio: ARPEGGIATED.includes(subject) ? `arpeggio.${subject}` : null,
        rhythm: `rhythm.${subject}`,
        feel: `feel.${subject}`,
    };
}

/** Whether a set is at an address: its section, its choice, its option where the choice is keyed by it, a rhythm's setting or who plays' part, and its appearance. */
const isAt = (set, section, choice, option, at) =>
    set.section === section && set.choice === choice && (!isByOption(choice) || set.option === option) && isSameAppearance(appearanceOfEdit(set), at);

/** The set at an address, one appearance's by it; undefined for none. */
export const setAt = (sets, section, choice, option = null, at = null) => sets.find((x) => isAt(x, section, choice, option, at));

/** The set that plays at an address: one appearance's own, else every appearance's; undefined for none. */
export const setPlaying = (sets, section, choice, option = null, at = null) => (at === null ? undefined : setAt(sets, section, choice, option, at)) ?? setAt(sets, section, choice, option);

/** The sets in one order, by their section, their choice, their option and their appearance, every appearance's first, so that one set of them asks one way. */
export function canonical(sets) {
    return [...sets].sort((a, b) => a.section - b.section || a.choice.localeCompare(b.choice) || (a.option ?? "").localeCompare(b.option ?? "") || byAppearance(a, b));
}

/** A set as the page keeps it, of one appearance where one is given: its section, choice, option, value and role. */
export const setOf = ({ section, choice, option, value, role }, at) => ({ section, choice, option, value, role, ...appearanceField(at) });

/** The sets with one at its address, in place of any there, kept with its section's role, which names it. */
export const withSet = (sets, set) => canonical([...sets.filter((x) => !isAt(x, set.section, set.choice, set.option, appearanceOfEdit(set))), set]);

/** The sets without those at the addresses of the ones given. */
export const withoutSets = (sets, gone) => sets.filter((x) => !gone.some((y) => isAt(x, y.section, y.choice, y.option, appearanceOfEdit(y))));

/** What the page sends of its sets (the server's SetRequest): each by its section, its choice, its option, its value and the appearance it is of. */
export const setsRequest = (sets) => canonical(sets).map(({ section, choice, option, value, appearance }) => ({
    section, choice, option, value, ...(appearance === undefined ? {} : { appearance: appearanceOf(appearance) }),
}));

/**
 *     Whether a value set of a device is in its served domain (deviceOf): one of its options, a switch's 1 or 0, a setting's
 *     a value from its least to its most, a pool's none; of every appearance where it is set so only.
 */
function isDeviceRead(device, { option, value, appearance }) {
    if (!device.options.includes(option) || (appearance !== undefined && device.everyAppearanceOnly)) return false;
    if (device.kind === "switch") return value === 0 || value === 1;
    if (device.kind === "setting") return typeof value === "number" && value >= device.min && value <= device.max;
    return value === null;
}

/**
 *     Whether a set read from a link or an entry is one the page plays: a section, a choice the page sets, a role and the
 *     appearance it is of; a part's an option and a value for a rhythm's alone, from 0 to 1; a section value's in its
 *     domain (SECTION_VALUES), of every appearance where it is set so only; who plays' one of its parts (PLAYS_PARTS) and 1 or
 *     0; a part's instrument one of the General MIDI instruments (INSTRUMENTS), with no value; a device's in its served
 *     domain (isDeviceRead), any other choice with an option and a value none or a number kept until the entries are served,
 *     and read by them then (readSets), unless the page has asked and could not be served them (isFinal).
 */
function isSetRead(x, isFinal) {
    if (!Number.isInteger(x?.section) || typeof x.choice !== "string" || typeof x.role !== "string" || (x.appearance !== undefined && !isAppearanceRead(x.appearance))) return false;
    if (isSectionValue(x.choice)) return isInDomain(x) && (x.appearance === undefined || sectionValueOf(x.choice).everyOnly !== true);
    if (isPlays(x.choice)) return PLAYS_PARTS.includes(x.option) && (x.value === 0 || x.value === 1);
    if (isInstrument(x.choice)) return x.value === null && INSTRUMENTS.some((y) => y.option === x.option);
    if (isOther(x.choice)) {
        if (served !== null) return isDevice(x.choice) && isDeviceRead(deviceOf(x.choice), x);
        return !isFinal && typeof x.option === "string" && (x.value === null || Number.isFinite(x.value));
    }
    return typeof x.option === "string" && (isRhythm(x.choice) ? typeof x.value === "number" && x.value >= 0 && x.value <= 1 : x.value === null);
}

/**
 *     Sets read from a link or an entry, each on its own, as takes are (takes.js readTakes): those the page plays, one at
 *     an address, and the others, kept unused as they were, which the song plays without. Read before the server serves its
 *     entries, a set of a choice the page does not know by itself is kept, and read again once it has (served); read once the
 *     page has asked for them (<paramref name="isFinal" />) where it could not be, such a set is unused, as the page knows
 *     none of its domain.
 */
export function readSets(sets, { isFinal = false } = {}) {
    const read = [];
    const unused = [];
    for (const x of sets) (isSetRead(x, isFinal) && !read.some((y) => isAt(y, x.section, x.choice, x.option, appearanceOfEdit(x))) ? read : unused).push(x);
    return { sets: read, unused };
}

/** A rhythm setting's words, its ends at 0 and 1 "less" and "more" where the page has none for it. */
export const wordsOf = (setting) => RHYTHM_WORDS[setting] ?? { label: null, ends: ["less", "more"], isStepped: false, only: null };

/**
 *     How far a value is from another in words, toward the end it moves to: "a step toward shorter notes", "2 steps toward
 *     fuller", "a little toward fuller", "as the song plays" where they are the same; a step a quarter of the scale.
 */
export function moveWords(setting, value, from) {
    const shift = value - from;
    if (Math.abs(shift) < 1e-9) return "as the song plays";
    const end = wordsOf(setting).ends[shift > 0 ? 1 : 0];
    const steps = Math.round(Math.abs(shift) / STEP);
    return steps === 0 ? `a little toward ${end}` : steps === 1 ? `a step toward ${end}` : `${steps} steps toward ${end}`;
}

/**
 *     How far All drums moves a setting in a section, or one appearance of it: the step every role that plays there is set
 *     by from its own value, held at the scale's ends, each role's set the one that plays there, at one appearance its own
 *     or else every appearance's (setPlaying); 0 where none is set, and null where they are set otherwise ("set per drum").
 */
export function drumStep(sets, section, setting, playing, inheritedOf, at = null) {
    const setOfRole = (role) => setPlaying(sets, section, `rhythm.${role}`, setting, at);
    const set = DRUM_ROLES.map(setOfRole).filter((x) => x !== undefined);
    if (set.length === 0) return 0;
    if (set.some((x) => !playing.includes(subjectOf(x.choice)))) return null;
    for (let step = -4; step <= 4; step++) {
        const shift = step * STEP;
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

