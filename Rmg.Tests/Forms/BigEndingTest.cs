using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Forms;

/// <summary>The big ending (<see cref="EndingKind.Big" />): the home chord held while the drums roll, then the band's last hit together.</summary>
public sealed class BigEndingTest
{
    private static CorpusSong[] Songs(string genre, int count) =>
        TestCorpus.InParallel(Enumerable.Range(0, count), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre))));

    /// <summary>
    ///     A big ending strikes its final chord, rolls the toms over it, and strikes it again at its end with the drums
    ///     landing: the chords part, where the last section plays it, striking the same chord at both, holding it from the
    ///     first to the second, and the drums at the button, their toms rolling between wherever the song's kit plays its toms.
    /// </summary>
    [Test]
    [Arguments("rock")]
    [Arguments("metal")]
    public async Task ABigEnding_HoldsItsChord_UnderATomRoll_AndStrikesItAgain(string genre)
    {
        var tom = DrumGroups.GetTrackNumber(DrumDefinitions.Tom);
        var (endings, chords, rolls) = (0, 0, 0);
        foreach (var song in Songs(genre, 64).Where(x => x.Map.Ending.Kind == EndingKind.Big))
        {
            endings++;
            var (start, button) = (song.Map.Ending.Start, song.Map.Ending.Start + song.Map.Ending.Held);
            bool Struck(double at) => song.Song.Notes!.Where(x => !song.IsDrum(x.Key)).Any(x => x.Value.Any(n => Math.Abs(n.Position - at) < 1e-6));
            await Assert.That(Struck(start)).IsTrue().Because($"seed {song.Seed}, its final chord at {start}");
            await Assert.That(Struck(button)).IsTrue().Because($"seed {song.Seed}, its last hit at {button}");
            // the chords part on both, the same chord struck again
            if (!song.Absent.Contains(TrackRole.Chords) && !song.Resting(song.Map.Sections[^1]).Contains(TrackRole.Chords))
            {
                chords++;
                var part = song.Song.Notes![song.Track(TrackRole.Chords)];
                var (held, hit) = (part.Where(n => Math.Abs(n.Position - start) < 1e-6).ToArray(), part.Where(n => Math.Abs(n.Position - button) < 1e-6).ToArray());
                await Assert.That(held.Length > 0 && hit.Length > 0).IsTrue().Because($"seed {song.Seed}, the chords at {start} and {button}");
                // held to the button, as a cadenza's chord is to its hit
                await Assert.That(held.All(n => n.Position + n.Value.Duration >= button - 1e-6)).IsTrue().Because($"seed {song.Seed}, the chord held from {start} to {button}");
                // the same chord, its notes the same
                var (struck, again) = (Rmg.Core.Composition.Realizer.GetChordNotes(held[0].Value.State).Classes, Rmg.Core.Composition.Realizer.GetChordNotes(hit[0].Value.State).Classes);
                await Assert.That(again.SetEquals(struck)).IsTrue().Because($"seed {song.Seed}, the chord struck again at {button}: {string.Join(",", again)} after {string.Join(",", struck)}");
            }

            if (!song.PlaysDrums)
                continue;
            // the drums landing on the button with the band
            await Assert.That(song.Song.Notes!.Where(x => song.IsDrum(x.Key)).Any(x => x.Value.Any(n => Math.Abs(n.Position - button) < 1e-6))).IsTrue()
                .Because($"seed {song.Seed}, the drums' landing at {button}");
            // the roll, wherever the song's kit plays its toms before the ending
            if (song.Song.Notes!.TryGetValue(tom, out var toms) && toms.Any(n => n.Position < start - 1e-6))
            {
                rolls++;
                await Assert.That(toms.Count(n => n.Position > start + 1e-6 && n.Position < button - 1e-6)).IsGreaterThan(2).Because($"seed {song.Seed}, its roll");
            }
        }

        Console.WriteLine($"{genre}: {endings} big endings, {chords} with the chords part, {rolls} with toms to roll");
        await Assert.That(endings).IsGreaterThan(3);
        await Assert.That(chords).IsGreaterThan(0);
        await Assert.That(rolls).IsGreaterThan(0);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var genre in new[] { "rock", "metal", "thrash", "doom", "symphonic", "punk", "blues", "soul", "funk", "country", "ska", "ballad", "nuMetal", "blackMetal", "djent", "pop" })
        {
            var songs = Songs(genre, 64);
            var big = songs.Where(x => x.Map.Ending.Kind == EndingKind.Big).ToArray();
            Console.WriteLine($"{genre}: big endings {big.Length} of {songs.Length}, held {big.Select(x => x.Map.Ending.Held).DefaultIfEmpty().Average():0.0} beats, slowing {big.Count(x => x.Map.Ending.SlowsDown)}");
        }

        await Task.CompletedTask;
    }
}
