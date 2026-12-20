using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     The page on a phone's width: everything on it within the screen, the mixer's rows among it; and the editing view there,
///     the parts list (interaction §7): the lane with its ⋯, the section selected's chords and its parts, a row each with its
///     take's state, ‹ ⚄ ›, mute and solo, the header's switch, and Changes as a sheet whose rows offer ✕ and Hear it.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class PhoneTest(Site site)
{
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

    /// <summary>The takes a request asked for, each "section part take", and "@ordinal" for one appearance's; none, empty.</summary>
    private static string[] Takes(SongRequest request) =>
        request.Body.TryGetProperty("takes", out var takes)
            ? [..takes.EnumerateArray().Select(x =>
                $"{x.GetProperty("section").GetInt64()} {x.GetProperty("part").GetString()} {x.GetProperty("take").GetInt64()}{(x.TryGetProperty("appearance", out var at) ? $"@{at.GetProperty("ordinal").GetInt32()}" : "")}")]
            : [];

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

    /// <summary>
    ///     The editing view opened on a phone by Map & edit, a song of three sections at least, one of them played more than
    ///     once, its parts list shown: its view as the server answered it.
    /// </summary>
    private static async Task<JsonElement> OpenList(SongPage page)
    {
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "Map & edit offered on a phone");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        for (var tries = 0; ; tries++)
        {
            var view = (await response.JsonAsync())!.Value.GetProperty("view").Clone();
            var blocks = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
            if ((blocks >= 3 && LaterAppearance(view) >= 0) || tries == 12)
            {
                await page.Until(async () => await page.Page.Locator(".map-blocks .map-block").CountAsync() == blocks, "the lane showing the song's sections");
                await page.Until(() => page.Page.Locator(".map-phone-part").First.IsVisibleAsync(), "the parts list");
                return view;
            }
            // the song panel's Generate, out of sight behind the editing view
            response = await page.Page.RunAndWaitForResponseAsync(() => page.Page.Locator("#generate").DispatchEventAsync("click"), IsView);
            await page.Until(() => page.IsGenerateEnabled(), "the next song arriving");
        }
    }

    /// <summary>The block of a column selected on the lane by a tap, the parts list showing its section.</summary>
    private static async Task SelectBlock(SongPage page, int column)
    {
        await page.Page.Locator(".map-blocks .map-block").Nth(column).Locator(".map-block-name").ClickAsync();
        await page.Until(async () => await page.Page.Locator(".map-blocks .map-block").Nth(column).GetAttributeAsync("aria-selected") == "true", "the block selected");
    }

    /// <summary>The first part's row in the list with takes of its own: its part.</summary>
    private static async Task<string> TakingPart(SongPage page) =>
        (await page.Page.Locator(".map-phone-part:has(.map-take-roll)").First.GetAttributeAsync("data-part"))!;

    private static ILocator Row(SongPage page, string part) => page.Page.Locator($".map-phone-part[data-part='{part}']");

    private static Task<string> State(SongPage page, string part) => Row(page, part).Locator(".map-take-state").InnerTextAsync();

    /// <summary>Nothing of the page wider than the screen, nor past its edge, and no scrolling across: what is shown's names, none.</summary>
    private static async Task NothingRunsOff(SongPage page)
    {
        await Assert.That(await page.Page.EvaluateAsync<int>("() => document.documentElement.scrollWidth")).IsEqualTo(360);
        var past = await page.Page.EvaluateAsync<string[]>(
            "() => [...document.querySelectorAll('body *')]" +
            ".filter(x => { const r = x.getBoundingClientRect(); return r.width > 0 && r.height > 0 && (r.right > innerWidth + 0.5 || r.left < -0.5); })" +
            ".map(x => x.className || x.tagName)");
        await Assert.That(past).IsEmpty();
    }

    [Test]
    public async Task OnAPhone_WithEveryPanelOpen_NothingRunsOffTheScreen()
    {
        await using var page = await SongPage.Open(site, phone: true);
        await page.FirstSong();
        await page.Page.EvaluateAsync("() => document.querySelectorAll('details').forEach(x => x.open = true)");
        await page.Until(() => page.Page.Locator("#mixer tr").CountAsync().ContinueWith(x => x.Result > 0), "the mixer's rows");

        // the page as wide as the screen, and no control past its edge, the mixer's too, which no longer scrolls
        await Assert.That(await page.Page.EvaluateAsync<int>("() => document.documentElement.scrollWidth")).IsEqualTo(360);
        var past = await page.Page.EvaluateAsync<string[]>(
            "() => [...document.querySelectorAll('button, input, select, canvas, output, .chip')]" +
            ".filter(x => { const r = x.getBoundingClientRect(); return r.width > 0 && r.right > innerWidth; })" +
            ".map(x => x.id || x.getAttribute('aria-label') || x.textContent)");
        await Assert.That(past).IsEmpty();
        // every song setting on a line of its own, its name beside its slider or list and its value
        var split = await page.Page.EvaluateAsync<string[]>(
            "() => [...document.querySelectorAll('.setting')].filter(row => { const name = row.querySelector('.setting-name').getBoundingClientRect();" +
            " return [...row.querySelectorAll('input[type=range], select, output')].some(x => { const r = x.getBoundingClientRect(); return Math.abs(r.top + r.height / 2 - name.top - name.height / 2) > 8; })" +
            " || name.height > 24; }).map(row => row.querySelector('.setting-name').textContent)");
        await Assert.That(split).IsEmpty();
        // a part's given switch, as wide as a finger gets it, clear of the part's name
        var crowded = await page.Page.EvaluateAsync<string[]>(
            "() => [...document.querySelectorAll('#mixer tr.part')].filter(row => row.querySelector('.given input').getBoundingClientRect().right > row.querySelector('th').getBoundingClientRect().left)" +
            ".map(row => row.querySelector('th').textContent)");
        await Assert.That(crowded).IsEmpty();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task OnAPhone_TheSongPanel_IsALineEach_ForTheSong_ItsButtonsRatingAndShare_ItsHarmonyAndVolume_WhereItIsWithItsTimes_AndItsDownloads()
    {
        await using var page = await SongPage.Open(site, phone: true);
        await page.FirstSong();

        // each line's controls side by side, and each line under the one before it
        string[][] lines = [["generate", "autoplay", "seed"], ["previous", "play", "stop", "next", "like", "dislike", "share"], ["harmony", "volume"],
            ["elapsed", "seek", "total"], ["download", "export-mp3", "bitrate"]];
        var tops = await page.Page.EvaluateAsync<double[][]>(
            "lines => lines.map(ids => ids.map(id => { const r = document.getElementById(id).getBoundingClientRect(); return r.top + r.height / 2; }))", lines);
        for (var i = 0; i < lines.Length; i++)
        {
            foreach (var middle in tops[i]) await Assert.That(Math.Abs(middle - tops[i][0])).IsLessThan(8);
            if (i > 0) await Assert.That(tops[i].Min()).IsGreaterThan(tops[i - 1].Max() + 8);
        }

        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task OnAPhone_Share_IsAnIcon_ThatSaysWhatItDidBesideItself()
    {
        await using var page = await SongPage.Open(site, phone: true);
        await page.Page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await page.FirstSong();

        var label = page.Page.Locator("#share-label");
        await Assert.That(await label.BoundingBoxAsync() is { Width: <= 1 }).IsTrue();
        await page.Page.Locator("#share").ClickAsync();
        await page.Until(async () => await label.BoundingBoxAsync() is { Width: > 20 }, "Share saying what it did");
        await Assert.That(await label.TextContentAsync()).IsEqualTo("Copied");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task OnAPhone_Share_HandsTheLinkToTheShareSheet()
    {
        await using var page = await SongPage.Open(site, phone: true, script: "navigator.share = (data) => { window.shared = data.url; return Promise.resolve(); };");
        await page.FirstSong();

        await page.Page.Locator("#share").ClickAsync();
        await page.Until(async () => await page.Page.EvaluateAsync<string?>("() => window.shared ?? null") is not null, "the link handed to the share sheet");
        await Assert.That(await page.Page.EvaluateAsync<string>("() => window.shared")).Contains("settings=");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task OnAPhone_TheGenreEditor_FillsTheScreen_AndNothingRunsOffIt()
    {
        await using var page = await SongPage.Open(site, phone: true);
        await page.FirstSong();
        var dialog = await page.FromManager("Presets", "Reggae", "Duplicate");

        var box = await dialog.BoundingBoxAsync();
        await Assert.That(box!.Width).IsEqualTo(360).Within(1);
        var past = await page.Page.EvaluateAsync<string[]>(
            "() => [...document.querySelectorAll('dialog.genre-dialog button, dialog.genre-dialog input, dialog.genre-dialog select')]" +
            ".filter(x => { const r = x.getBoundingClientRect(); return r.width > 0 && r.right > innerWidth; })" +
            ".map(x => x.getAttribute('aria-label') || x.textContent)");
        await Assert.That(past).IsEmpty();
        if (Environment.GetEnvironmentVariable("RMG_SCREENSHOTS") is { } directory)
            await page.Page.ScreenshotAsync(new() { Path = Path.Combine(directory, "genre-editor-phone.png") });
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task OnAPhone_AnEditedLink_OffersMapAndEdit_WhichOpensThePartsList()
    {
        await using var page = await SongPage.Open(site, phone: true);
        await page.Page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await OpenList(page);
        var part = await TakingPart(page);
        await Remade(page, () => Row(page, part).Locator(".map-take-roll").ClickAsync());
        await page.CloseMap();
        await page.Page.Locator("#share").ClickAsync();
        await page.Until(async () => await page.Page.Locator("#share-label").TextContentAsync() == "Copied", "the link copied");
        var copied = new Uri(await page.Page.EvaluateAsync<string>("() => navigator.clipboard.readText()"));

        await using var opened = await SongPage.Open(site, SongPage.PathOf(copied.ToString()), phone: true);
        await opened.FirstSong();
        await opened.Until(async () => (await opened.Status()).StartsWith("An edited song: 1 change."), "the edited link said");
        await Assert.That(await opened.Status()).DoesNotContain("wider screen");
        var mapAndEdit = opened.Page.Locator("#status-actions").GetByRole(AriaRole.Button, new() { Name = "Map & edit", Exact = true });
        await Assert.That(await mapAndEdit.IsVisibleAsync()).IsTrue();
        await mapAndEdit.ClickAsync();

        // the list, not the lanes and the grid; the first section selected, its parts' rows saying the take
        await opened.Until(() => opened.Page.Locator(".map-phone-part").First.IsVisibleAsync(), "the parts list");
        await Assert.That(await opened.Page.Locator(".map-grid").IsVisibleAsync()).IsFalse();
        await Assert.That(await opened.Page.Locator(".map-detail").IsVisibleAsync()).IsFalse();
        await Assert.That(await opened.Page.Locator(".map-blocks .map-block").First.GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(await opened.Page.Locator(".map-phone-chords .map-chord").CountAsync()).IsGreaterThan(0);
        await opened.Until(async () => (await opened.Page.Locator(".map-phone-changes").TextContentAsync()) == "Changes (1)", "Changes counted in the header");
        await Assert.That(await opened.Page.Locator(".map-phone-part .map-take-state").AllInnerTextsAsync()).Contains("Take 1");
        await Assert.That(page.Errors).IsEmpty();
        await Assert.That(opened.Errors).IsEmpty();
    }

    [Test]
    public async Task OnAPhone_ARowsDie_RollsItsPartAtEvery_AndAtThisByTheHeadersSwitch_AndItsArrowsStep()
    {
        await using var page = await SongPage.Open(site, phone: true);
        var view = await OpenList(page);
        var column = LaterAppearance(view);
        var appearance = view.GetProperty("appearances")[column];
        var section = appearance.GetProperty("section").GetInt64();
        var ordinal = appearance.GetProperty("ordinal").GetInt32();
        await SelectBlock(page, column);
        var part = await TakingPart(page);

        // at Every: every appearance's take
        var request = await Remade(page, () => Row(page, part).Locator(".map-take-roll").ClickAsync());
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} {part} 1"]);
        await page.Until(async () => (await State(page, part)).StartsWith("Take 1"), "the row saying take 1");

        // the header's switch at This: the next take this appearance's alone
        var reach = page.Page.Locator(".map-phone-reach");
        await Assert.That(await reach.IsVisibleAsync()).IsTrue();
        await reach.Locator(".map-reach-option[data-reach='this']").ClickAsync();
        await Assert.That(await reach.Locator(".map-reach-option[data-reach='this']").GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        await Assert.That(await page.Page.Locator(".map-phone-name").TextContentAsync()).StartsWith("The ");
        request = await Remade(page, () => Row(page, part).Locator(".map-take-roll").ClickAsync());
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} {part} 1", $"{section} {part} 2@{ordinal}"]);
        await page.Until(async () => (await State(page, part)).StartsWith("Take 2, this "), "the row saying this appearance's take 2");

        // ‹ to take 1 at this appearance, asked for; › to take 2 again, its answer kept, nothing asked
        request = await Remade(page, () => Row(page, part).Locator(".map-take-previous").ClickAsync());
        await Assert.That(Takes(request!)).IsEquivalentTo([$"{section} {part} 1", $"{section} {part} 1@{ordinal}"]);
        await page.Until(async () => (await State(page, part)).StartsWith("Take 1, this "), "the row saying take 1");
        request = await Remade(page, () => Row(page, part).Locator(".map-take-next").ClickAsync());
        await Assert.That(request).IsNull();
        await page.Until(async () => (await State(page, part)).StartsWith("Take 2, this "), "the row saying take 2 again");

        // at Every again, the row says every appearance's take
        await reach.Locator(".map-reach-option[data-reach='every']").ClickAsync();
        await page.Until(async () => (await State(page, part)).StartsWith("Take 1"), "the row at Every");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task OnAPhone_TheChangesSheet_HearsATake_AndItsCrossRemovesIt()
    {
        await using var page = await SongPage.Open(site, phone: true);
        var view = await OpenList(page);
        // a take of a later appearance of a section played more than once, which starts well into the song
        var appearances = view.GetProperty("appearances");
        var column = LaterAppearance(view);
        await SelectBlock(page, column);
        await page.Page.Locator(".map-phone-reach .map-reach-option[data-reach='this']").ClickAsync();
        var part = await TakingPart(page);
        await Remade(page, () => Row(page, part).Locator(".map-take-roll").ClickAsync());

        var opening = page.Page.Locator(".map-phone-changes");
        await opening.ClickAsync();
        var sheet = page.Page.Locator(".map-inspector");
        await page.Until(() => sheet.IsVisibleAsync(), "the Changes sheet");
        await Assert.That(await sheet.GetAttributeAsync("role")).IsEqualTo("dialog");
        await Assert.That(await opening.GetAttributeAsync("aria-expanded")).IsEqualTo("true");
        await Assert.That(await page.Page.EvaluateAsync<bool>("() => document.querySelector('.map-main').inert")).IsTrue();
        await Assert.That(await page.Page.Locator(".map-tabs").IsVisibleAsync()).IsFalse();
        var row = sheet.Locator(".map-take-row");
        await Assert.That(await row.CountAsync()).IsEqualTo(1);
        // the row offers ✕ and Hear it alone, its target no button
        await Assert.That(await row.Locator("button").EvaluateAllAsync<string[]>("xs => xs.map(x => x.className)")).IsEquivalentTo(["map-remove", "map-hear-it"]);
        await NothingRunsOff(page);

        // Hear it plays from the take's appearance
        var seconds = view.GetProperty("seconds").GetDouble();
        var start = appearances[column].GetProperty("start").GetDouble();
        await Assert.That(start).IsGreaterThan(4);
        await page.Playable();
        await row.Locator(".map-hear-it").ClickAsync();
        await page.Until(async () => await page.Page.EvaluateAsync<double>("() => Number(getComputedStyle(document.querySelector('.map-lanes')).getPropertyValue('--at') || 0)") * seconds is var at
            && at > 0 && at >= start - 0.3 && at < start + 2, $"playing from {start:0.00} s");
        await page.Page.Locator(".map-header").GetByRole(AriaRole.Button, new() { Name = "Pause", Exact = true }).ClickAsync();

        // ✕ takes it out, no changes left; Esc closes the sheet, the list as the song made it and no longer inert
        await Remade(page, () => row.Locator(".map-remove").ClickAsync());
        await page.Until(async () => await sheet.Locator(".map-no-changes").CountAsync() == 1, "no changes");
        await page.Page.Keyboard.PressAsync("Escape");
        await Assert.That(await sheet.IsVisibleAsync()).IsFalse();
        await Assert.That(await page.Page.EvaluateAsync<bool>("() => document.querySelector('.map-main').inert")).IsFalse();
        await Assert.That(await State(page, part)).IsEqualTo("Chosen by the song");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>Every message the page sends its synthesizer, kept as it can be read, in window.posted.</summary>
    private const string Posted = """
        window.posted = [];
        const post = MessagePort.prototype.postMessage;
        MessagePort.prototype.postMessage = function (message, ...rest) {
            try { window.posted.push(JSON.stringify(message)); } catch { }
            return post.call(this, message, ...rest);
        };
        """;

    /// <summary>The synthesizer's messages muting a channel since some were sent.</summary>
    private static Task<string[]> MutedSince(SongPage page, int before) =>
        page.Page.EvaluateAsync<string[]>("before => window.posted.slice(before).filter(x => x.includes('\"parameter\":\"isMuted\",\"value\":true'))", before);

    [Test]
    public async Task OnAPhone_ARowsMuteAndSolo_AreThePartsPanels()
    {
        await using var page = await SongPage.Open(site, phone: true, script: Posted);
        await OpenList(page);
        var part = await TakingPart(page);
        var mute = Row(page, part).Locator(".listen").First;
        var solo = Row(page, part).Locator(".listen").Last;
        var name = (await mute.GetAttributeAsync("aria-label"))!;
        // as large as a finger needs
        var box = (await mute.BoundingBoxAsync())!;
        await Assert.That(Math.Min(box.Width, box.Height)).IsGreaterThanOrEqualTo(44);

        // the mute silencing the part: a channel muted
        var before = await page.Page.EvaluateAsync<int>("() => window.posted.length");
        await mute.ClickAsync();
        await Assert.That(await mute.GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        await page.Until(async () => (await MutedSince(page, before)).Length > 0, "a channel muted");
        await solo.ClickAsync();
        await Assert.That(await solo.GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        await solo.ClickAsync();
        await Assert.That(await solo.GetAttributeAsync("aria-pressed")).IsEqualTo("false");
        // the parts panel's own, pressed there too; a press there shows in the list, and no channel is muted then
        await Assert.That(await page.Page.Locator($"#mixer button[aria-label='{name}']").GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        before = await page.Page.EvaluateAsync<int>("() => window.posted.length");
        await page.Page.Locator($"#mixer button[aria-label='{name}']").DispatchEventAsync("click");
        await Assert.That(await mute.GetAttributeAsync("aria-pressed")).IsEqualTo("false");
        await page.Until(async () => await page.Page.EvaluateAsync<int>("() => window.posted.length") > before, "the synthesizer told");
        await Assert.That(await MutedSince(page, before)).IsEmpty();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task OnAPhone_ThePartsList_AndASectionsMenu_RunNothingOffTheScreen()
    {
        await using var page = await SongPage.Open(site, phone: true);
        await OpenList(page);
        await NothingRunsOff(page);
        var directory = Environment.GetEnvironmentVariable("RMG_SCREENSHOTS");
        if (directory is not null)
            await page.Page.ScreenshotAsync(new() { Path = Path.Combine(directory, "parts-list-phone.png"), FullPage = true });

        // the last block's ⋯: its order's actions, within the screen
        var blocks = page.Page.Locator(".map-blocks .map-block");
        await blocks.Last.Locator(".map-more").ClickAsync();
        var menu = page.Page.Locator(".map-menu");
        await page.Until(() => menu.IsVisibleAsync(), "the block's menu");
        await Assert.That(await menu.GetByRole(AriaRole.Menuitem).AllTextContentsAsync()).Contains("Move earlier");
        await NothingRunsOff(page);
        if (directory is not null)
            await page.Page.ScreenshotAsync(new() { Path = Path.Combine(directory, "parts-list-phone-menu.png"), FullPage = true });

        // Move earlier from it: the order changed, one change in the header
        await Remade(page, () => menu.GetByRole(AriaRole.Menuitem, new() { Name = "Move earlier" }).ClickAsync());
        await page.Until(async () => (await page.Page.Locator(".map-phone-changes").TextContentAsync()) == "Changes (1)", "the move counted");
        await Assert.That(page.Errors).IsEmpty();
    }
}
