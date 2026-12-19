using Rmg.Core.Composition;
using Rmg.Core.Songs;
using static Rmg.Tests.Sets.DrumRoleValueTest;
using static Rmg.Tests.Sets.LineDeviceValueTest;

namespace Rmg.Tests.Sets;

/// <summary>
///     How a drum's role plays set (<see cref="SongSets.DrumRoleDevices" />), over more songs than the rules
///     (<see cref="DrumRoleValueTest" />) meet, each song unset and set alike.
/// </summary>
public sealed class DrumRoleValueReportTest
{
    /// <summary>
    ///     Each drum of a song set alone to the role after the one it drew, in one free section of 64 of the corpus's songs, its
    ///     first and a loop left out: how often it plays as set, by which rule otherwise, how often its kit plays it in the role
    ///     set and a note of it is heard there where the section's drums play, how often the section's kit changes, and how often
    ///     another section's does. The target: played as set but where a rule holds it, heard every time its drums play, no other
    ///     section's kit moved but as the song keeps every drum heard.
    /// </summary>
    /// <summary>Whether a drum plays a note in a section, in any of its appearances.</summary>
    private static bool Heard(CorpusSong song, int id, PercussionInstrumentDefinition drum) =>
        song.Song.Notes!.GetValueOrDefault(DrumGroups.GetTrackNumber(drum)) is { } notes
        && song.Map.Sections.Where(x => x.SectionId == id).Any(span => notes.Any(n => span.IsWithin(n.Position)));

    [Test]
    [Explicit]
    public async Task Report()
    {
        var counts = new Dictionary<string, (int Sets, int AsSet, int Grooving, int Heard, int KitChanged, int OthersMoved, Dictionary<StageRule, int> Rules)>();
        var songs = 0;
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            if (FreeSection(song) is not { } id || !song.PlaysDrums)
                continue;
            songs++;
            foreach (var drum in DrumsOf(song))
            {
                var drawn = RoleOf(song, id, drum)!;
                var role = (DrumRole)(((int)RoleIn(drawn.Drawn) + 1) % 4);
                var set = With(song, RoleSet(song, id, drum, role));
                var value = RoleOf(set, id, drum)!;
                var count = counts.GetValueOrDefault(drum.Name, (0, 0, 0, 0, 0, 0, []));
                count.Sets++;
                if (value.Rule is { } rule)
                    count.Rules[rule] = count.Rules.GetValueOrDefault(rule) + 1;
                else
                    count.AsSet++;
                var (before, after) = (KitOf(song, id), KitOf(set, id));
                // in a section whose drums play in an appearance, as one they rest in plays their fills alone
                if (value.Rule is null && set.Map.Sections.Where(x => x.SectionId == id).Any(x => !set.Resting(x).Contains(TrackRole.Drum)))
                {
                    count.Grooving++;
                    if (after.Roles[drum] == role && Heard(set, id, drum))
                        count.Heard++;
                }
                if (!Alike(after, before))
                    count.KitChanged++;
                if (PlayedOf(song).Where(x => FormOf(song).KeyOf(x) != FormOf(song).KeyOf(id)).Any(x => !KitOf(set, x).Drums.SequenceEqual(KitOf(song, x).Drums)))
                    count.OthersMoved++;
                counts[drum.Name] = count;
            }
        }
        Console.WriteLine($"{songs} songs, each drum set the role after its drawn in one free section");
        Console.WriteLine("drum: sets, as set, as set in a section whose drums play, heard as set there, the section's kit changed, another section's kit moved; rules");
        foreach (var (drum, count) in counts.OrderBy(x => x.Key))
            Console.WriteLine($"{drum}: {count.Sets}, {count.AsSet}, {count.Grooving}, {count.Heard}, {count.KitChanged}, {count.OthersMoved}; "
                              + string.Join(", ", count.Rules.OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Value}")));
        await Assert.That(songs).IsGreaterThan(32);
    }
}
