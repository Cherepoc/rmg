using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     The scroll row under the editing view's lanes (daw §2, step B): its bar over their tracks alone, theirs hidden, − Fit +
///     in its head; on the window's bottom over a tall grid, its room above it; kept in step with the lanes both ways, a
///     scroll of it a scroll of yours, which stops them following the playhead; as far to scroll as they are at every scale
///     and width; − and + keeping the cursor where it is in view, the view's middle otherwise; none on a phone.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class ScrollRowTest(Site site)
{
    /// <summary>The lanes' scroller and the scroll row's bar: where each is scrolled to and how far each scrolls.</summary>
    private static Task<double[]> Scrolls(SongPage page) => page.Page.EvaluateAsync<double[]>(
        "() => [document.querySelector('.map-scroller'), document.querySelector('.map-scroll-bar')].flatMap(x => [x.scrollLeft, x.scrollWidth - x.clientWidth])");

    /// <summary>How wide the part of the lanes' tracks the window shows is, and their whole width, in pixels.</summary>
    private static Task<double[]> Widths(SongPage page) => page.Page.EvaluateAsync<double[]>(
        "() => { const s = document.querySelector('.map-scroller'), head = parseFloat(getComputedStyle(s).scrollPaddingLeft);"
        + " return [s.clientWidth - head, s.scrollWidth - head]; }");

    private static Task ScrollLanes(SongPage page, double x) => page.Page.EvaluateAsync("x => document.querySelector('.map-scroller').scrollLeft = x", x);

    private static Task ScrollBar(SongPage page, double x) => page.Page.EvaluateAsync("x => document.querySelector('.map-scroll-bar').scrollLeft = x", x);

    [Test]
    public async Task TheRow_SpansTheTracksAlone_ItsHeadHoldingMinusFitPlus_AndTheLanesOwnBarIsHidden()
    {
        var (page, _) = await CursorTest.Open(site);
        await using var _page = page;
        // the bar from where the lanes' tracks start to the scroller's right
        var boxes = await page.Page.EvaluateAsync<double[]>(
            "() => { const s = document.querySelector('.map-scroller'), head = parseFloat(getComputedStyle(s).scrollPaddingLeft), r = s.getBoundingClientRect(), b = document.querySelector('.map-scroll-bar').getBoundingClientRect();"
            + " return [r.left + head, r.left + s.clientWidth, b.left, b.right, b.height]; }");
        await Assert.That(boxes[2]).IsEqualTo(boxes[0]).Within(0.5);
        await Assert.That(boxes[3]).IsEqualTo(boxes[1]).Within(0.5);
        await Assert.That(boxes[4]).IsEqualTo(16).Within(0.5);

        // − Fit + in its head, none in the header
        var head = page.Page.Locator(".map-scroll-row .map-scroll-head");
        foreach (var name in new[] { "Zoom out", "Fit", "Zoom in" })
        {
            await Assert.That(await head.GetByRole(AriaRole.Button, new() { Name = name, Exact = true }).IsVisibleAsync()).IsTrue();
            await Assert.That(await page.Page.Locator(".map-header").GetByRole(AriaRole.Button, new() { Name = name, Exact = true }).CountAsync()).IsEqualTo(0);
        }

        // its bar no stop of Tab's nor told of; the lanes' own bar taking no room
        var bar = page.Page.Locator(".map-scroll-bar");
        await Assert.That(await bar.GetAttributeAsync("tabindex")).IsEqualTo("-1");
        await Assert.That(await bar.GetAttributeAsync("aria-hidden")).IsEqualTo("true");
        await Assert.That(await page.Page.EvaluateAsync<double>("() => { const s = document.querySelector('.map-scroller'); return s.offsetHeight - s.clientHeight; }")).IsEqualTo(0);
        await Assert.That(await page.Page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('.map-scroller')).scrollbarWidth")).IsEqualTo("none");

        // Tab from the grid through the lanes grid to − Fit +, then on past the bar
        await page.Page.Locator(".map-grid [tabindex='0']").FocusAsync();
        await page.Page.Keyboard.PressAsync("Tab");
        await Assert.That(await page.Page.EvaluateAsync<bool>("() => document.querySelector('.map-value-lanes').contains(document.activeElement)")).IsTrue();
        await page.Page.Keyboard.PressAsync("Tab");
        await Assert.That(await page.Page.EvaluateAsync<string>("() => document.activeElement.className")).IsEqualTo("map-zoom-out");
        await page.Page.Keyboard.PressAsync("Tab");
        await page.Page.Keyboard.PressAsync("Tab");
        await page.Page.Keyboard.PressAsync("Tab");
        await Assert.That(await page.Page.EvaluateAsync<bool>("() => document.querySelector('.map-scroll-row').contains(document.activeElement)")).IsFalse();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task OverATallGrid_TheRowStaysOnTheWindowsBottom_ItsRoomAboveIt_InFrontOfTheLanes()
    {
        var (page, _) = await CursorTest.Open(site, height: 480);
        await using var _page = page;
        const string boxes = "() => { const row = document.querySelector('.map-scroll-row').getBoundingClientRect(), s = document.querySelector('.map-scroller').getBoundingClientRect();"
            + " return [row.top, row.bottom, innerHeight, s.bottom]; }";
        var at = await page.Page.EvaluateAsync<double[]>(boxes);
        // the lanes running on under it
        await Assert.That(at[1]).IsEqualTo(at[2]).Within(1);
        await Assert.That(at[3]).IsGreaterThan(at[2]);
        var style = await page.Page.EvaluateAsync<string[]>(
            "() => { const c = getComputedStyle(document.querySelector('.map-scroll-row')); return [c.paddingTop, c.borderTopWidth, c.borderTopStyle, c.backgroundColor, getComputedStyle(document.querySelector('.map')).backgroundColor]; }");
        await Assert.That(style[0]).IsEqualTo("8px");
        await Assert.That(style[1]).IsEqualTo("1px");
        await Assert.That(style[2]).IsEqualTo("solid");
        await Assert.That(style[3]).IsEqualTo(style[4]);
        // in front of the lanes' heads and their tracks, its room above the bar too
        var front = await page.Page.EvaluateAsync<string[]>(
            "() => { const r = document.querySelector('.map-scroll-row').getBoundingClientRect(), b = document.querySelector('.map-scroll-bar').getBoundingClientRect();"
            + " return [[r.left + 4, r.top + 4], [b.left + 20, r.top + 4], [b.left + 20, b.top + 8]].map(([x, y]) => document.querySelector('.map-scroll-row').contains(document.elementFromPoint(x, y)) ? '' : document.elementFromPoint(x, y).className); }");
        await Assert.That(front).IsEquivalentTo(new[] { "", "", "" }, TUnit.Assertions.Enums.CollectionOrdering.Matching);

        // the page scrolled past the lanes: the row stays under them, over none of the detail
        await page.Page.EvaluateAsync("() => window.scrollTo(0, document.querySelector('.map-detail').getBoundingClientRect().top + scrollY - 100)");
        await page.Until(async () => (await page.Page.EvaluateAsync<double[]>(boxes)) is var past && past[1] < past[2] - 1, "the row left behind with the lanes");
        at = await page.Page.EvaluateAsync<double[]>(boxes);
        await Assert.That(at[0]).IsGreaterThanOrEqualTo(at[3] - 0.5);
        await Assert.That(await page.Page.EvaluateAsync<double>("() => document.querySelector('.map-detail').getBoundingClientRect().top - document.querySelector('.map-scroll-row').getBoundingClientRect().bottom")).IsGreaterThanOrEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheBarAndTheLanes_AreKeptInStep_BothWays()
    {
        var (page, _) = await CursorTest.Open(site);
        await using var _page = page;
        // the lanes by the wheel: the bar with them
        var lanes = (await page.Page.Locator(".map-scroller").BoundingBoxAsync())!;
        await page.Page.Mouse.MoveAsync(lanes.X + lanes.Width / 2, lanes.Y + 40);
        await page.Page.Mouse.WheelAsync(400, 0);
        await page.Until(async () => await Scrolls(page) is var s && s[0] > 100 && Math.Abs(s[2] - s[0]) <= 1, "the bar following the lanes");

        // the bar set: the lanes with it
        await ScrollBar(page, 900);
        await page.Until(async () => await Scrolls(page) is var s && Math.Abs(s[0] - 900) <= 1, "the lanes following the bar");
        // the lanes set: the bar with them, and its own handler leaving them be
        await ScrollLanes(page, 250);
        await page.Until(async () => await Scrolls(page) is var s && Math.Abs(s[2] - 250) <= 1, "the bar following the lanes");
        await page.Page.WaitForTimeoutAsync(200);
        await Assert.That((await Scrolls(page))[0]).IsEqualTo(250).Within(1);
        // the ruler's marks with them, whichever was scrolled
        var section = page.Page.Locator(".map-ruler-section").Nth(1);
        var block = page.Page.Locator(".map-blocks .map-block").Nth(1);
        await page.Until(async () => Math.Abs((await section.BoundingBoxAsync())!.X - (await block.BoundingBoxAsync())!.X) < 1.5, "the ruler with the lanes");
        await ScrollBar(page, 600);
        await page.Until(async () => Math.Abs((await section.BoundingBoxAsync())!.X - (await block.BoundingBoxAsync())!.X) < 1.5 && (await Scrolls(page))[0] > 590, "the ruler with the lanes the bar scrolled");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AScrollOfTheBar_StopsTheLanesFollowingThePlayhead()
    {
        var (page, view) = await CursorTest.Open(site);
        await using var _page = page;
        await page.Page.Locator(".map-zoom-in").ClickAsync();
        await page.Page.Locator(".map-zoom-in").ClickAsync();
        // played from a section past the start, the lanes following
        var starts = await page.Page.Locator(".map-blocks .map-block").EvaluateAllAsync<double[]>("xs => xs.map(x => Number(x.dataset.start))");
        var at = Array.FindIndex(starts, x => x > 30);
        await page.Page.Locator(".map-blocks .map-block").Nth(at).ClickAsync();
        await page.Page.Locator(".map-header .map-from-here").ClickAsync();
        await page.Until(() => CursorTest.IsPlaying(page), "the song playing");
        var (visible, width) = await Widths(page) is var w ? (w[0], w[1]) : default;
        var seconds = view.GetProperty("seconds").GetDouble();
        const string playheadIn = "() => { const s = document.querySelector('.map-scroller'), head = parseFloat(getComputedStyle(s).scrollPaddingLeft);"
            + " return document.querySelector('.map-lanes > .map-playhead').getBoundingClientRect().left + 1 - s.getBoundingClientRect().left - head; }";
        await page.Until(async () => await page.Page.EvaluateAsync<double>(playheadIn) is var x && x >= 0 && x < visible, "the lanes following the playhead");

        // the bar dragged far past it: the lanes stay where it put them
        var bar = (await page.Page.Locator(".map-scroll-bar").BoundingBoxAsync())!;
        var thumb = await page.Page.EvaluateAsync<double>("() => { const b = document.querySelector('.map-scroll-bar'); return b.clientWidth * b.scrollLeft / b.scrollWidth + b.clientWidth * b.clientWidth / b.scrollWidth / 2; }");
        var before = (await Scrolls(page))[0];
        await page.Page.Mouse.MoveAsync(bar.X + (float)thumb, bar.Y + bar.Height / 2);
        await page.Page.Mouse.DownAsync();
        await page.Page.Mouse.MoveAsync(bar.X + (float)thumb + 60, bar.Y + bar.Height / 2, new() { Steps = 4 });
        await page.Page.Mouse.UpAsync();
        var dragged = (await Scrolls(page))[0] > before + 0.5 * 60 * width / visible;
        // where the platform draws no bar to drag (headless), the bar scrolled as a drag would
        if (!dragged) await ScrollBar(page, before + 60 * width / visible);
        await page.Until(async () => (await Scrolls(page))[0] > before + 0.5 * 60 * width / visible, "the lanes scrolled by the bar");
        await page.Page.WaitForTimeoutAsync(1500);
        await Assert.That(await page.Page.EvaluateAsync<double>(playheadIn)).IsLessThan(0);
        await Assert.That(await CursorTest.IsPlaying(page)).IsTrue();
        await CursorTest.MapStop(page);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AtEveryScale_AndAsTheWindowChanges_TheBarScrollsAsFarAsTheLanes()
    {
        var (page, _) = await CursorTest.Open(site);
        await using var _page = page;
        async Task Same(string what)
        {
            await page.Until(async () => await Scrolls(page) is var s && Math.Abs(s[1] - s[3]) <= 1, $"both as far to scroll {what}");
            var s = await Scrolls(page);
            await Assert.That(s[3]).IsEqualTo(s[1]).Within(1);
        }

        await Same("at 16 pixels a second");
        await Assert.That((await Scrolls(page))[1]).IsGreaterThan(500);
        await page.Page.Locator(".map-zoom-in").ClickAsync();
        await Same("at 32");
        await page.Page.SetViewportSizeAsync(1100, 720);
        await Same("in a narrower window");
        await page.Page.Locator(".map-fit").ClickAsync();
        await Same("fitted");
        await Assert.That((await Scrolls(page))[1]).IsLessThanOrEqualTo(1);
        await page.Page.SetViewportSizeAsync(1400, 720);
        await Same("fitted in a wider window");
        await page.Page.Locator(".map-zoom-in").ClickAsync();
        await Same("zoomed in from Fit");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ZoomInAndOut_KeepTheCursorWhereItIsInView_ElseTheViewsMiddle()
    {
        var (page, view) = await CursorTest.Open(site);
        await using var _page = page;
        var seconds = view.GetProperty("seconds").GetDouble();
        // the lanes scrolled in, the cursor put a third into what they show
        await ScrollLanes(page, 400);
        var (visible, _) = await Widths(page) is var w ? (w[0], w[1]) : default;
        var wanted = (400 + visible / 3) / 16;
        await CursorTest.ClickRuler(page, wanted);
        await page.Until(async () => Math.Abs(await CursorTest.Cursor(page) - wanted) < 0.3, "the cursor put");
        var cursor = await CursorTest.Cursor(page);
        var x = await CursorTest.RulerX(page, cursor);

        await page.Page.Locator(".map-zoom-in").ClickAsync();
        await page.Until(async () => (await Widths(page))[1] > 30 * seconds, "the lanes at 32 pixels a second");
        await Assert.That(await CursorTest.RulerX(page, cursor)).IsEqualTo(x).Within(2);
        await page.Page.Keyboard.PressAsync("-");
        await page.Until(async () => (await Widths(page))[1] < 17 * seconds, "the lanes at 16 again");
        await Assert.That(await CursorTest.RulerX(page, cursor)).IsEqualTo(x).Within(2);

        // the cursor out of what they show: the time at its middle kept there
        var left = cursor * 16 + visible;
        await ScrollLanes(page, left);
        await page.Until(async () => Math.Abs((await Scrolls(page))[0] - left) <= 1, "the lanes scrolled past the cursor");
        await Assert.That(double.IsNaN(await CursorTest.RulerX(page, cursor))).IsTrue();
        var middle = (left + visible / 2) / 16;
        await page.Page.Locator(".map-zoom-out").ClickAsync();
        await page.Until(async () => (await Widths(page))[1] < 9 * seconds, "the lanes at 8 pixels a second");
        var after = (await Scrolls(page))[0];
        await Assert.That((after + visible / 2) / 8).IsEqualTo(middle).Within(0.3);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task OnAPhone_TheRowIsHidden()
    {
        await using var page = await SongPage.Open(site, phone: true);
        await page.FirstSong();
        await page.Until(() => page.Page.Locator("#map").IsVisibleAsync(), "the map offered");
        await page.Page.Locator("#map").ClickAsync();
        await page.Until(async () => await page.Page.Locator(".map-block").CountAsync() > 0, "the map showing the song's sections");
        await Assert.That(await page.Page.Locator(".map-scroll-row").IsVisibleAsync()).IsFalse();
        await Assert.That(await page.Page.Locator(".map-zoom-in").IsVisibleAsync()).IsFalse();
        await Assert.That(page.Errors).IsEmpty();
    }
}
