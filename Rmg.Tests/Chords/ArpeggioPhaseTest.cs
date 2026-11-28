using Rmg.Core.Composition;
using Rmg.Core.Songs;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Chords;

/// <summary>Where a broken chord's pattern begins: again at a chord that holds the whole of it, and carried on into one too short to (<see cref="Realizer" />).</summary>
public sealed class ArpeggioPhaseTest
{
    /// <summary>
    ///     Every chord a part breaks upwards from its lowest note (up, up and down), or anchored on it (an
    ///     Alberti, a pedal, pairs, whose first note is measured against its own chord's alone), by its section's
    ///     pattern: whether it holds the pattern whole, the part's notes under it as many as the pattern's, and whether its
    ///     first note is the lowest of its notes and the next chord's; a chord's size the most notes the part plays over one chord of the section.
    /// </summary>
    private static IEnumerable<(bool Whole, bool FirstLowest)> Chords(CorpusSong song, bool runs)
    {
        foreach (var (track, definition) in song.Song.TrackDefinitions.Where(x => x.Value.Role.PlaysChords() && x.Value is PitchInstrumentTrack))
        {
            if (song.Absent.Contains(definition.Role) || !song.Song.Notes!.TryGetValue(track, out var all))
                continue;
            var arpeggios = song.Trace.Where(x => x.Point == TracePoints.Arpeggio && x.Track == track).ToDictionary(x => x.Section, x => (ArpeggioPattern)x.Value!);
            var notes = all.Where(x => x.Value.Pitches.Length == 1).OrderBy(x => x.Position).ToArray();
            foreach (var span in song.Map.Sections)
            {
                var pattern = arpeggios.GetValueOrDefault(span.SectionId);
                if (runs ? pattern is not (ArpeggioPattern.Up or ArpeggioPattern.UpDown) : pattern is not (ArpeggioPattern.Alberti or ArpeggioPattern.Pedal or ArpeggioPattern.Pairs))
                    continue;
                double[] bounds = [span.Start, ..song.ChordChanges.Where(x => x > span.Start + 1e-6 && x < span.End - 1e-6), span.End];
                var chords = bounds.Zip(bounds.Skip(1), (a, b) => notes.Where(x => x.Position >= a - 1e-6 && x.Position < b - 1e-6).Select(x => x.Value.Pitches[0]).ToArray())
                    .Where(x => x.Length > 0).ToArray();
                if (chords.Length == 0)
                    continue;
                var cycle = Arpeggios.Cycle(pattern, Math.Max(3, chords.Max(x => x.Distinct().Count())));
                // its first note against the lowest under it and the next chord, as a short chord carried on may play two of
                // its pattern's higher notes alone
                for (var k = 0; k < chords.Length; k++)
                    yield return (chords[k].Length >= cycle, chords[k][0] == chords[k].Concat(runs && k + 1 < chords.Length ? chords[k + 1] : []).Min());
            }
        }
    }

    private static (bool Whole, bool FirstLowest)[] Measured(IEnumerable<CorpusSong> songs) => [..songs.SelectMany(x => Chords(x, runs: true))];

    private static double FirstLowest(IEnumerable<(bool Whole, bool FirstLowest)> chords) =>
        chords.ToArray() is { Length: > 0 } some ? some.Count(x => x.FirstLowest) / (double)some.Length : double.NaN;

    /// <summary>
    ///     A calibration: Synthwave's chords, broken upwards more than any genre's: a chord too short to hold its pattern
    ///     carries it on from where the chord before left it, its first note the lowest of its notes and the next chord's
    ///     far less often than a whole chord's, which begins it (measured over 128 songs: 46% to 51% against 62% to 66%, 11 to
    ///     18 points under, at offsets 0, a million, 178000000 and 488000000; where each chord began it again, 4 points under,
    ///     61% against 65% over 64 songs, which the bound fails by half).
    /// </summary>
    [Test]
    public async Task AShortChord_CarriesItsPatternOn_AWholeOneBeginsIt()
    {
        var chords = Measured(TestCorpus.Streamed(Enumerable.Range(0, 128), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("synthwave")))));
        var (whole, cut) = (chords.Where(x => x.Whole).ToArray(), chords.Where(x => !x.Whole).ToArray());

        Console.WriteLine($"{whole.Length} chords whole, their lowest note first {FirstLowest(whole):P0}; {cut.Length} too short, {FirstLowest(cut):P0}");
        await Assert.That(whole.Length).IsGreaterThan(200);
        await Assert.That(cut.Length).IsGreaterThan(50);
        await Assert.That(FirstLowest(cut)).IsLessThan(FirstLowest(whole) - 0.08);
    }

    /// <summary>
    ///     A guard, as the carry leaves it as it was: a pattern anchored on the chord's lowest note begins again under every
    ///     chord, one too short to hold it too:
    ///     its first note its lowest, a song's share of its chords too short (measured over 256 songs, 20 to 26 of them with
    ///     chords too short: 94%, 75% and 89% a song at offsets 0, 153000000 and 621000000, the chords pooled 93%, 61% and 96%,
    ///     a few songs' many short chords deciding the pool; a pedal's root not always its lowest).
    /// </summary>
    [Test]
    public async Task AnAnchoredPattern_BeginsUnderEveryChord()
    {
        // the share song by song, so that a few songs' many short chords do not decide it
        var songs = TestCorpus.Stream(256).Select(x => Chords(x, runs: false).Where(c => !c.Whole).ToArray()).Where(x => x.Length > 0).ToArray();
        var (chords, share) = (songs.Sum(x => x.Length), songs.Average(FirstLowest));

        Console.WriteLine($"{chords} chords too short in {songs.Length} songs, their lowest note first {FirstLowest(songs.SelectMany(x => x)):P0} of them, {share:P0} a song");
        await Assert.That(songs.Length).IsGreaterThan(12);
        await Assert.That(share).IsGreaterThan(0.6);
    }

    /// <summary>The share of chords too short to hold their pattern, and their lowest note first, the corpus's and the genres' that break upwards most.</summary>
    [Test, Explicit]
    public async Task Report()
    {
        foreach (var (name, songs) in new (string, Func<IEnumerable<CorpusSong>>)[]
                 {
                     ("corpus", () => TestCorpus.Stream(256)),
                     ("synthwave", () => TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("synthwave"))))),
                     ("electronic", () => TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("electronic"))))),
                     ("rock", () => TestCorpus.Streamed(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre("rock")))))
                 })
        {
            var chords = Measured(songs());
            Console.WriteLine($"{name,-10} {chords.Length} chords, too short {chords.Count(x => !x.Whole) / (double)Math.Max(1, chords.Length):P0}; lowest first: whole {FirstLowest(chords.Where(x => x.Whole)):P0}, too short {FirstLowest(chords.Where(x => !x.Whole)):P0}");
        }

        await Task.CompletedTask;
    }
}
