using System.Globalization;
using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     The ruler over the editing view's lanes and the cursor it puts (daw §1, step A1): a click or a drag on the ruler puts
///     the cursor and the playhead there, playing on where the song plays, a drag once, when let go of; Stop, everywhere,
///     returns to the cursor, then to the start; the ruler's keys by bar; its value the cursor's, not the playhead's; the
///     cursor's mark while the playhead is elsewhere; the sections' dividers; under the header as the page scrolls; none on
///     a phone.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class CursorTest(Site site)
{
    /// <summary>A song of a few minutes, longer than the window's room at 16 pixels a second.</summary>
    internal const string LongSong = "?song=7Fq2";

    /// <summary>The long song's editing view opened by Map &amp; edit, its sections shown and its player ready, and its view as the server answered it.</summary>
    internal static async Task<(SongPage Page, JsonElement View)> Open(Site site, string path = LongSong, int width = 1280, int height = 720, string? script = null)
    {
        var page = await SongPage.Open(site, path, script: script);
        await page.Page.SetViewportSizeAsync(width, height);
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(),
            x => x.Url.EndsWith("api/songs/generate") && x.Request.Headers.GetValueOrDefault("accept") == "application/json");
        var view = (await response.JsonAsync())!.Value.GetProperty("view").Clone();
        await page.Until(async () => await page.Page.Locator(".map-block").CountAsync() > 0, "the map showing the song's sections");
        await page.Playable();
        return (page, view);
    }

    internal static ILocator Ruler(SongPage page) => page.Page.Locator(".map-ruler-track");

    internal static double[] Bars(JsonElement view) => view.GetProperty("bars").EnumerateArray().Select(x => x.GetDouble()).ToArray();

    /// <summary>The cursor, as the ruler's value says it.</summary>
    internal static async Task<double> Cursor(SongPage page) => double.Parse((await Ruler(page).GetAttributeAsync("aria-valuenow"))!, CultureInfo.InvariantCulture);

    /// <summary>Where the map's playhead is, in seconds.</summary>
    internal static Task<double> Playhead(SongPage page) => page.Page.EvaluateAsync<double>(
        "() => Number(document.querySelector('.map-lanes').style.getPropertyValue('--at') || 0) * Number(document.querySelector('.map-ruler-track').getAttribute('aria-valuemax'))");

    /// <summary>Where the song panel's time says the song is, in seconds.</summary>
    internal static async Task<int> Elapsed(SongPage page) => (await page.Page.Locator("#elapsed").TextContentAsync())!.Split(":").Select(int.Parse).ToArray() is var x ? x[0] * 60 + x[1] : 0;

    internal static async Task<bool> IsPlaying(SongPage page) => await page.Page.Locator("#play").GetAttributeAsync("aria-label") == "Pause";

    /// <summary>The window's x of a time in the song on the ruler, as the lanes are scrolled now; NaN where it is out of sight.</summary>
    internal static Task<double> RulerX(SongPage page, double seconds) => page.Page.EvaluateAsync<double>("""
        seconds => {
            const track = document.querySelector('.map-ruler-track'), box = track.getBoundingClientRect();
            const width = document.querySelector('.map-ruler-content').getBoundingClientRect().width;
            const x = box.left + seconds / Number(track.getAttribute('aria-valuemax')) * width - document.querySelector('.map-scroller').scrollLeft;
            return x < box.left || x > box.right ? NaN : x;
        }
        """, seconds);

    internal static async Task ClickRuler(SongPage page, double seconds)
    {
        var x = await RulerX(page, seconds);
        var box = (await Ruler(page).BoundingBoxAsync())!;
        await page.Page.Mouse.ClickAsync((float)x, box.Y + box.Height / 2);
    }

    internal static Task MapStop(SongPage page) => page.Page.Locator(".map-header").GetByRole(AriaRole.Button, new() { Name = "Stop", Exact = true }).ClickAsync();

    [Test]
    public async Task ARulerClick_PlacesWhilePaused_SeeksWhilePlaying_AndSpacePlaysFromThere()
    {
        var (page, _) = await Open(site);
        await using var _page = page;

        // stopped: the cursor and the playhead put there, nothing playing
        await ClickRuler(page, 20);
        await page.Until(async () => Math.Abs(await Cursor(page) - 20) < 0.3, "the cursor put at 0:20");
        await page.Until(async () => Math.Abs(await Playhead(page) - await Cursor(page)) < 0.01, "the playhead at the cursor");
        await Assert.That(await IsPlaying(page)).IsFalse();
        await Assert.That(await page.Page.EvaluateAsync<string>("() => document.activeElement.className")).IsEqualTo("map-ruler-track");

        // Space, the ruler focused by the click, plays from there
        await page.Page.Keyboard.PressAsync("Space");
        await page.Until(() => IsPlaying(page), "the song playing");
        await page.Until(async () => await Elapsed(page) is >= 20 and <= 24, "the song playing from 0:20");

        // a click while it plays: from there, playing on
        await ClickRuler(page, 40);
        await page.Until(async () => await Elapsed(page) is >= 40 and <= 44, "the song playing from 0:40");
        await Assert.That(await IsPlaying(page)).IsTrue();
        await Assert.That(await Cursor(page)).IsEqualTo(40).Within(0.3);
        await MapStop(page);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task Stop_ReturnsToTheCursor_ThenToTheStart_TheCursorWithIt_AndStaysThere()
    {
        var (page, _) = await Open(site);
        await using var _page = page;
        await ClickRuler(page, 30);
        var cursor = await Cursor(page);
        await page.Page.Keyboard.PressAsync("Space");
        await page.Until(async () => await Elapsed(page) >= 32, "the song played on past the cursor");

        // back to the cursor, which stays
        await MapStop(page);
        await page.Until(async () => !await IsPlaying(page), "the song stopped");
        await Assert.That(await Playhead(page)).IsEqualTo(cursor).Within(0.05);
        await Assert.That(await Elapsed(page)).IsEqualTo((int)Math.Floor(cursor));
        await Assert.That(await Cursor(page)).IsEqualTo(cursor);

        // at the cursor, to the start, the cursor with it, and there again
        foreach (var _ in new[] { 1, 2 })
        {
            await MapStop(page);
            await page.Until(async () => await Playhead(page) == 0 && await Cursor(page) == 0, "the playhead and the cursor at the start");
            await Assert.That(await Elapsed(page)).IsEqualTo(0);
            await Assert.That(await Ruler(page).GetAttributeAsync("aria-valuetext")).IsEqualTo("0:00, bar 1");
        }

        // and Play from there plays from the start
        await page.Page.Locator(".map-header").GetByRole(AriaRole.Button, new() { Name = "Play", Exact = true }).ClickAsync();
        await page.Until(() => IsPlaying(page), "the song playing");
        await Assert.That(await Elapsed(page)).IsLessThanOrEqualTo(3);
        await MapStop(page);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     The song panel's Stop and the lock screen's are the map's: to the start with no cursor put, to the cursor once the
    ///     seek bar has put one, then to the start.
    /// </summary>
    [Test]
    public async Task TheSongPanelsAndTheLockScreensStop_ReturnToTheCursor_TheSeekBarPuttingIt_AndToTheStartWithNone()
    {
        const string keepHandlers = """
            window.mediaHandlers = {};
            const set = navigator.mediaSession.setActionHandler.bind(navigator.mediaSession);
            navigator.mediaSession.setActionHandler = (action, handler) => { window.mediaHandlers[action] = handler; set(action, handler); };
            """;
        await using var page = await SongPage.Open(site, LongSong, script: keepHandlers);
        await page.FirstSong();
        await page.Playable();
        var seek = page.Page.Locator("#seek");
        async Task<double> Share() => double.Parse(await seek.InputValueAsync(), CultureInfo.InvariantCulture);

        // no cursor: to the start
        await page.Page.Locator("#play").ClickAsync();
        await page.Until(async () => await Elapsed(page) >= 2, "the song playing");
        await page.Page.Locator("#stop").ClickAsync();
        await page.Until(async () => await Share() == 0 && !await IsPlaying(page), "the song stopped at its start");

        // the seek bar's seek puts the cursor: Stop returns there, from the song panel and from the lock screen
        await seek.EvaluateAsync("x => { x.value = '0.3'; x.dispatchEvent(new Event('input')); x.dispatchEvent(new Event('change')); }");
        await page.Page.Locator("#play").ClickAsync();
        await page.Until(async () => await Share() > 0.31, "the song played on past the cursor", 15);
        await page.Page.Locator("#stop").ClickAsync();
        await page.Until(async () => !await IsPlaying(page), "the song stopped");
        await Assert.That(await Share()).IsEqualTo(0.3).Within(0.001);

        await page.Page.Locator("#play").ClickAsync();
        await page.Until(async () => await Share() > 0.31, "the song played on past the cursor again", 15);
        await page.Page.EvaluateAsync("() => window.mediaHandlers.stop()");
        await page.Until(async () => !await IsPlaying(page), "the song stopped by the lock screen");
        await Assert.That(await Share()).IsEqualTo(0.3).Within(0.001);
        // at the cursor, the lock screen's Stop to the start
        await page.Page.EvaluateAsync("() => window.mediaHandlers.stop()");
        await page.Until(async () => await Share() == 0, "the song at its start");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ADrag_ShowsThePlayheadUnderThePointer_WhileTheSongPlaysOn_AndSeeksOnce_OnRelease()
    {
        var (page, _) = await Open(site);
        await using var _page = page;
        await page.Page.Locator(".map-header").GetByRole(AriaRole.Button, new() { Name = "Play", Exact = true }).ClickAsync();
        await page.Until(() => IsPlaying(page), "the song playing");

        var box = (await Ruler(page).BoundingBoxAsync())!;
        var y = box.Y + box.Height / 2;
        var (from, to) = (await RulerX(page, 10), await RulerX(page, 35));
        await page.Page.Mouse.MoveAsync((float)from, y);
        await page.Page.Mouse.DownAsync();
        await page.Page.Mouse.MoveAsync((float)to, y, new() { Steps = 8 });
        // held there while the song plays on from its start: the playhead stays under the pointer, the header says its
        // time, and the song is not moved
        await page.Page.WaitForTimeoutAsync(1000);
        var playhead = await page.Page.EvaluateAsync<double>("() => { const p = document.querySelector('.map-ruler-playhead').getBoundingClientRect(); return p.left + p.width / 2; }");
        await Assert.That(playhead).IsEqualTo(to).Within(1.5);
        var lanes = await page.Page.EvaluateAsync<double>("() => { const p = document.querySelector('.map-lanes > .map-playhead').getBoundingClientRect(); return p.left + p.width / 2; }");
        await Assert.That(lanes).IsEqualTo(to).Within(1.5);
        await Assert.That(await page.Page.Locator(".map-time").TextContentAsync()).Matches(@"^0:3[45] /");
        await Assert.That(await Elapsed(page)).IsLessThan(8);
        await Assert.That(await Cursor(page)).IsEqualTo(0);

        // let go of: the song from there, playing on
        await page.Page.Mouse.UpAsync();
        await page.Until(async () => await Elapsed(page) is >= 34 and <= 39, "the song playing from 0:35");
        await Assert.That(await Cursor(page)).IsEqualTo(35).Within(0.3);
        await Assert.That(await IsPlaying(page)).IsTrue();
        await MapStop(page);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheRulersKeys_MoveByBar_FromTheCursorWhilePaused_AndFromThePlayheadWhilePlaying()
    {
        var (page, view) = await Open(site);
        await using var _page = page;
        var bars = Bars(view);
        var seconds = view.GetProperty("seconds").GetDouble();
        var ruler = Ruler(page);
        await ruler.FocusAsync();

        // paused, from the cursor: → to the next bar's start, ← to the bar before within a moment of a bar's start, End and Home
        await ruler.PressAsync("ArrowRight");
        await page.Until(async () => Math.Abs(await Cursor(page) - bars[1]) < 0.01, "the cursor at the 2nd bar");
        await ruler.PressAsync("ArrowRight");
        await page.Until(async () => Math.Abs(await Cursor(page) - bars[2]) < 0.01, "the cursor at the 3rd bar");
        await Assert.That(await ruler.GetAttributeAsync("aria-valuetext")).EndsWith(", bar 3");
        await Assert.That(await Playhead(page)).IsEqualTo(bars[2]).Within(0.01);
        await ruler.PressAsync("ArrowLeft");
        await page.Until(async () => Math.Abs(await Cursor(page) - bars[1]) < 0.01, "the cursor back at the 2nd bar");
        await ruler.PressAsync("End");
        await page.Until(async () => Math.Abs(await Cursor(page) - seconds) < 0.01, "the cursor at the song's end");
        await ruler.PressAsync("Home");
        await page.Until(async () => await Cursor(page) == 0, "the cursor at the song's start");
        await Assert.That(await IsPlaying(page)).IsFalse();

        // a cursor mid-bar: ← to its bar's start
        var k = Array.FindIndex(bars, x => x > 20);
        await ClickRuler(page, (bars[k] + bars[k + 1]) / 2);
        await page.Until(async () => await Cursor(page) > bars[k] + 0.3, "the cursor inside a bar");
        await ruler.PressAsync("ArrowLeft");
        await page.Until(async () => Math.Abs(await Cursor(page) - bars[k]) < 0.01, "the cursor at its bar's start");
        await ruler.PressAsync("Home");

        // playing from the start, → from the playhead, well past the cursor's next bar
        await ruler.PressAsync("Space");
        await page.Until(async () => await Playhead(page) > bars[3] + 0.5, "the song played past the 4th bar", 15);
        // the playhead read and → pressed in one go, so that no tick moves it between them
        var at = await page.Page.EvaluateAsync<double>("""
            seconds => {
                const at = Number(document.querySelector('.map-lanes').style.getPropertyValue('--at')) * seconds;
                document.querySelector('.map-ruler-track').dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight', code: 'ArrowRight', bubbles: true, cancelable: true }));
                return at;
            }
            """, seconds);
        var next = bars.First(x => x > at + 1e-6);
        await Assert.That(next).IsGreaterThan(bars[2]);
        await page.Until(async () => Math.Abs(await Cursor(page) - next) < 0.01, $"the cursor at the bar after the playhead, {next} s");
        await Assert.That(await IsPlaying(page)).IsTrue();
        await page.Until(async () => await Elapsed(page) >= Math.Floor(next), "the song playing from the bar");
        // Home while playing: from the start, playing on
        await ruler.PressAsync("Home");
        await page.Until(async () => await Cursor(page) == 0 && await Elapsed(page) <= 2, "the song playing from its start");
        await Assert.That(await IsPlaying(page)).IsTrue();
        await MapStop(page);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>Shift+Space on the ruler plays from the section selected, as elsewhere in the map.</summary>
    [Test]
    public async Task ShiftSpace_OnTheRuler_PlaysFromTheSectionSelected()
    {
        var (page, _) = await Open(site);
        await using var _page = page;
        var blocks = page.Page.Locator(".map-blocks .map-block");
        var starts = await blocks.EvaluateAllAsync<double[]>("xs => xs.map(x => Number(x.dataset.start))");
        var at = Array.FindIndex(starts, x => x > 20);
        await blocks.Nth(at).ClickAsync();
        await Ruler(page).FocusAsync();
        await page.Page.Keyboard.PressAsync("Shift+Space");
        await page.Until(() => IsPlaying(page), "the song playing");
        await page.Until(async () => await Elapsed(page) is var x && x >= Math.Floor(starts[at]) && x <= starts[at] + 4, $"the song playing from {starts[at]} s");
        await MapStop(page);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheRulersValue_IsTheCursors_NotMovedByPlayback_AndARulerSeekLeavesLoopOn()
    {
        var (page, _) = await Open(site);
        await using var _page = page;
        var ruler = Ruler(page);
        await Assert.That(await ruler.GetAttributeAsync("role")).IsEqualTo("slider");
        await Assert.That(await ruler.GetAttributeAsync("aria-label")).IsEqualTo("Position");
        await Assert.That(await ruler.GetAttributeAsync("aria-valuemin")).IsEqualTo("0");
        await Assert.That(double.Parse((await ruler.GetAttributeAsync("aria-valuemax"))!, CultureInfo.InvariantCulture)).IsGreaterThan(120);

        await ClickRuler(page, 35);
        await page.Until(async () => Math.Abs(await Cursor(page) - 35) < 0.3, "the cursor put at 0:35");
        var (now, text) = (await ruler.GetAttributeAsync("aria-valuenow"), await ruler.GetAttributeAsync("aria-valuetext"));
        await Assert.That(text).Matches(@"^0:3[45], bar \d+$");
        await page.Page.Keyboard.PressAsync("Space");
        await page.Until(async () => await Elapsed(page) >= 37, "the song playing on");
        await Assert.That(await ruler.GetAttributeAsync("aria-valuenow")).IsEqualTo(now);
        await Assert.That(await ruler.GetAttributeAsync("aria-valuetext")).IsEqualTo(text);

        // Loop on, a section selected: a seek on the ruler leaves it on
        await page.Page.Locator(".map-blocks .map-block").First.ClickAsync();
        await page.Page.Locator(".map-loop").ClickAsync();
        await Assert.That(await page.Page.Locator(".map-loop").GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        await ClickRuler(page, 10);
        await page.Until(async () => Math.Abs(await Cursor(page) - 10) < 0.3, "the cursor put at 0:10");
        await Assert.That(await page.Page.Locator(".map-loop").GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        await MapStop(page);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheCursorsMark_ShowsWhileThePlayheadIsElsewhere_AndTheRulerMarksTheSectionsAndTheBars()
    {
        var (page, view) = await Open(site);
        await using var _page = page;
        var mark = page.Page.Locator(".map-ruler-cursor");
        await Assert.That(await mark.IsVisibleAsync()).IsFalse();

        // at the playhead, none; played on from it, where the cursor is; stopped back at it, none again
        await ClickRuler(page, 20);
        await page.Until(async () => Math.Abs(await Cursor(page) - 20) < 0.3, "the cursor put");
        await Assert.That(await mark.IsVisibleAsync()).IsFalse();
        await page.Page.Keyboard.PressAsync("Space");
        await page.Until(() => mark.IsVisibleAsync(), "the cursor's mark shown as the song plays on");
        var x = await mark.EvaluateAsync<double>("m => { const b = m.getBoundingClientRect(); return b.left + b.width / 2; }");
        await Assert.That(x).IsEqualTo(await RulerX(page, await Cursor(page))).Within(1.5);
        await MapStop(page);
        await page.Until(async () => !await mark.IsVisibleAsync(), "the mark hidden, the playhead back at the cursor");

        // a divider at each section's start, at its block's place, named where it fits: the names shown whole
        var dividers = page.Page.Locator(".map-ruler-section");
        await Assert.That(await dividers.CountAsync()).IsEqualTo(view.GetProperty("appearances").GetArrayLength());
        var blockLefts = await page.Page.Locator(".map-blocks .map-block").EvaluateAllAsync<double[]>("xs => xs.map(x => x.getBoundingClientRect().left)");
        var dividerLefts = await dividers.EvaluateAllAsync<double[]>("xs => xs.map(x => x.getBoundingClientRect().left)");
        foreach (var left in blockLefts) await Assert.That(dividerLefts.Any(d => Math.Abs(d - left) < 1.5)).IsTrue();
        var names = await page.Page.Locator(".map-ruler-name:not([hidden])").EvaluateAllAsync<string[]>("xs => xs.filter(x => x.scrollWidth <= x.clientWidth).map(x => x.textContent)");
        await Assert.That(names.Length).IsGreaterThan(0);
        await Assert.That(await page.Page.Locator(".map-ruler-name:not([hidden])").CountAsync()).IsEqualTo(names.Length);
        await Assert.That(names.All(n => n.Length > 0 && char.IsUpper(n[0]))).IsTrue();

        // the bars by their numbers from 1, no closer than a number's room, more of them thinned at a narrower scale
        var numbers = await page.Page.Locator(".map-ruler-bar").EvaluateAllAsync<double[][]>("xs => xs.map(x => [Number(x.textContent), x.getBoundingClientRect().left])");
        await Assert.That(numbers[0][0]).IsEqualTo(1);
        await Assert.That(numbers.Zip(numbers.Skip(1)).All(p => p.Second[0] > p.First[0] && p.Second[1] - p.First[1] >= 27.5)).IsTrue();
        await page.Page.Locator(".map-zoom-out").ClickAsync();
        await page.Page.Locator(".map-zoom-out").ClickAsync();
        await page.Until(async () => await page.Page.Locator(".map-ruler-bar").CountAsync() < numbers.Length, "fewer numbers at a narrower scale");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheRuler_StaysUnderTheHeader_WithTheLanesScrolledDown_AndMovesAcrossWithThem()
    {
        var (page, _) = await Open(site, height: 480);
        await using var _page = page;
        await page.Page.EvaluateAsync("() => window.scrollTo(0, 200)");
        await page.Until(async () => await page.Page.EvaluateAsync<double>("() => window.scrollY") >= 199, "the page scrolled down");
        var boxes = await page.Page.EvaluateAsync<double[]>(
            "() => [document.querySelector('.map-header').getBoundingClientRect().bottom, document.querySelector('.map-ruler').getBoundingClientRect().top, document.querySelector('.map-lanes .map-sections').getBoundingClientRect().top]");
        await Assert.That(boxes[1]).IsEqualTo(boxes[0]).Within(1);
        // the lanes under it, the Sections lane scrolled up past it
        await Assert.That(boxes[2]).IsLessThan(boxes[1]);
        await Assert.That(await page.Page.Locator(".map-ruler").IsVisibleAsync()).IsTrue();
        // in front of the lanes' heads, behind the header
        var front = await page.Page.EvaluateAsync<string>("() => { const r = document.querySelector('.map-ruler-track').getBoundingClientRect(); return document.elementFromPoint(r.left + 20, r.top + 12).className; }");
        await Assert.That(front).StartsWith("map-ruler");

        // the lanes scrolled across: the ruler's marks with them
        var first = page.Page.Locator(".map-ruler-section").Nth(1);
        var before = (await first.BoundingBoxAsync())!.X;
        await page.Page.EvaluateAsync("() => document.querySelector('.map-scroller').scrollLeft = 300");
        await page.Until(async () => Math.Abs((await first.BoundingBoxAsync())!.X - (before - 300)) < 1, "the ruler's marks moved with the lanes");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task OnAPhone_TheRulerIsHidden()
    {
        await using var page = await SongPage.Open(site, phone: true);
        await page.FirstSong();
        await page.Until(() => page.Page.Locator("#map").IsVisibleAsync(), "the map offered");
        await page.Page.Locator("#map").ClickAsync();
        await page.Until(async () => await page.Page.Locator(".map-block").CountAsync() > 0, "the map showing the song's sections");
        await Assert.That(await page.Page.Locator(".map-ruler").IsVisibleAsync()).IsFalse();
        await Assert.That(page.Errors).IsEmpty();
    }
}
