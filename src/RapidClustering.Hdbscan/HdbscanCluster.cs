namespace RapidClustering;

/// <summary>
/// A cluster found by <see cref="Hdbscan"/>.
/// </summary>
/// <typeparam name="T">The type of the items.</typeparam>
public sealed class HdbscanCluster<T>
{
    internal HdbscanCluster(T[] items) => Items = Array.AsReadOnly(items);

    /// <summary>
    /// The items of the cluster, in their original order.
    /// </summary>
    public IReadOnlyList<T> Items { get; }
}
