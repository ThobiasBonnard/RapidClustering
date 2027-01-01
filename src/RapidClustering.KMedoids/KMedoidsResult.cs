namespace RapidClustering;

/// <summary>
/// The clusters found by <see cref="KMedoids.Cluster{T}"/>.
/// </summary>
public sealed class KMedoidsResult
{
    internal KMedoidsResult(int[] medoids, int[] assignments, double totalDistance)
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
