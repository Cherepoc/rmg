using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     The editing view's lanes as wide as the song is long (full-window §2 and §3): scrolled across, their heads staying
///     put; the overview's window over what they show, a click on it scrolling them; the playhead followed while the song
///     plays, until a scroll of yours; − Fit + and their keys, remembered; and the inspector beside the map where the
///     window is wide, under it where it is not; a block's ⋯ menu wholly in sight, the scroller clipping none of it.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class EditorScrollTest(Site site)
{
    /// <summary>A song of a few minutes, longer than the window's room at 16 pixels a second.</summary>
    private const string LongSong = "?song=7Fq2#edit";

    /// <summary>The long song in the editing view, its sections shown.</summary>
    private static async Task<SongPage> OpenLong(Site site, int width = 1280, int height = 720)
    {
        var page = await SongPage.Open(site, LongSong);
        await page.Page.SetViewportSizeAsync(width, height);
        await page.Until(() => page.Page.Locator(".map").IsVisibleAsync(), "the view open");
        await page.Until(async () => await page.Page.Locator(".map-block").CountAsync() > 0, "the map showing the song's sections");
        return page;
    }

    /// <summary>The lanes' scroller: where it is scrolled to, how wide it is, how wide what it scrolls is, and its heads' width.</summary>
    private static Task<double[]> Scroller(SongPage page) => page.Page.EvaluateAsync<double[]>(
        "() => { const s = document.querySelector('.map-scroller'); return [s.scrollLeft, s.clientWidth, s.scrollWidth, parseFloat(getComputedStyle(s).scrollPaddingLeft)]; }");

    private static Task ScrollTo(SongPage page, double x) => page.Page.EvaluateAsync("x => document.querySelector('.map-scroller').scrollLeft = x", x);

    /// <summary>The first block's width, which the scale sets.</summary>
    private static Task<double> BlockWidth(SongPage page) => page.Page.EvaluateAsync<double>("() => document.querySelector('.map-block').getBoundingClientRect().width");

    /// <summary>Where the lanes' playhead is, from the left of the part of their tracks the window shows, in pixels.</summary>
    private static Task<double> PlayheadIn(SongPage page) => page.Page.EvaluateAsync<double>(
        "() => { const s = document.querySelector('.map-scroller'); const head = parseFloat(getComputedStyle(s).scrollPaddingLeft);"
        + " return document.querySelector('.map-lanes > .map-playhead').getBoundingClientRect().left + 1 - s.getBoundingClientRect().left - head; }");

    [Test]
    public async Task ALongSong_ScrollsAcross_ItsHeadsStayingPut_AndTheOverviewsWindowFollows()
    {
        await using var page = await OpenLong(site);
        var (left, width, total, head) = await Scroller(page) is var s ? (s[0], s[1], s[2], s[3]) : default;
        await Assert.That(total).IsGreaterThan(width + 500);
        await Assert.That(left).IsEqualTo(0);

        const string heads = "() => [...document.querySelectorAll('.map-lanes .map-lane-head, .map-corner, .map-row-head')].map(x => x.getBoundingClientRect().left)";
        var before = await page.Page.EvaluateAsync<double[]>(heads);
        var block = await page.Page.EvaluateAsync<double>("() => document.querySelector('.map-block').getBoundingClientRect().left");
        await ScrollTo(page, 500);
        await page.Until(async () => (await Scroller(page))[0] == 500, "the lanes scrolled");
        await Assert.That(await page.Page.EvaluateAsync<double[]>(heads)).IsEquivalentTo(before, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(await page.Page.EvaluateAsync<double>("() => document.querySelector('.map-block').getBoundingClientRect().left")).IsEqualTo(block - 500).Within(0.5);

        // the overview's window: as wide a share of it as the part shown is of the song, from as far in
        const string shares = "() => { const o = document.querySelector('.map-overview').getBoundingClientRect(), w = document.querySelector('.map-window').getBoundingClientRect();"
            + " return [(w.left - o.left) / o.width, w.width / o.width]; }";
        var track = total - head;
        await page.Until(async () => Math.Abs((await page.Page.EvaluateAsync<double[]>(shares))[0] - 500 / track) < 0.005, "the window following the scroll");
        await Assert.That((await page.Page.EvaluateAsync<double[]>(shares))[1]).IsEqualTo((width - head) / track).Within(0.005);

        // a click on the overview scrolls the lanes, its time a quarter in from the left of what they show
        var overview = (await page.Page.Locator(".map-overview").BoundingBoxAsync())!;
        // at a whole pixel, as the browser gives the click, a pixel of the overview many of the lanes'
        var x = MathF.Round(overview.X + overview.Width * 0.6f);
        await page.Page.Mouse.ClickAsync(x, overview.Y + overview.Height / 2);
        var wanted = Math.Min((x - overview.X) / overview.Width * track - 0.25 * (width - head), total - width);
        await page.Until(async () => Math.Abs((await Scroller(page))[0] - wanted) < 2, $"the lanes scrolled to {wanted}");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ThePlayhead_IsFollowedWhileTheSongPlays_UntilAScrollOfYours_AndAgainFromPlayFromHere()
    {
        await using var page = await OpenLong(site);
        await page.Playable();
        // at the widest scale, a section well past the start
        await page.Page.Locator(".map-zoom-in").ClickAsync();
        await page.Page.Locator(".map-zoom-in").ClickAsync();
        var starts = await page.Page.Locator(".map-blocks .map-block").EvaluateAllAsync<double[]>("xs => xs.map(x => Number(x.dataset.start))");
        var at = Array.FindIndex(starts, x => x > 30);
        await page.Page.Locator(".map-blocks .map-block").Nth(at).ClickAsync();
        // its start near the right edge of what the lanes show, then played from
        var (_, width, _, head) = await Scroller(page) is var s ? (s[0], s[1], s[2], s[3]) : default;
        var visible = width - head;
        await ScrollTo(page, starts[at] * 64 - 0.92 * visible);
        await page.Page.Locator(".map-header .map-from-here").ClickAsync();
        await page.Until(async () => await page.Page.Locator("#play").GetAttributeAsync("aria-label") == "Pause", "the song playing");
        await page.Until(async () => await PlayheadIn(page) is var x && x > 0.2 * visible && x < 0.35 * visible, "the lanes following the playhead, a quarter in");

        // a scroll of yours, past the playhead: the lanes stay where you put them
        var lanes = (await page.Page.Locator(".map-scroller").BoundingBoxAsync())!;
        await page.Page.Mouse.MoveAsync(lanes.X + lanes.Width / 2, lanes.Y + 40);
        var before = (await Scroller(page))[0];
        await page.Page.Mouse.WheelAsync((float)(visible * 0.6), 0);
        await page.Until(async () => (await Scroller(page))[0] > before + 100, "the lanes scrolled by the wheel");
        await page.Page.WaitForTimeoutAsync(1500);
        await Assert.That(await PlayheadIn(page)).IsLessThan(0);
        await Assert.That(await page.Page.Locator("#play").GetAttributeAsync("aria-label")).IsEqualTo("Pause");

        // Play from here follows it again
        await page.Page.Locator(".map-header .map-from-here").ClickAsync();
        await page.Until(async () => await PlayheadIn(page) is var x && x >= 0 && x < visible, "the lanes following the playhead again");
        await page.Page.Locator(".map-header").GetByRole(Microsoft.Playwright.AriaRole.Button, new() { Name = "Stop", Exact = true }).ClickAsync();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ZoomOut_Halves_ZoomIn_Doubles_Fit_FitsTheRoom_AndTheScaleIsRemembered()
    {
        await using var page = await OpenLong(site);
        var at16 = await BlockWidth(page);
        await Assert.That(await page.Page.Locator(".map-fit").GetAttributeAsync("aria-pressed")).IsEqualTo("false");

        await page.Page.Locator(".map-zoom-out").ClickAsync();
        await Assert.That(await BlockWidth(page)).IsEqualTo(at16 / 2).Within(1);
        await page.Page.Locator(".map-zoom-in").ClickAsync();
        await page.Page.Locator(".map-zoom-in").ClickAsync();
        await Assert.That(await BlockWidth(page)).IsEqualTo(at16 * 2).Within(1);

        // the keys, where the map has focus: − narrower, = wider, 0 the whole song
        await page.Page.Locator(".map-blocks .map-block").First.ClickAsync();
        await page.Page.Keyboard.PressAsync("-");
        await Assert.That(await BlockWidth(page)).IsEqualTo(at16).Within(1);
        await page.Page.Keyboard.PressAsync("=");
        await Assert.That(await BlockWidth(page)).IsEqualTo(at16 * 2).Within(1);

        // kept in this browser, the song laid out at it again
        await page.Page.ReloadAsync();
        await page.Until(async () => await page.Page.Locator(".map-block").CountAsync() > 0, "the map showing the song's sections");
        await Assert.That(await page.Page.EvaluateAsync<string>("() => localStorage.getItem('rmg.map.scale')")).IsEqualTo("32");
        await page.Until(async () => Math.Abs(await BlockWidth(page) - at16 * 2) < 1, "the lanes at 32 pixels a second");

        await page.Page.Locator(".map-blocks .map-block").First.ClickAsync();
        await page.Page.Keyboard.PressAsync("0");
        var (_, width, total, _) = await Scroller(page) is var s ? (s[0], s[1], s[2], s[3]) : default;
        await Assert.That(total).IsEqualTo(width);
        await Assert.That(await page.Page.Locator(".map-fit").GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        await page.Page.ReloadAsync();
        await page.Until(async () => await page.Page.Locator(".map-block").CountAsync() > 0, "the map showing the song's sections");
        await Assert.That(await page.Page.Locator(".map-fit").GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        await page.Until(async () => (await Scroller(page)) is var after && after[1] == after[2], "the lanes fitting the room");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task WhereTheWindowIsWide_TheInspectorIsBesideTheMap_AndStaysInView_ElseUnderIt()
    {
        await using var page = await OpenLong(site, 1280, 600);
        const string boxes = "() => [document.querySelector('.map-scroller'), document.querySelector('.map-detail'), document.querySelector('.map-inspector'), document.querySelector('.map-header')]"
            + ".map(x => x.getBoundingClientRect()).flatMap(r => [r.left, r.right, r.top, r.bottom])";
        var at = await page.Page.EvaluateAsync<double[]>(boxes);
        // the inspector's left past the lanes' right
        await Assert.That(at[8]).IsGreaterThanOrEqualTo(at[1]);
        await page.Page.EvaluateAsync("() => window.scrollTo(0, 300)");
        await page.Until(() => page.Page.EvaluateAsync<bool>("() => window.scrollY > 100"), "the page scrolled");
        at = await page.Page.EvaluateAsync<double[]>(boxes);
        // under the header, in view
        await Assert.That(at[10]).IsEqualTo(at[15]).Within(1);
        await Assert.That(at[11]).IsLessThanOrEqualTo(600);

        await page.Page.EvaluateAsync("() => window.scrollTo(0, 0)");
        await page.Page.SetViewportSizeAsync(1100, 600);
        await page.Until(async () => (await page.Page.EvaluateAsync<double[]>(boxes)) is var under && under[10] >= under[7], "the inspector under the detail");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ABlocksMenu_AtTheWindowsBottom_OpensWhollyInSight()
    {
        await using var page = await OpenLong(site);
        var block = page.Page.Locator(".map-block").First;
        // a window of a few lanes' height, the room under the blocks less than a menu's, which one dropped from them would
        // run past, the lanes' scroller clipping it
        await page.Page.SetViewportSizeAsync(1280, 400);
        await block.ClickAsync();
        await block.Locator(".map-more").ClickAsync();
        var menu = page.Page.Locator(".map-menu");
        await page.Until(() => menu.IsVisibleAsync(), "the block's menu");
        var room = await block.EvaluateAsync<double>("x => innerHeight - x.getBoundingClientRect().bottom");
        await Assert.That(room).IsLessThan(await menu.EvaluateAsync<double>("x => x.offsetHeight"));

        // every item within the window, under the view's bar, and what is seen at its middle and its corners
        const string seen = "x => { const r = x.getBoundingClientRect(), bar = document.querySelector('.map-header').getBoundingClientRect().bottom;"
            + " const inside = r.top >= bar - 0.5 && r.bottom <= innerHeight + 0.5 && r.left >= 0 && r.right <= document.documentElement.clientWidth + 0.5;"
            + " const points = [[r.left + r.width / 2, r.top + r.height / 2], [r.left + 2, r.top + 2], [r.right - 2, r.top + 2], [r.left + 2, r.bottom - 2], [r.right - 2, r.bottom - 2]];"
            + " const hidden = points.map(([px, py]) => document.elementFromPoint(px, py)).filter(e => !x.closest('.map-menu').contains(e));"
            + " return inside && hidden.length === 0 ? '' : `${x.textContent} at ${r.top}-${r.bottom} under ${bar} in ${innerHeight}, covered by ${hidden.map(e => e?.className ?? 'nothing')}`; }";
        var items = menu.GetByRole(AriaRole.Menuitem);
        // Play from here, the order's four actions and the two concerns' takes
        await Assert.That(await items.CountAsync()).IsEqualTo(7);
        for (var i = 0; i < 7; i++)
            await Assert.That(await items.Nth(i).EvaluateAsync<string>(seen)).IsEqualTo("");
        await Assert.That(page.Errors).IsEmpty();
    }
}
