using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Playwright;
using static Rmg.Tests.Page.LanePointsTest;

namespace Rmg.Tests.Page;

/// <summary>
///     A part's line's values at its cell (daw.md §5, step E4): the melody's stepwiseness and dynamics rows in its cell's
///     Values, worded as served; its stepwiseness set in the bridge asked and counted, its lane shown, among Lanes ▾'s, and
///     the set listed in Changes.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class LineValueRowsTest(Site site)
{
    private const string Key = "stepwiseness.melody";

    private static ILocator Selected(SongPage page) => page.Page.Locator(".map-selected");

    private static ILocator Device(SongPage page, string key) => Selected(page).Locator($".map-device[data-value='{key}']");

    /// <summary>A line value's entry, as the server serves it (<c>/api/songs/options</c>).</summary>
    private async Task<JsonElement> Served(string name)
    {
        using var client = new HttpClient { BaseAddress = site.Address, Timeout = TimeSpan.FromSeconds(60) };
        var options = await client.GetFromJsonAsync<JsonElement>("api/songs/options");
        return options.GetProperty("sectionValues").EnumerateArray().Single(x => x.GetProperty("name").GetString() == name).Clone();
    }

    [Test]
    public async Task TheMelodysStepwiseness_AtItsCell_SetInTheBridge_ShownInLanesAndInChanges()
    {
        var served = await Served(Key);
        await Assert.That(served.GetProperty("kind").GetString()).IsEqualTo("amount");
        await Assert.That(served.GetProperty("part").GetString()).IsEqualTo("melody");
        var view = await View(site);
        var section = Section(view, BridgeColumn);
        await using var page = await OpenSong(site, Song);

        // the melody's cell in the bridge: its Values, a row of its stepwiseness and of its dynamics, worded as served, unset
        await page.Page.Locator(".map-cell[data-part='melody']").Nth(BridgeColumn).ClickAsync();
        var values = Selected(page).Locator(".map-cell-values");
        if (await values.GetAttributeAsync("open") is null) await values.Locator(":scope > summary").ClickAsync();
        await page.Until(async () => await values.GetAttributeAsync("open") is not null, "the Values unfolded");
        var row = Device(page, Key);
        var words = served.GetProperty("words")[0];
        await Assert.That(await row.Locator(".map-set-label").TextContentAsync()).IsEqualTo(words.GetProperty("label").GetString());
        await Assert.That(await row.Locator(".map-set-box").IsCheckedAsync()).IsFalse();
        var slider = row.Locator("input[type='range']");
        await Assert.That(double.Parse((await slider.GetAttributeAsync("max"))!, CultureInfo.InvariantCulture)).IsEqualTo(1);
        await Assert.That(await slider.GetAttributeAsync("title")).IsEqualTo(string.Join(" ↔ ", words.GetProperty("ends").EnumerateArray().Select(x => x.GetString()!)));
        await Assert.That(await Device(page, "dynamics.melody").Locator(".map-set-label").TextContentAsync())
            .IsEqualTo((await Served("dynamics.melody")).GetProperty("words")[0].GetProperty("label").GetString());

        // set at 90% in the bridge: asked, overridden and counted, said as a share
        var request = await Remade(page, () => slider.EvaluateAsync(
            "range => { range.value = '0.9'; range.dispatchEvent(new Event('input', { bubbles: true })); range.dispatchEvent(new Event('change', { bubbles: true })); }"));
        await Assert.That(request.Body.GetProperty("sets").EnumerateArray().Select(x => $"{x.GetProperty("section").GetInt64()} {x.GetProperty("choice").GetString()} {x.GetProperty("value").GetDouble()}"))
            .IsEquivalentTo([$"{section} {Key} 0.9"]);
        await page.Until(async () => await Device(page, Key).Locator(".map-set-box").IsCheckedAsync(), "the row overridden");
        await Assert.That(await values.Locator(":scope > summary").TextContentAsync()).IsEqualTo("Values (1 overridden)");
        await Assert.That(await page.Status()).Contains(": 90%, overridden.");

        // its lane shown, an overridden one, and Lanes ▾ offering it
        await page.Until(() => Lane(page, Key).IsVisibleAsync(), "the melody's stepwiseness lane shown", 30);
        await page.Page.Locator(".map-lanes-button").ClickAsync();
        var menu = page.Page.GetByRole(AriaRole.Dialog, new() { Name = "Choose lanes", Exact = true });
        await Assert.That(await menu.Locator($"input[type=checkbox][value='{Key}']").IsCheckedAsync()).IsTrue();
        await page.Page.Keyboard.PressAsync("Escape");

        // listed in Changes
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        var line = page.Page.Locator("#map-changes .map-set-row");
        await Assert.That(await line.CountAsync()).IsEqualTo(1);
        await Assert.That(await line.TextContentAsync()).StartsWith("Melody's stepwiseness in the bridge: 90%, overridden");
        await Assert.That(page.Errors).IsEmpty();
    }
}
