using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;

namespace Rmg.Tests.Fills;

public sealed class FillFeelTest
{
    private static int IndexOf(double periodValue) =>
        Enumerable.Range(-RhythmPeriod.MaxPrimeIndex, 2 * RhythmPeriod.MaxPrimeIndex + 1)
            .Single(x => Math.Abs(x.ToRhythmPeriodValue() - periodValue) < 1e-9);

    [Test]
    public async Task ToTuplet_IsThePrime_WhereItDividesTheBeat()
    {
        await Assert.That(0.ToTuplet()).IsEqualTo(1);
        // triplets divide the beat by three, dotted 8ths lengthen it and stay on the 16ths
        await Assert.That(IndexOf(4.0 / 3).ToTuplet()).IsEqualTo(3);
        await Assert.That(IndexOf(3.0 / 4).ToTuplet()).IsEqualTo(1);
        await Assert.That(IndexOf(4.0 / 5).ToTuplet()).IsEqualTo(5);
        await Assert.That(IndexOf(5.0 / 4).ToTuplet()).IsEqualTo(1);
    }

    [Test]
    public async Task TupletSections_PlayTheirFillsInTheirTuplet()
    {
        var context = new GenerationContext(1);
        var tracks = FillArchetypeTest.Tracks(context);
        var song = TrackEventStateTimelineMap.Create<StateMap>(8 * 32);
        // a feel as plain as it comes, which a fill never changes, so that every fill is in the section's tuplet
        var unconventionality = Unconventionality.Generate(0.5, _ => new GenerationContext(0));
        unconventionality = unconventionality with { Facets = unconventionality.Facets.SetItem(Facet.Feel, 0) };
        var sections = Enumerable.Range(0, 8).Select(x => new FillSection(x, 32, new RhythmicUnconventionality(0.5), unconventionality, FillGrooves.FromSource(FillArchetypeTest.Groove(-2, 0, 2, FillArchetypeTest.TripletIndex)), 0, false, true, false, Meter.FourFour, 0)).ToArray();
        using var trace = StateTrace.Start();

        var map = new SongMap(Meter.FourFour, new IntroSpan(IntroKind.Cold, 0), [..sections.Select(x => new SectionSpan(x.SectionId, x.SectionId * 32, 32, Meter.FourFour, 0))],
            new EndingSpan(EndingKind.Open, 8 * 32, 0, 0), [..sections.Select(x => (long)x.SectionId)]);
        new FillGenerator(context, tracks, new RhythmicUnconventionality(0.5), Meter.FourFour, _ => context, Genre.None, (_, _) => FillFeet.None, (_, seed) => seed).Generate(song, FillGenerator.GetSectionLines(sections), map, [], []);

        var decisions = trace.Entries.Where(x => x.Point == TracePoints.FillDecision).Select(x => (FillDecision)x.Value!).ToArray();
        var hits = trace.Entries.Where(x => x.Point == TracePoints.Fill && x.Value is not HitKind.Landing).ToArray();
        await Assert.That(decisions.Length).IsEqualTo(15);
        await Assert.That(decisions.Where(x => x.Span > 0).All(x => x.Tuplet == 3)).IsTrue();
        // triplet 8ths and sextuplets, a sixth of a beat apart at the finest
        await Assert.That(hits.Length).IsGreaterThan(0);
        await Assert.That(hits.All(x => Math.Abs(x.Position * 6 - Math.Round(x.Position * 6)) < 1e-6)).IsTrue();
        // and off the straight 8ths' grid, which a straight fill keeps to
        await Assert.That(hits.Any(x => Math.Abs(x.Position * 2 - Math.Round(x.Position * 2)) > 1e-6)).IsTrue();
    }
}
