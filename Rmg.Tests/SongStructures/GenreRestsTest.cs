using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Probabilities;
using Rmg.Core.Songs;

namespace Rmg.Tests.SongStructures;

/// <summary>A genre's arrangement: a part resting oftener or rarer as the genre says, the songs' rests otherwise.</summary>
public sealed class GenreRestsTest
{
    private static double DrumsRest(Genre genre) => Enumerable.Range(0, 2000)
        .Count(seed => Arrangement.DrawRests(new GenerationContext((ulong)seed), Tilt.None, SectionRole.Verse, ImmutableHashSet<TrackRole>.Empty, genre, 0.5).Resting.Contains(TrackRole.Drum)) / 2000.0;

    private static Genre Drums(double value) =>
        Genre.Read(new Dictionary<string, IReadOnlyDictionary<string, ByConvention>> { ["rests"] = new Dictionary<string, ByConvention> { ["drum"] = new(value, value, value) } }, out _)!;

    [Test]
    public async Task AGenresPart_RestsOftenerTheMoreItSays_AndAsTheSongsAtTheMiddle()
    {
        var (songs, most, least) = (DrumsRest(Genre.None), DrumsRest(Drums(1)), DrumsRest(Drums(0)));
        Console.WriteLine($"a verse's drums resting: the songs' own {songs:P1}, at the genre's 1 {most:P1}, at its 0 {least:P1}");

        await Assert.That(DrumsRest(Drums(0.5))).IsEqualTo(songs);
        // measured 7.7% the songs' own, 33.6% at 1 and 1.5% at 0, over the same 2,000 draws every run
        await Assert.That(most).IsGreaterThan(songs * 3);
        await Assert.That(least).IsLessThan(songs / 2);
    }
}
