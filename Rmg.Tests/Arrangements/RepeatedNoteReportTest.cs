using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Arrangements;

/// <summary>
///     How often a line's figure strikes a pitch twice running where it moves by the scale: a solo's run or lick, a lone
///     soloist's own, and a line's walk into a section, its note into the walk and every note of it, so that a rule moving a
///     note of either, as off a sus chord's missing third, shows the repeats it makes. Over Rock and Power ballad songs, as
///     drawn and with every section suspending, and the songs with no genre.
/// </summary>
public sealed class RepeatedNoteReportTest
{
    [Test]
    [Explicit]
    public async Task Report()
    {
        Genre?[] genres = [null, GenrePresets.Genre("rock"), GenrePresets.Genre("ballad"), Rmg.Tests.Chords.SuspensionTest.Suspends("rock", 1), Rmg.Tests.Chords.SuspensionTest.Suspends("ballad", 1)];
        var counts = TestCorpus.InParallel(Enumerable.Range(0, 128), seed => Repeats(TestCorpus.Get(seed, new SongOverrides(Genre: genres[seed % genres.Length]))));
        var (solo, soloPairs, walk, walkPairs) = (counts.Sum(x => x.Solo), counts.Sum(x => x.SoloPairs), counts.Sum(x => x.Walk), counts.Sum(x => x.WalkPairs));
        Console.WriteLine($"solo runs and licks: {solo} of {soloPairs} pairs of notes running a pitch twice ({solo / (double)Math.Max(1, soloPairs):P2})");
        Console.WriteLine($"walks: {walk} of {walkPairs} pairs of notes running a pitch twice ({walk / (double)Math.Max(1, walkPairs):P2})");
        await Task.CompletedTask;
    }

    private static (int Solo, int SoloPairs, int Walk, int WalkPairs) Repeats(CorpusSong song)
    {
        var (solo, soloPairs, walk, walkPairs) = (0, 0, 0, 0);
        foreach (var (index, isOwn, plan) in song.Trace.Where(x => x.Point == TracePoints.SoloGestures).Select(x => ((int, bool, SoloLines.Segment[]))x.Value!))
        {
            var soloists = song.Solos[index].Soloists;
            if (!isOwn || soloists.Length > 1 || soloists[0] == TrackRole.Drum)
                continue;
            var notes = song.Song.Notes!.GetValueOrDefault(song.Track(soloists[0]))?.ToArray() ?? [];
            foreach (var segment in plan.Where(x => x.Gesture is SoloGesture.Run or SoloGesture.Lick))
            {
                var played = notes.Where(x => x.Position >= segment.Start - 1e-9 && x.Position < segment.End - 1e-9
                                              && (soloists[0] == TrackRole.Solo || x.Value.State.GetStateValue(CompositionStateKinds.LineSolo) != 0)).ToArray();
                for (var i = 1; i < played.Length; i++)
                {
                    soloPairs++;
                    solo += played[i].Value.Pitches[0] == played[i - 1].Value.Pitches[0] ? 1 : 0;
                }
            }
        }

        foreach (var (_, timeline) in song.Song.Notes!.Where(x => song.Song.TrackDefinitions[x.Key] is PitchInstrumentTrack))
        {
            var notes = timeline.ToArray();
            for (var i = 1; i < notes.Length; i++)
                if (notes[i].Value.State.GetStateValue(CompositionStateKinds.Walk) > 0 && notes[i].Value.State.GetStateValue(CompositionStateKinds.Doubled) == 0)
                {
                    walkPairs++;
                    walk += notes[i].Value.Pitches[0] == notes[i - 1].Value.Pitches[0] ? 1 : 0;
                }
        }

        return (solo, soloPairs, walk, walkPairs);
    }
}
