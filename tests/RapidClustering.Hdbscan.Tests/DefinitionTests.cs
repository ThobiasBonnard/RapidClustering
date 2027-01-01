using Xunit;

namespace RapidClustering.Tests;

public class DefinitionTests
{
    public static TheoryData<int> Seeds => [.. Enumerable.Range(0, 40)];

    [Theory]
    [MemberData(nameof(Seeds))]
    public void FollowsTheDefinitionOnVectors(int seed)
    {
        var (size, samples) = PickSettings(seed);
        var vectors = RandomVectors.Create(seed, 150, 2 + (seed % 9), 6);

        var result = Hdbscan.Cluster(vectors, size, new HdbscanOptions { MinSamples = samples });

        Assert.Equal(HdbscanDefinition.Cluster(vectors, size, samples, Distances.Euclidean), result.Assignments);
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void FollowsTheDefinitionWhenManyDistancesAreEqual(int seed)
    {
        var (size, samples) = PickSettings(seed);
        var vectors = RandomVectors.CreateOnGrid(seed, 150, 2, 5);

        var result = Hdbscan.Cluster(
            vectors, size, Distances.Manhattan, new HdbscanOptions { MinSamples = samples });

        Assert.Equal(HdbscanDefinition.Cluster(vectors, size, samples, Distances.Manhattan), result.Assignments);
    }

    [Fact]
    public void FollowsTheDefinitionWithVerySmallClusters()
    {
        for (var seed = 100; seed < 400; seed++)
        {
            var (size, samples) = (2 + (seed % 2), 1 + (seed % 3));
            var vectors = RandomVectors.Create(seed, 80, 2, 4);

            var result = Hdbscan.Cluster(vectors, size, new HdbscanOptions { MinSamples = samples });

            Assert.Equal(HdbscanDefinition.Cluster(vectors, size, samples, Distances.Euclidean), result.Assignments);
        }
    }

    private static (int MinClusterSize, int MinSamples) PickSettings(int seed) =>
        (2 + (seed % 11), 1 + (seed % 7));
}
