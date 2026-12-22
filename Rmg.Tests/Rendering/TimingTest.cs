using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Rendering;

/// <summary>The parts' pocket: each note played off its place as its role has it.</summary>
public sealed class TimingTest
{
    /// <summary>How far behind its place every drum note played behind is, over the drums' rendered notes of the songs given.</summary>
    private static double[] LaidBackShifts(IEnumerable<CorpusSong> songs) =>
    [
        ..songs.SelectMany(song => song.Rendered.Tracks.Where(x => x.IsPercussionInstrument).SelectMany(x => x.NoteTimeline))
            .Select(x => x.Value.Shift).Where(x => x > 0)
    ];

    [Test]
    public async Task APartsNotes_CarryTheirRolesShift_ALaidBackGenresDrumsMore()
    {
        var songs = TestCorpus.Range(16).Select(TestCorpus.Unpointed).ToArray();
        foreach (var song in songs)
        foreach (var track in song.Rendered.Tracks)
            // the shift is the role's own, never its sign turned: a bass ahead, a lead behind
            await Assert.That(track.NoteTimeline.All(x => track.Role switch
            {
                TrackRole.Bass => x.Value.Shift <= 0,
                TrackRole.Melody or TrackRole.Solo or TrackRole.CounterMelody => x.Value.Shift >= 0,
                _ => true
            })).IsTrue();

        // the same songs, Hip-hop's pocket against the songs' own, each song measured as it is made rather than kept
        double[] Shifts(Genre genre) => [..TestCorpus.InParallel(Enumerable.Range(0, 64), seed => LaidBackShifts([TestCorpus.Get(seed, new SongOverrides(Genre: genre))])).SelectMany(x => x)];
        var (laidBack, own) = (Shifts(GenrePresets.Genre("hipHop")), Shifts(GenrePresets.Without("hipHop", GenreChoices.Pocket.Name)));
        await Assert.That(LaidBackShifts(songs)).IsNotEmpty();
        Console.WriteLine($"the drums laid back by {laidBack.Average():F4} beats in Hip-hop, {own.DefaultIfEmpty(0).Average():F4} with the songs' pocket");
        // measured: 0.038 beats against 0.014, at offsets 0 and a million
        await Assert.That(laidBack.Average()).IsGreaterThan(own.DefaultIfEmpty(0).Average() * 1.5);
    }

    /// <summary>How far ahead of its place the bass's notes are, the most a song plays it, in beats.</summary>
    private static double BassAhead(CorpusSong song) =>
        song.Rendered.Tracks.Where(x => x.Role == TrackRole.Bass).SelectMany(x => x.NoteTimeline).Select(x => -x.Value.Shift).DefaultIfEmpty(0).Max();

    [Test]
    public async Task ALaidBackGenre_LaysItsBackbeatBack_AndNeverRushesItsBass()
    {
        foreach (var genre in new[] { "reggae", "hipHop" })
        {
            // each song measured as it is made rather than kept, by its seed
            (double Ahead, double[] Shifts)[] Measured(Genre played) => TestCorpus.InParallel(Enumerable.Range(0, 32),
                seed => TestCorpus.Get(seed, new SongOverrides(Genre: played)) is var song ? (BassAhead(song), LaidBackShifts([song])) : default);
            var (laidBack, own) = (Measured(GenrePresets.Genre(genre)), Measured(GenrePresets.Without(genre, GenreChoices.Pocket.Name)));
            var (shifts, ownShifts) = (laidBack.SelectMany(x => x.Shifts).ToArray(), own.SelectMany(x => x.Shifts).ToArray());
            Console.WriteLine($"{genre}: the bass ahead by {laidBack.Average(x => x.Ahead):F4} beats at the most, {own.Average(x => x.Ahead):F4} with the songs' pocket; " +
                              $"the drums laid back by {shifts.DefaultIfEmpty(0).Average():F4}, {ownShifts.DefaultIfEmpty(0).Average():F4}");
            // the same songs, their pocket alone differing
            for (var seed = 0; seed < laidBack.Length; seed++)
                await Assert.That(laidBack[seed].Ahead).IsLessThanOrEqualTo(own[seed].Ahead + 1e-9).Because($"{genre}, seed {seed}");
            await Assert.That(shifts.Average()).IsGreaterThan(ownShifts.DefaultIfEmpty(0).Average());
        }
    }
}
