using Rmg.Core.Composition;
using Rmg.Core.Songs;

namespace Rmg.Tests.Melodies;

/// <summary>
///     How a counter-melody is heard (<see cref="CounterLayers" />), "a second line under the melody": where both sound,
///     the share of the time it sounds under the melody's note, on it and over it, how often the two cross, and how loud
///     it is against the melody.
/// </summary>
public sealed class CounterMelodyReportTest
{
    /// <summary>
    ///     A song's sixteenths where the counter-melody and the melody both sound, by the counter-melody's lowest pitch
    ///     against the melody's: under, on and over, the times it goes from one side to the other, and the two parts' mean
    ///     velocity there.
    /// </summary>
    private static (int Under, int On, int Over, int Crossings, double Counter, double Melody) Measure(CorpusSong song)
    {
        if (song.Absent.Contains(TrackRole.CounterMelody) || song.Absent.Contains(TrackRole.Melody))
            return default;
        var notes = song.Song.Notes!;
        if (!notes.TryGetValue(song.Track(TrackRole.CounterMelody), out var counter) || !notes.TryGetValue(song.Track(TrackRole.Melody), out var melody))
            return default;
        static RealizedNote? At(IReadOnlyList<Rmg.Core.Events.TimelineItem<RealizedNote>> line, double at) =>
            line.LastOrDefault(x => x.Position <= at + 1e-9 && x.Position + x.Value.Duration > at + 1e-9) is { Value: not null } item ? item.Value : null;
        var (under, on, over, crossings, side, counterVelocity, melodyVelocity) = (0, 0, 0, 0, 0, 0.0, 0.0);
        var (c, m) = (counter.ToArray(), melody.ToArray());
        for (var at = 0.0; at < song.Song.Duration; at += 0.25)
        {
            if (At(c, at) is not { } low || At(m, at) is not { } high)
                continue;
            var sign = Math.Sign(low.Pitches.Min() - high.Pitches.Min());
            (under, on, over) = sign < 0 ? (under + 1, on, over) : sign == 0 ? (under, on + 1, over) : (under, on, over + 1);
            if (sign != 0 && side != 0 && sign != side)
                crossings++;
            side = sign != 0 ? sign : side;
            (counterVelocity, melodyVelocity) = (counterVelocity + low.Velocity, melodyVelocity + high.Velocity);
        }

        return (under, on, over, crossings, counterVelocity, melodyVelocity);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        var songs = TestCorpus.Measure(256, Measure).Where(x => x.Under + x.On + x.Over > 0).ToArray();
        var (under, on, over) = (songs.Sum(x => x.Under), songs.Sum(x => x.On), songs.Sum(x => x.Over));
        var all = (double)(under + on + over);
        Console.WriteLine($"{songs.Length} songs with a counter-melody beside the melody, {all} sixteenths together: under the melody {under / all:P1}, on it {on / all:P1}, over it {over / all:P1}; "
                          + $"{songs.Sum(x => x.Crossings)} crossings, {songs.Sum(x => x.Crossings) / (all / 16):F2} a bar of four; mostly over in {songs.Count(x => x.Over > x.Under)} of the songs; "
                          + $"its velocity {songs.Sum(x => x.Counter) / all:F3} against the melody's {songs.Sum(x => x.Melody) / all:F3}");
        await Task.CompletedTask;
    }
}
