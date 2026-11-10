using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Tests.Chords;

/// <summary>
///     Whether the melody, placed over a chromatic inner line's chords (<see cref="InnerLines.Apply" />), which move their
///     root voice before the lines are placed, still clashes with the line on the beat.
/// </summary>
public sealed class InnerLineReportTest
{
    /// <summary>
    ///     The melody's notes on a beat a semitone from a note the chords hold then, under a chord whose inner line has moved
    ///     and under any other, each of its notes on a beat over a chord.
    /// </summary>
    private static ((int Clashes, int Notes) Moved, (int Clashes, int Notes) Other) Clashes(CorpusSong song)
    {
        var notes = song.Song.Notes!;
        var chords = notes.GetValueOrDefault(song.Track(TrackRole.Chords))?.ToArray() ?? [];
        var melody = notes.GetValueOrDefault(song.Track(TrackRole.Melody))?.ToArray() ?? [];
        (int, int) moved = (0, 0), other = (0, 0);
        foreach (var note in melody.Where(x => song.Map.PlaceOf(x.Position) is var at && at.Meter.Pulses.Any(p => Math.Abs(at.Beat - p) < 1e-6)))
        {
            var held = chords.Where(x => x.Position <= note.Position + 1e-6 && x.Position + x.Value.Duration > note.Position + 1e-6).ToArray();
            if (held.Length == 0)
                continue;
            var clashes = held.Any(x => x.Value.Pitches.Any(p => note.Value.Pitches.Any(m => ((p - m) % 12 + 12) % 12 is 1 or 11)));
            if (held.Any(x => x.Value.State.GetStateValue(CompositionStateKinds.InnerLine) > 0))
                moved = (moved.Item1 + (clashes ? 1 : 0), moved.Item2 + 1);
            else
                other = (other.Item1 + (clashes ? 1 : 0), other.Item2 + 1);
        }

        return (moved, other);
    }

    /// <summary>
    ///     How an inner line is heard: over the stretches of a chord where its root voice has fallen (each moved quarter), the
    ///     share of their time the chords part sounds, in the song with every section lining and the same song lining none,
    ///     and the share of the moved quarters whose first beat the chords part strikes, carrying the fallen note, and that it
    ///     strikes at all, the line's step heard.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Heard()
    {
        static Genre Lining(double chance) => new(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>>.Empty
            .Add(GenreChoices.HarmonyDevices.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("innerLine", new ByConvention(chance, chance, chance))));
        static double Sounding(CorpusSong song, double from, double to) =>
            Enumerable.Range(0, (int)Math.Round((to - from) * 16)).Count(i => song.Song.Notes![song.Track(TrackRole.Chords)]
                .Any(x => x.Position <= from + (i + 0.5) / 16 && x.Position + x.Value.Duration > from + (i + 0.5) / 16)) / 16.0;
        var measured = TestCorpus.InParallel(Enumerable.Range(0, 128), seed =>
        {
            var (on, off) = (TestCorpus.Get(seed, new SongOverrides(Genre: Lining(1))), TestCorpus.Get(seed, new SongOverrides(Genre: Lining(0))));
            if (on.Absent.Contains(TrackRole.Chords))
                return (Beats: 0.0, On: 0.0, Off: 0.0, Quarters: 0, Struck: 0, Heard: 0);
            var line = on.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetStateTimeline(CompositionStateKinds.InnerLine).ToArray();
            var moved = line.Zip(line.Skip(1)).Where(x => x.First.Value > 0).Select(x => (From: x.First.Position, To: x.Second.Position)).ToArray();
            var chords = on.Song.Notes![on.Track(TrackRole.Chords)];
            return (Beats: moved.Sum(x => x.To - x.From), On: moved.Sum(x => Sounding(on, x.From, x.To)), Off: moved.Sum(x => Sounding(off, x.From, x.To)),
                Quarters: moved.Length, Struck: moved.Count(x => chords.Any(n => Math.Abs(n.Position - x.From) < 1e-6)),
                Heard: moved.Count(x => chords.Any(n => n.Position > x.From - 1e-6 && n.Position < x.To - 1e-6)));
        });
        var beats = measured.Sum(x => x.Beats);
        Console.WriteLine($"moved quarters {measured.Sum(x => x.Quarters)} over {beats} beats in {measured.Count(x => x.Quarters > 0)} of {measured.Length} songs: "
                          + $"the chords sounding {measured.Sum(x => x.On) / beats:P1} of their time lining, {measured.Sum(x => x.Off) / beats:P1} the same songs not; "
                          + $"a quarter's first beat struck {measured.Sum(x => x.Struck) / (double)Math.Max(1, measured.Sum(x => x.Quarters)):P1}, "
                          + $"the quarter struck at all {measured.Sum(x => x.Heard) / (double)Math.Max(1, measured.Sum(x => x.Quarters)):P1}");
        await Task.CompletedTask;
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        // every section that may take the line, so that its chords are many
        var genre = new Genre(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>>.Empty
            .Add(GenreChoices.HarmonyDevices.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("innerLine", new ByConvention(1, 1, 1))));
        foreach (var (name, songs) in new[]
                 {
                     ("the songs", TestCorpus.Measure(256, Clashes)),
                     ("every section lining", TestCorpus.InParallel(Enumerable.Range(0, 256), seed => Clashes(TestCorpus.Get(seed, new SongOverrides(Genre: genre)))))
                 })
        {
            var (moved, movedNotes) = (songs.Sum(x => x.Moved.Clashes), songs.Sum(x => x.Moved.Notes));
            var (other, otherNotes) = (songs.Sum(x => x.Other.Clashes), songs.Sum(x => x.Other.Notes));
            Console.WriteLine($"{name}: melody notes on a beat a semitone from the chords, under a moved inner line {moved} of {movedNotes}, "
                              + $"{100.0 * moved / Math.Max(1, movedNotes):F1}%; elsewhere {other} of {otherNotes}, {100.0 * other / Math.Max(1, otherNotes):F1}%");
        }

        var lined = TestCorpus.Measure(256, song => song.Song.Notes!.GetValueOrDefault(song.Song.Track(TrackRole.Chords))?.Any(x => x.Value.State.GetStateValue(CompositionStateKinds.InnerLine) > 0) == true);
        Console.WriteLine($"songs sounding an inner line: {lined.Count(x => x)} of {lined.Length}");
        await Task.CompletedTask;
    }
}
