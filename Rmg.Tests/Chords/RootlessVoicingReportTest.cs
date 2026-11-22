using Rmg.Core;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Chords;

/// <summary>How often the genres that name the rootless voicing play it, and how it sits over the bass (<see cref="RootlessVoicings" />).</summary>
public sealed class RootlessVoicingReportTest
{
    private const int Count = 64;

    /// <summary>
    ///     For each genre that names it, its songs as drawn: the share of the chords part's struck chords of four notes or
    ///     more voiced rootless and the share leaving their root to the bass; then the same songs with it and with rootless
    ///     at 0, the rest of the genre's voicings as they are: the chords' struck chords sounding the pitch class of the bass's
    ///     note under them, and how far their lowest note is above the bass's, in semitones.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var id in RootlessVoicingTest.Rootless)
        {
            var on = TestCorpus.InParallel(Enumerable.Range(0, Count), seed => Measure(TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(id))).Song));
            var off = TestCorpus.InParallel(Enumerable.Range(0, Count), seed => Measure(TestCorpus.Get(seed, new SongOverrides(Genre: RootlessVoicingTest.Voiced(id, 0))).Song));
            var shaped = Math.Max(1, on.Sum(x => x.Shaped));
            string Over((int Shaped, int Rootless, int Left, int Over, int Doubled, double Gap)[] songs) =>
                $"doubling the bass {songs.Sum(x => x.Doubled) / (double)Math.Max(1, songs.Sum(x => x.Over)):P1} of {songs.Sum(x => x.Over)}, "
                + $"lowest {songs.Sum(x => x.Gap) / Math.Max(1, songs.Sum(x => x.Over)):F1} above it";
            Console.WriteLine($"{id}: of {on.Sum(x => x.Shaped)} chords of four notes or more {on.Sum(x => x.Rootless) / (double)shaped:P1} rootless, "
                              + $"{on.Sum(x => x.Left) / (double)shaped:P1} leaving the root; over the bass, rootless {Over(on)}; none rootless {Over(off)}");
        }

        await Task.CompletedTask;
    }

    /// <summary>
    ///     A song's chords part's struck chords: those of four notes or more, those voiced rootless, those leaving their root;
    ///     and those over a bass note sounding as they strike, those sounding its pitch class, and their lowest notes' heights
    ///     above it summed.
    /// </summary>
    private static (int Shaped, int Rootless, int Left, int Over, int Doubled, double Gap) Measure(Song song)
    {
        var bass = song.TrackDefinitions.Where(x => x.Value.Role == TrackRole.Bass).SelectMany(x => song.Notes!.GetValueOrDefault(x.Key)?.ToArray() ?? []).ToArray();
        var chords = RootlessVoicingTest.ChordsNotes(song).Where(x => RootlessVoicingTest.IsPlainChord(x.Value.State) && x.Value.Pitches.Length >= 2).ToArray();
        var shaped = chords.Where(x => x.Value.State.GetStateValue(StateKinds.ChordVoicingFixed) == 0 && x.Value.State.GetStateValue(StateKinds.ChordNotePitchOffsets).Length >= 4).ToArray();
        var (over, doubled, gap) = (0, 0, 0.0);
        foreach (var note in chords)
        {
            if (bass.LastOrDefault(x => x.Position <= note.Position + 1e-6 && x.Position + x.Value.Duration > note.Position + 1e-6) is not { Value: { } under })
                continue;
            over++;
            var low = under.Pitches.Min();
            doubled += note.Value.Pitches.Any(x => (x - low).Mod(12) == 0) ? 1 : 0;
            gap += note.Value.Pitches.Min() - low;
        }

        return (shaped.Length, shaped.Count(x => x.Value.State.GetStateValue(StateKinds.ChordRootless) > 0), shaped.Count(x => RootlessVoicingTest.LeavesRoot(x.Value.State)), over, doubled, gap);
    }
}
