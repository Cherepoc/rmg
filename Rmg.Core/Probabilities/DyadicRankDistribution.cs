using System.Collections.Immutable;

namespace Rmg.Core.Probabilities;

public static class DyadicRankDistribution
{
    public const int MaxRank = 8;

    // every rank's positions, evenly spread over -1 to 1, the upper half's, which the phases take, and their multipliers,
    // a negative position's flipped and a positive one's inverted, in order
    private static readonly ImmutableArray<ImmutableArray<double>> ExactRankedHalfDistributions;

    private static readonly ImmutableArray<ImmutableArray<double>> ExactRankedMultiplierDistributions;

    static DyadicRankDistribution()
    {
        var full = BuildExactRankedDistributions();
        ExactRankedHalfDistributions = [..full.Select((x, rank) => rank == 0 ? x : x.Slice(x.Length / 2, x.Length / 2))];
        ExactRankedMultiplierDistributions = [..full.Select((x, rank) => rank == 0 ? [1.0] : x.Select(p => p < 0 ? -p : 1 / p).Order().ToImmutableArray())];
    }

    private static ImmutableArray<ImmutableArray<double>> BuildExactRankedDistributions()
    {
        var result = new ImmutableArray<double>[MaxRank + 1];
        result[0] = [0.0];

        for (var rank = 1; rank < result.Length; rank++)
        {
            var itemCount = (int)Math.Pow(2, rank);
            var period = 2.0 / itemCount;
            var phase = -1 + period / 2;
            result[rank] = [..Enumerable.Range(0, itemCount).Select(i => phase + i * period)];
        }

        return [..result];
    }

    public static ImmutableArray<double> GetMultiplierDistributionSlice(int rank, double minValue, double maxValue)
    {
        ValidateRank(rank);

        ArgumentOutOfRangeException.ThrowIfNegative(minValue);
        ArgumentOutOfRangeException.ThrowIfNegative(maxValue);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(minValue, maxValue);

        var distribution = ExactRankedMultiplierDistributions[rank];
        return SliceItemsByPositions(distribution, minValue, maxValue);
    }

    public static double GetHalfOffset(int rank, double rankedOffset)
    {
        ValidateRank(rank);
        ArgumentOutOfRangeException.ThrowIfLessThan(rankedOffset, -1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(rankedOffset, 1);

        var distribution = ExactRankedHalfDistributions[rank];
        if (rank == 0)
            return distribution[0];

        // the offset's range of -1 to 1 is split evenly between the items
        var index = (int)Math.Floor((rankedOffset + 1) / 2 * distribution.Length);
        return index >= distribution.Length
            ? distribution[^1]
            : distribution[index];
    }

    private static void ValidateRank(int rank)
    {
        if (rank is < 0 or > MaxRank)
            throw new ArgumentOutOfRangeException(nameof(rank), rank, $"Rank must be between 0 and {MaxRank}");
    }

    private static int GetItemFloorIndex(ImmutableArray<double> array, double position)
    {
        var index = array.BinarySearch(position);
        if (index < 0)
            index = ~index - 1;
        return index;
    }

    private static int GetItemCeilingIndex(ImmutableArray<double> array, double position)
    {
        var index = array.BinarySearch(position);
        if (index < 0)
            index = ~index;
        return index < array.Length ? index : -1;
    }

    private static ImmutableArray<double> SliceItemsByPositions(
        ImmutableArray<double> array,
        double minPosition,
        double maxPosition
    )
    {
        if (array.Length == 0)
            throw new ArgumentException("Items must not be empty", nameof(array));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(minPosition, maxPosition);

        var minIndex = GetItemCeilingIndex(array, minPosition);
        if (minIndex == -1)
            return ImmutableArray<double>.Empty;

        var maxIndex = GetItemFloorIndex(array, maxPosition);
        if (minIndex > maxIndex)
            return ImmutableArray<double>.Empty;

        return array.Slice(minIndex, maxIndex - minIndex + 1);
    }
}
