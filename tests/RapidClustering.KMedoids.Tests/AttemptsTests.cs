using Xunit;

namespace RapidClustering.Tests;

public class AttemptsTests
{
    private static readonly double[][] Points = RandomPoints(700);

    [Theory]
    [InlineData(700)]
    [InlineData(60)]
    public void KeepsTheBestAttempt(int sampleSize)
    {
        var improved = 0;
        for (var seed = 0; seed < 10; seed++)
        {
            var one = TotalOf(attempts: 1, seed);
            var three = TotalOf(attempts: 3, seed);
            var nine = TotalOf(attempts: 9, seed);

            Assert.True(three <= one);
            Assert.True(nine <= three);
            improved += nine < one ? 1 : 0;
        }

        Assert.True(improved >= 5);

        double TotalOf(int attempts, int seed) => KMedoids.Cluster(
            Points, 9, new KMedoidsOptions { Attempts = attempts, Seed = seed, SampleSize = sampleSize }).TotalDistance;
    }

    [Theory]
    [InlineData(1, 1, 200, (200 * 200) + (200 * 3))]
    [InlineData(7, 1, 200, (200 * 200) + (200 * 3))]
    [InlineData(1, 1, 50, (200 * 50) + (200 * 3))]
    [InlineData(7, 1, 50, 7 * ((200 * 50) + (200 * 3)))]
    [InlineData(7, 3, 50, 7 * ((200 * 50) + (200 * 3)))]
    public void ComputesDistancesAgainOnlyForANewSample(int attempts, int degree, int sampleSize, int expectedCalls)
    {
        var calls = 0;
        var options = new KMedoidsOptions
        {
            Attempts = attempts,
            SampleSize = sampleSize,
            MaxDegreeOfParallelism = degree,
        };

        KMedoids.Cluster(
            Points[..200],
            3,
            (a, b) =>
            {
                Interlocked.Increment(ref calls);
                return Distance(a, b);
            },
            options);

        Assert.Equal(expectedCalls, calls);
    }

    [Theory]
    [InlineData(700)]
    [InlineData(60)]
    public void DoesNotDependOnTheNumberOfThreads(int sampleSize)
    {
        var expected = Cluster(degree: 1);

        foreach (var degree in new[] { 2, 5, -1 })
        {
            var result = Cluster(degree);

            Assert.Equal(expected.Medoids, result.Medoids);
            Assert.Equal(expected.Assignments, result.Assignments);
            Assert.Equal(expected.TotalDistance, result.TotalDistance);
            Assert.Equal(expected.MedoidSilhouette, result.MedoidSilhouette);
        }

        KMedoidsResult Cluster(int degree) => KMedoids.Cluster(
            Points,
            9,
            new KMedoidsOptions { Attempts = 6, SampleSize = sampleSize, MaxDegreeOfParallelism = degree });
    }

    [Theory]
    [InlineData(1_000, 5, 1_000, 5_000_000)]
    [InlineData(2_000, 20, null, 4_000_000)]
    [InlineData(5_000, 1, null, 4_000_000)]
    public void UsesNoMoreMemoryForMoreAttempts(int itemCount, int clusterCount, int? sampleSize, long budget)
    {
        var points = RandomPoints(itemCount);
        var options = new KMedoidsOptions { Attempts = 12, SampleSize = sampleSize, MemoryBudgetInBytes = budget };
        KMedoids.Cluster(points, clusterCount, Distance, options);

        var before = GC.GetAllocatedBytesForCurrentThread();
        KMedoids.Cluster(points, clusterCount, Distance, options);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.InRange(allocated, budget * 0.75, budget);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void RejectsFewerThanOneAttempt(int attempts) =>
        Assert.Throws<ArgumentOutOfRangeException>(
            "Attempts", () => KMedoids.Cluster(Points, 3, new KMedoidsOptions { Attempts = attempts }));

    private static double[][] RandomPoints(int count)
    {
        var random = new Random(8);
        return [.. Enumerable.Range(0, count).Select(_ => new[] { random.NextDouble(), random.NextDouble() })];
    }

    private static double Distance(double[] a, double[] b) =>
        Math.Sqrt(Math.Pow(a[0] - b[0], 2) + Math.Pow(a[1] - b[1], 2));
}
