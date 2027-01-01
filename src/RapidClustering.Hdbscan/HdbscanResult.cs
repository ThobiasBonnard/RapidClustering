namespace RapidClustering;

/// <summary>
/// The clusters found by <see cref="Hdbscan"/>.
/// </summary>
public sealed class HdbscanResult
{
    /// <summary>
    /// The value of <see cref="Assignments"/> for the items that are in no cluster.
    /// </summary>
    public const int Noise = -1;

    internal HdbscanResult(int[] assignments, int clusterCount)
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
