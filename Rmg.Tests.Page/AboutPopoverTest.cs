using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     A value's row's (?) and ! (daw §3, A row; map.js aboutOf): the (?), "About ‹label›", opening a popover of the help
///     and what the song chose, no longer under the row, which Escape closes back on the (?), a press outside closes, one
///     open at a time, and a remake closes, focus kept on its (?); a row a rule plays otherwise showing ! in its place, its
///     popover saying why, then the help; and the corner's rows (daw §3, The corner's song values), "your setting for every
///     song" on the second line, the popover saying the box is for this song only, Use for new songs too on the second line,
///     and their amounts' output beside their sliders.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class AboutPopoverTest(Site site)
{
    private const string Feel = "section.timeFeel";

    /// <summary>
    ///     The map of the song on the page opened, a song whose view <paramref name="fits" />, generated again until one does,
    ///     its view as the server answered it.
    /// </summary>
    private static async Task<JsonElement> OpenMap(SongPage page, Func<JsonElement, bool> fits)
    {
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        for (var tries = 0; ; tries++)
        {
            var view = (await response.JsonAsync())!.Value.GetProperty("view").Clone();
            if (fits(view) || tries == 24)
            {
                await Assert.That(fits(view)).IsTrue();
                var blocks = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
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

    /// <summary>Does something that makes the song again, and waits for it made and shown.</summary>
    private static async Task Remade(SongPage page, Func<Task> act)
    {
        var before = await Shown(page);
        await act();
        await page.Until(async () => await Shown(page) > before, "the song made again and shown");
        await page.Settled();
    }

    /// <summary>Does something that asks for the song again, and waits for it made and shown: the view the server answered.</summary>
    private static async Task<JsonElement> Asked(SongPage page, Func<Task> act)
    {
        var before = await Shown(page);
        var response = await page.Page.RunAndWaitForResponseAsync(act, IsView);
        await page.Until(async () => await Shown(page) > before, "the song made again and shown");
        await page.Settled();
        return (await response.JsonAsync())!.Value.GetProperty("view").Clone();
    }

    private static JsonElement Appearance(JsonElement view, int column) => view.GetProperty("appearances")[column];

    private static long Section(JsonElement view, int column) => Appearance(view, column).GetProperty("section").GetInt64();

    /// <summary>The columns a section plays in.</summary>
    private static int[] Columns(JsonElement view, long section) =>
        [..view.GetProperty("appearances").EnumerateArray().Select((x, i) => (x, i)).Where(a => a.x.GetProperty("section").GetInt64() == section).Select(a => a.i)];

    /// <summary>The first column of a section whose time feel the song drew, -1 where none does.</summary>
    private static int FeelColumn(JsonElement view) =>
        Enumerable.Range(0, view.GetProperty("appearances").GetArrayLength())
            .FirstOrDefault(c => Columns(view, Section(view, c))[0] == c && Drawn(view, c, Feel) is not null && Drawn(view, c, "section.energy") is not null, -1);

    /// <summary>A value the song drew at an appearance, its option or its value in words; null where the view gives none.</summary>
    private static string? Drawn(JsonElement view, int column, string choice) =>
        Appearance(view, column).GetProperty("values").TryGetProperty(choice, out var value) ? value.GetProperty("drawn").ToString() : null;

    private static ILocator Head(SongPage page, int column) => page.Page.Locator(".map-head").Nth(column);

    private static ILocator Selected(SongPage page) => page.Page.Locator(".map-selected");

    private static ILocator Row(SongPage page, string choice) => Selected(page).Locator($".map-section-value[data-value='{choice}']");

    private static ILocator About(ILocator row) => row.Locator(".map-set-about");

    private static ILocator Popover(ILocator row) => row.Locator(".map-set-popover");

    /// <summary>A row's second line's state, which never says what the song chose: its popover does.</summary>
    private static async Task<string> State(ILocator row)
    {
        var state = await row.Locator(".map-set-state").TextContentAsync() ?? "";
        await Assert.That(state).DoesNotContain("the song chose");
        return state;
    }

    private static Task<string?> Focused(SongPage page) => page.Page.EvaluateAsync<string?>("() => document.activeElement?.dataset.focusKey ?? null");

    /// <summary>The classes of a popover's parts, in their order, each its first.</summary>
    private static Task<string[]> Parts(ILocator popover) => popover.EvaluateAsync<string[]>("x => [...x.children].filter(c => !c.hidden).map(c => c.classList[0])");

    /// <summary>A section's head selected, at This where asked, and its Values unfolded.</summary>
    private static async Task Unfold(SongPage page, int column, bool isThis = false)
    {
        await Head(page, column).ClickAsync();
        if (isThis) await Selected(page).Locator(".map-reach-option[data-reach='this']").ClickAsync();
        var values = Selected(page).Locator(".map-section-values");
        if (await values.GetAttributeAsync("open") is null) await values.Locator(":scope > summary").ClickAsync();
        await page.Until(async () => await values.GetAttributeAsync("open") is not null, "the Values unfolded");
    }

    [Test]
    public async Task TheAbout_OpensTheHelpAndTheSongsChoice_EscapeClosesItBackOnIt_APressOutsideClosesIt_AndOneIsOpenAtATime()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => FeelColumn(x) >= 0);
        var column = FeelColumn(view);
        await Unfold(page, column);
        var row = Row(page, Feel);
        var about = About(row);
        var popover = Popover(row);
        var drawn = (await row.Locator("select").EvaluateAsync<string>("x => x.selectedOptions[0].text")).Split(" · ")[0];
        var label = (await row.Locator(".map-set-label").TextContentAsync())!;

        // the (?), named by its label, closed, the help in its popover rather than under the row
        await Assert.That(await about.TextContentAsync()).IsEqualTo("?");
        await Assert.That(await about.GetAttributeAsync("aria-label")).IsEqualTo($"About {char.ToLowerInvariant(label[0])}{label[1..]}");
        await Assert.That(await about.GetAttributeAsync("aria-expanded")).IsEqualTo("false");
        await Assert.That(await about.GetAttributeAsync("aria-controls")).IsEqualTo(await popover.GetAttributeAsync("id"));
        await Assert.That(await popover.IsHiddenAsync()).IsTrue();
        await Assert.That(await row.Locator(":scope > .map-set-help").CountAsync()).IsEqualTo(0);

        // opened: the help, then what the song chose
        await about.ClickAsync();
        await Assert.That(await popover.IsVisibleAsync()).IsTrue();
        await Assert.That(await about.GetAttributeAsync("aria-expanded")).IsEqualTo("true");
        await Assert.That(await Parts(popover)).IsEquivalentTo(["map-set-help", "map-set-chose"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(await popover.Locator(".map-set-help").IsVisibleAsync()).IsTrue();
        await Assert.That(await popover.Locator(".map-set-chose").TextContentAsync()).IsEqualTo($"The song chose {char.ToLowerInvariant(drawn[0])}{drawn[1..]}");

        // Escape closes it, the focus on its (?), the section still selected
        var name = await Selected(page).Locator(".map-selected-name").TextContentAsync();
        await about.PressAsync("Escape");
        await Assert.That(await popover.IsHiddenAsync()).IsTrue();
        await Assert.That(await about.GetAttributeAsync("aria-expanded")).IsEqualTo("false");
        await Assert.That(await Focused(page)).IsEqualTo($"about:{Feel}");
        await Assert.That(await Selected(page).Locator(".map-selected-name").TextContentAsync()).IsEqualTo(name);

        // a press outside it closes it
        await about.ClickAsync();
        await Assert.That(await popover.IsVisibleAsync()).IsTrue();
        await Selected(page).Locator(".map-selected-name").ClickAsync();
        await Assert.That(await popover.IsHiddenAsync()).IsTrue();
        await Assert.That(await about.GetAttributeAsync("aria-expanded")).IsEqualTo("false");

        // one open at a time: another row's opened closes this one's
        await about.ClickAsync();
        var energy = Row(page, "section.energy");
        await About(energy).ClickAsync();
        await Assert.That(await popover.IsHiddenAsync()).IsTrue();
        await Assert.That(await about.GetAttributeAsync("aria-expanded")).IsEqualTo("false");
        await Assert.That(await Popover(energy).IsVisibleAsync()).IsTrue();
        await Assert.That(await Selected(page).Locator(".map-set-popover:visible").CountAsync()).IsEqualTo(1);
        // and its own (?) again closes it
        await About(energy).ClickAsync();
        await Assert.That(await Popover(energy).IsHiddenAsync()).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AnOverriddenRowsPopover_HoldsTheSongsChoice_AndARemakeClosesIt_TheFocusKeptOnItsAbout()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => FeelColumn(x) >= 0);
        var column = FeelColumn(view);
        await Unfold(page, column);
        var row = Row(page, Feel);
        var select = row.Locator("select");
        var drawn = (await select.EvaluateAsync<string>("x => x.selectedOptions[0].text")).Split(" · ")[0];
        var other = await select.InputValueAsync() == "double" ? "half" : "double";
        await Asked(page, () => select.SelectOptionAsync(other));

        // overridden: its second line without what the song chose, which its popover holds
        await Assert.That(await row.Locator(".map-set-box").IsCheckedAsync()).IsTrue();
        await Assert.That(await State(row)).StartsWith(", overridden".Insert(0, (await select.EvaluateAsync<string>("x => x.selectedOptions[0].text")).Split(" · ")[0]));
        await About(row).ClickAsync();
        await Assert.That(await Popover(row).Locator(".map-set-chose").TextContentAsync()).IsEqualTo($"The song chose {char.ToLowerInvariant(drawn[0])}{drawn[1..]}");
        // in the row's flow under its line, the second line below it in sight, not covered
        var second = row.Locator(".map-set-second");
        await Assert.That(await second.IsVisibleAsync()).IsTrue();
        var (open, line) = ((await Popover(row).BoundingBoxAsync())!, (await second.BoundingBoxAsync())!);
        await Assert.That((double)line.Y).IsGreaterThanOrEqualTo(open.Y + open.Height - 0.5);

        // the focus in the popover, Delete there, the row's: unticked, the popover closed by the remake, the focus on its (?)
        await Popover(row).FocusAsync();
        await Assert.That(await Popover(row).EvaluateAsync<bool>("x => x.contains(document.activeElement)")).IsTrue();
        await Remade(page, () => Popover(row).PressAsync("Delete"));
        await Assert.That(await row.Locator(".map-set-box").IsCheckedAsync()).IsFalse();
        await page.Until(async () => await Focused(page) == $"about:{Feel}", "the (?) focused again");
        await Assert.That(await Popover(row).IsHiddenAsync()).IsTrue();
        await Assert.That(await About(row).GetAttributeAsync("aria-expanded")).IsEqualTo("false");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ARowARulePlaysOtherwise_ShowsItsBang_ItsPopoverSayingWhyThenTheHelp()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Columns(x, Section(x, 0)).Length > 1);
        var columns = Columns(view, Section(view, 0));
        await Unfold(page, 0);
        var row = Row(page, "section.tempo");
        await Assert.That(await About(row).TextContentAsync()).IsEqualTo("?");
        // the tempo set at every appearance of the song's first section, which the first plays as the song's
        var answered = await Asked(page, () => row.Locator("select").SelectOptionAsync("3:2"));
        var rule = answered.GetProperty("edits").GetProperty("overridden").EnumerateArray()
            .Single(x => x.GetProperty("what").GetString() == "set" && x.GetProperty("choice").GetString() == "section.tempo").GetProperty("rule").GetString()!;
        var label = (await row.Locator(".map-set-label").TextContentAsync())!;

        // ! in the (?)'s place, named so; the second line still saying where it plays otherwise
        var bang = About(row);
        await page.Until(async () => await bang.TextContentAsync() == "!", "the row's !");
        await Assert.That(await bang.GetAttributeAsync("aria-label")).IsEqualTo($"{label}: played otherwise");
        await Assert.That(await State(row)).Contains(" · played otherwise in ");

        // its popover: why, the rule, then the help
        await bang.ClickAsync();
        var popover = Popover(row);
        await Assert.That(await popover.IsVisibleAsync()).IsTrue();
        var parts = await Parts(popover);
        await Assert.That(parts.Take(2).ToArray()).IsEquivalentTo(["map-set-why", "map-set-help"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        var why = (await popover.Locator(".map-set-why").TextContentAsync())!;
        await Assert.That(why).StartsWith("Played otherwise in ");
        await Assert.That(why).Contains($"({rule})");
        await bang.PressAsync("Escape");
        await Assert.That(await Focused(page)).IsEqualTo("about:section.tempo");

        // at This of another appearance, which plays it as set: its (?)
        await Unfold(page, columns[1], isThis: true);
        await Assert.That(await About(Row(page, "section.tempo")).TextContentAsync()).IsEqualTo("?");
        await Assert.That(await Popover(Row(page, "section.tempo")).Locator(".map-set-why").CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheLastRowsPopover_IsScrolledIntoTheInspectorsView()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => FeelColumn(x) >= 0);
        await Unfold(page, FeelColumn(view));
        // the Effects and tricks unfolded too, the longest list under the head
        var effects = Selected(page).Locator(".map-effects");
        if (await effects.CountAsync() > 0 && await effects.GetAttributeAsync("open") is null) await effects.Locator(":scope > summary").ClickAsync();
        var last = Selected(page).Locator(".map-set").Last;
        await About(last).ClickAsync();
        await Assert.That(await Popover(last).IsVisibleAsync()).IsTrue();
        // inside the box the inspector shows of it, its nearest scroller's and the window's
        var inside = await Popover(last).EvaluateAsync<bool>("""
            x => {
                let box = { top: 0, bottom: window.innerHeight };
                for (let e = x.parentElement; e !== null; e = e.parentElement) {
                    const style = getComputedStyle(e);
                    if (!/(auto|scroll)/.test(style.overflowY) || e.scrollHeight <= e.clientHeight) continue;
                    const r = e.getBoundingClientRect();
                    box = { top: Math.max(box.top, r.top), bottom: Math.min(box.bottom, r.bottom) };
                    break;
                }
                const r = x.getBoundingClientRect();
                return r.top >= box.top - 1 && r.bottom <= box.bottom + 1;
            }
            """);
        await Assert.That(inside).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    private static ILocator Value(SongPage page, string key) => page.Page.Locator($".map-inspector .map-value[data-value='{key}']");

    private static ILocator Chip(SongPage page, string key) => page.Page.Locator($".map-chip-button[data-value='{key}']");

    [Test]
    public async Task TheCornersRows_SayYourSettingForEverySong_ThePopoverWhoseTheBoxIs_UseForNewSongsTooOnTheSecondLine_AndAmountsTheirValue()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        await button.ClickAsync();
        await page.Until(async () => await Shown(page) > 0, "the map shown");
        await page.Page.Locator(".map-corner").ClickAsync();
        var row = Value(page, "tempo");
        await page.Until(() => row.IsVisibleAsync(), "the song's values at the corner");

        // each amount's slider with its value beside it, as a section's
        var amounts = await page.Page.Locator(".map-inspector .map-value input[type=range]").EvaluateAllAsync<string[][]>(
            "xs => xs.map(x => [x.getAttribute('aria-valuetext'), x.closest('.map-set-control').querySelector('output.map-set-amount')?.title ?? null])");
        await Assert.That(amounts.Length).IsGreaterThan(0);
        foreach (var amount in amounts) await Assert.That(amount[1]).IsEqualTo(amount[0]);
        await Assert.That(await row.Locator("output.map-set-amount").TextContentAsync()).IsEqualTo(await Chip(page, "tempo").Locator(".map-chip-value").TextContentAsync());

        // your setting for every song: its box unticked, its second line saying whose the value is, its popover that the box is for this song only
        var panel = page.Page.Locator("input[data-setting='tempo']");
        var steps = int.Parse((await panel.GetAttributeAsync("max"))!) + 1;
        var step = (int.Parse(await panel.InputValueAsync()) + 9) % steps;
        await Remade(page, () => page.SetSetting("tempo", step));
        var given = (await Chip(page, "tempo").Locator(".map-chip-value").TextContentAsync())!;
        await Assert.That(await row.Locator(".map-set-box").IsCheckedAsync()).IsFalse();
        await Assert.That(await row.Locator(".map-set-second .map-set-state").IsVisibleAsync()).IsTrue();
        await Assert.That(await State(row)).IsEqualTo("Your setting for every song");
        await About(row).ClickAsync();
        var popover = Popover(row);
        await Assert.That(await popover.IsVisibleAsync()).IsTrue();
        await Assert.That(await popover.Locator(".map-set-chose").TextContentAsync()).IsEqualTo($"Your setting for every song: {given}");
        await Assert.That(await popover.Locator(".map-note").AllTextContentsAsync())
            .IsEquivalentTo(["Override sets it for this song only; Composition sets it for every song."]);
        // which says nothing of the value, so is not read out with the box
        var whose = await popover.Locator(".map-set-whose").GetAttributeAsync("id");
        await Assert.That(whose is null || !(await row.Locator(".map-set-box").GetAttributeAsync("aria-describedby"))!.Split(' ').Contains(whose)).IsTrue();
        await Assert.That(await row.Locator(".map-set-box").EvaluateAsync<string>(
            "x => x.getAttribute('aria-describedby').split(' ').map(id => document.getElementById(id).textContent).join(' ')")).DoesNotContain("Composition sets it");
        await About(row).PressAsync("Escape");

        // this song's own: ticked, overridden, Use for new songs too on its second line, the popover still saying whose it was
        var slider = row.Locator("input[type=range]");
        var own = (int.Parse(await slider.InputValueAsync()) + 12) % (int.Parse((await slider.GetAttributeAsync("max"))!) + 1);
        await Remade(page, () => slider.EvaluateAsync("(x, step) => { x.value = String(step); x.dispatchEvent(new Event('input', { bubbles: true })); x.dispatchEvent(new Event('change', { bubbles: true })); }", own));
        await Assert.That(await row.Locator(".map-set-box").IsCheckedAsync()).IsTrue();
        await Assert.That(await State(row)).IsEqualTo($"{await Chip(page, "tempo").Locator(".map-chip-value").TextContentAsync()}, overridden");
        await Assert.That(await row.Locator(".map-set-second .map-use-new").TextContentAsync()).IsEqualTo("Use for new songs too");
        await Assert.That(await popover.Locator(".map-set-chose").TextContentAsync()).IsEqualTo($"Your setting for every song: {given}");
        await Assert.That(await popover.Locator(".map-note").AllTextContentsAsync())
            .IsEquivalentTo(["Override sets it for this song only; Composition sets it for every song."]);
        await Assert.That(page.Errors).IsEmpty();
    }
}
