using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     The devices from 3c on the page (map.js deviceRow, sets.js deviceOf), their rows built from the server's entries
///     (<c>/api/songs/options</c>, an entry with a group): the try-out, an effect turned off in the chorus at Every (asked,
///     ● on every chorus's head, its count, Changes, the chorus's notes changed and no other section's, Remove, undo) and the
///     verse's bass given octaves at This (a variant: its bass moves there, the other verses' stays); a pool's row, the
///     bass's cycle; a setting's slider, the hat rolls' share; an option or a share a rule keeps out, off with its reason,
///     before it is set; an articulation set at This, boxed; a part's level, its slider between its served ends, the drums'
///     in All drums; a part set to solo in its cell's Values, and one a rule keeps out; the soloist's instrument; a drum
///     moved to another role, for every appearance only; the rows worded and bounded as served; and a link's sets of them
///     read in the served domains, late or not at all.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class DeviceValuesTest(Site site)
{
    private static bool IsView(IResponse x) => x.Url.EndsWith("api/songs/generate") && x.Request.Headers.GetValueOrDefault("accept") == "application/json";

    private static async Task<int> Shown(SongPage page) => int.Parse(await page.Page.Locator(".map").GetAttributeAsync("data-shown") ?? "0");

    /// <summary>The map of the song on the page opened, in the genre given, a song whose view <paramref name="fits" />, generated again until one does: its view.</summary>
    private static async Task<JsonElement> OpenMap(SongPage page, Func<JsonElement, bool> fits, string genre)
    {
        await page.FirstSong();
        var select = page.Page.Locator(".song-panel #genre-row select[aria-label='Genre']");
        await page.Until(() => select.IsEnabledAsync(), "the genres listed");
        var count = page.Requests.Count;
        await select.SelectOptionAsync(genre);
        await page.Until(() => page.Requests.Count > count, "the song asked for in the genre");
        await page.Settled();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        return await Fitting(page, response, fits);
    }

    /// <summary>The next song generated with the map open whose view <paramref name="fits" />: its view.</summary>
    private static async Task<JsonElement> Next(SongPage page, Func<JsonElement, bool> fits) =>
        await Fitting(page, await page.Page.RunAndWaitForResponseAsync(() => page.Page.Locator("#generate").DispatchEventAsync("click"), IsView), fits);

    private static async Task<JsonElement> Fitting(SongPage page, IResponse response, Func<JsonElement, bool> fits)
    {
        for (var tries = 0; ; tries++)
        {
            await page.Until(() => page.IsGenerateEnabled(), "the song arriving");
            var view = (await response.JsonAsync())!.Value.GetProperty("view").Clone();
            if (fits(view) || tries == 30)
            {
                await Assert.That(fits(view)).IsTrue();
                var blocks = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
                await page.Until(async () => await page.Page.Locator(".map-blocks .map-block").CountAsync() == blocks, "the map showing the song's sections");
                return view;
            }
            // the song panel's Generate, out of sight behind the editing view
            response = await page.Page.RunAndWaitForResponseAsync(() => page.Page.Locator("#generate").DispatchEventAsync("click"), IsView);
        }
    }

    /// <summary>Does something that makes the song again, and waits for it made and shown: the request it was made by, its last, null where the page had its answer kept, as an undo does.</summary>
    private static async Task<SongRequest?> Remade(SongPage page, Func<Task> act)
    {
        var before = (Requests: page.Requests.Count, Shown: await Shown(page));
        await act();
        await page.Until(async () => await Shown(page) > before.Shown, "the song made again and shown");
        await page.Settled();
        return page.Since(before.Requests).LastOrDefault(x => x.Ended == "200");
    }

    /// <summary>Does something that asks for the song again, and waits for it answered and shown: the request it was made by.</summary>
    private static async Task<SongRequest> Asked(SongPage page, Func<Task> act)
    {
        var before = (Requests: page.Requests.Count, Shown: await Shown(page));
        await act();
        await page.Until(() => page.Since(before.Requests).Any(x => x.Ended == "200"), "the song asked for again");
        await page.Until(async () => await Shown(page) > before.Shown, "the song made again and shown");
        await page.Settled();
        return page.Since(before.Requests).Last(x => x.Ended == "200");
    }

    /// <summary>The sets a request asked for, each "section choice option value appearance", "-" for none.</summary>
    private static string[] Sets(SongRequest request) =>
        request.Body.TryGetProperty("sets", out var sets)
            ? [..sets.EnumerateArray().Select(x => string.Join(' ', x.GetProperty("section").GetInt64(), x.GetProperty("choice").GetString(),
                x.GetProperty("option").ValueKind == JsonValueKind.Null ? "-" : x.GetProperty("option").GetString(),
                x.GetProperty("value").ValueKind == JsonValueKind.Null ? "-" : x.GetProperty("value").GetDouble().ToString("0.##", CultureInfo.InvariantCulture),
                x.TryGetProperty("appearance", out var at) ? $"{at.GetProperty("ordinal").GetInt32()}/{at.GetProperty("copy").GetInt32()}" : "-"))]
            : [];

    private static JsonElement Appearance(JsonElement view, int column) => view.GetProperty("appearances")[column];

    private static int Count(JsonElement view) => view.GetProperty("appearances").GetArrayLength();

    private static long Section(JsonElement view, int column) => Appearance(view, column).GetProperty("section").GetInt64();

    private static int[] Columns(JsonElement view, long section) =>
        [..view.GetProperty("appearances").EnumerateArray().Select((x, i) => (x, i)).Where(a => a.x.GetProperty("section").GetInt64() == section).Select(a => a.i)];

    private static string AtOf(JsonElement view, int column) => $"{Appearance(view, column).GetProperty("ordinal").GetInt32()}/{Appearance(view, column).GetProperty("copy").GetInt32()}";

    private static bool Plays(JsonElement view, int column, string part) => Appearance(view, column).GetProperty("plays").EnumerateArray().Any(x => x.GetString() == part);

    /// <summary>A device's value an appearance plays as the view gives it, drawn or used, by its key, "push.changes"; null where the view gives none.</summary>
    private static double? Value(JsonElement view, int column, string key, string which = "used") =>
        Appearance(view, column).GetProperty("values").TryGetProperty(key, out var value) && value.GetProperty(which).GetProperty("value").ValueKind == JsonValueKind.Number
            ? value.GetProperty(which).GetProperty("value").GetDouble()
            : null;

    private static string? Option(JsonElement view, int column, string key, string which = "used") =>
        Appearance(view, column).GetProperty("values").TryGetProperty(key, out var value) ? value.GetProperty(which).GetProperty("option").GetString() : null;

    /// <summary>The first column of a section of the role given played twice or more, not the song's first section, that <paramref name="fits" />: -1 where none is.</summary>
    private static int Repeated(JsonElement view, string role, Func<int, bool> fits) =>
        Enumerable.Range(0, Count(view)).FirstOrDefault(c => Columns(view, Section(view, c)) is [var first, _, ..] && first == c && Section(view, c) != Section(view, 0)
                                                             && Appearance(view, c).GetProperty("role").GetString() == role && fits(c), -1);

    private static ILocator Head(SongPage page, int column) => page.Page.Locator(".map-head").Nth(column);

    private static ILocator Cell(SongPage page, string part, int column) => page.Page.Locator($".map-cell[data-part='{part}']").Nth(column);

    private static ILocator Selected(SongPage page) => page.Page.Locator(".map-selected");

    private static ILocator Device(SongPage page, string key) => Selected(page).Locator($".map-device[data-value='{key}']");

    /// <summary>A row's second line's state, which never says what the song chose: its popover does.</summary>
    private static async Task<string> State(ILocator row)
    {
        var state = await row.Locator(".map-set-state").TextContentAsync() ?? "";
        await Assert.That(state).DoesNotContain("the song chose");
        return state;
    }

    /// <summary>What the song chose, as the row's popover says it and its box and its control read out.</summary>
    private static async Task<string> Chose(ILocator row) => await row.Locator(".map-set-popover .map-set-chose").TextContentAsync() ?? "";

    /// <summary>
    ///     A row not overridden: its box unticked, its line saying nothing, its list showing what the song chose, <paramref
    ///     name="value" />, which its box reads out as its option says it, but for the option's marks after " · ".
    /// </summary>
    private static async Task Unticked(ILocator row, string value)
    {
        await Assert.That(await State(row)).IsEqualTo("");
        await Assert.That(await row.Locator(".map-set-box").IsCheckedAsync()).IsFalse();
        await Assert.That(await row.Locator("select").InputValueAsync()).IsEqualTo(value);
        var text = (await row.Locator("select").EvaluateAsync<string>("x => x.selectedOptions[0].text")).Split(" · ")[0];
        var chose = await Chose(row);
        await Assert.That(chose).StartsWith("The song chose ");
        var said = chose["The song chose ".Length..];
        // the option capitalised, the read-out mid-sentence
        await Assert.That($"{char.ToUpperInvariant(said[0])}{said[1..]}").IsEqualTo(text);
    }

    /// <summary>A cell or a head selected, at This where asked, and the box given unfolded: How it plays, or Effects and tricks.</summary>
    private static async Task Unfold(SongPage page, ILocator target, string box, bool isThis = false)
    {
        await target.ClickAsync();
        if (isThis) await Selected(page).Locator(".map-reach-option[data-reach='this']").ClickAsync();
        var folded = Selected(page).Locator(box);
        if (await folded.GetAttributeAsync("open") is null) await folded.Locator(":scope > summary").ClickAsync();
        await page.Until(async () => await folded.GetAttributeAsync("open") is not null, "the box unfolded");
    }

    /// <summary>The columns whose cells of the part the last change marked changed.</summary>
    private static async Task<int[]> Changed(SongPage page, JsonElement view, string part)
    {
        var changed = new List<int>();
        for (var c = 0; c < Count(view); c++)
            if ((await Cell(page, part, c).GetAttributeAsync("class") ?? "").Split(' ').Contains("is-changed"))
                changed.Add(c);
        return [..changed];
    }

    /// <summary>The columns any of whose cells the last change marked changed.</summary>
    private static async Task<int[]> AnyChanged(SongPage page, JsonElement view)
    {
        var parts = await page.Page.Locator(".map-row-head").EvaluateAllAsync<string[]>("xs => xs.map(x => x.dataset.part)");
        var changed = new HashSet<int>();
        foreach (var part in parts)
            changed.UnionWith(await Changed(page, view, part));
        return [..changed.Order()];
    }

    /// <summary>A slider moved and let go of, as a hand would.</summary>
    private static Task Slide(SongPage page, string id, double value) => page.Page.EvaluateAsync(
        "([id, value]) => { const range = document.getElementById(id); range.value = String(value); range.dispatchEvent(new Event('input', { bubbles: true })); range.dispatchEvent(new Event('change', { bubbles: true })); }",
        new object[] { id, value });

    /// <summary>The entries the server serves (<c>/api/songs/options</c>).</summary>
    private async Task<JsonElement[]> Served()
    {
        using var client = new HttpClient { BaseAddress = site.Address };
        return [..JsonDocument.Parse(await client.GetStringAsync("api/songs/options")).RootElement.GetProperty("sectionValues").EnumerateArray().Select(x => x.Clone())];
    }

    // --- the try-out ------------------------------------------------------------------------------------------------------

    /// <summary>The first column of a chorus played twice or more whose band pushes its changes, drawn so: -1 where none is.</summary>
    private static int PushingChorus(JsonElement view) => Repeated(view, "chorus", c => Value(view, c, "push.changes", "drawn") == 1 && Value(view, c, "push.changes") == 1);

    [Test]
    public async Task TheTryOut_AnEffectTurnedOffInTheChorus_IsAskedMarkedCountedListed_ItsNotesChanged_RemovedAndUndone()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => PushingChorus(x) >= 0, "preset:latin");
        var column = PushingChorus(view);
        var section = Section(view, column);
        var columns = Columns(view, section);
        await Unfold(page, Head(page, column), ".map-effects");
        var summary = Selected(page).Locator(".map-effects > summary");
        var on = int.Parse(System.Text.RegularExpressions.Regex.Match((await summary.TextContentAsync())!, @"^Effects and tricks \((\d+) on\)$").Groups[1].Value);
        await Assert.That(on).IsGreaterThanOrEqualTo(1);
        var row = Device(page, "push.changes");
        await Assert.That(await row.Locator(".map-set-label").TextContentAsync()).IsEqualTo("Push");
        await Unticked(row, "1");
        // its control described by its state, then what the song chose and its help, from its popover
        await Assert.That(await row.Locator("select").GetAttributeAsync("aria-describedby")).IsEqualTo("map-set-push-changes-state map-set-push-changes-chose map-set-push-changes-help");

        var request = await Asked(page, () => row.Locator("select").SelectOptionAsync("0"));

        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} push changes 0 -"]);
        await page.Until(async () => (await State(row)).Contains(", overridden"), "the row overridden");
        await Assert.That(await State(row)).StartsWith("Changes on the beat, overridden");
        await Assert.That(await Chose(row)).IsEqualTo("The song chose changes pushed");
        await Assert.That(await summary.TextContentAsync()).IsEqualTo($"Effects and tricks ({on - 1} on, 1 overridden)");
        foreach (var c in columns)
        {
            await Assert.That(await Head(page, c).Locator(".map-set-badge").CountAsync()).IsEqualTo(1);
            await Assert.That(await Head(page, c).Locator(".map-set-badge[data-boxed='true']").CountAsync()).IsEqualTo(0);
            await Assert.That(await Head(page, c).GetAttributeAsync("aria-label")).Contains(", overridden");
        }
        // the chorus's notes changed, and no other section's
        var changed = await AnyChanged(page, view);
        await Assert.That(changed).IsNotEmpty();
        await Assert.That(changed.All(columns.Contains)).IsTrue().Because($"changed in columns {string.Join(", ", changed)}, the chorus's {string.Join(", ", columns)}");
        await Assert.That(await page.Status()).StartsWith("Push in every chorus: changes on the beat, overridden.");
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        var line = page.Page.Locator("#map-changes .map-set-row");
        await Assert.That(await line.CountAsync()).IsEqualTo(1);
        await Assert.That(await line.TextContentAsync()).StartsWith("Push in every chorus: changes on the beat, overridden");

        // unticked at its row: unmarked, the song as it was, which the page kept
        await page.Page.Locator("#map-selected-tab").ClickAsync();
        await Remade(page, () => row.Locator(".map-set-box").ClickAsync());
        await Assert.That(await page.Status()).StartsWith("Push in every chorus: override removed.");
        await Assert.That(await page.Page.Locator("#map-changes-tab").TextContentAsync()).IsEqualTo("Changes (0)");
        foreach (var c in columns) await Assert.That(await Head(page, c).Locator(".map-set-badge").CountAsync()).IsEqualTo(0);
        await page.Until(async () => !await row.Locator(".map-set-box").IsCheckedAsync(), "the row the song's again");
        await Unticked(row, "1");

        // undone: set again
        await Remade(page, () => page.Page.Locator(".map-header .map-undo").ClickAsync());
        foreach (var c in columns) await Assert.That(await Head(page, c).Locator(".map-set-badge").CountAsync()).IsEqualTo(1);
        await page.Until(async () => (await State(row)).StartsWith("Changes on the beat, overridden"), "the set back");
        await Assert.That(await Chose(row)).IsEqualTo("The song chose changes pushed");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The second column of a verse played twice or more whose bass plays there in single notes, drawn so, and may be set octaves: -1 where none is.</summary>
    private static int SecondVerse(JsonElement view) =>
        Repeated(view, "verse", c => Columns(view, Section(view, c))[1] is var second && Plays(view, second, "bass")
                                     && Value(view, second, "octaveBass.octaves", "drawn") == 0 && Value(view, second, "octaveBass.octaves") == 0
                                     // and no rule there keeps them out, a loop's playing its source's
                                     && !Appearance(view, second).GetProperty("offers").GetProperty("options").EnumerateArray()
                                         .Any(x => x.GetProperty("choice").GetString() == "octaveBass" && x.GetProperty("value").ValueKind == JsonValueKind.Number && x.GetProperty("value").GetDouble() == 1)) is var first and >= 0
            ? Columns(view, Section(view, first))[1]
            : -1;

    [Test]
    public async Task TheTryOut_TheVersesBassGivenOctavesAtThis_MovesItsBassThere_AndNoOtherVerses()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => SecondVerse(x) >= 0, "preset:funk");
        // a bass whose notes the octaves move, as they move only a weak note after another of its chord on its own line: where
        // none is, another song tried
        for (var tries = 0; ; tries++)
        {
            var column = SecondVerse(view);
            var section = Section(view, column);
            var columns = Columns(view, section);
            await Unfold(page, Cell(page, "bass", column), ".map-how-plays", isThis: true);
            var row = Device(page, "octaveBass.octaves");
            await Assert.That(await Selected(page).Locator(".map-how-plays h5").AllTextContentsAsync()).Contains("Style");
            await Unticked(row, "0");

            var request = await Asked(page, () => row.Locator("select").SelectOptionAsync("1"));

            await Assert.That(Sets(request)).IsEquivalentTo([$"{section} octaveBass octaves 1 {AtOf(view, column)}"]);
            await page.Until(async () => (await State(row)).Contains(", overridden"), "the row overridden");
            await Assert.That(await State(row)).Contains(", this verse only");
            await Assert.That(await Cell(page, "bass", column).Locator(".map-set-badge[data-boxed='true']").CountAsync()).IsEqualTo(1);
            foreach (var c in columns.Where(x => x != column)) await Assert.That(await Cell(page, "bass", c).Locator(".map-set-badge").CountAsync()).IsEqualTo(0);
            // no other verse's notes changed, its section's other appearances made as they were
            var changed = await AnyChanged(page, view);
            await Assert.That(changed.Intersect(columns.Where(x => x != column))).IsEmpty();
            if ((await Changed(page, view, "bass")).Contains(column))
            {
                await Assert.That(page.Errors).IsEmpty();
                return;
            }
            // unheard, as where the bass has no weak note after another of its chord: the server's note of why where one thing
            // alone holds them back, on its second line, else the set shown as it plays, the song's no octaves in its popover; another song
            var notes = await row.Locator(".map-set-second .map-note").AllTextContentsAsync();
            await Assert.That(notes.Count > 0 || ((await State(row)).StartsWith("Octaves, overridden") && await Chose(row) == "The song chose no octaves")).IsTrue()
                .Because($"state \"{await State(row)}\", notes {string.Join("; ", notes)}");
            await Assert.That(tries).IsLessThan(8);
            view = await Next(page, x => SecondVerse(x) >= 0);
        }
    }

    // --- a row of each kind -----------------------------------------------------------------------------------------------

    /// <summary>The first column of a section played twice or more, not the song's first, whose bass plays and has a cycle there: -1 where none is.</summary>
    private static int BassCycle(JsonElement view) =>
        Enumerable.Range(0, Count(view)).FirstOrDefault(c => Columns(view, Section(view, c)) is [var first, _, ..] && first == c && Section(view, c) != Section(view, 0)
                                                             && Plays(view, c, "bass") && Option(view, c, "section.bassCycle") is not null, -1);

    [Test]
    public async Task APoolsRow_TheBasssCycle_IsAskedListedAndRemovedFromChanges()
    {
        var served = (await Served()).Single(x => x.GetProperty("name").GetString() == "section.bassCycle");
        var options = served.GetProperty("options").EnumerateArray().Select(x => x.GetString()!).ToArray();
        var ends = served.GetProperty("words")[0].GetProperty("ends").EnumerateArray().Select(x => x.GetString()!).ToArray();
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => BassCycle(x) >= 0, "preset:country");
        var column = BassCycle(view);
        var section = Section(view, column);
        var drawn = Option(view, column, "section.bassCycle", "drawn")!;
        var other = options.First(x => x != drawn && x != Option(view, column, "section.bassCycle"));
        var word = SongPage.RoleWord(Appearance(view, column));
        await Unfold(page, Cell(page, "bass", column), ".map-how-plays");
        var row = Device(page, "section.bassCycle");
        await Assert.That(await row.Locator("option").EvaluateAllAsync<string[]>("xs => xs.map(x => x.value)")).IsEquivalentTo(options, CollectionOrdering.Matching);
        await Assert.That(await row.Locator($"option[value='{drawn}']").TextContentAsync()).IsEqualTo($"{char.ToUpper(ends[Array.IndexOf(options, drawn)][0])}{ends[Array.IndexOf(options, drawn)][1..]}");

        var request = await Asked(page, () => row.Locator("select").SelectOptionAsync(other));

        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} section.bassCycle {other} - -"]);
        foreach (var c in Columns(view, section)) await Assert.That(await Cell(page, "bass", c).Locator(".map-set-badge").CountAsync()).IsEqualTo(1);
        var label = served.GetProperty("words")[0].GetProperty("label").GetString()!;
        var said = $"Bass' {char.ToLowerInvariant(label[0])}{label[1..]} in every {word}: {ends[Array.IndexOf(options, other)]}, overridden";
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        var line = page.Page.Locator("#map-changes .map-set-row");
        await Assert.That(await line.TextContentAsync()).Contains(said);
        // its ✕ in Changes: the song as it was, which the page kept
        await Remade(page, () => line.Locator(".map-remove").ClickAsync());
        await Assert.That(await page.Page.Locator("#map-changes-tab").TextContentAsync()).IsEqualTo("Changes (0)");
        foreach (var c in Columns(view, section)) await Assert.That(await Cell(page, "bass", c).Locator(".map-set-badge").CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The first column the drums play in whose hat rolls the view gives a share of, not the song's first section's, where they roll unset: -1 where none is.</summary>
    private static int Rolling(JsonElement view) =>
        Enumerable.Range(0, Count(view)).FirstOrDefault(c => Section(view, c) != Section(view, 0) && Plays(view, c, "drum") && Value(view, c, "hatRolls.bars") > 0, -1);

    [Test]
    public async Task ASettingsSlider_TheHatRollsShare_IsAskedWithItsValue_AndSaidAsAShare()
    {
        var served = (await Served()).Single(x => x.GetProperty("name").GetString() == "hatRolls");
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Rolling(x) >= 0, "preset:trap");
        var column = Rolling(view);
        var section = Section(view, column);
        var drawn = (int)Math.Round(100 * Value(view, column, "hatRolls.bars", "drawn")!.Value, MidpointRounding.AwayFromZero);
        await Unfold(page, Cell(page, "drum", column), ".map-how-plays");
        var row = Device(page, "hatRolls.bars");
        // after the Drums cell's tabs, between the served ends, its title
        await Assert.That(await Selected(page).Locator(".map-drum-devices .map-device[data-value='hatRolls.bars']").CountAsync()).IsEqualTo(1);
        var slider = row.Locator("input[type='range']");
        await Assert.That(double.Parse((await slider.GetAttributeAsync("min"))!, CultureInfo.InvariantCulture)).IsEqualTo(served.GetProperty("min").GetDouble());
        await Assert.That(double.Parse((await slider.GetAttributeAsync("max"))!, CultureInfo.InvariantCulture)).IsEqualTo(served.GetProperty("max").GetDouble());
        await Assert.That(await slider.GetAttributeAsync("title"))
            .IsEqualTo(string.Join(" ↔ ", served.GetProperty("words")[0].GetProperty("ends").EnumerateArray().Select(x => x.GetString()!)));

        var request = await Asked(page, () => Slide(page, "map-set-hatRolls-bars", 1));

        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} hatRolls bars 1 -"]);
        await page.Until(async () => (await State(row)).Contains(", overridden"), "the row overridden");
        var of = served.GetProperty("words")[0].GetProperty("of").GetString();
        await Assert.That(await State(row)).StartsWith($"100% of {of}, overridden");
        await Assert.That(await Chose(row)).IsEqualTo($"The song chose {drawn}% of {of}");
        await Assert.That(await slider.GetAttributeAsync("aria-valuetext")).IsEqualTo($"100% of {of}");
        // its output in short, whole in its title
        await Assert.That(await row.Locator(".map-set-amount").TextContentAsync()).IsEqualTo("100%");
        await Assert.That(await row.Locator(".map-set-amount").GetAttributeAsync("title")).IsEqualTo($"100% of {of}");
        await Assert.That(double.Parse((await slider.GetAttributeAsync("step"))!, CultureInfo.InvariantCulture)).IsEqualTo(served.GetProperty("step").GetDouble());
        await Assert.That(await Cell(page, "drum", column).Locator(".map-set-badge").CountAsync()).IsEqualTo(1);
        var label = served.GetProperty("words")[0].GetProperty("label").GetString()!;
        await Assert.That(await page.Status()).StartsWith($"Drums' {char.ToLowerInvariant(label[0])}{label[1..]} in ");
        await Assert.That(await page.Status()).Contains($": 100% of {of}, overridden.");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The offers of a device's values a rule of the column would play otherwise, as the view gives them.</summary>
    private static JsonElement[] Refused(JsonElement view, int column, string choice) =>
        [..Appearance(view, column).GetProperty("offers").GetProperty("options").EnumerateArray().Where(x => x.GetProperty("choice").GetString() == choice)];

    /// <summary>Whether a column is its section's first, which its rows read at Every.</summary>
    private static bool IsFirst(JsonElement view, int column) => Columns(view, Section(view, column))[0] == column;

    /// <summary>The first column, its section's first, whose drums play and whose hat rolls a rule keeps at none, as the drums marking the form do: -1 where none is.</summary>
    private static int RollsKeptOut(JsonElement view) =>
        Enumerable.Range(0, Count(view)).FirstOrDefault(c => IsFirst(view, c) && Plays(view, c, "drum") && Refused(view, c, "hatRolls").Length > 0, -1);

    [Test]
    public async Task ASettingARuleKeepsAtNone_TheHatRollsWhereTheDrumsMarkTheForm_IsOffWithItsReason()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => RollsKeptOut(x) >= 0, "preset:ambient");
        var column = RollsKeptOut(view);
        var offer = Refused(view, column, "hatRolls").Single();
        await Unfold(page, Cell(page, "drum", column), ".map-how-plays");
        var row = Device(page, "hatRolls.bars");
        // its slider enabled, as every row's is, a change to it overriding
        await Assert.That(await row.Locator("input[type='range']").IsEnabledAsync()).IsTrue();
        var off = row.Locator(".map-set-off");
        await Assert.That(await off.TextContentAsync()).IsEqualTo(offer.GetProperty("short").GetString());
        await Assert.That(await off.GetAttributeAsync("title")).IsEqualTo(offer.GetProperty("misfit").GetString());
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     The first column, its section's first, of a section played twice or more, whose drums play in every appearance and
    ///     whose hat rolls a rule keeps at none in every appearance, as the drums marking the form do: -1 where none is.
    /// </summary>
    private static int RollsKeptOutRepeated(JsonElement view) =>
        Enumerable.Range(0, Count(view)).FirstOrDefault(c => IsFirst(view, c) && Columns(view, Section(view, c)) is { Length: > 1 } columns
                                                             && columns.All(x => Plays(view, x, "drum") && Refused(view, x, "hatRolls").Length > 0 && Value(view, x, "hatRolls.bars") == 0), -1);

    /// <summary>
    ///     A tick on a row not overridden whose value plays otherwise than the song drew it (daw §3, A row): the hat rolls a
    ///     rule keeps at none, which the server's view gives drawn as the rule plays them, made to say the song drew them at
    ///     every bar; at Every the box unticked, the slider showing the share drawn, the second line that it plays otherwise;
    ///     ticked, the share drawn pinned, not what plays, so that the rule plays it as before: no notes changed, and the
    ///     second line still saying where it plays otherwise.
    /// </summary>
    [Test]
    public async Task ATickOnARowARulePlaysOtherwise_PinsTheValueTheSongDrew_AndLeavesTheNotesUnchanged()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page, x => RollsKeptOutRepeated(x) >= 0, "preset:ambient");
        // the server's answers made to say the song drew the rolls a rule keeps at none at every bar; the page's own record of
        // the requests the route answers sees none of them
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
                if (appearance!["values"]?["hatRolls.bars"] is JsonObject rolls && rolls["used"]!["value"]!.GetValue<double>() == 0
                    && appearance["offers"]!["options"]!.AsArray().Any(x => x!["choice"]!.GetValue<string>() == "hatRolls"))
                    rolls["drawn"] = new JsonObject { ["option"] = "bars", ["value"] = 1 };
            await route.FulfillAsync(new RouteFulfillOptions { Status = 200, ContentType = "application/json", Body = answer.ToJsonString() });
        });
        var view = await Next(page, x => RollsKeptOutRepeated(x) >= 0);
        var column = RollsKeptOutRepeated(view);
        var section = Section(view, column);
        await Unfold(page, Cell(page, "drum", column), ".map-how-plays");
        var row = Device(page, "hatRolls.bars");
        await Assert.That(await row.Locator(".map-set-box").IsCheckedAsync()).IsFalse();
        await Assert.That(await row.Locator("input[type='range']").InputValueAsync()).IsEqualTo("1");
        await Assert.That(await State(row)).StartsWith("Played otherwise: 0% of ");
        // its ! in the (?)'s place, its popover saying what plays, then the help
        var bang = row.Locator(".map-set-about");
        await Assert.That(await bang.TextContentAsync()).IsEqualTo("!");
        await Assert.That(await bang.GetAttributeAsync("aria-label")).IsEqualTo($"{await row.Locator(".map-set-label").TextContentAsync()}: played otherwise");
        await bang.ClickAsync();
        var popover = row.Locator(".map-set-popover");
        await Assert.That(await popover.IsVisibleAsync()).IsTrue();
        await Assert.That(await popover.EvaluateAsync<string[]>("x => [...x.children].filter(c => !c.hidden).slice(0, 2).map(c => c.classList[0])"))
            .IsEquivalentTo(["map-set-why", "map-set-help"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(await popover.Locator(".map-set-why").TextContentAsync()).IsEqualTo($"The song plays it as {(await State(row))["Played otherwise: ".Length..]} here");
        await bang.PressAsync("Escape");

        // ticked at Every, the request the route answers
        var shown = await Shown(page);
        var request = await page.Page.RunAndWaitForRequestAsync(() => row.Locator(".map-set-box").ClickAsync(), x => x.Url.EndsWith("api/songs/generate"));
        var sets = JsonDocument.Parse(request.PostData!).RootElement.GetProperty("sets").EnumerateArray()
            .Select(x => $"{x.GetProperty("section").GetInt64()} {x.GetProperty("choice").GetString()} {x.GetProperty("option").GetString()} {x.GetProperty("value").GetDouble().ToString(CultureInfo.InvariantCulture)} {(x.TryGetProperty("appearance", out _) ? "at" : "-")}").ToArray();
        await Assert.That(sets).IsEquivalentTo([$"{section} hatRolls bars 1 -"]);
        await page.Until(async () => await Shown(page) > shown, "the song made again and shown");
        await page.Settled();
        await Assert.That(await row.Locator(".map-set-box").IsCheckedAsync()).IsTrue();
        await Assert.That(await AnyChanged(page, view)).IsEmpty();
        await Assert.That(await State(row)).StartsWith("100% of ");
        await Assert.That(await State(row)).Contains(" · played otherwise in ");
        await Assert.That(await State(row)).Contains(": 0% of ");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The first column, its section's first, where a part's style device a rule plays otherwise is offered off and the part plays: the column and the offer; none where none is.</summary>
    private static (int Column, JsonElement Offer, string Part)? StyleKeptOut(JsonElement view, JsonElement[] served) =>
        Enumerable.Range(0, Count(view)).Where(c => IsFirst(view, c))
            .SelectMany(c => served.Where(x => x.GetProperty("group").GetString() == "style" && Plays(view, c, x.GetProperty("part").GetString()!))
                .SelectMany(x => Refused(view, c, x.GetProperty("name").GetString()!).Select(o => (c, o, x.GetProperty("part").GetString()!))))
            .Select(x => ((int, JsonElement, string)?)x).FirstOrDefault();

    [Test]
    public async Task AStyleOptionARuleKeepsOut_AsALoopsDevices_IsOffWithItsReason_BeforeItIsSet()
    {
        var served = (await Served()).Where(x => x.TryGetProperty("group", out var group) && group.ValueKind == JsonValueKind.String).ToArray();
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => StyleKeptOut(x, served) is not null, "preset:trap");
        var (column, offer, part) = StyleKeptOut(view, served)!.Value;
        var choice = offer.GetProperty("choice").GetString()!;
        var isPool = served.Single(x => x.GetProperty("name").GetString() == choice).GetProperty("kind").GetString() == "pool";
        var option = offer.GetProperty("option").GetString()!;
        await Unfold(page, Cell(page, part, column), ".map-how-plays");
        var row = Device(page, isPool ? choice : $"{choice}.{option}");
        var item = row.Locator($"option[value='{(isPool ? option : offer.GetProperty("value").GetDouble().ToString(CultureInfo.InvariantCulture))}']");
        await Assert.That(await item.IsDisabledAsync()).IsTrue().Because($"{choice} {option}");
        await Assert.That(await item.TextContentAsync()).EndsWith($" · {offer.GetProperty("short").GetString()}");
        await Assert.That(await item.GetAttributeAsync("title")).IsEqualTo(offer.GetProperty("misfit").GetString());
        await Assert.That(page.Errors).IsEmpty();
    }

    // --- the harmony's devices ---------------------------------------------------------------------------------------------

    /// <summary>
    ///     The first column of a chorus played twice or more, not the song's first, whose harmony drew no vamp and may be set one,
    ///     no rule there refusing it, as a loop's harmony its source's does: -1 where none is.
    /// </summary>
    private static int Unvamped(JsonElement view) => Repeated(view, "chorus", c => Value(view, c, "vamp.vamp", "drawn") == 0 && Value(view, c, "vamp.vamp") == 0
                                                                                && !Appearance(view, c).GetProperty("offers").GetProperty("options").EnumerateArray()
                                                                                    .Any(x => x.GetProperty("choice").GetString() == "vamp"));

    [Test]
    public async Task TheHarmonysDevices_AreRowsOfEffectsAndTricks_AVampSetThere_HoldingTheTurnaroundOff()
    {
        (string Key, string Label)[] devices = [("turnaround.turnaround", "Turnaround"), ("vamp.vamp", "Vamp"), ("planing.planing", "Planing"), ("deceptiveCadence.deceptive", "Deceptive cadence")];
        var effects = (await Served()).Where(x => x.TryGetProperty("group", out var group) && group.ValueKind == JsonValueKind.String && group.GetString() == "effects")
            .SelectMany(x => x.GetProperty("options").EnumerateArray().Select(o => $"{x.GetProperty("name").GetString()}.{o.GetString()}")).ToArray();
        foreach (var (key, _) in devices) await Assert.That(effects).Contains(key);
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Unvamped(x) >= 0, "preset:rock");
        var column = Unvamped(view);
        var section = Section(view, column);
        await Unfold(page, Head(page, column), ".map-effects");
        foreach (var (key, label) in devices)
            await Assert.That(await Device(page, key).Locator(".map-set-label").TextContentAsync()).IsEqualTo(label).Because(key);
        var row = Device(page, "vamp.vamp");
        await Unticked(row, "0");

        var request = await Asked(page, () => row.Locator("select").SelectOptionAsync("1"));

        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} vamp vamp 1 -"]);
        await page.Until(async () => (await State(row)).Contains(", overridden"), "the row overridden");
        await Assert.That(await State(row)).StartsWith("A vamp on one chord, overridden");
        await Assert.That(await Chose(row)).IsEqualTo("The song chose chords that move");
        foreach (var c in Columns(view, section)) await Assert.That(await Head(page, c).Locator(".map-set-badge").CountAsync()).IsEqualTo(1);
        // a turnaround, which the vamp now holds, offered off with its reason
        var item = Device(page, "turnaround.turnaround").Locator("option[value='1']");
        await page.Until(() => item.IsDisabledAsync(), "the turnaround offered off");
        await Assert.That(await item.TextContentAsync()).EndsWith(" · a vamp");
        await Assert.That(await item.GetAttributeAsync("title")).IsEqualTo("the section vamps on its home, holding one chord");
        await Assert.That(page.Errors).IsEmpty();
    }

    // --- the devices a stage decides --------------------------------------------------------------------------------------

    /// <summary>
    ///     The first column of a chorus played twice or more, not the song's first, that drew no call and response and may be set
    ///     it, no rule there refusing it, and whose melody plays: -1 where none is.
    /// </summary>
    private static int Uncalled(JsonElement view) => Repeated(view, "chorus", c => Plays(view, c, "melody") && Value(view, c, "callAndResponse.calls", "drawn") == 0
                                                                                && Value(view, c, "callAndResponse.calls") == 0
                                                                                && !Appearance(view, c).GetProperty("offers").GetProperty("options").EnumerateArray()
                                                                                    .Any(x => x.GetProperty("choice").GetString() == "callAndResponse"));

    [Test]
    public async Task TheStagesDevices_AreRowsOfEffectsAndTricks_CallAndResponseSetInTheChorus()
    {
        (string Key, string Label)[] devices =
        [
            ("section.pedal", "Pedal"), ("harmonyDevices.innerLine", "Inner line"), ("harmonyDevices.suspension", "Suspension"), ("callAndResponse.calls", "Call and response"),
            ("soloAnswers.answers", "Solo answers"), ("lineChords.riff", "Riff's chord"), ("lineChords.melody", "Melody's double stops")
        ];
        var served = (await Served()).Where(x => x.TryGetProperty("group", out var group) && group.ValueKind == JsonValueKind.String && group.GetString() == "effects").ToArray();
        var effects = served.SelectMany(x => x.GetProperty("kind").GetString() == "pool" ? [x.GetProperty("name").GetString()!]
            : x.GetProperty("options").EnumerateArray().Select(o => $"{x.GetProperty("name").GetString()}.{o.GetString()}")).ToArray();
        foreach (var (key, _) in devices) await Assert.That(effects).Contains(key);
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Uncalled(x) >= 0, "preset:rock");
        var column = Uncalled(view);
        var section = Section(view, column);
        await Unfold(page, Head(page, column), ".map-effects");
        // its summary counting the switches on and the pools at an option other than their first, the pedal's none
        var on = served.Sum(x => x.GetProperty("kind").GetString() == "pool"
            ? Option(view, column, x.GetProperty("name").GetString()!) is { } used && used != x.GetProperty("options")[0].GetString() ? 1 : 0
            : x.GetProperty("options").EnumerateArray().Count(o => Value(view, column, $"{x.GetProperty("name").GetString()}.{o.GetString()}") == 1));
        await Assert.That(await Selected(page).Locator(".map-effects > summary").TextContentAsync()).StartsWith($"Effects and tricks ({on} on");
        foreach (var (key, label) in devices.Where(x => Appearance(view, column).GetProperty("values").TryGetProperty(x.Key, out _)))
            await Assert.That(await Device(page, key).Locator(".map-set-label").TextContentAsync()).IsEqualTo(label).Because(key);
        var row = Device(page, "callAndResponse.calls");
        await Unticked(row, "0");

        var request = await Asked(page, () => row.Locator("select").SelectOptionAsync("1"));

        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} callAndResponse calls 1 -"]);
        await page.Until(async () => (await State(row)).Contains(", overridden"), "the row overridden");
        await Assert.That(await State(row)).StartsWith("Call and response, overridden");
        await Assert.That(await Chose(row)).IsEqualTo("The song chose no call and response");
        foreach (var c in Columns(view, section)) await Assert.That(await Head(page, c).Locator(".map-set-badge").CountAsync()).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The first column, its section's first, which its head's rows read, whose pedal the view gives held, at any place: -1 where none is.</summary>
    private static int Pedalled(JsonElement view) =>
        Enumerable.Range(0, Count(view)).FirstOrDefault(c => Columns(view, Section(view, c))[0] == c && Option(view, c, "section.pedal") is { } place && place != "none", -1);

    [Test]
    public async Task APedalHeld_IsCountedOn_InItsSectionsEffectsAndTricks()
    {
        var served = (await Served()).Where(x => x.TryGetProperty("group", out var group) && group.ValueKind == JsonValueKind.String && group.GetString() == "effects").ToArray();
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Pedalled(x) >= 0, "preset:medieval");
        var column = Pedalled(view);
        await Unfold(page, Head(page, column), ".map-effects");
        var switches = served.Where(x => x.GetProperty("kind").GetString() == "switch")
            .Sum(x => x.GetProperty("options").EnumerateArray().Count(o => Value(view, column, $"{x.GetProperty("name").GetString()}.{o.GetString()}") == 1));
        await Assert.That(await Selected(page).Locator(".map-effects > summary").TextContentAsync()).StartsWith($"Effects and tricks ({switches + 1} on");
        await Assert.That(page.Errors).IsEmpty();
    }

    // --- the parts' sound, who solos and the drums' roles -----------------------------------------------------------------

    /// <summary>Whether a rule of a column would play a device's value otherwise, as the view offers it: a switch's or a setting's at the value given, a pool's at its option.</summary>
    private static bool IsRefused(JsonElement view, int column, string choice, string option, double? value) =>
        Refused(view, column, choice).Any(x => x.GetProperty("option").GetString() == option
                                               && (value is null || x.GetProperty("value").ValueKind == JsonValueKind.Number && x.GetProperty("value").GetDouble() == value));

    /// <summary>
    ///     The second column of a section played twice or more, not the song's first, where a part plays and its articulation
    ///     plays as drawn and may be set the other way: the column, the part and the articulation; none where none is.
    /// </summary>
    private static (int Column, string Part, string Option)? Articulated(JsonElement view, JsonElement[] served) =>
        (from c in Enumerable.Range(0, Count(view))
            where Section(view, c) != Section(view, 0) && Columns(view, Section(view, c)) is [_, var second, ..] && second == c
            from device in served.Where(x => x.GetProperty("name").GetString()!.StartsWith("section.articulation."))
            let part = device.GetProperty("part").GetString()!
            where Plays(view, c, part)
            from option in device.GetProperty("options").EnumerateArray().Select(x => x.GetString()!)
            let key = $"{device.GetProperty("name").GetString()}.{option}"
            where Value(view, c, key) is { } used && Value(view, c, key, "drawn") == used && !IsRefused(view, c, device.GetProperty("name").GetString()!, option, 1 - used)
            select ((int, string, string)?)(c, part, option)).FirstOrDefault();

    [Test]
    public async Task AnArticulationSetAtThis_IsAskedOfTheAppearance_AndBoxed()
    {
        var served = (await Served()).Where(x => x.TryGetProperty("group", out var group) && group.ValueKind == JsonValueKind.String).ToArray();
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Articulated(x, served) is not null, "preset:rock");
        var (column, part, option) = Articulated(view, served)!.Value;
        var section = Section(view, column);
        var choice = $"section.articulation.{part}";
        var other = 1 - Value(view, column, $"{choice}.{option}")!.Value;
        await Unfold(page, Cell(page, part, column), ".map-how-plays", isThis: true);
        var row = Device(page, $"{choice}.{option}");

        var request = await Asked(page, () => row.Locator("select").SelectOptionAsync(other.ToString(CultureInfo.InvariantCulture)));

        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} {choice} {option} {other} {AtOf(view, column)}"]);
        await page.Until(async () => (await State(row)).Contains(", overridden"), "the row overridden");
        await Assert.That(await State(row)).Contains(", this ");
        await Assert.That(await Cell(page, part, column).Locator(".map-set-badge[data-boxed='true']").CountAsync()).IsEqualTo(1);
        foreach (var c in Columns(view, section).Where(x => x != column)) await Assert.That(await Cell(page, part, c).Locator(".map-set-badge").CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The first column, not the song's first section's and of a section played more than once, where the bass and the drums play and the view gives each a level no rule keeps from its loudest: -1 where none is.</summary>
    private static int Levelled(JsonElement view) =>
        Enumerable.Range(0, Count(view)).FirstOrDefault(c => IsFirst(view, c) && Section(view, c) != Section(view, 0) && Plays(view, c, "bass") && Plays(view, c, "drum")
                                                             && Value(view, c, "levels.bass") is not null && Value(view, c, "levels.drum") is not null
                                                             && Refused(view, c, "levels").Length == 0 && Columns(view, Section(view, c)).Length > 1, -1);

    [Test]
    public async Task ALevelsSlider_ShowsItsServedEnds_IsAsked_AndTheDrumsIsInAllDrums()
    {
        var served = (await Served()).Single(x => x.GetProperty("name").GetString() == "levels");
        await Assert.That(OptionsAre(served)).IsEqualTo("parts");
        var options = served.GetProperty("options").EnumerateArray().Select(x => x.GetString()!).ToList();
        // its served ends, its slider's title
        string EndsOf(string part) => string.Join(" ↔ ", served.GetProperty("words")[options.IndexOf(part)].GetProperty("ends").EnumerateArray().Select(x => x.GetString()!));
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Levelled(x) >= 0, "preset:funk");
        var column = Levelled(view);
        var section = Section(view, column);
        // the drums' in All drums
        await Unfold(page, Cell(page, "drum", column), ".map-how-plays");
        await Assert.That(await Selected(page).Locator(".map-drum-tab[data-tab='all']").GetAttributeAsync("aria-selected")).IsEqualTo("true");
        var drums = Selected(page).Locator(".map-drum-panel .map-device[data-value='levels.drum']");
        await Assert.That(await drums.Locator("input[type='range']").GetAttributeAsync("title")).IsEqualTo(EndsOf("drum"));
        // the bass's in its Style, between its served ends
        await Unfold(page, Cell(page, "bass", column), ".map-how-plays");
        var row = Device(page, "levels.bass");
        await Assert.That(await row.Locator(".map-set-label").TextContentAsync()).IsEqualTo(served.GetProperty("words")[options.IndexOf("bass")].GetProperty("label").GetString());
        var slider = row.Locator("input[type='range']");
        await Assert.That(await slider.GetAttributeAsync("title")).IsEqualTo(EndsOf("bass"));
        await Assert.That(double.Parse((await slider.GetAttributeAsync("min"))!, CultureInfo.InvariantCulture)).IsEqualTo(served.GetProperty("min").GetDouble());
        await Assert.That(double.Parse((await slider.GetAttributeAsync("max"))!, CultureInfo.InvariantCulture)).IsEqualTo(served.GetProperty("max").GetDouble());

        var request = await Asked(page, () => Slide(page, "map-set-levels-bass", 1));

        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} levels bass 1 -"]);
        await page.Until(async () => (await State(row)).Contains(", overridden"), "the row overridden");
        foreach (var c in Columns(view, section)) await Assert.That(await Cell(page, "bass", c).Locator(".map-set-badge").CountAsync()).IsEqualTo(1);
        // the level's label, the server's, naming its part
        await Assert.That(await page.Status()).StartsWith("Bass' level in every ");

        // the drums' level set in All drums, its row in Changes opening All drums again from another tab
        await Unfold(page, Cell(page, "drum", column), ".map-how-plays");
        request = await Asked(page, () => Slide(page, "map-set-levels-drum", 0));
        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} levels bass 1 -", $"{section} levels drum 0 -"]);
        await Selected(page).Locator(".map-drum-tab[data-tab='time']").ClickAsync();
        await page.Page.Locator(".map-corner").ClickAsync();
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await page.Page.Locator("#map-changes .map-set-row", new PageLocatorOptions { HasText = "Drums' " }).Locator(".map-take-target").ClickAsync();
        await page.Until(async () => (await Cell(page, "drum", column).GetAttributeAsync("class") ?? "").Contains("is-selected"), "the drums cell selected");
        await Assert.That(await Selected(page).Locator(".map-how-plays").GetAttributeAsync("open")).IsNotNull();
        await Assert.That(await Selected(page).Locator(".map-drum-tab[data-tab='all']").GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(await Selected(page).Locator(".map-drum-panel .map-device[data-value='levels.drum'] .map-set-state").TextContentAsync()).Contains(", overridden");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     The first column, its section's first, not the song's first section's, where a part with a row plays and does not
    ///     solo, drawn so, and may be set to: the column and the part; none where none is.
    /// </summary>
    private static (int Column, string Part)? Unsoloed(JsonElement view, string[] parts) =>
        (from c in Enumerable.Range(0, Count(view))
            where IsFirst(view, c) && Section(view, c) != Section(view, 0)
            from part in parts
            where Plays(view, c, part) && Value(view, c, $"section.solos.{part}", "drawn") == 0 && Value(view, c, $"section.solos.{part}") == 0
                  && !IsRefused(view, c, "section.solos", part, 1)
            select ((int, string)?)(c, part)).FirstOrDefault();

    [Test]
    public async Task APartSetToSolo_IsAskedMarkedListed_AndUndone()
    {
        var served = (await Served()).Single(x => x.GetProperty("name").GetString() == "section.solos");
        var options = served.GetProperty("options").EnumerateArray().Select(x => x.GetString()!).ToList();
        var parts = options.Where(x => x != "drum").ToArray();
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Unsoloed(x, parts) is not null, "preset:jazz");
        var (column, part) = Unsoloed(view, parts)!.Value;
        var section = Section(view, column);
        var word = SongPage.RoleWord(Appearance(view, column));
        var words = served.GetProperty("words")[options.IndexOf(part)];
        var ends = words.GetProperty("ends").EnumerateArray().Select(x => x.GetString()!).ToArray();
        static string Capital(string x) => $"{char.ToUpperInvariant(x[0])}{x[1..]}";
        await Unfold(page, Cell(page, part, column), ".map-cell-values");
        // beside Plays here, in the cell's Values
        var row = Device(page, $"section.solos.{part}");
        await Assert.That(await Selected(page).Locator(".map-cell-values .map-device[data-value='section.solos." + part + "']").CountAsync()).IsEqualTo(1);
        await Assert.That(await row.Locator(".map-set-label").TextContentAsync()).IsEqualTo(words.GetProperty("label").GetString());
        await Unticked(row, "0");

        var request = await Asked(page, () => row.Locator("select").SelectOptionAsync("1"));

        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} section.solos {part} 1 -"]);
        await page.Until(async () => (await State(row)).Contains(", overridden"), "the row overridden");
        await Assert.That(await State(row)).StartsWith($"{Capital(ends[1])}, overridden");
        await Assert.That(await Chose(row)).IsEqualTo($"The song chose {ends[0]}");
        await Assert.That(await Selected(page).Locator(".map-cell-values > summary").TextContentAsync()).IsEqualTo("Values (1 overridden)");
        foreach (var c in Columns(view, section)) await Assert.That(await Cell(page, part, c).Locator(".map-set-badge").CountAsync()).IsEqualTo(1);

        // its row in Changes selects its cell, its Values unfolded, from the song selected with them folded
        await Selected(page).Locator(".map-cell-values > summary").ClickAsync();
        await page.Page.Locator(".map-corner").ClickAsync();
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        var line = page.Page.Locator("#map-changes .map-set-row");
        await Assert.That(await line.CountAsync()).IsEqualTo(1);
        await Assert.That(await line.TextContentAsync()).Contains($" in every {word}: {ends[1]}, overridden");
        await line.Locator(".map-take-target").ClickAsync();
        await page.Until(async () => (await Cell(page, part, column).GetAttributeAsync("class") ?? "").Contains("is-selected"), "the cell selected");
        await Assert.That(await Selected(page).Locator(".map-cell-values").GetAttributeAsync("open")).IsNotNull();
        await Assert.That(await State(row)).Contains(", overridden");

        // its ✕ in Changes: the set gone, the song's again
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        var removed = await Remade(page, () => line.Locator(".map-remove").ClickAsync());
        await Assert.That(removed is null || !Sets(removed).Any(x => x.Contains("section.solos"))).IsTrue();
        await Assert.That(await page.Page.Locator("#map-changes-tab").TextContentAsync()).IsEqualTo("Changes (0)");
        foreach (var c in Columns(view, section)) await Assert.That(await Cell(page, part, c).Locator(".map-set-badge").CountAsync()).IsEqualTo(0);

        // undone: set again
        await page.Page.Locator("#map-selected-tab").ClickAsync();
        await Remade(page, () => page.Page.Locator(".map-header .map-undo").ClickAsync());
        foreach (var c in Columns(view, section)) await Assert.That(await Cell(page, part, c).Locator(".map-set-badge").CountAsync()).IsEqualTo(1);
        await page.Until(async () => (await State(row)).StartsWith($"{Capital(ends[1])}, overridden"), "the set back");
        await Assert.That(await Chose(row)).IsEqualTo($"The song chose {ends[0]}");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The first column, its section's first, where a part with a row would not solo were it set to, as the view offers it: the column, the part and the offer; none where none is.</summary>
    private static (int Column, string Part, JsonElement Offer)? SoloKeptOut(JsonElement view) =>
        (from c in Enumerable.Range(0, Count(view))
            where IsFirst(view, c)
            from offer in Refused(view, c, "section.solos")
            let part = offer.GetProperty("option").GetString()!
            where offer.GetProperty("value").GetDouble() == 1 && view.GetProperty("appearances").EnumerateArray().Any(a => a.GetProperty("plays").EnumerateArray().Any(p => p.GetString() == part))
            select ((int, string, JsonElement)?)(c, part, offer)).FirstOrDefault();

    [Test]
    public async Task ASoloARuleKeepsOut_IsOffWithItsRule()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => SoloKeptOut(x) is not null, "preset:rock");
        var (column, part, offer) = SoloKeptOut(view)!.Value;
        await Unfold(page, Cell(page, part, column), ".map-cell-values");
        var item = Device(page, $"section.solos.{part}").Locator("option[value='1']");
        await Assert.That(await item.IsDisabledAsync()).IsTrue();
        await Assert.That(await item.TextContentAsync()).EndsWith($" · {offer.GetProperty("short").GetString()}");
        await Assert.That(await item.GetAttributeAsync("title")).IsEqualTo(offer.GetProperty("misfit").GetString());
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The first column, its section's first, where the soloist plays and the view gives its instrument: -1 where none is.</summary>
    private static int Soloing(JsonElement view) =>
        Enumerable.Range(0, Count(view)).FirstOrDefault(c => IsFirst(view, c) && Plays(view, c, "solo") && Option(view, c, "section.instrument.solo") is not null, -1);

    [Test]
    public async Task TheSoloistsInstrument_IsACellValue_AtItsCell()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Soloing(x) >= 0, "preset:jazz");
        var column = Soloing(view);
        await Unfold(page, Cell(page, "solo", column), ".map-cell-values");
        var select = Selected(page).Locator(".map-instrument-value select");
        await Assert.That(await select.InputValueAsync()).IsEqualTo(Option(view, column, "section.instrument.solo"));
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     The first section played twice or more whose drums play in its second appearance, where a drum takes a role other than
    ///     colour and may be moved to it: its second column, the drum and its role; none where none is.
    /// </summary>
    private static (int Column, string Drum, string Role)? Recolourable(JsonElement view, string[] drums) =>
        (from c in Enumerable.Range(0, Count(view))
            where IsFirst(view, c) && Columns(view, Section(view, c)) is [_, var second, ..] && Plays(view, second, "drum")
            from drum in drums
            let role = Option(view, c, $"section.drumRole.{drum}")
            where role is not null && role != "colour" && !IsRefused(view, c, $"section.drumRole.{drum}", "colour", null)
            select ((int, string, string)?)(Columns(view, Section(view, c))[1], drum, role)).FirstOrDefault();

    [Test]
    public async Task ADrumMovedToColourAtThis_WritesEveryAppearance_WithItsMessage()
    {
        var served = (await Served()).Where(x => x.GetProperty("name").GetString()!.StartsWith("section.drumRole.")).ToArray();
        await Assert.That(served.All(x => x.GetProperty("everyAppearanceOnly").GetBoolean())).IsTrue();
        var drums = served.Select(x => x.GetProperty("name").GetString()!["section.drumRole.".Length..]).ToArray();
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Recolourable(x, drums) is not null, "preset:rock");
        var (column, drum, role) = Recolourable(view, drums)!.Value;
        var section = Section(view, column);
        var word = SongPage.RoleWord(Appearance(view, column));
        var plural = word.EndsWith('s') ? $"{word}es" : $"{word}s";
        var choice = $"section.drumRole.{drum}";
        var label = served.Single(x => x.GetProperty("name").GetString() == choice).GetProperty("words")[0].GetProperty("label").GetString()!;
        await Unfold(page, Cell(page, "drum", column), ".map-how-plays", isThis: true);
        // listed in its role's tab, every appearance only
        await Selected(page).Locator($".map-drum-tab[data-tab='{role}']").ClickAsync();
        var row = Device(page, choice);
        await page.Until(async () => await row.CountAsync() == 1, "the drum listed in its role's tab");
        await Assert.That(await row.Locator(".map-set-label").TextContentAsync()).IsEqualTo($"{label} · every {word} only");
        await Assert.That(await row.GetAttributeAsync("data-every-only")).IsEqualTo("true");

        // chosen from the keyboard, its select focused
        await row.Locator("select").FocusAsync();
        var request = await Asked(page, () => row.Locator("select").SelectOptionAsync("colour"));

        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} {choice} colour - -"]);
        await Assert.That(await page.Status()).Contains($"{label} in every {word}: colour, overridden (it cannot differ between {plural}).");
        foreach (var c in Columns(view, section))
        {
            await Assert.That(await Cell(page, "drum", c).Locator(".map-set-badge").CountAsync()).IsEqualTo(1);
            await Assert.That(await Cell(page, "drum", c).Locator(".map-set-badge[data-boxed='true']").CountAsync()).IsEqualTo(0);
        }
        // the colour tab opened, where the drum now is, overridden, its select focused
        var colour = Selected(page).Locator(".map-drum-tab[data-tab='colour']");
        await page.Until(async () => await colour.GetAttributeAsync("aria-selected") == "true", "the colour tab opened");
        await page.Until(async () => (await State(row)).Contains(", overridden"), "the drum listed in the colour tab, overridden");
        await Assert.That(await row.Locator("select").EvaluateAsync<bool>("x => x === document.activeElement")).IsTrue();

        // its row in Changes opens the tab of the role it plays, from another tab with the song selected
        await Selected(page).Locator(".map-drum-tab[data-tab='all']").ClickAsync();
        await page.Page.Locator(".map-corner").ClickAsync();
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        var line = page.Page.Locator("#map-changes .map-set-row");
        await Assert.That(await line.TextContentAsync()).Contains($"{label} in every {word}: colour, overridden");
        await line.Locator(".map-take-target").ClickAsync();
        await page.Until(async () => await colour.GetAttributeAsync("aria-selected") == "true", "the colour tab opened from Changes");
        await Assert.That(await Selected(page).Locator(".map-how-plays").GetAttributeAsync("open")).IsNotNull();
        await Assert.That(await row.CountAsync()).IsEqualTo(1);

        // its ✕ in Changes: the set gone; undone: set again
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        var removed = await Remade(page, () => line.Locator(".map-remove").ClickAsync());
        await Assert.That(removed is null || !Sets(removed).Any(x => x.Contains(choice))).IsTrue();
        await Assert.That(await page.Page.Locator("#map-changes-tab").TextContentAsync()).IsEqualTo("Changes (0)");
        foreach (var c in Columns(view, section)) await Assert.That(await Cell(page, "drum", c).Locator(".map-set-badge").CountAsync()).IsEqualTo(0);
        await Remade(page, () => page.Page.Locator(".map-header .map-undo").ClickAsync());
        await Assert.That(await page.Page.Locator("#map-changes-tab").TextContentAsync()).IsEqualTo("Changes (1)");
        foreach (var c in Columns(view, section)) await Assert.That(await Cell(page, "drum", c).Locator(".map-set-badge").CountAsync()).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    // --- the served domains -----------------------------------------------------------------------------------------------

    /// <summary>What a served device's options are, as the server says (<c>optionsAre</c>): <c>parts</c>, <c>drumRoles</c>, or null for any other.</summary>
    private static string? OptionsAre(JsonElement device) => device.GetProperty("optionsAre").GetString();

    /// <summary>The part a served device's row at an option is at: the option where its options are parts, a level's and who solos', else the device's; null for the section's.</summary>
    private static string? PartAt(JsonElement device, string? option) => OptionsAre(device) == "parts" ? option : device.GetProperty("part").GetString();

    /// <summary>
    ///     Every device the server serves that the view gives a value of has its row where its group says, a part's style, its
    ///     level among it, and the drums' at the part's cell, the drums' level in All drums, the band's at the section's head,
    ///     labelled with its served words, a switch offering its ends, on and off, and nothing else; the page naming none of
    ///     them. Who solos is a cell's Values, and the drums' roles are in their tabs, each tested on its own.
    /// </summary>
    [Test]
    public async Task TheDevicesRows_AreTheServers()
    {
        var served = (await Served()).Where(x => x.TryGetProperty("group", out var group) && group.ValueKind == JsonValueKind.String).ToArray();
        await Assert.That(served.Length).IsGreaterThan(0);
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Repeated(x, "chorus", c => Plays(x, c, "bass") && Plays(x, c, "drum")) >= 0, "preset:funk");
        var column = Repeated(view, "chorus", c => Plays(view, c, "bass") && Plays(view, c, "drum"));
        foreach (var (target, part, box) in new[] { (Head(page, column), (string?)null, ".map-effects"), (Cell(page, "bass", column), "bass", ".map-how-plays"), (Cell(page, "drum", column), "drum", ".map-how-plays") })
        {
            await Unfold(page, target, box);
            foreach (var device in served.Where(x => x.GetProperty("group").GetString() != "solos" && OptionsAre(x) != "drumRoles"))
            {
                var name = device.GetProperty("name").GetString()!;
                var kind = device.GetProperty("kind").GetString()!;
                var options = device.GetProperty("options").EnumerateArray().Select(x => x.GetString()!).ToArray();
                foreach (var (option, i) in (kind == "pool" ? new string?[] { null } : options).Select((x, i) => (x, i))
                             .Where(x => PartAt(device, x.x) == part && (part is not null || device.GetProperty("group").GetString() == "effects")))
                {
                    var key = option is null ? name : $"{name}.{option}";
                    var row = Device(page, key);
                    var words = device.GetProperty("words")[i];
                    var has = Appearance(view, column).GetProperty("values").TryGetProperty(key, out _);
                    await Assert.That(await row.CountAsync()).IsEqualTo(has ? 1 : 0).Because(key);
                    if (!has)
                        continue;
                    await Assert.That(await row.Locator(".map-set-label").TextContentAsync()).IsEqualTo(words.GetProperty("label").GetString()).Because(key);
                    await Assert.That(await row.Locator(".map-set-popover .map-set-help").TextContentAsync()).StartsWith(words.GetProperty("help").GetString()!).Because(key);
                    await Assert.That(await row.Locator(".map-set-popover .map-set-varies").TextContentAsync()).IsEqualTo(words.GetProperty("varies").GetString()).Because(key);
                    if (kind != "switch")
                        continue;
                    var ends = words.GetProperty("ends").EnumerateArray().Select(x => x.GetString()!).ToArray();
                    var shown = await row.Locator("option").EvaluateAllAsync<string[]>("xs => xs.map(x => x.value + '|' + x.textContent.split(' · ')[0])");
                    await Assert.That(shown).IsEquivalentTo([$"1|{char.ToUpper(ends[1][0])}{ends[1][1..]}", $"0|{char.ToUpper(ends[0][0])}{ends[0][1..]}"], CollectionOrdering.Matching).Because(key);
                }
            }
        }
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     A link's sets, a section value's and the devices', are read as not used where the server could not serve its entries,
    ///     as the page knows none of their domains: the song asked for with none; and the map shows what it can, its Values and
    ///     How it plays saying they need the song's options.
    /// </summary>
    [Test]
    public async Task ALinksSets_WhereTheEntriesCouldNotBeServed_AreUnused_AndTheMapSaysSo()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        var appearances = (await response.JsonAsync())!.Value.GetProperty("view").GetProperty("appearances");
        var last = appearances[appearances.GetArrayLength() - 1];
        var (section, role) = (last.GetProperty("section").GetInt64(), last.GetProperty("role").GetString());
        string Set(string choice, string option, string value) => $$"""{"section":{{section}},"choice":"{{choice}}","option":"{{option}}","value":{{value}},"role":"{{role}}"}""";
        string[] sets = [Set("section.timeFeel", "half", "null"), Set("push", "changes", "0"), Set("hatRolls", "bars", "0.5")];
        var uri = new Uri(page.Page.Url);
        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
        query["edits"] = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($$"""{"sets":[{{string.Join(",", sets)}}]}""")).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        await using var opened = await SongPage.Open(site, $"{uri.AbsolutePath}?{query}",
            prepare: context => context.RouteAsync("**/api/songs/options", route => route.FulfillAsync(new RouteFulfillOptions { Status = 500, Body = "" })));
        await opened.FirstSong();
        var request = opened.Requests.First(x => x.Ended == "200");
        await Assert.That(Sets(request)).IsEmpty();
        await opened.Until(async () => (await opened.Status()).StartsWith($"An edited song: {sets.Length} changes, "), "the edited link said");
        var notApplied = int.Parse(System.Text.RegularExpressions.Regex.Match(await opened.Status(), @"(\d+) not applied").Groups[1].Value);
        await Assert.That(notApplied).IsGreaterThanOrEqualTo(sets.Length);

        // the map shown, its section's Values and a cell's saying what they need, How it plays too
        var map = opened.Page.Locator("#map");
        await opened.Until(() => map.IsVisibleAsync(), "the map offered");
        await map.ClickAsync();
        await opened.Until(async () => await opened.Page.Locator(".map-head").CountAsync() > 0, "the map shown");
        await opened.Page.Locator(".map-head").First.ClickAsync();
        await Assert.That(await Selected(opened).Locator(".map-section-values .map-note").AllTextContentsAsync()).Contains("Values need the song's options, which could not be fetched.");
        await opened.Page.Locator(".map-cell[data-part='drum']").First.ClickAsync();
        await Assert.That(await Selected(opened).Locator(".map-how-plays .map-note").AllTextContentsAsync()).Contains("How it plays needs the song's options, which could not be fetched.");
        // but the options' own failure, as the browser reports it
        await Assert.That(opened.Errors.Where(x => !x.Contains("api/songs/options"))).IsEmpty();
    }

    /// <summary>
    ///     A link's sets of the devices are read in the served domains, once the server has served them: a switch's option at
    ///     1 or 0, a setting's value in its range and a pool's option with no value asked for, a part's level, who solos and a
    ///     drum's role among them; a switch at another value, an
    ///     option none of the entry's, a setting out of its range, a pool's with a value and a choice the server serves none
    ///     of set aside, each alone, as not used.
    /// </summary>
    [Test]
    public async Task ALinksDeviceSets_AreReadInTheServedDomains()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        var appearances = (await response.JsonAsync())!.Value.GetProperty("view").GetProperty("appearances");
        var last = appearances[appearances.GetArrayLength() - 1];
        var (section, role) = (last.GetProperty("section").GetInt64(), last.GetProperty("role").GetString());
        string Set(string choice, string option, string value) => $$"""{"section":{{section}},"choice":"{{choice}}","option":"{{option}}","value":{{value}},"role":"{{role}}"}""";
        string[] good =
        [
            Set("push", "changes", "0"), Set("riff", "chugs", "1"), Set("riff", "drone", "0"), Set("hatRolls", "bars", "0.5"), Set("section.bassCycle", "boogie", "null"),
            Set("levels", "bass", "0.7"), Set("section.solos", "melody", "1"), Set("section.drumRole.hiHat", "colour", "null")
        ];
        string[] bad =
        [
            Set("ghosts", "ghosts", "2"), Set("polymeter", "kazoo", "1"), Set("hatRolls", "bars", "1.5"), Set("section.bassCycle", "rootAndFifth", "1"), Set("kazoo", "loud", "1"),
            Set("levels", "bass", "1.5"), Set("section.solos", "kazoo", "1"), Set("section.drumRole.hiHat", "kazoo", "null")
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
            $"{section} hatRolls bars 0.5 -", $"{section} push changes 0 -", $"{section} riff chugs 1 -", $"{section} riff drone 0 -", $"{section} section.bassCycle boogie - -",
            $"{section} levels bass 0.7 -", $"{section} section.solos melody 1 -", $"{section} section.drumRole.hiHat colour - -"
        ]);
        await opened.Until(async () => (await opened.Status()).StartsWith($"An edited song: {good.Length + bad.Length} changes, "), "the edited link said");
        var notApplied = int.Parse(System.Text.RegularExpressions.Regex.Match(await opened.Status(), @"(\d+) not applied").Groups[1].Value);
        await Assert.That(notApplied).IsGreaterThanOrEqualTo(bad.Length);
        await Assert.That(opened.Errors).IsEmpty();
    }
}
