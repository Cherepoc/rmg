/**
 *     The value lanes (daw §4): a decision the editor can change, one view key each, an entry or an entry's option, along
 *     the song, a value an appearance, as the view gives it. Which of them a song shows unless you say otherwise: the few
 *     that change least often, at least once, by what the song drew, so that an instrument changed in the bridge shows and
 *     a value that moves every section does not, and every one you have overridden; and which lanes a song has, by the
 *     entries the server serves. It imports nothing, so that the page's tests import it alone, and measure the page's own
 *     lanes.
 */

/**
 *     How many value lanes a song shows unless you say otherwise: those that change least often, at least once (defaultLanes).
 *     A calibration (LanesTest's report, 21 December 2026): of 64 served songs, 32 change an instrument, which 10 lanes show
 *     in 25 of them (78%), 8 in 21, 6 in 17 and 4 in 8; in the others ten keys or more change as rarely, a section's feel
 *     changing in every part at once often among them. Ties broken by where lanes change gained nothing (23 at 10). The
 *     same with the tempo and the levels left to their playing lanes (isLaneEntry), measured again 21 December 2026.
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

/**
 *     The lanes a song shows unless you say otherwise, by their keys: the <paramref name="n" /> of <paramref name="lanes" />
 *     ({ key, part, restsBy, isOverridden }, in Lanes ▾'s order) that change least often by what the song drew, at least
 *     once, those that change as often in Lanes ▾'s order; and every one you have overridden. Ties broken by where lanes
 *     change, those whose changes fewer others share first, were measured and gained nothing (daw §4).
 */
export function defaultLanes(appearances, lanes, n) {
    const rarest = lanes.map((lane) => ({ lane, changes: changesOf(appearances, lane, "drawn") }))
        .filter((x) => x.changes > 0)
        .sort((a, b) => a.changes - b.changes)
        .slice(0, n)
        .map((x) => x.lane.key);
    return new Set([...rarest, ...lanes.filter((x) => x.isOverridden).map((x) => x.key)]);
}
