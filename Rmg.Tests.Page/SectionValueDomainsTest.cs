using System.Globalization;
using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     The page's rows and a link's sets are the server's entries (<c>/api/songs/options</c>, sets.js entryOf), the page
///     naming none of their domains or words: each value the Values at a section offer shown as its kind, an amount by a
///     slider between the server's least and most, by its step, a pool by a select of the server's options, labelled as the server
///     words it; every part's rhythm, feel, figure and arpeggio, who plays and its instrument built from their entries; a
///     part's instrument at a cell, every General MIDI instrument, the role's own first; the values still rows where the genre
///     choices that word their options could not be fetched; and a link's sets kept until the entries are served, read in
///     their domains then, a set of an unknown or out-of-domain value set aside.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class SectionValueDomainsTest(Site site)
{
    private static bool IsView(IResponse x) => x.Url.EndsWith("api/songs/generate") && x.Request.Headers.GetValueOrDefault("accept") == "application/json";

    /// <summary>Whether an entry gives none of a field, left out or null.</summary>
    private static bool IsNone(JsonElement entry, string field) => !entry.TryGetProperty(field, out var value) || value.ValueKind == JsonValueKind.Null;

    /// <summary>The entries the server serves (<c>/api/songs/options</c>).</summary>
    private async Task<JsonElement[]> Served()
    {
        using var client = new HttpClient { BaseAddress = site.Address };
        return [..JsonDocument.Parse(await client.GetStringAsync("api/songs/options")).RootElement.GetProperty("sectionValues").EnumerateArray().Select(x => x.Clone())];
    }

    /// <summary>The sets a request asked for, each "section choice option value appearance", "-" for none.</summary>
    private static string[] Sets(SongRequest request) =>
        request.Body.TryGetProperty("sets", out var sets)
            ? [..sets.EnumerateArray().Select(x => $"{x.GetProperty("section").GetInt64()} {x.GetProperty("choice").GetString()} {x.GetProperty("option").GetString() ?? "-"} "
                                                    + $"{(x.GetProperty("value").ValueKind == JsonValueKind.Null ? "-" : x.GetProperty("value").GetDouble().ToString("0.##", CultureInfo.InvariantCulture))} "
                                                    + $"{(x.TryGetProperty("appearance", out _) ? "one" : "every")}")]
            : [];

    [Test]
    public async Task TheValuesAtASection_AreTheServersDomains()
    {
        using var client = new HttpClient { BaseAddress = site.Address };
        var served = JsonDocument.Parse(await client.GetStringAsync("api/songs/options")).RootElement.GetProperty("sectionValues").EnumerateArray()
            // who plays, the parts' instruments and their own entries are set at a cell, not at the section's head, and the
            // devices, with a group, in their own rows (DeviceValuesTest)
            .Where(x => x.GetProperty("name").GetString() is not "section.plays" && IsNone(x, "part") && IsNone(x, "group"))
            .Select(x => x.Clone()).ToArray();
        await Assert.That(served.Select(x => x.GetProperty("name").GetString())).IsEquivalentTo([
            "section.energy", "sectionLength", "texture", "section.timeFeel", "section.key", "section.tempo", "section.mode", "progression", "section.chords", "harmonicRhythm",
            "section.meter"
        ], CollectionOrdering.Matching);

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
            // labelled as the server words it
            await Assert.That(await row.Locator(".map-set-label").TextContentAsync()).StartsWith(entry.GetProperty("words")[0].GetProperty("label").GetString()!).Because(name);
            // the progression's on the chords' row, its options the song's own and the genre's templates
            if (name == "progression")
                continue;
            var slider = row.Locator("input[type='range']");
            var select = row.Locator("select");
            if (entry.GetProperty("kind").GetString() == "amount")
            {
                await Assert.That(await slider.CountAsync()).IsEqualTo(1);
                await Assert.That(await select.CountAsync()).IsEqualTo(0);
                await Assert.That(double.Parse((await slider.GetAttributeAsync("min"))!, CultureInfo.InvariantCulture)).IsEqualTo(entry.GetProperty("min").GetDouble());
                await Assert.That(double.Parse((await slider.GetAttributeAsync("max"))!, CultureInfo.InvariantCulture)).IsEqualTo(entry.GetProperty("max").GetDouble());
                await Assert.That(double.Parse((await slider.GetAttributeAsync("step"))!, CultureInfo.InvariantCulture)).IsEqualTo(entry.GetProperty("step").GetDouble());
                // its output the value in short, its leading part, never cut, whole in its title as the slider says it
                var output = row.Locator(".map-set-amount");
                var whole = (await slider.GetAttributeAsync("aria-valuetext"))!;
                await Assert.That(await output.GetAttributeAsync("title")).IsEqualTo(whole).Because(name);
                await Assert.That(whole).StartsWith((await output.TextContentAsync())!).Because(name);
                await Assert.That(await output.EvaluateAsync<bool>("x => x.scrollWidth <= x.clientWidth")).IsTrue().Because(name);
                // a whole amount steps by one
                if (entry.GetProperty("whole").GetBoolean())
                    await Assert.That(await row.Locator(".map-set-amount").TextContentAsync()).DoesNotContain(".");
            }
            else
            {
                await Assert.That(entry.GetProperty("kind").GetString()).IsEqualTo("pool");
                await Assert.That(await slider.CountAsync()).IsEqualTo(0);
                // the options in order, a drawn value none of them names, listed first and disabled, left out
                var listed = entry.GetProperty("options").EnumerateArray().Select(x => x.GetString()!).ToArray();
                // a mode's options and a pace's, its genre's first
                if (name is "section.mode" or "harmonicRhythm")
                {
                    var modes = await select.Locator("option").EvaluateAllAsync<string[]>("xs => xs.map(x => x.value)");
                    await Assert.That(modes).IsEquivalentTo(listed);
                    continue;
                }
                var options = await select.Locator("option:not([disabled])").EvaluateAllAsync<string[]>("xs => xs.map(x => x.value)");
                await Assert.That(options).IsEquivalentTo(listed, CollectionOrdering.Matching).Because(name);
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
    ///     The parts the page reads who plays of from a link are the server's (<c>section.plays</c>'s options): a link setting
    ///     each of them, and the riff's twin, the soloist and a part of no name, asks for the song with each of the server's and
    ///     sets the others aside alone, as not used.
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
        var shown = await select.Locator("option").EvaluateAllAsync<string[]>("xs => xs.map(x => x.value + '|' + x.textContent)");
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

    /// <summary>
    ///     Every part's own entries build its rows from the server's (sets.js entryOf), at the first cell it plays: each rhythm
    ///     setting's slider labelled as the server words it, stepped as it steps it, between its worded ends; its feel, its
    ///     figure and its arpeggio labelled so; the drums' in the tab of each role that plays; and its Values' who plays and
    ///     instrument labelled so.
    /// </summary>
    [Test]
    public async Task EveryPartsEntries_BuildItsRows()
    {
        var served = await Served();
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        var appearances = (await response.JsonAsync())!.Value.GetProperty("view").GetProperty("appearances").Clone();
        await page.Until(async () => await page.Page.Locator(".map-head").CountAsync() > 0, "the map shown");
        var selected = page.Page.Locator(".map-selected");
        string Label(JsonElement entry, int at = 0) => entry.GetProperty("words")[at].GetProperty("label").GetString()!;

        // each entry's rows at the selection, by the subject its name is of
        async Task Rows(IEnumerable<JsonElement> entries)
        {
            foreach (var entry in entries)
            {
                var name = entry.GetProperty("name").GetString()!;
                if (entry.GetProperty("kind").GetString() == "setting")
                {
                    var options = entry.GetProperty("options").EnumerateArray().Select(x => x.GetString()!).ToArray();
                    for (var i = 0; i < options.Length; i++)
                    {
                        var row = selected.Locator($"[data-focus-key='row:{name}.{options[i]}']");
                        await Assert.That(await row.Locator(".map-set-label").TextContentAsync()).IsEqualTo(Label(entry, i)).Because(name);
                        var words = entry.GetProperty("words")[i];
                        var step = IsNone(words, "step") ? entry.GetProperty("step").GetDouble() : words.GetProperty("step").GetDouble();
                        await Assert.That(double.Parse((await row.Locator("input[type='range']").GetAttributeAsync("step"))!, CultureInfo.InvariantCulture)).IsEqualTo(step).Because(name);
                        await Assert.That(await row.Locator(".map-set-end").AllTextContentsAsync())
                            .IsEquivalentTo(words.GetProperty("ends").EnumerateArray().Select(x => x.GetString()!), CollectionOrdering.Matching).Because(name);
                    }
                }
                else
                    await Assert.That(await selected.Locator($"[data-focus-key='row:{name}'] .map-set-label").TextContentAsync()).IsEqualTo(Label(entry)).Because(name);
            }
        }

        var own = served.Where(x => IsNone(x, "group") && !IsNone(x, "part") && IsNone(x, "roleOptions")).ToArray();
        var plays = served.Single(x => x.GetProperty("name").GetString() == "section.plays");
        var checkedParts = 0;
        foreach (var part in own.Select(x => x.GetProperty("part").GetString()!).Distinct())
        {
            var column = appearances.EnumerateArray().Select((a, c) => (a, c)).Where(x => x.a.GetProperty("plays").EnumerateArray().Any(p => p.GetString() == part)).Select(x => x.c)
                .DefaultIfEmpty(-1).First();
            if (column < 0)
                continue;
            checkedParts++;
            await page.Page.Locator($".map-cell[data-part='{part}']").Nth(column).ClickAsync();
            var how = selected.Locator(".map-how-plays");
            if (await how.GetAttributeAsync("open") is null) await how.Locator(":scope > summary").ClickAsync();
            await page.Until(async () => await how.GetAttributeAsync("open") is not null, "How it plays unfolded");
            var chosen = appearances[column].TryGetProperty("chosen", out var given) ? given : default;
            if (part == "drum")
            {
                // each role's tab where it plays, its entries those of its name, a figure of no role's tab none's
                foreach (var role in served.First(e => !IsNone(e, "optionsAre") && e.GetProperty("optionsAre").GetString() == "drumRoles").GetProperty("options").EnumerateArray()
                             .Select(r => r.GetString()!).Where(r => chosen.ValueKind == JsonValueKind.Object && chosen.TryGetProperty($"feel.{r}", out _)))
                {
                    await selected.Locator($".map-drum-tab[data-tab='{role}']").ClickAsync();
                    await page.Until(async () => await selected.Locator($".map-drum-tab[data-tab='{role}']").GetAttributeAsync("aria-selected") == "true", "the role's tab");
                    await Rows(own.Where(e => e.GetProperty("part").GetString() == part && e.GetProperty("name").GetString()!.EndsWith($".{role}")));
                }
                await selected.Locator(".map-drum-tab[data-tab='all']").ClickAsync();
            }
            else
                await Rows(own.Where(e => e.GetProperty("part").GetString() == part));
            var values = selected.Locator(".map-cell-values");
            if (await values.GetAttributeAsync("open") is null) await values.Locator(":scope > summary").ClickAsync();
            await page.Until(async () => await values.GetAttributeAsync("open") is not null, "the Values unfolded");
            if (plays.GetProperty("options").EnumerateArray().Any(o => o.GetString() == part))
                await Assert.That(await values.Locator(".map-plays .map-set-label").TextContentAsync()).IsEqualTo(Label(plays)).Because(part);
            var instrument = served.FirstOrDefault(e => !IsNone(e, "roleOptions") && e.GetProperty("part").GetString() == part);
            if (instrument.ValueKind == JsonValueKind.Object && appearances[column].GetProperty("values").TryGetProperty(instrument.GetProperty("name").GetString()!, out _))
                await Assert.That(await values.Locator(".map-instrument-value .map-set-label").TextContentAsync()).IsEqualTo(Label(instrument)).Because(part);
        }
        await Assert.That(checkedParts).IsGreaterThanOrEqualTo(3);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     A section's Values where the genre choices that word their options could not be fetched (map.js sectionValues): each
    ///     value of its own still a row, by its options' names, the chords' among them with the song's own and your own, and a
    ///     note saying what their words need.
    /// </summary>
    [Test]
    public async Task TheValuesAtASection_WhereTheGenreChoicesCouldNotBeFetched_AreRowsOfTheirOptionsNames_AndTheNoteSaysSo()
    {
        await using var page = await SongPage.Open(site,
            prepare: context => context.RouteAsync("**/api/genres/choices", route => route.FulfillAsync(new RouteFulfillOptions { Status = 500, Body = "" })));
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        await page.Until(async () => await page.Page.Locator(".map-head").CountAsync() > 0, "the map shown");
        await page.Page.Locator(".map-head").First.ClickAsync();
        var values = page.Page.Locator(".map-selected .map-section-values");
        await values.Locator(":scope > summary").ClickAsync();
        await page.Until(async () => await values.GetAttributeAsync("open") is not null, "the Values unfolded");

        await Assert.That(await values.Locator(":scope > .map-note").AllTextContentsAsync()).IsEquivalentTo([
            "The options of bars, how the parts come in, the chords and their pace show by their names: their words need the genre choices, which could not be fetched."
        ]);
        // every value of the section's own still a row, the chords' offering the song's own, the genre's templates and your own
        foreach (var name in new[] { "sectionLength", "texture", "progression", "harmonicRhythm" })
            await Assert.That(await values.Locator($".map-section-value[data-value='{name}']").CountAsync()).IsEqualTo(1);
        var chords = values.Locator(".map-section-value[data-value='progression']");
        var offered = await chords.Locator("select option").EvaluateAllAsync<string[]>("xs => xs.map(x => x.value)");
        await Assert.That(offered.First()).IsEqualTo("drawn");
        await Assert.That(offered.Last()).IsEqualTo("own");
        await Assert.That(await chords.Locator(".map-chords-field").CountAsync()).IsEqualTo(1);
        // but the choices' own failure, as the browser reports it
        await Assert.That(page.Errors.Where(x => !x.Contains("api/genres/choices"))).IsEmpty();
    }

    /// <summary>
    ///     A link's sets are kept until the server serves its entries and read by them then (sets.js readSets): a section's own
    ///     values', a part's rhythm's, feel's and figure's, who plays' and an instrument's in their domains asked for; a choice the
    ///     server serves none of, an option none of its entry's, a value out of its range or of no whole number where it must
    ///     be one, a pool's with a value, degrees past their most or out of their range and an instrument none of the served set
    ///     aside, each alone, as not used.
    /// </summary>
    [Test]
    public async Task ALinksSets_ReadBeforeTheEntriesAreServed_AreKeptAndReadByThem()
    {
        var served = await Served();
        var figure = served.Single(x => x.GetProperty("name").GetString() == "figure.bass").GetProperty("options")[1].GetString()!;
        var feel = served.Single(x => x.GetProperty("name").GetString() == "feel.bass").GetProperty("options")[1].GetString()!;
        var length = served.Single(x => x.GetProperty("name").GetString() == "sectionLength").GetProperty("options")[0].GetString()!;
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        var appearances = (await response.JsonAsync())!.Value.GetProperty("view").GetProperty("appearances");
        var last = appearances[appearances.GetArrayLength() - 1];
        var (section, role) = (last.GetProperty("section").GetInt64(), last.GetProperty("role").GetString());
        string Set(string choice, string? option, string value) =>
            $$"""{"section":{{section}},"choice":"{{choice}}","option":{{JsonSerializer.Serialize(option)}},"value":{{value}},"role":"{{role}}"}""";
        string[] good =
        [
            Set("section.energy", null, "1.25"), Set("section.key", null, "2"), Set("section.timeFeel", "half", "null"), Set("sectionLength", length, "null"),
            Set("rhythm.bass", "speed", "0.75"), Set("feel.bass", feel, "null"), Set("figure.bass", figure, "null"), Set("section.plays", "pad", "0"),
            Set("section.instrument.bass", "fretlessBass", "null")
        ];
        string[] bad =
        [
            Set("section.energy", null, "3"), Set("section.key", null, "0.5"), Set("section.timeFeel", "kazoo", "null"), Set("rhythm.bass", "kazoo", "0.5"),
            Set("rhythm.bass", "fullness", "1.5"), Set("feel.bass", feel, "1"), Set("rhythm.kazoo", "speed", "0.5"), Set("section.plays", "kazoo", "1"),
            Set("section.chords", string.Join(" ", Enumerable.Repeat("1", 65)), "null"), Set("section.chords", "1 8", "null"), Set("section.instrument.bass", "kazoo", "null")
        ];
        var uri = new Uri(page.Page.Url);
        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
        query["edits"] = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($$"""{"sets":[{{string.Join(",", good.Concat(bad))}}]}""")).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        // the server's entries served late, so that the link's sets are read before them and again once they come
        await using var opened = await SongPage.Open(site, $"{uri.AbsolutePath}?{query}", prepare: context => context.RouteAsync("**/api/songs/options", async route =>
        {
            await Task.Delay(1500);
            await route.ContinueAsync();
        }));
        await opened.FirstSong();
        var request = opened.Requests.First(x => x.Ended == "200");
        await Assert.That(Sets(request)).IsEquivalentTo([
            $"{section} section.energy - 1.25 every", $"{section} section.key - 2 every", $"{section} section.timeFeel half - every", $"{section} sectionLength {length} - every",
            $"{section} rhythm.bass speed 0.75 every", $"{section} feel.bass {feel} - every", $"{section} figure.bass {figure} - every", $"{section} section.plays pad 0 every",
            $"{section} section.instrument.bass fretlessBass - every"
        ]);
        await opened.Until(async () => (await opened.Status()).StartsWith($"An edited song: {good.Length + bad.Length} changes, "), "the edited link said");
        var notApplied = int.Parse(System.Text.RegularExpressions.Regex.Match(await opened.Status(), @"(\d+) not applied").Groups[1].Value);
        await Assert.That(notApplied).IsGreaterThanOrEqualTo(bad.Length);
        await Assert.That(opened.Errors).IsEmpty();
    }
}
