using Rmg.Core.Composition;
using Rmg.Core.Events;

namespace Rmg.Tests.Melodies;

/// <summary>How faithfully a hooked riff or melody keeps its figure: its repeated bars against their letter's first, as played.</summary>
public sealed class RiffHookReportTest
{
    /// <summary>
    ///     Every repeated bar of a hooked riff, or of the part given, the first time its section plays, against its letter's first bar in its
    ///     pattern: whether its chord's root is another, whether it starts its notes where the first does, whether its notes,
    ///     by their lowest pitch, move the same way, and how many of its notes play the first's pitch at the same place, of how many.
    /// </summary>
    internal static (bool OtherChord, bool Rhythm, bool Contour, int Kept, int Notes)[] Repeats(CorpusSong song, TrackRole role = TrackRole.Riff, bool unended = false)
    {
        if (!song.Song.Notes!.TryGetValue(song.Track(role), out var notes))
            return [];
        var common = song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap;
        return
        [
            ..song.PlayedSpans.GroupBy(x => x.SectionId).Select(x => x.First()).SelectMany(span =>
            {
                // its bars as the map has them, a short last one's within it
                var bars = span.Bars.Select(b =>
                {
                    var start = b.Start;
                    var played = notes.Where(x => x.Position >= start - 1e-9 && x.Position < b.End - 1e-9).ToArray();
                    var letter = played.Select(x => x.Value.State.GetStateValue(CompositionStateKinds.LineHookBar)).FirstOrDefault(x => x > 0);
                    return (Pattern: span.PatternOf(start), Letter: letter, Start: start, Played: played,
                        Root: common.GetEffectiveStateMapAt(start).GetStateValue(StateKinds.ChordRoot));
                }).Where(x => x.Letter > 0 && x.Played.Length >= 2
                              && !(unended && (int)Math.Round((x.Start - span.Start) / span.Meter.BarDuration) % span.Meter.PhraseBars is var inPhrase
                                   && (inPhrase == span.Meter.PhraseBars - 1 || inPhrase == span.Meter.PhraseBars / 2 - 1))).ToArray();
                return bars.GroupBy(x => (x.Pattern, x.Letter)).SelectMany(group =>
                {
                    var first = group.First();
                    double Offset(double position, double start) => Math.Round(position - start, 3);
                    string Onsets((int, int, double Start, TimelineItem<RealizedNote>[] Played, int) b) => string.Join(",", b.Played.Select(x => Offset(x.Position, b.Start)));
                    // a note by its lowest pitch, a power chord's root, whatever order its voicing lists them in
                    string Contour(TimelineItem<RealizedNote>[] played) => string.Join(",", played.Zip(played.Skip(1), (a, b) => Math.Sign(b.Value.Pitches.Min() - a.Value.Pitches.Min())));
                    var pitches = first.Played.GroupBy(x => Offset(x.Position, first.Start)).ToDictionary(x => x.Key, x => x.First().Value.Pitches.Min());
                    return group.Skip(1).Select(b => (b.Root != first.Root, Onsets(b) == Onsets(first), Contour(b.Played) == Contour(first.Played),
                        b.Played.Count(x => pitches.TryGetValue(Offset(x.Position, b.Start), out var p) && p == x.Value.Pitches.Min()), b.Played.Length));
                });
            })
        ];
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        var bars = TestCorpus.Measure(256, song => Repeats(song)).SelectMany(x => x).ToArray();
        foreach (var group in bars.GroupBy(x => x.OtherChord).OrderBy(x => x.Key))
            Console.WriteLine($"  {group.Count()} repeated bars of a hooked riff over {(group.Key ? "another chord" : "the same chord")}: the first's rhythm in {group.Count(x => x.Rhythm) / (double)group.Count():P0}, " +
                              $"its contour in {group.Count(x => x.Contour) / (double)group.Count():P0}, its pitches in {group.Sum(x => x.Kept) / (double)group.Sum(x => x.Notes):P0} of notes");
                await Task.CompletedTask;
    }

    /// <summary>
    ///     A hooked melody (<see cref="MelodyLayers.HookChanceOf" />) as heard: its repeated bars singing their letter's first
    ///     bar's rhythm, contour and pitches, over the same chord and over another, where a note a semitone from the new
    ///     chord is placed afresh (<c>LinePattern.FitsHook</c>).
    /// </summary>
    [Test]
    [Explicit]
    public async Task Melody()
    {
        // every bar, and those but a phrase's last bar and the one before its half, where it may end or rest, holding its last note
        foreach (var (name, unended) in new[] { ("", false), (", no phrase ending in either", true) })
        {
            var bars = TestCorpus.Measure(256, song => Repeats(song, TrackRole.Melody, unended)).SelectMany(x => x).ToArray();
            foreach (var group in bars.GroupBy(x => x.OtherChord).OrderBy(x => x.Key))
                Console.WriteLine($"  {group.Count()} repeated bars of a hooked melody over {(group.Key ? "another chord" : "the same chord")}{name}: the first's rhythm in {group.Count(x => x.Rhythm) / (double)group.Count():P0}, " +
                                  $"its contour in {group.Count(x => x.Contour) / (double)group.Count():P0}, its pitches in {group.Sum(x => x.Kept) / (double)group.Sum(x => x.Notes):P0} of notes");
        }
        await Task.CompletedTask;
    }
}
