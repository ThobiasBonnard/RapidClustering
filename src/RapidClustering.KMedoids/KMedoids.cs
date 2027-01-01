namespace RapidClustering;

public static class KMedoids
{
    public static KMedoidsResult Cluster<T>(
        IReadOnlyList<T> items,
        int clusterCount,
        Func<T, T, double> distance,
        KMedoidsOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(distance);
        options ??= new KMedoidsOptions();
        ThrowIfInvalidClusterCount(clusterCount, items.Count);
        ThrowIfInvalidMaxPasses(options.MaxPasses);

        var random = new Random(options.Seed);
        var itemDistances = new ItemDistances<T>(items, distance);
        var sampleSize = SampleSizing.Choose(items.Count, clusterCount, options.SampleSize);
        var sample = random.DrawDistinctIndices(items.Count, sampleSize);
        var sampledDistances = SampledDistances.Measure(itemDistances, sample);
        var medoids = FindMedoids(sampledDistances, clusterCount, options.MaxPasses, random);

        return AssignToNearestMedoid(itemDistances, medoids);
    }

    private static int[] FindMedoids(SampledDistances distances, int clusterCount, int maxPasses, Random random)
    {
        if (clusterCount == 1)
        {
            return [distances.FindMostCentralItem()];
        }

        var initialMedoids = random.DrawDistinctIndices(distances.ItemCount, clusterCount);
        return new SwapSearch(distances, initialMedoids).SwapWhileItHelps(maxPasses);
    }

    private static KMedoidsResult AssignToNearestMedoid<T>(ItemDistances<T> distances, int[] medoids)
    {
        var assignments = new int[distances.ItemCount];
        var distancesToMedoids = new double[medoids.Length];
        var totalDistance = 0.0;
        for (var item = 0; item < assignments.Length; item++)
        {
            for (var cluster = 0; cluster < medoids.Length; cluster++)
            {
                distancesToMedoids[cluster] = distances.Between(item, medoids[cluster]);
            }

            var nearestCluster = distancesToMedoids.IndexOfSmallest();
            assignments[item] = nearestCluster;
            totalDistance += distancesToMedoids[nearestCluster];
        }

        return new KMedoidsResult(medoids, assignments, totalDistance);
    }

    private static void ThrowIfInvalidClusterCount(int clusterCount, int itemCount)
    {
        if (clusterCount < 1 || clusterCount > itemCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(clusterCount),
                clusterCount,
                $"The number of clusters must be between 1 and the number of items ({itemCount}).");
        }
    }

    private static void ThrowIfInvalidMaxPasses(int maxPasses)
    {
        if (maxPasses < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(KMedoidsOptions.MaxPasses), maxPasses, "The maximum number of passes must be at least 1.");
        }
    }
}
