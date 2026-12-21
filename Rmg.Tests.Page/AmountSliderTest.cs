using System.Globalization;
using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     An amount's row in the inspector (daw §3, Amounts are sliders; map.js rangeOf): a slider stepped as its entry, an
///     output beside it saying the true value, which its aria-valuetext says too; a drag asking for the song once, on its
///     release, the output following it before; an arrow key asking once, the focus staying on the slider across the remake;
///     and a value the song drew off the steps said as drawn while the slider stands at its nearest step, which ticking
///     overrides with. Each change asks for the song with its sets (the request's <c>sets</c>).
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class AmountSliderTest(Site site)
{
    private const string Energy = "section.energy";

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

    /// <summary>Does something that asks for the song again, and waits for it made and shown: the request it was made by.</summary>
    private static async Task<SongRequest> Asked(SongPage page, Func<Task> act)
    {
        var before = (Requests: page.Requests.Count, Shown: await Shown(page));
        await act();
        await page.Until(() => page.Since(before.Requests).Any(x => x.Ended == "200"), "the song asked for again");
        await page.Until(async () => await Shown(page) > before.Shown, "the song made again and shown");
        await page.Settled();
        return page.Since(before.Requests).Last(x => x.Ended == "200");
    }

    /// <summary>The sets a request asked for, each "section choice option value appearance", "-" for none; none, empty.</summary>
    private static string[] Sets(SongRequest request) =>
        request.Body.TryGetProperty("sets", out var sets)
            ? [..sets.EnumerateArray().Select(x => string.Join(' ', x.GetProperty("section").GetInt64(), x.GetProperty("choice").GetString(),
                x.GetProperty("option").ValueKind == JsonValueKind.Null ? "-" : x.GetProperty("option").GetString(),
                x.GetProperty("value").ValueKind == JsonValueKind.Null ? "-" : x.GetProperty("value").GetDouble().ToString("0.##", CultureInfo.InvariantCulture),
                x.TryGetProperty("appearance", out var at) ? $"{at.GetProperty("ordinal").GetInt32()}/{at.GetProperty("copy").GetInt32()}" : "-"))]
            : [];

    private static JsonElement Appearance(JsonElement view, int column) => view.GetProperty("appearances")[column];

    private static long Section(JsonElement view, int column) => Appearance(view, column).GetProperty("section").GetInt64();

    private static string AtOf(JsonElement view, int column) => $"{Appearance(view, column).GetProperty("ordinal").GetInt32()}/{Appearance(view, column).GetProperty("copy").GetInt32()}";

    /// <summary>The columns a section plays in.</summary>
    private static int[] Columns(JsonElement view, long section) =>
        [..view.GetProperty("appearances").EnumerateArray().Select((x, i) => (x, i)).Where(a => a.x.GetProperty("section").GetInt64() == section).Select(a => a.i)];

    /// <summary>The energy the song drew at an appearance.</summary>
    private static double Drawn(JsonElement view, int column) =>
        Appearance(view, column).GetProperty("values").GetProperty(Energy).GetProperty("drawn").GetProperty("value").GetDouble();

    /// <summary>An energy at the nearest of its steps, the quarters from −2 to 2, as map.js nearestStep puts it, a half rounded up.</summary>
    private static double Nearest(double energy) => Math.Clamp(-2 + Math.Floor((energy + 2) / 0.25 + 0.5) * 0.25, -2, 2);

    /// <summary>An energy as the map says it, to two places, one kept where the second is 0: "+0.25", "+0.4", "−1.0".</summary>
    private static string EnergyText(double energy)
    {
        var rounded = Math.Sign(energy) * Math.Round(Math.Abs(energy) * 100, MidpointRounding.AwayFromZero) / 100;
        var text = Math.Abs(rounded).ToString("0.00", CultureInfo.InvariantCulture);
        return $"{(rounded >= 0 ? "+" : "−")}{(text.EndsWith('0') ? text[..^1] : text)}";
    }

    /// <summary>The first column of a section played once whose energy the song drew below 1, -1 where none is.</summary>
    private static int Once(JsonElement view) =>
        Enumerable.Range(0, view.GetProperty("appearances").GetArrayLength()).FirstOrDefault(c => Columns(view, Section(view, c)).Length == 1 && Drawn(view, c) < 1, -1);

    /// <summary>The first column whose energy the song drew off its steps, said otherwise than its nearest step, -1 where none is.</summary>
    private static int OffStep(JsonElement view) =>
        Enumerable.Range(0, view.GetProperty("appearances").GetArrayLength()).FirstOrDefault(c => EnergyText(Drawn(view, c)) != EnergyText(Nearest(Drawn(view, c))), -1);

    private static ILocator Head(SongPage page, int column) => page.Page.Locator(".map-head").Nth(column);

    private static ILocator Selected(SongPage page) => page.Page.Locator(".map-selected");

    private static ILocator Row(SongPage page) => Selected(page).Locator($".map-section-value[data-value='{Energy}']");

    private static ILocator Slider(SongPage page) => Row(page).Locator("input[type='range']");

    private static ILocator Output(SongPage page) => Row(page).Locator("output.map-set-amount");

    /// <summary>A row's second line's state, which never says what the song chose: its popover does.</summary>
    private static async Task<string> State(ILocator row)
    {
        var state = await row.Locator(".map-set-state").TextContentAsync() ?? "";
        await Assert.That(state).DoesNotContain("the song chose");
        return state;
    }

    /// <summary>What the song chose, as the row's popover says it.</summary>
    private static async Task<string> Chose(ILocator row) => await row.Locator(".map-set-popover .map-set-chose").TextContentAsync() ?? "";

    private static async Task<double> ValueOf(ILocator slider) => double.Parse(await slider.InputValueAsync(), CultureInfo.InvariantCulture);

    /// <summary>A section's head selected, at This or at Every where asked, and its Values unfolded.</summary>
    private static async Task Unfold(SongPage page, int column, string? reach = null)
    {
        await Head(page, column).ClickAsync();
        if (reach is not null) await Selected(page).Locator($".map-reach-option[data-reach='{reach}']").ClickAsync();
        var values = Selected(page).Locator(".map-section-values");
        if (await values.GetAttributeAsync("open") is null) await values.Locator(":scope > summary").ClickAsync();
        await page.Until(async () => await values.GetAttributeAsync("open") is not null, "the Values unfolded");
    }

    [Test]
    public async Task ADrag_AsksForTheSongOnceOnItsRelease_ItsOutputFollowingItBefore()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Once(x) >= 0);
        var column = Once(view);
        await Unfold(page, column);
        var slider = Slider(page);
        var box = (await slider.BoundingBoxAsync())!;
        var y = box.Y + box.Height / 2f;
        var before = page.Requests.Count;

        // held and moved to the right: the output and the value said follow it, and nothing is asked for
        await page.Page.Mouse.MoveAsync(box.X + box.Width / 2f, y);
        await page.Page.Mouse.DownAsync();
        for (var i = 1; i <= 5; i++) await page.Page.Mouse.MoveAsync(box.X + box.Width * (0.5f + 0.08f * i), y);
        var moved = await ValueOf(slider);
        await Assert.That(moved).IsGreaterThan(Nearest(Drawn(view, column)));
        await page.Until(async () => await Output(page).TextContentAsync() == EnergyText(moved), "the output following the slider");
        await Assert.That(await slider.GetAttributeAsync("aria-valuetext")).IsEqualTo(EnergyText(moved));
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Since(before)).IsEmpty();

        // released: asked for once, with the value it was released at
        var request = await Asked(page, () => page.Page.Mouse.UpAsync());
        await Assert.That(Sets(request)).IsEquivalentTo([$"{Section(view, column)} {Energy} - {moved.ToString("0.##", CultureInfo.InvariantCulture)} -"]);
        await Task.Delay(SongPage.PastRemake);
        await page.Settled();
        await Assert.That(page.Since(before).Count).IsEqualTo(1);
        await Assert.That(await Output(page).TextContentAsync()).IsEqualTo(EnergyText(moved));
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AnArrowKey_AsksOnce_AndTheFocusStaysOnTheSliderAcrossTheRemake()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => Once(x) >= 0);
        var column = Once(view);
        var section = Section(view, column);
        var raised = Nearest(Drawn(view, column)) + 0.25;
        await Unfold(page, column);

        // → a step up from where the slider stands, overriding it
        var before = page.Requests.Count;
        var request = await Asked(page, () => Slider(page).PressAsync("ArrowRight"));
        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} {Energy} - {raised.ToString("0.##", CultureInfo.InvariantCulture)} -"]);
        await Assert.That(page.Since(before).Count).IsEqualTo(1);
        await page.Until(() => page.Page.EvaluateAsync<bool>($"() => document.activeElement?.dataset.focusKey === '{Energy}' && document.activeElement.type === 'range'"), "the slider focused again", 30);
        await Assert.That(await Row(page).Locator(".map-set-box").IsCheckedAsync()).IsTrue();
        await Assert.That(await Slider(page).GetAttributeAsync("aria-valuetext")).IsEqualTo(EnergyText(raised));

        // and another, a change of its own: pressed on the slider as it stands now, the focus kept asserted above, as a late
        // rebuild under load may replace the element the keyboard's focus was on
        request = await Asked(page, () => Slider(page).PressAsync("ArrowRight"));
        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} {Energy} - {(raised + 0.25).ToString("0.##", CultureInfo.InvariantCulture)} -"]);
        await page.Until(() => page.Page.EvaluateAsync<bool>($"() => document.activeElement?.dataset.focusKey === '{Energy}'"), "the slider focused again", 30);
        await Assert.That(await Output(page).TextContentAsync()).IsEqualTo(EnergyText(raised + 0.25));
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AValueDrawnOffTheSteps_IsShownTrue_TheSliderAtItsNearestStep_AndTickingOverridesThere()
    {
        await using var page = await SongPage.Open(site);
        var view = await OpenMap(page, x => OffStep(x) >= 0);
        var column = OffStep(view);
        var section = Section(view, column);
        var isThis = Columns(view, section).Length > 1;
        var drawn = Drawn(view, column);
        var nearest = Nearest(drawn);
        await Unfold(page, column, isThis ? "this" : null);
        var row = Row(page);
        // unticked: the output and the value said the drawn value, the slider at its nearest step, the second line saying where ticking puts it
        await Assert.That(await Row(page).Locator(".map-set-box").IsCheckedAsync()).IsFalse();
        await Assert.That(await Output(page).TextContentAsync()).IsEqualTo(EnergyText(drawn));
        await Assert.That(await Slider(page).GetAttributeAsync("aria-valuetext")).IsEqualTo(EnergyText(drawn));
        await Assert.That(await ValueOf(Slider(page))).IsEqualTo(nearest).Within(1e-9);
        var note = $"The song's {EnergyText(drawn)}; overridden at {EnergyText(nearest)}";
        await Assert.That(await row.Locator(".map-set-second .map-note").AllTextContentsAsync()).Contains(note);

        // ticked: overridden at the nearest step, said so, the note gone
        var request = await Asked(page, () => row.Locator(".map-set-box").ClickAsync());
        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} {Energy} - {nearest.ToString("0.##", CultureInfo.InvariantCulture)} {(isThis ? AtOf(view, column) : "-")}"]);
        await Assert.That(await State(row)).StartsWith($"{EnergyText(nearest)}, overridden");
        await Assert.That(await Chose(row)).IsEqualTo($"The song chose {EnergyText(drawn)}");
        await Assert.That(await Output(page).TextContentAsync()).IsEqualTo(EnergyText(nearest));
        await Assert.That(await Slider(page).GetAttributeAsync("aria-valuetext")).IsEqualTo(EnergyText(nearest));
        await Assert.That(await ValueOf(Slider(page))).IsEqualTo(nearest).Within(1e-9);
        await Assert.That(await row.Locator(".map-set-second .map-note").AllTextContentsAsync()).DoesNotContain(note);
        await Assert.That(page.Errors).IsEmpty();
    }
}
