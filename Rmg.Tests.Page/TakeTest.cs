using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     Your takes, made on the map's grid (map.js, takes.js): R rolling a cell or a section's head, [ stepping back through
///     those heard from the answers kept, K keeping a part's original under its section's take, Remove, Undo and Redo; the
///     badges; sections kept added at a song's first take where it has a length target, and Let the sections change; the
///     takes carried by the link; and the message naming the other places a take changed. Each change asks for the song with
///     its takes (the request's <c>takes</c>).
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class TakeTest(Site site)
{
    /// <summary>The map of the song on the page opened, a song of three sections at least, its view as the server answered it.</summary>
    private static async Task<JsonElement> OpenMap(SongPage page)
    {
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        for (var tries = 0; ; tries++)
        {
            var view = (await response.JsonAsync())!.Value.GetProperty("view").Clone();
            var blocks = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
            if (blocks >= 3 || tries == 12)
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

    /// <summary>The takes a request asked for, each "section part take", the part "*" for the section's every draw; none, empty.</summary>
    private static string[] Takes(SongRequest request) =>
        request.Body.TryGetProperty("takes", out var takes)
            ? [..takes.EnumerateArray().Select(x => $"{x.GetProperty("section").GetInt64()} {(x.GetProperty("part").ValueKind == JsonValueKind.Null ? "*" : x.GetProperty("part").GetString())} {x.GetProperty("take").GetInt64()}")]
            : [];

    /// <summary>A cell that plays and takes takes of its own: its part and its column, the first such.</summary>
    private static async Task<(string Part, int Column)> PlayingCell(SongPage page, string? part = null)
    {
        var found = await page.Page.EvaluateAsync<JsonElement>(
            """
            part => {
                const rows = [...document.querySelectorAll(".map-grid .map-row:not(.map-heads)")];
                for (const row of rows) {
                    const cells = [...row.querySelectorAll(".map-cell")];
                    const at = cells.findIndex(x => x.dataset.plays === "true" && x.dataset.part !== "riffTwin" && (part === null || x.dataset.part === part));
                    if (at >= 0) return { part: cells[at].dataset.part, column: at };
                }
                return null;
            }
            """, part);
        return found.ValueKind == JsonValueKind.Null ? ("", -1) : (found.GetProperty("part").GetString()!, found.GetProperty("column").GetInt32());
    }

    /// <summary>A part with dice that plays in a column, the first such by its row; none where none does.</summary>
    private static Task<string?> PlayingIn(SongPage page, int column) => page.Page.EvaluateAsync<string?>(
        """
        column => [...document.querySelectorAll(".map-grid .map-row:not(.map-heads)")]
            .map(row => row.querySelectorAll(".map-cell")[column])
            .find(x => x !== undefined && x.dataset.plays === "true" && x.dataset.part !== "riffTwin")?.dataset.part ?? null
        """, column);

    private static ILocator Cell(SongPage page, string part, int column) => page.Page.Locator($".map-cell[data-part='{part}']").Nth(column);

    private static ILocator Head(SongPage page, int column) => page.Page.Locator(".map-head").Nth(column);

    private static long Section(JsonElement view, int column) => view.GetProperty("appearances")[column].GetProperty("section").GetInt64();

    /// <summary>A cell selected and focused, and a key pressed on it, the song made again by it.</summary>
    private static Task<SongRequest?> Press(SongPage page, ILocator element, string key) => Remade(page, async () =>
    {
        await element.ClickAsync();
        await element.FocusAsync();
        await page.Page.Keyboard.PressAsync(key);
    });

    private static async Task<string?> Badge(ILocator element) =>
        await element.Locator(".map-badge").CountAsync() == 0 ? null : $"{await element.Locator(".map-badge").GetAttributeAsync("data-state")} {await element.Locator(".map-badge").TextContentAsync()}";

    [Test]
    public async Task R_TakesAnotherOfACell_RAgainTheNext_LeftBracketStepsBackFromTheKeptAnswer_AndOriginalRemovesIt()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page);
        var (part, column) = await PlayingCell(page);
        var section = Section(view, column);

        var request = await Press(page, Cell(page, part, column), "r");
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} {part} 1"]);
        await page.Until(async () => await Badge(Cell(page, part, column)) == "own ⚄1", "the badge ⚄1");
        await Assert.That(page.Errors).IsEmpty();
        await Assert.That(await page.Page.Locator(".map-selected").InnerHTMLAsync()).Contains("map-take-state");
        await Assert.That(await page.Status()).StartsWith($"{char.ToUpper(PartName(part)[0])}{PartName(part)[1..]} in ");
        await Assert.That(await page.Page.Locator(".map-selected .map-take-state").TextContentAsync()).IsEqualTo("Take 1");

        request = await Press(page, Cell(page, part, column), "r");
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} {part} 2"]);
        await page.Until(async () => await Badge(Cell(page, part, column)) == "own ⚄2", "the badge ⚄2");

        // back to take 1, which was heard: its answer kept, nothing asked
        request = await Press(page, Cell(page, part, column), "BracketLeft");
        await Assert.That(request).IsNull();
        await page.Until(async () => await Badge(Cell(page, part, column)) == "own ⚄1", "the badge back at ⚄1");

        // and to Original, the song's own, which takes it out
        request = await Press(page, Cell(page, part, column), "BracketLeft");
        if (request is not null) await Assert.That(Takes(request)).IsEmpty();
        await page.Until(async () => await Badge(Cell(page, part, column)) is null, "the badge gone");
        await Assert.That(await page.Page.Locator(".map-selected .map-take-current").TextContentAsync()).IsEqualTo("Original");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task RAtASectionHead_CoversItsCells_AndKOnACellUnderIt_KeepsItsOriginal()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page);
        var (part, column) = await PlayingCell(page);
        var section = Section(view, column);

        var request = await Press(page, Head(page, column), "r");
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} * 1"]);
        await page.Until(async () => await Badge(Head(page, column)) == "own ⚄1", "the head's badge");
        // a part that still plays there, as the section's take draws again which parts play in it
        part = await PlayingIn(page, column) ?? throw new InvalidOperationException($"No part plays in column {column} under the section's take.");
        await Assert.That(await Badge(Cell(page, part, column))).IsEqualTo("covered ⚄1");

        await Cell(page, part, column).ClickAsync();
        await Assert.That(await page.Page.Locator(".map-selected .map-take-state").TextContentAsync()).StartsWith("From the ");
        request = await Press(page, Cell(page, part, column), "k");
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} * 1", $"{section} {part} 0"]);
        await page.Until(async () => await Badge(Cell(page, part, column)) == "kept =", "the badge =");
        await Assert.That(await page.Page.Locator(".map-selected .map-take-state").TextContentAsync()).StartsWith("Original, kept: its own part, over what the ");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task Remove_OnACell_TakesItsTakeOut()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var (part, column) = await PlayingCell(page);

        await Press(page, Cell(page, part, column), "r");
        await page.Until(async () => await Badge(Cell(page, part, column)) == "own ⚄1", "the badge ⚄1");
        var request = await Remade(page, () => page.Page.Locator(".map-selected .map-take-remove").ClickAsync());
        if (request is not null) await Assert.That(Takes(request)).IsEmpty();
        await page.Until(async () => await Badge(Cell(page, part, column)) is null, "the badge gone");
        await Assert.That(await page.Status()).StartsWith("Removed the take of ");
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Assert.That(await page.Page.Locator("#map-changes .map-no-changes").CountAsync()).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task UndoAndRedo_StepThroughTheTakes()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var (part, column) = await PlayingCell(page);
        var cell = Cell(page, part, column);

        await Press(page, cell, "r");
        await Press(page, cell, "r");
        await page.Until(async () => await Badge(cell) == "own ⚄2", "take 2");

        await Remade(page, () => page.Page.Keyboard.PressAsync("Control+z"));
        await page.Until(async () => await Badge(cell) == "own ⚄1", "undone to take 1");
        await Assert.That(await page.Status()).StartsWith("Undone: ");
        await Remade(page, () => page.Page.Locator(".map-header .map-undo").ClickAsync());
        await page.Until(async () => await Badge(cell) is null, "undone to the original");
        await Remade(page, () => page.Page.Keyboard.PressAsync("Control+Shift+z"));
        await page.Until(async () => await Badge(cell) == "own ⚄1", "redone to take 1");
        await Remade(page, () => page.Page.Keyboard.PressAsync("Control+y"));
        await page.Until(async () => await Badge(cell) == "own ⚄2", "redone to take 2");
        await Assert.That(await page.Page.Locator(".map-header .map-redo").IsDisabledAsync()).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ASongWithALength_KeepsItsSectionsAtItsFirstTake_AndLetTheSectionsChangeDropsThem()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        // a length given, which every song then leans its plays to
        await page.SetSetting("length", 4);
        await page.Until(() => page.Requests[^1].Body.TryGetProperty("length", out _) && page.Requests[^1].Ended == "200", "the song made with the length");
        await page.Until(() => page.IsGenerateEnabled(), "the song with the length on the page");
        var view = await OpenMap(page);
        await Assert.That(view.GetProperty("hasTarget").GetBoolean()).IsTrue();
        var (part, column) = await PlayingCell(page);

        var request = (await Press(page, Cell(page, part, column), "r"))!;
        await Assert.That(Takes(request)).Count().IsEqualTo(1);
        // sections kept: the form as drawn, with no order, and the plays' lean
        await Assert.That(request.Body.GetProperty("form").TryGetProperty("order", out _)).IsFalse();
        await Assert.That(request.Body.GetProperty("playsLean").ValueKind).IsEqualTo(JsonValueKind.Number);
        await Assert.That(await page.Status()).Contains("The song's length now follows its sections.");
        await Assert.That(await page.Page.Locator(".map-chip-value").Last.TextContentAsync()).EndsWith("· sections kept");
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        var kept = page.Page.Locator("#map-changes .map-sections-kept");
        await Assert.That(await kept.TextContentAsync()).StartsWith("Sections kept: the song's length follows its sections");
        // shown, not counted
        await Assert.That(await page.Page.Locator("#map-changes-tab").TextContentAsync()).IsEqualTo("Changes (1)");

        request = await Remade(page, () => kept.GetByRole(AriaRole.Button, new() { Name = "Let the sections change" }).ClickAsync());
        if (request is not null)
        {
            await Assert.That(request.Body.TryGetProperty("form", out _)).IsFalse();
            await Assert.That(Takes(request)).Count().IsEqualTo(1);
        }
        await Assert.That(await page.Page.Locator("#map-changes .map-sections-kept").CountAsync()).IsEqualTo(0);
        await Assert.That(await page.Page.Locator("#map-changes .map-keep-sections").CountAsync()).IsEqualTo(1);
        await Assert.That(await page.Status()).StartsWith("The sections may change now");

        // and another take leaves them as you let them
        request = await Press(page, Cell(page, part, column), "r");
        await Assert.That(request!.Body.TryGetProperty("form", out _)).IsFalse();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheLink_CarriesTheTakes_AndOpensWithThem()
    {
        await using var page = await SongPage.Open(site);
        await page.Page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await OpenMap(page);
        var seed = await page.Seed();
        var (part, column) = await PlayingCell(page);
        var taken = Takes((await Press(page, Cell(page, part, column), "r"))!);

        await page.CloseMap();
        await page.Page.Locator("#share").ClickAsync();
        await page.Until(async () => await page.Page.Locator("#share-label").TextContentAsync() == "Copied", "the link copied");
        var copied = await page.Page.EvaluateAsync<string>("() => navigator.clipboard.readText()");
        await Assert.That(copied).Contains("edits=");

        await using var opened = await SongPage.Open(site, new Uri(copied).PathAndQuery);
        await opened.FirstSong();
        await opened.Until(async () => (await opened.Status()).StartsWith("An edited song: 1 change."), "the edited link said");
        await Assert.That(Takes(opened.Requests.First(x => x.Ended == "200"))).IsEquivalentTo(taken);
        await Assert.That(await opened.Seed()).IsEqualTo($"{seed} ✎");

        await opened.Page.Locator("#status-actions").GetByRole(AriaRole.Button, new() { Name = "Map & edit", Exact = true }).ClickAsync();
        await opened.Until(async () => await opened.Page.Locator("#map-changes .map-take-row").CountAsync() == 1, "the take listed");
        await Assert.That(await opened.Page.Locator("#map-changes .map-take-row").TextContentAsync()).Contains(": take 1");
        await opened.Until(async () => await Badge(Cell(opened, part, column)) == "own ⚄1", "the badge on the opened song");
        await Assert.That(page.Errors).IsEmpty();
        await Assert.That(opened.Errors).IsEmpty();
    }

    [Test]
    public async Task ATakesMessage_NamesItsTarget_AndTheOtherPlacesItChanged()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var (part, column) = await PlayingCell(page, "drum");
        if (column < 0) (part, column) = await PlayingCell(page);
        var name = PartName(part);
        var said = new Regex($@"^{Regex.Escape(char.ToUpper(name[0]) + name[1..])} in (every |the )\S+: take (\d+)( plays the same notes)?\.( (\d+) other places? changed(: (?<named>[^.]+))?\.)?");

        // up to three takes, until one changes another place, which the message names and the grid marks
        for (var take = 1; take <= 3; take++)
        {
            await Press(page, Cell(page, part, column), "r");
            var status = await page.Status();
            var match = said.Match(status);
            await Assert.That(match.Success).IsTrue().Because(status);
            await Assert.That(match.Groups[2].Value).IsEqualTo(take.ToString());
            if (!match.Groups[4].Success) continue;
            var others = int.Parse(match.Groups[5].Value);
            // each place named is a part in a section, a cell marked changed that is not the take's own
            if (match.Groups["named"].Success)
                await Assert.That(match.Groups["named"].Value.Split(", ")).Count().IsEqualTo(others);
            var marked = await page.Page.Locator($".map-cell.is-changed:not([data-part='{part}'])").CountAsync()
                + await page.Page.Locator($".map-cell.is-changed[data-part='{part}']").CountAsync();
            await Assert.That(marked).IsGreaterThanOrEqualTo(others);
            break;
        }
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A part's name as the map writes it mid-sentence.</summary>
    private static string PartName(string part) => part switch
    {
        "drum" => "drums",
        "counterMelody" => "counter-melody",
        "solo" => "soloist",
        _ => part
    };
}
