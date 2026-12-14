/**
 *     A song's file with some of its channels alone, which a part's export is (map.js): every track's events read, the
 *     channel events of the channels kept and every other event kept, a track whose channel events are all on channels
 *     left out left out with them, and the rest written again as a format-1 file at the same ticks a beat, each event's
 *     delta counted again from the events kept and no running status.
 */

/** How many bytes follow a channel message's status, by its kind (the status's high four bits). */
const DATA_LENGTHS = { 0x8: 2, 0x9: 2, 0xa: 2, 0xb: 2, 0xc: 1, 0xd: 1, 0xe: 2 };

/**
 *     The file of <paramref name="buffer" /> with only the channels of <paramref name="channels" /> (a set of channels from
 *     0) playing: its first track, the conductor's, whole but for the channel events of the others, and every other track
 *     that plays on one of them or holds no channel event at all. Null where the buffer is not a MIDI file.
 */
export function keepChannels(buffer, channels) {
    const bytes = new Uint8Array(buffer);
    const text = (at) => String.fromCharCode(...bytes.subarray(at, at + 4));
    if (bytes.length < 14 || text(0) !== "MThd") return null;
    const word = (at) => ((bytes[at] << 24) | (bytes[at + 1] << 16) | (bytes[at + 2] << 8) | bytes[at + 3]) >>> 0;

    const tracks = [];
    let at = 8 + word(4);
    while (at + 8 <= bytes.length) {
        const length = word(at + 4);
        if (text(at) === "MTrk") tracks.push(readEvents(bytes, at + 8, Math.min(at + 8 + length, bytes.length)));
        at += 8 + length;
    }

    const kept = tracks
        .filter((events, i) => i === 0 || events.every((x) => x.channel === null) || events.some((x) => x.channel !== null && channels.has(x.channel)))
        .map((events) => events.filter((x) => x.channel === null || channels.has(x.channel)));

    const chunks = kept.map(writeTrack);
    const header = [..."MThd"].map((x) => x.charCodeAt(0)).concat([0, 0, 0, 6, 0, 1, kept.length >> 8, kept.length & 0xff, bytes[12], bytes[13]]);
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
