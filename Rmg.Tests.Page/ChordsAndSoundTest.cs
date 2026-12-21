using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     A part's instrument at a cell and a section's meter from 3b (map.js instrumentRow, sectionValueRow; sets.js): the
///     chorus's chords part set another instrument, asked for, marked ●, listed, undone, and boxed at This, its row head
///     keeping the part's own; and the meter set at This written for every appearance and said so, the first section's
///     pointing to the song's.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class ChordsAndSoundTest(Site site)
{
    private static bool IsView(IResponse x) => x.Url.EndsWith("api/songs/generate") && x.Request.Headers.GetValueOrDefault("accept") == "application/json";

    private static async Task<int> Shown(SongPage page) => int.Parse(await page.Page.Locator(".map").GetAttributeAsync("data-shown") ?? "0");

    /// <summary>The map of the song on the page opened, in the genre given first where one is, a song whose view <paramref name="fits" />, generated again until one does: its view.</summary>
    private static async Task<JsonElement> OpenMap(SongPage page, Func<JsonElement, bool> fits, string? genre = null)
    {
        await page.FirstSong();
        if (genre is not null)
        {
            var select = page.Page.Locator(".song-panel #genre-row select[aria-label='Genre']");
            await page.Until(() => select.IsEnabledAsync(), "the genres listed");
            var count = page.Requests.Count;
            await select.SelectOptionAsync(genre);
            await page.Until(() => page.Requests.Count > count, "the song asked for in the genre");
            await page.Settled();
        }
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
            response = await page.Page.RunAndWaitForResponseAsync(() => page.Page.Locator("#generate").DispatchEventAsync("click"), IsView);
            await page.Until(() => page.IsGenerateEnabled(), "the next song arriving");
        }
    }

    /// <summary>Does something that makes the song again, and waits for it made and shown: the request it was made by, its last.</summary>
    private static async Task<SongRequest> Asked(SongPage page, Func<Task> act) => (await Remade(page, act)) ?? throw new InvalidOperationException("The song was not asked for.");

    /// <summary>Does something that makes the song again, and waits for it made and shown: the request it was made by, its last, null where the page had its answer kept, as an undo does.</summary>
    private static async Task<SongRequest?> Remade(SongPage page, Func<Task> act)
    {
        var before = (Requests: page.Requests.Count, Shown: await Shown(page));
        await act();
        await page.Until(async () => await Shown(page) > before.Shown, "the song made again and shown");
        await page.Settled();
        return page.Since(before.Requests).LastOrDefault(x => x.Ended == "200");
    }

    /// <summary>The sets a request asked for, each "section choice option appearance", "-" for none.</summary>
    private static string[] Sets(SongRequest request) =>
        request.Body.TryGetProperty("sets", out var sets)
            ? [..sets.EnumerateArray().Select(x => string.Join(' ', x.GetProperty("section").GetInt64(), x.GetProperty("choice").GetString(),
                x.GetProperty("option").ValueKind == JsonValueKind.Null ? "-" : x.GetProperty("option").GetString(),
                x.TryGetProperty("appearance", out var at) ? $"{at.GetProperty("ordinal").GetInt32()}/{at.GetProperty("copy").GetInt32()}" : "-"))]
            : [];

    private static JsonElement Appearance(JsonElement view, int column) => view.GetProperty("appearances")[column];

    private static int Count(JsonElement view) => view.GetProperty("appearances").GetArrayLength();

    private static long Section(JsonElement view, int column) => Appearance(view, column).GetProperty("section").GetInt64();

    private static int[] Columns(JsonElement view, long section) =>
        [..view.GetProperty("appearances").EnumerateArray().Select((x, i) => (x, i)).Where(a => a.x.GetProperty("section").GetInt64() == section).Select(a => a.i)];

    private static string AtOf(JsonElement view, int column) => $"{Appearance(view, column).GetProperty("ordinal").GetInt32()}/{Appearance(view, column).GetProperty("copy").GetInt32()}";

    /// <summary>A value an appearance plays as the view gives it, drawn or used, by its option; null where the view gives none.</summary>
    private static string? Value(JsonElement view, int column, string choice, string which = "used") =>
        Appearance(view, column).GetProperty("values").TryGetProperty(choice, out var value) ? value.GetProperty(which).GetProperty("option").GetString() : null;

    /// <summary>The first column of a section played twice or more of a role, whose first appearance is not the song's first: -1 where none is.</summary>
    private static int Repeated(JsonElement view, string? role = null) =>
        Enumerable.Range(0, Count(view)).FirstOrDefault(c => Columns(view, Section(view, c)) is [var first, _, ..] && first == c && Section(view, c) != Section(view, 0)
                                                             && (role is null || Appearance(view, c).GetProperty("role").GetString() == role), -1);

    private static ILocator Head(SongPage page, int column) => page.Page.Locator(".map-head").Nth(column);

    private static ILocator Cell(SongPage page, string part, int column) => page.Page.Locator($".map-cell[data-part='{part}']").Nth(column);

    private static ILocator Selected(SongPage page) => page.Page.Locator(".map-selected");

    private static ILocator ChangesTab(SongPage page) => page.Page.Locator("#map-changes-tab");

    /// <summary>A row's second line's state, which never says what the song chose: its popover does.</summary>
    private static async Task<string> State(ILocator row)
    {
        var state = await row.Locator(".map-set-state").TextContentAsync() ?? "";
        await Assert.That(state).DoesNotContain("the song chose");
        return state;
    }

    /// <summary>What the song chose, as the row's popover says it and its box and its control read out.</summary>
    private static async Task<string> Chose(ILocator row) => await row.Locator(".map-set-popover .map-set-chose").TextContentAsync() ?? "";

    /// <summary>A cell or a head selected, at This where asked, and its Values unfolded.</summary>
    private static async Task Unfold(SongPage page, ILocator target, string values, bool isThis = false)
    {
        await target.ClickAsync();
        if (isThis) await Selected(page).Locator(".map-reach-option[data-reach='this']").ClickAsync();
        var box = Selected(page).Locator(values);
        if (await box.GetAttributeAsync("open") is null) await box.Locator(":scope > summary").ClickAsync();
        await page.Until(async () => await box.GetAttributeAsync("open") is not null, "the Values unfolded");
    }

    // --- a part's instrument at a cell ----------------------------------------------------------------------------------------

    /// <summary>A chorus played twice or more whose chords part plays its own instrument in its first: its first column; -1 where none is.</summary>
    private static int ChorusChords(JsonElement view) =>
        Repeated(view, "chorus") is var c and >= 0 && Value(view, c, "section.instrument.chords") is not null
                                                     && Appearance(view, c).GetProperty("plays").EnumerateArray().Any(x => x.GetString() == "chords")
            ? c
            : -1;

    [Test]
    public async Task TheChorussChordsPart_SetAnotherInstrument_IsAskedMarkedListedUndone_AndBoxedAtThis()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => ChorusChords(x) >= 0);
        var column = ChorusChords(view);
        var section = Section(view, column);
        var columns = Columns(view, section);
        var drawn = Value(view, column, "section.instrument.chords", "drawn")!;
        var head = page.Page.Locator(".map-row-head[data-part='chords'] .map-instrument");
        var own = await head.TextContentAsync();
        await Unfold(page, Cell(page, "chords", column), ".map-cell-values");
        var row = Selected(page).Locator(".map-instrument-value");
        // not overridden: its box unticked, its line saying nothing, its list showing what the song chose
        await Assert.That(await State(row)).IsEqualTo("");
        await Assert.That(await row.Locator(".map-set-box").IsCheckedAsync()).IsFalse();
        await Assert.That(await row.Locator("select").InputValueAsync()).IsEqualTo(drawn);
        // the role's own listed first, every other instrument after them
        await Assert.That(await row.Locator("optgroup").EvaluateAllAsync<string[]>("xs => xs.map(x => x.label)")).IsEquivalentTo(["Chords instruments", "Other instruments"], CollectionOrdering.Matching);
        // another of the role's own
        var other = (await row.Locator("optgroup").First.Locator("option").EvaluateAllAsync<string[]>("xs => xs.map(x => x.value)")).First(x => x != drawn);
        var name = (await row.Locator($"option[value='{other}']").TextContentAsync())!;

        var request = await Asked(page, () => row.Locator("select").SelectOptionAsync(other));

        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} section.instrument.chords {other} -"]);
        await page.Until(async () => (await State(row)).Contains(", overridden"), "the row overridden");
        await Assert.That(await State(row)).StartsWith($"{name}, overridden");
        await Assert.That(await Chose(row)).StartsWith("The song chose ");
        foreach (var c in columns)
        {
            await Assert.That(await Cell(page, "chords", c).Locator(".map-set-badge").CountAsync()).IsEqualTo(1);
            await Assert.That(await Cell(page, "chords", c).Locator(".map-set-badge[data-boxed='true']").CountAsync()).IsEqualTo(0);
        }
        // the row head keeping the part's own
        await Assert.That(await head.TextContentAsync()).IsEqualTo(own);
        await page.Until(async () => (await page.Status()).Contains($"Chords' instrument in every chorus: {name}, overridden."), "the change said");
        await ChangesTab(page).ClickAsync();
        var line = page.Page.Locator("#map-changes .map-set-row");
        await Assert.That(await line.CountAsync()).IsEqualTo(1);
        await Assert.That(await line.TextContentAsync()).Contains($"Chords' instrument in every chorus: {name}, overridden");

        // undone: unmarked and unlisted
        await Remade(page, () => page.Page.Locator(".map-header .map-undo").ClickAsync());
        foreach (var c in columns) await Assert.That(await Cell(page, "chords", c).Locator(".map-set-badge").CountAsync()).IsEqualTo(0);
        await Assert.That(await ChangesTab(page).TextContentAsync()).IsEqualTo("Changes (0)");

        // at This, the 2nd chorus alone, boxed on its cell
        await page.Page.Locator("#map-selected-tab").ClickAsync();
        var second = columns[1];
        await Unfold(page, Cell(page, "chords", second), ".map-cell-values", isThis: true);
        request = await Asked(page, () => Selected(page).Locator(".map-instrument-value select").SelectOptionAsync(other));
        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} section.instrument.chords {other} {AtOf(view, second)}"]);
        await page.Until(async () => await Cell(page, "chords", second).Locator(".map-set-badge[data-boxed='true']").CountAsync() == 1, "the boxed badge");
        foreach (var c in columns.Where(x => x != second)) await Assert.That(await Cell(page, "chords", c).Locator(".map-set-badge").CountAsync()).IsEqualTo(0);
        await Assert.That(await State(Selected(page).Locator(".map-instrument-value"))).Contains(", this chorus only");
        await Assert.That(page.Errors).IsEmpty();
    }

    // --- a section's meter --------------------------------------------------------------------------------------------------

    [Test]
    public async Task AMeterSetAtThis_IsWrittenForEveryAppearance_AndSaysSo_TheFirstSectionsPointingToTheSongs()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Repeated(x) >= 0);
        // the first section's meter the song's: its control off, pointing to the song's row
        await Unfold(page, Head(page, 0), ".map-section-values");
        var first = Selected(page).Locator(".map-section-value[data-value='section.meter']");
        await Assert.That(await first.Locator("select").IsDisabledAsync()).IsTrue();
        await Assert.That(await first.Locator(".map-song-value").TextContentAsync()).IsEqualTo("Plays in the song's meter: set it at the song");
        // its box off, the note saying why, which describes it
        await Assert.That(await first.Locator(".map-set-box").IsDisabledAsync()).IsTrue();
        var noteId = await first.Locator(".map-song-value").GetAttributeAsync("id");
        await Assert.That(noteId).IsNotNull();
        await Assert.That((await first.Locator(".map-set-box").GetAttributeAsync("aria-describedby"))!.Split(' ')).Contains(noteId!);
        await Assert.That((await first.Locator("select").GetAttributeAsync("aria-describedby"))!.Split(' ')).Contains(noteId!);

        var column = Repeated(view);
        var section = Section(view, column);
        var columns = Columns(view, section);
        var word = SongPage.RoleWord(Appearance(view, column));
        var drawn = Value(view, column, "section.meter", "drawn")!;
        var other = drawn == "3/4" ? "6/8" : "3/4";
        await Unfold(page, Head(page, columns[1]), ".map-section-values", isThis: true);
        var row = Selected(page).Locator(".map-section-value[data-value='section.meter']");
        await Assert.That(await row.Locator(".map-set-label").TextContentAsync()).IsEqualTo($"Meter · every {word} only");

        var request = await Asked(page, () => row.Locator("select").SelectOptionAsync(other));

        // for every appearance, at This too
        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} section.meter {other} -"]);
        await page.Until(async () => (await page.Status()).StartsWith($"Meter in every {word}: {other}, overridden"), "the change said");
        await Assert.That(await page.Status()).Contains($" (it cannot differ between {word}");
        foreach (var c in columns)
        {
            await Assert.That(await Head(page, c).Locator(".map-set-badge").CountAsync()).IsEqualTo(1);
            await Assert.That(await Head(page, c).Locator(".map-set-badge[data-boxed='true']").CountAsync()).IsEqualTo(0);
        }
        // its row at This reading every appearance's set, its box ticked, which unticking takes out
        await page.Until(async () => (await State(row)).StartsWith($"{other}, overridden"), "the row read at This as every appearance's");
        await Assert.That(await Chose(row)).IsEqualTo($"The song chose {drawn}");
        await Assert.That(await row.Locator(".map-set-box").IsCheckedAsync()).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }
}
