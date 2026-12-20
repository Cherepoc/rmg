using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>The operator's pages and what they ask for, served only with the admin area's credentials.</summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class AdminTest(Site site)
{
    /// <summary>
    ///     Each case guessing from a network of its own, told by the address the loopback proxy forwards, so that its
    ///     pauses hold neither another case's turn nor the loopback's, which the browser's admin pages wait on.
    /// </summary>
    [Test]
    [Arguments("admin/", "203.0.113.51")]
    [Arguments("admin/dashboard.html", "203.0.113.52")]
    [Arguments("admin/api/summary", "203.0.113.53")]
    public async Task TheAdminArea_AsksForItsCredentials_AndRefusesOthers(string path, string network)
    {
        using var client = new HttpClient { BaseAddress = site.Address };
        client.DefaultRequestHeaders.Add("X-Forwarded-For", network);
        var refused = await client.GetAsync(path);
        await Assert.That((int)refused.StatusCode).IsEqualTo(401);
        await Assert.That(refused.Headers.WwwAuthenticate.ToString()).StartsWith("Basic");

        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new("Basic", Convert.ToBase64String("admin:wrong"u8.ToArray()));
        await Assert.That((int)(await client.SendAsync(request)).StatusCode).IsEqualTo(401);

        // two wrong guesses at once answered one after the other, a pause each
        var guessing = System.Diagnostics.Stopwatch.StartNew();
        var guesses = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ =>
        {
            var guess = new HttpRequestMessage(HttpMethod.Get, path);
            guess.Headers.Authorization = new("Basic", Convert.ToBase64String("admin:guess"u8.ToArray()));
            return client.SendAsync(guess);
        }));
        foreach (var guess in guesses)
            await Assert.That((int)guess.StatusCode).IsEqualTo(401);
        // the server's pause a second (AdminArea.WrongPasswordPause)
        await Assert.That(guessing.Elapsed).IsGreaterThanOrEqualTo(TimeSpan.FromSeconds(1.95));

        request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new("Basic", Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"admin:{Site.Token}")));
        await Assert.That((int)(await client.SendAsync(request)).StatusCode).IsEqualTo(200);

        // a right guess sent beside a wrong one answered after the wrong one's pause, not at once: two wrong guesses
        // sent together, and the right one only once the first is answered, when the other, waiting a second behind
        // it, is known to hold the turn
        var waiting = Enumerable.Range(0, 2).Select(_ =>
        {
            var wrong = new HttpRequestMessage(HttpMethod.Get, path);
            wrong.Headers.Authorization = new("Basic", Convert.ToBase64String("admin:guess"u8.ToArray()));
            return client.SendAsync(wrong);
        }).ToArray();
        await Task.WhenAny(waiting);
        var right = new HttpRequestMessage(HttpMethod.Get, path);
        right.Headers.Authorization = new("Basic", Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"admin:{Site.Token}")));
        var answering = System.Diagnostics.Stopwatch.StartNew();
        await Assert.That((int)(await client.SendAsync(right)).StatusCode).IsEqualTo(200);
        await Assert.That(answering.Elapsed).IsGreaterThanOrEqualTo(TimeSpan.FromSeconds(0.6));
        await Task.WhenAll(waiting);
    }

    /// <summary>
    ///     A network's wrong guesses hold its own turn only, so that one guessing cannot keep the operator out from another,
    ///     and a network is an IPv4 address or an IPv6 /48, as the daily caps count one, whichever of its /64s it guesses from.
    /// </summary>
    [Test]
    [Arguments("203.0.113.41", "203.0.113.41", "198.51.100.41")]
    [Arguments("2001:db8:41:1::1", "2001:db8:41:2::1", "2001:db8:42:1::1")]
    public async Task AWrongGuess_HoldsItsNetworksTurn_NotAnothers(string guessing, string sameNetwork, string otherNetwork)
    {
        using var client = new HttpClient { BaseAddress = site.Address };
        var guesses = Enumerable.Range(0, 3).Select(_ => client.SendAsync(Asking("guess", guessing))).ToArray();
        // the first answered after its pause, when the others, sent with it, are known to hold the turn
        await Task.WhenAny(guesses);

        var answering = System.Diagnostics.Stopwatch.StartNew();
        await Assert.That((int)(await client.SendAsync(Asking(Site.Token, otherNetwork))).StatusCode).IsEqualTo(200);
        await Assert.That(answering.Elapsed).IsLessThan(TimeSpan.FromSeconds(0.6));
        // and a right guess from the guessing network waits behind them
        answering.Restart();
        await Assert.That((int)(await client.SendAsync(Asking(Site.Token, sameNetwork))).StatusCode).IsEqualTo(200);
        await Assert.That(answering.Elapsed).IsGreaterThanOrEqualTo(TimeSpan.FromSeconds(0.6));
        foreach (var guess in await Task.WhenAll(guesses))
            await Assert.That((int)guess.StatusCode).IsEqualTo(401);
    }

    /// <summary>
    ///     A network's guesses past those that may wait their turn (AdminArea.MostWaitingGuesses) refused at once, unchecked,
    ///     so that guesses queued a pause apart hold no more of the server.
    /// </summary>
    [Test]
    public async Task GuessesPastThoseThatMayWait_AreRefusedAtOnce()
    {
        using var client = new HttpClient { BaseAddress = site.Address };
        var answering = System.Diagnostics.Stopwatch.StartNew();
        var guesses = Enumerable.Range(0, 5).Select(_ => client.SendAsync(Asking("guess", "203.0.113.61"))).ToArray();
        var first = await await Task.WhenAny(guesses);
        await Assert.That((int)first.StatusCode).IsEqualTo(429);
        await Assert.That(answering.Elapsed).IsLessThan(TimeSpan.FromSeconds(0.6));
        await Assert.That((await Task.WhenAll(guesses)).Select(x => (int)x.StatusCode).Order()).IsEquivalentTo([401, 401, 401, 401, 429], CollectionOrdering.Matching);
    }

    // a password offered from a network told by the address the loopback proxy forwards, which the server believes
    private static HttpRequestMessage Asking(string password, string address)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "admin/api/summary");
        request.Headers.Authorization = new("Basic", Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"admin:{password}")));
        request.Headers.Add("X-Forwarded-For", address);
        return request;
    }

    [Test]
    public async Task TheAdminPage_LinksToTheDashboard()
    {
        await using var page = await SongPage.Open(site, "admin/", admin: true);
        await page.Page.Locator("a[href='dashboard.html']").ClickAsync();
        await Assertions.Expect(page.Page.Locator("h1")).ToHaveTextAsync("Analytics");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheDashboard_TellsTheEditorsUse_ApartFromTheSeeds()
    {
        await using var page = await SongPage.Open(site, "admin/", admin: true);
        // the server's summary with the editor used
        await page.Page.RouteAsync("**/api/summary**", async route =>
        {
            var summary = System.Text.Json.Nodes.JsonNode.Parse(await (await route.FetchAsync()).TextAsync())!;
            summary["editor"] = System.Text.Json.Nodes.JsonNode.Parse(
                """{"visitors":2,"counts":[{"name":"edit","detail":"take","events":3,"visitors":1},{"name":"map_opened","detail":null,"events":2,"visitors":2},{"name":"play","detail":null,"events":1,"visitors":1}]}""");
            await route.FulfillAsync(new RouteFulfillOptions { ContentType = "application/json", Body = summary.ToJsonString() });
        });
        await page.Page.GotoAsync(new Uri(site.Address, "admin/dashboard.html").ToString());

        var editor = page.Page.Locator("#editor-panel");
        await Assertions.Expect(editor).ToBeVisibleAsync();
        await Assert.That(await editor.Locator("thead th").First.TextContentAsync()).IsEqualTo("What (2 visitors)");
        await Assert.That(await editor.Locator("tbody tr").EvaluateAllAsync<string[]>("rows => rows.map(r => [...r.cells].map(c => c.textContent).join('|'))"))
            .IsEquivalentTo(["Made a change|take|3|1", "Opened the map||2|2", "Edited song played||1|1"], CollectionOrdering.Matching);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheDashboard_TellsTheRatingsByGenre_AndARatedSongsGenre()
    {
        await using var page = await SongPage.Open(site, "admin/", admin: true);
        // the server's summary with songs rated in genres
        await page.Page.RouteAsync("**/api/summary**", async route =>
        {
            var summary = System.Text.Json.Nodes.JsonNode.Parse(await (await route.FetchAsync()).TextAsync())!;
            summary["ratedVersion"] = "0.7.000";
            summary["rated"] = System.Text.Json.Nodes.JsonNode.Parse("""[{"seed":"1","identity":"","genre":"rock","likes":0,"dislikes":1}]""");
            summary["ratedGenres"] = System.Text.Json.Nodes.JsonNode.Parse(
                """[{"genre":"own","songs":2,"likes":2,"dislikes":0},{"genre":"rock","songs":1,"likes":0,"dislikes":1},{"genre":"","songs":1,"likes":1,"dislikes":0}]""");
            await route.FulfillAsync(new RouteFulfillOptions { ContentType = "application/json", Body = summary.ToJsonString() });
        });
        await page.Page.GotoAsync(new Uri(site.Address, "admin/dashboard.html").ToString());

        var genres = page.Page.Locator("#genres-panel");
        await Assertions.Expect(genres).ToBeVisibleAsync();
        await Assert.That(await genres.Locator("tbody tr td:first-child").AllTextContentsAsync()).IsEquivalentTo(["made on the page", "rock", "none"], CollectionOrdering.Matching);
        await Assert.That(await page.Page.Locator("#rated tbody tr td").AllTextContentsAsync()).IsEquivalentTo(["1", "drawn", "rock", "0", "1"], CollectionOrdering.Matching);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A refusal's own message is shown, a busy server's say, not its status's name.</summary>
    [Test]
    public async Task ARefusal_TellsTheServersMessage()
    {
        await using var page = await SongPage.Open(site, "admin/", admin: true);
        await page.Page.RouteAsync("**/api/songs/describe**", route => route.FulfillAsync(new RouteFulfillOptions
        {
            Status = 503, ContentType = "application/problem+json",
            Body = """{"title":"Service Unavailable","status":503,"detail":"The server is busy making other songs."}"""
        }));
        await page.Page.Locator("#song-link").FillAsync($"{site.Address}?song=1A");
        await page.Page.Locator("#describe").ClickAsync();

        await Assertions.Expect(page.Page.Locator("#describe-status")).ToHaveTextAsync("The server is busy making other songs.");
    }

    [Test]
    public async Task ASongsLink_IsDescribed_AsTextToCopy()
    {
        await using var page = await SongPage.Open(site, "admin/", admin: true);
        await page.Page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await page.Page.Locator("#song-link").FillAsync($"{site.Address}?song=1A");
        await page.Page.Locator("#describe").ClickAsync();

        var description = page.Page.Locator("#description");
        await Assertions.Expect(description).ToBeVisibleAsync(new() { Timeout = 30_000 });
        var text = await description.InputValueAsync();
        await Assert.That(text).StartsWith("# Song 1A (songs ");
        await Assert.That(text).Contains("## Form:");

        await page.Page.Locator("#copy").ClickAsync();
        await Assertions.Expect(page.Page.Locator("#describe-status")).ToHaveTextAsync("Copied.");
        await Assert.That(await page.Page.EvaluateAsync<string>("() => navigator.clipboard.readText()")).IsEqualTo(text);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A link to a song of a genre, a preset's, described as that genre's song.</summary>
    [Test]
    public async Task AGenreSongsLink_IsDescribed_InItsGenre()
    {
        await using var page = await SongPage.Open(site, "admin/", admin: true);
        await page.Page.Locator("#song-link").FillAsync($"{site.Address}?song=1A&genre=rock");
        await page.Page.Locator("#describe").ClickAsync();

        var description = page.Page.Locator("#description");
        await Assertions.Expect(description).ToBeVisibleAsync(new() { Timeout = 30_000 });
        await Assert.That(await description.InputValueAsync()).Contains("Genre: Rock");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     A link's settings that cannot be read are left out and said so, as the page at the link says, and its parameters
    ///     read trimmed, as the page reads them.
    /// </summary>
    [Test]
    public async Task ALinksUnreadableSettings_AreLeftOut_AndSaidSo()
    {
        await using var page = await SongPage.Open(site, "admin/", admin: true);
        string? asked = null;
        await page.Page.RouteAsync("**/api/songs/describe**", route =>
        {
            asked = route.Request.Url;
            return route.FulfillAsync(new RouteFulfillOptions { ContentType = "application/json", Body = """{"text":"# Song 1A","seed":"1A","songsVersion":"0.7.000"}""" });
        });
        await page.Page.Locator("#song-link").FillAsync($"{site.Address}?song=%201A%20&settings=Bcut&genre=rock%20");
        await page.Page.Locator("#describe").ClickAsync();

        await Assertions.Expect(page.Page.Locator("#describe-status")).ToContainTextAsync("settings could not be read");
        var query = System.Web.HttpUtility.ParseQueryString(new Uri(asked!).Query);
        await Assert.That(query["song"]).IsEqualTo("1A");
        await Assert.That(query["settings"]).IsNull();
        await Assert.That(query["genre"]).IsEqualTo("rock");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ALinkWithNoSong_IsSaidSo()
    {
        await using var page = await SongPage.Open(site, "admin/", admin: true);
        await page.Page.Locator("#song-link").FillAsync("not a seed!");
        await page.Page.Locator("#describe").ClickAsync();

        await Assertions.Expect(page.Page.Locator("#describe-status")).ToContainTextAsync("is not a seed");
        await Assert.That(await page.Page.Locator("#description").IsHiddenAsync()).IsTrue();
    }

    /// <summary>The admin area asks for its credentials however its path is written, a run of slashes in front or its case changed.</summary>
    [Test]
    [Arguments("admin/dashboard.html")]
    [Arguments("/admin/dashboard.html")]
    [Arguments("ADMIN/dashboard.html")]
    public async Task TheAdminArea_AsksForItsCredentials_HoweverItsPathIsWritten(string path)
    {
        using var client = new HttpClient();
        var response = await client.GetAsync(new Uri(site.Address.GetLeftPart(UriPartial.Authority) + "/" + path));
        await Assert.That((int)response.StatusCode).IsEqualTo(401);
    }

    [Test]
    public async Task TheOldDashboard_IsGone()
    {
        using var client = new HttpClient { BaseAddress = site.Address };
        await Assert.That((int)(await client.GetAsync("dashboard.html")).StatusCode).IsEqualTo(404);
    }
}
