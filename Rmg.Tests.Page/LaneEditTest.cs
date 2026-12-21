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
    public async Task Enter_FocusesTheRowsControl_TheWindowStill_AndEscapeReturnsToTheSegment()
    {
        await using var page = await OpenSong(site, Song, Shown(Instrument, Turnaround));
        await page.Until(() => Lane(page, Turnaround).IsVisibleAsync(), "the lanes chosen shown");
        foreach (var (key, column) in new[] { (Turnaround, 3), (Instrument, 3) })
        {
            var segment = Segment(page, key, column);
            await segment.FocusAsync();
            var scrolled = await WindowScrolled(page);
            await segment.PressAsync("Enter");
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

        // a click and an arrow select, the row highlighted, the window where it was
        await segment.ClickAsync();
        await page.Until(() => Row(page, Turnaround).IsVisibleAsync(), "the turnaround's row shown");
        await Assert.That(await WindowScrolled(page)).IsEqualTo(scrolled);
        await segment.PressAsync("ArrowRight");
        segment = Segment(page, Turnaround, 3);
        await Assert.That(await IsFocused(segment)).IsTrue();
        await Assert.That(await Highlighted(page).GetAttributeAsync("data-focus-key")).IsEqualTo($"row:{Turnaround}");
        await Assert.That(await WindowScrolled(page)).IsEqualTo(scrolled);
        await Assert.That(await IsInside(page, $".map-selected [data-focus-key='row:{Turnaround}']", "window")).IsFalse().Because("the row below the window");

        // Enter scrolls the window to the row, its control focused
        await segment.PressAsync("Enter");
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
        await Assert.That(await button.GetAttributeAsync("title")).StartsWith($"Make it the 2nd verse's own: {verse}");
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
        await Assert.That(await page.Status()).IsEqualTo($"Chords' instrument in the bridge: the 2nd chorus plays {tremolo} by a rule; its own is {verse}.");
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

        // the bridge's feel, shown as it is overridden, its override removed: its lane gone, focus on the first lane's,
        // at the same appearance
        await Remade(page, () => Segment(page, Feel, 4).PressAsync("Delete"));
        await page.Until(async () => await Lane(page, Feel).CountAsync() == 0, "the feel's lane gone");
        var first = page.Page.Locator(".map-value-lanes [role=row]").First.Locator("[role=gridcell][data-column='4']");
        await page.Until(() => IsFocused(first), "focus on the first lane");
        await Assert.That(await first.GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await Assert.That(page.Errors).IsEmpty();
    }
}
