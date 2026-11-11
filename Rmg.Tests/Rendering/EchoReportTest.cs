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
