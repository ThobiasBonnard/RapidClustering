namespace RapidClustering;

/// <summary>
/// The clusters found by <see cref="Hdbscan"/>, as the number of the cluster and the outlier score of each item.
/// </summary>
public abstract class HdbscanResult
{
    /// <summary>
    /// The value of <see cref="Assignments"/> for the items that are in no cluster.
    /// </summary>
    public const int Noise = -1;

    private protected HdbscanResult(int[] assignments, int clusterCount, double[] outlierScores)
    {
        Assignments = Array.AsReadOnly(assignments);
        ClusterCount = clusterCount;
        OutlierScores = Array.AsReadOnly(outlierScores);
    }

    /// <summary>
    /// For each item, the number of its cluster, from 0 to <see cref="ClusterCount"/> - 1, or <see cref="Noise"/>.
    /// </summary>
    public IReadOnlyList<int> Assignments { get; }

    /// <summary>
    /// The number of clusters.
    /// </summary>
    public int ClusterCount { get; }

    /// <summary>
    /// For each item, how unusual it is compared with the items around it, from 0 to 1. The score is 0 in the densest
    /// part of a group, and close to 1 for an item that is far from the group next to it. Every score is 0 when there
    /// are fewer items than the minimum cluster size.
    /// </summary>
    public IReadOnlyList<double> OutlierScores { get; }
}

/// <summary>
/// The clusters found by <see cref="Hdbscan"/>, with their items.
/// </summary>
/// <typeparam name="T">The type of the items.</typeparam>
public sealed class HdbscanResult<T> : HdbscanResult
{
    internal HdbscanResult(IReadOnlyList<T> items, int[] assignments, int clusterCount, double[] outlierScores)
        : base(assignments, clusterCount, outlierScores)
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
