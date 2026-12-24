/**
 *     The notes of a song as its file plays them, which the map draws in its cells: every note of every track, its channel,
 *     its pitch, how hard it is struck and when it starts and ends, in seconds by the tempos the first track sets, as
 *     harmony.js reads the markers beside them.
 */

const TEMPO = 0x51;

/** How many bytes follow a channel message's status, by its kind (the status's high four bits). */
const DATA_LENGTHS = { 0x8: 2, 0x9: 2, 0xa: 2, 0xb: 2, 0xc: 1, 0xd: 1, 0xe: 2 };

/**
 *     Every note of a MIDI file, in the order they start: its channel, from 0, its pitch, its velocity, from 1 to 127, and
 *     its start and end in seconds; none where the file is not one. A note never let go of ends where its track does.
 */
export function readNotes(buffer) {
    const bytes = new Uint8Array(buffer);
    const text = (at) => String.fromCharCode(...bytes.subarray(at, at + 4));
    if (bytes.length < 14 || text(0) !== "MThd") return [];
    const ticksPerBeat = (bytes[12] << 8) | bytes[13];
    // a file timed in frames a second rather than beats is none the page writes
    if (ticksPerBeat === 0 || (ticksPerBeat & 0x8000) !== 0) return [];
    const word = (at) => ((bytes[at] << 24) | (bytes[at + 1] << 16) | (bytes[at + 2] << 8) | bytes[at + 3]) >>> 0;

    // every track's events, in ticks; the tempos counted together, as any track may set one, though the first does
    const tempos = [];
    const struck = [];
    let at = 8 + word(4);
    while (at + 8 <= bytes.length) {
        const length = word(at + 4);
        if (text(at) === "MTrk") readTrack(bytes, at + 8, Math.min(at + 8 + length, bytes.length), tempos, struck);
        at += 8 + length;
    }

    const { secondsOf } = tempoMap(tempos, ticksPerBeat);
    struck.sort((x, y) => x.start - y.start);
    return struck.map((x) => ({ channel: x.channel, pitch: x.pitch, velocity: x.velocity, start: secondsOf(x.start), end: secondsOf(x.end) }));
}

/**
 *     Ticks as seconds and seconds as ticks, by the tempos a file sets (each its tick and its microseconds a beat, in any
 *     order), a beat half a second until one is set and a tempo set again at the same tick taking the place of the one
 *     before; which the notes are read by, and a range of a file cut (midi-filter.js).
 */
export function tempoMap(tempos, ticksPerBeat) {
    const marks = [{ ticks: 0, seconds: 0, secondsPerTick: 0.5 / ticksPerBeat }];
    for (const tempo of [...tempos].sort((x, y) => x.ticks - y.ticks)) {
        const last = marks[marks.length - 1];
        const seconds = last.seconds + (tempo.ticks - last.ticks) * last.secondsPerTick;
        const mark = { ticks: tempo.ticks, seconds, secondsPerTick: tempo.microseconds / 1e6 / ticksPerBeat };
        if (last.ticks === tempo.ticks) marks[marks.length - 1] = mark;
        else marks.push(mark);
    }
    let mark = 0;
    const secondsOf = (ticks) => {
        // asked in order mostly, so the search goes on from the last mark, and back where it must
        while (mark > 0 && marks[mark].ticks > ticks) mark--;
        while (mark + 1 < marks.length && marks[mark + 1].ticks <= ticks) mark++;
        return marks[mark].seconds + (ticks - marks[mark].ticks) * marks[mark].secondsPerTick;
    };
    const ticksOf = (seconds) => {
        let at = marks.length - 1;
        while (at > 0 && marks[at].seconds > seconds) at--;
        return marks[at].ticks + (seconds - marks[at].seconds) / marks[at].secondsPerTick;
    };
    return { secondsOf, ticksOf };
}

/** A track's notes and tempos, in ticks, from its events between two places in the file. */
function readTrack(bytes, at, end, tempos, struck) {
    const number = () => {
        let value = 0;
        let byte;
        do {
            byte = bytes[at++];
            value = value * 128 + (byte & 0x7f);
        } while (byte & 0x80 && at < end);
        return value;
    };

    // the notes sounding, by their channel and pitch, a note struck again before it was let go of ending the one before
    const sounding = new Map();
    const letGo = (key, ticks) => {
        const note = sounding.get(key);
        if (note === undefined) return;
        note.end = ticks;
        sounding.delete(key);
    };
    let ticks = 0;
    let running = 0;
    while (at < end) {
        ticks += number();
        let status = bytes[at];
        // a channel message's data straight after the delta, its status the one before it, running
        if (status < 0x80) status = running;
        else at++;
        if (status === 0xff) {
            const type = bytes[at++];
            const length = number();
            if (type === TEMPO && length >= 3) tempos.push({ ticks, microseconds: (bytes[at] << 16) | (bytes[at + 1] << 8) | bytes[at + 2] });
            at += length;
            continue;
        }
        if (status === 0xf0 || status === 0xf7) {
            // its length read first, as reading it moves the place
            const length = number();
            at += length;
            continue;
        }
        const kind = status >> 4;
        const length = DATA_LENGTHS[kind];
        // a byte no message starts with is no file the page reads further
        if (length === undefined) break;
        running = status;
        const channel = status & 0x0f;
        const [pitch, velocity] = [bytes[at], bytes[at + 1]];
        at += length;
        const key = channel * 128 + pitch;
        if (kind === 0x9 && velocity > 0) {
            letGo(key, ticks);
            const note = { channel, pitch, velocity, start: ticks, end: ticks };
            sounding.set(key, note);
            struck.push(note);
        } else if (kind === 0x8 || kind === 0x9) {
            letGo(key, ticks);
        }
    }
    for (const key of [...sounding.keys()]) letGo(key, ticks);
}
