using Xunit;

namespace RapidClustering.Tests;

public class ParallelismTests
{
    public static TheoryData<int> ThreadCounts => [2, 3, 8, 1000, -1];

    [Theory]
    [MemberData(nameof(ThreadCounts))]
    public void TheNumberOfThreadsDoesNotChangeTheResult(int threads)
    {
        var vectors = RandomVectors.Create(5, 3000, 4, 12);

        AssertSameResult(degree => Hdbscan.Cluster(vectors, 15, Options(degree, 5)), threads);
    }

    [Theory]
    [MemberData(nameof(ThreadCounts))]
    public void TheNumberOfThreadsDoesNotChangeTheResultWhenManyDistancesAreEqual(int threads)
    {
        var vectors = RandomVectors.CreateOnGrid(6, 2000, 2, 10);

        AssertSameResult(degree => Hdbscan.Cluster(vectors, 10, Distances.Manhattan, Options(degree, 4)), threads);
    }

    [Fact]
    public void AnExceptionInTheDistanceReachesTheCaller()
    {
        var items = Enumerable.Range(0, 1000).ToArray();

        Assert.Throws<InvalidOperationException>(() => Hdbscan.Cluster(
            items,
            5,
            (a, b) => a == 900 ? throw new InvalidOperationException() : Math.Abs(a - b),
            Options(4, 5)));
    }

    private static HdbscanOptions Options(int threads, int minSamples) =>
        new() { MaxDegreeOfParallelism = threads, MinSamples = minSamples };

    private static void AssertSameResult(Func<int, HdbscanResult> cluster, int threads)
    {
        var expected = cluster(1);
        var actual = cluster(threads);

        Assert.True(expected.ClusterCount > 1);
        Assert.Equal(expected.Assignments, actual.Assignments);
        Assert.Equal(expected.OutlierScores, actual.OutlierScores);
    }
}
