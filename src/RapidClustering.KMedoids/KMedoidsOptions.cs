namespace RapidClustering;

/// <summary>
/// The options of <see cref="KMedoids"/>.
/// </summary>
public sealed class KMedoidsOptions
{
    /// <summary>
    /// Whether each feature is divided by its standard deviation, so that they all count the same. The default is
    /// <see langword="false"/>.
    /// </summary>
    /// <remarks>
    /// Use it when the features have different units, such as an age and an income. A feature with the same value for
    /// every item is ignored. It cannot be used with a distance function.
    /// </remarks>
    public bool ScaleFeatures { get; init; }

    /// <summary>
    /// The seed of the random draws. The default is 0.
    /// </summary>
    /// <remarks>
    /// The same items, options and seed give the same result on the same .NET version.
    /// </remarks>
    public int Seed { get; init; }

    /// <summary>
    /// The number of items that every item is compared to, at least the number of clusters.
    /// The default, <see langword="null"/>, is 100 × ln(clusters × items).
    /// </summary>
    /// <remarks>
    /// A larger sample is more accurate, but takes more time and memory. When the sample is as large as the
    /// data set, every item is used and nothing is estimated.
    /// </remarks>
    public int? SampleSize { get; init; }

    /// <summary>
    /// The maximum number of bytes that a run may allocate. The default, <see langword="null"/>, sets no limit.
    /// </summary>
    /// <remarks>
    /// The sample shrinks to fit in the budget. The budget does not cover the items, which are first copied if they are
    /// not in a list, the stacks of the threads, or what your functions allocate. If it is too small, the exception
    /// gives the smallest budget that works.
    /// </remarks>
    public long? MemoryBudgetInBytes { get; init; }

    /// <summary>
    /// The number of times that the search is run with other random draws, at least 1. The result with the smallest
    /// total distance is kept. The default is 1.
    /// </summary>
    /// <remarks>
    /// Every attempt draws a new sample, so the time is proportional to the number of attempts. When the sample is as
    /// large as the data set, the distances are computed only once.
    /// </remarks>
    public int Attempts { get; init; } = 1;

    /// <summary>
    /// The maximum number of times that the search goes through all items in an attempt, at least 1. The default is
    /// 100.
    /// </summary>
    public int MaxPasses { get; init; } = 100;

    /// <summary>
    /// The maximum number of threads that a run uses. The default is 1, and -1 uses every processor.
    /// </summary>
    /// <remarks>
    /// With more than 1, the distance function is called from several threads at once, so it must support that.
    /// The result does not depend on this option. A run uses at most one thread for every 64 items, and 256 threads.
    /// </remarks>
    public int MaxDegreeOfParallelism { get; init; } = 1;
}
