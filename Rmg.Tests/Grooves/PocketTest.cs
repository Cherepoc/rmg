using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Songs;

namespace Rmg.Tests.Grooves;

public sealed class PocketTest
{
    /// <summary>A part's offset off the beat in seconds, its first note's, at the tempo where it plays.</summary>
    private static double? Seconds(CorpusSong song, int track) =>
        song.Song.Notes!.GetValueOrDefault(track)?.FirstOrDefault(x => x.Value.State.GetStateValue(CompositionStateKinds.TimingOffset) != 0) is { Value: not null } note
            ? note.Value.State.GetStateValue(CompositionStateKinds.TimingOffset)
              * Meter.SecondsPerBeat(song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetEffectiveStateMapAt(note.Position).GetStateValue(StateKinds.Tempo))
            : null;

    [Test]
    public async Task APartsPocket_IsAsLongInSeconds_AtAnyTempo()
    {
        var compared = 0;
        foreach (var seed in Enumerable.Range(0, 16))
        {
            var (slow, fast) = (TestCorpus.Get(seed, new SongOverrides(Tempo: 0.6)), TestCorpus.Get(seed, new SongOverrides(Tempo: 1.4)));
            foreach (var track in new[] { TrackRole.Melody, TrackRole.Bass }.Select(slow.Track))
                if (Seconds(slow, track) is { } a && Seconds(fast, track) is { } b)
                {
                    await Assert.That(a).IsEqualTo(b).Within(1e-9).Because($"seed {seed}, track {track}");
                    compared++;
                }
        }

        await Assert.That(compared).IsGreaterThan(0);
    }

    /// <summary>The plainest feel keeps to the click, no note off its place.</summary>
    [Test]
    public async Task ThePlainestFeel_PlaysNoNoteOffItsPlace()
    {
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Get(seed, new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Feel, 0))))))
            await Assert.That(song.Song.Notes!.Values.SelectMany(x => x).All(x => x.Value.State.GetStateValue(CompositionStateKinds.TimingOffset) == 0)).IsTrue().Because($"seed {song.Seed}");
    }

    /// <summary>A drum off its place the way its role in the groove has it: the backbeat behind, the time ahead or on it.</summary>
    [Test]
    public async Task ADrumsPocket_IsItsRolesWay()
    {
        var offset = 0;
        foreach (var song in TestCorpus.Stream(16))
        foreach (var (track, notes) in song.Song.Notes!.Where(x => song.IsDrum(x.Key)))
        {
            var role = DrumRoles.Of(song.Song.TrackDefinitions[track].StateMap);
            var shifts = notes.Select(x => x.Value.State.GetStateValue(CompositionStateKinds.TimingOffset)).ToArray();
            offset += shifts.Count(x => x != 0);
            await Assert.That(role switch
            {
                DrumRole.Backbeat => shifts.All(x => x >= 0),
                DrumRole.Time => shifts.All(x => x <= 0),
                _ => true
            }).IsTrue().Because($"seed {song.Seed}, {role}");
        }

        await Assert.That(offset).IsGreaterThan(0);
    }

    /// <summary>
    ///     A note doubling another part's line plays in that part's place, its offset the doubled note's where both strike
    ///     together, so that a unison or a harmony is played as one line rather than a few milliseconds apart.
    /// </summary>
    [Test]
    public async Task ADoubledNote_IsPlayedInItsSourcesPocket()
    {
        var compared = 0;
        foreach (var song in TestCorpus.Stream(32))
        {
            var byRole = song.Song.TrackDefinitions.Where(x => x.Value is PitchInstrumentTrack).ToDictionary(x => x.Value.Role, x => x.Key);
            foreach (var (track, notes) in song.Song.Notes!)
            foreach (var note in notes.Where(x => x.Value.State.GetStateValue(CompositionStateKinds.Doubled) > 0))
            {
                var source = (TrackRole)(note.Value.State.GetStateValue(CompositionStateKinds.Doubled) - 1);
                if (!byRole.TryGetValue(source, out var sourceTrack)
                    || song.Song.Notes!.GetValueOrDefault(sourceTrack)?.FirstOrDefault(x => Math.Abs(x.Position - note.Position) < 1e-6) is not { Value: not null } struck)
                    continue;
                compared++;
                await Assert.That(note.Value.State.GetStateValue(CompositionStateKinds.TimingOffset)).IsEqualTo(struck.Value.State.GetStateValue(CompositionStateKinds.TimingOffset))
                    .Within(1e-9).Because($"seed {song.Seed}, track {track} at {note.Position}, doubling the {source}");
            }
        }

        Console.WriteLine($"{compared} doubled notes struck with their source");
        await Assert.That(compared).IsGreaterThan(100);
    }
}
