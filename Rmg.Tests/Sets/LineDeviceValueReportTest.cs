using Rmg.Core.Composition;
using Rmg.Core.Songs;

namespace Rmg.Tests.Sets;

/// <summary>
///     How the devices of a section's bass, riff and melody play set (<see cref="SongSets.LineDevices" />), over more songs than
///     the rules (<see cref="LineDeviceValueTest" />) meet, each song unset and set alike.
/// </summary>
public sealed class LineDeviceValueReportTest
{
    /// <summary>
    ///     Each device set otherwise than it drew, alone, in a section of each song neither first nor looping: how often it plays
    ///     as set, by which rule otherwise, and how often the part's notes in the section move; in the corpus's songs and in
    ///     songs whose sections play every device half the time, a riff's twin among their parts. The target: a device set on
    ///     plays as set but where a rule of the section's holds it, its part's notes moving in most sections that play the part,
    ///     an 8ths' or a hook's less often, as a melody that sings no shorter notes or repeats its bars already moves nothing.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var (name, songs) in new (string, IEnumerable<CorpusSong>)[]
                 {
                     ("the corpus", TestCorpus.Stream(64).Select(TestCorpus.Unset)),
                     ("half the time, twinned", LineDeviceValueTest.SongsOf(LineDeviceValueTest.Halves, LineDeviceValueTest.Twinned, 64))
                 })
        {
            var counts = LineDeviceValueTest.Options.ToDictionary(x => x, _ => (Sets: 0, AsSet: 0, Moved: 0, Rules: new Dictionary<StageRule, int>()));
            foreach (var song in songs)
            {
                if (LineDeviceValueTest.FreeSection(song) is not { } id)
                    continue;
                var key = LineDeviceValueTest.FormOf(song).KeyOf(id);
                var spans = song.Map.Sections.Where(x => x.SectionId == id).ToArray();
                foreach (var option in LineDeviceValueTest.Options)
                {
                    var (entry, choice) = option;
                    var given = LineDeviceValueTest.Other(entry, choice, LineDeviceValueTest.ValueOf(song, id, entry, choice).Drawn);
                    var set = LineDeviceValueTest.With(song, LineDeviceValueTest.SetOf(key, entry, choice, given));
                    var value = LineDeviceValueTest.ValueOf(set, id, entry, choice);
                    var count = counts[option];
                    count.Sets++;
                    count.AsSet += value.Rule is null ? 1 : 0;
                    if (value.Rule is { } rule)
                        count.Rules[rule] = count.Rules.GetValueOrDefault(rule) + 1;
                    var part = entry == SongSets.OctaveBass || entry == SongSets.BassCycle ? TrackRole.Bass : entry == SongSets.Riff || entry == SongSets.TwinLead ? TrackRole.Riff : TrackRole.Melody;
                    string Notes(CorpusSong of) => of.Absent.Contains(part) ? "" : string.Join(" ", of.Song.Notes!.GetValueOrDefault(of.Song.Track(part))?.Where(x => spans.Any(s => s.IsWithin(x.Position)))
                        .Select(x => $"{x.Position:F3}:{string.Join(",", x.Value.Pitches)}:{x.Value.Duration:F3}") ?? []);
                    count.Moved += Notes(set) != Notes(song) ? 1 : 0;
                    counts[option] = count;
                }
            }
            Console.WriteLine($"{name}:");
            foreach (var ((entry, choice), count) in counts)
                Console.WriteLine($"  {entry.Name}{(choice is null ? "" : $".{choice}")}: {count.Sets} set, {count.AsSet / (double)Math.Max(1, count.Sets):P0} as set, "
                                  + $"{string.Join(", ", count.Rules.Select(x => $"{x.Key} {x.Value}"))}{(count.Rules.Count > 0 ? ", " : "")}the part's notes moved in {count.Moved / (double)Math.Max(1, count.Sets):P0}");
        }
        await Task.CompletedTask;
    }

    /// <summary>
    ///     A bass's octaves set on in each song's first verse with a bass that drew none, over more songs than the rule
    ///     (<see cref="LineDeviceValueTest.AnOctaveBassSet_IsHeard_OrToldWhyNot" />) meets: the target, heard in
    ///     about half the verses or more, its notes moved where its bass repeats a note of its chord off the beat; under half,
    ///     the try-out gives the verse's bass its cycle instead.
    /// </summary>
    [Test]
    [Explicit]
    public async Task OctavesReport()
    {
        Console.WriteLine(await LineDeviceValueTest.Octaves(TestCorpus.Stream(256).Select(TestCorpus.Unset)));
    }
}
