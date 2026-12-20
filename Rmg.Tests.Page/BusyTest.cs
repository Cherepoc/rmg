using System.Diagnostics;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     A song the server is too busy for is asked for again, after as long as the server says and a little more at
///     random, a few times, and given up as the songs on their way are; a change in the map whose song it is given up on
///     taken back, never shown as made.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class BusyTest(Site site)
{
    private static double Seconds(long from, long to) => Stopwatch.GetElapsedTime(from, to).TotalSeconds;

    [Test]
    public async Task ASongTurnedAwayTwice_IsAskedForAgain_AndArrives()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        var before = await page.Seed();
        var asked = page.Requests.Count;

        page.Busy = 2;
        await page.Page.Locator("#generate").ClickAsync();
        await page.Until(async () => (await page.Status()).Contains("Trying again"), "the page saying it tries again");
        await page.Until(async () => await page.Seed() != before && await page.IsGenerateEnabled(), "the song arriving", 15);

        var since = page.Since(asked);
        await Assert.That(since.Select(x => x.Ended)).IsEquivalentTo(new[] { "503", "503", "200" }, CollectionOrdering.Matching);

        // after the Retry-After of 1 s, and up to half as long again, as the page waits: the lower bound the rule, the upper
        // room for a loaded machine's round trips, well short of a wait the page does not make
        foreach (var (earlier, later) in since.Zip(since.Skip(1)))
            await Assert.That(Seconds(earlier.SentAt, later.SentAt)).IsBetween(0.95, 3);
    }

    [Test]
    public async Task ASongTurnedAwayEveryTime_FailsOnce_AfterThreeMoreAsks()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        var before = await page.Seed();
        var asked = page.Requests.Count;

        page.Busy = 10;
        await page.Page.Locator("#generate").ClickAsync();
        await page.Until(async () => (await page.Status()).Contains("Could not generate"), "the page giving up", 15);
        // as long as a fifth ask would come after the fourth at the latest, the Retry-After and half as long again
        await Task.Delay(1750);

        await Assert.That(page.Since(asked).Select(x => x.Ended)).IsEquivalentTo(new[] { "503", "503", "503", "503" }, CollectionOrdering.Matching);
        await Assert.That(await page.Status()).Contains("busy");
        await Assert.That(await page.Seed()).IsEqualTo(before);
        await Assert.That(await page.IsGenerateEnabled()).IsTrue();
    }

    private static ILocator Blocks(SongPage page) => page.Page.Locator(".map-blocks .map-block");

    private static async Task<int> Shown(SongPage page) => int.Parse(await page.Page.Locator(".map").GetAttributeAsync("data-shown") ?? "0");

    private static bool IsView(IResponse x) => x.Url.EndsWith("api/songs/generate") && x.Request.Headers.GetValueOrDefault("accept") == "application/json";

    /// <summary>The map opened on a song of three sections at least, the next songs asked for until one is, from the song panel's Generate.</summary>
    private static async Task OpenMap(SongPage page)
    {
        await page.FirstSong();
        await page.Page.Locator("#map").ClickAsync();
        for (var tries = 0; ; tries++)
        {
            await page.Until(async () => await Shown(page) > 0 && await page.IsGenerateEnabled(), "the map showing the song");
            if (await Blocks(page).CountAsync() >= 3 || tries == 12) return;
            var shown = await Shown(page);
            await page.Page.RunAndWaitForResponseAsync(() => page.Page.Locator("#generate").DispatchEventAsync("click"), IsView);
            await page.Until(async () => await Shown(page) > shown, "the next song shown");
        }
    }

    /// <summary>The second block dropped, by Delete on the lane.</summary>
    private static async Task DropSecond(SongPage page)
    {
        await Blocks(page).Nth(1).ClickAsync();
        await Blocks(page).Nth(1).FocusAsync();
        await page.Page.Keyboard.PressAsync("Delete");
    }

    [Test]
    public async Task AChangeInTheMap_WhoseSongTheServerIsTooBusyFor_IsTakenBack_AndSaidNotMade_AndALaterOneGoesThrough()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        // every song asked for turned away while refusing, told to come back at once, as the page's tries do at the soonest
        var refusing = true;
        var refused = 0;
        await page.Page.RouteAsync("**/api/songs/generate", async route =>
        {
            if (!refusing)
            {
                await route.FallbackAsync();
                return;
            }
            refused++;
            await route.FulfillAsync(new RouteFulfillOptions
            {
                Status = 503, Headers = new Dictionary<string, string> { ["Retry-After"] = "0" }, ContentType = "application/problem+json", Body = "{}"
            });
        });
        var seed = await page.Seed();
        var blocks = await Blocks(page).CountAsync();
        var changes = await page.Page.Locator("#map-changes-tab").TextContentAsync();
        var shown = await Shown(page);
        var undo = page.Page.Locator(".map-header .map-undo");
        await Assert.That(await undo.IsEnabledAsync()).IsFalse();

        await DropSecond(page);
        var message = page.Page.Locator(".map-message-text");
        await page.Until(async () => (await message.TextContentAsync() ?? "").StartsWith("Your change was not made: "), "the change said not made", 20);

        // the first ask and the page's three more, and the song, its order, Changes and Undo as they were before the change
        await Assert.That(refused).IsEqualTo(4);
        await Assert.That(await message.TextContentAsync()).IsEqualTo("Your change was not made: the server is busy making other songs. Try again in a moment.");
        await Assert.That(await page.Page.Locator(".map-message").GetAttributeAsync("class")).Contains("error");
        await Assert.That(await page.Seed()).IsEqualTo(seed);
        await Assert.That(await Shown(page)).IsEqualTo(shown);
        await Assert.That(await Blocks(page).CountAsync()).IsEqualTo(blocks);
        await Assert.That(await page.Page.Locator(".map-blocks .map-ghost").CountAsync()).IsEqualTo(0);
        await Assert.That(await page.Page.Locator("#map-changes-tab").TextContentAsync()).IsEqualTo(changes);
        await Assert.That(await undo.IsEnabledAsync()).IsFalse();
        await Assert.That(await page.Page.Locator(".is-remaking").CountAsync()).IsEqualTo(0);
        await Assert.That(await page.Page.Locator("#history .history-edited").CountAsync()).IsEqualTo(0);

        // and once the server answers again, the same change made
        refusing = false;
        await DropSecond(page);
        await page.Until(async () => await Shown(page) > shown, "the song made again and shown");
        await page.Until(async () => await page.Page.Locator(".map-blocks .map-ghost").CountAsync() == 1, "the dropped section shown");
        await Assert.That(await page.Seed()).IsEqualTo($"{seed} ✎");
        await Assert.That(await undo.IsEnabledAsync()).IsTrue();
        await Assert.That(await page.Page.Locator("#map-changes-tab").TextContentAsync()).IsNotEqualTo(changes);
        await Assert.That(refused).IsEqualTo(4);
        await Assert.That(page.Errors.Where(x => !x.Contains("503"))).IsEmpty();
    }

    [Test]
    public async Task AnUndo_WhoseSongTheServerIsTooBusyFor_IsSaidNotUndone_AndTheChangeStays()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        // so that the song the undo goes back to, the song's volume as it is now, is asked for again, not one the map kept
        await page.MoveSongVolume();
        var shown = await Shown(page);
        await DropSecond(page);
        await page.Until(async () => await Shown(page) > shown, "the song made again and shown");
        await page.Until(async () => await page.Page.Locator(".map-blocks .map-ghost").CountAsync() == 1, "the dropped section shown");
        var changes = await page.Page.Locator("#map-changes-tab").TextContentAsync();
        // the first ask and the page's three more turned away
        page.Busy = 4;

        var undo = page.Page.Locator(".map-header .map-undo");
        await undo.ClickAsync();
        var message = page.Page.Locator(".map-message-text");
        await page.Until(async () => (await message.TextContentAsync() ?? "").StartsWith("Not undone: "), "the undo said not done", 20);

        await Assert.That(await message.TextContentAsync()).IsEqualTo("Not undone: the server is busy making other songs. Try again in a moment.");
        await Assert.That(page.Busy).IsEqualTo(0);
        await Assert.That(await page.Page.Locator(".map-blocks .map-ghost").CountAsync()).IsEqualTo(1);
        await Assert.That(await page.Page.Locator("#map-changes-tab").TextContentAsync()).IsEqualTo(changes);
        await Assert.That(await undo.IsEnabledAsync()).IsTrue();
        await Assert.That(await page.Page.Locator(".map-header .map-redo").IsEnabledAsync()).IsFalse();
        await Assert.That(page.Errors.Where(x => !x.Contains("503"))).IsEmpty();
    }

    [Test]
    public async Task ANewerChange_WhileARemakeWaitsToAskAgain_TakesItsPlace()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        var asked = page.Requests.Count;

        page.Busy = 1;
        await page.SetSetting("feel", 10);
        await page.Until(async () => (await page.Status()).Contains("Trying again"), "the remake waiting to ask again");
        await page.SetSetting("feel", 20);
        await page.Until(() => page.Requests.Count == asked + 2, "the newer change asked for");
        await page.Settled();
        await Task.Delay(2000);

        var since = page.Since(asked);
        await Assert.That(since.Count).IsEqualTo(2);
        await Assert.That(since[0].Facet("feel")).IsEqualTo(10);
        await Assert.That(since[1].Facet("feel")).IsEqualTo(20);
        await Assert.That(since[1].Ended).IsEqualTo("200");
    }
}
