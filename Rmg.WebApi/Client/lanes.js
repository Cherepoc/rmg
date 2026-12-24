/**
 *     The value lanes (daw §4): a decision the editor can change, one view key each, an entry or an entry's option, along
 *     the song, a value an appearance, as the view gives it. Which of them a song shows unless you say otherwise: one for
 *     each part, and the few that change least often, at least once, by what the song drew, so that an instrument changed in
 *     the bridge shows and a value that moves every section does not, and every one you have overridden; and which lanes a song has, by the
 *     entries the server serves. It imports nothing, so that the page's tests import it alone, and measure the page's own
 *     lanes.
 */

/**
 *     How many value lanes a song shows unless you say otherwise (defaultLanes). A calibration (LanesTest's report, 24
 *     December 2026): of 64 served songs, 32 change an instrument, which 10 lanes show in 29 of them, and every part that
 *     has a lane has one shown, where 129 of 419 had none while the ten were the song's rarest changes alone, repeats among
 *     them (the instrument then in 25). About a quarter of the lanes shown never change, a part's instrument to set it on.
 */
export const DEFAULT_LANES = 10;

/**
 *     The entries the value lanes leave out by name: the chords' own, which the Chords lane shows. Those a playing lane names
 *     as its value entry are none either, and a rhythm setting, relative to what it inherits (isLaneEntry).
 */
export const NOT_LANES = ["progression", "section.chords", "harmonicRhythm"];

/** Whether an entry's values are keyed by their option too, each option its own: a switch's and a setting's (the server's Settable.ByOption). */
export const isKeyedByOption = (entry) => ["switch", "setting"].includes(entry.kind);

/** The key the view gives an entry's value by at an option: a switch's and a setting's its name, a dot and the option, "push.changes"; another's its name alone, "feel.bass". */
export const optionKey = (entry, option) => (isKeyedByOption(entry) ? `${entry.name}.${option}` : entry.name);

/** The view keys of an entry, each { key, option }: a switch's and a setting's one for each option, another's its name alone, its option null (optionKey). */
export const keysOfEntry = (entry) => (isKeyedByOption(entry) ? entry.options.map((option) => ({ key: optionKey(entry, option), option })) : [{ key: entry.name, option: null }]);

/**
 *     Whether an entry has value lanes: not one they leave out (NOT_LANES), nor one a playing lane of <paramref
 *     name="servedLanes" /> (the options' lanes) names as its value entry, the section's tempo the Tempo lane's, a part's level
 *     its Velocity lane's (daw §5, One lane per thing), nor a rhythm setting (rhythm.<role>).
 */
export const isLaneEntry = (entry, servedLanes) =>
    !NOT_LANES.includes(entry.name) && !servedLanes.some((x) => x.valueEntry === entry.name) && !entry.name.startsWith("rhythm.");

/**
 *     The part a key of an entry is of, null for the song's: who plays' (<paramref name="plays" />, the entry's name) and an
 *     entry's whose options are parts by its option, "section.solos.bass", "levels.pad"; another's by its entry's part.
 */
export const partOfKey = (entry, option, plays) => (entry.name === plays || entry.optionsAre === "parts" ? option : entry.part ?? null);

/**
 *     Every value lane the entries give, each { key, entry, option, part, restsBy }, of the song's and of the grid's
 *     <paramref name="parts" />, in Lanes ▾'s order: the song's, then each part's in the grid's, each in the entries' order.
 *     A part's lane has no value where the part rests, by its who-plays key (restsBy); who plays' own lanes, whose value is
 *     the playing itself, by none. <paramref name="plays" /> names who plays' entry, which the entries must serve, and
 *     <paramref name="servedLanes" /> the playing lanes, whose value entries have none (isLaneEntry).
 */
export function laneKeys(entries, servedLanes, parts, plays) {
    if (!Array.isArray(servedLanes)) throw new Error("The value lanes need the playing lanes served, whose value entries they leave out.");
    const playing = entries.find((x) => x.name === plays);
    if (playing === undefined) throw new Error(`The entries serve no ${plays}, whose keys say where a part rests.`);
    const order = (lane) => (lane.part === null ? -1 : parts.indexOf(lane.part));
    return entries.filter((x) => isLaneEntry(x, servedLanes))
        .flatMap((entry) => keysOfEntry(entry).map(({ key, option }) => {
            const part = partOfKey(entry, option, plays);
            return { key, entry, option, part, restsBy: part === null || entry.name === plays ? null : optionKey(playing, part) };
        }))
        .filter((lane) => lane.part === null || parts.includes(lane.part))
        .sort((a, b) => order(a) - order(b));
}

/** The value lanes a song has (laneKeys): those with a value, as it plays, in one of its <paramref name="appearances" /> at least. */
export const songLanes = (appearances, entries, servedLanes, parts, plays) => laneKeys(entries, servedLanes, parts, plays).filter((lane) => appearances.some((x) => laneValue(x, lane, "used") !== undefined));

/**
 *     Whether a lane's part plays in an appearance, by <paramref name="which" /> ("drawn" or "used"): as the song drew who
 *     plays, its who-plays key's drawn value, for what it drew; as it has notes there for what plays, and for what it drew where
 *     the view gives no drawn who-plays. The song's lanes, and who plays' own, always.
 */
function isPlayingIn(appearance, { part, restsBy }, which) {
    if (part === null || restsBy === null) return true;
    const drawn = which === "drawn" ? appearance.values?.[restsBy]?.drawn : undefined;
    return drawn === undefined ? appearance.plays.includes(part) : drawn.value > 0;
}

/**
 *     A lane's value in an appearance, { option, value }: the view's <paramref name="which" /> ("drawn" or "used") where
 *     the song decided it, or the option it chose where it has only that (a feel, a figure, an arpeggio), as both; undefined
 *     where it decided none, or where the lane is a part's that rests there (isPlayingIn).
 */
export function laneValue(appearance, lane, which) {
    if (!isPlayingIn(appearance, lane, which)) return undefined;
    const decided = appearance.values?.[lane.key];
    if (decided !== undefined) return decided[which];
    const chosen = appearance.chosen?.[lane.key];
    return chosen === undefined ? undefined : { option: chosen, value: null };
}

/** Whether two values of a lane are the same: their options, and their values, an amount's or a switch's, where either has one. */
export const isSameLaneValue = (a, b) => (a.option ?? null) === (b.option ?? null)
    && ((a.value ?? null) === null ? (b.value ?? null) === null : (b.value ?? null) !== null && Math.abs(a.value - b.value) < 1e-9);

/**
 *     Where a lane changes along the song, by <paramref name="which" /> of its values ("drawn" or "used"): the index of
 *     each appearance whose value differs from the nearest one before it that has one, so that a gap, where the part rests or
 *     the song decided none, is no change, and a lane with a value in fewer than two appearances changes nowhere.
 */
export function changePositions(appearances, lane, which) {
    const at = [];
    let before;
    for (const [i, appearance] of appearances.entries()) {
        const value = laneValue(appearance, lane, which);
        if (value === undefined) continue;
        if (before !== undefined && !isSameLaneValue(before, value)) at.push(i);
        before = value;
    }
    return at;
}

/** How many times a lane changes along the song, by <paramref name="which" /> of its values (changePositions). */
export const changesOf = (appearances, lane, which) => changePositions(appearances, lane, which).length;

/** The sections' lanes every song shows unless you say otherwise, whether they change or not, where a section's key and mode are set. */
export const SECTION_LANES = ["section.key", "section.mode"];

/** Whether the map shows a lane's values already, on a lane or a row of its own right above: the energy, and which parts play. */
const isShownAbove = (key) => key === "section.energy" || key.startsWith("section.plays");

/**
 *     What a lane decides, whichever part it decides it for: "feel" of the bass' feel and the kick's, "section.effect.echo" of
 *     each part's echo; its key, where its entry is no part's.
 */
function decisionOf({ key, entry, option }) {
    if (entry === undefined || (entry.part == null && entry.optionsAre !== "parts")) return key;
    const name = entry.part == null ? entry.name : entry.name.replace(/\.[^.]+$/, "");
    return entry.part != null && isKeyedByOption(entry) ? `${name}.${option}` : name;
}

/**
 *     Whether a lane says nothing <paramref name="shown" /> does not: the same decision for another part, drawn the same
 *     wherever both have a value, as a section's feel is in every part at once, and changing as often there as along the
 *     whole song, so that no change of it goes unshown, as one could while the other part rests.
 */
function isRepeatOf(appearances, lane, shown) {
    if (lane.key === shown.key || decisionOf(lane) !== decisionOf(shown)) return false;
    const both = appearances.filter((x) => laneValue(x, lane, "drawn") !== undefined && laneValue(x, shown, "drawn") !== undefined);
    return both.every((x) => isSameLaneValue(laneValue(x, lane, "drawn"), laneValue(x, shown, "drawn")))
        && changesOf(both, lane, "drawn") === changesOf(appearances, lane, "drawn");
}

/**
 *     The lanes a song shows unless you say otherwise, by their keys, but those the map shows already (isShownAbove):
 *     <paramref name="n" /> of <paramref name="lanes" /> ({ key, entry, option, part, restsBy, isOverridden }, in Lanes ▾'s
 *     order), and every one you have overridden. One for each part first, its lane that changes least often, at least once, by
 *     what the song drew, or its instrument where none changes, to set it on; then the song's others that change least often,
 *     those that change as often in Lanes ▾'s order. One that repeats another (isRepeatOf) is left out. Ties broken by where
 *     lanes change, those whose changes fewer others share first, were measured and gained nothing (daw §4).
 */
export function defaultLanes(appearances, lanes, n) {
    const shown = lanes.filter((x) => !isShownAbove(x.key));
    const changing = shown.map((lane) => ({ lane, changes: changesOf(appearances, lane, "drawn") }))
        .filter((x) => x.changes > 0)
        .sort((a, b) => a.changes - b.changes)
        .map((x) => x.lane);
    const chosen = [];
    const isFree = (lane) => !chosen.includes(lane) && !chosen.some((x) => isRepeatOf(appearances, lane, x));
    // a lane for each part first
    for (const part of new Set(shown.map((x) => x.part).filter((x) => x !== null))) {
        const own = shown.filter((x) => x.part === part);
        chosen.push(changing.find((x) => x.part === part && isFree(x)) ?? own.find((x) => x.key.startsWith("section.instrument.")) ?? own[0]);
    }
    for (const lane of changing) if (isFree(lane)) chosen.push(lane);
    const rarest = chosen.slice(0, n);
    return new Set([...rarest, ...shown.filter((x) => x.isOverridden)].map((x) => x.key));
}
