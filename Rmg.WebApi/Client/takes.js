import { capitalised, ROLE_NAMES } from "./order.js";

/**
 *     Your takes (interaction §1, §2): another take of a section's draws, or of a part's in it, each at its address, the
 *     section by its key as the song's view gives it, wherever it plays, and the part by its name, none for the section's
 *     every draw ("Everything"), or a part's bar pattern in it, by its letter from 0, every bar of that letter wherever the
 *     section plays, or a concern of the section's (CONCERNS), its chord changes or who plays in it, none for every draw. A
 *     take is a number from 1, each its own draw; 0 a part's or a concern's original kept under its section's take (Keep
 *     the original, Keep the chords too). A take may be of one appearance of its section alone, by its ordinal and its copy as the song's view
 *     gives them, "this chorus", which wins there over the take of every appearance at its address. One take at most an
 *     address. Nothing here asks for a song: the page sends the takes (takesRequest) and the map shows them.
 */

/** The parts a take of their own is offered for: not the riff's twin, which follows the riff. */
export const hasDice = (part) => part !== "riffTwin";

/** The concerns of a section a take may be of alone, by their names on the wire, in the order the die's ▾ lists them, with their names. */
export const CONCERNS = ["chords", "plays"];
export const CONCERN_NAMES = { chords: "Chord changes", plays: "Who plays" };

/** A take's concern, null for every draw of its section or its part (a take of an earlier link has none). */
export const concernOfTake = (take) => take.concern ?? null;

/** A take's bar pattern, by its letter, null for every draw of its part (a take of an earlier link has none). */
export const letterOfTake = (take) => take.letter ?? null;

/** An appearance as a take or a set names it, by its ordinal and its copy as the song's view gives them. */
export const appearanceOf = ({ ordinal, copy }) => ({ ordinal, copy });

/** The one appearance an edit is of, null for every appearance of its section. */
export const appearanceOfEdit = (edit) => edit.appearance ?? null;

/** Whether two appearances an edit may name are one, null every appearance. */
export const isSameAppearance = (a, b) => (a === null || b === null ? a === b : a.ordinal === b.ordinal && a.copy === b.copy);

/** Whether an appearance read from a link or an entry is one: an ordinal and a copy, each a whole number from 0. */
export const isAppearanceRead = (x) => Number.isInteger(x?.ordinal) && x.ordinal >= 0 && Number.isInteger(x.copy) && x.copy >= 0;

/** Edits in one order by the appearance they are of, every appearance's first, then by its ordinal and its copy. */
export function byAppearance(a, b) {
    const [x, y] = [appearanceOfEdit(a), appearanceOfEdit(b)];
    if (x === null || y === null) return (x === null ? 0 : 1) - (y === null ? 0 : 1);
    return x.ordinal - y.ordinal || x.copy - y.copy;
}

/** An edit's fields for the appearance it is of: none for every appearance. */
export const appearanceField = (at) => (at === null ? {} : { appearance: appearanceOf(at) });

const isAt = (take, section, part, letter, at, concern) => take.section === section && take.part === part && letterOfTake(take) === letter
    && isSameAppearance(appearanceOfEdit(take), at) && concernOfTake(take) === concern;

/** The take at an address, a bar pattern's by its letter, one appearance's by it, a concern's by it; undefined for none. */
export const takeAt = (takes, section, part, letter = null, at = null, concern = null) => takes.find((x) => isAt(x, section, part, letter, at, concern));

/**
 *     The takes in one order, by their section, their part, the section's every draw first, their concern, every draw first,
 *     their letter, the part's every draw first, and their appearance, every appearance's first, so that one set of takes
 *     asks one way.
 */
export function canonical(takes) {
    return [...takes].sort((a, b) => a.section - b.section || (a.part === null ? (b.part === null ? 0 : -1) : b.part === null ? 1 : a.part.localeCompare(b.part))
        || CONCERNS.indexOf(concernOfTake(a)) - CONCERNS.indexOf(concernOfTake(b))
        || (letterOfTake(a) ?? -1) - (letterOfTake(b) ?? -1) || byAppearance(a, b));
}

/**
 *     The takes with one at an address, in place of any there, kept with its section's role, which names it; a bar
 *     pattern's with its letter, and the bar it was taken at, from 0, which names it too ("bar 5's pattern"); one
 *     appearance's with it; a concern's with it.
 */
export const withTake = (takes, section, part, take, role, letter = null, bar = null, at = null, concern = null) =>
    canonical([...takes.filter((x) => !isAt(x, section, part, letter, at, concern)),
        { section, part, take, role, ...(concern === null ? {} : { concern }), ...(letter === null ? {} : { letter, bar }), ...appearanceField(at) }]);

/** The takes without the one at an address. */
export const withoutTake = (takes, section, part, letter = null, at = null, concern = null) => takes.filter((x) => !isAt(x, section, part, letter, at, concern));

/**
 *     The bar patterns' takes a take of a part in a section covers: the part's, or, for the section's every draw, every
 *     part's; of the same appearance, as a take of every appearance leaves one appearance's own as it was, and the other way round.
 *     A concern's covers none, as its draws are no part's.
 */
export const lettersCovered = (takes, section, part, at = null, concern = null) =>
    concern !== null ? [] : takes.filter((x) => letterOfTake(x) !== null && x.section === section && (part === null || x.part === part) && isSameAppearance(appearanceOfEdit(x), at));

/**
 *     What plays at an address where it has no take of its own, a take of a broader one: at every appearance a part's or a
 *     concern's section's take; at one appearance its section's take there, else the part's or the concern's take of every
 *     appearance, an original kept there none, else its section's of every appearance. Each the take, its part, its concern
 *     and its appearance; null for none.
 */
export function coverOf(takes, section, part, at = null, concern = null) {
    const found = (part_, at_, concern_ = null) => {
        const take = takeAt(takes, section, part_, null, at_, concern_);
        return take === undefined ? undefined : { take: take.take, part: part_, concern: concern_, appearance: at_ };
    };
    const isNarrow = part !== null || concern !== null;
    if (at === null) return !isNarrow ? null : found(null, null) ?? null;
    if (!isNarrow) return found(null, null) ?? null;
    const own = found(null, at) ?? found(part, null, concern);
    if (own !== undefined) return own.take === 0 ? null : own;
    return found(null, null) ?? null;
}

/**
 *     What the page sends of its takes (the server's TakeRequest): each by its section, its part, its number and the
 *     appearance it is of and its concern, an original kept that no take covers left out, as it plays the song's own.
 */
export function takesRequest(takes) {
    const isCovered = (x) => (appearanceOfEdit(x) === null ? takeAt(takes, x.section, null) !== undefined
        : [takeAt(takes, x.section, null, null, x.appearance), takeAt(takes, x.section, x.part, null, null, concernOfTake(x)), takeAt(takes, x.section, null)].some((y) => y !== undefined));
    return canonical(takes)
        .filter((x) => !((x.part !== null || concernOfTake(x) !== null) && x.take === 0 && letterOfTake(x) === null && !isCovered(x)))
        .map(({ section, part, take, letter, appearance, concern }) => ({
            section, part, take, ...(letter === undefined || letter === null ? {} : { letter }), ...(appearance === undefined ? {} : { appearance: appearanceOf(appearance) }),
            ...(concern === undefined ? {} : { concern }),
        }));
}

/**
 *     The state of an address (interaction §1): its own take ("own"), its original kept ("kept", under a broader take where
 *     one covers it), from a broader take ("covered", coverOf), or chosen by the song ("song"); with the take's number, and
 *     the broader take's. A bar pattern's is its own, at one appearance the take of its letter for every appearance, or the
 *     song's: no take of its part or section covers it, as a take that would is taken with it.
 */
export function stateAt(takes, section, part, letter = null, at = null, concern = null) {
    if (letter !== null) {
        const own = takeAt(takes, section, part, letter, at);
        const every = at === null ? undefined : takeAt(takes, section, part, letter);
        const cover = every === undefined ? null : { take: every.take, part, concern: null, appearance: null };
        if (own !== undefined) return { kind: "own", take: own.take, covering: cover?.take ?? null, cover };
        if (cover !== null) return { kind: "covered", take: cover.take, covering: cover.take, cover };
        return { kind: "song", take: null, covering: null, cover: null };
    }
    const own = takeAt(takes, section, part, null, at, concern);
    const cover = coverOf(takes, section, part, at, concern);
    const covering = cover?.take ?? null;
    if (own !== undefined && own.take > 0) return { kind: "own", take: own.take, covering, cover };
    if (own !== undefined) return { kind: "kept", take: 0, covering, cover };
    if (cover !== null) return { kind: "covered", take: cover.take, covering, cover };
    return { kind: "song", take: null, covering: null, cover: null };
}

/**
 *     The next take at an address: the highest it has had, now or in any state of the song's changes, for every appearance
 *     or one, as a number names one draw whichever it is of, and one more.
 */
export function nextTake(histories, section, part, letter = null, concern = null) {
    const isOf = (x) => x.section === section && x.part === part && letterOfTake(x) === letter && concernOfTake(x) === concern;
    const highest = Math.max(0, ...histories.flatMap((takes) => takes.filter(isOf).map((x) => x.take)));
    return highest + 1;
}

/**
 *     The takes heard at an address, in order, which ‹ and › step through: from a broader take where one covers it,
 *     Original, but under a section's or a bar pattern's take of every appearance at one appearance, which no take of a
 *     section or a pattern plays as the song made it, then every take from 1 to the highest it has had; and where the
 *     address is among them now.
 */
export function heardAt(takes, histories, section, part, letter = null, reach = null, concern = null) {
    const state = stateAt(takes, section, part, letter, reach, concern);
    const highest = nextTake(histories, section, part, letter, concern) - 1;
    const list = [];
    if (state.covering !== null) list.push({ kind: "covered", take: state.covering });
    if (((part !== null || concern !== null) && letter === null) || state.covering === null) list.push({ kind: "original" });
    for (let n = 1; n <= highest; n++) list.push({ kind: "take", take: n });
    const at = state.kind === "own" ? list.findIndex((x) => x.kind === "take" && x.take === state.take)
        : state.kind === "covered" ? 0
        : list.findIndex((x) => x.kind === "original");
    return { list, at };
}

/** A section's word as a name says it mid-sentence: "chorus", "section" for a free one. */
export const sectionWord = (role) => ROLE_NAMES[role] ?? "section";

/** A section's reach in words: "every chorus" where it plays more than once, else "the chorus"; "the chorus" where it plays nowhere now. */
export const reachOf = (role, times) => (times > 1 ? `every ${sectionWord(role)}` : `the ${sectionWord(role)}`);

/** A section's possessive, as From ‹broader›'s take says it: "the chorus's". */
export const sectionsOf = (role) => `the ${sectionWord(role)}'s`;

/**
 *     A take's target in words: "Drums in every verse", "Chord changes in every verse", "Chorus" for the section's every draw;
 *     at one appearance, by its name, "Drums in the 2nd verse", "The 2nd verse".
 */
export function targetName(role, times, part, partName, where = null, concern = null) {
    const name = concern === null ? partName : CONCERN_NAMES[concern];
    if (where !== null) return part === null && concern === null ? capitalised(where) : `${name} in ${where}`;
    return part === null && concern === null ? capitalised(sectionWord(role)) : `${name} in ${reachOf(role, times)}`;
}

/** What a take reads as in Changes and its messages: "take 3", "original kept". */
export const takeText = (take) => (take === 0 ? "original kept" : `take ${take}`);

/**
 *     Whether takes read from a link or an entry are some: a list of sections, parts or none, numbers from 0, a part's bar
 *     patterns' letters from A to Z with the bar each was taken at, those of an earlier link with none, the appearance one
 *     is of, those of an earlier link of none, and a section's concern, of none in an earlier link.
 */
export function isTakesRead(takes) {
    return Array.isArray(takes) && takes.every((x) => Number.isInteger(x?.section) && (x.part === null || typeof x.part === "string") && Number.isInteger(x.take) && x.take >= 0
        && (x.concern === undefined || (CONCERNS.includes(x.concern) && x.part === null && x.letter === undefined))
        && (x.part !== null || x.concern !== undefined || x.take > 0) && typeof x.role === "string" && (x.appearance === undefined || isAppearanceRead(x.appearance))
        && (x.letter === undefined || (Number.isInteger(x.letter) && x.letter >= 0 && x.letter < 26 && x.part !== null && x.take > 0 && Number.isInteger(x.bar) && x.bar >= 0)));
}
