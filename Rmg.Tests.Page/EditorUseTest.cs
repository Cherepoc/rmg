using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     The editor's use told to the analytics (tally.js): the map opened, a change made by its kind alone, and an edited
///     song's events told as edited, with nothing of the seed's song, which it is not.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class EditorUseTest(Site site)
{
    private static IEnumerable<JsonElement> Named(IEnumerable<JsonElement> told, string name) =>
        told.Where(x => x.GetProperty("name").GetString() == name);

    private static ILocator Blocks(SongPage page) => page.Page.Locator(".map-blocks .map-block");

    private static async Task<int> Shown(SongPage page) => int.Parse(await page.Page.Locator(".map").GetAttributeAsync("data-shown") ?? "0");

    private static bool IsView(IResponse x) => x.Url.EndsWith("api/songs/generate") && x.Request.Headers.GetValueOrDefault("accept") == "application/json";

    /// <summary>The map showing a song of three sections at least, the next songs asked for until one is, from the song panel's Generate.</summary>
    private static async Task OfThreeSections(SongPage page)
    {
        for (var tries = 0; ; tries++)
        {
            await page.Until(async () => await Shown(page) > 0 && await page.IsGenerateEnabled(), "the map showing the song");
            if (await Blocks(page).CountAsync() >= 3 || tries == 12) return;
            var shown = await Shown(page);
            await page.Page.RunAndWaitForResponseAsync(() => page.Page.Locator("#generate").DispatchEventAsync("click"), IsView);
            await page.Until(async () => await Shown(page) > shown, "the next song shown");
        }
    }

    [Test]
    public async Task AnEdit_IsToldByItsKind_AndAPlayOfTheEditedSong_AsEdited()
    {
        var told = new ConcurrentQueue<JsonElement>();
        // routed before the page opens, which tells of its first song the moment it comes
        await using var page = await SongPage.Open(site, prepare: context => context.RouteAsync("**/api/tally", async route =>
        {
            told.Enqueue(JsonDocument.Parse(route.Request.PostData ?? "{}").RootElement.Clone());
            await route.ContinueAsync();
        }));
        await page.FirstSong();
        await page.Until(() => Named(told, "song_generated").Any(), "the song told");
        // the seed's own song, told as its seed's
        await Assert.That(Named(told, "song_generated").First().GetProperty("seed").GetString()).IsEqualTo(await page.Seed());

        await page.Page.Locator("#map").ClickAsync();
        await page.Until(() => Named(told, "map_opened").Any(), "the map's opening told");
        await OfThreeSections(page);

        // a section dropped, a change of the order, told once its song comes, by its kind and nothing else
        var shown = await Shown(page);
        await Blocks(page).Nth(1).ClickAsync();
        await Blocks(page).Nth(1).FocusAsync();
        await page.Page.Keyboard.PressAsync("Delete");
        await page.Until(async () => await Shown(page) > shown, "the song made again and shown");
        await page.Until(() => Named(told, "edit").Any(), "the edit told");
        var edit = Named(told, "edit").Single();
        await Assert.That(edit.EnumerateObject().Select(x => x.Name).Order()).IsEquivalentTo(new[] { "detail", "name" }, CollectionOrdering.Matching);
        await Assert.That(edit.GetProperty("detail").GetString()).IsEqualTo("form");

        // and a play of the edited song told as edited, with no seed, settings or genre, as it is no seed's song
        await page.Playable();
        await page.Page.Locator(".map-header").GetByRole(AriaRole.Button, new() { Name = "Play", Exact = true }).ClickAsync();
        await page.Until(() => Named(told, "play").Any(), "the play told");
        var play = Named(told, "play").Single();
        await Assert.That(play.GetProperty("edited").GetBoolean()).IsTrue();
        await Assert.That(play.GetProperty("seed").ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(play.GetProperty("settings").ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(play.GetProperty("genre").ValueKind).IsEqualTo(JsonValueKind.Null);
        await page.Page.Locator(".map-header").GetByRole(AriaRole.Button, new() { Name = "Pause", Exact = true }).ClickAsync();
        await Assert.That(page.Errors).IsEmpty();
    }
}
