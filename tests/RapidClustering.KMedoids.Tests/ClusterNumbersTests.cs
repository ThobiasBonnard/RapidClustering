using Xunit;

namespace RapidClustering.Tests;

public class ClusterNumbersTests
{
    public static TheoryData<int> Seeds => [.. Enumerable.Range(0, 20)];

    [Theory]
    [MemberData(nameof(Seeds))]
    public void FollowTheOrderOfTheItems(int seed)
    {
        var random = new Random(seed);
        var numbers = Enumerable.Range(0, 2000).Select(_ => random.NextDouble()).ToArray();

        var result = KMedoids.Cluster(numbers, 12, Gap, new KMedoidsOptions { Seed = seed, SampleSize = 100 });

        Assert.Equal(Enumerable.Range(0, 12), result.Assignments.Distinct());
        Assert.All(result.Medoids.Index(), medoid => Assert.Equal(medoid.Index, result.Assignments[medoid.Item]));
        Assert.All(numbers.Index(), number => Assert.Equal(
            result.Medoids.Min(medoid => Gap(number.Item, numbers[medoid])),
            Gap(number.Item, numbers[result.Medoids[result.Assignments[number.Index]]])));
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void DoNotDependOnTheSeedWhenTheMedoidsAreTheSame(int seed)
    {
        float[] halfway = [5, 3];
        float[][] points =
        [
            [11, 0], [0, 0], [1, 0], [-1, 0], [0, 1], [0, -1], halfway, [10, 0], [9, 0], [10, 1], [10, -1],
        ];

        var result = KMedoids.Cluster(points, 2, new KMedoidsOptions { Seed = seed, Attempts = 10 });

        Assert.Equal([7, 1], result.Medoids);
        Assert.Equal([0, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0], result.Assignments);
        Assert.Same(result.Clusters[1], result.FindCluster(halfway));
    }

    private static double Gap(double a, double b) => Math.Abs(a - b);
}
