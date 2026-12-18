using System.Globalization;
using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     The page's section values (sets.js SECTION_VALUES) are the server's (<c>/api/songs/options</c>, SongSets.ByHand): each
///     value the server serves that the Values at a section offer shown as its kind, an amount by a stepper between the
///     server's least and most, a pool by a select of the server's options in its order. The module is bundled, so that it is
///     read as the page shows it.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class SectionValueDomainsTest(Site site)
{
    private static bool IsView(IResponse x) => x.Url.EndsWith("api/songs/generate") && x.Request.Headers.GetValueOrDefault("accept") == "application/json";

    [Test]
    public async Task TheValuesAtASection_AreTheServersDomains()
    {
        using var client = new HttpClient { BaseAddress = site.Address };
        var served = JsonDocument.Parse(await client.GetStringAsync("api/songs/options")).RootElement.GetProperty("sectionValues").EnumerateArray()
            // who plays is set at a cell, not at the section's head, and the meter and the parts' instruments are not offered at
            // it yet
            .Where(x => x.GetProperty("name").GetString() is not ("section.plays" or "section.meter")
                        && !x.GetProperty("name").GetString()!.StartsWith("section.instrument."))
            .Select(x => x.Clone()).ToArray();
        await Assert.That(served.Select(x => x.GetProperty("name").GetString()))
            .IsEquivalentTo(["section.energy", "section.key", "section.tempo", "section.timeFeel", "section.mode", "section.chords"]);

        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        await page.Until(async () => await page.Page.Locator(".map-head").CountAsync() > 0, "the map shown");
        await page.Page.Locator(".map-head").First.ClickAsync();
        var values = page.Page.Locator(".map-selected .map-section-values");
        await values.Locator(":scope > summary").ClickAsync();
        await page.Until(async () => await values.GetAttributeAsync("open") is not null, "the Values unfolded");

        foreach (var entry in served)
        {
            var name = entry.GetProperty("name").GetString()!;
            // a section's own chords on the chords' row, the progression's, its field the degrees' domain
            if (entry.GetProperty("kind").GetString() == "degrees")
            {
                var field = values.Locator(".map-section-value[data-value='progression'] .map-chords-field");
                await Assert.That(await field.CountAsync()).IsEqualTo(1);
                await Assert.That(int.Parse((await field.GetAttributeAsync("data-min"))!)).IsEqualTo((int)entry.GetProperty("min").GetDouble());
                await Assert.That(int.Parse((await field.GetAttributeAsync("data-max"))!)).IsEqualTo((int)entry.GetProperty("max").GetDouble());
                await Assert.That(int.Parse((await field.GetAttributeAsync("data-max-count"))!)).IsEqualTo(entry.GetProperty("maxCount").GetInt32());
                continue;
            }
            var row = values.Locator($".map-section-value[data-value='{name}']");
            await Assert.That(await row.CountAsync()).IsEqualTo(1);
            var stepper = row.Locator(".map-stepper");
            var select = row.Locator("select");
            if (entry.GetProperty("kind").GetString() == "amount")
            {
                await Assert.That(await stepper.CountAsync()).IsEqualTo(1);
                await Assert.That(await select.CountAsync()).IsEqualTo(0);
                await Assert.That(double.Parse((await stepper.GetAttributeAsync("data-min"))!, CultureInfo.InvariantCulture)).IsEqualTo(entry.GetProperty("min").GetDouble());
                await Assert.That(double.Parse((await stepper.GetAttributeAsync("data-max"))!, CultureInfo.InvariantCulture)).IsEqualTo(entry.GetProperty("max").GetDouble());
                // a whole amount steps by one
                if (entry.GetProperty("whole").GetBoolean())
                    await Assert.That(await row.Locator(".map-stepper-value").TextContentAsync()).DoesNotContain(".");
            }
            else
            {
                await Assert.That(entry.GetProperty("kind").GetString()).IsEqualTo("pool");
                await Assert.That(await stepper.CountAsync()).IsEqualTo(0);
                // the options in order, a drawn value none of them names, listed first and disabled, left out
                var listed = entry.GetProperty("options").EnumerateArray().Select(x => x.GetString()!).ToArray();
                // a mode's options, its genre's first
                if (name == "section.mode")
                {
                    var modes = await select.Locator("option").EvaluateAllAsync<string[]>("xs => xs.map(x => x.value)");
                    await Assert.That(modes).IsEquivalentTo(listed);
                    continue;
                }
                var options = await select.Locator("option:not([disabled])").EvaluateAllAsync<string[]>("xs => xs.map(x => x.value)");
                await Assert.That(options).IsEquivalentTo(listed, CollectionOrdering.Matching);
            }
        }
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     The page's reading of degrees as they play (degrees.js playsAs), a section's own chords laid over and over, the
    ///     server's (SongSets.PlaysAs): the same on pairs given and played, those that play, those that do not, and those that
    ///     are no degrees.
    /// </summary>
    [Test]
    public async Task ThePagesDegreesPlayingAsSet_AreTheServers()
    {
        (string Given, string Played)[] pairs =
        [
            ("1 5", "1 5 1 5"), ("1 5", "1 5"), ("1", "1 1 1 1"), ("1 5", "1 5 1 4"), ("1 5 4", "1 5 4 1"), ("1 6 4 5", "1 6 4 5 1 6 4 5"), ("6 4", "4 6 4 6"),
            ("1 2 3", "1 2"), ("1 05", "1 5"), ("1 8", "1 8"), ("1  5", "1 5 1 5"), ("7", "7 7"), ("", "1")
        ];
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        var played = await page.Page.EvaluateAsync<bool[]>("""
            async ([source, pairs]) => {
                const { playsAs } = await import(URL.createObjectURL(new Blob([source], { type: "text/javascript" })));
                return pairs.map(([given, played]) => playsAs(given, played));
            }
            """, new object[] { File.ReadAllText(Path.Combine(Site.Root().FullName, "Rmg.WebApi", "Client", "degrees.js")), pairs.Select(x => new[] { x.Given, x.Played }).ToArray() });
        foreach (var ((given, playedAs), page_) in pairs.Zip(played))
            await Assert.That(page_).IsEqualTo(Rmg.Core.Composition.SongSets.PlaysAs(given, playedAs)).Because($"\"{given}\" as \"{playedAs}\"");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     The parts the page reads who plays of from a link (sets.js PLAYS_PARTS) are the server's (<c>section.plays</c>'s
    ///     options): a link setting each of them, and the riff's twin, the soloist and a part of no name, asks for the song
    ///     with each of the server's and sets the others aside alone, as not used.
    /// </summary>
    [Test]
    public async Task ThePartsWhoPlaysIsReadOf_AreTheServers()
    {
        using var client = new HttpClient { BaseAddress = site.Address };
        var served = JsonDocument.Parse(await client.GetStringAsync("api/songs/options")).RootElement.GetProperty("sectionValues").EnumerateArray()
            .Single(x => x.GetProperty("name").GetString() == "section.plays").GetProperty("options").EnumerateArray().Select(x => x.GetString()!).ToArray();
        string[] others = ["riffTwin", "solo", "kazoo"];

        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        var first = (await response.JsonAsync())!.Value.GetProperty("view").GetProperty("appearances")[0];
        var (section, role) = (first.GetProperty("section").GetInt64(), first.GetProperty("role").GetString());
        var sets = string.Join(",", served.Concat(others).Select(x => $$"""{"section":{{section}},"choice":"section.plays","option":"{{x}}","value":1,"role":"{{role}}"}"""));
        var uri = new Uri(page.Page.Url);
        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
        query["edits"] = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($$"""{"sets":[{{sets}}]}""")).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        await using var opened = await SongPage.Open(site, $"{uri.AbsolutePath}?{query}");
        await opened.FirstSong();
        var request = opened.Requests.First(x => x.Ended == "200");
        var asked = request.Body.GetProperty("sets").EnumerateArray().Select(x => x.GetProperty("option").GetString()!).ToArray();
        await Assert.That(asked).IsEquivalentTo(served);
        await opened.Until(async () => (await opened.Status()).StartsWith($"An edited song: {served.Length + others.Length} changes, "), "the edited link said");
        // those set aside, and any of a part the song leaves out, which the server does not apply
        var notApplied = int.Parse(System.Text.RegularExpressions.Regex.Match(await opened.Status(), @"(\d+) not applied").Groups[1].Value);
        await Assert.That(notApplied).IsGreaterThanOrEqualTo(others.Length);
        await Assert.That(opened.Errors).IsEmpty();
    }
}
