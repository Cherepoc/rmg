using System.Text;
using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     An edited song kept, left and shared (interaction §5, F6, F7): its ✎ entry in So far, directly above the song it was
///     made from, taken out when the song is unedited again and back on Undo; its changes to undo kept by the entry; its name,
///     its ratings disabled; Save a copy; its link carrying its edits, opened in a fresh page, and one whose order the server
///     refuses; and Clear.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class EditedSongTest(Site site)
{
    /// <summary>The map of a song opened, a song of three sections at least, its view as the server answered it.</summary>
    private static async Task<JsonElement> OpenMap(SongPage page)
    {
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        for (var tries = 0; ; tries++)
        {
            var view = (await response.JsonAsync())!.Value.GetProperty("view").Clone();
            var blocks = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
            if (blocks >= 3 || tries == 12)
            {
                await page.Until(async () => await Blocks(page).CountAsync() == blocks, "the map showing the song's sections");
                return view;
            }
            // the song panel's Generate, out of sight behind the editing view
            response = await page.Page.RunAndWaitForResponseAsync(() => page.Page.Locator("#generate").DispatchEventAsync("click"), IsView);
            await page.Until(() => page.IsGenerateEnabled(), "the next song arriving");
        }
    }

    private static bool IsView(IResponse x) => x.Url.EndsWith("api/songs/generate") && x.Request.Headers.GetValueOrDefault("accept") == "application/json";

    private static ILocator Blocks(SongPage page) => page.Page.Locator(".map-blocks .map-block");

    private static ILocator Ghosts(SongPage page) => page.Page.Locator(".map-blocks .map-ghost");

    private static ILocator Edited(SongPage page) => page.Page.Locator("#history .history-edited");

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

    /// <summary>The second block dropped, by Delete on the lane, and the song made again by it.</summary>
    private static Task<SongRequest?> DropSecond(SongPage page) => Remade(page, async () =>
    {
        await Blocks(page).Nth(1).ClickAsync();
        await Blocks(page).Nth(1).FocusAsync();
        await page.Page.Keyboard.PressAsync("Delete");
    });

    /// <summary>The order a request asked for, each appearance its place in the base and its copy, "none" for the song's own.</summary>
    private static string Order(SongRequest request) =>
        request.Body.TryGetProperty("form", out var form)
            ? string.Join(" ", form.GetProperty("order").EnumerateArray().Select(x => $"{x.GetProperty("base").GetInt32()}.{x.GetProperty("copy").GetInt32()}"))
            : "none";

    /// <summary>The classes and seeds of So far's items, top first, a ✎ entry "✎ seed".</summary>
    private static async Task<string[]> List(SongPage page) =>
        await page.Page.Locator("#history > *").EvaluateAllAsync<string[]>("xs => xs.map(x => (x.classList.contains('history-edited') ? '✎ ' : '') + x.dataset.seed)");

    private static async Task<string?> CurrentItem(SongPage page) =>
        await page.Page.Locator("#history > *").EvaluateAllAsync<string?>("xs => { const x = xs.find(y => y.getAttribute('aria-current') === 'true'); return x === undefined ? null : (x.classList.contains('history-edited') ? '✎ ' : '') + x.dataset.seed; }");

    private static ILocator StatusAction(SongPage page, string name) => page.Page.Locator("#status-actions").GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    [Test]
    public async Task TheFirstEdit_PutsItsEntryAboveTheOriginal_TheSongUneditedTakesItOut_AndUndoBringsItBack()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var seed = await page.Seed();

        await DropSecond(page);
        await page.Until(async () => await Edited(page).CountAsync() == 1, "the ✎ entry added");
        var list = await List(page);
        await Assert.That(list[0]).IsEqualTo($"✎ {seed}");
        await Assert.That(list[1]).IsEqualTo(seed);
        await Assert.That(await CurrentItem(page)).IsEqualTo($"✎ {seed}");

        // the song's own order again (D5): the ✎ entry out, the original the song on the page
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Remade(page, () => page.Page.Locator("#map-changes").GetByRole(AriaRole.Button, new() { Name = "Restore the song's order" }).ClickAsync());
        await page.Until(async () => await Edited(page).CountAsync() == 0, "the ✎ entry taken out");
        await Assert.That(await CurrentItem(page)).IsEqualTo(seed);
        await Assert.That(await page.Seed()).IsEqualTo(seed);

        // and an Undo bringing the edits back puts it back in its place
        await Remade(page, () => page.Page.Locator(".map-header .map-undo").ClickAsync());
        await page.Until(async () => await Edited(page).CountAsync() == 1, "the ✎ entry back");
        list = await List(page);
        await Assert.That(list[0]).IsEqualTo($"✎ {seed}");
        await Assert.That(list[1]).IsEqualTo(seed);
        await Assert.That(await CurrentItem(page)).IsEqualTo($"✎ {seed}");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task NextThenPrevious_LandsOnTheEditedEntry_AndBackToYourEditedSongReplaysItWithItsUndo()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var seed = await page.Seed();
        await DropSecond(page);
        await page.Until(async () => await Edited(page).CountAsync() == 1, "the ✎ entry added");

        // Next, on the song page: a new song, the edited one left in So far
        await page.CloseMap();
        await page.Page.Locator("#next").ClickAsync();
        await page.Until(async () => await page.Seed() is var now && now != "" && !now.StartsWith(seed) && await page.IsGenerateEnabled(), "the next song");
        await page.Until(async () => (await page.Status()).StartsWith("Left your edited song; it is in So far ✎."), "the edited song said to be left");
        await Assert.That(await StatusAction(page, "Back to your edited song").CountAsync()).IsEqualTo(1);
        var next = await page.Seed();

        // Previous lands on the ✎ entry, its edits and its changes to undo with it
        await page.Page.Locator("#previous").ClickAsync();
        await page.Until(async () => await CurrentItem(page) == $"✎ {seed}", "the ✎ entry the song on the page");
        await page.Until(async () => await page.Seed() == $"{seed} ✎", "the edited song back");
        await page.Page.Locator("#map").ClickAsync();
        await page.Until(async () => await Ghosts(page).CountAsync() == 1, "the map showing its dropped section");
        await Assert.That(await page.Page.Locator(".map-header .map-undo").IsEnabledAsync()).IsTrue();

        // Next to the newer song, and Back to your edited song
        await page.CloseMap();
        await page.Page.Locator("#next").ClickAsync();
        await page.Until(async () => await page.Seed() == next, "the newer song again");
        await page.Until(() => StatusAction(page, "Back to your edited song").IsVisibleAsync(), "Back to your edited song offered");
        await Assert.That(await page.Page.Locator(".map-header .map-undo").IsDisabledAsync()).IsTrue();
        await StatusAction(page, "Back to your edited song").ClickAsync();
        await page.Until(async () => await page.Seed() == $"{seed} ✎", "the edited song back");
        await Assert.That(await CurrentItem(page)).IsEqualTo($"✎ {seed}");
        await page.Until(() => page.Page.Locator(".map-header .map-undo").IsEnabledAsync(), "its changes to undo back");
        await page.Page.Locator("#map").ClickAsync();
        await page.Until(async () => await Ghosts(page).CountAsync() == 1, "the map showing its dropped section");

        // its Undo takes the drop back, the song unedited again
        var request = await Remade(page, () => page.Page.Locator(".map-header .map-undo").ClickAsync());
        if (request is not null) await Assert.That(Order(request)).IsEqualTo("none");
        await page.Until(async () => await Edited(page).CountAsync() == 0, "the ✎ entry taken out");
        await Assert.That(await page.Seed()).IsEqualTo(seed);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task WhileTheMapIsOpen_TheSongDoesNotGoOnToTheNextAtItsEnd()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        if (await page.Page.Locator("#autoplay").GetAttributeAsync("aria-pressed") != "true")
            await page.Page.Locator("#autoplay").ClickAsync();
        await OpenMap(page);
        await page.Playable();
        var seed = await page.Seed();

        // played by the map's header while it is open, by the song panel's once it is closed
        async Task PlayToTheEnd()
        {
            await (await page.Page.Locator(".map").IsVisibleAsync() ? page.Page.Locator(".map-header").GetByRole(AriaRole.Button, new() { Name = "Play", Exact = true }) : page.Page.Locator("#play")).ClickAsync();
            await page.Until(async () => await page.Page.Locator("#play").GetAttributeAsync("aria-label") == "Pause", "the song playing");
            await page.Page.EvaluateAsync("() => { const seek = document.getElementById('seek'); seek.value = '0.997'; seek.dispatchEvent(new Event('change')); }");
            await page.Until(async () => await page.Page.Locator("#play").GetAttributeAsync("aria-label") == "Play", "the song ending", 20);
        }

        var before = page.Requests.Count;
        await PlayToTheEnd();
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Since(before).Count).IsEqualTo(0);
        await Assert.That(await page.Seed()).IsEqualTo(seed);

        // and with it closed, the next song comes, as autoplay has it
        await page.CloseMap();
        await PlayToTheEnd();
        await page.Until(async () => await page.Seed() != seed, "the next song", 15);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AnEditedSong_IsNamedWithItsMark_AndItsRatingsAreDisabledWithTheirLine()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var seed = await page.Seed();
        await page.Until(() => page.Page.Locator("#like").IsEnabledAsync(), "the song's ratings offered");
        await Assert.That(await page.Page.Locator("#ratings-note").IsHiddenAsync()).IsTrue();

        await DropSecond(page);
        await page.Until(async () => await page.Seed() == $"{seed} ✎", "the name marked");
        await Assert.That(await page.Page.Locator("#seed").GetAttributeAsync("title")).Contains(seed);
        await Assert.That(await page.Page.Locator("#like").IsDisabledAsync()).IsTrue();
        await Assert.That(await page.Page.Locator("#dislike").IsDisabledAsync()).IsTrue();
        // named so in the view's header too
        await Assert.That(await page.Page.Locator(".map-name").TextContentAsync()).IsEqualTo($"{seed} ✎");

        // ← Song keeps the edits, the button saying so, and the line under the ratings
        await page.CloseMap();
        await Assert.That(await page.Page.Locator("#map").TextContentAsync()).IsEqualTo("Map & edit ✎");
        await Assert.That(await page.Seed()).IsEqualTo($"{seed} ✎");
        var note = page.Page.Locator("#ratings-note");
        await Assert.That(await note.IsVisibleAsync()).IsTrue();
        await Assert.That(await note.TextContentAsync()).IsEqualTo("Ratings are for songs as RMG made them.");
        await Assert.That(await page.Page.Locator("#like").GetAttributeAsync("aria-describedby")).IsEqualTo("ratings-note");
        await Assert.That(await page.Page.Locator("#dislike").GetAttributeAsync("aria-describedby")).IsEqualTo("ratings-note");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The space between two boxes one above the other, in pixels.</summary>
    private static async Task<double> Gap(ILocator above, ILocator below)
    {
        var (top, bottom) = (await above.BoundingBoxAsync(), await below.BoundingBoxAsync());
        return bottom!.Y - (top!.Y + top.Height);
    }

    [Test]
    public async Task TheSongPanelsRows_KeepTheirGap_WithTheRatingsLineBetweenThemOrNot()
    {
        await using var page = await SongPage.Open(site);
        var (song, note, transport) = (page.Page.Locator(".song-row"), page.Page.Locator("#ratings-note"), page.Page.Locator(".row.transport"));
        await page.FirstSong();
        await Assert.That(await note.IsHiddenAsync()).IsTrue();
        await Assert.That(await Gap(song, transport)).IsEqualTo(16).Within(0.5);

        // an edited song's line under its ratings, between the two rows, the transport still apart from it
        await OpenMap(page);
        await DropSecond(page);
        await page.CloseMap();
        await page.Until(() => note.IsVisibleAsync(), "the ratings' line shown");
        await Assert.That(await Gap(note, transport)).IsEqualTo(16).Within(0.5);
        await Assert.That(await Gap(song, note)).IsGreaterThan(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task SaveACopy_AddsASecondEntry_ShowingWhenItWasSaved()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        var seed = await page.Seed();
        await DropSecond(page);
        await page.Until(async () => await Edited(page).CountAsync() == 1, "the ✎ entry added");

        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await page.Page.Locator("#map-changes").GetByRole(AriaRole.Button, new() { Name = "Save a copy in So far" }).ClickAsync();
        await page.Until(async () => await Edited(page).CountAsync() == 2, "a copy added");
        var copy = Edited(page).Nth(1);
        await Assert.That(await copy.GetAttributeAsync("data-copy")).IsNotNull();
        await Assert.That(await copy.Locator(".history-open").TextContentAsync()).Matches($"^{seed} ✎ \\d");
        // the copy kept the same edits, the song on the page still the live entry
        await Assert.That(await copy.GetAttributeAsync("data-entry")).StartsWith(await Edited(page).First.GetAttributeAsync("data-entry") + ":");
        await Assert.That(await Edited(page).First.GetAttributeAsync("aria-current")).IsEqualTo("true");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task Share_LinksTheEdits_AndTheLinkOpensTheEditedSongInAFreshPage()
    {
        await using var page = await SongPage.Open(site);
        await page.Page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await OpenMap(page);
        var seed = await page.Seed();
        var dropped = Order((await DropSecond(page))!);

        await page.CloseMap();
        await page.Page.Locator("#share").ClickAsync();
        await page.Until(async () => await page.Page.Locator("#share-label").TextContentAsync() == "Copied", "the link copied");
        var copied = await page.Page.EvaluateAsync<string>("() => navigator.clipboard.readText()");
        // the song's link, not the editing view's, its edits and version in its fragment
        var asked = new Uri(copied).Query.TrimStart('?').Split('&').Select(x => x.Split('=')).ToDictionary(x => x[0], x => Uri.UnescapeDataString(x[1]));
        await Assert.That(asked["song"]).IsEqualTo(seed);
        await Assert.That(asked.ContainsKey("edits")).IsFalse();
        await Assert.That(new Uri(copied).Fragment).DoesNotContain("edit&").And.DoesNotEndWith("&edit");
        asked = new Uri(copied).Fragment.TrimStart('#').Split('&').Select(x => x.Split('=')).ToDictionary(x => x[0], x => Uri.UnescapeDataString(x[1]));
        await Assert.That(asked.ContainsKey("edits")).IsTrue();
        // the version it was made in: the songs' number and the edited songs' fingerprint
        await Assert.That(asked["v"]).Matches(@"^\d+\.\d+\.\d{3,}-[0-9A-F]{8}$");
        await Assert.That(await page.Status()).Contains("After RMG updates, this link may play a different-sounding song; your changes are kept, and your takes change most. The .mid keeps it as you hear it.");

        // the link in a page of its own: the song made with its order, its ✎ entry, and the line saying so
        await using var opened = await SongPage.Open(site, SongPage.PathOf(copied));
        await opened.FirstSong();
        await opened.Until(async () => (await opened.Status()).StartsWith("An edited song: 1 change."), "the edited link said");
        var first = opened.Requests.First(x => x.Ended == "200");
        await Assert.That(Order(first)).IsEqualTo(dropped);
        await Assert.That(await opened.Seed()).IsEqualTo($"{seed} ✎");
        await Assert.That(await Edited(opened).CountAsync()).IsEqualTo(1);
        await Assert.That(await CurrentItem(opened)).IsEqualTo($"✎ {seed}");

        // Map & edit opening on Changes
        await StatusAction(opened, "Map & edit").ClickAsync();
        await opened.Until(async () => await opened.Page.Locator("#map-changes-tab").GetAttributeAsync("aria-selected") == "true", "the map open on Changes");
        await opened.Until(async () => await opened.Page.Locator("#map-changes .map-order-row .map-line").CountAsync() == 1, "the drop listed");
        await Assert.That(page.Errors).IsEmpty();
        await Assert.That(opened.Errors).IsEmpty();
    }

    [Test]
    public async Task AnEditedLinkWhoseOrderIsRefused_PlaysTheSongsOwn_AndListsItsChangesUnderFromTheLink()
    {
        // an order on sections of a role the server does not know, which it refuses
        const string edits = """{"form":{"base":{"sectionIds":[0,1],"roles":{"0":"nonsense","1":"verse"},"pass":0,"intro":"none"},"playsLean":0,"changes":[{"kind":"drop","id":{"base":0,"copy":0}}]}}""";
        var text = Convert.ToBase64String(Encoding.UTF8.GetBytes(edits)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        await using var page = await SongPage.Open(site, $"?song=7Fq2&edits={text}");
        await page.FirstSong();

        await page.Until(async () => (await page.Status()).Contains("Its order could not be used: the song's original order plays"), "the order said not used");
        await Assert.That(await page.Status()).StartsWith("An edited song: 1 change, 1 not applied.");
        await Assert.That(page.Requests.Any(x => x.Ended == "400" && Order(x) != "none")).IsTrue();
        await Assert.That(Order(page.Requests.Last(x => x.Ended == "200"))).IsEqualTo("none");
        await Assert.That(await Edited(page).CountAsync()).IsEqualTo(1);

        await StatusAction(page, "Map & edit").ClickAsync();
        await page.Until(async () => await page.Page.Locator("#map-changes-tab").GetAttributeAsync("aria-selected") == "true", "the map open on Changes");
        var skipped = page.Page.Locator("#map-changes .map-not-applied");
        await page.Until(() => skipped.IsVisibleAsync(), "Not applied shown");
        await Assert.That(await skipped.Locator(".map-reason").AllTextContentsAsync()).Contains("From the link, not used");
        await Assert.That(await skipped.Locator(".map-line").First.TextContentAsync()).StartsWith("dropped the ");

        // its ✕ takes it out: the song unedited again
        await skipped.Locator(".map-line button").First.ClickAsync();
        await page.Until(async () => await Edited(page).CountAsync() == 0, "the ✎ entry taken out");
        await Assert.That(await page.Seed()).IsEqualTo("7Fq2");
        await Assert.That(page.Errors.Where(x => !x.Contains("400"))).IsEmpty();
    }

    [Test]
    public async Task AnEditedLinksTakesThisVersionCannotPlay_AreSetAsideUnderFromTheLink_AndTheRestPlays()
    {
        // a take of the drums, one of a section the song has not, and three this version cannot play: of a part it has not,
        // not a take at all, and a second at the drums' address
        const string edits = """{"takes":[{"section":0,"role":"verse","part":"drum","take":1},{"section":99,"role":"bridge","part":null,"take":1},"""
            + """{"section":0,"role":"verse","part":"kazoo","take":1},{"section":"x","take":-1},{"section":0,"role":"verse","part":"drum","take":3}]}""";
        var text = Convert.ToBase64String(Encoding.UTF8.GetBytes(edits)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        await using var page = await SongPage.Open(site, $"?song=7Fq2&edits={text}");
        await page.FirstSong();

        // the song made at once with the two it can play, and said as edited, every take counted
        await page.Until(async () => (await page.Status()).StartsWith("An edited song: 5 changes"), "the edited link said");
        var asked = page.Requests.Where(x => x.Ended is not null).ToArray();
        await Assert.That(asked.Select(x => x.Ended)).IsEquivalentTo(["200"]);
        var sent = asked[0].Body.GetProperty("takes").EnumerateArray().Select(x => $"{x.GetProperty("section").GetInt64()} {x.GetProperty("part")} {x.GetProperty("take").GetInt64()}").ToArray();
        await Assert.That(sent).IsEquivalentTo(["0 drum 1", "99  1"]);
        await Assert.That(await Edited(page).CountAsync()).IsEqualTo(1);

        // the three under From the link, not used, the section's take under its own reason
        await StatusAction(page, "Map & edit").ClickAsync();
        await page.Until(async () => await page.Page.Locator("#map-changes-tab").GetAttributeAsync("aria-selected") == "true", "the map open on Changes");
        var skipped = page.Page.Locator("#map-changes .map-not-applied");
        await page.Until(() => skipped.IsVisibleAsync(), "Not applied shown");
        var reasons = await skipped.Locator(".map-reason").AllTextContentsAsync();
        await Assert.That(reasons).Contains("From the link, not used");
        await Assert.That(reasons).Contains("The song has no bridge now");
        var unused = skipped.Locator(".map-lines").Nth(reasons.ToList().IndexOf("From the link, not used")).Locator(".map-line");
        await Assert.That(await unused.Locator("span").AllTextContentsAsync()).IsEquivalentTo(["a take of \"kazoo\"", "a take", "a take of the drums"]);

        // its ✕ takes one out, the song made again by nothing
        var before = page.Requests.Count;
        await unused.First.Locator("button").ClickAsync();
        await page.Until(async () => await unused.CountAsync() == 2, "one taken out");
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Since(before)).IsEmpty();
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The server's version, the songs' number and the first 8 hex digits of its edited songs' fingerprint, as an edited link names them.</summary>
    private async Task<(string Number, string Edited)> ServersVersion()
    {
        using var client = new HttpClient();
        var version = JsonDocument.Parse(await client.GetStringAsync(new Uri(site.Address, "api/version"))).RootElement;
        return (version.GetProperty("version").GetString()!, version.GetProperty("edited").GetString()![..8]);
    }

    [Test]
    [Arguments("earlier", "An edited song, made with an earlier RMG: the song itself may sound different. 1 change.")]
    [Arguments("other edited", "An edited song, made with an earlier RMG: its takes may sound different. 1 change.")]
    [Arguments("this", "An edited song: 1 change.")]
    public async Task AnEditedLink_SaysWhatMaySoundDifferent_ByTheVersionItWasMadeIn(string made, string said)
    {
        var (number, edited) = await ServersVersion();
        var version = made switch { "earlier" => $"0.0.000-{edited}", "other edited" => $"{number}-00000000", _ => $"{number}-{edited}" };
        await using var page = await SongPage.Open(site, $"{KeyedLink()}&v={version}");
        await page.FirstSong();
        await page.Until(async () => (await page.Status()).StartsWith("An edited song"), "the edited link said");
        await Assert.That(await page.Status()).StartsWith(said);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AnEditedEntry_MadeBeforeTheEditedSongsChanged_SaysItsTakesMaySoundDifferent_WhenPlayedFromSoFar()
    {
        var (number, edited) = await ServersVersion();
        await using var page = await SongPage.Open(site, $"{KeyedLink()}&v={number}-{edited}");
        await page.FirstSong();
        await page.Until(async () => await Edited(page).CountAsync() == 1, "the link's ✎ entry");
        // the entry kept as one made before the edited songs changed, as after an update
        const string older = """
            () => {
                const songs = JSON.parse(localStorage.getItem('rmg.songs'));
                const at = songs.findIndex(x => x.split(':').length >= 4);
                const fields = songs[at].split(':');
                const edits = JSON.parse(atob(fields[3].replace(/-/g, '+').replace(/_/g, '/')));
                if (typeof edits.v !== 'string' || !edits.v.includes('-')) throw new Error(`no version in the entry: ${JSON.stringify(edits)}`);
                edits.v = edits.v.split('-')[0] + '-00000000';
                fields[3] = btoa(JSON.stringify(edits)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
                songs[at] = fields.join(':');
                localStorage.setItem('rmg.songs', JSON.stringify(songs));
            }
            """;
        await page.Page.EvaluateAsync(older);

        // a new visit, its own song first, and the entry played from So far
        await page.Page.GotoAsync("/");
        await page.Until(async () => await page.Seed() is var seed && seed != "" && !seed.EndsWith('✎') && await page.IsGenerateEnabled(), "the visit's own song");
        await Edited(page).First.Locator(".history-open").ClickAsync();
        await page.Until(async () => await page.Seed() == "7Fq2 ✎", "the edited song back");
        await page.Until(async () => (await page.Status()).StartsWith("An edited song, made with an earlier RMG: its takes may sound different. 1 change."), "the entry said made earlier");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task Clear_TakesTheEditedEntries()
    {
        await using var page = await SongPage.Open(site);
        await OpenMap(page);
        await DropSecond(page);
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await page.Page.Locator("#map-changes").GetByRole(AriaRole.Button, new() { Name = "Save a copy in So far" }).ClickAsync();
        await page.Until(async () => await Edited(page).CountAsync() == 2, "a copy added");

        await page.CloseMap();
        await page.Page.Locator("#clear-history").ClickAsync();
        await Assert.That(await Edited(page).CountAsync()).IsEqualTo(0);
        await Assert.That(await page.Page.Locator("#history > *").CountAsync()).IsEqualTo(0);
        await Assert.That(await page.Page.EvaluateAsync<string?>("() => localStorage.getItem('rmg.songs')")).IsNull();
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>An edited link of song 7Fq2, its key its own value, which every version reads, its edits in its query, as links before the fragment held them.</summary>
    private static string KeyedLink() => $"?song=7Fq2&edits={KeyEdits(3)}";

    /// <summary>The edits of song 7Fq2 with a key of its own, as encodeEdits writes them.</summary>
    private static string KeyEdits(int key) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes("{\"values\":{\"key\":" + key + "}}")).Replace('+', '-').Replace('/', '_').TrimEnd('=');

    private static Task<string> Hash(SongPage page) => page.Page.EvaluateAsync<string>("() => location.hash");

    /// <summary>The key the last song made was asked for with.</summary>
    private static int? KeyAsked(SongPage page) =>
        page.Requests.LastOrDefault(x => x.Ended == "200")?.Body is { } body && body.TryGetProperty("key", out var key) && key.ValueKind == JsonValueKind.Number ? key.GetInt32() : null;

    [Test]
    public async Task AnEditedLinkOfTheQuery_Opens_AndTheAddressMovesItsEditsToTheFragment()
    {
        await using var page = await SongPage.Open(site, KeyedLink());
        await page.FirstSong();
        await page.Until(async () => (await page.Status()).StartsWith("An edited song: 1 change."), "the edited link said");
        await Assert.That(KeyAsked(page)).IsEqualTo(3);
        await page.Until(async () => (await Hash(page)).StartsWith($"#edits={KeyEdits(3)}&v="), "the edits moved to the fragment");
        await Assert.That(new Uri(page.Page.Url).Query).DoesNotContain("edits=");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AnEditedLinkOfTheFragment_Opens_TheMapKeepsItsEdits_AndAnotherGivenInTheTab_IsOpened()
    {
        await using var page = await SongPage.Open(site, $"?song=7Fq2#edits={KeyEdits(3)}");
        await page.FirstSong();
        await page.Until(async () => (await page.Status()).StartsWith("An edited song: 1 change."), "the edited link said");
        await Assert.That(KeyAsked(page)).IsEqualTo(3);

        // the editing view's address its edits and its edit
        await page.Page.Locator("#map").ClickAsync();
        await page.Until(() => page.Page.Locator(".map").IsVisibleAsync(), "the view open");
        await page.Until(async () => await Hash(page) is var hash && hash.StartsWith($"#edits={KeyEdits(3)}&") && hash.EndsWith("&edit"), "the view's address with the edits");

        // another edited link of the same song pasted into the tab, its fragment alone another: opened
        var asked = page.Requests.Count;
        await page.Page.EvaluateAsync("hash => { location.hash = hash; }", $"#edits={KeyEdits(5)}");
        await page.Until(() => page.Requests.Skip(asked).Any(x => x.Ended == "200"), "the other link's song", 15);
        await page.Until(async () => (await page.Status()).StartsWith("An edited song: 1 change."), "the other link said");
        await Assert.That(KeyAsked(page)).IsEqualTo(5);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task OnATouchScreen_AnEditedEntrysMore_OpensAMenu_WhoseRemoveTakesItOut()
    {
        await using var page = await SongPage.Open(site, KeyedLink(), phone: true);
        await page.FirstSong();
        await page.Until(async () => await Edited(page).CountAsync() == 1, "the link's ✎ entry");
        var entry = Edited(page).First;
        var more = entry.Locator(".history-more");
        // no hover to show the ✕: the ⋯ instead
        await Assert.That(await entry.Locator(".history-remove").IsHiddenAsync()).IsTrue();
        await Assert.That(await more.IsVisibleAsync()).IsTrue();
        await Assert.That(await more.GetAttributeAsync("aria-haspopup")).IsEqualTo("menu");

        // a tap opens its menu, a tap elsewhere closes it
        await more.TapAsync();
        var menu = entry.GetByRole(AriaRole.Menu);
        await page.Until(() => menu.IsVisibleAsync(), "the entry's menu");
        await Assert.That(await more.GetAttributeAsync("aria-expanded")).IsEqualTo("true");
        await Assert.That(await menu.GetByRole(AriaRole.Menuitem).AllTextContentsAsync()).IsEquivalentTo(["Remove from So far"]);
        await page.Page.Locator("#seed").TapAsync();
        await page.Until(async () => await menu.CountAsync() == 0, "the menu closed");
        await Assert.That(await more.GetAttributeAsync("aria-expanded")).IsEqualTo("false");

        // and again, its Remove from So far taking the entry out
        await more.TapAsync();
        await page.Until(() => menu.IsVisibleAsync(), "the entry's menu again");
        await menu.GetByRole(AriaRole.Menuitem, new() { Name = "Remove from So far" }).TapAsync();
        await page.Until(async () => await Edited(page).CountAsync() == 0, "the ✎ entry taken out");
        await Assert.That(page.Errors).IsEmpty();
    }
}
