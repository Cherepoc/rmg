using System.Collections.Immutable;
using Rmg.Core.Composition;
using Rmg.Core.Songs;

namespace Rmg.Tests.Chords;

/// <summary>A chord's own scale: a mode on its root that keeps its triad, a wild song's alone.</summary>
public sealed class ChordOwnScaleTest
{
    // the chords' scales of songs of a progression facet given, each song's read as it is made
    private static ChordScale[] Scales(double progression, int count) => TestCorpus.InParallel(Enumerable.Range(0, count), seed => TestCorpus.Get(seed,
            new SongOverrides(Facets: TestCorpus.FacetsOf((Facet.Progression, progression))))
        .Trace.Where(t => t.Point == TracePoints.ChordScales).SelectMany(t => (ImmutableArray<ChordScale>)t.Value!).ToArray()).SelectMany(x => x).ToArray();

    /// <summary>
    ///     A wild song's chords take scales of their own now and then, a plain one's never, where its sections stray from
    ///     nothing; a middling one's, whose sections stray a little around it, seldom.
    /// </summary>
    [Test]
    public async Task AWildSongsChords_TakeScalesOfTheirOwn_NowAndThen_APlainOnesNever()
    {
        double Own(ChordScale[] scales) => scales.Count(x => x.Kind == ChordScaleKind.Own) / (double)Math.Max(1, scales.Length);
        var (wild, middling) = (Scales(1, 64), Scales(0.5, 64));
        Console.WriteLine($"of a wild song's chords, {Own(wild):P1} in a scale of their own; of a middling one's, {Own(middling):P2}");
        await Assert.That(Scales(0, 32).Any(x => x.Kind == ChordScaleKind.Own)).IsFalse();
        await Assert.That(wild.Count(x => x.Kind == ChordScaleKind.Own)).IsGreaterThan(10);
        // against the mechanism breaking, a middling song's far fewer than a wild one's (measured: 0.07% and none against
        // 18.6% and 18.7%, at offsets 0 and a million)
        await Assert.That(Own(middling)).IsLessThan(Own(wild) / 10);
    }
}
