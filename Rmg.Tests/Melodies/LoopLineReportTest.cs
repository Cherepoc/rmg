using System.Collections.Immutable;
using Rmg.Core.Events;
using Rmg.Core.Songs;
using Rmg.Core.Composition;
using Rmg.Tests.Genres;

namespace Rmg.Tests.Melodies;

/// <summary>How far a looping section's riff and bass are the section's it loops: a loop played as one groove.</summary>
public sealed class LoopLineReportTest
{
    /// <summary>
    ///     Every bar of a looping section's first appearance, of a part, two notes or more, against the bar of the
    ///     section whose chords it plays, the song's first: whether it starts its notes where that does, and how
    ///     many of its notes play that one's pitch at the same place, of how many.
    /// </summary>
    internal static (bool Rhythm, int Kept, int Notes)[] Bars(CorpusSong song, TrackRole part) => Bars(song, part, true);

    /// <summary>As <see cref="Bars(CorpusSong, TrackRole)" />, of a looping section's or, for none, of every other section's but the first's, against the first's.</summary>
    private static (bool Rhythm, int Kept, int Notes)[] Bars(CorpusSong song, TrackRole part, bool looping)
    {
        if (!song.Song.Notes!.TryGetValue(song.Track(part), out var notes))
            return [];
        // where it loops, the section whose chords it plays, the song's first, as its trace has it
        var sources = song.Trace.Where(x => x.Point == TracePoints.LinesFrom).ToDictionary(x => x.Section, x => (int)x.Value!);
        var firsts = song.Map.Sections.Where(x => !song.IsSolo(x)).GroupBy(x => x.SectionId).Select(x => x.First()).ToArray();
        return
        [
            ..firsts.Where(x => sources.ContainsKey(x.SectionId) == looping && (looping || sources.Count > 0 && x.SectionId != sources.Values.First())).SelectMany(span =>
            {
                if (firsts.FirstOrDefault(x => x.SectionId == (looping ? sources[span.SectionId] : sources.Values.First())) is not { } source || !source.Meter.Equals(span.Meter))
                    return [];
                return Enumerable.Range(0, span.Meter.PatternBarCount).Select(k => (BarNotes.Of(notes, source, k), BarNotes.Of(notes, span, k))).Where(x => x.Item1.Length >= 2 && x.Item2.Length >= 2)
                    .Select(x => BarNotes.Compare(x.Item1, x.Item2));
            })
        ];
    }

    /// <summary>
    ///     A looping section's riff and bass are the first section's: in the same songs, their bars start their notes where
    ///     the first's do far more often than another section's (seen 62% against 16% of 64 songs each of Techno, the Blues
    ///     and Dub; 76% against 20% and 80% against 17% at offsets 0 and a million since each section's first appearance is
    ///     its own, not an intro's window), short of every bar, as a figure that answers the kick plays its own rhythm where the section's kick rests.
    /// </summary>
    [Test]
    public async Task ALoopsRiffAndBass_PlayTheFirstSections()
    {
        var songs = new[] { "techno", "blues", "dub" }.SelectMany(genre => TestCorpus.InParallel(Enumerable.Range(0, 64),
            seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(GenrePresets.All.Single(x => x.Id == genre)))))).ToArray();
        double Same(bool looping)
        {
            var bars = songs.SelectMany(x => new[] { TrackRole.Riff, TrackRole.Bass }.SelectMany(part => Bars(x, part, looping))).ToArray();
            return bars.Count(x => x.Rhythm) / (double)Math.Max(1, bars.Length);
        }

        var (looping, other) = (Same(true), Same(false));
        Console.WriteLine($"  looping sections' riff and bass on the first's rhythm in {looping:P0}, the others' in {other:P0}");
        await Assert.That(looping).IsGreaterThan(other + 0.25);
    }

    /// <summary>
    ///     A rule: a looping section plays its source's chords as its copied riff and bass were made over them, its chords
    ///     part's every chord in the shape the source's has there, and its feel the source's, in the same songs.
    /// </summary>
    [Test]
    public async Task ALoop_ShapesItsChords_AndKeepsItsFeel_AsItsSourceDoes()
    {
        var (loops, chords) = (0, 0);
        foreach (var song in new[] { "hipHop", "techno", "dub" }.SelectMany(genre => TestCorpus.Streamed(Enumerable.Range(0, 64),
                     seed => TestCorpus.Get(seed, new SongOverrides(Genre: GenrePresets.Genre(genre))))))
        {
            // the first appearance of each section playing the section itself, which a loop quotes, rather than a variant of its own;
            // and the first of each loop, a variant of a looping section among them, which loops its source as its section does
            var plays = song.Map.Sections.Select((span, index) => (Span: span, Index: index)).Where(x => !song.IsSolo(x.Span)).ToArray();
            var firsts = plays.Where(x => !song.Variants.Contains(x.Index)).GroupBy(x => x.Span.SectionId).ToDictionary(x => x.Key, x => x.First());
            int FeelAt(int index) => (int?)song.EntryAt(TracePoints.Feel, index)?.Value ?? -1;
            if (!song.Song.Notes!.TryGetValue(song.Track(TrackRole.Chords), out var notes))
                continue;
            foreach (var (span, index) in plays.DistinctBy(x => song.Variants.Contains(x.Index) ? -1 - x.Index : x.Span.SectionId))
            {
                if (song.EntryAt(TracePoints.LinesFrom, index)?.Value is not int from || !firsts.TryGetValue(from, out var first))
                    continue;
                loops++;
                var (id, source) = (span.SectionId, first.Span);
                await Assert.That(FeelAt(index)).IsEqualTo(FeelAt(first.Index)).Because($"seed {song.Seed}, section {id}");
                // each change's first chord in the first appearances, a later one's reharmonised now and then, an inner line's aside
                ImmutableArray<double>? ShapeAt(SectionSpan at, double offset) => notes
                    .Where(x => x.Position >= at.Start + offset - 1e-9 && x.Position < at.Start + offset + at.Meter.BarDuration - 1e-9
                                && x.Value.State.GetStateValue(CompositionStateKinds.InnerStep) == 0)
                    .Select(x => (ImmutableArray<double>?)x.Value.State.GetStateValue(StateKinds.ChordNotePitchOffsets)).FirstOrDefault();
                foreach (var change in song.ChordChanges.Where(x => x >= source.Start - 1e-9 && x < source.Start + source.Meter.PatternDuration - 1e-9).Select(x => x - source.Start))
                    if (ShapeAt(source, change) is { Length: > 0 } was && ShapeAt(span, change) is { } shape)
                    {
                        chords++;
                        await Assert.That(shape.SequenceEqual(was)).IsTrue().Because($"seed {song.Seed}, section {id} at {span.Start + change}: {string.Join(",", shape)} against {string.Join(",", was)}");
                    }
            }
        }

        Console.WriteLine($"{loops} looping sections, {chords} chords");
        await Assert.That(loops).IsGreaterThan(20);
        // seen 374 chords of 371 loops and 267 of 347 at offsets 0 and a million
        await Assert.That(chords).IsGreaterThan(loops / 2);
    }

    [Test]
    [Explicit]
    public async Task Report()
    {
        foreach (var genre in new[] { "techno", "hipHop", "blues", "funk", "dub", "pop" })
        {
            var overrides = new SongOverrides(Genre: GenrePresets.Genre(GenrePresets.All.Single(x => x.Id == genre)));
            var songs = TestCorpus.InParallel(Enumerable.Range(0, 64), seed => TestCorpus.Get(seed, overrides));
            foreach (var part in new[] { TrackRole.Riff, TrackRole.Bass })
            {
                var bars = songs.SelectMany(x => Bars(x, part)).ToArray();
                Console.WriteLine($"  {genre}'s {part}: {bars.Length} bars of looping sections, the looped section's rhythm in {bars.Count(x => x.Rhythm) / (double)Math.Max(1, bars.Length):P0}, " +
                                  $"its pitches in {bars.Sum(x => x.Kept) / (double)Math.Max(1, bars.Sum(x => x.Notes)):P0} of notes");
            }
        }
        await Task.CompletedTask;
    }
}
