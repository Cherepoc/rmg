using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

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
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Unpointed(TestCorpus.Get(seed, new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Feel, 0)))))))
            await Assert.That(song.Song.Notes!.Values.SelectMany(x => x).All(x => x.Value.State.GetStateValue(CompositionStateKinds.TimingOffset) == 0)).IsTrue().Because($"seed {song.Seed}");
    }

    /// <summary>A drum off its place the way its role in the groove has it: the backbeat behind, the time ahead or on it.</summary>
    [Test]
    public async Task ADrumsPocket_IsItsRolesWay()
    {
        var offset = 0;
        foreach (var song in TestCorpus.Stream(16).Select(TestCorpus.Unpointed))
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

    /// <summary>A genre whose pocket is given, and nothing else.</summary>
    private static Genre PocketOf(double laidBack) => new(ImmutableDictionary<string, ImmutableDictionary<string, ByConvention>>.Empty
        .Add(GenreChoices.Pocket.Name, ImmutableDictionary<string, ByConvention>.Empty.Add("laidBack", new(laidBack, laidBack, laidBack))));

    [Test]
    public async Task AGenresPocket_LaysBackAboveTheMiddle_IsTightAtAQuarter_AndRushesBelow()
    {
        await Assert.That(Pocket.Factor(1)).IsEqualTo(Pocket.GenreReach);
        await Assert.That(Pocket.Factor(0)).IsEqualTo(1);
        await Assert.That(Pocket.Factor(-0.5)).IsEqualTo(0).Within(1e-12);
        await Assert.That(Pocket.Factor(-1)).IsEqualTo(-Pocket.RushReach);
        // continuous at the middle, and every step down earlier
        await Assert.That(Pocket.Factor(-1e-9)).IsEqualTo(Pocket.Factor(0)).Within(1e-6);
        var steps = Enumerable.Range(-100, 201).Select(x => Pocket.Factor(x / 100.0)).ToArray();
        await Assert.That(steps.Zip(steps.Skip(1)).All(x => x.First < x.Second)).IsTrue();
    }

    /// <summary>
    ///     A rule: a rushing band plays ahead of the beat, no note of it behind: the backbeat and the lead ahead, the bass and
    ///     the time ahead still, never pushed behind for it: Punk's songs and songs of a pocket at its least.
    /// </summary>
    [Test]
    public async Task ARushingBand_PlaysNoNoteBehindTheBeat_ItsBackbeatAndLeadAhead()
    {
        foreach (var genre in new[] { GenrePresets.Genre("punk"), PocketOf(0) })
        {
            var (ahead, notes) = (0, 0);
            foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Unpointed(TestCorpus.Get(seed, new SongOverrides(Genre: genre)))))
            foreach (var (track, timeline) in song.Song.Notes!)
            {
                var definition = song.Song.TrackDefinitions[track];
                var late = definition.Role is TrackRole.Melody or TrackRole.Solo or TrackRole.CounterMelody
                           || definition.Role == TrackRole.Drum && DrumRoles.Of(definition.StateMap) == DrumRole.Backbeat;
                foreach (var note in timeline)
                {
                    var offset = note.Value.State.GetStateValue(CompositionStateKinds.TimingOffset);
                    notes++;
                    await Assert.That(offset).IsLessThanOrEqualTo(0).Because($"seed {song.Seed}, {definition.Role} at {note.Position}");
                    ahead += late && offset < 0 ? 1 : 0;
                }
            }

            Console.WriteLine($"{ahead} of {notes} notes of the backbeat and the lead ahead");
            await Assert.That(ahead).IsGreaterThan(100);
        }
    }

    /// <summary>A rule: the plainest feel keeps to the click in a rushing genre too.</summary>
    [Test]
    public async Task ThePlainestFeel_PlaysNoNoteOffItsPlace_InARushingGenre()
    {
        foreach (var song in TestCorpus.Streamed(Enumerable.Range(0, 16), seed => TestCorpus.Unpointed(TestCorpus.Get(seed, new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Feel, 0)), Genre: GenrePresets.Genre("punk"))))))
            await Assert.That(song.Song.Notes!.Values.SelectMany(x => x).All(x => x.Value.State.GetStateValue(CompositionStateKinds.TimingOffset) == 0)).IsTrue().Because($"seed {song.Seed}");
    }

    /// <summary>
    ///     How far each genre's parts play off the beat, by role, in milliseconds on the average of the notes played off it,
    ///     its pocket's factor beside: the rushing genres ahead, the tight ones near the grid, the laid-back ones behind.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var name in new[] { "punk", "thrash", "bluegrass", "metal", "techno", "electronic", "funkRock", "funk", "trap", "hipHop", "reggae" })
        {
            var genre = GenrePresets.Genre(name);
            var songs = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: genre)));
            string Of(string role, Func<CorpusSong, IInstrumentTrack, bool> takes)
            {
                var offsets = songs.SelectMany(song => song.Song.Notes!.Where(x => takes(song, song.Song.TrackDefinitions[x.Key])).SelectMany(x => x.Value)
                    .Select(x => x.Value.State.GetStateValue(CompositionStateKinds.TimingOffset)
                                 * Meter.SecondsPerBeat(song.Song.TrackEventStateTimelineMap.CommonStateTimelineMap.GetEffectiveStateMapAt(x.Position).GetStateValue(StateKinds.Tempo)) * 1000)
                    .Where(x => x != 0)).ToArray();
                return $"{role} {offsets.DefaultIfEmpty(0).Average():+0.0;-0.0}";
            }

            Console.WriteLine($"{name,-10} factor {Pocket.Factor(genre.Shift(GenreChoices.Pocket, "laidBack")):+0.00;-0.00}: "
                              + string.Join(", ", Of("backbeat", (_, x) => x.Role == TrackRole.Drum && DrumRoles.Of(x.StateMap) == DrumRole.Backbeat),
                                  Of("time", (_, x) => x.Role == TrackRole.Drum && DrumRoles.Of(x.StateMap) == DrumRole.Time), Of("bass", (_, x) => x.Role == TrackRole.Bass),
                                  Of("lead", (_, x) => x.Role is TrackRole.Melody or TrackRole.Solo)) + " ms");
        }

        await Task.CompletedTask;
    }
}
