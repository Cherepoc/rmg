using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Rendering;

/// <summary>
///     How an echo is heard (<see cref="Expression.EchoKinds" />), "an echo that fills the gaps": the share of an echoing
///     part's echoing notes whose echo, a delay after the note, falls in a gap of the part's own, with none of its notes
///     struck within a 32nd of it.
/// </summary>
public sealed class EchoReportTest
{
    /// <summary>
    ///     A song's echoing notes on pitched parts, by their delay in beats, and those whose echo has a note of the part's own
    ///     struck within a 32nd of it.
    /// </summary>
    private static (double Delay, bool Clear)[] Measure(CorpusSong song)
    {
        var echoes = new List<(double, bool)>();
        foreach (var (track, timeline) in song.Song.Notes!.Where(x => !song.IsDrum(x.Key)))
        {
            var onsets = timeline.Select(x => x.Position).ToArray();
            foreach (var note in timeline.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Echo) > 0))
            {
                var delay = note.Value.State.GetStateValue(CompositionStateKinds.Echo) / 4.0;
                var at = note.Position + delay;
                echoes.Add((delay, !onsets.Any(x => Math.Abs(x - at) < 0.125 - 1e-9)));
            }
        }

        return [..echoes];
    }

    /// <summary>
    ///     How many of a part's notes an echo's delay lets fall clear (<see cref="Expression.InGaps" />): on straight 8ths a
    ///     dotted 8th's all, falling between them, an 8th's and a quarter's none but those past the last note, and half for a
    ///     part of no notes, which leans no way.
    /// </summary>
    [Test]
    public async Task AnEchosDelay_FallsInStraightEighthsGaps_ADottedEighthsAll_AQuartersNone()
    {
        double[] eighths = [..Enumerable.Range(0, 16).Select(x => x * 0.5)];
        await Assert.That(Expression.InGaps(eighths, 0.75)).IsEqualTo(1);
        // the last note's echo past the part's end, the quarter's two last
        await Assert.That(Expression.InGaps(eighths, 0.5)).IsEqualTo(1 / 16.0);
        await Assert.That(Expression.InGaps(eighths, 1)).IsEqualTo(2 / 16.0);
        // a note a 32nd or nearer masking an echo, either side of it
        await Assert.That(Expression.InGaps([0, 1.1], 1)).IsEqualTo(0.5);
        await Assert.That(Expression.InGaps([0, 0.9], 1)).IsEqualTo(0.5);
        await Assert.That(Expression.InGaps([0, 1.2], 1)).IsEqualTo(1);
        await Assert.That(Expression.InGaps([], 0.75)).IsEqualTo(0.5);
    }

    /// <summary>
    ///     A calibration: an echoing part leans to a delay its echoes fall in its gaps at, the share of its notes it lets fall
    ///     clear higher with the lean than its delays as the songs weigh them would, the same parts of 64 Reggae songs.
    /// </summary>
    [Test]
    public async Task AnEchoingPart_LeansToADelayFallingInItsGaps()
    {
        var parts = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("reggae"))))
            .SelectMany(x => x.Trace.Where(t => t.Point == TracePoints.EchoGaps).Select(t => ((double Without, double With))t.Value!)).ToArray();
        var (unleaned, leaned) = (parts.Average(x => x.Without), parts.Average(x => x.With));
        Console.WriteLine($"{parts.Length} echoing parts, their notes' echoes clear {unleaned:P1} as the songs weigh the delays, {leaned:P1} leaned");
        await Assert.That(parts.Length).IsGreaterThan(10);
        // seen 83.0% to 96.3% and 75.7% to 91.7% of 35 and 26 parts at offsets 0 and a million
        await Assert.That(leaned).IsGreaterThan(unleaned + 0.08);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var preset in new[] { "reggae", "dub" })
        {
            var songs = TestCorpus.InParallel(Enumerable.Range(0, 128), seed => Measure(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(preset)))));
            var echoes = songs.SelectMany(x => x).ToArray();
            string ByDelay() => string.Join(", ", echoes.GroupBy(x => x.Delay).OrderBy(x => x.Key).Select(g => $"{g.Key} beats {g.Count(x => x.Clear) / (double)g.Count():P1} of {g.Count()}"));
            Console.WriteLine($"{preset}: {songs.Count(x => x.Length > 0)} of {songs.Length} songs echoing, {echoes.Length} echoing notes, the echo clear of the part's own notes {echoes.Count(x => x.Clear) / (double)Math.Max(1, echoes.Length):P1}; by delay: {ByDelay()}");
        }

        await Task.CompletedTask;
    }
}
