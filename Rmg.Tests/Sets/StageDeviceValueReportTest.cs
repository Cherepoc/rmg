using Rmg.Core.Composition;
using Rmg.Core.Songs;
using static Rmg.Tests.Sets.DrumDeviceValueTest;
using static Rmg.Tests.Sets.LineDeviceValueTest;
using static Rmg.Tests.Sets.StageDeviceValueTest;

namespace Rmg.Tests.Sets;

/// <summary>
///     How the devices of a section's lines and harmony that a stage decides play set (<see cref="SongSets.StageDevices" />),
///     over more songs than the rules (<see cref="StageDeviceValueTest" />) meet, each song unset and set alike.
/// </summary>
public sealed class StageDeviceValueReportTest
{
    // the parts each device's notes are of, which a set moves
    private static TrackRole[] PartsOf(Settable entry, string? option) => entry.Name switch
    {
        "section.pedal" => [TrackRole.Bass, TrackRole.Pad],
        "harmonyDevices" => [TrackRole.Chords, TrackRole.Pad, TrackRole.Rhythm, TrackRole.Riff, TrackRole.Melody],
        "callAndResponse" => [TrackRole.Melody, TrackRole.Riff, TrackRole.CounterMelody],
        "soloAnswers" => [TrackRole.Solo],
        _ => [option == "riff" ? TrackRole.Riff : TrackRole.Melody]
    };

    // the notes an appearance plays of some parts, as a text compared before and after a set
    private static string NotesIn(CorpusSong song, int index, TrackRole[] parts) => string.Join(" ", song.Song.Notes!
        .Where(x => parts.Contains(song.Song.TrackDefinitions[x.Key].Role))
        .SelectMany(x => x.Value.Where(n => song.Map.PlayingAt(n.Position)?.Index == index).Select(n => $"{x.Key}:{n.Position:F3}:{string.Join(",", n.Value.Pitches)}:{n.Value.Duration:F3}")));

    /// <summary>
    ///     Each device set otherwise than it drew, alone, in a section of each song neither first nor looping: how often every
    ///     appearance plays it as set, by which rule otherwise, and in how many of its appearances its parts' notes move; in the
    ///     corpus's songs and in songs that play the devices half the time. The target: a device set plays as set but where a
    ///     rule holds it, its parts' notes moving wherever it plays otherwise than drawn, but where a held chord's line, a
    ///     phrase's answer or a gap's finds no room.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var (name, songs) in new (string, IEnumerable<CorpusSong>)[]
                 {
                     ("the corpus", TestCorpus.Stream(64).Select(TestCorpus.Unset)),
                     ("often", SongsOf(StageHalves, Answering, 64))
                 })
        {
            var counts = StageDeviceValueTest.Devices.ToDictionary(x => x, _ => (Sets: 0, AsSet: 0, Appearances: 0, Moved: 0, Rules: new Dictionary<StageRule, int>()));
            foreach (var song in songs)
            {
                if (FreeSection(song) is not { } id)
                    continue;
                var key = FormOf(song).KeyOf(id);
                var at = AppearancesOf(song, id);
                foreach (var (entry, option) in StageDeviceValueTest.Devices)
                {
                    var value = Other(entry, option, StageAt(song, at[0], entry, option).Drawn);
                    var set = With(song, SetOf(key, entry, option, value));
                    var count = counts[(entry, option)];
                    count.Sets++;
                    var records = at.Select(i => StageAt(set, i, entry, option)).ToArray();
                    count.AsSet += records.All(x => x.Rule is null) ? 1 : 0;
                    foreach (var rule in records.Select(x => x.Rule).OfType<StageRule>().Distinct())
                        count.Rules[rule] = count.Rules.GetValueOrDefault(rule) + 1;
                    foreach (var index in at)
                    {
                        count.Appearances++;
                        count.Moved += NotesIn(set, index, PartsOf(entry, option)) != NotesIn(song, index, PartsOf(entry, option)) ? 1 : 0;
                    }
                    counts[(entry, option)] = count;
                }
            }
            Console.WriteLine($"{name}:");
            foreach (var ((entry, option), count) in counts)
                Console.WriteLine($"  {entry.Name}{(option is null ? "" : $" {option}")}: {count.Sets} set, {count.AsSet / (double)Math.Max(1, count.Sets):P0} as set, "
                                  + $"{string.Join(", ", count.Rules.OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Value}"))}{(count.Rules.Count > 0 ? ", " : "")}"
                                  + $"its parts' notes moved in {count.Moved} of {count.Appearances} appearances ({count.Moved / (double)Math.Max(1, count.Appearances):P0})");
        }
        await Task.CompletedTask;
    }
}
