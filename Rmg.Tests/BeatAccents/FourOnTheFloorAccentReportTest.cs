using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.BeatAccents;

/// <summary>
///     How evenly Pop's four-on-the-floor kick strikes its beats (#36 of 3 November): its velocity sum on 1 and 3 against 2
///     and 4 in the sections that play it, with the figures and with them skipped over the same songs, the groove's own
///     kick there.
/// </summary>
public sealed class FourOnTheFloorAccentReportTest
{
    [Test]
    [Explicit]
    public async Task Report()
    {
        const int count = 64;
        var kicks = DrumGroups.Kick.Drums.Select(DrumGroups.GetTrackNumber).ToHashSet();
        var overrides = new SongOverrides(Genre: GenrePresets.Genre("pop"));
        var measured = TestCorpus.InParallel(Enumerable.Range(0, count), seed =>
        {
            var song = TestCorpus.Get(seed, overrides);
            var skipped = TestCorpus.Skipping(seed, overrides, "Figures");
            var sections = song.Trace.Where(t => t.Point == TracePoints.Figures && ((System.Collections.Immutable.ImmutableDictionary<FigurePlayer, string>)t.Value!).GetValueOrDefault(FigurePlayer.Ground) == "fourOnTheFloor")
                .Select(t => t.Section).Except(song.Trace.Where(t => t.Point == TracePoints.DrumSolo).Select(t => t.Section)).ToHashSet();
            return (On: Beats(song, kicks, sections), Off: Beats(skipped, kicks, sections));
        });

        foreach (var (name, beats) in new[] { ("figures on", measured.SelectMany(x => x.On).ToArray()), ("figures off", measured.SelectMany(x => x.Off).ToArray()) })
        {
            var odd = beats.Where(x => x.Beat is 0 or 2).Select(x => x.Velocity).ToArray();
            var even = beats.Where(x => x.Beat is 1 or 3).Select(x => x.Velocity).ToArray();
            Console.WriteLine($"{name}: 1 and 3 {odd.DefaultIfEmpty(double.NaN).Average():F3} ({odd.Length} hits), 2 and 4 {even.DefaultIfEmpty(double.NaN).Average():F3} ({even.Length}), "
                              + $"by beat {string.Join(", ", Enumerable.Range(0, 4).Select(b => $"{b + 1}: {beats.Where(x => x.Beat == b).Select(x => x.Velocity).DefaultIfEmpty(double.NaN).Average():F3}"))}");
        }

        Console.WriteLine($"songs playing it: {measured.Count(x => x.On.Length > 0)} of {count}");
        await Task.CompletedTask;
    }

    /// <summary>The kick's hits on a 4/4 bar's beats in the sections given, but a phrase's last bar and its first beat, where a fill may take the drums or land, by the beat and the velocity sum.</summary>
    private static (int Beat, double Velocity)[] Beats(CorpusSong song, IReadOnlySet<int> tracks, IReadOnlySet<int> sections) =>
    [
        ..song.Map.Sections.Where(x => sections.Contains(x.SectionId) && x.Meter.Sixteenths == 16).SelectMany(span => song.Song.Notes!.Where(x => tracks.Contains(x.Key)).SelectMany(x => x.Value)
            .Where(x => x.Position > span.Start + 1e-9 && x.Position < span.End - 1e-9)
            .Select(x => (Note: x, InBar: (x.Position - span.Start) % span.Meter.BarDuration, InPhrase: (x.Position - span.Start) % span.Meter.PhraseDuration))
            .Where(x => Math.Abs(x.InBar - Math.Round(x.InBar)) < 1e-6 && x.InPhrase > 1e-6 && x.InPhrase < span.Meter.PhraseDuration - span.Meter.BarDuration - 1e-6)
            .Select(x => ((int)Math.Round(x.InBar), x.Note.Value.Velocity)))
    ];
}
