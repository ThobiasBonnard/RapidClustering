namespace RapidClustering;

public sealed class KMedoidsOptions
{
    public int Seed { get; init; }

    public int? SampleSize { get; init; }

    public int MaxPasses { get; init; } = 100;
}
