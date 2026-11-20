namespace Rmg.Tests.Page;

/// <summary>The key, its mode and the chord playing, the tempo and the meter, beside the times, and the seek bar on a line of its own.</summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class HarmonyTest(Site site)
{
    private const string Shown = @"^[A-G][♯♭]? [A-Z][a-z]+( [a-z]+)* · ([A-G][♯♭]?\S*|N\.C\.) · \d+ BPM · \d+/\d+$";

    /// <summary>
    ///     The readout of a song not playing, written where a seek puts it; a playing song's is asked by
    ///     <see cref="TheKeyAndChord_FollowTheBar_AsAHandDragsIt" />.
    /// </summary>
    [Test]
    public async Task TheKeyChordTempoAndMeter_AreShown_AndFollowASeek()
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        var harmony = page.Page.Locator("#harmony");

        // what the file marks, every change and when, read from the song offered for download by the page's reader (harmony.js)
        var marked = await page.Page.EvaluateAsync<System.Text.Json.JsonElement>("""
            async (source) => {
                const { readHarmony } = await import(URL.createObjectURL(new Blob([source], { type: "text/javascript" })));
                const harmony = readHarmony(await (await fetch(document.getElementById("download").href)).arrayBuffer());
                return harmony.map((x) => ({ seconds: x.seconds, shown: `${x.key} · ${x.chord}` }));
            }
            """, File.ReadAllText(Path.Combine(Site.Root().FullName, "Rmg.WebApi", "Client", "harmony.js")));
        // its key and chord, which change at most a few times a second, as a tempo bent by rubato may every beat
        var changes = marked.EnumerateArray().Select(x => new Change(x.GetProperty("seconds").GetDouble(), x.GetProperty("shown").GetString()!))
            .Aggregate(new List<Change>(), (kept, x) =>
            {
                if (kept.Count == 0 || kept[^1].Shown != x.Shown) kept.Add(x);
                return kept;
            });

        // the readout of every place the bar is dragged to, the file's key and chord there, changing along the song: the place
        // the second the bar shows beside it, its key and chord known where neither changes within that second
        var (seen, checkedPlaces) = (new HashSet<string>(), 0);
        foreach (var at in Enumerable.Range(1, 19).Select(x => x * 0.05))
        {
            await page.Page.Locator("#seek").EvaluateAsync("(bar, at) => { bar.value = String(at); bar.dispatchEvent(new Event('input')); }", at);
            await page.Until(async () => System.Text.RegularExpressions.Regex.IsMatch(await harmony.TextContentAsync() ?? "", Shown), $"the key and chord at {at}");
            var readout = await page.Page.EvaluateAsync<string[]>("() => [document.getElementById('elapsed').textContent, document.getElementById('harmony').textContent]");
            var second = readout[0].Split(":").Select(int.Parse).ToArray() is var parts ? parts[0] * 60 + parts[1] : 0;
            if (!changes.Any(x => x.Seconds > second + 1e-3 && x.Seconds <= second + 1 + 1e-3))
            {
                await Assert.That(string.Join(" · ", readout[1].Split(" · ").Take(2))).IsEqualTo(changes.Last(x => x.Seconds <= second + 1e-3).Shown).Because($"the place {at}, at {readout[0]}");
                checkedPlaces++;
            }
            seen.Add(readout[1]);
        }

        await Assert.That(checkedPlaces).IsGreaterThanOrEqualTo(3);
        await Assert.That(seen.Count).IsGreaterThan(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>A change of the harmony the file marks, when it starts and the readout of it.</summary>
    private sealed record Change(double Seconds, string Shown);

    /// <summary>The seek bar on a line of its own, the time played and the song's length either side of it, the three as wide as the panel.</summary>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TheSeekBar_IsOnALineOfItsOwn_BetweenItsTimes_AsWideAsThePanel(bool phone)
    {
        await using var page = await SongPage.Open(site, phone: phone);
        await page.FirstSong();

        var measures = await page.Page.EvaluateAsync<double[]>("""
            () => {
                const box = (id) => document.getElementById(id).getBoundingClientRect();
                const panel = document.querySelector(".song-panel");
                const style = getComputedStyle(panel);
                const inner = panel.getBoundingClientRect().width - parseFloat(style.paddingLeft) - parseFloat(style.paddingRight);
                const middle = (r) => r.top + r.height / 2;
                const [elapsed, seek, total] = [box("elapsed"), box("seek"), box("total")];
                return [total.right - elapsed.left, inner, Math.max(Math.abs(middle(seek) - middle(elapsed)), Math.abs(middle(seek) - middle(total))),
                    elapsed.right <= seek.left && seek.right <= total.left ? 1 : 0, box("play").bottom - seek.top];
            }
            """);
        // the row the panel's width, the times either side of the bar on its line, and the line under the playing buttons
        await Assert.That(measures[0]).IsGreaterThanOrEqualTo(measures[1] - 2);
        await Assert.That(measures[2]).IsLessThan(8);
        await Assert.That(measures[3]).IsEqualTo(1);
        await Assert.That(measures[4]).IsLessThanOrEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The key and chord follow the bar as a hand drags it, playing or not, and stay where it is let go.</summary>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TheKeyAndChord_FollowTheBar_AsAHandDragsIt(bool playing)
    {
        await using var page = await SongPage.Open(site);
        await page.FirstSong();
        var harmony = page.Page.Locator("#harmony");
        // a song that opens on its drums alone shows none where it starts, so that none is waited for here
        if (playing)
        {
            await page.Page.Locator("#play").ClickAsync();
            await page.Until(async () => await page.Page.Locator("#play").GetAttributeAsync("aria-label") == "Pause", "the song playing");
        }

        var bar = (await page.Page.Locator("#seek").BoundingBoxAsync())!;
        double X(double share) => bar.X + 8 + (bar.Width - 16) * share;
        var y = bar.Y + bar.Height / 2;
        var seen = new List<string>();
        await page.Page.Mouse.MoveAsync((float)X(0.1), (float)y);
        await page.Page.Mouse.DownAsync();
        // nine places of a random song, so that a song on one chord at a few of them still shows another at some
        foreach (var share in new[] { 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8, 0.85, 0.9 })
        {
            await page.Page.Mouse.MoveAsync((float)X(share), (float)y, new() { Steps = 4 });
            seen.Add((await harmony.TextContentAsync())!);
        }

        await page.Page.Mouse.UpAsync();
        var after = (await harmony.TextContentAsync())!;
        Console.WriteLine($"seen while dragging: {string.Join(" | ", seen)}; let go of: {after}");
        // it changed as the bar moved, and shows the place it is let go of, its key and chord, as a playing song's tempo may
        // step on between the last move and the let-go; a playing song's may cross a change of chord there too, so it shows
        // a key and chord, where it is let go the seek bar's place below
        static string KeyAndChord(string shown) => string.Join(" · ", shown.Split(" · ").Take(2));
        await Assert.That(seen.Distinct().Count()).IsGreaterThan(1);
        if (playing)
            await Assert.That(System.Text.RegularExpressions.Regex.IsMatch(after, Shown)).IsTrue().Because(after);
        else
            await Assert.That(KeyAndChord(after)).IsEqualTo(KeyAndChord(seen[^1]));
        // and the song goes on from there, not from its start, whether or not the player had it yet
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(double.Parse(await page.Page.Locator("#seek").InputValueAsync(), System.Globalization.CultureInfo.InvariantCulture)).IsGreaterThan(0.8);
        await Assert.That(page.Errors).IsEmpty();
    }
}
