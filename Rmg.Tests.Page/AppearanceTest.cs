using System.Text.Json;
using Microsoft.Playwright;

namespace Rmg.Tests.Page;

/// <summary>
///     Edits for one appearance of a section (map.js, takes.js): the switch under the breadcrumbs, Every chorus or This
///     chorus, A toggling it in the grid and each selection keeping its own; the outline, the reach, over every appearance
///     at Every and the one selected at This; a take at This sent with its appearance, which plays it there alone; and its
///     badge boxed on that cell, in place of the take of every appearance it sets aside there.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class AppearanceTest(Site site)
{
    /// <summary>
    ///     The map of the song on the page opened, a song with a section that plays more than once, the answer the server
    ///     gave it (its view, its report and its file).
    /// </summary>
    private static async Task<JsonElement> OpenMap(SongPage page)
    {
        await page.FirstSong();
        var button = page.Page.Locator("#map");
        await page.Until(() => button.IsVisibleAsync(), "the map offered");
        var response = await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView);
        for (var tries = 0; ; tries++)
        {
            var answer = (await response.JsonAsync())!.Value.Clone();
            var view = answer.GetProperty("view");
            if (Target(view) is not null || tries == 16)
            {
                var blocks = view.GetProperty("form").GetProperty("sectionIds").GetArrayLength();
                await page.Until(async () => await page.Page.Locator(".map-blocks .map-block").CountAsync() == blocks, "the map showing the song's sections");
                return answer;
            }
            // the song panel's Generate, out of sight behind the editing view
            response = await page.Page.RunAndWaitForResponseAsync(() => page.Page.Locator("#generate").DispatchEventAsync("click"), IsView);
            await page.Until(() => page.IsGenerateEnabled(), "the next song arriving");
        }
    }

    private static bool IsView(IResponse x) => x.Url.EndsWith("api/songs/generate") && x.Request.Headers.GetValueOrDefault("accept") == "application/json";

    private static string[] Plays(JsonElement appearance) => [..appearance.GetProperty("plays").EnumerateArray().Select(x => x.GetString()!)];

    /// <summary>
    ///     The cell an edit for one appearance is tried at: in the last appearance of the form of the section that plays most
    ///     often, more than once, a part with dice that plays there, the melody where it does; and the columns of that section,
    ///     the song's tail's among them. None where no section plays twice in the form.
    /// </summary>
    private static (string Part, int Column, int[] Columns)? Target(JsonElement view)
    {
        var appearances = view.GetProperty("appearances").EnumerateArray().ToArray();
        var form = view.GetProperty("form").GetProperty("sectionIds").EnumerateArray().Select(x => x.GetInt32()).ToArray();
        // an appearance of the form, not the tail's: its section played as many times before it in the form
        bool IsOfForm(JsonElement x) => x.GetProperty("ordinal").GetInt32() < form.Count(id => id == x.GetProperty("id").GetInt32());
        var repeated = appearances.Select((x, i) => (Id: x.GetProperty("id").GetInt32(), Column: i)).GroupBy(x => x.Id).Where(x => x.Count(y => IsOfForm(appearances[y.Column])) > 1)
            .OrderByDescending(x => x.Count()).ThenBy(x => x.Key).FirstOrDefault();
        if (repeated is null)
            return null;
        var columns = repeated.Select(x => x.Column).ToArray();
        var column = columns.Last(x => IsOfForm(appearances[x]));
        var plays = Plays(appearances[column]).Where(x => x != "riffTwin").ToArray();
        if (plays.Length == 0)
            return null;
        return (plays.Contains("melody") ? "melody" : plays[0], column, columns);
    }

    /// <summary>A section's word, as the map says it mid-sentence, by its role.</summary>
    private static string Word(JsonElement appearance) => appearance.GetProperty("role").GetString() switch
    {
        "free" => "section",
        "preChorus" => "pre-chorus",
        "postChorus" => "post-chorus",
        var role => role!
    };

    private static async Task<int> Shown(SongPage page) => int.Parse(await page.Page.Locator(".map").GetAttributeAsync("data-shown") ?? "0");

    /// <summary>Presses a key on a cell, the song made again by it and shown: the server's answer.</summary>
    private static async Task<JsonElement> Press(SongPage page, ILocator element, string key)
    {
        var before = await Shown(page);
        await element.FocusAsync();
        var response = await page.Page.RunAndWaitForResponseAsync(() => page.Page.Keyboard.PressAsync(key), IsView);
        await page.Until(async () => await Shown(page) > before, "the song made again and shown");
        await page.Settled();
        return (await response.JsonAsync())!.Value.Clone();
    }

    private static ILocator Cell(SongPage page, string part, int column) => page.Page.Locator($".map-cell[data-part='{part}']").Nth(column);

    private static ILocator Head(SongPage page, int column) => page.Page.Locator(".map-head").Nth(column);

    private static ILocator Selected(SongPage page) => page.Page.Locator(".map-selected");

    /// <summary>Which of the switch's two is pressed, "every" or "this"; null where the switch is not offered.</summary>
    private static async Task<string?> Switch(SongPage page)
    {
        var pressed = Selected(page).Locator(".map-reach-option[aria-pressed='true']");
        return await pressed.CountAsync() == 0 ? null : await pressed.GetAttributeAsync("data-reach");
    }

    /// <summary>A part's name as the map writes it mid-sentence.</summary>
    private static string PartName(string part) => part switch
    {
        "drum" => "Drums",
        "counterMelody" => "Counter-melody",
        "solo" => "Soloist",
        _ => $"{char.ToUpper(part[0])}{part[1..]}"
    };

    [Test]
    public async Task TheSwitch_AtASectionPlayedMoreThanOnce_ATogglesIt_EachSelectionKeepingItsOwn()
    {
        await using var page = await SongPage.Open(site);
        var view = (await OpenMap(page)).GetProperty("view");
        var (part, column, columns) = Target(view)!.Value;
        var cell = Cell(page, part, column);
        // the appearance's name as its column's head says it, "The 2nd chorus"
        var label = (await Head(page, column).GetAttributeAsync("data-label"))!;

        await cell.ClickAsync();
        await Assert.That(await Selected(page).Locator(".map-reach-option").CountAsync()).IsEqualTo(2);
        await Assert.That(await Switch(page)).IsEqualTo("every");
        await Assert.That(await Selected(page).Locator(".map-selected-name").TextContentAsync()).IsEqualTo($"{PartName(part)} in every {Word(view.GetProperty("appearances")[column])} ({columns.Length} times)");

        await cell.FocusAsync();
        await page.Page.Keyboard.PressAsync("a");
        await Assert.That(await Switch(page)).IsEqualTo("this");
        await Assert.That(await Selected(page).Locator(".map-selected-name").TextContentAsync()).IsEqualTo($"{PartName(part)} in {char.ToLower(label[0])}{label[1..]}");
        await Assert.That(await Selected(page).Locator(".map-take").GetAttributeAsync("aria-label")).IsEqualTo($"Takes of {PartName(part).ToLowerInvariant()} in {char.ToLower(label[0])}{label[1..]}");

        // another selection at Every, as each starts; the first keeping This when it is selected again
        await Head(page, columns[0]).ClickAsync();
        await Assert.That(await Switch(page)).IsEqualTo("every");
        await cell.ClickAsync();
        await Assert.That(await Switch(page)).IsEqualTo("this");
        await cell.FocusAsync();
        await page.Page.Keyboard.PressAsync("a");
        await Assert.That(await Switch(page)).IsEqualTo("every");

        // none where a section plays once, nor at the song
        var appearances = view.GetProperty("appearances").EnumerateArray().ToArray();
        var once = Array.FindIndex(appearances, x => appearances.Count(y => y.GetProperty("id").GetInt32() == x.GetProperty("id").GetInt32()) == 1);
        if (once >= 0)
        {
            await Head(page, once).ClickAsync();
            await Assert.That(await Switch(page)).IsNull();
        }
        await page.Page.Locator(".map-corner").ClickAsync();
        await Assert.That(await Switch(page)).IsNull();

        // a new song opens every switch at Every, its places' keys as they may be the last song's
        await cell.ClickAsync();
        await Selected(page).Locator(".map-reach-option[data-reach='this']").ClickAsync();
        var shown = await Shown(page);
        await page.Page.Locator("#generate").DispatchEventAsync("click");
        await page.Until(async () => await Shown(page) > shown && await page.IsGenerateEnabled(), "the next song shown");
        if (await page.Page.Locator($".map-cell[data-part='{part}']").CountAsync() > column)
        {
            await Cell(page, part, column).ClickAsync();
            await Assert.That(await Switch(page) ?? "every").IsEqualTo("every");
        }
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheOutline_ReachesEveryAppearanceAtEvery_AndTheOneSelectedAtThis()
    {
        await using var page = await SongPage.Open(site);
        var view = (await OpenMap(page)).GetProperty("view");
        var (part, column, columns) = Target(view)!.Value;
        var cell = Cell(page, part, column);
        var reached = page.Page.Locator(".map-grid .is-reached");

        await cell.ClickAsync();
        await Assert.That(await reached.CountAsync()).IsEqualTo(columns.Length);
        foreach (var c in columns)
            await Assert.That(await Cell(page, part, c).GetAttributeAsync("class")).Contains("is-reached");
        await Selected(page).Locator(".map-reach-option[data-reach='this']").ClickAsync();
        await Assert.That(await reached.CountAsync()).IsEqualTo(1);
        await Assert.That(await cell.GetAttributeAsync("class")).Contains("is-reached");

        // a section's by its heads
        await Head(page, column).ClickAsync();
        await Assert.That(await page.Page.Locator(".map-grid .map-head.is-reached").CountAsync()).IsEqualTo(columns.Length);
        await Head(page, column).FocusAsync();
        await page.Page.Keyboard.PressAsync("a");
        await Assert.That(await page.Page.Locator(".map-grid .map-head.is-reached").CountAsync()).IsEqualTo(1);
        await Assert.That(await Head(page, column).GetAttributeAsync("class")).Contains("is-reached");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>
    ///     A song of a seed given, its map opened: the first of the seeds from 1 with a section the form plays more than once
    ///     whose melody plays in its first appearance that has another of the section after it; the page, the answer, the
    ///     column of that appearance and its section's columns.
    /// </summary>
    private async Task<(SongPage Page, JsonElement Answer, int Column, int[] Columns)> OpenWithAppearancesAfter()
    {
        for (var seed = 1; seed <= 40; seed++)
        {
            var page = await SongPage.Open(site, $"?song={seed}");
            await page.FirstSong();
            var button = page.Page.Locator("#map");
            await page.Until(() => button.IsVisibleAsync(), "the map offered");
            var answer = (await (await page.Page.RunAndWaitForResponseAsync(() => button.ClickAsync(), IsView)).JsonAsync())!.Value.Clone();
            var view = answer.GetProperty("view");
            var appearances = view.GetProperty("appearances").EnumerateArray().ToArray();
            var form = view.GetProperty("form").GetProperty("sectionIds").EnumerateArray().Select(x => x.GetInt32()).ToArray();
            // the form's appearances, its columns before the tail, each the nth of its section
            var columns = appearances.Select((x, i) => i).Where(i => i < form.Length).ToArray();
            var column = columns.FirstOrDefault(i => Plays(appearances[i]).Contains("melody") && i > 0
                && columns.Any(j => j > i && form[j] == form[i] && Plays(appearances[j]).Contains("melody")), -1);
            if (column >= 0)
            {
                await page.Until(async () => await page.Page.Locator(".map-blocks .map-block").CountAsync() == form.Length, "the map showing the song's sections");
                return (page, answer, column, [..appearances.Select((x, i) => i).Where(i => appearances[i].GetProperty("id").GetInt32() == form[column])]);
            }
            await page.DisposeAsync();
        }
        throw new InvalidOperationException("No song of the seeds 1 to 40 plays a section twice with its melody.");
    }

    [Test]
    public async Task ATakeAtThis_IsSentWithItsAppearance_AndPlaysThereAlone()
    {
        var (page, before, column, _) = await OpenWithAppearancesAfter();
        await using var _ = page;
        const string part = "melody";
        var view = before.GetProperty("view");
        var form = view.GetProperty("form").GetProperty("sectionIds").EnumerateArray().Select(x => x.GetInt32()).ToArray();
        // the appearance by its place in the form: the nth of its section, ordinal n - 1, and the drawn form's own, copy 0
        var ordinal = form[..column].Count(x => x == form[column]);
        var cell = Cell(page, part, column);
        await cell.ClickAsync();
        await cell.FocusAsync();
        await page.Page.Keyboard.PressAsync("a");

        // up to three takes, until one plays the appearance otherwise
        for (var take = 1; ; take++)
        {
            var after = await Press(page, cell, "r");
            var sent = page.Requests.Last(x => x.Ended == "200").Body.GetProperty("takes").EnumerateArray().Single();
            await Assert.That(sent.GetProperty("take").GetInt64()).IsEqualTo(take);
            await Assert.That(sent.GetProperty("part").GetString()).IsEqualTo(part);
            await Assert.That(sent.GetProperty("appearance").GetProperty("ordinal").GetInt32()).IsEqualTo(ordinal);
            await Assert.That(sent.GetProperty("appearance").GetProperty("copy").GetInt32()).IsEqualTo(0);

            var (old, now) = (PartNotes(before, part), PartNotes(after, part));
            await Assert.That(now.Count).IsGreaterThan(0);
            var (was, made) = (view.GetProperty("appearances"), after.GetProperty("view").GetProperty("appearances"));
            await Assert.That(made.GetArrayLength()).IsEqualTo(was.GetArrayLength());
            // every appearance before it as it was, but in the bar leading into it, which leads into what it plays now
            var start = was[column].GetProperty("start").GetDouble();
            var lead = view.GetProperty("bars").EnumerateArray().Select(x => x.GetDouble()).Last(x => x < start - 1e-6);
            for (var c = 0; c < column; c++)
                await Assert.That(In(now, made[c], lead).SequenceEqual(In(old, was[c], lead))).IsTrue().Because($"the {part} in column {c}, before the take's {column}");
            // and every appearance after it at its onsets: their pitches the Realizer's, which places a line's register from
            // what came before it (register continuity), so the take's reach
            var moved = 0;
            for (var c = column + 1; c < was.GetArrayLength(); c++)
            {
                await Assert.That(In(now, made[c], double.MaxValue).Select(x => x.Start).SequenceEqual(In(old, was[c], double.MaxValue).Select(x => x.Start))).IsTrue()
                    .Because($"the {part}'s onsets in column {c}, after the take's {column}");
                moved += In(now, made[c], double.MaxValue).SequenceEqual(In(old, was[c], double.MaxValue)) ? 0 : 1;
            }
            Console.WriteLine($"take {take} of the {part} in column {column}: {moved} of {was.GetArrayLength() - column - 1} appearances after it at other pitches");
            if (!In(now, made[column], double.MaxValue).SequenceEqual(In(old, was[column], double.MaxValue)))
                break;
            if (take == 3)
                throw new InvalidOperationException($"Three takes of the {part} played column {column} as before.");
        }
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AnAppearancesTake_NoLongerPlayed_IsListedNotApplied()
    {
        await using var page = await SongPage.Open(site);
        var view = (await OpenMap(page)).GetProperty("view");
        var (part, column, _) = Target(view)!.Value;
        var cell = Cell(page, part, column);
        await cell.ClickAsync();
        await cell.FocusAsync();
        await page.Page.Keyboard.PressAsync("a");
        await Press(page, cell, "r");

        // the appearance dropped on the lane: its take kept, and listed as one the song did not play, with no row to select
        var block = page.Page.Locator(".map-blocks .map-block").Nth(column);
        await block.ClickAsync();
        await Press(page, block, "Delete");
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Assert.That(await page.Page.Locator("#map-changes .map-take-row").CountAsync()).IsEqualTo(0);
        var refused = page.Page.Locator("#map-changes .map-not-applied");
        await Assert.That(await refused.CountAsync()).IsEqualTo(1);
        await Assert.That(await refused.TextContentAsync()).Contains($"{PartName(part)} in the ");
        await Assert.That(await refused.TextContentAsync()).Contains(": take 1");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AnAppearancesOwnTake_ShowsItsBadgeBoxed_ThereAlone_InPlaceOfEveryAppearancesTake()
    {
        await using var page = await SongPage.Open(site);
        var view = (await OpenMap(page)).GetProperty("view");
        var (part, column, columns) = Target(view)!.Value;
        var cell = Cell(page, part, column);
        await cell.ClickAsync();
        await cell.FocusAsync();
        await page.Page.Keyboard.PressAsync("a");
        await Press(page, cell, "r");

        await page.Until(async () => await cell.Locator(".map-badge[data-boxed='true']").CountAsync() == 1, "the boxed badge");
        await Assert.That(await cell.Locator(".map-badge").TextContentAsync()).IsEqualTo("⚄1");
        await Assert.That(await cell.GetAttributeAsync("aria-label")).Contains(", your take 1, this ");
        foreach (var c in columns.Where(x => x != column))
            await Assert.That(await Cell(page, part, c).Locator(".map-badge").CountAsync()).IsEqualTo(0);

        // a take of every appearance: today's badge on the others, the appearance keeping its own alone
        await cell.FocusAsync();
        await page.Page.Keyboard.PressAsync("a");
        await Press(page, cell, "r");
        await page.Until(async () => await Cell(page, part, columns.First(x => x != column)).Locator(".map-badge").CountAsync() == 1, "every appearance's badge");
        foreach (var c in columns.Where(x => x != column && Plays(view.GetProperty("appearances")[x]).Contains(part)))
        {
            await Assert.That(await Cell(page, part, c).Locator(".map-badge").TextContentAsync()).IsEqualTo("⚄2");
            await Assert.That(await Cell(page, part, c).Locator(".map-badge[data-boxed='true']").CountAsync()).IsEqualTo(0);
        }
        await Assert.That(await cell.Locator(".map-badge").CountAsync()).IsEqualTo(1);
        await Assert.That(await cell.Locator(".map-badge[data-boxed='true']").TextContentAsync()).IsEqualTo("⚄1");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The notes of an appearance, each its pitch and its start from the appearance's, those from a time on left out.</summary>
    private static IEnumerable<(int Pitch, double Start)> In(IReadOnlyList<(int Pitch, double Start)> notes, JsonElement appearance, double until)
    {
        var (start, end) = (appearance.GetProperty("start").GetDouble(), appearance.GetProperty("end").GetDouble());
        return notes.Where(x => x.Start >= start - 1e-6 && x.Start < Math.Min(end, until) - 1e-6).Select(x => (x.Pitch, Math.Round(x.Start - start, 3)));
    }

    /// <summary>A part's notes in an answer's file, on its own channel as its report gives it, each its pitch and its start in seconds.</summary>
    private static IReadOnlyList<(int Pitch, double Start)> PartNotes(JsonElement answer, string part)
    {
        var channel = answer.GetProperty("report").GetProperty("parts").GetProperty(part).GetProperty("channel").GetInt32() - 1;
        return [..Midi.Notes(Convert.FromBase64String(answer.GetProperty("midi").GetString()!)).Where(x => x.Channel == channel).Select(x => (x.Pitch, x.Start)).OrderBy(x => x.Start).ThenBy(x => x.Pitch)];
    }
}

/// <summary>The notes of a MIDI file as a test reads them: every note struck, its channel, its pitch and its start in seconds by the file's tempos.</summary>
internal static class Midi
{
    public static IReadOnlyList<(int Channel, int Pitch, double Start)> Notes(byte[] bytes)
    {
        int Word(int at) => (bytes[at] << 24) | (bytes[at + 1] << 16) | (bytes[at + 2] << 8) | bytes[at + 3];
        var division = (bytes[12] << 8) | bytes[13];
        var tempos = new List<(long Ticks, int Micros)>();
        var struck = new List<(long Ticks, int Channel, int Pitch)>();
        var at = 8 + Word(4);
        while (at + 8 <= bytes.Length)
        {
            var end = at + 8 + Word(at + 4);
            var (i, ticks, status) = (at + 8, 0L, 0);
            int Length()
            {
                var value = 0;
                while (true)
                {
                    var b = bytes[i++];
                    value = (value << 7) | (b & 0x7f);
                    if ((b & 0x80) == 0) return value;
                }
            }
            while (i < end)
            {
                ticks += Length();
                if (bytes[i] >= 0x80) status = bytes[i++];
                if (status == 0xff)
                {
                    var type = bytes[i++];
                    var length = Length();
                    if (type == 0x51) tempos.Add((ticks, (bytes[i] << 16) | (bytes[i + 1] << 8) | bytes[i + 2]));
                    i += length;
                }
                else if (status is 0xf0 or 0xf7)
                    i += Length();
                else
                {
                    var kind = status >> 4;
                    if (kind == 0x9 && bytes[i + 1] > 0) struck.Add((ticks, status & 0xf, bytes[i]));
                    i += kind is 0xc or 0xd ? 1 : 2;
                }
            }
            at = end;
        }
        // ticks as seconds, by the tempo at each, half a second a beat until one is set
        tempos.Sort((x, y) => x.Ticks.CompareTo(y.Ticks));
        double Seconds(long ticks)
        {
            var (seconds, from, micros) = (0.0, 0L, 500_000);
            foreach (var (t, m) in tempos.TakeWhile(x => x.Ticks <= ticks))
            {
                seconds += (t - from) * micros / 1e6 / division;
                (from, micros) = (t, m);
            }
            return seconds + (ticks - from) * micros / 1e6 / division;
        }
        return [..struck.Select(x => (x.Channel, x.Pitch, Seconds(x.Ticks)))];
    }
}
