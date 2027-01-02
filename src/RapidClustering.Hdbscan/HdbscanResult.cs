namespace RapidClustering;

/// <summary>
/// The clusters found by <see cref="Hdbscan"/>, as the number of the cluster of each item.
/// </summary>
public abstract class HdbscanResult
{
    /// <summary>
    /// The value of <see cref="Assignments"/> for the items that are in no cluster.
    /// </summary>
    public const int Noise = -1;

    private protected HdbscanResult(int[] assignments, int clusterCount)
    {
        Assignments = Array.AsReadOnly(assignments);
        ClusterCount = clusterCount;
    }

    /// <summary>
    /// For each item, the number of its cluster, from 0 to <see cref="ClusterCount"/> - 1, or <see cref="Noise"/>.
    /// </summary>
    public IReadOnlyList<int> Assignments { get; }

    /// <summary>
    /// The number of clusters.
    /// </summary>
    public int ClusterCount { get; }
}

/// <summary>
/// The clusters found by <see cref="Hdbscan"/>, with their items.
/// </summary>
/// <typeparam name="T">The type of the items.</typeparam>
public sealed class HdbscanResult<T> : HdbscanResult
{
    internal HdbscanResult(IReadOnlyList<T> items, int[] assignments, int clusterCount)
        : base(assignments, clusterCount)
    {
        var groups = items.SplitByGroup(assignments, Noise, clusterCount + 1);
        Unclustered = Array.AsReadOnly(groups[0]);
        Clusters = Array.AsReadOnly(Array.ConvertAll(groups[1..], group => new HdbscanCluster<T>(group)));
    }

    /// <summary>
    /// The clusters. The position of a cluster is its number in <see cref="HdbscanResult.Assignments"/>.
    /// </summary>
    public IReadOnlyList<HdbscanCluster<T>> Clusters { get; }

    /// <summary>
    /// The items that are in no cluster, in their original order.
    /// </summary>
    public IReadOnlyList<T> Unclustered { get; }
}
