using System.Runtime.CompilerServices;

namespace RapidClustering;

internal static class SampleSizing
{
    private const int SampledItemsPerLogUnit = 100;
    private const int SmallestUsefulSampleWithoutClusters = 40;
    private const int SmallestUsefulSamplePerCluster = 2;

    public static int Choose<T>(int itemCount, int clusterCount, KMedoidsOptions options)
    {
        ThrowIfSmallerThanClusterCount(options.SampleSize, clusterCount);

        var wantedSize = options.SampleSize ?? Math.Max(clusterCount, GrowWithLogarithm(itemCount, clusterCount));
        var sampleSize = Math.Min(wantedSize, itemCount);
        if (options.MemoryBudgetInBytes is { } budget)
        {
            var memoryUse = new MemoryUse(itemCount, clusterCount, Unsafe.SizeOf<T>());
            sampleSize = ShrinkToBudget(sampleSize, budget, memoryUse);
        }

        ThrowIfMatrixIsTooLarge(itemCount, sampleSize);
        return sampleSize;
    }

    private static int GrowWithLogarithm(int itemCount, int clusterCount) =>
        (int)Math.Ceiling(SampledItemsPerLogUnit * Math.Log((double)clusterCount * itemCount));

    private static int ShrinkToBudget(int sampleSize, long budget, MemoryUse memoryUse)
    {
        var smallestUsefulSize = (int)Math.Min(
            sampleSize,
            SmallestUsefulSampleWithoutClusters + ((long)SmallestUsefulSamplePerCluster * memoryUse.ClusterCount));
        var smallestBudget = memoryUse.WithSampleOf(smallestUsefulSize);
        if (budget < smallestBudget)
        {
            throw new ArgumentOutOfRangeException(
                nameof(KMedoidsOptions.MemoryBudgetInBytes),
                budget,
                $"{memoryUse.ItemCount} items and {memoryUse.ClusterCount} clusters need a budget of at least " +
                $"{smallestBudget} bytes.");
        }

        return (int)Math.Min(sampleSize, memoryUse.LargestSampleWithin(budget));
    }

    private static void ThrowIfSmallerThanClusterCount(int? requestedSize, int clusterCount)
    {
        if (requestedSize < clusterCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(KMedoidsOptions.SampleSize),
                requestedSize,
                $"The sample size must be at least the number of clusters ({clusterCount}).");
        }
    }

    private static void ThrowIfMatrixIsTooLarge(int itemCount, int sampleSize)
    {
        if ((long)itemCount * sampleSize > Array.MaxLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(KMedoidsOptions.SampleSize),
                sampleSize,
                $"{itemCount} items and a sample of {sampleSize} need more than {Array.MaxLength} distances. " +
                $"Set {nameof(KMedoidsOptions.SampleSize)} to {Array.MaxLength / itemCount} or less.");
        }
    }
}
