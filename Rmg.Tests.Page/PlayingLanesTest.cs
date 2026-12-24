using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Rmg.Tests.Page.CursorTest;

namespace Rmg.Tests.Page;

/// <summary>
///     The playing lanes (daw §5, step E2b), read-only: the engine's own timelines along the song, drawn in the lanes grid
///     beside the value lanes, as the server serves them and their entries, with no code of the page's for a lane; the
///     played value a step line on the lane's own scale, a velocity's notes its stems, the head's value at the cursor or the
///     playhead; which a song shows unless you say otherwise; Lanes ▾'s Playing, its filter and Hide all; the grid's keys
///     across both kinds and its intro's and ending's cells; a lane's height, kept in this browser.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class PlayingLanesTest(Site site)
{
    /// <summary>A song whose outro, its last section, slows down over its last bar, four steps of its tempo (daw §5's ritardando).</summary>
    private const string Ritardando = "?song=lanes86";

    /// <summary>A song that does not swing, its bass resting in its 1st verse, playing from its 1st chorus.</summary>
    private const string Straight = "?song=lanes0";

    private const string LanesKey = "rmg.map.lanes";

    private const string BassVelocity = "lane:velocity:bass";

    private static ILocator Lane(SongPage page, string key) => page.Page.Locator($".map-value-lanes [role=row][data-key='{key}']");

    private static ILocator Cell(SongPage page, string key, int column) => Lane(page, key).Locator($"[role=gridcell][data-column='{column}']");

    private static ILocator Head(SongPage page, string key) => Lane(page, key).GetByRole(AriaRole.Rowheader);

    private static ILocator Button(SongPage page) => page.Page.Locator(".map-lanes-button");

    private static ILocator Menu(SongPage page) => page.Page.GetByRole(AriaRole.Dialog, new() { Name = "Choose lanes", Exact = true });

    private static Task<bool> IsFocused(ILocator element) => element.EvaluateAsync<bool>("x => x === document.activeElement");

    /// <summary>Every lane of the grid, value and playing, by its key, in its order.</summary>
    private static Task<string[]> Rows(SongPage page) => page.Page.Locator(".map-value-lanes [role=row]").EvaluateAllAsync<string[]>("xs => xs.map(x => x.dataset.key)");

    private static async Task<JsonElement> Kept(SongPage page) => JsonDocument.Parse(await page.Page.EvaluateAsync<string>($"() => localStorage.getItem('{LanesKey}')")).RootElement.Clone();

    /// <summary>A script that keeps a choice of lanes before the page's first load alone, so that a reload reads what the page kept since.</summary>
    private static string KeepFirst(object kept) =>
        $"if (!sessionStorage.getItem('kept')) {{ sessionStorage.setItem('kept', '1'); localStorage.setItem('{LanesKey}', {JsonSerializer.Serialize(JsonSerializer.Serialize(kept))}); }}";

    /// <summary>The lanes shown before the first load, as kept, no height given.</summary>
    private static string Shown(params string[] keys) => KeepFirst(new { shown = keys, hidden = Array.Empty<string>(), heights = new { } });

    /// <summary>
    ///     A song's editing view, opened by Map &amp; edit where an edited link has not opened it, its lanes shown and its
    ///     player ready, <paramref name="script" /> run before the page's own, <paramref name="prepare" /> given its context
    ///     and <paramref name="route" /> its page, before its song is asked for again; the song's answer as the map was last
    ///     given it, its view and its report.
    /// </summary>
    private static async Task<(SongPage Page, JsonElement Answer)> Open(Site site, string path, string? script = null, Func<IBrowserContext, Task>? prepare = null,
        Func<IPage, Task>? route = null)
    {
        var page = await SongPage.Open(site, path, script: script, prepare: prepare);
        if (route is not null) await route(page.Page);
        IResponse? last = null;
        page.Page.Response += (_, response) =>
        {
            if (response.Url.EndsWith("api/songs/generate") && response.Request.Headers.GetValueOrDefault("accept") == "application/json") last = response;
        };
        await page.Page.SetViewportSizeAsync(1280, 900);
        await page.FirstSong();
        if (!await page.Page.Locator(".map").IsVisibleAsync())
        {
            await page.Until(() => page.Page.Locator("#map").IsVisibleAsync(), "the map offered");
            await page.Page.Locator("#map").ClickAsync();
        }

        await page.Until(async () => await page.Page.Locator(".map-block").CountAsync() > 0, "the map showing the song's sections", 30);
        await page.Until(async () => await Button(page).GetAttributeAsync("aria-label") is { } label && label.StartsWith("Lanes, "), "the lanes shown", 30);
        await page.Settled(30);
        await page.Playable();
        var answer = (await last!.JsonAsync())!.Value.Clone();
        return (page, answer);
    }

    /// <summary>A lane's steps as the view serves them, each [seconds, value, …].</summary>
    private static double[][] Steps(JsonElement view, string name, string? part) => view.GetProperty("lanes").EnumerateArray()
        .Single(x => x.GetProperty("name").GetString() == name && (x.GetProperty("part").ValueKind == JsonValueKind.Null ? null : x.GetProperty("part").GetString()) == part)
        .GetProperty("steps").EnumerateArray().Select(x => x.EnumerateArray().Select(y => y.GetDouble()).ToArray()).ToArray();

    /// <summary>The step in force at a time, the last at or before it; null before the first.</summary>
    private static double[]? StepAt(double[][] steps, double seconds) => steps.LastOrDefault(x => x[0] <= seconds + 1e-6);

    /// <summary>A value as a lane's head says it, to the lane's decimals, as few as it needs, and its unit after it: "86 MIDI".</summary>
    private static string ValueText(double value, int decimals, string unit) =>
        $"{value.ToString("0." + new string('#', decimals), CultureInfo.InvariantCulture)}{(unit.StartsWith('%') ? "" : " ")}{unit}";

    /// <summary>A lane's drawing: its height in pixels, its scale's low and high, and its paths' points, each [x, y], its line's and its stems'.</summary>
    private static async Task<(double Height, double Low, double High, double[][] Line, double[][] Stems)> Drawing(SongPage page, string key)
    {
        var drawn = await Lane(page, key).Locator(".map-playing-drawing").EvaluateAsync<JsonElement>("""
            x => [x.viewBox.baseVal.height, Number(x.dataset.low), Number(x.dataset.high),
                x.querySelector('.map-playing-line')?.getAttribute('d') ?? '', x.querySelector('.map-playing-stems')?.getAttribute('d') ?? '']
            """);
        return (drawn[0].GetDouble(), drawn[1].GetDouble(), drawn[2].GetDouble(), Points(drawn[3].GetString()!), Points(drawn[4].GetString()!));
    }

    /// <summary>A path's points, each [x, y], walking its M, L, H and V.</summary>
    private static double[][] Points(string path)
    {
        var points = new List<double[]>();
        var (x, y) = (0.0, 0.0);
        foreach (Match command in Regex.Matches(path, @"([MLHV])([-\d. ]+)"))
        {
            var numbers = command.Groups[2].Value.Trim().Split(' ').Select(n => double.Parse(n, CultureInfo.InvariantCulture)).ToArray();
            switch (command.Groups[1].Value)
            {
                case "M" or "L":
                    (x, y) = (numbers[0], numbers[1]);
                    break;
                case "H":
                    x = numbers[0];
                    break;
                default:
                    y = numbers[0];
                    break;
            }

            points.Add([x, y]);
        }

        return [..points];
    }

    /// <summary>A response's headers for a body of its own, uncompressed: but its length and its encoding.</summary>
    private static Dictionary<string, string> Plain(IAPIResponse response) =>
        response.Headers.Where(x => x.Key is not ("content-length" or "content-encoding")).ToDictionary(x => x.Key, x => x.Value);

    /// <summary>Where a value is drawn on a lane at a scale, from its top, in pixels: its low 3 pixels above its foot, its high 3 below its top (playing.js yOf).</summary>
    private static double YOf(double low, double high, double height, double value) => 3 + (1 - (value - low) / (high - low)) * (height - 6);

    /// <summary>The smallest step a lane's played value takes, between one step and the next that differs from it.</summary>
    private static double SmallestStep(double[][] steps) =>
        steps.Zip(steps.Skip(1)).Select(x => Math.Abs(x.Second[1] - x.First[1])).Where(x => x > 1e-9).Min();

    /// <summary>A lane's description, as its head's aria-describedby names it.</summary>
    private static async Task<string> Description(SongPage page, string key) =>
        (await page.Page.Locator($"#{await Head(page, key).GetAttributeAsync("aria-describedby")}").TextContentAsync())!;

    [Test]
    public async Task TheOutrosRitardando_IsFourStepsInItsLastBar_ApartOnItsLane_AndTempoShownByDefault()
    {
        var (page, answer) = await Open(site, Ritardando);
        await using var _page = page;
        var view = answer.GetProperty("view");
        var order = view.GetProperty("appearances").EnumerateArray().Take(view.GetProperty("form").GetProperty("sectionIds").GetArrayLength()).ToArray();
        var outro = order[^1];
        await Assert.That(outro.GetProperty("role").GetString()).IsEqualTo("outro");
        var end = outro.GetProperty("end").GetDouble();
        var lastBar = Bars(view).Last(x => x < end - 1e-6);
        var steps = Steps(view, "tempo", null);
        var slowing = steps.Where(x => x[0] >= lastBar - 1e-3 && x[0] < end).ToArray();
        await Assert.That(slowing.Length).IsEqualTo(4);

        // shown with no choice of yours, as its tempo moves inside an appearance
        await page.Until(() => Lane(page, "lane:tempo").IsVisibleAsync(), "the Tempo lane shown by default");
        await Assert.That(await Head(page, "lane:tempo").GetAttributeAsync("aria-label")).IsEqualTo("Tempo");

        // four holds in its last bar, each at its step's place and value, each at least 2 pixels from the one before
        var (height, low, high, line, _) = await Drawing(page, "lane:tempo");
        var seconds = view.GetProperty("seconds").GetDouble();
        double? before = null;
        foreach (var step in slowing)
        {
            var x = 10000 * step[0] / seconds;
            var hold = line.Where(p => Math.Abs(p[0] - x) < 0.11).Select(p => p[1]).ToArray();
            await Assert.That(hold).IsNotEmpty().Because($"a point at {step[0]} s");
            // the line steps there, to the step's value on the lane's scale, linearly between its low and its high
            var y = hold[^1];
            await Assert.That(y).IsEqualTo(YOf(low, high, height, step[1])).Within(0.051).Because($"the step at {step[0]} s");
            if (before is { } above) await Assert.That(Math.Abs(y - above)).IsGreaterThanOrEqualTo(2).Because($"the step at {step[0]} s");
            before = y;
        }

        // the lower the tempo the lower its hold, the line falling through the bar
        var ys = slowing.Select(s => line.Where(p => Math.Abs(p[0] - 10000 * s[0] / seconds) < 0.11).Last()[1]).ToArray();
        await Assert.That(ys).IsInOrder();
        await Assert.That(height).IsEqualTo(40);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AnUnknownLane_ServedWithItsWords_IsDrawnAndLabelled_WithNoPageCode()
    {
        // a lane no page knows, served with its words beside the others and in the song's view, on the bass
        var (page, _) = await Open(site, Straight, Shown("lane:sparkle:bass"), async context =>
        {
            await context.RouteAsync("**/api/songs/options", async route =>
            {
                var response = await route.FetchAsync();
                var options = JsonNode.Parse(await response.TextAsync())!.AsObject();
                options["lanes"]!.AsArray().Add(new JsonObject
                {
                    ["name"] = "sparkle", ["kind"] = "Sparkle", ["owner"] = "part", ["label"] = "Sparkle", ["unit"] = "glints", ["whole"] = true, ["decimals"] = 0,
                    ["help"] = "how much a part glints, a lane made up", ["readOnly"] = true, ["plays"] = "offDefault", ["reads"] = "notes", ["beside"] = new JsonArray(),
                    ["notFor"] = new JsonArray(), ["notForDoubled"] = false, ["valueEntry"] = null
                });
                await route.FulfillAsync(new RouteFulfillOptions { Status = response.Status, Headers = Plain(response), Body = options.ToJsonString() });
            });
        }, async page => await page.RouteAsync("**/api/songs/generate", async route =>
        {
            // the song's view as the map asks for it, the song's file passed on as it comes
            if (route.Request.Headers.GetValueOrDefault("accept") != "application/json")
            {
                await route.FallbackAsync();
                return;
            }

            var response = await route.FetchAsync();
            var answer = JsonNode.Parse(await response.TextAsync())!.AsObject();
            answer["view"]!["lanes"]!.AsArray().Add(new JsonObject
            {
                ["name"] = "sparkle", ["part"] = "bass", ["steps"] = new JsonArray(new JsonArray(20.0, 1.0), new JsonArray(40.0, 3.0), new JsonArray(60.0, 2.0)), ["readOnly"] = null
            });
            await route.FulfillAsync(new RouteFulfillOptions { Status = response.Status, Headers = Plain(response), Body = answer.ToJsonString() });
        }));
        await using var _page = page;
        await page.Until(() => Lane(page, "lane:sparkle:bass").IsVisibleAsync(), "the made-up lane shown");

        // named by the part and its label, labelled by its label, its words its description, drawn
        await Assert.That(await Head(page, "lane:sparkle:bass").GetAttributeAsync("aria-label")).IsEqualTo("Bass sparkle");
        await Assert.That(await Head(page, "lane:sparkle:bass").Locator(".map-playing-label").TextContentAsync()).IsEqualTo("Sparkle");
        await Assert.That(await Description(page, "lane:sparkle:bass")).IsEqualTo("Read-only: how much a part glints, a lane made up.");
        var (_, low, high, line, _) = await Drawing(page, "lane:sparkle:bass");
        await Assert.That(line.Length).IsGreaterThanOrEqualTo(3);
        await Assert.That(low).IsLessThan(1);
        await Assert.That(high).IsGreaterThan(3);
        await Assert.That((await Cell(page, "lane:sparkle:bass", 2).GetAttributeAsync("aria-label"))!).StartsWith("Bass sparkle in ");

        // and in Lanes ▾, under the bass's Playing, its range in its unit
        await Button(page).ClickAsync();
        var item = Menu(page).Locator(".map-lanes-item", new() { Has = page.Page.Locator("input[value='lane:sparkle:bass']") });
        await Assert.That(await item.GetAttributeAsync("title")).IsEqualTo("Bass › Playing › Sparkle");
        await Assert.That(await item.Locator(".map-lanes-range").TextContentAsync()).IsEqualTo("1–3 glints");
        await Assert.That(await item.Locator("input").IsCheckedAsync()).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AReadOnlyLane_HasNoHandles_ItsReasonItsDescription_AndAStraightSongsSwingSaysSo()
    {
        var (page, answer) = await Open(site, Straight, Shown("lane:swing", "lane:legato:melody", BassVelocity, "lane:tempo"));
        await using var _page = page;
        await page.Until(() => Lane(page, "lane:legato:melody").IsVisibleAsync(), "the read-only lane shown");
        var view = answer.GetProperty("view");
        var swing = view.GetProperty("lanes").EnumerateArray().Single(x => x.GetProperty("name").GetString() == "swing");
        await Assert.That(swing.GetProperty("readOnly").GetString()).IsEqualTo("This song does not swing.");

        // a read-only kind's reason, its entry's, as its description; no handle, no adjustment's axis
        await Assert.That(await Description(page, "lane:legato:melody")).IsEqualTo("Read-only: an on/off mark, which adding cannot adjust.");
        await Assert.That(await Lane(page, "lane:legato:melody").Locator(".map-playing-axis").CountAsync()).IsEqualTo(0);
        // the straight song's swing: why first, its own lane's after it; no axis, as it adjusts nothing here
        await Assert.That(await Description(page, "lane:swing")).StartsWith("This song does not swing. ");
        await Assert.That(await Lane(page, "lane:swing").Locator(".map-playing-axis").CountAsync()).IsEqualTo(0);
        await Assert.That(await Head(page, "lane:swing").GetAttributeAsync("title")).Contains("This song does not swing.");
        foreach (var key in new[] { "lane:legato:melody", "lane:swing", BassVelocity })
            await Assert.That(await Lane(page, key).Locator(".map-playing-handle").CountAsync()).IsEqualTo(0).Because(key);
        foreach (var key in new[] { "lane:legato:melody", "lane:swing" })
            await Assert.That(await Lane(page, key).GetAttributeAsync("class")).Contains("is-read-only").Because(key);
        // a part's lane takes points, its notes' landing built (E3a2), with none given here
        await Assert.That(await Lane(page, BassVelocity).GetAttributeAsync("class")).DoesNotContain("is-read-only");

        // a lane that adjusts its kind, its axis through its middle, the velocity's added and the tempo's multiplied
        await Assert.That(await Lane(page, BassVelocity).Locator(".map-playing-drawing").GetAttributeAsync("data-axis")).IsEqualTo("linear");
        await Assert.That(await Lane(page, "lane:tempo").Locator(".map-playing-drawing").GetAttributeAsync("data-axis")).IsEqualTo("log");
        await Assert.That(await Lane(page, "lane:tempo").Locator(".map-playing-axis").GetAttributeAsync("d")).IsEqualTo("M0 20.0H10000");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheHeadsValue_IsAtTheCursor_AndAtThePlayheadWhilePlaying()
    {
        var (page, answer) = await Open(site, LongSong, Shown(BassVelocity));
        await using var _page = page;
        await page.Until(() => Lane(page, BassVelocity).IsVisibleAsync(), "the bass's velocity shown");
        var steps = Steps(answer.GetProperty("view"), "velocity", "bass");
        var value = Head(page, BassVelocity).Locator(".map-playing-value");
        string Expected(double at) => ValueText(StepAt(steps, at)![1], 1, "MIDI");

        // at the cursor, put by a click on the ruler
        await ClickRuler(page, 40);
        await page.Until(async () => Math.Abs(await Cursor(page) - 40) < 0.3, "the cursor put at 0:40");
        var cursor = await Cursor(page);
        await page.Until(async () => await value.TextContentAsync() == Expected(cursor), $"the head at the cursor's value, {Expected(cursor)}");

        // while playing, at the playhead, which moves on to another value
        await page.Page.Keyboard.PressAsync("Space");
        await page.Until(() => IsPlaying(page), "the song playing");
        await page.Until(async () =>
        {
            var from = await Playhead(page);
            var shown = await value.TextContentAsync();
            var to = await Playhead(page);
            var possible = steps.Where(x => x[0] > from && x[0] <= to).Select(x => ValueText(x[1], 1, "MIDI")).Append(Expected(from)).ToHashSet();
            return possible.Contains(shown!) && shown != Expected(cursor);
        }, "the head at the playhead's value, another than the cursor's", 30);
        await MapStop(page);
        await page.Until(async () => !await IsPlaying(page), "the song stopped");
        await page.Until(async () => await value.TextContentAsync() == Expected(cursor), "the head at the cursor's again");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheVelocityStems_AreItsNotes_AtTheirMidiVelocities_OnTheLinesScale()
    {
        var (page, answer) = await Open(site, LongSong, Shown(BassVelocity));
        await using var _page = page;
        await page.Until(() => Lane(page, BassVelocity).IsVisibleAsync(), "the bass's velocity shown");
        var view = answer.GetProperty("view");
        var seconds = view.GetProperty("seconds").GetDouble();
        var channel = answer.GetProperty("report").GetProperty("parts").GetProperty("bass").GetProperty("channel").GetInt32() - 1;
        // the bass's notes as its file plays them, by the page's reader, its own channel's, its first take's
        var notes = await page.Page.EvaluateAsync<double[][]>("""
            async ([source, channel]) => {
                const { readNotes } = await import(URL.createObjectURL(new Blob([source], { type: "text/javascript" })));
                const buffer = await (await fetch(document.getElementById("download").href)).arrayBuffer();
                return readNotes(buffer).filter((x) => x.channel === channel).map((x) => [x.start, x.velocity]);
            }
            """, new object[] { await File.ReadAllTextAsync(Path.Combine(Site.Root().FullName, "Rmg.WebApi", "Client", "notes.js")), channel });
        var (height, low, high, line, stems) = await Drawing(page, BassVelocity);

        // a stem each, from the lane's foot, two points each
        await Assert.That(stems.Length).IsEqualTo(2 * notes.Length);
        var tops = Enumerable.Range(0, notes.Length).Select(i => stems[2 * i + 1]).ToArray();
        // at each note's start, up to its velocity on the lane's scale, its low 3 pixels above its foot and its high 3 below
        // its top, the loudest the highest
        double YOf(double velocity) => 3 + (1 - (velocity - low) / (high - low)) * (height - 6);
        await Assert.That(notes.Select(x => x[1]).Distinct().Count()).IsGreaterThan(1);
        for (var i = 0; i < notes.Length; i++)
        {
            await Assert.That(tops[i][0]).IsEqualTo(10000 * notes[i][0] / seconds).Within(0.06).Because($"the note at {notes[i][0]} s");
            await Assert.That(tops[i][1]).IsEqualTo(YOf(notes[i][1])).Within(0.06).Because($"the note at {notes[i][0]} s");
        }

        // the scale wide enough for every note, unpadded at this height, too short for its smallest step 2 pixels apart
        await Assert.That(low).IsLessThanOrEqualTo(notes.Min(x => x[1]));
        await Assert.That(high).IsGreaterThanOrEqualTo(notes.Max(x => x[1]));
        // and the line, the bars' medians, on the same scale, its scale the lane's
        foreach (var step in Steps(view, "velocity", "bass"))
        {
            var x = 10000 * step[0] / seconds;
            var at = line.Where(p => Math.Abs(p[0] - x) < 0.06).Select(p => p[1]).ToArray();
            await Assert.That(at).IsNotEmpty().Because($"the step at {step[0]} s");
            await Assert.That(at[^1]).IsEqualTo(YOf(step[1])).Within(0.06).Because($"the step at {step[0]} s");
        }

        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AnOverriddenLevel_ShowsTheBassVelocityLaneByDefault_TheLevelsNoValueLane()
    {
        var (plain, plainAnswer) = await Open(site, Straight);
        var view = plainAnswer.GetProperty("view");
        await using (plain)
        {
            await Assert.That(await Rows(plain)).DoesNotContain(BassVelocity);
            await Button(plain).ClickAsync();
            await Assert.That(await Menu(plain).Locator("input[value='levels.bass']").CountAsync()).IsEqualTo(0);
            await Assert.That(await Menu(plain).Locator($"input[value='{BassVelocity}']").CountAsync()).IsEqualTo(1);
        }

        // the bass's level set in the 1st chorus, where it plays
        var chorus = view.GetProperty("appearances").EnumerateArray().First(x => x.GetProperty("role").GetString() == "chorus");
        var set = new JsonObject
        {
            ["section"] = chorus.GetProperty("section").GetInt64(), ["choice"] = "levels", ["option"] = "bass", ["value"] = 0.8, ["role"] = "chorus"
        };
        var edits = Convert.ToBase64String(Encoding.UTF8.GetBytes(new JsonObject { ["sets"] = new JsonArray(set) }.ToJsonString())).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        var (page, _) = await Open(site, $"{Straight}#edits={edits}");
        await using var _page = page;
        await page.Until(() => Lane(page, BassVelocity).IsVisibleAsync(), "the bass's velocity shown by default");
        await Assert.That(await page.Page.Locator(".map-value-lane[data-key='levels.bass']").CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheFilter_MatchesTheWholePathByItsWords_EscapeClearsItThenCloses_AndHideAllHidesWhatItShows()
    {
        var (page, _) = await Open(site, LongSong, Shown("lane:fade"));
        await using var _page = page;
        await Button(page).ClickAsync();
        var filter = Menu(page).GetByRole(AriaRole.Searchbox, new() { Name = "Filter lanes" });
        var visible = () => Menu(page).Locator(".map-lanes-item:visible input").EvaluateAllAsync<string[]>("xs => xs.map(x => x.value)");
        var every = (await visible()).Length;

        // "bass velocity", Bass › Playing › Velocity, its words apart in the path
        await filter.PressSequentiallyAsync("bass velocity");
        await page.Until(async () => (await visible()).Length == 1, "the filter showing one lane");
        await Assert.That(await visible()).IsEquivalentTo(new[] { BassVelocity });
        await Assert.That(await Menu(page).Locator(".map-lanes-group:visible").CountAsync()).IsEqualTo(1);
        await Assert.That(await Menu(page).Locator(".map-lanes-section:visible .map-lanes-kind").AllTextContentsAsync()).IsEquivalentTo(new[] { "Playing" });

        // Escape in it clears its words, the list open; Escape again closes it
        await filter.PressAsync("Escape");
        await Assert.That(await filter.InputValueAsync()).IsEqualTo("");
        await Assert.That(await Menu(page).IsVisibleAsync()).IsTrue();
        await Assert.That((await visible()).Length).IsEqualTo(every);
        await filter.PressAsync("Escape");
        await page.Until(async () => !await Menu(page).IsVisibleAsync(), "the list closed");
        await Assert.That(await IsFocused(Button(page))).IsTrue();

        // Hide all with "bass" in the filter: every lane it shows hidden, value and playing, and only those
        await page.Until(() => Lane(page, "lane:fade").IsVisibleAsync(), "the fade's lane shown");
        await Button(page).ClickAsync();
        await filter.PressSequentiallyAsync("bass");
        await page.Until(async () => (await visible()).Length < every, "the filter showing the bass's lanes");
        var bass = await visible();
        await Assert.That(bass).Contains(BassVelocity);
        await Assert.That(bass.Any(x => !x.StartsWith("lane:"))).IsTrue();
        await Menu(page).Locator(".map-lanes-hide").ClickAsync();
        await page.Until(async () => (await Rows(page)).All(x => !bass.Contains(x)), "the bass's lanes hidden");
        var kept = await Kept(page);
        await Assert.That(kept.GetProperty("hidden").EnumerateArray().Select(x => x.GetString()!).ToArray()).IsEquivalentTo(bass);
        await Assert.That(await Lane(page, "lane:fade").IsVisibleAsync()).IsTrue();
        await Assert.That(await filter.InputValueAsync()).IsEqualTo("bass");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheLanesKeys_CrossValueAndPlayingLanes_AndTheirIntroAndEndingCells()
    {
        var (page, answer) = await Open(site, LongSong, Shown("section.mode", "lane:fade", BassVelocity));
        await using var _page = page;
        await page.Until(() => Lane(page, BassVelocity).IsVisibleAsync(), "the bass's velocity shown");
        var view = answer.GetProperty("view");
        var order = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
        var rows = await Rows(page);
        // the song's value lanes, the mode among them, then its playing lanes, the fade among them; then the parts' lanes, each part's values before its playing lanes, the bass's velocity among them
        var fade = Array.IndexOf(rows, "lane:fade");
        await Assert.That(Array.IndexOf(rows, "section.mode")).IsBetween(0, fade - 1);
        await Assert.That(rows.Take(fade).SkipWhile(x => !x.StartsWith("lane:")).All(x => x.StartsWith("lane:"))).IsTrue();
        var velocity = Array.IndexOf(rows, BassVelocity);
        await Assert.That(velocity).IsGreaterThan(fade);

        // down from the 2nd section's head into the song's first lane
        await page.Page.Locator(".map-head").Nth(1).ClickAsync();
        await page.Page.Keyboard.PressAsync("ArrowDown");
        await Assert.That(await IsFocused(Cell(page, rows[0], 1))).IsTrue();

        // ↓ from a value lane into a playing lane and on, the same appearance
        foreach (var _ in rows.Take(fade)) await page.Page.Keyboard.PressAsync("ArrowDown");
        await Assert.That(await IsFocused(Cell(page, "lane:fade", 1))).IsTrue();
        await Cell(page, BassVelocity, 1).FocusAsync();
        await Assert.That(await IsFocused(Cell(page, BassVelocity, 1))).IsTrue();
        await Assert.That(await Cell(page, BassVelocity, 1).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        // selecting the bass's cell in the grid
        await Assert.That(await page.Page.Locator(".map-cell[data-part='bass']").Nth(1).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That((await Cell(page, BassVelocity, 1).GetAttributeAsync("aria-label"))!).Matches(@"^Bass velocity in .+: \d+(\.\d)?(–\d+(\.\d)?)? MIDI$");

        // End to the ending's cell, the song's tail in it, Home to the intro's; on a value lane both empty
        await Cell(page, BassVelocity, 1).PressAsync("End");
        await Assert.That(await IsFocused(Cell(page, BassVelocity, order))).IsTrue();
        await Assert.That((await Cell(page, BassVelocity, order).GetAttributeAsync("aria-label"))!).StartsWith("Bass velocity in the ending: ");
        await Cell(page, BassVelocity, order).PressAsync("Home");
        await Assert.That(await IsFocused(Cell(page, BassVelocity, -1))).IsTrue();
        await Assert.That(await Cell(page, BassVelocity, -1).GetAttributeAsync("data-place")).IsEqualTo("intro");
        // ↑ from a part's first lane's intro into the part's row, the first section's cell
        var ofBass = await page.Page.EvaluateAsync<string[]>("() => [...document.querySelectorAll(\".map-value-lanes[data-owner='bass'] [role=row]\")].map(x => x.dataset.key)");
        foreach (var _ in ofBass.TakeWhile(x => x != BassVelocity)) await page.Page.Keyboard.PressAsync("ArrowUp");
        await page.Page.Keyboard.PressAsync("ArrowUp");
        await Assert.That(await IsFocused(page.Page.Locator(".map-cell[data-part='bass']").First)).IsTrue();
        await Cell(page, rows[0], -1).FocusAsync();
        await Assert.That(await IsFocused(Cell(page, rows[0], -1))).IsTrue();
        await Assert.That(await Cell(page, rows[0], -1).GetAttributeAsync("aria-label")).EndsWith(" in the intro: no value");
        await Assert.That((await Cell(page, rows[0], -1).GetAttributeAsync("class"))!.Split(' ')).Contains("is-blank");
        await Cell(page, rows[0], -1).PressAsync("End");
        await Assert.That(await Cell(page, rows[0], order).GetAttributeAsync("aria-label")).EndsWith(" in the ending: no value");
        // and ↑ from the first lane's ending into the column heads, the song's tail's first
        await Cell(page, rows[0], order).PressAsync("ArrowUp");
        var last = page.Page.Locator(".map-head").Nth(order);
        await Assert.That(await IsFocused(last)).IsTrue();

        // on a playing lane, Delete says no point is selected, Shift+Delete no change, the take keys where takes are
        await Cell(page, BassVelocity, 2).FocusAsync();
        foreach (var (key, said) in new[] { ("Delete", "No point selected"), ("Shift+Delete", "No change here"), ("r", "Takes are on the grid: press ↑") })
        {
            await page.Page.EvaluateAsync("() => document.querySelector('#status').textContent = ''");
            await Cell(page, BassVelocity, 2).PressAsync(key);
            await Assert.That(await page.Status()).IsEqualTo(said).Because(key);
        }

        await Assert.That(await page.Page.Locator(".map-grid [tabindex='0']").CountAsync()).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ALaneMadeTaller_IsKept_AndAMalformedHeightDropped()
    {
        var (page, _) = await Open(site, LongSong,
            KeepFirst(new { shown = new[] { BassVelocity }, hidden = Array.Empty<string>(), heights = new Dictionary<string, object> { [BassVelocity] = "tall", ["lane:fade"] = 500, ["lane:nothing"] = 60, ["section.mode"] = 60 } }));
        await using var _page = page;
        await page.Until(() => Lane(page, BassVelocity).IsVisibleAsync(), "the bass's velocity shown");
        var track = Lane(page, BassVelocity).Locator(".map-track");
        await Assert.That((await track.BoundingBoxAsync())!.Height).IsEqualTo(40f).Within(0.5f);
        // the malformed heights dropped, the one of no lane, and a value lane's, whose height is fixed
        await Assert.That((await Kept(page)).GetProperty("heights").EnumerateObject().Count()).IsEqualTo(0);

        // its edge dragged 40 pixels down: 80 pixels tall, drawn again at it, kept
        var edge = Lane(page, BassVelocity).GetByRole(AriaRole.Separator);
        await Assert.That(await edge.GetAttributeAsync("aria-label")).IsEqualTo("Bass velocity's height");
        var box = (await edge.BoundingBoxAsync())!;
        await page.Page.Mouse.MoveAsync(box.X + box.Width / 2, box.Y + box.Height / 2);
        await page.Page.Mouse.DownAsync();
        await page.Page.Mouse.MoveAsync(box.X + box.Width / 2, box.Y + box.Height / 2 + 20, new() { Steps = 4 });
        await page.Page.Mouse.MoveAsync(box.X + box.Width / 2, box.Y + box.Height / 2 + 40, new() { Steps = 4 });
        await page.Page.Mouse.UpAsync();
        await page.Until(async () => Math.Abs((await track.BoundingBoxAsync())!.Height - 80) < 0.5, "the lane 80 pixels tall");
        await Assert.That(await edge.GetAttributeAsync("aria-valuenow")).IsEqualTo("80");
        await Assert.That(await edge.GetAttributeAsync("aria-valuetext")).IsEqualTo("80 pixels");
        await Assert.That((await Drawing(page, BassVelocity)).Height).IsEqualTo(80);
        await Assert.That((await Kept(page)).GetProperty("heights").GetProperty(BassVelocity).GetInt32()).IsEqualTo(80);

        // ↓ on its edge, focused by the press, 8 pixels taller; End to its most
        await edge.PressAsync("ArrowDown");
        await Assert.That(await edge.GetAttributeAsync("aria-valuenow")).IsEqualTo("88");
        await edge.PressAsync("End");
        await Assert.That(await edge.GetAttributeAsync("aria-valuenow")).IsEqualTo("200");
        await edge.PressAsync("ArrowDown");
        await Assert.That(await edge.GetAttributeAsync("aria-valuenow")).IsEqualTo("200");
        await edge.PressAsync("ArrowUp");
        await Assert.That((await Kept(page)).GetProperty("heights").GetProperty(BassVelocity).GetInt32()).IsEqualTo(192);

        // as kept across a reload
        await page.Page.ReloadAsync();
        await page.FirstSong();
        await page.Until(() => Lane(page, BassVelocity).IsVisibleAsync(), "the bass's velocity shown again", 30);
        await page.Until(async () => Math.Abs((await Lane(page, BassVelocity).Locator(".map-track").BoundingBoxAsync())!.Height - 192) < 0.5, "the lane 192 pixels tall again");

        // and by the keyboard from its cells, the edge no tab stop: Shift+↑ 8 pixels shorter, Shift+↓ taller, kept, focus
        // staying on the cell
        await Assert.That(await Lane(page, BassVelocity).GetByRole(AriaRole.Separator).GetAttributeAsync("tabindex")).IsEqualTo("-1");
        var cell = Cell(page, BassVelocity, 1);
        await cell.FocusAsync();
        await cell.PressAsync("Shift+ArrowUp");
        await Assert.That(await Lane(page, BassVelocity).GetByRole(AriaRole.Separator).GetAttributeAsync("aria-valuenow")).IsEqualTo("184");
        await Assert.That((await Kept(page)).GetProperty("heights").GetProperty(BassVelocity).GetInt32()).IsEqualTo(184);
        await Assert.That((await Drawing(page, BassVelocity)).Height).IsEqualTo(184);
        await cell.PressAsync("Shift+ArrowDown");
        await cell.PressAsync("Shift+ArrowDown");
        await cell.PressAsync("Shift+ArrowDown");
        await Assert.That(await Lane(page, BassVelocity).GetByRole(AriaRole.Separator).GetAttributeAsync("aria-valuenow")).IsEqualTo("200");
        await Assert.That((await Kept(page)).GetProperty("heights").GetProperty(BassVelocity).GetInt32()).IsEqualTo(200);
        await Assert.That(await IsFocused(cell)).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ALanesSmallestStep_IsTwoPixelsApart_WhereItsHeightHasRoom_ItsScaleUnpaddedWhereItHasNone()
    {
        // the bass's velocity, its stems' range wide beside its smallest step, at its least height and at its most
        var (page, answer) = await Open(site, LongSong, Shown(BassVelocity));
        await using var _page = page;
        await page.Until(() => Lane(page, BassVelocity).IsVisibleAsync(), "the bass's velocity shown");
        var steps = Steps(answer.GetProperty("view"), "velocity", "bass");
        var smallest = SmallestStep(steps);
        var cell = Cell(page, BassVelocity, 1);
        var crowded = 0;
        foreach (var height in new[] { 40, 200 })
        {
            await cell.FocusAsync();
            if (height == 200)
                for (var i = 0; i < 20; i++) await cell.PressAsync("Shift+ArrowDown");
            var drawn = await Drawing(page, BassVelocity);
            await Assert.That(drawn.Height).IsEqualTo(height);
            var apart = smallest / (drawn.High - drawn.Low) * (height - 6);
            var stems = drawn.Stems.Where((_, i) => i % 2 == 1).Select(x => x[1]).ToArray();
            // every step and every stem inside the lane
            await Assert.That(drawn.Line.All(x => x[1] >= 3 - 0.051 && x[1] <= height - 3 + 0.051)).IsTrue();
            await Assert.That(stems.All(y => y >= 3 - 0.051 && y <= height - 3 + 0.051)).IsTrue();
            Console.WriteLine($"at {height} px: the smallest step {smallest} MIDI {apart:0.##} px apart, the scale {drawn.Low:0.##} to {drawn.High:0.##}");
            if (apart >= 2 - 1e-9) continue;
            // too short for it: the scale its range alone, no padding, the highest and the lowest drawn at its edges
            crowded++;
            var ys = drawn.Line.Select(x => x[1]).Concat(stems).ToArray();
            await Assert.That(ys.Min()).IsEqualTo(3).Within(0.051);
            await Assert.That(ys.Max()).IsEqualTo(height - 3).Within(0.051);
        }

        Console.WriteLine($"too short for its smallest step at {crowded} of 2 heights");
        await Assert.That(page.Errors).IsEmpty();
    }
}
