namespace RapidClustering;

internal sealed class SampledDistances
{
    private readonly float[] _values;

    private SampledDistances(float[] values, int itemCount, int sampleSize)
    {
        _values = values;
        ItemCount = itemCount;
        SampleSize = sampleSize;
        SampleWeights = sampleSize == itemCount ? WeighEqually() : WeighByNumberOfNearestItems();
    }

    public int ItemCount { get; }

    public int SampleSize { get; }

    public double[] SampleWeights { get; }

    public static SampledDistances Measure<T>(ItemDistances<T> distances, int[] sample)
    {
        var values = new float[distances.ItemCount * sample.Length];
        var position = 0;
        for (var item = 0; item < distances.ItemCount; item++)
        {
            foreach (var sampledItem in sample)
            {
                values[position++] = (float)distances.Between(item, sampledItem);
            }
        }

        return new SampledDistances(values, distances.ItemCount, sample.Length);
    }

    public ReadOnlySpan<float> From(int item) => _values.AsSpan(item * SampleSize, SampleSize);

    public int FindMostCentralItem()
    {
        var weightedTotals = new double[ItemCount];
        for (var item = 0; item < ItemCount; item++)
        {
            var distances = From(item);
            for (var sampled = 0; sampled < distances.Length; sampled++)
            {
                weightedTotals[item] += SampleWeights[sampled] * distances[sampled];
            }
        }

        return weightedTotals.IndexOfSmallest();
    }

    private double[] WeighEqually()
    {
        var weights = new double[SampleSize];
        Array.Fill(weights, 1);
        return weights;
    }

    private double[] WeighByNumberOfNearestItems()
    {
        var weights = new double[SampleSize];
        for (var item = 0; item < ItemCount; item++)
        {
            weights[From(item).IndexOfSmallest()]++;
        }

        return weights;
    }
}
