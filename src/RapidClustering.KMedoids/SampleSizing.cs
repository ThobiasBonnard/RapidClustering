namespace RapidClustering;

internal static class SampleSizing
{
    private const int SampledItemsPerLogUnit = 100;

    public static int Choose(int itemCount, int clusterCount, int? requestedSize)
    {
        if (requestedSize < clusterCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(KMedoidsOptions.SampleSize),
                requestedSize,
                $"The sample size must be at least the number of clusters ({clusterCount}).");
        }

        var wantedSize = requestedSize ?? Math.Max(clusterCount, GrowWithLogarithm(itemCount, clusterCount));
        var sampleSize = Math.Min(wantedSize, itemCount);
        ThrowIfMatrixIsTooLarge(itemCount, sampleSize);
        return sampleSize;
    }

    private static int GrowWithLogarithm(int itemCount, int clusterCount) =>
        (int)Math.Ceiling(SampledItemsPerLogUnit * Math.Log((double)clusterCount * itemCount));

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
