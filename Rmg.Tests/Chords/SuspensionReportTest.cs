using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Chords;

/// <summary>How often the genres that name the suspension play it, how, and how it is heard (<see cref="InnerLines.Apply" />).</summary>
public sealed class SuspensionReportTest
{
    private const int Count = 64;

    /// <summary>
    ///     For each genre that names it, its songs as drawn: the share suspending a chord, their suspended chords a song, and
    ///     the figures' shares, sus4 then the third, sus2 then the third, and sus2 then sus4 then the third; then its songs
    ///     with every section suspending and none, the same songs: the steps struck and heard, and the melody's notes on a
    ///     beat a semitone from the chords over the steps.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var id in SuspensionTest.Suspending)
        {
            var drawn = TestCorpus.InParallel(Enumerable.Range(0, Count), seed => SuspensionTest.Figures(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(id))).Song));
            var figures = drawn.SelectMany(x => x).Select(x => string.Join("-", x.Steps.Select(s => s.Target))).ToArray();
            string Share(string figure) => $"{figures.Count(x => x == figure) / (double)Math.Max(1, figures.Length):P0}";
            var heard = TestCorpus.InParallel(Enumerable.Range(0, Count), seed => SuspensionTest.Heard(seed, id));
            var steps = Math.Max(1, heard.Sum(x => x.Steps));
            var (on, onNotes, off, offNotes) = (heard.Sum(x => x.On.Clashes), heard.Sum(x => x.On.Notes), heard.Sum(x => x.Off.Clashes), heard.Sum(x => x.Off.Notes));
            Console.WriteLine($"{id}: songs suspending {drawn.Count(x => x.Length > 0)} of {Count}, {figures.Length / (double)Count:F1} chords a song; "
                              + $"4-0 {Share("5-0")}, 2-0 {Share("2-0")}, 2-4-0 {Share("2-5-0")}; every section suspending: steps struck {heard.Sum(x => x.Struck) / (double)steps:P1}, "
                              + $"heard {heard.Sum(x => x.Heard) / (double)steps:P1}, melody clashes {on / (double)Math.Max(1, onNotes):P1} of {onNotes}, none suspending {off / (double)Math.Max(1, offNotes):P1} of {offNotes}");
        }

        await Task.CompletedTask;
    }
}
