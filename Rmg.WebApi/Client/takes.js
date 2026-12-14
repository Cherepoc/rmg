import { capitalised, ROLE_NAMES } from "./order.js";

/**
 *     Your takes (interaction §1, §2): another take of a section's draws, or of a part's in it, each at its address, the
 *     section by its key as the song's view gives it, wherever it plays, and the part by its name, none for the section's
 *     every draw ("Everything"). A take is a number from 1, each its own draw; 0 a part's original kept under its section's
 *     take (Keep the original). One take at most an address. Nothing here asks for a song: the page sends the takes
 *     (takesRequest) and the map shows them.
 */

/** The parts a take of their own is offered for: not the riff's twin, which follows the riff. */
export const hasDice = (part) => part !== "riffTwin";

const isAt = (take, section, part) => take.section === section && take.part === part;

/** The take at an address, undefined for none. */
export const takeAt = (takes, section, part) => takes.find((x) => isAt(x, section, part));

/** The takes in one order, by their section and then their part, the section's every draw first, so that one set of takes asks one way. */
export function canonical(takes) {
    return [...takes].sort((a, b) => a.section - b.section || (a.part === null ? -1 : b.part === null ? 1 : a.part.localeCompare(b.part)));
}

/** The takes with one at an address, in place of any there, kept with its section's role, which names it. */
export const withTake = (takes, section, part, take, role) => canonical([...takes.filter((x) => !isAt(x, section, part)), { section, part, take, role }]);

/** The takes without the one at an address. */
export const withoutTake = (takes, section, part) => takes.filter((x) => !isAt(x, section, part));

/**
 *     What the page sends of its takes (the server's TakeRequest): each by its section, its part and its number, an
 *     original kept that no take of its section covers left out, as it plays the song's own.
 */
export function takesRequest(takes) {
    return canonical(takes)
        .filter((x) => !(x.part !== null && x.take === 0 && takeAt(takes, x.section, null) === undefined))
        .map(({ section, part, take }) => ({ section, part, take }));
}

/**
 *     The state of an address (interaction §1): its own take ("own"), its original kept ("kept", under the section's take
 *     where one covers it), from its section's take ("covered"), or chosen by the song ("song"); with the take's number.
 */
export function stateAt(takes, section, part) {
    const own = takeAt(takes, section, part);
    const whole = part === null ? undefined : takeAt(takes, section, null);
    if (own !== undefined && own.take > 0) return { kind: "own", take: own.take, covering: whole?.take ?? null };
    if (own !== undefined) return { kind: "kept", take: 0, covering: whole?.take ?? null };
    if (whole !== undefined) return { kind: "covered", take: whole.take, covering: whole.take };
    return { kind: "song", take: null, covering: null };
}

/** The next take at an address: the highest it has had, now or in any state of the song's changes, and one more. */
export function nextTake(histories, section, part) {
    const highest = Math.max(0, ...histories.flatMap((takes) => takes.filter((x) => isAt(x, section, part)).map((x) => x.take)));
    return highest + 1;
}

/**
 *     The takes heard at an address, in order, which ‹ and › step through: from its section's take where one covers it,
 *     Original, then every take from 1 to the highest it has had; and where the address is among them now.
 */
export function heardAt(takes, histories, section, part) {
    const state = stateAt(takes, section, part);
    const highest = nextTake(histories, section, part) - 1;
    const list = [];
    if (state.covering !== null) list.push({ kind: "covered", take: state.covering });
    list.push({ kind: "original" });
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

/** A take's target in words: "Drums in every verse", "Chorus" for the section's every draw. */
export function targetName(role, times, part, partName) {
    return part === null ? capitalised(sectionWord(role)) : `${partName} in ${reachOf(role, times)}`;
}

/** What a take reads as in Changes and its messages: "take 3", "original kept". */
export const takeText = (take) => (take === 0 ? "original kept" : `take ${take}`);

/** Whether takes read from a link or an entry are some: a list of sections, parts or none, and numbers from 0. */
export function isTakesRead(takes) {
    return Array.isArray(takes) && takes.every((x) => Number.isInteger(x?.section) && (x.part === null || typeof x.part === "string") && Number.isInteger(x.take) && x.take >= 0
        && (x.part !== null || x.take > 0) && typeof x.role === "string");
}
