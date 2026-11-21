using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;

namespace Rmg.Tests.BeatAccents;

public sealed class BeatAccentTest
{
    [Test]
    [Arguments(0, 0, 0)]
    [Arguments(0, 1, BeatAccent.StrongestAccent)]
    [Arguments(1, 1, 0)]
    [Arguments(0, 2, BeatAccent.StrongestAccent)]
    [Arguments(1, 2, BeatAccent.StrongestAccent / 9)]
    [Arguments(2, 2, 0)]
    [Arguments(3, 3, 0)]
    public async Task Accent_FallsFromTheStrongestBeat_ToNoneOnTheWeakest(int rank, int maxRank, double expected)
    {
        await Assert.That(BeatAccent.GetAccent(rank, maxRank)).IsEqualTo(expected).Within(1e-12);
    }

    [Test]
    [Arguments(-1, 2)]
    [Arguments(3, 2)]
    public async Task RankOutsidePattern_ResultsIn_ThrownException(int rank, int maxRank)
    {
        await Assert.That(() => BeatAccent.GetAccent(rank, maxRank)).Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    [Arguments(1.0)]
    [Arguments(0.4)]
    public async Task Variation_IsDrawnAroundNothing_AsFarAsTheDynamicsHaveIt(double dynamics)
    {
        var context = new GenerationContext(0);
        var variations = Enumerable.Range(0, 20000).Select(_ => BeatAccent.CreateVariationGenerator(dynamics, 1)(context)).ToArray();

        await Assert.That(variations.Average()).IsEqualTo(0).Within(0.01);
        await Assert.That(Math.Sqrt(variations.Average(x => x * x))).IsEqualTo(0.31 * dynamics).Within(0.01);
    }

    [Test]
    public async Task Accent_IsItsScaleTimesItsRanksAccent_AndNoneWhereItsScaleIsUnset()
    {
        var note = BeatAccent.StateOf(0.5, 2, 1, 0).With(CompositionStateKinds.BeatRank, 0);

        await Assert.That(BeatAccent.Of(note)).IsEqualTo(0.5 * BeatAccent.StrongestAccent).Within(1e-12);
        await Assert.That(BeatAccent.Of(BeatAccent.Restrike(note, 1, 2))).IsEqualTo(0.5 * BeatAccent.StrongestAccent / 9).Within(1e-12);
        await Assert.That(BeatAccent.Of(BeatAccent.Outright(note))).IsEqualTo(0);
        await Assert.That(BeatAccent.Of(StateMap.Default.With(CompositionStateKinds.BeatRank, 0))).IsEqualTo(0);
    }

    /// <summary>
    ///     A note struck again at a place of a 4/4 bar takes the rank its own rhythm gives the place
    ///     (<see cref="BeatAccent.RestrikeAt" />): a rhythm of a bar's cycle the downbeat 0, beat 3 1, beats 2 and 4 2, the
    ///     8ths 3 and the 16ths 4; of a half bar's, 1 and 3 0, 2 and 4 1, the 8ths 2, the 16ths 3; of a beat's, every beat 0,
    ///     the 8ths 1, the 16ths 2; and none weaker than the rhythm's weakest, a rhythm of one rank's every place 0.
    /// </summary>
    [Test]
    [Arguments(4.0, 4, new[] { 0, 3, 2, 4, 1, 3, 2, 3 })]
    [Arguments(2.0, 3, new[] { 0, 2, 1, 3, 0, 2, 1, 2 })]
    [Arguments(1.0, 2, new[] { 0, 1, 0, 2, 0, 1, 0, 1 })]
    [Arguments(1.0, 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0 })]
    public async Task ARestrike_TakesTheRankItsOwnRhythmGivesThePlace(double period, int top, int[] expected)
    {
        // the places: 1, its 8th, 2, the 16th after its 8th, 3, its 8th, 4, its 8th
        double[] places = [0, 0.5, 1, 1.75, 2, 2.5, 3, 3.5];
        var meter = Meter.FourFour;
        var source = BeatAccent.StateOf(1, top, period, 0).With(CompositionStateKinds.BeatRank, top);
        var ranks = places.Select(x => BeatAccent.RestrikeAt(source, meter, x).GetStateValue(CompositionStateKinds.BeatRank)).ToArray();

        await Assert.That(ranks).IsEquivalentTo(expected, CollectionOrdering.Matching);
    }
}
