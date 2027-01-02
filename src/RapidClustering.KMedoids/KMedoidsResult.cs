namespace RapidClustering;

/// <summary>
/// The clusters found by <see cref="KMedoids"/>, as the number of the cluster of each item.
/// </summary>
public abstract class KMedoidsResult
{
    private protected KMedoidsResult(
        int[] medoids,
        int[] assignments,
        double totalDistance,
        double medoidSilhouette)
    {
        Medoids = Array.AsReadOnly(medoids);
        Assignments = Array.AsReadOnly(assignments);
        TotalDistance = totalDistance;
        MedoidSilhouette = medoidSilhouette;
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

    /// <summary>
    /// How well the clusters are separated, from 0 to 1. Compare it between results to choose the number of clusters.
    /// </summary>
    /// <remarks>
    /// It is the average of 1 - a / b, where a is the distance between an item and its medoid, and b the distance to
    /// the second nearest medoid. It is 0 when there is only one cluster.
    /// </remarks>
    public double MedoidSilhouette { get; }
}

/// <summary>
/// The clusters found by <see cref="KMedoids"/>, with their items.
/// </summary>
/// <typeparam name="T">The type of the items.</typeparam>
public sealed class KMedoidsResult<T> : KMedoidsResult
{
    internal KMedoidsResult(
        IReadOnlyList<T> items,
        int[] medoids,
        int[] assignments,
        double totalDistance,
        double medoidSilhouette)
        : base(medoids, assignments, totalDistance, medoidSilhouette)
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
