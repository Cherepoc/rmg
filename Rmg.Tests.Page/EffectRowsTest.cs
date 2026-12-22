using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Playwright;
using static Rmg.Tests.Page.LanePointsTest;

namespace Rmg.Tests.Page;

/// <summary>
///     A part's effects switched in an appearance (daw.md §5, step E3c): their rows under Effects in its cell's Values, each
///     labelled and worded as served, a wobble filter switched on in the bridge asked and counted; and Filter depth, served
///     once a filter plays, taking a point there.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class EffectRowsTest(Site site)
{
    private const string FilterDepth = "lane:filterDepth:melody";

    private static ILocator Selected(SongPage page) => page.Page.Locator(".map-selected");

    private static ILocator Device(SongPage page, string key) => Selected(page).Locator($".map-device[data-value='{key}']");

    /// <summary>The melody's effects' entry, as the server serves it (<c>/api/songs/options</c>).</summary>
    private async Task<JsonElement> Served()
    {
        using var client = new HttpClient { BaseAddress = site.Address, Timeout = TimeSpan.FromSeconds(60) };
        var options = await client.GetFromJsonAsync<JsonElement>("api/songs/options");
        return options.GetProperty("sectionValues").EnumerateArray().Single(x => x.GetProperty("name").GetString() == "section.effect.melody").Clone();
    }

    [Test]
    public async Task TheEffectsRows_AtAPartsCell_AWobbleSwitchedOnInTheBridge_ThenFilterDepthTakesAPoint()
    {
        var served = await Served();
        await Assert.That(served.GetProperty("group").GetString()).IsEqualTo("partEffects");
        string[] options = [..served.GetProperty("options").EnumerateArray().Select(x => x.GetString()!)];
        var view = await View(site);
        // the song plays no filter of its own: its melody's Filter depth not served
        await Assert.That(view.GetProperty("lanes").EnumerateArray().Any(x => x.GetProperty("name").GetString() == "filterDepth" && x.GetProperty("part").GetString() == "melody")).IsFalse();
        await using var page = await OpenSong(site, Song, Shown(Velocity, FilterDepth));
        var section = Section(view, BridgeColumn);

        // the melody's cell in the bridge: its Values, the Effects heading and a row of each effect, worded as served
        await page.Page.Locator(".map-cell[data-part='melody']").Nth(BridgeColumn).ClickAsync();
        var values = Selected(page).Locator(".map-cell-values");
        if (await values.GetAttributeAsync("open") is null) await values.Locator(":scope > summary").ClickAsync();
        await page.Until(async () => await values.GetAttributeAsync("open") is not null, "the Values unfolded");
        await Assert.That(await values.Locator("h5.map-set-group").TextContentAsync()).IsEqualTo("Effects");
        foreach (var (option, i) in options.Select((x, i) => (x, i)))
        {
            var row = Device(page, $"section.effect.melody.{option}");
            var words = served.GetProperty("words")[i];
            await Assert.That(await row.Locator(".map-set-label").TextContentAsync()).IsEqualTo(words.GetProperty("label").GetString()).Because(option);
            await Assert.That(await row.Locator(".map-set-box").IsCheckedAsync()).IsFalse().Because(option);
            await Assert.That(await row.Locator("select").InputValueAsync()).IsEqualTo("0").Because(option);
        }
        await Assert.That(await Device(page, "section.effect.melody.echo").Locator(".map-set-popover .map-set-help").TextContentAsync()).Contains("plays straight");

        // the wobble switched on in the bridge: asked, overridden and counted, and Filter depth served there
        var request = await Remade(page, () => Device(page, "section.effect.melody.wobble").Locator("select").SelectOptionAsync("1"));
        await Assert.That(request.Body.GetProperty("sets").EnumerateArray().Select(x => $"{x.GetProperty("section").GetInt64()} {x.GetProperty("choice").GetString()} {x.GetProperty("option").GetString()} {x.GetProperty("value").GetDouble()}"))
            .IsEquivalentTo([$"{section} section.effect.melody wobble 1"]);
        await Assert.That(await Device(page, "section.effect.melody.wobble").Locator(".map-set-box").IsCheckedAsync()).IsTrue();
        await Assert.That(await values.Locator(":scope > summary").TextContentAsync()).IsEqualTo("Values (1 overridden)");
        await page.Until(() => Lane(page, FilterDepth).IsVisibleAsync(), "the melody's filter depth served and shown", 30);

        // a point in the bridge, where the wobble plays
        await Reach(page, FilterDepth, BridgeColumn);
        var (x, y) = await PointOf(page, view, FilterDepth, BridgeColumn, SecondsOf(view, BridgeColumn, 2, 1) + 0.05);
        request = await Remade(page, () => page.Page.Mouse.DblClickAsync((float)x, (float)y));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{section} lane.filterDepth.melody 2:1:+0 -"]);
        await Assert.That(await Handles(page, FilterDepth, BridgeColumn).CountAsync()).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }
}
