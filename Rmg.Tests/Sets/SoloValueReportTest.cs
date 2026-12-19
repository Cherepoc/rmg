using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Songs;
using static Rmg.Tests.Sets.LineDeviceValueTest;
using static Rmg.Tests.Sets.SoloValueTest;

namespace Rmg.Tests.Sets;

/// <summary>
///     How who solos and its solo's ways play set (<see cref="SongSets.SoloDevices" />), over more songs than the rules
///     (<see cref="SoloValueTest" />) meet, each song unset and set alike.
/// </summary>
public sealed class SoloValueReportTest
{
    // the parts an appearance rests, and its texture, as it was arranged
    private static (ImmutableHashSet<TrackRole> Resting, TextureKind Texture) ArrangedAt(CorpusSong song, int index)
    {
        var id = song.Map.Sections[index].SectionId;
        var nth = Enumerable.Range(0, index).Count(i => song.Map.Sections[i].SectionId == id);
        var resting = (ImmutableHashSet<TrackRole>)song.Trace.Where(x => x.Point == TracePoints.Arrangement && x.Section == id).ElementAt(nth).Value!;
        var texture = song.Trace.Where(x => x.Point == TracePoints.Texture).Select(x => ((int Index, TextureKind Kind, ImmutableArray<ImmutableHashSet<TrackRole>>, ImmutableHashSet<TrackRole>))x.Value!)
            .Single(x => x.Index == index).Kind;
        return (resting, texture);
    }

    /// <summary>
    ///     Each part's solo and each way set otherwise than drawn, alone, in the middle appearance of each song, not its first:
    ///     how often it plays as set, by which rule otherwise, and in how many of the appearances it plays as set otherwise than
    ///     drawn the parts resting and the texture change; in the corpus's songs and in songs that solo half the time. The
    ///     target: a solo set plays as set but where a rule holds it, a solo set on resting parts and steadying the texture
    ///     wherever it plays, a solo set off bringing them back, a way changing neither.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var (name, songs) in new (string, IEnumerable<CorpusSong>)[]
                 {
                     ("the corpus", TestCorpus.Stream(64).Select(TestCorpus.Unset)),
                     ("often", SongsOf(SoloHalves, Band, 64))
                 })
        {
            var counts = SoloValueTest.Options.ToDictionary(x => x, _ => (Sets: 0, AsSet: 0, Played: 0, Rested: 0, Textured: 0, Rules: new Dictionary<StageRule, int>()));
            foreach (var song in songs)
            {
                var index = song.Map.Sections.Length / 2;
                if (index == 0)
                    continue;
                var before = ArrangedAt(song, index);
                foreach (var (entry, option) in SoloValueTest.Options)
                {
                    if (SoloAt(song, index, entry, option) is not { } drawn)
                        continue;
                    var set = With(song, SoloSet(song, index, entry, option, 1 - drawn.Drawn.Value!.Value));
                    var value = SoloAt(set, index, entry, option)!;
                    var count = counts[(entry, option)];
                    count.Sets++;
                    if (value.Rule is { } rule)
                        count.Rules[rule] = count.Rules.GetValueOrDefault(rule) + 1;
                    else
                        count.AsSet++;
                    if (value.Used != value.Drawn)
                    {
                        count.Played++;
                        var after = ArrangedAt(set, index);
                        count.Rested += after.Resting.SetEquals(before.Resting) ? 0 : 1;
                        count.Textured += after.Texture == before.Texture ? 0 : 1;
                    }
                    counts[(entry, option)] = count;
                }
            }
            Console.WriteLine($"{name}:");
            foreach (var ((entry, option), count) in counts)
                Console.WriteLine($"  {entry.Name} {option}: {count.Sets} set, {count.AsSet / (double)Math.Max(1, count.Sets):P0} as set, "
                                  + $"{string.Join(", ", count.Rules.OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Value}"))}{(count.Rules.Count > 0 ? ", " : "")}"
                                  + $"of {count.Played} played otherwise than drawn the parts resting changed in {count.Rested}, the texture in {count.Textured}");
        }
        await Task.CompletedTask;
    }
}
