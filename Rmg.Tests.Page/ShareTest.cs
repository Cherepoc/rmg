using System.Text;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     The song's link handed over by Share: copied on a desktop, the song and its settings in it; an edited song's said to be
///     long where it is longer than chat apps keep, with Save a copy.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class ShareTest(Site site)
{
    [Test]
    public async Task OnADesktop_Share_CopiesTheLink_EvenWhereTheBrowserOffersAShareSheetWithNothingBehindIt()
    {
        // as a browser on Linux has it: a share sheet that fails as if it were closed
        await using var page = await SongPage.Open(site, script: "navigator.share = () => Promise.reject(new DOMException('no share sheet', 'AbortError'));");
        await page.Page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await page.FirstSong();

        await page.Page.Locator("#share").ClickAsync();
        await page.Until(async () => await page.Page.Locator("#share-label").TextContentAsync() == "Copied", "the link copied");
        var copied = await page.Page.EvaluateAsync<string>("() => navigator.clipboard.readText()");
        var asked = new Uri(copied).Query.TrimStart('?').Split('&').Select(x => x.Split('=')).ToDictionary(x => x[0], x => Uri.UnescapeDataString(x[1]));
        await Assert.That(asked["song"]).IsEqualTo(await page.Seed());
        await Assert.That(asked.ContainsKey("settings")).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>An edited link of song 7Fq2 with a part's take in each of <paramref name="sections" /> sections.</summary>
    private static string EditedLink(int sections)
    {
        var takes = string.Join(",", Enumerable.Range(0, sections).Select(x => $$"""{"section":{{x}},"role":"verse","part":"drum","take":1}"""));
        var text = Convert.ToBase64String(Encoding.UTF8.GetBytes($$"""{"takes":[{{takes}}]}""")).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        return $"?song=7Fq2&edits={text}";
    }

    [Test]
    [Arguments(40, true)]
    [Arguments(2, false)]
    public async Task AnEditedSongsLink_Copied_IsSaidLong_WithSaveACopy_OnlyWhereItIsLongerThanLinksAreKept(int sections, bool isLong)
    {
        // copied to a clipboard of the page's own, as the browser's is every test's at once
        await using var page = await SongPage.Open(site, EditedLink(sections), script: "navigator.clipboard.writeText = () => Promise.resolve();");
        await page.FirstSong();
        await page.Until(async () => (await page.Status()).StartsWith("An edited song"), "the edited link said");

        await page.Page.Locator("#share").ClickAsync();
        await page.Until(async () => (await page.Status()).StartsWith("Link to song 7Fq2 ✎ copied."), "the link copied");
        // the link as the page writes it into its address too
        var copied = page.Page.Url;
        await Assert.That(copied.Length > 2000).IsEqualTo(isLong);
        var status = await page.Status();
        var save = page.Page.Locator("#status-actions").GetByRole(AriaRole.Button, new() { Name = "Save a copy", Exact = true });
        if (isLong)
        {
            await Assert.That(status).Contains($"It is long, {copied.Length.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} characters, and a chat app or mail may cut it: Save a copy in So far keeps it in this browser.");
            await save.ClickAsync();
            await page.Until(async () => await page.Page.Locator("#history .history-edited").CountAsync() == 2, "a copy saved");
        }
        else
        {
            await Assert.That(status).DoesNotContain("It is long");
            await Assert.That(await save.CountAsync()).IsEqualTo(0);
        }
        await Assert.That(page.Errors).IsEmpty();
    }
}
