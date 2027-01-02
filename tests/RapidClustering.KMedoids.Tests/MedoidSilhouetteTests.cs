using Xunit;

namespace RapidClustering.Tests;

public class MedoidSilhouetteTests
{
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(10)]
    [InlineData(300)]
    public void FollowsTheDefinition(int clusterCount)
    {
        var random = new Random(clusterCount);
        double[] numbers = [.. Enumerable.Range(0, 300).Select(_ => 100 * random.NextDouble())];

        var result = KMedoids.Cluster(numbers, clusterCount, Gap);

        var expected = numbers.Average(number =>
        {
            var distances = result.Clusters.Select(cluster => Gap(number, cluster.Medoid)).Order().ToArray();
            return distances[0] == 0 ? 1 : 1 - (distances[0] / distances[1]);
        });
        Assert.Equal(expected, result.MedoidSilhouette, 12);
    }

    [Fact]
    public void IsZeroWithOneCluster() =>
        Assert.Equal(0, KMedoids.Cluster([1.0, 2.0, 3.0], 1, Gap).MedoidSilhouette);

    [Fact]
    public void IsOneWhenEveryItemIsEqualToAMedoid()
    {
        Assert.Equal(1, KMedoids.Cluster([1.0, 1.0, 9.0, 9.0], 2, Gap).MedoidSilhouette);
        Assert.Equal(1, KMedoids.Cluster([5.0, 5.0, 5.0, 5.0], 3, Gap).MedoidSilhouette);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(8)]
    public void IsTheLargestForTheRealNumberOfGroups(int groupCount)
    {
        var random = new Random(2);
        var points = Enumerable.Range(0, 400)
            .Select(item => 2 * Math.PI * (item % groupCount) / groupCount)
            .Select(angle => new[] { Math.Cos(angle), Math.Sin(angle) })
            .Select(center => Array.ConvertAll(center, value => value + (0.2 * random.NextDouble())))
            .ToArray();

        var best = Enumerable.Range(2, 11)
            .Select(count => KMedoids.Cluster(points, count, new KMedoidsOptions { Attempts = 10 }))
            .MaxBy(result => result.MedoidSilhouette)!;

        Assert.Equal(groupCount, best.Clusters.Count);
    }

    private static double Gap(double a, double b) => Math.Abs(a - b);
}
