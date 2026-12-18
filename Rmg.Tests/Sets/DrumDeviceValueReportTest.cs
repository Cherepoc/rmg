using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using static Rmg.Tests.Sets.DrumDeviceValueTest;
using static Rmg.Tests.Sets.LineDeviceValueTest;

namespace Rmg.Tests.Sets;

/// <summary>
///     How the devices of a section's drums and band play set (<see cref="SongSets.DrumDevices" />), over more songs than the
///     rules (<see cref="DrumDeviceValueTest" />) meet, each song unset and set alike.
/// </summary>
public sealed class DrumDeviceValueReportTest
{
    // the notes an appearance plays on the tracks given, as a text compared before and after a set
    private static string NotesIn(CorpusSong song, SectionSpan span, Func<int, bool> tracks) => string.Join(" ", song.Song.Notes!.Where(x => tracks(x.Key))
        .SelectMany(x => x.Value.Where(n => span.IsWithin(n.Position)).Select(n => $"{x.Key}:{n.Position:F3}:{string.Join(",", n.Value.Pitches)}:{n.Value.Duration:F3}:{n.Value.Velocity}")));

    /// <summary>
    ///     Each device set otherwise than it drew, alone, in a section of each song neither first nor looping: how often every
    ///     appearance plays it as set, by which rule otherwise, how often an appearance is told it plays otherwise by its own,
    ///     and in how many of its appearances the drums' notes and anyone's move; in the corpus's songs and in songs that play
    ///     every device half the time. The target: a device set plays as set but where a rule holds it, the drums' notes moving
    ///     in most appearances for ghosts, hat rolls, pushes and stops, the band's for pushes, stops and hits, less often for
    ///     hits and a polymeter, which a bar or a cycle's parts hear.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var (name, songs) in new (string, IEnumerable<CorpusSong>)[]
                 {
                     ("the corpus", TestCorpus.Stream(64).Select(TestCorpus.Unset)),
                     ("half the time", SongsOf(DrumHalves, null, 64))
                 })
        {
            var counts = Devices.ToDictionary(x => x.Entry, _ => (Sets: 0, AsSet: 0, Held: 0, Appearances: 0, Drums: 0, Any: 0, Rules: new Dictionary<StageRule, int>()));
            foreach (var song in songs)
            {
                if (FreeSection(song) is not { } id)
                    continue;
                var key = FormOf(song).KeyOf(id);
                var at = AppearancesOf(song, id);
                foreach (var (entry, option) in Devices)
                {
                    var value = OtherThan(DeviceAt(song, at[0], entry));
                    var set = With(song, DeviceSet(key, entry, value));
                    var count = counts[entry];
                    count.Sets++;
                    var records = at.Select(i => DeviceAt(set, i, entry)).ToArray();
                    var told = Told(set, key, entry, option).Length > 0;
                    count.AsSet += records.All(x => x.Rule is null) && !told ? 1 : 0;
                    count.Held += records.All(x => x.Rule is null) && told ? 1 : 0;
                    foreach (var rule in records.Select(x => x.Rule).OfType<StageRule>().Distinct())
                        count.Rules[rule] = count.Rules.GetValueOrDefault(rule) + 1;
                    foreach (var index in at)
                    {
                        var span = song.Map.Sections[index];
                        count.Appearances++;
                        count.Drums += NotesIn(set, span, song.Song.IsDrum) != NotesIn(song, span, song.Song.IsDrum) ? 1 : 0;
                        count.Any += NotesIn(set, span, _ => true) != NotesIn(song, span, _ => true) ? 1 : 0;
                    }
                    counts[entry] = count;
                }
            }
            Console.WriteLine($"{name}:");
            foreach (var (entry, count) in counts)
                Console.WriteLine($"  {entry.Name}: {count.Sets} set, {count.AsSet / (double)Math.Max(1, count.Sets):P0} as set, {count.Held} told held in an appearance, "
                                  + $"{string.Join(", ", count.Rules.Select(x => $"{x.Key} {x.Value}"))}{(count.Rules.Count > 0 ? ", " : "")}"
                                  + $"drums' notes moved in {count.Drums} of {count.Appearances} appearances ({count.Drums / (double)Math.Max(1, count.Appearances):P0}), anyone's in {count.Any}");
        }
        await Task.CompletedTask;
    }

    /// <summary>
    ///     Stop time and ensemble hits set on in a song that never stops, its chorus's every appearance stopping and its verse
    ///     striking hits into the chorus set louder; and ghosts set on in a section that drew none, the ghost notes it adds a bar;
    ///     and hat rolls set at half the bars, the share that rolls. The target: the openings heard in most songs, a few ghosts
    ///     a bar, the hat rolls' share within 0.1 of the set's, the holds' bars aside.
    /// </summary>
    [Test]
    [Explicit]
    public async Task OpeningsReport()
    {
        var (songs, stops, hits) = (0, 0, 0);
        foreach (var song in SongsOf(GenreOf((GenreChoices.Stops, "songs", 0)), null, 64, form: VerseChorus))
        {
            songs++;
            var form = FormOf(song);
            var set = With(song, DeviceSet(form.KeyOf(1), SongSets.Stops, 1), DeviceSet(form.KeyOf(0), SongSets.EnsembleHits, 1),
                new Set(form.KeyOf(1), SongSets.Energy.Name, null, 2));
            stops += set.Trace.Any(x => x.Point == TracePoints.StopTime && ((System.Collections.Immutable.ImmutableArray<double>)x.Value!).Length > 0) ? 1 : 0;
            hits += set.Trace.Any(x => x.Point == TracePoints.EnsembleHits && ((System.Collections.Immutable.ImmutableArray<double>)x.Value!).Length > 0) ? 1 : 0;
        }
        Console.WriteLine($"of {songs} songs that never stop, stop time set in the chorus heard in {stops}, hits set into it in {hits}");
        var (ghosted, bars, ghosts, rolled, rollBars) = (0, 0, 0, 0, 0);
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            if (FreeSection(song) is not { } id)
                continue;
            var key = FormOf(song).KeyOf(id);
            if (ValueOf(song, id, SongSets.Ghosts, "ghosts").Drawn.Value == 0)
            {
                var set = With(song, DeviceSet(key, SongSets.Ghosts, 1));
                if (ValueOf(set, id, SongSets.Ghosts, "ghosts").Used.Value == 1)
                {
                    // none recorded where no section ghosts
                    var before = song.Trace.Where(x => x.Point == TracePoints.GhostNotes).Select(x => ((int Bars, int Ghosts))x.Value!).SingleOrDefault();
                    var after = set.Trace.Where(x => x.Point == TracePoints.GhostNotes).Select(x => ((int Bars, int Ghosts))x.Value!).SingleOrDefault();
                    (ghosted, bars, ghosts) = (ghosted + 1, bars + after.Bars - before.Bars, ghosts + after.Ghosts - before.Ghosts);
                }
            }
            var half = With(song, DeviceSet(key, SongSets.HatRolls, 0.5));
            if (AppearancesOf(song, id).All(i => DeviceAt(half, i, SongSets.HatRolls).Rule is null))
            {
                var (count, rolls) = Rolled(song, half, id);
                (rollBars, rolled) = (rollBars + count, rolled + rolls);
            }
        }
        Console.WriteLine($"ghosts set on in {ghosted} sections: {ghosts} ghost notes in {bars} bars ({ghosts / (double)Math.Max(1, bars):F2} a bar); "
                          + $"hat rolls set at half the bars: {rolled} of {rollBars} rolled ({rolled / (double)Math.Max(1, rollBars):P0})");
        await Task.CompletedTask;
    }
}
