using System.Globalization;
using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     The page's section values (sets.js SECTION_VALUES) are the server's (<c>/api/songs/options</c>, SongSets.ByHand): each
///     value the server serves that the Values at a section offer shown as its kind, an amount by a stepper between the
///     server's least and most, a pool by a select of the server's options in its order. The module is bundled, so that it is
///     read as the page shows it; and a part's instrument at a cell, every General MIDI instrument, the role's own first,
///     and a link's sets read in the same domains, the meter of every appearance only.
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
            // who plays and the parts' instruments are set at a cell, not at the section's head, and the devices, with a group,
            // in their own rows (DeviceValuesTest)
            .Where(x => x.GetProperty("name").GetString() is not "section.plays" && !x.GetProperty("name").GetString()!.StartsWith("section.instrument.")
                        && (!x.TryGetProperty("group", out var group) || group.ValueKind == JsonValueKind.Null))
            .Select(x => x.Clone()).ToArray();
        await Assert.That(served.Select(x => x.GetProperty("name").GetString()))
            .IsEquivalentTo(["section.energy", "section.key", "section.tempo", "section.timeFeel", "section.mode", "section.chords", "section.meter"]);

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

    /// <summary>The General MIDI instruments' names as the page shows them (instruments.js), by their programs, read from the module.</summary>
    private static string[] PageInstrumentNames()
    {
        var source = File.ReadAllText(Path.Combine(Site.Root().FullName, "Rmg.WebApi", "Client", "instruments.js"));
        var families = source[source.IndexOf("INSTRUMENT_FAMILIES", StringComparison.Ordinal)..source.IndexOf("DRUM_KITS", StringComparison.Ordinal)];
        return
        [
            ..System.Text.RegularExpressions.Regex.Matches(families, @"instruments: \[(?<names>[^\]]*)\]")
                .SelectMany(x => System.Text.RegularExpressions.Regex.Matches(x.Groups["names"].Value, "\"([^\"]+)\"").Select(n => n.Groups[1].Value))
        ];
    }

    /// <summary>A list of names the page keeps (sets.js), by its constant's name, read from the module.</summary>
    private static string[] PageList(string name)
    {
        var source = File.ReadAllText(Path.Combine(Site.Root().FullName, "Rmg.WebApi", "Client", "sets.js"));
        var start = source.IndexOf($"export const {name} = [", StringComparison.Ordinal);
        var list = source[start..source.IndexOf(']', start)];
        return [..System.Text.RegularExpressions.Regex.Matches(list, "\"([^\"]+)\"").Select(x => x.Groups[1].Value)];
    }

    /// <summary>
    ///     The parts and the instruments the page reads a link's instrument sets by (sets.js INSTRUMENT_PARTS, INSTRUMENTS),
    ///     which it reads before the server lists its options, are the server's: a part for each <c>section.instrument.*</c>
    ///     it serves, and each one's options, which it serves its role's own first.
    /// </summary>
    [Test]
    public async Task TheInstrumentsALinkIsReadBy_AreTheServers()
    {
        using var client = new HttpClient { BaseAddress = site.Address };
        var served = JsonDocument.Parse(await client.GetStringAsync("api/songs/options")).RootElement.GetProperty("sectionValues").EnumerateArray()
            .Where(x => x.GetProperty("name").GetString()!.StartsWith("section.instrument.")).Select(x => x.Clone()).ToArray();
        await Assert.That(PageList("INSTRUMENT_PARTS")).IsEquivalentTo(served.Select(x => x.GetProperty("name").GetString()!["section.instrument.".Length..]));
        foreach (var entry in served)
            await Assert.That(PageList("INSTRUMENTS")).IsEquivalentTo(entry.GetProperty("options").EnumerateArray().Select(x => x.GetString()!));
    }

    /// <summary>
    ///     A part's instrument at a cell (map.js instrumentRow) offers the server's options (<c>/api/songs/options</c>,
    ///     <c>section.instrument.&lt;part&gt;</c>): every General MIDI instrument in the server's order, the role's own
    ///     (<c>roleOptions</c>) first in a group of their own, each named as the page names its program (instruments.js), the
    ///     server's name of the program its option (GeneralMidi.Programs by GenreChoices.Name).
    /// </summary>
    [Test]
    public async Task TheInstrumentsAtACell_AreTheServers()
    {
        using var client = new HttpClient { BaseAddress = site.Address };
        var served = JsonDocument.Parse(await client.GetStringAsync("api/songs/options")).RootElement.GetProperty("sectionValues").EnumerateArray()
            .Where(x => x.GetProperty("name").GetString()!.StartsWith("section.instrument.")).Select(x => x.Clone()).ToArray();
        var names = PageInstrumentNames();
        await Assert.That(names.Length).IsEqualTo(Rmg.Core.Songs.GeneralMidi.Programs.Length);
        var labelOf = Rmg.Core.Songs.GeneralMidi.Programs.Select((x, i) => (Option: Rmg.Core.Composition.GenreChoices.Name(x), Label: names[i])).ToDictionary(x => x.Option, x => x.Label);

        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        var view = (await response.JsonAsync())!.Value.GetProperty("view").Clone();
        await page.Until(async () => await page.Page.Locator(".map-head").CountAsync() > 0, "the map shown");
        // a part with an instrument of its own to set where it plays first
        var found = served.Select(x => x.GetProperty("name").GetString()!["section.instrument.".Length..])
            .SelectMany(p => view.GetProperty("appearances").EnumerateArray().Select((a, c) => (Part: p, Column: c, Appearance: a)))
            .First(x => x.Appearance.GetProperty("values").TryGetProperty($"section.instrument.{x.Part}", out _)
                        && x.Appearance.GetProperty("plays").EnumerateArray().Any(p => p.GetString() == x.Part));
        var (part, column) = (found.Part, found.Column);
        await page.Page.Locator($".map-cell[data-part='{part}']").Nth(column).ClickAsync();
        var values = page.Page.Locator(".map-selected .map-cell-values");
        await values.Locator(":scope > summary").ClickAsync();
        await page.Until(async () => await values.GetAttributeAsync("open") is not null, "the Values unfolded");
        var select = values.Locator(".map-instrument-value select");

        var entry = served.Single(x => x.GetProperty("name").GetString() == $"section.instrument.{part}");
        var options = entry.GetProperty("options").EnumerateArray().Select(x => x.GetString()!).ToArray();
        var own = entry.GetProperty("roleOptions").EnumerateArray().Select(x => x.GetString()!).ToArray();
        await Assert.That(await select.Locator("option").EvaluateAllAsync<string[]>("xs => xs.map(x => x.value)")).IsEquivalentTo(options, CollectionOrdering.Matching);
        await Assert.That(await select.Locator("optgroup").First.Locator("option").EvaluateAllAsync<string[]>("xs => xs.map(x => x.value)")).IsEquivalentTo(own, CollectionOrdering.Matching);
        var shown = await select.Locator("option").EvaluateAllAsync<string[]>("xs => xs.map(x => x.value + '|' + x.textContent.replace(' · chosen by the song', ''))");
        foreach (var x in shown)
        {
            var (option, label) = (x[..x.IndexOf('|')], x[(x.IndexOf('|') + 1)..]);
            await Assert.That(label).IsEqualTo(labelOf[option]).Because(option);
        }
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     A link's sets are read in their domains, the server's: a part's instrument of an option the server lists, asked for,
    ///     one of no instrument and one of a part with none set aside; a value set for every appearance only, the meter,
    ///     (<c>everyAppearanceOnly</c>) asked for of every appearance, and of one appearance set aside, each alone, as not used.
    /// </summary>
    [Test]
    public async Task ALinksInstrumentsAndMeters_AreReadInTheServersDomains()
    {
        using var client = new HttpClient { BaseAddress = site.Address };
        var served = JsonDocument.Parse(await client.GetStringAsync("api/songs/options")).RootElement.GetProperty("sectionValues").EnumerateArray().Select(x => x.Clone()).ToArray();
        var everyOnly = served.Where(x => x.GetProperty("everyAppearanceOnly").GetBoolean()).ToArray();
        await Assert.That(everyOnly.Select(x => x.GetProperty("name").GetString()).Where(x => !x!.StartsWith("section.drumRole."))).IsEquivalentTo(["section.meter"]);
        var meter = everyOnly.Single(x => x.GetProperty("name").GetString() == "section.meter").GetProperty("options")[1].GetString()!;
        var instrument = served.Single(x => x.GetProperty("name").GetString() == "section.instrument.bass").GetProperty("options")[5].GetString()!;

        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        var appearances = (await response.JsonAsync())!.Value.GetProperty("view").GetProperty("appearances");
        var last = appearances[appearances.GetArrayLength() - 1];
        var (section, role) = (last.GetProperty("section").GetInt64(), last.GetProperty("role").GetString());
        var at = $$"""{"ordinal":{{last.GetProperty("ordinal").GetInt32()}},"copy":{{last.GetProperty("copy").GetInt32()}}}""";
        string Set(string choice, string option, string appearance = "") =>
            $$"""{"section":{{section}},"choice":"{{choice}}","option":"{{option}}","value":null,"role":"{{role}}"{{appearance}}}""";
        string[] good = [Set("section.instrument.bass", instrument), Set("section.meter", meter)];
        string[] bad = [Set("section.instrument.bass", "kazoo"), Set("section.instrument.drum", instrument), Set("section.meter", meter, $",\"appearance\":{at}"), Set("section.meter", "4/5")];
        var uri = new Uri(page.Page.Url);
        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
        query["edits"] = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($$"""{"sets":[{{string.Join(",", good.Concat(bad))}}]}""")).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        await using var opened = await SongPage.Open(site, $"{uri.AbsolutePath}?{query}");
        await opened.FirstSong();
        var request = opened.Requests.First(x => x.Ended == "200");
        var asked = request.Body.GetProperty("sets").EnumerateArray()
            .Select(x => $"{x.GetProperty("choice").GetString()} {x.GetProperty("option").GetString()} {x.TryGetProperty("appearance", out _)}").ToArray();
        await Assert.That(asked).IsEquivalentTo([$"section.instrument.bass {instrument} False", $"section.meter {meter} False"]);
        await opened.Until(async () => (await opened.Status()).StartsWith($"An edited song: {good.Length + bad.Length} changes, "), "the edited link said");
        var notApplied = int.Parse(System.Text.RegularExpressions.Regex.Match(await opened.Status(), @"(\d+) not applied").Groups[1].Value);
        await Assert.That(notApplied).IsGreaterThanOrEqualTo(bad.Length);
        await Assert.That(opened.Errors).IsEmpty();
    }
}
