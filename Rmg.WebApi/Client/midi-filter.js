import { tempoMap } from "./notes.js";

/**
 *     A song's file written again: with some of its channels alone, over the whole song or one appearance, which a part's
 *     exports are (map.js), or with a part's programs changed, as a mix's instrument plays (app.js). Every track's events
 *     read, the events kept, or changed, written again as a format-1 file at the same ticks a beat, each event's delta
 *     counted again from the events kept and no running status.
 */

/** How many bytes follow a channel message's status, by its kind (the status's high four bits). */
const DATA_LENGTHS = { 0x8: 2, 0x9: 2, 0xa: 2, 0xb: 2, 0xc: 1, 0xd: 1, 0xe: 2 };

const [TEMPO, END_OF_TRACK] = [0x51, 0x2f];

/** The controllers of a registered or other parameter: its data entry, coarse and fine, its steps, and its number's. */
const PARAMETER_CONTROLLERS = new Set([6, 38, 96, 97, 98, 99, 100, 101]);

/** The meta events that set what holds until the next of their kind: a track's and an instrument's name, the tempo, a time and a key signature. */
const STATE_METAS = new Set([0x03, 0x04, TEMPO, 0x58, 0x59]);

/**
 *     The file of <paramref name="buffer" /> with only the channels of <paramref name="channels" /> (a set of channels from
 *     0) playing: its first track, the conductor's, whole but for the channel events of the others, and every other track
 *     that plays on one of them or holds no channel event at all. Null where the buffer is not a MIDI file.
 */
export function keepChannels(buffer, channels) {
    const tracks = readTracks(buffer);
    if (tracks === null) return null;
    return writeFile(tracksOf(tracks, channels), tracks.division);
}

/**
 *     The file of <paramref name="buffer" /> with only the channels of <paramref name="channels" /> playing, as keepChannels
 *     keeps them, from <paramref name="from" /> to <paramref name="to" /> seconds, which a part in one appearance's export
 *     is (map.js): moved to start at tick 0, the notes struck from <paramref name="ahead" /> seconds before the start up to
 *     as long before the end, as the map counts a note its timing plays ahead as its appearance's, one struck before the
 *     start moved whole to 0 (cut short where its key is struck again sooner) and one sounding at the end let go of there,
 *     every track ending there. The state in force at
 *     the start comes at tick 0: the last tempo, time and key signature, track and instrument name before it, the system
 *     messages and each channel's parameters (its registered and other parameters' controllers, in order), and each
 *     channel's last program, other controllers and pitch bend; every other event outside the range left out. Null where
 *     the buffer is not a MIDI file.
 */
export function keepRange(buffer, channels, from, to, ahead) {
    const tracks = readTracks(buffer);
    if (tracks === null) return null;
    const ticksPerBeat = (tracks.division[0] << 8) | tracks.division[1];
    if (ticksPerBeat === 0 || (ticksPerBeat & 0x8000) !== 0) return null;

    const tempos = tracks.events.flat().filter((x) => x.channel === null && x.data[0] === 0xff && x.data[1] === TEMPO && x.data[2] >= 3)
        .map((x) => ({ ticks: x.ticks, microseconds: (x.data[3] << 16) | (x.data[4] << 8) | x.data[5] }));
    const { secondsOf, ticksOf } = tempoMap(tempos, ticksPerBeat);
    const [start, end] = [Math.round(ticksOf(from)), Math.round(ticksOf(to))];
    // every event's tick in the range's, what comes before it at its start and the notes cut at its end
    const at = (ticks) => Math.min(Math.max(ticks, start), end) - start;

    const kept = tracksOf(tracks, channels).map((events) => {
        // the state at the start: the last of each kind of event that sets one, by its channel and controller
        const lastOf = new Map();
        events.forEach((x, i) => {
            const key = stateKey(x, i);
            if (x.ticks < start && key !== null) lastOf.set(key, i);
        });
        const out = [];
        // the notes kept sounding, by their channel and pitch, each with how far it is moved later to start at the start
        const sounding = new Map();
        // and each key's last let go of, which a note struck ahead and moved may have let go of after the key's next note starts
        const lastOff = new Map();
        const off = (key, event) => {
            out.push(event);
            lastOff.set(key, event);
        };
        const letGo = (key, ticks) => off(key, { ticks: at(ticks + sounding.get(key)), channel: Math.floor(key / 128), data: Uint8Array.of(0x80 | Math.floor(key / 128), key % 128, 0) });
        events.forEach((x, i) => {
            const kind = x.channel === null ? null : x.data[0] >> 4;
            if (kind === 0x9 || kind === 0x8) {
                const key = x.channel * 128 + x.data[1];
                const lead = sounding.get(key);
                if (kind === 0x9 && x.data[2] > 0) {
                    const seconds = secondsOf(x.ticks);
                    const isKept = seconds >= from - ahead && seconds < to - ahead;
                    // a kept note struck again by one left out let go of there, as a note struck again ends the one before
                    if (lead !== undefined && !isKept) letGo(key, x.ticks);
                    sounding.delete(key);
                    if (!isKept) return;
                    sounding.set(key, Math.max(start - x.ticks, 0));
                    const ticks = at(x.ticks);
                    // the key let go of before it is struck again, a note moved cut short there
                    const before = lastOff.get(key);
                    if (before !== undefined && before.ticks > ticks) before.ticks = ticks;
                    out.push({ ...x, ticks });
                } else if (lead !== undefined) {
                    off(key, { ...x, ticks: at(x.ticks + lead) });
                    sounding.delete(key);
                }
                return;
            }
            // the track ends at the range's end, below
            if (x.channel === null && x.data[0] === 0xff && x.data[1] === END_OF_TRACK) return;
            const key = stateKey(x, i);
            if (x.ticks < start ? key !== null && lastOf.get(key) === i : x.ticks < end) out.push({ ...x, ticks: at(x.ticks) });
        });
        // a note never let go of ends where its track does, or the range
        const last = events.length === 0 ? 0 : events[events.length - 1].ticks;
        for (const key of [...sounding.keys()]) letGo(key, last);
        // a note struck ahead moved later, among what follows it
        out.sort((x, y) => x.ticks - y.ticks);
        out.push({ ticks: end - start, channel: null, data: Uint8Array.of(0xff, END_OF_TRACK, 0) });
        return out;
    });
    return writeFile(kept, tracks.division);
}

/**
 *     The tracks keepChannels keeps of a file's: its first track, the conductor's, whole but for the channel events of the
 *     others, and every other track that plays on one of <paramref name="channels" /> or holds no channel event at all.
 */
function tracksOf(tracks, channels) {
    return tracks.events
        .filter((events, i) => i === 0 || events.every((x) => x.channel === null) || events.some((x) => x.channel !== null && channels.has(x.channel)))
        .map((events) => events.filter((x) => x.channel === null || channels.has(x.channel)));
}

/**
 *     What an event sets the state of, which the last of before a range carries into it: a channel's program, controller or
 *     pitch bend, the tempo, a time or key signature, a track's or instrument's name; a system message and a parameter's
 *     controller each its own, so that every one is carried; null for any other.
 */
function stateKey(event, index) {
    const [status, first] = event.data;
    if (event.channel !== null) {
        const kind = status >> 4;
        // a parameter's controllers carried each, in order, as they select a parameter, set it and select none again
        if (kind === 0xb && PARAMETER_CONTROLLERS.has(first)) return `${event.channel}:${kind}:${first}:${index}`;
        return kind === 0xb ? `${event.channel}:${kind}:${first}` : kind === 0xc || kind === 0xe ? `${event.channel}:${kind}` : null;
    }
    if (status === 0xf0 || status === 0xf7) return `system:${index}`;
    return STATE_METAS.has(first) ? `meta:${first}` : null;
}

/**
 *     The file of <paramref name="buffer" /> with its channels' programs changed as <paramref name="programs" /> says: a map
 *     from a channel to the programs it plays another in place of (from, a set) and that other (to), as a part's instrument
 *     given plays in place of its own and its colours (the report's sounds), every other program change as it is. Null where
 *     the buffer is not a MIDI file.
 */
export function mapPrograms(buffer, programs) {
    const tracks = readTracks(buffer);
    if (tracks === null) return null;

    const mapped = tracks.events.map((events) => events.map((x) => {
        const map = x.channel === null || x.data[0] >> 4 !== 0xc ? undefined : programs.get(x.channel);
        return map === undefined || !map.from.has(x.data[1]) ? x : { ...x, data: Uint8Array.of(x.data[0], map.to) };
    }));
    return writeFile(mapped, tracks.division);
}

/** A file's tracks' events, each track's read whole, and its ticks a beat; null where the buffer is not a MIDI file. */
function readTracks(buffer) {
    const bytes = new Uint8Array(buffer);
    const text = (at) => String.fromCharCode(...bytes.subarray(at, at + 4));
    if (bytes.length < 14 || text(0) !== "MThd") return null;
    const word = (at) => ((bytes[at] << 24) | (bytes[at + 1] << 16) | (bytes[at + 2] << 8) | bytes[at + 3]) >>> 0;

    const events = [];
    let at = 8 + word(4);
    while (at + 8 <= bytes.length) {
        const length = word(at + 4);
        if (text(at) === "MTrk") events.push(readEvents(bytes, at + 8, Math.min(at + 8 + length, bytes.length)));
        at += 8 + length;
    }
    return { events, division: [bytes[12], bytes[13]] };
}

/** A format-1 file of tracks' events at the ticks a beat given. */
function writeFile(tracks, division) {
    const chunks = tracks.map(writeTrack);
    const header = [..."MThd"].map((x) => x.charCodeAt(0)).concat([0, 0, 0, 6, 0, 1, tracks.length >> 8, tracks.length & 0xff, ...division]);
    const file = new Uint8Array(header.length + chunks.reduce((sum, x) => sum + x.length, 0));
    file.set(header, 0);
    let offset = header.length;
    for (const chunk of chunks) {
        file.set(chunk, offset);
        offset += chunk.length;
    }
    return file;
}

/** A track's events between two places in the file, each at its tick, its bytes whole, its status among them, and its channel, null for a meta or system event. */
function readEvents(bytes, at, end) {
    const number = () => {
        let value = 0;
        let byte;
        do {
            byte = bytes[at++];
            value = value * 128 + (byte & 0x7f);
        } while (byte & 0x80 && at < end);
        return value;
    };

    const events = [];
    let ticks = 0;
    let running = 0;
    while (at < end) {
        ticks += number();
        let status = bytes[at];
        // a channel message's data straight after the delta, its status the one before it, running
        if (status < 0x80) status = running;
        else at++;
        if (status === 0xff || status === 0xf0 || status === 0xf7) {
            // a meta event, its type and its length, or a system one, its length, written again as they are
            const from = at - 1;
            if (status === 0xff) at++;
            const length = number();
            at += length;
            events.push({ ticks, channel: null, data: bytes.slice(from, Math.min(at, end)) });
            continue;
        }
        const length = DATA_LENGTHS[status >> 4];
        // a byte no message starts with is no file read further
        if (length === undefined) break;
        running = status;
        events.push({ ticks, channel: status & 0x0f, data: Uint8Array.of(status, ...bytes.subarray(at, at + length)) });
        at += length;
    }
    return events;
}

/** A track's chunk, its events' deltas from the one before each. */
function writeTrack(events) {
    const body = [];
    let last = 0;
    for (const event of events) {
        body.push(...variable(event.ticks - last), ...event.data);
        last = event.ticks;
    }
    const length = body.length;
    return Uint8Array.from([0x4d, 0x54, 0x72, 0x6b, (length >>> 24) & 0xff, (length >>> 16) & 0xff, (length >>> 8) & 0xff, length & 0xff, ...body]);
}

/** A number as a file writes a delta: seven bits a byte, the highest first, every byte but the last its top bit set. */
function variable(value) {
    const out = [value & 0x7f];
    while ((value = Math.floor(value / 128)) > 0) out.unshift(0x80 | (value & 0x7f));
    return out;
}
