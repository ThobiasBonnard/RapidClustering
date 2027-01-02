using System.Numerics;
using System.Runtime.CompilerServices;

namespace RapidClustering;

/// <summary>
/// Groups items around real items of the data set, called medoids, with a memory use you control.
/// </summary>
public static class KMedoids
{
    private const int ItemsPerBlock = 64;

    /// <summary>
    /// Groups items with the Euclidean distance between their features.
    /// </summary>
    /// <remarks>
    /// Every item is compared to a random sample of the items, not to all of them.
    /// Set <see cref="KMedoidsOptions.SampleSize"/> to the number of items to compare them all.
    /// </remarks>
    /// <typeparam name="T">The type of the items. It can be any type.</typeparam>
    /// <param name="items">The items to group.</param>
    /// <param name="clusterCount">The number of clusters, between 1 and the number of items.</param>
    /// <param name="features">
    /// The numbers that describe an item, such as <c>item => [item.Width, item.Height]</c>. Every item must have the
    /// same number of values.
    /// </param>
    /// <param name="options">The options of the run, or <see langword="null"/> for the default ones.</param>
    /// <returns>The clusters, the medoid of each one and the total distance.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="items"/> or <paramref name="features"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="clusterCount"/> is less than 1 or more than the number of items, or an option is not valid
    /// for these items.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="features"/> returned <see langword="null"/>, a different number of values for two items, or
    /// a value that is not finite or is too large for a <see cref="float"/>.
    /// </exception>
    public static KMedoidsResult<T> Cluster<T>(
        IEnumerable<T> items,
        int clusterCount,
        Func<T, double[]> features,
        KMedoidsOptions? options = null) =>
        Cluster<T, double>(items, clusterCount, features, options);

    /// <summary>
    /// Groups items with the Euclidean distance between their vectors.
    /// </summary>
    /// <remarks>
    /// Every item is compared to a random sample of the items, not to all of them.
    /// Set <see cref="KMedoidsOptions.SampleSize"/> to the number of items to compare them all.
    /// </remarks>
    /// <typeparam name="T">The type of the items. It can be any type.</typeparam>
    /// <typeparam name="TNumber">The type of the numbers.</typeparam>
    /// <param name="items">The items to group.</param>
    /// <param name="clusterCount">The number of clusters, between 1 and the number of items.</param>
    /// <param name="features">
    /// The vector of an item, such as <c>item => item.Embedding</c>. Every vector must have the same length.
    /// </param>
    /// <param name="options">The options of the run, or <see langword="null"/> for the default ones.</param>
    /// <returns>The clusters, the medoid of each one and the total distance.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="items"/> or <paramref name="features"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="clusterCount"/> is less than 1 or more than the number of items, or an option is not valid
    /// for these items.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="features"/> returned <see langword="null"/>, a different number of values for two items, or
    /// a value that is not finite or is too large for a <see cref="float"/>.
    /// </exception>
    public static KMedoidsResult<T> Cluster<T, TNumber>(
        IEnumerable<T> items,
        int clusterCount,
        Func<T, TNumber[]> features,
        KMedoidsOptions? options = null)
        where TNumber : INumber<TNumber>
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(features);
        options ??= new KMedoidsOptions();
        var itemList = items.ToReadOnlyList();
        return Run(itemList, ItemVectors.Measure(itemList, features, options.ScaleFeatures), clusterCount, options);
    }

    /// <summary>
    /// Groups vectors with the Euclidean distance.
    /// </summary>
    /// <remarks>
    /// Every item is compared to a random sample of the items, not to all of them.
    /// Set <see cref="KMedoidsOptions.SampleSize"/> to the number of items to compare them all.
    /// </remarks>
    /// <typeparam name="TNumber">The type of the numbers. <see cref="float"/> uses the least memory.</typeparam>
    /// <param name="vectors">The vectors to group. They must have the same length.</param>
    /// <param name="clusterCount">The number of clusters, between 1 and the number of vectors.</param>
    /// <param name="options">The options of the run, or <see langword="null"/> for the default ones.</param>
    /// <returns>The clusters, the medoid of each one and the total distance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="vectors"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="clusterCount"/> is less than 1 or more than the number of vectors, or an option is not valid
    /// for these vectors.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// A vector is <see langword="null"/>, the vectors do not have the same length, or a value is not finite or is
    /// too large for a <see cref="float"/>.
    /// </exception>
    public static KMedoidsResult<TNumber[]> Cluster<TNumber>(
        IEnumerable<TNumber[]> vectors,
        int clusterCount,
        KMedoidsOptions? options = null)
        where TNumber : INumber<TNumber>
    {
        ArgumentNullException.ThrowIfNull(vectors);
        options ??= new KMedoidsOptions();
        var vectorList = vectors.ToReadOnlyList();
        var converted = ItemVectors.Convert(vectorList, options.ScaleFeatures, nameof(vectors));
        return Run(vectorList, converted, clusterCount, options);
    }

    /// <summary>
    /// Groups items with a distance function.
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
    /// <returns>The clusters, the medoid of each one and the total distance.</returns>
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
    public static KMedoidsResult<T> Cluster<T>(
        IEnumerable<T> items,
        int clusterCount,
        Func<T, T, double> distance,
        KMedoidsOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(distance);
        options ??= new KMedoidsOptions();
        ItemVectors.ThrowIfScaledWithoutFeatures(options.ScaleFeatures);
        var itemList = items.ToReadOnlyList();
        return Run(itemList, itemList, distance, clusterCount, options, 0);
    }

    private static KMedoidsResult<T> Run<T>(
        IReadOnlyList<T> items,
        ItemVectors vectors,
        int clusterCount,
        KMedoidsOptions options) =>
        Run(items, vectors.Values, EuclideanUpToLargestFloat, clusterCount, options, vectors.AllocatedBytes);

    private static KMedoidsResult<T> Run<T, TCompared>(
        IReadOnlyList<T> items,
        IReadOnlyList<TCompared> comparedItems,
        Func<TCompared, TCompared, double> distance,
        int clusterCount,
        KMedoidsOptions options,
        long allocatedBytes)
    {
        ThrowIfInvalidClusterCount(clusterCount, items.Count);
        ThrowIfInvalidMaxPasses(options.MaxPasses);
        var workerCount = WorkerTeam.ChooseSize(options.MaxDegreeOfParallelism, items.Count);
        var memoryUse = new MemoryUse(
            items.Count, clusterCount, Unsafe.SizeOf<TCompared>(), Unsafe.SizeOf<T>(), allocatedBytes);

        var random = new Random(options.Seed);
        var itemDistances = new ItemDistances<TCompared>(comparedItems, distance);
        var sampleSize = SampleSizing.Choose(memoryUse, options);
        var sample = random.DrawDistinctIndices(items.Count, sampleSize);
        Array.Sort(sample);
        using var team = new WorkerTeam(workerCount);
        var sampledDistances = SampledDistances.Measure(itemDistances, sample, team);
        var medoids = FindMedoids(sampledDistances, clusterCount, options.MaxPasses, random, team);
        var (assignments, totalDistance) = AssignToNearestMedoid(itemDistances, medoids, team);

        return new KMedoidsResult<T>(items, medoids, assignments, totalDistance);
    }

    private static double EuclideanUpToLargestFloat(float[] a, float[] b) =>
        Math.Min(float.MaxValue, VectorDistance.Euclidean(a, b));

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

    private static (int[] Assignments, double TotalDistance) AssignToNearestMedoid<T>(
        ItemDistances<T> distances,
        int[] medoids,
        WorkerTeam team)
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
                    if (distance < nearestDistance || (distance == nearestDistance && medoids[cluster] == index))
                    {
                        nearestDistance = distance;
                        assignments[index] = cluster;
                    }
                }

                blockTotal += nearestDistance;
            }

            blockTotals[start / ItemsPerBlock] = blockTotal;
        });

        return (assignments, blockTotals.Sum());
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
