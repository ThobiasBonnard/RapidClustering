namespace RapidClustering;

/// <summary>
/// Groups items around real items of the data set, called medoids, with a memory use you control.
/// </summary>
public static class KMedoids
{
    private const int EveryProcessor = -1;
    private const int ItemsPerBlock = 64;

    /// <summary>
    /// Groups items into clusters, so that the sum of the distances between each item and its medoid is small.
    /// </summary>
    /// <remarks>
    /// Every item is compared to a random sample of the items, not to all of them.
    /// Set <see cref="KMedoidsOptions.SampleSize"/> to the number of items to compare them all.
    /// </remarks>
    /// <typeparam name="T">The type of the items. It can be any type.</typeparam>
    /// <param name="items">The items to group.</param>
    /// <param name="clusterCount">The number of clusters, between 1 and the number of items.</param>
    /// <param name="distance">
    /// The distance between two items. It must be symmetric and between 0 and <see cref="float.MaxValue"/>.
    /// It does not have to respect the triangle inequality.
    /// <see cref="VectorDistance"/> has fast distances for vectors.
    /// </param>
    /// <param name="options">The options of the run, or <see langword="null"/> for the default ones.</param>
    /// <returns>The medoids, the cluster of each item and the total distance.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="items"/> or <paramref name="distance"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="clusterCount"/> is less than 1 or more than the number of items, or an option is not valid
    /// for these items.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="distance"/> returned a value that is negative, not a number or more than
    /// <see cref="float.MaxValue"/>.
    /// </exception>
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
        var workerCount = CountWorkers(options.MaxDegreeOfParallelism, items.Count);

        var random = new Random(options.Seed);
        var itemDistances = new ItemDistances<T>(items, distance);
        var sampleSize = SampleSizing.Choose<T>(items.Count, clusterCount, options);
        var sample = random.DrawDistinctIndices(items.Count, sampleSize);
        Array.Sort(sample);
        using var team = new WorkerTeam(workerCount);
        var sampledDistances = SampledDistances.Measure(itemDistances, sample, team);
        var medoids = FindMedoids(sampledDistances, clusterCount, options.MaxPasses, random, team);

        return AssignToNearestMedoid(itemDistances, medoids, team);
    }

    private static int CountWorkers(int maxDegreeOfParallelism, int itemCount)
    {
        if (maxDegreeOfParallelism is < EveryProcessor or 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(KMedoidsOptions.MaxDegreeOfParallelism),
                maxDegreeOfParallelism,
                $"The maximum degree of parallelism must be at least 1, or {EveryProcessor} to use every processor.");
        }

        var allowed = maxDegreeOfParallelism == EveryProcessor ? Environment.ProcessorCount : maxDegreeOfParallelism;
        return Math.Min(allowed, WorkerTeam.LargestSizeFor(itemCount));
    }

    private static int[] FindMedoids(
        SampledDistances distances,
        int clusterCount,
        int maxPasses,
        Random random,
        WorkerTeam team)
    {
        if (clusterCount == 1)
        {
            return [distances.FindMostCentralItem(team)];
        }

        var initialMedoids = random.DrawDistinctIndices(distances.ItemCount, clusterCount);
        return new SwapSearch(distances, initialMedoids, team).SwapWhileItHelps(maxPasses);
    }

    private static KMedoidsResult AssignToNearestMedoid<T>(ItemDistances<T> distances, int[] medoids, WorkerTeam team)
    {
        var medoidItems = distances.Pick(medoids);
        var assignments = new int[distances.ItemCount];
        var blockTotals = new double[((distances.ItemCount - 1) / ItemsPerBlock) + 1];
        team.ForEachBlock(distances.ItemCount, ItemsPerBlock, (_, start, end) =>
        {
            var blockTotal = 0.0;
            for (var index = start; index < end; index++)
            {
                var item = distances[index];
                var nearestDistance = double.PositiveInfinity;
                for (var cluster = 0; cluster < medoids.Length; cluster++)
                {
                    var distance = distances.Between(item, index, medoidItems[cluster], medoids[cluster]);
                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        assignments[index] = cluster;
                    }
                }

                blockTotal += nearestDistance;
            }

            blockTotals[start / ItemsPerBlock] = blockTotal;
        });

        return new KMedoidsResult(medoids, assignments, blockTotals.Sum());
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
