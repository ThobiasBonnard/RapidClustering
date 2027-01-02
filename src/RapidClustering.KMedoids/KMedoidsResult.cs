namespace RapidClustering;

/// <summary>
/// The clusters found by <see cref="KMedoids"/>, as the number of the cluster of each item.
/// </summary>
public abstract class KMedoidsResult
{
    private protected KMedoidsResult(int[] medoids, int[] assignments, double totalDistance)
    {
        Medoids = Array.AsReadOnly(medoids);
        Assignments = Array.AsReadOnly(assignments);
        TotalDistance = totalDistance;
    }

    /// <summary>
    /// For each cluster, the index of the item that represents it.
    /// </summary>
    public IReadOnlyList<int> Medoids { get; }

    /// <summary>
    /// For each item, the index of its cluster in <see cref="Medoids"/>.
    /// </summary>
    public IReadOnlyList<int> Assignments { get; }

    /// <summary>
    /// The sum of the distances between each item and its medoid.
    /// </summary>
    public double TotalDistance { get; }
}

/// <summary>
/// The clusters found by <see cref="KMedoids"/>, with their items.
/// </summary>
/// <typeparam name="T">The type of the items.</typeparam>
public sealed class KMedoidsResult<T> : KMedoidsResult
{
    internal KMedoidsResult(IReadOnlyList<T> items, int[] medoids, int[] assignments, double totalDistance)
        : base(medoids, assignments, totalDistance)
    {
        var groups = items.SplitByGroup(assignments, 0, medoids.Length);
        var clusters = new KMedoidsCluster<T>[medoids.Length];
        for (var cluster = 0; cluster < clusters.Length; cluster++)
        {
            clusters[cluster] = new KMedoidsCluster<T>(items[medoids[cluster]], groups[cluster]);
        }

        Clusters = Array.AsReadOnly(clusters);
    }

    /// <summary>
    /// The clusters, in the same order as <see cref="KMedoidsResult.Medoids"/>.
    /// </summary>
    public IReadOnlyList<KMedoidsCluster<T>> Clusters { get; }
}
