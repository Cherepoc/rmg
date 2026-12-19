using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using static Rmg.Tests.Sets.DrumDeviceValueTest;
using static Rmg.Tests.Sets.HarmonyDeviceValueTest;
using static Rmg.Tests.Sets.LineDeviceValueTest;

namespace Rmg.Tests.Sets;

/// <summary>
///     How the devices of a section's harmony play set (<see cref="SongSets.HarmonyDevices" />), over more songs than the rules
///     (<see cref="HarmonyDeviceValueTest" />) meet, each song unset and set alike.
/// </summary>
public sealed class HarmonyDeviceValueReportTest
{
    private static T At<T>(CorpusSong song, string point, int index) => (T)song.EntryAt(point, index)!.Value!;

    // an appearance's chords as its harmony plays them: their roots, their scales, planing's slides, a vamp and a deceptive
    // cadence, as a text compared before and after a set
    private static string ChordsAt(CorpusSong song, int index) =>
        $"{string.Join(" ", At<ImmutableArray<int>>(song, TracePoints.Progression, index))}|{string.Join(" ", At<ImmutableArray<ChordScale>>(song, TracePoints.ChordScales, index).Select(x => x.Kind))}"
        + $"|{(song.EntryAt(TracePoints.Planing, index)!.Value is ImmutableArray<int> shifts ? string.Join(" ", shifts) : "-")}|{At<bool>(song, TracePoints.Vamp, index)}"
        + $"|{song.EntryAt(TracePoints.DeceptiveCadence, index)!.Value}";

    // the notes an appearance plays, as a text compared before and after a set
    private static string NotesIn(CorpusSong song, int index) => string.Join(" ", song.Song.Notes!.SelectMany(x =>
        x.Value.Where(n => song.Map.PlayingAt(n.Position)?.Index == index).Select(n => $"{x.Key}:{n.Position:F3}:{string.Join(",", n.Value.Pitches)}:{n.Value.Duration:F3}")));

    /// <summary>
    ///     Each device set otherwise than it drew, alone, in a section of each song neither first nor looping: how often every
    ///     appearance plays it as set, by which rule otherwise, in how many of its appearances the chords and anyone's notes
    ///     move, and how many deceptive cadences set on gain their pass; in the corpus's songs and in songs that play the devices
    ///     often. The target: a device set plays as set but where a rule holds it, its chords moving wherever it plays otherwise
    ///     than drawn, a turnaround's least often, as a last bar on the fifth already turns, a deceptive cadence's only where its
    ///     chords cadence home.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var (name, songs) in new (string, IEnumerable<CorpusSong>)[]
                 {
                     ("the corpus", TestCorpus.Stream(64).Select(TestCorpus.Unset)),
                     ("often", SongsOf(HarmonyHalves, null, 64))
                 })
        {
            var counts = Entries.ToDictionary(x => x, _ => (Sets: 0, AsSet: 0, Appearances: 0, Chords: 0, Any: 0, Gained: 0, Rules: new Dictionary<StageRule, int>()));
            foreach (var song in songs)
            {
                if (FreeSection(song) is not { } id)
                    continue;
                var key = FormOf(song).KeyOf(id);
                var at = AppearancesOf(song, id);
                foreach (var entry in Entries)
                {
                    var value = OtherThan(HarmonyOf(song, id, entry));
                    var set = With(song, DeviceSet(key, entry, value));
                    var count = counts[entry];
                    count.Sets++;
                    var records = at.Select(i => DeviceAt(set, i, entry)).ToArray();
                    count.AsSet += records.All(x => x.Rule is null) ? 1 : 0;
                    foreach (var rule in records.Select(x => x.Rule).OfType<StageRule>().Distinct())
                        count.Rules[rule] = count.Rules.GetValueOrDefault(rule) + 1;
                    count.Gained += entry == SongSets.DeceptiveCadence && value == 1 && set.Map.Sections.Length > 0
                                    && at.Any(i => set.Map.Sections[i].BarCount > song.Map.Sections[i].BarCount) ? 1 : 0;
                    foreach (var index in at)
                    {
                        count.Appearances++;
                        count.Chords += ChordsAt(set, index) != ChordsAt(song, index) ? 1 : 0;
                        count.Any += NotesIn(set, index) != NotesIn(song, index) ? 1 : 0;
                    }
                    counts[entry] = count;
                }
            }
            Console.WriteLine($"{name}:");
            foreach (var (entry, count) in counts)
                Console.WriteLine($"  {entry.Name}: {count.Sets} set, {count.AsSet / (double)Math.Max(1, count.Sets):P0} as set, "
                                  + $"{string.Join(", ", count.Rules.OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Value}"))}{(count.Rules.Count > 0 ? ", " : "")}"
                                  + $"chords changed in {count.Chords} of {count.Appearances} appearances ({count.Chords / (double)Math.Max(1, count.Appearances):P0}), anyone's notes in {count.Any}"
                                  + (entry == SongSets.DeceptiveCadence ? $", a pass gained in {count.Gained}" : ""));
        }
        await Task.CompletedTask;
    }
}
