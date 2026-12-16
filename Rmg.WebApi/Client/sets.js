import { appearanceField, appearanceOf, appearanceOfEdit, byAppearance, isAppearanceRead, isSameAppearance } from "./takes.js";

/**
 *     Your set values (interaction §1, §4 How it plays): a part's rhythm, feel or figure, or a chords part's arpeggio, set
 *     in a section, the section by its key as the song's view gives it, wherever it plays. A set names a genre choice
 *     (/api/genres/choices) and an option of it: a rhythm setting's value from 0 to 1, 0.5 as the songs have it, or the
 *     option a pool plays, its value none. A set may be of one appearance of its section alone, as a take may (takes.js),
 *     winning there over the set of every appearance. One set at most an address: the section, the choice, for a rhythm
 *     setting the setting, and the appearance. Nothing here asks for a song: the page sends the sets (setsRequest) and the
 *     map shows them.
 */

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

/** Whether a set is at an address: its section, its choice, its setting where the choice is a rhythm's, and its appearance. */
const isAt = (set, section, choice, option, at) =>
    set.section === section && set.choice === choice && (!isRhythm(choice) || set.option === option) && isSameAppearance(appearanceOfEdit(set), at);

/** The set at an address, one appearance's by it; undefined for none. */
export const setAt = (sets, section, choice, option = null, at = null) => sets.find((x) => isAt(x, section, choice, option, at));

/** The set that plays at an address: one appearance's own, else every appearance's; undefined for none. */
export const setPlaying = (sets, section, choice, option = null, at = null) => (at === null ? undefined : setAt(sets, section, choice, option, at)) ?? setAt(sets, section, choice, option);

/** The sets in one order, by their section, their choice, their option and their appearance, every appearance's first, so that one set of them asks one way. */
export function canonical(sets) {
    return [...sets].sort((a, b) => a.section - b.section || a.choice.localeCompare(b.choice) || a.option.localeCompare(b.option) || byAppearance(a, b));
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

/** Whether sets read from a link or an entry are some: each a section, a choice the page sets, an option, a value for a rhythm's alone, a role, and the appearance one is of. */
export function isSetsRead(sets) {
    return Array.isArray(sets) && sets.every((x) => Number.isInteger(x?.section) && typeof x.choice === "string" && /^(rhythm|feel|figure|arpeggio)\.[A-Za-z]+$/.test(x.choice)
        && typeof x.option === "string" && typeof x.role === "string" && (x.appearance === undefined || isAppearanceRead(x.appearance))
        && (isRhythm(x.choice) ? typeof x.value === "number" && x.value >= 0 && x.value <= 1 : x.value === null));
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
