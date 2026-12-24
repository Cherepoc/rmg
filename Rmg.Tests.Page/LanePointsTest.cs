using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Playwright;
using static Rmg.Tests.Page.CursorTest;

namespace Rmg.Tests.Page;

/// <summary>
///     The playing lanes' points by the mouse (daw §5, Points are sets and Editing with the mouse, step E3b1): a lane's points
///     in an appearance one list, kept apart from the sets in the page's state, sent among them and written in the link beside
///     them; handles on the adjustment's axis, filled where the list is the appearance's own and hollow where it is its
///     section's for every appearance; a press selecting, a double click adding at the adjustment in force or removing, a drag
///     moving on the beat or the 16th and by the step, asking once; a point added after another gliding; Delete and G; the
///     list an edit writes, every appearance's copied into the appearance's own; the selection kept across a remake; the
///     line as it would play without them; Changes' rows and the messages.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class LanePointsTest(Site site)
{
    /// <summary>
    ///     A verse, a chorus three times and a bridge, [verse, chorus, verse, chorus, bridge, chorus], in 6/8, its beats eighths:
    ///     the bass resting in the bridge, the melody playing throughout.
    /// </summary>
    internal const string Song = "?song=lanes0";

    internal const string LanesKey = "rmg.map.lanes";

    internal const string Velocity = "lane:velocity:melody";

    internal const string Bridge = "the bridge";

    internal const int BridgeColumn = 4;

    internal static ILocator Lane(SongPage page, string key) => page.Page.Locator($".map-value-lanes [role=row][data-key='{key}']");

    internal static ILocator Cell(SongPage page, string key, int column) => Lane(page, key).Locator($"[role=gridcell][data-column='{column}']");

    internal static ILocator Handles(SongPage page, string key, int column) => Cell(page, key, column).Locator(".map-playing-handle");

    internal static Task<bool> IsFocused(ILocator element) => element.EvaluateAsync<bool>("x => x === document.activeElement");

    /// <summary>A script that keeps a choice of lanes shown before the page's first load alone.</summary>
    internal static string Shown(params string[] keys) =>
        $"if (!sessionStorage.getItem('kept')) {{ sessionStorage.setItem('kept', '1'); localStorage.setItem('{LanesKey}', {JsonSerializer.Serialize(JsonSerializer.Serialize(new { shown = keys, hidden = Array.Empty<string>(), heights = new { } }))}); }}";

    /// <summary>An edited link's fragment, of these point lists, as the page writes it (app.js encodeEdits).</summary>
    internal static string Edits(params JsonObject[] points) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(new JsonObject { ["points"] = new JsonArray([..points]) }.ToJsonString())).Replace('+', '-').Replace('/', '_').TrimEnd('=');

    /// <summary>A link's edits as the page wrote them (app.js decodeEdits' JSON).</summary>
    internal static JsonElement Decoded(string url)
    {
        var text = url[(url.IndexOf("edits=", StringComparison.Ordinal) + 6)..].Split('&')[0].Replace('-', '+').Replace('_', '/');
        return JsonDocument.Parse(Convert.FromBase64String(text.PadRight(text.Length + (4 - text.Length % 4) % 4, '='))).RootElement.Clone();
    }

    /// <summary>A point list of the song's at a column's section, of every appearance, or of the column's own where <paramref name="own" />.</summary>
    internal static JsonObject ListAt(JsonElement view, int column, string choice, string points, bool own = false)
    {
        var appearance = view.GetProperty("appearances")[column];
        var list = new JsonObject
        {
            ["section"] = appearance.GetProperty("section").GetInt64(), ["choice"] = choice, ["option"] = points, ["value"] = null, ["role"] = appearance.GetProperty("role").GetString(),
        };
        if (own) list["appearance"] = new JsonObject { ["ordinal"] = appearance.GetProperty("ordinal").GetInt32(), ["copy"] = appearance.GetProperty("copy").GetInt32() };
        return list;
    }

    /// <summary>The song's view, or another seed's, as the server serves it unedited.</summary>
    internal static async Task<JsonElement> View(Site site, string seed = "lanes0")
    {
        using var client = new HttpClient { BaseAddress = site.Address, Timeout = TimeSpan.FromSeconds(60) };
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/songs/generate") { Content = JsonContent.Create(new { seed }) };
        request.Headers.Accept.ParseAdd("application/json");
        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("view").Clone();
    }

    /// <summary>The editing view of the song at <paramref name="path" />, its lanes shown, the melody's velocity among them.</summary>
    internal static async Task<SongPage> OpenSong(Site site, string path, string? script = null)
    {
        var page = await SongPage.Open(site, path, script: script ?? Shown(Velocity, "lane:tempo"));
        await page.Page.SetViewportSizeAsync(1280, 900);
        await page.FirstSong();
        if (!await page.Page.Locator(".map").IsVisibleAsync())
        {
            await page.Until(() => page.Page.Locator("#map").IsVisibleAsync(), "the map offered");
            await page.Page.Locator("#map").ClickAsync();
        }

        await page.Until(async () => await page.Page.Locator(".map-block").CountAsync() > 0, "the map showing the song's sections", 30);
        await page.Until(() => Lane(page, Velocity).IsVisibleAsync(), "the melody's velocity shown", 30);
        await page.Settled(30);
        return page;
    }

    internal static async Task<int> ShownCount(SongPage page) => int.Parse(await page.Page.Locator(".map").GetAttributeAsync("data-shown") ?? "0");

    /// <summary>Does something that makes the song again, and waits for it made and shown: the one request it was made by.</summary>
    internal static async Task<SongRequest> Remade(SongPage page, Func<Task> act)
    {
        var before = (Requests: page.Requests.Count, Shown: await ShownCount(page));
        await act();
        await page.Until(async () => await ShownCount(page) > before.Shown, "the song made again and shown", 30);
        await page.Settled(30);
        var made = page.Since(before.Requests).Where(x => x.Ended == "200").ToArray();
        await Assert.That(made.Length).IsEqualTo(1).Because("one request for one change");
        return made[0];
    }

    /// <summary>Does something that shows the song again, from the server or kept, as undo and redo may, and waits for it shown.</summary>
    internal static async Task Shown(SongPage page, Func<Task> act)
    {
        var before = await ShownCount(page);
        await act();
        await page.Until(async () => await ShownCount(page) > before, "the song shown again", 30);
        await page.Settled(30);
    }

    /// <summary>The point lists a request asked for, among its sets, each "section choice option appearance", "-" for none, a bracket's by its bracket in place of its section.</summary>
    internal static string[] Lists(SongRequest request) =>
        request.Body.TryGetProperty("sets", out var sets)
            ? [..sets.EnumerateArray().Where(x => x.GetProperty("choice").GetString()!.StartsWith("lane.")).Select(x => string.Join(' ',
                x.TryGetProperty("section", out var section) ? section.GetInt64().ToString(CultureInfo.InvariantCulture) : x.GetProperty("bracket").GetString(),
                x.GetProperty("choice").GetString(), x.GetProperty("option").GetString(), x.TryGetProperty("appearance", out var at) ? $"{at.GetProperty("ordinal").GetInt32()}/{at.GetProperty("copy").GetInt32()}" : "-"))]
            : [];

    internal static long Section(JsonElement view, int column) => view.GetProperty("appearances")[column].GetProperty("section").GetInt64();

    internal static string AtOf(JsonElement view, int column) =>
        $"{view.GetProperty("appearances")[column].GetProperty("ordinal").GetInt32()}/{view.GetProperty("appearances")[column].GetProperty("copy").GetInt32()}";

    /// <summary>Where a point at a bar and a beat of a column's appearance plays, in seconds, by its bar's start and the song's one tempo.</summary>
    internal static double SecondsOf(JsonElement view, int column, int bar, double beat)
    {
        var appearance = view.GetProperty("appearances")[column];
        var start = view.GetProperty("bars")[appearance.GetProperty("firstBar").GetInt32() + bar - 1].GetDouble();
        return start + (beat - 1) * 60 / Bpm(view);
    }

    /// <summary>The song's tempo, which is one throughout.</summary>
    internal static double Bpm(JsonElement view) =>
        view.GetProperty("lanes").EnumerateArray().Single(x => x.GetProperty("name").GetString() == "tempo").GetProperty("steps")[0][1].GetDouble();

    /// <summary>Where a time is along a lane's cell of a column, in the window's pixels, its x, and its y at the cell's middle or <paramref name="y" /> from its top.</summary>
    internal static async Task<(double X, double Y)> PointOf(SongPage page, JsonElement view, string key, int column, double seconds, double? y = null)
    {
        var appearance = view.GetProperty("appearances")[column];
        var (start, end) = (appearance.GetProperty("start").GetDouble(), appearance.GetProperty("end").GetDouble());
        var box = (await Cell(page, key, column).BoundingBoxAsync())!;
        return (box.X + (seconds - start) / (end - start) * box.Width, box.Y + (y ?? box.Height / 2));
    }

    /// <summary>A handle's middle, in the window's pixels.</summary>
    internal static async Task<(double X, double Y)> Middle(ILocator handle)
    {
        var box = (await handle.BoundingBoxAsync())!;
        return (box.X + box.Width / 2, box.Y + box.Height / 2);
    }

    /// <summary>A cell focused, and so selected and brought into view, without the click that would put the cursor too.</summary>
    internal static async Task Reach(SongPage page, string key, int column)
    {
        var cell = Cell(page, key, column);
        await cell.FocusAsync();
        await page.Until(async () => await IsFocused(cell) && await cell.GetAttributeAsync("aria-selected") == "true", "the cell focused and selected");
    }

    /// <summary>A handle dragged by a number of pixels, <paramref name="keys" /> held down while it is.</summary>
    internal static async Task Drag(SongPage page, ILocator handle, double dx, double dy, params string[] keys)
    {
        var (x, y) = await Middle(handle);
        await page.Page.Mouse.MoveAsync((float)x, (float)y);
        await page.Page.Mouse.DownAsync();
        foreach (var key in keys)
            await page.Page.Keyboard.DownAsync(key);
        await page.Page.Mouse.MoveAsync((float)(x + dx), (float)(y + dy), new MouseMoveOptions { Steps = 6 });
        await page.Page.Mouse.UpAsync();
        foreach (var key in keys)
            await page.Page.Keyboard.UpAsync(key);
    }

    [Test]
    public async Task GAfterADoubleClickAndADrag_GlidesTheDraggedPoint_EachOneRequest_ThePointSelectedAcrossEachRemake()
    {
        var view = await View(site);
        await using var page = await OpenSong(site, Song);
        var section = Section(view, BridgeColumn);
        await Reach(page, Velocity, BridgeColumn);

        // a double click on the bridge's empty part, at its 2nd bar's first beat: a point at the adjustment in force, none,
        // the bridge's one list, as it plays once; filled, selected, named in the message by its bar in the bridge
        var (x, y) = await PointOf(page, view, Velocity, BridgeColumn, SecondsOf(view, BridgeColumn, 2, 1) + 0.05);
        var request = await Remade(page, () => page.Page.Mouse.DblClickAsync((float)x, (float)y));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{section} lane.velocity.melody 2:1:+0 -"]);
        await Assert.That(await page.Status()).StartsWith("Melody velocity in the bridge, bar 2 beat 1: +0, point added.");
        var handle = Handles(page, Velocity, BridgeColumn);
        await Assert.That(await handle.CountAsync()).IsEqualTo(1);
        await Assert.That(await handle.GetAttributeAsync("class")).Contains("is-selected");
        await Assert.That(await handle.GetAttributeAsync("class")).DoesNotContain("is-hollow");
        await Assert.That(await handle.GetAttributeAsync("title")).StartsWith("Bar 2 beat 1: +0 (");
        await Assert.That(await IsFocused(Cell(page, Velocity, BridgeColumn))).IsTrue();

        // dragged up, one request on release, louder; still selected after the song is made again
        request = await Remade(page, () => Drag(page, handle, 0, -8));
        var moved = Lists(request).Single().Split(' ')[2];
        await Assert.That(moved).Matches(@"^2:1:\+0\.\d+$");
        var louder = double.Parse(moved[4..], CultureInfo.InvariantCulture);
        await Assert.That(louder).IsGreaterThan(0.3).And.IsLessThan(0.6);
        await Assert.That(await page.Status()).StartsWith($"Melody velocity in the bridge, bar 2 beat 1: +{moved[5..]}, point moved.");
        await Assert.That(await handle.GetAttributeAsync("class")).Contains("is-selected");

        // G: the dragged point glides from the bridge's start
        request = await Remade(page, () => Cell(page, Velocity, BridgeColumn).PressAsync("g"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{section} lane.velocity.melody {moved}g -"]);
        await Assert.That(await page.Status()).StartsWith($"Melody velocity in the bridge, bar 2 beat 1: +{moved[5..]}, glides.");
        await Assert.That(await handle.GetAttributeAsync("class")).Contains("is-selected");

        // a point added after it, at the adjustment in force, glides by default; G makes it hold
        (x, y) = await PointOf(page, view, Velocity, BridgeColumn, SecondsOf(view, BridgeColumn, 3, 2) + 0.03);
        request = await Remade(page, () => page.Page.Mouse.DblClickAsync((float)x, (float)y));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{section} lane.velocity.melody {moved}g 3:2:{moved[4..]}g -"]);
        request = await Remade(page, () => Cell(page, Velocity, BridgeColumn).PressAsync("g"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{section} lane.velocity.melody {moved}g 3:2:{moved[4..]} -"]);
        await Assert.That(await page.Status()).StartsWith($"Melody velocity in the bridge, bar 3 beat 2: +{moved[5..]}, holds.");
        await Assert.That(await Handles(page, Velocity, BridgeColumn).CountAsync()).IsEqualTo(2);
        await Assert.That(await Handles(page, Velocity, BridgeColumn).Nth(1).GetAttributeAsync("class")).Contains("is-selected");

        // the line as it would play without them, faint, where they change the lane; and Changes' row
        await Assert.That(await Lane(page, Velocity).Locator(".map-playing-unadjusted").CountAsync()).IsEqualTo(1);
        await Assert.That(await Lane(page, "lane:tempo").Locator(".map-playing-unadjusted").CountAsync()).IsEqualTo(0);
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Assert.That(await page.Page.Locator(".map-points-row .map-take-target").TextContentAsync()).IsEqualTo("Melody velocity in the bridge: 2 points");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ADrag_SnapsToTheBeat_WithShiftToThe16th_AndWithCtrlStepsTheAdjustment_HeldInItsAppearance()
    {
        var view = await View(site);
        var section = Section(view, BridgeColumn);
        await using var page = await OpenSong(site, $"{Song}#edits={Edits(ListAt(view, BridgeColumn, "lane.velocity.melody", "2:1:+0"))}");
        await page.Until(async () => await Handles(page, Velocity, BridgeColumn).CountAsync() == 1, "the point's handle");
        // at the widest scale, a beat some pixels wide
        await page.Page.Locator(".map-zoom-in").ClickAsync();
        await page.Page.Locator(".map-zoom-in").ClickAsync();
        await Reach(page, Velocity, BridgeColumn);
        await Handles(page, Velocity, BridgeColumn).ScrollIntoViewIfNeededAsync();
        var handle = Handles(page, Velocity, BridgeColumn);
        var box = (await Cell(page, Velocity, BridgeColumn).BoundingBoxAsync())!;
        var appearance = view.GetProperty("appearances")[BridgeColumn];
        // a 3rd of a quarter along: an 8th, the meter's beat, on, and a 16th with Shift
        var quarter = box.Width / (appearance.GetProperty("end").GetDouble() - appearance.GetProperty("start").GetDouble()) * 60 / Bpm(view);
        var request = await Remade(page, () => Drag(page, handle, 0.3 * quarter, 0));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{section} lane.velocity.melody 2:1.5:+0 -"]);
        request = await Remade(page, () => Drag(page, handle, -0.3 * quarter, 0, "Shift"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{section} lane.velocity.melody 2:1.25:+0 -"]);

        // up by a few pixels: to the hundredth, and with Ctrl to the lane's step, 0.05
        request = await Remade(page, () => Drag(page, handle, 0, -7));
        var value = double.Parse(Lists(request).Single().Split(' ')[2].Split(':')[2], CultureInfo.InvariantCulture);
        await Assert.That(Math.Round(value * 100)).IsEqualTo(value * 100).Within(1e-9);
        await Assert.That(Math.Round(value / 0.05)).IsNotEqualTo(value / 0.05).Because($"{value}, 7 pixels up, at no step");
        request = await Remade(page, () => Drag(page, handle, 0, -4, "Control"));
        value = double.Parse(Lists(request).Single().Split(' ')[2].Split(':')[2], CultureInfo.InvariantCulture);
        await Assert.That(value / 0.05).IsEqualTo(Math.Round(value / 0.05)).Within(1e-9);

        // dragged past the appearance's start, held at its first beat
        var (left, _) = await Middle(handle);
        request = await Remade(page, () => Drag(page, handle, Math.Max(box.X, 0) - left - 40, 0));
        await Assert.That(Lists(request).Single().Split(' ')[2]).StartsWith("1:1:");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task APressOnAHandle_SelectsItPlacingNoCursor_DeleteRemovesIt_AndADoubleClickOnAHandleRemovesThatOne()
    {
        var view = await View(site);
        var section = Section(view, BridgeColumn);
        await using var page = await OpenSong(site, $"{Song}#edits={Edits(ListAt(view, BridgeColumn, "lane.velocity.melody", "2:1:+0.5 4:1:-0.5"))}");
        await page.Until(async () => await Handles(page, Velocity, BridgeColumn).CountAsync() == 2, "the points' handles");

        // the cursor put at the 1st chorus, then a press on the bridge's second handle: its cell focused and selected, the
        // point selected, the cursor where it was
        await Cell(page, Velocity, 1).ClickAsync();
        var cursor = await Cursor(page);
        await Cell(page, Velocity, BridgeColumn).ScrollIntoViewIfNeededAsync();
        var second = Handles(page, Velocity, BridgeColumn).Nth(1);
        await second.ClickAsync();
        await Assert.That(await IsFocused(Cell(page, Velocity, BridgeColumn))).IsTrue();
        await Assert.That(await Cell(page, Velocity, BridgeColumn).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(await second.GetAttributeAsync("class")).Contains("is-selected");
        await Assert.That(await Cursor(page)).IsEqualTo(cursor);

        // a click on the cell's empty part selects no point
        var (x, y) = await PointOf(page, view, Velocity, BridgeColumn, SecondsOf(view, BridgeColumn, 3, 1));
        await page.Page.Mouse.ClickAsync((float)x, (float)y);
        await Assert.That(await Cell(page, Velocity, BridgeColumn).Locator(".map-playing-handle.is-selected").CountAsync()).IsEqualTo(0);
        var before = page.Requests.Count;
        await Cell(page, Velocity, BridgeColumn).PressAsync("Delete");
        await Assert.That(await page.Status()).IsEqualTo("No point selected: press one, or double click it to remove it, or untick the row to remove them all");
        await Cell(page, Velocity, BridgeColumn).PressAsync("g");
        await Assert.That(await page.Status()).IsEqualTo("No point selected: press one, or double click it to remove it");
        // a cell with none says no more
        await Reach(page, Velocity, 1);
        await Cell(page, Velocity, 1).PressAsync("Delete");
        await Assert.That(await page.Status()).IsEqualTo("No point selected");
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Requests.Count).IsEqualTo(before);

        // Delete on the selected point removes it
        await second.ClickAsync();
        var request = await Remade(page, () => Cell(page, Velocity, BridgeColumn).PressAsync("Delete"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{section} lane.velocity.melody 2:1:+0.5 -"]);
        await Assert.That(await page.Status()).StartsWith("Melody velocity in the bridge, bar 4 beat 1: -0.5, point removed.");
        await Assert.That(await Handles(page, Velocity, BridgeColumn).CountAsync()).IsEqualTo(1);

        // a double click on the last removes it, the list with it
        request = await Remade(page, () => Handles(page, Velocity, BridgeColumn).DblClickAsync());
        await Assert.That(Lists(request)).IsEmpty();
        await Assert.That(await page.Status()).StartsWith("Melody velocity in the bridge, bar 2 beat 1: +0.5, point removed.");
        await Assert.That(await Handles(page, Velocity, BridgeColumn).CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task APointAddedInAChorusPlayingEveryChorussList_CopiesItIntoItsOwn_SayingSo_UndoneAndRedone()
    {
        var view = await View(site);
        var chorus = Section(view, 1);
        var every = $"{chorus} lane.velocity.melody 1:1:+0.5 -";
        await using var page = await OpenSong(site, $"{Song}#edits={Edits(ListAt(view, 1, "lane.velocity.melody", "1:1:+0.5"))}");
        await page.Until(async () => await Handles(page, Velocity, 5).CountAsync() == 1, "every chorus's handle");
        foreach (var column in new[] { 1, 3, 5 })
            await Assert.That(await Handles(page, Velocity, column).GetAttributeAsync("class")).Contains("is-hollow").Because($"column {column}");

        // a point added in the 2nd chorus: every chorus's list copied into its own, with the point, gliding from the held +0.5
        await Reach(page, Velocity, 3);
        var (x, y) = await PointOf(page, view, Velocity, 3, SecondsOf(view, 3, 3, 1) + 0.03);
        var request = await Remade(page, () => page.Page.Mouse.DblClickAsync((float)x, (float)y));
        var own = $"{chorus} lane.velocity.melody 1:1:+0.5 3:1:+0.5g {AtOf(view, 3)}";
        await Assert.That(Lists(request)).IsEquivalentTo([every, own]);
        await Assert.That(await page.Status()).StartsWith("Melody velocity in the 2nd chorus, bar 3 beat 1: +0.5, point added.");
        await Assert.That(await page.Status()).Contains("The 2nd chorus: points set here only, copied from every chorus'.");
        await Assert.That(await Handles(page, Velocity, 3).CountAsync()).IsEqualTo(2);
        await Assert.That(await Cell(page, Velocity, 3).Locator(".map-playing-handle.is-hollow").CountAsync()).IsEqualTo(0);
        foreach (var column in new[] { 1, 5 })
            await Assert.That(await Handles(page, Velocity, column).GetAttributeAsync("class")).Contains("is-hollow").Because($"column {column}");

        // undone, every chorus's alone again; redone, the 2nd chorus's own again, the link writing each
        await Shown(page, () => page.Page.Locator(".map-undo").ClickAsync());
        await Assert.That(await page.Status()).StartsWith("Undone: melody velocity in the 2nd chorus, bar 3 beat 1");
        await Assert.That(await Handles(page, Velocity, 3).CountAsync()).IsEqualTo(1);
        await Assert.That(await Handles(page, Velocity, 3).GetAttributeAsync("class")).Contains("is-hollow");
        await page.Until(() => Decoded(page.Page.Url).GetProperty("points").GetArrayLength() == 1, "the link with every chorus's list alone");
        await Shown(page, () => page.Page.Locator(".map-redo").ClickAsync());
        await Assert.That(await Handles(page, Velocity, 3).CountAsync()).IsEqualTo(2);
        await Assert.That(await Cell(page, Velocity, 3).Locator(".map-playing-handle.is-hollow").CountAsync()).IsEqualTo(0);
        await page.Until(() => Decoded(page.Page.Url).GetProperty("points").GetArrayLength() == 2, "the link with the 2nd chorus's own list again");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The selection's switch put at Every, by its button in the inspector.</summary>
    internal static async Task AtEvery(SongPage page)
    {
        var every = page.Page.Locator(".map-reach-option[data-reach='every']");
        await every.ClickAsync();
        await page.Until(async () => await every.GetAttributeAsync("aria-pressed") == "true", "the switch at Every");
    }

    [Test]
    public async Task AtEvery_ACellWithItsOwnList_EditsThatOne_AndOneWithoutEditsTheSectionsList()
    {
        var view = await View(site);
        var chorus = Section(view, 1);
        await using var page = await OpenSong(site, $"{Song}#edits={Edits(ListAt(view, 1, "lane.velocity.melody", "1:1:+0.5"))}");
        await page.Until(async () => await Handles(page, Velocity, 3).CountAsync() == 1, "every chorus's handle");

        // at This, a point in the 2nd chorus: its own list, copied
        await Reach(page, Velocity, 3);
        var (x, y) = await PointOf(page, view, Velocity, 3, SecondsOf(view, 3, 3, 1) + 0.03);
        var request = await Remade(page, () => page.Page.Mouse.DblClickAsync((float)x, (float)y));
        var every = $"{chorus} lane.velocity.melody 1:1:+0.5 -";
        await Assert.That(Lists(request)).IsEquivalentTo([every, $"{chorus} lane.velocity.melody 1:1:+0.5 3:1:+0.5g {AtOf(view, 3)}"]);

        // at Every, a point added in the 2nd chorus goes to its own list still, every chorus's left as it was
        await AtEvery(page);
        (x, y) = await PointOf(page, view, Velocity, 3, SecondsOf(view, 3, 5, 1) + 0.03);
        request = await Remade(page, () => page.Page.Mouse.DblClickAsync((float)x, (float)y));
        await Assert.That(Lists(request)).IsEquivalentTo([every, $"{chorus} lane.velocity.melody 1:1:+0.5 3:1:+0.5g 5:1:+0.5g {AtOf(view, 3)}"]);
        await Assert.That(await page.Page.Locator(".map-reach-option[data-reach='every']").GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        // G on it, and a drag of it, the same
        request = await Remade(page, () => Cell(page, Velocity, 3).PressAsync("g"));
        await Assert.That(Lists(request)).IsEquivalentTo([every, $"{chorus} lane.velocity.melody 1:1:+0.5 3:1:+0.5g 5:1:+0.5 {AtOf(view, 3)}"]);
        request = await Remade(page, () => Drag(page, Handles(page, Velocity, 3).Nth(2), 0, 8));
        var own = Lists(request).Single(x => !x.EndsWith(" -"));
        await Assert.That(own).Matches($@"^{chorus} lane\.velocity\.melody 1:1:\+0\.5 3:1:\+0\.5g 5:1:\+0\.0\d {AtOf(view, 3)}$");
        await Assert.That(Lists(request)).Contains(every);

        // the 3rd chorus, with no list of its own: at Every, every chorus's
        await Reach(page, Velocity, 5);
        await AtEvery(page);
        (x, y) = await PointOf(page, view, Velocity, 5, SecondsOf(view, 5, 3, 1) + 0.03);
        request = await Remade(page, () => page.Page.Mouse.DblClickAsync((float)x, (float)y));
        await Assert.That(Lists(request)).Contains($"{chorus} lane.velocity.melody 1:1:+0.5 3:1:+0.5g -");
        await Assert.That(await page.Status()).StartsWith("Melody velocity in every chorus, bar 3 beat 1: +0.5, point added.");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AtThis_TheLastPointOfEveryAppearancesList_IsNotRemoved_SayingWhere_AndAtEveryItIs()
    {
        var view = await View(site);
        await using var page = await OpenSong(site, $"{Song}#edits={Edits(ListAt(view, 1, "lane.velocity.melody", "1:1:+0.5"))}");
        await page.Until(async () => await Handles(page, Velocity, 3).CountAsync() == 1, "every chorus's handle");
        await Reach(page, Velocity, 3);
        var (before, history) = (page.Requests.Count, await page.Page.Locator(".map-undo").IsEnabledAsync());
        await Handles(page, Velocity, 3).DblClickAsync();
        await Assert.That(await page.Status()).IsEqualTo("The 2nd chorus plays every chorus' points: remove them at Every");
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Requests.Count).IsEqualTo(before);
        await Assert.That(await page.Page.Locator(".map-undo").IsEnabledAsync()).IsEqualTo(history).Because("no undo step for nothing done");

        // at Every, it is: the list gone
        await AtEvery(page);
        var request = await Remade(page, () => Handles(page, Velocity, 3).DblClickAsync());
        await Assert.That(Lists(request)).IsEmpty();
        await Assert.That(await page.Status()).StartsWith("Melody velocity in every chorus, bar 1 beat 1: +0.5, point removed.");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task APointAddedUnderARamp_GlidesToo_LeavingTheRampAsItWas()
    {
        var view = await View(site);
        var section = Section(view, BridgeColumn);
        await using var page = await OpenSong(site, $"{Song}#edits={Edits(ListAt(view, BridgeColumn, "lane.velocity.melody", "1:1:+0 5:1:+0.5g"))}");
        await page.Until(async () => await Handles(page, Velocity, BridgeColumn).CountAsync() == 2, "the ramp's handles");
        await Reach(page, Velocity, BridgeColumn);
        // halfway up the ramp, at the value it has there, gliding to it
        var (x, y) = await PointOf(page, view, Velocity, BridgeColumn, SecondsOf(view, BridgeColumn, 3, 1) + 0.03);
        var request = await Remade(page, () => page.Page.Mouse.DblClickAsync((float)x, (float)y));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{section} lane.velocity.melody 1:1:+0 3:1:+0.25g 5:1:+0.5g -"]);
        // and one added after the ramp, on the line it holds there, gliding from it as every point after another does
        (x, y) = await PointOf(page, view, Velocity, BridgeColumn, SecondsOf(view, BridgeColumn, 7, 1) + 0.03);
        request = await Remade(page, () => page.Page.Mouse.DblClickAsync((float)x, (float)y));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{section} lane.velocity.melody 1:1:+0 3:1:+0.25g 5:1:+0.5g 7:1:+0.5g -"]);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ADrag_IsHeldBetweenItsNeighbours()
    {
        var view = await View(site);
        var section = Section(view, BridgeColumn);
        await using var page = await OpenSong(site, $"{Song}#edits={Edits(ListAt(view, BridgeColumn, "lane.velocity.melody", "2:1:+0 4:1:-0.5"))}");
        await page.Until(async () => await Handles(page, Velocity, BridgeColumn).CountAsync() == 2, "the points' handles");
        await page.Page.Locator(".map-zoom-in").ClickAsync();
        await page.Page.Locator(".map-zoom-in").ClickAsync();
        await Reach(page, Velocity, BridgeColumn);
        var first = Handles(page, Velocity, BridgeColumn).First;
        await first.ScrollIntoViewIfNeededAsync();
        var (from, _) = await Middle(first);
        var (to, _) = await Middle(Handles(page, Velocity, BridgeColumn).Nth(1));
        // dragged three times as far as its neighbour: held before it, on a beat, the neighbour as it was
        var request = await Remade(page, () => Drag(page, first, 3 * (to - from), 0));
        var listed = Lists(request).Single().Split(' ');
        var points = listed[2..^1];
        await Assert.That(points.Length).IsEqualTo(2);
        await Assert.That(points[1]).IsEqualTo("4:1:-0.5");
        await Assert.That(int.Parse(points[0].Split(':')[0])).IsEqualTo(3).Because($"{string.Join(' ', points)}: in the bar before its neighbour's");
        await Assert.That(points[0]).EndsWith(":+0");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheLink_KeepsTwoPointsInOneAppearance_ApartFromTheSets_RoundTrip_AndChangesRemovesThem()
    {
        var view = await View(site);
        var bridge = Section(view, BridgeColumn);
        var list = ListAt(view, BridgeColumn, "lane.tempo", "1:1:1.1 3:2.5:0.9g");
        await using var page = await OpenSong(site, $"{Song}#edits={Edits(list)}");
        await page.Until(async () => await Handles(page, "lane:tempo", BridgeColumn).CountAsync() == 2, "the tempo's handles");

        // sent among the sets, the song's tempo lane served as it would play without them too, drawn faint
        var made = page.Requests.Last(x => x.Ended == "200");
        await Assert.That(Lists(made)).IsEquivalentTo([$"{bridge} lane.tempo 1:1:1.1 3:2.5:0.9g -"]);
        await Assert.That(await Lane(page, "lane:tempo").Locator(".map-playing-unadjusted").CountAsync()).IsEqualTo(1);
        await Assert.That(await Handles(page, "lane:tempo", BridgeColumn).First.GetAttributeAsync("title")).StartsWith("Bar 1 beat 1: ×1.10 (");

        // the link the page writes keeps them in points of their own, beside no sets, and a page opened by it plays them
        await page.Until(() => page.Page.Url.Contains("#edits=") && page.Page.Url.Contains("&v="), "the link written with its edits and version");
        var edits = Decoded(page.Page.Url);
        await Assert.That(edits.TryGetProperty("sets", out _)).IsFalse();
        await Assert.That(edits.GetProperty("points").GetArrayLength()).IsEqualTo(1);
        await Assert.That(edits.GetProperty("points")[0].GetProperty("option").GetString()).IsEqualTo("1:1:1.1 3:2.5:0.9g");
        await using (var again = await OpenSong(site, SongPage.PathOf(page.Page.Url)))
        {
            await again.Until(async () => await Handles(again, "lane:tempo", BridgeColumn).CountAsync() == 2, "the tempo's handles again");
            await Assert.That(Lists(again.Requests.Last(x => x.Ended == "200"))).IsEquivalentTo([$"{bridge} lane.tempo 1:1:1.1 3:2.5:0.9g -"]);
            await Assert.That(again.Errors).IsEmpty();
        }

        // Changes: a row for the list, its ✕ taking it out
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        var row = page.Page.Locator(".map-points-row");
        await Assert.That(await row.Locator(".map-take-target").TextContentAsync()).IsEqualTo("Tempo in the bridge: 2 points");
        var request = await Remade(page, () => row.Locator(".map-remove").ClickAsync());
        await Assert.That(Lists(request)).IsEmpty();
        await Assert.That(await page.Status()).StartsWith("Tempo in the bridge: points removed.");
        await Assert.That(await Handles(page, "lane:tempo", BridgeColumn).CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     A point added in the ending's cell (daw §5, the brackets) is the ending's list, sent by its bracket in place of a section,
    ///     its handle filled, its Playing block the bracket's, without This and Every; named in the message and in Changes by the
    ///     ending; the link keeping it by its bracket, round trip.
    /// </summary>
    [Test]
    public async Task APointAddedInTheEndingsCell_IsTheEndingsList_ByItsBracket_RoundTrip()
    {
        const string tempo = "lane:tempo";
        var view = await View(site);
        var ending = view.GetProperty("ending");
        var (start, end) = (ending.GetProperty("start").GetDouble(), ending.GetProperty("end").GetDouble());
        var column = view.GetProperty("appearances").GetArrayLength();
        await using var page = await OpenSong(site, Song);
        var cell = Cell(page, tempo, column);
        await Assert.That(await cell.GetAttributeAsync("data-place")).IsEqualTo("ending");
        await Reach(page, tempo, column);

        // a double click a little after the ending's start: a point at its first beat, ×1, the ending's own list
        var box = (await cell.BoundingBoxAsync())!;
        var x = box.X + 0.15 / (end - start) * box.Width;
        var request = await Remade(page, () => page.Page.Mouse.DblClickAsync((float)x, (float)(box.Y + box.Height / 2)));
        await Assert.That(Lists(request)).IsEquivalentTo(["ending lane.tempo 1:1:1 -"]);
        await Assert.That(await page.Status()).StartsWith("Tempo in the ending, bar 1 beat 1: ×1.00, point added.");
        var handle = Handles(page, tempo, column);
        await Assert.That(await handle.CountAsync()).IsEqualTo(1);
        await Assert.That(await handle.GetAttributeAsync("class")).DoesNotContain("is-hollow");
        await Assert.That(await handle.GetAttributeAsync("class")).Contains("is-selected");

        // its Playing block the ending's: its box ticked, its point's line, the song's bar beside the ending's, no This and Every
        var block = page.Page.Locator($".map-selected .map-playing-block[data-lane='{tempo}']");
        await Assert.That(await block.Locator(".map-set-box").IsCheckedAsync()).IsTrue();
        await Assert.That(await block.Locator(".map-point-line").CountAsync()).IsEqualTo(1);
        var firstBar = view.GetProperty("appearances")[column - 1].GetProperty("firstBar").GetInt32() + view.GetProperty("appearances")[column - 1].GetProperty("barCount").GetInt32();
        await Assert.That(await block.Locator(".map-point-place").TextContentAsync()).IsEqualTo($"Bar 1 ({firstBar + 1}), beat 1");
        await Assert.That(await block.Locator(".map-points-link").CountAsync()).IsEqualTo(0);

        // a step of its slider makes it slower there, the ending's list still
        request = await Remade(page, () => block.Locator(".map-point-line input[type=range]").PressAsync("ArrowLeft"));
        await Assert.That(Lists(request)).IsEquivalentTo(["ending lane.tempo 1:1:0.99 -"]);

        // the link keeps it by its bracket, no section, and a page opened by it plays it
        await page.Until(() => page.Page.Url.Contains("#edits=") && page.Page.Url.Contains("&v="), "the link written with its edits and version");
        var list = Decoded(page.Page.Url).GetProperty("points")[0];
        await Assert.That(list.GetProperty("bracket").GetString()).IsEqualTo("ending");
        await Assert.That(list.TryGetProperty("section", out _)).IsFalse();
        await using (var again = await OpenSong(site, SongPage.PathOf(page.Page.Url)))
        {
            await again.Until(async () => await Handles(again, tempo, column).CountAsync() == 1, "the ending's handle again");
            await Assert.That(Lists(again.Requests.Last(x => x.Ended == "200"))).IsEquivalentTo(["ending lane.tempo 1:1:0.99 -"]);
            await Assert.That(again.Errors).IsEmpty();
        }

        // Changes: its row by the ending
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Assert.That(await page.Page.Locator(".map-points-row .map-take-target").TextContentAsync()).IsEqualTo("Tempo in the ending: a point");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ALinksPointLists_AreReadByTheirLanes_TheMalformedLeftUnsent()
    {
        var view = await View(site);
        var bridge = Section(view, BridgeColumn);
        // one list read; one past the velocity's most, one of a part the lane is not for, two points at one place, a
        // read-only lane's and a lane's of no part where it takes one, each left out
        var edits = Edits(ListAt(view, BridgeColumn, "lane.velocity.melody", "1:1:+0.3 3:2.25:-1g"), ListAt(view, 1, "lane.velocity.melody", "1:1:+2"),
            ListAt(view, 1, "lane.reverb.drum", "1:1:+1"), ListAt(view, 2, "lane.velocity.melody", "1:1:+0 1:1:+0.1"), ListAt(view, 1, "lane.legato.melody", "1:1:+1"),
            ListAt(view, 1, "lane.velocity", "1:1:+0"));
        await using var page = await OpenSong(site, $"{Song}#edits={edits}");
        await page.Until(async () => await Handles(page, Velocity, BridgeColumn).CountAsync() == 2, "the read list's handles");
        await Assert.That(Lists(page.Requests.Last(x => x.Ended == "200"))).IsEquivalentTo([$"{bridge} lane.velocity.melody 1:1:+0.3 3:2.25:-1g -"]);
        await Assert.That(await page.Page.Locator(".map-playing-handle").CountAsync()).IsEqualTo(2);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ADoubleClick_WhereNoPointIsTaken_SaysWhy_AskingNothing()
    {
        await using var page = await OpenSong(site, Song, Shown(Velocity, "lane:legato:melody"));
        await page.Until(() => Lane(page, "lane:legato:melody").IsVisibleAsync(), "the read-only lane shown");
        var before = page.Requests.Count;

        // a read-only lane: its description
        await Cell(page, "lane:legato:melody", 1).DblClickAsync();
        await Assert.That(await page.Status()).IsEqualTo("Melody legato: Read-only: an on/off mark, which adding cannot adjust.");
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Requests.Count).IsEqualTo(before);
        await Assert.That(await page.Page.Locator(".map-playing-handle").CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     The Swing lane of a song that swings its 16ths' pairs takes points (daw §5, step E5): no reason against them, a double
    ///     click placing one at a pair's start, between the meter's beats, a drag with Shift and the stepper moving it by pairs,
    ///     and its slider straightening the bridge alone, the lane's line without it drawn under it.
    /// </summary>
    [Test]
    public async Task TheSwingLane_TakesPointsAtItsPairs_InASongThatSwings()
    {
        const string swing = "lane:swing";
        const int bridge = 5;
        var view = await View(site, "lanes45");
        await Assert.That(view.GetProperty("appearances")[bridge].GetProperty("role").GetString()).IsEqualTo("bridge");
        var section = Section(view, bridge);
        await using var page = await OpenSong(site, "?song=lanes45", Shown(Velocity, swing));
        await page.Until(() => Lane(page, swing).IsVisibleAsync(), "the Swing lane shown");
        await Assert.That(await Lane(page, swing).GetAttributeAsync("class")).DoesNotContain("is-read-only");
        await Assert.That(await Lane(page, swing).GetByRole(AriaRole.Rowheader).GetAttributeAsync("title")).DoesNotContain("not swing").And.DoesNotContain("No points");
        await page.Page.Locator(".map-zoom-in").ClickAsync();
        await page.Page.Locator(".map-zoom-in").ClickAsync();
        await Reach(page, swing, bridge);
        await Cell(page, swing, bridge).ScrollIntoViewIfNeededAsync();

        // its bar's 2nd beat's second 8th, where a pair of 16ths starts
        var (x, y) = await PointOf(page, view, swing, bridge, SecondsOf(view, bridge, 1, 2.5) + 0.02);
        var request = await Remade(page, () => page.Page.Mouse.DblClickAsync((float)x, (float)y));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{section} lane.swing 1:2.5:+0 -"]);
        await Assert.That(await page.Status()).StartsWith("Swing in the bridge, bar 1 beat 2.5: +0, point added.");

        // a 16th on with Shift, and more: the next pair's start; a step earlier, back
        var handle = Handles(page, swing, bridge);
        var box = (await Cell(page, swing, bridge).BoundingBoxAsync())!;
        var appearance = view.GetProperty("appearances")[bridge];
        var quarter = box.Width / (appearance.GetProperty("end").GetDouble() - appearance.GetProperty("start").GetDouble()) * 60 / Bpm(view);
        request = await Remade(page, () => Drag(page, handle, 0.35 * quarter, 0, "Shift"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{section} lane.swing 1:3:+0 -"]);
        var line = page.Page.Locator($".map-selected .map-playing-block[data-lane='{swing}'] .map-point-line");
        await Shown(page, () => line.GetByRole(AriaRole.Button, new() { Name = "A pair earlier" }).ClickAsync());
        await Assert.That(await handle.GetAttributeAsync("data-beat")).IsEqualTo("2.5");

        // straightened by its slider's least, an eighth of a beat, a quarter of the song's pair: from the point on the lane plays
        // 0, the line as it would play without it drawn under it
        await Assert.That(await line.Locator("input[type=range]").GetAttributeAsync("max")).IsEqualTo("0.125");
        request = await Remade(page, () => line.Locator("input[type=range]").PressAsync("Home"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{section} lane.swing 1:2.5:-0.125 -"]);
        await Assert.That(await handle.GetAttributeAsync("title")).StartsWith("Bar 1 beat 2.5: -0.125 (0 beats here)");
        await Assert.That(await Lane(page, swing).Locator(".map-playing-unadjusted").CountAsync()).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     The Swing lane says why a section whose meter holds no pair of the song's takes no points, by the server's words, on a
    ///     double click and in its Playing block, with none asked for, while the sections beside it take them.
    /// </summary>
    [Test]
    public async Task TheSwingLane_InASectionWhoseMeterPairsNothing_SaysWhy()
    {
        const string swing = "lane:swing";
        const string why = "Swing: no pair swings there, as its meter groups its notes otherwise";
        var view = await View(site, "lanes13");
        await Assert.That(view.GetProperty("appearances")[BridgeColumn].GetProperty("role").GetString()).IsEqualTo("bridge");
        // the song in 4/4, its bridge set to 6/8, whose 8ths go in threes
        var edits = new JsonObject { ["sets"] = new JsonArray(ListAt(view, BridgeColumn, "section.meter", "6/8")) }.ToJsonString();
        var written = Convert.ToBase64String(Encoding.UTF8.GetBytes(edits)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        await using var page = await OpenSong(site, $"?song=lanes13#edits={written}", Shown(Velocity, swing));
        await page.Until(() => Lane(page, swing).IsVisibleAsync(), "the Swing lane shown");
        await Reach(page, swing, BridgeColumn);
        await Assert.That(await page.Page.Locator($".map-selected .map-playing-block[data-lane='{swing}']").TextContentAsync()).Contains(why);
        var before = page.Requests.Count;
        await Cell(page, swing, BridgeColumn).DblClickAsync();
        await Assert.That(await page.Status()).IsEqualTo(why);
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Requests.Count).IsEqualTo(before);

        await Reach(page, swing, 1);
        var request = await Remade(page, () => Cell(page, swing, 1).DblClickAsync());
        await Assert.That(Lists(request).Single()).Contains(" lane.swing ");
        await Assert.That(page.Errors).IsEmpty();
    }
}
