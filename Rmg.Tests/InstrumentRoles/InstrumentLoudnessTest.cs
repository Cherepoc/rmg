using Rmg.Core.Composition;

namespace Rmg.Tests.InstrumentRoles;

/// <summary>An instrument's loudness against the others a part may take (<see cref="InstrumentTraits.LoudnessOf" />).</summary>
public sealed class InstrumentLoudnessTest
{
    [Test]
    public async Task EveryProgram_HasALoudness_FromMinusOneToOne()
    {
        foreach (var program in Enumerable.Range(0, 128))
            await Assert.That(InstrumentTraits.LoudnessOf(program)).IsBetween(-1, 1).Because($"program {program}");
    }

    /// <summary>A player's sounds in the order of their loudness: the guitarist's acoustic, clean and driven, the strings held and bowed, the keys' electric piano, piano and saw lead.</summary>
    [Test]
    public async Task APlayersSounds_GoFromSoftToLoud()
    {
        int[][] softToLoud = [[25, 27, 29], [24, 26, 30], [48, 44], [49, 44], [4, 0, 81]];
        foreach (var sounds in softToLoud)
        foreach (var (soft, loud) in sounds.Zip(sounds.Skip(1)))
            await Assert.That(InstrumentTraits.LoudnessOf(soft)).IsLessThan(InstrumentTraits.LoudnessOf(loud)).Because($"{soft} under {loud}");
    }

    [Test]
    public async Task ANumberNoProgramHas_HasNoLoudness()
    {
        await Assert.That(() => InstrumentTraits.LoudnessOf(128)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => InstrumentTraits.LoudnessOf(-1)).Throws<ArgumentOutOfRangeException>();
    }
}
