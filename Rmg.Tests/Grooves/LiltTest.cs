using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Grooves;

/// <summary>
///     A song's threes lilted, long-short-medium, as a jig's 8ths, where its meter groups its swung notes in threes, and its
///     pairs swung where it groups them in pairs (<see cref="Swing.WarpsIn" />, <see cref="Groove.LiltChance" />).
/// </summary>
public sealed class LiltTest
{
    internal static double TempoOf(CorpusSong song) => song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetStateTimeline(StateKinds.Tempo).GetEffectiveValueAt(0);

    /// <summary>Whether a meter groups the swung notes or 8ths in threes anywhere in its bar (<see cref="Groove.LiltNote" />).</summary>
    private static bool HasThrees(Meter meter, double period) => Groove.LiltNote(meter, period) is not null;

    [Test]
    public async Task AMeter_SwingsItsPairs_AndLiltsItsThrees_EachGroupAsItsMeterHasIt()
    {
        var swing = new Swing(1.0 / 6, 1, 0.3, 0);
        // 4/4 every pair of 8ths, 6/8 its threes, 7/8 its two pairs and its three, 15/16's group of three 16ths no 8ths
        await Assert.That(swing.WarpsIn(Meter.FourFour).Single().Groups.Single().Offsets.Length).IsEqualTo(1);
        await Assert.That(swing.WarpsIn(Meter.SixEight).Single().Groups.Select(x => (x.Start, x.Length, x.Offsets.Length)))
            .IsEquivalentTo(new[] { (0.0, 1.5, 2), (1.5, 1.5, 2) });
        await Assert.That(swing.WarpsIn(new Meter([4, 4, 6])).SelectMany(x => x.Groups).Select(x => (x.Start, x.Offsets.Length)))
            .IsEquivalentTo(new[] { (0.0, 1), (1.0, 1), (2.0, 2) });
        await Assert.That(swing.WarpsIn(new Meter([4, 4, 4, 3])).Single().Groups.Select(x => x.Start)).IsEquivalentTo(new[] { 0.0, 1, 2 });
        // a three long-short-medium: its second note late, its third a little late
        var three = swing.WarpsIn(Meter.SixEight).Single();
        var (second, third) = (three.Apply(0.5, 0), three.Apply(1, 0));
        await Assert.That(second).IsEqualTo(0.65).Within(1e-9);
        await Assert.That(third).IsEqualTo(1 + Groove.LiltThird * 0.15).Within(1e-9);
        await Assert.That(second - 0).IsGreaterThan(1.5 - third);
        await Assert.That(1.5 - third).IsGreaterThan(third - second);
        // none where the song plays neither
        await Assert.That(new Swing(1.0 / 6, 1, 0, 0).WarpsIn(Meter.SixEight)).IsEmpty();
        await Assert.That(new Swing(0, 1, 0.3, 0).WarpsIn(Meter.FourFour)).IsEmpty();
        // a slow 6/8's 16ths swung in pairs and its 8ths lilted in threes over them
        var slow = new Swing(0.05, 0.5, 0.3, 0).WarpsIn(Meter.SixEight);
        await Assert.That(slow.Select(x => (x.Cycle, x.Groups.Length))).IsEquivalentTo(new[] { (0.5, 1), (3.0, 2) }, CollectionOrdering.Matching);
    }

    /// <summary>
    ///     A rule: the plainest songs play on the grid but where a genre names a feel at its plain end, as Celtic's lilt:
    ///     every song of no genre straight, a Celtic song in no meter of threes straight and one in threes lilting now and then.
    /// </summary>
    [Test]
    public async Task ThePlainestSongs_PlayOnTheGrid_ButCelticsThreesLilt()
    {
        var plain = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Base: 0)));
        foreach (var song in plain)
            await Assert.That(song.Swing.Moves).IsFalse().Because($"seed {song.Seed}");

        var genre = GenrePresets.Genre("celtic");
        var celtic = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Base: 0, Genre: genre)));
        var threes = celtic.Where(x => HasThrees(x.Map.Meter, Groove.SwungPeriod(TempoOf(x), genre))).ToArray();
        foreach (var song in celtic.Except(threes))
            await Assert.That(song.Swing.Moves).IsFalse().Because($"seed {song.Seed}");
        Console.WriteLine($"Celtic at the plain end: {threes.Length} of 64 in threes, {threes.Count(x => x.Swing.Lilt > 0)} lilting");
        await Assert.That(threes.Count(x => x.Swing.Lilt > 0)).IsGreaterThan(0);
    }

    /// <summary>The spans a song's groups are counted from, its intro's bars counted back from its first section's start, each with its meter, start and end.</summary>
    internal static IEnumerable<(Meter Meter, double Start, double End)> SpansOf(CorpusSong song)
    {
        var intro = song.Map.MeterAt(0);
        var origin = song.Map.Origin;
        if (origin > 1e-9)
            yield return (intro, origin - Math.Ceiling(origin / intro.BarDuration - 1e-9) * intro.BarDuration, origin);
        foreach (var section in song.Map.Sections)
            yield return (section.Meter, section.Start, section.End);
    }

    /// <summary>
    ///     A rule: a swinging or lilting song's warp keeps every two places in order and every bar's start, its intro's, its
    ///     sections' and the ending's, where it is, and leaves every note it moves, a pair's second, a three's short one and a
    ///     pair's second inside it, as a slow 6/8 plays them, no shorter than <see cref="Groove.ShortestSecondNote" /> at
    ///     the song's tempo, or as long as it was where it was shorter: Celtic's lilting songs, and songs swinging always in
    ///     7/8's pairs and three, a slow 12/8's and a slow 6/8's.
    /// </summary>
    [Test]
    public async Task ASwingingSong_KeepsItsNotesOrderAndItsBarsStarts_AndItsShortNotesATenthOfASecond()
    {
        var always = new Genre(System.Collections.Immutable.ImmutableDictionary<string, System.Collections.Immutable.ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>>.Empty
            .Add(GenreChoices.FeelChances.Name, System.Collections.Immutable.ImmutableDictionary<string, Rmg.Core.Probabilities.ByConvention>.Empty
                .Add("swing", new(1, 1, 1)).Add("lilt", new(1, 1, 1))));
        var celtic = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("celtic"))))
            .Where(x => x.Swing.Lilt > 0).ToArray();
        var mixed = new[] { (new Meter([4, 4, 6]), (double?)null), (Meter.TwelveEight, 0.45), (Meter.SixEight, 0.45) }
            .SelectMany(x => TestCorpus.InParallel(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed, new SongOverrides(Meter: x.Item1, Tempo: x.Item2, Genre: always)))).ToArray();
        await Assert.That(celtic.Length).IsGreaterThan(8);
        await Assert.That(mixed.Count(x => x.Swing is { Delay: > 0, Lilt: > 0 } && x.Map.Origin > 1e-9)).IsGreaterThan(4);
        foreach (var song in celtic)
            await KeepsItsNotesOrderAndItsBarsStarts_AndItsShortNotes(song, GenrePresets.Genre("celtic"));
        foreach (var song in mixed)
            await KeepsItsNotesOrderAndItsBarsStarts_AndItsShortNotes(song, always);
    }

    /// <summary>
    ///     A song's warp keeping every two places in order and every bar's start, its intro's, its sections' and the
    ///     ending's, where it is, and leaving every note its tempo swings in its genre (<see cref="Groove.SwungPeriod" />),
    ///     swung or not, and every lilted one no shorter than <see cref="Groove.ShortestSecondNote" /> at the song's tempo,
    ///     or as long as it was where it was shorter.
    /// </summary>
    /// <param name="genre">The genre the song is made in, by which its tempo swings its 16ths or its 8ths.</param>
    internal static async Task KeepsItsNotesOrderAndItsBarsStarts_AndItsShortNotes(CorpusSong song, Genre genre)
    {
        var swing = song.Swing;
        var period = Groove.SwungPeriod(TempoOf(song), genre);
        var places = Enumerable.Range(0, (int)(song.Map.Duration * 24)).Select(x => x / 24.0).ToArray();
        var played = places.Select(swing.Apply).ToArray();
        await Assert.That(played.Zip(played.Skip(1)).All(x => x.First < x.Second)).IsTrue().Because($"seed {song.Seed}");
        var seconds = Rmg.Core.Composition.Meter.SecondsPerBeat(TempoOf(song));
        foreach (var (meter, start, end) in SpansOf(song))
        {
            for (var bar = start; bar < end - 1e-9; bar += meter.BarDuration)
                if (bar > -1e-9)
                    await Assert.That(swing.Apply(bar)).IsEqualTo(bar).Within(1e-9).Because($"seed {song.Seed} {meter} at {bar}");
            foreach (var note in new[] { period / 2, Groove.LiltNote(meter, period) ?? period / 2 })
                for (var at = start; at + note < end + 1e-9; at += note)
                    if (at > -1e-9)
                        await Assert.That((swing.Apply(at + note) - swing.Apply(at)) * seconds).IsGreaterThanOrEqualTo(Math.Min(note * seconds, Groove.ShortestSecondNote) - 1e-9)
                            .Because($"seed {song.Seed} {meter} at {at}");
        }

        await Assert.That(swing.Apply(song.Map.Ending.Start)).IsEqualTo(song.Map.Ending.Start).Within(1e-9);
    }

    /// <summary>
    ///     A calibration: Celtic's drawn songs in threes lilting them, its jig's lilt, bound 35% to 95%: of 128 songs, 76% of
    ///     the 67 in threes seen drawn, 67% of 67 at base 0 and 70% of 74 at base 1 (report: <see cref="Report" />).
    /// </summary>
    [Test]
    public async Task CelticsSongsInThrees_MostlyLiltThem()
    {
        var genre = GenrePresets.Genre("celtic");
        var threes = TestCorpus.InParallel(Enumerable.Range(0, 128), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre)))
            .Where(x => HasThrees(x.Map.Meter, Groove.SwungPeriod(TempoOf(x), genre))).ToArray();
        var share = threes.Average(x => x.Swing.Lilt > 0 ? 1.0 : 0);
        Console.WriteLine($"Celtic: {threes.Length} of 128 in threes, {share:P0} lilting");
        await Assert.That(threes.Length).IsGreaterThanOrEqualTo(32);
        await Assert.That(share).IsBetween(0.35, 0.95);
    }

    /// <summary>
    ///     Each genre's songs in a meter of threes, how many play them on the exact grid, and how late a lilting three's
    ///     second note plays, in milliseconds; before the lilt every one of them on the grid.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var name in new[] { "celtic", "folk", "medieval", "dungeon", "chamber", "orchestral", "filmPiano", "blues", "soul", "ballad", "doom", "latin", "jazz", "rock" })
        {
            var genre = GenrePresets.Genre(name);
            var cells = new[] { (double?)0, null, 1 }.Select(@base =>
            {
                var songs = TestCorpus.InParallel(Enumerable.Range(0, 128), seed => TestCorpus.Get(seed, new SongOverrides(Base: @base, Genre: genre)));
                var threes = songs.Where(x => HasThrees(x.Map.Meter, Groove.SwungPeriod(TempoOf(x), genre))).ToArray();
                var lilting = threes.Where(x => x.Swing.Lilt > 0).ToArray();
                return $"{(@base is { } b ? $"{b:0}" : "drawn")}: {threes.Length} in threes, {threes.Count(x => !x.Swing.Moves)} on the grid, {threes.Count(x => x.Swing.Waltz > 0)} waltzing"
                       + (lilting.Length > 0 ? $", lilt {lilting.Average(x => x.Swing.Lilt * Groove.LiltNote(x.Map.Meter, x.Swing.Period)!.Value * Rmg.Core.Composition.Meter.SecondsPerBeat(TempoOf(x)) * 1000):0} ms ({lilting.Average(x => x.Song.Draws!.SwingAmount):0.00})" : "");
            });
            Console.WriteLine($"{name,-10} {string.Join(" | ", cells)}");
        }

        await Task.CompletedTask;
    }
}
