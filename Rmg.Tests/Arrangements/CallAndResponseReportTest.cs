using Rmg.Core.Composition;
using Rmg.Core.Songs;

namespace Rmg.Tests.Arrangements;

/// <summary>
///     How a call and response is heard (<see cref="CallAndResponse" />), "the melody sings every phrase's first half and a
///     part answers in the second": of each answered half, how much of it the answer sounds, where it comes in late, and how
///     loud it is against the call.
/// </summary>
public sealed class CallAndResponseReportTest
{
    /// <summary>
    ///     The answered halves of a song whose every verse calls: for each, whether the answer's first note comes after the
    ///     half's start, the share of the half it sounds, and the answer's and the call's mean velocity as rendered.
    /// </summary>
    private static (bool Late, double Share, double Answer, double Call)[] Measure(CorpusSong song)
    {
        var notes = song.Song.Notes!;
        var calling = song.Trace.Where(t => t.Point == TracePoints.CallAndResponse && (bool)t.Value!).Select(t => t.Section).ToHashSet();
        if (song.Absent.Contains(TrackRole.Melody))
            return [];
        var melody = notes[song.Track(TrackRole.Melody)];
        var answerers = new[] { TrackRole.Riff, TrackRole.CounterMelody }.Select(x => (Role: x, Notes: notes.GetValueOrDefault(song.Track(x))?.Where(n =>
            n.Value.State.GetStateValue(CompositionStateKinds.Doubled) == 0 && n.Value.State.GetStateValue(CompositionStateKinds.Walk) == 0).ToArray() ?? [])).ToArray();
        // a part's loudness as it sounds, its rendered velocity, 0 to 1, over a stretch
        double Loudness(TrackRole role, double from, double to) => song.Rendered.Tracks.Where(t => t.Role == role).SelectMany(t => t.NoteTimeline)
            .Where(x => x.Position >= from - 1e-6 && x.Position < to - 1e-6).Select(x => x.Value.Velocity).DefaultIfEmpty(0).Average();
        var halves = new List<(bool, double, double, double)>();
        foreach (var span in song.PlayedSpans.Where(x => calling.Contains(x.SectionId) && !song.IsSolo(x)))
        foreach (var (_, start, end) in span.Phrases)
        {
            var half = start + span.Meter.PhraseBars / 2 * span.Meter.BarDuration;
            var call = melody.Where(x => x.IsWithin(start, half)).ToArray();
            var (role, answer) = answerers.FirstOrDefault(x => x.Notes.Any(n => n.IsWithin(half, end)));
            if (call.Length == 0 || answer is null)
                continue;
            var inHalf = answer.Where(x => x.IsWithin(half, end)).ToArray();
            var sixteenths = (int)Math.Round((end - half) * 4);
            var sounding = Enumerable.Range(0, sixteenths).Count(i => answer.Any(n => n.Position <= half + (i + 0.5) / 4 && n.Position + n.Value.Duration > half + (i + 0.5) / 4));
            halves.Add((inHalf.Min(x => x.Position) > half + 1e-6, sounding / (double)sixteenths, Loudness(role, half, end), Loudness(TrackRole.Melody, start, half)));
        }

        return [..halves];
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        var songs = TestCorpus.InParallel(Enumerable.Range(0, 128), seed => Measure(TestCorpus.Get(seed, new SongOverrides(Genre: TestCorpus.Always(GenreChoices.CallAndResponse, "sections")))));
        var halves = songs.SelectMany(x => x).ToArray();
        var late = halves.Where(x => x.Late).ToArray();
        string Of(IReadOnlyCollection<(bool Late, double Share, double Answer, double Call)> h) => h.Count == 0 ? "none"
            : $"{h.Count}: sounding {h.Average(x => x.Share):P1} of the half, velocity {h.Average(x => x.Answer):F3} against the call's {h.Average(x => x.Call):F3}";
        Console.WriteLine($"{songs.Count(x => x.Length > 0)} of {songs.Length} songs with an answered half; halves {Of(halves)}; "
                          + $"of them starting after the half's start {late.Length} ({late.Length / (double)Math.Max(1, halves.Length):P1}), {Of(late)}; "
                          + $"starting on it {Of(halves.Where(x => !x.Late).ToArray())}");
        await Task.CompletedTask;
    }
}
