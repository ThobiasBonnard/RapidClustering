namespace RapidClustering;

internal readonly record struct MemoryUse(
    int ItemCount,
    int ClusterCount,
    int BytesPerComparedItem,
    int BytesPerGroupedItem,
    long BytesAlreadyAllocated,
    int Attempts)
{
    private const long BytesForObjectHeaders = 2560;
    private const long BytesPerAttempt = 1024;
    private const long BytesPerWorker = 384;
    private const long BytesPerDistance = sizeof(float);
    private const long BytesPerItemToDraw = 2 * sizeof(int);
    private const long BytesPerItemToRank = sizeof(double);
    private const long BytesPerItemToMarkMedoids = sizeof(bool);
    private const long BytesPerItemToAssign = 2 * sizeof(int);
    private const long BytesPerItemToSumByBlock = sizeof(byte);
    private const long BytesPerSampledItemToDraw = sizeof(int);
    private const long BytesPerSampledItemToWeigh = sizeof(double) + sizeof(int);
    private const long BytesPerSampledItemToTrackNearest = sizeof(int) + (2 * sizeof(float));
    private const long BytesPerClusterToHoldMedoids = 5 * sizeof(int);
    private const long BytesPerClusterToNumber = sizeof(int);
    private const long BytesPerClusterToCostRemoval = sizeof(double);
    private const long BytesPerClusterToGroupItems = 112;
    private const long BytesPerClusterAndWorkerToCompareSwaps = sizeof(double);

    private long BytesPerItem =>
        BytesPerItemToDraw
        + BytesPerItemToRank
        + BytesPerItemToMarkMedoids
        + BytesPerItemToAssign
        + BytesPerItemToSumByBlock
        + BytesPerGroupedItem;

    private long BytesWithoutSample =>
        BytesForObjectHeaders
        + BytesAlreadyAllocated
        + (Attempts * BytesPerAttempt)
        + (WorkerTeam.LargestSizeFor(ItemCount) * BytesPerWorkerWithBuffer)
        + (ItemCount * BytesPerItem)
        + (ClusterCount * BytesPerCluster);

    private long BytesPerCluster =>
        BytesPerClusterToHoldMedoids
        + BytesPerClusterToNumber
        + BytesPerClusterToCostRemoval
        + BytesPerClusterToGroupItems
        + (3 * BytesPerComparedItem)
        + BytesPerGroupedItem;

    private long BytesPerWorkerWithBuffer => BytesPerWorker + (ClusterCount * BytesPerClusterAndWorkerToCompareSwaps);

    private long BytesPerSampledItem =>
        (ItemCount * BytesPerDistance)
        + BytesPerComparedItem
        + BytesPerSampledItemToDraw
        + BytesPerSampledItemToWeigh
        + BytesPerSampledItemToTrackNearest;

    public long WithSampleOf(int sampleSize) => BytesWithoutSample + (sampleSize * BytesPerSampledItem);

    public long LargestSampleWithin(long budgetInBytes) =>
        Math.Max(0, budgetInBytes - BytesWithoutSample) / BytesPerSampledItem;
}
