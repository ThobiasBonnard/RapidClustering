namespace RapidClustering;

internal sealed class SampledDistances
{
    private const int ItemsPerBlock = 64;

    private readonly float[] _values;
    private readonly int[] _sample;
    private readonly int[] _nearestItemCounts;
    private readonly int[] _itemsToDraw;

    public SampledDistances(int itemCount, int sampleSize)
    {
        ItemCount = itemCount;
        SampleWeights = new double[sampleSize];
        _values = new float[itemCount * sampleSize];
        _sample = new int[sampleSize];
        _nearestItemCounts = new int[sampleSize];
        _itemsToDraw = [.. Enumerable.Range(0, itemCount)];
    }

    public int ItemCount { get; }

    public int SampleSize => _sample.Length;

    public bool EveryItemIsSampled => SampleSize == ItemCount;

    public double[] SampleWeights { get; }

    public void MeasureNewSample<T>(ItemDistances<T> distances, T[] sampledItems, Random random, WorkerTeam team)
    {
        random.DrawToFront(_itemsToDraw, SampleSize).CopyTo(_sample);
        Array.Sort(_sample);
        Array.Clear(_nearestItemCounts);
        distances.CopyTo(sampledItems, _sample);
        team.ForEachBlock(ItemCount, ItemsPerBlock, (_, start, end) =>
        {
            for (var index = start; index < end; index++)
            {
                var item = distances[index];
                var itemValues = _values.AsSpan(index * SampleSize, SampleSize);
                for (var sampled = 0; sampled < itemValues.Length; sampled++)
                {
                    itemValues[sampled] =
                        (float)distances.Between(item, index, sampledItems[sampled], _sample[sampled]);
                }

                if (!EveryItemIsSampled)
                {
                    Interlocked.Increment(ref _nearestItemCounts[IndexExtensions.IndexOfSmallest<float>(itemValues)]);
                }
            }
        });

        for (var sampled = 0; sampled < SampleWeights.Length; sampled++)
        {
            SampleWeights[sampled] = EveryItemIsSampled ? 1 : _nearestItemCounts[sampled];
        }
    }

    public ReadOnlySpan<float> From(int item) => _values.AsSpan(item * SampleSize, SampleSize);

    public int FindMostCentralItem(double[] weightedTotals, WorkerTeam team)
    {
        team.ForEachBlock(ItemCount, ItemsPerBlock, (_, start, end) =>
        {
            for (var item = start; item < end; item++)
            {
                weightedTotals[item] = SumWeightedDistances(item);
            }
        });

        return weightedTotals.IndexOfSmallest();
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
