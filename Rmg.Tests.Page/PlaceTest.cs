using System.Globalization;
using System.Text.Json;
using Microsoft.Playwright;
using static Rmg.Tests.Page.CursorTest;

namespace Rmg.Tests.Page;

/// <summary>
///     The places that put the cursor (daw §1, step A2): a click on a cell, a column head, a block, a bracket or a bar puts it
///     at its start, the playhead with it while the song is stopped or paused and the cursor alone while it plays; a key
///     that selects, a row head, the corner, a block's ⋯ and the end of a block's drag do not; every start from a place
///     sets it, the loop's own restart not; it is carried across a remake as the playhead is, by its bar and its place in
///     the bar, to the bar before the join where its appearance was dropped, and to the start of a new song; and the song's
///     end, going on to no other, returns to it.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class PlaceTest(Site site)
{
    private static double Start(JsonElement view, int column) => view.GetProperty("appearances")[column].GetProperty("start").GetDouble();

    private static double End(JsonElement view, int column) => view.GetProperty("appearances")[column].GetProperty("end").GetDouble();

    /// <summary>The first column of the order that starts after a time, which the window shows at the lanes' first scale.</summary>
    private static int ColumnAfter(JsonElement view, double seconds) =>
        Enumerable.Range(0, view.GetProperty("form").GetProperty("sectionIds").GetArrayLength()).First(c => Start(view, c) > seconds);

    /// <summary>A part's cell in a column, the first part's.</summary>
    private static ILocator Cell(SongPage page, int column) => page.Page.Locator(".map-grid [role=row]:has([role=rowheader])").First.Locator(".map-cell").Nth(column);

    private static ILocator Head(SongPage page, int column) => page.Page.Locator(".map-head").Nth(column);

    private static ILocator Block(SongPage page, int column) => page.Page.Locator(".map-blocks .map-block").Nth(column);

    private static Task<int> Shown(SongPage page) => page.Page.Locator(".map").GetAttributeAsync("data-shown").ContinueWith(x => int.Parse(x.Result ?? "0"));

    private static bool IsView(IResponse x) => x.Url.EndsWith("api/songs/generate") && x.Request.Headers.GetValueOrDefault("accept") == "application/json";

    /// <summary>Does something that asks for the song again, and waits for it made, shown and the player's: the view the server answered.</summary>
    private static async Task<JsonElement> Remade(SongPage page, Func<Task> act)
    {
        var shown = await Shown(page);
        var response = await page.Page.RunAndWaitForResponseAsync(act, IsView);
        await page.Until(async () => await Shown(page) > shown, "the song made again and shown");
        await page.Settled();
        return (await response.JsonAsync())!.Value.GetProperty("view").Clone();
    }

    /// <summary>Waits for the cursor at a time, and the playhead with it where asked.</summary>
    private static async Task CursorAt(SongPage page, double seconds, bool withPlayhead, string what)
    {
        var (cursor, playhead) = (0.0, 0.0);
        try
        {
            await page.Until(async () => Math.Abs((cursor = await Cursor(page)) - seconds) < 0.02, $"{what}: the cursor at {seconds:0.00} s");
            if (withPlayhead) await page.Until(async () => Math.Abs((playhead = await Playhead(page)) - seconds) < 0.05, $"{what}: the playhead at {seconds:0.00} s");
        }
        catch (TimeoutException error)
        {
            throw new TimeoutException($"{error.Message}; the cursor was at {cursor:0.000} s, the playhead at {playhead:0.000} s", error);
        }
    }

    private static Task Play(SongPage page) => page.Page.Locator(".map-header").GetByRole(AriaRole.Button, new() { Name = "Play", Exact = true }).ClickAsync();

    [Test]
    public async Task ACellOrAColumnHeadClicked_MovesThePlayheadWhilePaused_AndTheCursorAloneWhilePlaying()
    {
        var (page, view) = await Open(site);
        await using var _page = page;
        var (c, d) = (ColumnAfter(view, 10), ColumnAfter(view, 25));

        // stopped: a cell's start, then a column head's, the playhead with it
        await Cell(page, c).ClickAsync();
        await CursorAt(page, Start(view, c), true, "a cell clicked");
        await Head(page, d).ClickAsync();
        await CursorAt(page, Start(view, d), true, "a column head clicked");
        await Assert.That(await IsPlaying(page)).IsFalse();

        // playing from there: a cell clicked moves the cursor alone, the song playing on, Stop returning there
        await Play(page);
        await page.Until(async () => await Elapsed(page) >= Math.Floor(Start(view, d)) + 1, "the song playing from the column head's start");
        await Cell(page, c).ClickAsync();
        await CursorAt(page, Start(view, c), false, "a cell clicked while playing");
        await Assert.That(await IsPlaying(page)).IsTrue();
        await Assert.That(await Elapsed(page)).IsGreaterThanOrEqualTo((int)Math.Floor(Start(view, d)));
        await page.Until(() => page.Page.Locator(".map-ruler-cursor").IsVisibleAsync(), "the cursor's mark shown");
        await MapStop(page);
        await CursorAt(page, Start(view, c), true, "stopped");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AKeySelecting_ARowHead_TheCorner_ABlocksMore_AndADragsEnd_MoveNothing()
    {
        var (page, view) = await Open(site);
        await using var _page = page;
        await ClickRuler(page, 15);
        await CursorAt(page, 15, true, "the ruler clicked");
        var cursor = await Cursor(page);
        var asked = page.Requests.Count;

        async Task Unmoved(string what)
        {
            await Assert.That(await Cursor(page)).IsEqualTo(cursor).Because(what);
            await Assert.That(await Playhead(page)).IsEqualTo(cursor).Within(0.05).Because(what);
        }

        // the keys select: a cell focused, and moved along by an arrow
        await Cell(page, 0).ClickAsync();
        await ClickRuler(page, 15);
        await CursorAt(page, 15, true, "the ruler clicked again");
        cursor = await Cursor(page);
        await Cell(page, 0).FocusAsync();
        await page.Page.Keyboard.PressAsync("ArrowRight");
        await page.Until(async () => await Cell(page, 1).GetAttributeAsync("aria-selected") == "true", "the next cell selected");
        await Unmoved("a key selecting a cell");
        await page.Page.Locator(".map-row-head").First.ClickAsync();
        await Unmoved("a row head clicked");
        await page.Page.Locator(".map-corner").ClickAsync();
        await Unmoved("the corner clicked");
        await Block(page, 1).HoverAsync();
        await Block(page, 1).Locator(".map-more").ClickAsync();
        await page.Until(() => page.Page.Locator(".map-menu").IsVisibleAsync(), "the block's menu");
        await page.Page.Keyboard.PressAsync("Escape");
        await Unmoved("a block's ⋯ clicked");

        // a block dragged along the lane and let go of off it: nothing moved, nothing made again
        var box = (await Block(page, 1).BoundingBoxAsync())!;
        await page.Page.Mouse.MoveAsync(box.X + box.Width / 2, box.Y + box.Height / 2);
        await page.Page.Mouse.DownAsync();
        await page.Page.Mouse.MoveAsync(box.X + box.Width / 2 + 40, box.Y + box.Height / 2, new() { Steps = 4 });
        await page.Page.Mouse.MoveAsync(box.X + box.Width / 2 + 40, box.Y + box.Height + 200, new() { Steps = 4 });
        await page.Page.Mouse.UpAsync();
        await Task.Delay(SongPage.PastRemake);
        await Unmoved("a block's drag ended");
        await Assert.That(page.Requests.Count).IsEqualTo(asked);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ABlockOrABarClicked_PutsTheCursor_ADoubleClickPlaysFromItsStart_AndStopReturnsThere()
    {
        var (page, view) = await Open(site);
        await using var _page = page;
        var c = ColumnAfter(view, 10);
        await Block(page, c).ClickAsync();
        await CursorAt(page, Start(view, c), true, "a block clicked");

        // a bar of the detail's strip, at the bar's own start
        var bars = Bars(view);
        var first = view.GetProperty("appearances")[c].GetProperty("firstBar").GetInt32();
        await page.Page.Locator(".map-bar-strip .map-bar").Nth(1).ClickAsync();
        await CursorAt(page, bars[first + 1], true, "a bar clicked");

        var d = ColumnAfter(view, 25);
        await Block(page, d).DblClickAsync();
        await page.Until(() => IsPlaying(page), "the song playing");
        await CursorAt(page, Start(view, d), false, "a block double-clicked");
        await page.Until(async () => await Elapsed(page) >= Math.Floor(Start(view, d)) + 1, "the song played on from the block");
        await MapStop(page);
        await CursorAt(page, Start(view, d), true, "stopped");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>Play from here, the ⋯ menu's Play from here, the message line's Hear it and Changes' Hear it each put the cursor where they play from.</summary>
    [Test]
    public async Task EveryStartFromAPlace_PutsTheCursor()
    {
        var (page, view) = await Open(site);
        await using var _page = page;
        var c = ColumnAfter(view, 10);

        // the header's Play from here, of a cell selected by a key, which put nothing
        await Cell(page, c - 1).ClickAsync();
        await page.Page.Keyboard.PressAsync("ArrowRight");
        await page.Page.Locator(".map-header .map-from-here").ClickAsync();
        await CursorAt(page, Start(view, c), false, "Play from here");
        await MapStop(page);

        // a block's ⋯ menu's
        var d = ColumnAfter(view, 25);
        await Block(page, d).HoverAsync();
        await Block(page, d).Locator(".map-more").ClickAsync();
        await page.Page.Locator(".map-menu").GetByRole(AriaRole.Menuitem, new() { Name = "Play from here", Exact = true }).ClickAsync();
        await CursorAt(page, Start(view, d), false, "the menu's Play from here");
        await MapStop(page);

        // a take of a cell, by R, and its Hear it in Changes: from the take's place
        await Cell(page, c).ClickAsync();
        await page.Page.EvaluateAsync("() => document.querySelector('.map-scroller').scrollLeft = 0");
        await ClickRuler(page, 5);
        await CursorAt(page, 5, true, "the ruler clicked");
        await Remade(page, async () =>
        {
            await Cell(page, c).FocusAsync();
            await page.Page.Keyboard.PressAsync("r");
        });
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await page.Page.Locator("#map-changes .map-take-row .map-hear-it").First.ClickAsync();
        await page.Until(() => IsPlaying(page), "the take heard");
        var starts = Enumerable.Range(0, view.GetProperty("appearances").GetArrayLength()).Select(x => Start(view, x)).ToArray();
        await page.Until(async () => await Cursor(page) is var at && Math.Abs(at - 5) > 0.1 && starts.Any(x => Math.Abs(x - at) < 0.3), "the cursor at the take's place");
        await MapStop(page);

        // a drop's Hear it on the message line: from the bar before the join
        var view2 = await Remade(page, async () =>
        {
            await Block(page, d).ClickAsync();
            await Block(page, d).FocusAsync();
            await page.Page.Keyboard.PressAsync("Delete");
        });
        var hear = page.Page.Locator(".map-message button", new() { HasText = "Hear it" });
        await page.Until(() => hear.IsVisibleAsync(), "the message line's Hear it");
        // the cursor put elsewhere first, which Hear it moves
        await page.Page.EvaluateAsync("() => document.querySelector('.map-scroller').scrollLeft = 0");
        await ClickRuler(page, 3);
        await CursorAt(page, 3, true, "the ruler clicked");
        await hear.ClickAsync();
        var join = Start(view2, d);
        var before = Bars(view2).Last(x => x < join - 1e-6);
        await CursorAt(page, before, false, "the message line's Hear it");
        await MapStop(page);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The loop's restart plays its section again, the cursor left where it was put.</summary>
    [Test]
    public async Task TheLoopsRestart_LeavesTheCursor()
    {
        var (page, view) = await Open(site);
        await using var _page = page;
        var count = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
        // a short section past the start, selected by a key, the loop on
        var c = Enumerable.Range(1, count - 1).Where(x => Start(view, x) is > 5 and < 40).OrderBy(x => End(view, x) - Start(view, x)).First();
        var (start, end) = (Start(view, c), End(view, c));
        await Block(page, 0).FocusAsync();
        for (var i = 0; i < c; i++) await page.Page.Keyboard.PressAsync("ArrowRight");
        await page.Page.Keyboard.PressAsync("l");
        await Assert.That(await page.Page.Locator(".map-loop").GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        await Ruler(page).FocusAsync();
        // the time before it in the lanes' view, however wide their room, which the section's selection may have scrolled past
        await page.Page.EvaluateAsync(
            "t => document.querySelector('.map-scroller').scrollLeft = t / Number(document.querySelector('.map-ruler-track').getAttribute('aria-valuemax')) * document.querySelector('.map-ruler-content').getBoundingClientRect().width",
            start - 4);
        await page.Until(async () => !double.IsNaN(await RulerX(page, start - 2)), "the time before the section in view");
        await ClickRuler(page, start - 2);
        var cursor = await Cursor(page);
        await page.Page.Keyboard.PressAsync("Space");
        await page.Until(async () => await Playhead(page) > end - 1, "the song played to the section's end", (int)(end - start) + 15);
        await page.Until(async () => await Playhead(page) is var at && at < end - 1 && at >= start - 0.3, "the section played again", 10);
        await Assert.That(await Cursor(page)).IsEqualTo(cursor);
        await MapStop(page);
        await CursorAt(page, cursor, true, "stopped");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The song's last appearance looped, which the song's end restarts as it comes before the section's: the cursor left where it was put.</summary>
    [Test]
    public async Task TheLastAppearancesLoop_RestartedByTheSongsEnd_LeavesTheCursor()
    {
        var (page, view) = await Open(site);
        await using var _page = page;
        // the song's last appearance, its tail's where it has one, by its column head, the song's own end in it, so that
        // the song ends before the section does
        var last = view.GetProperty("appearances").GetArrayLength() - 1;
        var (start, end) = (Start(view, last), End(view, last));
        var seconds = view.GetProperty("seconds").GetDouble();
        Console.WriteLine($"the last appearance {start:0.00} to {end:0.00} s, the song {seconds:0.00} s");
        await Assert.That(seconds - end).IsLessThan(0.05);
        await Head(page, last).ClickAsync();
        await page.Page.Keyboard.PressAsync("l");
        await Assert.That(await page.Page.Locator(".map-loop").GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        // the cursor put a few seconds before the end, by the seek bar
        await page.Page.Locator("#seek").EvaluateAsync("(x, share) => { x.value = String(share); x.dispatchEvent(new Event('change')); }", (end - 3) / seconds);
        await page.Until(async () => Math.Abs(await Cursor(page) - (end - 3)) < 0.5, "the cursor before the end");
        var cursor = await Cursor(page);
        await Play(page);
        await page.Until(() => IsPlaying(page), "the song playing");
        await page.Until(async () => await Playhead(page) is var at && at < end - 4 && at >= start - 0.3, "the section played again from its start", 15);
        await Assert.That(await IsPlaying(page)).IsTrue();
        await Assert.That(await Cursor(page)).IsEqualTo(cursor);
        await MapStop(page);
        await CursorAt(page, cursor, true, "stopped");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A bracket clicked selects the block nearest it and puts the cursor at the bracket's own start.</summary>
    [Test]
    public async Task ABracketClicked_SelectsTheNearestBlock_AndPutsTheCursorAtItsStart()
    {
        var (page, view) = await Open(site);
        await using var _page = page;
        var bracket = page.Page.Locator(".map-bracket").Last;
        await Assert.That(await page.Page.Locator(".map-bracket").CountAsync()).IsGreaterThan(0);
        var kind = (await bracket.GetAttributeAsync("class"))!.Contains("ending") ? "ending" : "intro";
        var start = double.Parse((await bracket.GetAttributeAsync("data-start"))!, CultureInfo.InvariantCulture);
        var blocks = page.Page.Locator(".map-blocks .map-block");
        var nearest = kind == "ending" ? blocks.Last : blocks.First;
        // the cursor elsewhere first
        await ClickRuler(page, 7);
        await CursorAt(page, 7, true, "the ruler clicked");
        await bracket.ClickAsync();
        await CursorAt(page, start, true, $"the {kind}'s bracket clicked");
        await Assert.That(await nearest.GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A section's tempo set: the cursor stays at its bar and its place in the bar, the playhead, stopped there, with it.</summary>
    [Test]
    public async Task ATempoSet_KeepsTheCursorAtItsBar_ThePlayheadWithIt()
    {
        var (page, view) = await Open(site);
        await using var _page = page;
        var count = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
        var first = view.GetProperty("appearances")[0].GetProperty("section").GetInt64();
        var c = Enumerable.Range(1, count - 1).First(x => Start(view, x) is > 10 and < 40 && view.GetProperty("appearances")[x].GetProperty("section").GetInt64() != first);
        var appearance = view.GetProperty("appearances")[c];
        var bars = Bars(view);
        var (at, bar) = (appearance.GetProperty("firstBar").GetInt32(), 1);

        // its Values unfolded at its head, then the cursor put at the middle of its second bar
        await Head(page, c).ClickAsync();
        var values = page.Page.Locator(".map-selected .map-section-values");
        if (await values.GetAttributeAsync("open") is null) await values.Locator(":scope > summary").ClickAsync();
        var tempo = page.Page.Locator(".map-selected .map-section-value[data-value='section.tempo'] select");
        await page.Until(() => tempo.IsEnabledAsync(), "the section's tempo offered");
        var middle = (bars[at + bar] + bars[at + bar + 1]) / 2;
        await ClickRuler(page, middle);
        await CursorAt(page, middle, true, "the ruler clicked");
        var share = (await Cursor(page) - bars[at + bar]) / (bars[at + bar + 1] - bars[at + bar]);

        var other = await tempo.EvaluateAsync<string>("x => [...x.options].find(o => !o.selected && !o.disabled && o.value !== '').value");
        var after = await Remade(page, () => tempo.SelectOptionAsync(other));
        var now = Bars(after);
        var nowAt = after.GetProperty("appearances")[c].GetProperty("firstBar").GetInt32();
        var expected = now[nowAt + bar] + share * (now[nowAt + bar + 1] - now[nowAt + bar]);
        Console.WriteLine($"tempo {other}: the bar from {bars[at + bar]:0.00} to {now[nowAt + bar]:0.00} s, its length from {bars[at + bar + 1] - bars[at + bar]:0.00} to {now[nowAt + bar + 1] - now[nowAt + bar]:0.00}");
        await Assert.That(Math.Abs((now[nowAt + bar + 1] - now[nowAt + bar]) - (bars[at + bar + 1] - bars[at + bar]))).IsGreaterThan(0.01);
        await CursorAt(page, expected, true, "the song made again");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>An appearance dropped with the cursor in it: cursor and playhead to the bar before the join; a new song: to its start.</summary>
    [Test]
    public async Task ADropOfTheCursorsAppearance_CarriesItToTheBarBeforeTheJoin_AndANewSongToItsStart()
    {
        var (page, view) = await Open(site);
        await using var _page = page;
        var c = ColumnAfter(view, 10);
        // the block selected, then the cursor put inside it
        await Block(page, c).ClickAsync();
        await ClickRuler(page, Start(view, c) + 3);
        await page.Until(async () => await Cursor(page) > Start(view, c) + 2, "the cursor inside the appearance");
        var after = await Remade(page, async () =>
        {
            await Block(page, c).FocusAsync();
            await page.Page.Keyboard.PressAsync("Delete");
        });
        var join = Start(after, c);
        await CursorAt(page, Bars(after).Last(x => x < join - 1e-6), true, "the appearance dropped");

        // a new song: the cursor at its start
        var seed = await page.Seed();
        await page.Page.Locator("#generate").DispatchEventAsync("click");
        await page.Until(async () => await page.Seed() != seed && await page.IsGenerateEnabled(), "the next song");
        await page.Until(async () => await page.Page.Locator(".map-ruler-track").GetAttributeAsync("aria-valuenow") == "0", "the cursor at the new song's start");
        // a cursor at 0, not none: its mark shown at the start once the song plays on from it, as a new song asked for does
        if (!await IsPlaying(page)) await Play(page);
        await page.Until(() => page.Page.Locator(".map-ruler-cursor").IsVisibleAsync(), "the cursor's mark shown as the new song plays");
        await Assert.That(await page.Page.Locator(".map-ruler-content").EvaluateAsync<string>("x => x.style.getPropertyValue('--cursor')")).IsEqualTo("0");
        await MapStop(page);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The song's end, going on to no other, returns to the cursor: with the map open, and closed with autoplay off.</summary>
    [Test]
    public async Task TheSongsEnd_ReturnsToTheCursor()
    {
        var (page, view) = await Open(site);
        await using var _page = page;
        if (await page.Page.Locator("#autoplay").GetAttributeAsync("aria-pressed") == "true")
            await page.Page.Locator("#autoplay").DispatchEventAsync("click");
        var c = ColumnAfter(view, 10);
        var seek = page.Page.Locator("#seek");

        // near the end, playing, a cell clicked putting the cursor alone
        await seek.EvaluateAsync("x => { x.value = '0.95'; x.dispatchEvent(new Event('change')); }");
        await Play(page);
        await page.Until(() => IsPlaying(page), "the song playing");
        await Cell(page, c).ClickAsync();
        await CursorAt(page, Start(view, c), false, "a cell clicked while playing");
        await Assert.That(await IsPlaying(page)).IsTrue();
        await page.Until(async () => !await IsPlaying(page), "the song ended", 30);
        await CursorAt(page, Start(view, c), true, "the song ended with the map open");

        // closed, autoplay off: the seek bar's place
        await page.CloseMap();
        await seek.EvaluateAsync("x => { x.value = '0.985'; x.dispatchEvent(new Event('change')); }");
        await page.Page.Locator("#play").ClickAsync();
        await page.Until(() => IsPlaying(page), "the song playing");
        await page.Until(async () => !await IsPlaying(page), "the song ended", 20);
        await Assert.That(double.Parse(await seek.InputValueAsync(), CultureInfo.InvariantCulture)).IsEqualTo(0.985).Within(0.002);
        await Assert.That(page.Errors).IsEmpty();
    }
}
