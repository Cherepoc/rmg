using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     A value's row in the inspector (daw §3, A row; map.js setRow): one line of four columns, its box, Override ‹label›,
///     which ticking overrides with the value shown and unticking removes, its control enabled while unticked, a change to it
///     ticking the box; at This under every appearance's override the box unticked, "Every chorus: …", ticking making the
///     appearance's own; at Every "the 2nd chorus plays its own", Use in every chorus on an appearance's own second line;
///     "varies" before ticking; a tempo none of the options leaving the box off; Delete and Backspace unticking; the box's and
///     the control's descriptions; focus kept on the box across a remake; a long label cut with its title; and every row one
///     line in the narrowest inspector. Each change asks for the song with its sets (the request's <c>sets</c>).
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class OverrideBoxTest(Site site)
{
    private const string Feel = "section.timeFeel";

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

    private static bool IsView(IResponse x) => IsView(x.Request);

    private static bool IsView(IRequest x) => x.Url.EndsWith("api/songs/generate") && x.Headers.GetValueOrDefault("accept") == "application/json";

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

    /// <summary>Does something that asks for the song again, and waits for it made and shown: the request it was made by.</summary>
    private static async Task<SongRequest> Asked(SongPage page, Func<Task> act)
    {
        var before = (Requests: page.Requests.Count, Shown: await Shown(page));
        await act();
        await page.Until(() => page.Since(before.Requests).Any(x => x.Ended == "200"), "the song asked for again");
        await page.Until(async () => await Shown(page) > before.Shown, "the song made again and shown");
        await page.Settled();
        return page.Since(before.Requests).Last(x => x.Ended == "200");
    }

    /// <summary>The sets a request asked for, each "section choice option value appearance", "-" for none; none, empty.</summary>
    private static string[] Sets(SongRequest? request) =>
        request is not null && request.Body.TryGetProperty("sets", out var sets)
            ? [..sets.EnumerateArray().Select(x => string.Join(' ', x.GetProperty("section").GetInt64(), x.GetProperty("choice").GetString(),
                x.GetProperty("option").ValueKind == JsonValueKind.Null ? "-" : x.GetProperty("option").GetString(),
                x.GetProperty("value").ValueKind == JsonValueKind.Null ? "-" : x.GetProperty("value").GetDouble().ToString("0.##", CultureInfo.InvariantCulture),
                x.TryGetProperty("appearance", out var at) ? $"{at.GetProperty("ordinal").GetInt32()}/{at.GetProperty("copy").GetInt32()}" : "-"))]
            : [];

    private static JsonElement Appearance(JsonElement view, int column) => view.GetProperty("appearances")[column];

    private static long Section(JsonElement view, int column) => Appearance(view, column).GetProperty("section").GetInt64();

    private static string AtOf(JsonElement view, int column) => $"{Appearance(view, column).GetProperty("ordinal").GetInt32()}/{Appearance(view, column).GetProperty("copy").GetInt32()}";

    /// <summary>The columns a section plays in.</summary>
    private static int[] Columns(JsonElement view, long section) =>
        [..view.GetProperty("appearances").EnumerateArray().Select((x, i) => (x, i)).Where(a => a.x.GetProperty("section").GetInt64() == section).Select(a => a.i)];

    /// <summary>The first column of a section that plays more than once whose time feel the song drew, -1 where none does.</summary>
    private static int Repeated(JsonElement view) =>
        Enumerable.Range(0, view.GetProperty("appearances").GetArrayLength())
            .FirstOrDefault(c => Columns(view, Section(view, c)) is [var first, _, ..] && first == c && Drawn(view, c, Feel) is not null, -1);

    /// <summary>The option of a value the song drew at an appearance; null where it drew none, or the view gives none.</summary>
    private static string? Drawn(JsonElement view, int column, string choice) =>
        Appearance(view, column).GetProperty("values").TryGetProperty(choice, out var value) ? value.GetProperty("drawn").GetProperty("option").GetString() : null;

    private static ILocator Head(SongPage page, int column) => page.Page.Locator(".map-head").Nth(column);

    private static ILocator Cell(SongPage page, string part, int column) => page.Page.Locator($".map-cell[data-part='{part}']").Nth(column);

    private static ILocator Selected(SongPage page) => page.Page.Locator(".map-selected");

    private static ILocator Row(SongPage page, string choice) => Selected(page).Locator($".map-section-value[data-value='{choice}']");

    private static ILocator Box(ILocator row) => row.Locator(".map-set-box");

    /// <summary>A row's second line's state, which never says what the song chose: its popover does.</summary>
    private static async Task<string> State(ILocator row)
    {
        var state = await row.Locator(".map-set-state").TextContentAsync() ?? "";
        await Assert.That(state).DoesNotContain("the song chose");
        return state;
    }

    /// <summary>What the song chose, as the row's popover says it and its box and its control read out.</summary>
    private static async Task<string> Chose(ILocator row) => await row.Locator(".map-set-popover .map-set-chose").TextContentAsync() ?? "";

    /// <summary>The second line's notes.</summary>
    private static Task<IReadOnlyList<string>> Notes(ILocator row) => row.Locator(".map-set-second .map-note").AllTextContentsAsync();

    /// <summary>An element's description, the text of the elements its aria-describedby names, in their order, each trimmed, the empty left out, joined by " | ".</summary>
    private static Task<string> Described(ILocator element) => element.EvaluateAsync<string>(
        "x => (x.getAttribute('aria-describedby') ?? '').split(' ').filter(Boolean).map(id => document.getElementById(id).textContent.trim()).filter(Boolean).join(' | ')");

    /// <summary>A section's head selected, at This or at Every where asked, and its Values unfolded.</summary>
    private static async Task Unfold(SongPage page, int column, string? reach = null)
    {
        await Head(page, column).ClickAsync();
        if (reach is not null) await Selected(page).Locator($".map-reach-option[data-reach='{reach}']").ClickAsync();
        var values = Selected(page).Locator(".map-section-values");
        if (await values.GetAttributeAsync("open") is null) await values.Locator(":scope > summary").ClickAsync();
        await page.Until(async () => await values.GetAttributeAsync("open") is not null, "the Values unfolded");
    }

    /// <summary>An option's text as its select shows it, and as a row says it mid-sentence.</summary>
    private static async Task<(string Shown, string Said)> TextOf(ILocator row, string option)
    {
        var shown = (await row.Locator($"select option[value='{option}']").TextContentAsync())!;
        return (shown, $"{char.ToLowerInvariant(shown[0])}{shown[1..]}");
    }

    [Test]
    public async Task TickingTheBox_OverridesWithTheValueShown_UntickingRemovesIt_AndAChangeOnAnUntickedRowTicksIt()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Repeated(x) >= 0);
        var column = Repeated(view);
        var section = Section(view, column);
        var drawn = Drawn(view, column, Feel)!;
        await Unfold(page, column, "every");
        var row = Row(page, Feel);
        // not overridden: the box unticked, named by its label, its line saying nothing, its list enabled and showing what the song drew
        await Assert.That(await Box(row).IsCheckedAsync()).IsFalse();
        var name = (await row.Locator(".map-set-label").TextContentAsync())!;
        await Assert.That(await Box(row).GetAttributeAsync("aria-label")).IsEqualTo($"Override {char.ToLowerInvariant(name[0])}{name[1..]}");
        await Assert.That(await State(row)).IsEqualTo("");
        await Assert.That(await row.Locator(".map-set-second").IsHiddenAsync()).IsTrue();
        await Assert.That(await row.Locator("select").IsEnabledAsync()).IsTrue();
        await Assert.That(await row.Locator("select").InputValueAsync()).IsEqualTo(drawn);
        var (shown, said) = await TextOf(row, drawn);

        // ticked: overridden with the value shown
        var request = await Asked(page, () => Box(row).ClickAsync());
        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} {Feel} {drawn} - -"]);
        await Assert.That(await Box(row).IsCheckedAsync()).IsTrue();
        await Assert.That(await State(row)).StartsWith($"{shown}, overridden");
        await Assert.That(await Chose(row)).IsEqualTo($"The song chose {said}");
        await Assert.That(await page.Status()).Contains($": {said}, overridden.");

        // unticked: the override removed, the song as it was
        var removed = await Remade(page, () => Box(row).ClickAsync());
        await Assert.That(Sets(removed)).IsEmpty();
        await Assert.That(await Box(row).IsCheckedAsync()).IsFalse();
        await Assert.That(await State(row)).IsEqualTo("");
        await Assert.That(await page.Status()).Contains(": override removed.");

        // a change on the unticked row: the box ticked, overridden with the value chosen
        var other = drawn == "double" ? "half" : "double";
        request = await Asked(page, () => row.Locator("select").SelectOptionAsync(other));
        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} {Feel} {other} - -"]);
        await Assert.That(await Box(row).IsCheckedAsync()).IsTrue();
        await Assert.That(await State(row)).StartsWith($"{(await TextOf(row, other)).Shown}, overridden");
        await Assert.That(await Chose(row)).IsEqualTo($"The song chose {said}");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AtThisUnderEveryAppearancesOverride_TheBoxIsUnticked_TickingMakesItThisAppearancesOwn_TheSecondPlaysItsOwn_AndUseInEveryMovesIt()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Repeated(x) >= 0);
        var column = Repeated(view);
        var section = Section(view, column);
        var columns = Columns(view, section);
        var second = columns[1];
        var word = SongPage.RoleWord(Appearance(view, column));
        var other = Drawn(view, column, Feel) == "double" ? "half" : "double";
        await Unfold(page, column, "every");
        var every = $"{section} {Feel} {other} - -";
        await Assert.That(Sets(await Asked(page, () => Row(page, Feel).Locator("select").SelectOptionAsync(other)))).IsEquivalentTo([every]);
        var (shown, said) = await TextOf(Row(page, Feel), other);

        // at This, every appearance's override: the box unticked, the second line saying every chorus's value
        await Unfold(page, second, "this");
        var row = Row(page, Feel);
        await Assert.That(await Box(row).IsCheckedAsync()).IsFalse();
        await Assert.That(await State(row)).IsEqualTo($"Every {word}: {said}");
        await Assert.That(await row.Locator("select").InputValueAsync()).IsEqualTo(other);

        // ticked: this appearance's own, at the value shown
        var request = await Asked(page, () => Box(row).ClickAsync());
        await Assert.That(Sets(request)).IsEquivalentTo([every, $"{section} {Feel} {other} - {AtOf(view, second)}"]);
        await Assert.That(await Box(row).IsCheckedAsync()).IsTrue();
        await Assert.That(await State(row)).StartsWith($"{shown}, overridden");
        await Assert.That(await State(row)).Contains($", this {word} only · every {word}: {said}, set aside here");
        await Assert.That(await Chose(row)).StartsWith("The song chose ");
        await Assert.That(await Head(page, second).Locator(".map-set-badge[data-boxed='true']").CountAsync()).IsEqualTo(1);

        // at Every, the second plays its own, said on the second line
        var label = (await Head(page, second).GetAttributeAsync("data-label"))!;
        await Selected(page).Locator(".map-reach-option[data-reach='every']").ClickAsync();
        await Assert.That(await Box(row).IsCheckedAsync()).IsTrue();
        await Assert.That(await State(row)).EndsWith($" · {char.ToLowerInvariant(label[0])}{label[1..]} is set separately: {said}");
        await Assert.That(await row.Locator(".map-use-every").CountAsync()).IsEqualTo(0);

        // at This, Use in every chorus on its own override's second line, moving it to every appearance
        await Selected(page).Locator(".map-reach-option[data-reach='this']").ClickAsync();
        var use = row.Locator(".map-set-second .map-use-every");
        await Assert.That(await use.TextContentAsync()).IsEqualTo($"Use in every {word}");
        // the same sets as every appearance's alone, which the page may answer from the song it kept
        var moved = await Remade(page, () => use.ClickAsync());
        if (moved is not null) await Assert.That(Sets(moved)).IsEquivalentTo([every]);
        foreach (var c in columns) await Assert.That(await Head(page, c).Locator(".map-set-badge[data-boxed='true']").CountAsync()).IsEqualTo(0);
        await Assert.That(await Box(row).IsCheckedAsync()).IsFalse();
        await Assert.That(await State(row)).IsEqualTo($"Every {word}: {said}");
        await Assert.That(page.Errors).IsEmpty();
    }

    private const string Plays = "section.plays";

    /// <summary>Whether the song drew a part to play in an appearance, its value of who plays; null where the view gives none.</summary>
    private static double? PlaysDrawn(JsonElement view, int column, string part, string which = "drawn") =>
        Appearance(view, column).GetProperty("values").TryGetProperty($"{Plays}.{part}", out var value) ? value.GetProperty(which).GetProperty("value").GetDouble() : null;

    /// <summary>
    ///     A section played twice or more, nothing set, that the song drew a part to play in its first appearance and to rest in
    ///     another: the part and the section's columns; none where none is.
    /// </summary>
    private static (string Part, int[] Columns)? Varied(JsonElement view) =>
        (from c in Enumerable.Range(0, view.GetProperty("appearances").GetArrayLength())
            let columns = Columns(view, Section(view, c))
            where columns.Length > 1 && columns[0] == c
            from part in new[] { "pad", "counterMelody", "riff", "rhythm", "melody", "chords", "bass" }
            where PlaysDrawn(view, c, part) == 1 && columns.All(x => PlaysDrawn(view, x, part) is not null) && columns.Any(x => PlaysDrawn(view, x, part) == 0)
            select ((string, int[])?)(part, columns)).FirstOrDefault();

    [Test]
    public async Task AtEvery_WhereTheAppearancesDrewDifferentValues_TheSecondLineSaysSoBeforeTicking_AndTickingPinsThemAll()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Varied(x) is not null);
        var (part, columns) = Varied(view)!.Value;
        var section = Section(view, columns[0]);
        await Cell(page, part, columns[0]).ClickAsync();
        await Selected(page).Locator(".map-reach-option[data-reach='every']").ClickAsync();
        var values = Selected(page).Locator(".map-cell-values");
        if (await values.GetAttributeAsync("open") is null) await values.Locator(":scope > summary").ClickAsync();
        var row = Selected(page).Locator(".map-plays");

        // at Every, before ticking: the box unticked, the list showing the first appearance's, the second line saying the others rest
        await Assert.That(await Box(row).IsCheckedAsync()).IsFalse();
        await Assert.That(await row.Locator("select").InputValueAsync()).IsEqualTo("1");
        var rests = columns.Select((c, i) => (c, i)).Where(x => PlaysDrawn(view, x.c, part) == 0).Select(x => x.i + 1).ToArray();
        await Assert.That((await Notes(row)).Count(x => x.StartsWith("Rests the ") && x.EndsWith(": the song leaves it out some times"))).IsEqualTo(1)
            .Because(string.Join(" | ", await Notes(row)));
        if (rests is [var place])
            await Assert.That(await Notes(row)).Contains($"Rests the {place}{(place % 10, place % 100) switch { (1, not 11) => "st", (2, not 12) => "nd", (3, not 13) => "rd", _ => "th" }} time: the song leaves it out some times");

        // ticked, which pins every appearance at the value shown: each plays it, and they no longer vary
        SongRequest? request = null;
        var response = await page.Page.RunAndWaitForResponseAsync(async () => request = await Asked(page, () => Box(row).ClickAsync()), IsView);
        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} {Plays} {part} 1 -"]);
        await Assert.That(await Box(row).IsCheckedAsync()).IsTrue();
        var answered = (await response.JsonAsync())!.Value.GetProperty("view");
        var state = await State(row);
        // each plays it, but where a rule of the song keeps it out, said by its name
        foreach (var c in columns.Where(c => PlaysDrawn(answered, c, part, "used") != 1))
        {
            var label = (await Head(page, c).GetAttributeAsync("data-label"))!;
            await Assert.That(state).Contains($" · played otherwise in {char.ToLowerInvariant(label[0])}{label[1..]}: rests (");
        }
        await Assert.That((await Notes(row)).Any(x => x.StartsWith("Rests the "))).IsFalse();
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The first column of a section other than the song's first's, which its tempo row reads at Every: -1 where none is.</summary>
    private static int Later(JsonElement view) =>
        Enumerable.Range(0, view.GetProperty("appearances").GetArrayLength()).FirstOrDefault(c => Section(view, c) != Section(view, 0) && Columns(view, Section(view, c))[0] == c, -1);

    [Test]
    public async Task ATempoTheSongDrewNoneOfTheOptionsName_LeavesTheBoxOff_SaysSo_AndAPickOverrides()
    {
        await using var page = await SongPage.Open(site);
        // the server's answer made to say each section drew its tempo at a ratio none of the options names
        await page.Page.RouteAsync("**/api/songs/generate", async route =>
        {
            // none once the page is closed, which ends the test
            if (page.Page.IsClosed) return;
            var response = await route.FetchAsync();
            if (response.Status != 200 || route.Request.Headers.GetValueOrDefault("accept") != "application/json")
            {
                await route.FulfillAsync(new RouteFulfillOptions { Response = response });
                return;
            }
            var answer = JsonNode.Parse(await response.TextAsync())!.AsObject();
            foreach (var appearance in answer["view"]!["appearances"]!.AsArray())
                if (appearance!["values"]?["section.tempo"] is JsonObject tempo)
                    tempo["drawn"] = new JsonObject { ["option"] = null, ["value"] = 1.37 };
            await route.FulfillAsync(new RouteFulfillOptions { Status = 200, ContentType = "application/json", Body = answer.ToJsonString() });
        });
        var view = await OpenMap(page, x => Later(x) >= 0);
        var column = Later(view);
        await Unfold(page, column, Columns(view, Section(view, column)).Length > 1 ? "every" : null);
        var row = Row(page, "section.tempo");
        await Assert.That(await Box(row).IsDisabledAsync()).IsTrue();
        await Assert.That(await Box(row).IsCheckedAsync()).IsFalse();
        var notes = await Notes(row);
        await Assert.That(notes.Count(x => x.StartsWith("The song's ") && x.Contains("×1.37") && x.EndsWith(", none of the options; pick one to override"))).IsEqualTo(1)
            .Because(string.Join(" | ", notes));
        // the list still a change
        await Assert.That(await row.Locator("select").IsEnabledAsync()).IsTrue();

        // the request the route answers, which the page's own record of them does not see
        var request = await page.Page.RunAndWaitForRequestAsync(() => row.Locator("select").SelectOptionAsync("3:2"), x => IsView(x));
        var sets = JsonDocument.Parse(request.PostData!).RootElement.GetProperty("sets").EnumerateArray()
            .Select(x => $"{x.GetProperty("section").GetInt64()} {x.GetProperty("choice").GetString()} {x.GetProperty("option").GetString()}").ToArray();
        await Assert.That(sets).IsEquivalentTo([$"{Section(view, column)} section.tempo 3:2"]);
        await page.Until(() => Box(row).IsCheckedAsync(), "the box ticked");
        await Assert.That(await Box(row).IsCheckedAsync()).IsTrue();
        await Assert.That(await Box(row).IsEnabledAsync()).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task DeleteOnARow_UnticksIt_AndOnARowNotOverriddenSaysSo()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Repeated(x) >= 0);
        var column = Repeated(view);
        await Unfold(page, column, "every");
        var row = Row(page, Feel);
        var other = Drawn(view, column, Feel) == "double" ? "half" : "double";
        await Asked(page, () => row.Locator("select").SelectOptionAsync(other));
        await Assert.That(await Box(row).IsCheckedAsync()).IsTrue();

        // Delete on its box: unticked
        await Box(row).FocusAsync();
        var removed = await Remade(page, () => page.Page.Keyboard.PressAsync("Delete"));
        await Assert.That(Sets(removed)).IsEmpty();
        await Assert.That(await Box(row).IsCheckedAsync()).IsFalse();
        await Assert.That(await page.Status()).Contains(": override removed.");

        // again, on a row not overridden: said, nothing asked
        var count = page.Requests.Count;
        await Box(row).FocusAsync();
        await page.Page.Keyboard.PressAsync("Delete");
        await page.Until(async () => await page.Status() == "Not overridden", "the row said not overridden");
        await Assert.That(page.Since(count)).IsEmpty();

        // Backspace on its control, overridden again: unticked
        await Remade(page, () => row.Locator("select").SelectOptionAsync(other));
        await Assert.That(await Box(row).IsCheckedAsync()).IsTrue();
        await row.Locator("select").FocusAsync();
        removed = await Remade(page, () => page.Page.Keyboard.PressAsync("Backspace"));
        await Assert.That(Sets(removed)).IsEmpty();
        await Assert.That(await Box(row).IsCheckedAsync()).IsFalse();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheBoxAndTheControl_AreDescribedByTheState_AndFocusStaysOnTheBoxAfterATick()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Repeated(x) >= 0);
        var column = Repeated(view);
        var drawn = Drawn(view, column, Feel)!;
        await Unfold(page, column, "every");
        var row = Row(page, Feel);
        var (_, said) = await TextOf(row, drawn);
        var help = (await row.Locator(".map-set-popover .map-set-help").TextContentAsync())!.Trim();
        // not overridden: what the song chose, then the help, from the box and the control alike
        await Assert.That(await Described(Box(row))).IsEqualTo($"The song chose {said} | {help}");
        await Assert.That(await Described(row.Locator("select"))).IsEqualTo(await Described(Box(row)));

        // ticked by Space on the box, which keeps the focus across the remake
        await Box(row).FocusAsync();
        await Asked(page, () => page.Page.Keyboard.PressAsync("Space"));
        await page.Until(async () => await page.Page.EvaluateAsync<string?>("() => document.activeElement?.dataset.focusKey ?? null") == $"box:{Feel}", "the box focused again");
        await Assert.That(await Box(row).IsCheckedAsync()).IsTrue();

        // overridden: its state, then what the song chose and the help, from its popover
        var state = await State(row);
        await Assert.That(state).StartsWith($"{(await TextOf(row, drawn)).Shown}, overridden");
        await Assert.That(await Described(Box(row))).IsEqualTo($"{state} | The song chose {said} | {help}");
        await Assert.That(await Described(row.Locator("select"))).IsEqualTo(await Described(Box(row)));
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task EveryRow_IsOneLineInTheNarrowestInspector_ALongLabelCutWithItsWholeInItsTitle()
    {
        // the inspector at its narrowest, which its handle goes no narrower than
        await using var page = await SongPage.Open(site, script: "localStorage.setItem('rmg.map.inspector', '320')");
        var view = await OpenMap(page, x => Repeated(x) >= 0);
        var column = Repeated(view);
        await Unfold(page, column, "every");
        var effects = Selected(page).Locator(".map-effects");
        if (await effects.CountAsync() > 0 && await effects.GetAttributeAsync("open") is null) await effects.Locator(":scope > summary").ClickAsync();
        await Assert.That((int)(await page.Page.Locator(".map-inspector").BoundingBoxAsync())!.Width).IsEqualTo(320);

        // every row's box, label, control and (?) on one line of the shared columns, each control one width and 28 px tall,
        // the (?) after it within the inspector; the help no longer under the row
        var right = await page.Page.Locator(".map-inspector").EvaluateAsync<double>("x => x.getBoundingClientRect().right");
        var rows = await Selected(page).Locator(".map-set-head").EvaluateAllAsync<double[][]>(
            "xs => xs.filter(x => x.offsetParent !== null).map(x => [...x.children].slice(0, 4).map(c => c.getBoundingClientRect()).flatMap(b => [b.top, b.bottom, b.left, b.width, b.height]))");
        await Assert.That(rows.Length).IsGreaterThan(3);
        await Assert.That(await Selected(page).Locator(".map-set > .map-set-help").CountAsync()).IsEqualTo(0);
        await Assert.That(await Selected(page).Locator(".map-set-popover").EvaluateAllAsync<bool>("xs => xs.every(x => x.offsetParent === null)")).IsTrue();
        foreach (var row in rows)
        {
            var (box, label, control, about) = (row[..5], row[5..10], row[10..15], row[15..20]);
            // centred on one line
            await Assert.That(Math.Abs((box[0] + box[1]) / 2 - (control[0] + control[1]) / 2)).IsLessThan(2);
            await Assert.That(Math.Abs((label[0] + label[1]) / 2 - (control[0] + control[1]) / 2)).IsLessThan(2);
            await Assert.That(Math.Abs((about[0] + about[1]) / 2 - (control[0] + control[1]) / 2)).IsLessThan(2);
            await Assert.That(about[2]).IsGreaterThanOrEqualTo(control[2] + control[3]);
            await Assert.That(about[2] + about[3]).IsLessThanOrEqualTo(right);
            await Assert.That(control[4]).IsEqualTo(28).Within(0.5);
            await Assert.That(control[2]).IsEqualTo(rows[0][12]).Within(0.5);
            await Assert.That(control[3]).IsEqualTo(rows[0][13]).Within(0.5);
            await Assert.That(label[2] + label[3]).IsLessThanOrEqualTo(control[2]);
        }

        // a label longer than its column cut, whole in its title and in its box's name
        var labels = await Selected(page).Locator(".map-set-label").EvaluateAllAsync<string[][]>(
            "xs => xs.filter(x => x.offsetParent !== null && x.scrollWidth > x.clientWidth).map(x => [x.textContent, x.title, getComputedStyle(x).textOverflow, x.closest('.map-set').querySelector('.map-set-box').getAttribute('aria-label')])");
        await Assert.That(labels.Length).IsGreaterThan(0);
        foreach (var label in labels)
        {
            await Assert.That(label[1]).IsEqualTo(label[0]);
            await Assert.That(label[2]).IsEqualTo("ellipsis");
            await Assert.That(label[3]).IsEqualTo($"Override {char.ToLowerInvariant(label[0][0])}{label[0][1..]}");
        }

        // a list's choice longer than its column cut, whole in its title: the longest choice any row's list offers chosen
        var longest = await Selected(page).Locator(".map-set-head select").EvaluateAllAsync<string[]>(
            "xs => xs.filter(x => x.offsetParent !== null && !x.disabled).flatMap(x => [...x.options].filter(o => !o.disabled && o.value !== 'own' && !o.selected).map(o => [x.id, o.value, o.text])).sort((a, b) => b[2].length - a[2].length)[0]");
        await Remade(page, () => page.Page.Locator($"#{longest[0]}").SelectOptionAsync(longest[1]));
        // a list's text measured in its font against its width, which a list does not overflow as other elements do
        var lists = await Selected(page).Locator(".map-set-head select").EvaluateAllAsync<string[][]>(
            "xs => { const context = document.createElement('canvas').getContext('2d'); return xs.filter(x => x.offsetParent !== null).filter(x => { context.font = getComputedStyle(x).font; return context.measureText(x.selectedOptions[0]?.text ?? '').width > x.clientWidth; }).map(x => [x.selectedOptions[0]?.text ?? '', x.title, getComputedStyle(x).textOverflow]); }");
        await Assert.That(lists.Length).IsGreaterThan(0).Because($"{longest[2]} chosen");
        foreach (var list in lists)
        {
            await Assert.That(list[1]).IsEqualTo(list[0]);
            await Assert.That(list[2]).IsEqualTo("ellipsis");
        }

        // the corner's genre, its list beside its action, on one line, the genre cut with its whole in its title
        await page.Page.Locator(".map-corner").ClickAsync();
        var genre = page.Page.Locator(".map-inspector .map-value[data-value='genre']");
        await page.Until(() => genre.IsVisibleAsync(), "the song's values at the corner");
        var head = await genre.Locator(".map-set-head").EvaluateAsync<double[]>(
            "x => [...x.children].slice(0, 3).map(c => c.getBoundingClientRect()).flatMap(b => [b.top, b.bottom, b.height])");
        await Assert.That(Math.Abs((head[0] + head[1]) / 2 - (head[6] + head[7]) / 2)).IsLessThan(2);
        await Assert.That(Math.Abs((head[3] + head[4]) / 2 - (head[6] + head[7]) / 2)).IsLessThan(2);
        await Assert.That(head[8]).IsEqualTo(28).Within(0.5);
        var select = genre.Locator(".map-set-control select");
        await Assert.That(await select.GetAttributeAsync("title")).IsEqualTo(await select.EvaluateAsync<string>("x => x.selectedOptions[0].text"));
        await Assert.That(await select.EvaluateAsync<string>("x => getComputedStyle(x).textOverflow")).IsEqualTo("ellipsis");
        await Assert.That(await select.EvaluateAsync<string>("x => getComputedStyle(x).whiteSpace")).IsEqualTo("nowrap");
        await Assert.That(page.Errors).IsEmpty();
    }
}
