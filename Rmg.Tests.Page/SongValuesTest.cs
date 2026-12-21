using System.Text;
using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     This song's own values (interaction D1, §1, §4, §6; map.js, app.js, song-values.js): a value set at the corner remakes
///     the song with it in the request, the Composition panel as it was; its row says what the song chose and offers Remove,
///     its chip is marked ●; the song is edited while it has one (D5); the link carries it and Hear unedited leaves it out; a
///     chip selects the corner and focuses its row.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class SongValuesTest(Site site)
{
    /// <summary>The map of the first song opened, the song selected at its corner.</summary>
    private static async Task OpenMap(SongPage page)
    {
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        await button.ClickAsync();
        await page.Until(async () => await Shown(page) > 0, "the map shown");
        await page.Page.Locator(".map-corner").ClickAsync();
        await page.Until(() => Row(page, "tempo").IsVisibleAsync(), "the song's values at the corner");
    }

    private static async Task<int> Shown(SongPage page) => int.Parse(await page.Page.Locator(".map").GetAttributeAsync("data-shown") ?? "0");

    /// <summary>Does something that makes the song again, and waits for it made and shown: the request it was made by, null where the page had it.</summary>
    private static async Task<SongRequest?> Remade(SongPage page, Func<Task> act)
    {
        var before = (Requests: page.Requests.Count, Shown: await Shown(page));
        await act();
        await page.Until(async () => await Shown(page) > before.Shown, "the song made again and shown");
        await page.Settled();
        return page.Since(before.Requests).LastOrDefault(x => x.Ended == "200");
    }

    private static ILocator Row(SongPage page, string key) => page.Page.Locator($".map-inspector .map-value[data-value='{key}']");

    /// <summary>A row's second line's state, which never says what the song chose: its popover does.</summary>
    private static async Task<string> State(SongPage page, string key)
    {
        var state = (await Row(page, key).Locator(".map-set-state").TextContentAsync())!;
        await Assert.That(state).DoesNotContain("the song chose");
        return state;
    }

    /// <summary>What the song chose, as a row's popover says it and its box and its control read out: "The song chose 120 bpm".</summary>
    private static async Task<string> Chose(SongPage page, string key) => (await Row(page, key).Locator(".map-set-popover .map-set-chose").TextContentAsync())!;

    private static ILocator Chip(SongPage page, string key) => page.Page.Locator($".map-chip-button[data-value='{key}']");

    /// <summary>A value's slider moved to a step and let go of, as a hand does.</summary>
    private static Task Slide(ILocator slider, int step) =>
        slider.EvaluateAsync("(x, step) => { x.value = String(step); x.dispatchEvent(new Event('input', { bubbles: true })); x.dispatchEvent(new Event('change', { bubbles: true })); }", step);

    /// <summary>The tempo set at the corner to a step other than the song's: the step, the song's tempo as its chip read before, and the request.</summary>
    private static async Task<(int Step, string Before, SongRequest? Request)> SetTempo(SongPage page)
    {
        var slider = Row(page, "tempo").Locator("input[type=range]");
        var step = (int.Parse((await slider.InputValueAsync())!) + 12) % 62;
        var before = (await Chip(page, "tempo").Locator(".map-chip-value").TextContentAsync())!;
        var request = await Remade(page, () => Slide(slider, step));
        return (step, before, request);
    }

    /// <summary>Whether the line under the ratings says they are for songs as RMG made them, an edited song's.</summary>
    private static Task<bool> RatingsNoted(SongPage page) => page.Page.Locator("#ratings-note").EvaluateAsync<bool>("x => !x.hidden");

    private static int? Given(SongRequest request, string name) =>
        request.Body.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetInt32() : null;

    private static string? GenreName(SongRequest request) =>
        request.Body.TryGetProperty("genreName", out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    /// <summary>The address's parameters, its query's and its fragment's, which holds the edits, the song's link while the map is open.</summary>
    private static Dictionary<string, string> Query(SongPage page) =>
        $"{new Uri(page.Page.Url).Query.TrimStart('?')}&{new Uri(page.Page.Url).Fragment.TrimStart('#')}".Split('&').Where(x => x.Contains('='))
            .Select(x => x.Split('=')).ToDictionary(x => x[0], x => Uri.UnescapeDataString(x[1]));

    /// <summary>The edits the address's link carries, as the page wrote them.</summary>
    private static JsonElement Edits(SongPage page)
    {
        var text = Query(page)["edits"].Replace('-', '+').Replace('_', '/');
        return JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(text.PadRight(text.Length + (4 - text.Length % 4) % 4, '=')))).RootElement.Clone();
    }

    /// <summary>A link's edits written by hand, as encodeEdits writes them.</summary>
    private static string EditsText(string json) => Convert.ToBase64String(Encoding.UTF8.GetBytes(json)).Replace('+', '-').Replace('/', '_').TrimEnd('=');

    private static ILocator ChangesTab(SongPage page) => page.Page.Locator("#map-changes-tab");

    private static ILocator PanelTempo(SongPage page) => page.Page.Locator("input[data-setting='tempo']");

    [Test]
    public async Task SettingTheTempo_RemakesWithIt_ItsRowSayingWhatTheSongChose_ThePanelAsItWas()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var panel = await page.Given();
        var drawn = await PanelTempo(page).InputValueAsync();
        // not overridden: its box unticked, its line saying nothing, what the song chose read out with its box
        await Assert.That(await State(page, "tempo")).IsEqualTo("");
        await Assert.That(await Row(page, "tempo").Locator(".map-set-box").IsCheckedAsync()).IsFalse();
        await Assert.That(await Chose(page, "tempo")).IsEqualTo($"The song chose {await Chip(page, "tempo").Locator(".map-chip-value").TextContentAsync()}");

        var (step, before, request) = await SetTempo(page);

        await Assert.That(Given(request!, "tempo")).IsEqualTo(step);
        await page.Until(async () => (await State(page, "tempo")).Contains("overridden"), "the tempo overridden");
        await Assert.That(await State(page, "tempo")).EndsWith(", overridden");
        await Assert.That(await Chose(page, "tempo")).IsEqualTo($"The song chose {before}");
        await Assert.That(await Chip(page, "tempo").Locator(".map-chip-own").CountAsync()).IsEqualTo(1);
        await Assert.That(await Chip(page, "tempo").Locator(".visually-hidden").TextContentAsync()).IsEqualTo("overridden:");
        await Assert.That(await Row(page, "tempo").Locator(".map-set-box").IsCheckedAsync()).IsTrue();
        await Assert.That(await ChangesTab(page).TextContentAsync()).IsEqualTo("Changes (1)");
        // Changes lists it first in this song
        await ChangesTab(page).ClickAsync();
        await Assert.That(await page.Page.Locator("#map-changes .map-takes .map-line").First.TextContentAsync()).StartsWith("Tempo: ");
        // the panel for every song as it was, showing what the song chose, not this song's own tempo
        await Assert.That(await page.Given()).IsEqualTo(panel);
        await Assert.That(await page.Page.Locator("#song-settings [aria-label='Override tempo']").IsCheckedAsync()).IsFalse();
        await Assert.That(await PanelTempo(page).InputValueAsync()).IsEqualTo(drawn);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ASongWithAValue_IsEdited_RemoveBringsTheDrawnValueBack_AndItIsUneditedAgain()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var seed = await page.Seed();
        var (_, before, _) = await SetTempo(page);
        await page.Until(async () => await page.Seed() == $"{seed} ✎", "the song named edited");
        // the song panel's ratings, out of sight behind the editing view
        await Assert.That(await RatingsNoted(page)).IsTrue();
        await Assert.That(await page.Page.Locator("#like").IsDisabledAsync()).IsTrue();

        // the song as it was made, which the page answers from the view it kept of it, asking nothing
        await Remade(page, () => Row(page, "tempo").Locator(".map-set-box").ClickAsync());

        await Assert.That(await State(page, "tempo")).IsEqualTo("");
        await Assert.That(await Chose(page, "tempo")).IsEqualTo($"The song chose {before}");
        await Assert.That(await Chip(page, "tempo").Locator(".map-chip-value").TextContentAsync()).IsEqualTo(before);
        await Assert.That(await Chip(page, "tempo").Locator(".map-chip-own").CountAsync()).IsEqualTo(0);
        await Assert.That(await page.Seed()).IsEqualTo(seed);
        await Assert.That(await RatingsNoted(page)).IsFalse();
        await Assert.That(await ChangesTab(page).TextContentAsync()).IsEqualTo("Changes (0)");
        await page.Until(async () => (await page.Status()).StartsWith("Tempo: override removed."), "the removal said");

        // one change, undone as any; the song with the tempo answered from its kept view too
        await Remade(page, () => page.Page.Locator(".map-header .map-undo").ClickAsync());
        await Assert.That(await State(page, "tempo")).EndsWith(", overridden");
        await Assert.That(await Chose(page, "tempo")).IsEqualTo($"The song chose {before}");
        await Assert.That(await page.Seed()).IsEqualTo($"{seed} ✎");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AValuesCrossInChanges_RemovesIt_AndRedoSetsItAgain()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var (_, before, _) = await SetTempo(page);
        var set = await State(page, "tempo");
        await ChangesTab(page).ClickAsync();
        var cross = page.Page.Locator("#map-changes .map-value-row .map-remove");
        await Assert.That(await cross.CountAsync()).IsEqualTo(1);

        // the song as it was made, answered from its kept view
        await Remade(page, () => cross.ClickAsync());
        await Assert.That(await ChangesTab(page).TextContentAsync()).IsEqualTo("Changes (0)");
        await Assert.That(await Chip(page, "tempo").Locator(".map-chip-value").TextContentAsync()).IsEqualTo(before);

        await Remade(page, () => page.Page.Locator(".map-header .map-undo").ClickAsync());
        await Assert.That(await ChangesTab(page).TextContentAsync()).IsEqualTo("Changes (1)");
        await Remade(page, () => page.Page.Locator(".map-header .map-redo").ClickAsync());
        await Assert.That(await ChangesTab(page).TextContentAsync()).IsEqualTo("Changes (0)");
        await Remade(page, () => page.Page.Locator(".map-header .map-undo").ClickAsync());
        await page.Page.Locator(".map-corner").ClickAsync();
        await Assert.That(await State(page, "tempo")).IsEqualTo(set);
        await Assert.That(await Chip(page, "tempo").Locator(".map-chip-own").CountAsync()).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheLink_CarriesTheValue_AndHearUneditedLeavesItOut()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var seed = await page.Seed();
        var (step, before, _) = await SetTempo(page);

        // the address, the song's link, with its edits
        await page.Until(() => Query(page).ContainsKey("edits"), "the link with its edits");
        await Assert.That(Edits(page).GetProperty("values").GetProperty("tempo").GetInt32()).IsEqualTo(step);

        // heard unedited: the song as it was made, answered from its kept view, with the song's own tempo
        await Remade(page, () => page.Page.Locator(".map-header .map-unedited").ClickAsync());
        await Assert.That(await Chip(page, "tempo").Locator(".map-chip-value").TextContentAsync()).IsEqualTo(before);

        // the link in a page of its own: the song made with the value
        var path = SongPage.PathOf(page.Page.Url);
        await using var opened = await SongPage.Open(site, path);
        await opened.FirstSong();
        await Assert.That(Given(opened.Requests.First(x => x.Ended == "200"), "tempo")).IsEqualTo(step);
        await Assert.That(await opened.Seed()).IsEqualTo($"{seed} ✎");
        await Assert.That(page.Errors).IsEmpty();
        await Assert.That(opened.Errors).IsEmpty();
    }

    [Test]
    public async Task AChipClick_SelectsTheSong_AndFocusesItsRow()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        await page.Page.Locator(".map-head").First.ClickAsync();
        await Assert.That(await page.Page.Locator(".map-corner").GetAttributeAsync("aria-selected")).IsEqualTo("false");

        await Chip(page, "meter").ClickAsync();

        await Assert.That(await page.Page.Locator(".map-corner").GetAttributeAsync("aria-selected")).IsEqualTo("true");
        await page.Until(async () => await page.Page.EvaluateAsync<string?>("() => document.activeElement?.dataset.focusKey ?? null") == "value:meter", "the meter's row focused");
        await Chip(page, "darkness").ClickAsync();
        await page.Until(async () => await page.Page.EvaluateAsync<string?>("() => document.activeElement?.dataset.focusKey ?? null") == "value:darkness", "the mood's row focused");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheKeyAndAFacet_SetAtTheCorner_AreAskedFor()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var select = Row(page, "key").Locator("select");
        var key = (int.Parse((await select.InputValueAsync())!) + 5) % 12;
        var before = (await Chip(page, "key").Locator(".map-chip-value").TextContentAsync())!.Split(' ')[0];

        var request = await Remade(page, () => select.SelectOptionAsync(key.ToString()));

        await Assert.That(Given(request!, "key")).IsEqualTo(key);
        await page.Until(async () => (await State(page, "key")).Contains("overridden"), "the key overridden");
        await Assert.That(await State(page, "key")).EndsWith(", overridden");
        await Assert.That(await Chose(page, "key")).IsEqualTo($"The song chose {before}");
        await Assert.That(await Chip(page, "key").Locator(".map-chip-own").CountAsync()).IsEqualTo(1);

        // a facet, under the folded facets
        await page.Page.Locator(".map-inspector .map-facets > summary").ClickAsync();
        var feel = Row(page, "feel").Locator("input[type=range]");
        var step = (int.Parse((await feel.InputValueAsync())!) + 20) % 62;
        request = await Remade(page, () => Slide(feel, step));

        await Assert.That(request!.Facet("feel")).IsEqualTo(step);
        await Assert.That(Given(request, "key")).IsEqualTo(key);
        await page.Until(async () => (await State(page, "feel")).EndsWith(", overridden"), "the feel overridden");
        await Assert.That(await Chose(page, "feel")).StartsWith("The song chose ");
        await Assert.That(await page.Page.Locator(".map-inspector .map-facets > summary").TextContentAsync()).IsEqualTo("Facets (1 overridden)");
        await Assert.That(await ChangesTab(page).TextContentAsync()).IsEqualTo("Changes (2)");
        // the link writing them in the corner's order
        await page.Until(() => Query(page).ContainsKey("edits"), "the link with its edits");
        await Assert.That(Edits(page).GetProperty("values").EnumerateObject().Select(x => x.Name).ToArray()).IsEquivalentTo(["key", "feel"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task APresetGenre_SetAsTheSongsOwn_RemakesInIt_ItsLinkAndNameSurviveARemake_AndTheLinkReopensIt()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var seed = await page.Seed();
        var genreBefore = Query(page).GetValueOrDefault("genre");

        var request = await Remade(page, () => Row(page, "genre").Locator("select").SelectOptionAsync(new SelectOptionValue { Label = "Rock" }));

        await Assert.That(GenreName(request!)).IsEqualTo("Rock");
        await page.Until(async () => (await State(page, "genre")).StartsWith("Rock, overridden"), "the genre overridden");
        await Assert.That(await Chip(page, "genre").Locator(".map-chip-value").TextContentAsync()).IsEqualTo("Rock");

        // another remake, by the tempo: the song in Rock still, its link and its name as they were
        var (step, _, tempoRequest) = await SetTempo(page);
        await Assert.That(GenreName(tempoRequest!)).IsEqualTo("Rock");
        await page.Until(() => Query(page).ContainsKey("edits"), "the link with its edits");
        await Assert.That(Query(page)["song"]).IsEqualTo(seed);
        await Assert.That(Query(page).GetValueOrDefault("genre")).IsEqualTo(genreBefore);
        await Assert.That(Edits(page).GetProperty("values").GetProperty("genre").GetProperty("preset").GetString()).IsEqualTo("rock");
        await Assert.That(await page.Seed()).IsEqualTo($"{seed} ✎");
        // the song named, so shared, the share button out of sight behind the editing view
        await Assert.That(await page.Page.Locator("#share").EvaluateAsync<bool>("x => !x.disabled")).IsTrue();

        await using var opened = await SongPage.Open(site, SongPage.PathOf(page.Page.Url));
        await opened.FirstSong();
        var first = opened.Requests.First(x => x.Ended == "200");
        await Assert.That(GenreName(first)).IsEqualTo("Rock");
        await Assert.That(Given(first, "tempo")).IsEqualTo(step);
        await Assert.That(await opened.Seed()).IsEqualTo($"{seed} ✎");
        await Assert.That(page.Errors).IsEmpty();
        await Assert.That(opened.Errors).IsEmpty();
    }

    [Test]
    public async Task ThePanelsChangeOfTheTempo_TakesOutTheSongsOwn_AndCtrlZBringsBothBack()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var (step, _, _) = await SetTempo(page);
        var set = await State(page, "tempo");
        var panelStep = (step + 7) % 62;

        var request = await Remade(page, () => page.SetSetting("tempo", panelStep));

        await Assert.That(Given(request!, "tempo")).IsEqualTo(panelStep);
        await Assert.That(await State(page, "tempo")).IsEqualTo("Your setting for every song");
        // its popover saying whose the value is
        await Assert.That(await Chose(page, "tempo")).IsEqualTo($"Your setting for every song: {await Chip(page, "tempo").Locator(".map-chip-value").TextContentAsync()}");
        await Assert.That(await Chip(page, "tempo").Locator(".map-chip-own").CountAsync()).IsEqualTo(0);
        await Assert.That(await ChangesTab(page).TextContentAsync()).IsEqualTo("Changes (0)");

        // one change with the panel's: undone, the panel as it was and the song's own tempo back, answered from its kept view
        await Remade(page, () => page.Page.Keyboard.PressAsync("Control+z"));
        await Assert.That(await State(page, "tempo")).IsEqualTo(set);
        await Assert.That(await page.Page.Locator("#song-settings [aria-label='Override tempo']").IsCheckedAsync()).IsFalse();
        await Assert.That(await ChangesTab(page).TextContentAsync()).IsEqualTo("Changes (1)");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ALinksGenreOfAPresetThisVersionLacks_IsNotUsed_TheRestPlays_AndItsEntryIsKept()
    {
        var edits = EditsText("""{"values":{"genre":{"preset":"nosuchpreset"},"tempo":20}}""");
        await using var page = await SongPage.Open(site, $"?song=7Fq2&edits={edits}");
        await page.FirstSong();

        var first = page.Requests.First(x => x.Ended == "200");
        await Assert.That(Given(first, "tempo")).IsEqualTo(20);
        await Assert.That(GenreName(first)).IsNull();
        await page.Until(async () => (await page.Status()).StartsWith("An edited song: 2 changes, 1 not applied."), "the edited link said");
        await Assert.That(await page.Seed()).IsEqualTo("7Fq2 ✎");

        await page.Page.Locator("#status-actions").GetByRole(AriaRole.Button, new() { Name = "Map & edit", Exact = true }).ClickAsync();
        var skipped = page.Page.Locator("#map-changes .map-not-applied");
        await page.Until(() => skipped.IsVisibleAsync(), "Not applied shown");
        await Assert.That(await skipped.Locator(".map-reason").AllTextContentsAsync()).Contains("From the link, not used");
        await Assert.That(await skipped.Locator(".map-line > span").AllTextContentsAsync()).Contains("its genre");
        // kept in the link, sent again until taken out
        await page.Until(() => Query(page).ContainsKey("edits"), "the link with its edits");
        await Assert.That(Edits(page).GetProperty("unusedValues").GetProperty("genre").GetProperty("preset").GetString()).IsEqualTo("nosuchpreset");

        // its ✎ entry kept in So far across a reload
        await page.Page.GotoAsync("/");
        await page.Until(async () => await page.Page.Locator("#history .history-edited").CountAsync() == 1, "the ✎ entry kept");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task UseForNewSongsToo_SetsThePanel_TheNextSongAsksWithIt_AndUndoRestoresBoth()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var (step, _, _) = await SetTempo(page);
        var set = await State(page, "tempo");
        var given = page.Page.Locator("#song-settings [aria-label='Override tempo']");

        // the same song, the tempo given for every song in place of its own: answered from the view the page kept of it
        await Remade(page, () => Row(page, "tempo").Locator(".map-use-new").ClickAsync());

        // the button gone with the override it moved, its row's box focused
        await page.Until(async () => await page.Page.EvaluateAsync<string?>("() => document.activeElement?.dataset.focusKey ?? null") == "box:value:tempo", "the box focused");
        await Assert.That(await given.IsCheckedAsync()).IsTrue();
        await Assert.That(await PanelTempo(page).InputValueAsync()).IsEqualTo(step.ToString());
        await Assert.That(await State(page, "tempo")).IsEqualTo("Your setting for every song");
        await Assert.That(await Chip(page, "tempo").Locator(".map-chip-own").CountAsync()).IsEqualTo(0);
        await Assert.That(await ChangesTab(page).TextContentAsync()).IsEqualTo("Changes (0)");
        await page.Until(async () => (await page.Status()).StartsWith("Tempo: ") && (await page.Status()).Contains(", for new songs too."), "the change said");

        // one change: undone, the panel as it was and the song's own tempo back, from the kept view
        await Remade(page, () => page.Page.Locator(".map-header .map-undo").ClickAsync());
        await Assert.That(await given.IsCheckedAsync()).IsFalse();
        await Assert.That(await State(page, "tempo")).IsEqualTo(set);
        await Assert.That(await ChangesTab(page).TextContentAsync()).IsEqualTo("Changes (1)");

        // redone, the next song asked for with it
        await Remade(page, () => page.Page.Locator(".map-header .map-redo").ClickAsync());
        await Assert.That(await given.IsCheckedAsync()).IsTrue();
        var count = page.Requests.Count;
        await page.Page.Locator("#generate").DispatchEventAsync("click");
        await page.Until(() => page.Since(count).Any(x => x.Seed is null && x.Ended == "200"), "the next song made");
        await Assert.That(Given(page.Since(count).First(x => x.Seed is null && x.Ended == "200"), "tempo")).IsEqualTo(step);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task LetTheSongChoose_InChanges_ClearsTheSettingForEverySong()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var before = (await Chip(page, "tempo").Locator(".map-chip-value").TextContentAsync())!;
        var step = (int.Parse(await PanelTempo(page).InputValueAsync()) + 9) % 62;
        var request = await Remade(page, () => page.SetSetting("tempo", step));
        await Assert.That(Given(request!, "tempo")).IsEqualTo(step);
        await Assert.That(await State(page, "tempo")).IsEqualTo("Your setting for every song");

        await ChangesTab(page).ClickAsync();
        var group = page.Page.Locator("#map-changes .map-every");
        await Assert.That(await group.Locator("summary").TextContentAsync()).IsEqualTo("Your settings for every song (1)");
        await group.Locator("summary").ClickAsync();
        await Assert.That(await group.Locator(".map-every-row > span").TextContentAsync()).StartsWith("Tempo: ");
        await Assert.That(await group.Locator(".map-note").TextContentAsync()).IsEqualTo("Change them in Composition below.");

        // the song as it was made, which the page answers from the view it kept of it
        await Remade(page, () => group.GetByRole(AriaRole.Button, new() { Name = "Let the song choose" }).ClickAsync());

        await Assert.That(await page.Page.Locator("#song-settings [aria-label='Override tempo']").IsCheckedAsync()).IsFalse();
        await Assert.That(await Chip(page, "tempo").Locator(".map-chip-value").TextContentAsync()).IsEqualTo(before);
        await Assert.That(await page.Page.Locator("#map-changes .map-every").CountAsync()).IsEqualTo(0);
        await Assert.That(await State(page, "tempo")).IsEqualTo("");
        await Assert.That(await Chose(page, "tempo")).IsEqualTo($"The song chose {before}");
        await Assert.That(page.Errors).IsEmpty();
    }
}
