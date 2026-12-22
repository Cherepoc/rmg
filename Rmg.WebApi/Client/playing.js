
/**
 *     The playing lanes (daw §5): the engine's own timelines along the song, as the server serves them, a lane for the song
 *     or for one part, each its played value as steps, [seconds, value], the velocity's [seconds, MIDI, sum], and its entry,
 *     its words, its unit and how a point would adjust it (the options' lanes), so that a lane the server adds is drawn and
 *     labelled with no code of the page's. Which of them a song shows unless you say otherwise; their words; and their
 *     drawing, a step line on the lane's own scale held for the song, the adjustment's axis beside it, a velocity's notes as
 *     stems, each a path drawn once.
 */

/** How tall a playing lane is unless you make it taller, and the least and the most it may be, in pixels. */
export const PLAYING_HEIGHT = 40;
export const PLAYING_LOWEST = 40;
export const PLAYING_HIGHEST = 200;

/** How far in from a lane's top and bottom its line reaches, in pixels. */
const MARGIN = 3;

/** How far apart the smallest step a lane serves is drawn at least, in pixels, where the lane's height has room for it (scaleOf). */
export const SMALLEST_STEP = 2;

/** How wide a lane's drawing is in its own units, stretched to the lane's width, so that it is drawn once whatever the scale. */
export const DRAWN_WIDTH = 10000;

/** How near an appearance's edge a step is still at it, in seconds: steps are served to the millisecond. */
export const AT_EDGE = 0.005;

/** A playing lane's key, as Lanes ▾, the lanes grid and the choice kept in this browser name it: "lane:tempo", "lane:velocity:bass". */
export const playingKey = (name, part) => (part === null ? `lane:${name}` : `lane:${name}:${part}`);

/** A playing lane's name and part by its key (playingKey), { name, part }; null for a key that is none. */
export function playingKeyOf(key) {
    const match = /^lane:([^:]+)(?::([^:]+))?$/.exec(key);
    return match === null ? null : { name: match[1], part: match[2] ?? null };
}

/**
 *     The playing lanes a song has, each { key, part, entry, steps, unadjusted, reason, brackets, pairs, noPairs }: every lane its view serves whose
 *     entry the options serve, its steps as it would play without your points where they change it (null elsewhere), the song's, then each of <paramref name="parts" />' in their order, each in the entries' order; a
 *     part's where it is one of them; the swing's entry with its range in this song, in place of its own. Its reason, the song's own, why it takes no points in this song beyond its entry's.
 *     A lane whose entry is not served is left out, said in the console.
 */
export function playingLanes(served, entries, parts) {
    const order = (lane) => (lane.part === null ? -1 : parts.indexOf(lane.part));
    const named = (lane) => entries.findIndex((x) => x.name === lane.name);
    return served
        .filter((lane) => {
            if (named(lane) >= 0) return true;
            console.warn(`The song serves a lane, ${lane.name}, whose entry the server does not: left out.`);
            return false;
        })
        .filter((lane) => lane.part === null || parts.includes(lane.part))
        .map((lane) => ({ key: playingKey(lane.name, lane.part), part: lane.part, entry: { ...entries[named(lane)], ...lane.range }, order: named(lane), steps: lane.steps, unadjusted: lane.unadjusted ?? null, reason: lane.readOnly,
            // why a list in each bracket plays nowhere in this song, as the server leaves it out; null where it plays
            brackets: { intro: lane.intro ?? null, ending: lane.ending ?? null },
            // the swing's: where each pair its points are placed at starts in a bar, of the intro, each appearance and the ending
            // and why a list plays nowhere in an appearance with none
            pairs: lane.pairs ?? null, noPairs: lane.noPairs ?? null }))
        .sort((a, b) => order(a) - order(b) || a.order - b.order);
}

/**
 *     Whether a playing lane takes points in this song: a lane's kind,
 *     not a read-only one (the swing's pair, its lilt, a stroke), and the song gives no reason it does not (a straight
 *     song's swing). Its adjustment's axis is drawn, and a song's that moves inside an appearance shows by default.
 */
export const takesPoints = (lane) => !lane.entry.readOnly && lane.reason == null;

/**
 *     What a playing lane is, as its head's description says it: why it takes no points, the song's reason first ("This song
 *     does not swing."), then its entry's, a read-only kind's; else what it is.
 */
export function laneDescription(lane) {
    const { entry } = lane;
    const help = entry.help === "" ? null : `${entry.help.charAt(0).toUpperCase()}${entry.help.slice(1)}.`;
    const words = entry.readOnly ? [lane.reason, help === null ? null : `Read-only: ${entry.help}.`] : [lane.reason, help];
    return words.filter((x) => x != null && x !== "").join(" ");
}

/** A value of a lane in its unit, to its served decimals, as few as it needs: "122.9 BPM", "57 send", "100%". */
export function laneValueText(entry, value) {
    const number = String(Number(value.toFixed(entry.decimals)));
    if (entry.unit === "") return number;
    return entry.unit.startsWith("%") ? `${number}${entry.unit}` : `${number} ${entry.unit}`;
}

/** The least and the most of a lane's played values, { low, high }; null where it has none. */
export function rangeOf(steps) {
    if (steps.length === 0) return null;
    let [low, high] = [Infinity, -Infinity];
    for (const step of steps) {
        low = Math.min(low, step[1]);
        high = Math.max(high, step[1]);
    }
    return { low, high };
}

/** A lane's range in words, as Lanes ▾ shows a playing lane: "84–120 BPM", or its one value, "57 send"; "no value" where it has none. */
export function rangeText(entry, steps) {
    const range = rangeOf(steps);
    if (range === null) return "no value";
    if (Number(range.low.toFixed(entry.decimals)) === Number(range.high.toFixed(entry.decimals))) return laneValueText(entry, range.low);
    return `${laneValueText({ ...entry, unit: "" }, range.low)}–${laneValueText(entry, range.high)}`;
}

/** The step of a lane in force at a time, the last at or before it; undefined before its first. */
export function stepAt(steps, seconds) {
    let [low, high] = [0, steps.length - 1];
    if (high < 0 || steps[0][0] > seconds + 1e-6) return undefined;
    while (low < high) {
        const middle = (low + high + 1) >> 1;
        if (steps[middle][0] <= seconds + 1e-6) low = middle;
        else high = middle - 1;
    }
    return steps[low];
}

/** A lane's steps within a span, the one in force at its start and those after it to before its end. */
export function stepsWithin(steps, start, end) {
    const first = stepAt(steps, start);
    return [...(first === undefined ? [] : [first]), ...steps.filter((x) => x[0] > start + 1e-6 && x[0] < end - 1e-6)];
}

/** Whether a lane's played value moves inside one of <paramref name="appearances" />, a step strictly inside it, as a ritardando or a fade does. */
export const movesInside = (steps, appearances) => appearances.some((a) => steps.some(([at]) => at > a.start + AT_EDGE && at < a.end - AT_EDGE));

/**
 *     The playing lanes a song shows unless you say otherwise, by their keys (daw §5, Which are shown): a lane with points of
 *     yours (<paramref name="points" />), one whose value entry you have overridden (<paramref name="sets" />, its choice, a
 *     part's lane at its part), and a song's lane that takes points (takesPoints) whose played value moves inside one
 *     of <paramref name="appearances" />, the song's order without its tail, a tempo's ramp or a fade.
 */
export function defaultPlaying(lanes, appearances, sets, points) {
    const isOverridden = (lane) => {
        const choice = lane.entry.valueEntry;
        return choice !== null && sets.some((x) => x.choice === choice && (lane.part === null || x.option === lane.part));
    };
    const hasPoints = (lane) => points.some((x) => x.lane === lane.key);
    const isMoving = (lane) => lane.part === null && takesPoints(lane) && movesInside(lane.steps, appearances);
    return new Set(lanes.filter((lane) => hasPoints(lane) || isOverridden(lane) || isMoving(lane)).map((x) => x.key));
}

/** The smallest step a lane's played value takes, between one step and the next that differs from it; null where it never moves. */
export function smallestStep(steps) {
    let smallest = null;
    for (let i = 1; i < steps.length; i++) {
        const step = Math.abs(steps[i][1] - steps[i - 1][1]);
        if (step > 1e-9 && (smallest === null || step < smallest)) smallest = step;
    }
    return smallest;
}

/**
 *     A lane's scale, { low, high }, on a lane <paramref name="height" /> pixels tall, held for the song: its played values',
 *     and <paramref name="others" />' drawn on it (a velocity's notes), padded a tenth of their range either way, less where
 *     that would draw its smallest step closer than SMALLEST_STEP pixels, none where even its range alone does (a lane too
 *     short for it, its smallest step as far apart as its height allows); a unit either way of a value that never moves, so
 *     that the line sits in its middle. The unadjusted steps, which points move the played line off, are among the others.
 */
export function scaleOf(steps, others, height) {
    const range = rangeOf([...steps, ...others.map((x) => [0, x])]);
    if (range === null) return { low: -1, high: 1 };
    const spread = range.high - range.low;
    if (spread < 1e-9) return { low: range.low - 1, high: range.high + 1 };
    const smallest = smallestStep(steps);
    const widest = smallest === null ? Infinity : (smallest * (height - 2 * MARGIN)) / SMALLEST_STEP;
    const pad = Math.max(Math.min(spread / 10, (widest - spread) / 2), 0);
    return { low: range.low - pad, high: range.high + pad };
}

/** How many quarter notes play between two times in the song, by its Tempo lane's steps, [seconds, BPM]; one before its first step fails. */
export function quartersBetween(tempo, start, end) {
    let [quarters, at] = [0, start];
    while (at < end - 1e-9) {
        const step = tempoAt(tempo, at);
        const to = Math.min(tempo.find((x) => x[0] > at + 1e-6)?.[0] ?? Infinity, end);
        quarters += ((to - at) * step[1]) / 60;
        at = to;
    }
    return quarters;
}

/** The time <paramref name="quarters" /> quarter notes after <paramref name="start" />, by the song's Tempo lane's steps (quartersBetween). */
export function timeAfterQuarters(tempo, start, quarters) {
    let [left, at] = [quarters, start];
    for (;;) {
        const step = tempoAt(tempo, at);
        const next = tempo.find((x) => x[0] > at + 1e-6)?.[0] ?? Infinity;
        const span = ((next - at) * step[1]) / 60;
        if (left <= span) return at + (left * 60) / step[1];
        left -= span;
        at = next;
    }
}

/** The Tempo lane's step in force at a time, which it must have. */
function tempoAt(tempo, seconds) {
    const step = stepAt(tempo, seconds);
    if (step === undefined) throw new Error(`The song's Tempo lane has no value at ${seconds} s.`);
    return step;
}

/** Where a value is drawn on a lane <paramref name="height" /> pixels tall at a scale, from its top, in pixels. */
export const yOf = ({ low, high }, height, value) => MARGIN + (1 - (value - low) / (high - low)) * (height - 2 * MARGIN);

/**
 *     Where an adjustment of a lane is drawn on its axis (daw §5, The points), from its top, in pixels: none or ×1 at its
 *     middle, the least and the most it may adjust at its edges, a multiplicative lane's on a logarithmic axis; null for a
 *     lane of a read-only kind, which has none.
 */
export function adjustmentY(entry, height, value) {
    if (entry.join == null) return null;
    const at = (x) => (entry.join === "multiply" ? Math.log(x) : x);
    return MARGIN + ((at(entry.most) - at(Math.min(Math.max(value, entry.least), entry.most))) / (at(entry.most) - at(entry.least))) * (height - 2 * MARGIN);
}

/**
 *     A lane's played line as a path, in its drawing's units (DRAWN_WIDTH across the song's <paramref name="seconds" />,
 *     pixels down): each step held to the next and stepping there, a run of steps no farther apart than a 16th (a glide,
 *     rubato) drawn as a line through them, the last held to the song's end. <paramref name="sixteenth" /> gives a 16th's
 *     length in seconds at a time.
 */
export function linePath(steps, scale, height, seconds, sixteenth) {
    const x = (time) => ((DRAWN_WIDTH * time) / seconds).toFixed(1);
    const y = (value) => yOf(scale, height, value).toFixed(1);
    if (steps.length === 0) return "";
    let path = `M${x(steps[0][0])} ${y(steps[0][1])}`;
    for (let i = 1; i < steps.length; i++) {
        const [at, value] = steps[i];
        const before = steps[i - 1][0];
        path += at - before <= sixteenth(before) + 1e-3 ? `L${x(at)} ${y(value)}` : `H${x(at)}V${y(value)}`;
    }
    return `${path}H${x(seconds)}`;
}

/** A velocity's notes as stems, each { start, velocity } a line up from the lane's foot to its MIDI velocity, at the lane's scale, as one path. */
export function stemsPath(notes, scale, height, seconds) {
    const foot = (height - MARGIN).toFixed(1);
    return notes.map((x) => `M${((DRAWN_WIDTH * x.start) / seconds).toFixed(1)} ${foot}V${yOf(scale, height, x.velocity).toFixed(1)}`).join("");
}

/** An adjustment that changes nothing: ×1 on a lane that multiplies, else none. */
export const neutralOf = (entry) => (entry.join === "multiply" ? 1 : 0);

/** How many decimals a lane's step is written to, which its points' adjustments are rounded to: 2 for 0.05, none for 1. */
const stepDecimals = (entry) => (String(entry.step).split(".")[1] ?? "").length;

/**
 *     The adjustment drawn at a height on a lane's axis (adjustmentY), from its top, in pixels: held to the least and the
 *     most, rounded to its step's decimals, or with <paramref name="isStepped" /> to a whole number of its steps (Ctrl or Cmd).
 */
export function adjustmentAtY(entry, height, y, isStepped) {
    const at = (x) => (entry.join === "multiply" ? Math.log(x) : x);
    const share = Math.min(Math.max((y - MARGIN) / (height - 2 * MARGIN), 0), 1);
    const along = at(entry.most) - share * (at(entry.most) - at(entry.least));
    return roundedAdjustment(entry, entry.join === "multiply" ? Math.exp(along) : along, isStepped);
}

/** An adjustment held to a lane's least and most and rounded to its step's decimals, or a whole number of its steps. */
export function roundedAdjustment(entry, value, isStepped = false) {
    const rounded = isStepped ? Math.round(value / entry.step) * entry.step : value;
    return Math.min(Math.max(Number(rounded.toFixed(stepDecimals(entry))), entry.least), entry.most);
}

/** An adjustment in words: a lane that multiplies its factor, "×0.90", to its step's decimals; one that adds signed, "+0.3", "-5". */
export function adjustmentText(entry, value) {
    if (entry.join === "multiply") return `×${value.toFixed(stepDecimals(entry))}`;
    const number = String(Number(value.toFixed(stepDecimals(entry))));
    return value > 0 || number === "0" ? `+${number}` : number;
}

/**
 *     The adjustment a list's points make at a time in their appearance (daw §5, How long it holds): none or ×1 from its
 *     start, each point held to the next, a glide reaching its point in a straight line on the lane's axis from the point
 *     before or the start; <paramref name="points" /> each { at, value, glide }, in order, at their times.
 */
export function adjustmentAt(entry, start, points, seconds) {
    let [from, value] = [start, neutralOf(entry)];
    for (const point of points) {
        if (seconds < point.at - 1e-6) {
            if (!point.glide || point.at - from < 1e-6) return value;
            const share = (seconds - from) / (point.at - from);
            return entry.join === "multiply" ? value * (point.value / value) ** share : value + (point.value - value) * share;
        }
        [from, value] = [point.at, point.value];
    }
    return value;
}

/**
 *     The points' adjustment along a lane as one path, in its drawing's units (DRAWN_WIDTH across the song's
 *     <paramref name="seconds" />, pixels down on its axis, adjustmentY): in each of <paramref name="spans" />, { start, end,
 *     points }, from none at its start, a hold flat to its point and stepping there, a glide a slope to it, the last held to
 *     the span's end and none again from there.
 */
export function pointsPath(entry, spans, height, seconds) {
    const x = (time) => ((DRAWN_WIDTH * time) / seconds).toFixed(1);
    const y = (value) => adjustmentY(entry, height, value).toFixed(1);
    return spans.filter((span) => span.points.length > 0).map(({ start, end, points }) => {
        let path = `M${x(start)} ${y(neutralOf(entry))}`;
        for (const point of points) path += point.glide ? `L${x(point.at)} ${y(point.value)}` : `H${x(point.at)}V${y(point.value)}`;
        return `${path}H${x(end)}V${y(neutralOf(entry))}`;
    }).join("");
}
