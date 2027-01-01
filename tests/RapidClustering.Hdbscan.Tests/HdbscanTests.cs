using Xunit;

namespace RapidClustering.Tests;

public class HdbscanTests
{
    private const int Noise = HdbscanResult.Noise;

    private static readonly double[] TwoGroupsAndAnOutlier = [50, 51, 52, 53, 1000, 10, 11, 12, 13];

    [Fact]
    public void FindsTheGroupsAndLeavesTheOutlierOut()
    {
        var result = Hdbscan.Cluster(TwoGroupsAndAnOutlier, 3, Gap);

        Assert.Equal(2, result.ClusterCount);
        Assert.Equal([0, 0, 0, 0, Noise, 1, 1, 1, 1], result.Assignments);
    }

    [Fact]
    public void FindsTheSameGroupsInVectors()
    {
        var vectors = TwoGroupsAndAnOutlier.Select(value => new[] { (float)value }).ToArray();

        var result = Hdbscan.Cluster(vectors, 3);

        Assert.Equal([0, 0, 0, 0, Noise, 1, 1, 1, 1], result.Assignments);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(31)]
    [InlineData(32)]
    [InlineData(33)]
    [InlineData(100)]
    public void FindsTheSameGroupsInVectorsAsWithADistanceFunction(int dimensions)
    {
        var vectors = RandomVectors.Create(8, 400, dimensions, 5);

        var fromVectors = Hdbscan.Cluster(vectors, 10);
        var fromFunction = Hdbscan.Cluster(vectors, 10, Distances.Euclidean);

        Assert.True(fromVectors.ClusterCount > 1);
        Assert.Equal(fromFunction.Assignments, fromVectors.Assignments);
    }

    [Fact]
    public void WorksWithTheDistancesOfCore()
    {
        var vectors = RandomVectors.Create(9, 400, 20, 5);

        var fromCore = Hdbscan.Cluster(vectors, 10, VectorDistance.Manhattan);
        var fromFunction = Hdbscan.Cluster(vectors, 10, Distances.Manhattan);

        Assert.True(fromCore.ClusterCount > 1);
        Assert.Equal(fromFunction.Assignments, fromCore.Assignments);
        Assert.Equal(
            Hdbscan.Cluster(vectors, 10).Assignments,
            Hdbscan.Cluster(vectors, 10, VectorDistance.Euclidean).Assignments);
    }

    [Fact]
    public void WorksWithoutTheTriangleInequality()
    {
        var result = Hdbscan.Cluster(TwoGroupsAndAnOutlier, 3, (a, b) => (a - b) * (a - b));

        Assert.Equal([0, 0, 0, 0, Noise, 1, 1, 1, 1], result.Assignments);
    }

    [Fact]
    public void UsesTheMinimumClusterSizeAsTheDefaultMinimumNumberOfSamples()
    {
        var vectors = RandomVectors.Create(1, 400, 3, 5);

        var byDefault = Hdbscan.Cluster(vectors, 10);
        var explicitly = Hdbscan.Cluster(vectors, 10, new HdbscanOptions { MinSamples = 10 });

        Assert.Equal(explicitly.Assignments, byDefault.Assignments);
    }

    [Fact]
    public void MakesNoClusterSmallerThanTheMinimumSize()
    {
        var result = Hdbscan.Cluster(
            RandomVectors.Create(2, 500, 2, 8), 12, new HdbscanOptions { MinSamples = 2 });

        var sizes = result.Assignments.Where(cluster => cluster != Noise).CountBy(cluster => cluster).ToArray();
        Assert.Equal(result.ClusterCount, sizes.Length);
        Assert.All(sizes, size => Assert.True(size.Value >= 12));
    }

    [Fact]
    public void NumbersTheClustersInTheOrderOfTheItems()
    {
        var result = Hdbscan.Cluster(RandomVectors.Create(3, 500, 2, 8), 10);

        var firstSeen = result.Assignments.Where(cluster => cluster != Noise).Distinct();
        Assert.Equal(Enumerable.Range(0, result.ClusterCount), firstSeen);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void FindsTheSameGroupsWhateverTheOrderOfTheItems(int seed)
    {
        var vectors = RandomVectors.CreateOnGrid(7, 800, 2, 6);
        var order = Enumerable.Range(0, vectors.Length).ToArray();
        new Random(seed).Shuffle(order);

        var groups = FindGroups(vectors, item => item);
        var groupsAfterShuffle = FindGroups([.. order.Select(item => vectors[item])], position => order[position]);

        Assert.True(groups.Length > 1);
        Assert.Equal(groups, groupsAfterShuffle);

        static string[] FindGroups(float[][] vectors, Func<int, int> originalIndex)
        {
            var assignments = Hdbscan.Cluster(vectors, 8, new HdbscanOptions { MinSamples = 4 }).Assignments;
            return [.. Enumerable.Range(0, vectors.Length)
                .Where(position => assignments[position] != Noise)
                .GroupBy(position => assignments[position], originalIndex)
                .Select(group => string.Join(' ', group.Order()))
                .Order()];
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    public void LeavesEveryItemOutWhenThereAreTooFew(int itemCount)
    {
        var result = Hdbscan.Cluster(new double[itemCount], 5, Gap);

        Assert.Equal(0, result.ClusterCount);
        Assert.Equal(Enumerable.Repeat(Noise, itemCount), result.Assignments);
    }

    [Fact]
    public void LeavesEveryItemOutWhenTheyAreAllEqual()
    {
        var result = Hdbscan.Cluster(new double[30], 5, Gap);

        Assert.Equal(0, result.ClusterCount);
        Assert.All(result.Assignments, cluster => Assert.Equal(Noise, cluster));
    }

    [Fact]
    public void FindsGroupsOfEqualItems()
    {
        double[] items = [1, 1, 1, 1, 7, 7, 7, 7, 400];

        var result = Hdbscan.Cluster(items, 3, Gap);

        Assert.Equal([0, 0, 0, 0, 1, 1, 1, 1, Noise], result.Assignments);
    }

    [Fact]
    public void AcceptsVectorsWhoseDistanceIsTooLargeForAFloat()
    {
        float[][] vectors = [[-3e38f], [-3e38f], [-3e38f], [3e38f], [3e38f], [3e38f]];

        var result = Hdbscan.Cluster(vectors, 2);

        Assert.Equal([0, 0, 0, 1, 1, 1], result.Assignments);
    }

    [Fact]
    public void DoesNotChangeTheItems()
    {
        var vectors = RandomVectors.Create(4, 200, 3, 4);
        var copy = vectors.Select(vector => vector.ToArray()).ToArray();

        Hdbscan.Cluster(vectors, 5);

        Assert.Equal(copy, vectors);
    }

    private static double Gap(double a, double b) => Math.Abs(a - b);
}
