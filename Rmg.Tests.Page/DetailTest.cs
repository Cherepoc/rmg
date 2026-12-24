using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     The map's detail of what is selected (map.js): its notes, its bar strip by the bars' patterns and its keys, the loop
///     of a section, the map's answers kept, the Selected tab's words, and a part's export alone over the whole song or one
///     appearance.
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
        // not overridden, its box the state, what the song chose in its popover, read out with it
        await Assert.That(await selected.Locator(".map-value[data-value=tempo] .map-set-popover .map-set-chose").TextContentAsync()).IsEqualTo($"The song chose {tempo}");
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

    /// <summary>
    ///     A file's notes on every channel as [channel, pitch, velocity, start, end], by the page's reader; where a range is
    ///     given, a whole song's notes the range's as a cell counts them (from 0.05 s before its start to as long before its
    ///     end), moved to start at 0, a note struck ahead of it moved whole to 0, no later than its key's next note, and one
    ///     sounding at its end ending there; either in the order they start, then by channel and pitch.
    /// </summary>
    private static async Task<double[][]> FileNotes(SongPage page, byte[] file, double? start = null, double? end = null) =>
        (await page.Page.EvaluateAsync<double[][]>("""
        async ([source, bytes, start, end]) => {
            const { readNotes } = await import(URL.createObjectURL(new Blob([source], { type: "text/javascript" })));
            const notes = readNotes(new Uint8Array(bytes).buffer);
            const inside = start === null ? [] : notes.filter((x) => x.start >= start - 0.05 && x.start < end - 0.05);
            // a note struck ahead moved whole, but no later than its key's next note
            const next = (x) => Math.min(...inside.filter((y) => y.channel === x.channel && y.pitch === x.pitch && y.start > x.start).map((y) => y.start));
            const kept = start === null ? notes : inside
                .map((x) => ({ ...x, start: Math.max(x.start - start, 0), end: Math.min(x.end + Math.max(start - x.start, 0), next(x), end) - start }));
            return kept.map((x) => [x.channel, x.pitch, x.velocity, x.start, x.end]);
        }
        """, new object?[] { NotesModule, file.Select(x => (int)x).ToArray(), start, end }))
        .OrderBy(x => Math.Round(x[3], 3)).ThenBy(x => x[0]).ThenBy(x => x[1]).ToArray();

    [Test]
    public async Task APartsExportInOneAppearance_IsItsNotesThere_FromItsStart_CutAtItsEnd()
    {
        await using var page = await SongPage.Open(site);
        var (view, report) = await OpenMap(page);
        var appearances = view.GetProperty("appearances").EnumerateArray().ToArray();
        // a pitched part in an appearance after the first, a later one of its section's where there is one
        // and one of the form's, not its tail, as its block on the lane names it
        var blocks = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
        var part = new[] { "bass", "chords", "melody", "pad" }.First(x => appearances.Skip(1).Take(blocks - 1).Any(a => Plays(a).Contains(x)));
        var column = Enumerable.Range(1, blocks - 1).Where(c => Plays(appearances[c]).Contains(part))
            .OrderByDescending(c => appearances.Take(c).Any(a => a.GetProperty("role").GetString() == appearances[c].GetProperty("role").GetString())).First();
        var appearance = appearances[column];
        var name = (await page.Page.Locator($".map-grid [role=rowheader][data-part='{part}'] .map-part").TextContentAsync())!;
        var roles = new Dictionary<string, string> { ["free"] = "section", ["preChorus"] = "pre-chorus", ["postChorus"] = "post-chorus" };
        var role = appearance.GetProperty("role").GetString()!;
        var word = roles.GetValueOrDefault(role, role);
        var label = (await page.Page.Locator(".map-block").Nth(column).Locator(".map-block-name").TextContentAsync())!;
        await Cell(page, part, column).ClickAsync();
        var selected = page.Page.Locator(".map-inspector");
        var button = selected.Locator(".map-export-range");
        await Assert.That(await button.TextContentAsync()).IsEqualTo($"{name} in this {word} (.mid)");
        await Assert.That(await button.GetAttributeAsync("title")).IsEqualTo($"Download {name.ToLowerInvariant()} alone in this {word}, as a MIDI file");

        var whole = await page.Page.RunAndWaitForDownloadAsync(() => selected.Locator(".map-export").ClickAsync());
        var download = await page.Page.RunAndWaitForDownloadAsync(() => button.ClickAsync());

        await Assert.That(download.SuggestedFilename).EndsWith($"-{part}-{label.ToLowerInvariant().Replace(' ', '-')}.mid");
        var file = await File.ReadAllBytesAsync(await download.PathAsync());
        var (start, end) = (appearance.GetProperty("start").GetDouble(), appearance.GetProperty("end").GetDouble());
        var exported = await FileNotes(page, file);
        var expected = await FileNotes(page, await File.ReadAllBytesAsync(await whole.PathAsync()), start, end);
        await Assert.That(expected.Length).IsGreaterThan(0);
        await Assert.That(exported.Length).IsEqualTo(expected.Length).Because($"{name}'s notes in {label}, exported and in the whole song's export");
        for (var i = 0; i < expected.Length; i++)
        {
            var (x, y) = (exported[i], expected[i]);
            await Assert.That(x[..3]).IsEquivalentTo(y[..3], TUnit.Assertions.Enums.CollectionOrdering.Matching).Because($"note {i}'s channel, pitch and velocity");
            await Assert.That(Math.Abs(x[3] - y[3]) < 0.002 && Math.Abs(x[4] - y[4]) < 0.002).IsTrue().Because($"note {i} at {y[3]:0.000}-{y[4]:0.000}, exported at {x[3]:0.000}-{x[4]:0.000}");
        }
        // nothing of another channel, and the tempo carried in
        await Assert.That(exported.Select(x => (int)x[0]).Distinct().All(ChannelsOf(report, part).Contains)).IsTrue();
        var hasTempo = Enumerable.Range(0, file.Length - 2).Any(i => file[i] == 0xff && file[i + 1] == 0x51 && file[i + 2] == 3);
        await Assert.That(hasTempo).IsTrue();

        // none where a part rests
        await page.Page.Locator(".map-grid [role=gridcell][data-plays=false]").First.ClickAsync();
        await Assert.That(await selected.Locator(".map-export-range").CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    private static readonly string FilterModule = File.ReadAllText(Path.Combine(Site.Root().FullName, "Rmg.WebApi", "Client", "midi-filter.js"));

    /// <summary>A number as a file writes a delta: seven bits a byte, the highest first.</summary>
    private static byte[] Number(int value)
    {
        var bytes = new List<byte> { (byte)(value & 0x7f) };
        while ((value >>= 7) > 0) bytes.Insert(0, (byte)(0x80 | (value & 0x7f)));
        return [..bytes];
    }

    /// <summary>A track's chunk of events, each its tick from the track's start and its bytes, written in order with their deltas.</summary>
    private static byte[] Track(params (int Ticks, byte[] Data)[] events)
    {
        var body = new List<byte>();
        var last = 0;
        foreach (var (ticks, data) in events)
        {
            body.AddRange(Number(ticks - last));
            body.AddRange(data);
            last = ticks;
        }
        return [.."MTrk"u8.ToArray(), (byte)(body.Count >> 24), (byte)(body.Count >> 16), (byte)(body.Count >> 8), (byte)body.Count, ..body];
    }

    /// <summary>A format-1 file's tracks, each its events at their ticks with their bytes, its status among them; the file written with no running status.</summary>
    private static List<(int Ticks, byte[] Data)>[] Events(byte[] file)
    {
        var tracks = new List<List<(int, byte[])>>();
        var at = 14;
        while (at + 8 <= file.Length)
        {
            var chunk = (file[at + 4] << 24) | (file[at + 5] << 16) | (file[at + 6] << 8) | file[at + 7];
            var (i, end, ticks) = (at + 8, at + 8 + chunk, 0);
            var events = new List<(int, byte[])>();
            int Read()
            {
                var value = 0;
                byte b;
                do value = value * 128 + ((b = file[i++]) & 0x7f); while ((b & 0x80) != 0);
                return value;
            }
            while (i < end)
            {
                ticks += Read();
                var from = i;
                var status = file[i++];
                if (status is 0xff or 0xf0 or 0xf7)
                {
                    // a meta event's type, then its length, or a system one's length
                    if (status == 0xff) i++;
                    var length = Read();
                    i += length;
                }
                else i += (status >> 4) is 0xc or 0xd ? 1 : 2;
                events.Add((ticks, file[from..i]));
            }
            tracks.Add(events);
            at = end;
        }
        return [..tracks];
    }

    /// <summary>
    ///     A range cut of a small file (midi-filter.js's keepRange): its notes kept by where they start, one struck ahead moved
    ///     whole, one sounding at the end cut there, the state at the start carried in, the bend's range by its parameter whole
    ///     and in order, the events inside moved, every track ending at the range's end.
    /// </summary>
    [Test]
    public async Task ARangeCut_KeepsItsNotes_TheStateAtItsStart_AndEndsThere()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();

        // 480 ticks a beat: 120 bpm (A) from 0, 60 (B) from tick 960, 1 s, and 150 (C) from tick 3840, 7 s; the range from tick
        // 1920, 3 s, to 5760, 8.6 s, the notes kept struck from 2.95 s (tick 1896) to before 8.55 s (tick 5700)
        byte[] Tempo(int microseconds) => [0xff, 0x51, 3, (byte)(microseconds >> 16), (byte)(microseconds >> 8), (byte)microseconds];
        byte[] Meter(int beats) => [0xff, 0x58, 4, (byte)beats, 2, 24, 8];
        byte[] End = [0xff, 0x2f, 0];
        var conductor = Track((0, Tempo(500_000)), (0, Meter(4)), (960, Tempo(1_000_000)), (1000, [0xff, 0x06, 1, (byte)'x']),
            (2880, Meter(3)), (3840, Tempo(400_000)), (6720, End));
        // channel 0: its program, its volume twice, the bend's range by its parameter (by running status) and a bend, all before
        // the start; a note before the range, a grace note and a longer one struck ahead, one inside let go of by a note-on of
        // no velocity, one sounding past the end, one struck just before the end, and one sounding at the end struck again after it
        var kept = Track((0, [0xc0, 5]), (0, [0xb0, 7, 100]), (0, [0xb0, 101, 0]), (0, [100, 0]), (0, [6, 12]), (0, [38, 0]), (0, [101, 127]), (0, [100, 127]),
            (100, [0xe0, 0, 80]), (200, [0xb0, 7, 90]),
            (1000, [0x90, 55, 70]), (1500, [0x80, 55, 0]),
            (1900, [0x90, 60, 71]), (1900, [62, 72]), (1910, [0x80, 60, 0]),
            (2400, [0x90, 64, 73]), (2400, [0x80, 62, 0]), (2880, [0x90, 64, 0]),
            (5000, [0x90, 67, 74]), (5200, [0x90, 72, 75]), (5720, [0x90, 69, 76]), (5800, [0x90, 72, 77]),
            (6000, [0x80, 69, 0]), (6000, [0x80, 72, 0]), (6500, [0x80, 67, 0]), (6720, End));
        var drums = Track((2000, [0x99, 36, 78]), (2010, [0x89, 36, 0]), (6720, End));
        var other = Track((2000, [0x93, 50, 79]), (2100, [0x83, 50, 0]), (6720, End));
        byte[] file = [.."MThd"u8.ToArray(), 0, 0, 0, 6, 0, 1, 0, 4, 0x01, 0xe0, ..conductor, ..kept, ..drums, ..other];

        var cut = (await page.Page.EvaluateAsync<int[]>("""
            async ([notes, filter, bytes]) => {
                const url = (source) => URL.createObjectURL(new Blob([source], { type: "text/javascript" }));
                const { keepRange } = await import(url(filter.replace('"./notes.js"', `"${url(notes)}"`)));
                return [...keepRange(new Uint8Array(bytes).buffer, new Set([0, 9]), 3, 8.6, 0.05)];
            }
            """, new object[] { File.ReadAllText(Path.Combine(Site.Root().FullName, "Rmg.WebApi", "Client", "notes.js")), FilterModule, file.Select(x => (int)x).ToArray() }))
            .Select(x => (byte)x).ToArray();

        // the notes, at 60 bpm from 0 and 150 from tick 1920, 4 s
        double Seconds(int ticks) => ticks < 1920 ? ticks / 480.0 : 4 + (ticks - 1920) * 0.4 / 480;
        var notes = (await FileNotes(page, cut)).Select(x => (Channel: (int)x[0], Pitch: (int)x[1], Velocity: (int)x[2], Start: Math.Round(x[3], 4), End: Math.Round(x[4], 4))).ToArray();
        (int, int, int, double, double)[] expected =
        [
            (0, 60, 71, 0, Math.Round(Seconds(10), 4)), (0, 62, 72, 0, Math.Round(Seconds(500), 4)), (9, 36, 78, Math.Round(Seconds(80), 4), Math.Round(Seconds(90), 4)),
            (0, 64, 73, 1, 2), (0, 67, 74, Math.Round(Seconds(3080), 4), 5.6), (0, 72, 75, Math.Round(Seconds(3280), 4), 5.6),
        ];
        await Assert.That(notes).IsEquivalentTo(expected, TUnit.Assertions.Enums.CollectionOrdering.Matching);

        bool Is((int Ticks, byte[] Data) x, int ticks, byte[] data) => x.Ticks == ticks && x.Data.SequenceEqual(data);
        var tracks = Events(cut);
        await Assert.That(tracks.Length).IsEqualTo(3).Because("the conductor, channel 0's track and the drums', the other channel's gone");
        // every track ends at the range's end
        foreach (var track in tracks) await Assert.That(Is(track[^1], 3840, End)).IsTrue();
        var conductorCut = tracks[0];
        await Assert.That(conductorCut.Count(x => x.Data[..2].SequenceEqual(new byte[] { 0xff, 0x51 }))).IsEqualTo(2);
        await Assert.That(conductorCut.Any(x => Is(x, 0, Tempo(1_000_000)))).IsTrue().Because("tempo B at 0");
        await Assert.That(conductorCut.Any(x => Is(x, 1920, Tempo(400_000)))).IsTrue().Because("tempo C moved");
        await Assert.That(conductorCut.Any(x => Is(x, 0, Meter(4)))).IsTrue().Because("the meter at the start at 0");
        await Assert.That(conductorCut.Any(x => Is(x, 960, Meter(3)))).IsTrue().Because("the meter's change moved");
        await Assert.That(conductorCut.Any(x => x.Data[..2].SequenceEqual(new byte[] { 0xff, 0x06 }))).IsFalse().Because("a marker before the range left out");
        // channel 0's state at 0, its parameter whole and in order, before its notes
        var state = tracks[1].TakeWhile(x => x.Data[0] >> 4 != 0x9).ToArray();
        byte[][] carried = [[0xc0, 5], [0xb0, 101, 0], [0xb0, 100, 0], [0xb0, 6, 12], [0xb0, 38, 0], [0xb0, 101, 127], [0xb0, 100, 127], [0xe0, 0, 80], [0xb0, 7, 90]];
        await Assert.That(state.All(x => x.Ticks == 0)).IsTrue();
        await Assert.That(state.Select(x => Convert.ToHexString(x.Data)).ToArray())
            .IsEquivalentTo(carried.Select(Convert.ToHexString).ToArray(), TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     A file whose first track sets the reverb's room (a SysEx, as an echo or an insertion effect is set too) before the
    ///     tempo, read at its tempo from the start: an IDM song's notes were drawn some seconds from where they sound, the
    ///     message's last bytes read as a wait of 31 beats before the tempo (23 December 2026).
    /// </summary>
    [Test]
    public async Task ATempoAfterASysEx_IsRead_ANoteAtItsTime()
    {
        await using var page = await SongPage.Open(site);
        var starts = await page.Page.EvaluateAsync<double[]>("""
            async (source) => {
                const { readNotes } = await import(URL.createObjectURL(new Blob([source], { type: "text/javascript" })));
                const track = (bytes) => [0x4d, 0x54, 0x72, 0x6b, 0, 0, 0, bytes.length, ...bytes];
                // the reverb's room, then a second a beat; a snare on the 3rd beat, at 96 ticks a beat
                const tempo = [0, 0xf0, 10, 0x41, 0x10, 0x42, 0x12, 0x40, 0x01, 0x30, 0x04, 0x0b, 0xf7, 0, 0xff, 0x51, 3, 0x0f, 0x42, 0x40, 0, 0xff, 0x2f, 0];
                const drums = [0x81, 0x40, 0x99, 38, 100, 24, 0x89, 38, 0, 0, 0xff, 0x2f, 0];
                const file = [0x4d, 0x54, 0x68, 0x64, 0, 0, 0, 6, 0, 1, 0, 2, 0, 96, ...track(tempo), ...track(drums)];
                return readNotes(new Uint8Array(file).buffer).flatMap((x) => [x.start, x.end]);
            }
            """, File.ReadAllText(Path.Combine(Site.Root().FullName, "Rmg.WebApi", "Client", "notes.js")));
        await Assert.That(starts).IsEquivalentTo([2.0, 2.25]);
    }
}
