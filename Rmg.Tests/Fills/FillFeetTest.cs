using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Fills;

/// <summary>A fill's feet (<see cref="FillLayers.Feet" />): a metal drummer's double kick, or the groove's kick, kept under a fill's run.</summary>
public sealed class FillFeetTest
{
    /// <summary>
    ///     A fill keeping a double kick under its run strikes the kick on every 16th from its start to its line, and one
    ///     keeping the groove's kick strikes it there as the groove does; the songs' own fills keep no feet but the groove's
    ///     into a bar of ensemble hits.
    /// </summary>
    [Test]
    public async Task AFillsFeet_KeepTheKickUnderItsRun()
    {
        var kick = DrumGroups.GetTrackNumber(DrumDefinitions.Kick);
        var (doubles, grooves) = (0, 0);
        var genre = GenrePresets.Genre("thrash");
        // the kick's onsets before the fills and after them, for a song keeping the groove's kick under a fill
        var grooveKicks = new System.Collections.Concurrent.ConcurrentDictionary<int, (double[] Before, HashSet<double> After)>();
        (double[], HashSet<double>) KicksAroundTheFills(int seed)
        {
            var (before, after) = ((double[])[], new HashSet<double>());
            double[] Kicks(SongDraft draft) => [..draft.Timeline.TrackTimelineMap.GetValueOrDefault(kick)?.EventTimeline.Select(x => Math.Round(x.Position, 6)) ?? []];
            var previous = Array.Empty<double>();
            SongGenerator.GenerateSong(TestCorpus.SongSeed(seed), TestCorpus.Overrides(TestCorpus.SongSeed(seed), new SongOverrides(Genre: genre)), System.Collections.Immutable.ImmutableHashSet<string>.Empty, (stage, draft) =>
            {
                if (stage == "Fills")
                    (before, after) = (previous, [..Kicks(draft)]);
                else if (draft.Notes is null)
                    previous = Kicks(draft);
            }, CancellationToken.None);
            return (before, after);
        }

        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre))))
        foreach (var (from, line, feet) in song.Trace.Where(x => x.Point == TracePoints.FillFeet).Select(x => ((double, double, FillFeet))x.Value!))
        {
            // but a fill a drum solo's build plays over in its place, its own run into the section after (DrumSolos)
            if (song.Trace.Where(x => x.Point == TracePoints.DrumSolo).Select(x => ((DrumSolo)x.Value!).Build).Any(x => x is var (start, end) && start < line - 1e-6 && end > from + 1e-6))
                continue;
            var kicks = song.Song.TrackEventStateTimelineMap.TrackTimelineMap[kick].EventTimeline.Where(x => x.Position >= from - 1e-9 && x.Position < line - 1e-9).Select(x => Math.Round(x.Position * 4)).ToHashSet();
            if (feet == FillFeet.DoubleKick)
            {
                doubles++;
                // from the song's start at the earliest, as a fill into its first section may reach before it
                for (var at = Math.Max(0, Math.Ceiling(from * 4 - 1e-9)); at < line * 4 - 1e-9; at++)
                    await Assert.That(kicks.Contains(at)).IsTrue().Because($"seed {song.Seed}, a double kick's 16th at {at / 4}");
            }
            else
            {
                // the groove's kick, which a fill keeps its feet over only where the groove strikes it, left as it was: every
                // kick the groove struck there before the fills still struck after them
                grooves++;
                var (before, after) = grooveKicks.GetOrAdd(song.Seed, KicksAroundTheFills);
                // within the rounding of the onsets kept, a millionth, as a fill may start on a triplet's note
                var kept = before.Where(x => x >= from - 1e-6 && x < line - 1e-6).ToArray();
                await Assert.That(kept).IsNotEmpty().Because($"seed {song.Seed}, the groove's kick under the fill at {from}");
                await Assert.That(kept.All(after.Contains)).IsTrue().Because($"seed {song.Seed}, the groove's kick under the fill at {from}: {string.Join(", ", kept.Where(x => !after.Contains(x)))} cleared");
            }
        }

        Console.WriteLine($"{doubles} fills over a double kick, {grooves} over the groove's kick, in 64 Thrash songs");
        await Assert.That(doubles).IsGreaterThan(10);
        await Assert.That(grooves).IsGreaterThan(0);
        // but the groove's kick under a fill into a bar of ensemble hits, which the band strikes on the kick's notes
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed)))
        {
            var hitBars = SongDecisions.Draw(song.SongSeed, song.Overrides, false, CancellationToken.None).EnsembleHits;
            foreach (var (from, line, feet) in song.Trace.Where(x => x.Point == TracePoints.FillFeet).Select(x => ((double, double, FillFeet))x.Value!))
                await Assert.That(feet == FillFeet.Groove && hitBars.Any(x => from < x.End - 1e-6 && line > x.Start + 1e-6)).IsTrue().Because($"seed {song.Seed}, the fill's feet at {from}");
        }
    }
}
