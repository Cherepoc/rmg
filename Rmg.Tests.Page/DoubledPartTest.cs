using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>A doubled driven guitar mixed on the page as one part, every take of it with it.</summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class DoubledPartTest(Site site)
{
    // the seed of the song the level is measured on, any whose chords play
    private const string Seed = "1";

    /// <summary>Every message the page sends its synthesizer, kept as it can be read, in window.posted.</summary>
    private const string Posted = """
        window.posted = [];
        const post = MessagePort.prototype.postMessage;
        MessagePort.prototype.postMessage = function (message, ...rest) {
            try { window.posted.push(JSON.stringify(message)); } catch { }
            return post.call(this, message, ...rest);
        };
        """;

    [Test]
    public async Task ADoubledPart_MutedHere_MutesEveryTakeOfIt()
    {
        // every message the page sends its synthesizer, as it can be read
        await using var page = await SongPage.Open(site, script: Posted);
        // the songs asked for with the riff, its twin and the chords on a distortion guitar, which a mix doubles
        // the song's report, or the status of an answer that was not a song, which is passed on as it came
        string? report = null, refused = null;
        await page.Page.RouteAsync("**/api/songs/generate", async route =>
        {
            var body = JsonNode.Parse(route.Request.PostData ?? "{}")!.AsObject();
            var parts = body["parts"]!.AsObject();
            foreach (var part in new[] { "riff", "chords" })
            {
                parts[part]!["plays"] = true;
                parts[part]!["instrument"] = 30;
            }

            parts["riffTwin"] = new JsonObject { ["plays"] = true, ["instrument"] = 30, ["volume"] = parts["riff"]!["volume"]!.DeepClone() };
            // a song whose twin plays, found, as a riff in power chords throughout leaves it out
            for (var seed = 1; ; seed++)
            {
                body["seed"] = seed.ToString();
                var response = await route.FetchAsync(new RouteFetchOptions { PostData = System.Text.Encoding.UTF8.GetBytes(body.ToJsonString()) });
                if (response.Status != 200)
                {
                    refused = $"seed {seed} answered {response.Status}";
                    await route.FulfillAsync(new RouteFulfillOptions { Response = response });
                    break;
                }

                var answered = response.Headers["x-song-settings"];
                var made = JsonDocument.Parse(answered).RootElement.GetProperty("parts");
                var twinPlays = made.TryGetProperty("riffTwin", out var twin) && twin.TryGetProperty("channel", out var channel) && channel.ValueKind == JsonValueKind.Number;
                if (!twinPlays && seed < 16)
                    continue;
                report = answered;
                await route.FulfillAsync(new RouteFulfillOptions { Response = response });
                break;
            }
        });
        await page.Page.ReloadAsync();
        await page.Until(() => Task.FromResult(report is not null || refused is not null), "the song's report");
        await Assert.That(refused).IsNull();
        await page.FirstSong();

        var parts = JsonDocument.Parse(report!).RootElement.GetProperty("parts");
        int[] Takes(string part) =>
        [
            ..new[] { "channel", "double" }.Select(x => parts.GetProperty(part).GetProperty(x)).Where(x => x.ValueKind == JsonValueKind.Number).Select(x => x.GetInt32() - 1)
        ];
        var riff = Takes("riff").Concat(Takes("riffTwin")).ToArray();
        await Assert.That(riff.Length).IsEqualTo(4).Because(report!);

        // the riff muted: every one of its four channels, its own, its second take's, its twin's and the twin's second
        var before = await page.Page.EvaluateAsync<int>("() => window.posted.length");
        await page.Page.EvaluateAsync("() => document.querySelector(\"#mixer tr.part button.listen[aria-label='Mute the riff']\").click()");
        await page.Until(async () => await page.Page.EvaluateAsync<int>("() => window.posted.length") > before, "the synthesizer told");
        var muted = await page.Page.EvaluateAsync<string[]>("before => window.posted.slice(before).filter(x => x.includes('isMuted'))", before);
        foreach (var channel in riff)
            await Assert.That(muted.Any(x => x.Contains($"\"channelNumber\":{channel},") && x.Contains("true"))).IsTrue().Because($"channel {channel} in {string.Join(" ", muted)}");
        // and every other part's every channel told it plays, the chords' two takes of their own among them, which a mute of
        // every doubled part would silence too
        var others = parts.EnumerateObject().Where(x => x.Name is not ("riff" or "riffTwin")).SelectMany(x => Takes(x.Name)).Except(riff).ToArray();
        await Assert.That(Takes("chords").Length).IsEqualTo(2).Because(report!);
        foreach (var channel in others)
        {
            var told = muted.Where(x => x.Contains($"\"channelNumber\":{channel},")).ToArray();
            await Assert.That(told.Any(x => x.Contains("\"parameter\":\"isMuted\",\"value\":false")) && told.All(x => !x.Contains("\"parameter\":\"isMuted\",\"value\":true"))).IsTrue().Because($"channel {channel} in {string.Join(" ", muted)}");
        }
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A doubled part's takes play at the level the file writes for them under full faders, as in the MIDI and the MP3, not at the others'.</summary>
    [Test]
    public async Task ADoubledPart_PlaysAtItsTracksLevel_AsTheFileDoes()
    {
        await using var page = await SongPage.Open(site, script: Posted);
        string? report = null, refused = null;
        await page.Page.RouteAsync("**/api/songs/generate", async route =>
        {
            var body = JsonNode.Parse(route.Request.PostData ?? "{}")!.AsObject();
            body["seed"] = Seed;
            var parts = body["parts"]!.AsObject();
            parts["chords"]!["plays"] = true;
            parts["chords"]!["instrument"] = 30;
            parts["bass"]!["plays"] = true;
            var response = await route.FetchAsync(new RouteFetchOptions { PostData = System.Text.Encoding.UTF8.GetBytes(body.ToJsonString()) });
            if (response.Status == 200)
                report = response.Headers["x-song-settings"];
            else
                refused = $"answered {response.Status}";
            await route.FulfillAsync(new RouteFulfillOptions { Response = response });
        });
        await page.Page.ReloadAsync();
        await page.Until(() => Task.FromResult(report is not null || refused is not null), "the song's report");
        await Assert.That(refused).IsNull();
        await page.FirstSong();
        var parts = JsonDocument.Parse(report!).RootElement.GetProperty("parts");
        var level = parts.GetProperty("chords").GetProperty("level").GetDouble();
        await Assert.That(level).IsLessThan(1);
        await Assert.That(parts.GetProperty("bass").GetProperty("level").GetDouble()).IsEqualTo(1);

        var chords = new[] { "channel", "double" }.Select(x => parts.GetProperty("chords").GetProperty(x).GetInt32() - 1).ToArray();
        var bass = parts.GetProperty("bass").GetProperty("channel").GetInt32() - 1;
        int[] measured = [..chords, bass];
        // the song's volume moved off its full fader and back, so that every channel is told its volume again by the fader,
        // at full, the volumes told when the song came left behind
        var before = 0;
        foreach (var value in new[] { "x.max - 1", "x.max" })
        {
            before = await page.Page.EvaluateAsync<int>("() => window.posted.length");
            await page.Page.EvaluateAsync($"() => {{ const x = document.querySelector('#song-volume'); x.value = {value}; x.dispatchEvent(new Event('input')); }}");
            await page.Until(async () => measured.All((await Volumes(before)).ContainsKey), $"every channel told its volume at {value}");
        }
        var volumes = await Volumes(before);
        foreach (var channel in chords)
            await Assert.That(volumes[channel]).IsEqualTo((int)Math.Round(volumes[bass] * level)).Because($"channel {channel}");
        await Assert.That(page.Errors).IsEmpty();

        // the last volume each channel was told since the message given, by its channel: a control change of the main volume, 7
        async Task<Dictionary<int, int>> Volumes(int since)
        {
            var told = new Dictionary<int, int>();
            foreach (var message in await page.Page.EvaluateAsync<string[]>("since => window.posted.slice(since)", since))
                if (JsonDocument.Parse(message).RootElement is var root && root.GetProperty("type").GetString() == "midiMessage"
                    && root.GetProperty("data").GetProperty("messageData") is var data && data.GetProperty("0").GetInt32() is >= 0xB0 and <= 0xBF
                    && data.GetProperty("1").GetInt32() == 7)
                    told[data.GetProperty("0").GetInt32() - 0xB0] = data.GetProperty("2").GetInt32();
            return told;
        }
    }
}
