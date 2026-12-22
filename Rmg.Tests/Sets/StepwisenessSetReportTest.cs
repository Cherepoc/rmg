using Rmg.Core.Composition;
using Rmg.Core.Songs;

namespace Rmg.Tests.Sets;

/// <summary>
///     What a part's line's values set do, measured (<see cref="LineValueTest" />): a melody set stepwise in the bridge
///     against the same songs unset, and how often the edited songs are drawn each entry and play it as set.
/// </summary>
public sealed class StepwisenessSetReportTest
{
    /// <summary>
    ///     The bridge's melody's share of steps among its moves onto weak beats and onto strong ones, which take their chord's
    ///     next note, unset and set 0, 0.5, 0.9 and 1 stepwise, over the same 64 songs. Seen at offset 0, drawn 0.68 on average:
    ///     onto weak beats 65.2% unset, 54.7% at 0, 64.3% at 0.5, 67.6% at 0.9, 69.4% at 1; onto strong ones 35.3% unset, 30.2%
    ///     at 0, 35.2% at 0.5, 35.5% at 0.9, 36.2% at 1. The strong beats barely move, as they take their chord's next note, a
    ///     third or a fourth away as often; a repeated figure plays its first notes again; and a drawn 0.68 is near the top already.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        double[] values = [0, 0.5, 0.9, 1];
        var (off, on, drawn, songs) = LineValueTest.StepShares(LineValueTest.Bridged(64), values);
        Console.WriteLine($"of {songs} songs' bridges, drawn {drawn:F2} stepwise on average, the melody's moves by step onto weak beats and onto strong ones: "
                          + $"{off.Weak:P1} and {off.Strong:P1} unset; set " + string.Join(", ", values.Select((x, i) => $"{x:F1} {on[i].Weak:P1} and {on[i].Strong:P1}")));
        await Task.CompletedTask;
    }

    /// <summary>
    ///     How often each entry is drawn on 64 edited songs (<see cref="FormEdits.DrawLaneSet" />), and played as set: in an
    ///     appearance the song plays, not told played otherwise. Seen at offset 0: 31 drawn, 28 played as set, the others where the
    ///     part doubles another's line throughout.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Drawn()
    {
        var (drawn, played) = (new Dictionary<string, int>(), new Dictionary<string, int>());
        foreach (var song in TestCorpus.Stream(64).Select(TestCorpus.Unset))
        {
            var edited = TestCorpus.Get(song.Seed, FormEdits.Edit(song.SongSeed, song.Overrides, song.Trace));
            foreach (var set in edited.Overrides.Sets!.Where((Set x) => SongSets.LineValues.Any(e => e.Name == x.Choice)))
            {
                drawn[set.Choice] = drawn.GetValueOrDefault(set.Choice) + 1;
                if (edited.Song.Edits!.NotApplied.All(x => x.Choice != set.Choice) && edited.Song.Edits.Overridden.All(x => x.Choice != set.Choice))
                    played[set.Choice] = played.GetValueOrDefault(set.Choice) + 1;
            }
        }
        Console.WriteLine($"{drawn.Values.Sum()} drawn, {played.Values.Sum()} played as set: "
                          + string.Join(", ", SongSets.LineValues.Select(x => $"{x.Name} {drawn.GetValueOrDefault(x.Name)}/{played.GetValueOrDefault(x.Name)}")));
        await Task.CompletedTask;
    }
}
