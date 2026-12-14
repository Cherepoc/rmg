using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     Hear unedited (map.js, app.js): U, or the header's toggle, makes the song again as RMG made it, with its settings
///     alone, your changes kept; again, with them. An edit while unedited returns to the edited song first, and ← Song leaves
///     the edited song on the page. A dropped section tells the songs apart: the unedited one plays it.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class HearUneditedTest(Site site)
{
    /// <summary>The map of a song of three sections at least opened, and its second section dropped: how many sections it had.</summary>
    private static async Task<int> OpenMapAndDrop(SongPage page)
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
                await page.Until(async () => await Blocks(page).CountAsync() == blocks, "the map showing the song's sections");
                await Remade(page, async () =>
                {
                    await Blocks(page).Nth(1).ClickAsync();
                    await Blocks(page).Nth(1).FocusAsync();
                    await page.Page.Keyboard.PressAsync("Delete");
                });
                await page.Until(async () => await Blocks(page).CountAsync() == blocks - 1, "the section dropped");
                return blocks;
            }
            // the song panel's Generate, out of sight behind the editing view
            response = await page.Page.RunAndWaitForResponseAsync(() => page.Page.Locator("#generate").DispatchEventAsync("click"), IsView);
            await page.Until(() => page.IsGenerateEnabled(), "the next song arriving");
        }
    }

    private static bool IsView(IResponse x) => x.Url.EndsWith("api/songs/generate") && x.Request.Headers.GetValueOrDefault("accept") == "application/json";

    private static ILocator Blocks(SongPage page) => page.Page.Locator(".map-blocks .map-block");

    private static ILocator Toggle(SongPage page) => page.Page.Locator(".map-header .map-unedited");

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

    private static bool HasEdits(SongRequest request) =>
        request.Body.TryGetProperty("form", out _) || request.Body.TryGetProperty("takes", out _) || request.Body.TryGetProperty("sets", out _);

    /// <summary>U pressed on the lane's first block.</summary>
    private static async Task PressU(SongPage page)
    {
        await Blocks(page).First.FocusAsync();
        await page.Page.Keyboard.PressAsync("u");
    }

    [Test]
    public async Task U_HearsTheSongUnedited_YourChangesKept_AndUAgainTheEditedSong()
    {
        await using var page = await SongPage.Open(site);
        var blocks = await OpenMapAndDrop(page);
        var seed = await page.Seed();
        await Assert.That(await Toggle(page).GetAttributeAsync("aria-pressed")).IsEqualTo("false");

        var request = await Remade(page, () => PressU(page));
        if (request is not null) await Assert.That(HasEdits(request)).IsFalse();
        await page.Until(async () => await Blocks(page).CountAsync() == blocks, "the unedited song's sections, the dropped one among them");
        await Assert.That(await Toggle(page).GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        await Assert.That(await page.Status()).StartsWith("Unedited — your changes are kept. U or Hear unedited to go back.");
        // the edited song's name and changes kept
        await Assert.That(await page.Seed()).IsEqualTo(seed);
        await Assert.That(await page.Page.Locator("#map-changes-tab").TextContentAsync()).IsEqualTo("Changes (1)");

        request = await Remade(page, () => Toggle(page).ClickAsync());
        if (request is not null) await Assert.That(request.Body.TryGetProperty("form", out _)).IsTrue();
        await page.Until(async () => await Blocks(page).CountAsync() == blocks - 1, "the edited song again");
        await Assert.That(await Toggle(page).GetAttributeAsync("aria-pressed")).IsEqualTo("false");
        await Assert.That(await page.Status()).StartsWith("Edited");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AnEditWhileUnedited_ReturnsToTheEditedSongFirst()
    {
        await using var page = await SongPage.Open(site);
        var blocks = await OpenMapAndDrop(page);
        await Remade(page, () => PressU(page));
        await page.Until(async () => await Blocks(page).CountAsync() == blocks, "the unedited song");

        // another take of the first section: asked for with the drop and the take
        var request = await Remade(page, async () =>
        {
            var head = page.Page.Locator(".map-head").First;
            await head.ClickAsync();
            await head.FocusAsync();
            await page.Page.Keyboard.PressAsync("r");
        });
        await Assert.That(request!.Body.TryGetProperty("form", out _)).IsTrue();
        await Assert.That(request.Body.GetProperty("takes").GetArrayLength()).IsEqualTo(1);
        await page.Until(async () => await Blocks(page).CountAsync() == blocks - 1, "the edited song with the take");
        await Assert.That(await Toggle(page).GetAttributeAsync("aria-pressed")).IsEqualTo("false");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task BackToTheSong_WhileUnedited_LeavesTheEditedSongOnThePage()
    {
        await using var page = await SongPage.Open(site);
        var blocks = await OpenMapAndDrop(page);
        var seed = await page.Seed();
        await Remade(page, () => PressU(page));
        await page.Until(async () => await Blocks(page).CountAsync() == blocks, "the unedited song");

        await page.CloseMap();
        await page.Until(async () => await page.Status() == "Edited", "the edited song back");
        await page.Settled();
        await Assert.That(await page.Seed()).IsEqualTo(seed);

        // the map opened again shows the edited song, heard edited
        await page.Page.Locator("#map").ClickAsync();
        await page.Until(async () => await Blocks(page).CountAsync() == blocks - 1, "the edited song in the map");
        await Assert.That(await Toggle(page).GetAttributeAsync("aria-pressed")).IsEqualTo("false");
        await Assert.That(page.Errors).IsEmpty();
    }
}
