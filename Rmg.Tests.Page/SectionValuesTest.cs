using System.Globalization;
using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     A section's values, set in its Values at its head (map.js, sets.js): its energy's slider sending a set, its row, the
///     head's ● badge, Changes, Remove and Undo; a value of one appearance alone, its badge boxed, and Use in every chorus;
///     the song's first appearance's key row pointing to the song's; the link carrying a section value; and a value a rule
///     of the song played otherwise saying why. Each change asks for the song with its sets (the request's <c>sets</c>).
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class SectionValuesTest(Site site)
{
    /// <summary>
    ///     The map of the song on the page opened, a song whose view <paramref name="fits" />, generated again until one does,
    ///     its view as the server answered it.
    /// </summary>
    private static async Task<JsonElement> OpenMap(SongPage page, Func<JsonElement, bool> fits)
    {
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        for (var tries = 0; ; tries++)
        {
            var view = (await response.JsonAsync())!.Value.GetProperty("view").Clone();
            if (fits(view) || tries == 24)
            {
                await Assert.That(fits(view)).IsTrue();
                var blocks = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
                await page.Until(async () => await page.Page.Locator(".map-blocks .map-block").CountAsync() == blocks, "the map showing the song's sections");
                return view;
            }
            // the song panel's Generate, out of sight behind the editing view
            response = await page.Page.RunAndWaitForResponseAsync(() => page.Page.Locator("#generate").DispatchEventAsync("click"), IsView);
            await page.Until(() => page.IsGenerateEnabled(), "the next song arriving");
        }
    }

    private static bool IsView(IResponse x) => x.Url.EndsWith("api/songs/generate") && x.Request.Headers.GetValueOrDefault("accept") == "application/json";

    private static async Task<int> Shown(SongPage page) => int.Parse(await page.Page.Locator(".map").GetAttributeAsync("data-shown") ?? "0");

    /// <summary>Does something that makes the song again, and waits for it made and shown: the request it was made by, null where the page had its answer kept.</summary>
    private static async Task<SongRequest?> Remade(SongPage page, Func<Task> act)
    {
        var before = (Requests: page.Requests.Count, Shown: await Shown(page));
        await act();
        await page.Until(async () => await Shown(page) > before.Shown, "the song made again and shown");
        await page.Settled();
        return page.Since(before.Requests).LastOrDefault(x => x.Ended == "200");
    }

    /// <summary>Does something that asks for the song again, and waits for it made and shown: the request it was made by and the view the server answered.</summary>
    private static async Task<(SongRequest Request, JsonElement View)> Asked(SongPage page, Func<Task> act)
    {
        var before = (Requests: page.Requests.Count, Shown: await Shown(page));
        var response = await page.Page.RunAndWaitForResponseAsync(act, IsView);
        await page.Until(async () => await Shown(page) > before.Shown, "the song made again and shown");
        await page.Settled();
        var view = (await response.JsonAsync())!.Value.GetProperty("view").Clone();
        return (page.Since(before.Requests).Last(x => x.Ended == "200"), view);
    }

    /// <summary>The sets a request asked for, each "section choice option value appearance", "-" for none; none, empty.</summary>
    private static string[] Sets(SongRequest request) => request.Body.TryGetProperty("sets", out var sets) ? Sets(sets.EnumerateArray()) : [];

    /// <summary>Sets as <see cref="Sets(SongRequest)" /> writes them.</summary>
    private static string[] Sets(IEnumerable<JsonElement> sets) =>
            [..sets.Select(x => string.Join(' ', x.GetProperty("section").GetInt64(), x.GetProperty("choice").GetString(),
                x.GetProperty("option").ValueKind == JsonValueKind.Null ? "-" : x.GetProperty("option").GetString(),
                x.GetProperty("value").ValueKind == JsonValueKind.Null ? "-" : x.GetProperty("value").GetDouble().ToString("0.##", CultureInfo.InvariantCulture),
                x.TryGetProperty("appearance", out var at) ? $"{at.GetProperty("ordinal").GetInt32()}/{at.GetProperty("copy").GetInt32()}" : "-"))];

    private static JsonElement Appearance(JsonElement view, int column) => view.GetProperty("appearances")[column];

    private static long Section(JsonElement view, int column) => Appearance(view, column).GetProperty("section").GetInt64();

    /// <summary>The columns a section plays in.</summary>
    private static int[] Columns(JsonElement view, long section) =>
        [..view.GetProperty("appearances").EnumerateArray().Select((x, i) => (x, i)).Where(a => a.x.GetProperty("section").GetInt64() == section).Select(a => a.i)];

    /// <summary>The first column of a section of a role, -1 where none plays.</summary>
    private static int ColumnOf(JsonElement view, string role) =>
        view.GetProperty("appearances").EnumerateArray().Select((x, i) => (x, i)).FirstOrDefault(a => a.x.GetProperty("role").GetString() == role, (default, -1)).i;

    /// <summary>The first column of a section that plays more than once, -1 where none does.</summary>
    private static int RepeatedColumn(JsonElement view) =>
        Enumerable.Range(0, view.GetProperty("appearances").GetArrayLength()).FirstOrDefault(c => Columns(view, Section(view, c)).Length > 1, -1);

    /// <summary>A value the view gives an appearance, as the song drew it or as it plays it.</summary>
    private static JsonElement Value(JsonElement view, int column, string choice, string which) =>
        Appearance(view, column).GetProperty("values").GetProperty(choice).GetProperty(which);

    /// <summary>The energy → on its slider sets from a value: a quarter above the quarter nearest it, where the slider stands, held at 2.</summary>
    private static double Raised(double energy) => Math.Min(2, Math.Floor(energy / 0.25 + 0.5) * 0.25 + 0.25);

    /// <summary>An energy's slider.</summary>
    private static ILocator Slider(SongPage page) => Row(page, "section.energy").Locator("input[type='range']");

    /// <summary>The energy raised a step by → on its slider, which overrides it.</summary>
    private static Task Raise(SongPage page) => Slider(page).PressAsync("ArrowRight");

    private static string Text(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>An energy as the map says it, to two places, one kept where the second is 0: "+0.25", "+0.4", "−1.0".</summary>
    private static string EnergyText(double energy)
    {
        var rounded = Math.Sign(energy) * Math.Round(Math.Abs(energy) * 100, MidpointRounding.AwayFromZero) / 100;
        var text = Math.Abs(rounded).ToString("0.00", CultureInfo.InvariantCulture);
        return $"{(rounded >= 0 ? "+" : "−")}{(text.EndsWith('0') ? text[..^1] : text)}";
    }

    private static ILocator Head(SongPage page, int column) => page.Page.Locator(".map-head").Nth(column);

    private static ILocator Selected(SongPage page) => page.Page.Locator(".map-selected");

    private static ILocator Row(SongPage page, string choice) => Selected(page).Locator($".map-section-value[data-value='{choice}']");

    /// <summary>What the song chose, as the row's popover says it and its box and its control read out.</summary>
    private static async Task<string> Chose(ILocator row) => await row.Locator(".map-set-popover .map-set-chose").TextContentAsync() ?? "";

    /// <summary>An energy's row not overridden: its box unticked, its line saying nothing, its slider's output showing what the song chose, which its box reads out.</summary>
    private static async Task NotOverridden(ILocator row, double drawn)
    {
        await Assert.That(await row.Locator(".map-set-state").TextContentAsync()).IsEqualTo("");
        await Assert.That(await row.Locator(".map-set-box").IsCheckedAsync()).IsFalse();
        await Assert.That(await row.Locator(".map-set-amount").TextContentAsync()).IsEqualTo(EnergyText(drawn));
        await Assert.That(await Chose(row)).IsEqualTo($"The song chose {EnergyText(drawn)}");
    }

    /// <summary>A section's head selected, at This where asked, and its Values unfolded.</summary>
    private static async Task Unfold(SongPage page, int column, bool isThis = false)
    {
        await Head(page, column).ClickAsync();
        if (isThis) await Selected(page).Locator(".map-reach-option[data-reach='this']").ClickAsync();
        var values = Selected(page).Locator(".map-section-values");
        if (await values.GetAttributeAsync("open") is null) await values.Locator(":scope > summary").ClickAsync();
        await page.Until(async () => await values.GetAttributeAsync("open") is not null, "the Values unfolded");
    }

    private static Task<int> Badges(SongPage page, int column) => Head(page, column).Locator(".map-set-badge").CountAsync();

    private static Task<int> BoxedBadges(SongPage page, int column) => Head(page, column).Locator(".map-set-badge[data-boxed='true']").CountAsync();

    /// <summary>The steps of the energy lane, each appearance's height in its drawing, in their order.</summary>
    private static async Task<double[]> LaneSteps(SongPage page)
    {
        var path = await page.Page.Locator(".map-energy .map-energy-line").GetAttributeAsync("d") ?? "";
        return [..System.Text.RegularExpressions.Regex.Matches(path, @"M[\d.]+ (-?[\d.]+)H").Select(x => double.Parse(x.Groups[1].Value, CultureInfo.InvariantCulture))];
    }

    /// <summary>An energy's height on the lane, as map.js draws it: 50 at the song's, 5 at the lane's top.</summary>
    private static double LaneHeight(double energy) => 50 - 45 * Math.Clamp(energy, -2.5, 2.5) / 2.5;

    /// <summary>
    ///     The song's link as the page's address has it, which Share copies, the editing view's mark left out: read from the
    ///     address rather than the clipboard, which the browser shares among the tests running at once.
    /// </summary>
    private static async Task<string> AddressLink(SongPage page) =>
        await page.Page.EvaluateAsync<string>("() => location.href") is var href ? new Uri(href).GetLeftPart(UriPartial.Authority) + SongPage.PathOf(href) : "";

    /// <summary>The sets a link's edits hold, its <c>edits</c> parameter read as the page writes it, JSON in base64url; none for a link without edits.</summary>
    private static string[] LinkSets(string link)
    {
        var text = System.Web.HttpUtility.ParseQueryString(new Uri(link).Fragment.TrimStart('#'))["edits"]?.Replace('-', '+').Replace('_', '/');
        if (text is null) return [];
        var edits = JsonDocument.Parse(Convert.FromBase64String(text.PadRight(text.Length + (4 - text.Length % 4) % 4, '='))).RootElement;
        return edits.TryGetProperty("sets", out var sets) ? Sets(sets.EnumerateArray()) : [];
    }

    /// <summary>A link with other edits in place of its own, written as the page writes them.</summary>
    private static string WithEdits(string link, string json)
    {
        var uri = new Uri(link);
        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
        query["edits"] = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(json)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return $"{uri.AbsolutePath}?{query}";
    }

    /// <summary>
    ///     An override said in one word, Override, as How this works says it: its row nothing where none is, its badge named overridden, as its head's
    ///     name says it, its Values' summary counting it, its message and its row in Changes the target first, and Remove's
    ///     message "override removed".
    /// </summary>
    [Test]
    public async Task AnOverride_IsSaidOverridden_InItsRow_Badge_Summary_Changes_AndMessages()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => ColumnOf(x, "bridge") >= 0 && Columns(x, Section(x, ColumnOf(x, "bridge"))).Length == 1);
        var column = ColumnOf(view, "bridge");
        var drawn = Value(view, column, "section.energy", "drawn").GetProperty("value").GetDouble();
        await Unfold(page, column);
        await Assert.That(await Selected(page).Locator(".map-how").TextContentAsync()).Contains("Each value plays as the song made it unless you override it.");
        var state = Row(page, "section.energy").Locator(".map-set-state");
        await NotOverridden(Row(page, "section.energy"), drawn);
        await Assert.That(await Selected(page).Locator(".map-section-values > summary").TextContentAsync()).IsEqualTo("Values");

        await Asked(page, () => Raise(page));

        await page.Until(async () => (await state.TextContentAsync() ?? "").Contains(", overridden"), "the row overridden");
        await Assert.That(await Chose(Row(page, "section.energy"))).IsEqualTo($"The song chose {EnergyText(drawn)}");
        await Assert.That(await page.Status()).StartsWith("Energy in the bridge: ");
        await Assert.That(await page.Status()).Contains(", overridden.");
        await Assert.That(await Head(page, column).Locator(".map-set-badge").GetAttributeAsync("title")).IsEqualTo("overridden");
        await Assert.That(await Head(page, column).GetAttributeAsync("aria-label")).EndsWith(", overridden");
        await Assert.That(await Selected(page).Locator(".map-section-values > summary").TextContentAsync()).IsEqualTo("Values (1 overridden)");
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        var line = page.Page.Locator("#map-changes .map-set-row .map-take-target");
        await Assert.That(await line.TextContentAsync()).Matches(@"^Energy in the bridge: \S+, overridden$");
        await Assert.That(await line.GetAttributeAsync("title")).IsEqualTo("Select energy in the bridge");

        // its ✕: the override removed, said so
        await Remade(page, () => page.Page.Locator("#map-changes .map-set-row .map-remove").ClickAsync());
        await Assert.That(await page.Status()).StartsWith("Energy in the bridge: override removed.");
        await Assert.That(await Head(page, column).Locator(".map-set-badge").CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheBridgesEnergyRaised_SendsItsSet_MovesItsLaneStep_AndRemoveAndUndoTakeItOutAndBack()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => ColumnOf(x, "bridge") >= 0 && Columns(x, Section(x, ColumnOf(x, "bridge"))).Length == 1);
        var column = ColumnOf(view, "bridge");
        var section = Section(view, column);
        var drawn = Value(view, column, "section.energy", "drawn").GetProperty("value").GetDouble();
        var energy = Raised(drawn);
        await Unfold(page, column);
        var row = Row(page, "section.energy");
        await NotOverridden(row, drawn);
        await Assert.That(await Slider(page).GetAttributeAsync("title")).IsEqualTo("Less energy ↔ More energy");

        var (request, answered) = await Asked(page, () => Raise(page));
        var set = $"{section} section.energy - {Text(energy)} -";
        await Assert.That(Sets(request)).IsEquivalentTo([set]);
        await Assert.That(Value(answered, column, "section.energy", "used").GetProperty("value").GetDouble()).IsEqualTo(energy).Within(1e-9);
        // the lane's step, the appearance's energy as it plays, moved by as much as the section's
        var played = Appearance(answered, column).GetProperty("energy").GetDouble();
        await Assert.That(played - Appearance(view, column).GetProperty("energy").GetDouble()).IsEqualTo(energy - drawn).Within(1e-6);
        await page.Until(async () => (await LaneSteps(page)).ElementAtOrDefault(column) is var y && Math.Abs(y - LaneHeight(played)) < 0.06, "the lane's step moved");
        await page.Until(async () => (await Row(page, "section.energy").Locator(".map-set-state").TextContentAsync() ?? "").Contains(", overridden"), "the row overridden again");
        await Assert.That(await Chose(Row(page, "section.energy"))).StartsWith("The song chose ");
        await Assert.That(await page.Status()).StartsWith("Energy in the bridge: ");
        await Assert.That(await page.Status()).Contains(", overridden.");
        await Assert.That(await Badges(page, column)).IsEqualTo(1);
        await Assert.That(await page.Page.Locator(".map-head .map-set-badge").CountAsync()).IsEqualTo(1);
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Assert.That(await page.Page.Locator("#map-changes .map-set-row").TextContentAsync()).StartsWith("Energy in the bridge: ");
        await Assert.That(await page.Page.Locator("#map-changes .map-set-row").TextContentAsync()).Contains(", overridden");

        // and its drums in double time, so that Remove asks for a song never asked for, the double time alone
        await page.Page.Locator(".map-corner").ClickAsync();
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await page.Page.Locator("#map-changes .map-set-row .map-take-target").ClickAsync();
        await page.Until(async () => await Head(page, column).GetAttributeAsync("class") is { } classes && classes.Contains("is-selected"), "the bridge's head selected from Changes");
        await Assert.That(await Selected(page).Locator(".map-section-values").GetAttributeAsync("open")).IsNotNull();
        var feel = $"{section} section.timeFeel double - -";
        request = (await Asked(page, () => Row(page, "section.timeFeel").Locator("select").SelectOptionAsync("double"))).Request;
        await Assert.That(Sets(request)).IsEquivalentTo([set, feel]);

        request = (await Asked(page, () => Row(page, "section.energy").Locator(".map-set-box").ClickAsync())).Request;
        await Assert.That(Sets(request)).IsEquivalentTo([feel]);
        await Assert.That(await page.Status()).StartsWith("Energy in the bridge: override removed.");
        await NotOverridden(Row(page, "section.energy"), drawn);

        // Undo puts it back: the song asked for with both before, its answer kept and asked for again by no request, the
        // page's edits, which its link writes, both sets
        var before = page.Requests.Count;
        await Remade(page, () => page.Page.Locator(".map-header .map-undo").ClickAsync());
        await Assert.That(page.Since(before)).IsEmpty();
        await page.Until(async () => LinkSets(await AddressLink(page)).Length == 2, "the address holding both sets");
        await Assert.That(LinkSets(await AddressLink(page))).IsEquivalentTo([set, feel]);
        await page.Until(async () => (await Row(page, "section.energy").Locator(".map-set-state").TextContentAsync() ?? "").Contains(", overridden"), "the row set again");
        await Assert.That(await Badges(page, column)).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AValueAtThis_IsBoxedOnItsHeadAlone_AndUseInEveryMovesItToEvery()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => RepeatedColumn(x) >= 0);
        var section = Section(view, RepeatedColumn(view));
        var columns = Columns(view, section);
        var column = columns[1];
        var energy = Raised(Value(view, column, "section.energy", "drawn").GetProperty("value").GetDouble());
        var at = Appearance(view, column);
        await Unfold(page, column, isThis: true);

        var request = await Remade(page, () => Raise(page));
        await Assert.That(Sets(request!)).IsEquivalentTo([$"{section} section.energy - {Text(energy)} {at.GetProperty("ordinal").GetInt32()}/{at.GetProperty("copy").GetInt32()}"]);
        await page.Until(async () => await BoxedBadges(page, column) == 1, "the boxed badge");
        foreach (var c in columns.Where(x => x != column)) await Assert.That(await Badges(page, c)).IsEqualTo(0);
        await Assert.That(await Head(page, column).GetAttributeAsync("aria-label")).EndsWith(" only");
        await Assert.That(await Row(page, "section.energy").Locator(".map-set-state").TextContentAsync()).Contains(" only");

        request = await Remade(page, () => Row(page, "section.energy").Locator(".map-use-every").ClickAsync());
        await Assert.That(Sets(request!)).IsEquivalentTo([$"{section} section.energy - {Text(energy)} -"]);
        await page.Until(async () => await Badges(page, columns[0]) == 1, "the badge on every appearance");
        foreach (var c in columns)
        {
            await Assert.That(await Badges(page, c)).IsEqualTo(1);
            await Assert.That(await BoxedBadges(page, c)).IsEqualTo(0);
        }
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheFirstAppearancesKeyRow_PointsToTheSongsKey_ItsControlsOffWhereASetReachesNoOther()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, _ => true);
        var repeats = Columns(view, Section(view, 0)).Length > 1;
        // at This where it plays more than once, which a set reaches alone
        await Unfold(page, 0, isThis: repeats);
        var note = Row(page, "section.key").Locator(".map-song-value");
        await Assert.That(await note.TextContentAsync()).IsEqualTo("Plays in the song's key: set it at the song");
        await Assert.That(await Row(page, "section.tempo").Locator(".map-song-value").TextContentAsync()).IsEqualTo("Plays in the song's tempo: set it at the song");
        await Assert.That(await Row(page, "section.key").Locator("input[type='range']").IsDisabledAsync()).IsTrue();
        await Assert.That(await Row(page, "section.tempo").Locator("select").IsDisabledAsync()).IsTrue();

        await note.Locator(".map-song-value-link").ClickAsync();
        await page.Until(async () => await page.Page.Locator(".map-corner").GetAttributeAsync("aria-selected") == "true", "the song selected");
        await page.Until(() => page.Page.EvaluateAsync<bool>("() => document.activeElement?.dataset.focusKey === 'value:key'"), "the song's key focused");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheLink_CarriesSectionValues_AndOpensWithThem()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, _ => true);
        var column = view.GetProperty("appearances").GetArrayLength() - 1;
        var section = Section(view, column);
        var energy = Raised(Value(view, column, "section.energy", "drawn").GetProperty("value").GetDouble());
        await Unfold(page, column);
        await Remade(page, () => Row(page, "section.timeFeel").Locator("select").SelectOptionAsync("double"));
        var request = await Remade(page, () => Raise(page));
        var set = Sets(request!);
        await Assert.That(set).IsEquivalentTo([$"{section} section.energy - {Text(energy)} -", $"{section} section.timeFeel double - -"]);
        var seed = await page.Seed();
        await page.Until(async () => (await AddressLink(page)).Contains("edits="), "the address holding the sets");
        var copied = await AddressLink(page);

        await using var opened = await SongPage.Open(site, SongPage.PathOf(copied));
        await opened.FirstSong();
        await opened.Until(async () => (await opened.Status()).StartsWith("An edited song: 2 changes."), "the edited link said");
        await Assert.That(Sets(opened.Requests.First(x => x.Ended == "200"))).IsEquivalentTo(set);
        await Assert.That(await opened.Seed()).IsEqualTo(seed);

        await opened.Page.Locator("#status-actions").GetByRole(AriaRole.Button, new() { Name = "Map & edit", Exact = true }).ClickAsync();
        await opened.Until(async () => await opened.Page.Locator("#map-changes .map-set-row").CountAsync() == 2, "the sets listed");
        var rows = await opened.Page.Locator("#map-changes .map-set-row").AllTextContentsAsync();
        await Assert.That(rows.Any(x => x.StartsWith("Energy in ") && x.Contains(", overridden"))).IsTrue();
        await Assert.That(rows.Any(x => x.StartsWith("Drums in half or double time in ") && x.Contains(": double time, overridden"))).IsTrue();
        await opened.Until(async () => await Badges(opened, column) == 1, "the badge on the opened song");
        await Assert.That(page.Errors).IsEmpty();
        await Assert.That(opened.Errors).IsEmpty();
    }

    [Test]
    public async Task ALinksAmountOutOfItsRange_IsFromTheLinkNotUsed()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, _ => true);
        var section = Section(view, 0);
        var role = Appearance(view, 0).GetProperty("role").GetString();
        var copied = await AddressLink(page);
        var link = WithEdits(copied, $$"""{"sets":[{"section":{{section}},"choice":"section.energy","option":null,"value":5,"role":"{{role}}"}]}""");

        await using var opened = await SongPage.Open(site, link);
        await opened.FirstSong();
        await opened.Until(async () => (await opened.Status()).StartsWith("An edited song: 1 change, 1 not applied."), "the edited link said");
        await Assert.That(Sets(opened.Requests.First(x => x.Ended == "200"))).IsEmpty();

        await opened.Page.Locator("#status-actions").GetByRole(AriaRole.Button, new() { Name = "Map & edit", Exact = true }).ClickAsync();
        var skipped = opened.Page.Locator("#map-changes .map-not-applied");
        await opened.Until(async () => await skipped.CountAsync() == 1, "what was not applied listed");
        await Assert.That(await skipped.InnerTextAsync()).Contains("From the link, not used");
        await Assert.That(await skipped.InnerTextAsync()).Contains("energy in ");
        await Assert.That(opened.Errors).IsEmpty();
    }

    [Test]
    public async Task ATempoSetTheFirstAppearancePlaysAsTheSongs_SaysWhereAndWhy()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Columns(x, Section(x, 0)).Length > 1);
        var columns = Columns(view, Section(view, 0));
        await Unfold(page, 0);
        var (_, answered) = await Asked(page, () => Row(page, "section.tempo").Locator("select").SelectOptionAsync("3:2"));
        var rule = answered.GetProperty("edits").GetProperty("overridden").EnumerateArray()
            .Single(x => x.GetProperty("what").GetString() == "set" && x.GetProperty("choice").GetString() == "section.tempo").GetProperty("rule").GetString()!;

        // at Every, the appearance that plays it otherwise by its name
        var label = (await Head(page, 0).GetAttributeAsync("data-label"))!;
        var state = Row(page, "section.tempo").Locator(".map-set-state");
        await page.Until(async () => (await state.TextContentAsync() ?? "").Contains($" · played otherwise in {char.ToLower(label[0])}{label[1..]}: "), "where it plays otherwise said");
        await Assert.That(await state.TextContentAsync()).Contains($"the song's tempo ({rule})");
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Assert.That(await page.Page.Locator("#map-changes .map-set-row").TextContentAsync()).Contains($"played otherwise: {rule}");

        // at This of another appearance, which plays it as set, nothing of the first's
        await page.Page.Locator("#map-selected-tab").ClickAsync();
        await Unfold(page, columns[1], isThis: true);
        await Assert.That(await Row(page, "section.tempo").Locator(".map-set-state").TextContentAsync()).DoesNotContain(rule);
        await Assert.That(await Row(page, "section.tempo").Locator(".map-set-state").TextContentAsync()).StartsWith($"Every {SongPage.RoleWord(Appearance(view, columns[1]))}: ");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AnAppearanceItsPlaceSteps_SaysSoUnderItsEnergy()
    {
        await using var page = await SongPage.Open(site);
        static int Stepped(JsonElement x) => Enumerable.Range(0, x.GetProperty("appearances").GetArrayLength())
            .FirstOrDefault(c => Math.Abs(Appearance(x, c).GetProperty("energy").GetDouble() - Value(x, c, "section.energy", "used").GetProperty("value").GetDouble()) >= 0.1, -1);
        var view = await OpenMap(page, x => Stepped(x) >= 0);
        var column = Stepped(view);
        await Unfold(page, column, isThis: Columns(view, Section(view, column)).Length > 1);
        // a note that explains the value, in its popover
        var notes = await Row(page, "section.energy").Locator(".map-set-popover .map-note").AllTextContentsAsync();
        await Assert.That(notes.Any(x => x.Contains(" plays ") && x.Contains(": its place in the song adds "))).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }
}
