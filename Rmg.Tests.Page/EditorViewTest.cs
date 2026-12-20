using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     The map's editing view (full-window §1): the map alone in the window, the rest of the page out of sight, its header
///     on top with ← Song, the song's name and its time; a place in the browser's history of its own, #edit, which Back
///     leaves and Forward and a link open.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class EditorViewTest(Site site)
{
    /// <summary>The first song's map opened by Map &amp; edit, its sections shown.</summary>
    private static async Task OpenMap(SongPage page)
    {
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        await button.ClickAsync();
        await page.Until(async () => await page.Page.Locator(".map-block").CountAsync() > 0, "the map showing the song's sections");
    }

    private static Task<string> Hash(SongPage page) => page.Page.EvaluateAsync<string>("() => location.hash");

    /// <summary>Whether the page's own parts are all out of sight: the heading, the song panel, So far, the panels below and the footer.</summary>
    private static async Task<bool> IsPageHidden(SongPage page)
    {
        foreach (var selector in new[] { ".page-header", ".song-panel", ".side", "#composition-panel", "#parts-panel", ".layout > footer" })
            if (await page.Page.Locator(selector).IsVisibleAsync())
                return false;
        return true;
    }

    [Test]
    public async Task TheView_HidesThePage_AndItsHeaderHasBackToTheSong_TheSongsName_AndItsTime()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);

        await Assert.That(await IsPageHidden(page)).IsTrue();
        // from the window's top
        await Assert.That(await page.Page.EvaluateAsync<double>("() => document.querySelector('.map').getBoundingClientRect().top")).IsEqualTo(0);
        var back = page.Page.Locator(".map-header .map-close");
        await Assert.That(await back.TextContentAsync()).IsEqualTo("← Song");
        await Assert.That(await back.GetAttributeAsync("title")).IsEqualTo("Back to the song page (closes the editor)");
        await Assert.That(await page.Page.Locator(".map-header .map-name").TextContentAsync()).IsEqualTo(await page.Seed());
        // the time as the song panel says it, where the song is and its length
        var total = await page.Page.Locator("#total").TextContentAsync();
        await page.Until(async () => await page.Page.Locator(".map-header .map-time").TextContentAsync() == $"{await page.Page.Locator("#elapsed").TextContentAsync()} / {total}", "the header's time");
        await Assert.That(total).IsNotEqualTo("0:00");

        // Escape leaves it open
        await page.Page.Locator(".map-block").First.ClickAsync();
        await page.Page.Keyboard.PressAsync("Escape");
        await page.Page.Keyboard.PressAsync("Escape");
        await Assert.That(await page.Page.Locator(".map").IsVisibleAsync()).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task BackToTheSong_ClosesTheView_AndFocusesMapAndEdit_ItsAddressLeft()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        await Assert.That(await Hash(page)).IsEqualTo("#edit");

        await page.CloseMap();
        await Assert.That(await page.Page.Locator(".map").IsVisibleAsync()).IsFalse();
        await Assert.That(await page.Page.Locator(".song-panel").IsVisibleAsync()).IsTrue();
        await Assert.That(await page.Page.Locator(".side").IsVisibleAsync()).IsTrue();
        await Assert.That(await page.Page.EvaluateAsync<string>("() => document.activeElement.id")).IsEqualTo("map");
        await page.Until(async () => await Hash(page) == "", "the address without #edit");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheBrowsersBack_ClosesTheView_AndForward_OpensItAgain()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var seed = await page.Seed();
        // a section dropped in the view, which the address the song page goes back to keeps
        var second = page.Page.Locator(".map-blocks .map-block").Nth(1);
        await second.ClickAsync();
        await second.FocusAsync();
        await page.Page.Keyboard.PressAsync("Delete");
        await page.Until(async () => await page.Seed() == $"{seed} ✎", "the song edited");
        // the edits in the address's fragment, the view's edit last
        await page.Until(async () => await Hash(page) is var hash && hash.StartsWith("#edits=") && hash.EndsWith("&edit"), "the address holding the edits and the view");

        await page.Page.GoBackAsync();
        await page.Until(() => page.Page.Locator("#map").IsVisibleAsync(), "the song page back");
        await Assert.That(await page.Page.Locator(".map").IsVisibleAsync()).IsFalse();
        await page.Until(async () => await Hash(page) is var hash && hash.StartsWith("#edits=") && !hash.EndsWith("&edit"), "the address holding the edits alone");
        await Assert.That(await page.Seed()).IsEqualTo($"{seed} ✎");

        await page.Page.GoForwardAsync();
        await page.Until(() => page.Page.Locator(".map").IsVisibleAsync(), "the view open again");
        await Assert.That(await IsPageHidden(page)).IsTrue();
        await page.Until(async () => (await Hash(page)).EndsWith("&edit"), "the address the view's again");
        await Assert.That(await page.Seed()).IsEqualTo($"{seed} ✎");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ALinkWithEdit_OpensItsSongInTheView()
    {
        await using var page = await SongPage.Open(site, "?song=7Fq2#edit");
        await page.Until(() => page.Page.Locator(".map").IsVisibleAsync(), "the view open");
        await page.Until(async () => await page.Page.Locator(".map-block").CountAsync() > 0, "the map showing the song's sections");
        await Assert.That(await page.Seed()).IsEqualTo("7Fq2");
        await Assert.That(await IsPageHidden(page)).IsTrue();
        await Assert.That(await Hash(page)).IsEqualTo("#edit");

        // ← Song, which no entry of the page's leads back past, leaves the address at the song's
        await page.CloseMap();
        await Assert.That(await Hash(page)).IsEqualTo("");
        await Assert.That(await page.Page.EvaluateAsync<string>("() => new URL(location.href).searchParams.get('song')")).IsEqualTo("7Fq2");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheHeader_StaysAtTheTop_AsThePageScrolls()
    {
        await using var page = await SongPage.Open(site);
        await page.Page.SetViewportSizeAsync(1280, 400);
        await OpenMap(page);

        await page.Page.EvaluateAsync("() => window.scrollTo(0, 200)");
        await page.Until(() => page.Page.EvaluateAsync<bool>("() => window.scrollY > 0"), "the page scrolled");
        await Assert.That(await page.Page.EvaluateAsync<double>("() => document.querySelector('.map-header').getBoundingClientRect().top")).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }
}
