using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     Selecting and editing from a value lane (daw §4, Selecting and Editing, step D2): a segment focused or clicked selects
///     its appearance's cell or its column head at This, which the switch's memory does not keep, and reveals its row in the
///     inspector, its fold open, scrolled into view and highlighted, focus staying on the segment; Enter to the row's control
///     and Escape back; Delete removing the override at its reach; Same as before, by Shift+Delete or the row's button,
///     removing the segment's own override where it is the change, else overriding it to the earlier appearance's value,
///     every appearance's where its entry is set so only, not where its row would not offer it, "No change here" where
///     nothing differs; the take keys' message; and focus after a remake, by the lane and the appearance's identity.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class LaneEditTest(Site site)
{
    /// <summary>
    ///     A verse, a chorus three times and a bridge, [verse, chorus, verse, chorus, bridge, chorus]: the chords rest in the
    ///     1st verse, play strings in the verses and the bridge and tremolo strings in the choruses, which a rule keeps there
    ///     whatever is set; a turnaround in every chorus alone, which cannot play in a verse; one meter throughout, 6/8, and
    ///     one mode.
    /// </summary>
    private const string Song = "?song=lanes0";

    private const string Instrument = "section.instrument.chords";

    private const string Turnaround = "turnaround.turnaround";

    private const string Meter = "section.meter";

    private const string Feel = "section.timeFeel";

    private const string Mode = "section.mode";

    private const string LanesKey = "rmg.map.lanes";

    private static ILocator Lanes(SongPage page) => page.Page.Locator(".map-value-lanes");

    private static ILocator Lane(SongPage page, string key) => page.Page.Locator($".map-value-lane[data-key='{key}']");

    private static ILocator Segment(SongPage page, string key, int column) => Lane(page, key).Locator($"[role=gridcell][data-column='{column}']");

    private static ILocator Selected(SongPage page) => page.Page.Locator(".map-selected");

    private static ILocator Row(SongPage page, string key) => Selected(page).Locator($"[data-focus-key='row:{key}']");

    private static ILocator Highlighted(SongPage page) => Selected(page).Locator(".map-set.is-highlighted");

    /// <summary>The menu of a lane's values, opened where the lane was pressed.</summary>
    private static ILocator Values(SongPage page) => page.Page.Locator(".map-values-menu");

    private static ILocator Reach(SongPage page, string reach) => Selected(page).Locator($".map-reach-option[data-reach='{reach}']");

    private static Task<bool> IsFocused(ILocator element) => element.EvaluateAsync<bool>("x => x === document.activeElement");

    private static Task<double> WindowScrolled(SongPage page) => page.Page.EvaluateAsync<double>("() => window.scrollY");

    /// <summary>A script that keeps a choice of lanes shown before the page's first load alone.</summary>
    private static string Shown(params string[] keys) =>
        $"if (!sessionStorage.getItem('kept')) {{ sessionStorage.setItem('kept', '1'); localStorage.setItem('{LanesKey}', {JsonSerializer.Serialize(JsonSerializer.Serialize(new { shown = keys, hidden = Array.Empty<string>(), heights = new { } }))}); }}";

    /// <summary>An edited link's fragment, of these sets, as the page writes it (app.js encodeEdits).</summary>
    private static string Edits(params JsonObject[] sets) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(new JsonObject { ["sets"] = new JsonArray([..sets]) }.ToJsonString())).Replace('+', '-').Replace('/', '_').TrimEnd('=');

    /// <summary>A set of the song's at a column's section, of every appearance, or of the column's own where <paramref name="own" />.</summary>
    private static JsonObject SetAt(JsonElement view, int column, string choice, string? option, double? value = null, bool own = false)
    {
        var appearance = view.GetProperty("appearances")[column];
        var set = new JsonObject
        {
            ["section"] = appearance.GetProperty("section").GetInt64(), ["choice"] = choice, ["option"] = option, ["value"] = value,
            ["role"] = appearance.GetProperty("role").GetString(),
        };
        if (own) set["appearance"] = new JsonObject { ["ordinal"] = appearance.GetProperty("ordinal").GetInt32(), ["copy"] = appearance.GetProperty("copy").GetInt32() };
        return set;
    }

    /// <summary>The song's view, as the server serves it unedited.</summary>
    private static async Task<JsonElement> View(Site site)
    {
        using var client = new HttpClient { BaseAddress = site.Address, Timeout = TimeSpan.FromSeconds(60) };
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/songs/generate") { Content = JsonContent.Create(new { seed = "lanes0" }) };
        request.Headers.Accept.ParseAdd("application/json");
        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("view").Clone();
    }

    /// <summary>The editing view of the song at <paramref name="path" /> in a page of its own, its lanes shown, <paramref name="script" /> run before the page's own.</summary>
    private static async Task<SongPage> OpenSong(Site site, string path, string? script = null, int width = 1280, Func<IBrowserContext, Task>? prepare = null)
    {
        var page = await SongPage.Open(site, path, script: script, prepare: prepare);
        await page.Page.SetViewportSizeAsync(width, 720);
        await page.FirstSong();
        if (!await page.Page.Locator(".map").IsVisibleAsync())
        {
            await page.Until(() => page.Page.Locator("#map").IsVisibleAsync(), "the map offered");
            await page.Page.Locator("#map").ClickAsync();
        }

        await page.Until(async () => await page.Page.Locator(".map-block").CountAsync() > 0, "the map showing the song's sections", 30);
        await page.Until(async () => await page.Page.Locator(".map-lanes-button").GetAttributeAsync("aria-label") is { } label && label.StartsWith("Lanes, "), "the lanes shown", 30);
        return page;
    }

    private static async Task<int> ShownCount(SongPage page) => int.Parse(await page.Page.Locator(".map").GetAttributeAsync("data-shown") ?? "0");

    /// <summary>Does something that makes the song again, and waits for it made and shown: the request it was made by, null where the page had its answer kept.</summary>
    private static async Task<SongRequest?> Remade(SongPage page, Func<Task> act)
    {
        var before = (Requests: page.Requests.Count, Shown: await ShownCount(page));
        await act();
        await page.Until(async () => await ShownCount(page) > before.Shown, "the song made again and shown", 30);
        await page.Settled(30);
        return page.Since(before.Requests).LastOrDefault(x => x.Ended == "200");
    }

    /// <summary>The sets a request asked for, each "section choice option value appearance", "-" for none.</summary>
    private static string[] Sets(SongRequest? request) =>
        request is not null && request.Body.TryGetProperty("sets", out var sets)
            ? [..sets.EnumerateArray().Select(x => string.Join(' ', x.GetProperty("section").GetInt64(), x.GetProperty("choice").GetString(),
                x.GetProperty("option").ValueKind == JsonValueKind.Null ? "-" : x.GetProperty("option").GetString(),
                x.GetProperty("value").ValueKind == JsonValueKind.Null ? "-" : x.GetProperty("value").GetDouble().ToString("0.##", CultureInfo.InvariantCulture),
                x.TryGetProperty("appearance", out var at) ? $"{at.GetProperty("ordinal").GetInt32()}/{at.GetProperty("copy").GetInt32()}" : "-"))]
            : [];

    private static long Section(JsonElement view, int column) => view.GetProperty("appearances")[column].GetProperty("section").GetInt64();

    private static string AtOf(JsonElement view, int column) =>
        $"{view.GetProperty("appearances")[column].GetProperty("ordinal").GetInt32()}/{view.GetProperty("appearances")[column].GetProperty("copy").GetInt32()}";

    /// <summary>A segment's value, as its name says it after its place: "Chords' instrument in the 2nd chorus: Tremolo Strings" gives "Tremolo Strings".</summary>
    private static async Task<string> ValueOf(ILocator segment)
    {
        var name = (await segment.GetAttributeAsync("aria-label"))!;
        var value = name[(name.IndexOf(": ", StringComparison.Ordinal) + 2)..];
        return value.Split(", ")[0];
    }

    /// <summary>Whether an element lies inside another's box, as the window shows them.</summary>
    private static Task<bool> IsInside(SongPage page, string inner, string outer) => page.Page.EvaluateAsync<bool>(
        "([inner, outer]) => { const a = document.querySelector(inner).getBoundingClientRect(), b = outer === 'window' ? { top: 0, bottom: window.innerHeight } : document.querySelector(outer).getBoundingClientRect(); return a.top >= b.top - 0.5 && a.bottom <= b.bottom + 0.5; }",
        new[] { inner, outer });

    [Test]
    public async Task ASegmentFocused_SelectsItsCellAtThis_ItsRowRevealedAndHighlighted_FocusStaying()
    {
        await using var page = await OpenSong(site, Song, Shown(Instrument, Turnaround));
        await page.Until(() => Lane(page, Turnaround).IsVisibleAsync(), "the lanes chosen shown");
        var scrolled = await WindowScrolled(page);

        // a part's key: the chords' cell in the 2nd chorus, at This, its Values open, its row highlighted, focus on the
        // segment, the window left where it was
        var segment = Segment(page, Instrument, 3);
        await segment.EvaluateAsync("x => x.focus({ preventScroll: true })");
        await page.Until(() => Row(page, Instrument).IsVisibleAsync(), "the instrument's row shown");
        await Assert.That(await page.Page.Locator(".map-cell[data-part='chords']").Nth(3).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(await segment.GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(await Reach(page, "this").GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        await Assert.That(await Selected(page).Locator(".map-cell-values").GetAttributeAsync("open")).IsNotNull();
        await Assert.That(await Highlighted(page).CountAsync()).IsEqualTo(1);
        await Assert.That(await Highlighted(page).GetAttributeAsync("data-focus-key")).IsEqualTo($"row:{Instrument}");
        await Assert.That(await IsFocused(segment)).IsTrue();
        await Assert.That(await WindowScrolled(page)).IsEqualTo(scrolled);

        // a section's key, by a click: its column head, at This, its effects and tricks open, its row scrolled into the
        // docked inspector's view by its own scroll
        var head = Segment(page, Turnaround, 1);
        await head.ClickAsync();
        await page.Until(() => Row(page, Turnaround).IsVisibleAsync(), "the turnaround's row shown");
        await Assert.That(await page.Page.Locator(".map-head").Nth(1).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(await page.Page.Locator(".map-cell[aria-selected='true']").CountAsync()).IsEqualTo(0);
        await Assert.That(await Reach(page, "this").GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        await Assert.That(await Selected(page).Locator(".map-effects").GetAttributeAsync("open")).IsNotNull();
        await Assert.That(await Highlighted(page).GetAttributeAsync("data-focus-key")).IsEqualTo($"row:{Turnaround}");
        await Assert.That(await IsInside(page, $".map-selected [data-focus-key='row:{Turnaround}']", ".map-inspector")).IsTrue();
        // its values open where it was pressed, and Escape back to it
        await Assert.That(await Values(page).CountAsync()).IsEqualTo(1);
        await page.Page.Keyboard.PressAsync("Escape");
        await Assert.That(await IsFocused(head)).IsTrue();

        // the row out of the docked inspector's view, and the next appearance's segment focused: the inspector scrolls to it,
        // by its own scroll, the window still
        await page.Page.EvaluateAsync("() => document.querySelector('.map-inspector').scrollTop = 0");
        await Assert.That(await IsInside(page, $".map-selected [data-focus-key='row:{Turnaround}']", ".map-inspector")).IsFalse().Because("the row out of view first");
        scrolled = await WindowScrolled(page);
        await head.PressAsync("ArrowRight");
        await Assert.That(await IsFocused(Segment(page, Turnaround, 2))).IsTrue();
        await Assert.That(await page.Page.EvaluateAsync<double>("() => document.querySelector('.map-inspector').scrollTop")).IsGreaterThan(0);
        await Assert.That(await IsInside(page, $".map-selected [data-focus-key='row:{Turnaround}']", ".map-inspector")).IsTrue();
        await Assert.That(await WindowScrolled(page)).IsEqualTo(scrolled);

        // the lanes drawn again, as Lanes ▾ shows another: the segment selected marked still
        await page.Page.Locator(".map-lanes-button").ClickAsync();
        await page.Page.GetByRole(AriaRole.Dialog, new() { Name = "Choose lanes", Exact = true }).Locator($"input[type=checkbox][value='{Mode}']").CheckAsync();
        await page.Until(() => Lane(page, Mode).IsVisibleAsync(), "the mode's lane shown");
        await Assert.That(await Segment(page, Turnaround, 2).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(await Lanes(page).Locator(".map-value.is-selected").CountAsync()).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheBlockAndTheHead_KeepEvery_AfterArrowingAlongALane()
    {
        await using var page = await OpenSong(site, Song, Shown(Turnaround));
        await page.Until(() => Lane(page, Turnaround).IsVisibleAsync(), "the turnaround's lane shown");
        var block = page.Page.Locator(".map-blocks .map-block").Nth(3);
        await block.ClickAsync();
        await page.Until(async () => await Reach(page, "every").GetAttributeAsync("aria-pressed") == "true", "the 2nd chorus's block at Every");

        // along the lane, each appearance's head at This
        await Segment(page, Turnaround, 1).FocusAsync();
        foreach (var column in new[] { 2, 3 })
        {
            await Segment(page, Turnaround, column - 1).PressAsync("ArrowRight");
            await Assert.That(await IsFocused(Segment(page, Turnaround, column))).IsTrue();
            await Assert.That(await page.Page.Locator(".map-head").Nth(column).GetAttributeAsync("aria-selected")).IsEqualTo("true");
            await Assert.That(await Reach(page, "this").GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        }

        // the segment's own switch set at Every, kept as it is focused again
        await Reach(page, "every").ClickAsync();
        await Assert.That(await Reach(page, "every").GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        await Segment(page, Turnaround, 3).FocusAsync();
        await Assert.That(await Reach(page, "every").GetAttributeAsync("aria-pressed")).IsEqualTo("true");

        // the lane's selection at This again; the block and the head at Every still, as the lane's switch was its own
        await Reach(page, "this").ClickAsync();
        await block.ClickAsync();
        await Assert.That(await Reach(page, "every").GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        await page.Page.Locator(".map-head").Nth(3).ClickAsync();
        await Assert.That(await Reach(page, "every").GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task Enter_OpensItsValues_GoToItsRowFocusesItsControl_TheWindowStill_AndEscapeReturnsToTheSegment()
    {
        await using var page = await OpenSong(site, Song, Shown(Instrument, Turnaround));
        await page.Until(() => Lane(page, Turnaround).IsVisibleAsync(), "the lanes chosen shown");
        foreach (var (key, column) in new[] { (Turnaround, 3), (Instrument, 3) })
        {
            var segment = Segment(page, key, column);
            await segment.FocusAsync();
            var scrolled = await WindowScrolled(page);
            await segment.PressAsync("Enter");
            await Values(page).GetByText("Go to its row").ClickAsync();
            var control = Row(page, key).Locator($"[data-focus-key='{key}']");
            await Assert.That(await IsFocused(control)).IsTrue().Because(key);
            await Assert.That(await IsInside(page, $".map-selected [data-focus-key='row:{key}']", ".map-inspector")).IsTrue();
            await Assert.That(await WindowScrolled(page)).IsEqualTo(scrolled);
            await control.PressAsync("Escape");
            await Assert.That(await IsFocused(segment)).IsTrue().Because(key);
            await Assert.That(await Highlighted(page).GetAttributeAsync("data-focus-key")).IsEqualTo($"row:{key}");
        }

        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task BelowTheDockedWidth_SelectingScrollsNothing_EnterScrollsTheWindowToTheRow_AndEscapeBringsTheSegmentBack()
    {
        await using var page = await OpenSong(site, Song, Shown(Instrument, Turnaround), width: 1100);
        await page.Until(() => Lane(page, Turnaround).IsVisibleAsync(), "the lanes chosen shown");
        var segment = Segment(page, Turnaround, 2);
        await segment.ScrollIntoViewIfNeededAsync();
        var scrolled = await WindowScrolled(page);

        // a click and an arrow select, the row highlighted, the window where it was, the values the click opened closed as focus leaves them
        await segment.ClickAsync();
        await page.Until(() => Row(page, Turnaround).IsVisibleAsync(), "the turnaround's row shown");
        await Assert.That(await WindowScrolled(page)).IsEqualTo(scrolled);
        await segment.PressAsync("ArrowRight");
        segment = Segment(page, Turnaround, 3);
        await Assert.That(await IsFocused(segment)).IsTrue();
        await Assert.That(await Values(page).CountAsync()).IsEqualTo(0);
        await Assert.That(await Highlighted(page).GetAttributeAsync("data-focus-key")).IsEqualTo($"row:{Turnaround}");
        await Assert.That(await WindowScrolled(page)).IsEqualTo(scrolled);
        await Assert.That(await IsInside(page, $".map-selected [data-focus-key='row:{Turnaround}']", "window")).IsFalse().Because("the row below the window");

        // Go to its row scrolls the window to the row, its control focused
        await segment.PressAsync("Enter");
        await Values(page).GetByText("Go to its row").ClickAsync();
        var control = Row(page, Turnaround).Locator($"[data-focus-key='{Turnaround}']");
        await Assert.That(await IsFocused(control)).IsTrue();
        await Assert.That(await IsInside(page, $".map-selected [data-focus-key='row:{Turnaround}']", "window")).IsTrue();
        await Assert.That(await WindowScrolled(page)).IsGreaterThan(scrolled);

        // Escape back to the segment, in view again
        await control.PressAsync("Escape");
        await Assert.That(await IsFocused(segment)).IsTrue();
        await Assert.That(await IsInside(page, $".map-value-lane[data-key='{Turnaround}'] [role=gridcell][data-column='3']", "window")).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task Enter_WhereTheRowIsNotShown_SaysSo()
    {
        // the genre choices not fetched, How it plays shows no feel's row, though the feel has its lane
        await using var page = await OpenSong(site, Song, Shown("feel.melody"),
            prepare: context => context.RouteAsync("**/api/genres/choices", route => route.FulfillAsync(new RouteFulfillOptions { Status = 500, Body = "" })));
        await page.Until(() => Lane(page, "feel.melody").IsVisibleAsync(), "the melody's feel's lane shown");
        var segment = Segment(page, "feel.melody", 1);
        await segment.FocusAsync();
        await Assert.That(await Row(page, "feel.melody").CountAsync()).IsEqualTo(0);
        await segment.PressAsync("Enter");
        await Assert.That(await page.Status()).IsEqualTo("Its row is not shown here");
        await Assert.That(await IsFocused(segment)).IsTrue();
        await Assert.That(page.Errors.Where(x => !x.Contains("api/genres/choices"))).IsEmpty();
    }

    [Test]
    public async Task Delete_RemovesTheOverrideAtItsReach_SayingWhere_AtThisAndAtEvery()
    {
        var view = await View(site);
        var edits = Edits(SetAt(view, 1, Instrument, "electricPiano1"), SetAt(view, 3, Instrument, "electricPiano2", own: true));
        await using var page = await OpenSong(site, $"{Song}#edits={edits}", Shown(Instrument));
        await page.Until(() => Lane(page, Instrument).IsVisibleAsync(), "the instrument's lane shown");

        // the 2nd chorus's own, at This
        var request = await Remade(page, () => Segment(page, Instrument, 3).PressAsync("Delete"));
        await Assert.That(await page.Status()).IsEqualTo("Chords' instrument in the 2nd chorus: override removed.");
        await Assert.That(Sets(request)).IsEquivalentTo([$"{Section(view, 1)} {Instrument} electricPiano1 - -"]);
        // focus where it was, on the same lane and appearance, selected, its row highlighted still
        await page.Until(() => IsFocused(Segment(page, Instrument, 3)), "focus back on the segment");
        await Assert.That(await Segment(page, Instrument, 3).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(await Highlighted(page).GetAttributeAsync("data-focus-key")).IsEqualTo($"row:{Instrument}");

        // every chorus's, from any of them
        request = await Remade(page, () => Segment(page, Instrument, 3).PressAsync("Backspace"));
        await Assert.That(await page.Status()).IsEqualTo("Chords' instrument in every chorus: override removed.");
        await Assert.That(Sets(request)).IsEmpty();

        // none left: said so, nothing asked for
        var before = page.Requests.Count;
        await Segment(page, Instrument, 3).PressAsync("Delete");
        await Assert.That(await page.Status()).IsEqualTo("Not overridden; Shift+Delete makes it the same as before");
        // an empty segment, where the chords rest, offers nothing: Delete and Enter alike
        await Segment(page, Instrument, 0).PressAsync("Delete");
        await Assert.That(await page.Status()).IsEqualTo("No value here");
        await page.Page.EvaluateAsync("() => document.querySelector('#status').textContent = ''");
        await Segment(page, Instrument, 0).PressAsync("Enter");
        await Assert.That(await page.Status()).IsEqualTo("No value here");
        await Assert.That(await IsFocused(Segment(page, Instrument, 0))).IsTrue();
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Requests.Count).IsEqualTo(before);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task SameAsBefore_OverridesToTheEarlierValue_ByItsKeyAndItsRowsButton()
    {
        var view = await View(site);
        await using var page = await OpenSong(site, Song, Shown(Instrument, Turnaround));
        await page.Until(() => Lane(page, Instrument).IsVisibleAsync(), "the instrument's lane shown");

        // the 2nd chorus's tremolo strings, after the 2nd verse's strings: its row's button names the verse's
        var verse = await ValueOf(Segment(page, Instrument, 2));
        await Assert.That(await ValueOf(Segment(page, Instrument, 3))).IsNotEqualTo(verse);
        await Segment(page, Instrument, 3).FocusAsync();
        var button = Row(page, Instrument).Locator(".map-same-before");
        await Assert.That(await button.TextContentAsync()).IsEqualTo($"Same as before ({verse})");
        await Assert.That(await button.GetAttributeAsync("title")).StartsWith($"Make it the same as in the 2nd verse: {verse}");
        await Assert.That(await button.GetAttributeAsync("aria-keyshortcuts")).IsNull();

        // Shift+Delete overrides the 2nd chorus alone to it, as a set of its own
        var request = await Remade(page, () => Segment(page, Instrument, 3).PressAsync("Shift+Delete"));
        var option = Sets(request).Single().Split(' ')[2];
        await Assert.That(Sets(request)).IsEquivalentTo([$"{Section(view, 3)} {Instrument} {option} - {AtOf(view, 3)}"]);
        // which a rule of the song plays otherwise there: its own as before, the button gone, Shift+Delete saying so
        var tremolo = await ValueOf(Segment(page, Instrument, 3));
        await Assert.That(await Segment(page, Instrument, 3).GetAttributeAsync("aria-label")).EndsWith(", overridden, played otherwise");
        await Assert.That(await Row(page, Instrument).Locator(".map-same-before").CountAsync()).IsEqualTo(0);
        var before = page.Requests.Count;
        await Segment(page, Instrument, 3).PressAsync("Shift+Delete");
        await Assert.That(await page.Status()).IsEqualTo("Chords' instrument in the 2nd chorus: already as before; a rule plays it otherwise here.");
        // and the bridge's strings, after the 2nd chorus played otherwise than its own: no button, Shift+Delete saying why
        await Segment(page, Instrument, 4).FocusAsync();
        await Assert.That(await Highlighted(page).GetAttributeAsync("data-focus-key")).IsEqualTo($"row:{Instrument}");
        await Assert.That(await Row(page, Instrument).Locator(".map-same-before").CountAsync()).IsEqualTo(0);
        await Segment(page, Instrument, 4).PressAsync("Shift+Delete");
        await Assert.That(await page.Status()).IsEqualTo($"Chords' instrument in the bridge: the 2nd chorus plays {tremolo} by a rule, though {verse} was chosen for it.");
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Requests.Count).IsEqualTo(before);

        // the bridge's turnaround, off after the 2nd chorus's, by the row's button, the bridge's own
        await Segment(page, Turnaround, 4).ClickAsync();
        request = await Remade(page, () => Row(page, Turnaround).Locator(".map-same-before").ClickAsync());
        await Assert.That(Sets(request)).Contains($"{Section(view, 4)} turnaround turnaround 1 -");
        await Assert.That(await ValueOf(Segment(page, Turnaround, 4))).IsEqualTo(await ValueOf(Segment(page, Turnaround, 3)));
        await Assert.That(await Segment(page, Turnaround, 4).GetAttributeAsync("aria-label")).EndsWith(", overridden");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task SameAsBefore_RemovesTheSegmentsOwnOverride_WhereItIsTheChange()
    {
        // the song's time feel one value throughout (Song), so that the 2nd chorus's own double is the change from the 2nd
        // verse; another seed's feel moving there would make Same as before write the verse's instead

        var view = await View(site);
        var edits = Edits(SetAt(view, 3, Feel, "double", own: true));
        await using var page = await OpenSong(site, $"{Song}#edits={edits}");
        await page.Until(() => Lane(page, Feel).IsVisibleAsync(), "the overridden key's lane shown");
        await Segment(page, Feel, 3).ClickAsync();
        var button = Row(page, Feel).Locator(".map-same-before");
        await page.Until(() => button.IsVisibleAsync(), "Same as before offered");
        var request = await Remade(page, () => button.ClickAsync());
        await Assert.That(Sets(request)).IsEmpty();
        await Assert.That(await page.Status()).EndsWith("in the 2nd chorus: override removed.");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task SameAsBefore_OfTheMeter_IsSetAtEvery_SayingSo()
    {
        var view = await View(site);
        // the bridge in 3/4, the chorus after it in the song's 6/8
        var edits = Edits(SetAt(view, 4, Meter, "3/4"));
        await using var page = await OpenSong(site, $"{Song}#edits={edits}", Shown(Meter));
        await page.Until(() => Lane(page, Meter).IsVisibleAsync(), "the meter's lane shown");
        var request = await Remade(page, () => Segment(page, Meter, 5).PressAsync("Shift+Delete"));
        await Assert.That(Sets(request)).IsEquivalentTo([$"{Section(view, 4)} {Meter} 3/4 - -", $"{Section(view, 5)} {Meter} 3/4 - -"]);
        await Assert.That(await page.Status()).StartsWith("Meter in every chorus: 3/4, overridden (it cannot differ between choruses).");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task SameAsBefore_NotWrittenWhereItsRowWouldNotOfferIt_SayingWhy_AndNoChangeHere()
    {
        var view = await View(site);
        // the choruses in 3/4, the verse after the 1st in the song's 6/8, as the first section plays the song's meter
        var edits = Edits(SetAt(view, 1, Meter, "3/4"));
        await using var page = await OpenSong(site, $"{Song}#edits={edits}", Shown(Meter, Turnaround, Instrument, Mode));
        await page.Until(() => Lane(page, Meter).IsVisibleAsync(), "the meter's lane shown");
        var before = page.Requests.Count;

        // the song's own meter in the verse, its row off there
        await Segment(page, Meter, 2).PressAsync("Shift+Delete");
        await Assert.That(await page.Status()).StartsWith("Meter in the 2nd verse: 3/4 is not set, as it plays in the song's meter");
        // a turnaround, which does not fit a verse
        await Segment(page, Turnaround, 2).PressAsync("Shift+Backspace");
        await Assert.That(await page.Status()).StartsWith("Turnaround in the 2nd verse: ");
        await Assert.That(await page.Status()).Contains(" is not set, as it cannot play here: ");
        // the chords' 1st chorus, with no value before it, where the chords rest in the 1st verse; and the mode, the same throughout
        await Segment(page, Instrument, 1).PressAsync("Shift+Delete");
        await Assert.That(await page.Status()).IsEqualTo("No change here");
        await Segment(page, Mode, 3).PressAsync("Shift+Delete");
        await Assert.That(await page.Status()).IsEqualTo("No change here");
        // nothing asked for
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Requests.Count).IsEqualTo(before);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheTakeKeys_OnASegment_SayTakesAreOnTheGrid()
    {
        await using var page = await OpenSong(site, Song, Shown(Instrument));
        await page.Until(() => Lane(page, Instrument).IsVisibleAsync(), "the instrument's lane shown");
        var segment = Segment(page, Instrument, 3);
        await segment.FocusAsync();
        var before = page.Requests.Count;
        foreach (var key in new[] { "r", "k", "Shift+K", "[", "]", "a" })
        {
            await page.Page.EvaluateAsync("() => document.querySelector('#status').textContent = ''");
            await segment.PressAsync(key);
            await Assert.That(await page.Status()).IsEqualTo("Takes are on the grid: press ↑").Because(key);
            await Assert.That(await IsFocused(segment)).IsTrue();
        }

        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Requests.Count).IsEqualTo(before);
        await Assert.That(await Reach(page, "this").GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheEndingsCellSelected_StaysTheEndingsAfterARemake_ThatMovesIt_AndOffersNoSameAsBefore()
    {
        await using var page = await OpenSong(site, Song, Shown(Instrument));
        await page.Until(() => Lane(page, Instrument).IsVisibleAsync(), "the instrument's lane shown");
        var blocks = page.Page.Locator(".map-blocks .map-block");

        // the last chorus's own row offers Same as before, its strings after the bridge's; the ending's cell, beside it, nothing
        await Segment(page, Instrument, 5).FocusAsync();
        await page.Until(() => Row(page, Instrument).Locator(".map-same-before").IsVisibleAsync(), "Same as before offered in the last chorus");
        await Segment(page, Instrument, 5).PressAsync("End");
        await Assert.That(await IsFocused(Segment(page, Instrument, 6))).IsTrue();
        await Assert.That(await Segment(page, Instrument, 6).GetAttributeAsync("data-place")).IsEqualTo("ending");
        await Assert.That(await Row(page, Instrument).Locator(".map-same-before").CountAsync()).IsEqualTo(0);
        await Segment(page, Instrument, 6).PressAsync("Shift+Delete");
        await Assert.That(await page.Status()).IsEqualTo("No change here");

        // another chorus after the 1st, then the ending's cell selected, and Undo from the header, focus outside the lanes
        // grid: the order a section shorter, the mark on the ending's cell, a column earlier now
        await blocks.Nth(1).ClickAsync();
        await Remade(page, () => blocks.Nth(1).PressAsync("n"));
        await Segment(page, Instrument, 7).FocusAsync();
        await Assert.That(await Segment(page, Instrument, 7).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Remade(page, () => page.Page.Locator(".map-undo").ClickAsync());
        await page.Until(async () => await Segment(page, Instrument, 7).CountAsync() == 0, "the order a section shorter");
        await Assert.That(await Segment(page, Instrument, 6).GetAttributeAsync("data-place")).IsEqualTo("ending");
        await Assert.That(await Segment(page, Instrument, 6).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That((await Segment(page, Instrument, 6).GetAttributeAsync("class"))!.Split(' ')).Contains("is-selected");
        await Assert.That(await Lane(page, Instrument).Locator("[aria-selected=true]").CountAsync()).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task FocusAfterARemake_TheSameLaneAndAppearanceByItsIdentity_ItsLanesFirstWhereItIsGone_TheFirstLaneWhereTheLaneIs()
    {
        var view = await View(site);
        var edits = Edits(SetAt(view, 4, Feel, "double"));
        await using var page = await OpenSong(site, $"{Song}#edits={edits}", Shown(Instrument));
        await page.Until(() => Lane(page, Feel).IsVisibleAsync(), "the overridden key's lane shown");
        var blocks = page.Page.Locator(".map-blocks .map-block");

        // the 1st verse dropped, the 2nd chorus at the third column; focus on it, and Undo puts it back at the fourth
        await blocks.Nth(0).ClickAsync();
        await Remade(page, () => blocks.Nth(0).PressAsync("Delete"));
        await Segment(page, Instrument, 2).FocusAsync();
        await Remade(page, () => Segment(page, Instrument, 2).PressAsync("Control+z"));
        await page.Until(() => IsFocused(Segment(page, Instrument, 3)), "focus on the 2nd chorus again, at its column now");
        await Assert.That(await Segment(page, Instrument, 3).GetAttributeAsync("aria-selected")).IsEqualTo("true");

        // another chorus after the 1st; focus on it, and Undo takes it out: focus on the lane's first segment
        await blocks.Nth(1).ClickAsync();
        await Remade(page, () => blocks.Nth(1).PressAsync("n"));
        await Segment(page, Instrument, 2).FocusAsync();
        await Remade(page, () => Segment(page, Instrument, 2).PressAsync("Control+z"));
        await page.Until(() => IsFocused(Segment(page, Instrument, 0)), "focus on the lane's first segment");

        // the bridge's feel, shown as it is overridden, its override removed: its lane gone, focus on the sections' first lane
        await Remade(page, () => Segment(page, Feel, 4).PressAsync("Delete"));
        await page.Until(async () => await Lane(page, Feel).CountAsync() == 0, "the feel's lane gone");
        var first = page.Page.Locator(".map-value-lanes [role=row]").First.Locator("[role=gridcell][data-column='4']");
        await page.Until(() => IsFocused(first), "focus on the first lane");
        await Assert.That(await first.GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A place on an element, dragged up by some pixels with the mouse; let go of where <paramref name="isReleased" />.</summary>
    private static async Task DragUp(SongPage page, ILocator element, float by, bool isReleased = true)
    {
        await element.ScrollIntoViewIfNeededAsync();
        var box = (await element.BoundingBoxAsync())!;
        await page.Page.Mouse.MoveAsync(box.X + 20, box.Y + box.Height / 2);
        await page.Page.Mouse.DownAsync();
        await page.Page.Mouse.MoveAsync(box.X + 20, box.Y + box.Height / 2 - by, new() { Steps = 4 });
        if (isReleased) await page.Page.Mouse.UpAsync();
    }

    [Test]
    public async Task AnEnergyDragged_OnItsLaneAndOnItsValueLane_IsSetThereAtThis_AndEscapeSetsNothing()
    {
        const string energy = "section.energy";
        var view = await View(site);
        await using var page = await OpenSong(site, Song, Shown(energy));
        await page.Until(() => Lane(page, energy).IsVisibleAsync(), "the energy's value lane shown");
        var drawn = view.GetProperty("appearances")[3].GetProperty("values").GetProperty(energy).GetProperty("drawn").GetProperty("value").GetDouble();

        // the 2nd chorus's on the Energy lane, up a quarter of its range, −2 to 2: a level and its value shown as it goes
        var cell = page.Page.Locator(".map-energy-cell").Nth(3);
        await DragUp(page, cell, 30, isReleased: false);
        await Assert.That(await cell.Locator(".map-amount-value").TextContentAsync()).Matches(@"^[+−]\d");
        // Escape sets nothing
        var asked = page.Requests.Count;
        await page.Page.Keyboard.PressAsync("Escape");
        await page.Page.Mouse.UpAsync();
        await Assert.That(await cell.Locator(".map-amount-value").CountAsync()).IsEqualTo(0);
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Requests.Count).IsEqualTo(asked);

        var request = await Remade(page, () => DragUp(page, cell, 30));
        var set = Sets(request).Single().Split(' ');
        await Assert.That(set[..3]).IsEquivalentTo([$"{Section(view, 3)}", energy, "-"]);
        await Assert.That(double.Parse(set[3], CultureInfo.InvariantCulture)).IsEqualTo(Math.Min(drawn + 1, 2)).Within(0.13);
        await Assert.That(set[4]).IsEqualTo(AtOf(view, 3));
        await Assert.That(await Highlighted(page).GetAttributeAsync("data-focus-key")).IsEqualTo($"row:{energy}");

        // said as it is dragged with what it plays at, which the lane then writes
        await DragUp(page, cell, 20, isReleased: false);
        var said = (await cell.Locator(".map-amount-value").TextContentAsync())!;
        await Remade(page, () => page.Page.Mouse.UpAsync());
        var plays = System.Text.RegularExpressions.Regex.Match(said, @"plays at (\S+), here only$").Groups[1].Value;
        await Assert.That(plays).IsNotEqualTo("").Because(said);
        await Assert.That(await cell.Locator(".map-value-text").TextContentAsync()).IsEqualTo(plays);
        await Remade(page, () => page.Page.Keyboard.PressAsync("Control+z"));

        // and back down on its value lane's segment, the same amount a pixel
        request = await Remade(page, () => DragUp(page, Segment(page, energy, 3), -30));
        await Assert.That(double.Parse(Sets(request).Single().Split(' ')[3], CultureInfo.InvariantCulture)).IsEqualTo(Math.Min(drawn + 1, 2) - 1).Within(0.13);

        // a click selects its row, setting nothing
        asked = page.Requests.Count;
        await page.Page.Locator(".map-energy-cell").Nth(1).ClickAsync();
        await Assert.That(await page.Page.Locator(".map-head").Nth(1).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(await Highlighted(page).GetAttributeAsync("data-focus-key")).IsEqualTo($"row:{energy}");
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Requests.Count).IsEqualTo(asked);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AChordClicked_ShowsItsSectionsChords_AtThis_TheirRowHighlighted_ItsBoxOffTheTintsEdge()
    {
        await using var page = await OpenSong(site, Song, Shown(Turnaround));
        var view = await View(site);
        var start = view.GetProperty("appearances")[1].GetProperty("start").GetDouble();
        var chords = page.Page.Locator(".map-chords .map-track .map-chord");
        var lefts = await chords.EvaluateAllAsync<double[]>("xs => xs.map(x => parseFloat(x.style.left))");
        var chord = Array.FindIndex(lefts, x => x / 100 * view.GetProperty("seconds").GetDouble() >= start - 0.01);
        await chords.Nth(chord).ClickAsync();
        await Assert.That(await page.Page.Locator(".map-head").Nth(1).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(await Reach(page, "this").GetAttributeAsync("aria-pressed")).IsEqualTo("true");
        await Assert.That(await Highlighted(page).GetAttributeAsync("data-focus-key")).IsEqualTo("row:progression");
        await Assert.That(await IsInside(page, ".map-selected [data-focus-key='row:progression']", ".map-inspector")).IsTrue();
        // no line on its edge, the tint carried past the row
        await Assert.That(await Highlighted(page).EvaluateAsync<string>("x => getComputedStyle(x).boxShadow")).DoesNotContain("inset");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task APartsAmountDragged_IsSetToItsValue_AndUndone()
    {
        const string dynamics = "dynamics.bass";
        var view = await View(site);
        var column = view.GetProperty("appearances").EnumerateArray().ToList().FindIndex(x => x.GetProperty("plays").EnumerateArray().Any(y => y.GetString() == "bass"));
        await using var page = await OpenSong(site, Song, Shown(dynamics));
        await page.Until(() => Lane(page, dynamics).IsVisibleAsync(), "the bass's dynamics shown");
        var request = await Remade(page, () => DragUp(page, Segment(page, dynamics, column), 30));
        var set = Sets(request).Single().Split(' ');
        await Assert.That(set[1]).IsEqualTo(dynamics);
        await Assert.That(double.Parse(set[3], CultureInfo.InvariantCulture)).IsGreaterThan(1);
        await Assert.That(await page.Status()).Contains("overridden");
        request = await Remade(page, () => page.Page.Keyboard.PressAsync("Control+z"));
        await Assert.That(Sets(request)).IsEmpty();
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A song made again while an amount is dragged draws its lane again under it: the drag goes on, set where it is let go of, and leaves Escape alone after.</summary>
    [Test]
    public async Task ADragUnderWay_AsTheSongIsMadeAgain_GoesOn()
    {
        await using var page = await OpenSong(site, Song, Shown("section.energy"));
        var cells = page.Page.Locator(".map-energy-cell");
        await page.Until(async () => await cells.CountAsync() > 2, "the energies shown");
        var before = await page.Page.Locator(".map").GetAttributeAsync("data-shown");
        await DragUp(page, cells.Nth(0), 30);
        await DragUp(page, cells.Nth(1), 30, isReleased: false);
        await page.Until(async () => await page.Page.Locator("[data-shown]").First.GetAttributeAsync("data-shown") != before, "the first drag's song shown");
        await Assert.That(await cells.Nth(1).Locator(".map-amount-value").CountAsync()).IsEqualTo(1);
        var request = await Remade(page, () => page.Page.Mouse.UpAsync());
        await Assert.That(Sets(request).Length).IsEqualTo(2);
        await page.Page.Locator(".map-lanes-button").ClickAsync();
        await page.Page.Keyboard.PressAsync("Escape");
        await Assert.That(await page.Page.Locator(".map-lanes-menu").CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The Energy lane, its row and its title in one number, the section's; an edit takes no lane away and moves no row but by one it adds.</summary>
    [Test]
    public async Task AnEnergyDragged_ReadsAlikeOnItsLaneAndRow_AndLeavesTheOtherLanes()
    {
        await using var page = await OpenSong(site, Song);
        var cell = page.Page.Locator(".map-energy-cell").Nth(1);
        await page.Until(() => cell.IsVisibleAsync(), "the energies shown");
        const string shown = "() => [...document.querySelectorAll('.map-grid .map-value-lanes [role=row]')].map(x => x.dataset.key)";
        var before = await page.Page.EvaluateAsync<string[]>(shown);
        await Assert.That(before).Contains("section.key").And.Contains("section.mode");
        await DragUp(page, cell, 30, isReleased: false);
        var said = (await cell.Locator(".map-amount-value").TextContentAsync())!.Split(',')[0];
        await Remade(page, () => page.Page.Mouse.UpAsync());
        await Assert.That(await page.Page.Locator(".map-energy-cell").Nth(1).GetAttributeAsync("title")).Contains($"energy {said}");
        await Assert.That(await page.Status()).Contains(said);
        await Assert.That(await page.Page.EvaluateAsync<string[]>(shown)).IsEquivalentTo(before);
        // the keys go on from the section dragged in
        await Assert.That(await page.Page.EvaluateAsync<bool>("() => document.activeElement === document.querySelectorAll('.map-head')[1]")).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A chord held from one section into the next, one cell on the lane: pressed past the join, the next section's chords; and in a hook intro, the chorus's it quotes.</summary>
    [Test]
    [Arguments("span33")]
    [Arguments("lanes5")]
    public async Task AChordPressed_OpensTheSectionThatPlaysThere(string song)
    {
        await using var page = await OpenSong(site, $"?song={song}");
        await page.Until(async () => await page.Page.Locator(".map-chord").CountAsync() > 0, "the chords shown");
        // a chord's cell over a join, and a place in it just past the join; the intro's second chord else
        var at = await page.Page.EvaluateAsync<double[]?>("""
            () => {
                const heads = [...document.querySelectorAll(".map-head")].map(x => x.getBoundingClientRect().left);
                const chords = [...document.querySelectorAll(".map-chord")].map(x => x.getBoundingClientRect());
                for (const [i, chord] of chords.entries()) for (const [c, x] of heads.entries())
                    if (c > 0 && chord.left < x - 4 && chord.right > x + 8) return [i, x + 5 - chord.left, c];
                const chorus = [...document.querySelectorAll(".map-head")].findIndex(x => x.dataset.label.toLowerCase().includes("chorus"));
                return chords[1].left < heads[0] - 4 ? [1, 3, chorus] : null;
            }
            """);
        await Assert.That(at).IsNotNull();
        await page.Page.Locator(".map-chord").Nth((int)at![0]).ClickAsync(new() { Position = new() { X = (float)at[1], Y = 8 } });
        await Assert.That(await page.Page.Locator(".map-head").Nth((int)at[2]).GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(await Highlighted(page).GetAttributeAsync("data-focus-key")).IsEqualTo("row:progression");
        await page.Page.Keyboard.PressAsync("Escape");
        await Assert.That(await IsFocused(page.Page.Locator(".map-head").Nth((int)at[2]))).IsTrue();
        // the cursor where the chord starts, or where the section pressed in does inside it
        var places = await page.Page.EvaluateAsync<double[]>("([i, x, c]) => [x === 3 ? parseFloat(document.querySelectorAll('.map-chord')[i].style.left) : parseFloat(document.querySelectorAll('.map-head')[c].style.left), 100 * Number(document.querySelector('.map-ruler-content').style.getPropertyValue('--cursor'))]", at);
        await Assert.That(places[1]).IsEqualTo(places[0]).Within(0.2);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>Where the inspector is under the lanes, a press on any lane scrolls nothing and says where its row is.</summary>
    [Test]
    public async Task BelowTheInspectorsWidth_ALanePressed_ScrollsNothing_AndSaysWhereItsRowIs()
    {
        await using var page = await OpenSong(site, Song, width: 1100);
        foreach (var (pressed, name) in new[]
                 {
                     (page.Page.Locator(".map-energy-cell").Nth(1), null), (page.Page.Locator(".map-chord").Nth(3), "Chord"), (Segment(page, Mode, 1), "Mode in the ")
                 })
        {
            await page.Until(() => pressed.IsVisibleAsync(), "the lane shown");
            var before = await WindowScrolled(page);
            var top = (await pressed.BoundingBoxAsync())!.Y;
            await pressed.ClickAsync(new() { Position = new() { X = 6, Y = 8 } });
            await Assert.That(await WindowScrolled(page)).IsEqualTo(before).Because(name ?? "the energy");
            // an amount has no list, and says where its row is; another's list has the way to its row
            if (name is null) await Assert.That(await page.Status()).StartsWith("Energy in the ").And.EndsWith("its row is highlighted below the lanes.");
            else
            {
                await Assert.That(await Values(page).GetAttributeAsync("aria-label")).StartsWith(name);
                await page.Page.Keyboard.PressAsync("Escape");
            }

            // nor moves the lanes under the pointer, which a double click presses twice
            await Assert.That((await pressed.BoundingBoxAsync())!.Y).IsEqualTo(top).Within(0.5f).Because(name ?? "the energy");
        }

        // ↓ through the lanes and the parts' rows keeps what is focused in the window
        await page.Page.Locator(".map-head").Nth(1).ClickAsync();
        for (var i = 0; i < 12; i++)
        {
            await page.Page.Keyboard.PressAsync("ArrowDown");
            await Assert.That(await page.Page.EvaluateAsync<bool>("() => { const box = document.activeElement.getBoundingClientRect(); return box.top >= 0 && box.bottom <= window.innerHeight; }")).IsTrue().Because($"after {i + 1} presses");
        }

        // and Go to it goes to the row told of, whatever the arrows select since
        await page.Page.EvaluateAsync("() => window.scrollTo(0, 0)");
        await page.Page.Locator(".map-energy-cell").Nth(1).ClickAsync(new() { Position = new() { X = 6, Y = 8 } });
        await page.Page.Keyboard.PressAsync("ArrowDown");
        var goTo = page.Page.Locator(".map-message-action", new() { HasText = "Go to it" });
        await goTo.ClickAsync();
        await Assert.That(await Highlighted(page).GetAttributeAsync("data-value")).IsEqualTo("section.energy");
        await Assert.That(await Highlighted(page).EvaluateAsync<bool>("x => x.contains(document.activeElement) && x.getBoundingClientRect().bottom <= window.innerHeight")).IsTrue();

        // in the first section, whose row is off, to its way to the song's
        await page.Page.EvaluateAsync("() => window.scrollTo(0, 0)");
        await Segment(page, Mode, 0).ClickAsync(new() { Position = new() { X = 6, Y = 8 } });
        await goTo.ClickAsync();
        await Assert.That(await page.Page.EvaluateAsync<string>("() => document.activeElement.textContent")).IsEqualTo("set it at the song");

        // and to a row whose tab is not the one open
        await page.Page.EvaluateAsync("() => window.scrollTo(0, 0)");
        await page.Page.Locator(".map-energy-cell").Nth(1).ClickAsync(new() { Position = new() { X = 6, Y = 8 } });
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await goTo.ClickAsync();
        await Assert.That(await Highlighted(page).EvaluateAsync<bool>("x => x.contains(document.activeElement)")).IsTrue();

        // and no longer said once the map is closed
        await page.CloseMap();
        await Assert.That(await page.Status()).IsEqualTo("");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A drag under way as the map is closed ends with it, its release setting nothing.</summary>
    [Test]
    public async Task ADragUnderWay_AsTheMapIsClosed_SetsNothing()
    {
        await using var page = await OpenSong(site, Song);
        var cell = page.Page.Locator(".map-energy-cell").Nth(1);
        await page.Until(() => cell.IsVisibleAsync(), "the energies shown");
        await DragUp(page, cell, 30, isReleased: false);
        var asked = page.Requests.Count;
        await page.Page.EvaluateAsync("() => document.querySelector('.map-header button').click()");
        await page.Until(async () => !await page.Page.Locator(".map").IsVisibleAsync(), "the map closed");
        await page.Page.Mouse.UpAsync();
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Requests.Count).IsEqualTo(asked);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The first section's key and mode are the song's: their segments say so, and the key's is not dragged.</summary>
    [Test]
    public async Task TheFirstSectionsKeyAndMode_OfferNoEdit()
    {
        await using var page = await OpenSong(site, Song);
        await page.Until(() => Lane(page, Mode).IsVisibleAsync(), "the mode shown");
        await Assert.That(await Segment(page, Mode, 0).GetAttributeAsync("title")).Contains("It plays in the song's mode").And.DoesNotContain("to change it");
        await Assert.That(await Segment(page, "section.key", 0).GetAttributeAsync("title")).Contains("It plays in the song's key").And.DoesNotContain("to change it");
        await DragUp(page, Segment(page, "section.key", 0), 40, isReleased: false);
        await Assert.That(await page.Page.Locator(".map-amount-level").CountAsync()).IsEqualTo(0);
        await page.Page.Mouse.UpAsync();
        await Assert.That(await Segment(page, "section.key", 1).GetAttributeAsync("title")).Contains("Drag up or down to change it");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The melody's double stops overridden: marked where their row is, at the section's head, not at the melody's cell.</summary>
    [Test]
    public async Task ASectionsEffectOfAPart_IsMarkedAtItsHeadAlone()
    {
        const string stops = "lineChords.melody";
        await using var page = await OpenSong(site, Song, Shown(stops));
        await page.Until(() => Lane(page, stops).IsVisibleAsync(), "the melody's double stops shown");
        await Segment(page, stops, 1).ClickAsync();
        await Remade(page, () => Highlighted(page).Locator(".map-set-box").ClickAsync());
        await Assert.That(await page.Page.Locator(".map-head").Nth(1).Locator(".map-set-badge").CountAsync()).IsEqualTo(1);
        await Assert.That(await page.Page.Locator(".map-cell .map-set-badge").CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>In a section scrolled past its start, an amount's words and the value it is dragged to stay in sight, right of the lanes' heads.</summary>
    [Test]
    public async Task ASectionScrolledPastItsStart_KeepsItsWordsAndTheDraggedValueInSight()
    {
        await using var page = await OpenSong(site, Song, "localStorage.setItem('rmg.map.scale', '64')", 1300);
        var cell = page.Page.Locator(".map-energy-cell").Nth(1);
        await page.Until(() => cell.IsVisibleAsync(), "the energies shown");
        await page.Page.EvaluateAsync("() => { const cell = document.querySelectorAll('.map-energy-cell')[1]; document.querySelector('.map-scroller').scrollLeft = cell.offsetLeft + cell.offsetWidth * 0.5; }");
        var energies = (await page.Page.Locator(".map-energy").BoundingBoxAsync())!;
        var middle = (float) (energies.Y + energies.Height / 2);
        var heads = (await page.Page.Locator(".map-row-head").First.BoundingBoxAsync())!;
        var edge = (float) (heads.X + heads.Width);
        await page.Page.Mouse.MoveAsync(edge + 60, middle);
        await page.Page.Mouse.DownAsync();
        await page.Page.Mouse.MoveAsync(edge + 60, middle - 30, new() { Steps = 4 });
        // beside the pointer
        await Assert.That((await page.Page.Locator(".map-amount-value").BoundingBoxAsync())!.X).IsBetween(edge + 60, edge + 80);
        await page.Page.Keyboard.PressAsync("Escape");
        await page.Page.Mouse.UpAsync();
        // the playhead, left behind at the song's start, not between the heads
        await Assert.That(await page.Page.Locator(".map-lanes > .map-playhead").IsVisibleAsync()).IsFalse();
        // the mode's words, written where the song starts and holding since
        var word = (await Lane(page, Mode).Locator(".map-value-text").First.BoundingBoxAsync())!;
        await Assert.That(word.X).IsBetween(edge - 1, edge + 20);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A press on an energy that slips a few pixels is a click: nothing set, its row highlighted; and each energy says what it plays at.</summary>
    [Test]
    public async Task APressThatSlips_IsAClick()
    {
        await using var page = await OpenSong(site, Song);
        var cell = page.Page.Locator(".map-energy-cell").Nth(1);
        await page.Until(() => cell.IsVisibleAsync(), "the energies shown");
        await Assert.That(await cell.Locator(".map-value-text").TextContentAsync()).Matches(@"^[+\-\u2212]?\d");
        foreach (var by in new[] { 5, -5 })
        {
            var asked = page.Requests.Count;
            await DragUp(page, cell, by);
            await page.Page.WaitForTimeoutAsync(500);
            await Assert.That(page.Requests.Count).IsEqualTo(asked).Because($"{by} px");
            await Assert.That(await Highlighted(page).GetAttributeAsync("data-value")).IsEqualTo("section.energy");
            await Assert.That(await page.Page.Locator(".map-energy .map-amount-level, .map-energy-cell .map-amount-level").CountAsync()).IsEqualTo(0);
        }

        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The lanes a song opened with, kept over an edit and a reload, though the edited song's rarest changing are others.</summary>
    [Test]
    public async Task AReloadAfterAnEdit_ShowsTheLanesTheSongOpenedWith()
    {
        // an IDM song (the owner's of 23 December 2026) whose riff's feel gave way to its bass's instrument
        await using var page = await OpenSong(site, "?song=JxEaR9YaXqH&settings=BRObMULtOMKP0ZzzZzKzVzezfzVzMzgzRzzzzzzz000C01G001GG0J1A543G2GD0HA5C000lO0&genre=idm", null);
        var cell = page.Page.Locator(".map-energy-cell").Nth(1);
        await page.Until(() => cell.IsVisibleAsync(), "the energies shown");
        var lanes = page.Page.Locator(".map-value-lane");
        await page.Until(async () => await lanes.CountAsync() > 0, "the lanes shown");
        var opened = await lanes.EvaluateAllAsync<string[]>("xs => xs.map(x => x.dataset.key)");
        await Remade(page, () => DragUp(page, cell, 40));
        await page.Page.ReloadAsync();
        await page.Until(async () => await lanes.CountAsync() > 0, "the lanes shown again");
        await page.Settled();
        await Assert.That(await lanes.EvaluateAllAsync<string[]>("xs => xs.map(x => x.dataset.key)")).IsEquivalentTo(opened);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>Below 1280 px a lane that is only read, pressed, tells of no row below, as it has none, nor leaves one told of before.</summary>
    [Test]
    public async Task BelowTheInspectorsWidth_AReadOnlyLanePressed_TellsOfNoRow()
    {
        const string swing = "lane:swing";
        await using var page = await OpenSong(site, Song, Shown(swing), 1100);
        await page.Until(() => Lane(page, Mode).IsVisibleAsync(), "the lanes shown");
        await page.Page.Locator(".map-energy-cell").Nth(1).ClickAsync(new() { Position = new() { X = 6, Y = 8 } });
        await Assert.That(await page.Status()).EndsWith("its row is highlighted below the lanes.");
        var read = page.Page.Locator($".map-lane[data-key='{swing}'] .map-playing-cell[data-column='1']");
        await read.ClickAsync(new() { Position = new() { X = 6, Y = 8 } });
        await Assert.That(await Highlighted(page).CountAsync()).IsEqualTo(0);
        await Assert.That(await page.Status()).IsEqualTo("");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The last energy dragged, its value whole within the lanes; and no energy written in part where the song is zoomed out.</summary>
    [Test]
    public async Task EnergiesInNarrowSections_AreWhole_OrNotWritten()
    {
        await using var page = await OpenSong(site, Song, "localStorage.setItem('rmg.map.scale', '4')", 1300);
        var cells = page.Page.Locator(".map-energy-cell");
        await page.Until(() => cells.First.IsVisibleAsync(), "the energies shown");
        await Assert.That(await cells.EvaluateAllAsync<int>("xs => xs.map(x => x.querySelector('.map-value-text')).filter(x => getComputedStyle(x).visibility === 'visible' && x.scrollWidth > x.clientWidth).length")).IsEqualTo(0);
        await page.Page.EvaluateAsync("() => { const x = document.querySelector('.map-scroller'); x.scrollLeft = x.scrollWidth; }");
        await DragUp(page, cells.Last, 30, isReleased: false);
        await Assert.That(await page.Page.EvaluateAsync<bool>("() => document.querySelector('.map-amount-value').getBoundingClientRect().right <= document.querySelector('.map-scroller').getBoundingClientRect().right + 1")).IsTrue();
        await page.Page.Keyboard.PressAsync("Escape");
        await page.Page.Mouse.UpAsync();
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A value picked on its lane: by the pointer and by its first letters, the one shown marked, its override removed there; the list closed by a second press.</summary>
    [Test]
    public async Task AValuePicked_OnItsLane_IsSetThere_AndItsOverrideRemovedThere()
    {
        var view = await View(site);
        await using var page = await OpenSong(site, Song, Shown(Instrument));
        await page.Until(() => Lane(page, Instrument).IsVisibleAsync(), "the instrument's lane shown");
        var segment = Segment(page, Instrument, 2);
        var drawn = await ValueOf(segment);
        await segment.ClickAsync();
        await Assert.That(await Values(page).GetAttributeAsync("aria-label")).IsEqualTo("Chords' instrument in the 2nd verse");
        await Assert.That(await Values(page).Locator("[aria-checked='true']").TextContentAsync()).IsEqualTo(drawn);
        await Assert.That(await IsFocused(Values(page).Locator("[aria-checked='true']"))).IsTrue();
        await Assert.That(await Values(page).GetByText("Remove the override").CountAsync()).IsEqualTo(0);
        // the segment pressed again closes them, and once more opens them
        await segment.ClickAsync(new() { Position = new() { X = 3, Y = 6 } });
        await Assert.That(await Values(page).CountAsync()).IsEqualTo(0);
        await segment.ClickAsync(new() { Position = new() { X = 3, Y = 6 } });
        await Assert.That(await Values(page).CountAsync()).IsEqualTo(1);

        await page.Page.Keyboard.TypeAsync("viola");
        var request = await Remade(page, () => page.Page.Keyboard.PressAsync("Enter"));
        await Assert.That(Sets(request).Single()).IsEqualTo($"{Section(view, 2)} {Instrument} viola - {AtOf(view, 2)}");
        await Assert.That(await ValueOf(segment)).IsEqualTo("Viola");
        await Assert.That(await IsFocused(segment)).IsTrue();

        await segment.PressAsync("Enter");
        request = await Remade(page, () => Values(page).GetByText("Remove the override").ClickAsync());
        await Assert.That(Sets(request)).IsEmpty();
        await Assert.That(await ValueOf(segment)).IsEqualTo(drawn);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>What cannot play in a section is in its list, off, saying why.</summary>
    [Test]
    public async Task ValuesThatCannotPlay_AreOffInTheirList_SayingWhy()
    {
        await using var page = await OpenSong(site, Song, Shown(Turnaround));
        await page.Until(() => Lane(page, Turnaround).IsVisibleAsync(), "the turnaround's lane shown");
        await Segment(page, Turnaround, 0).ClickAsync();
        var off = Values(page).Locator("[aria-disabled='true']");
        await Assert.That(await off.CountAsync()).IsEqualTo(1);
        await Assert.That(await off.GetAttributeAsync("title")).IsNotNull().And.IsNotEmpty();
        var asked = page.Requests.Count;
        await off.EvaluateAsync("x => x.click()");
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Requests.Count).IsEqualTo(asked);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The values open as the song is made again stay open at their section.</summary>
    [Test]
    public async Task ValuesOpen_AsTheSongIsMadeAgain_StayOpen()
    {
        await using var page = await OpenSong(site, Song, Shown(Instrument));
        await page.Until(() => Lane(page, Instrument).IsVisibleAsync(), "the instrument's lane shown");
        await Segment(page, Instrument, 2).ClickAsync();
        await page.Page.Keyboard.TypeAsync("viola");
        await Remade(page, async () =>
        {
            await page.Page.Keyboard.PressAsync("Enter");
            await Segment(page, Instrument, 4).ClickAsync();
        });
        await Assert.That(await Values(page).GetAttributeAsync("aria-label")).IsEqualTo("Chords' instrument in the bridge");
        await page.Page.Keyboard.TypeAsync("viola");
        var request = await Remade(page, () => page.Page.Keyboard.PressAsync("Enter"));
        await Assert.That(Sets(request).Length).IsEqualTo(2);
        await Assert.That(page.Errors).IsEmpty();
    }

    private static async Task<(float X, float Y)> Middle(ILocator element)
    {
        var box = (await element.BoundingBoxAsync())!;
        return (box.X + box.Width / 2, box.Y + box.Height / 2);
    }

    /// <summary>A value dragged over the sections beside it is set in each as one change, as far as it is dragged; taken back before its release it sets nothing.</summary>
    [Test]
    public async Task AValueDrawnOverSections_IsSetInEach_AsOneChange()
    {
        var view = await View(site);
        await using var page = await OpenSong(site, Song, Shown(Instrument), width: 1600);
        await page.Until(() => Lane(page, Instrument).IsVisibleAsync(), "the instrument's lane shown");
        await page.Page.GetByRole(AriaRole.Button, new() { Name = "Fit", Exact = true }).ClickAsync();
        await Segment(page, Instrument, 2).ScrollIntoViewIfNeededAsync();
        // another instrument in the 2nd verse, from which it is drawn
        await Segment(page, Instrument, 2).ClickAsync();
        await page.Page.Keyboard.TypeAsync("viola");
        await Remade(page, () => page.Page.Keyboard.PressAsync("Enter"));
        var (from, over) = (await Middle(Segment(page, Instrument, 2)), await Middle(Segment(page, Instrument, 4)));

        var asked = page.Requests.Count;
        await page.Page.Mouse.MoveAsync(from.X, from.Y);
        await page.Page.Mouse.DownAsync();
        await page.Page.Mouse.MoveAsync(over.X, over.Y, new() { Steps = 6 });
        await Assert.That(await Lanes(page).Locator(".map-drawn-value").AllTextContentsAsync()).IsEquivalentTo(["Viola", "Viola", "Viola"]);
        await page.Page.Mouse.MoveAsync(from.X, from.Y, new() { Steps = 6 });
        await Assert.That(await Lanes(page).Locator(".map-drawn-value").CountAsync()).IsEqualTo(0);
        await page.Page.Mouse.UpAsync();
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Requests.Count).IsEqualTo(asked);
        await Assert.That(await Values(page).CountAsync()).IsEqualTo(0);

        await page.Page.Mouse.DownAsync();
        await page.Page.Mouse.MoveAsync(over.X, over.Y);
        var request = await Remade(page, () => page.Page.Mouse.UpAsync());
        await Assert.That(Sets(request)).IsEquivalentTo(new[] { 2, 3, 4 }.Select(x => $"{Section(view, x)} {Instrument} viola - {(x == 4 ? "-" : AtOf(view, x))}"));
        await Assert.That(await page.Status()).Contains("from the 2nd chorus to the bridge: Viola, overridden.");
        // undone as one
        await Remade(page, () => page.Page.Keyboard.PressAsync("Control+z"));
        await Assert.That(await Lane(page, Instrument).Locator(".map-set-badge").CountAsync()).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>Energies drawn across sections, each at the level it is passed at, as one change.</summary>
    [Test]
    public async Task EnergiesDrawnAcrossSections_EachAtItsLevel_AreOneChange()
    {
        var view = await View(site);
        await using var page = await OpenSong(site, Song, width: 1600);
        await page.Page.GetByRole(AriaRole.Button, new() { Name = "Fit", Exact = true }).ClickAsync();
        var cells = page.Page.Locator(".map-energy-cell");
        await cells.Nth(1).ScrollIntoViewIfNeededAsync();
        var y = (await Middle(cells.Nth(1))).Y;
        await page.Page.Mouse.MoveAsync((await Middle(cells.Nth(1))).X, y);
        await page.Page.Mouse.DownAsync();
        foreach (var (column, down) in new[] { (1, 15), (2, 15), (2, 30), (3, 30), (3, 50) })
            await page.Page.Mouse.MoveAsync((await Middle(cells.Nth(column))).X, y + down, new() { Steps = 3 });
        await Assert.That(await page.Page.Locator(".map-energy .map-amount-value").TextContentAsync()).EndsWith("3 sections");
        var request = await Remade(page, () => page.Page.Mouse.UpAsync());
        var sets = Sets(request).Select(x => x.Split(' ')).ToArray();
        await Assert.That(sets.Length).IsEqualTo(3);
        // each section at the level it was passed at, lower and lower
        double At(int column) => double.Parse(sets.Single(x => x[0] == $"{Section(view, column)}" && (x[4] == "-" || x[4] == AtOf(view, column)))[3], CultureInfo.InvariantCulture);
        await Assert.That(At(1)).IsGreaterThan(At(2));
        await Assert.That(At(2)).IsGreaterThan(At(3));
        await Remade(page, () => page.Page.Keyboard.PressAsync("Control+z"));
        await Assert.That(await page.Page.Locator(".map-head .map-set-badge").CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A curve drawn on a playing lane is its points in each section it passes, one change; what played after it goes on; Escape sets none.</summary>
    [Test]
    public async Task ACurveDrawn_OnAPlayingLane_IsItsPointsInEachSection_AsOneChange()
    {
        const string velocity = "lane:velocity:melody";
        await using var page = await OpenSong(site, Song, Shown(velocity), width: 1600);
        var cells = page.Page.Locator($".map-playing-lane[data-key='{velocity}'] .map-playing-cell");
        await page.Until(async () => await cells.CountAsync() > 0, "the velocity's lane shown");
        await page.Page.GetByRole(AriaRole.Button, new() { Name = "Fit", Exact = true }).ClickAsync();
        // the first two sections beside each other the melody plays in
        var column = await cells.EvaluateAllAsync<int>("xs => { const plays = c => xs.some(x => x.dataset.column === String(c) && !x.classList.contains('is-empty')); for (let c = 0; c < 5; c++) if (plays(c) && plays(c + 1)) return c; return -1; }");
        await Assert.That(column).IsGreaterThanOrEqualTo(0);
        await cells.Nth(column + 1).ScrollIntoViewIfNeededAsync();
        var (first, second) = ((await cells.Nth(column + 1).BoundingBoxAsync())!, (await cells.Nth(column + 2).BoundingBoxAsync())!);
        async Task Draw()
        {
            await page.Page.Mouse.MoveAsync(first.X + first.Width / 2, first.Y + 34);
            await page.Page.Mouse.DownAsync();
            await page.Page.Mouse.MoveAsync(first.X + first.Width - 2, first.Y + 8, new() { Steps = 8 });
            await page.Page.Mouse.MoveAsync(second.X + second.Width / 2, first.Y + 30, new() { Steps = 8 });
        }

        await Draw();
        await Assert.That(await page.Page.Locator(".map-curve polyline").CountAsync()).IsEqualTo(1);
        var asked = page.Requests.Count;
        await page.Page.Keyboard.PressAsync("Escape");
        await page.Page.Mouse.UpAsync();
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Requests.Count).IsEqualTo(asked);
        await Assert.That(await page.Page.Locator(".map-curve").CountAsync()).IsEqualTo(0);

        await Draw();
        var request = await Remade(page, () => page.Page.Mouse.UpAsync());
        var lists = request!.Body.GetProperty("sets").EnumerateArray().Select(x => x.GetProperty("option").GetString()!).ToArray();
        await Assert.That(lists.Length).IsEqualTo(2);
        // the second section's ends inside it: the last point puts back none, as before
        await Assert.That(lists.Count(x => x.EndsWith(":+0"))).IsEqualTo(1);
        await Assert.That(lists.All(x => x.Contains('g'))).IsTrue();
        // the sections drawn in are what was changed, neither another place
        await Assert.That(await page.Status()).DoesNotContain("other place");
        await Remade(page, () => page.Page.Keyboard.PressAsync("Control+z"));
        await Assert.That(await page.Page.Locator(".map-playing-handle").CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    private const string Velocity = "lane:velocity:melody";

    /// <summary>The song with the melody's velocity lane beside others, the whole song in sight, and the lane's cells, the first the intro's.</summary>
    private async Task<(SongPage Page, ILocator Cells)> OpenVelocity(params string[] others)
    {
        var page = await OpenSong(site, Song, Shown([Velocity, .. others]), width: 1600);
        var cells = page.Page.Locator($".map-playing-lane[data-key='{Velocity}'] .map-playing-cell");
        await page.Until(async () => await cells.CountAsync() > 0, "the velocity's lane shown");
        await page.Page.GetByRole(AriaRole.Button, new() { Name = "Fit", Exact = true }).ClickAsync();
        await cells.Nth(1).ScrollIntoViewIfNeededAsync();
        return (page, cells);
    }

    /// <summary>A drag on a lane's cell from a share of its width to another, at the heights given, its button still down.</summary>
    private static async Task Drag(SongPage page, ILocator cell, (double Share, double Y) from, (double Share, double Y) to)
    {
        var box = (await cell.BoundingBoxAsync())!;
        await page.Page.Mouse.MoveAsync((float)(box.X + box.Width * from.Share), (float)(box.Y + from.Y));
        await page.Page.Mouse.DownAsync();
        await page.Page.Mouse.MoveAsync((float)(box.X + box.Width * to.Share), (float)(box.Y + to.Y), new() { Steps = 10 });
    }

    /// <summary>The points of the one list a request asked for: each its place in beats of 1000 a bar, its adjustment, and whether it glides.</summary>
    private static (double At, double Value, bool Glides)[] PointsOf(SongRequest? request) =>
        [..request!.Body.GetProperty("sets").EnumerateArray().Single(x => x.GetProperty("choice").GetString()!.StartsWith("lane.velocity")).GetProperty("option").GetString()!.Split(' ').Select(x =>
        {
            var match = System.Text.RegularExpressions.Regex.Match(x, @"^(\d+):([\d.]+):([+-]?[\d.]+)(g?)$");
            if (!match.Success) throw new InvalidOperationException($"A point not read: {x}");
            return (1000 * double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) + double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture),
                double.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture), match.Groups[4].Value == "g");
        })];

    /// <summary>A curve drawn over the middle of a ramp leaves the ramp before it climbing: held by a gliding point at the beat before the curve.</summary>
    [Test]
    public async Task ACurveDrawnOverPartOfARamp_LeavesTheRampBeforeIt()
    {
        var (page, cells) = await OpenVelocity();
        await using var _page = page;
        await Drag(page, cells.Nth(1), (0.05, 34), (0.95, 6));
        var ramp = PointsOf(await Remade(page, () => page.Page.Mouse.UpAsync()));
        await Assert.That(ramp[^1].Glides || ramp[1].Glides).IsTrue();
        await Drag(page, cells.Nth(1), (0.55, 36), (0.7, 36));
        var points = PointsOf(await Remade(page, () => page.Page.Mouse.UpAsync()));
        // the first point still the ramp's; then one gliding, above it, before the dip steps down
        await Assert.That(points[0].At).IsEqualTo(ramp[0].At);
        var dip = Array.FindIndex(points, x => x.Value < ramp[0].Value - 0.1);
        await Assert.That(dip).IsGreaterThanOrEqualTo(2);
        await Assert.That(points[dip - 1].Glides).IsTrue();
        await Assert.That(points[dip - 1].Value).IsGreaterThan(points[0].Value + 0.1);
        await Assert.That(points[dip].Glides).IsFalse();
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A curve being drawn as the song is made again, longer, stays drawn, and is set in the section it was drawn in.</summary>
    [Test]
    public async Task ACurveBeingDrawn_AsTheSongIsMadeLonger_StaysInItsSection()
    {
        var view = await View(site);
        var (page, cells) = await OpenVelocity("lane:tempo");
        await using var _page = page;
        var tempo = page.Page.Locator(".map-playing-lane[data-key='lane:tempo'] .map-playing-cell");
        // the song half as fast over the first section
        await Drag(page, tempo.Nth(1), (0.02, 20), (0.95, 39));
        var shown = await ShownCount(page);
        await page.Page.Mouse.UpAsync();
        await Drag(page, cells.Nth(4), (0.3, 30), (0.6, 8));
        await page.Until(async () => await ShownCount(page) > shown, "the song made again as the curve is drawn", 30);
        await Assert.That(await page.Page.Locator(".map-curve polyline").CountAsync()).IsEqualTo(1);
        var request = await Remade(page, () => page.Page.Mouse.UpAsync());
        var set = request!.Body.GetProperty("sets").EnumerateArray().Single(x => x.GetProperty("choice").GetString() == "lane.velocity.melody");
        await Assert.That(set.GetProperty("section").GetInt64()).IsEqualTo(Section(view, 3));
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A value drawn to the edge of the lanes in sight scrolls them on, to the song's last section; the panel beside them draws nothing out of sight at once.</summary>
    [Test]
    public async Task AValueDrawnToTheEdge_ScrollsTheLanes()
    {
        await using var page = await OpenSong(site, Song, Shown(Instrument), width: 1100);
        await page.Until(() => Lane(page, Instrument).IsVisibleAsync(), "the instrument's lane shown");
        for (var i = 0; i < 2; i++) await page.Page.Locator(".map-zoom-in").ClickAsync();
        await Segment(page, Instrument, 1).ScrollIntoViewIfNeededAsync();
        const string scrolled = "() => Math.max(...[...document.querySelectorAll('.map *')].filter(x => x.querySelector('.map-grid') !== null).map(x => x.scrollLeft))";
        var before = await page.Page.EvaluateAsync<double>(scrolled);
        var box = (await Segment(page, Instrument, 1).BoundingBoxAsync())!;
        var y = box.Y + box.Height / 2;
        await page.Page.Mouse.MoveAsync(Math.Max(box.X, 250) + 20, y);
        await page.Page.Mouse.DownAsync();
        // a press moves nothing, though its section starts out of sight
        await Assert.That(await page.Page.EvaluateAsync<double>(scrolled)).IsEqualTo(before);
        await page.Page.Mouse.MoveAsync(1098, y, new() { Steps = 8 });
        await page.Until(async () => await page.Page.EvaluateAsync<double>(scrolled) > before + 100, "the lanes scrolled on", 10);
        await page.Until(async () => await Segment(page, Instrument, 5).Locator(".map-drawn-value").CountAsync() == 1, "the last section drawn over", 20);
        await page.Page.Keyboard.PressAsync("Escape");
        await page.Page.Mouse.UpAsync();
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A value dragged over a section that has it already is shown drawn there, and its release says so, changing nothing.</summary>
    [Test]
    public async Task AValueDrawnWhereItIsAlready_SaysSo()
    {
        await using var page = await OpenSong(site, Song, Shown(Mode), width: 1600);
        await page.Until(() => Lane(page, Mode).IsVisibleAsync(), "the mode's lane shown");
        await page.Page.GetByRole(AriaRole.Button, new() { Name = "Fit", Exact = true }).ClickAsync();
        await Segment(page, Mode, 1).ScrollIntoViewIfNeededAsync();
        var (from, over) = (await Middle(Segment(page, Mode, 1)), await Middle(Segment(page, Mode, 2)));
        var asked = page.Requests.Count;
        await page.Page.Mouse.MoveAsync(from.X, from.Y);
        await page.Page.Mouse.DownAsync();
        await page.Page.Mouse.MoveAsync(over.X, over.Y, new() { Steps = 6 });
        await Assert.That(await Lanes(page).Locator(".map-drawn-value").CountAsync()).IsEqualTo(2);
        await page.Page.Mouse.UpAsync();
        await page.Until(async () => await page.Status() == "Mode: Major there already.", "said there already");
        await Assert.That(page.Requests.Count).IsEqualTo(asked);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>In a lane's values, Tab goes back to the segment, and Space picks once the letters typed are forgotten.</summary>
    [Test]
    public async Task TabAndSpace_InALanesValues()
    {
        await using var page = await OpenSong(site, Song, Shown(Instrument));
        var segment = Segment(page, Instrument, 2);
        await segment.ClickAsync();
        await page.Page.Keyboard.PressAsync("Tab");
        await Assert.That(await Values(page).CountAsync()).IsEqualTo(0);
        await Assert.That(await IsFocused(segment)).IsTrue();
        await page.Page.Keyboard.PressAsync("Enter");
        await page.Page.Keyboard.TypeAsync("viola");
        await Task.Delay(1200);
        await Remade(page, () => page.Page.Keyboard.PressAsync("Space"));
        await Assert.That(await ValueOf(segment)).StartsWith("Viola");
        await Assert.That(page.Errors).IsEmpty();
    }
}
