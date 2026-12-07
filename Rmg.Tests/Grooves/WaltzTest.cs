using System.Collections.Immutable;
using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Grooves;

/// <summary>
///     A bar of three pulses waltzing, its second pulse early and its third on time, a Viennese or a folk waltz's, a
///     decision of the song's own beside its swing (<see cref="Groove.Waltz" />, <see cref="Groove.WaltzChance" />).
/// </summary>
public sealed class WaltzTest
{

    /// <summary>Whether a song plays a bar of three pulses anywhere, its own meter's or a section's.</summary>
    private static bool InThreePulses(CorpusSong song) => song.Map.Sections.Select(x => x.Meter).Append(song.Map.Meter).Any(x => Groove.WaltzPulse(x) is not null);

    private static byte[] Write(CorpusSong song)
    {
        using var stream = new MemoryStream();
        song.Rendered.Write(stream, null);
        return stream.ToArray();
    }

    [Test]
    public async Task ABarOfThreePulses_PlaysItsSecondEarly_AndItsThirdOnTime()
    {
        var waltz = new Swing(0, 1, 0, 0.15);
        // 3/4: its second beat early, its third and the bar's ends where they are
        var warp = waltz.WarpsIn(Meter.ThreeFour).Single();
        await Assert.That(warp.Groups.Single().Offsets).IsEquivalentTo(new[] { -0.15, 0 }, CollectionOrdering.Matching);
        await Assert.That(warp.Apply(1, 0)).IsEqualTo(0.85).Within(1e-9);
        await Assert.That(warp.Apply(2, 0)).IsEqualTo(2).Within(1e-9);
        await Assert.That(warp.Apply(3, 0)).IsEqualTo(3).Within(1e-9);
        // over a swing of its 8ths and over 9/8's lilted threes, its dotted quarters the pulses
        await Assert.That(new Swing(1.0 / 6, 1, 0, 0.15).WarpsIn(Meter.ThreeFour).Length).IsEqualTo(2);
        var slipJig = new Swing(0, 1, 0.3, 0.15).WarpsIn(Meter.NineEight);
        await Assert.That(slipJig.Length).IsEqualTo(2);
        await Assert.That(slipJig[^1].Apply(1.5, 0)).IsEqualTo(1.5 - 0.15 * 1.5).Within(1e-9);
        // none in a bar of two or four pulses
        await Assert.That(waltz.WarpsIn(Meter.FourFour)).IsEmpty();
        await Assert.That(waltz.WarpsIn(Meter.SixEight)).IsEmpty();
        await Assert.That(waltz.Apply(1)).IsEqualTo(1);
    }

    /// <summary>
    ///     A rule: a song whose waltz has no chance plays none: every song of no genre at the plain end, and every song in 3/4
    ///     of a genre naming the waltz 0, as Jazz's; and none of the plainest Orchestral songs in no bar of three pulses,
    ///     whose waltz has a chance at its plain end but no bar to play in.
    /// </summary>
    [Test]
    public async Task ASongWithNoChanceToWaltz_PlaysNone()
    {
        // each song's waltz and whether it plays in three pulses read as it is made, the songs not held
        (int Seed, double Waltz, bool Threes)[] Waltzes(int count, SongOverrides overrides) =>
            TestCorpus.InParallel(Enumerable.Range(0, count), seed =>
            {
                var song = TestCorpus.Get(seed, overrides);
                return (song.Seed, song.Swing.Waltz, InThreePulses(song));
            });
        foreach (var song in Waltzes(64, new SongOverrides(Base: 0)))
            await Assert.That(song.Waltz).IsEqualTo(0).Because($"seed {song.Seed}");
        foreach (var song in Waltzes(32, new SongOverrides(Meter: Meter.ThreeFour, Genre: GenrePresets.Genre("jazz"))))
            await Assert.That(song.Waltz).IsEqualTo(0).Because($"seed {song.Seed}");

        var orchestral = Waltzes(64, new SongOverrides(Base: 0, Genre: GenrePresets.Genre("orchestral")));
        await Assert.That(orchestral.Count(x => !x.Threes)).IsGreaterThan(16);
        foreach (var song in orchestral.Where(x => !x.Threes))
            await Assert.That(song.Waltz).IsEqualTo(0).Because($"seed {song.Seed}");
    }

    /// <summary>
    ///     A rule: a waltzing song's warp keeps every two places in order and every bar's start, its intro's too, and every
    ///     note of its short first pulse no shorter than <see cref="Groove.ShortestSecondNote" />, its swing's or its lilt's
    ///     notes inside it as well, and the 16ths its tempo would swing where it swings none: songs waltzing always in 3/4,
    ///     swinging its 8ths or straight, at a slow tempo swinging 16ths, at 125 a minute in a genre swinging 16ths that fast
    ///     but swinging nothing, and in 9/8 lilting its threes.
    /// </summary>
    [Test]
    public async Task AWaltzingSong_KeepsItsNotesOrderAndItsBarsStarts_AndItsShortNotes()
    {
        var fastSixteenths = new Genre(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>>.Empty
            .Add(GenreChoices.FeelChances.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("waltz", new(1, 1, 1)).Add("swing", new(0, 0, 0)).Add("lilt", new(0, 0, 0)))
            .Add(GenreChoices.FeelValues.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("sixteenths", new(1, 1, 1))));
        var cases = new[]
        {
            (Meter.ThreeFour, (double?)null, TestCorpus.Always(GenreChoices.FeelChances, "waltz")), (Meter.ThreeFour, null, TestCorpus.Always(GenreChoices.FeelChances, "waltz", "swing")), (Meter.ThreeFour, 0.45, TestCorpus.Always(GenreChoices.FeelChances, "waltz", "swing")),
            (Meter.ThreeFour, 125 / Rmg.Core.Composition.Meter.BaseTempo, fastSixteenths), (Meter.NineEight, null, TestCorpus.Always(GenreChoices.FeelChances, "waltz", "lilt"))
        };
        var songs = cases.SelectMany(x => TestCorpus.InParallel(Enumerable.Range(0, 16), seed => (Song: TestCorpus.Get(seed, new SongOverrides(Meter: x.Item1, Tempo: x.Item2, Genre: x.Item3)), Genre: x.Item3)))
            .ToArray();
        await Assert.That(songs.Count(x => x.Song.Swing is { Waltz: > 0, Plays: true } && x.Song.Map.Origin > 1e-9)).IsGreaterThan(4);
        await Assert.That(songs.Count(x => x.Song.Swing.Waltz > 0)).IsGreaterThan(64);
        await Assert.That(songs.Count(x => x.Genre == fastSixteenths && x.Song.Swing.Waltz > 0)).IsGreaterThan(8);
        foreach (var (song, genre) in songs)
            await LiltTest.KeepsItsNotesOrderAndItsBarsStarts_AndItsShortNotes(song, genre);
    }

    /// <summary>
    ///     A rule: a swing given as a waltzing song drew it gives the song back as its seed made it, its waltz drawn from a
    ///     stream of its own whatever is given: songs in 3/4 swinging their 8ths half the time and waltzing always.
    /// </summary>
    [Test]
    public async Task ASwingGivenAsDrawn_LeavesAWaltzingSongAsItsSeedMadeIt()
    {
        var genre = new Genre(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>>.Empty.Add(GenreChoices.FeelChances.Name,
            ImmutableDictionary<string, ByConvention>.Empty.Add("waltz", new(1, 1, 1)).Add("swing", new(0.5, 0.5, 0.5))));
        var waltzing = 0;
        foreach (var seed in Enumerable.Range(0, 8))
        {
            var drawn = TestCorpus.Get(seed, new SongOverrides(Meter: Meter.ThreeFour, Genre: genre));
            var given = TestCorpus.Get(seed, new SongOverrides(Meter: Meter.ThreeFour, Genre: genre, Swing: drawn.Song.Draws!.SwingAmount));
            waltzing += drawn.Swing.Waltz > 0 ? 1 : 0;
            await Assert.That(given.Swing.Waltz).IsEqualTo(drawn.Swing.Waltz).Because($"seed {seed}");
            await Assert.That(Write(given)).IsEquivalentTo(Write(drawn), CollectionOrdering.Matching).Because($"seed {seed}");
        }

        await Assert.That(waltzing).IsGreaterThan(4);
    }

    /// <summary>
    ///     A calibration: Orchestral's songs in three pulses waltzing, its Viennese waltz, which it names at its plain end,
    ///     of 128 songs at base 0, drawn and at base 1, each bound 3% to 70%: 14% of 43 at base 0, 27% of 52 drawn, 27% of 101 at base 1 seen (report: <see cref="Report" />).
    /// </summary>
    [Test]
    public async Task OrchestralsSongsInThreePulses_WaltzNowAndThen()
    {
        foreach (var @base in new[] { (double?)0, null, 1 })
        {
            // each song's waltz where it plays in three pulses, read as it is made, the songs not held
            var threes = TestCorpus.InParallel(Enumerable.Range(0, 128), seed =>
                {
                    var song = TestCorpus.Get(seed, new SongOverrides(Base: @base, Genre: GenrePresets.Genre("orchestral")));
                    return (Threes: InThreePulses(song), song.Swing.Waltz);
                })
                .Where(x => x.Threes).ToArray();
            var share = threes.Average(x => x.Waltz > 0 ? 1.0 : 0);
            Console.WriteLine($"Orchestral at base {@base?.ToString() ?? "drawn"}: {threes.Length} of 128 in three pulses, {share:P0} waltzing");
            await Assert.That(threes.Length).IsGreaterThanOrEqualTo(24);
            await Assert.That(share).IsBetween(0.03, 0.7);
        }
    }

    /// <summary>
    ///     Each genre's songs in 3/4 and in 9/8, how many waltz, and how early a waltzing song's second beat plays, in
    ///     milliseconds; before the waltz none of them.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var name in new[] { "orchestral", "chamber", "folk", "country", "bluegrass", "filmPiano", "medieval", "dungeon", "celtic", "jazz", "rock" })
        {
            var genre = GenrePresets.Genre(name);
            var cells = new[] { (double?)0, null, 1 }.Select(@base =>
            {
                var songs = TestCorpus.InParallel(Enumerable.Range(0, 128), seed => TestCorpus.Get(seed, new SongOverrides(Base: @base, Genre: genre)));
                var threeFour = songs.Where(x => x.Map.Meter.HasSameBar(Meter.ThreeFour)).ToArray();
                var nineEight = songs.Where(x => x.Map.Meter.HasSameBar(Meter.NineEight)).ToArray();
                var waltzing = songs.Where(x => x.Swing.Waltz > 0 && Groove.WaltzPulse(x.Map.Meter) is not null).ToArray();
                return $"{(@base is { } b ? $"{b:0}" : "drawn")}: 3/4 {threeFour.Count(x => x.Swing.Waltz > 0)} of {threeFour.Length}, 9/8 {nineEight.Count(x => x.Swing.Waltz > 0)} of {nineEight.Length}"
                       + (waltzing.Length > 0
                           ? $", early {waltzing.Average(x => x.Swing.Waltz * Groove.WaltzPulse(x.Map.Meter)!.Value * Rmg.Core.Composition.Meter.SecondsPerBeat(LiltTest.TempoOf(x)) * 1000):0} ms ({waltzing.Average(x => x.Swing.Waltz / Groove.HeaviestWaltz):0.00})"
                           : "");
            });
            Console.WriteLine($"{name,-10} {string.Join(" | ", cells)}");
        }

        await Task.CompletedTask;
    }
}
