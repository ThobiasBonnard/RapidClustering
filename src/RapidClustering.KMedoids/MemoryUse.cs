namespace RapidClustering;

internal readonly record struct MemoryUse(int ItemCount, int ClusterCount)
{
    private const long BytesForObjectHeaders = 2048;
    private const long BytesPerDistance = sizeof(float);
    private const long BytesPerItemToDraw = 2 * sizeof(int);
    private const long BytesPerItemToRank = sizeof(double);
    private const long BytesPerItemToMarkMedoids = sizeof(bool);
    private const long BytesPerItemToAssign = sizeof(int);
    private const long BytesPerSampledItemToDraw = sizeof(int);
    private const long BytesPerSampledItemToWeigh = sizeof(double);
    private const long BytesPerSampledItemToTrackNearest = sizeof(int) + (2 * sizeof(float));
    private const long BytesPerClusterToDraw = sizeof(int);
    private const long BytesPerClusterToCompareSwaps = 2 * sizeof(double);
    private const long BytesPerClusterToAssign = sizeof(double);

    private long BytesWithoutSample =>
        BytesForObjectHeaders
        + (ItemCount * (BytesPerItemToDraw + BytesPerItemToRank + BytesPerItemToMarkMedoids + BytesPerItemToAssign))
        + (ClusterCount * (BytesPerClusterToDraw + BytesPerClusterToCompareSwaps + BytesPerClusterToAssign));

    private long BytesPerSampledItem =>
        (ItemCount * BytesPerDistance)
        + BytesPerSampledItemToDraw
        + BytesPerSampledItemToWeigh
        + BytesPerSampledItemToTrackNearest;

    public long WithSampleOf(int sampleSize) => BytesWithoutSample + (sampleSize * BytesPerSampledItem);

    public long LargestSampleWithin(long budgetInBytes) =>
        Math.Max(0, budgetInBytes - BytesWithoutSample) / BytesPerSampledItem;
}
