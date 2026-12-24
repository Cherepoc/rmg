using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     The song's map (map.js), where the server offers it: its sections on a lane and its parts in a grid, as the song's
///     view says, playing from a section, its keys, and the song asked for as JSON with its view only while it is open.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class MapTest(Site site)
{
    /// <summary>The first song's map opened, and its view as the server answered it.</summary>
    private static async Task<JsonElement> OpenMap(SongPage page)
    {
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(),
            x => x.Url.EndsWith("api/songs/generate") && x.Request.Headers.GetValueOrDefault("accept") == "application/json");
        var view = (await response.JsonAsync())!.Value.GetProperty("view").Clone();
        // a block for each appearance of the order, the song's tail in its ending's bracket
        var blocks = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
        await page.Until(async () => await page.Page.Locator(".map-block").CountAsync() == blocks, "the map showing the song's sections");
        return view;
    }

    private static ILocator Blocks(SongPage page) => page.Page.Locator(".map-blocks [role=option]");

    /// <summary>The element focused, by its class and its accessible name.</summary>
    private static Task<string> Focused(SongPage page) => page.Page.EvaluateAsync<string>("() => `${document.activeElement.className}|${document.activeElement.getAttribute('aria-label')}`");

    private static double Elapsed(string shown) => shown.Split(":").Select(int.Parse).ToArray() is var parts ? parts[0] * 60 + parts[1] : 0;

    [Test]
    public async Task Map_IsOfferedWhereTheServerEdits_AndOpensAsTheEditingView_AndCloses()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var button = page.Page.Locator("#map");
        var map = page.Page.Locator(".map");

        await Assert.That(await button.TextContentAsync()).IsEqualTo("Map & edit");
        await Assert.That(await button.GetAttributeAsync("aria-expanded")).IsEqualTo("true");
        await Assert.That(await button.GetAttributeAsync("title")).IsEqualTo("See the song's sections and parts, and change their order");
        // the window's whole width, but the scrollbar's room the page keeps, nothing running off it
        var boxes = await page.Page.EvaluateAsync<double[]>("""
            () => { const map = document.querySelector('.map').getBoundingClientRect();
                return [map.left, document.body.getBoundingClientRect().right - map.right, document.documentElement.scrollWidth - document.documentElement.clientWidth]; }
            """);
        await Assert.That(boxes[0]).IsEqualTo(0);
        await Assert.That(boxes[1]).IsEqualTo(0);
        await Assert.That(boxes[2]).IsLessThanOrEqualTo(0);
        // its header says what the status line says
        await page.Until(async () => await page.Page.Locator(".map-message").TextContentAsync() == await page.Status(), "the header saying the status");

        await page.CloseMap();
        await Assert.That(await map.IsVisibleAsync()).IsFalse();
        await Assert.That(await button.TextContentAsync()).IsEqualTo("Map & edit");
        await Assert.That(await button.GetAttributeAsync("aria-expanded")).IsEqualTo("false");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheLane_HasABlockPerAppearance_InTheirOrder_ByTheirRoles()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page);
        // the order's, the song's tail drawn in its ending's bracket
        var appearances = view.GetProperty("appearances").EnumerateArray().Take(view.GetProperty("form").GetProperty("sectionIds").GetArrayLength()).ToArray();

        var roles = await Blocks(page).EvaluateAllAsync<string[]>("xs => xs.map(x => x.dataset.role)");
        await Assert.That(roles).IsEquivalentTo(appearances.Select(x => x.GetProperty("role").GetString()!), TUnit.Assertions.Enums.CollectionOrdering.Matching);
        var lefts = await Blocks(page).EvaluateAllAsync<double[]>("xs => xs.map(x => parseFloat(x.style.left))");
        await Assert.That(lefts.Zip(lefts.Skip(1)).All(x => x.Second > x.First)).IsTrue();
        // each named as the song made it, a role played more than once by its count
        var names = await Blocks(page).EvaluateAllAsync<string[]>("xs => xs.map(x => x.getAttribute('aria-label'))");
        var counts = appearances.GroupBy(x => x.GetProperty("role").GetString()).ToDictionary(x => x.Key!, x => x.Count());
        var role = appearances[^1].GetProperty("role").GetString()!;
        await Assert.That(names[^1]).StartsWith(counts[role] > 1 ? $"The {counts[role]}" : "The ");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheGrid_HasARowPerPartThatPlays_AndACellPerPartAndSection_EmptyWhereItRests()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page);
        var appearances = view.GetProperty("appearances").EnumerateArray().Select(x => x.GetProperty("plays").EnumerateArray().Select(y => y.GetString()!).ToHashSet()).ToArray();
        var playing = appearances.SelectMany(x => x).ToHashSet();

        var parts = await page.Page.Locator(".map-grid .map-row-head").EvaluateAllAsync<string[]>("xs => xs.map(x => x.dataset.part)");
        await Assert.That(parts.ToHashSet().SetEquals(playing)).IsTrue().Because(string.Join(", ", parts));
        // a row head names its instrument under its part
        var heads = await page.Page.Locator(".map-grid .map-row-head").EvaluateAllAsync<string[]>("xs => xs.map(x => x.getAttribute('aria-label'))");
        await Assert.That(heads.All(x => x.Split(" · ") is [{ Length: > 0 }, { Length: > 0 }])).IsTrue().Because(string.Join(", ", heads));

        var rows = await page.Page.Locator(".map-grid [role=row]:has(.map-row-head)").EvaluateAllAsync<string[][]>("rows => rows.map(r => [...r.querySelectorAll('[role=gridcell]')].map(x => x.dataset.plays))");
        await Assert.That(rows.Length).IsEqualTo(parts.Length);
        for (var r = 0; r < rows.Length; r++)
        {
            await Assert.That(rows[r].Length).IsEqualTo(appearances.Length);
            for (var c = 0; c < appearances.Length; c++)
                await Assert.That(rows[r][c]).IsEqualTo(appearances[c].Contains(parts[r]) ? "true" : "false").Because($"{parts[r]} in section {c}");
        }
        // a cell that rests says so
        var rests = page.Page.Locator(".map-cell.rests");
        if (await rests.CountAsync() > 0)
            await Assert.That(await rests.First.GetAttributeAsync("aria-label")).EndsWith(", rests");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>Play from here, by a double-click on a section, by Shift+Space on it, and by the map header's ▶ with one of its cells selected.</summary>
    [Test]
    [Arguments("double-click")]
    [Arguments("shift-space")]
    [Arguments("header")]
    public async Task PlayFromHere_PlaysFromTheSectionsStart(string how)
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page);
        await page.Playable();
        // the order's appearances, a block each
        var appearances = view.GetProperty("appearances").EnumerateArray().Take(view.GetProperty("form").GetProperty("sectionIds").GetArrayLength()).ToArray();
        // a section past the song's first seconds, so that its start is not where the song is anyway
        var at = Enumerable.Range(0, appearances.Length).First(i => appearances[i].GetProperty("start").GetDouble() > 5 || i == appearances.Length - 1);
        var start = appearances[at].GetProperty("start").GetDouble();

        switch (how)
        {
            case "double-click":
                await Blocks(page).Nth(at).DblClickAsync();
                break;
            case "shift-space":
                await Blocks(page).Nth(at).ClickAsync();
                await page.Page.Keyboard.PressAsync("Shift+Space");
                break;
            default:
                await page.Page.Locator(".map-cell").Nth(at).ClickAsync();
                await page.Page.Locator(".map-header .map-from-here").ClickAsync();
                break;
        }

        await page.Until(async () => await page.Page.Locator("#play").GetAttributeAsync("aria-label") == "Pause", "the song playing");
        await page.Until(async () => Elapsed(await page.Page.Locator("#elapsed").TextContentAsync() ?? "0:00") is var shown && shown >= Math.Floor(start) && shown <= start + 4,
            $"the song playing from {start} s");
        // and the map's own Play shows it plays
        await Assert.That(await page.Page.Locator(".map-header button[aria-label=Pause]").CountAsync()).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheLaneAndTheGrid_AreATabStopEach_AndTheirKeysMoveTheSelection()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page);
        var count = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
        // the header's buttons enabled, which Tab passes through
        await page.Playable();
        await Assert.That(await page.Page.Locator(".map-blocks [tabindex='0']").CountAsync()).IsEqualTo(1);
        await Assert.That(await page.Page.Locator(".map-grid [tabindex='0']").CountAsync()).IsEqualTo(1);

        // into the song bar's chips by Tab from the header's last button, into Lanes ▾ from the last chip, into the ruler
        // from it, into the lane from the ruler, then along it
        await page.Page.Locator(".map-header button").Last.FocusAsync();
        await page.Page.Keyboard.PressAsync("Tab");
        await Assert.That(await Focused(page)).StartsWith("map-chip-button");
        await page.Page.Locator(".map-song-bar button").Last.FocusAsync();
        await page.Page.Keyboard.PressAsync("Tab");
        await Assert.That(await Focused(page)).StartsWith("map-lanes-button|Lanes, ");
        await page.Page.Keyboard.PressAsync("Tab");
        await Assert.That(await Focused(page)).IsEqualTo("map-ruler-track|Position");
        await page.Page.Keyboard.PressAsync("Tab");
        await Assert.That(await Focused(page)).StartsWith("map-block");
        await page.Page.Keyboard.PressAsync("ArrowRight");
        await Assert.That(await Blocks(page).Nth(1).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(await Blocks(page).Nth(0).GetAttributeAsync("aria-selected")).IsEqualTo("false");
        await page.Page.Keyboard.PressAsync("End");
        await Assert.That(await Blocks(page).Nth(count - 1).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await page.Page.Keyboard.PressAsync("Home");
        await Assert.That(await Blocks(page).Nth(0).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(await page.Page.Locator(".map-blocks [tabindex='0']").CountAsync()).IsEqualTo(1);

        // down into the grid at the section's column head, and through its cells
        await page.Page.Keyboard.PressAsync("ArrowDown");
        await Assert.That(await Focused(page)).StartsWith("map-head");
        // past the song's lanes, which are between the heads and the first part
        var songLanes = await page.Page.Locator(".map-value-lanes[data-owner='song'] [role=row]").CountAsync();
        for (var i = 0; i <= songLanes; i++) await page.Page.Keyboard.PressAsync("ArrowDown");
        await Assert.That(await Focused(page)).StartsWith("map-cell");
        await page.Page.Keyboard.PressAsync("ArrowRight");
        var cell = page.Page.Locator(".map-grid [role=row]:has(.map-row-head)").First.Locator("[role=gridcell]").Nth(1);
        await Assert.That(await cell.GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(await page.Page.Locator(".map-grid [tabindex='0']").CountAsync()).IsEqualTo(1);
        // Home to the row's head, Ctrl+Home to the corner, Escape from a cell to the corner too, and up from a column head to the lane
        await page.Page.Keyboard.PressAsync("Home");
        await Assert.That(await Focused(page)).StartsWith("map-row-head");
        await page.Page.Keyboard.PressAsync("ArrowRight");
        await page.Page.Keyboard.PressAsync("Escape");
        await Assert.That(await Focused(page)).StartsWith("map-corner");
        await page.Page.Keyboard.PressAsync("ArrowDown");
        await page.Page.Keyboard.PressAsync("ArrowRight");
        await page.Page.Keyboard.PressAsync("Control+Home");
        await Assert.That(await Focused(page)).StartsWith("map-corner");
        await page.Page.Keyboard.PressAsync("ArrowRight");
        await page.Page.Keyboard.PressAsync("ArrowRight");
        await page.Page.Keyboard.PressAsync("ArrowUp");
        await Assert.That(await Focused(page)).StartsWith("map-block");
        await Assert.That(await Blocks(page).Nth(1).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        // Alt and an arrow are the browser's, and move nothing
        await page.Page.Keyboard.PressAsync("Alt+ArrowRight");
        await Assert.That(await Blocks(page).Nth(1).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        // and out of the lane by Tab, into the grid
        await page.Page.Keyboard.PressAsync("Tab");
        await Assert.That(await page.Page.EvaluateAsync<bool>("() => document.querySelector('.map-grid').contains(document.activeElement)")).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ACellClicked_CarriesTheSelectedMark_AndItsColumnHead()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page);
        var count = view.GetProperty("appearances").GetArrayLength();
        var column = count > 1 ? 1 : 0;
        var cell = page.Page.Locator(".map-grid [role=row]:has(.map-row-head)").First.Locator("[role=gridcell]").Nth(column);

        await cell.ClickAsync();

        await Assert.That(await cell.GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(await cell.EvaluateAsync<bool>("x => x.classList.contains('is-selected') && getComputedStyle(x).boxShadow !== 'none'")).IsTrue();
        await Assert.That(await page.Page.Locator(".map-head").Nth(column).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        // and nothing else
        await Assert.That(await page.Page.Locator(".map .is-selected").CountAsync()).IsEqualTo(2);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The song asked for as JSON, with its view, only while the map is open: the first song and one after it closes as the MIDI file.</summary>
    [Test]
    public async Task ASong_IsAskedForAsJson_OnlyWhileTheMapIsOpen()
    {
        static bool IsJson(SongRequest x) => x.Accept?.Contains("application/json") == true;
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        await Assert.That(IsJson(page.Requests[0])).IsFalse();
        // the song on the page asked for again, for its view, the same song
        await Assert.That(IsJson(page.Requests[^1])).IsTrue();
        await Assert.That(page.Requests[^1].Seed).IsEqualTo(await page.Seed());

        // a new song while it is open, by the song panel's Generate, out of sight behind the editing view
        var asked = page.Requests.Count;
        var before = await page.Seed();
        await page.Page.Locator("#generate").DispatchEventAsync("click");
        await page.Until(async () => await page.Seed() != before && await page.IsGenerateEnabled(), "a new song arriving");
        await page.Settled();
        await Assert.That(page.Since(asked).All(IsJson)).IsTrue();
        // the map shows the new song, its view with it, asked for once
        await Assert.That(page.Since(asked).Count).IsEqualTo(1);

        await page.CloseMap();
        asked = page.Requests.Count;
        await page.Generate();
        await page.Settled();
        await Assert.That(page.Since(asked).Any(IsJson)).IsFalse();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task OnAPhone_MapAndEditIsOffered_AndNothingRunsOffTheScreen()
    {
        await using var page = await SongPage.Open(site, phone: true);
        await page.FirstSong();
        // offered at this width too, which opens the parts list (PhoneTest)
        await page.Until(() => page.Page.Locator("#map").IsVisibleAsync(), "the map offered");
        await Assert.That(await page.Page.Locator(".map").IsVisibleAsync()).IsFalse();
        await Assert.That(await page.Page.EvaluateAsync<int>("() => document.documentElement.scrollWidth")).IsEqualTo(360);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The page's reader of a file's notes (notes.js), against a file of known notes: two tracks, a tempo change, running status and a note-on of no velocity letting go.</summary>
    [Test]
    public async Task TheNoteReader_ReadsAFilesNotes_TheirChannelsPitchesAndTimes()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();

        // 480 ticks a beat; the first track 120 bpm, then 60 from beat 2; the second track a C on channel 1 for a beat, then,
        // by running status, an E struck at beat 1 and let go of by a note-on of no velocity at beat 3, and a drum on
        // channel 10 at beat 3, let go of by a note-off
        byte[] Number(int value)
        {
            var bytes = new List<byte> { (byte)(value & 0x7f) };
            while ((value >>= 7) > 0) bytes.Insert(0, (byte)(0x80 | (value & 0x7f)));
            return [..bytes];
        }

        byte[] Track(params byte[][] events)
        {
            var body = events.SelectMany(x => x).Concat(new byte[] { 0, 0xff, 0x2f, 0 }).ToArray();
            return [..("MTrk"u8.ToArray()), (byte)(body.Length >> 24), (byte)(body.Length >> 16), (byte)(body.Length >> 8), (byte)body.Length, ..body];
        }

        var first = Track([0, 0xff, 0x51, 3, 0x07, 0xa1, 0x20], [..Number(960), 0xff, 0x51, 3, 0x0f, 0x42, 0x40]);
        var second = Track([0, 0x90, 60, 100], [..Number(480), 0x80, 60, 0], [0, 0x90, 64, 80], [..Number(960), 64, 0], [0, 0x99, 36, 127], [..Number(10), 0x89, 36, 0]);
        byte[] file = [.."MThd"u8.ToArray(), 0, 0, 0, 6, 0, 1, 0, 2, 0x01, 0xe0, ..first, ..second];

        var notes = await page.Page.EvaluateAsync<JsonElement>("""
            async ([source, bytes]) => {
                const { readNotes } = await import(URL.createObjectURL(new Blob([source], { type: "text/javascript" })));
                return readNotes(new Uint8Array(bytes).buffer);
            }
            """, new object[] { File.ReadAllText(Path.Combine(Site.Root().FullName, "Rmg.WebApi", "Client", "notes.js")), file.Select(x => (int)x).ToArray() });

        var read = notes.EnumerateArray().Select(x => (Channel: x.GetProperty("channel").GetInt32(), Pitch: x.GetProperty("pitch").GetInt32(), Velocity: x.GetProperty("velocity").GetInt32(),
            Start: Math.Round(x.GetProperty("start").GetDouble(), 4), End: Math.Round(x.GetProperty("end").GetDouble(), 4))).ToArray();
        // beat 1 at 0.5 s, beat 2 at 1 s, beat 3 at 2 s (a beat a second from beat 2); 10 ticks after it 10/480 s
        (int, int, int, double, double)[] expected = [(0, 60, 100, 0, 0.5), (0, 64, 80, 0.5, 2), (9, 36, 127, 2, Math.Round(2 + 10 / 480.0, 4))];
        await Assert.That(read).IsEquivalentTo(expected, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        // and the song's own, every note inside it
        var song = await page.Page.EvaluateAsync<double[]>("""
            async (source) => {
                const { readNotes } = await import(URL.createObjectURL(new Blob([source], { type: "text/javascript" })));
                const notes = readNotes(await (await fetch(document.getElementById("download").href)).arrayBuffer());
                return [notes.length, Math.min(...notes.map((x) => x.start)), Math.max(...notes.map((x) => x.end))];
            }
            """, File.ReadAllText(Path.Combine(Site.Root().FullName, "Rmg.WebApi", "Client", "notes.js")));
        await Assert.That(song[0]).IsGreaterThan(100);
        await Assert.That(song[1]).IsGreaterThanOrEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }
}
