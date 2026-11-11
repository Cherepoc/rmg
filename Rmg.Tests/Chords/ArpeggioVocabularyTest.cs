using Rmg.Core.Composition;

namespace Rmg.Tests.Chords;

/// <summary>A chords part's arpeggios, the few patterns it breaks its chords in through a song (vocabulary).</summary>
public sealed class ArpeggioVocabularyTest
{
    /// <summary>Each part's sections' patterns, by the trace, its whole chords left out, and the song's chords facet.</summary>
    private static (int Track, ArpeggioPattern[] Patterns, double Chords)[] Parts(CorpusSong song) =>
    [
        ..song.Trace.Where(x => x.Point == TracePoints.Arpeggio).GroupBy(x => x.Track)
            .Select(x => (x.Key, x.Select(t => (ArpeggioPattern)t.Value!).ToArray(), song.Unconventionality[Facet.Chords]))
    ];

    /// <summary>A rule: a part breaks its chords through a song only in the patterns of its vocabulary, by the trace.</summary>
    [Test]
    public async Task APart_BreaksItsChords_OnlyInItsVocabulary()
    {
        var (parts, broken) = (0, 0);
        foreach (var song in TestCorpus.Stream(64))
        {
            var vocabularies = song.Trace.Where(x => x.Point == TracePoints.ArpeggioVocabulary).ToDictionary(x => x.Track, x => (System.Collections.Immutable.ImmutableArray<ArpeggioFigure>)x.Value!);
            foreach (var (track, patterns, _) in Parts(song))
            {
                parts++;
                broken += patterns.Count(x => x != ArpeggioPattern.None);
                var vocabulary = vocabularies[track].Select(x => x.Pattern).ToArray();
                await Assert.That(vocabulary.Length).IsBetween(0, 4).Because($"seed {song.Seed}, track {track}");
                await Assert.That(vocabulary.Distinct().Count()).IsEqualTo(vocabulary.Length).Because($"seed {song.Seed}, track {track}");
                await Assert.That(patterns.Where(x => x != ArpeggioPattern.None).All(vocabulary.Contains)).IsTrue().Because($"seed {song.Seed}, track {track}");
            }
        }

        Console.WriteLine($"{parts} parts, {broken} sections broken");
        await Assert.That(broken).IsGreaterThan(20);
    }

    /// <summary>
    ///     The shares the vocabulary moves, by the song's chords facet: the sections a part breaks its chords in, the
    ///     patterns a part breaks them in through a song where it breaks them in two sections or more, and the sections in
    ///     which two parts break theirs together.
    /// </summary>
    [Test]
    [Explicit]
    public async Task Report()
    {
        var parts = TestCorpus.Measure(256, song => (Parts(song), Together: song.Trace.Where(x => x.Point == TracePoints.Arpeggio).GroupBy(x => x.Section)
            .Select(x => (Sections: 1, Both: x.Count(t => (ArpeggioPattern)t.Value! != ArpeggioPattern.None) >= 2 ? 1 : 0)).ToArray()));
        foreach (var band in parts.SelectMany(x => x.Item1).GroupBy(x => Math.Clamp((int)(x.Chords * 4), 0, 3)).OrderBy(x => x.Key))
        {
            var sections = band.Sum(x => x.Patterns.Length);
            var broken = band.Sum(x => x.Patterns.Count(p => p != ArpeggioPattern.None));
            var breaking = band.Where(x => x.Patterns.Count(p => p != ArpeggioPattern.None) >= 2).ToArray();
            var distinct = breaking.Select(x => x.Patterns.Where(p => p != ArpeggioPattern.None).Distinct().Count()).ToArray();
            Console.WriteLine($"  chords {band.Key}/4: {band.Count()} parts, sections broken {broken / (double)Math.Max(1, sections):P0}; " +
                              $"{breaking.Length} parts breaking two sections or more, {distinct.DefaultIfEmpty().Average():F2} patterns each, most {distinct.DefaultIfEmpty().Max()}");
        }

        // and the figures' colours, the songs' added ninth, by the song's chords facet
        var figures = TestCorpus.Measure(256, song => song.Trace.Where(x => x.Point == TracePoints.ArpeggioVocabulary)
            .SelectMany(x => (System.Collections.Immutable.ImmutableArray<ArpeggioFigure>)x.Value!).Select(x => (x.Colour, Chords: song.Unconventionality[Facet.Chords])).ToArray());
        foreach (var band in figures.SelectMany(x => x).GroupBy(x => Math.Clamp((int)(x.Chords * 4), 0, 3)).OrderBy(x => x.Key))
            Console.WriteLine($"  chords {band.Key}/4: {band.Count()} figures, an added ninth {band.Count(x => x.Colour == ChordColour.AddedNinth) / (double)band.Count():P0}");

        var together = parts.SelectMany(x => x.Together).ToArray();
        Console.WriteLine($"  sections with two parts broken: {together.Sum(x => x.Both) / (double)together.Length:P1} of {together.Length}");
        await Task.CompletedTask;
    }
}
