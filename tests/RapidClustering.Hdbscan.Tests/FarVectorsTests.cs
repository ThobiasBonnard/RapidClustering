using Xunit;

namespace RapidClustering.Tests;

public class FarVectorsTests
{
    private const int Noise = HdbscanResult.Noise;

    public static TheoryData<int, int, int, int> Settings => new()
    {
        { 65, 8, 2, 1 },
        { 1000, 8, 5, 5 },
        { 2500, 8, 25, 25 },
        { 2500, 8, 10, 1 },
        { 2500, 16, 5, 3 },
        { 2500, 64, 15, 10 },
    };

    [Theory]
    [MemberData(nameof(Settings))]
    public void SkippingFarVectorsDoesNotChangeTheGroups(int count, int dimensions, int size, int samples)
    {
        AssertSameAsWithoutSkipping(RandomVectors.Create(10, count, dimensions, 12), size, samples);
        AssertSameAsWithoutSkipping(RandomVectors.CreateOnGrid(11, count, dimensions, 12), size, samples);
    }

    [Fact]
    public void SkippingFarVectorsDoesNotChangeVerySmallGroups()
    {
        for (var seed = 0; seed < 150; seed++)
        {
            var vectors = RandomVectors.Create(seed, 400, 2, 1 + (seed % 20));

            AssertSameAsWithoutSkipping(vectors, 2 + (seed % 2), 1 + (seed % 3));
        }
    }

    [Fact]
    public void SkippingFarVectorsDoesNotChangeTheGroupsWhenTheyAreVeryFar()
    {
        var vectors = RandomVectors.Create(12, 1500, 8, 30)
            .Select(vector => vector.Select(value => value * value * value).ToArray())
            .ToArray();

        AssertSameAsWithoutSkipping(vectors, 5, 3);
    }

    [Fact]
    public void AcceptsManyVectorsWhoseDistanceIsTooLargeForAFloat()
    {
        var vectors = Enumerable.Range(0, 400).Select(item => new[] { item % 2 == 0 ? -3e38f : 3e38f }).ToArray();

        var result = Hdbscan.Cluster(vectors, 50);

        Assert.Equal(Enumerable.Range(0, 400).Select(item => item % 2), result.Assignments);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void LeavesEveryVectorOutWhenTheyAreAllEqual(int dimensions)
    {
        var vectors = Enumerable.Range(0, 300).Select(_ => new float[dimensions]).ToArray();

        var result = Hdbscan.Cluster(vectors, 10);

        Assert.All(result.Assignments, cluster => Assert.Equal(Noise, cluster));
    }

    private static void AssertSameAsWithoutSkipping(float[][] vectors, int size, int samples)
    {
        var options = new HdbscanOptions { MinSamples = samples };

        var withoutSkipping = Hdbscan.Cluster(vectors, size, VectorDistance.Euclidean, options);
        var withSkipping = Hdbscan.Cluster(vectors, size, options);

        Assert.True(withSkipping.ClusterCount > 1);
        Assert.Equal(withoutSkipping.Assignments, withSkipping.Assignments);
    }
}
