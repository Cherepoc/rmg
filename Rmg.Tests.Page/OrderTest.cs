using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     Your order, changed on the map's lane (map.js, order.js): an appearance dropped and put back, moved, another added,
///     the intro switched off, each change undone and redone, taken out by its ✕ in Changes or all of them by Restore, and
///     the song asked for again each time with the order it plays (the request's <c>form.order</c>).
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class OrderTest(Site site)
{
    /// <summary>The map of a song opened, a song of three sections at least, its view as the server answered it; one whose intro is drawn where asked.</summary>
    private static async Task<JsonElement> OpenMap(SongPage page, bool withIntro = false)
    {
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        for (var tries = 0; ; tries++)
        {
            var view = (await response.JsonAsync())!.Value.GetProperty("view").Clone();
            var blocks = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
            var fits = blocks >= 3 && (!withIntro || view.GetProperty("intro").GetProperty("kind").GetString() is "countIn" or "hook" or "entries");
            if (fits || tries == 12)
            {
                await page.Until(async () => await Blocks(page).CountAsync() == blocks, "the map showing the song's sections");
                return view;
            }
            // the song panel's Generate, out of sight behind the editing view
            response = await page.Page.RunAndWaitForResponseAsync(() => page.Page.Locator("#generate").DispatchEventAsync("click"), IsView);
            await page.Until(() => page.IsGenerateEnabled(), "the next song arriving");
        }
    }

    private static bool IsView(IResponse x) => x.Url.EndsWith("api/songs/generate") && x.Request.Headers.GetValueOrDefault("accept") == "application/json";

    private static ILocator Blocks(SongPage page) => page.Page.Locator(".map-blocks .map-block");

    private static ILocator Ghosts(SongPage page) => page.Page.Locator(".map-blocks .map-ghost");

    /// <summary>How many songs the map has shown.</summary>
    private static async Task<int> Shown(SongPage page) => int.Parse(await page.Page.Locator(".map").GetAttributeAsync("data-shown") ?? "0");

    /// <summary>
    ///     The song made again since a change, and shown: the request it was made by, or null where the page had its answer
    ///     already, a song it was shown before, which the lane's order then says (LaneOrder).
    /// </summary>
    private static async Task<SongRequest?> Remade(SongPage page, (int Requests, int Shown) before)
    {
        await page.Until(async () => await Shown(page) > before.Shown, "the song made again and shown");
        await page.Settled();
        return page.Since(before.Requests).LastOrDefault(x => x.Ended == "200");
    }

    /// <summary>The lane's blocks by their identities, as the order it plays.</summary>
    private static async Task<string> LaneOrder(SongPage page) => string.Join(" ", await Blocks(page).EvaluateAllAsync<string[]>("xs => xs.map(x => x.dataset.key)"));

    /// <summary>The order the song was remade with: its request's where it asked, and the lane's as it shows it.</summary>
    private static async Task IsOrder(SongPage page, SongRequest? request, (int Base, int Copy)[] order, bool isOwn = false)
    {
        if (request is not null) await Assert.That(Line(Order(request))).IsEqualTo(isOwn ? "none" : Line(order));
        await page.Until(async () => await LaneOrder(page) == Line(order), $"the lane showing the order {Line(order)}");
    }

    /// <summary>The order a request asked for, each appearance its place in the base and its copy; null for none, the song's own.</summary>
    private static (int Base, int Copy)[]? Order(SongRequest request) =>
        request.Body.TryGetProperty("form", out var form)
            ? form.GetProperty("order").EnumerateArray().Select(x => (x.GetProperty("base").GetInt32(), x.GetProperty("copy").GetInt32())).ToArray()
            : null;

    private static (int Base, int Copy)[] BaseOrder(JsonElement view) =>
        Enumerable.Range(0, view.GetProperty("form").GetProperty("sectionIds").GetArrayLength()).Select(i => (i, 0)).ToArray();

    /// <summary>The first section of the order that is no intro, as another of an intro is a riff section, which a song without a riff does not apply.</summary>
    private static int NotIntro(JsonElement view)
    {
        var form = view.GetProperty("form");
        var ids = form.GetProperty("sectionIds").EnumerateArray().Select(x => x.GetInt32()).ToArray();
        return Array.FindIndex(ids, id => form.GetProperty("roles").GetProperty(id.ToString()).GetString() != "intro");
    }

    private static string Line((int Base, int Copy)[]? order) => order is null ? "none" : string.Join(" ", order.Select(x => $"{x.Base}.{x.Copy}"));

    /// <summary>Presses a key on a block of the lane, selected and focused first.</summary>
    private static async Task PressOn(SongPage page, int block, string key)
    {
        await Blocks(page).Nth(block).ClickAsync();
        await Blocks(page).Nth(block).FocusAsync();
        await page.Page.Keyboard.PressAsync(key);
    }

    private static ILocator Changes(SongPage page) => page.Page.Locator("#map-changes");

    private static async Task<(int, int)> Change(SongPage page, Func<Task> act)
    {
        var before = (page.Requests.Count, await Shown(page));
        await act();
        return before;
    }

    [Test]
    public async Task Drop_TakesTheAppearanceOut_LeavesAGhost_AndPutBackReturnsIt()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page);
        var order = BaseOrder(view);

        var before = await Change(page, () => PressOn(page, 1, "Delete"));
        var request = (await Remade(page, before))!;

        await IsOrder(page, request, [order[0], ..order[2..]]);
        await Assert.That(request.Body.GetProperty("playsLean").ValueKind).IsEqualTo(JsonValueKind.Number);
        await Assert.That(await Blocks(page).CountAsync()).IsEqualTo(order.Length - 1);
        await Assert.That(await Ghosts(page).CountAsync()).IsEqualTo(1);
        await Assert.That(await Ghosts(page).GetAttributeAsync("aria-label")).EndsWith("(dropped)");
        // the ghost right after the appearance it followed, and Changes listing the drop
        var classes = await page.Page.Locator(".map-blocks > *").EvaluateAllAsync<string[]>("xs => xs.map(x => x.className.split(' ')[0])");
        await Assert.That(classes[1]).IsEqualTo("map-ghost");
        await Assert.That(await page.Page.Locator("#map-changes-tab").TextContentAsync()).IsEqualTo("Changes (1)");
        await Assert.That(await Changes(page).Locator(".map-line").First.TextContentAsync()).StartsWith("dropped the ");
        await Assert.That(await page.Page.Locator(".map-chip-value").Last.TextContentAsync()).EndsWith("· your order");
        await Assert.That(await page.Page.Locator(".map-message").TextContentAsync()).StartsWith("Dropped the ");
        await Assert.That(await page.Page.Locator(".map-message button", new() { HasText = "Hear it" }).CountAsync()).IsEqualTo(1);

        // Put back, by Enter on the ghost: the song's own order again
        before = await Change(page, async () =>
        {
            await Ghosts(page).First.ClickAsync();
            await Ghosts(page).First.FocusAsync();
            await page.Page.Keyboard.PressAsync("Enter");
        });
        await IsOrder(page, await Remade(page, before), order, isOwn: true);
        await Assert.That(await Blocks(page).CountAsync()).IsEqualTo(order.Length);
        await Assert.That(await Ghosts(page).CountAsync()).IsEqualTo(0);
        await Assert.That(await Changes(page).Locator(".map-no-changes").TextContentAsync()).IsEqualTo("No changes: this is the song as RMG made it");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task MoveLater_SwapsItWithTheNext_AndTwoMovesLeaveOneLine()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page);
        var order = BaseOrder(view);

        var before = await Change(page, () => PressOn(page, 0, "Shift+ArrowRight"));
        await IsOrder(page, await Remade(page, before), [order[1], order[0], ..order[2..]]);
        // the moved block selected, at its new place
        await Assert.That(await Blocks(page).Nth(1).GetAttributeAsync("aria-selected")).IsEqualTo("true");

        before = await Change(page, () => page.Page.Keyboard.PressAsync("Shift+ArrowRight"));
        await IsOrder(page, await Remade(page, before), [order[1], order[2], order[0], ..order[3..]]);
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Assert.That(await Changes(page).Locator(".map-line").CountAsync()).IsEqualTo(1);
        await Assert.That(await Changes(page).Locator(".map-line").First.TextContentAsync()).Contains(": now ");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AddAnother_PutsACopyRightAfterIt_NamedAnother()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page);
        var order = BaseOrder(view);

        var k = NotIntro(view);
        var before = await Change(page, () => PressOn(page, k, "n"));
        await IsOrder(page, await Remade(page, before), [..order[..(k + 1)], (k, 1), ..order[(k + 1)..]]);
        await Assert.That(await Blocks(page).CountAsync()).IsEqualTo(order.Length + 1);
        await Assert.That(await Blocks(page).Nth(k + 1).GetAttributeAsync("aria-label")).StartsWith("Another ");
        await Assert.That(await Blocks(page).Nth(k + 1).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheIntroSwitchedOff_IsSent_AndItsBracketGoes_AndItsXTurnsItBackOn()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, withIntro: true);
        await Assert.That(view.GetProperty("intro").GetProperty("kind").GetString()).IsIn("countIn", "hook", "entries").Because("a song with an intro, among 13");

        // an intro of entries is laid over the first section and has no bracket of its own
        var brackets = await page.Page.Locator(".map-bracket.intro").CountAsync();
        await Blocks(page).First.ClickAsync();
        var row = page.Page.Locator(".map-selected .map-switch input");
        await Assert.That(await row.IsCheckedAsync()).IsTrue();
        var before = await Change(page, () => row.UncheckAsync());
        var request = (await Remade(page, before))!;

        await Assert.That(request.Body.GetProperty("intro").GetBoolean()).IsFalse();
        await Assert.That(await page.Page.Locator(".map-bracket.intro").CountAsync()).IsEqualTo(0);
        await Assert.That(await page.Page.Locator(".map-selected .map-switch input").IsCheckedAsync()).IsFalse();

        await page.Page.Locator("#map-changes-tab").ClickAsync();
        before = await Change(page, () => Changes(page).GetByRole(AriaRole.Button, new() { Name = "Remove no intro" }).ClickAsync());
        // the song's own again, which the page has already, or asks for without the intro switched off
        request = await Remade(page, before);
        if (request is not null) await Assert.That(request.Body.TryGetProperty("intro", out _)).IsFalse();
        await Assert.That(await page.Page.Locator(".map-bracket.intro").CountAsync()).IsEqualTo(brackets);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task UndoAndRedo_WalkBackAndForthThroughTheChanges()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page);
        var order = BaseOrder(view);
        // a section dropped, then another of one added, no intro
        var k = NotIntro(view);
        var d = k == 0 ? 2 : 0;
        (int, int)[] dropped = [..order.Where((_, i) => i != d)];
        (int, int)[] added = [..dropped.SelectMany(x => x.Item1 == k ? new[] { x, (k, 1) } : [x])];

        await Remade(page, await Change(page, () => PressOn(page, d, "Delete")));
        await Remade(page, await Change(page, () => PressOn(page, k < d ? k : k - 1, "n")));

        await IsOrder(page, await Remade(page, await Change(page, () => page.Page.Keyboard.PressAsync("Control+z"))), dropped);
        await Assert.That(await page.Status()).StartsWith("Undone: added another ");
        await IsOrder(page, await Remade(page, await Change(page, () => page.Page.Locator(".map-header .map-undo").ClickAsync())), order, isOwn: true);
        await Assert.That(await page.Page.Locator(".map-header .map-undo").IsDisabledAsync()).IsTrue();
        await IsOrder(page, await Remade(page, await Change(page, () => page.Page.Keyboard.PressAsync("Control+Shift+z"))), dropped);
        await IsOrder(page, await Remade(page, await Change(page, () => page.Page.Keyboard.PressAsync("Control+y"))), added);
        await Assert.That(await page.Page.Locator(".map-header .map-redo").IsDisabledAsync()).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task Restore_EmptiesChanges_AndTheNextSongHasNoForm()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page);

        await Remade(page, await Change(page, () => PressOn(page, 1, "Delete")));
        await Remade(page, await Change(page, () => PressOn(page, 0, "Shift+ArrowRight")));
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        var request = await Remade(page, await Change(page, () => Changes(page).GetByRole(AriaRole.Button, new() { Name = "Restore the song's order" }).ClickAsync()));

        // the song's own, which the page has already, or asks for with no order
        if (request is not null)
        {
            await Assert.That(request.Body.TryGetProperty("form", out _)).IsFalse();
            await Assert.That(request.Body.TryGetProperty("playsLean", out _)).IsFalse();
        }
        await Assert.That(await LaneOrder(page)).IsEqualTo(Line(BaseOrder(view)));
        await Assert.That(await page.Page.Locator("#map-changes-tab").TextContentAsync()).IsEqualTo("Changes (0)");
        await Assert.That(await Changes(page).Locator(".map-no-changes").CountAsync()).IsEqualTo(1);
        await Assert.That(await Ghosts(page).CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task OneChangesX_TakesOutThatOne_AndLeavesTheOther()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page);
        var order = BaseOrder(view);

        // a section dropped, not the one after the one another is added of, which it is put before
        var k = NotIntro(view);
        var d = k == 0 ? 2 : 0;
        await Remade(page, await Change(page, () => PressOn(page, d, "Delete")));
        await Remade(page, await Change(page, () => PressOn(page, k < d ? k : k - 1, "n")));
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        var lines = Changes(page).Locator(".map-order-row .map-line");
        await Assert.That(await lines.CountAsync()).IsEqualTo(2).Because(string.Join(" | ", await Changes(page).Locator(".map-line").AllTextContentsAsync()));
        var drop = lines.Filter(new() { HasText = "dropped" }).Locator("button");
        await IsOrder(page, await Remade(page, await Change(page, () => drop.ClickAsync())), [..order[..(k + 1)], (k, 1), ..order[(k + 1)..]]);
        await Assert.That(await lines.CountAsync()).IsEqualTo(1);
        await Assert.That(await lines.First.TextContentAsync()).StartsWith("added another ");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task DeleteInTheGrid_DropsNothing_AndTheLanesTakeKeysAreTheGrids()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);

        var before = page.Requests.Count;
        await page.Page.Locator(".map-cell").Nth(1).ClickAsync();
        await page.Page.Keyboard.PressAsync("Delete");
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Since(before).Count).IsEqualTo(0);
        await Assert.That(await page.Status()).IsEqualTo("Nothing changed here to remove");

        await PressOn(page, 1, "r");
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Since(before).Count).IsEqualTo(0);
        await Assert.That(await page.Status()).IsEqualTo("Takes are on the grid: press ↓");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task Drop_IsDisabledOnTheOnlyBlockLeft()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page);
        var count = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();

        // every block dropped but one, the first each time
        for (var left = count; left > 1; left--)
            await Remade(page, await Change(page, () => PressOn(page, 0, "Delete")));
        await Assert.That(await Blocks(page).CountAsync()).IsEqualTo(1);

        // its ⋯'s Drop off, reached by the arrows, saying why in its title and its description, and doing nothing
        await Blocks(page).First.Locator(".map-more").ClickAsync();
        var dropping = page.Page.Locator(".map-menu").GetByRole(AriaRole.Menuitem, new() { Name = "Drop", Exact = true });
        for (var i = 0; i < 8 && !await dropping.EvaluateAsync<bool>("x => x === document.activeElement"); i++) await page.Page.Keyboard.PressAsync("ArrowDown");
        await Assert.That(await dropping.EvaluateAsync<bool>("x => x === document.activeElement")).IsTrue();
        await Assert.That(await dropping.GetAttributeAsync("aria-disabled")).IsEqualTo("true");
        await Assertions.Expect(dropping).ToBeDisabledAsync();
        await Assert.That(await dropping.GetAttributeAsync("title")).IsEqualTo("Drop: a song needs one section");
        await Assertions.Expect(dropping).ToHaveAccessibleDescriptionAsync("Drop: a song needs one section");
        var before = page.Requests.Count;
        await page.Page.Keyboard.PressAsync("Enter");
        await Assert.That(await page.Page.Locator(".map-menu").CountAsync()).IsEqualTo(1);
        await page.Page.Keyboard.PressAsync("Escape");
        // and Delete on it saying so in the message line, dropping nothing
        await Blocks(page).First.FocusAsync();
        await page.Page.Keyboard.PressAsync("Delete");
        await page.Until(async () => await page.Status() == "Drop: a song needs one section", "why said");
        await Assert.That(await page.Page.Locator(".map-message").TextContentAsync()).StartsWith("Drop: a song needs one section");
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Since(before).Count).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }
}
