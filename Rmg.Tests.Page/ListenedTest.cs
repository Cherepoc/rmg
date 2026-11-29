using System.Collections.Concurrent;
using System.Text.Json;

namespace Rmg.Tests.Page;

/// <summary>
///     A stretch of listening told as the song heard: its seed, version and settings as it arrived, however the
///     stretch ends, the tab left or the song made again into another.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class ListenedTest(Site site)
{
    /// <summary>The page with the events it tells caught, before its first song.</summary>
    private static async Task<(SongPage Page, ConcurrentQueue<JsonElement> Told)> Listening(Site site)
    {
        var told = new ConcurrentQueue<JsonElement>();
        // routed before the page opens, which may tell of its first song the moment it comes
        var page = await SongPage.Open(site, prepare: context => context.RouteAsync("**/api/tally", async route =>
        {
            told.Enqueue(JsonDocument.Parse(route.Request.PostData ?? "{}").RootElement.Clone());
            await route.ContinueAsync();
        }));
        await page.FirstSong();
        await page.Playable();
        return (page, told);
    }

    /// <summary>
    ///     Plays the song and listens past the second a listen is told from: counted from the play told, which the page tells
    ///     as it starts counting, however long the player took to start.
    /// </summary>
    private static async Task Played(SongPage page, ConcurrentQueue<JsonElement> told)
    {
        await page.Page.Locator("#play").ClickAsync();
        await page.Until(() => Named(told, "play").Any(), "the play told");
        await Task.Delay(1200);
    }

    private static IEnumerable<JsonElement> Named(IEnumerable<JsonElement> told, string name) =>
        told.Where(x => x.GetProperty("name").GetString() == name);

    private static string? Text(JsonElement told, string property) =>
        told.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    /// <summary>A song listened to until the tab is left, the commonest end, is told as that song.</summary>
    [Test]
    public async Task AListenEndedByLeavingThePage_IsToldWithItsSong()
    {
        var (page, told) = await Listening(site);
        await using var _ = page;
        var seed = await page.Seed();
        await Played(page, told);

        // the event a browser sends as the page is left, here on a page that stays, whose beacon a test can still read
        await page.Page.EvaluateAsync("() => window.dispatchEvent(new PageTransitionEvent('pagehide', { persisted: false }))");
        await page.Until(() => Named(told, "listened").Any(), "the listening told");

        var listened = Named(told, "listened").Single();
        await Assert.That(Text(listened, "seed")).IsEqualTo(seed);
        await Assert.That(Text(listened, "version")).IsNotNull();
        await Assert.That(Text(listened, "settings")).IsNotNull();
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A song made again into another while it plays is told, up to there, with the settings it was made with.</summary>
    [Test]
    public async Task AListenToASongMadeAgain_IsToldAsTheSongItWas()
    {
        var (page, told) = await Listening(site);
        await using var _ = page;
        var heard = Text(Named(told, "song_generated").Last(), "settings");
        var count = page.Requests.Count;
        await Played(page, told);

        await page.SetSetting("feel", 10);
        await page.Until(() => page.Requests.Count > count && page.Requests[^1].Ended == "200", "the song made again");
        await page.Until(() => Named(told, "listened").Any(), "the listening up to the remake told");

        await Assert.That(heard).IsNotNull();
        await Assert.That(Text(Named(told, "listened").Single(), "settings")).IsEqualTo(heard);
        await Assert.That(page.Errors).IsEmpty();
    }
}
