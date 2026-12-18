/**
 *     A section's own chords as the page reads and compares them, a module of its own, importing nothing: degrees of its
 *     mode above its key's tonic, as a set gives them spaced in its option ("1 6 4 5"), and as they are typed, numbers or
 *     Roman numerals. Their names, numerals and chords, are the server's (the view's offers), never worked out here.
 */

/** A section's own chords, the server's (SongSets.Chords): degrees of its mode above its key's tonic, 1 to 7, as many as 64. */
export const DEGREES = { min: 1, max: 7, maxCount: 64 };

const ROMAN = ["I", "II", "III", "IV", "V", "VI", "VII"];

/**
 *     The degrees an option of degrees gives, in order: whole numbers single spaced, none with a leading zero, each from the
 *     least to the most, one to the most count of them; null where it gives none so (the server's SongSets.DegreesOf).
 */
export function degreesOf(option) {
    const degrees = wholesOf(option);
    return degrees !== null && degrees.length <= DEGREES.maxCount && degrees.every((x) => x >= DEGREES.min && x <= DEGREES.max) ? degrees : null;
}

/** Whole numbers single spaced, none with a leading zero, as an option of degrees is written, whatever their range; null where it is none so. */
function wholesOf(option) {
    if (typeof option !== "string") return null;
    const parts = option.split(" ");
    return parts.every((x) => /^[1-9][0-9]{0,8}$/.test(x)) ? parts.map(Number) : null;
}

/**
 *     Numerals typed, each a degree from 1 to 7 as a number or a Roman numeral, I to VII in either case, apart by spaces,
 *     commas or dashes, a flat or a sharp before it and a quality's mark after it let be, as the mode makes them: { degrees,
 *     accidentals, words } where every one is a degree, as many as DEGREES allows, each with the flat ("♭") or sharp ("♯")
 *     typed before it, or "", and the word typed; else { wrong }, the first that is none, or "" for none typed or too many.
 */
export function readNumerals(text) {
    const words = text.trim().split(/[\s,–—-]+/).filter((x) => x !== "");
    if (words.length === 0 || words.length > DEGREES.maxCount) return { degrees: null, wrong: "" };
    const [degrees, accidentals] = [[], []];
    for (const word of words) {
        const accidental = /^[♭b]/.test(word) ? "♭" : /^[♯#]/.test(word) ? "♯" : "";
        const plain = word.replace(/^[♭♯b#]/, "");
        const roman = ROMAN.indexOf(plain.replace(/(°|ø|\+|dim|aug|sus[24]|5|m)$/, "").toUpperCase());
        const degree = /^[1-7]$/.test(plain) ? Number(plain) : roman >= 0 ? roman + 1 : null;
        if (degree === null) return { degrees: null, wrong: word };
        degrees.push(degree);
        accidentals.push(accidental);
    }
    return { degrees, accidentals, words, wrong: null };
}

/** Whether degrees given play as degrees played, as an option writes them: laid over and over through as many, so that "1 5" plays as "1 5 1 5" (the server's SongSets.PlaysAs). */
export function playsAs(given, played) {
    const [laid, chords] = [wholesOf(given), wholesOf(played)];
    return laid !== null && chords !== null && chords.length % laid.length === 0 && chords.every((x, i) => x === laid[i % laid.length]);
}
