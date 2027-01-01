namespace RapidClustering;

/// <summary>
/// Finds the groups of items that are close to each other, without choosing how many, and leaves the other items out.
/// </summary>
public static class Hdbscan
{
    private const int SmallestClusterSize = 2;

    /// <summary>
    /// Groups vectors with the Euclidean distance. This is faster than passing a distance function.
    /// </summary>
    /// <param name="vectors">The vectors to group. They must have the same length and only finite values.</param>
    /// <param name="minClusterSize">The smallest number of vectors that make a cluster, at least 2.</param>
    /// <param name="options">The options of the run, or <see langword="null"/> for the default ones.</param>
    /// <returns>The number of clusters and the cluster of each vector.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="vectors"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="minClusterSize"/> is less than 2, or an option is not valid for these vectors.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// A vector is <see langword="null"/>, the vectors do not have the same length, or a value is not finite.
    /// </exception>
    public static HdbscanResult Cluster(
        IReadOnlyList<float[]> vectors,
        int minClusterSize,
        HdbscanOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(vectors);
        return Cluster(EuclideanDistances.Create(vectors), minClusterSize, options ?? new HdbscanOptions());
    }

    /// <summary>
    /// Groups items with a distance function. <see cref="VectorDistance"/> has fast distances for vectors.
    /// </summary>
    /// <typeparam name="T">The type of the items. It can be any type.</typeparam>
    /// <param name="items">The items to group.</param>
    /// <param name="minClusterSize">The smallest number of items that make a cluster, at least 2.</param>
    /// <param name="distance">
    /// The distance between two items. It must be symmetric and between 0 and <see cref="float.MaxValue"/>.
    /// It does not have to respect the triangle inequality.
    /// </param>
    /// <param name="options">The options of the run, or <see langword="null"/> for the default ones.</param>
    /// <returns>The number of clusters and the cluster of each item.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="items"/> or <paramref name="distance"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="minClusterSize"/> is less than 2, or an option is not valid for these items.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="distance"/> returned a value that is negative, not a number or more than
    /// <see cref="float.MaxValue"/>.
    /// </exception>
    public static HdbscanResult Cluster<T>(
        IReadOnlyList<T> items,
        int minClusterSize,
        Func<T, T, double> distance,
        HdbscanOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(distance);
        return Cluster(new CustomDistances<T>(items, distance), minClusterSize, options ?? new HdbscanOptions());
    }

    private static HdbscanResult Cluster<TDistances>(TDistances distances, int minClusterSize, HdbscanOptions options)
        where TDistances : struct, IIndexedDistances
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(minClusterSize, SmallestClusterSize);
        var workerCount = WorkerTeam.ChooseSize(options.MaxDegreeOfParallelism, distances.ItemCount);
        ThrowIfInvalidMinSamples(options.MinSamples, distances.ItemCount);
        if (distances.ItemCount < minClusterSize)
        {
            return ClusterSelection.LeaveEveryItemOut(distances.ItemCount);
        }

        using var team = new WorkerTeam(workerCount);
        var coreDistances = CoreDistances.Measure(distances, options.MinSamples ?? minClusterSize, team);
        var spanningTree = SpanningTree.Connect(distances, coreDistances, team);
        var hierarchy = MergeHierarchy.Build(spanningTree);
        return ClusterSelection.SelectMostStable(CondensedTree.Build(hierarchy, minClusterSize));
    }

    private static void ThrowIfInvalidMinSamples(int? minSamples, int itemCount)
    {
        if (minSamples < 1 || minSamples > itemCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(HdbscanOptions.MinSamples),
                minSamples,
                $"The minimum number of samples must be between 1 and the number of items ({itemCount}).");
        }
    }
}
