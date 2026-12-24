using Microsoft.Playwright;
using static Rmg.Tests.Page.LanePointsTest;

namespace Rmg.Tests.Page;

/// <summary>
///     The playing lanes' points by the keyboard and the inspector (daw §5, Editing with the keyboard and the inspector, step
///     E3b2): the Playing block of the lane and the cell selected, under its column's head, "Points", its row's box "Points set here:
///     ‹lane›" ticked where the list it means is there, ticking copying the list in force or adding a point at the start,
///     unticking removing it; its second line at This and at Every; its slider while no list plays there; a line for each point
///     with its place stepper, its slider, its Glide and its Remove; Add a point at the cursor, off with its reason; the link to
///     the value entry's row; and in the lanes grid Enter, PageUp and PageDown, Delete's words and Alt+← left to the browser.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public sealed class LanePointsKeysTest(Site site)
{
    private static ILocator Block(SongPage page, string key) => page.Page.Locator($".map-selected .map-playing-block[data-lane='{key}']");

    private static ILocator Row(SongPage page, string key) => Block(page, key).Locator(".map-set");

    private static ILocator Box(SongPage page, string key) => Row(page, key).Locator(".map-set-box");

    private static ILocator Lines(SongPage page, string key) => Block(page, key).Locator(".map-point-line");

    private static ILocator Focused(SongPage page, string focusKey) => page.Page.Locator($".map-selected [data-focus-key='{focusKey}']");

    [Test]
    public async Task TheRowsSlider_AddsAPointAtTheStart_Ticked_ThenItsLineSteppedGlidedAndRemoved_FocusKeptAcrossEachRemake()
    {
        var view = await View(site);
        var section = Section(view, BridgeColumn);
        await using var page = await OpenSong(site, Song);
        await Reach(page, Velocity, BridgeColumn);

        // the block under its own head, its box named for points, unticked, a slider while no list plays here
        await page.Until(() => Block(page, Velocity).IsVisibleAsync(), "the Playing block");
        await Assert.That(await Block(page, Velocity).Locator(".map-set-columns").TextContentAsync()).IsEqualTo("Points");
        await Assert.That(await Box(page, Velocity).GetAttributeAsync("aria-label")).IsEqualTo("Points set here: Melody velocity");
        await Assert.That(await Box(page, Velocity).IsCheckedAsync()).IsFalse();
        var slider = Row(page, Velocity).Locator("input[type=range]");
        await Assert.That(await slider.GetAttributeAsync("aria-valuetext")).IsEqualTo("+0");

        // a step of the slider: a point at the bridge's start, ticked, one change, focus on its line's slider after the remake
        var request = await Remade(page, () => slider.PressAsync("ArrowRight"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{section} lane.velocity.melody 1:1:+0.05 -"]);
        await Assert.That(await page.Status()).StartsWith("Melody velocity in the bridge, bar 1 beat 1: +0.05, point added.");
        await Assert.That(await Box(page, Velocity).IsCheckedAsync()).IsTrue();
        await Assert.That(await Row(page, Velocity).Locator(".map-set-state").TextContentAsync()).IsEqualTo("A point");
        await Assert.That(await Row(page, Velocity).Locator("input[type=range]").CountAsync()).IsEqualTo(0);
        var firstBar = view.GetProperty("appearances")[BridgeColumn].GetProperty("firstBar").GetInt32();
        await Assert.That(await Lines(page, Velocity).Locator(".map-point-place").TextContentAsync()).IsEqualTo($"Bar 1 ({firstBar + 1}), beat 1");
        await page.Until(() => IsFocused(Focused(page, "point:0:value")), "focus on the point's slider");

        // its slider by a key, focus staying on it across the remake
        request = await Remade(page, () => Focused(page, "point:0:value").PressAsync("ArrowRight"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{section} lane.velocity.melody 1:1:+0.1 -"]);
        await Assert.That(await page.Status()).StartsWith("Melody velocity in the bridge, bar 1 beat 1: +0.1, point moved.");
        await page.Until(() => IsFocused(Focused(page, "point:0:value")), "focus kept on the point's slider");

        // a beat later, an eighth in 6/8, written in quarters; with Shift a 16th; focus kept on the stepper
        request = await Remade(page, () => Focused(page, "point:0:later").PressAsync("Enter"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{section} lane.velocity.melody 1:1.5:+0.1 -"]);
        await page.Until(() => IsFocused(Focused(page, "point:0:later")), "focus kept on the stepper");
        request = await Remade(page, () => Focused(page, "point:0:later").PressAsync("Shift+Enter"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{section} lane.velocity.melody 1:1.75:+0.1 -"]);
        // a beat earlier from the 16th, snapped to the eighth as a drag is; then held at the appearance's start (songs made
        // before, which the page keeps, shown without a request)
        await Shown(page, () => Focused(page, "point:0:earlier").ClickAsync());
        await Assert.That(await Handles(page, Velocity, BridgeColumn).GetAttributeAsync("data-beat")).IsEqualTo("1.5");
        await Shown(page, () => Focused(page, "point:0:earlier").ClickAsync());
        await Assert.That(await Handles(page, Velocity, BridgeColumn).GetAttributeAsync("data-beat")).IsEqualTo("1");
        var before = page.Requests.Count;
        await Focused(page, "point:0:earlier").ClickAsync();
        await Assert.That(await page.Status()).IsEqualTo("Held in the bridge");
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Requests.Count).IsEqualTo(before);

        // its Glide by Space; then Delete on its line removes it, the list with it, focus on the row's box
        request = await Remade(page, () => Focused(page, "point:0:glide").PressAsync("Space"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{section} lane.velocity.melody 1:1:+0.1g -"]);
        await Assert.That(await page.Status()).StartsWith("Melody velocity in the bridge, bar 1 beat 1: +0.1, glides.");
        await Shown(page, () => Focused(page, "point:0:glide").PressAsync("Delete"));
        await Assert.That(await Handles(page, Velocity, BridgeColumn).CountAsync()).IsEqualTo(0);
        await Assert.That(await page.Status()).StartsWith("Melody velocity in the bridge, bar 1 beat 1: +0.1, point removed.");
        await Assert.That(await Lines(page, Velocity).CountAsync()).IsEqualTo(0);
        await page.Until(() => IsFocused(Box(page, Velocity)), "focus on the row's box");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task UnderThis_TheBoxSaysEveryChorussPoints_TickingCopiesThem_AtEveryItVaries_AndUntickingRemovesEach()
    {
        var view = await View(site);
        var chorus = Section(view, 1);
        var every = $"{chorus} lane.velocity.melody 1:1:+0.5 3:1:-0.5 -";
        await using var page = await OpenSong(site, $"{Song}#edits={Edits(ListAt(view, 1, "lane.velocity.melody", "1:1:+0.5 3:1:-0.5"))}");
        await page.Until(async () => await Handles(page, Velocity, 3).CountAsync() == 2, "every chorus's handles");
        await Reach(page, Velocity, 3);

        // under This, every chorus's two points, the box unticked, a line each
        await page.Until(() => Block(page, Velocity).IsVisibleAsync(), "the Playing block");
        await Assert.That(await Box(page, Velocity).IsCheckedAsync()).IsFalse();
        await Assert.That(await Row(page, Velocity).Locator(".map-set-state").TextContentAsync()).IsEqualTo("Every chorus: 2 points");
        await Assert.That(await Lines(page, Velocity).CountAsync()).IsEqualTo(2);
        // Delete on the row says where they are removed, asking nothing
        var before = page.Requests.Count;
        await Box(page, Velocity).PressAsync("Delete");
        await Assert.That(await page.Status()).IsEqualTo("The 2nd chorus plays every chorus' points: remove them at Every");
        await Task.Delay(SongPage.PastRemake);
        await Assert.That(page.Requests.Count).IsEqualTo(before);

        // ticked: every chorus's list copied into the 2nd chorus's own, one change
        var request = await Remade(page, () => Box(page, Velocity).PressAsync("Space"));
        await Assert.That(Lists(request)).IsEquivalentTo([every, $"{chorus} lane.velocity.melody 1:1:+0.5 3:1:-0.5 {AtOf(view, 3)}"]);
        await Assert.That(await page.Status()).StartsWith("Melody velocity in the 2nd chorus: points set here only, copied from every chorus'.");
        await Assert.That(await Box(page, Velocity).IsCheckedAsync()).IsTrue();
        await Assert.That(await Row(page, Velocity).Locator(".map-set-state").TextContentAsync()).IsEqualTo("2 points");

        // at Every: every chorus's, ticked, the 2nd chorus playing its own
        await AtEvery(page);
        await Assert.That(await Box(page, Velocity).IsCheckedAsync()).IsTrue();
        await Assert.That(await Row(page, Velocity).Locator(".map-set-state").TextContentAsync()).IsEqualTo("2 points · the points below are set for the 2nd chorus only");

        // unticked at Every, every chorus's removed, the 2nd chorus's own kept; Delete on the row at This, its own
        request = await Remade(page, () => Box(page, Velocity).PressAsync("Space"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{chorus} lane.velocity.melody 1:1:+0.5 3:1:-0.5 {AtOf(view, 3)}"]);
        await Assert.That(await page.Status()).StartsWith("Melody velocity in every chorus: points removed.");
        await page.Page.Locator(".map-reach-option[data-reach='this']").ClickAsync();
        await page.Until(async () => await Box(page, Velocity).IsCheckedAsync(), "the 2nd chorus's own ticked at This");
        await Shown(page, () => Box(page, Velocity).PressAsync("Delete"));
        await Assert.That(await Handles(page, Velocity, 3).CountAsync()).IsEqualTo(0);
        await Assert.That(await page.Status()).StartsWith("Melody velocity in the 2nd chorus: points removed.");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AtEvery_TheBoxTicked_PutsAListAtEveryChorus()
    {
        var view = await View(site);
        var chorus = Section(view, 1);
        await using var page = await OpenSong(site, Song);
        await Reach(page, Velocity, 3);
        await AtEvery(page);
        await Assert.That(await Box(page, Velocity).IsCheckedAsync()).IsFalse();
        var request = await Remade(page, () => Box(page, Velocity).PressAsync("Space"));
        await Assert.That(Lists(request)).IsEquivalentTo([$"{chorus} lane.velocity.melody 1:1:+0 -"]);
        await Assert.That(await page.Status()).StartsWith("Melody velocity in every chorus, bar 1 beat 1: +0, point added.");
        foreach (var column in new[] { 1, 3, 5 })
            await Assert.That(await Handles(page, Velocity, column).CountAsync()).IsEqualTo(1).Because($"column {column}");
        await Assert.That(await Box(page, Velocity).IsCheckedAsync()).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AtEvery_InAChorusWithItsOwnList_TheBoxCopiesItToEveryChorus()
    {
        var view = await View(site);
        var chorus = Section(view, 1);
        var own = $"{chorus} lane.velocity.melody 2:1:+0.3 {AtOf(view, 3)}";
        await using var page = await OpenSong(site, $"{Song}#edits={Edits(ListAt(view, 3, "lane.velocity.melody", "2:1:+0.3", own: true))}");
        await page.Until(async () => await Handles(page, Velocity, 3).CountAsync() == 1, "the 2nd chorus's handle");
        await Reach(page, Velocity, 3);
        await AtEvery(page);

        // unticked, the lines the 2nd chorus's own, which its second line says; Delete on it says there are none for every chorus
        await Assert.That(await Box(page, Velocity).IsCheckedAsync()).IsFalse();
        await Assert.That(await Row(page, Velocity).Locator(".map-set-state").TextContentAsync()).IsEqualTo("No points for every chorus · the points below are set for the 2nd chorus only");
        await Assert.That(await Lines(page, Velocity).CountAsync()).IsEqualTo(1);
        await Box(page, Velocity).PressAsync("Delete");
        await Assert.That(await page.Status()).IsEqualTo("No points for every chorus");

        // ticked: the list in force, the 2nd chorus's own, copied to every chorus's, the 2nd chorus keeping its own
        var request = await Remade(page, () => Box(page, Velocity).PressAsync("Space"));
        await Assert.That(Lists(request)).IsEquivalentTo([own, $"{chorus} lane.velocity.melody 2:1:+0.3 -"]);
        await Assert.That(await page.Status()).StartsWith("Melody velocity in every chorus: points from the 2nd chorus'.");
        foreach (var column in new[] { 1, 5 })
            await Assert.That(await Handles(page, Velocity, column).CountAsync()).IsEqualTo(1).Because($"column {column}");
        await Assert.That(await Box(page, Velocity).IsCheckedAsync()).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task Enter_OnAnIntroTheSongDoesNotPlayOrALaneTakingNone_SaysWhy_AsItsPlayingBlockDoes()
    {
        await using var page = await OpenSong(site, Song, Shown(Velocity, "lane:legato:melody"));
        await page.Until(() => Lane(page, "lane:legato:melody").IsVisibleAsync(), "the read-only lane shown");
        // the intro's cell of a song whose intro of entries plays as its first section
        var intro = Lane(page, Velocity).Locator("[role=gridcell][data-place='intro']");
        await intro.FocusAsync();
        await page.Until(async () => await intro.GetAttributeAsync("aria-selected") == "true", "the intro's cell selected");
        await intro.PressAsync("Enter");
        await Assert.That(await page.Status()).IsEqualTo("Melody velocity: the intro plays as the first section: its points are its");
        await Assert.That(await Block(page, Velocity).TextContentAsync()).IsEqualTo("Melody velocity: the intro plays as the first section: its points are its");
        await Assert.That(await IsFocused(intro)).IsTrue();

        await Reach(page, "lane:legato:melody", 1);
        await Cell(page, "lane:legato:melody", 1).PressAsync("Enter");
        await Assert.That(await page.Status()).IsEqualTo("Melody legato: Read-only: an on/off mark, which adding cannot adjust.");
        await Assert.That(await Block(page, "lane:legato:melody").TextContentAsync()).IsEqualTo("Melody legato: Read-only: an on/off mark, which adding cannot adjust.");
        await Assert.That(await Block(page, "lane:legato:melody").Locator(".map-set-box").CountAsync()).IsEqualTo(0);
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AddAtTheCursor_OffWithItsReasonElsewhere_AddsAtTheAdjustmentInForce_ThenPageKeysAndEnterReachThePoints()
    {
        var view = await View(site);
        var section = Section(view, BridgeColumn);
        await using var page = await OpenSong(site, $"{Song}#edits={Edits(ListAt(view, BridgeColumn, "lane.velocity.melody", "2:1:+0.5 4:1:-0.5"))}");
        await page.Until(async () => await Handles(page, Velocity, BridgeColumn).CountAsync() == 2, "the points' handles");

        // a click puts the cursor once the song can play, which wants the server's soundfont, a fresh checkout having none
        await page.Playable();

        // the cursor in the 1st chorus: Add off in the bridge, its reason its title and its description
        await Cell(page, Velocity, 1).ClickAsync();
        await Reach(page, Velocity, BridgeColumn);
        var add = Block(page, Velocity).Locator(".map-points-add");
        await Assert.That(await add.IsDisabledAsync()).IsTrue();
        await Assert.That(await add.GetAttributeAsync("title")).IsEqualTo("The cursor is not in the bridge");
        var why = await add.GetAttributeAsync("aria-describedby");
        await Assert.That(await page.Page.Locator($"#{why}").TextContentAsync()).IsEqualTo("The cursor is not in the bridge");

        // the cursor at the bridge's 3rd bar: Add puts a point there at the +0.5 held, gliding after the one before, selected, its line focused
        var (x, y) = await PointOf(page, view, Velocity, BridgeColumn, SecondsOf(view, BridgeColumn, 3, 1) + 0.03);
        await page.Page.Mouse.ClickAsync((float)x, (float)y);
        await page.Until(async () => !await add.IsDisabledAsync(), "Add on with the cursor in the bridge");
        var request = await Remade(page, () => add.ClickAsync());
        await Assert.That(Lists(request)).IsEquivalentTo([$"{section} lane.velocity.melody 2:1:+0.5 3:1:+0.5g 4:1:-0.5 -"]);
        await Assert.That(await page.Status()).StartsWith("Melody velocity in the bridge, bar 3 beat 1: +0.5, point added.");
        await page.Until(() => IsFocused(Focused(page, "point:1:value")), "focus on the added point's slider");
        await Assert.That(await Lines(page, Velocity).Nth(1).GetAttributeAsync("class")).Contains("is-selected");
        await Assert.That(await Handles(page, Velocity, BridgeColumn).Nth(1).GetAttributeAsync("class")).Contains("is-selected");

        // Escape back to the cell; PageDown the next point, PageUp twice the first, held there
        await Focused(page, "point:1:value").PressAsync("Escape");
        await page.Until(() => IsFocused(Cell(page, Velocity, BridgeColumn)), "focus back on the cell");
        var cell = Cell(page, Velocity, BridgeColumn);
        await cell.PressAsync("PageDown");
        await Assert.That(await Handles(page, Velocity, BridgeColumn).Nth(2).GetAttributeAsync("class")).Contains("is-selected");
        await Assert.That(await page.Status()).IsEqualTo("Melody velocity in the bridge, bar 4 beat 1: -0.5");
        await cell.PressAsync("PageUp");
        await cell.PressAsync("PageUp");
        await cell.PressAsync("PageUp");
        await Assert.That(await Handles(page, Velocity, BridgeColumn).Nth(0).GetAttributeAsync("class")).Contains("is-selected");
        await Assert.That(await page.Status()).IsEqualTo("Melody velocity in the bridge, bar 2 beat 1: +0.5");
        await Assert.That(await IsFocused(cell)).IsTrue();

        // Enter to the selected point's line; with none selected, to the row's box
        await cell.PressAsync("Enter");
        await page.Until(() => IsFocused(Focused(page, "point:0:value")), "focus on the selected point's line");
        await Assert.That(await Lines(page, Velocity).Nth(0).GetAttributeAsync("class")).Contains("is-selected");
        await Focused(page, "point:0:value").PressAsync("Escape");
        await page.Until(() => IsFocused(cell), "focus back on the cell");

        // the added point's Remove: the song as it was, made before, focus on the next point's Remove
        await Shown(page, () => Focused(page, "point:1:remove").ClickAsync());
        await Assert.That(await page.Status()).StartsWith("Melody velocity in the bridge, bar 3 beat 1: +0.5, point removed.");
        await Assert.That(await Handles(page, Velocity, BridgeColumn).CountAsync()).IsEqualTo(2);
        await page.Until(() => IsFocused(Focused(page, "point:1:remove")), "focus on the next point's Remove");

        await Reach(page, Velocity, 1);
        await Cell(page, Velocity, 1).PressAsync("PageDown");
        await Assert.That(await page.Status()).IsEqualTo("No points here");
        await Cell(page, Velocity, 1).PressAsync("Enter");
        await page.Until(() => IsFocused(Row(page, Velocity).Locator("input[type=range]")), "focus on the row's slider, with no list there");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task TheLink_RevealsTheLevelsRowWithoutACopy_AndTheTempoLaneLinksTheSectionsTempo()
    {
        await using var page = await OpenSong(site, Song);
        await Reach(page, Velocity, BridgeColumn);
        var link = Block(page, Velocity).Locator(".map-points-link");
        await Assert.That(await link.TextContentAsync()).Matches("^Melody's level: .+ ↗$");
        await link.ClickAsync();
        var row = page.Page.Locator(".map-selected [data-focus-key='row:levels.melody']");
        await page.Until(async () => await row.CountAsync() == 1 && await row.IsVisibleAsync(), "the levels' row shown");
        await Assert.That(await row.GetAttributeAsync("class")).Contains("is-highlighted");
        await Assert.That(await row.EvaluateAsync<bool>("x => x.contains(document.activeElement)")).IsTrue();
        await Assert.That(await Block(page, Velocity).Locator("[data-focus-key='levels.melody']").CountAsync()).IsEqualTo(0).Because("no copy of it in the block");
        // Escape in it back to the playing lane's cell
        await page.Page.Locator(".map-selected [data-focus-key='levels.melody']").PressAsync("Escape");
        await page.Until(() => IsFocused(Cell(page, Velocity, BridgeColumn)), "focus back on the velocity's cell");

        // the Tempo lane's link: the section's tempo row at its column head, revealed, one of it
        await Reach(page, "lane:tempo", BridgeColumn);
        var tempo = Block(page, "lane:tempo").Locator(".map-points-link");
        await Assert.That(await tempo.TextContentAsync()).Matches("^Tempo: .+ ↗$");
        await tempo.ClickAsync();
        row = page.Page.Locator(".map-selected [data-focus-key='row:section.tempo']");
        await page.Until(async () => await row.CountAsync() == 1 && await row.IsVisibleAsync(), "the tempo's row shown");
        await Assert.That(await row.EvaluateAsync<bool>("x => x.contains(document.activeElement)")).IsTrue();
        await Assert.That(await row.GetAttributeAsync("class")).Contains("is-highlighted");
        await Assert.That(page.Errors).IsEmpty();
    }

    [Test]
    public async Task AltLeft_InTheLanesGrid_IsLeftToTheBrowser()
    {
        await using var page = await OpenSong(site, Song);
        await Reach(page, Velocity, BridgeColumn);
        // the browser's own Back held off after the page has left the key alone, so that the test stays on the page
        await page.Page.EvaluateAsync("""
            () => { window.altLeft = null; document.addEventListener("keydown", (e) => { if (e.key === "ArrowLeft" && e.altKey) { window.altLeft = e.defaultPrevented; e.preventDefault(); } }); }
            """);
        await Cell(page, Velocity, BridgeColumn).PressAsync("Alt+ArrowLeft");
        await Assert.That(await page.Page.EvaluateAsync<bool?>("() => window.altLeft")).IsFalse();
        await Assert.That(await IsFocused(Cell(page, Velocity, BridgeColumn))).IsTrue();
        await Assert.That(page.Errors).IsEmpty();
    }
}
