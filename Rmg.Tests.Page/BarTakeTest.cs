using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     A bar pattern's take (map.js, takes.js): a bar selected in the detail rolled by R, every bar of its letter taken
///     together; its take line, the bar strip's marks, its row in Changes, Undo and Redo, the link carrying it, and a take of
///     its part in the section removing it with the message, Undo bringing it back. Each change asks for the song with its
///     takes, a bar pattern's by its <c>letter</c>.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class BarTakeTest(Site site)
{
    /// <summary>Where a bar pattern is rolled: the bass's column, a bar of it, from 0, bar 5 where the section has it, and its letter, from 0.</summary>
    private sealed record Place(JsonElement View, int Column, int Bar, int Letter)
    {
        public long Section => View.GetProperty("appearances")[Column].GetProperty("section").GetInt64();

        public int[] Letters => [..View.GetProperty("appearances")[Column].GetProperty("letters").GetProperty("bass").EnumerateArray().Select(x => x.GetInt32())];

        public string Name => ((char)('A' + Letter)).ToString();
    }

    /// <summary>The map of a song opened whose bass plays two bar patterns at least in a section, the next song asked for until one does.</summary>
    private static async Task<Place> OpenMap(SongPage page)
    {
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        for (var tries = 0; ; tries++)
        {
            var view = (await response.JsonAsync())!.Value.GetProperty("view").Clone();
            var place = PlaceIn(view);
            if (place is not null || tries == 20)
            {
                await Assert.That(place).IsNotNull().Because("a song whose bass plays two bar patterns in a section");
                var blocks = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
                await page.Until(async () => await page.Page.Locator(".map-blocks .map-block").CountAsync() == blocks, "the map showing the song's sections");
                return place!;
            }
            // the song panel's Generate, out of sight behind the editing view
            response = await page.Page.RunAndWaitForResponseAsync(() => page.Page.Locator("#generate").DispatchEventAsync("click"), IsView);
            await page.Until(() => page.IsGenerateEnabled(), "the next song arriving");
        }
    }

    /// <summary>The first appearance whose bass plays two bar patterns at least, and its bar 5 where it has one, else its first bar of another pattern than its first's.</summary>
    private static Place? PlaceIn(JsonElement view)
    {
        var appearances = view.GetProperty("appearances");
        for (var column = 0; column < appearances.GetArrayLength(); column++)
        {
            var appearance = appearances[column];
            if (!appearance.GetProperty("letters").TryGetProperty("bass", out var found)) continue;
            var letters = found.EnumerateArray().Select(x => x.GetInt32()).ToArray();
            if (letters.Distinct().Count() < 2) continue;
            var bar = letters.Length > 4 ? 4 : Array.FindIndex(letters, x => x != letters[0]);
            return new Place(view, column, bar, letters[bar]);
        }
        return null;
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

    /// <summary>The takes a request asked for, each "section part take", a bar pattern's with its letter after.</summary>
    private static string[] Takes(SongRequest request) =>
        request.Body.TryGetProperty("takes", out var takes)
            ? [..takes.EnumerateArray().Select(x => $"{x.GetProperty("section").GetInt64()} {(x.GetProperty("part").ValueKind == JsonValueKind.Null ? "*" : x.GetProperty("part").GetString())} {x.GetProperty("take").GetInt64()}"
                + (x.TryGetProperty("letter", out var letter) ? $" {letter.GetInt32()}" : ""))]
            : [];

    private static ILocator Cell(SongPage page, int column) => page.Page.Locator(".map-cell[data-part='bass']").Nth(column);

    private static ILocator Bars(SongPage page) => page.Page.Locator(".map-bar-strip .map-bar");

    private static ILocator Line(SongPage page) => page.Page.Locator(".map-selected .map-letter-take");

    /// <summary>The bass's cell selected, then its bar, the bar's pattern's take line shown.</summary>
    private static async Task SelectBar(SongPage page, Place place)
    {
        await Cell(page, place.Column).ClickAsync();
        await Bars(page).Nth(place.Bar).ClickAsync();
        await page.Until(async () => await Line(page).CountAsync() == 1, "the bar's take line");
    }

    /// <summary>The bars of the detail marked as their pattern's taken, by their places from 0.</summary>
    private static async Task<int[]> Marked(SongPage page) =>
        await Bars(page).EvaluateAllAsync<int[]>("xs => xs.map((x, i) => x.classList.contains('has-take') ? i : -1).filter(i => i >= 0)");

    private int[] BarsOf(Place place) => [..place.Letters.Select((x, i) => x == place.Letter ? i : -1).Where(i => i >= 0)];

    [Test]
    public async Task R_OnABarSelected_RollsItsPattern_EveryBarOfItsLetter_AndUndoRedoAndChangesHaveIt()
    {
        await using var page = await SongPage.Open(site);
        var place = await OpenMap(page);
        await SelectBar(page, place);
        var bars = BarsOf(place);
        await Assert.That(await Line(page).Locator(".map-letter-name").TextContentAsync())
            .IsEqualTo($"Bar {place.Bar + 1}'s pattern ({place.Name}) — {(bars.Length == 1 ? $"bar {bars[0] + 1} plays it" : $"bars {string.Join(", ", bars[..^1].Select(x => x + 1))} and {bars[^1] + 1} play it")}");

        // R on the bar: its pattern's take, not the cell's
        var request = await Remade(page, () => page.Page.Keyboard.PressAsync("r"));
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{place.Section} bass 1 {place.Letter}"]);
        await Assert.That(await page.Status()).StartsWith($"Bass in ");
        await Assert.That(await page.Status()).Contains($", bar pattern {place.Name}: take 1.");
        // the bar still selected, its line saying the take, and every bar of its letter marked
        await page.Until(async () => await Line(page).CountAsync() == 1, "the bar's take line after the remake");
        await Assert.That(await Line(page).Locator(".map-take-state").TextContentAsync()).IsEqualTo("Take 1");
        await page.Until(async () => (await Marked(page)).SequenceEqual(bars), "the letter's bars marked");
        await Assert.That(await Bars(page).Nth(place.Bar).Locator(".map-badge").TextContentAsync()).IsEqualTo("⚄1");
        await Assert.That(await Cell(page, place.Column).Locator(".map-badge").CountAsync()).IsEqualTo(1);
        await Assert.That(await Cell(page, place.Column).Locator(".map-badge.map-bar-badge").CountAsync()).IsEqualTo(1);

        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Assert.That(await page.Page.Locator("#map-changes").TextContentAsync()).Contains($", bar pattern {place.Name}: take 1");
        await Assert.That(await page.Page.Locator("#map-changes-tab").TextContentAsync()).IsEqualTo("Changes (1)");

        // its Hear it plays from the first bar of its letter in the section's first appearance
        var appearance = place.View.GetProperty("appearances")[place.Column];
        var start = place.View.GetProperty("bars")[appearance.GetProperty("firstBar").GetInt32() + bars[0]].GetDouble();
        var seconds = place.View.GetProperty("seconds").GetDouble();
        await page.Playable();
        await page.Page.Locator("#map-changes .map-take-row .map-hear-it").ClickAsync();
        await page.Until(async () => await page.Page.EvaluateAsync<double>("() => Number(getComputedStyle(document.querySelector('.map-lanes')).getPropertyValue('--at') || 0)") * seconds is var at
            && at >= start - 0.3 && at < start + 2, $"playing from {start:0.00} s");
        await page.Page.Locator(".map-header").GetByRole(AriaRole.Button, new() { Name = "Pause", Exact = true }).ClickAsync();

        // Undo takes it back, Redo again
        await Remade(page, () => page.Page.Keyboard.PressAsync("Control+z"));
        await page.Until(async () => await page.Page.Locator("#map-changes .map-no-changes").CountAsync() == 1, "undone");
        await Remade(page, () => page.Page.Keyboard.PressAsync("Control+Shift+z"));
        await page.Until(async () => (await page.Page.Locator("#map-changes").TextContentAsync())!.Contains($"bar pattern {place.Name}: take 1"), "redone");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ATakeOfItsPart_RemovesTheBarPatternsTake_WithTheMessage_AndUndoBringsItBack()
    {
        await using var page = await SongPage.Open(site);
        var place = await OpenMap(page);
        await SelectBar(page, place);
        await Remade(page, () => page.Page.Keyboard.PressAsync("r"));

        // the cell's own take line warns, among its notes, after one saying how many appearances play the part where it rests
        // in some, and its R takes the bar pattern's with it
        await Cell(page, place.Column).ClickAsync();
        await Assert.That(await page.Page.Locator(".map-selected .map-take .map-note").AllTextContentsAsync()).Contains($"Another take replaces your take of bar {place.Bar + 1}'s pattern");
        var request = await Remade(page, async () =>
        {
            await Cell(page, place.Column).FocusAsync();
            await page.Page.Keyboard.PressAsync("r");
        });
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{place.Section} bass 1"]);
        await Assert.That(await page.Status()).Contains($"Your take 1 of bar {place.Bar + 1}'s pattern was removed: another take of the bass replaces it. Undo brings it back.");
        await Assert.That(await Marked(page)).IsEmpty();

        // one change: Undo brings the bar pattern's back, and the part's goes
        request = await Remade(page, () => page.Page.Keyboard.PressAsync("Control+z"));
        if (request is not null) await Assert.That(Takes(request)).IsEquivalentTo([$"{place.Section} bass 1 {place.Letter}"]);
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await page.Until(async () => await page.Page.Locator("#map-changes .map-take-row, #map-changes .map-not-applied .map-line").CountAsync() == 1, "one take listed");
        await Assert.That(await page.Page.Locator("#map-changes").TextContentAsync()).Contains($"bar pattern {place.Name}: take 1");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheLink_CarriesTheBarPatternsTake_AndOpensWithIt()
    {
        await using var page = await SongPage.Open(site);
        await page.Page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        var place = await OpenMap(page);
        await SelectBar(page, place);
        var taken = Takes((await Remade(page, () => page.Page.Keyboard.PressAsync("r")))!);

        await page.CloseMap();
        await page.Page.Locator("#share").ClickAsync();
        await page.Until(async () => await page.Page.Locator("#share-label").TextContentAsync() == "Copied", "the link copied");
        var copied = await page.Page.EvaluateAsync<string>("() => navigator.clipboard.readText()");

        await using var opened = await SongPage.Open(site, new Uri(copied).PathAndQuery);
        await opened.FirstSong();
        await opened.Until(async () => (await opened.Status()).StartsWith("An edited song: 1 change."), "the edited link said");
        await Assert.That(Takes(opened.Requests.First(x => x.Ended == "200"))).IsEquivalentTo(taken);

        await opened.Page.Locator("#status-actions").GetByRole(AriaRole.Button, new() { Name = "Map & edit", Exact = true }).ClickAsync();
        await opened.Until(async () => (await opened.Page.Locator("#map-changes").TextContentAsync())!.Contains($"bar pattern {place.Name}: take 1"), "the bar pattern's take listed");
        // its row selects its bar
        await opened.Page.Locator("#map-changes .map-take-target").First.ClickAsync();
        await opened.Until(async () => await opened.Page.Locator(".map-selected .map-letter-take").CountAsync() == 1, "its bar selected");
        await Assert.That(await opened.Page.Locator(".map-bar-strip .map-bar.is-selected").GetAttributeAsync("data-letter")).IsEqualTo(place.Name);
        await Assert.That(page.Errors).IsEmpty();
        await Assert.That(opened.Errors).IsEmpty();
    }
}
