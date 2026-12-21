using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>The song's settings as they show: every slider's ends beside it, none over it.</summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class SongSettingsTest(Site site)
{
    [Test]
    public async Task EverySlidersEnds_FitBesideIt()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        await page.Page.Locator("#composition-panel summary").ClickAsync();

        await Assert.That(await page.Page.Locator(".setting .end").CountAsync()).IsGreaterThan(0);
        var over = await page.Page.EvaluateAsync<string[]>(
            "() => [...document.querySelectorAll('.setting .end')].filter(x => x.scrollWidth > x.clientWidth + 1).map(x => x.textContent)");
        await Assert.That(over).IsEmpty();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task EveryRowsName_AndItsControl_LineUp_TheGenresToo()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        await page.Page.Locator("#composition-panel summary").ClickAsync();
        await page.Until(async () => await page.Page.Locator("select[aria-label='Genre']").IsEnabledAsync(), "the genres listed");

        // every row's name and control as far in as every other's, the genre's, which has no checkbox, among them
        var lefts = await page.Page.EvaluateAsync<double[][]>(
            "() => [...document.querySelectorAll('.setting')].filter(x => x.offsetParent).map(x => [x.querySelector('.setting-name').getBoundingClientRect().left, x.querySelector('.setting-slider').getBoundingClientRect().left])");
        await Assert.That(lefts.Select(x => Math.Round(x[0])).Distinct().Count()).IsEqualTo(1);
        await Assert.That(lefts.Select(x => Math.Round(x[1])).Distinct().Count()).IsEqualTo(1);
        // and every list as wide as a slider: from where it starts to where a slider ends
        var spans = await page.Page.EvaluateAsync<double[][]>(
            "() => [...document.querySelectorAll('.setting')].filter(x => x.offsetParent).map(x => x.querySelector('.setting-slider select, .setting-slider input[type=range]')).map(x => [x.getBoundingClientRect().left, x.getBoundingClientRect().right])");
        await Assert.That(spans.Select(x => Math.Round(x[0])).Distinct().Count()).IsEqualTo(1);
        await Assert.That(spans.Select(x => Math.Round(x[1])).Distinct().Count()).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     A setting changed while a new song is on its way names the song as it was asked for, listed without the setting,
    ///     and makes it again with the setting once it is here.
    /// </summary>
    [Test]
    public async Task ASettingChangedWhileASongComes_NamesTheSongAsAsked_ThenMakesItAgain()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        await page.Settled();
        page.Slow = TimeSpan.FromSeconds(2);
        var count = page.Requests.Count;
        await page.Page.Locator("#generate").ClickAsync();
        await page.Until(() => page.Requests.Count > count, "the song asked for");
        await Assert.That(page.Requests[^1].Body.TryGetProperty("tempo", out var asked) && asked.ValueKind == System.Text.Json.JsonValueKind.Number).IsFalse();
        await page.SetSetting("tempo", 40);
        page.Slow = TimeSpan.Zero;
        // made again with the tempo once the song is here, the song as it came listed as it was asked for
        await page.Until(() => page.Requests.Count > count + 1 && page.Requests[^1].Body.TryGetProperty("tempo", out var tempo) && tempo.ValueKind == System.Text.Json.JsonValueKind.Number && tempo.GetInt32() == 40,
            "the song made again with the tempo", 20);
        var arrived = await page.Page.Locator("#history button[data-entry]").First.GetAttributeAsync("data-song");
        await page.Settled(20);
        await page.Until(async () => await page.IsGenerateEnabled(), "the song made again");
        // named as it came, without the tempo, and again with it once made again
        await Assert.That(await page.Page.Locator("#history button[data-entry]").First.GetAttributeAsync("data-song")).IsNotEqualTo(arrived);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A list's value given before the server lists its options is the song's own, not the list's first.</summary>
    [Test]
    public async Task AListGiven_BeforeItsOptionsCome_GivesWhatTheSongDrew()
    {
        // the lists' options never coming, as where the server's answer fails
        await using var page = await SongPage.Open(site, script: """
            const fetching = window.fetch;
            window.fetch = (input, init) => String(input).includes("api/songs/options") ? Promise.reject(new TypeError("offline")) : fetching(input, init);
            """);
        await page.FirstSong();
        await page.Settled();
        // a song whose mode is not the list's first, so that the first given in its place shows
        for (var i = 0; page.Requests[^1].Answered!.Value.GetProperty("mode").GetProperty("value").GetInt32() == 0; i++)
        {
            if (i == 20) throw new InvalidOperationException("No song drew a mode other than the first.");
            await page.Generate();
            await page.Settled();
        }
        var drawn = page.Requests[^1].Answered!.Value.GetProperty("mode").GetProperty("value").GetInt32();
        await Assert.That(await page.Page.Locator("select[aria-label='Mode'] option").CountAsync()).IsEqualTo(0);

        await page.Page.EvaluateAsync("() => document.getElementById('composition-panel').open = true");
        var count = page.Requests.Count;
        await page.Page.Locator(".setting:has(select[aria-label='Mode']) input[type=checkbox]").CheckAsync();
        await page.Until(() => page.Requests.Count > count && page.Requests[^1].Body.TryGetProperty("mode", out _), "the song asked for with the mode given");
        await Assert.That(page.Requests[^1].Body.GetProperty("mode").GetInt32()).IsEqualTo(drawn);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     Every box of the Composition and Parts panels is named Override and titled how it works, and ticking one by its name
    ///     asks for the song with its value, as the panel shows it.
    /// </summary>
    [Test]
    public async Task EveryPanelsBox_IsNamedOverride_AndTicking_OverridesTheValue()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        await page.Settled();

        // the Composition panel's and the Parts panel's, the tempo's and the bass's among them, a part's plays aside
        var boxes = await page.Page.EvaluateAsync<string[][]>(
            "() => [...document.querySelectorAll('#song-settings input[type=checkbox], #mixer input[type=checkbox]')].filter(x => !/^The .* plays$/.test(x.getAttribute('aria-label'))).map(x => [x.getAttribute('aria-label'), x.title])");
        await Assert.That(boxes.Select(x => x[0])).Contains("Override tempo");
        await Assert.That(boxes.Select(x => x[0])).Contains("Override bass");
        foreach (var box in boxes)
        {
            await Assert.That(box[0]).StartsWith("Override ");
            await Assert.That(box[1]).IsEqualTo("Tick to set it yourself; untick to let the song choose it");
        }

        await page.Page.EvaluateAsync("() => document.getElementById('composition-panel').open = true");
        var count = page.Requests.Count;
        await page.Page.Locator("#song-settings").GetByRole(AriaRole.Checkbox, new() { Name = "Override tempo", Exact = true }).CheckAsync();
        await page.Until(() => page.Requests.Count > count && page.Requests[^1].Body.TryGetProperty("tempo", out var tempo) && tempo.ValueKind == System.Text.Json.JsonValueKind.Number,
            "the song asked for with the tempo overridden");
        await Assert.That(page.Errors).IsEmpty();
    }
}
