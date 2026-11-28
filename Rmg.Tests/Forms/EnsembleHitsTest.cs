using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Forms;

/// <summary>Ensemble hits (<see cref="StopTime" />): a section's last bar before a louder one, the band striking with the ground, a kit's kick or a percussion band's conga, and resting between.</summary>
public sealed class EnsembleHitsTest
{
    /// <summary>The bars a song strikes, with the ground's onsets in each, the song's drums of the ground role.</summary>
    private static IEnumerable<(double Start, double End, double[] Ground)> Struck(CorpusSong song)
    {
        var grounds = song.Song.TrackDefinitions.Where(x => x.Value is PercussionInstrumentTrack drum && DrumRoles.Of(drum.StateMap) == DrumRole.Ground).Select(x => x.Key).ToHashSet();
        var onsets = song.Song.Notes!.Where(x => grounds.Contains(x.Key)).SelectMany(x => x.Value).Select(x => x.Position).ToArray();
        foreach (var start in song.Trace.Where(t => t.Point == TracePoints.EnsembleHits).SelectMany(t => (ImmutableArray<double>)t.Value!))
        {
            var span = song.Map.Sections.First(x => x.IsWithin(start));
            var end = Math.Min(span.End, start + span.Meter.BarDuration);
            // a short last bar's end the section's
            yield return (start, end, [..onsets.Where(x => x >= start - 1e-9 && x < end - 1e-9).Distinct().Order()]);
        }
    }

    private static CorpusSong[] Songs(string genre, int count) =>
        TestCorpus.InParallel(Enumerable.Range(0, count), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre))));

    /// <summary>
    ///     A struck bar's band, its chords, pad, riff and rhythm guitar, strikes only where the ground does, the kick or, in a
    ///     Latin band on percussion alone, the conga, before the bar's last half, which the drums fill, and its bass on every
    ///     hit of the bar but where it walks; of a genre's songs that stop, as a song strikes hits only where it stops at all.
    /// </summary>
    [Test]
    [Arguments("funk")]
    [Arguments("rock")]
    [Arguments("metal")]
    [Arguments("latin")]
    public async Task AStruckBarsBand_StrikesOnlyWithTheGround(string genre)
    {
        var bars = 0;
        var stopping = GenrePresets.With(genre, GenreChoices.Stops, ("songs", 1));
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: stopping))))
        {
            // the appearances' energies, drawn once a song, as the trace records a section's own alone, without the step each
            // of its appearances takes
            var energies = SongDecisions.Draw(TestCorpus.SongSeed(song.Seed), new SongOverrides(Genre: stopping), false, CancellationToken.None).Energies;
            foreach (var (start, end, ground) in Struck(song))
            {
                bars++;
                await Assert.That(ground.Length).IsGreaterThan(0).Because($"seed {song.Seed} at {start}");
                // its section's last bar, before another section, a louder one
                var index = Array.FindIndex(song.Map.Sections.ToArray(), x => x.IsWithin(start));
                var span = song.Map.Sections[index];
                await Assert.That(start).IsEqualTo(span.Bar(span.BarCount - 1).Start).Within(1e-6).Because($"seed {song.Seed} at {start}");
                await Assert.That(song.Map.Sections[^1]).IsNotEqualTo(span).Because($"seed {song.Seed} at {start}");
                await Assert.That(energies[index + 1]).IsGreaterThan(energies[index]).Because($"seed {song.Seed} at {start}");
                foreach (var role in new[] { TrackRole.Chords, TrackRole.Pad, TrackRole.Riff, TrackRole.RiffTwin, TrackRole.Rhythm }.Where(x => !song.Absent.Contains(x)))
                foreach (var note in song.Song.Notes!.GetValueOrDefault(song.Track(role))?.Where(n => n.Position >= start - 1e-9 && n.Position < (start + end) / 2 - 1e-9) ?? [])
                    await Assert.That(ground.Any(k => Math.Abs(k - note.Position) < 1e-6)).IsTrue().Because($"seed {song.Seed}, its {role} at {note.Position} in the bar struck at {start}");
                // and the bass on every hit with the band, the whole bar, as a horn band's bass is, but where it walks into the next chord
                foreach (var note in song.Song.Notes!.GetValueOrDefault(song.Track(TrackRole.Bass))?.Where(n => n.Position >= start - 1e-9 && n.Position < end - 1e-9
                                                                                                             && n.Value.State.GetStateValue(CompositionStateKinds.Walk) == 0) ?? [])
                    await Assert.That(ground.Any(k => Math.Abs(k - note.Position) < 1e-6)).IsTrue().Because($"seed {song.Seed}, its bass at {note.Position} in the bar struck at {start}");
            }
        }

        await Assert.That(bars).IsGreaterThan(3);
    }

    /// <summary>The plainest of the songs strike no bar of hits, the songs' chance of them none at the plain end.</summary>
    [Test]
    public async Task ThePlainestSongs_StrikeNoBar()
    {
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 32), seed => TestCorpus.Get(seed, new SongOverrides(Base: 0))))
            await Assert.That(Struck(song).Any()).IsFalse().Because($"seed {song.Seed}");
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var genre in new[] { "funk", "latin", "ska", "soul", "fusion", "jazz", "rock", "metal", "thrash", "punk", "pop" })
        {
            var songs = Songs(genre, 64);
            var struck = songs.SelectMany(x => Struck(x).ToArray()).ToArray();
            var sections = songs.Sum(x => x.Map.Sections.Length);
            Console.WriteLine($"{genre}: {struck.Length} bars struck in {songs.Count(x => Struck(x).Any())} of {songs.Length} songs, {struck.Length / (double)sections:P1} of the sections, " +
                              $"hits a bar {struck.Select(x => (double)x.Ground.Length).DefaultIfEmpty().Average():0.0}, from {struck.Select(x => x.Ground.Length).DefaultIfEmpty().Min()} to {struck.Select(x => x.Ground.Length).DefaultIfEmpty().Max()}");
        }

        await Task.CompletedTask;
    }
}
