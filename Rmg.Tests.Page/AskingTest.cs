namespace Rmg.Tests.Page;

/// <summary>
///     The latest ask for a song is the one that plays: a seed asked for lets go of a song on its way, the same seed asked
///     for again does not, Stop lets go of it and keeps the page as it was, and a change of the settings is asked for once
///     the settings have stopped changing, of the song that is on the page by then.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class AskingTest(Site site)
{
    private static readonly TimeSpan Held = TimeSpan.FromMilliseconds(1500);

    /// <summary>A page with two songs on its list, the second on the page.</summary>
    private async Task<SongPage> WithTwoSongs()
    {
        var page = await SongPage.Open(site);
        await page.FirstSong();
        await page.Generate();
        return page;
    }

    [Test]
    public async Task ASongOnItsWay_NewOrMadeAgain_IsShownUnderTheSeed_UntilItIsHere()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        var making = page.Page.Locator(".now-playing [role=progressbar]");
        await Assert.That(await making.CountAsync()).IsEqualTo(0);

        page.Slow = Held;
        await page.Page.Locator("#generate").ClickAsync();
        await page.OnItsWay();
        await Assert.That(await making.GetAttributeAsync("aria-label")).IsEqualTo("Making the song");
        await page.Settled();
        await page.Until(async () => await making.CountAsync() == 0, "the bar gone with the song here");

        // and a song made again for a setting changed, which says nothing else of it
        await page.SetSetting("fills", 10);
        await page.OnItsWay();
        await Assert.That(await making.IsVisibleAsync()).IsTrue();
        await page.Settled();
        await page.Until(async () => await making.CountAsync() == 0, "the bar gone with the song made again");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ASeedFromTheList_WhileASongIsOnItsWay_TakesItsPlace()
    {
        await using var page = await WithTwoSongs();
        var current = await page.Seed();
        var picked = (await page.History()).First(x => x != current);
        var asked = page.Requests.Count;

        page.Slow = Held;
        await page.Page.Locator("#generate").ClickAsync();
        await page.OnItsWay();
        await page.HistoryItem(picked).ClickAsync();
        await page.Settled();

        var since = page.Since(asked);
        await Assert.That(since.Count).IsEqualTo(2);
        await Assert.That(since[0].Ended).IsEqualTo("aborted");
        await Assert.That(since[1].Seed).IsEqualTo(picked);
        await Assert.That(since[1].Ended).IsEqualTo("200");
        await page.Until(async () => await page.Seed() == picked && await page.IsGenerateEnabled(), "the picked song on the page");
    }

    [Test]
    public async Task Stop_WhileASongIsOnItsWay_LetsGoOfIt_AndThePageKeepsItsSong()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        await page.Playable();
        var before = await page.Seed();
        var asked = page.Requests.Count;

        page.Slow = Held;
        await page.Page.Locator("#generate").ClickAsync();
        await page.OnItsWay();
        await page.Page.Locator("#stop").ClickAsync();
        await page.Settled();

        await Assert.That(page.Since(asked).Single().Ended).IsEqualTo("aborted");
        await Assert.That(await page.Seed()).IsEqualTo(before);
        await Assert.That(await page.Status()).IsEqualTo("");
        await Assert.That(await page.IsGenerateEnabled()).IsTrue();
    }

    [Test]
    public async Task Stop_AfterASeedFromTheList_PutsBackTheSettingsOfTheSongOnThePage()
    {
        // the first song's entry has every setting drawn, and the second, the one on the page, has its feel given
        await using var page = await WithTwoSongs();
        var current = await page.Seed();
        var first = (await page.History()).First(x => x != current);
        await page.Playable();
        await page.SetSetting("feel", 10);
        await page.Until(async () => page.Requests.Count == 3 && page.Requests[^1].Ended == "200", "the song remade with its feel given");
        await Assert.That(await page.Given()).IsEqualTo("1 given");

        page.Slow = Held;
        await page.HistoryItem(first).ClickAsync();
        await page.OnItsWay();
        var during = await page.Given();
        await page.Page.Locator("#stop").ClickAsync();
        await page.Settled();

        await Assert.That(during).IsEqualTo("All drawn");
        await Assert.That(await page.Given()).IsEqualTo("1 given");
    }

    /// <summary>An ask that fails, here turned away every time, leaves the page as a Stop does, with the settings of the song on it.</summary>
    [Test]
    public async Task AFailedAskForASeedFromTheList_PutsBackTheSettingsOfTheSongOnThePage()
    {
        await using var page = await WithTwoSongs();
        var current = await page.Seed();
        var first = (await page.History()).First(x => x != current);
        await page.SetSetting("feel", 10);
        await page.Until(async () => page.Requests.Count == 3 && page.Requests[^1].Ended == "200", "the song remade with its feel given");

        page.Busy = 10;
        await page.HistoryItem(first).ClickAsync();
        await page.Until(async () => (await page.Status()).Contains("Could not generate"), "the page giving up", 15);

        await Assert.That(await page.Seed()).IsEqualTo(current);
        await Assert.That(await page.Given()).IsEqualTo("1 given");
    }

    /// <summary>
    ///     A setting moved while a song from the list is on its way, and the song stopped, the settings put back: no remake
    ///     of the song on the page asked for the setting put back, only the download of a mix moved after it.
    /// </summary>
    [Test]
    public async Task Stop_AfterASettingMovedWhileASongCame_AsksForNoRemake()
    {
        await using var page = await WithTwoSongs();
        var current = await page.Seed();
        var first = (await page.History()).First(x => x != current);
        await page.Playable();

        page.Slow = Held;
        await page.HistoryItem(first).ClickAsync();
        await page.OnItsWay();
        page.Slow = TimeSpan.Zero;
        await page.SetSetting("feel", 10);
        // every song asked for from the Stop on
        var asked = page.Requests.Count;
        await page.Page.Locator("#stop").ClickAsync();
        await page.Settled();

        // a mix moved after it, the file asked for with it its download alone, not a remake, which would say so as it
        // offered the file
        var download = page.Page.Locator("#download");
        var offered = await download.GetAttributeAsync("href");
        await page.SetSongVolume(30);
        await page.Until(async () => page.Since(asked).Any(x => x.Volume == 30 && x.Ended == "200") && await download.GetAttributeAsync("href") != offered, "the file with the mix offered");
        await Assert.That(await page.Status()).DoesNotContain("made again");
        await Assert.That(page.Since(asked).Count).IsEqualTo(1);
        await Assert.That(page.Since(asked)[0].Facet("feel")).IsNull();
        await Assert.That(await page.Seed()).IsEqualTo(current);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     A change of what the song is made of whose remake fails leaves the address and the download on the song heard,
    ///     with the mix moved since, so that a link names the song heard and not one that never came.
    /// </summary>
    [Test]
    public async Task ARemakeThatFails_LeavesTheLinkAndTheDownloadOnTheSongHeard()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        await page.Settled();

        // turned away every time it is asked, its retries too
        page.Busy = 4;
        await page.SetSetting("feel", 10);
        await page.Until(async () => (await page.Status()).Contains("Could not generate"), "the remake given up", 15);
        page.Busy = 0;

        // a mix moved since, which the address takes once it rests and the download asks for
        var (before, asked) = (page.Page.Url, page.Requests.Count);
        await page.SetSongVolume(30);
        await page.Until(() => page.Page.Url != before && page.Since(asked).Any(x => x.Ended == "200"), "the address and the download on the mix");
        await Assert.That(page.Since(asked).Single().Facet("feel")).IsNull();
        await Assert.That(page.Since(asked).Single().Volume).IsEqualTo(30);

        // and the link, opened where nothing is kept, asks for the song heard, the mix with it
        var link = page.Page.Url;
        await page.Page.EvaluateAsync("() => localStorage.clear()");
        asked = page.Requests.Count;
        await page.Page.GotoAsync(link);
        await page.Until(() => page.Requests.Count > asked, "the linked song asked for");
        await Assert.That(page.Since(asked)[0].Facet("feel")).IsNull();
        await Assert.That(page.Since(asked)[0].Volume).IsEqualTo(30);
    }

    /// <summary>
    ///     While a new song is on its way the page's settings are already its, but the song on the page is the one before,
    ///     so Share and Export wait for it rather than pair the old seed with the new settings.
    /// </summary>
    [Test]
    public async Task WhileASongIsOnItsWay_ShareAndExport_WaitForIt()
    {
        await using var page = await WithTwoSongs();
        await page.Playable();
        var current = await page.Seed();
        var first = (await page.History()).First(x => x != current);
        await Assert.That(await page.Page.Locator("#share").IsEnabledAsync()).IsTrue();

        page.Slow = Held;
        await page.HistoryItem(first).ClickAsync();
        await page.OnItsWay();
        await Assert.That(await page.Page.Locator("#share").IsDisabledAsync()).IsTrue();
        await Assert.That(await page.Page.Locator("#export-mp3").IsDisabledAsync()).IsTrue();

        await page.Settled();
        await page.Until(() => page.Page.Locator("#share").IsEnabledAsync(), "Share back once the song came");
        await page.Until(() => page.Page.Locator("#export-mp3").IsEnabledAsync(), "Export back once the song came");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheSameSeedAskedForTwice_WhileItIsOnItsWay_IsAskedForOnce()
    {
        await using var page = await WithTwoSongs();
        var current = await page.Seed();
        var other = (await page.History()).First(x => x != current);
        var asked = page.Requests.Count;

        page.Slow = Held;
        await page.HistoryItem(other).ClickAsync();
        await page.OnItsWay();
        await page.HistoryItem(other).ClickAsync();
        await page.Settled();

        var since = page.Since(asked);
        await Assert.That(since.Count).IsEqualTo(1);
        await Assert.That(since[0].Ended).IsEqualTo("200");
    }

    [Test]
    public async Task SettingsChangedOneAfterAnother_AreAskedForOnce_AsTheyStand()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        var asked = page.Requests.Count;

        // one after another within the page's wait before it remakes, however slow the test's round trips
        await page.Page.EvaluateAsync("""
            () => {
                const range = document.querySelector("input[data-setting='feel']");
                for (const value of [10, 20, 30]) {
                    range.value = String(value);
                    range.dispatchEvent(new Event("input"));
                    range.dispatchEvent(new Event("change"));
                }
            }
            """);

        await page.Until(() => page.Requests.Count > asked, "the song asked for again");
        await page.Settled();
        await Task.Delay(SongPage.PastRemake);

        var remade = page.Since(asked).Single();
        await Assert.That(remade.Seed).IsEqualTo(await page.Seed());
        await Assert.That(remade.Facet("feel")).IsEqualTo(30);
    }

    [Test]
    public async Task ASettingChanged_WhileANewSongIsOnItsWay_RemakesTheNewSong()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        var old = await page.Seed();
        var asked = page.Requests.Count;

        page.Slow = Held;
        await page.Page.Locator("#generate").ClickAsync();
        await page.OnItsWay();
        await page.SetSetting("feel", 10);
        await page.Until(() => page.Requests.Count == asked + 2, "the new song remade", 15);
        await page.Settled();

        var since = page.Since(asked);
        var arrived = await page.Seed();
        await Assert.That(arrived).IsNotEqualTo(old);
        await Assert.That(since.Any(x => x.Seed == old)).IsFalse();
        await Assert.That(since[1].Seed).IsEqualTo(arrived);
        await Assert.That(since[1].Facet("feel")).IsEqualTo(10);
    }

    /// <summary>Counts every time the song panel shows a song being made, which a remake does and a download's fetch never.</summary>
    private const string CountMaking = """
        window.makings = 0;
        new MutationObserver(records => window.makings += records.flatMap(r => [...r.addedNodes]).filter(n => n.classList?.contains("work") && n.closest(".now-playing")).length)
            .observe(document, { childList: true, subtree: true });
        """;

    [Test]
    public async Task TheMixChanged_WhileARemakeIsOnItsWay_IsFetchedForTheDownloadOnceTheRemakeIsHere()
    {
        await using var page = await SongPage.Open(site, script: CountMaking);
        await page.FirstSong();
        await page.Page.EvaluateAsync("() => { window.makings = 0; }");
        var asked = page.Requests.Count;

        page.Slow = Held;
        await page.SetSetting("feel", 10);
        await page.OnItsWay();
        await page.SetSongVolume(30);
        await page.Until(() => page.Requests.Count == asked + 2, "the download fetched with the mix", 15);
        await page.Settled();

        var (remake, download) = (page.Since(asked)[0], page.Since(asked)[1]);
        await Assert.That(remake.Ended).IsEqualTo("200");
        await Assert.That(download.Volume).IsEqualTo(30);
        await Assert.That(download.SentAt).IsGreaterThanOrEqualTo(remake.EndedAt!.Value);
        // the song made once, the second request the download's alone
        await Assert.That(await page.Page.EvaluateAsync<int>("() => window.makings")).IsEqualTo(1);
    }
}
