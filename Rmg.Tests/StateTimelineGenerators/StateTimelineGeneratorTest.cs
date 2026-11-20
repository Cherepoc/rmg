using Rmg.Core.Composition;
using Rmg.Core.Events;
using Rmg.Core.Probabilities;

namespace Rmg.Tests.StateTimelineGenerators;

public sealed class StateTimelineGeneratorTest
{
    private static readonly StateKind<int> StateKind = StateKinds.KeyOffset;

    // values from a wide range, so that consecutive steps practically never draw the same value
    private static readonly Func<IGenerationContext, int> ValueGenerator = Rmg.Core.Probabilities.Generators.Int(1, 1_000_000);

    [Test]
    [Arguments(4)]
    [Arguments(8)]
    [Arguments(2)]
    public async Task Values_ChangeOnlyAtStepStarts(double stepDuration)
    {
        var generator = StateTimelineGenerator.Create(StateKind, stepDuration, ValueGenerator, 4, "Bar");

        var result = generator.Generate(new GenerationContext(1), 16);

        await Assert.That(result.Duration).IsEqualTo(16);
        // a value from its pool every step, two steps alike one change
        await Assert.That(result.Count).IsLessThanOrEqualTo((int)(16 / stepDuration));
        foreach (var item in result)
            await Assert.That(item.Position % stepDuration).IsEqualTo(0);
    }

    [Test]
    public async Task PoolOfOne_ResultsIn_OneValueAllAlong()
    {
        var generator = StateTimelineGenerator.Create(StateKind, 4, ValueGenerator, 1, "Bar");

        var result = generator.Generate(new GenerationContext(1), 16);

        await Assert.That(result.Count).IsEqualTo(1);
    }

    [Test]
    public async Task Pool_ResultsIn_ValuesFromThePool()
    {
        var generator = StateTimelineGenerator.Create(StateKind, 1, ValueGenerator, 2, "Bar");

        var result = generator.Generate(new GenerationContext(1), 64);

        await Assert.That(result.Select(x => x.Value).Distinct().Count()).IsEqualTo(2);
    }

    [Test]
    public async Task SameContextSeed_ResultsIn_SameTimeline()
    {
        var generator = StateTimelineGenerator.Create(StateKind, 4, ValueGenerator, 4, "Bar");

        var result1 = generator.Generate(new GenerationContext(7), 16);
        var result2 = generator.Generate(new GenerationContext(7), 16);

        await Assert.That(result1.AsEnumerable()).IsEquivalentTo(result2.AsEnumerable(), CollectionOrdering.Matching);
    }

    /// <summary>A duration not a whole number of steps: its last step starts where it falls and holds to the end, its value its own.</summary>
    [Test]
    public async Task APartStep_StartsWhereItFalls_AndHoldsToTheEnd()
    {
        // a pool of many values, so that the two steps practically never draw the same
        var generator = StateTimelineGenerator.Create(StateKind, 4, ValueGenerator, 1000, "Bar");

        var result = generator.Generate(new GenerationContext(1), 6);

        await Assert.That(result.Duration).IsEqualTo(6);
        await Assert.That(result.Select(x => x.Position)).IsEquivalentTo(new[] { 0.0, 4.0 }, CollectionOrdering.Matching);
        await Assert.That(result.GetEffectiveValueAt(5.5)).IsEqualTo(result.GetEffectiveValueAt(4));
    }

    [Test]
    public async Task ATimeline_IsOfTheLayerGiven()
    {
        var result = StateTimelineGenerator.Create(StateKind, 4, ValueGenerator, 4, "Bar").Generate(new GenerationContext(1), 16);

        await Assert.That(result.Layer).IsEqualTo("Bar");
    }

    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    public async Task NonPositiveStep_ResultsIn_ThrownException(double stepDuration)
    {
        await Assert.That(() => StateTimelineGenerator.Create(StateKind, stepDuration, ValueGenerator, 4, "Bar"))
            .Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    public async Task NonPositivePoolSize_ResultsIn_ThrownException(int poolSize)
    {
        await Assert.That(() => StateTimelineGenerator.Create(StateKind, 4, ValueGenerator, poolSize, "Bar"))
            .Throws<ArgumentOutOfRangeException>();
    }
}
