using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     The map's detail of what is selected (map.js): its notes, its bar strip by the bars' patterns and its keys, the loop
///     of a section, the map's answers kept, the Selected tab's words, and a part's export alone over the whole song.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class DetailTest(Site site)
{
    /// <summary>The map of a song opened, its view and its report as the server answered them.</summary>
    private static async Task<(JsonElement View, JsonElement Report)> OpenMap(SongPage page)
    {
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(),
            x => x.Url.EndsWith("api/songs/generate") && x.Request.Headers.GetValueOrDefault("accept") == "application/json");
        var answer = (await response.JsonAsync())!.Value;
        var view = answer.GetProperty("view").Clone();
        var blocks = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
        await page.Until(async () => await page.Page.Locator(".map-block").CountAsync() == blocks, "the map showing the song's sections");
        return (view, answer.GetProperty("report").Clone());
    }

    private static readonly string NotesModule = File.ReadAllText(Path.Combine(Site.Root().FullName, "Rmg.WebApi", "Client", "notes.js"));

    /// <summary>
    ///     A file's notes, by the page's reader (notes.js), on the given channels and starting from one time to before
    ///     another, as the detail counts them: the song's on the page where no file is given.
    /// </summary>
    private static Task<JsonElement> Notes(SongPage page, int[] channels, double start, double end, byte[]? file = null) => page.Page.EvaluateAsync<JsonElement>("""
        async ([source, bytes, channels, start, end]) => {
            const { readNotes } = await import(URL.createObjectURL(new Blob([source], { type: "text/javascript" })));
            const buffer = bytes === null ? await (await fetch(document.getElementById("download").href)).arrayBuffer() : new Uint8Array(bytes).buffer;
            return readNotes(buffer).filter((x) => channels.includes(x.channel) && x.start >= start - 1e-6 && x.start < end - 1e-6)
                .map((x) => [x.pitch, Math.round(x.start * 1000) / 1000]);
        }
        """, new object?[] { NotesModule, file?.Select(x => (int)x).ToArray(), channels, start, end });

    /// <summary>A part's channels, from 0, as the report numbers them from 1: its own, its second take's and its riser's.</summary>
    private static int[] ChannelsOf(JsonElement report, string part)
    {
        var reported = report.GetProperty("parts").GetProperty(part);
        return new[] { "channel", "double", "riser" }
            .Select(x => reported.TryGetProperty(x, out var channel) && channel.ValueKind == JsonValueKind.Number ? channel.GetInt32() - 1 : -1)
            .Where(x => x >= 0).ToArray();
    }

    private static string[] Plays(JsonElement appearance) => appearance.GetProperty("plays").EnumerateArray().Select(x => x.GetString()!).ToArray();

    private static ILocator Cell(SongPage page, string part, int column) =>
        page.Page.Locator($".map-grid [role=row]:has([role=rowheader][data-part='{part}'])").Locator("[role=gridcell]").Nth(column);

    private static Task<string> Focused(SongPage page) => page.Page.EvaluateAsync<string>("() => document.activeElement.className");

    private static double Elapsed(string shown) => shown.Split(":").Select(int.Parse).ToArray() is var parts ? parts[0] * 60 + parts[1] : 0;

    private static ILocator Bars(SongPage page) => page.Page.Locator(".map-bar-strip [role=option]");

    [Test]
    public async Task TheDetail_ShowsTheSelectedCellsNotes()
    {
        await using var page = await SongPage.Open(site);
        var (view, report) = await OpenMap(page);
        var appearances = view.GetProperty("appearances").EnumerateArray().ToArray();
        // a pitched part's and the drums', each in a section it plays in
        var playing = appearances.SelectMany(Plays).ToHashSet();
        var parts = new[] { "bass", "drum" }.Where(playing.Contains).ToArray();
        foreach (var part in parts.Length > 0 ? parts : [playing.First()])
        {
            var column = Array.FindIndex(appearances, x => Plays(x).Contains(part));
            if (column < 0) continue;
            var appearance = appearances[column];
            await Cell(page, part, column).ClickAsync();

            var notes = await Notes(page, ChannelsOf(report, part), appearance.GetProperty("start").GetDouble(), appearance.GetProperty("end").GetDouble());
            await page.Until(async () => await page.Page.Locator(".map-detail").GetAttributeAsync("data-notes") == notes.GetArrayLength().ToString(),
                $"the detail drawing the {notes.GetArrayLength()} notes of {part} in section {column}");
            await Assert.That(notes.GetArrayLength()).IsGreaterThan(0);
        }
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheBarStrip_HasABoxPerBar_ByItsLetter_AndItsKeysMoveAlongIt()
    {
        await using var page = await SongPage.Open(site);
        var (view, _) = await OpenMap(page);
        await page.Playable();
        var appearances = view.GetProperty("appearances").EnumerateArray().ToArray();
        // a part with bar patterns of its own, the drums where they play, in a section past the song's first seconds, of two bars at least
        static string? Lettered(JsonElement x) => x.GetProperty("letters").EnumerateObject().Select(y => y.Name).Where(y => Plays(x).Contains(y)).OrderBy(y => y != "drum").FirstOrDefault();
        var column = Array.FindIndex(appearances, x => Lettered(x) is not null && x.GetProperty("barCount").GetInt32() >= 2 && x.GetProperty("start").GetDouble() > 5);
        if (column < 0) column = Array.FindIndex(appearances, x => Lettered(x) is not null && x.GetProperty("barCount").GetInt32() >= 2);
        var appearance = appearances[column];
        var part = Lettered(appearance)!;
        var letters = appearance.GetProperty("letters").GetProperty(part).EnumerateArray().Select(x => ((char)('A' + x.GetInt32())).ToString()).ToArray();
        await Assert.That(letters.Length).IsEqualTo(appearance.GetProperty("barCount").GetInt32());

        var cell = Cell(page, part, column);
        await cell.ClickAsync();
        var shown = await Bars(page).EvaluateAllAsync<string[]>("xs => xs.map(x => x.textContent)");
        await Assert.That(shown).IsEquivalentTo(letters, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        // every bar of a letter looking alike, and those of two letters not
        var looks = await Bars(page).EvaluateAllAsync<string[]>("xs => xs.map(x => getComputedStyle(x).backgroundColor)");
        for (var i = 0; i < letters.Length; i++)
            for (var j = 0; j < letters.Length; j++)
                await Assert.That(looks[i] == looks[j]).IsEqualTo(letters[i] == letters[j]);

        // Enter from the cell into the strip, its first bar selected, the arrows along it, Escape back to the cell
        await page.Page.Keyboard.PressAsync("Enter");
        await Assert.That(await Focused(page)).StartsWith("map-bar");
        await Assert.That(await Bars(page).Nth(0).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await page.Page.Keyboard.PressAsync("ArrowRight");
        await Assert.That(await Bars(page).Nth(1).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(await Bars(page).Nth(0).GetAttributeAsync("aria-selected")).IsEqualTo("false");
        await Assert.That(await page.Page.Locator(".map-bar-strip [tabindex='0']").CountAsync()).IsEqualTo(1);
        await page.Page.Keyboard.PressAsync("ArrowLeft");
        await Assert.That(await Bars(page).Nth(0).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await page.Page.Keyboard.PressAsync("End");
        await Assert.That(await Bars(page).Nth(letters.Length - 1).GetAttributeAsync("aria-selected")).IsEqualTo("true");

        // Play from here from the bar selected
        var bars = view.GetProperty("bars").EnumerateArray().Select(x => x.GetDouble()).ToArray();
        var start = bars[appearance.GetProperty("firstBar").GetInt32() + letters.Length - 1];
        await page.Page.Keyboard.PressAsync("Shift+Space");
        await page.Until(async () => Elapsed(await page.Page.Locator("#elapsed").TextContentAsync() ?? "0:00") is var at && at >= Math.Floor(start) && at <= start + 3,
            $"the song playing from the bar at {start} s");

        await page.Page.Keyboard.PressAsync("Escape");
        await Assert.That(await Focused(page)).StartsWith("map-cell");
        await Assert.That(await cell.GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheLoop_PlaysTheSectionSelectedAgain_AndLTogglesIt()
    {
        await using var page = await SongPage.Open(site);
        var (view, _) = await OpenMap(page);
        await page.Playable();
        var appearances = view.GetProperty("appearances").EnumerateArray().ToArray();
        // a section not the last, past the song's first seconds, whose last bar starts a second and more after it does
        var bars = view.GetProperty("bars").EnumerateArray().Select(x => x.GetDouble()).ToArray();
        double LastBar(JsonElement x) => bars[x.GetProperty("firstBar").GetInt32() + x.GetProperty("barCount").GetInt32() - 1];
        var column = Array.FindIndex(appearances, x => x.GetProperty("start").GetDouble() > 5 && LastBar(x) - x.GetProperty("start").GetDouble() > 3);
        if (column < 0 || column == appearances.Length - 1)
            column = Array.FindIndex(appearances, x => LastBar(x) - x.GetProperty("start").GetDouble() > 3);
        var appearance = appearances[column];
        var last = LastBar(appearance);

        var loop = page.Page.Locator(".map-header .map-loop");
        await Assert.That(await loop.GetAttributeAsync("aria-pressed")).IsEqualTo("false");
        var head = page.Page.Locator(".map-head").Nth(column);
        await head.ClickAsync();
        await page.Page.Keyboard.PressAsync("l");
        await Assert.That(await loop.GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        await page.Page.Keyboard.PressAsync("l");
        await Assert.That(await loop.GetAttributeAsync("aria-pressed")).IsEqualTo("false");
        await loop.ClickAsync();
        await Assert.That(await loop.GetAttributeAsync("aria-pressed")).IsEqualTo("true");

        // from the section's last bar, on past its end and back to its start
        await head.FocusAsync();
        await page.Page.Keyboard.PressAsync("Enter");
        await page.Page.Keyboard.PressAsync("End");
        await page.Page.Keyboard.PressAsync("Shift+Space");
        await page.Until(async () => Elapsed(await page.Page.Locator("#elapsed").TextContentAsync() ?? "0:00") >= Math.Floor(last), "the song playing the section's last bar");
        await page.Until(async () => Elapsed(await page.Page.Locator("#elapsed").TextContentAsync() ?? "0:00") is var at && at < last - 1 && at >= Math.Floor(appearance.GetProperty("start").GetDouble()),
            $"the song back at the section's start, {appearance.GetProperty("start").GetDouble()} s, from its end, {appearance.GetProperty("end").GetDouble()} s", 20);
        await Assert.That(await page.Page.Locator("#play").GetAttributeAsync("aria-label")).IsEqualTo("Pause");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheMapsAnswers_AreKept_SoASongShownAgainIsNotAskedForAgain()
    {
        static bool IsJson(SongRequest x) => x.Accept?.Contains("application/json") == true;
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var first = await page.Seed();
        var button = page.Page.Locator("#map");

        // closed and opened again on the same song
        await page.CloseMap();
        var asked = page.Requests.Count;
        await button.ClickAsync();
        await page.Until(async () => await page.Page.Locator(".map-block").CountAsync() > 0, "the map shown again");
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Since(asked).Any(IsJson)).IsFalse();

        // and the song gone back to on the list, after another, by the song panel's Generate and So far's item, out of
        // sight behind the editing view
        var before = await page.Seed();
        await page.Page.Locator("#generate").DispatchEventAsync("click");
        await page.Until(async () => await page.Seed() != before && await page.IsGenerateEnabled(), "a new song arriving");
        await page.Settled();
        asked = page.Requests.Count;
        await page.HistoryItem(first).DispatchEventAsync("click");
        await page.Until(async () => await page.Seed() == first, "the first song back");
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Since(asked).Any(IsJson)).IsFalse().Because(string.Join(", ", page.Since(asked)));
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task Selected_SaysWhereAndWhatTheSelectionIs_ItsBarPattern_AndAtTheCornerTheSongsValues()
    {
        await using var page = await SongPage.Open(site);
        var (view, _) = await OpenMap(page);
        var appearances = view.GetProperty("appearances").EnumerateArray().ToArray();
        // a part with bar patterns of its own in a section played more than once, as most songs have one, the last time it plays
        var times = appearances.GroupBy(x => x.GetProperty("id").GetInt32()).ToDictionary(x => x.Key, x => x.Count());
        static string? Lettered(JsonElement x) => x.GetProperty("letters").EnumerateObject().Select(y => y.Name).FirstOrDefault(y => Plays(x).Contains(y));
        var column = Array.FindLastIndex(appearances, x => Lettered(x) is not null && times[x.GetProperty("id").GetInt32()] > 1);
        if (column < 0) column = Array.FindIndex(appearances, x => Lettered(x) is not null);
        var appearance = appearances[column];
        var part = Lettered(appearance)!;
        var name = (await page.Page.Locator($".map-grid [role=rowheader][data-part='{part}'] .map-part").TextContentAsync())!;
        var roles = new Dictionary<string, string> { ["free"] = "section", ["preChorus"] = "pre-chorus", ["postChorus"] = "post-chorus" };
        var role = appearance.GetProperty("role").GetString()!;
        var word = roles.GetValueOrDefault(role, role);
        var count = times[appearance.GetProperty("id").GetInt32()];
        // its place among its section's appearances as they play, which the switch names it by
        var nth = appearances.Take(column + 1).Count(x => x.GetProperty("id").GetInt32() == appearance.GetProperty("id").GetInt32());
        var ordinal = $"{nth}{(nth % 100 is >= 11 and <= 13 ? "th" : (nth % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" })}";

        await Cell(page, part, column).ClickAsync();
        var selected = page.Page.Locator(".map-inspector");
        await Assert.That(await selected.Locator("[role=tab]").First.TextContentAsync()).IsEqualTo("Selected");
        await Assert.That(await selected.Locator(".map-crumbs").TextContentAsync()).IsEqualTo($"Song › {char.ToUpper(word[0])}{word[1..]} › {name}");
        await Assert.That(await selected.Locator(".map-selected-name").TextContentAsync())
            .IsEqualTo(count > 1 ? $"{name} in every {word} ({count} times)" : $"{name} in the {word}");
        await Assert.That(await selected.Locator(".map-reach-option[data-reach=this]").AllTextContentsAsync())
            .IsEquivalentTo(count > 1 ? [$"This {word} ({ordinal} of {count})"] : Array.Empty<string>());
        var letters = string.Join(" ", appearance.GetProperty("letters").GetProperty(part).EnumerateArray().Select(x => (char)('A' + x.GetInt32())));
        await Assert.That(await selected.Locator(".map-letters").TextContentAsync()).IsEqualTo(letters);
        await Assert.That(await selected.Locator(".map-from-here").CountAsync()).IsEqualTo(1);
        await Assert.That(await selected.Locator(".map-export").TextContentAsync()).IsEqualTo($"{name}, whole song (.mid)");

        // a part across the song: its name and its export alone
        await page.Page.Locator($".map-grid [role=rowheader][data-part='{part}']").ClickAsync();
        await Assert.That(await selected.Locator(".map-crumbs").TextContentAsync()).IsEqualTo($"Song › {name}");
        await Assert.That(await selected.Locator(".map-from-here").CountAsync()).IsEqualTo(0);
        await Assert.That(await selected.Locator(".map-letters").CountAsync()).IsEqualTo(0);
        await Assert.That(await selected.Locator(".map-export").CountAsync()).IsEqualTo(1);

        // the song: its values as rows, every chip's among them, the tempo as its bar has it
        await page.Page.Locator(".map-corner").ClickAsync();
        var chips = await page.Page.Locator(".map-chip-button").EvaluateAllAsync<string[]>("xs => xs.map(x => x.dataset.value)");
        var rows = await selected.Locator(".map-values .map-value").EvaluateAllAsync<string[]>("xs => xs.map(x => x.dataset.value)");
        await Assert.That(chips).IsEquivalentTo(["genre", "key", "tempo", "meter", "darkness", "length"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(chips.All(rows.Contains)).IsTrue();
        var tempo = await page.Page.Locator(".map-chip-button[data-value=tempo] .map-chip-value").TextContentAsync();
        await Assert.That(await selected.Locator(".map-value[data-value=tempo] .map-set-state").TextContentAsync()).IsEqualTo($"{tempo} · chosen by the song");
        await Assert.That(await selected.Locator(".map-export").CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task APartsExport_IsItsNotesAlone_OverTheWholeSong_WithTheTempo()
    {
        await using var page = await SongPage.Open(site);
        var (view, report) = await OpenMap(page);
        var playing = view.GetProperty("appearances").EnumerateArray().SelectMany(Plays).ToHashSet();
        var part = new[] { "bass", "chords", "melody", "pad" }.First(playing.Contains);
        var name = (await page.Page.Locator($".map-grid [role=rowheader][data-part='{part}'] .map-part").TextContentAsync())!;
        await page.Page.Locator($".map-grid [role=rowheader][data-part='{part}']").ClickAsync();

        var download = await page.Page.RunAndWaitForDownloadAsync(() => page.Page.Locator(".map-inspector .map-export").ClickAsync());

        await Assert.That(download.SuggestedFilename).EndsWith($"-{part}.mid");
        var file = await File.ReadAllBytesAsync(await download.PathAsync());
        var seconds = view.GetProperty("seconds").GetDouble() + 60;
        var all = Enumerable.Range(0, 16).ToArray();
        var exported = await Notes(page, all, 0, seconds, file);
        var expected = await Notes(page, ChannelsOf(report, part), 0, seconds);
        await Assert.That(expected.GetArrayLength()).IsGreaterThan(0);
        await Assert.That(exported.ToString()).IsEqualTo(expected.ToString()).Because($"{name}'s notes, exported and in the song");
        // the tempo kept, at the same times, as the notes' starts say; and a tempo event there
        var hasTempo = Enumerable.Range(0, file.Length - 2).Any(i => file[i] == 0xff && file[i + 1] == 0x51 && file[i + 2] == 3);
        await Assert.That(hasTempo).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }
}
