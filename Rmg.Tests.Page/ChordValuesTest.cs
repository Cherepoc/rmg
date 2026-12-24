using System.Globalization;
using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     A section's chords, their pace and its mode, set in its Values at its head (map.js chordsRow, sets.js): the try-out of
///     3b, the bridge's chords set and, after two other edits, removed alone; your own numerals set, shown and carried in
///     the link; a count of them its chords' does not divide not offered; a template the section's mode cannot play marked
///     with the server's reason; the first section's mode the song's. Each change asks for the song with its sets.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class ChordValuesTest(Site site)
{
    private static bool IsView(IResponse x) => x.Url.EndsWith("api/songs/generate") && x.Request.Headers.GetValueOrDefault("accept") == "application/json";

    private static async Task<int> Shown(SongPage page) => int.Parse(await page.Page.Locator(".map").GetAttributeAsync("data-shown") ?? "0");

    /// <summary>
    ///     The map of the song on the page opened, in the genre given first where one is, a song whose view <paramref name="fits" />,
    ///     generated again until one does: the server's whole answer, its view and its file.
    /// </summary>
    private static Task<JsonElement> OpenMap(SongPage page, Func<JsonElement, bool> fits, string? genre = null) => OpenMapAnswered(page, x => fits(x.GetProperty("view")), genre);

    /// <summary>The map opened as <see cref="OpenMap" /> opens it, a song <paramref name="fits" /> asks for by the server's whole answer.</summary>
    private static async Task<JsonElement> OpenMapAnswered(SongPage page, Func<JsonElement, bool> fits, string? genre = null)
    {
        await page.FirstSong();
        if (genre is not null)
        {
            var select = page.Page.Locator(".song-panel #genre-row select[aria-label='Genre']");
            await page.Until(() => select.IsEnabledAsync(), "the genres listed");
            var count = page.Requests.Count;
            await select.SelectOptionAsync(genre);
            await page.Until(() => page.Requests.Count > count, "the song asked for in the genre");
            await page.Settled();
        }
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        for (var tries = 0; ; tries++)
        {
            var answer = (await response.JsonAsync())!.Value.Clone();
            var view = answer.GetProperty("view");
            if (fits(answer) || tries == 24)
            {
                await Assert.That(fits(answer)).IsTrue();
                var blocks = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
                await page.Until(async () => await page.Page.Locator(".map-blocks .map-block").CountAsync() == blocks, "the map showing the song's sections");
                return answer;
            }
            response = await page.Page.RunAndWaitForResponseAsync(() => page.Page.Locator("#generate").DispatchEventAsync("click"), IsView);
            await page.Until(() => page.IsGenerateEnabled(), "the next song arriving");
        }
    }

    /// <summary>Does something that asks for the song again, and waits for it made and shown: the request and the server's whole answer.</summary>
    private static async Task<(SongRequest Request, JsonElement Answer)> Asked(SongPage page, Func<Task> act)
    {
        var before = (Requests: page.Requests.Count, Shown: await Shown(page));
        var response = await page.Page.RunAndWaitForResponseAsync(act, IsView);
        await page.Until(async () => await Shown(page) > before.Shown, "the song made again and shown");
        await page.Settled();
        var answer = (await response.JsonAsync())!.Value.Clone();
        return (page.Since(before.Requests).Last(x => x.Ended == "200"), answer);
    }

    /// <summary>The sets a request asked for, each "section choice option appearance", "-" for none.</summary>
    private static string[] Sets(SongRequest request) => request.Body.TryGetProperty("sets", out var sets) ? Sets(sets.EnumerateArray()) : [];

    private static string[] Sets(IEnumerable<JsonElement> sets) =>
        [..sets.Select(x => string.Join(' ', x.GetProperty("section").GetInt64(), x.GetProperty("choice").GetString(),
            x.GetProperty("option").ValueKind == JsonValueKind.Null ? "-" : x.GetProperty("option").GetString(),
            x.GetProperty("value").ValueKind == JsonValueKind.Null ? "-" : x.GetProperty("value").GetDouble().ToString("0.##", CultureInfo.InvariantCulture),
            x.TryGetProperty("appearance", out var at) ? $"{at.GetProperty("ordinal").GetInt32()}/{at.GetProperty("copy").GetInt32()}" : "-"))];

    /// <summary>The takes a request asked for, each "section part take".</summary>
    private static string[] Takes(SongRequest request) => request.Body.TryGetProperty("takes", out var takes)
        ? [..takes.EnumerateArray().Select(x => $"{x.GetProperty("section")} {x.GetProperty("part")} {x.GetProperty("take").GetInt64()}")]
        : [];

    private static JsonElement Appearance(JsonElement view, int column) => view.GetProperty("appearances")[column];

    private static long Section(JsonElement view, int column) => Appearance(view, column).GetProperty("section").GetInt64();

    private static int[] Columns(JsonElement view, long section) =>
        [..view.GetProperty("appearances").EnumerateArray().Select((x, i) => (x, i)).Where(a => a.x.GetProperty("section").GetInt64() == section).Select(a => a.i)];

    private static int ColumnOf(JsonElement view, string role) =>
        view.GetProperty("appearances").EnumerateArray().Select((x, i) => (x, i)).FirstOrDefault(a => a.x.GetProperty("role").GetString() == role, (default, -1)).i;

    /// <summary>The chords an appearance plays as the view gives them, drawn or used, its degrees spaced.</summary>
    private static string Chords(JsonElement view, int column, string which) =>
        Appearance(view, column).GetProperty("values").GetProperty("section.chords").GetProperty(which).GetProperty("option").GetString()!;

    /// <summary>
    ///     A column whose chords are its own, set where it plays: no section of the song's first, and drawn otherwise than the
    ///     first's, which a loop plays, nor held on its home by a vamp or planing; one of a role where one is given; -1 where none is.
    /// </summary>
    private static int OwnColumn(JsonElement view, string? role = null)
    {
        return Enumerable.Range(0, view.GetProperty("form").GetProperty("sectionIds").GetArrayLength())
            .FirstOrDefault(c => (role is null || Appearance(view, c).GetProperty("role").GetString() == role) && IsOwn(view, c), -1);
    }

    /// <summary>The first column of a section where its chords are its own (<see cref="OwnColumn" />), -1 where they are not.</summary>
    private static int OwnColumnOf(JsonElement view, long section) => Columns(view, section) is [var first, ..] && IsOwn(view, first) ? first : -1;

    // whether a column's chords are its own (OwnColumn)
    private static bool IsOwn(JsonElement view, int c)
    {
        return Section(view, c) != Section(view, 0) && Chords(view, c, "drawn") != Chords(view, 0, "drawn")
               && Appearance(view, c).GetProperty("offers").GetProperty("held").ValueKind == JsonValueKind.Null;
    }

    private static ILocator Head(SongPage page, int column) => page.Page.Locator(".map-head").Nth(column);

    private static ILocator Selected(SongPage page) => page.Page.Locator(".map-selected");

    private static ILocator Row(SongPage page, string choice) => Selected(page).Locator($".map-section-value[data-value='{choice}']");

    private static async Task Unfold(SongPage page, int column, bool isThis = false)
    {
        await Head(page, column).ClickAsync();
        if (isThis) await Selected(page).Locator(".map-reach-option[data-reach='this']").ClickAsync();
        var values = Selected(page).Locator(".map-section-values");
        if (await values.GetAttributeAsync("open") is null) await values.Locator(":scope > summary").ClickAsync();
        await page.Until(async () => await values.GetAttributeAsync("open") is not null, "the Values unfolded");
    }

    /// <summary>Degrees other than those given, each a step up, as many.</summary>
    private static int[] Other(string degrees) => [..degrees.Split(' ').Select(x => int.Parse(x) % 7 + 1)];

    private static readonly string[] Roman = ["I", "II", "III", "IV", "V", "VI", "VII"];

    /// <summary>Your own chords typed in the chords' row and set: Your own…, the numerals, Set.</summary>
    private static async Task<(SongRequest Request, JsonElement Answer)> SetOwn(SongPage page, string typed)
    {
        var row = Row(page, "progression");
        await row.Locator("select").SelectOptionAsync("own");
        var field = row.Locator(".map-chords-field");
        await field.FillAsync(typed);
        return await Asked(page, () => row.Locator(".map-chords-set").ClickAsync());
    }

    /// <summary>The chords a song's file marks between two times, in their order, as the page reads them (harmony.js).</summary>
    private static async Task<string[]> Marked(SongPage page, JsonElement answer, double from, double to)
    {
        var marked = await page.Page.EvaluateAsync<JsonElement>("""
            async ([source, midi]) => {
                const { readHarmony } = await import(URL.createObjectURL(new Blob([source], { type: "text/javascript" })));
                const bytes = Uint8Array.from(atob(midi), (x) => x.charCodeAt(0));
                return readHarmony(bytes.buffer).map((x) => ({ seconds: x.seconds, chord: `${x.key}: ${x.chord}` }));
            }
            """, new object[] { File.ReadAllText(Path.Combine(Site.Root().FullName, "Rmg.WebApi", "Client", "harmony.js")), answer.GetProperty("midi").GetString()! });
        return [..marked.EnumerateArray().Where(x => x.GetProperty("seconds").GetDouble() >= from - 1e-6 && x.GetProperty("seconds").GetDouble() < to - 1e-6).Select(x => x.GetProperty("chord").GetString()!)];
    }

    private static Task<string[]> MarkedIn(SongPage page, JsonElement answer, int column) =>
        Marked(page, answer, Appearance(answer.GetProperty("view"), column).GetProperty("start").GetDouble(), Appearance(answer.GetProperty("view"), column).GetProperty("end").GetDouble());

    /// <summary>
    ///     The try-out of 3b (interaction §10): the bridge's chords set, the verse's energy raised, another take of the drums,
    ///     and the chords' row removed in Changes: the song asked for with the other two, the bridge's chord markers the drawn
    ///     ones again.
    /// </summary>
    [Test]
    public async Task TheBridgesChords_SetThenRemovedAfterTwoOtherEdits_LeaveTheOthers_AndTheDrawnChords()
    {
        await using var page = await SongPage.Open(site);
        var answer = await OpenMap(page, x => OwnColumn(x, "bridge") >= 0 && ColumnOf(x, "verse") >= 0
                                              && x.GetProperty("appearances").EnumerateArray().Any(a => a.GetProperty("plays").EnumerateArray().Any(p => p.GetString() == "drum")));
        var view = answer.GetProperty("view");
        var bridge = OwnColumn(view, "bridge");
        var verse = ColumnOf(view, "verse");
        var drawn = await MarkedIn(page, answer, bridge);
        await Assert.That(drawn).IsNotEmpty();

        // 1. the bridge's chords, each a step up from what it plays
        await Unfold(page, bridge);
        var degrees = string.Join(' ', Other(Chords(view, bridge, "used")));
        var (request, set) = await SetOwn(page, degrees.Replace(' ', '-'));
        var chords = $"{Section(view, bridge)} section.chords {degrees} - -";
        await Assert.That(Sets(request)).IsEquivalentTo([chords]);
        await Assert.That(await MarkedIn(page, set, bridge)).IsNotEquivalentTo(drawn);

        // 2. the verse's energy raised
        await Unfold(page, verse);
        (request, _) = await Asked(page, () => Row(page, "section.energy").Locator("input[type='range']").PressAsync("ArrowRight"));
        var sets = Sets(request);
        await Assert.That(sets.Length).IsEqualTo(2);
        var energy = sets.Single(x => x != chords);

        // 3. another take of the drums, where they play
        var column = Enumerable.Range(0, view.GetProperty("form").GetProperty("sectionIds").GetArrayLength())
            .First(c => Appearance(view, c).GetProperty("plays").EnumerateArray().Any(p => p.GetString() == "drum"));
        var cell = page.Page.Locator(".map-cell[data-part='drum']").Nth(column);
        (request, _) = await Asked(page, async () =>
        {
            // selected and focused as a click does, which a cell under the row heads' sticky column may not take
            await cell.DispatchEventAsync("click");
            await cell.FocusAsync();
            await page.Page.Keyboard.PressAsync("r");
        });
        var takes = Takes(request);
        await Assert.That(takes.Length).IsEqualTo(1);
        await Assert.That(Sets(request)).IsEquivalentTo([chords, energy]);

        // 4. the chords' row removed in Changes
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        var line = page.Page.Locator("#map-changes .map-set-row").Filter(new() { HasText = "Chords in " });
        await Assert.That(await line.CountAsync()).IsEqualTo(1);
        (request, answer) = await Asked(page, () => line.Locator(".map-remove").ClickAsync());
        await Assert.That(Sets(request)).IsEquivalentTo([energy]);
        await Assert.That(Takes(request)).IsEquivalentTo(takes);
        await Assert.That(await MarkedIn(page, answer, bridge)).IsEquivalentTo(drawn, CollectionOrdering.Matching);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     Your own chords typed as Roman numerals: the set sends their degrees, the row shows them as numerals in the section's
    ///     mode, overridden, and the link carries them, a fresh page opening with them.
    /// </summary>
    [Test]
    public async Task YourOwnNumerals_AreSent_Shown_AndCarriedInTheLink()
    {
        await using var page = await SongPage.Open(site);
        var view = (await OpenMap(page, x => OwnColumn(x) >= 0)).GetProperty("view");
        var column = OwnColumn(view);
        var section = Section(view, column);
        await Unfold(page, column);
        var row = Row(page, "progression");
        // not overridden: its box unticked, what the song chose in its popover, read out with it
        await Assert.That(await row.Locator(".map-set-box").IsCheckedAsync()).IsFalse();
        await Assert.That(await row.Locator(".map-set-popover .map-set-chose").TextContentAsync()).IsEqualTo($"The song chose {await DrawnText(view, column)}");

        var degrees = Other(Chords(view, column, "used"));
        var (request, answer) = await SetOwn(page, string.Join(' ', degrees.Select(x => Roman[x - 1].ToLowerInvariant())));
        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} section.chords {string.Join(' ', degrees)} - -"]);
        var state = Row(page, "progression").Locator(".map-set-state");
        await page.Until(async () => (await state.TextContentAsync() ?? "").Contains(", overridden"), "the row set");
        // numerals and the chords they name, each degree's numeral whatever its mode makes of it
        var shown = (await state.TextContentAsync())!;
        var numerals = shown[..shown.IndexOf(' ')].Split('–');
        await Assert.That(numerals.Length).IsEqualTo(degrees.Length);
        foreach (var (numeral, degree) in numerals.Zip(degrees))
            await Assert.That(System.Text.RegularExpressions.Regex.Replace(numeral, "^[♭♯]|[°+]$|sus[24]$|5$", "").ToUpperInvariant()).IsEqualTo(Roman[degree - 1]);
        await Assert.That(await Row(page, "progression").Locator("select").InputValueAsync()).IsEqualTo("own");
        await Assert.That(await Head(page, column).Locator(".map-set-badge").CountAsync()).IsEqualTo(1);
        await Assert.That(Chords(answer.GetProperty("view"), column, "used").Split(' ').Select(int.Parse).Take(degrees.Length)).IsEquivalentTo(degrees, CollectionOrdering.Matching);

        await page.Until(async () => (await page.Page.EvaluateAsync<string>("() => location.href")).Contains("edits="), "the address holding the set");
        var link = await page.Page.EvaluateAsync<string>("() => location.href");
        await using var opened = await SongPage.Open(site, SongPage.PathOf(link));
        await opened.FirstSong();
        await opened.Until(async () => (await opened.Status()).StartsWith("An edited song: 1 change."), "the edited link said");
        await Assert.That(Sets(opened.Requests.First(x => x.Ended == "200"))).IsEquivalentTo(Sets(request));
        await Assert.That(page.Errors).IsEmpty();
        await Assert.That(opened.Errors).IsEmpty();
    }

    /// <summary>
    ///     Your own chords offered only in a count the section's chords' divides: the counts said, and Set off for one more
    ///     than its chords, its numerals still shown; on for as many.
    /// </summary>
    [Test]
    public async Task ACountThatDoesNotFit_IsNotOffered()
    {
        await using var page = await SongPage.Open(site);
        var view = (await OpenMap(page, x => OwnColumn(x) >= 0)).GetProperty("view");
        var column = OwnColumn(view);
        var played = Chords(view, column, "used").Split(' ').Length;
        await Unfold(page, column);
        var row = Row(page, "progression");
        await row.Locator("select").SelectOptionAsync("own");
        var counts = (await row.Locator(".map-chords-counts").GetAttributeAsync("data-counts"))!.Split(' ').Select(int.Parse).ToArray();
        // the server's, the most first
        await Assert.That(counts).IsEquivalentTo(Enumerable.Range(1, Math.Min(played, 64)).Where(x => played % x == 0).Reverse().ToArray(), CollectionOrdering.Matching);
        await Assert.That(counts).IsEquivalentTo(Offers(view, column).GetProperty("counts").EnumerateArray().Select(x => x.GetInt32()).ToArray(), CollectionOrdering.Matching);
        await Assert.That(await row.Locator(".map-chords-field").GetAttributeAsync("aria-describedby")).IsEqualTo("map-chords-shown map-chords-counts");
        // no live region of the row's own: what is typed said in the message line instead (daw §3)
        await Assert.That(await row.Locator(".map-chords-shown").GetAttributeAsync("aria-live")).IsNull();
        await Assert.That(await row.Locator("[aria-live]").CountAsync()).IsEqualTo(0);

        var field = row.Locator(".map-chords-field");
        await field.FillAsync(string.Join(' ', Enumerable.Repeat("1", played + 1)));
        await Assert.That(await row.Locator(".map-chords-set").IsDisabledAsync()).IsTrue();
        await Assert.That(await row.Locator(".map-chords-shown").TextContentAsync()).Contains("do not fit here");
        var preview = (await row.Locator(".map-chords-shown").TextContentAsync())!;
        await page.Until(async () => await page.Status() == preview, "what is typed said in the message line once it rests");
        // a numeral that is none
        await field.FillAsync("I IX");
        await Assert.That(await row.Locator(".map-chords-set").IsDisabledAsync()).IsTrue();
        await Assert.That(await row.Locator(".map-chords-shown").TextContentAsync()).StartsWith("IX is no numeral");
        preview = (await row.Locator(".map-chords-shown").TextContentAsync())!;
        await page.Until(async () => await page.Status() == preview, "what is typed said in the message line once it rests");
        await field.FillAsync(string.Join(' ', Enumerable.Repeat("1", played)));
        await Assert.That(await row.Locator(".map-chords-set").IsEnabledAsync()).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    private static JsonElement Offers(JsonElement view, int column) => Appearance(view, column).GetProperty("offers");

    /// <summary>The genre's templates, those the view names but the song's own, that fit at a column, each with its chords there.</summary>
    private static (string Option, string Chords)[] Fitting(JsonElement view, int column)
    {
        var named = view.GetProperty("genreOptions").GetProperty("progression").EnumerateArray().Select(x => x.GetString()!).Where(x => x != "drawn").ToHashSet();
        return [..Offers(view, column).GetProperty("options").EnumerateArray()
            .Where(x => x.GetProperty("choice").GetString() == "progression" && named.Contains(x.GetProperty("option").GetString()!) && x.GetProperty("chords").ValueKind == JsonValueKind.String)
            .Select(x => (x.GetProperty("option").GetString()!, x.GetProperty("chords").GetString()!))];
    }

    /// <summary>
    ///     What a column's chords row says where nothing is set, as the view gives what the song drew: its chords' numerals in
    ///     the mode it drew and the chords they name, "I–vi–IV–V (C–Am–F–G)", and its template's name where it drew one.
    /// </summary>
    private async Task<string> DrawnText(JsonElement view, int column)
    {
        var degrees = Chords(view, column, "drawn").Split(' ').Select(int.Parse).ToArray();
        var names = Offers(view, column).GetProperty("drawnDegrees").EnumerateArray().ToArray();
        var text = $"{string.Join('–', degrees.Select(x => names[x - 1].GetProperty("numeral").GetString()))} ({string.Join('–', degrees.Select(x => names[x - 1].GetProperty("chord").GetString()))})";
        var template = Appearance(view, column).GetProperty("values").GetProperty("progression").GetProperty("drawn").GetProperty("option").GetString()!;
        return template == "drawn" ? text : $"{text}, {(await TemplateLabels())[template].Split(", ")[^1]}";
    }

    /// <summary>The genre choices' progressions' labels, by name: "I–♭VII–IV–I, rock's loop".</summary>
    private async Task<Dictionary<string, string>> TemplateLabels()
    {
        using var client = new HttpClient { BaseAddress = site.Address };
        return JsonDocument.Parse(await client.GetStringAsync("api/genres/choices")).RootElement.EnumerateArray().Single(x => x.GetProperty("name").GetString() == "progression")
            .GetProperty("options").EnumerateArray().ToDictionary(x => x.GetProperty("name").GetString()!, x => x.GetProperty("label").GetString()!);
    }

    /// <summary>
    ///     A section's chords picked at a chord of its on the Chords lane, or by C on its head, are that section's alone, where
    ///     it plays more than once too, as the menu names it; there the override is removed again; Your chords… goes to their field.
    /// </summary>
    [Test]
    public async Task AProgression_IsPickedAtTheChord_ForThatSectionAlone()
    {
        await using var page = await SongPage.Open(site);
        static int Repeated(JsonElement view)
        {
            var sections = view.GetProperty("appearances").EnumerateArray().Select(x => x.GetProperty("section").GetInt64()).ToArray();
            return Enumerable.Range(0, sections.Length).FirstOrDefault(c => sections.Count(x => x == sections[c]) > 1 && Fitting(view, c).Length > 1, -1);
        }

        var view = (await OpenMap(page, x => Repeated(x) >= 0, "preset:rock")).GetProperty("view");
        var column = Repeated(view);
        var values = page.Page.Locator(".map-values-menu");
        var head = page.Page.Locator(".map-head").Nth(column);
        async Task Press()
        {
            await head.ScrollIntoViewIfNeededAsync();
            var box = (await head.BoundingBoxAsync())!;
            var chords = (await page.Page.Locator(".map-lane.map-chords").BoundingBoxAsync())!;
            await page.Page.Mouse.ClickAsync(box.X + 12, chords.Y + chords.Height / 2);
        }

        await Press();
        await values.Locator("[data-value='own']").ClickAsync();
        await Assert.That(await page.Page.EvaluateAsync<bool>("() => document.activeElement.matches('.map-chords-field')")).IsTrue();

        await Press();
        var place = (await values.GetAttributeAsync("aria-label"))!.Split(" in ", 2)[1];
        await Assert.That(place).DoesNotContain("every");
        var template = values.Locator("[role=menuitemradio][aria-checked='false']:not([aria-disabled]):not([data-value='own']):not([data-value='drawn'])").First;
        var option = await template.GetAttributeAsync("data-value");
        var asked = page.Requests.Count;
        await template.ClickAsync();
        await page.Until(async () => (await page.Status()).StartsWith($"Chords in {place}: ") && (await page.Status()).Contains("overridden"), "the progression set there", 30);
        var set = page.Since(asked).Last(x => x.Ended == "200").Body.GetProperty("sets").EnumerateArray().Single();
        await Assert.That(set.GetProperty("option").GetString()).IsEqualTo(option!);
        await Assert.That(set.TryGetProperty("appearance", out _)).IsTrue();

        // taken out where it was set, by the keys
        await head.FocusAsync();
        await page.Page.Keyboard.PressAsync("c");
        await Assert.That(await values.Locator($"[data-value='{option}']").GetAttributeAsync("aria-checked")).IsEqualTo("true");
        await values.GetByText("Remove the override").ClickAsync();
        await page.Until(async () => (await page.Status()).Contains("override removed") || (await page.Status()).Contains("Removed"), "the override removed", 30);
        await Assert.That(await page.Page.Locator(".map-head .map-set-badge").CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A song of a genre that names no progression still offers each that fits its section, marked as outside its genre, and none that does not fit.</summary>
    [Test]
    public async Task AProgressionOutsideTheGenre_IsOfferedWhereItFits()
    {
        await using var page = await SongPage.Open(site);
        static string[] Fits(JsonElement view, int column) => [..Offers(view, column).GetProperty("options").EnumerateArray()
            .Where(x => x.GetProperty("choice").GetString() == "progression" && x.GetProperty("misfit").ValueKind == JsonValueKind.Null).Select(x => x.GetProperty("option").GetString()!)];
        static string? Drawn(JsonElement view, int column) => Appearance(view, column).GetProperty("values").GetProperty("progression").GetProperty("drawn").GetProperty("option").GetString();
        var view = (await OpenMap(page, x => OwnColumn(x) >= 0 && Fits(x, OwnColumn(x)).Length > 0 && Drawn(x, OwnColumn(x)) == "drawn")).GetProperty("view");
        var column = OwnColumn(view);
        await Assert.That(view.GetProperty("genreOptions").GetProperty("progression").GetArrayLength()).IsEqualTo(1);
        await page.Page.Locator(".map-head").Nth(column).ClickAsync();
        if (!await Row(page, "progression").IsVisibleAsync()) await page.Page.Locator(".map-section-values > summary").ClickAsync();
        var options = Row(page, "progression").Locator("select option:not([value='drawn']):not([value='own'])");
        await Assert.That(await options.EvaluateAllAsync<string[]>("xs => xs.map(x => x.value)")).IsEquivalentTo(Fits(view, column));
        await Assert.That(await options.EvaluateAllAsync<bool>("xs => xs.every(x => x.parentElement.label === 'Not one of the usual ones')")).IsTrue();
        await Assert.That(await options.EvaluateAllAsync<bool>("xs => xs.every(x => !x.disabled)")).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     A Rock song's section: its mode's options Rock's first, the others marked "not one of Rock's"; a template of Rock's
    ///     that fits it set, its row and its line in Changes keeping its numerals' case; then its mode set until the template
    ///     no longer fits, which the row says in the server's words, as the mode's doing: the template played before.
    /// </summary>
    [Test]
    public async Task ATemplateTheModeRefuses_ShowsItsReason()
    {
        await using var page = await SongPage.Open(site);
        var view = (await OpenMap(page, x => OwnColumn(x) >= 0 && Fitting(x, OwnColumn(x)).Length > 0, "preset:rock")).GetProperty("view");
        var column = OwnColumn(view);
        var section = Section(view, column);
        var rocks = view.GetProperty("genreOptions").GetProperty("section.mode").EnumerateArray().Select(x => x.GetString()!).ToArray();
        await Unfold(page, column);
        var modes = await Row(page, "section.mode").Locator("option").EvaluateAllAsync<string[][]>("xs => xs.map(x => [x.value, x.textContent])");
        await Assert.That(modes.Take(rocks.Length).Select(x => x[0]).ToArray()).IsEquivalentTo(rocks);
        foreach (var x in modes.Skip(rocks.Length)) await Assert.That(x[1]).Contains(" · not one of Rock's");

        // the template set, its numerals as its label has them, I upper case where its home is major
        var (template, chords) = Fitting(view, column)[0];
        var label = (await TemplateLabels())[template];
        var (request, _) = await Asked(page, () => Row(page, "progression").Locator("select").SelectOptionAsync(template));
        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} progression {template} - -"]);
        await Assert.That(await Row(page, "progression").Locator(".map-set-state").TextContentAsync()).StartsWith($"{label}, overridden");
        await Assert.That(await Row(page, "progression").Locator(".map-set-popover .map-set-chose").TextContentAsync()).StartsWith("The song chose ");
        await Assert.That(await Row(page, "progression").Locator($"select option[value='{template}']").TextContentAsync()).StartsWith($"{chords}, ");
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Assert.That(await page.Page.Locator("#map-changes .map-set-row").TextContentAsync()).Contains($": {label}, overridden");
        await Assert.That(await page.Page.Locator("#map-changes .map-set-row").TextContentAsync()).StartsWith("Chords in ");
        await page.Page.Locator("#map-selected-tab").ClickAsync();

        string[] tried = ["lydian", "major", "locrian", "phrygian", "harmonicMajor", "hungarianMinor", "phrygianDominant"];
        foreach (var mode in tried.Where(x => Columns(view, section).All(c => Appearance(view, c).GetProperty("values").GetProperty("section.mode").GetProperty("used").GetProperty("option").GetString() != x)))
        {
            var (asked, answer) = await Asked(page, () => Row(page, "section.mode").Locator("select").SelectOptionAsync(mode));
            await Assert.That(Sets(asked)).IsEquivalentTo([$"{section} progression {template} - -", $"{section} section.mode {mode} - -"]);
            var offer = Offers(answer.GetProperty("view"), column).GetProperty("options").EnumerateArray()
                .Single(x => x.GetProperty("choice").GetString() == "progression" && x.GetProperty("option").GetString() == template);
            if (offer.GetProperty("misfit").ValueKind != JsonValueKind.String)
                continue;
            var misfit = offer.GetProperty("misfit").GetString()!;
            // the mode's doing, as the template played before it was set
            await Assert.That(misfit).StartsWith("with its mode set to ");
            var row = Row(page, "progression");
            await Assert.That(await row.Locator("select").InputValueAsync()).IsEqualTo(template);
            await Assert.That(await row.Locator(".map-note").AllTextContentsAsync()).Contains($"Not here: {misfit}");
            // another template off, its reason short beside it and whole in its title
            foreach (var off in await row.Locator("select option[disabled]").AllAsync())
            {
                var name = (await off.GetAttributeAsync("value"))!;
                var its = Offers(answer.GetProperty("view"), column).GetProperty("options").EnumerateArray()
                    .Single(x => x.GetProperty("choice").GetString() == "progression" && x.GetProperty("option").GetString() == name);
                await Assert.That(await off.TextContentAsync()).EndsWith($" · {its.GetProperty("short").GetString()}");
                await Assert.That(await off.GetAttributeAsync("title")).IsEqualTo(its.GetProperty("misfit").GetString());
            }
            await Assert.That(page.Errors).IsEmpty();
            return;
        }
        Assert.Fail($"None of {string.Join(", ", tried)} refused {template}.");
    }

    /// <summary>
    ///     An appearance after the song's key lifts: your own chords' preview names them in the lifted key, as the server names
    ///     each degree there, the same key the templates' chords are named in.
    /// </summary>
    [Test]
    public async Task YourOwnChordsAfterALift_AreNamedInTheLiftedKey()
    {
        string[] keys = ["C", "C♯", "D", "E♭", "E", "F", "F♯", "G", "A♭", "A", "B♭", "B"];
        await using var page = await SongPage.Open(site);
        // a column whose tonic is not its key's, the song's and its section's: one after a lift
        static int Lifted(JsonElement answer)
        {
            var (view, key) = (answer.GetProperty("view"), answer.GetProperty("report").GetProperty("key").GetProperty("value").GetInt32());
            return Enumerable.Range(0, view.GetProperty("form").GetProperty("sectionIds").GetArrayLength()).FirstOrDefault(c =>
                IsOwn(view, c) && Fitting(view, c).Length > 0
                && Offers(view, c).GetProperty("tonic").GetInt32() != ((key + (int)Appearance(view, c).GetProperty("values").GetProperty("section.key").GetProperty("used").GetProperty("value").GetDouble()) % 12 + 12) % 12, -1);
        }
        var answer = await OpenMapAnswered(page, x => Lifted(x) >= 0, "preset:rock");
        var view = answer.GetProperty("view");
        var column = Lifted(answer);
        var tonic = Offers(view, column).GetProperty("tonic").GetInt32();
        var names = Offers(view, column).GetProperty("degrees").EnumerateArray().Select(x => (Numeral: x.GetProperty("numeral").GetString()!, Chord: x.GetProperty("chord").GetString()!)).ToArray();
        await Assert.That(names[0].Chord).StartsWith(keys[tonic]);
        await Unfold(page, column, isThis: Columns(view, Section(view, column)).Length > 1);
        var row = Row(page, "progression");
        await row.Locator("select").SelectOptionAsync("own");
        await row.Locator(".map-chords-field").FillAsync("1 2 3 4 5 6 7");
        await Assert.That(await row.Locator(".map-chords-shown").TextContentAsync())
            .StartsWith($"{string.Join("–", names.Select(x => x.Numeral))} ({string.Join("–", names.Select(x => x.Chord))})");
        // a template's chords, named in the same key: each its root one of the degrees' there
        var (template, chords) = Fitting(view, column)[0];
        await Assert.That(await row.Locator($"select option[value='{template}']").TextContentAsync()).StartsWith($"{chords}, ");
        var roots = names.Select(x => System.Text.RegularExpressions.Regex.Match(x.Chord, "^[A-G][♯♭]?").Value).ToHashSet();
        foreach (var chord in chords.Split('–')) await Assert.That(roots).Contains(System.Text.RegularExpressions.Regex.Match(chord, "^[A-G][♯♭]?").Value);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     A section's chords as one value at an address: your own chords set for every appearance, a template set at one, which
    ///     they beat there, both rows saying so; and the song's own set for every appearance taking your own chords' place there.
    /// </summary>
    [Test]
    public async Task ATemplateAtThis_UnderYourOwnChordsAtEvery_IsBeaten_AndSaysSo()
    {
        static int Repeated(JsonElement x) => Enumerable.Range(0, x.GetProperty("form").GetProperty("sectionIds").GetArrayLength())
            .FirstOrDefault(c => c == OwnColumnOf(x, Section(x, c)) && Columns(x, Section(x, c)).Length > 1 && Fitting(x, Columns(x, Section(x, c))[1]).Length > 0, -1);
        await using var page = await SongPage.Open(site);
        var view = (await OpenMap(page, x => Repeated(x) >= 0, "preset:rock")).GetProperty("view");
        var section = Section(view, Repeated(view));
        var columns = Columns(view, section);
        var role = SongPage.RoleWord(Appearance(view, columns[0]));
        var at = Appearance(view, columns[1]);
        var appearance = $"{at.GetProperty("ordinal").GetInt32()}/{at.GetProperty("copy").GetInt32()}";

        await Unfold(page, columns[0]);
        var degrees = string.Join(' ', Other(Chords(view, columns[0], "used")));
        var (request, _) = await SetOwn(page, degrees);
        var chords = $"{section} section.chords {degrees} - -";
        await Assert.That(Sets(request)).IsEquivalentTo([chords]);

        await Unfold(page, columns[1], isThis: true);
        var template = Fitting(view, columns[1])[0].Option;
        (request, _) = await Asked(page, () => Row(page, "progression").Locator("select").SelectOptionAsync(template));
        await Assert.That(Sets(request)).IsEquivalentTo([chords, $"{section} progression {template} - {appearance}"]);
        // this appearance's own template, its box ticked, said as its override set aside by your own chords
        var state = await Row(page, "progression").Locator(".map-set-state").TextContentAsync();
        await Assert.That(await Row(page, "progression").Locator(".map-set-box").IsCheckedAsync()).IsTrue();
        await Assert.That(state).Matches($@"^.+, overridden, this {role} only · the chords you typed for every {role} play instead of this template$");
        await Assert.That(await Row(page, "progression").Locator(".map-set-popover .map-set-chose").TextContentAsync()).StartsWith("The song chose ");
        await Assert.That(await Row(page, "progression").Locator("select").InputValueAsync()).IsEqualTo("own");

        await page.Page.Locator(".map-reach-option[data-reach='every']").ClickAsync();
        await Assert.That(await Row(page, "progression").Locator(".map-set-state").TextContentAsync()).Contains("play instead of the template set for ");
        // the song's own for every appearance, in place of your own chords there, the template at the one kept
        (request, _) = await Asked(page, () => Row(page, "progression").Locator("select").SelectOptionAsync("drawn"));
        await Assert.That(Sets(request)).IsEquivalentTo([$"{section} progression drawn - -", $"{section} progression {template} - {appearance}"]);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The song's first section's mode, the song's: its control off, its row pointing to the song's mode, which its link selects.</summary>
    [Test]
    public async Task TheFirstSectionsModeRow_PointsToTheSongsMode()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page, _ => true);
        await Unfold(page, 0);
        var note = Row(page, "section.mode").Locator(".map-song-value");
        await Assert.That(await note.TextContentAsync()).IsEqualTo("Plays in the song's mode: set it at the song");
        await Assert.That(await Row(page, "section.mode").Locator("select").IsDisabledAsync()).IsTrue();
        await note.Locator(".map-song-value-link").ClickAsync();
        await page.Until(() => page.Page.EvaluateAsync<bool>("() => document.activeElement?.dataset.focusKey === 'value:mode'"), "the song's mode focused");
        await Assert.That(page.Errors).IsEmpty();
    }
}
