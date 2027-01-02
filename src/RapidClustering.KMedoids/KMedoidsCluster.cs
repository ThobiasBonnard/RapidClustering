namespace RapidClustering;

/// <summary>
/// A cluster found by <see cref="KMedoids"/>.
/// </summary>
/// <typeparam name="T">The type of the items.</typeparam>
public sealed class KMedoidsCluster<T>
{
    internal KMedoidsCluster(T medoid, T[] items)
    {
        Medoid = medoid;
        Items = Array.AsReadOnly(items);
    }

    /// <summary>
    /// The item that represents the cluster.
    /// </summary>
    public T Medoid { get; }

    /// <summary>
    /// The items of the cluster, including its medoid, in their original order.
    /// </summary>
    public IReadOnlyList<T> Items { get; }
}
