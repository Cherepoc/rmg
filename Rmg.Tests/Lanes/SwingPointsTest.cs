using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Rendering;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;
using static Rmg.Tests.Lanes.PointsTest;

namespace Rmg.Tests.Lanes;

/// <summary>
///     The swing's points (daw §5, step E5): how late a pair's second note plays, changed along the song where the song swings
///     pairs, each pair swung as one, its ends on the beat, so that no place crosses another and every bar keeps its time.
/// </summary>
public sealed class SwingPointsTest
{
    /// <summary>Songs given a swing, that swing pairs, unset, each with its middle appearance, of four bars or more in a meter that pairs its notes.</summary>
    private static IEnumerable<(CorpusSong Song, int Index)> Swinging(int count, SongOverrides? overrides = null) =>
        TestCorpus.Streamed(Enumerable.Range(0, count), seed => TestCorpus.Unset(TestCorpus.Get(seed, overrides ?? new SongOverrides(Swing: 0.6))))
            .Where(x => x.Swing.Delay > 0).Select(x => (Song: x, Index: x.Map.Sections.Length / 2))
            .Where(x => x.Song.Map.Sections[x.Index] is { BarCount: >= 4 } span && span.Meter.SwingsPairs(x.Song.Swing.Period));

    private static double DelayAt(CorpusSong song, double at) =>
        song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetStateTimeline(StateKinds.SwingDelay).GetEffectiveValueAt(at);

    /// <summary>The song's places, 24 a beat, in order.</summary>
    private static double[] Places(CorpusSong song) => [..Enumerable.Range(0, (int)(song.Map.Duration * 24)).Select(x => x / 24.0)];

    /// <summary>The bars' starts of the song's sections and of its ending.</summary>
    private static IEnumerable<double> Bars(CorpusSong song) =>
        song.Map.Sections.SelectMany(x => Enumerable.Range(0, x.BarCount).Select(bar => x.Start + bar * x.Meter.BarDuration)).Append(song.Map.Ending.Start);

    /// <summary>That a song's warp keeps its places' order, and every bar at the second it plays at without the points.</summary>
    private static async Task KeepsOrderAndBars(CorpusSong given, CorpusSong song)
    {
        var played = Places(given).Select(given.Swing.Apply).ToArray();
        await Assert.That(played.Zip(played.Skip(1)).All(x => x.First < x.Second)).IsTrue().Because($"seed {song.Seed}");
        foreach (var bar in Bars(song))
            await Assert.That(given.Rendered.SecondsAt(given.Swing.Apply(bar))).IsEqualTo(song.Rendered.SecondsAt(song.Swing.Apply(bar))).Within(1e-9).Because($"seed {song.Seed} at {bar}");
    }

    private static string[] Left(CorpusSong given) => [..given.Song.Edits!.NotApplied.Where(x => x.Choice == "lane.swing").Select(x => x.Reason)];

    /// <summary>
    ///     A point straightening the middle appearance straightens it alone: inside, every place plays as in the song swung by
    ///     nothing, its lilt and waltz kept, and outside, a hook intro quoting it aside, where it played; its bars keep their time.
    /// </summary>
    [Test]
    public async Task ASwingPoint_StraightensItsAppearanceAlone_EveryBarKeepingItsTime()
    {
        var found = 0;
        foreach (var (song, index) in Swinging(24))
        {
            var given = With(song, List(song, index, "swing", "1:1:-0.25"));
            var span = song.Map.Sections[index];
            await Assert.That(Left(given)).IsEmpty().Because($"seed {song.Seed}");
            await KeepsOrderAndBars(given, song);
            var straight = (song.Swing with { Delay = 0 }).WarpsIn(span.Meter);
            var quoting = song.Map.Intro.Kind == IntroKind.Hook ? song.Map.Origin : 0;
            foreach (var at in Places(song).Where(x => x >= quoting))
                await Assert.That(given.Swing.Apply(at)).IsEqualTo(span.IsWithin(at) ? straight.Aggregate(at, (x, warp) => warp.Apply(x, span.Start)) : song.Swing.Apply(at)).Because($"seed {song.Seed} at {at}");
            await Assert.That(Places(song).Where(span.IsWithin).Any(x => Math.Abs(given.Swing.Apply(x) - song.Swing.Apply(x)) > 1e-3)).IsTrue().Because($"seed {song.Seed}");
            found++;
        }
        await Assert.That(found).IsGreaterThan(4);
    }

    /// <summary>
    ///     A glide steps from pair to pair, each pair's swing one value from its start to its end, an even step from the point
    ///     before, held to a quarter of the pair, and the places keep their order and the bars their time; a point inside a pair
    ///     plays from the pair's start, and a second in one pair is not applied.
    /// </summary>
    [Test]
    public async Task AGlide_StepsByPairs_APointInsideOnePlacedAtItsStart()
    {
        var (found, sixteenths) = (0, 0);
        // the drawn tempos, and slow ones, which swing their 16ths
        foreach (var (song, index) in Swinging(16).Concat(Swinging(8, new SongOverrides(Swing: 0.6, Tempo: 0.1))))
        {
            var (span, period) = (song.Map.Sections[index], song.Swing.Period);
            if (!span.Meter.Pairs(period))
                continue;
            var given = With(song, List(song, index, "swing", "1:1:-0.25 3:1:+0.25g"));
            await KeepsOrderAndBars(given, song);
            var (drawn, from, to) = (DelayAt(song, span.Start), span.Start, span.Start + 2 * span.Meter.BarDuration);
            for (var pair = from; pair < span.End - 1e-9; pair += period)
            {
                var expected = Math.Clamp(drawn - 0.25 + 0.5 * Math.Min(1, (pair - from) / (to - from)), 0, 0.25 * period);
                foreach (var at in new[] { pair, pair + period / 4, pair + period / 2, pair + period - 1e-3 })
                    await Assert.That(DelayAt(given, at)).IsEqualTo(expected).Within(1e-9).Because($"seed {song.Seed}, at {at}");
            }

            var late = (1.5 * period + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            var inside = With(song, List(song, index, "swing", $"1:{1 + period}:-0.25 1:{late}:+0.25"));
            await Assert.That(Left(inside).Single()).StartsWith("1 of 2 points at another point's place").Because($"seed {song.Seed}");
            var alone = With(song, List(song, index, "swing", $"1:{late}:-0.25"));
            await Assert.That(DelayAt(alone, span.Start)).IsEqualTo(drawn).Within(1e-12);
            await Assert.That(DelayAt(alone, span.Start + period)).IsEqualTo(0).Within(1e-12).Because($"seed {song.Seed}");
            found++;
            sixteenths += period < 1 ? 1 : 0;
        }
        Console.WriteLine($"{found} songs glided, {sixteenths} of them swinging 16ths");
        await Assert.That(found).IsGreaterThan(4);
        await Assert.That(sixteenths).IsGreaterThan(0);
    }

    /// <summary>
    ///     A bar of 7/8, its pairs beside a three, keeps its groups where they were under a point in its middle and a glide: every
    ///     group's start and every place of its three play where they did, its pairs' middles alone moved.
    /// </summary>
    [Test]
    [Arguments(4, 4, 6)]
    [Arguments(6, 4, 4)]
    public async Task ASevenEightBarsGroups_AreWhereTheyWere_UnderAPoint(int first, int second, int third)
    {
        var found = 0;
        foreach (var (song, index) in Swinging(16, new SongOverrides(Swing: 0.6, Meter: new Meter([first, second, third]))))
        {
            var (span, period) = (song.Map.Sections[index], song.Swing.Period);
            if (span.Meter.Pairs(period) || !span.Meter.HasSameBar(new Meter([first, second, third])))
                continue;
            var given = With(song, List(song, index, "swing", "2:2.5:-0.25 4:1:+0.1g"));
            await KeepsOrderAndBars(given, song);
            var pairs = Swing.PairsIn(span.Meter, period);
            bool InPair(double at) => pairs.Any(x => (at - span.Start) % span.Meter.BarDuration is var inBar && inBar > x + 1e-9 && inBar < x + period - 1e-9);
            var moved = 0;
            foreach (var at in Places(song).Where(span.IsWithin))
                if (!InPair(at))
                    await Assert.That(given.Swing.Apply(at)).IsEqualTo(song.Swing.Apply(at)).Within(1e-12).Because($"seed {song.Seed} at {at}");
                else
                    moved += Math.Abs(given.Swing.Apply(at) - song.Swing.Apply(at)) > 1e-6 ? 1 : 0;
            await Assert.That(moved).IsGreaterThan(0).Because($"seed {song.Seed}");
            found++;
        }
        await Assert.That(found).IsGreaterThan(2);
    }

    /// <summary>
    ///     A swing list in a song that plays straight, or lilts its threes and swings no pair, is not applied, whole, and the song
    ///     plays as it did; nor in a section of a swinging song whose meter holds no pair.
    /// </summary>
    [Test]
    public async Task ASwingPoint_WhereNoPairSwings_IsNotApplied()
    {
        var lilting = 0;
        foreach (var overrides in new[] { new SongOverrides(Swing: 0), new SongOverrides(Swing: 0.6, Meter: Meter.SixEight) })
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 8), seed => TestCorpus.Unset(TestCorpus.Get(seed, overrides))).Where(x => x.Swing.Delay <= 0))
        {
            var given = With(song, List(song, song.Map.Sections.Length / 2, "swing", "1:1:+0.1 2:1:+0.2g"));
            await Assert.That(given.Song.Edits!.NotApplied.Where(x => x.Choice == "lane.swing").Select(x => (x.Reason, x.Points))).IsEquivalentTo([("the song does not swing", (int?)2)]).Because($"seed {song.Seed}");
            await Assert.That(Places(song).All(x => given.Swing.Apply(x) == song.Swing.Apply(x))).IsTrue().Because($"seed {song.Seed}");
            lilting += song.Swing.Lilt > 0 ? 1 : 0;
        }
        await Assert.That(lilting).IsGreaterThan(0);

        var unpaired = 0;
        foreach (var (song, index) in Swinging(24, new SongOverrides(Swing: 0.6, Meter: Meter.FourFour)))
        {
            var meter = new Set(FormOf(song).KeyOf(song.Map.Sections[index].SectionId), SongSets.Meter.Name, "6/8", null);
            var metered = With(song, meter);
            if (metered.Swing.Delay <= 0 || metered.Map.Sections[index].Meter.SwingsPairs(metered.Swing.Period))
                continue;
            await Assert.That(Left(With(song, meter, List(song, index, "swing", "1:1:-0.1"))).Single()).IsEqualTo("no pair swings there, as its meter groups its notes otherwise").Because($"seed {song.Seed}");
            var lane = SongViews.Make(metered.Song, metered.Rendered, metered.Trace, metered.VariantTrace).Lanes.Single(x => x.Name == "swing");
            await Assert.That(lane.Pairs!.Value[index + 1].IsEmpty).IsTrue();
            await Assert.That(lane.NoPairs).IsEqualTo("no pair swings there, as its meter groups its notes otherwise");
            await Assert.That(lane.Range).IsEqualTo(new LaneRange(-0.25 * metered.Swing.Period, 0.25 * metered.Swing.Period, 0.01 * metered.Swing.Period, 0, 0.25 * metered.Swing.Period));
            unpaired++;
        }
        await Assert.That(unpaired).IsGreaterThan(0);
    }

    /// <summary>
    ///     A rule: a swing point leaves the song's echo as it was, its length and whether it is heard once, which its part leans to
    ///     the gaps between its notes as the song swings them, not as an appearance is given: on songs that echo, those among them
    ///     whose echo a point once moved, corpus seeds 98, 133 and 328 at offset 0.
    /// </summary>
    [Test]
    public async Task ASwingPoint_LeavesTheSongsEcho()
    {
        var echoing = 0;
        foreach (var song in TestCorpus.Streamed([..Enumerable.Range(0, 64), 98, 133, 328], seed => TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Swing: 0.6)))).Where(x => x.Swing.Delay > 0 && x.Rendered.Echo is not null))
        {
            foreach (var points in new[] { "1:1:+0.25", "1:1:+0.1", "1:1:-0.25" })
            {
                var given = With(song, List(song, song.Map.Sections.Length / 2, "swing", points));
                await Assert.That((given.Rendered.Echo, given.Rendered.EchoOnce)).IsEqualTo((song.Rendered.Echo, song.Rendered.EchoOnce)).Because($"seed {song.Seed}, {points}");
            }
            echoing++;
        }
        Console.WriteLine($"{echoing} songs that echo");
        await Assert.That(echoing).IsGreaterThan(3);
    }

    /// <summary>
    ///     The song-wide choices a point in the middle appearance moves, an explicit report: over songs that swing pairs, how many
    ///     echo otherwise and how many song-wide trace entries read otherwise by their point, for the tempo's and the swing's points.
    /// </summary>
    [Test]
    [Explicit]
    public async Task SongWideReport()
    {
        foreach (var (lane, points) in new[] { ("swing", "1:1:+0.25"), ("swing", "1:1:-0.25"), ("tempo", "1:1:2"), ("tempo", "1:1:0.5"), ("tempo", "1:1:1.2") })
        {
            var measured = TestCorpus.InParallel(Enumerable.Range(0, 192), seed =>
            {
                var song = TestCorpus.Unset(TestCorpus.Get(seed, new SongOverrides(Swing: 0.6)));
                if (song.Swing.Delay <= 0)
                    return (Swings: false, Echoes: false, Echo: false, Seed: "", Moved: Array.Empty<string>());
                var given = With(song, List(song, song.Map.Sections.Length / 2, lane, points));
                Dictionary<string, string> Points(CorpusSong of) => of.Trace.GroupBy(x => x.Point).ToDictionary(x => x.Key, x => string.Join("|", x.Select(e => $"{e.Section} {e.Track} {e.Position:R} {e.Phrase} {(e.Value is IFormattable ? e.Value : "")}")));
                var (before, after) = (Points(song), Points(given));
                return (Swings: true, Echoes: song.Rendered.Echo is not null, Echo: (song.Rendered.Echo, song.Rendered.EchoOnce) != (given.Rendered.Echo, given.Rendered.EchoOnce), Seed: $"{seed}",
                    Moved: before.Keys.Union(after.Keys).Where(x => before.GetValueOrDefault(x) != after.GetValueOrDefault(x)).ToArray());
            }).Where(x => x.Swings).ToArray();
            Console.WriteLine($"{lane} {points}: of {measured.Length} songs, {measured.Count(x => x.Echoes)} echoing, {measured.Count(x => x.Echo)} echo otherwise ({string.Join(" ", measured.Where(x => x.Echo).Select(x => x.Seed))}); "
                              + string.Join(", ", measured.SelectMany(x => x.Moved).GroupBy(x => x).OrderByDescending(x => x.Count()).Select(x => $"{x.Key} {x.Count()}")));
        }
        await Task.CompletedTask;
    }

    /// <summary>
    ///     A count-in straightened by its own list leaves the song after it swinging, and its lane served as one that takes points;
    ///     so is a song's straightened throughout, its pairs served for its intro, each appearance and its ending.
    /// </summary>
    [Test]
    public async Task AStraightenedStart_LeavesTheRestSwinging_AndTheLaneStillTakesPoints()
    {
        var counted = 0;
        foreach (var (song, index) in Swinging(32))
        {
            var every = song.Map.Sections.Select((_, i) => List(song, i, "swing", "1:1:-0.25")).ToArray();
            var straight = With(song, every);
            var lane = SongViews.Make(straight.Song, straight.Rendered, straight.Trace, straight.VariantTrace).Lanes.Single(x => x.Name == "swing");
            await Assert.That(lane.ReadOnly).IsNull().Because($"seed {song.Seed}");
            await Assert.That(lane.Unadjusted).IsNotNull();
            await Assert.That(lane.Pairs!.Value.Length).IsEqualTo(song.Map.Sections.Length + 2);
            await Assert.That(lane.Pairs.Value[index + 1]).IsEquivalentTo(Swing.PairsIn(song.Map.Sections[index].Meter, song.Swing.Period));

            if (song.Map.Intro.Kind != IntroKind.CountIn || song.Map.Origin < 1)
                continue;
            var given = With(song, new Set(default, "lane.swing", "1:1:-0.25", null) { Bracket = Bracket.Intro });
            await Assert.That(DelayAt(given, 0)).IsEqualTo(0).Within(1e-12).Because($"seed {song.Seed}");
            await Assert.That(Places(song).Where(x => x >= song.Map.Origin).All(x => given.Swing.Apply(x) == song.Swing.Apply(x))).IsTrue().Because($"seed {song.Seed}");
            counted++;
        }
        await Assert.That(counted).IsGreaterThan(0);
    }

    /// <summary>
    ///     A hook intro swings as its chorus does under the chorus's list, its quote kept, and a list of its own there is not
    ///     applied, the intro playing its chorus's swing.
    /// </summary>
    [Test]
    public async Task AHookIntro_SwingsAsItsChorus()
    {
        var hooked = 0;
        var overrides = new SongOverrides(Genre: GenrePresets.With("trap", GenreChoices.Intro, ("hook", 1)), Swing: 0.6);
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Unset(TestCorpus.Get(seed, overrides))))
        {
            if (song.Map.Intro.Kind != IntroKind.Hook || song.Swing.Delay <= 0 || song.Map.PlayingAt(0) is not { } intro || !intro.Source.Meter.SwingsPairs(song.Swing.Period))
                continue;
            var given = With(song, List(song, intro.Index, "swing", "1:1:-0.25"), new Set(default, "lane.swing", "1:1:+0.1", null) { Bracket = Bracket.Intro });
            await Assert.That(Left(given)).IsEquivalentTo(["the hook intro plays its chorus's swing"]).Because($"seed {song.Seed}");
            foreach (var at in Places(song).Where(x => x < song.Map.Origin && x < intro.Source.Duration))
                await Assert.That(given.Swing.Apply(at)).IsEqualTo(given.Swing.Apply(at + intro.Source.Start) - intro.Source.Start).Within(1e-9).Because($"seed {song.Seed} at {at}");
            if (++hooked == 4)
                break;
        }
        await Assert.That(hooked).IsGreaterThan(0);
    }
}
