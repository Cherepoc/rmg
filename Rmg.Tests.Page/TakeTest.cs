using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     Your takes, made on the map's grid (map.js, takes.js): R rolling a cell or a section's head, [ stepping back through
///     those heard from the answers kept, K keeping a part's original under its section's take, Remove, Undo and Redo; the
///     badges; sections kept added at a song's first take where it has a length target, and Let the sections change; the
///     takes carried by the link; and the message naming the other places a take changed; a section's take of one concern,
///     Chord changes or Who plays, from the die's ▾, and Keep the chords too (Shift+K). Each change asks for the song with
///     its takes (the request's <c>takes</c>).
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class TakeTest(Site site)
{
    /// <summary>
    ///     The map of the song on the page opened, a song of three sections at least, and one <paramref name="wanted" /> asks
    ///     for where it is given, its view as the server answered it.
    /// </summary>
    private static async Task<JsonElement> OpenMap(SongPage page, Func<JsonElement, bool>? wanted = null)
    {
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        for (var tries = 0; ; tries++)
        {
            var view = (await response.JsonAsync())!.Value.GetProperty("view").Clone();
            var blocks = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
            if ((blocks >= 3 && (wanted is null || wanted(view))) || tries == 12)
            {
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

    /// <summary>The takes a request asked for, each "section part take", the part "*" for the section's every draw; none, empty.</summary>
    private static string[] Takes(SongRequest request) =>
        request.Body.TryGetProperty("takes", out var takes)
            ? [..takes.EnumerateArray().Select(x => $"{x.GetProperty("section").GetInt64()} {Of(x)} {x.GetProperty("take").GetInt64()}")]
            : [];

    /// <summary>What a take sent is of: its part, its concern ("chords", "plays"), or "*" for its section's every draw.</summary>
    private static string Of(JsonElement take) =>
        take.GetProperty("part").ValueKind != JsonValueKind.Null ? take.GetProperty("part").GetString()!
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

    /// <summary>A section's every draw of one concern rolled from the die's ▾ of the head or the cell selected, the song made again by it.</summary>
    private static Task<SongRequest?> FromDieMenu(SongPage page, ILocator element, string entry) => Remade(page, async () =>
    {
        await element.ClickAsync();
        await page.Page.Locator(".map-selected .map-take-menu").ClickAsync();
        await page.Page.GetByRole(AriaRole.Menuitem, new() { Name = entry, Exact = true }).ClickAsync();
    });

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
        await Assert.That(await page.Page.Locator(".map-selected .map-take-state").TextContentAsync()).StartsWith("Original, kept: its own part, over what the ");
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

        await using var opened = await SongPage.Open(site, new Uri(copied).PathAndQuery);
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
        var view = await OpenMap(page, x => x.GetProperty("appearances").EnumerateArray().Any(y => y.GetProperty("section").GetInt64() != Section(x, 0)));
        var appearances = view.GetProperty("appearances").GetArrayLength();
        var column = Enumerable.Range(0, appearances).First(c => Section(view, c) != Section(view, 0));
        var section = Section(view, column);
        var columns = ColumnsOf(view, section);
        // the columns of other sections, but those beside this one's: the one before turns towards its first chord (a dominant
        // into it), and the one after may start on its last
        var others = Enumerable.Range(0, appearances).Where(c => Section(view, c) != section && !columns.Contains(c - 1) && !columns.Contains(c + 1)).ToArray();
        var chords = await ChordsLane(page);
        var byColumn = await ColumnChords(page);

        // a chord changes take, rolled again where the chords happen to come out the same
        var request = await FromDieMenu(page, Head(page, column), "Chord changes");
        await Assert.That(Concerns(request!)).IsEquivalentTo([$"{section} chords 1"]);
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} chords 1"]);
        for (var take = 2; take <= 4 && await ChordsLane(page) == chords; take++)
        {
            request = await FromDieMenu(page, Head(page, column), "Chord changes");
            await Assert.That(Concerns(request!)).IsEquivalentTo([$"{section} chords {take}"]);
        }
        await Assert.That(await ChordsLane(page)).IsNotEqualTo(chords);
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
            await Assert.That(await ChordsLane(page)).IsEqualTo(chords);
        }
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheDiesWhoPlays_RollsWhichPartsPlayInTheSection_WithItsRowBadgeAndChangesRow()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page);
        var (part, column) = await PlayingCell(page);
        var section = Section(view, column);
        var columns = ColumnsOf(view, section);
        var plays = await PlaysIn(page, columns);

        // from a cell's die: the cell's section's who plays, rolled again where the same parts happen to play
        var request = await FromDieMenu(page, Cell(page, part, column), "Who plays");
        await Assert.That(Concerns(request!)).IsEquivalentTo([$"{section} plays 1"]);
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} plays 1"]);
        var take = 1;
        for (; take < 6 && await PlaysIn(page, columns) == plays; take++)
        {
            request = await FromDieMenu(page, Head(page, column), "Who plays");
            await Assert.That(Concerns(request!)).IsEquivalentTo([$"{section} plays {take + 1}"]);
        }
        Console.WriteLine($"Who plays: {plays} -> {await PlaysIn(page, columns)} at take {take}");
        await Assert.That(await PlaysIn(page, columns)).IsNotEqualTo(plays);
        await page.Until(async () => await ConcernBadge(Head(page, column), "plays") == $"own W⚄{take}", "the head's who plays badge");
        await Assert.That(await page.Status()).StartsWith("Who plays in ");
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
        var request = await FromDieMenu(page, Head(page, column), "Who plays");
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
        var request = await Remade(page, async () =>
        {
            await page.Page.Locator(".map-selected .map-take-menu").ClickAsync();
            await page.Page.GetByRole(AriaRole.Menuitem, new() { Name = "Chord changes", Exact = true }).ClickAsync();
        });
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
        var taken = Concerns((await FromDieMenu(page, Head(page, column), "Chord changes"))!);
        await Assert.That(taken).Count().IsEqualTo(1);

        await page.CloseMap();
        await page.Page.Locator("#share").ClickAsync();
        await page.Until(async () => await page.Page.Locator("#share-label").TextContentAsync() == "Copied", "the link copied");
        var copied = await page.Page.EvaluateAsync<string>("() => navigator.clipboard.readText()");

        await using var opened = await SongPage.Open(site, new Uri(copied).PathAndQuery);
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
