using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     The inspector's width where it is docked beside the map (daw §3, Resizing; step C3): a handle on its left edge, a
///     separator named "Inspector width" saying the width and its bounds, dragged or moved by ← and → by 16 pixels; the
///     width between 320 and the window less 480, 360 where none is set, kept in this browser, a malformed one replaced by
///     the default and said once in the console, clamped again as the window changes; no handle where the inspector is
///     under the map; the lanes following, at Fit still fitting their room.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class InspectorWidthTest(Site site)
{
    /// <summary>A song of a few minutes, opened in the editing view.</summary>
    private const string LongSong = "?song=7Fq2#edit";

    /// <summary>The long song in the editing view at a width, its sections shown, <paramref name="script" /> run before the page's own.</summary>
    private static async Task<SongPage> Open(Site site, int width = 1280, string? script = null, Func<IBrowserContext, Task>? prepare = null)
    {
        var page = await SongPage.Open(site, LongSong, script: script, prepare: prepare);
        await page.Page.SetViewportSizeAsync(width, 720);
        await page.Until(() => page.Page.Locator(".map").IsVisibleAsync(), "the view open");
        await page.Until(async () => await page.Page.Locator(".map-block").CountAsync() > 0, "the map showing the song's sections");
        return page;
    }

    private static ILocator Handle(SongPage page) => page.Page.GetByRole(AriaRole.Separator, new() { Name = "Inspector width", Exact = true });

    /// <summary>The inspector's box's width, in pixels.</summary>
    private static Task<double> Width(SongPage page) => page.Page.Locator(".map-inspector").EvaluateAsync<double>("x => x.getBoundingClientRect().width");

    private static async Task<int> Now(SongPage page) => int.Parse((await Handle(page).GetAttributeAsync("aria-valuenow"))!);

    private static Task<string?> Kept(SongPage page) => page.Page.EvaluateAsync<string?>("() => localStorage.getItem('rmg.map.inspector')");

    /// <summary>Until the inspector's box is <paramref name="width" /> wide, its handle saying so.</summary>
    private static Task WidthIs(SongPage page, int width) => page.Until(
        async () => Math.Abs(await Width(page) - width) < 0.5 && await Now(page) == width, $"the inspector {width} pixels wide");

    /// <summary>Presses the handle and moves the pointer across by <paramref name="by" /> pixels, in steps, before it lets go.</summary>
    private static async Task Drag(SongPage page, float by, Func<Task>? whileHeld = null)
    {
        var box = (await Handle(page).BoundingBoxAsync())!;
        var (x, y) = (box.X + box.Width / 2, box.Y + Math.Min(box.Height, 400) / 2);
        await page.Page.Mouse.MoveAsync(x, y);
        await page.Page.Mouse.DownAsync();
        for (var i = 1; i <= 5; i++) await page.Page.Mouse.MoveAsync(x + by * i / 5, y);
        if (whileHeld is not null) await whileHeld();
        await page.Page.Mouse.UpAsync();
    }

    [Test]
    public async Task TheHandle_IsASeparatorNamedInspectorWidth_SayingItsWidthAndBounds_ATabStopBeforeTheInspector()
    {
        await using var page = await Open(site);
        var handle = Handle(page);
        await Assert.That(await handle.IsVisibleAsync()).IsTrue();
        await Assert.That(await handle.GetAttributeAsync("aria-orientation")).IsEqualTo("vertical");
        await Assert.That(await handle.GetAttributeAsync("aria-valuemin")).IsEqualTo("320");
        await Assert.That(await handle.GetAttributeAsync("aria-valuemax")).IsEqualTo("800");
        await Assert.That(await handle.GetAttributeAsync("aria-valuenow")).IsEqualTo("360");
        await Assert.That(await handle.GetAttributeAsync("aria-valuetext")).IsEqualTo("360 pixels");
        await Assert.That(await Width(page)).IsEqualTo(360).Within(0.5);

        // 6 pixels on the inspector's left edge, between it and the lanes
        var boxes = await page.Page.EvaluateAsync<double[]>(
            "() => [document.querySelector('.map-inspector-handle'), document.querySelector('.map-inspector'), document.querySelector('.map-scroller')].map(x => x.getBoundingClientRect()).flatMap(r => [r.left, r.right])");
        await Assert.That(boxes[1] - boxes[0]).IsEqualTo(6).Within(0.5);
        await Assert.That(boxes[1]).IsEqualTo(boxes[2]).Within(0.5);
        await Assert.That(boxes[0]).IsGreaterThanOrEqualTo(boxes[5]);

        // a stop of Tab's, the inspector's tabs next
        await handle.FocusAsync();
        await Assert.That(await page.Page.EvaluateAsync<bool>("() => document.activeElement === document.querySelector('.map-inspector-handle')")).IsTrue();
        await handle.PressAsync("Tab");
        await Assert.That(await page.Page.EvaluateAsync<string>("() => document.activeElement.id")).IsEqualTo("map-selected-tab");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ADrag_SetsTheWidthUnderThePointer_KeptOnceLetGo()
    {
        await using var page = await Open(site);
        // 100 pixels to the left widens it by as much, while it is held
        await Drag(page, -100, () => WidthIs(page, 460));
        await WidthIs(page, 460);
        await Assert.That(await Handle(page).GetAttributeAsync("aria-valuetext")).IsEqualTo("460 pixels");
        await Assert.That(await Kept(page)).IsEqualTo("460");

        // and to the right narrows it
        await Drag(page, 60);
        await WidthIs(page, 400);
        await Assert.That(await Kept(page)).IsEqualTo("400");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task LeftAndRight_WidenAndNarrowItBy16()
    {
        await using var page = await Open(site);
        var handle = Handle(page);
        await handle.PressAsync("ArrowLeft");
        await WidthIs(page, 376);
        await handle.PressAsync("ArrowLeft");
        await WidthIs(page, 392);
        await handle.PressAsync("ArrowRight");
        await WidthIs(page, 376);
        await Assert.That(await Kept(page)).IsEqualTo("376");
        await Assert.That(await page.Page.EvaluateAsync<bool>("() => document.activeElement === document.querySelector('.map-inspector-handle')")).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheWidth_IsClampedTo320AndTheWindowLess480_ByDragAndKeys_AndAgainAsTheWindowChanges()
    {
        await using var page = await Open(site);
        var handle = Handle(page);
        // dragged past either end
        await Drag(page, -1000);
        await WidthIs(page, 800);
        await Drag(page, 1000);
        await WidthIs(page, 320);
        await Assert.That(await Kept(page)).IsEqualTo("320");

        // keys past either end
        await handle.PressAsync("ArrowRight");
        await WidthIs(page, 320);
        for (var i = 0; i < 32; i++) await handle.PressAsync("ArrowLeft");
        await WidthIs(page, 800);
        await Assert.That(await Kept(page)).IsEqualTo("800");

        // a wider window lets it widen, a narrower one clamps it again
        await page.Page.SetViewportSizeAsync(1400, 720);
        await page.Until(async () => await handle.GetAttributeAsync("aria-valuemax") == "920", "the bound following the window");
        await handle.PressAsync("ArrowLeft");
        await WidthIs(page, 816);
        await page.Page.SetViewportSizeAsync(1280, 720);
        await page.Until(async () => await handle.GetAttributeAsync("aria-valuemax") == "800", "the bound following the window");
        await WidthIs(page, 800);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheWidth_IsKeptAcrossAReload()
    {
        await using var page = await Open(site);
        var handle = Handle(page);
        for (var i = 0; i < 3; i++) await handle.PressAsync("ArrowLeft");
        await WidthIs(page, 408);
        await page.Page.ReloadAsync();
        await page.Until(async () => await page.Page.Locator(".map-block").CountAsync() > 0, "the map showing the song's sections");
        await WidthIs(page, 408);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AMalformedKeptWidth_IsReplacedByTheDefault_AndSaidOnceInTheConsole()
    {
        var warnings = new List<string>();
        // a width that is not a number, kept before the page's first load alone
        const string script = "if (!sessionStorage.getItem('malformed')) { sessionStorage.setItem('malformed', '1'); localStorage.setItem('rmg.map.inspector', 'wide'); }";
        await using var page = await Open(site, script: script, prepare: context =>
        {
            context.Console += (_, message) =>
            {
                if (message.Type == "warning" && message.Text.Contains("inspector's width")) lock (warnings) warnings.Add(message.Text);
            };
            return Task.CompletedTask;
        });
        await WidthIs(page, 360);
        await Assert.That(await Kept(page)).IsEqualTo("360");
        await page.Until(() => Task.FromResult(warnings.Count > 0), "the console told");
        await page.Page.ReloadAsync();
        await page.Until(async () => await page.Page.Locator(".map-block").CountAsync() > 0, "the map showing the song's sections");
        await WidthIs(page, 360);
        await Assert.That(warnings.Count).IsEqualTo(1);
        await Assert.That(warnings[0]).Contains("\"wide\"");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheHandle_IsOnlyWhereTheInspectorIsDocked()
    {
        await using var page = await Open(site, 1279);
        await Assert.That(await page.Page.Locator(".map-inspector-handle").IsVisibleAsync()).IsFalse();
        await page.Page.SetViewportSizeAsync(1280, 720);
        await page.Until(() => Handle(page).IsVisibleAsync(), "the handle shown, the inspector docked");
        await page.Page.SetViewportSizeAsync(900, 720);
        await page.Until(async () => !await page.Page.Locator(".map-inspector-handle").IsVisibleAsync(), "the handle hidden, the inspector under the map");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AtFit_TheLanesStillFitTheirRoom_AsTheInspectorIsResized()
    {
        await using var page = await Open(site, script: "localStorage.setItem('rmg.map.scale', 'fit')");
        const string scroller = "() => { const s = document.querySelector('.map-scroller'); return [s.clientWidth, s.scrollWidth]; }";
        await page.Until(async () => await page.Page.EvaluateAsync<double[]>(scroller) is var s && Math.Abs(s[0] - s[1]) <= 1, "the lanes fitting their room");
        var before = (await page.Page.EvaluateAsync<double[]>(scroller))[0];

        var handle = Handle(page);
        for (var i = 0; i < 10; i++) await handle.PressAsync("ArrowLeft");
        await WidthIs(page, 520);
        await page.Until(async () => await page.Page.EvaluateAsync<double[]>(scroller) is var s && s[0] < before - 100 && Math.Abs(s[0] - s[1]) <= 1, "the lanes narrower, still fitting");

        await Drag(page, 150);
        await WidthIs(page, 370);
        await page.Until(async () => await page.Page.EvaluateAsync<double[]>(scroller) is var s && s[0] > before - 20 && Math.Abs(s[0] - s[1]) <= 1, "the lanes wider, still fitting");
        await Assert.That(await page.Page.Locator(".map-fit").GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        await Assert.That(page.Errors).IsEmpty();
    }
}
