using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Tests.Melodies;

/// <summary>
///     How a melody stacked on every bar's downbeat is heard (<see cref="LineChords" />), "a double stop on every bar's
///     downbeat": over the bars of songs whose every section stacks, the share whose downbeat sounds a melody note of two
///     pitches or more, against the bars where the melody plays at all, and how many bars have no melody note struck on the
///     bar line, the downbeat held across, rested or a pickup.
/// </summary>
public sealed class LineChordsReportTest
{
    private static Genre Stacking(double chance) => new(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>>.Empty
        .Add(GenreChoices.LineChords.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("melody", new ByConvention(chance, chance, chance))));

    /// <summary>
    ///     A song's bars in its played sections, those where the melody sounds at any time, those whose downbeat has a melody
    ///     note sounding, one struck there, a double stop sounding, and a double stop struck there.
    /// </summary>
    private static (int Bars, int Playing, int Sounding, int Struck, int Double, int DoubleStruck) Measure(CorpusSong song)
    {
        // a melody on an instrument that plays chords alone, which a line stacks on (LineChords.Apply), a voice or a horn never
        if (song.Absent.Contains(TrackRole.Melody) || !song.Song.Notes!.TryGetValue(song.Track(TrackRole.Melody), out var timeline)
            || song.Song.TrackDefinitions[song.Track(TrackRole.Melody)] is not PitchInstrumentTrack { InstrumentCode: var program } || !Rmg.Core.Composition.InstrumentRoles.PlaysChords(program))
            return default;
        var melody = timeline.ToArray();
        var (bars, playing, sounding, struck, doubles, doublesStruck) = (0, 0, 0, 0, 0, 0);
        foreach (var span in song.PlayedSpans)
        foreach (var bar in span.Bars)
        {
            var end = Math.Min(span.End, bar.Start + span.Meter.BarDuration);
            bars++;
            if (!melody.Any(x => x.Position < end - 1e-6 && x.Position + x.Value.Duration > bar.Start + 1e-6))
                continue;
            playing++;
            var held = melody.Where(x => x.Position <= bar.Start + 1e-6 && x.Position + x.Value.Duration > bar.Start + 1e-6).ToArray();
            if (held.Length == 0)
                continue;
            sounding++;
            var onBeat = held.Any(x => Math.Abs(x.Position - bar.Start) < 1e-6);
            struck += onBeat ? 1 : 0;
            if (held.Any(x => x.Value.Pitches.Length >= 2))
            {
                doubles++;
                doublesStruck += held.Any(x => x.Value.Pitches.Length >= 2 && Math.Abs(x.Position - bar.Start) < 1e-6) ? 1 : 0;
            }
        }

        return (bars, playing, sounding, struck, doubles, doublesStruck);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        var songs = TestCorpus.InParallel(Enumerable.Range(0, 128), seed => (On: Measure(TestCorpus.Get(seed, new SongOverrides(Genre: Stacking(1)))), Off: Measure(TestCorpus.Get(seed, new SongOverrides(Genre: Stacking(0))))));
        var (bars, playing, sounding, struck, doubles, doublesStruck) = (songs.Sum(x => x.On.Bars), songs.Sum(x => x.On.Playing), songs.Sum(x => x.On.Sounding),
            songs.Sum(x => x.On.Struck), songs.Sum(x => x.On.Double), songs.Sum(x => x.On.DoubleStruck));
        double P(double n, double d) => n / Math.Max(1, d);
        Console.WriteLine($"stacking every section, {songs.Length} songs, {bars} bars, the melody playing in {playing}: a melody note sounding on the downbeat in {sounding} ({P(sounding, playing):P1}), "
                          + $"struck on the bar line in {struck} ({P(struck, playing):P1}), no note struck there {playing - struck} ({P(playing - struck, playing):P1}); "
                          + $"a double stop sounding on {doubles} ({P(doubles, playing):P1} of the playing bars, {P(doubles, sounding):P1} of those sounding, {P(doubles, struck):P1} of those struck), struck {doublesStruck} ({P(doublesStruck, struck):P1} of the struck)");
        Console.WriteLine($"not stacking: the same songs' downbeats with a double stop sounding on {songs.Sum(x => x.Off.Double)} of {songs.Sum(x => x.Off.Playing)} playing bars ({P(songs.Sum(x => x.Off.Double), songs.Sum(x => x.Off.Playing)):P1})");
        await Task.CompletedTask;
    }
}
