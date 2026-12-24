using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     Your takes, made on the map's grid (map.js, takes.js): R rolling a cell or a section's head, [ stepping back through
///     those heard from the answers kept, K keeping a part's original under its section's take, Remove, Undo and Redo; the
///     badges; sections kept added at a song's first take where it has a length target, and Let the sections change; the
///     takes carried by the link; and the message naming the other places a take changed; a section's take of one concern,
///     Chord changes or Who plays, from its block's ⋯, and Keep the chords too (Shift+K); a part's take across the song at its
///     row head, and a take of the drums' fill from the bar it starts in. Each change asks for the song with its takes (the
///     request's <c>takes</c>).
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class TakeTest(Site site)
{
    /// <summary>
    ///     The map of the song on the page opened, a song of three sections at least, and one <paramref name="wanted" /> asks
    ///     for where it is given, its view as the server answered it.
    /// </summary>
    private static async Task<JsonElement> OpenMap(SongPage page, Func<JsonElement, bool>? wanted = null) =>
        (await OpenMapAnswered(page, wanted is null ? null : x => wanted(x.GetProperty("view")))).GetProperty("view");

    /// <summary>The map opened as <see cref="OpenMap" /> opens it, a song one <paramref name="wanted" /> asks for by the server's whole answer, which it gives.</summary>
    private static async Task<JsonElement> OpenMapAnswered(SongPage page, Func<JsonElement, bool>? wanted)
    {
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        for (var tries = 0; ; tries++)
        {
            var answer = (await response.JsonAsync())!.Value.Clone();
            var blocks = answer.GetProperty("view").GetProperty("form").GetProperty("sectionIds").GetArrayLength();
            if ((blocks >= 3 && (wanted is null || wanted(answer))) || tries == 12)
            {
                await page.Until(async () => await page.Page.Locator(".map-blocks .map-block").CountAsync() == blocks, "the map showing the song's sections");
                return answer;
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

    /// <summary>
    ///     The takes a request asked for, each "section part take", the section "song" for a part's across the song, the part "*"
    ///     for the section's every draw; none, empty.
    /// </summary>
    private static string[] Takes(SongRequest request) =>
        request.Body.TryGetProperty("takes", out var takes)
            ? [..takes.EnumerateArray().Select(x =>
                $"{(x.GetProperty("section").ValueKind == JsonValueKind.Null ? "song" : x.GetProperty("section").GetInt64().ToString())} {Of(x)} {x.GetProperty("take").GetInt64()}")]
            : [];

    /// <summary>What a take sent is of: the drums' fill ("fill"), its part, its concern ("chords", "plays"), or "*" for its section's every draw.</summary>
    private static string Of(JsonElement take) =>
        take.TryGetProperty("fill", out var fill) && fill.GetBoolean() ? "fill"
        : take.GetProperty("part").ValueKind != JsonValueKind.Null ? take.GetProperty("part").GetString()!
        : take.TryGetProperty("concern", out var concern) ? concern.GetString()!
        : "*";

    /// <summary>The concerns' takes a request asked for, each "section concern take", and " ordinal" for one appearance's; none, empty.</summary>
    private static string[] Concerns(SongRequest request) =>
        request.Body.TryGetProperty("takes", out var takes)
            ? [..takes.EnumerateArray().Where(x => x.TryGetProperty("concern", out _)).Select(x =>
                $"{x.GetProperty("section").GetInt64()} {x.GetProperty("concern").GetString()} {x.GetProperty("take").GetInt64()}{(x.TryGetProperty("appearance", out var at) ? $" {at.GetProperty("ordinal").GetInt32()}" : "")}")]
            : [];

    /// <summary>The chords lane's chords, in order.</summary>
    private static Task<string> ChordsLane(SongPage page) =>
        page.Page.EvaluateAsync<string>("() => [...document.querySelectorAll('.map-chords .map-chord')].map(x => x.textContent).join(' ')");

    /// <summary>The chords lane's chords, in order, each with where it starts, so that a change of when the chords change counts as one of them.</summary>
    private static Task<string> ChordsTimed(SongPage page) =>
        page.Page.EvaluateAsync<string>("() => [...document.querySelectorAll('.map-chords .map-chord')].map(x => `${x.textContent}@${x.style.left}`).join(' ')");

    /// <summary>A section's every draw of one concern rolled from the ⋯ of its block in a column of the song's order, the song made again by it.</summary>
    private static Task<SongRequest?> FromBlockMenu(SongPage page, int column, string entry) => Remade(page, async () =>
    {
        await Block(page, column).Locator(".map-more").ClickAsync();
        await page.Page.Locator(".map-menu").GetByRole(AriaRole.Menuitem, new() { Name = entry, Exact = true }).ClickAsync();
    });

    /// <summary>The block of a column of the song's order, its tail left out, the lane holding no dropped one.</summary>
    private static ILocator Block(SongPage page, int column) => page.Page.Locator(".map-blocks .map-block").Nth(column);

    private const string ChordChanges = "Another take of the chord changes";

    private const string WhoPlays = "Another take of who plays";

    /// <summary>A section's concern's badge on its head: its state and its text; null for none.</summary>
    private static async Task<string?> ConcernBadge(ILocator head, string concern)
    {
        var badge = head.Locator($".map-concern-badge[data-concern='{concern}']");
        return await badge.CountAsync() == 0 ? null : $"{await badge.GetAttributeAsync("data-state")} {await badge.TextContentAsync()}";
    }

    /// <summary>The chords the chords lane changes to in each column, by where they start under its head.</summary>
    private static Task<string[]> ColumnChords(SongPage page) => page.Page.EvaluateAsync<string[]>(
        """
        () => {
            const chords = [...document.querySelectorAll('.map-chords .map-chord')].map(x => ({ text: x.textContent, left: x.getBoundingClientRect().left }));
            return [...document.querySelectorAll('.map-head')].map(head => {
                const { left, right } = head.getBoundingClientRect();
                return chords.filter(x => x.left >= left - 0.5 && x.left < right - 0.5).map(x => x.text).join(' ');
            });
        }
        """);

    /// <summary>Which parts play in each of some columns, as the grid's cells say.</summary>
    private static Task<string> PlaysIn(SongPage page, int[] columns) => page.Page.EvaluateAsync<string>(
        """
        columns => columns.map(c => [...document.querySelectorAll('.map-grid .map-row:not(.map-heads)')]
            .map(row => row.querySelectorAll('.map-cell')[c]).filter(x => x !== undefined && x.dataset.plays === 'true').map(x => x.dataset.part).join(',')).join(' | ')
        """, columns);

    /// <summary>The columns a section plays in.</summary>
    private static int[] ColumnsOf(JsonElement view, long section) =>
        [..view.GetProperty("appearances").EnumerateArray().Select((x, i) => (Section: x.GetProperty("section").GetInt64(), Column: i)).Where(x => x.Section == section).Select(x => x.Column)];

    /// <summary>The first column whose section plays more than once; -1 where none does.</summary>
    private static int RepeatedColumn(JsonElement view)
    {
        var sections = view.GetProperty("appearances").EnumerateArray().Select(x => x.GetProperty("section").GetInt64()).ToArray();
        return Array.FindIndex(sections, x => sections.Count(y => y == x) > 1);
    }

    /// <summary>A cell that plays and takes takes of its own: its part and its column, the first such.</summary>
    private static async Task<(string Part, int Column)> PlayingCell(SongPage page, string? part = null)
    {
        var found = await page.Page.EvaluateAsync<JsonElement>(
            """
            part => {
                const rows = [...document.querySelectorAll(".map-grid .map-row:not(.map-heads)")];
                for (const row of rows) {
                    const cells = [...row.querySelectorAll(".map-cell")];
                    const at = cells.findIndex(x => x.dataset.plays === "true" && x.dataset.part !== "riffTwin" && (part === null || x.dataset.part === part));
                    if (at >= 0) return { part: cells[at].dataset.part, column: at };
                }
                return null;
            }
            """, part);
        return found.ValueKind == JsonValueKind.Null ? ("", -1) : (found.GetProperty("part").GetString()!, found.GetProperty("column").GetInt32());
    }

    /// <summary>
    ///     Of the columns, the song's tail left out, where a part with dice that plays elsewhere in the song rests, the one most
    ///     parts play in, the first such, rather than a section of a few parts that a song plays so on purpose, such as its
    ///     intro of the chords alone; -1 where none is.
    /// </summary>
    private static int RestingColumn(JsonElement view)
    {
        var blocks = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
        var plays = view.GetProperty("appearances").EnumerateArray().Take(blocks).Select(x => x.GetProperty("plays").EnumerateArray().Select(y => y.GetString()!).ToHashSet()).ToArray();
        var parts = plays.SelectMany(x => x).Where(x => x != "riffTwin").ToHashSet();
        var resting = Enumerable.Range(0, plays.Length).Where(c => plays[c].Count > 0 && !parts.IsSubsetOf(plays[c])).ToArray();
        return resting.Length == 0 ? -1 : resting.MaxBy(c => plays[c].Count);
    }

    /// <summary>A part with dice that plays in a column, the first such by its row; none where none does.</summary>
    private static Task<string?> PlayingIn(SongPage page, int column) => page.Page.EvaluateAsync<string?>(
        """
        column => [...document.querySelectorAll(".map-grid .map-row:not(.map-heads)")]
            .map(row => row.querySelectorAll(".map-cell")[column])
            .find(x => x !== undefined && x.dataset.plays === "true" && x.dataset.part !== "riffTwin")?.dataset.part ?? null
        """, column);

    private static ILocator Cell(SongPage page, string part, int column) => page.Page.Locator($".map-cell[data-part='{part}']").Nth(column);

    private static ILocator Head(SongPage page, int column) => page.Page.Locator(".map-head").Nth(column);

    private static long Section(JsonElement view, int column) => view.GetProperty("appearances")[column].GetProperty("section").GetInt64();

    /// <summary>A cell selected and focused, and a key pressed on it, the song made again by it.</summary>
    private static Task<SongRequest?> Press(SongPage page, ILocator element, string key) => Remade(page, async () =>
    {
        await element.ClickAsync();
        await element.FocusAsync();
        await page.Page.Keyboard.PressAsync(key);
    });

    private static async Task<string?> Badge(ILocator element) =>
        await element.Locator(".map-badge").CountAsync() == 0 ? null : $"{await element.Locator(".map-badge").GetAttributeAsync("data-state")} {await element.Locator(".map-badge").TextContentAsync()}";

    /// <summary>
    ///     The last column of the song's order, its tail left out, whose section played before it in the order: a later
    ///     appearance of a section played more than once; -1 where none is.
    /// </summary>
    private static int LaterAppearance(JsonElement view)
    {
        var blocks = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
        var sections = view.GetProperty("appearances").EnumerateArray().Take(blocks).Select(x => x.GetProperty("section").GetInt64()).ToArray();
        return Array.FindLastIndex(sections, x => Array.IndexOf(sections, x) < Array.LastIndexOf(sections, x));
    }

    [Test]
    public async Task HearIt_OnATakesRowInChanges_PlaysFromItsAppearance()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => LaterAppearance(x) >= 0);
        // a part's take of a later appearance of a section played more than once, which starts well into the song
        var column = LaterAppearance(view);
        var part = (await PlayingIn(page, column))!;
        var cell = Cell(page, part, column);
        await cell.ClickAsync();
        await cell.FocusAsync();
        await page.Page.Keyboard.PressAsync("a");
        var request = await Press(page, cell, "r");
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{Section(view, column)} {part} 1"]);
        await Assert.That(request!.Body.GetProperty("takes")[0].TryGetProperty("appearance", out _)).IsTrue();

        await page.Page.Locator("#map-changes-tab").ClickAsync();
        var start = view.GetProperty("appearances")[column].GetProperty("start").GetDouble();
        await Assert.That(start).IsGreaterThan(4);
        var seconds = view.GetProperty("seconds").GetDouble();
        await page.Playable();
        await page.Page.Locator("#map-changes .map-take-row .map-hear-it").ClickAsync();
        await page.Until(async () => await page.Page.EvaluateAsync<double>("() => Number(getComputedStyle(document.querySelector('.map-lanes')).getPropertyValue('--at') || 0)") * seconds is var at
            && at > 0 && at >= start - 0.3 && at < start + 2, $"playing from {start:0.00} s");
        await page.Page.Locator(".map-header").GetByRole(AriaRole.Button, new() { Name = "Pause", Exact = true }).ClickAsync();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task R_TakesAnotherOfACell_RAgainTheNext_LeftBracketStepsBackFromTheKeptAnswer_AndOriginalRemovesIt()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page);
        var (part, column) = await PlayingCell(page);
        var section = Section(view, column);

        var request = await Press(page, Cell(page, part, column), "r");
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} {part} 1"]);
        await page.Until(async () => await Badge(Cell(page, part, column)) == "own ⚄1", "the badge ⚄1");
        await Assert.That(page.Errors).IsEmpty();
        await Assert.That(await page.Page.Locator(".map-selected").InnerHTMLAsync()).Contains("map-take-state");
        await Assert.That(await page.Status()).StartsWith($"{char.ToUpper(PartName(part)[0])}{PartName(part)[1..]} in ");
        await Assert.That(await page.Page.Locator(".map-selected .map-take-state").TextContentAsync()).IsEqualTo("Take 1");

        request = await Press(page, Cell(page, part, column), "r");
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} {part} 2"]);
        await page.Until(async () => await Badge(Cell(page, part, column)) == "own ⚄2", "the badge ⚄2");

        // back to take 1, which was heard: its answer kept, nothing asked
        request = await Press(page, Cell(page, part, column), "BracketLeft");
        await Assert.That(request).IsNull();
        await page.Until(async () => await Badge(Cell(page, part, column)) == "own ⚄1", "the badge back at ⚄1");

        // and to Original, the song's own, which takes it out
        request = await Press(page, Cell(page, part, column), "BracketLeft");
        if (request is not null) await Assert.That(Takes(request)).IsEmpty();
        await page.Until(async () => await Badge(Cell(page, part, column)) is null, "the badge gone");
        await Assert.That(await page.Page.Locator(".map-selected .map-take-current").TextContentAsync()).IsEqualTo("Original");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task RAtASectionHead_CoversItsCells_AndKOnACellUnderIt_KeepsItsOriginal()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page);
        var (part, column) = await PlayingCell(page);
        var section = Section(view, column);

        var request = await Press(page, Head(page, column), "r");
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} * 1"]);
        await page.Until(async () => await Badge(Head(page, column)) == "own ⚄1", "the head's badge");
        // a part that still plays there, as the section's take draws again which parts play in it
        part = await PlayingIn(page, column) ?? throw new InvalidOperationException($"No part plays in column {column} under the section's take.");
        await Assert.That(await Badge(Cell(page, part, column))).IsEqualTo("covered ⚄1");

        await Cell(page, part, column).ClickAsync();
        await Assert.That(await page.Page.Locator(".map-selected .map-take-state").TextContentAsync()).StartsWith("From the ");
        request = await Press(page, Cell(page, part, column), "k");
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} * 1", $"{section} {part} 0"]);
        await page.Until(async () => await Badge(Cell(page, part, column)) == "kept =", "the badge =");
        await Assert.That(await page.Page.Locator(".map-selected .map-take-state").TextContentAsync()).StartsWith("Original, kept: this part as first made, over what the ");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task Remove_OnACell_TakesItsTakeOut()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var (part, column) = await PlayingCell(page);

        await Press(page, Cell(page, part, column), "r");
        await page.Until(async () => await Badge(Cell(page, part, column)) == "own ⚄1", "the badge ⚄1");
        var request = await Remade(page, () => page.Page.Locator(".map-selected .map-take-remove").ClickAsync());
        if (request is not null) await Assert.That(Takes(request)).IsEmpty();
        await page.Until(async () => await Badge(Cell(page, part, column)) is null, "the badge gone");
        await Assert.That(await page.Status()).StartsWith("Removed the take of ");
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Assert.That(await page.Page.Locator("#map-changes .map-no-changes").CountAsync()).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task UndoAndRedo_StepThroughTheTakes()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var (part, column) = await PlayingCell(page);
        var cell = Cell(page, part, column);

        await Press(page, cell, "r");
        await Press(page, cell, "r");
        await page.Until(async () => await Badge(cell) == "own ⚄2", "take 2");

        await Remade(page, () => page.Page.Keyboard.PressAsync("Control+z"));
        await page.Until(async () => await Badge(cell) == "own ⚄1", "undone to take 1");
        await Assert.That(await page.Status()).StartsWith("Undone: ");
        await Remade(page, () => page.Page.Locator(".map-header .map-undo").ClickAsync());
        await page.Until(async () => await Badge(cell) is null, "undone to the original");
        await Remade(page, () => page.Page.Keyboard.PressAsync("Control+Shift+z"));
        await page.Until(async () => await Badge(cell) == "own ⚄1", "redone to take 1");
        await Remade(page, () => page.Page.Keyboard.PressAsync("Control+y"));
        await page.Until(async () => await Badge(cell) == "own ⚄2", "redone to take 2");
        await Assert.That(await page.Page.Locator(".map-header .map-redo").IsDisabledAsync()).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ASongWithALength_KeepsItsSectionsAtItsFirstTake_AndLetTheSectionsChangeDropsThem()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        // a length given, which every song then leans its plays to
        await page.SetSetting("length", 4);
        await page.Until(() => page.Requests[^1].Body.TryGetProperty("length", out _) && page.Requests[^1].Ended == "200", "the song made with the length");
        await page.Until(() => page.IsGenerateEnabled(), "the song with the length on the page");
        var view = await OpenMap(page);
        await Assert.That(view.GetProperty("hasTarget").GetBoolean()).IsTrue();
        var (part, column) = await PlayingCell(page);

        var request = (await Press(page, Cell(page, part, column), "r"))!;
        await Assert.That(Takes(request)).Count().IsEqualTo(1);
        // sections kept: the form as drawn, with no order, and the plays' lean
        await Assert.That(request.Body.GetProperty("form").TryGetProperty("order", out _)).IsFalse();
        await Assert.That(request.Body.GetProperty("playsLean").ValueKind).IsEqualTo(JsonValueKind.Number);
        await Assert.That(await page.Status()).Contains("The song's length now follows its sections.");
        await Assert.That(await page.Page.Locator(".map-chip-value").Last.TextContentAsync()).EndsWith("· sections kept");
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        var kept = page.Page.Locator("#map-changes .map-sections-kept");
        await Assert.That(await kept.TextContentAsync()).StartsWith("Sections kept: the song's length follows its sections");
        // shown, not counted
        await Assert.That(await page.Page.Locator("#map-changes-tab").TextContentAsync()).IsEqualTo("Changes (1)");

        request = await Remade(page, () => kept.GetByRole(AriaRole.Button, new() { Name = "Let the sections change" }).ClickAsync());
        if (request is not null)
        {
            await Assert.That(request.Body.TryGetProperty("form", out _)).IsFalse();
            await Assert.That(Takes(request)).Count().IsEqualTo(1);
        }
        await Assert.That(await page.Page.Locator("#map-changes .map-sections-kept").CountAsync()).IsEqualTo(0);
        await Assert.That(await page.Page.Locator("#map-changes .map-keep-sections").CountAsync()).IsEqualTo(1);
        await Assert.That(await page.Status()).StartsWith("The sections may change now");

        // and another take leaves them as you let them
        request = await Press(page, Cell(page, part, column), "r");
        await Assert.That(request!.Body.TryGetProperty("form", out _)).IsFalse();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheLink_CarriesTheTakes_AndOpensWithThem()
    {
        await using var page = await SongPage.Open(site);
        await page.Page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await OpenMap(page);
        var seed = await page.Seed();
        var (part, column) = await PlayingCell(page);
        var taken = Takes((await Press(page, Cell(page, part, column), "r"))!);

        await page.CloseMap();
        await page.Page.Locator("#share").ClickAsync();
        await page.Until(async () => await page.Page.Locator("#share-label").TextContentAsync() == "Copied", "the link copied");
        var copied = await page.Page.EvaluateAsync<string>("() => navigator.clipboard.readText()");
        await Assert.That(copied).Contains("edits=");

        await using var opened = await SongPage.Open(site, SongPage.PathOf(copied));
        await opened.FirstSong();
        await opened.Until(async () => (await opened.Status()).StartsWith("An edited song: 1 change."), "the edited link said");
        await Assert.That(Takes(opened.Requests.First(x => x.Ended == "200"))).IsEquivalentTo(taken);
        await Assert.That(await opened.Seed()).IsEqualTo($"{seed} ✎");

        await opened.Page.Locator("#status-actions").GetByRole(AriaRole.Button, new() { Name = "Map & edit", Exact = true }).ClickAsync();
        await opened.Until(async () => await opened.Page.Locator("#map-changes .map-take-row").CountAsync() == 1, "the take listed");
        await Assert.That(await opened.Page.Locator("#map-changes .map-take-row").TextContentAsync()).Contains(": take 1");
        await opened.Until(async () => await Badge(Cell(opened, part, column)) == "own ⚄1", "the badge on the opened song");
        await Assert.That(page.Errors).IsEmpty();
        await Assert.That(opened.Errors).IsEmpty();
    }

    [Test]
    public async Task ATakesMessage_NamesItsTarget_AndTheOtherPlacesItChanged()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var (part, column) = await PlayingCell(page, "drum");
        if (column < 0) (part, column) = await PlayingCell(page);
        var name = PartName(part);
        var said = new Regex($@"^{Regex.Escape(char.ToUpper(name[0]) + name[1..])} in (every |the )\S+: take (\d+)( plays the same notes)?\.( (\d+) other places? changed(: (?<named>[^.]+))?\.)?");

        // up to three takes, until one changes another place, which the message names and the grid marks
        for (var take = 1; take <= 3; take++)
        {
            await Press(page, Cell(page, part, column), "r");
            var status = await page.Status();
            var match = said.Match(status);
            await Assert.That(match.Success).IsTrue().Because(status);
            await Assert.That(match.Groups[2].Value).IsEqualTo(take.ToString());
            if (!match.Groups[4].Success) continue;
            var others = int.Parse(match.Groups[5].Value);
            // each place named is a part in a section, a cell marked changed that is not the take's own
            if (match.Groups["named"].Success)
                await Assert.That(match.Groups["named"].Value.Split(", ")).Count().IsEqualTo(others);
            var marked = await page.Page.Locator($".map-cell.is-changed:not([data-part='{part}'])").CountAsync()
                + await page.Page.Locator($".map-cell.is-changed[data-part='{part}']").CountAsync();
            await Assert.That(marked).IsGreaterThanOrEqualTo(others);
            break;
        }
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheDiesChordChanges_RollsTheSectionsChordsOnly_WithItsRowBadgeChangesRowAndUndo()
    {
        await using var page = await SongPage.Open(site);
        // a section that is not the first, which others may loop, so that the chords of the others stay as they were
        var view = await OpenMap(page, x => x.GetProperty("appearances").EnumerateArray().Take(x.GetProperty("form").GetProperty("sectionIds").GetArrayLength())
            .Any(y => y.GetProperty("section").GetInt64() != Section(x, 0)));
        var appearances = view.GetProperty("appearances").GetArrayLength();
        var byColumn = await ColumnChords(page);
        // of those, the song's tail left out, the one changing chords most often, whose chord changes a take draws otherwise most surely
        var blocks = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
        var column = Enumerable.Range(0, blocks).Where(c => Section(view, c) != Section(view, 0))
            .MaxBy(c => byColumn[c].Split(' ', StringSplitOptions.RemoveEmptyEntries).Length);
        var section = Section(view, column);
        var columns = ColumnsOf(view, section);
        // the columns of other sections, but those beside this one's: the one before turns towards its first chord (a dominant
        // into it), and the one after may start on its last
        var others = Enumerable.Range(0, appearances).Where(c => Section(view, c) != section && !columns.Contains(c - 1) && !columns.Contains(c + 1)).ToArray();
        // the chords with where each starts, as a take may draw the same chords at other times, or only their scales, which
        // the lane does not name
        var chords = await ChordsTimed(page);

        // a chord changes take, rolled again where the chords happen to come out the same
        var request = await FromBlockMenu(page, column, ChordChanges);
        await Assert.That(Concerns(request!)).IsEquivalentTo([$"{section} chords 1"]);
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} chords 1"]);
        for (var take = 2; take <= 6 && await ChordsTimed(page) == chords; take++)
        {
            request = await FromBlockMenu(page, column, ChordChanges);
            await Assert.That(Concerns(request!)).IsEquivalentTo([$"{section} chords {take}"]);
        }
        await Assert.That(await ChordsTimed(page)).IsNotEqualTo(chords);
        // the section's chords only: every other section's as they were
        var after = await ColumnChords(page);
        await Assert.That(after.Length).IsEqualTo(byColumn.Length);
        foreach (var c in others) await Assert.That(after[c]).IsEqualTo(byColumn[c]).Because($"column {c}, the take's in {string.Join(", ", columns)}");
        var taken = Concerns(request!).Single().Split(' ')[2];

        await page.Until(async () => await ConcernBadge(Head(page, column), "chords") == $"own C⚄{taken}", "the head's chord changes badge");
        await Assert.That(await Head(page, column).Locator(".map-badge:not(.map-concern-badge)").CountAsync()).IsEqualTo(0);
        var row = page.Page.Locator(".map-selected .map-concern-take[data-concern='chords'] .map-take-state");
        await Assert.That(await row.TextContentAsync()).StartsWith("Chord changes in ");
        await Assert.That(await row.TextContentAsync()).Contains($": take {taken}");
        await Assert.That(await page.Status()).StartsWith("Chord changes in ");
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Assert.That(await page.Page.Locator("#map-changes .map-take-row").CountAsync()).IsEqualTo(1);
        await Assert.That(await page.Page.Locator("#map-changes .map-take-row").TextContentAsync()).Contains($": take {taken}");
        await Assert.That(await page.Page.Locator("#map-changes .map-take-row").TextContentAsync()).StartsWith("Chord changes in ");

        // undone back to the take before it, or the song's own chords
        request = await Remade(page, () => page.Page.Keyboard.PressAsync("Control+z"));
        var before = int.Parse(taken) - 1;
        await page.Until(async () => await ConcernBadge(Head(page, column), "chords") == (before == 0 ? null : $"own C⚄{before}"), "the chord changes take undone");
        if (before == 0)
        {
            if (request is not null) await Assert.That(Concerns(request)).IsEmpty();
            await Assert.That(await ChordsTimed(page)).IsEqualTo(chords);
        }
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheDiesWhoPlays_RollsWhichPartsPlayInTheSection_WithItsRowBadgeAndChangesRow()
    {
        await using var page = await SongPage.Open(site);
        // a section some part of the song rests in, as a song whose every section has every part playing may draw them all
        // again in every take
        var view = await OpenMap(page, x => RestingColumn(x) >= 0);
        var column = RestingColumn(view);
        var part = await PlayingIn(page, column) ?? throw new InvalidOperationException($"No part plays in column {column}.");
        var section = Section(view, column);
        var columns = ColumnsOf(view, section);
        var plays = await PlaysIn(page, columns);

        // from the block's ⋯: its section's who plays, rolled again where the same parts happen to play
        var request = await FromBlockMenu(page, column, WhoPlays);
        await Assert.That(Concerns(request!)).IsEquivalentTo([$"{section} plays 1"]);
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} plays 1"]);
        var take = 1;
        for (; take < 6 && await PlaysIn(page, columns) == plays; take++)
        {
            request = await FromBlockMenu(page, column, WhoPlays);
            await Assert.That(Concerns(request!)).IsEquivalentTo([$"{section} plays {take + 1}"]);
        }
        Console.WriteLine($"Who plays: {plays} -> {await PlaysIn(page, columns)} at take {take}");
        await Assert.That(await PlaysIn(page, columns)).IsNotEqualTo(plays);
        await page.Until(async () => await ConcernBadge(Head(page, column), "plays") == $"own W⚄{take}", "the head's who plays badge");
        await Assert.That(await page.Status()).StartsWith("Who plays in ");
        // at the section's head, as the part of the cell rolled from may rest there now
        await Head(page, column).ClickAsync();
        await Assert.That(await page.Page.Locator(".map-selected .map-concern-take[data-concern='plays'] .map-take-state").TextContentAsync()).StartsWith("Who plays in ");
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Assert.That(await page.Page.Locator("#map-changes .map-take-row").TextContentAsync()).StartsWith("Who plays in ");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task RemoveAtAColumnHead_TakesTheSectionsTakeAndItsConcernsTakes_InOneChange()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page);
        var (_, column) = await PlayingCell(page);
        var section = Section(view, column);
        await Press(page, Head(page, column), "r");
        var request = await FromBlockMenu(page, column, WhoPlays);
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} * 1", $"{section} plays 1"]);

        request = await Press(page, Head(page, column), "Delete");
        if (request is not null) await Assert.That(Takes(request)).IsEmpty();
        await page.Until(async () => await Head(page, column).Locator(".map-badge").CountAsync() == 0, "the head's badges gone");
        await Assert.That(await page.Status()).StartsWith("Removed the take of ");
        await Assert.That(await page.Status()).Contains(" and its who plays take");
        // one change: one undo brings both back
        request = await Remade(page, () => page.Page.Keyboard.PressAsync("Control+z"));
        if (request is not null) await Assert.That(Takes(request)).IsEquivalentTo([$"{section} * 1", $"{section} plays 1"]);
        await page.Until(async () => await ConcernBadge(Head(page, column), "plays") == "own W⚄1", "the who plays badge back");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AConcernsTakeAtThis_IsOfItsAppearanceAlone_AndUseInEveryMovesIt()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => RepeatedColumn(x) >= 0);
        var column = RepeatedColumn(view);
        var section = Section(view, column);
        var ordinal = view.GetProperty("appearances")[column].GetProperty("ordinal").GetInt32();

        await Head(page, column).ClickAsync();
        await Head(page, column).FocusAsync();
        await page.Page.Keyboard.PressAsync("a");
        await page.Until(async () => await page.Page.Locator(".map-selected .map-reach-option[data-reach='this']").GetAttributeAsync("aria-pressed") == "true", "the switch at This");
        var request = await FromBlockMenu(page, column, ChordChanges);
        await Assert.That(Concerns(request!)).IsEquivalentTo([$"{section} chords 1 {ordinal}"]);
        await page.Until(async () => await ConcernBadge(Head(page, column), "chords") == "own C⚄1", "the boxed badge");
        await Assert.That(await Head(page, column).Locator(".map-concern-badge").GetAttributeAsync("data-boxed")).IsEqualTo("true");
        // the section's other appearances have none
        foreach (var other in ColumnsOf(view, section).Where(x => x != column)) await Assert.That(await ConcernBadge(Head(page, other), "chords")).IsNull();
        var line = page.Page.Locator(".map-selected .map-concern-take[data-concern='chords']");
        await Assert.That(await line.Locator(".map-take-state").TextContentAsync()).Contains(" only");

        request = await Remade(page, () => line.Locator(".map-use-every").ClickAsync());
        await Assert.That(Concerns(request!)).IsEquivalentTo([$"{section} chords 1"]);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheLink_CarriesAConcernsTake_AndOpensWithIt()
    {
        await using var page = await SongPage.Open(site);
        await page.Page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await OpenMap(page);
        var (_, column) = await PlayingCell(page);
        var taken = Concerns((await FromBlockMenu(page, column, ChordChanges))!);
        await Assert.That(taken).Count().IsEqualTo(1);

        await page.CloseMap();
        await page.Page.Locator("#share").ClickAsync();
        await page.Until(async () => await page.Page.Locator("#share-label").TextContentAsync() == "Copied", "the link copied");
        var copied = await page.Page.EvaluateAsync<string>("() => navigator.clipboard.readText()");

        await using var opened = await SongPage.Open(site, SongPage.PathOf(copied));
        await opened.FirstSong();
        await opened.Until(async () => (await opened.Status()).StartsWith("An edited song: 1 change."), "the edited link said");
        await Assert.That(Concerns(opened.Requests.First(x => x.Ended == "200"))).IsEquivalentTo(taken);
        await opened.Page.Locator("#status-actions").GetByRole(AriaRole.Button, new() { Name = "Map & edit", Exact = true }).ClickAsync();
        await opened.Until(async () => await opened.Page.Locator("#map-changes .map-take-row").CountAsync() == 1, "the take listed");
        await Assert.That(await opened.Page.Locator("#map-changes .map-take-row").TextContentAsync()).StartsWith("Chord changes in ");
        await opened.Until(async () => await ConcernBadge(Head(opened, column), "chords") == "own C⚄1", "the badge on the opened song");
        await Assert.That(page.Errors).IsEmpty();
        await Assert.That(opened.Errors).IsEmpty();
    }

    [Test]
    public async Task ABlocksMenu_OpensByMouseEnterContextMenuAndShiftF10_AndRollsItsSectionsConcerns_TheirLinesShownThen()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page);
        var (_, column) = await PlayingCell(page);
        var section = Section(view, column);
        var menu = page.Page.Locator(".map-menu");
        // the inspector offers no order action and no concern's line before it has a take
        await Block(page, column).ClickAsync();
        await Assert.That(await page.Page.Locator(".map-selected").GetByRole(AriaRole.Button, new() { Name = "Drop" }).CountAsync()).IsEqualTo(0);
        await Assert.That(await page.Page.Locator(".map-selected .map-concern-take").CountAsync()).IsEqualTo(0);

        // a right click, Enter, the ContextMenu key and Shift+F10 each open the block's ⋯, Escape back on the block
        var items = new[] { "Play from here", "Move earlier", "Move later", "Drop", ChordChanges, WhoPlays };
        await Block(page, column).ClickAsync(new() { Button = MouseButton.Right });
        foreach (var key in new[] { "", "Enter", "ContextMenu", "Shift+F10" })
        {
            if (key != "")
            {
                await Block(page, column).FocusAsync();
                await page.Page.Keyboard.PressAsync(key);
            }
            await page.Until(() => menu.IsVisibleAsync(), $"the menu opened by {(key == "" ? "a right click" : key)}");
            var named = await menu.GetByRole(AriaRole.Menuitem).AllTextContentsAsync();
            foreach (var item in items) await Assert.That(named).Contains(item);
            await page.Page.Keyboard.PressAsync("Escape");
            await Assert.That(await menu.CountAsync()).IsEqualTo(0);
            await Assert.That(await Block(page, column).EvaluateAsync<bool>("x => x === document.activeElement")).IsTrue();
        }

        // its who plays rolled from the menu Shift+F10 opens, the block selected, its line shown now
        var request = await Remade(page, async () =>
        {
            await Block(page, column).FocusAsync();
            await page.Page.Keyboard.PressAsync("Shift+F10");
            await menu.GetByRole(AriaRole.Menuitem, new() { Name = WhoPlays, Exact = true }).ClickAsync();
        });
        await Assert.That(Concerns(request!)).IsEquivalentTo([$"{section} plays 1"]);
        await page.Until(async () => await page.Page.Locator(".map-selected .map-concern-take[data-concern='plays']").CountAsync() == 1, "the who plays line shown");
        await Assert.That(await page.Page.Locator(".map-selected .map-concern-take[data-concern='plays'] .map-take-state").TextContentAsync()).StartsWith("Who plays in ");
        // and its chord changes by Enter's
        request = await Remade(page, async () =>
        {
            await Block(page, column).FocusAsync();
            await page.Page.Keyboard.PressAsync("Enter");
            await menu.GetByRole(AriaRole.Menuitem, new() { Name = ChordChanges, Exact = true }).ClickAsync();
        });
        await Assert.That(Concerns(request!)).IsEquivalentTo([$"{section} plays 1", $"{section} chords 1"]);
        await page.Until(async () => await page.Page.Locator(".map-selected .map-concern-take[data-concern='chords']").CountAsync() == 1, "the chord changes line shown");

        // a right click on a block of another section, not selected, selects it, and its menu's take is that section's
        var other = Enumerable.Range(0, view.GetProperty("appearances").GetArrayLength()).First(c => Section(view, c) != section);
        var otherSection = Section(view, other);
        await Assert.That(await Block(page, other).GetAttributeAsync("class")).DoesNotContain("is-selected");
        request = await Remade(page, async () =>
        {
            await Block(page, other).ClickAsync(new() { Button = MouseButton.Right });
            await page.Until(async () => (await Block(page, other).GetAttributeAsync("class") ?? "").Contains("is-selected"), "the block right-clicked selected");
            await menu.GetByRole(AriaRole.Menuitem, new() { Name = WhoPlays, Exact = true }).ClickAsync();
        });
        await Assert.That(Concerns(request!)).IsEquivalentTo([$"{section} plays 1", $"{section} chords 1", $"{otherSection} plays 1"]);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task APartsTakeOfASection_ALinkHolds_IsShownAtItsCellAndInChanges_WithRemove()
    {
        await using var page = await SongPage.Open(site);
        await page.Page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        var view = await OpenMap(page);
        var (part, column) = await PlayingCell(page);
        var section = Section(view, column);
        var role = view.GetProperty("appearances")[column].GetProperty("role").GetString();
        await page.CloseMap();
        await page.Page.Locator("#share").ClickAsync();
        await page.Until(async () => await page.Page.Locator("#share-label").TextContentAsync() == "Copied", "the link copied");
        var copied = new Uri(await page.Page.EvaluateAsync<string>("() => navigator.clipboard.readText()"));
        var edits = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($$"""{"takes":[{"section":{{section}},"part":"{{part}}","take":1,"role":"{{role}}"}]}"""))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var query = System.Web.HttpUtility.ParseQueryString(copied.Query);
        query["edits"] = edits;

        await using var opened = await SongPage.Open(site, $"{copied.AbsolutePath}?{query}");
        await opened.FirstSong();
        await opened.Until(async () => (await opened.Status()).StartsWith("An edited song: 1 change."), "the edited link said");
        await Assert.That(Takes(opened.Requests.First(x => x.Ended == "200"))).IsEquivalentTo([$"{section} {part} 1"]);
        await opened.Page.Locator("#status-actions").GetByRole(AriaRole.Button, new() { Name = "Map & edit", Exact = true }).ClickAsync();
        // in Changes with its ✕
        var line = opened.Page.Locator("#map-changes .map-take-row");
        await opened.Until(async () => await line.CountAsync() == 1, "the take listed");
        await Assert.That(await line.TextContentAsync()).StartsWith($"{PartName(part)[..1].ToUpperInvariant()}{PartName(part)[1..]} in ");
        await Assert.That(await line.TextContentAsync()).Contains(": take 1");
        await Assert.That(await line.Locator(".map-remove").CountAsync()).IsEqualTo(1);
        // at its cell, its badge and its take line with Remove, which takes it out
        await opened.Until(async () => await Badge(Cell(opened, part, column)) == "own ⚄1", "the cell's badge");
        await line.Locator(".map-take-target").ClickAsync();
        await opened.Until(async () => (await Cell(opened, part, column).GetAttributeAsync("class") ?? "").Contains("is-selected"), "the cell selected from Changes");
        await Assert.That(await opened.Page.Locator(".map-selected .map-take > .map-take-state").First.TextContentAsync()).IsEqualTo("Take 1");
        var request = await Remade(opened, () => opened.Page.Locator(".map-selected .map-take > .map-take-controls .map-take-remove").First.ClickAsync());
        if (request is not null) await Assert.That(Takes(request)).IsEmpty();
        await opened.Until(async () => await Badge(Cell(opened, part, column)) is null, "the badge gone");
        await Assert.That(await opened.Page.Locator("#map-changes-tab").TextContentAsync()).IsEqualTo("Changes (0)");
        await Assert.That(page.Errors).IsEmpty();
        await Assert.That(opened.Errors).IsEmpty();
    }

    /// <summary>The map opened, its section's take rolled at a column with a part playing in it: the section, the column, a part that plays there under the take, the melody where it does, and the chords before the take.</summary>
    private static async Task<(long Section, int Column, string Part, string Chords)> RolledSection(SongPage page)
    {
        var view = await OpenMap(page);
        var (_, column) = await PlayingCell(page, "melody");
        if (column < 0) (_, column) = await PlayingCell(page);
        var chords = await ChordsLane(page);
        await Press(page, Head(page, column), "r");
        var melody = Cell(page, "melody", column);
        var part = await melody.CountAsync() > 0 && await melody.GetAttributeAsync("data-plays") == "true" ? "melody"
            : await PlayingIn(page, column) ?? throw new InvalidOperationException($"No part plays in column {column} under the section's take.");
        return (Section(view, column), column, part, chords);
    }

    [Test]
    public async Task ShiftK_UnderTheSectionsTake_KeepsThePartAndTheChords_AsOneChange()
    {
        await using var page = await SongPage.Open(site);
        // F2: roll the chorus, then Shift+K on a part in it, the melody where it plays
        var (section, column, part, chords) = await RolledSection(page);
        var rolled = await ChordsLane(page);
        var request = await Press(page, Cell(page, part, column), "Shift+K");
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} * 1", $"{section} chords 0", $"{section} {part} 0"]);
        // the take 0 alone, no set of the section's harmony beside it (it keeps nothing more: KeepChordsReportTest)
        await Assert.That(request!.Body.TryGetProperty("sets", out var sets) ? sets.GetArrayLength() : 0).IsEqualTo(0);
        await page.Until(async () => await Badge(Cell(page, part, column)) == "kept =", "the badge =");
        await Assert.That(await ConcernBadge(Head(page, column), "chords")).IsEqualTo("kept C=");
        // the section's own badge whole on its head beside the concern's
        var (head, own) = (await Head(page, column).BoundingBoxAsync(), await Head(page, column).Locator(".map-badge:not(.map-concern-badge)").BoundingBoxAsync());
        await Assert.That(own!.X).IsGreaterThanOrEqualTo(head!.X);
        await Assert.That(own.X + own.Width).IsLessThanOrEqualTo(head.X + head.Width);
        await Assert.That(await page.Page.Locator(".map-selected .map-take-state").First.TextContentAsync())
            .EndsWith("· chords kept; the new style may still change them");
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        // the section's take, and the two the keep wrote
        await Assert.That(await page.Page.Locator("#map-changes .map-take-row").CountAsync()).IsEqualTo(3);
        await Assert.That(await page.Page.Locator("#map-changes-tab").TextContentAsync()).IsEqualTo("Changes (3)");

        // one undo takes both out, and a redo puts them back
        await Remade(page, () => page.Page.Keyboard.PressAsync("Control+z"));
        await page.Until(async () => await page.Page.Locator("#map-changes-tab").TextContentAsync() == "Changes (1)", "both kept undone");
        await Assert.That(await ConcernBadge(Head(page, column), "chords")).IsNull();
        await Assert.That(await Badge(Cell(page, part, column))).IsEqualTo("covered ⚄1");
        await Remade(page, () => page.Page.Keyboard.PressAsync("Control+Shift+z"));
        await page.Until(async () => await page.Page.Locator("#map-changes-tab").TextContentAsync() == "Changes (3)", "both kept redone");

        // the chords as before the roll, but for the few the take's new style may still change, the lane naming each chord by
        // the part that plays it: a power chord's shape, a span no part plays (0 to 12 chords of 40 to 269 in 24 songs; the
        // roll alone changed 2 to 77 of them)
        var kept = await ChordsLane(page);
        var changed = Distance(kept, chords);
        Console.WriteLine($"Chords changed by the roll: {Distance(rolled, chords)}, kept with the chords: {changed}, of {chords.Split(' ').Length}");
        await Assert.That(changed).IsLessThanOrEqualTo(Math.Max(8, chords.Split(' ').Length / 6)).Because($"{chords} | {kept}");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ShiftK_OnAPartWithItsOwnTake_KeepsTheChordsAlone()
    {
        await using var page = await SongPage.Open(site);
        var (section, column, part, _) = await RolledSection(page);
        await Press(page, Cell(page, part, column), "r");
        await page.Until(async () => await Badge(Cell(page, part, column)) == "own ⚄1", "the part's own take");

        var request = await Press(page, Cell(page, part, column), "Shift+K");
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} * 1", $"{section} chords 0", $"{section} {part} 1"]);
        await Assert.That(await page.Status()).StartsWith("Chord changes in ");
        await Assert.That(await Badge(Cell(page, part, column))).IsEqualTo("own ⚄1");
        await page.Until(async () => await ConcernBadge(Head(page, column), "chords") == "kept C=", "the chords kept");
        // and its button no more, the chords kept
        await Assert.That(await page.Page.Locator(".map-selected .map-take-keep-chords").CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ShiftK_AtAHeadUnderItsOwnTake_KeepsTheChordsAlone()
    {
        await using var page = await SongPage.Open(site);
        var (section, column, _, _) = await RolledSection(page);
        var request = await Press(page, Head(page, column), "Shift+K");
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} * 1", $"{section} chords 0"]);
        await Assert.That(await page.Status()).StartsWith("Chord changes in ");
        await page.Until(async () => await ConcernBadge(Head(page, column), "chords") == "kept C=", "the chords kept");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheKeepTheChordsTooButton_KeepsThePartAndTheChords()
    {
        await using var page = await SongPage.Open(site);
        var (section, column, part, _) = await RolledSection(page);
        await Cell(page, part, column).ClickAsync();
        var button = page.Page.Locator(".map-selected .map-take-keep-chords");
        await Assert.That(await button.TextContentAsync()).IsEqualTo("Keep the chords too");
        await Assert.That(await button.GetAttributeAsync("aria-keyshortcuts")).IsEqualTo("Shift+K");
        var request = await Remade(page, () => button.ClickAsync());
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} * 1", $"{section} chords 0", $"{section} {part} 0"]);
        await page.Until(async () => await Badge(Cell(page, part, column)) == "kept =", "the badge =");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ShiftK_WhereNothingCoversIt_SaysSo()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var (part, column) = await PlayingCell(page);
        var cell = Cell(page, part, column);
        await cell.ClickAsync();
        await cell.FocusAsync();
        var before = page.Requests.Count;
        await page.Page.Keyboard.PressAsync("Shift+K");
        await page.Until(async () => await page.Status() == "Nothing covers it: it plays as the song made it", "said");
        await Assert.That(page.Requests.Count).IsEqualTo(before);
        await Assert.That(await Badge(cell)).IsNull();
        await Assert.That(await page.Page.Locator(".map-selected .map-take-keep-chords").CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>Whether the drums play in some appearance of a song's view.</summary>
    private static bool HasDrums(JsonElement view) =>
        view.GetProperty("appearances").EnumerateArray().Any(x => x.GetProperty("plays").EnumerateArray().Any(y => y.GetString() == "drum"));

    private static ILocator RowHead(SongPage page, string part) => page.Page.Locator($".map-row-head[data-part='{part}']");

    /// <summary>A row head selected and focused, and a key pressed on it, the song made again by it.</summary>
    private static Task<SongRequest?> PressRow(SongPage page, string part, string key) => Press(page, RowHead(page, part), key);

    [Test]
    public async Task RAtTheDrumsRowHead_BadgesItAndItsCells_AndAsksForATakeOfNoSection()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page, HasDrums);
        var (_, column) = await PlayingCell(page, "drum");

        var request = await PressRow(page, "drum", "r");
        await Assert.That(Takes(request!)).IsEquivalentTo(["song drum 1"]);
        var sent = request!.Body.GetProperty("takes")[0];
        await Assert.That(sent.TryGetProperty("appearance", out _)).IsFalse();
        await page.Until(async () => await Badge(RowHead(page, "drum")) == "own ⚄1", "the row head's badge");
        // its cells where the drums play, unfilled
        column = (await PlayingCell(page, "drum")).Column;
        await Assert.That(await Badge(Cell(page, "drum", column))).IsEqualTo("covered ⚄1");
        await Assert.That(await page.Status()).StartsWith("Drums across the song: take 1");
        await Assert.That(await page.Page.Locator(".map-selected .map-take-state").TextContentAsync()).IsEqualTo("Take 1");
        // a part across the song has no switch
        await Assert.That(await page.Page.Locator(".map-selected .map-reach").CountAsync()).IsEqualTo(0);
        await Cell(page, "drum", column).ClickAsync();
        await Assert.That(await page.Page.Locator(".map-selected .map-take-state").TextContentAsync()).StartsWith("From the song's drums take 1");
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Assert.That(await page.Page.Locator("#map-changes .map-take-row").TextContentAsync()).StartsWith("Drums across the song: take 1");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task KOnADrumsCellUnderTheSongsDrumsTake_KeepsThatSectionsDrums()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, HasDrums);
        await PressRow(page, "drum", "r");
        var (_, column) = await PlayingCell(page, "drum");
        var section = Section(view, column);

        // F2.7: the song's drums rolled, the chorus's kept
        var request = await Press(page, Cell(page, "drum", column), "k");
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} drum 0", "song drum 1"]);
        await page.Until(async () => await Badge(Cell(page, "drum", column)) == "kept =", "the badge =");
        await Assert.That(await page.Page.Locator(".map-selected .map-take-state").TextContentAsync()).StartsWith("Original, kept: plays as the song made it here");
        // and the row head says which sections keep theirs
        await RowHead(page, "drum").ClickAsync();
        await Assert.That(await page.Page.Locator(".map-selected .map-take-state").TextContentAsync()).Contains(" keeps its original");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ASectionsTakeOverTheSongsDrumsTake_ShowsFromTheSectionsTakeOnItsCell()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page, HasDrums);
        await PressRow(page, "drum", "r");
        var (_, column) = await PlayingCell(page, "drum");
        await Press(page, Head(page, column), "r");
        // the drums there still, as the section's take draws again which parts play in it
        for (var take = 2; take <= 4 && await Cell(page, "drum", column).GetAttributeAsync("data-plays") != "true"; take++) await Press(page, Head(page, column), "r");
        await Assert.That(await Cell(page, "drum", column).GetAttributeAsync("data-plays")).IsEqualTo("true");

        await page.Until(async () => (await Badge(Cell(page, "drum", column)))?.StartsWith("covered ") == true, "the cell's unfilled badge");
        await Cell(page, "drum", column).ClickAsync();
        var state = await page.Page.Locator(".map-selected .map-take-state").TextContentAsync();
        await Assert.That(state).StartsWith("From the ");
        await Assert.That(state).DoesNotStartWith("From the song's");
        await RowHead(page, "drum").ClickAsync();
        await Assert.That(await page.Page.Locator(".map-selected .map-take-state").TextContentAsync()).Contains(" keeps take ");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task RemoveAtTheRowHead_TakesThePartsTakeOut_AndUndoBringsItBack()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page, HasDrums);
        await PressRow(page, "drum", "r");
        await page.Until(async () => await Badge(RowHead(page, "drum")) == "own ⚄1", "the row head's badge");

        // the song as it was, and then the take, each heard already: their answers kept, nothing asked
        var request = await PressRow(page, "drum", "Delete");
        await Assert.That(request).IsNull();
        await page.Until(async () => await Badge(RowHead(page, "drum")) is null, "the badge gone");
        await Assert.That(await page.Status()).StartsWith("Removed the take of drums across the song.");
        request = await Remade(page, () => page.Page.Keyboard.PressAsync("Control+z"));
        await Assert.That(request).IsNull();
        await page.Until(async () => await Badge(RowHead(page, "drum")) == "own ⚄1", "the badge back");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     A fill the drums play into an appearance: the column it leads into, the column before it, which it starts in, that
    ///     column's last bar, from 0, where the fill is whatever its length, and the bar it starts in now.
    /// </summary>
    private sealed record FillPlace(int Into, int From, int Bar, int Start);

    /// <summary>
    ///     The first fill into an appearance the view gives, from a column of another section the drums play in into one they play
    ///     in; where <paramref name="isRepeated" /> asks, into a section that plays more than once from one that plays once;
    ///     none where none is.
    /// </summary>
    private static FillPlace? FillIn(JsonElement view, bool isRepeated = false)
    {
        var appearances = view.GetProperty("appearances").EnumerateArray().ToArray();
        for (var into = 0; into < appearances.Length; into++)
        {
            if (!appearances[into].TryGetProperty("fill", out var fill) || fill.ValueKind == JsonValueKind.Null) continue;
            var start = fill.GetProperty("bar").GetInt32();
            var last = appearances[into].GetProperty("firstBar").GetInt32() - 1;
            int ColumnOf(int bar) => Array.FindIndex(appearances, x => bar >= x.GetProperty("firstBar").GetInt32() && bar < x.GetProperty("firstBar").GetInt32() + x.GetProperty("barCount").GetInt32());
            var from = ColumnOf(last);
            if (from < 0 || ColumnOf(start) != from || !new[] { from, into }.All(c => appearances[c].GetProperty("plays").EnumerateArray().Any(x => x.GetString() == "drum"))) continue;
            // of another section than the one it leads into, whose drums a take there leaves as they were
            if (appearances[from].GetProperty("section").GetInt64() == appearances[into].GetProperty("section").GetInt64()) continue;
            int Times(int c) => appearances.Count(x => x.GetProperty("section").GetInt64() == appearances[c].GetProperty("section").GetInt64());
            if (isRepeated && (Times(into) < 2 || Times(from) > 1)) continue;
            var first = appearances[from].GetProperty("firstBar").GetInt32();
            return new FillPlace(into, from, last - first, start - first);
        }
        return null;
    }

    /// <summary>The Drums cell a fill starts in selected, and its bar there, which shows the fill's row; its own switch at This where asked.</summary>
    private static async Task SelectFill(SongPage page, FillPlace fill, bool isThis = false)
    {
        await Cell(page, "drum", fill.From).ClickAsync();
        await page.Page.Locator(".map-bar-strip .map-bar").Nth(fill.Bar).ClickAsync();
        try
        {
            await page.Until(async () => await page.Page.Locator(".map-selected .map-fill-take").CountAsync() == 1, "the fill's row");
        }
        catch (TimeoutException)
        {
            // what the bars say, which tells where the fill is now
            var bars = await page.Page.EvaluateAsync<string>("() => [...document.querySelectorAll('.map-bar-strip .map-bar')].map(x => `${x.getAttribute('aria-label')} [${x.className}]`).join('; ')");
            throw new TimeoutException($"No fill's row at {fill}: {bars}");
        }
        if (!isThis) return;
        var option = page.Page.Locator(".map-selected .map-fill-take .map-fill-reach-option[data-reach='this']");
        await option.ClickAsync();
        await page.Until(async () => await option.GetAttributeAsync("aria-pressed") == "true", "the fill's switch at This");
    }

    /// <summary>Whether the fill's last bar, before the section it leads into, has a fill now, its Drums cell selected.</summary>
    private static async Task<bool> HasFill(SongPage page, FillPlace fill)
    {
        await Cell(page, "drum", fill.From).ClickAsync();
        var bar = page.Page.Locator(".map-bar-strip .map-bar").Nth(fill.Bar);
        await page.Until(() => bar.IsVisibleAsync(), "the fill's last bar");
        return (await bar.GetAttributeAsync("class"))!.Split(' ').Contains("has-fill");
    }

    /// <summary>The fill's take a request asked for, null for none.</summary>
    private static JsonElement? FillTake(SongRequest request) =>
        request.Body.TryGetProperty("takes", out var takes) ? takes.EnumerateArray().Cast<JsonElement?>().FirstOrDefault(x => x!.Value.TryGetProperty("fill", out var fill) && fill.GetBoolean()) : null;

    [Test]
    public async Task AFillBarRolled_AsksForAFillTake_WithItsRowChangesRowAndUndo()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => FillIn(x) is not null);
        var fill = FillIn(view)!;
        var into = Section(view, fill.Into);
        await SelectFill(page, fill);
        var bar = page.Page.Locator(".map-bar-strip .map-bar").Nth(fill.Bar);
        await Assert.That(await bar.GetAttributeAsync("class")).Contains("has-fill");
        await Assert.That(await page.Page.Locator(".map-bar-strip .map-bar").Nth(fill.Start).GetAttributeAsync("data-fill")).IsEqualTo("start");
        var row = page.Page.Locator(".map-selected .map-fill-take");
        await Assert.That(await row.Locator(".map-take-state").TextContentAsync()).StartsWith("The fill into ");
        await Assert.That(await row.Locator(".map-take-roll").TextContentAsync()).IsEqualTo("⚄ Another fill");

        var request = await Remade(page, () => row.Locator(".map-take-roll").ClickAsync());
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{into} fill 1"]);
        await Assert.That(FillTake(request!)!.Value.GetProperty("part").GetString()).IsEqualTo("drum");
        await Assert.That(await page.Status()).StartsWith("The fill into ");
        // its badge on the Drums cells and the bar each fill into the section starts in now, which another fill may move
        var badges = page.Page.Locator(".map-cell[data-part='drum'] .map-fill-badge");
        await page.Until(async () => await badges.CountAsync() >= 1, "the fill's badge on its cell");
        await Assert.That(await badges.First.TextContentAsync()).IsEqualTo("F⚄1");
        await Assert.That(await badges.First.GetAttributeAsync("data-boxed")).IsNull();
        if (await page.Page.Locator(".map-bar-strip .map-fill-badge").CountAsync() == 1)
            await Assert.That(await page.Page.Locator(".map-bar-strip .map-fill-badge").TextContentAsync()).IsEqualTo("F⚄1");
        await Assert.That(await page.Page.Locator(".map-selected .map-fill-take .map-take-state").TextContentAsync()).Contains(": take 1");
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Assert.That(await page.Page.Locator("#map-changes .map-take-row").TextContentAsync()).StartsWith("The fill into ");
        await Assert.That(await page.Page.Locator("#map-changes .map-take-row").TextContentAsync()).Contains(": take 1");

        // undone to the song as it was, heard already: its answer kept, nothing asked
        request = await Remade(page, () => page.Page.Keyboard.PressAsync("Control+z"));
        await Assert.That(request).IsNull();
        await page.Until(async () => await page.Page.Locator(".map-fill-badge").CountAsync() == 0, "the fill's badges gone");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AFillTakeAtThis_FromASectionPlayedOnce_CarriesTheAppearanceItLeadsInto_AndChangesSelectsItAtThis()
    {
        await using var page = await SongPage.Open(site);
        // a fill into a section that plays more than once, from one played once, which offers no switch of its own
        var view = await OpenMap(page, x => FillIn(x, isRepeated: true) is not null);
        var fill = FillIn(view, isRepeated: true)!;
        var ordinal = view.GetProperty("appearances")[fill.Into].GetProperty("ordinal").GetInt32();
        await SelectFill(page, fill, isThis: true);
        await Assert.That(await page.Page.Locator(".map-selected .map-reach").CountAsync()).IsEqualTo(1);

        var request = await Remade(page, () => page.Page.Locator(".map-selected .map-fill-take .map-take-roll").ClickAsync());
        var sent = FillTake(request!)!.Value;
        await Assert.That(sent.GetProperty("section").GetInt64()).IsEqualTo(Section(view, fill.Into));
        await Assert.That(sent.GetProperty("appearance").GetProperty("ordinal").GetInt32()).IsEqualTo(ordinal);
        await page.Until(async () => await page.Page.Locator(".map-cell[data-part='drum'] .map-fill-badge[data-boxed='true']").CountAsync() == 1, "the boxed fill badge");

        // from Changes, at This, its row editing that appearance's take
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await page.Page.Locator("#map-changes .map-take-row .map-take-target").ClickAsync();
        var row = page.Page.Locator(".map-selected .map-fill-take");
        await page.Until(async () => await row.CountAsync() == 1, "the fill's row");
        await Assert.That(await row.Locator(".map-fill-reach-option[data-reach='this']").GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        await Assert.That(await row.Locator(".map-take-state").TextContentAsync()).Contains(" only");
        request = await Remade(page, () => row.Locator(".map-take-roll").ClickAsync());
        sent = FillTake(request!)!.Value;
        await Assert.That(sent.GetProperty("take").GetInt64()).IsEqualTo(2);
        await Assert.That(sent.GetProperty("appearance").GetProperty("ordinal").GetInt32()).IsEqualTo(ordinal);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task RAtTheDrumsRowHead_LeavesTheBarPatternsTakeOfASectionWithADrumsTakeOfItsOwn()
    {
        await using var page = await SongPage.Open(site);
        // a column whose drums play bar patterns
        static int Lettered(JsonElement view) => Array.FindIndex(view.GetProperty("appearances").EnumerateArray().ToArray(),
            x => x.GetProperty("plays").EnumerateArray().Any(y => y.GetString() == "drum") && x.GetProperty("letters").TryGetProperty("drum", out var letters) && letters.GetArrayLength() > 0);
        var view = await OpenMap(page, x => Lettered(x) >= 0);
        var column = Lettered(view);
        var section = Section(view, column);
        await Press(page, Cell(page, "drum", column), "r");
        // a bar pattern's take of the drums under their take there
        await Cell(page, "drum", column).ClickAsync();
        var bar = page.Page.Locator(".map-bar-strip .map-bar").First;
        var request = await Press(page, bar, "r");
        await Assert.That(request!.Body.GetProperty("takes").EnumerateArray().Count(x => x.TryGetProperty("letter", out _))).IsEqualTo(1).Because("the bar pattern's take");

        request = await PressRow(page, "drum", "r");
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} drum 1", $"{section} drum 1", "song drum 1"]);
        await Assert.That(request!.Body.GetProperty("takes").EnumerateArray().Count(x => x.TryGetProperty("letter", out _))).IsEqualTo(1).Because("the bar pattern's take kept");
        await Assert.That(await page.Page.Locator(".map-selected .map-take .map-note").AllTextContentsAsync()).DoesNotContain(x => x.StartsWith("Another take replaces"));
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ATakeAcrossTheSongOfAPartItPlaysNowhere_IsNotApplied_AndSaysWhy()
    {
        await using var page = await SongPage.Open(site);
        await page.Page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        // a part the song has not
        static string? Missing(JsonElement answer) => new[] { "pad", "counterMelody", "rhythm", "riff" }
            .FirstOrDefault(part => !answer.GetProperty("report").GetProperty("parts").GetProperty(part).GetProperty("plays").GetProperty("value").GetBoolean());
        var part = Missing(await OpenMapAnswered(page, x => Missing(x) is not null));
        await Assert.That(part).IsNotNull();
        await page.CloseMap();
        await page.Page.Locator("#share").ClickAsync();
        await page.Until(async () => await page.Page.Locator("#share-label").TextContentAsync() == "Copied", "the link copied");
        var copied = new Uri(await page.Page.EvaluateAsync<string>("() => navigator.clipboard.readText()"));
        var edits = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{{\"takes\":[{{\"section\":null,\"part\":\"{part}\",\"take\":1,\"role\":null}}]}}")).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var query = System.Web.HttpUtility.ParseQueryString(copied.Query);
        query["edits"] = edits;

        await using var opened = await SongPage.Open(site, $"{copied.AbsolutePath}?{query}");
        await opened.FirstSong();
        await opened.Until(async () => (await opened.Status()).StartsWith("An edited song: 1 change"), "the edited link said");
        await Assert.That(Takes(opened.Requests.First(x => x.Ended == "200"))).IsEquivalentTo([$"song {part} 1"]);
        await opened.Page.Locator("#status-actions").GetByRole(AriaRole.Button, new() { Name = "Map & edit", Exact = true }).ClickAsync();
        await opened.Until(async () => await opened.Page.Locator("#map-changes .map-not-applied").CountAsync() == 1, "the take not applied");
        var said = await opened.Page.Locator("#map-changes .map-not-applied").TextContentAsync();
        await Assert.That(said).Contains(" plays in the song now");
        await Assert.That(said).Contains(" across the song: take 1");
        await Assert.That(page.Errors).IsEmpty();
        await Assert.That(opened.Errors).IsEmpty();
    }

    [Test]
    public async Task ADrumsTakeWithAFillTake_SendsBoth_AndTheFillsRowSaysItIsAFillOfTheseDrums()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => FillIn(x) is not null);
        var fill = FillIn(view)!;
        var into = Section(view, fill.Into);
        await SelectFill(page, fill);
        await Remade(page, () => page.Page.Locator(".map-selected .map-fill-take .map-take-roll").ClickAsync());

        // the drums where the fill leads, the fill staying under their take; rolled again where their take leaves no line to
        // carry a fill into the section, the drums coming in late or resting there
        var take = 1;
        var request = await Press(page, Cell(page, "drum", fill.Into), "r");
        for (; take < 6 && !await HasFill(page, fill); take++)
            request = await Press(page, Cell(page, "drum", fill.Into), "r");
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{into} drum {take}", $"{into} fill 1"]);
        await SelectFill(page, fill);
        var note = page.Page.Locator(".map-selected .map-fill-take .map-note").First;
        await Assert.That(await note.TextContentAsync()).StartsWith("A fill of these drums, ");
        await Assert.That(await note.TextContentAsync()).Contains("your take of the fill staying");
        await Assert.That(await page.Page.Locator(".map-selected .map-fill-take .map-take-state").TextContentAsync()).Contains(": take 1");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheLink_CarriesTheRowHeadsAndTheFillsTakes_AndAnEarlierLinkStillOpens()
    {
        await using var page = await SongPage.Open(site);
        await page.Page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        var view = await OpenMap(page, x => FillIn(x) is not null);
        var fill = FillIn(view)!;
        // the fill first, as the drums' take across the song draws the fills again
        await SelectFill(page, fill);
        await Remade(page, () => page.Page.Locator(".map-selected .map-fill-take .map-take-roll").ClickAsync());
        var taken = Takes((await PressRow(page, "drum", "r"))!);
        await Assert.That(taken).IsEquivalentTo([$"{Section(view, fill.Into)} fill 1", "song drum 1"]);

        await page.CloseMap();
        await page.Page.Locator("#share").ClickAsync();
        await page.Until(async () => await page.Page.Locator("#share-label").TextContentAsync() == "Copied", "the link copied");
        var copied = new Uri(await page.Page.EvaluateAsync<string>("() => navigator.clipboard.readText()"));

        await using var opened = await SongPage.Open(site, SongPage.PathOf(copied.ToString()));
        await opened.FirstSong();
        await opened.Until(async () => (await opened.Status()).StartsWith("An edited song: 2 changes"), "the edited link said");
        await Assert.That(Takes(opened.Requests.First(x => x.Ended == "200"))).IsEquivalentTo(taken);
        await opened.Page.Locator("#status-actions").GetByRole(AriaRole.Button, new() { Name = "Map & edit", Exact = true }).ClickAsync();
        await opened.Until(async () => await opened.Page.Locator("#map-changes .map-take-row").CountAsync() == 2, "the takes listed");
        await opened.Until(async () => await Badge(RowHead(opened, "drum")) == "own ⚄1", "the row head's badge on the opened song");

        // a link written before these takes, a take with neither, opens as it did
        var section = Section(view, fill.Into);
        var role = view.GetProperty("appearances")[fill.Into].GetProperty("role").GetString();
        var earlier = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($$"""{"takes":[{"section":{{section}},"part":"drum","take":1,"role":"{{role}}"}]}"""))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var query = System.Web.HttpUtility.ParseQueryString(copied.Query);
        query["edits"] = earlier;
        await using var old = await SongPage.Open(site, $"{copied.AbsolutePath}?{query}");
        await old.FirstSong();
        await old.Until(async () => (await old.Status()).StartsWith("An edited song: 1 change."), "the earlier link said");
        await Assert.That(Takes(old.Requests.First(x => x.Ended == "200"))).IsEquivalentTo([$"{section} drum 1"]);
        await Assert.That(page.Errors).IsEmpty();
        await Assert.That(opened.Errors).IsEmpty();
        await Assert.That(old.Errors).IsEmpty();
    }

    /// <summary>How many chords one lane's would change to be another's: the edit distance between their chords.</summary>
    private static int Distance(string a, string b)
    {
        var (x, y) = (a.Split(' '), b.Split(' '));
        var row = Enumerable.Range(0, y.Length + 1).ToArray();
        for (var i = 1; i <= x.Length; i++)
        {
            var next = new int[y.Length + 1];
            next[0] = i;
            for (var j = 1; j <= y.Length; j++)
                next[j] = Math.Min(Math.Min(next[j - 1], row[j]) + 1, row[j - 1] + (x[i - 1] == y[j - 1] ? 0 : 1));
            row = next;
        }
        return row[y.Length];
    }

    /// <summary>A part's name as the map writes it mid-sentence.</summary>
    private static string PartName(string part) => part switch
    {
        "drum" => "drums",
        "counterMelody" => "counter-melody",
        "solo" => "soloist",
        _ => part
    };
}
