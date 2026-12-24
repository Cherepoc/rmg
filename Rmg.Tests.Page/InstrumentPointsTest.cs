using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Playwright;
using static Rmg.Tests.Page.LanePointsTest;

namespace Rmg.Tests.Page;

/// <summary>
///     A part's instrument's choice points on its value lane (daw §5, Choice points, On the page, step E6b): ticks along a
///     segment, each named with the instrument from there, pressed to select, dragged along it, and a point at an appearance's
///     start its segment itself, which the row's select, its box, Delete and Same as before act on, as it is what is heard;
///     the points' block beside the instrument's row, a select a point, Add a point at the cursor and no glide; This and Every
///     as any list's; what the server said of a list on its ticks and in its block; none in the intro and the ending, the
///     riff's twin and the drums; and the link, undo and Changes.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class InstrumentPointsTest(Site site)
{
    // the chords rest in the 1st verse and play strings in the 2nd and in the bridge, whose form holds them to none, and
    // tremolo strings in the choruses, whose form does
    private const string Key = "section.instrument.chords";

    private const string Choice = "lane.instrument.chords";

    private const string Organ = "drawbarOrgan";

    private static ILocator Segment(SongPage page, int column) => Cell(page, Key, column);

    private static ILocator Ticks(SongPage page, int column) => Handles(page, Key, column);

    private static ILocator Row(SongPage page) => page.Page.Locator($".map-selected [data-focus-key='row:{Key}']");

    private static ILocator Choose(SongPage page) => Row(page).Locator("select");

    private static ILocator Block(SongPage page) => page.Page.Locator($".map-selected .map-playing-block[data-lane='{Key}']");

    private static ILocator Lines(SongPage page) => Block(page).Locator(".map-point-line");

    private static ILocator Focused(SongPage page, string focusKey) => page.Page.Locator($".map-selected [data-focus-key='{focusKey}']");

    private static Task<string?> NameOf(SongPage page, int column) => Segment(page, column).GetAttributeAsync("aria-label");

    private static async Task<string[]> TitlesOf(SongPage page, int column) =>
        [..(await Ticks(page, column).EvaluateAllAsync<string[]>("xs => xs.map(x => x.title)"))];

    private Task<SongPage> Open(string path) => OpenSong(site, path, Shown(Velocity, Key));

    /// <summary>The instrument sets a request asked for, each "option appearance", "-" for every appearance's.</summary>
    private static string[] Sets(SongRequest request) =>
        request.Body.TryGetProperty("sets", out var sets)
            ? [..sets.EnumerateArray().Where(x => x.GetProperty("choice").GetString() == Key).Select(x =>
                $"{x.GetProperty("option").GetString()} {(x.TryGetProperty("appearance", out var at) ? $"{at.GetProperty("ordinal").GetInt32()}/{at.GetProperty("copy").GetInt32()}" : "-")}")]
            : [];

    /// <summary>Enter on the bridge's segment, no point selected, opens its instruments, and the last of them goes to its row.</summary>
    private static async Task ToTheRow(SongPage page)
    {
        await Segment(page, BridgeColumn).PressAsync("Enter");
        await page.Page.Locator(".map-values-menu").GetByText("Go to its row").ClickAsync();
    }

    [Test]
    public async Task AddAtTheCursor_ItsSelect_ATickDragged_DeleteOnIt_AndUndo()
    {
        var view = await View(site);
        var bridge = Section(view, BridgeColumn);
        await using var page = await Open(Song);
        await page.Playable();
        // the cursor at the bridge's 3rd bar, by a playing lane, then the chords' instrument there
        await Reach(page, Velocity, BridgeColumn);
        var (x, y) = await PointOf(page, view, Velocity, BridgeColumn, SecondsOf(view, BridgeColumn, 3, 1) + 0.03);
        await page.Page.Mouse.ClickAsync((float)x, (float)y);
        await Reach(page, Key, BridgeColumn);
        await Assert.That(await NameOf(page, BridgeColumn)).IsEqualTo("Chords' instrument in the bridge: String Ensemble 1");

        // the block beside the row, under its own head, with no slider, and Add on
        await Assert.That(await Block(page).Locator(".map-set-columns").TextContentAsync()).IsEqualTo("Points");
        await Assert.That(await Block(page).Locator(".map-set-box").GetAttributeAsync("aria-label")).IsEqualTo("Points set here: Chords' instrument");
        await Assert.That(await Block(page).Locator("input[type=range], select").CountAsync()).IsEqualTo(0);
        var add = Block(page).Locator(".map-points-add");
        await Assert.That(await add.GetAttributeAsync("title")).IsEqualTo("Add a point where the cursor is, at the instrument there");
        // added at the instrument in force, the bridge's own, selected, focus on its select
        var request = await Remade(page, () => add.ClickAsync());
        await Assert.That(Lists(request)).IsEquivalentTo([$"{bridge} {Choice} 3:1:own -"]);
        await Assert.That(await page.Status()).StartsWith("Chords' instrument in the bridge, bar 3 beat 1: the section's instrument (String Ensemble 1), point added.");
        await page.Until(() => IsFocused(Focused(page, "point:0:value")), "focus on the point's select");
        await Assert.That(await Focused(page, "point:0:value").Locator("option").First.TextContentAsync()).IsEqualTo("The section's instrument (String Ensemble 1)");
        await Assert.That(await Lines(page).Locator(".map-point-glide").CountAsync()).IsEqualTo(0);

        // its select: the organ from there, its tick named so, the segment as it was at its start
        request = await Remade(page, () => Focused(page, "point:0:value").SelectOptionAsync(Organ));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{bridge} {Choice} 3:1:{Organ} -"]);
        await Assert.That(await page.Status()).StartsWith("Chords' instrument in the bridge, bar 3 beat 1: Drawbar Organ, point changed.");
        await page.Until(() => IsFocused(Focused(page, "point:0:value")), "focus kept on the point's select");
        await Assert.That(await TitlesOf(page, BridgeColumn)).IsEquivalentTo(["Bar 3 beat 1: Drawbar Organ from here"]);
        await Assert.That(await Segment(page, BridgeColumn).Locator(".map-choice-word").TextContentAsync()).IsEqualTo("Drawbar Organ");
        await Assert.That(await NameOf(page, BridgeColumn)).IsEqualTo("Chords' instrument in the bridge: String Ensemble 1, a point");
        // its words each cut where the next begins, the last at its segment's end, in the lanes' small letters
        var words = await Segment(page, BridgeColumn).EvaluateAsync<double[]>("""
            x => {
                const [own, choice] = [...x.querySelectorAll(".map-value-word")].map((y) => y.getBoundingClientRect());
                const text = x.querySelector(".map-choice-word .map-value-text");
                return [choice.left - own.right, x.getBoundingClientRect().right - choice.right, parseFloat(getComputedStyle(text).fontSize), text.scrollHeight];
            }
            """);
        await Assert.That(words[0]).IsGreaterThanOrEqualTo(0);
        await Assert.That(words[1]).IsGreaterThanOrEqualTo(0);
        await Assert.That(words[2]).IsEqualTo(11);
        await Assert.That(words[3]).IsLessThan(24).Because("one line");
        // the chorus after it a change from the organ it ends on
        await Assert.That(await Segment(page, 5).Locator(".map-value-word").First.TextContentAsync()).IsEqualTo("Tremolo Strings");

        // dragged a beat along, an eighth in 6/8, whatever it is moved up or down; one request; no cursor placed
        await page.Page.Locator(".map-zoom-in").ClickAsync();
        await page.Page.Locator(".map-zoom-in").ClickAsync();
        await Reach(page, Key, BridgeColumn);
        await Ticks(page, BridgeColumn).ScrollIntoViewIfNeededAsync();
        var cursor = await CursorTest.Cursor(page);
        var box = (await Segment(page, BridgeColumn).BoundingBoxAsync())!;
        var appearance = view.GetProperty("appearances")[BridgeColumn];
        var quarter = box.Width / (appearance.GetProperty("end").GetDouble() - appearance.GetProperty("start").GetDouble()) * 60 / Bpm(view);
        request = await Remade(page, () => Drag(page, Ticks(page, BridgeColumn), 0.5 * quarter, 6));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{bridge} {Choice} 3:1.5:{Organ} -"]);
        await Assert.That(await page.Status()).StartsWith("Chords' instrument in the bridge, bar 3 beat 1.5: Drawbar Organ, point moved.");
        await Assert.That(await Ticks(page, BridgeColumn).GetAttributeAsync("class")).Contains("is-selected");
        await Assert.That(await CursorTest.Cursor(page)).IsEqualTo(cursor);

        // G says it holds; Delete on it removes it; undone, it is there again
        await Segment(page, BridgeColumn).PressAsync("g");
        await Assert.That(await page.Status()).IsEqualTo("A choice point holds");
        await Shown(page, () => Segment(page, BridgeColumn).PressAsync("Delete"));
        await Assert.That(await page.Status()).StartsWith("Chords' instrument in the bridge, bar 3 beat 1.5: Drawbar Organ, point removed.");
        await Assert.That(await Ticks(page, BridgeColumn).CountAsync()).IsEqualTo(0);
        await Shown(page, () => page.Page.Locator(".map-undo").ClickAsync());
        await Assert.That(await TitlesOf(page, BridgeColumn)).IsEquivalentTo(["Bar 3 beat 1.5: Drawbar Organ from here"]);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ASegmentAPointStarts_IsThePoint_ItsSelectWritesIt_AndDeleteRemovesIt_ThenTheSetItHid()
    {
        var view = await View(site);
        var bridge = Section(view, BridgeColumn);
        await using var page = await Open($"{Song}#edits={Edits([ListAt(view, BridgeColumn, Key, "flute")], [ListAt(view, BridgeColumn, Choice, $"1:1:{Organ} 5:1:own")])}");
        await page.Until(async () => await Ticks(page, BridgeColumn).CountAsync() == 1, "the tick of the point after the start");

        // the organ heard, the set under it said on its row, and named by the tick back to the bridge's own
        await Reach(page, Key, BridgeColumn);
        await Assert.That(await NameOf(page, BridgeColumn)).IsEqualTo("Chords' instrument in the bridge: Drawbar Organ, overridden, 2 points");
        await Assert.That(await TitlesOf(page, BridgeColumn)).IsEquivalentTo(["Bar 5 beat 1: the section's instrument (Flute) from here"]);
        await Assert.That(await Choose(page).InputValueAsync()).IsEqualTo(Organ);
        await Assert.That(await Row(page).Locator(".map-set-box").IsCheckedAsync()).IsTrue();
        await Assert.That(await Row(page).Locator(".map-set-state").TextContentAsync()).IsEqualTo("Drawbar Organ, by a point at its start · hides Flute, set");
        await Assert.That(await Lines(page).CountAsync()).IsEqualTo(2);
        await Assert.That(await Focused(page, "values").TextContentAsync()).IsEqualTo("Values (1 overridden)");

        // its select writes the point, the set as it was, and it is what plays
        await Choose(page).FocusAsync();
        var request = await Remade(page, () => Choose(page).SelectOptionAsync("cello"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{bridge} {Choice} 1:1:cello 5:1:own -"]);
        await Assert.That(Sets(request)).IsEquivalentTo(["flute -"]);
        await Assert.That(await page.Status()).StartsWith("Chords' instrument in the bridge, bar 1 beat 1: Cello, point changed.");
        await Assert.That(await NameOf(page, BridgeColumn)).StartsWith("Chords' instrument in the bridge: Cello, overridden");
        await page.Until(() => IsFocused(Choose(page)), "focus kept on the row's select");

        // Delete on the segment: the point, the set heard again; Delete again: the set; and then none
        request = await Remade(page, () => Segment(page, BridgeColumn).PressAsync("Delete"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{bridge} {Choice} 5:1:own -"]);
        await Assert.That(await page.Status()).StartsWith("Chords' instrument in the bridge, bar 1 beat 1: Cello, point removed.");
        await Assert.That(await NameOf(page, BridgeColumn)).IsEqualTo("Chords' instrument in the bridge: Flute, overridden, a point");
        await Assert.That(await Row(page).Locator(".map-set-state").TextContentAsync()).IsEqualTo("Flute · not in the list, overridden");
        request = await Remade(page, () => Segment(page, BridgeColumn).PressAsync("Delete"));
        await Assert.That(Sets(request)).IsEmpty();
        await Assert.That(await page.Status()).StartsWith("Chords' instrument in the bridge: override removed.");
        var before = page.Requests.Count;
        await Segment(page, BridgeColumn).PressAsync("Delete");
        await Assert.That(await page.Status()).IsEqualTo("Not overridden at its start; press a tick to remove it; Shift+Delete makes it the same as before");

        // with no point at its start the select is the set's, the tick kept
        request = await Remade(page, () => Choose(page).SelectOptionAsync("cello"));
        await Assert.That(page.Requests.Count).IsEqualTo(before + 1);
        await Assert.That(Sets(request)).IsEquivalentTo(["cello -"]);
        await Assert.That(Lists(request)).IsEquivalentTo([$"{bridge} {Choice} 5:1:own -"]);
        await Assert.That(await TitlesOf(page, BridgeColumn)).IsEquivalentTo(["Bar 5 beat 1: the section's instrument (Cello) from here"]);

        // the part's cell in the grid: its row says a point changes it there, with no block; and the take keys, said on the
        // lane to be the grid's, take there with the list kept
        await Segment(page, BridgeColumn).PressAsync("r");
        await Assert.That(await page.Status()).IsEqualTo("Takes are on the grid: press ↑");
        await page.Page.Locator(".map-cell[data-part='chords']").Nth(BridgeColumn).ClickAsync();
        await page.Until(async () => await Block(page).CountAsync() == 0, "the cell selected in the grid");
        await Assert.That(await Row(page).Locator(".map-note").AllTextContentsAsync()).Contains("A point changes it along the bridge, on its lane.");
        request = await Remade(page, () => page.Page.Locator(".map-cell[data-part='chords']").Nth(BridgeColumn).PressAsync("r"));
        await Assert.That(request.Body.GetProperty("takes").GetArrayLength()).IsEqualTo(1);
        await Assert.That(Lists(request)).IsEquivalentTo([$"{bridge} {Choice} 5:1:own -"]);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task SameAsBefore_WhereAPointStartsTheSegment_WritesThePoint_OrRemovesItWhereItIsTheChange()
    {
        var view = await View(site);
        var bridge = Section(view, BridgeColumn);
        // the bridge on the organ after the choruses' tremolo strings: the point written, its row's button saying so
        await using (var page = await Open($"{Song}#edits={Edits(ListAt(view, BridgeColumn, Choice, $"1:1:{Organ} 5:1:own"))}"))
        {
            await page.Until(async () => await Ticks(page, BridgeColumn).CountAsync() == 1, "the tick");
            await Reach(page, Key, BridgeColumn);
            await Assert.That(await Row(page).Locator(".map-same-before").TextContentAsync()).IsEqualTo("Same as before (Tremolo Strings)");
            var request = await Remade(page, () => Segment(page, BridgeColumn).PressAsync("Shift+Delete"));
            await Assert.That(Lists(request)).IsEquivalentTo([$"{bridge} {Choice} 1:1:tremoloStrings 5:1:own -"]);
            await Assert.That(Sets(request)).IsEmpty();
            await Assert.That(await NameOf(page, BridgeColumn)).StartsWith("Chords' instrument in the bridge: Tremolo Strings, overridden");
            await Segment(page, BridgeColumn).PressAsync("Shift+Delete");
            await Assert.That(await page.Status()).IsEqualTo("No change here");
            await Assert.That(page.Errors).IsEmpty();
        }

        // the 2nd chorus' own organ over the tremolo strings it plays as the 2nd verse is set: the point removed, its list with it
        await using (var page = await Open($"{Song}#edits={Edits([ListAt(view, 2, Key, "tremoloStrings")], [ListAt(view, 3, Choice, $"1:1:{Organ}", own: true)])}"))
        {
            await page.Until(async () => (await NameOf(page, 3))?.Contains("Drawbar Organ") == true, "the 2nd chorus on the organ");
            await Reach(page, Key, 3);
            var request = await Remade(page, () => Segment(page, 3).PressAsync("Shift+Delete"));
            await Assert.That(Lists(request)).IsEmpty();
            await Assert.That(Sets(request)).IsEquivalentTo(["tremoloStrings -"]);
            await Assert.That(await NameOf(page, 3)).IsEqualTo("Chords' instrument in the 2nd chorus: Tremolo Strings");
            await Assert.That(page.Errors).IsEmpty();
        }
    }

    [Test]
    public async Task EveryChorussList_AtThisCopiedByAnEdit_ItsLastPointRemovedAtEvery_ItsTicksHollow()
    {
        var view = await View(site);
        var chorus = Section(view, 1);
        var every = $"{chorus} {Choice} 1:1:{Organ} -";
        await using var page = await Open($"{Song}#edits={Edits(ListAt(view, 1, Choice, $"1:1:{Organ}"))}");
        await page.Until(async () => (await NameOf(page, 3))?.Contains("Drawbar Organ") == true, "the choruses on the organ");
        await Reach(page, Key, 3);

        // at This, every chorus's, its row unticked and saying so; its last point is removed at Every, by Delete there or on the row
        await Assert.That(await Row(page).Locator(".map-set-box").IsCheckedAsync()).IsFalse();
        await Assert.That(await Row(page).Locator(".map-set-state").TextContentAsync()).IsEqualTo("Every chorus: Drawbar Organ, by a point at its start");
        var before = page.Requests.Count;
        foreach (var at in new[] { Segment(page, 3), Row(page).Locator(".map-set-box") })
        {
            await at.PressAsync("Delete");
            await Assert.That(await page.Status()).IsEqualTo("The 2nd chorus plays every chorus' points: remove them at Every");
        }
        await Assert.That(page.Requests.Count).IsEqualTo(before);

        // its select copies the list into the 2nd chorus' own, the others on the organ still
        var request = await Remade(page, () => Choose(page).SelectOptionAsync("cello"));
        await Assert.That(Lists(request)).IsEquivalentTo([every, $"{chorus} {Choice} 1:1:cello {AtOf(view, 3)}"]);
        await Assert.That(await page.Status()).Contains("The 2nd chorus: points set here only, copied from every chorus'.");
        await Assert.That(await NameOf(page, 3)).Contains(": Cello, overridden");
        await Assert.That(await NameOf(page, 5)).Contains(": Drawbar Organ, overridden");
        await Assert.That(await Row(page).Locator(".map-set-box").IsCheckedAsync()).IsTrue();
        await Assert.That(await Focused(page, "values").TextContentAsync()).IsEqualTo("Values (1 overridden)");

        // at Every the row is every chorus's: its select writes theirs, the 2nd's own kept; the 3rd's segment at Every removes theirs
        await AtEvery(page);
        await Assert.That(await Choose(page).InputValueAsync()).IsEqualTo(Organ);
        request = await Remade(page, () => Choose(page).SelectOptionAsync("flute"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{chorus} {Choice} 1:1:flute -", $"{chorus} {Choice} 1:1:cello {AtOf(view, 3)}"]);
        await Reach(page, Key, 5);
        await AtEvery(page);
        request = await Remade(page, () => Segment(page, 5).PressAsync("Delete"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{chorus} {Choice} 1:1:cello {AtOf(view, 3)}"]);

        // a point at the cursor at Every: every chorus's own list again, hollow in the choruses that play it, the 2nd's its own
        await Block(page).Locator(".map-set-box").ScrollIntoViewIfNeededAsync();
        await AtEvery(page);
        request = await Remade(page, () => Block(page).Locator(".map-set-box").PressAsync("Space"));
        await Assert.That(Lists(request)).Contains($"{chorus} {Choice} 1:1:own -");
        request = await Remade(page, () => Focused(page, "point:0:later").PressAsync("Enter"));
        await Assert.That(Lists(request)).Contains($"{chorus} {Choice} 1:1.5:own -");
        await Assert.That(await Ticks(page, 5).GetAttributeAsync("class")).Contains("is-hollow");
        await Assert.That(await Ticks(page, 3).CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ALinksLists_RoundTrip_ThoseOfNoChoiceUnused_AndChangesSaysAndRemovesThem()
    {
        var view = await View(site);
        var (bridge, chorus) = (Section(view, BridgeColumn), Section(view, 1));
        string[] read = [$"{bridge} {Choice} 2:1:{Organ} 4:2.25:own -", $"{chorus} {Choice} 3:1:lead1Square {AtOf(view, 3)}"];
        // and one that glides, an adjustment, one of no option, one of the drums and one of the riff's twin, each kept unsent
        await using var page = await Open($"{Song}#edits={Edits(ListAt(view, BridgeColumn, Choice, $"2:1:{Organ} 4:2.25:own"), ListAt(view, 3, Choice, "3:1:lead1Square", own: true),
            ListAt(view, 0, Choice, $"1:1:{Organ}g"), ListAt(view, 1, Choice, "1:1:+0.3"), ListAt(view, 2, Choice, "1:1:theremin"),
            ListAt(view, 1, "lane.instrument.drum", $"1:1:{Organ}"), ListAt(view, 1, "lane.instrument.riffTwin", $"1:1:{Organ}"))}");
        await page.Until(async () => await Ticks(page, BridgeColumn).CountAsync() == 2, "the bridge's ticks");
        await Assert.That(Lists(page.Requests.Last(x => x.Ended == "200"))).IsEquivalentTo(read);

        // the lane shown for its points alone, though hidden by no choice; Changes' rows, one selecting its segment, one removed
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        var rows = page.Page.Locator(".map-points-row .map-take-target");
        await Assert.That(await rows.AllTextContentsAsync()).IsEquivalentTo(["Chords' instrument in the 2nd chorus: a point (Lead 1 (square))", "Chords' instrument in the bridge: 2 points (Drawbar Organ, the section's instrument)"]);
        await rows.Nth(1).ClickAsync();
        await page.Until(() => IsFocused(Segment(page, BridgeColumn)), "focus on the bridge's segment");
        await Assert.That(await Lines(page).CountAsync()).IsEqualTo(2);
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        var request = await Remade(page, () => page.Page.Locator(".map-points-row .map-remove").Nth(1).ClickAsync());
        await Assert.That(Lists(request)).IsEquivalentTo([read[1]]);
        await Assert.That(await page.Status()).StartsWith("Chords' instrument in the bridge: points removed.");
        await Shown(page, () => page.Page.Locator(".map-undo").ClickAsync());

        // the link written with both, opened again: the same request
        var link = page.Page.Url;
        await Assert.That(Decoded(link).GetProperty("points").EnumerateArray().Select(x => x.GetProperty("option").GetString())).IsEquivalentTo([$"2:1:{Organ} 4:2.25:own", "3:1:lead1Square"]);
        await using var again = await Open(SongPage.PathOf(link));
        await again.Until(async () => await Ticks(again, BridgeColumn).CountAsync() == 2, "the ticks again");
        await Assert.That(Lists(again.Requests.Last(x => x.Ended == "200"))).IsEquivalentTo(read);
        await Assert.That(again.Errors).IsEmpty();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task WhatTheServerSaysOfAList_IsOnItsTicks_InItsBlock_AndUnderNotApplied_OfItsOwnAppearance()
    {
        var view = await View(site);
        // the choruses' form holds the chords to tremolo strings, over which the organ plays; the 1st verse rests them
        await using var page = await Open($"{Song}#edits={Edits(ListAt(view, 1, Choice, $"2:1:{Organ} 9:1:own"), ListAt(view, 0, Choice, $"2:1:{Organ}", own: true), ListAt(view, 2, Choice, $"2:1:{Organ}", own: true))}");
        await page.Until(async () => await Ticks(page, 1).CountAsync() == 2, "the choruses' ticks");
        await Assert.That(await TitlesOf(page, 3)).IsEquivalentTo(["Bar 2 beat 1: Drawbar Organ from here · The drawbar organ plays over the 2nd chorus's form, which holds the chords to the tremolo strings",
            "Bar 9 beat 1: the section's instrument (Tremolo Strings) from here"]);
        await Reach(page, Key, 3);
        await Assert.That(await Block(page).Locator(".map-set .map-set-second .map-note").AllTextContentsAsync())
            .IsEquivalentTo(["The drawbar organ plays over the 2nd chorus's form, which holds the chords to the tremolo strings"]);

        // resting: the segment empty, its tick there and told, in its block and under Not applied; removed by its tick
        await Assert.That(await NameOf(page, 0)).IsEqualTo("Chords' instrument in the 1st verse: rests, a point");
        await Assert.That((await TitlesOf(page, 0)).Single()).IsEqualTo("Bar 2 beat 1: Drawbar Organ from here · Not applied: the chords play no note in the verse");
        await Reach(page, Key, 0);
        await Assert.That(await Block(page).Locator(".map-set-state").TextContentAsync()).IsEqualTo("A point · not applied: the chords play no note in the verse");
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Assert.That(await page.Page.Locator(".map-not-applied").TextContentAsync()).Contains("The chords play no note in the verse").And.Contains("Chords' instrument in the 1st verse: a point (Drawbar Organ)");
        // the 2nd verse's plays, and nothing is told of it
        await Assert.That((await TitlesOf(page, 2)).Single()).IsEqualTo("Bar 2 beat 1: Drawbar Organ from here");
        await Segment(page, 0).PressAsync("PageDown");
        await Shown(page, () => Segment(page, 0).PressAsync("Delete"));
        await Assert.That(await Ticks(page, 0).CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ByTheKeys_APointIsAdded_SteppedReachedAndRemoved_TheIntroSayingWhyNot()
    {
        var view = await View(site);
        var bridge = Section(view, BridgeColumn);
        await using var page = await Open(Song);
        await page.Playable();
        // the ruler by its keys to the bridge's 2nd bar, then the lanes grid
        var ruler = page.Page.GetByRole(AriaRole.Slider, new() { Name = "Position", Exact = true });
        await ruler.FocusAsync();
        await ruler.PressAsync("Home");
        var bar = view.GetProperty("appearances")[BridgeColumn].GetProperty("firstBar").GetInt32() + 1;
        for (var i = 0; i < bar; i++) await ruler.PressAsync("ArrowRight");
        await Reach(page, Key, BridgeColumn);
        var request = await Remade(page, () => Focused(page, "points:add").PressAsync("Enter"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{bridge} {Choice} 2:1:own -"]);
        await page.Until(() => IsFocused(Focused(page, "point:0:value")), "focus on the point's select");
        await Assert.That(await Focused(page, "point:0:value").GetAttributeAsync("aria-label")).IsEqualTo("Instrument from here");
        await Assert.That(await Lines(page).GetAttributeAsync("aria-label")).IsEqualTo($"Bar 2 ({bar + 1}), beat 1: the section's instrument (String Ensemble 1)");
        request = await Remade(page, () => Focused(page, "point:0:value").SelectOptionAsync(Organ));
        request = await Remade(page, () => Focused(page, "point:0:later").PressAsync("Enter"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{bridge} {Choice} 2:1.5:{Organ} -"]);

        // Escape to the segment, the point selected, PageUp saying it, Enter to its line; a click on the segment clears it, Enter then to the row
        await Focused(page, "point:0:later").PressAsync("Escape");
        await page.Until(() => IsFocused(Segment(page, BridgeColumn)), "focus back on the segment");
        await Segment(page, BridgeColumn).PressAsync("PageUp");
        await Assert.That(await page.Status()).IsEqualTo("Chords' instrument in the bridge, bar 2 beat 1.5: Drawbar Organ");
        await Segment(page, BridgeColumn).PressAsync("Enter");
        await page.Until(() => IsFocused(Focused(page, "point:0:value")), "focus on the selected point's select");
        await Focused(page, "point:0:value").PressAsync("Escape");
        await Segment(page, BridgeColumn).ClickAsync(new LocatorClickOptions { Position = new Position { X = 3, Y = 8 } });
        await Assert.That(await Ticks(page, BridgeColumn).GetAttributeAsync("class")).DoesNotContain("is-selected");
        await Segment(page, BridgeColumn).PressAsync("g");
        await Assert.That(await page.Status()).IsEqualTo("No point selected: press one, or double click it to remove it");
        await ToTheRow(page);
        await page.Until(() => IsFocused(Choose(page)), "focus on the row's select");

        // the intro and the ending take none, said in the block, with nothing to press
        foreach (var (column, name) in new[] { (-1, "the intro"), (6, "the ending") })
        {
            await Reach(page, Key, column);
            await Assert.That(await Block(page).TextContentAsync()).IsEqualTo($"Chords' instrument: {name} takes no points, the sections do");
            await Segment(page, column).PressAsync("PageDown");
            await Assert.That(await page.Status()).IsEqualTo("No points here");
        }

        // its line's Remove, the list with it, focus on the block's box
        await Reach(page, Key, BridgeColumn);
        await Segment(page, BridgeColumn).PressAsync("PageDown");
        await Shown(page, () => Focused(page, "point:0:remove").PressAsync("Enter"));
        await Assert.That(await Ticks(page, BridgeColumn).CountAsync()).IsEqualTo(0);
        await page.Until(() => IsFocused(Block(page).Locator(".map-set-box")), "focus on the block's box");

        // no lane of the drums' instrument or the riff's twin's, so no place to add a point to
        await page.Page.Locator(".map-lanes-button").ClickAsync();
        await Assert.That(await page.Page.Locator(".map-lanes-menu input[value='section.instrument.drum'], .map-lanes-menu input[value='section.instrument.riffTwin']").CountAsync()).IsEqualTo(0);
        await Assert.That(await page.Page.Locator($".map-lanes-menu input[value='{Key}']").CountAsync()).IsEqualTo(1);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task ManyTicksInAShortAppearance_AreEachPressed_OneAtItsEdgeToo_HeldBetweenItsNeighbours()
    {
        var view = await View(site);
        var bridge = Section(view, BridgeColumn);
        // one on each beat of a bar and one on the bridge's last eighth
        const string points = "2:1:flute 2:1.5:cello 2:2:flute 2:2.5:cello 2:3:flute 2:3.5:cello 8:3.5:flute";
        await using var page = await Open($"{Song}#edits={Edits(ListAt(view, BridgeColumn, Choice, points))}");
        await page.Until(async () => await Ticks(page, BridgeColumn).CountAsync() == 7, "the ticks");
        await page.Page.Locator(".map-zoom-in").ClickAsync();
        await Reach(page, Key, BridgeColumn);
        for (var i = 0; i < 7; i++)
        {
            await Ticks(page, BridgeColumn).Nth(i).ScrollIntoViewIfNeededAsync();
            var (x, y) = await Middle(Ticks(page, BridgeColumn).Nth(i));
            await page.Page.Mouse.ClickAsync((float)x, (float)y);
            await Assert.That(await Ticks(page, BridgeColumn).Nth(i).GetAttributeAsync("class")).Contains("is-selected").Because($"tick {i}");
        }

        // the first dragged past its neighbours is held before the next; back in the bar before, one request
        await Ticks(page, BridgeColumn).Nth(0).ScrollIntoViewIfNeededAsync();
        var box = (await Segment(page, BridgeColumn).BoundingBoxAsync())!;
        var request = await Remade(page, () => Drag(page, Ticks(page, BridgeColumn).Nth(0), -box.Width / 16, 0));
        await Assert.That(Lists(request).Single()).IsEqualTo($"{bridge} {Choice} 1:2.5:flute {points[(points.IndexOf(' ') + 1)..]} -");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task WhatIsToldOfAList_IsAtItsAppearance_OnItsOwnPointsAlone_InFreeSectionsToo()
    {
        // a free section played five times, its 1st appearance striking nothing on the organ before the flute
        var free = await View(site, "free1");
        await using (var page = await Open($"?song=free1#edits={Edits(ListAt(free, FirstOfFive(free), Choice, $"1:1:{Organ} 1:1.25:flute"))}"))
        {
            var columns = Enumerable.Range(0, free.GetProperty("appearances").GetArrayLength()).Where(x => Section(free, x) == Section(free, FirstOfFive(free))).ToArray();
            await page.Until(async () => await Ticks(page, columns[^1]).CountAsync() == 1, "the ticks");
            // the same request asked of the server: where it says the list leaves a point out, by its appearances
            var answer = await page.Page.APIRequest.PostAsync("api/songs/generate", new() { Data = page.Requests.Last(x => x.Ended == "200").Body.GetRawText(), Headers = new Dictionary<string, string> { ["accept"] = "application/json", ["content-type"] = "application/json" } });
            var told = (await answer.JsonAsync())!.Value.GetProperty("view").GetProperty("edits").GetProperty("notApplied").EnumerateArray()
                .Single(x => x.GetProperty("choice").GetString() == Choice);
            var at = told.GetProperty("at").EnumerateArray().Select(x => x.GetProperty("appearance").GetInt32()).ToArray();
            await Assert.That(at.Length).IsGreaterThan(0).And.IsLessThan(columns.Length);
            foreach (var column in columns)
                await Assert.That((await NameOf(page, column))!.Contains("played otherwise")).IsEqualTo(at.Contains(column)).Because($"column {column}");
            await Assert.That(page.Errors).IsEmpty();
        }

        var view = await View(site);
        // the bridge's last point past its end: neither of those that play says so, the segment and the block do; and in the
        // choruses, whose form holds them, each of two instruments, one's name within the other's, its own note alone
        await using (var page = await Open($"{Song}#edits={Edits(ListAt(view, BridgeColumn, Choice, $"1:1:flute 3:1:cello 40:1:{Organ}"), ListAt(view, 1, Choice, "2:1:panFlute 9:1:flute"))}"))
        {
            await page.Until(async () => await Ticks(page, BridgeColumn).CountAsync() == 1, "the bridge's tick");
            await Assert.That(await TitlesOf(page, BridgeColumn)).IsEquivalentTo(["Bar 3 beat 1: Cello from here"]);
            await Assert.That(await NameOf(page, BridgeColumn)).EndsWith("played otherwise");
            await Reach(page, Key, BridgeColumn);
            await Assert.That(await Block(page).Locator(".map-set-state").TextContentAsync()).Contains("1 of 3 points past the 1st bridge's end");
            foreach (var (column, nth) in new[] { (1, "1st"), (3, "2nd"), (5, "3rd") })
                await Assert.That(await TitlesOf(page, column)).IsEquivalentTo([
                    $"Bar 2 beat 1: Pan Flute from here · The pan flute plays over the {nth} chorus's form, which holds the chords to the tremolo strings",
                    $"Bar 9 beat 1: Flute from here · The flute plays over the {nth} chorus's form, which holds the chords to the tremolo strings · The counter-melody also plays the flute in the {nth} chorus"
                ]);
            await Assert.That(page.Errors).IsEmpty();
        }
    }

    /// <summary>The first column of a section that plays five times.</summary>
    private static int FirstOfFive(JsonElement view) =>
        Enumerable.Range(0, view.GetProperty("appearances").GetArrayLength()).GroupBy(x => Section(view, x)).First(x => x.Count() == 5).First();

    [Test]
    public async Task AListOneAppearanceLeavesOut_IsToldThere_OnANumericLaneToo_AndIsAppliedInTheOthers()
    {
        const string velocity = "lane:velocity:chords";
        var view = await View(site);
        // every verse's, the chords resting in the 1st
        await using var page = await OpenSong(site, $"{Song}#edits={Edits(ListAt(view, 0, "lane.velocity.chords", "2:1:+0.3"), ListAt(view, 0, Choice, $"2:1:{Organ}"))}", Shown(Velocity, Key, velocity));
        await page.Until(async () => await Handles(page, velocity, 2).CountAsync() == 1, "the verses' handles");
        await Assert.That(await Handles(page, velocity, 0).GetAttributeAsync("title")).EndsWith(" · Not applied: the chords plays no note in the 1st verse");
        await Assert.That(await Handles(page, velocity, 2).GetAttributeAsync("title")).DoesNotContain("Not applied");
        await Assert.That((await TitlesOf(page, 0)).Single()).EndsWith(" · Not applied: the chords play no note in the 1st verse");
        await Assert.That((await TitlesOf(page, 2)).Single()).IsEqualTo("Bar 2 beat 1: Drawbar Organ from here");
        await Assert.That(await NameOf(page, 2)).IsEqualTo("Chords' instrument in the 2nd verse: String Ensemble 1, a point");
        // its rows at This and at Every
        await Reach(page, Key, 2);
        await Assert.That(await Block(page).Locator(".map-set-state").TextContentAsync()).IsEqualTo("Every verse: a point");
        await AtEvery(page);
        await Assert.That(await Block(page).Locator(".map-set-state").TextContentAsync()).IsEqualTo("A point · not applied: the chords play no note in the 1st verse");
        await Reach(page, Key, 0);
        await Assert.That(await Block(page).Locator(".map-set-state").TextContentAsync()).IsEqualTo("Every verse: a point · not applied: the chords play no note in the 1st verse");
        // and among the changes the song plays, with why not everywhere
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Assert.That(await page.Page.Locator(".map-not-applied").CountAsync()).IsEqualTo(0);
        await Assert.That(await page.Page.Locator(".map-points-row .map-note").AllTextContentsAsync())
            .IsEquivalentTo(["not applied: the chords plays no note in the 1st verse", "not applied: the chords play no note in the 1st verse"]);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task SameAsBefore_WhereEveryChorussOnePointStartsTheSegment_WritesItsOwn_NotRefused()
    {
        var view = await View(site);
        var chorus = Section(view, 1);
        // the verses on the tremolo strings the choruses would play but for every chorus's organ
        await using var page = await Open($"{Song}#edits={Edits([ListAt(view, 2, Key, "tremoloStrings")], [ListAt(view, 1, Choice, $"1:1:{Organ}")])}");
        await page.Until(async () => (await NameOf(page, 3))?.Contains("Drawbar Organ") == true, "the choruses on the organ");
        await Reach(page, Key, 3);
        var request = await Remade(page, () => Segment(page, 3).PressAsync("Shift+Delete"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{chorus} {Choice} 1:1:{Organ} -", $"{chorus} {Choice} 1:1:tremoloStrings {AtOf(view, 3)}"]);
        await Assert.That(await NameOf(page, 3)).Contains(": Tremolo Strings, overridden");
        await Assert.That(await NameOf(page, 5)).Contains(": Drawbar Organ, overridden");
        await Assert.That(page.Errors).IsEmpty();
    }

    /// <summary>The verse after a chorus whose last point is the organ, set to the organ: no change from it, and yet its words are its own, not a run's before the point.</summary>
    [Test]
    public async Task AnAppearanceAfterAPoint_SaysItsInstrument_WhereItIsThePointsToo()
    {
        var view = await View(site);
        await using var page = await Open($"{Song}#edits={Edits([ListAt(view, 2, Key, Organ)], [ListAt(view, 1, Choice, $"3:1:{Organ}")])}");
        await page.Until(async () => await Ticks(page, 1).CountAsync() == 1, "the choruses' ticks");
        await Assert.That(await NameOf(page, 2)).Contains(": Drawbar Organ, overridden");
        await Assert.That(await Segment(page, 2).Locator(".map-value-text").AllTextContentsAsync()).IsEquivalentTo(["Drawbar Organ"]);
        await Assert.That(await Segment(page, 1).EvaluateAsync<bool>("x => [...x.querySelectorAll('.map-value-word')].every((y) => y.getBoundingClientRect().right <= x.getBoundingClientRect().right)")).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task APointOfTheSectionsOwnAlone_SpeaksOfNoTicks_AndTheGridsRowSaysThePointsAfterAStart()
    {
        var view = await View(site);
        await using var page = await Open($"{Song}#edits={Edits(ListAt(view, BridgeColumn, Choice, "1:1:own"), ListAt(view, 1, Choice, $"1:1:{Organ} 2:1:cello 3:1:flute 4:1:own"))}");
        await page.Until(async () => await Ticks(page, 1).CountAsync() == 3, "the choruses' ticks");
        await Reach(page, Key, BridgeColumn);
        await Segment(page, BridgeColumn).PressAsync("Delete");
        await Assert.That(await page.Status()).IsEqualTo("Not overridden at its start; PageDown selects the point there; Shift+Delete makes it the same as before");
        await Segment(page, BridgeColumn).PressAsync("g");
        await Assert.That(await page.Status()).IsEqualTo("No point selected: PageDown selects the one at its start");
        await Segment(page, BridgeColumn).PressAsync("PageDown");
        await Segment(page, BridgeColumn).PressAsync("g");
        await Assert.That(await page.Status()).IsEqualTo("A choice point holds");

        // in the grid, nothing changes along the bridge, and three points do along a chorus the organ starts
        var cells = page.Page.Locator(".map-cell[data-part='chords']");
        await cells.Nth(BridgeColumn).ClickAsync();
        await page.Until(async () => await Block(page).CountAsync() == 0, "the cell selected in the grid");
        await Assert.That(string.Join("|", await Row(page).Locator(".map-set-second .map-note").AllTextContentsAsync())).DoesNotContain("along");
        await cells.Nth(3).ClickAsync();
        await page.Until(async () => (await Row(page).Locator(".map-set-state").TextContentAsync())!.Contains("by a point at its start"), "the chorus's row");
        await Assert.That(await Row(page).Locator(".map-set-second .map-note").AllTextContentsAsync()).Contains("3 points change it along the 2nd chorus, on its lane.");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task Enter_OnATickOrASegment_OpensTheValuesItsRowIsIn()
    {
        var view = await View(site);
        await using var page = await Open($"{Song}#edits={Edits(ListAt(view, BridgeColumn, Choice, $"3:1:{Organ}"))}");
        await page.Until(async () => await Ticks(page, BridgeColumn).CountAsync() == 1, "the tick");
        await Reach(page, Key, BridgeColumn);
        var fold = page.Page.Locator(".map-selected details.map-cell-values");
        async Task Fold()
        {
            await Focused(page, "values").ClickAsync();
            await page.Until(async () => await fold.GetAttributeAsync("open") is null, "the Values folded");
        }

        await Fold();
        await ToTheRow(page);
        await page.Until(() => IsFocused(Choose(page)), "focus on the row's select, its fold open");
        await Choose(page).PressAsync("Escape");
        await Segment(page, BridgeColumn).PressAsync("PageDown");
        await Fold();
        await Segment(page, BridgeColumn).PressAsync("Enter");
        await page.Until(() => IsFocused(Focused(page, "point:0:value")), "focus on the point's select, its fold open");
        // and from the Changes tab
        await page.Page.Locator("#map-changes-tab").ClickAsync();
        await Segment(page, BridgeColumn).FocusAsync();
        await Segment(page, BridgeColumn).PressAsync("Enter");
        await page.Until(() => IsFocused(Focused(page, "point:0:value")), "focus on the point's select, its tab shown");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TwoEditsBeforeTheFirstAnswer_AreBothMade_AndOneWhoseAnswerFails_LeavesTheListAsItIsHeard()
    {
        var view = await View(site);
        var bridge = Section(view, BridgeColumn);
        await using var page = await Open($"{Song}#edits={Edits(ListAt(view, BridgeColumn, Choice, $"2:1:{Organ} 4:1:own"))}");
        await page.Until(async () => await Ticks(page, BridgeColumn).CountAsync() == 2, "the ticks");
        await Reach(page, Key, BridgeColumn);

        page.Slow = TimeSpan.FromMilliseconds(1500);
        var before = page.Requests.Count;
        await Focused(page, "point:0:value").SelectOptionAsync("cello");
        await page.OnItsWay();
        await Focused(page, "point:1:value").SelectOptionAsync("flute");
        await page.Until(async () => (await TitlesOf(page, BridgeColumn)).SequenceEqual(["Bar 2 beat 1: Cello from here", "Bar 4 beat 1: Flute from here"]), "both edits shown", 30);
        await page.Settled(30);
        page.Slow = TimeSpan.Zero;
        await Assert.That(Lists(page.Since(before).Last(x => x.Ended == "200"))).IsEquivalentTo([$"{bridge} {Choice} 2:1:cello 4:1:flute -"]);

        // turned away every time it is asked, its retries too: the list as the song heard plays it, which the next edit starts from
        page.Busy = 10;
        await Focused(page, "point:0:value").SelectOptionAsync("trumpet");
        await page.Until(async () => (await page.Status()).StartsWith("Your change was not made"), "the edit given up", 30);
        page.Busy = 0;
        await Assert.That(await TitlesOf(page, BridgeColumn)).IsEquivalentTo(["Bar 2 beat 1: Cello from here", "Bar 4 beat 1: Flute from here"]);
        await Assert.That(await Focused(page, "point:0:value").InputValueAsync()).IsEqualTo("cello");
        var request = await Remade(page, () => Focused(page, "point:1:value").SelectOptionAsync("tuba"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{bridge} {Choice} 2:1:cello 4:1:tuba -"]);
    }

    /// <summary>An edited link's fragment, of these sets and these point lists.</summary>
    private static string Edits(JsonObject[] sets, JsonObject[] points)
    {
        var edits = new JsonObject { ["sets"] = new JsonArray([..sets]), ["points"] = new JsonArray([..points]) };
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(edits.ToJsonString())).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    private static string Edits(params JsonObject[] points) => LanePointsTest.Edits(points);
}
