namespace RapidClustering;

/// <summary>
/// The options of <see cref="Hdbscan"/>.
/// </summary>
public sealed class HdbscanOptions
{
    /// <summary>
    /// The number of items, including the item itself, that must be close to an item for it to be in a dense area.
    /// The default, <see langword="null"/>, is the minimum cluster size.
    /// </summary>
    /// <remarks>
    /// A larger number leaves more items out of the clusters.
    /// </remarks>
    public int? MinSamples { get; init; }

    /// <summary>
    /// The maximum number of threads that a run uses. The default is 1, and -1 uses every processor.
    /// </summary>
    /// <remarks>
    /// With more than 1, the distance function is called from several threads at once, so it must support that.
    /// The result does not depend on this option. A run uses at most one thread for every 64 items, and 256 threads.
    /// </remarks>
    public int MaxDegreeOfParallelism { get; init; } = 1;
}
