using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Rmg.Tests.Page.CursorTest;

namespace Rmg.Tests.Page;

/// <summary>
///     The value lanes under the grid (daw §4, step D1), read-only: a lane for a decision the editor can change along the
///     song, a segment an appearance, the song's lanes first and then each part's; the few that change least often, at least
///     once, by what the song drew, and every one you overrode, shown unless you say otherwise in Lanes ▾, whose choice is
///     kept in this browser; a run's ticks, the dotted line where none was decided or the part rests, ● and ! marks, a long
///     word cut whole in the title; one stop of Tab's, a grid of its own, its arrows and ↑ into the grid's last row; a
///     click putting the cursor; the playhead across it; none on a phone. And how many lanes a song shows (lanes.js
///     DEFAULT_LANES), measured on 64 served songs.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class LanesTest(Site site)
{
    /// <summary>
    ///     A song whose pad changes its instrument once, among the rarest changes of its song, so that the default shows it
    ///     (the report's songs, 21 December 2026).
    /// </summary>
    private const string RareInstrument = "lanes55";

    /// <summary>The entries the value lanes leave out (lanes.js NOT_LANES, isLaneEntry): the chords' own, and those a playing lane names as its value entry, the tempo's and the levels'.</summary>
    private static readonly string[] NotLanes = ["progression", "section.chords", "harmonicRhythm", "section.tempo", "levels"];

    /// <summary>The grid's parts in its order (map.js ROW_PARTS), of which a song's are those that play in it.</summary>
    private static readonly string[] RowParts = ["melody", "chords", "bass", "pad", "counterMelody", "drum", "riff", "riffTwin", "rhythm", "solo"];

    /// <summary>How many lanes a song shows unless you say otherwise, as lanes.js says (DEFAULT_LANES).</summary>
    private static int DefaultLanes() => int.Parse(Regex.Match(File.ReadAllText(Path.Combine(Site.Root().FullName, "Rmg.WebApi", "Client", "lanes.js")), @"export const DEFAULT_LANES = (\d+);").Groups[1].Value);

    private const string LanesKey = "rmg.map.lanes";

    private static ILocator Lanes(SongPage page) => page.Page.Locator(".map-value-lanes");

    /// <summary>A lane of the lanes grid by its key, a value lane's or a playing lane's.</summary>
    private static ILocator Lane(SongPage page, string key) => page.Page.Locator($".map-value-lanes [role=row][data-key='{key}']");

    private static ILocator Segment(SongPage page, string key, int column) => Lane(page, key).Locator($"[role=gridcell][data-column='{column}']");

    private static ILocator Button(SongPage page) => page.Page.Locator(".map-lanes-button");

    private static ILocator Menu(SongPage page) => page.Page.GetByRole(AriaRole.Dialog, new() { Name = "Choose lanes", Exact = true });

    private static ILocator Tick(SongPage page, string key) => Menu(page).Locator($"input[type=checkbox][value='{key}']");

    private static Task<string[]> Shown(SongPage page) => page.Page.Locator(".map-value-lane").EvaluateAllAsync<string[]>("xs => xs.map(x => x.dataset.key)");

    private static async Task<JsonElement> Kept(SongPage page) => JsonDocument.Parse(await page.Page.EvaluateAsync<string>($"() => localStorage.getItem('{LanesKey}')")).RootElement.Clone();

    private static string[] Keys(JsonElement kept, string set) => kept.GetProperty(set).EnumerateArray().Select(x => x.GetString()!).ToArray();

    /// <summary>A script that keeps a choice of lanes before the page's first load alone, so that a reload reads what the page kept since.</summary>
    private static string KeepFirst(string kept) =>
        $"if (!sessionStorage.getItem('kept')) {{ sessionStorage.setItem('kept', '1'); localStorage.setItem('{LanesKey}', {JsonSerializer.Serialize(kept)}); }}";

    /// <summary>The entries the server serves (/api/songs/options).</summary>
    private static async Task<JsonElement> Entries(SongPage page) =>
        (await (await page.Page.APIRequest.GetAsync("api/songs/options")).JsonAsync())!.Value.GetProperty("sectionValues").Clone();

    /// <summary>The playing lanes' entries as the server serves them (the options' lanes), whose value entries have no value lane.</summary>
    private static async Task<JsonElement> ServedLanes(SongPage page) =>
        (await (await page.Page.APIRequest.GetAsync("api/songs/options")).JsonAsync())!.Value.GetProperty("lanes").Clone();

    /// <summary>A view key's entry: the entry of its name, or of its name before its last dot, with the option after it.</summary>
    private static (JsonElement Entry, string? Option) EntryOf(JsonElement entries, string key)
    {
        foreach (var entry in entries.EnumerateArray())
            if (entry.GetProperty("name").GetString() == key)
                return (entry, null);
        var at = key.LastIndexOf('.');
        return (entries.EnumerateArray().Single(x => x.GetProperty("name").GetString() == key[..at]), key[(at + 1)..]);
    }

    /// <summary>The part a lane is of, null for the song's: who plays' and a device's whose options are parts by its option, another's by its entry's part.</summary>
    private static string? PartOf(JsonElement entries, string key)
    {
        var (entry, option) = EntryOf(entries, key);
        if (entry.GetProperty("name").GetString() == "section.plays" || entry.GetProperty("optionsAre").GetString() == "parts") return option;
        return entry.GetProperty("part").GetString();
    }

    /// <summary>
    ///     A lane's value in an appearance, its option and value as text, null where it has none or its part rests there: by the
    ///     part's notes as it plays, by who plays as the song drew it for what it drew; who plays' own lanes, whose value is the
    ///     playing itself, never resting.
    /// </summary>
    private static string? ValueAt(JsonElement appearance, string key, string? part, string which)
    {
        var hasValues = appearance.TryGetProperty("values", out var values) && values.ValueKind == JsonValueKind.Object;
        if (part is not null && !key.StartsWith("section.plays."))
        {
            var plays = which == "drawn" && hasValues && values.TryGetProperty($"section.plays.{part}", out var drawn)
                ? drawn.GetProperty("drawn").GetProperty("value").GetDouble() > 0
                : appearance.GetProperty("plays").EnumerateArray().Any(x => x.GetString() == part);
            if (!plays) return null;
        }

        if (hasValues && values.TryGetProperty(key, out var value))
            return value.GetProperty(which).GetRawText();
        return appearance.TryGetProperty("chosen", out var chosen) && chosen.ValueKind == JsonValueKind.Object && chosen.TryGetProperty(key, out var option) ? option.GetString() : null;
    }

    /// <summary>The song's order, its appearances but its tail's, which is its ending.</summary>
    private static JsonElement[] Order(JsonElement view) => view.GetProperty("appearances").EnumerateArray().Take(view.GetProperty("form").GetProperty("sectionIds").GetArrayLength()).ToArray();

    /// <summary>Where a lane changes along the song's order, by what the song drew: each appearance whose value differs from the nearest before it that has one.</summary>
    private static int[] ChangesAt(JsonElement view, string key, string? part)
    {
        var values = Order(view).Select((x, i) => (Value: ValueAt(x, key, part, "drawn"), i)).Where(x => x.Value is not null).ToArray();
        return values.Zip(values.Skip(1)).Where(x => x.First.Value != x.Second.Value).Select(x => x.Second.i).ToArray();
    }

    /// <summary>How many times a lane changes along the song's order, by what the song drew (ChangesAt).</summary>
    private static int Changes(JsonElement view, string key, string? part) => ChangesAt(view, key, part).Length;

    /// <summary>Every lane's key the view has a value of, by the entries: none the lanes leave out, nor a rhythm setting.</summary>
    private static string[] LaneKeys(JsonElement view, JsonElement entries) => Order(view)
        .SelectMany(x => new[] { "values", "chosen" }.SelectMany(p => x.TryGetProperty(p, out var o) && o.ValueKind == JsonValueKind.Object ? o.EnumerateObject().Select(y => y.Name) : []))
        .Distinct()
        .Where(key => EntryOf(entries, key).Entry.GetProperty("name").GetString() is var name && !NotLanes.Contains(name) && !name!.StartsWith("rhythm."))
        .ToArray();

    /// <summary>An edited link's fragment, of these sets, as the page writes it (app.js encodeEdits).</summary>
    private static string Edits(params JsonObject[] sets) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(new JsonObject { ["sets"] = new JsonArray([..sets]) }.ToJsonString())).Replace('+', '-').Replace('/', '_').TrimEnd('=');

    private static string RoleOf(JsonElement view, long section) => view.GetProperty("form").GetProperty("roles").GetProperty(section.ToString()).GetString()!;

    /// <summary>The editing view of a song at <paramref name="path" /> opened in a page of its own, its lanes shown, <paramref name="script" /> run before the page's own.</summary>
    private static async Task<SongPage> OpenSong(Site site, string path, string? script = null)
    {
        var page = await SongPage.Open(site, path, script: script);
        await page.Page.SetViewportSizeAsync(1280, 720);
        await page.FirstSong();
        if (!await page.Page.Locator(".map").IsVisibleAsync())
        {
            await page.Until(() => page.Page.Locator("#map").IsVisibleAsync(), "the map offered");
            await page.Page.Locator("#map").ClickAsync();
        }

        await LanesShown(page);
        return page;
    }

    /// <summary>Until the map shows a song's sections and its lanes.</summary>
    private static async Task LanesShown(SongPage page)
    {
        await page.Until(async () => await page.Page.Locator(".map-block").CountAsync() > 0, "the map showing the song's sections", 30);
        await page.Until(async () => await Button(page).GetAttributeAsync("aria-label") is { } label && label.StartsWith("Lanes, "), "the lanes shown", 30);
    }

    [Test]
    public async Task TheDefault_ShowsALaneOfEachPart_AndTheRarestChanges_NoneMovingEverySection()
    {
        var (page, view) = await Open(site);
        await using var _page = page;
        var entries = await Entries(page);
        var changes = LaneKeys(view, entries).ToDictionary(x => x, x => Changes(view, x, PartOf(entries, x)));
        var shown = await Shown(page);
        await Assert.That(shown).IsNotEmpty();

        // beside the sections' key and mode the N lanes, each part that plays in the song having one of them
        string[] sections = ["section.key", "section.mode"];
        var parts = RowParts.Where(x => view.GetProperty("appearances").EnumerateArray().Any(a => a.GetProperty("plays").EnumerateArray().Any(y => y.GetString() == x))).ToArray();
        await Assert.That(shown).Contains("section.key").And.Contains("section.mode");
        await Assert.That(shown.Except(sections).Count()).IsBetween(DefaultLanes() - sections.Length, DefaultLanes());
        foreach (var part in parts) await Assert.That(shown.Any(x => PartOf(entries, x) == part)).IsTrue().Because(part);

        // each of them changing, or its part's one lane, its instrument
        foreach (var key in shown.Except(sections).Where(x => changes[x] == 0))
        {
            await Assert.That(key).StartsWith("section.instrument.");
            await Assert.That(shown.Count(x => PartOf(entries, x) == PartOf(entries, key))).IsEqualTo(1);
        }

        // the energy moves every section, and the meter is one value throughout (a key with one value)
        var energies = Order(view).Count(x => ValueAt(x, "section.energy", null, "drawn") is not null);
        await Assert.That(changes["section.energy"]).IsGreaterThanOrEqualTo(energies - 2).Because("the energy moving nearly every section");
        await Assert.That(changes["section.meter"]).IsEqualTo(0);
        await Assert.That(shown).DoesNotContain("section.energy");
        await Assert.That(shown).DoesNotContain("section.meter");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AnOverriddenKey_IsShown_ItsMarks_BoxedForOneAppearance_AndPlayedOtherwiseMarked()
    {
        JsonElement view;
        var (first, firstView) = await Open(site);
        await using (first) view = firstView;
        var appearances = view.GetProperty("appearances").EnumerateArray().ToArray();
        var (s0, s1) = (appearances[0].GetProperty("section").GetInt64(), appearances.First(x => x.GetProperty("section").GetInt64() != appearances[0].GetProperty("section").GetInt64()).GetProperty("section").GetInt64());
        var boxed = Array.FindIndex(appearances, x => x.GetProperty("section").GetInt64() == s1);
        await Assert.That(Order(view).Select(x => ValueAt(x, "section.timeFeel", null, "drawn")).Distinct().Count()).IsEqualTo(1).Because("the drums' time one value throughout");
        // the drums' time set in every appearance of the first section, and in the first of the second alone; and the first
        // section's mode, which plays the song's, as the first section's mode is the song's
        var mode = ValueAt(appearances[0], "section.mode", null, "drawn")!.Contains("\"major\"") ? "dorian" : "major";
        var edits = Edits(
            new JsonObject { ["section"] = s0, ["choice"] = "section.mode", ["option"] = mode, ["value"] = null, ["role"] = RoleOf(view, s0) },
            new JsonObject { ["section"] = s0, ["choice"] = "section.timeFeel", ["option"] = "half", ["value"] = null, ["role"] = RoleOf(view, s0) },
            new JsonObject
            {
                ["section"] = s1, ["choice"] = "section.timeFeel", ["option"] = "double", ["value"] = null, ["role"] = RoleOf(view, s1),
                ["appearance"] = new JsonObject { ["ordinal"] = appearances[boxed].GetProperty("ordinal").GetInt32(), ["copy"] = appearances[boxed].GetProperty("copy").GetInt32() }
            });
        await using var page = await OpenSong(site, $"{LongSong}#edits={edits}", KeepFirst("""{"shown":["section.mode"],"hidden":[],"heights":{}}"""));
        await page.Until(() => Lane(page, "section.timeFeel").IsVisibleAsync(), "the overridden key shown", 30);

        for (var c = 0; c < Order(view).Length; c++)
        {
            var segment = Segment(page, "section.timeFeel", c);
            var section = appearances[c].GetProperty("section").GetInt64();
            var isSet = section == s0 || c == boxed;
            await Assert.That(await segment.Locator(".map-set-badge").CountAsync()).IsEqualTo(isSet ? 1 : 0).Because($"column {c}");
            if (isSet) await Assert.That(await segment.GetAttributeAsync("aria-label")).Contains(", overridden");
            await Assert.That(await segment.Locator(".map-set-badge.is-boxed").CountAsync()).IsEqualTo(c == boxed ? 1 : 0).Because($"column {c}");
        }

        // the first section's mode set, and played as the song's: ● and !
        var played = Segment(page, "section.mode", 0);
        await Assert.That(await played.Locator(".map-set-badge").CountAsync()).IsEqualTo(1);
        await Assert.That(await played.Locator(".map-value-otherwise").TextContentAsync()).IsEqualTo("!");
        await Assert.That(await played.GetAttributeAsync("aria-label")).EndsWith(", overridden, played otherwise");
        // and where nothing is set, neither
        var unset = Array.FindIndex(appearances, x => x.GetProperty("section").GetInt64() != s0);
        await Assert.That(await Segment(page, "section.mode", unset).Locator(".map-set-badge, .map-value-otherwise").CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TickedAndUnticked_AreKeptInThisBrowser_AndAnotherSongsRareInstrumentChangeStillShows()
    {
        await using var page = await OpenSong(site, LongSong);
        var before = await Shown(page);
        await Assert.That(before).DoesNotContain("section.meter");
        var unticked = before[0];
        await Button(page).ClickAsync();
        await Tick(page, "section.meter").CheckAsync();
        await page.Until(() => Lane(page, "section.meter").IsVisibleAsync(), "the meter's lane shown");
        await Tick(page, unticked).UncheckAsync();
        await page.Until(async () => await Lane(page, unticked).CountAsync() == 0, "the unticked lane hidden");
        var kept = await Kept(page);
        await Assert.That(Keys(kept, "shown")).IsEquivalentTo(new[] { "section.meter" });
        await Assert.That(Keys(kept, "hidden")).IsEquivalentTo(new[] { unticked });

        // as kept across a reload
        await page.Page.ReloadAsync();
        await page.FirstSong();
        await LanesShown(page);
        await page.Until(async () => (await Shown(page)).Contains("section.meter"), "the meter's lane shown again", 30);
        await Assert.That(await Shown(page)).IsEquivalentTo(before.Where(x => x != unticked).Append("section.meter"));

        // and another song's rarest change, its pad's instrument, still shown beside the key ticked
        await page.Page.GotoAsync($"?song={RareInstrument}#edit");
        await page.FirstSong();
        await LanesShown(page);
        await page.Until(async () => (await Shown(page)).Contains("section.meter"), "the other song's lanes shown", 30);
        await Assert.That(await Shown(page)).Contains("section.instrument.pad");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AnUnknownKeyKept_IsDropped_AndAHeightOutOfBounds()
    {
        await using var page = await OpenSong(site, LongSong,
            KeepFirst("""{"shown":["section.meter","no.such.lane"],"hidden":["section.mode","section.tempo","section.nothing"],"heights":{"section.meter":500,"texture":60,"nothing":60,"lane:tempo":60,"lane:fade":500,"lane:nothing":60}}"""));
        await page.Until(() => Lane(page, "section.meter").IsVisibleAsync(), "the meter's lane shown");
        var kept = await Kept(page);
        await Assert.That(Keys(kept, "shown")).IsEquivalentTo(new[] { "section.meter" });
        // the section's tempo no value lane, its lane the playing Tempo
        await Assert.That(Keys(kept, "hidden")).IsEquivalentTo(new[] { "section.mode" });
        // a height a playing lane's alone, a value lane's fixed, and within 40 and 200 pixels
        await Assert.That(kept.GetProperty("heights").EnumerateObject().Select(x => (x.Name, x.Value.GetInt32())).ToArray()).IsEquivalentTo(new[] { ("lane:tempo", 60) });
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AMalformedChoiceKept_IsReplacedByNone_AndSaidOnceInTheConsole()
    {
        var warnings = new List<string>();
        var page = await SongPage.Open(site, $"{LongSong}#edit", script: KeepFirst("[1, 2]"), prepare: context =>
        {
            context.Console += (_, message) =>
            {
                if (message.Type == "warning" && message.Text.Contains("lanes kept")) lock (warnings) warnings.Add(message.Text);
            };
            return Task.CompletedTask;
        });
        await using var _page = page;
        await page.Until(async () => await page.Page.Locator(".map-value-lane").CountAsync() > 0, "the lanes shown", 30);
        await page.Until(() => Task.FromResult(warnings.Count > 0), "the console told");
        var kept = await Kept(page);
        await Assert.That(Keys(kept, "shown")).IsEmpty();
        await Assert.That(Keys(kept, "hidden")).IsEmpty();
        await page.Page.ReloadAsync();
        await page.Until(async () => await page.Page.Locator(".map-value-lane").CountAsync() > 0, "the lanes shown again", 30);
        await Assert.That(warnings.Count).IsEqualTo(1);
        await Assert.That(warnings[0]).Contains("[1, 2]");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task LanesMenu_ByKeyboard_ItsFilter_ShowAllThatChange_HideAll_AndEscape()
    {
        var (page, view) = await Open(site);
        await using var _page = page;
        var entries = await Entries(page);
        var changing = LaneKeys(view, entries).Where(x => Changes(view, x, PartOf(entries, x)) > 0).ToArray();
        var button = Button(page);
        // after the song bar's chips, before the ruler, saying how many of the song's lanes change
        await page.Page.Locator(".map-song-bar button").Last.FocusAsync();
        await page.Page.Locator(".map-song-bar button").Last.PressAsync("Tab");
        await Assert.That(await page.Page.EvaluateAsync<bool>("() => document.activeElement === document.querySelector('.map-lanes-button')")).IsTrue();
        await Assert.That(await button.TextContentAsync()).IsEqualTo($"Lanes ▾ {changing.Length} change");
        await Assert.That(await button.GetAttributeAsync("aria-label")).IsEqualTo($"Lanes, {changing.Length} change");
        await Assert.That(await button.GetAttributeAsync("aria-haspopup")).IsEqualTo("dialog");
        await Assert.That(await button.GetAttributeAsync("aria-expanded")).IsEqualTo("false");
        await Assert.That(await page.Page.Locator($"#{await button.GetAttributeAsync("aria-describedby")}").TextContentAsync()).IsEqualTo("Choose lanes");

        // Enter opens it, its filter focused; each lane that changes says how many times
        await button.PressAsync("Enter");
        await page.Until(() => Menu(page).IsVisibleAsync(), "the list open");
        await Assert.That(await button.GetAttributeAsync("aria-expanded")).IsEqualTo("true");
        await Assert.That(await page.Page.EvaluateAsync<string>("() => document.activeElement.getAttribute('aria-label')")).IsEqualTo("Filter lanes");
        var energy = Changes(view, "section.energy", null);
        await Assert.That(await Menu(page).GetByRole(AriaRole.Group, new() { Name = "Song", Exact = true }).Locator(".map-lanes-item", new() { Has = page.Page.Locator("input[value='section.energy']") }).TextContentAsync())
            .IsEqualTo($"Energychanges {energy} times");
        var filter = Menu(page).GetByRole(AriaRole.Searchbox, new() { Name = "Filter lanes" });
        await filter.PressSequentiallyAsync("song › values › mod");
        await page.Until(async () => await Menu(page).Locator(".map-lanes-item:visible").CountAsync() == 1, "the filter showing the mode alone");
        await Assert.That(await Tick(page, "section.mode").IsVisibleAsync()).IsTrue();
        await Assert.That(await Menu(page).Locator(".map-lanes-group:visible").CountAsync()).IsEqualTo(1);
        await filter.FillAsync("");
        await page.Until(async () => await Menu(page).Locator(".map-lanes-item:visible").CountAsync() > 1, "the filter showing every lane");

        // Show all that change, then Hide all, by the keyboard
        // beside those the song opened with
        var all = changing.Union(await Shown(page)).ToArray();
        await filter.PressAsync("Tab");
        await Assert.That(await page.Page.EvaluateAsync<string>("() => document.activeElement.textContent")).IsEqualTo("Show all that change");
        await page.Page.Locator(".map-lanes-show").PressAsync("Enter");
        await page.Until(async () => (await Shown(page)).Length == all.Length, "every lane that changes shown");
        await Assert.That(await Shown(page)).IsEquivalentTo(all);
        foreach (var key in changing) await Assert.That(await Tick(page, key).IsCheckedAsync()).IsTrue().Because(key);
        await page.Page.Locator(".map-lanes-show").PressAsync("Tab");
        await Assert.That(await page.Page.EvaluateAsync<string>("() => document.activeElement.textContent")).IsEqualTo("Hide all");
        await page.Page.Locator(".map-lanes-hide").PressAsync("Enter");
        await page.Until(async () => await page.Page.Locator(".map-value-lane").CountAsync() == 0, "every lane hidden");
        await Assert.That(await page.Page.Locator(".map-value-lanes:visible").CountAsync()).IsEqualTo(0);

        // Escape closes it, focus back on Lanes ▾
        await page.Page.Locator(".map-lanes-hide").PressAsync("Escape");
        await page.Until(async () => !await Menu(page).IsVisibleAsync(), "the list closed");
        await Assert.That(await button.GetAttributeAsync("aria-expanded")).IsEqualTo("false");
        await Assert.That(await page.Page.EvaluateAsync<bool>("() => document.activeElement === document.querySelector('.map-lanes-button')")).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task LanesMenu_ShiftTabFromItsFilter_ReachesLanes_TabBack_AndFocusLeavingClosesIt()
    {
        await using var page = await OpenSong(site, LongSong);
        var button = Button(page);
        await button.PressAsync("Enter");
        await page.Until(() => Menu(page).IsVisibleAsync(), "the list open");
        var filter = Menu(page).GetByRole(AriaRole.Searchbox, new() { Name = "Filter lanes" });
        await Assert.That(await filter.EvaluateAsync<bool>("x => x === document.activeElement")).IsTrue();

        // Shift+Tab from the filter to Lanes ▾, the list still open; Tab back into its filter
        await filter.PressAsync("Shift+Tab");
        await Assert.That(await button.EvaluateAsync<bool>("x => x === document.activeElement")).IsTrue();
        await Assert.That(await Menu(page).IsVisibleAsync()).IsTrue();
        await Assert.That(await button.GetAttributeAsync("aria-expanded")).IsEqualTo("true");
        await button.PressAsync("Tab");
        await Assert.That(await filter.EvaluateAsync<bool>("x => x === document.activeElement")).IsTrue();

        // focus leaving the list for the ruler closes it
        await page.Page.Locator(".map-ruler-track").FocusAsync();
        await page.Until(async () => !await Menu(page).IsVisibleAsync(), "the list closed");
        await Assert.That(await button.GetAttributeAsync("aria-expanded")).IsEqualTo("false");

        // and from Lanes ▾ itself, opened by a click
        await button.ClickAsync();
        await page.Until(() => Menu(page).IsVisibleAsync(), "the list open again");
        await filter.PressAsync("Shift+Tab");
        await button.PressAsync("Shift+Tab");
        await page.Until(async () => !await Menu(page).IsVisibleAsync(), "the list closed again");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task APoolsRun_IsWordedWhereItChanges_ATickAtEachOtherSegment_AndDottedWhereUndecidedOrResting()
    {
        // the counter-melody's feel, which rests in some sections, and the colour's, which the song decides in some alone
        var (page, view) = await Open(site, script: KeepFirst("""{"shown":["feel.counterMelody","feel.colour","feel.melody"],"hidden":[],"heights":{}}"""));
        await using var _page = page;
        var appearances = view.GetProperty("appearances").EnumerateArray().ToArray();
        var order = Order(view).Length;
        var (rests, undecided) = (0, 0);
        foreach (var (key, part) in new[] { ("feel.counterMelody", "counterMelody"), ("feel.colour", "drum"), ("feel.melody", "melody") })
        {
            await page.Until(() => Lane(page, key).IsVisibleAsync(), $"{key}'s lane shown");
            string? before = null;
            // the intro's cell and the ending's, the song's tail in it, blank
            foreach (var edge in new[] { -1, order })
            {
                await Assert.That((await Segment(page, key, edge).GetAttributeAsync("class"))!.Split(' ')).Contains("is-blank").Because($"{key} at {edge}");
                await Assert.That(await Segment(page, key, edge).GetAttributeAsync("aria-label")).EndsWith(": no value");
            }

            await Assert.That(await Lane(page, key).Locator("[role=gridcell]").CountAsync()).IsEqualTo(order + 2);
            var isAfterEmpty = false;
            for (var c = 0; c < order; c++)
            {
                var segment = Segment(page, key, c);
                var classes = (await segment.GetAttributeAsync("class"))!.Split(' ');
                var label = (await segment.GetAttributeAsync("aria-label"))!;

                var value = ValueAt(appearances[c], key, part, "used");
                var plays = appearances[c].GetProperty("plays").EnumerateArray().Any(x => x.GetString() == part);
                if (value is null)
                {
                    await Assert.That(classes).Contains("is-empty").Because($"{key} at {c}");
                    await Assert.That(await segment.EvaluateAsync<string>("x => getComputedStyle(x, '::after').borderTopStyle")).IsEqualTo("dotted");
                    await Assert.That(label).EndsWith(plays ? ": no value" : ": rests");
                    if (plays) undecided++;
                    else rests++;
                    // its words written again after it
                    isAfterEmpty = true;
                    continue;
                }

                var isChange = before is null || before != value;
                await Assert.That(classes).Contains(isChange ? "is-change" : "is-run").Because($"{key} at {c}");
                await Assert.That(await segment.Locator(".map-value-word").CountAsync()).IsEqualTo(isChange || isAfterEmpty ? 1 : 0).Because($"{key} at {c}");
                isAfterEmpty = false;
                // a tick at its start, a change's solid, a run's faint
                var (width, alpha) = await TickOf(segment);
                await Assert.That(width).IsEqualTo("1px");
                if (isChange) await Assert.That(alpha).IsEqualTo(255).Because($"{key} at {c}");
                else await Assert.That(alpha).IsBetween(20, 128).Because($"{key} at {c}");
                before = value;
            }
        }

        await Assert.That(rests).IsGreaterThan(0);
        await Assert.That(undecided).IsGreaterThan(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A segment's tick at its start: its width, and its colour's opacity, 0 to 255, as a canvas paints it.</summary>
    private static async Task<(string Width, int Alpha)> TickOf(ILocator segment)
    {
        var tick = await segment.EvaluateAsync<JsonElement>("""
            x => {
                const style = getComputedStyle(x);
                const context = document.createElement("canvas").getContext("2d");
                context.fillStyle = style.borderLeftColor;
                context.fillRect(0, 0, 1, 1);
                return [style.borderLeftWidth, context.getImageData(0, 0, 1, 1).data[3]];
            }
            """);
        return (tick[0].GetString()!, tick[1].GetInt32());
    }

    [Test]
    public async Task ALongWord_IsCut_WholeInItsTitleAndName()
    {
        var (page, _) = await Open(site, script: "localStorage.setItem('rmg.map.scale', '4')");
        await using var _page = page;
        await Button(page).ClickAsync();
        await Menu(page).GetByRole(AriaRole.Button, new() { Name = "Show all that change" }).ClickAsync();
        await page.Page.Keyboard.PressAsync("Escape");
        var cut = await page.Page.Locator(".map-value-text").EvaluateAllAsync<string[][]>(
            "xs => xs.filter(x => x.scrollWidth > x.clientWidth).map(x => [x.textContent, x.closest('.map-value').title, x.closest('.map-value').getAttribute('aria-label'), getComputedStyle(x).textOverflow])");
        await Assert.That(cut).IsNotEmpty().Because("a word too long for its segment at 4 pixels a second");
        foreach (var x in cut)
        {
            await Assert.That(x[1].ToLowerInvariant()).Contains(x[0].ToLowerInvariant());
            await Assert.That(x[2].ToLowerInvariant()).Contains(x[0].ToLowerInvariant());
            await Assert.That(x[3]).IsEqualTo("ellipsis");
        }

        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheGridAndItsLanes_AreOneTabStop_TheirArrowsCrossingEachRowsLanes()
    {
        var (page, _) = await Open(site, script: KeepFirst("""{"shown":["section.mode","feel.melody","figure.chords","feel.chords"],"hidden":[],"heights":{}}"""));
        await using var _page = page;
        await page.Until(() => Lane(page, "feel.chords").IsVisibleAsync(), "the lanes chosen shown");
        var grid = page.Page.Locator(".map-grid");
        await Assert.That(await grid.Locator("[tabindex='0']").CountAsync()).IsEqualTo(1);

        // the grid's rows and their lanes in the order they are seen: down from the 2nd section's head through every one of them, and back up
        var column = page.Page.Locator(".map-head").Nth(1);
        await column.ClickAsync();
        var order = await page.Page.EvaluateAsync<string[]>(
            "() => [...document.querySelectorAll('.map-grid [role=row]')].map(x => x.dataset.key ?? x.querySelector('[role=rowheader]')?.dataset.part ?? 'heads')");
        await Assert.That(order.First()).IsEqualTo("heads");
        await Assert.That(Array.IndexOf(order, "section.mode")).IsBetween(1, Array.IndexOf(order, "melody") - 1);
        await Assert.That(Array.IndexOf(order, "feel.melody")).IsBetween(Array.IndexOf(order, "melody") + 1, Array.IndexOf(order, "chords") - 1);
        const string focused = "() => { const row = document.activeElement.closest('[role=row]'); return row.dataset.key ?? row.querySelector('[role=rowheader]')?.dataset.part ?? 'heads'; }";
        foreach (var (row, i) in order.Select((x, i) => (x, i)))
        {
            await Assert.That(await page.Page.EvaluateAsync<string>(focused)).IsEqualTo(row);
            await Assert.That(await grid.Locator("[tabindex='0']").CountAsync()).IsEqualTo(1);
            if (i < order.Length - 1) await page.Page.Keyboard.PressAsync("ArrowDown");
        }

        foreach (var row in order.Reverse())
        {
            await Assert.That(await page.Page.EvaluateAsync<string>(focused)).IsEqualTo(row);
            if (row != "heads") await page.Page.Keyboard.PressAsync("ArrowUp");
        }

        // Tab from a lane's segment out of the grid, and back to it
        var segment = Segment(page, "feel.melody", 1);
        await segment.FocusAsync();
        await segment.PressAsync("Tab");
        await Assert.That(await page.Page.EvaluateAsync<string>("() => document.activeElement.className")).IsEqualTo("map-zoom-out");
        await page.Page.Keyboard.PressAsync("Shift+Tab");
        await Assert.That(await segment.EvaluateAsync<bool>("x => x === document.activeElement")).IsTrue();

        // End to the ending's cell, Home to the intro's; I to the inspector; Escape to the corner
        await segment.PressAsync("End");
        await Assert.That(await page.Page.EvaluateAsync<string>("() => document.activeElement.dataset.place")).IsEqualTo("ending");
        await page.Page.Keyboard.PressAsync("Home");
        await Assert.That(await page.Page.EvaluateAsync<string>("() => document.activeElement.dataset.place")).IsEqualTo("intro");
        await page.Page.Keyboard.PressAsync("i");
        await Assert.That(await page.Page.EvaluateAsync<bool>("() => document.querySelector('.map-inspector').contains(document.activeElement)")).IsTrue();
        await segment.FocusAsync();
        await segment.PressAsync("Escape");
        await Assert.That(await page.Page.EvaluateAsync<bool>("() => document.activeElement === document.querySelector('.map-corner')")).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ARowsLanes_FoldAway_ByItsButtonAndV_KeptInThisBrowser_ChosenByItsOwnList()
    {
        var (page, _) = await Open(site, script: KeepFirst("""{"shown":["section.mode","feel.melody","feel.chords"],"hidden":[],"heights":{}}"""));
        await using var _page = page;
        await page.Until(() => Lane(page, "feel.melody").IsVisibleAsync(), "the lanes chosen shown");
        var head = page.Page.Locator(".map-row-head[data-part='melody']");
        var toggle = head.Locator(".map-lanes-toggle");
        await Assert.That(await toggle.GetAttributeAsync("aria-expanded")).IsEqualTo("true");

        // folded by its button, the row not selected by it, another part's lanes left; and so after a reload
        await toggle.ClickAsync();
        await Assert.That(await Lane(page, "feel.melody").CountAsync()).IsEqualTo(0);
        await Assert.That(await Lane(page, "feel.chords").CountAsync()).IsEqualTo(1);
        await Assert.That(await toggle.GetAttributeAsync("aria-expanded")).IsEqualTo("false");
        await Assert.That(await head.GetAttributeAsync("aria-selected")).IsNotEqualTo("true");
        await Assert.That(await page.Page.EvaluateAsync<string>("() => localStorage.getItem('rmg.map.lanes.folded')")).IsEqualTo("""["melody"]""");

        // V on a cell of the row opens them, and on a segment folds them, focus on the row's cell at the same appearance
        var cell = page.Page.Locator(".map-cell[data-part='melody']").Nth(1);
        await cell.ClickAsync();
        await cell.PressAsync("v");
        await Segment(page, "feel.melody", 1).PressAsync("v");
        await Assert.That(await Lane(page, "feel.melody").CountAsync()).IsEqualTo(0);
        await Assert.That(await cell.EvaluateAsync<bool>("x => x === document.activeElement")).IsTrue();

        // its list, the melody's lanes alone, one ticked opening them; Escape back to the cell the key was pressed on
        await cell.PressAsync("Shift+V");
        var list = page.Page.GetByRole(AriaRole.Dialog, new() { Name = "Choose melody lanes", Exact = true });
        var keys = await list.Locator("input[type=checkbox]").EvaluateAllAsync<string[]>("xs => xs.map(x => x.value)");
        await Assert.That(keys).Contains("feel.melody");
        await Assert.That(keys).DoesNotContain("feel.chords");
        await Assert.That(await list.Locator("input[value='feel.melody']").IsCheckedAsync()).IsTrue();
        var other = keys.First(x => x != "feel.melody");
        await list.Locator($"input[value='{other}']").CheckAsync();
        await Assert.That(await page.Page.Locator($".map-value-lanes[data-owner='melody'] [data-key='{other}']").CountAsync()).IsEqualTo(1);
        await Assert.That(await Lane(page, "feel.melody").CountAsync()).IsEqualTo(1);
        await page.Page.Keyboard.PressAsync("Escape");
        await Assert.That(await list.CountAsync()).IsEqualTo(0);
        await Assert.That(await cell.EvaluateAsync<bool>("x => x === document.activeElement")).IsTrue();

        // from a lane's cell too, drawn again by the tick: focus on the same cell again
        var segment = Segment(page, "feel.melody", 1);
        await segment.PressAsync("Shift+V");
        await list.Locator($"input[value='{other}']").UncheckAsync();
        await page.Page.Keyboard.PressAsync("Escape");
        await Assert.That(await segment.EvaluateAsync<bool>("x => x === document.activeElement")).IsTrue();

        // the sections' list, by the button in the corner, which a second press closes
        var picker = page.Page.Locator(".map-corner .map-lanes-pick");
        await picker.ClickAsync();
        list = page.Page.GetByRole(AriaRole.Dialog, new() { Name = "Choose song and section lanes", Exact = true });
        await Assert.That(await list.Locator("input[value='section.mode']").IsCheckedAsync()).IsTrue();
        await picker.ClickAsync();
        await Assert.That(await list.CountAsync()).IsEqualTo(0);

        // with none chosen there is nothing to fold: no button, and V opens the list
        await picker.ClickAsync();
        await list.Locator(".map-lanes-hide").ClickAsync();
        await page.Page.Keyboard.PressAsync("Escape");
        await Assert.That(await page.Page.Locator(".map-corner .map-lanes-toggle").IsVisibleAsync()).IsFalse();
        await page.Page.Locator(".map-corner").ClickAsync(new() { Position = new() { X = 20, Y = 8 } });
        await page.Page.Keyboard.PressAsync("v");
        await Assert.That(await list.CountAsync()).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ASegmentsName_IsItsLaneItsAppearanceAndItsValue()
    {
        var (page, view) = await Open(site, script: KeepFirst("""{"shown":["feel.melody","feel.counterMelody","section.mode"],"hidden":[],"heights":{}}"""));
        await using var _page = page;
        await page.Until(() => Lane(page, "section.mode").IsVisibleAsync(), "the mode's lane shown");
        var appearances = view.GetProperty("appearances").EnumerateArray().ToArray();
        var rests = Array.FindIndex(appearances, x => !x.GetProperty("plays").EnumerateArray().Any(y => y.GetString() == "counterMelody"));
        // "Melody's feel in the 2nd section: straight", by the lane's head and the column's
        var where = await page.Page.Locator(".map-head").Nth(1).GetAttributeAsync("aria-label");
        var lowered = char.ToLowerInvariant(where![0]) + where[1..];
        await Assert.That(await Lane(page, "feel.melody").GetByRole(AriaRole.Rowheader).GetAttributeAsync("aria-label")).IsEqualTo("Melody's feel");
        var melody = (await Segment(page, "feel.melody", 1).GetAttributeAsync("aria-label"))!;
        await Assert.That(Regex.IsMatch(melody, $"^Melody's feel in {Regex.Escape(lowered)}: [a-z].*$")).IsTrue().Because(melody);
        var mode = (await Segment(page, "section.mode", 1).GetAttributeAsync("aria-label"))!;
        await Assert.That(Regex.IsMatch(mode, $"^Mode in {Regex.Escape(lowered)}: [A-Z][a-z]+$")).IsTrue().Because(mode);
        var restsWhere = await page.Page.Locator(".map-head").Nth(rests).GetAttributeAsync("aria-label");
        await Assert.That(await Segment(page, "feel.counterMelody", rests).GetAttributeAsync("aria-label"))
            .IsEqualTo($"Counter-melody's feel in {char.ToLowerInvariant(restsWhere![0]) + restsWhere[1..]}: rests");
        // its title the same words, as a sentence
        await Assert.That(await Segment(page, "section.mode", 1).GetAttributeAsync("title")).IsEqualTo($"{await Segment(page, "section.mode", 1).GetAttributeAsync("aria-label")}. Click to choose it, or drag it over the sections beside it");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ThePlayhead_CrossesTheLanes()
    {
        var (page, _) = await Open(site);
        await using var _page = page;
        var boxes = await page.Page.EvaluateAsync<double[]>(
            "() => [document.querySelector('.map-lanes > .map-playhead'), document.querySelector('.map-value-lanes:not([hidden])')].map(x => x.getBoundingClientRect()).flatMap(r => [r.top, r.bottom, r.height])");
        await Assert.That(boxes[5]).IsGreaterThan(0);
        await Assert.That(boxes[0]).IsLessThanOrEqualTo(boxes[3]);
        await Assert.That(boxes[1]).IsGreaterThanOrEqualTo(boxes[4] - 0.5);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ASegmentClicked_PutsTheCursorAtItsAppearancesStart_AndFocusOnIt()
    {
        var (page, view) = await Open(site);
        await using var _page = page;
        var shown = await Shown(page);
        var appearances = view.GetProperty("appearances").EnumerateArray().ToArray();
        var column = Array.FindIndex(appearances, x => x.GetProperty("start").GetDouble() > 10);
        var start = appearances[column].GetProperty("start").GetDouble();
        var segment = Segment(page, shown[^1], column);
        await segment.ClickAsync();
        await page.Until(async () => Math.Abs(await Cursor(page) - start) < 0.02, "the cursor at the appearance's start");
        await page.Until(async () => Math.Abs(await Playhead(page) - start) < 0.05, "the playhead with it, stopped");
        await Assert.That(await segment.EvaluateAsync<bool>("x => x === document.activeElement")).IsTrue();
        await Assert.That(await page.Page.Locator(".map-grid [tabindex='0']").CountAsync()).IsEqualTo(1);
        await Assert.That(await IsPlaying(page)).IsFalse();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task OnAPhone_TheLanesAreHidden()
    {
        await using var page = await SongPage.Open(site, phone: true);
        await page.FirstSong();
        await page.Until(() => page.Page.Locator("#map").IsVisibleAsync(), "the map offered");
        await page.Page.Locator("#map").ClickAsync();
        await page.Until(async () => await page.Page.Locator(".map-block").CountAsync() > 0, "the map showing the song's sections");
        await Assert.That(await page.Page.Locator(".map-grid").IsVisibleAsync()).IsFalse();
        await Assert.That(await Button(page).IsVisibleAsync()).IsFalse();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    [Arguments("7Fq2")]
    [Arguments("lanes3")]
    [Arguments("lanes40")]
    public async Task WhereAnyKeyChanges_ALaneIsShown(string seed)
    {
        await using var page = await OpenSong(site, $"?song={seed}");
        var changing = int.Parse((await Button(page).GetAttributeAsync("aria-label"))!.Split(' ')[1]);
        await Assert.That(changing).IsGreaterThan(0);
        await Assert.That(await page.Page.Locator(".map-value-lane").CountAsync()).IsGreaterThan(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    // --- lanes.js on its own, and how many lanes a song shows -------------------------------------------------------------

    /// <summary>lanes.js imported alone, as a module of the page's, and <paramref name="script" /> run with it as `lanes`, given <paramref name="argument" />.</summary>
    private static async Task<T> WithLanes<T>(SongPage page, string script, object? argument = null) => await page.Page.EvaluateAsync<T>($$"""
        async ([source, argument]) => {
            const lanes = await import(URL.createObjectURL(new Blob([source], { type: "text/javascript" })));
            return ({{script}})(lanes, argument);
        }
        """, new object?[] { await File.ReadAllTextAsync(Path.Combine(Site.Root().FullName, "Rmg.WebApi", "Client", "lanes.js")), argument });

    [Test]
    public async Task APartRestingBetweenTwoDrawnInstruments_IsNoChange_AndAKeyWithOneValueIsNotShown()
    {
        await using var page = await SongPage.Open(site);
        var result = await WithLanes<int[]>(page, """
            (lanes) => {
                const value = (option) => ({ drawn: { option, value: null }, used: { option, value: null } });
                const appearances = [
                    { plays: ["bass"], values: { i: value("a"), k: value("x") } },
                    { plays: [], values: { i: value("b"), k: value("x") } },
                    { plays: ["bass"], values: { i: value("a"), k: value("x") } },
                    { plays: ["bass"], values: { i: value("c"), k: value("x") } },
                ];
                const lane = { key: "i", part: "bass", restsBy: "section.plays.bass", isOverridden: false };
                const constant = { key: "k", part: null, restsBy: null, isOverridden: false };
                const shown = lanes.defaultLanes(appearances, [constant, lane], 8);
                return [lanes.changesOf(appearances.slice(0, 3), lane, "drawn"), lanes.changesOf(appearances, lane, "drawn"), lanes.changesOf(appearances, constant, "drawn"), shown.has("k") ? 1 : 0, shown.has("i") ? 1 : 0,
                    lanes.defaultLanes(appearances, [{ ...constant, isOverridden: true }], 8).has("k") ? 1 : 0];
            }
            """);
        // resting between two of the same instrument no change; the change after it one
        await Assert.That(result).IsEquivalentTo(new[] { 0, 1, 0, 0, 1, 1 });
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task WhoPlaysOwnLane_NeverRests_AndWhatTheSongDrew_ReadsWhoPlaysAsDrawn()
    {
        await using var page = await SongPage.Open(site);
        var result = await WithLanes<int[]>(page, """
            (lanes) => {
                const value = (option, value, used = value) => ({ drawn: { option, value }, used: { option, value: used } });
                // the bass drawn to play everywhere, set to rest in the second appearance, where it has no notes
                const appearances = [
                    { plays: ["bass"], values: { "section.plays.bass": value("bass", 1), "feel.bass": value("a", null) } },
                    { plays: [], values: { "section.plays.bass": value("bass", 1, 0), "feel.bass": value("b", null) } },
                    { plays: ["bass"], values: { "section.plays.bass": value("bass", 1), "feel.bass": value("b", null) } },
                ];
                const entries = [
                    { name: "section.plays", kind: "switch", options: ["bass"], part: null, optionsAre: null },
                    { name: "feel.bass", kind: "pool", options: ["a", "b"], part: "bass", optionsAre: null },
                ];
                const [plays, feel] = lanes.songLanes(appearances, entries, [], ["bass"], "section.plays");
                return [plays.restsBy === null ? 1 : 0, feel.restsBy === "section.plays.bass" ? 1 : 0,
                    lanes.laneValue(appearances[1], plays, "used").value, lanes.changesOf(appearances, plays, "used"), lanes.changesOf(appearances, plays, "drawn"),
                    lanes.laneValue(appearances[1], feel, "used") === undefined ? 1 : 0, lanes.changesOf(appearances, feel, "drawn"), lanes.changePositions(appearances, feel, "drawn")[0]];
            }
            """);
        // who plays' lane has its value where the bass rests, 0, and changes there as it plays, not as drawn; the feel has
        // none where the bass rests, but changes there as the song drew it, the bass playing as drawn
        await Assert.That(string.Join(",", result)).IsEqualTo("1,1,0,2,0,1,1,1");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task OfLanesChangingAsOften_TheDefaultShowsThemInLanesOrder()
    {
        await using var page = await SongPage.Open(site);
        var result = await WithLanes<string[]>(page, """
            (lanes) => {
                const value = (option) => ({ drawn: { option, value: null }, used: { option, value: null } });
                // a, b and c change once each, a and b at the second appearance alike, c at the third; d twice
                const appearances = [
                    { plays: [], values: { a: value("x"), b: value("x"), c: value("x"), d: value("x") } },
                    { plays: [], values: { a: value("y"), b: value("y"), c: value("x"), d: value("y") } },
                    { plays: [], values: { a: value("y"), b: value("y"), c: value("y"), d: value("x") } },
                ];
                const lane = (key) => ({ key, part: null, restsBy: null, isOverridden: false });
                return [1, 2, 3].map((n) => [...lanes.defaultLanes(appearances, ["d", "a", "b", "c"].map(lane), n)].join());
            }
            """);
        // a, b and c in Lanes ▾'s order, where they change not deciding; d, changing more often, after them
        await Assert.That(string.Join("|", result)).IsEqualTo("a|a,b|a,b,c");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ALaneThatRepeatsAnothersValues_IsLeftOut_AndEveryPartHasALane()
    {
        await using var page = await SongPage.Open(site);
        var result = await WithLanes<string[]>(page, """
            (lanes) => {
                const value = (option) => ({ drawn: { option, value: null }, used: { option, value: null } });
                const entry = (name, part, kind = "pool") => ({ name, part, kind, options: ["x"], optionsAre: null });
                const lane = (name, part) => ({ key: name, entry: entry(name, part), option: null, part, restsBy: null, isOverridden: false });
                // the feel the same in the bass and the chords, but where the bass has none; another in the pad; the riff's
                // nothing changing
                const at = (feel, pad, bass = feel) => ({ plays: [], values: {
                    "feel.chords": value(feel), ...(bass === null ? {} : { "feel.bass": value(bass) }), "feel.pad": value(pad),
                    "section.instrument.bass": value("a"), "octave.riff": value("o"), "section.instrument.riff": value("b"), texture: value(feel) } });
                const appearances = [at("x", "x"), at("y", "x", null), at("y", "y")];
                const all = [lane("texture", null), lane("feel.chords", "chords"), lane("feel.bass", "bass"), lane("section.instrument.bass", "bass"), lane("feel.pad", "pad"), lane("octave.riff", "riff"), lane("section.instrument.riff", "riff")];
                return [[...lanes.defaultLanes(appearances, all, 10)].join(), [...lanes.defaultLanes(appearances, all, 4)].join(),
                    [...lanes.defaultLanes(appearances, all.map((x) => ({ ...x, isOverridden: x.key === "feel.bass" })), 0)].join(),
                    // the bass's first, the chords' its again though the bass has none in one section; but one that changes there alone is shown
                    [...lanes.defaultLanes(appearances, [lane("feel.bass", "bass"), lane("feel.chords", "chords"), lane("section.instrument.chords", "chords")], 10)].join(),
                    [...lanes.defaultLanes([at("x", "x"), at("y", "x", null), at("x", "y")], [lane("feel.bass", "bass"), lane("section.instrument.bass", "bass"), lane("feel.chords", "chords")], 10)].join()];
            }
            """);
        // the bass's feel the chords' again, so its instrument; the riff's instrument, as nothing of it changes; the song's
        // after a lane for each part; and a repeat you have overridden shown
        await Assert.That(result).IsEquivalentTo(["feel.chords,section.instrument.bass,feel.pad,section.instrument.riff,texture", "feel.chords,section.instrument.bass,feel.pad,section.instrument.riff", "feel.bass", "feel.bass,section.instrument.chords", "section.instrument.bass,feel.chords"]);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The songs the default is measured on, 64 of them, as the server serves their views, and the entries.</summary>
    private static async Task<(string Seed, JsonElement View)[]> Served(SongPage page)
    {
        var views = new List<(string, JsonElement)>();
        foreach (var seed in Enumerable.Range(0, 64).Select(x => $"lanes{x}"))
            for (var attempt = 0; ; attempt++)
            {
                var response = await page.Page.APIRequest.PostAsync("api/songs/generate",
                    new() { DataObject = new { seed }, Headers = new Dictionary<string, string> { ["Accept"] = "application/json" }, Timeout = 60000 });
                if (response.Status is 429 or 503 && attempt < 10)
                {
                    await Task.Delay(1000);
                    continue;
                }

                if (!response.Ok) throw new InvalidOperationException($"{seed}: {response.Status}");
                views.Add((seed, (await response.JsonAsync())!.Value.GetProperty("view").Clone()));
                break;
            }

        return [..views];
    }

    /// <summary>
    ///     Each song's lanes as the map lists them (lanes.js songLanes, the grid's parts those that play in the song): how many
    ///     times each changes; which the default shows at <paramref name="ns" /> lanes each (lanes.js defaultLanes), and which
    ///     it would with ties broken by where lanes change, those whose changes fewer others share first; and whether a key has
    ///     a value in some appearances alone (sparse).
    /// </summary>
    private static async Task<JsonElement> Measured(SongPage page, (string Seed, JsonElement View)[] songs, JsonElement entries, int[] ns) => JsonDocument.Parse(await WithLanes<string>(page, """
        async (lanes, argument) => {
            const { views, entries, servedLanes, ns, rowParts, playingSource } = JSON.parse(argument);
            const playing = await import(URL.createObjectURL(new Blob([playingSource], { type: "text/javascript" })));
            // the ranking measured beside the default's: ties broken by where lanes change, those whose changes fewer others
            // share, the same appearances, first, then in Lanes ▾'s order
            const byPlace = (appearances, listed, n) => {
                const changing = listed.map((lane, i) => ({ lane, i, at: lanes.changePositions(appearances, lane, "drawn").join() })).filter((x) => x.at !== "");
                const sharing = new Map();
                for (const x of changing) sharing.set(x.at, (sharing.get(x.at) ?? 0) + 1);
                const count = (x) => x.at.split(",").length;
                return changing.sort((a, b) => count(a) - count(b) || sharing.get(a.at) - sharing.get(b.at) || a.i - b.i).slice(0, n).map((x) => x.lane.key);
            };
            return JSON.stringify({ default: lanes.DEFAULT_LANES, songs: views.map((view) => {
                // the song's order, not its tail, its ending; the grid's parts, those that play in the song
                const appearances = view.appearances.slice(0, view.form.sectionIds.length);
                const parts = rowParts.filter((x) => view.appearances.some((a) => a.plays.includes(x)));
                const listed = lanes.songLanes(appearances, entries, servedLanes, parts, "section.plays").map((x) => ({ ...x, isOverridden: false }));
                const changes = Object.fromEntries(listed.map((x) => [x.key, lanes.changesOf(appearances, x, "drawn")]));
                const sparse = listed.filter((x) => appearances.filter((a) => lanes.laneValue(a, x, "drawn") !== undefined).length < appearances.length).map((x) => x.key);
                const counts = [...ns, lanes.DEFAULT_LANES];
                const shown = Object.fromEntries(counts.map((n) => [n, [...lanes.defaultLanes(appearances, listed, n)]]));
                const placed = Object.fromEntries(counts.map((n) => [n, byPlace(appearances, listed, n)]));
                // and the playing lanes it shows by default, none overridden and no points yet (playing.js defaultPlaying)
                const playingDefault = [...playing.defaultPlaying(playing.playingLanes(view.lanes, servedLanes, parts), appearances, [], [])];
                return { changes, sparse, shown, placed, playing: playingDefault };
            }) });
        }
        """, JsonSerializer.Serialize(new
    {
        views = songs.Select(x => x.View).ToArray(), entries, servedLanes = await ServedLanes(page), ns, rowParts = RowParts,
        playingSource = await File.ReadAllTextAsync(Path.Combine(Site.Root().FullName, "Rmg.WebApi", "Client", "playing.js"))
    }))).RootElement.Clone();

    private static bool IsInstrument(string key) => key.StartsWith("section.instrument.");

    [Test]
    [Explicit]
    public async Task Report_TheKeysThatChange_AndTheDefaultsChangingInstruments_By_HowManyLanes()
    {
        await using var page = await SongPage.Open(site);
        var songs = await Served(page);
        int[] ns = [4, 6, 8, 10];
        var measured = await Measured(page, songs, await Entries(page), ns);
        var results = measured.GetProperty("songs").EnumerateArray().ToArray();
        var withInstrument = 0;
        var showing = ns.ToDictionary(x => x, _ => 0);
        var showingPlaced = ns.ToDictionary(x => x, _ => 0);
        var families = new Dictionary<string, int>();
        var sparse = new Dictionary<string, int>();
        for (var i = 0; i < songs.Length; i++)
        {
            var changes = results[i].GetProperty("changes").EnumerateObject().Where(x => x.Value.GetInt32() > 0).ToDictionary(x => x.Name, x => x.Value.GetInt32());
            var sparseKeys = results[i].GetProperty("sparse").EnumerateArray().Select(x => x.GetString()!).ToHashSet();
            Console.WriteLine($"{songs[i].Seed}: {changes.Count} change ({changes.Keys.Count(x => !sparseKeys.Contains(x))} throughout, {changes.Keys.Count(sparseKeys.Contains)} sparse): "
                + string.Join(", ", changes.OrderBy(x => x.Value).Select(x => $"{x.Key} {x.Value}{(sparseKeys.Contains(x.Key) ? "*" : "")}")));
            foreach (var key in changes.Keys) (sparseKeys.Contains(key) ? sparse : families)[key] = (sparseKeys.Contains(key) ? sparse : families).GetValueOrDefault(key) + 1;
            if (!changes.Keys.Any(IsInstrument)) continue;
            withInstrument++;
            foreach (var n in ns)
            {
                if (results[i].GetProperty("shown").GetProperty(n.ToString()).EnumerateArray().Any(x => IsInstrument(x.GetString()!) && changes.ContainsKey(x.GetString()!))) showing[n]++;
                if (results[i].GetProperty("placed").GetProperty(n.ToString()).EnumerateArray().Any(x => IsInstrument(x.GetString()!))) showingPlaced[n]++;
            }
        }

        Console.WriteLine($"songs a key changes in, by key, throughout: {string.Join(", ", families.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value}"))}");
        Console.WriteLine($"and sparse (a value in some appearances alone): {string.Join(", ", sparse.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value}"))}");
        Console.WriteLine($"songs whose instrument changes: {withInstrument} of {songs.Length}; every changing instrument and every override shows it in all {withInstrument}");
        foreach (var n in ns)
            Console.WriteLine($"N = {n}: the default shows a changing instrument in {showing[n]} of {withInstrument} ({(double)showing[n] / withInstrument:P0}); "
                + $"ties broken by where lanes change, {showingPlaced[n]} ({(double)showingPlaced[n] / withInstrument:P0})");

        // the playing lanes shown by default beside the value lanes, and the lanes' region as tall as the default makes it:
        // 20 px a value lane, 40 a playing lane, their gaps and the parts' names aside
        var n10 = measured.GetProperty("default").GetInt32().ToString();
        var playingShown = results.Select(x => x.GetProperty("playing").EnumerateArray().Select(y => y.GetString()!).ToArray()).ToArray();
        var heights = results.Select((x, i) => 20 * x.GetProperty("shown").GetProperty(n10).GetArrayLength() + 40 * playingShown[i].Length).ToArray();
        for (var i = 0; i < songs.Length; i++) Console.WriteLine($"{songs[i].Seed}: the default's playing lanes {string.Join(", ", playingShown[i])}; {heights[i]} px");
        Console.WriteLine($"playing lanes by default: {string.Join(", ", playingShown.SelectMany(x => x).GroupBy(x => x).OrderByDescending(x => x.Count()).Select(x => $"{x.Key} {x.Count()}"))}; "
            + $"a song's {playingShown.Min(x => x.Length)} to {playingShown.Max(x => x.Length)}, a median of {Median(playingShown.Select(x => (double)x.Length))}");
        Console.WriteLine($"the default's region {heights.Min()} to {heights.Max()} px, a median of {Median(heights.Select(x => (double)x))}");
    }

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();
        return sorted.Length % 2 == 1 ? sorted[sorted.Length / 2] : (sorted[sorted.Length / 2 - 1] + sorted[sorted.Length / 2]) / 2;
    }

    /// <summary>
    ///     The calibration: the default (lanes.js DEFAULT_LANES) shows a changing instrument in most songs whose instrument
    ///     changes, 29 of 32 (91%) of the report's 64 songs at 10 on 24 December 2026; the bound wide, against
    ///     the mechanism breaking. And the rule beside it: every song a key changes in shows a lane.
    /// </summary>
    [Test]
    public async Task TheDefault_ShowsAChangingInstrument_InMostSongsWhoseInstrumentChanges()
    {
        await using var page = await SongPage.Open(site);
        var songs = await Served(page);
        var measured = await Measured(page, songs, await Entries(page), []);
        var n = measured.GetProperty("default").GetInt32().ToString();
        var (withInstrument, showing) = (0, 0);
        foreach (var song in measured.GetProperty("songs").EnumerateArray())
        {
            var changing = song.GetProperty("changes").EnumerateObject().Where(x => x.Value.GetInt32() > 0).Select(x => x.Name).ToArray();
            var shown = song.GetProperty("shown").GetProperty(n).EnumerateArray().Select(x => x.GetString()!).ToArray();
            if (changing.Length > 0) await Assert.That(shown).IsNotEmpty();
            if (!changing.Any(IsInstrument)) continue;
            withInstrument++;
            if (shown.Any(x => IsInstrument(x) && changing.Contains(x))) showing++;
        }

        var share = (double)showing / withInstrument;
        Console.WriteLine($"the default shows a changing instrument in {showing} of {withInstrument} songs whose instrument changes ({share:P0})");
        // 32 of 64 seen
        await Assert.That(withInstrument).IsGreaterThanOrEqualTo(16);
        // 0.91 seen, 29 of 32
        await Assert.That(share).IsGreaterThanOrEqualTo(0.5);
    }

    /// <summary>A part's double stops and its riff's chord are its lanes, under its row, as every entry whose options are parts; and the last of a row's lanes hidden from its cell leaves focus on the row.</summary>
    [Test]
    public async Task ALaneThatNamesAPart_IsUnderIt_AndItsLastLaneHidden_LeavesFocusOnItsRow()
    {
        var (page, _) = await Open(site, script: KeepFirst("""{"shown":["lineChords.melody","lineChords.riff"],"hidden":[],"heights":{}}"""));
        await using var _page = page;
        await page.Until(async () => await page.Page.Locator(".map-value-lane").CountAsync() > 0, "the lanes shown");
        foreach (var part in new[] { "melody", "riff" })
            if (await Lane(page, $"lineChords.{part}").CountAsync() > 0)
                await Assert.That(await Lane(page, $"lineChords.{part}").EvaluateAsync<string>("x => x.closest('.map-value-lanes').dataset.owner")).IsEqualTo(part);
        await Assert.That(await Lane(page, "lineChords.melody").CountAsync()).IsEqualTo(1);

        await Segment(page, "lineChords.melody", 1).FocusAsync();
        await page.Page.Keyboard.PressAsync("Shift+V");
        await page.Page.Locator(".map-lanes-hide").ClickAsync();
        await page.Page.Keyboard.PressAsync("Escape");
        await Assert.That(await page.Page.EvaluateAsync<bool>("() => document.activeElement === document.querySelectorAll(\".map-cell[data-part='melody']\")[1]")).IsTrue();
        await Assert.That(await page.Page.Locator(".map-grid [tabindex='0']").CountAsync()).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The song made in another genre from its row is another song of the same seed: the lanes it shows are the ones it opens with.</summary>
    [Test]
    [Arguments("Ambient")]
    [Arguments("Any genre")]
    public async Task AnotherGenreChosen_ShowsTheLanesTheSongOpensWithInIt(string genre)
    {
        await using var page = await OpenSong(site, "?song=lanes4", null);
        await page.Until(async () => await page.Page.Locator(".map-value-lane").CountAsync() > 0, "the lanes shown");
        var before = page.Requests.Count;
        if (genre == "Ambient")
        {
            await page.Page.Locator(".map-corner").ClickAsync(new() { Position = new() { X = 20, Y = 8 } });
            await page.Page.Locator(".map-inspector .map-value[data-value='genre'] select").SelectOptionAsync(new SelectOptionValue { Label = genre });
        }
        else
        {
            // the Composition panel's alone, its first preset drawn, whose settings name no genre
            await page.Page.EvaluateAsync("() => { Math.random = () => 0; }");
            await page.Page.Locator(".map-close").ClickAsync();
            await page.Page.Locator("select[aria-label='Genre']").SelectOptionAsync("any");
            await page.Until(() => Task.FromResult(page.Requests.Count > before), "the song asked for in a preset drawn");
            await page.Settled();
            await page.Page.Locator("#map").ClickAsync();
        }
        await page.Until(() => Task.FromResult(page.Requests.Count > before), $"the song asked for in {genre}");
        await page.Settled();
        await page.Until(async () => (await page.Page.Locator(".map-chip-button[data-value='genre']").TextContentAsync())! is { } chip && (genre == "Ambient" ? chip.Contains(genre) : !chip.Contains("None")), $"the song in {genre} shown");
        var lanes = await Shown(page);
        // chosen again, not those kept for a reload
        await page.Page.EvaluateAsync("() => sessionStorage.clear()");
        await page.Page.ReloadAsync();
        await page.Until(async () => await page.Page.Locator(".map-value-lane").CountAsync() > 0, "the lanes shown again");
        await page.Settled();
        await Assert.That(await Shown(page)).IsEquivalentTo(lanes);
        await Assert.That(page.Errors).IsEmpty();
    }
}
