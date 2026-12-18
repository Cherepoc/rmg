using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     A part's instrument given in the Parts panel, as the player plays it: in place of the part's own and its colours, the
///     programs the report says its own sounds on, every switch the song draws played as it is, as the download plays it.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class MixedInstrumentTest(Site site)
{
    /// <summary>Every MIDI file the page hands its player, a copy of each as it was sent, in window.files.</summary>
    private const string Files = """
        window.files = [];
        const post = MessagePort.prototype.postMessage;
        const isFile = (x) => x.byteLength >= 4 && new Uint8Array(x, 0, 4).every((b, i) => b === "MThd".charCodeAt(i));
        const find = (x, depth) => {
            if (x instanceof ArrayBuffer) return isFile(x) ? x : null;
            if (depth > 4 || x === null || typeof x !== "object" || ArrayBuffer.isView(x)) return null;
            for (const value of Object.values(x)) {
                const found = find(value, depth + 1);
                if (found !== null) return found;
            }
            return null;
        };
        MessagePort.prototype.postMessage = function (message, ...rest) {
            try {
                const file = find(message, 0);
                if (file !== null) window.files.push(file.slice(0));
            } catch { }
            return post.call(this, message, ...rest);
        };
        """;

    // the instruments one of which the part is given, the first neither its own, a colour of it nor one it switches to
    private static readonly int[] Given = [73, 0, 40, 56, 11];

    [Test]
    public async Task APartsInstrumentGiven_PlaysWhereItPlaysItsOwn_ASwitchAsItIs()
    {
        await using var page = await SongPage.Open(site, script: Files);
        // a song whose sound is the wildest, which switches its parts' instruments, the first seed's in which a part switches
        // to an instrument not its own nor a colour of it, its part, its channel and the instrument, every song after it the
        // same seed's
        string? seed = null, refused = null, part = null;
        int[] sounds = [];
        var (channel, switched) = (-1, -1);
        await page.Page.RouteAsync("**/api/songs/generate", async route =>
        {
            var body = JsonNode.Parse(route.Request.PostData ?? "{}")!.AsObject();
            (body["facets"] ??= new JsonObject())["sound"] = 61;
            IAPIResponse? response = null;
            foreach (var tried in seed is null ? Enumerable.Range(1, 40).Select(x => x.ToString()) : [seed])
            {
                if (response is not null)
                    await response.DisposeAsync();
                body["seed"] = tried;
                response = await route.FetchAsync(new RouteFetchOptions { PostData = Encoding.UTF8.GetBytes(body.ToJsonString()) });
                if (response.Status != 200)
                {
                    refused = $"seed {tried} answered {response.Status}";
                    break;
                }

                if (seed is not null)
                    break;
                var parts = JsonDocument.Parse(response.Headers["x-song-settings"]).RootElement.GetProperty("parts");
                var changes = ProgramChanges(await response.BodyAsync());
                foreach (var played in parts.EnumerateObject().Where(x => x.Name != "drum" && x.Value.GetProperty("channel").ValueKind == JsonValueKind.Number))
                {
                    var own = played.Value.GetProperty("sounds").EnumerateArray().Select(x => x.GetInt32()).ToArray();
                    var on = played.Value.GetProperty("channel").GetInt32() - 1;
                    if (changes.Where(x => x.Channel == on).Select(x => x.Program).FirstOrDefault(x => !own.Contains(x), -1) is not (>= 0 and var program))
                        continue;
                    (seed, part, sounds, channel, switched) = (tried, played.Name, own, on, program);
                    break;
                }
                if (seed is not null)
                    break;
            }

            await route.FulfillAsync(new RouteFulfillOptions { Response = response });
        });
        await page.Page.ReloadAsync();
        await page.Until(() => Task.FromResult(seed is not null || refused is not null), "a wild song in which a part switches, searched for over seeds 1 to 40", 120);
        await Assert.That(refused).IsNull();
        await page.FirstSong();

        // the part given, a gesture, which starts the player, and the song made again as given, every file it was handed
        // the Parts panel folded, its controls clicked as the page's own script would
        var select = $"#mixer select[aria-label='Instrument of the {PartName(part!)}']";
        await page.Page.EvaluateAsync("select => document.querySelector(select).closest('tr').querySelector('input[type=checkbox]').click()", select);
        await page.Until(async () => await page.Page.EvaluateAsync<int>("() => window.files.length") >= 2, "the song played, and made again given", 30);
        // and no other on its way, the count of files resting a while
        var before = await page.Page.EvaluateAsync<int>("() => window.files.length");
        for (var rested = 0; rested < 3; rested++)
        {
            await Task.Delay(1000);
            var now = await page.Page.EvaluateAsync<int>("() => window.files.length");
            rested = now == before ? rested : -1;
            before = now;
        }
        var played = ProgramChanges(await File(page, before - 1)).Where(x => x.Channel == channel).ToArray();
        await Assert.That(played.Select(x => x.Program)).Contains(switched);

        // another instrument chosen, heard at once: the file played again, the part's own and its colours on it, the switch as it was
        var given = Given.First(x => !sounds.Contains(x) && played.All(p => p.Program != x));
        await page.Page.EvaluateAsync("([select, value]) => { const x = document.querySelector(select); x.value = value; x.dispatchEvent(new Event('change')); }",
            new object[] { select, given.ToString() });
        await page.Until(async () => await page.Page.EvaluateAsync<int>("() => window.files.length") > before, "the song played again with the instrument", 30);
        var heard = ProgramChanges(await File(page, before)).Where(x => x.Channel == channel).ToArray();
        var because = $"seed {seed}, the {part} on channel {channel}, its own {string.Join(" ", sounds)}, given {given}: {string.Join(" ", played.Select(x => x.Program))} played as {string.Join(" ", heard.Select(x => x.Program))}";
        await Assert.That(heard.Select(x => x.Tick).SequenceEqual(played.Select(x => x.Tick))).IsTrue().Because(because);
        await Assert.That(heard.Select(x => x.Program).SequenceEqual(played.Select(x => sounds.Contains(x.Program) ? given : x.Program))).IsTrue().Because(because);
        // the switch at its time, and the instrument given at the start, where the part plays its own
        var at = played.First(x => x.Program == switched).Tick;
        await Assert.That(heard.Last(x => x.Tick <= at).Program).IsEqualTo(switched).Because(because);
        await Assert.That(heard.Select(x => x.Program)).Contains(given).Because(because);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The name a part's row says it by, as the page's (app.js PART_NAMES), lower case.</summary>
    private static string PartName(string part) => part switch
    {
        "counterMelody" => "counter-melody",
        "drum" => "drums",
        "solo" => "soloist",
        _ => part
    };

    /// <summary>A file the page handed its player, by its place among them.</summary>
    private static async Task<byte[]> File(SongPage page, int index) => Convert.FromBase64String(await page.Page.EvaluateAsync<string>("""
        index => {
            const bytes = new Uint8Array(window.files[index]);
            let text = "";
            for (let at = 0; at < bytes.length; at += 8192) text += String.fromCharCode(...bytes.subarray(at, at + 8192));
            return btoa(text);
        }
        """, index));

    /// <summary>A MIDI file's program changes, each at its tick, its channel's, in the order they play, a track's in its order.</summary>
    private static (long Tick, int Channel, int Program)[] ProgramChanges(byte[] file)
    {
        int Word(int at) => (file[at] << 24) | (file[at + 1] << 16) | (file[at + 2] << 8) | file[at + 3];
        var changes = new List<(long Tick, int Channel, int Program)>();
        var chunk = 8 + Word(4);
        while (chunk + 8 <= file.Length)
        {
            var (size, at) = (Word(chunk + 4), chunk + 8);
            var end = Math.Min(at + size, file.Length);
            if (Encoding.ASCII.GetString(file, chunk, 4) == "MTrk")
            {
                long ticks = 0;
                var running = 0;
                int Number()
                {
                    var value = 0;
                    byte read;
                    do
                    {
                        read = file[at++];
                        value = value * 128 + (read & 0x7F);
                    } while ((read & 0x80) != 0);
                    return value;
                }

                while (at < end)
                {
                    ticks += Number();
                    var status = (int)file[at];
                    if (status < 0x80)
                        status = running;
                    else
                        at++;
                    if (status == 0xFF)
                    {
                        at++;
                        // its length read before it is skipped, as reading it moves past it
                        var length = Number();
                        at += length;
                        continue;
                    }
                    if (status is 0xF0 or 0xF7)
                    {
                        var length = Number();
                        at += length;
                        continue;
                    }
                    running = status;
                    if ((status & 0xF0) == 0xC0)
                        changes.Add((ticks, status & 0x0F, file[at]));
                    at += (status & 0xF0) is 0xC0 or 0xD0 ? 1 : 2;
                }
            }
            chunk += 8 + size;
        }
        return [..changes.OrderBy(x => x.Tick)];
    }
}
