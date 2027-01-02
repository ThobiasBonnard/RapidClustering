using System.Numerics;

namespace RapidClustering;

/// <summary>
/// Finds the groups of items that are close to each other, without choosing how many, and leaves the other items out.
/// </summary>
public static class Hdbscan
{
    private const int SmallestClusterSize = 2;

    /// <summary>
    /// Groups items with the Euclidean distance between their features.
    /// </summary>
    /// <typeparam name="T">The type of the items. It can be any type.</typeparam>
    /// <param name="items">The items to group.</param>
    /// <param name="minClusterSize">The smallest number of items that make a cluster, at least 2.</param>
    /// <param name="features">
    /// The numbers that describe an item, such as <c>item => [item.Width, item.Height]</c>. Every item must have the
    /// same number of values.
    /// </param>
    /// <param name="options">The options of the run, or <see langword="null"/> for the default ones.</param>
    /// <returns>The clusters, and the items that are in no cluster.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="items"/> or <paramref name="features"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="minClusterSize"/> is less than 2, or an option is not valid for these items.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="features"/> returned <see langword="null"/>, a different number of values for two items, or
    /// a value that is not finite or is too large for a <see cref="float"/>.
    /// </exception>
    public static HdbscanResult<T> Cluster<T>(
        IEnumerable<T> items,
        int minClusterSize,
        Func<T, double[]> features,
        HdbscanOptions? options = null) =>
        Cluster<T, double>(items, minClusterSize, features, options);

    /// <summary>
    /// Groups items with the Euclidean distance between their vectors.
    /// </summary>
    /// <typeparam name="T">The type of the items. It can be any type.</typeparam>
    /// <typeparam name="TNumber">The type of the numbers.</typeparam>
    /// <param name="items">The items to group.</param>
    /// <param name="minClusterSize">The smallest number of items that make a cluster, at least 2.</param>
    /// <param name="features">
    /// The vector of an item, such as <c>item => item.Embedding</c>. Every vector must have the same length.
    /// </param>
    /// <param name="options">The options of the run, or <see langword="null"/> for the default ones.</param>
    /// <returns>The clusters, and the items that are in no cluster.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="items"/> or <paramref name="features"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="minClusterSize"/> is less than 2, or an option is not valid for these items.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="features"/> returned <see langword="null"/>, a different number of values for two items, or
    /// a value that is not finite or is too large for a <see cref="float"/>.
    /// </exception>
    public static HdbscanResult<T> Cluster<T, TNumber>(
        IEnumerable<T> items,
        int minClusterSize,
        Func<T, TNumber[]> features,
        HdbscanOptions? options = null)
        where TNumber : INumber<TNumber>
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(features);
        options ??= new HdbscanOptions();
        var itemList = items.ToReadOnlyList();
        return Run(itemList, ItemVectors.Measure(itemList, features, options.ScaleFeatures), minClusterSize, options);
    }

    /// <summary>
    /// Groups vectors with the Euclidean distance.
    /// </summary>
    /// <typeparam name="TNumber">The type of the numbers. <see cref="float"/> uses the least memory.</typeparam>
    /// <param name="vectors">The vectors to group. They must have the same length.</param>
    /// <param name="minClusterSize">The smallest number of vectors that make a cluster, at least 2.</param>
    /// <param name="options">The options of the run, or <see langword="null"/> for the default ones.</param>
    /// <returns>The clusters, and the vectors that are in no cluster.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="vectors"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="minClusterSize"/> is less than 2, or an option is not valid for these vectors.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// A vector is <see langword="null"/>, the vectors do not have the same length, or a value is not finite or is
    /// too large for a <see cref="float"/>.
    /// </exception>
    public static HdbscanResult<TNumber[]> Cluster<TNumber>(
        IEnumerable<TNumber[]> vectors,
        int minClusterSize,
        HdbscanOptions? options = null)
        where TNumber : INumber<TNumber>
    {
        ArgumentNullException.ThrowIfNull(vectors);
        options ??= new HdbscanOptions();
        var vectorList = vectors.ToReadOnlyList();
        var converted = ItemVectors.Convert(vectorList, options.ScaleFeatures, nameof(vectors));
        return Run(vectorList, converted, minClusterSize, options);
    }

    /// <summary>
    /// Groups items with a distance function. It is slower than the Euclidean distance between features.
    /// </summary>
    /// <typeparam name="T">The type of the items. It can be any type.</typeparam>
    /// <param name="items">The items to group.</param>
    /// <param name="minClusterSize">The smallest number of items that make a cluster, at least 2.</param>
    /// <param name="distance">
    /// The distance between two items. It must be symmetric and between 0 and <see cref="float.MaxValue"/>.
    /// It does not have to respect the triangle inequality.
    /// <see cref="VectorDistance"/> has fast distances for vectors.
    /// </param>
    /// <param name="options">The options of the run, or <see langword="null"/> for the default ones.</param>
    /// <returns>The clusters, and the items that are in no cluster.</returns>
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
    public static HdbscanResult<T> Cluster<T>(
        IEnumerable<T> items,
        int minClusterSize,
        Func<T, T, double> distance,
        HdbscanOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(distance);
        options ??= new HdbscanOptions();
        ItemVectors.ThrowIfScaledWithoutFeatures(options.ScaleFeatures);
        var itemList = items.ToReadOnlyList();
        return Run(itemList, new CustomDistances<T>(itemList, distance), minClusterSize, options);
    }

    private static HdbscanResult<T> Run<T>(
        IReadOnlyList<T> items,
        ItemVectors<T> vectors,
        int minClusterSize,
        HdbscanOptions options) =>
        Run(items, EuclideanDistances.Create(vectors.Values), minClusterSize, options);

    private static HdbscanResult<T> Run<T, TDistances>(
        IReadOnlyList<T> items,
        TDistances distances,
        int minClusterSize,
        HdbscanOptions options)
        where TDistances : struct, IIndexedDistances
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(minClusterSize, SmallestClusterSize);
        var workerCount = WorkerTeam.ChooseSize(options.MaxDegreeOfParallelism, distances.ItemCount);
        ThrowIfInvalidMinSamples(options.MinSamples, distances.ItemCount);
        if (distances.ItemCount < minClusterSize)
        {
            return LeaveEveryItemOut(items);
        }

        using var team = new WorkerTeam(workerCount);
        var coreDistances = CoreDistances.Measure(distances, options.MinSamples ?? minClusterSize, team);
        var spanningTree = SpanningTree.Connect(distances, coreDistances, team);
        var hierarchy = MergeHierarchy.Build(spanningTree);
        var tree = CondensedTree.Build(hierarchy, minClusterSize);
        var (assignments, clusterCount) = ClusterSelection.SelectMostStable(tree);
        return new HdbscanResult<T>(items, assignments, clusterCount, OutlierScores.Measure(tree));
    }

    private static HdbscanResult<T> LeaveEveryItemOut<T>(IReadOnlyList<T> items)
    {
        var assignments = new int[items.Count];
        Array.Fill(assignments, HdbscanResult.Noise);
        return new HdbscanResult<T>(items, assignments, clusterCount: 0, new double[items.Count]);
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
