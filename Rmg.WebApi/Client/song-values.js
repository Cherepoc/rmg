import { asGenre, isSameGenre, presetById, presetOf } from "./genres.js";
import { FACETS, LAST_STEP } from "./settings.js";

/**
 *     This song's own values (interaction D1, §1, §6 songValues): the song-level values set in the map, each in place of
 *     the settings for every song the song was made with, for this song alone. A value is the panel's own, in its units, a
 *     step of 62 or an option's place in its list; the genre a preset by its id, which a link carries short, or any other
 *     genre whole. None is set where its name is missing. Nothing here asks for a song: the request overlays them on the
 *     settings (overlaid) and the map shows them.
 */

/** The values a song may have of its own, in the order the map's corner lists them, the facets last. */
export const SONG_VALUES = ["genre", "key", "mode", "tempo", "meter", "darkness", "intensity", "unconventionality", "length", ...FACETS];

/** The values chosen from a list, by their place in it: the key of twelve, and the mode and the meter of the server's lists. */
const LISTS = ["key", "mode", "meter"];

/** How many keys there are, which no server lists. */
const KEYS = 12;

/** A genre as a value keeps it: a preset by its id, any other whole. */
export function genreValueOf(genre) {
    const preset = presetOf(genre);
    return preset === null ? asGenre(genre) : { preset: preset.id };
}

/** The genre a value names. */
export function genreOfValue(value) {
    return value.preset === undefined ? asGenre(value) : asGenre(presetById(value.preset));
}

/** A song's values in SONG_VALUES' order, as a link and an entry write them, so that the same values write the same. */
export function inOrder(values) {
    return Object.fromEntries(SONG_VALUES.filter((key) => key in values).map((key) => [key, values[key]]));
}

/**
 *     A song's values as this version can use them, and those it cannot, which the song plays without and keeps, as F7
 *     keeps a link's order it cannot use: a genre of a preset it does not ship, and a mode or a meter past the server's
 *     lists, given as <paramref name="counts" />, { mode, meter } (null where the lists could not be had, and none is used).
 */
export function usable(values, counts) {
    const isUsable = (key, value) => (key === "genre" ? value.preset === undefined || presetById(value.preset) !== null
        : key === "mode" || key === "meter" ? counts !== null && value < counts[key]
        : true);
    const entries = Object.entries(values);
    return {
        values: Object.fromEntries(entries.filter(([key, value]) => isUsable(key, value))),
        unused: Object.fromEntries(entries.filter(([key, value]) => !isUsable(key, value))),
    };
}

/**
 *     The song's own values the settings for every song now give otherwise than <paramref name="before" /> did, by their
 *     names: a change of the panels takes out this song's own value of the same thing.
 */
export function overriddenBy(values, before, after) {
    const given = (settings, key) => {
        const setting = FACETS.includes(key) ? settings.facets[key] : settings[key];
        return setting.isGiven ? setting.value : undefined;
    };
    return Object.keys(values).filter((key) => (key === "genre" ? !isSameGenre(before.genre, after.genre) : given(before, key) !== given(after, key)));
}

/** Settings with a song's own values in place of theirs, each given; the settings themselves as they were. */
export function overlaid(settings, values) {
    const next = structuredClone(settings);
    for (const [key, value] of Object.entries(values)) {
        if (key === "genre") next.genre = genreOfValue(value);
        else if (FACETS.includes(key)) next.facets[key] = { isGiven: true, value };
        else next[key] = { isGiven: true, value };
    }
    return next;
}

/** How many values a song has of its own, each a change of it. */
export const countValues = (values) => Object.keys(values).length;

/**
 *     Whether values read from a link or an entry are a song's: every name one of SONG_VALUES, every value of its kind; a
 *     preset or a list's place this version may not have is read, and left unused where it does not (usable).
 */
export function isValuesRead(values) {
    if (typeof values !== "object" || values === null || Array.isArray(values)) return false;
    return Object.entries(values).every(([key, value]) => {
        if (!SONG_VALUES.includes(key)) return false;
        if (key === "genre")
            return typeof value === "object" && value !== null && (value.preset !== undefined
                ? typeof value.preset === "string"
                : typeof value.name === "string" && typeof value.choices === "object" && value.choices !== null && !Array.isArray(value.choices));
        return Number.isInteger(value) && value >= 0 && (key === "key" ? value < KEYS : LISTS.includes(key) || value <= LAST_STEP);
    });
}
