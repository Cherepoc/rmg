using Rmg.Core.Composition;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Arrangements;

/// <summary>A soloist's vocabulary (<see cref="Soloist" />): a plain one's runs of 8ths and 16ths in cells of three or four, a wild one's of any speed and size, grouped.</summary>
public sealed class SoloistTest
{
    /// <summary>Distortion Guitar and Alto Sax, the one likelier to bend than the other.</summary>
    private const int Guitar = 30, Sax = 65;

    private static Soloist[] Draw(double conventionality, int program = Guitar) =>
        [..Enumerable.Range(0, 400).Select(seed => Soloist.Generate(new GenerationContext((ulong)seed), conventionality, conventionality, program, null, null, 1))];

    [Test]
    public async Task AWildSoloist_MayShredIn64ths_ForABurstOrForBars_APlainOneNever()
    {
        var (plain, wild) = (Draw(0), Draw(1));

        await Assert.That(plain.Any(x => x.Speeds.Any(speed => speed > 8))).IsFalse();
        await Assert.That(wild.Count(x => x.Speeds.Contains(16))).IsGreaterThan(wild.Length / 5);
        await Assert.That(wild.Count(x => x.Speeds.Contains(12))).IsGreaterThan(wild.Length / 3);
        // a plain one's stamina a beat, a wild one's anything from a burst to bars
        await Assert.That(plain.All(x => x.Stamina is > 0.9 and < 1.1)).IsTrue();
        await Assert.That(wild.Max(x => x.Stamina) / wild.Min(x => x.Stamina)).IsGreaterThan(6);
        await Assert.That(wild.Max(x => x.Stamina)).IsGreaterThan(8);
    }

    [Test]
    public async Task ASoloistChoosesToBendAndToSingAVibrato_NeverAtThePlainEnd_AlwaysAtTheWild_AGuitaristTheLikelierToBend()
    {
        await Assert.That(Draw(0).Any(x => x.Bends || x.Vibrates)).IsFalse();
        await Assert.That(Draw(1).All(x => x.Bends && x.Vibrates)).IsTrue();
        var (guitarists, saxophonists) = (Draw(0.5).Count(x => x.Bends), Draw(0.5, Sax).Count(x => x.Bends));
        // against the mechanism breaking (measured: 350 guitarists against 119 saxophonists, the draws' seeds fixed)
        Console.WriteLine($"middling soloists bending, of 400: {guitarists} guitarists, {saxophonists} saxophonists");
        await Assert.That(guitarists).IsGreaterThan(saxophonists + 40);
    }

    [Test]
    public async Task APlainSoloist_RunsIn8thsAnd16ths_InCellsOfThreeOrFour_TheScaleASequenceOrTheChord()
    {
        foreach (var soloist in Draw(0))
        {
            await Assert.That(soloist.Speeds.All(x => x is 2 or 4)).IsTrue();
            await Assert.That(soloist.CellSizes.Length).IsEqualTo(1);
            await Assert.That(soloist.CellSizes[0] is 3 or 4).IsTrue();
            await Assert.That(soloist.Groups).IsFalse();
            await Assert.That(soloist.Shapes.All(x => x is SoloShape.Scale or SoloShape.Sequence or SoloShape.Arpeggio or SoloShape.Chord)).IsTrue();
        }
    }

    /// <summary>
    ///     A soloist's own figures (<see cref="Soloist.DrawFigures" />): none striking a note twice running; a plain
    ///     soloist's every one going one way in the cells it plays, a walk, a sequence or an arpeggio, and a wild one's turning
    ///     in itself now and then.
    /// </summary>
    [Test]
    public async Task ASoloistsFigures_StrikeNoNoteTwiceRunning_APlainOnesGoingOneWay_AWildOnesTurning()
    {
        Soloist[] Figured(double melody) => [..Draw(melody).Select((x, i) => (x with { OwnFigures = true }).DrawFigures(new GenerationContext((ulong)(1000 + i)), melody))];
        var (plain, wild) = (Figured(0), Figured(1));
        foreach (var figure in plain.Concat(wild).SelectMany(x => x.Figures.Values))
            await Assert.That(figure.Steps.Zip(figure.Steps.Skip(1)).All(x => x.First != x.Second)).IsTrue();
        // a figure turning: its moves going both ways in the longest cell the soloist plays
        bool Turns(Soloist soloist, SoloFigure figure)
        {
            var steps = figure.Steps.Take(soloist.CellSizes.Max()).ToArray();
            return steps.Zip(steps.Skip(1), (a, b) => Math.Sign(b - a)).Distinct().Count() > 1;
        }

        await Assert.That(plain.All(s => s.Figures.Values.All(f => !Turns(s, f)))).IsTrue();
        // against the mechanism breaking (wild soloists with a figure turning in itself, of 400)
        var turning = wild.Count(s => s.Figures.Values.Any(f => Turns(s, f)));
        Console.WriteLine($"wild soloists with a figure turning in itself: {turning} of {wild.Length}");
        await Assert.That(turning).IsGreaterThan(wild.Length / 4);
    }

    [Test]
    public async Task AWildSoloist_RunsFaster_InOddCells_Grouped_AndSwingsMore()
    {
        var wild = Draw(1);
        var plain = Draw(0);

        await Assert.That(wild.Count(x => x.Speeds.Contains(6) || x.Speeds.Contains(8))).IsGreaterThan(wild.Length / 2);
        await Assert.That(wild.Count(x => x.CellSizes.Any(size => size is 5 or 7 or 9))).IsGreaterThan(wild.Length / 3);
        await Assert.That(wild.Count(x => x.Groups)).IsGreaterThan(wild.Length / 2);
        await Assert.That(wild.Average(x => x.Volatility)).IsGreaterThan(plain.Average(x => x.Volatility) * 4);
        await Assert.That(wild.Average(x => x.RegisterSteps)).IsGreaterThan(plain.Average(x => x.RegisterSteps));
        // and soloists differ, one to the next
        await Assert.That(wild.Select(x => string.Join(",", x.CellSizes)).Distinct().Count()).IsGreaterThan(10);
    }

    /// <summary>The chances of a soloist's unconventional traits, the songs' own: none at the plain end.</summary>
    [Test]
    public async Task ASoloistsUnconventionalTrait_IsNeverAtThePlainEnd()
    {
        foreach (var (name, chance) in new[]
                 {
                     ("space", Soloist.SpaceChances), ("riffs", Soloist.RiffChances), ("approaches", Soloist.ApproachChance), ("octaves", Soloist.OctaveChance),
                     ("planes", Soloist.PlaneChance), ("inversion", Soloist.MotifInversionChance), ("jumps", Soloist.JumpChances)
                 })
            await Assert.That(chance.At(0)).IsEqualTo(0).Because(name);
    }

    /// <summary>A plain soloist builds steadily, never throwing a gesture's intensity anywhere; a wild one throws it, each its own chance.</summary>
    [Test]
    public async Task APlainSoloist_NeverThrowsItsIntensity()
    {
        await Assert.That(Draw(0).Select(x => x.JumpChance).Distinct()).IsEquivalentTo([0.0]);
        var wild = Draw(1);
        await Assert.That(wild.All(x => x.JumpChance > 0)).IsTrue();
        await Assert.That(wild.Select(x => x.JumpChance).Distinct().Count()).IsGreaterThan(10);
    }

    /// <summary>The soloists of the corpus, by fifth of the melody facet: their speeds, their cells, their grouping and how they swing.</summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        var soloists = TestCorpus.Measure(512, song => song.Trace.Where(x => x.Point == TracePoints.Soloist)
            .Select(x => (Fifth: Math.Clamp((int)(song.Unconventionality[Facet.Melody] * 5), 0, 4),
                Soloist: (((TrackRole, Soloist))x.Value!).Item2))
            .ToArray()).SelectMany(x => x).ToArray();
        foreach (var band in soloists.GroupBy(x => x.Fifth).OrderBy(x => x.Key))
        {
            var all = band.Select(x => x.Soloist).ToArray();
            string Share<T>(IEnumerable<T> values) => string.Join(" ", values.GroupBy(x => x).OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Count() / (double)all.Length:P0}"));
            Console.WriteLine($"  melody {band.Key}/5, {all.Length} soloists: speeds {Share(all.SelectMany(x => x.Speeds))}; cells {Share(all.SelectMany(x => x.CellSizes))}; " +
                              $"grouping {all.Count(x => x.Groups) / (double)all.Length:P0}; volatility {all.Average(x => x.Volatility):F2}, pauses {all.Average(x => x.PauseRate):F2}, register {all.Average(x => x.RegisterSteps):F1} steps");
        }

        await Task.CompletedTask;
    }
    /// <summary>Every pitched soloist of a song, its instrument's family, a guitar, a synth lead or another, and whether it bends.</summary>
    private static IEnumerable<(string Family, bool Bends)> SoloistsOf(CorpusSong song) => song.Soloists.Where(x => x.Key != TrackRole.Drum).Select(x =>
        (song.Song.TrackDefinitions.Values.OfType<PitchInstrumentTrack>().Single(t => t.Role == x.Key).InstrumentCode switch
        {
            24 or 26 => "nylon or jazz guitar",
            >= 24 and <= 31 => "guitar",
            >= 80 and <= 87 => "synth lead",
            _ => "another"
        }, x.Value.Bends));

    [Test]
    public async Task AGenresSoloists_BendAsItHasThem_NeverWhereItGivesThemNone_ABluesPlayerFarOftenerThanWithoutItsBends()
    {
        IEnumerable<(string Family, bool Bends)> Of(Genre genre) =>
            TestCorpus.InParallel(Enumerable.Range(0, 64), seed => SoloistsOf(TestCorpus.Get(seed, new SongOverrides(Genre: genre))).ToArray()).SelectMany(x => x);
        var bossa = Of(GenrePresets.Genre("bossa")).ToArray();
        await Assert.That(bossa.Length).IsGreaterThan(10);
        await Assert.That(bossa.Any(x => x.Bends)).IsFalse();
        static double Share(IEnumerable<(string, bool Bends)> some) => some.ToArray() is var all ? all.Count(x => x.Bends) / (double)Math.Max(1, all.Length) : 0;
        // the same songs with the Blues' soloists' bends and without
        var (blues, without) = (Share(Of(GenrePresets.Genre("blues"))), Share(Of(GenrePresets.With("blues", GenreChoices.Effects, ("soloBends", 0)))));
        Console.WriteLine($"soloists bending: Blues {blues:P0}, without its soloists' bends {without:P0}");
        // (measured: Blues 90% against none without, at offsets 0 and a million)
        await Assert.That(blues).IsGreaterThan(without + 0.3);
    }

    /// <summary>The soloists that bend at all, by genre and by their instrument's family.</summary>
    [Test]
    [Explicit]
    public async Task BendsReport()
    {
        foreach (var name in new string?[] { null, "blues", "rock", "metal", "jazz", "bossa", "nuMetal", "country", "orchestral", "celtic" })
        {
            var soloists = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => SoloistsOf(name is null ? TestCorpus.Get(seed) : TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(name)))).ToArray())
                .SelectMany(x => x).ToArray();
            Console.WriteLine($"{name ?? "the corpus"}: bending {soloists.Count(x => x.Bends) / (double)Math.Max(1, soloists.Length):P0} of {soloists.Length}; " +
                              string.Join(", ", soloists.GroupBy(x => x.Family).OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Count(s => s.Bends) / (double)x.Count():P0} of {x.Count()}")));
        }

        await Task.CompletedTask;
    }
}
