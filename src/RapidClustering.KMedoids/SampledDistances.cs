namespace RapidClustering;

internal sealed class SampledDistances
{
    private const int ItemsPerBlock = 64;

    private readonly float[] _values;

    private SampledDistances(float[] values, double[] sampleWeights, int itemCount)
    {
        _values = values;
        SampleWeights = sampleWeights;
        ItemCount = itemCount;
    }

    public int ItemCount { get; }

    public int SampleSize => SampleWeights.Length;

    public double[] SampleWeights { get; }

    public static SampledDistances Measure<T>(ItemDistances<T> distances, int[] sample, WorkerTeam team)
    {
        var itemCount = distances.ItemCount;
        var everyItemIsSampled = sample.Length == itemCount;
        var sampledItems = distances.Pick(sample);
        var values = new float[itemCount * sample.Length];
        var nearestItemCounts = new int[sample.Length];
        team.ForEachBlock(itemCount, ItemsPerBlock, (_, start, end) =>
        {
            for (var index = start; index < end; index++)
            {
                var item = distances[index];
                var itemValues = values.AsSpan(index * sample.Length, sample.Length);
                for (var sampled = 0; sampled < itemValues.Length; sampled++)
                {
                    itemValues[sampled] =
                        (float)distances.Between(item, index, sampledItems[sampled], sample[sampled]);
                }

                if (!everyItemIsSampled)
                {
                    Interlocked.Increment(ref nearestItemCounts[IndexExtensions.IndexOfSmallest<float>(itemValues)]);
                }
            }
        });

        return new SampledDistances(values, WeighSample(nearestItemCounts, everyItemIsSampled), itemCount);
    }

    public ReadOnlySpan<float> From(int item) => _values.AsSpan(item * SampleSize, SampleSize);

    public int FindMostCentralItem(WorkerTeam team)
    {
        var weightedTotals = new double[ItemCount];
        team.ForEachBlock(ItemCount, ItemsPerBlock, (_, start, end) =>
        {
            for (var item = start; item < end; item++)
            {
                weightedTotals[item] = SumWeightedDistances(item);
            }
        });

        return weightedTotals.IndexOfSmallest();
    }

    private static double[] WeighSample(int[] nearestItemCounts, bool everyItemIsSampled)
    {
        var weights = new double[nearestItemCounts.Length];
        for (var sampled = 0; sampled < weights.Length; sampled++)
        {
            weights[sampled] = everyItemIsSampled ? 1 : nearestItemCounts[sampled];
        }

        return weights;
    }

    private double SumWeightedDistances(int item)
    {
        var total = 0.0;
        var distances = From(item);
        for (var sampled = 0; sampled < distances.Length; sampled++)
        {
            total += SampleWeights[sampled] * distances[sampled];
        }

        return total;
    }
}
