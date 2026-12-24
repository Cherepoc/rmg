using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     Your set values, made in How it plays at a cell (map.js, sets.js): a rhythm slider and a figure's select each
///     sending a set, the cell's ● badge, Remove, All drums writing one set per drum role that plays, Undo and Redo, the
///     sets carried by the link, a figure a rule of the section played otherwise saying so, and a set's row in Changes
///     selecting its cell. Each change asks for the song with its sets (the request's <c>sets</c>).
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class SetTest(Site site)
{
    /// <summary>
    ///     The map of the song on the page opened, a song of three sections at least in which the part given plays, its
    ///     view as the server answered it.
    /// </summary>
    private static async Task<JsonElement> OpenMap(SongPage page, string part)
    {
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        for (var tries = 0; ; tries++)
        {
            var view = (await response.JsonAsync())!.Value.GetProperty("view").Clone();
            var blocks = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
            var plays = view.GetProperty("appearances").EnumerateArray().Any(x => x.GetProperty("plays").EnumerateArray().Any(p => p.GetString() == part));
            if ((blocks >= 3 && plays) || tries == 16)
            {
                await page.Until(async () => await page.Page.Locator(".map-blocks .map-block").CountAsync() == blocks, "the map showing the song's sections");
                return view;
            }
            // the song panel's Generate, out of sight behind the editing view
            response = await page.Page.RunAndWaitForResponseAsync(() => page.Page.Locator("#generate").DispatchEventAsync("click"), IsView);
            await page.Until(() => page.IsGenerateEnabled(), "the next song arriving");
        }
    }

    private static bool IsView(IResponse x) => x.Url.EndsWith("api/songs/generate") && x.Request.Headers.GetValueOrDefault("accept") == "application/json";

    private static async Task<int> Shown(SongPage page) => int.Parse(await page.Page.Locator(".map").GetAttributeAsync("data-shown") ?? "0");

    /// <summary>Does something that makes the song again, and waits for it made and shown: the request it was made by, null where the page had its answer kept.</summary>
    private static async Task<SongRequest?> Remade(SongPage page, Func<Task> act)
    {
        var before = (Requests: page.Requests.Count, Shown: await Shown(page));
        await act();
        await page.Until(async () => await Shown(page) > before.Shown, "the song made again and shown");
        await page.Settled();
        return page.Since(before.Requests).LastOrDefault(x => x.Ended == "200");
    }

    /// <summary>The sets a request asked for, each "section choice option value", the value "-" for none; none, empty.</summary>
    private static string[] Sets(SongRequest request) =>
        request.Body.TryGetProperty("sets", out var sets)
            ? [..sets.EnumerateArray().Select(x => $"{x.GetProperty("section").GetInt64()} {x.GetProperty("choice").GetString()} {x.GetProperty("option").GetString()} {(x.GetProperty("value").ValueKind == JsonValueKind.Null ? "-" : x.GetProperty("value").GetDouble().ToString("0.##", System.Globalization.CultureInfo.InvariantCulture))}")]
            : [];

    /// <summary>The first column a part plays in.</summary>
    private static int ColumnOf(JsonElement view, string part) =>
        view.GetProperty("appearances").EnumerateArray().Select((x, i) => (x, i)).First(a => a.x.GetProperty("plays").EnumerateArray().Any(p => p.GetString() == part)).i;

    private static ILocator Cell(SongPage page, string part, int column) => page.Page.Locator($".map-cell[data-part='{part}']").Nth(column);

    private static long Section(JsonElement view, int column) => view.GetProperty("appearances")[column].GetProperty("section").GetInt64();

    /// <summary>A cell selected, and How it plays unfolded under it.</summary>
    private static async Task Unfold(SongPage page, ILocator cell)
    {
        await cell.ClickAsync();
        var how = page.Page.Locator(".map-selected .map-how-plays");
        if (await how.GetAttributeAsync("open") is null) await how.Locator(":scope > summary").ClickAsync();
        await page.Until(async () => await how.GetAttributeAsync("open") is not null, "How it plays unfolded");
    }

    /// <summary>A slider moved and let go of, as a hand would.</summary>
    private static Task Slide(SongPage page, string id, double value) => page.Page.EvaluateAsync(
        "([id, value]) => { const range = document.getElementById(id); range.value = String(value); range.dispatchEvent(new Event('input', { bubbles: true })); range.dispatchEvent(new Event('change', { bubbles: true })); }",
        new object[] { id, value });

    private static Task<int> SetBadges(ILocator cell) => cell.Locator(".map-set-badge").CountAsync();

    /// <summary>A rhythm set moved by its slider at a bass cell, which the song is made again with.</summary>
    private static async Task<(JsonElement View, int Column, SongRequest? Request)> SetBassFullness(SongPage page, double value)
    {
        var view = await OpenMap(page, "bass");
        var column = ColumnOf(view, "bass");
        await Unfold(page, Cell(page, "bass", column));
        var request = await Remade(page, () => Slide(page, "map-set-rhythm-bass-fullness", value));
        return (view, column, request);
    }

    [Test]
    public async Task ASlider_SendsARhythmSetWithItsValue_AndTheCellGetsItsBadge()
    {
        await using var page = await SongPage.Open(site);
        var (view, column, request) = await SetBassFullness(page, 0.75);

        await Assert.That(Sets(request!)).IsEquivalentTo([$"{Section(view, column)} rhythm.bass fullness 0.75"]);
        await page.Until(async () => await SetBadges(Cell(page, "bass", column)) == 1, "the ● badge");
        await Assert.That(await Cell(page, "bass", column).GetAttributeAsync("aria-label")).EndsWith(", overridden");
        // every appearance of its section, and nothing else
        var section = Section(view, column);
        var columns = view.GetProperty("appearances").EnumerateArray().Select((x, i) => (x, i)).Where(a => a.x.GetProperty("section").GetInt64() == section).Select(a => a.i).ToArray();
        foreach (var c in columns) await Assert.That(await SetBadges(Cell(page, "bass", c))).IsEqualTo(1);
        await Assert.That(await page.Page.Locator(".map-set-badge").CountAsync()).IsEqualTo(columns.Length);
        var row = page.Page.Locator(".map-selected .map-set").Filter(new() { Has = page.Page.Locator("#map-set-rhythm-bass-fullness") });
        await Assert.That(await row.Locator(".map-set-state").TextContentAsync()).Contains("toward fuller, overridden");
        await Assert.That(await page.Page.Locator("#map-set-rhythm-bass-fullness").InputValueAsync()).IsEqualTo("0.75");
        await Assert.That(await page.Status()).StartsWith("Bass' ");
        await Assert.That(await page.Status()).Contains(", overridden.");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AFiguresSelect_SendsAPoolSet()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, "bass");
        var column = ColumnOf(view, "bass");
        await Unfold(page, Cell(page, "bass", column));
        var figure = page.Page.Locator("#map-set-figure-bass");
        await Assert.That(await figure.InputValueAsync()).IsNotEmpty();

        var request = await Remade(page, () => figure.SelectOptionAsync("eighths"));
        await Assert.That(Sets(request!)).IsEquivalentTo([$"{Section(view, column)} figure.bass eighths -"]);
        await page.Until(async () => await page.Page.Locator("#map-set-figure-bass").InputValueAsync() == "eighths", "the figure shown as set");
        var row = page.Page.Locator(".map-selected .map-set").Filter(new() { Has = page.Page.Locator("#map-set-figure-bass") });
        await Assert.That(await row.Locator(".map-set-state").TextContentAsync()).StartsWith("Overridden");
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Assert.That(await page.Page.Locator("#map-changes .map-set-row").TextContentAsync()).Contains("Bass' figure in ");
        await Assert.That(await page.Page.Locator("#map-changes .map-set-row").TextContentAsync()).Contains(": a pulse in even 8ths, overridden");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task Remove_TakesASetOut()
    {
        await using var page = await SongPage.Open(site);
        var (_, column, _) = await SetBassFullness(page, 0.25);
        await page.Until(async () => await SetBadges(Cell(page, "bass", column)) == 1, "the ● badge");

        // its box unticked
        var row = page.Page.Locator(".map-selected .map-set").Filter(new() { Has = page.Page.Locator("#map-set-rhythm-bass-fullness") });
        var request = await Remade(page, () => row.Locator(".map-set-box").ClickAsync());
        if (request is not null) await Assert.That(Sets(request)).IsEmpty();
        await page.Until(async () => await SetBadges(Cell(page, "bass", column)) == 0, "the badge gone");
        await Assert.That(await page.Status()).StartsWith("Bass' ");
        await Assert.That(await page.Status()).Contains(": override removed.");
        await Assert.That(await row.Locator(".map-set-state").TextContentAsync()).IsEqualTo("");
        await Assert.That(await row.Locator(".map-set-box").IsCheckedAsync()).IsFalse();
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Assert.That(await page.Page.Locator("#map-changes .map-no-changes").CountAsync()).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AllDrums_WritesOneSetPerRoleThatPlays()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, "drum");
        var column = ColumnOf(view, "drum");
        var section = Section(view, column);
        var appearance = view.GetProperty("appearances")[column];
        var playing = new[] { "ground", "backbeat", "time", "colour" }.Where(role => appearance.GetProperty("chosen").TryGetProperty($"feel.{role}", out _)).ToArray();
        var rhythms = view.GetProperty("rhythms");
        await Unfold(page, Cell(page, "drum", column));
        await Assert.That(await page.Page.Locator(".map-drum-tab[aria-selected='true']").TextContentAsync()).IsEqualTo("All drums");

        var request = await Remade(page, () => Slide(page, "map-set-drums-fullness", 0.25));
        var expected = playing.Select(role => $"{section} rhythm.{role} fullness {Math.Min(rhythms.GetProperty($"rhythm.{role}").GetProperty("fullness").GetDouble() + 0.25, 1).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}");
        await Assert.That(Sets(request!)).IsEquivalentTo(expected);
        await page.Until(async () => await SetBadges(Cell(page, "drum", column)) == 1, "the drums' ● badge");
        var row = page.Page.Locator(".map-selected .map-set").Filter(new() { Has = page.Page.Locator("#map-set-drums-fullness") });
        await Assert.That(await row.Locator(".map-set-state").TextContentAsync()).IsEqualTo("A step toward fuller, overridden");
        // a role that does not play here says so
        if (playing.Length < 4) await Assert.That(await page.Page.Locator(".map-selected .map-drum-panel").InnerTextAsync()).Contains("not played here");

        // one row in Changes while the roles agree
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        var rows = page.Page.Locator("#map-changes .map-set-row");
        await Assert.That(await rows.CountAsync()).IsEqualTo(playing.Length > 1 ? 1 : playing.Length);
        if (playing.Length > 1) await Assert.That(await rows.First.TextContentAsync()).StartsWith("Drums' ");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task UndoAndRedo_StepThroughTheSets()
    {
        await using var page = await SongPage.Open(site);
        var (view, column, _) = await SetBassFullness(page, 0.25);
        var section = Section(view, column);
        var request = await Remade(page, () => Slide(page, "map-set-rhythm-bass-fullness", 1));
        await Assert.That(Sets(request!)).IsEquivalentTo([$"{section} rhythm.bass fullness 1"]);
        var slider = page.Page.Locator("#map-set-rhythm-bass-fullness");

        request = await Remade(page, () => page.Page.Keyboard.PressAsync("Control+z"));
        await page.Until(async () => await slider.InputValueAsync() == "0.25", "undone to the first set");
        if (request is not null) await Assert.That(Sets(request)).IsEquivalentTo([$"{section} rhythm.bass fullness 0.25"]);
        await Assert.That(await page.Status()).StartsWith("Undone: ");
        await Remade(page, () => page.Page.Locator(".map-header .map-undo").ClickAsync());
        await page.Until(async () => await SetBadges(Cell(page, "bass", column)) == 0, "undone to the song's own");
        await Remade(page, () => page.Page.Keyboard.PressAsync("Control+Shift+z"));
        await page.Until(async () => await slider.InputValueAsync() == "0.25", "redone to the first set");
        await Remade(page, () => page.Page.Keyboard.PressAsync("Control+y"));
        await page.Until(async () => await slider.InputValueAsync() == "1", "redone to the second");
        await Assert.That(await page.Page.Locator(".map-header .map-redo").IsDisabledAsync()).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheLink_CarriesTheSets_AndOpensWithThem()
    {
        await using var page = await SongPage.Open(site);
        await page.Page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        var (_, column, request) = await SetBassFullness(page, 0.75);
        var seed = await page.Seed();
        var set = Sets(request!);

        await page.CloseMap();
        await page.Page.Locator("#share").ClickAsync();
        await page.Until(async () => await page.Page.Locator("#share-label").TextContentAsync() == "Copied", "the link copied");
        var copied = await page.Page.EvaluateAsync<string>("() => navigator.clipboard.readText()");
        await Assert.That(copied).Contains("edits=");

        await using var opened = await SongPage.Open(site, SongPage.PathOf(copied));
        await opened.FirstSong();
        await opened.Until(async () => (await opened.Status()).StartsWith("An edited song: 1 change."), "the edited link said");
        await Assert.That(Sets(opened.Requests.First(x => x.Ended == "200"))).IsEquivalentTo(set);
        await Assert.That(await opened.Seed()).IsEqualTo(seed);

        await opened.Page.Locator("#status-actions").GetByRole(AriaRole.Button, new() { Name = "Map & edit", Exact = true }).ClickAsync();
        await opened.Until(async () => await opened.Page.Locator("#map-changes .map-set-row").CountAsync() == 1, "the set listed");
        await Assert.That(await opened.Page.Locator("#map-changes .map-set-row").TextContentAsync()).Contains("toward fuller, overridden");
        await opened.Until(async () => await SetBadges(Cell(opened, "bass", column)) == 1, "the badge on the opened song");
        await Assert.That(page.Errors).IsEmpty();
        await Assert.That(opened.Errors).IsEmpty();
    }

    [Test]
    public async Task AFigureARuleOverrode_ShowsItsRule()
    {
        await using var page = await SongPage.Open(site);
        // the server's answer to a song with a figure set, made to say a rule of its section played the part's own rhythm,
        // as a calm section does
        const string rule = "a calm section plays its parts' usual rhythms";
        await page.Page.RouteAsync("**/api/songs/generate", async route =>
        {
            var response = await route.FetchAsync();
            var body = JsonNode.Parse(route.Request.PostData ?? "{}")!.AsObject();
            if (response.Status != 200 || body["sets"] is not JsonArray sets || route.Request.Headers.GetValueOrDefault("accept") != "application/json")
            {
                await route.FulfillAsync(new RouteFulfillOptions { Response = response });
                return;
            }
            var answer = JsonNode.Parse(await response.TextAsync())!.AsObject();
            var view = answer["view"]!.AsObject();
            foreach (var set in sets.Where(x => x!["choice"]!.GetValue<string>() == "figure.bass"))
            {
                var section = set!["section"]!.GetValue<long>();
                view["edits"]!["overridden"]!.AsArray().Add(new JsonObject { ["what"] = "set", ["rule"] = rule, ["section"] = section, ["choice"] = "figure.bass" });
                foreach (var appearance in view["appearances"]!.AsArray().Where(x => x!["section"]!.GetValue<long>() == section))
                    appearance!["chosen"]!.AsObject().Remove("figure.bass");
            }
            await route.FulfillAsync(new RouteFulfillOptions { Status = 200, ContentType = "application/json", Body = answer.ToJsonString() });
        });
        var view = await OpenMap(page, "bass");
        var column = ColumnOf(view, "bass");
        await Unfold(page, Cell(page, "bass", column));

        await Remade(page, () => page.Page.Locator("#map-set-figure-bass").SelectOptionAsync("eighths"));
        var row = page.Page.Locator(".map-selected .map-set").Filter(new() { Has = page.Page.Locator("#map-set-figure-bass") });
        await page.Until(async () => (await row.Locator(".map-set-state").TextContentAsync() ?? "").StartsWith("Overridden · played otherwise: the part's usual rhythm ("), "the rule said");
        await Assert.That(await row.Locator(".map-set-state").TextContentAsync()).Contains(rule);
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Assert.That(await page.Page.Locator("#map-changes .map-set-row").TextContentAsync()).Contains(rule);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ASetsRowInChanges_SelectsItsCell()
    {
        await using var page = await SongPage.Open(site);
        var (_, column, _) = await SetBassFullness(page, 0.75);
        // something else selected: the song
        await page.Page.Locator(".map-corner").ClickAsync();
        await Assert.That(await page.Page.Locator(".map-selected .map-how-plays").CountAsync()).IsEqualTo(0);

        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await page.Page.Locator("#map-changes .map-set-row .map-take-target").ClickAsync();
        await page.Until(async () => await Cell(page, "bass", column).GetAttributeAsync("class") is { } classes && classes.Contains("is-selected"), "the bass cell selected");
        await Assert.That(await page.Page.Locator("#map-selected").IsVisibleAsync()).IsTrue();
        await Assert.That(await page.Page.Locator(".map-selected .map-how-plays").GetAttributeAsync("open")).IsNotNull();
        await Assert.That(await page.Page.Locator("#map-set-rhythm-bass-fullness").InputValueAsync()).IsEqualTo("0.75");
        await Assert.That(page.Errors).IsEmpty();
    }
}
