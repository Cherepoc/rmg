using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     Who plays at a cell and a part left out of the song (map.js, sets.js, song-values.js): a cell's Values, Plays here,
///     sending who plays as a set (<c>section.plays</c>, the part its option, 1 plays and 0 rests), the cell's ● badge,
///     boxed at This, its Changes row and Undo; a set over the song's own rest playing the part there or saying why; and
///     Leave out of this song at a part's row head, this song's value <c>parts</c>, the part given out in the request
///     (<c>parts.&lt;part&gt;.plays</c> false), its row kept with its cells empty, its Changes row, the link carrying it, and
///     Remove bringing it back, the song unedited again (D5).
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class WhoPlaysTest(Site site)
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
    private static string[] Sets(SongRequest request) =>
        request.Body.TryGetProperty("sets", out var sets)
            ? [..sets.EnumerateArray().Select(x => string.Join(' ', x.GetProperty("section").GetInt64(), x.GetProperty("choice").GetString(),
                x.GetProperty("option").ValueKind == JsonValueKind.Null ? "-" : x.GetProperty("option").GetString(),
                x.GetProperty("value").ValueKind == JsonValueKind.Null ? "-" : x.GetProperty("value").GetDouble().ToString("0.##", CultureInfo.InvariantCulture),
                x.TryGetProperty("appearance", out var at) ? $"{at.GetProperty("ordinal").GetInt32()}/{at.GetProperty("copy").GetInt32()}" : "-"))]
            : [];

    /// <summary>Whether a request gives a part out, its plays false.</summary>
    private static bool GivenOut(SongRequest request, string part) =>
        request.Body.TryGetProperty("parts", out var parts) && parts.TryGetProperty(part, out var given) && given.TryGetProperty("plays", out var plays)
        && plays.ValueKind == JsonValueKind.False;

    private static JsonElement Appearance(JsonElement view, int column) => view.GetProperty("appearances")[column];

    private static int Count(JsonElement view) => view.GetProperty("appearances").GetArrayLength();

    private static long Section(JsonElement view, int column) => Appearance(view, column).GetProperty("section").GetInt64();

    /// <summary>The columns a section plays in.</summary>
    private static int[] Columns(JsonElement view, long section) =>
        [..view.GetProperty("appearances").EnumerateArray().Select((x, i) => (x, i)).Where(a => a.x.GetProperty("section").GetInt64() == section).Select(a => a.i)];

    /// <summary>Who plays a part in an appearance as the view gives it, drawn or used, 1 or 0; null where the view offers none.</summary>
    private static int? Plays(JsonElement view, int column, string part, string which) =>
        Appearance(view, column).GetProperty("values").TryGetProperty($"section.plays.{part}", out var value) ? (int)value.GetProperty(which).GetProperty("value").GetDouble() : null;

    /// <summary>Whether the song plays a part somewhere, which gives it a row.</summary>
    private static bool HasRow(JsonElement view, string part) =>
        view.GetProperty("appearances").EnumerateArray().Any(x => x.GetProperty("plays").EnumerateArray().Any(p => p.GetString() == part));

    /// <summary>
    ///     A section of a part the song draws and plays in every appearance of it, of a section played <paramref name="times" />
    ///     or more, the part of the first of <paramref name="parts" /> that one is of: its first column and its part; none
    ///     where none is.
    /// </summary>
    private static (int Column, string Part)? Playing(JsonElement view, int times, params string[] parts) => Playing(view, times, false, parts);

    /// <summary>As <see cref="Playing(JsonElement, int, string[])" />, the part playing in another section too where <paramref name="isElsewhere" />, so that resting it in this one leaves its row.</summary>
    private static (int Column, string Part)? Playing(JsonElement view, int times, bool isElsewhere, params string[] parts) =>
        parts.SelectMany(part => Enumerable.Range(0, Count(view)).Select(c => (Column: c, Part: part)))
            .Where(x => Columns(view, Section(view, x.Column)) is var columns && columns.Length >= times && columns[0] == x.Column
                        && columns.All(c => Plays(view, c, x.Part, "drawn") == 1 && Plays(view, c, x.Part, "used") == 1)
                        && (!isElsewhere || Enumerable.Range(0, Count(view)).Any(c => !columns.Contains(c) && Plays(view, c, x.Part, "used") == 1)))
            .Cast<(int, string)?>().FirstOrDefault();

    private static ILocator Cell(SongPage page, string part, int column) => page.Page.Locator($".map-cell[data-part='{part}']").Nth(column);

    private static ILocator Selected(SongPage page) => page.Page.Locator(".map-selected");

    private static ILocator PlaysRow(SongPage page) => Selected(page).Locator(".map-plays");

    /// <summary>A row's second line's state, which never says what the song chose: its popover does.</summary>
    private static async Task<string> State(ILocator row)
    {
        var state = await row.Locator(".map-set-state").TextContentAsync() ?? "";
        await Assert.That(state).DoesNotContain("the song chose");
        return state;
    }

    /// <summary>What the song chose, as the row's popover says it and its box and its control read out.</summary>
    private static async Task<string> Chose(ILocator row) => await row.Locator(".map-set-popover .map-set-chose").TextContentAsync() ?? "";

    /// <summary>A cell selected, at This where asked, and its Values unfolded.</summary>
    private static async Task Unfold(SongPage page, string part, int column, bool isThis = false)
    {
        await Cell(page, part, column).ClickAsync();
        if (isThis) await Selected(page).Locator(".map-reach-option[data-reach='this']").ClickAsync();
        var values = Selected(page).Locator(".map-cell-values");
        if (await values.GetAttributeAsync("open") is null) await values.Locator(":scope > summary").ClickAsync();
        await page.Until(async () => await values.GetAttributeAsync("open") is not null, "the Values unfolded");
    }

    private static Task<int> Badges(SongPage page, string part, int column) => Cell(page, part, column).Locator(".map-set-badge").CountAsync();

    private static Task<int> BoxedBadges(SongPage page, string part, int column) => Cell(page, part, column).Locator(".map-set-badge[data-boxed='true']").CountAsync();

    /// <summary>The address's parameters, its query's and its fragment's, which holds the edits, the song's link while the map is open.</summary>
    private static Dictionary<string, string> Query(SongPage page) =>
        $"{new Uri(page.Page.Url).Query.TrimStart('?')}&{new Uri(page.Page.Url).Fragment.TrimStart('#')}".Split('&').Where(x => x.Contains('='))
            .Select(x => x.Split('=')).ToDictionary(x => x[0], x => Uri.UnescapeDataString(x[1]));

    /// <summary>The edits the address's link carries, as the page wrote them.</summary>
    private static JsonElement Edits(SongPage page)
    {
        var text = Query(page)["edits"].Replace('-', '+').Replace('_', '/');
        return JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(text.PadRight(text.Length + (4 - text.Length % 4) % 4, '=')))).RootElement.Clone();
    }

    private static ILocator ChangesTab(SongPage page) => page.Page.Locator("#map-changes-tab");

    [Test]
    public async Task APartRestedInASection_EmptiesItsCells_IsMarkedAndListed_AndUndoPlaysItAgain()
    {
        await using var page = await SongPage.Open(site);
        // the pad, or another part that keeps no harmony and no line the song must keep, playing in another section too, so
        // that resting it here keeps its row and the selection on it
        var view = await OpenMap(page, x => Playing(x, 1, true, "pad", "counterMelody", "rhythm") is not null);
        var (column, part) = Playing(view, 1, true, "pad", "counterMelody", "rhythm")!.Value;
        var section = Section(view, column);
        var columns = Columns(view, section);
        await Unfold(page, part, column);
        // not overridden: its box unticked, its line saying nothing, its control showing what the song chose
        await Assert.That(await State(PlaysRow(page))).IsEqualTo("");
        await Assert.That(await PlaysRow(page).Locator(".map-set-box").IsCheckedAsync()).IsFalse();
        await Assert.That(await PlaysRow(page).Locator("select").InputValueAsync()).IsEqualTo("1");

        var (request, answered) = await Asked(page, () => PlaysRow(page).Locator("select").SelectOptionAsync("0"));

        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} section.plays {part} 0 -"]);
        await page.Until(async () => (await State(PlaysRow(page))).Contains(", overridden"), "the row overridden");
        await Assert.That(await State(PlaysRow(page))).StartsWith("Rests, overridden");
        await Assert.That(await Chose(PlaysRow(page))).IsEqualTo("The song chose plays");
        foreach (var c in columns)
        {
            // its cells empty where it rests, and where a rule of the song plays it, said why
            if (Plays(answered, c, part, "used") == 0) await Assert.That(await Cell(page, part, c).GetAttributeAsync("data-plays")).IsEqualTo("false");
            else await Assert.That(await State(PlaysRow(page))).Matches(@" · played otherwise in [^:]+: plays");
            await Assert.That(await Badges(page, part, c)).IsEqualTo(1);
            await Assert.That(await BoxedBadges(page, part, c)).IsEqualTo(0);
        }
        await page.Until(async () => (await page.Status()).Contains(": rests, overridden."), "the change said");
        await ChangesTab(page).ClickAsync();
        var row = page.Page.Locator("#map-changes .map-set-row");
        await Assert.That(await row.CountAsync()).IsEqualTo(1);
        await Assert.That(await row.TextContentAsync()).Contains(": rests, overridden");

        // undone: the song as it was, its answer kept, the part playing in the section again and unmarked
        await Remade(page, () => page.Page.Locator(".map-header .map-undo").ClickAsync());
        foreach (var c in columns)
        {
            await Assert.That(await Cell(page, part, c).GetAttributeAsync("data-plays")).IsEqualTo("true");
            await Assert.That(await Badges(page, part, c)).IsEqualTo(0);
        }
        await Assert.That(await ChangesTab(page).TextContentAsync()).IsEqualTo("Changes (0)");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task APlaysSetOverTheSongsOwnRest_PlaysThePartThere_OrSaysWhy()
    {
        await using var page = await SongPage.Open(site);
        static (int Column, string Part)? Resting(JsonElement view) =>
            Enumerable.Range(0, Count(view)).SelectMany(c => Appearance(view, c).GetProperty("values").EnumerateObject()
                    .Where(v => v.Name.StartsWith("section.plays.") && v.Value.GetProperty("drawn").GetProperty("value").GetDouble() == 0)
                    .Select(v => (Column: c, Part: v.Name["section.plays.".Length..])))
                .Where(x => HasRow(view, x.Part) && Columns(view, Section(view, x.Column))[0] == x.Column)
                .Cast<(int, string)?>().FirstOrDefault();
        var view = await OpenMap(page, x => Resting(x) is not null);
        var (column, part) = Resting(view)!.Value;
        var section = Section(view, column);
        await Unfold(page, part, column);
        await Assert.That(await State(PlaysRow(page))).IsEqualTo("");
        await Assert.That(await PlaysRow(page).Locator("select").InputValueAsync()).IsEqualTo("0");
        await Assert.That(await PlaysRow(page).Locator(".map-set-box").IsCheckedAsync()).IsFalse();
        await Assert.That(await PlaysRow(page).Locator(".map-set-box").IsEnabledAsync()).IsTrue();

        var (request, answered) = await Asked(page, () => PlaysRow(page).Locator("select").SelectOptionAsync("1"));

        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} section.plays {part} 1 -"]);
        await page.Until(async () => (await State(PlaysRow(page))).Contains(", overridden"), "the row overridden");
        await Assert.That(await PlaysRow(page).Locator(".map-set-box").IsCheckedAsync()).IsTrue();
        var state = await State(PlaysRow(page));
        await Assert.That(state).StartsWith("Plays, overridden");
        await Assert.That(await Chose(PlaysRow(page))).IsEqualTo("The song chose rests");
        var plays = await Cell(page, part, column).GetAttributeAsync("data-plays") == "true";
        // the part playing there, or why not
        if (!plays) await Assert.That(state.Contains(" · played otherwise: rests") || state.Contains(" · played otherwise in ") || state.Contains(" · not applied: ")).IsTrue().Because(state);
        else await Assert.That(Plays(answered, column, part, "used")).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ARestAtThis_IsBoxedOnItsCellAlone_AndAsksForThatAppearance()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Playing(x, 2, "pad", "counterMelody", "rhythm", "bass", "melody") is not null);
        var (first, part) = Playing(view, 2, "pad", "counterMelody", "rhythm", "bass", "melody")!.Value;
        var columns = Columns(view, Section(view, first));
        var column = columns[1];
        var at = Appearance(view, column);
        await Unfold(page, part, column, isThis: true);

        var request = await Remade(page, () => PlaysRow(page).Locator("select").SelectOptionAsync("0"));

        await Assert.That(Sets(request!)).IsEquivalentTo([$"{Section(view, first)} section.plays {part} 0 {at.GetProperty("ordinal").GetInt32()}/{at.GetProperty("copy").GetInt32()}"]);
        await page.Until(async () => await BoxedBadges(page, part, column) == 1, "the boxed badge");
        foreach (var c in columns.Where(x => x != column)) await Assert.That(await Badges(page, part, c)).IsEqualTo(0);
        await Assert.That(await Cell(page, part, column).GetAttributeAsync("aria-label")).EndsWith(" only");
        await Assert.That(await State(PlaysRow(page))).Contains(" only");
        await Assert.That(await PlaysRow(page).Locator(".map-use-every").CountAsync()).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The map of a song with a pad, the pad left out of it at its row head: the pad's row head and its row.</summary>
    private static async Task<(ILocator Head, ILocator Row)> LeavePadOut(SongPage page)
    {
        await OpenMap(page, x => HasRow(x, "pad"));
        var head = page.Page.Locator(".map-row-head[data-part='pad']");
        await head.ClickAsync();
        var row = Selected(page).Locator(".map-part-value[data-part='pad']");
        var request = await Remade(page, () => row.Locator(".map-leave-out").ClickAsync());
        await Assert.That(GivenOut(request!, "pad")).IsTrue();
        await page.Until(async () => (await State(row)).StartsWith("Left out of this song"), "the pad left out");
        return (head, row);
    }

    private static ILocator PanelPlays(SongPage page, string part) => page.Page.Locator($"#mixer [aria-label='The {part} plays']");

    private static ILocator PanelGiven(SongPage page, string part) => page.Page.Locator($"#mixer [aria-label='Override {part}']");

    [Test]
    public async Task APartLeftOut_IsUndone_ItsCellsPlayingAgain()
    {
        await using var page = await SongPage.Open(site);
        var (head, row) = await LeavePadOut(page);
        await Assert.That(await page.Page.Locator(".map-cell[data-part='pad']").EvaluateAllAsync<string[]>("xs => xs.map(x => x.dataset.plays)")).DoesNotContain("true");
        // the leave-out button keeps its own name, not its row's label's
        await Assert.That(await row.GetByRole(AriaRole.Button, new() { Name = "Leave out of this song", Exact = true }).CountAsync()).IsEqualTo(1);

        await Remade(page, () => page.Page.Locator(".map-header .map-undo").ClickAsync());

        await Assert.That(await page.Page.Locator(".map-cell[data-part='pad']").EvaluateAllAsync<string[]>("xs => xs.map(x => x.dataset.plays)")).Contains("true");
        await Assert.That(await head.Locator(".map-set-badge").CountAsync()).IsEqualTo(0);
        await Assert.That(await ChangesTab(page).TextContentAsync()).IsEqualTo("Changes (0)");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task APartLeftOut_ThePartsPanelShowsWhatTheSongChose()
    {
        await using var page = await SongPage.Open(site);
        await LeavePadOut(page);
        await page.CloseMap();
        // the song chose to play it: the panel shows the draw, not this song's own value, the part not given for every song
        await Assert.That(await PanelPlays(page, "pad").IsCheckedAsync()).IsTrue();
        await Assert.That(await PanelGiven(page, "pad").IsCheckedAsync()).IsFalse();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task UseForNewSongsToo_OnAPartKeptPlaying_LeavesTheFocusOnItsRowsBox()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page, x => HasRow(x, "pad"));
        await page.Page.Locator(".map-row-head[data-part='pad']").ClickAsync();
        var row = Selected(page).Locator(".map-part-value[data-part='pad']");
        // ticked: the pad kept playing in this song, its own
        await Remade(page, () => row.Locator(".map-set-box").ClickAsync());
        await page.Until(() => row.Locator(".map-set-box").IsCheckedAsync(), "the box ticked");
        await Assert.That(await State(row)).StartsWith("Plays, overridden");

        await Remade(page, () => row.Locator(".map-use-new").ClickAsync());

        // the button gone with the override it moved, its row's box focused and unticked
        await page.Until(async () => await page.Page.EvaluateAsync<string?>("() => document.activeElement?.dataset.focusKey ?? null") == "box:part:pad", "the box focused");
        await Assert.That(await row.Locator(".map-set-box").IsCheckedAsync()).IsFalse();
        await Assert.That(await row.Locator(".map-use-new").CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task UseForNewSongsToo_OnAPartLeftOut_GivesItOutInTheParts_AndSaysSo()
    {
        await using var page = await SongPage.Open(site);
        var (_, row) = await LeavePadOut(page);

        await Remade(page, () => row.Locator(".map-use-new").ClickAsync());

        await page.Until(async () => (await page.Status()).StartsWith("Pad: left out of every new song too."), "the change said");
        await Assert.That(await PanelGiven(page, "pad").IsCheckedAsync()).IsTrue();
        await Assert.That(await PanelPlays(page, "pad").IsCheckedAsync()).IsFalse();
        // no longer this song's own: your setting for every song, the Changes tab empty of it
        await Assert.That(await ChangesTab(page).TextContentAsync()).IsEqualTo("Changes (0)");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task UseForNewSongsToo_WhoseSongTheServerIsTooBusyFor_LeavesThePartsPanelAsItWas()
    {
        await using var page = await SongPage.Open(site);
        var (_, row) = await LeavePadOut(page);
        // so that the song asked for is not the one the map kept, the first ask and the page's three more turned away
        await page.MoveSongVolume();
        page.Busy = 4;

        await row.Locator(".map-use-new").ClickAsync();
        await page.Until(async () => (await page.Page.Locator(".map-message-text").TextContentAsync() ?? "").StartsWith("Your change was not made: "), "the change said not made", 20);
        await Assert.That(page.Busy).IsEqualTo(0);

        // the part not given for every song, still this song's own, Generate as it was
        await Assert.That(await PanelGiven(page, "pad").IsCheckedAsync()).IsFalse();
        await Assert.That(await ChangesTab(page).TextContentAsync()).IsEqualTo("Changes (1)");
        await Assert.That(await page.Page.Locator("#all-off").IsHiddenAsync()).IsTrue();
        await Assert.That(await page.IsGenerateEnabled()).IsTrue();
        await Assert.That(page.Errors.Where(x => !x.Contains("503"))).IsEmpty();
    }

    [Test]
    public async Task DeleteOnACellRestingByItsSet_TakesTheSetOut()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Playing(x, 1, "pad", "counterMelody", "rhythm") is not null);
        var (column, part) = Playing(view, 1, "pad", "counterMelody", "rhythm")!.Value;
        await Unfold(page, part, column);
        var (_, answered) = await Asked(page, () => PlaysRow(page).Locator("select").SelectOptionAsync("0"));
        // where a rule of the song plays it all the same, nothing rests by the set to take out with Delete
        var resting = Columns(view, Section(view, column)).FirstOrDefault(c => Plays(answered, c, part, "used") == 0, -1);
        if (resting < 0) return;
        await Assert.That(await Cell(page, part, resting).GetAttributeAsync("data-plays")).IsEqualTo("false");

        // selected and focused as a click does, which a cell under the row heads' sticky column may not take
        await Cell(page, part, resting).DispatchEventAsync("click");
        await Cell(page, part, resting).FocusAsync();
        var request = await Remade(page, () => page.Page.Keyboard.PressAsync("Delete"));

        await Assert.That(request is null || Sets(request).Length == 0).IsTrue();
        await page.Until(async () => await Cell(page, part, resting).GetAttributeAsync("data-plays") == "true", "the part playing again");
        await Assert.That(await Badges(page, part, resting)).IsEqualTo(0);
        await Assert.That(await ChangesTab(page).TextContentAsync()).IsEqualTo("Changes (0)");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task LeaveOutOfThisSong_GivesThePartOut_EmptiesItsRow_TheLinkKeepsIt_AndRemoveBringsItBack()
    {
        await using var page = await SongPage.Open(site);
        // a song of two parts or more, which can leave one out
        var view = await OpenMap(page, x => x.GetProperty("appearances").EnumerateArray().SelectMany(a => a.GetProperty("plays").EnumerateArray().Select(p => p.GetString())).Distinct().Count() > 1);
        var seed = await page.Seed();
        var part = (await page.Page.Locator(".map-row-head").EvaluateAllAsync<string[]>("xs => xs.map(x => x.dataset.part)")).First(x => x != "riffTwin");
        var head = page.Page.Locator($".map-row-head[data-part='{part}']");
        await head.ClickAsync();
        var row = Selected(page).Locator($".map-part-value[data-part='{part}']");
        await Assert.That(await State(row)).IsEqualTo("");
        await Assert.That(await row.Locator(".map-set-box").IsCheckedAsync()).IsFalse();
        // the button named by its own words and titled, its row's label not for it
        await Assert.That(await row.Locator(".map-leave-out").GetAttributeAsync("title")).IsEqualTo("Leave the part out of this song; other songs keep it");
        await Assert.That(await row.Locator(".map-set-label").GetAttributeAsync("for")).IsNull();

        var request = await Remade(page, () => row.Locator(".map-leave-out").ClickAsync());

        await Assert.That(GivenOut(request!, part)).IsTrue();
        await Assert.That(request!.Body.TryGetProperty("sets", out _)).IsFalse();
        // its row kept, its cells empty, marked at its head
        await Assert.That(await head.CountAsync()).IsEqualTo(1);
        await Assert.That(await page.Page.Locator($".map-cell[data-part='{part}']").EvaluateAllAsync<string[]>("xs => xs.map(x => x.dataset.plays)")).DoesNotContain("true");
        await Assert.That(await head.Locator(".map-set-badge").CountAsync()).IsEqualTo(1);
        await page.Until(async () => (await State(row)).StartsWith("Left out of this song, overridden"), "the row left out");
        await Assert.That(await State(row)).IsEqualTo("Left out of this song, overridden");
        await Assert.That(await Chose(row)).IsEqualTo("The song chose plays");
        // its export gone with it, as it plays nowhere
        await Assert.That(await Selected(page).Locator(".map-export").CountAsync()).IsEqualTo(0);
        await Assert.That(await page.Seed()).IsEqualTo($"{seed} ✎");
        await Assert.That(await ChangesTab(page).TextContentAsync()).IsEqualTo("Changes (1)");
        await ChangesTab(page).ClickAsync();
        await Assert.That(await page.Page.Locator("#map-changes .map-part-row > .map-take-target").TextContentAsync()).EndsWith(": left out of this song, overridden");

        // the link carries it, and opens with it
        await page.Until(() => Query(page).ContainsKey("edits"), "the link with its edits");
        await Assert.That(Edits(page).GetProperty("values").GetProperty("parts").GetProperty(part).GetString()).IsEqualTo("off");
        await using (var opened = await SongPage.Open(site, SongPage.PathOf(page.Page.Url)))
        {
            await opened.FirstSong();
            await Assert.That(GivenOut(opened.Requests.First(x => x.Ended == "200"), part)).IsTrue();
            await Assert.That(await opened.Seed()).IsEqualTo($"{seed} ✎");
            await Assert.That(opened.Errors).IsEmpty();
        }

        // unticked, it comes back: the song as RMG made it, unedited again (D5)
        await page.Page.Locator("#map-selected-tab").ClickAsync();
        await head.ClickAsync();
        await Assert.That(await row.Locator(".map-set-box").IsCheckedAsync()).IsTrue();
        await Remade(page, () => row.Locator(".map-set-box").ClickAsync());
        await Assert.That(await page.Page.Locator($".map-cell[data-part='{part}']").EvaluateAllAsync<string[]>("xs => xs.map(x => x.dataset.plays)")).Contains("true");
        await Assert.That(await State(row)).IsEqualTo("");
        await Assert.That(await head.Locator(".map-set-badge").CountAsync()).IsEqualTo(0);
        await Assert.That(await ChangesTab(page).TextContentAsync()).IsEqualTo("Changes (0)");
        await Assert.That(await page.Seed()).IsEqualTo(seed);
        await Assert.That(page.Errors).IsEmpty();
    }
}
