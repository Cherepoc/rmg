/**
 *     Your order (interaction §6): the song's order as you changed it, kept as the form the song drew, its base, and your
 *     changes to it in the order made, each naming appearances by what they are, their identity: the place in the base of
 *     the section's appearance, and 0 for it, more for another of it you added. The order played is the base's with the
 *     changes applied in turn; one that names an appearance gone is not applied. Nothing here asks for a song: the page
 *     sends the order (formRequest) and the map shows it.
 */

/** A section's role in words, as a name says it mid-sentence. */
export const ROLE_NAMES = {
    free: "section", verse: "verse", preChorus: "pre-chorus", chorus: "chorus", bridge: "bridge", intro: "intro", outro: "outro", postChorus: "post-chorus",
};

/** 1st, 2nd, 3rd, 4th…, 11th, 12th, 13th, 21st. */
export function ordinal(n) {
    const tens = n % 100;
    const suffix = tens >= 11 && tens <= 13 ? "th" : ["th", "st", "nd", "rd"][n % 10] ?? "th";
    return `${n}${suffix}`;
}

export const capitalised = (text) => `${text[0].toUpperCase()}${text.slice(1)}`;

/** An identity as a key, "2.0". */
export const keyOf = ({ base, copy }) => `${base}.${copy}`;

const isSame = (a, b) => a.base === b.base && a.copy === b.copy;

/**
 *     An appearance's identity in a song's view: the place in its form of its section's ordinal-th appearance, and its
 *     copy; null for one of the song's tail, past its order (the last section played again, or its fade).
 */
export function identityOf(form, appearance) {
    let seen = -1;
    for (const [index, id] of form.sectionIds.entries()) if (id === appearance.id && ++seen === appearance.ordinal) return { base: index, copy: appearance.copy };
    return null;
}

/** The base a song's view gives an order: its form as drawn, echoed as it came, and the intro it drew, which names its row. */
export function baseOf(view) {
    return { sectionIds: [...view.form.sectionIds], roles: { ...view.form.roles }, pass: view.form.pass, intro: view.intro.kind };
}

/** A form of your own on a song's view, with no change yet: its base, and the plays' lean, which keeps its sections' passes. */
export const startForm = (view) => ({ base: baseOf(view), playsLean: view.playsLean, changes: [] });

/** A form with nothing of yours left in it, none: the song's own order. */
export const normalised = (form) => (form === null || (form.changes.length === 0 && form.intro !== false && form.lastRepeat !== false) ? null : form);

/** An identity's role, by its section in the base. */
export const roleOf = (base, id) => base.roles[String(base.sectionIds[id.base])];

/** An appearance's name as the song made it: "the 2nd chorus", "the bridge"; one you added "another 1st chorus", a second "another 1st chorus (2)". */
export function nameOf(base, id) {
    const role = roleOf(base, id);
    const word = ROLE_NAMES[role] ?? role;
    const same = base.sectionIds.map((_, index) => index).filter((index) => roleOf(base, { base: index }) === role);
    const n = same.indexOf(id.base) + 1;
    const plain = same.length === 1 ? `${word}` : `${ordinal(n)} ${word}`;
    if (id.copy === 0) return `the ${plain}`;
    return `another ${plain}${id.copy > 1 ? ` (${id.copy})` : ""}`;
}

/**
 *     The order a form plays: the base's, its changes applied in turn; the appearances dropped, each after the one it
 *     followed when it was, which a ghost is drawn after; and the changes not applied, by their place among the changes,
 *     with the reason.
 */
export function rebuild(form) {
    const order = form.base.sectionIds.map((_, index) => ({ base: index, copy: 0 }));
    const ghosts = [];
    const notApplied = [];
    const at = (id) => order.findIndex((x) => isSame(x, id));
    const dropped = (id) => form.changes.some((x) => x.kind === "drop" && isSame(x.id, id));
    const goneReason = (id) => (id.copy > 0 ? `that added ${ROLE_NAMES[roleOf(form.base, id)] ?? "section"} was removed` : dropped(id) ? "its appearance was dropped" : "its appearance is gone");
    const placeOf = (before) => (before === "end" ? order.length : at(before));
    form.changes.forEach((change, index) => {
        if (change.kind === "drop") {
            const i = at(change.id);
            if (i < 0) notApplied.push({ index, reason: goneReason(change.id) });
            else if (order.length === 1) notApplied.push({ index, reason: "a song needs one section" });
            else {
                ghosts.push({ id: change.id, after: i > 0 ? order[i - 1] : null });
                order.splice(i, 1);
            }
        } else if (change.kind === "move") {
            const i = at(change.id);
            if (i < 0) {
                notApplied.push({ index, reason: goneReason(change.id) });
                return;
            }
            order.splice(i, 1);
            const j = placeOf(change.before);
            if (j < 0) {
                order.splice(i, 0, change.id);
                notApplied.push({ index, reason: goneReason(change.before) });
            } else order.splice(j, 0, change.id);
        } else if (change.kind === "another") {
            const id = { base: change.source.base, copy: change.copy };
            const j = placeOf(change.before);
            if (at(id) >= 0) notApplied.push({ index, reason: "it plays already" });
            else if (j < 0) notApplied.push({ index, reason: goneReason(change.before) });
            else order.splice(j, 0, id);
        }
    });
    return { order, ghosts: ghosts.filter((x) => at(x.id) < 0), notApplied };
}

/** The lane's items in their order: the order's appearances, each followed by the ghosts of those dropped after it, the first's ghosts first. */
export function laneOf(form) {
    const { order, ghosts } = rebuild(form);
    const items = [];
    const placed = new Set();
    const ghostsAfter = (after) => {
        for (const ghost of ghosts) {
            const key = keyOf(ghost.id);
            if (placed.has(key) || (after === null ? ghost.after !== null : ghost.after === null || keyOf(ghost.after) !== after)) continue;
            placed.add(key);
            items.push({ id: ghost.id, isGhost: true });
            ghostsAfter(key);
        }
    };
    ghostsAfter(null);
    for (const id of order) {
        items.push({ id, isGhost: false });
        ghostsAfter(keyOf(id));
    }
    // one whose appearance before it is neither playing nor dropped, last
    for (const ghost of ghosts) if (!placed.has(keyOf(ghost.id))) items.push({ id: ghost.id, isGhost: true });
    return items;
}

const withChanges = (form, changes) => ({ ...form, changes });

/** The appearance dropped; one you added taken out with every change that names it. */
export function drop(form, id) {
    if (id.copy > 0) return removeAdded(form, id);
    return withChanges(form, [...form.changes, { kind: "drop", id }]);
}

/** A dropped appearance put back: its drop taken out. */
export const putBack = (form, id) => withChanges(form, form.changes.filter((x) => !(x.kind === "drop" && isSame(x.id, id))));

/** Whether a change names an appearance: as the one it changes, the one it copies, or the one it goes before. */
function names(change, id) {
    const added = change.kind === "another" ? { base: change.source.base, copy: change.copy } : null;
    return (change.id !== undefined && isSame(change.id, id)) || (added !== null && isSame(added, id)) || (change.before !== undefined && change.before !== "end" && isSame(change.before, id));
}

/** An appearance you added taken out, with every change that names it. */
export function removeAdded(form, id) {
    return withChanges(form, form.changes.filter((x) => !names(x, id)));
}

/**
 *     An appearance moved to a place among the others that play, from 0: its move the last of the changes, any earlier
 *     move of it taken out, and none where the rest of the order puts it there already.
 */
export function move(form, id, place) {
    const { order } = rebuild(form);
    const wanted = order.filter((x) => !isSame(x, id));
    wanted.splice(place, 0, id);
    const others = form.changes.filter((x) => !(x.kind === "move" && isSame(x.id, id)));
    const isWanted = (changes) => rebuild(withChanges(form, changes)).order.every((x, i) => isSame(x, wanted[i]));
    if (isWanted(others)) return withChanges(form, others);
    const after = wanted.indexOf(id) + 1;
    const moved = { kind: "move", id, before: after < wanted.length ? wanted[after] : "end" };
    const last = [...others, moved];
    if (isWanted(last)) return withChanges(form, last);
    // where an appearance was added before it while it was moved, its move kept in its place among the changes
    const earlier = form.changes.findIndex((x) => x.kind === "move" && isSame(x.id, id));
    if (earlier >= 0) {
        const inPlace = form.changes.map((x, i) => (i === earlier ? moved : x));
        if (isWanted(inPlace)) return withChanges(form, inPlace);
    }
    return withChanges(form, last);
}

/** Another of an appearance, put right after it, its copy one no change of the section has used; and its identity. */
export function addAnother(form, id) {
    const { order } = rebuild(form);
    const copies = [0, ...form.changes.filter((x) => x.kind === "another" && x.source.base === id.base).map((x) => x.copy), ...order.filter((x) => x.base === id.base).map((x) => x.copy)];
    const copy = Math.max(...copies) + 1;
    const after = order.findIndex((x) => isSame(x, id)) + 1;
    const change = { kind: "another", source: { base: id.base, copy: 0 }, copy, before: after < order.length ? order[after] : "end" };
    return { form: withChanges(form, [...form.changes, change]), id: { base: id.base, copy } };
}

/** One change taken out, by its place among them; one that added an appearance takes out every change that names it, which it says. */
export function removeChange(form, index) {
    const change = form.changes[index];
    if (change.kind !== "another") return { form: withChanges(form, form.changes.filter((_, i) => i !== index)), removed: [] };
    const id = { base: change.source.base, copy: change.copy };
    const removed = form.changes.filter((x, i) => i !== index && names(x, id)).map((x) => lineOf(form.base, x));
    return { form: removeAdded(form, id), removed };
}

/** A change in words, as Changes lists it: "dropped the 2nd verse", "moved the bridge: now before the 2nd chorus". */
export function lineOf(base, change) {
    if (change.kind === "drop") return `dropped ${nameOf(base, change.id)}`;
    if (change.kind === "another") return `added ${nameOf(base, { base: change.source.base, copy: change.copy })}`;
    return `moved ${nameOf(base, change.id)}: ${change.before === "end" ? "now last" : `now before ${nameOf(base, change.before)}`}`;
}

/** The order in words, by its roles, one you added saying so: "Verse, Chorus, Chorus (another), Bridge". */
export function orderText(form) {
    return rebuild(form).order.map((id) => `${capitalised(ROLE_NAMES[roleOf(form.base, id)] ?? "section")}${id.copy > 0 ? " (another)" : ""}`).join(", ");
}

/**
 *     What the page sends for a form (the server's GivenForm): the base echoed, the order played, none for sections kept (a
 *     form of no change, the intro and the last repeat as drawn), the plays' lean, and the intro and the last repeat where
 *     they are off.
 */
export function formRequest(form) {
    const { order } = rebuild(form);
    const isKept = form.changes.length === 0 && form.intro !== false && form.lastRepeat !== false;
    return {
        form: { sectionIds: form.base.sectionIds, roles: form.base.roles, pass: form.base.pass, ...(isKept ? {} : { order: order.map(({ base, copy }) => ({ base, copy })) }) },
        playsLean: form.playsLean,
        ...(form.intro === false ? { intro: false } : {}),
        ...(form.lastRepeat === false ? { lastRepeat: false } : {}),
    };
}

/**
 *     Where a time of one song is in another made from it: the same appearance, by its identity, at the same bar of it and
 *     the same place in that bar, so that a change of its tempo keeps the time on its beat; where that was dropped, the bar
 *     before the join; else the same share of its length.
 */
export function placeAcross(before, after, seconds) {
    const tagged = (view) => view.appearances.map((x) => ({ x, key: identityOf(view.form, x) === null ? `tail.${x.ordinal}.${x.copy}` : keyOf(identityOf(view.form, x)) }));
    const old = tagged(before);
    const now = tagged(after);
    const index = old.findIndex(({ x }) => seconds >= x.start && seconds < x.end);
    if (index >= 0) {
        const same = now.find((y) => y.key === old[index].key);
        if (same !== undefined) {
            const from = barOf(before, old[index].x, seconds);
            const bar = Math.max(Math.min(from.bar, same.x.barCount - 1), 0);
            const { start, end } = barSpan(after, same.x, bar);
            return Math.min(start + from.share * (end - start), same.x.end - 0.01);
        }
        const next = old.slice(index + 1).map((y) => now.find((z) => z.key === y.key)).find((y) => y !== undefined);
        if (next !== undefined) return barBefore(after, next.x.start);
    }
    return before.seconds > 0 ? (seconds / before.seconds) * after.seconds : 0;
}

/** Where a bar of an appearance starts and ends, in seconds, by its place in the appearance, the last ending where it does. */
export function barSpan(view, appearance, bar) {
    const start = view.bars[appearance.firstBar + bar];
    return { start, end: bar + 1 < appearance.barCount ? view.bars[appearance.firstBar + bar + 1] : appearance.end };
}

/** Which bar of an appearance a time is in, by its place in the appearance, and how far into that bar, as a share of it. */
function barOf(view, appearance, seconds) {
    let bar = 0;
    while (bar + 1 < appearance.barCount && view.bars[appearance.firstBar + bar + 1] <= seconds + 1e-6) bar++;
    const { start, end } = barSpan(view, appearance, bar);
    return { bar, share: end > start ? Math.min(Math.max((seconds - start) / (end - start), 0), 1) : 0 };
}

/** The start of the bar before a time of a song, the song's start where none is. */
export function barBefore(view, seconds) {
    return view.bars.filter((x) => x < seconds - 1e-6).at(-1) ?? 0;
}
