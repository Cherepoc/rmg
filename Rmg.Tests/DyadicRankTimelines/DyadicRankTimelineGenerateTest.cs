using Rmg.Core.Probabilities;

namespace Rmg.Tests.DyadicRankTimelines;

public sealed class DyadicRankTimelineGenerateTest
{
    /// <summary>
    ///     Cycles restarting within the duration, cut off before each restart, never put two slots at one place: a slot a
    ///     hair under a restart, which the grid snaps onto it, left to the next cycle's first.
    /// </summary>
    [Test]
    [Arguments(14.0, 2 / 3.0, 7.0)]
    [Arguments(10.0, 2 / 3.0, 5.0)]
    [Arguments(5.0, 1 / 3.0, 2.5)]
    [Arguments(7.0, 1 / 3.0, 3.5)]
    [Arguments(6.0, 4 / 7.0, 3.0)]
    [Arguments(12.0, 4 / 7.0, 6.0)]
    public async Task CyclesRestarting_PutNoTwoSlotsAtOnePlace(double duration, double period, double restart)
    {
        var positions = DyadicRankTimeline.GenerateSlots(duration, 0, period, 1, restart, 2).Select(x => x.Position).ToArray();

        await Assert.That(positions.Distinct().Count()).IsEqualTo(positions.Length);
        await Assert.That(positions).Contains(restart);
    }

    [Test]
    public async Task MaxAllowedRank_ResultsIn_Timeline()
    {
        var result = DyadicRankTimeline.Generate(1, 0, 1, DyadicRankDistribution.MaxRank, 1, 2);

        await Assert.That(result.Count).IsEqualTo((int)Math.Pow(2, DyadicRankDistribution.MaxRank));
    }

    [Test]
    public async Task RankAboveMax_ResultsIn_ArgumentOutOfRange()
    {
        await Assert.That(() => { DyadicRankTimeline.Generate(1, 0, 1, DyadicRankDistribution.MaxRank + 1, 1, 2); })
            .Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    public async Task NegativeRank_ResultsIn_ArgumentOutOfRange()
    {
        await Assert.That(() => { DyadicRankTimeline.Generate(1, 0, 1, -1, 1, 2); })
            .Throws<ArgumentOutOfRangeException>();
    }

    // a bar is 4 beats; a cycle of half a bar shifted by half of it is the snare's backbeat
    private const double BarDuration = 4;
    private const double HalfBarPeriod = BarDuration / 2;
    private static readonly double BackbeatPhase = DyadicRankDistribution.GetHalfOffset(1, 0) * HalfBarPeriod;

    [Test]
    public async Task HalfBarCycle_ShiftedByHalf_WithMainHitsOnly_PlaysBeats2And4()
    {
        var result = DyadicRankTimeline.Generate(BarDuration, BackbeatPhase, HalfBarPeriod, 0, BarDuration, 2);

        await Assert.That(result.Select(x => x.Position)).IsEquivalentTo([1.0, 3.0], CollectionOrdering.Matching);
        await Assert.That(result.All(x => x.Value == 0)).IsTrue();
    }

    [Test]
    public async Task HalfBarCycle_ShiftedByHalf_WithWeakerHits_KeepsBeats2And4Strongest()
    {
        var result = DyadicRankTimeline.Generate(BarDuration, BackbeatPhase, HalfBarPeriod, 1, BarDuration, 2);

        await Assert.That(result.Where(x => x.Value == 0).Select(x => x.Position)).IsEquivalentTo([1.0, 3.0], CollectionOrdering.Matching);
        await Assert.That(result.Where(x => x.Value == 1).Select(x => x.Position)).IsEquivalentTo([0.0, 2.0], CollectionOrdering.Matching);
    }
}
