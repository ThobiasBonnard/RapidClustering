using System.Collections.Concurrent;
using Xunit;

namespace RapidClustering.Tests;

public class ParallelismTests
{
    private const int ItemCount = 3_000;

    private static float[][] RandomVectors(int seed)
    {
        var random = new Random(seed);
        return [.. Enumerable.Range(0, ItemCount).Select(_ => new[] { random.NextSingle(), random.NextSingle() })];
    }

    [Theory]
    [InlineData(1, null)]
    [InlineData(2, 40)]
    [InlineData(8, 200)]
    [InlineData(8, ItemCount)]
    [InlineData(60, null)]
    public void GivesTheSameResultWhateverTheDegreeOfParallelism(int clusterCount, int? sampleSize)
    {
        for (var seed = 0; seed < 3; seed++)
        {
            var vectors = RandomVectors(seed);
            KMedoidsResult Cluster(int degree) => KMedoids.Cluster(
                vectors,
                clusterCount,
                VectorDistance.Euclidean,
                new KMedoidsOptions { Seed = seed, SampleSize = sampleSize, MaxDegreeOfParallelism = degree });

            var sequential = Cluster(1);
            foreach (var degree in new[] { 2, 3, 8, 32, -1 })
            {
                var parallel = Cluster(degree);

                Assert.Equal(sequential.Medoids, parallel.Medoids);
                Assert.Equal(sequential.Assignments, parallel.Assignments);
                Assert.Equal(sequential.TotalDistance, parallel.TotalDistance);
            }
        }
    }

    [Theory]
    [InlineData(1, 2_000_000)]
    [InlineData(20, 2_000_000)]
    [InlineData(200, 8_000_000)]
    public void ComparesToTheSameSampleWithABudgetWhateverTheDegreeOfParallelism(int clusterCount, long budget)
    {
        var vectors = RandomVectors(seed: 1);
        long CountDistances(int degree)
        {
            var count = 0L;
            KMedoids.Cluster(
                vectors,
                clusterCount,
                (a, b) =>
                {
                    Interlocked.Increment(ref count);
                    return VectorDistance.Euclidean(a, b);
                },
                new KMedoidsOptions { MemoryBudgetInBytes = budget, MaxDegreeOfParallelism = degree });
            return count;
        }

        var sequential = CountDistances(1);

        Assert.Equal(sequential, CountDistances(8));
        Assert.Equal(sequential, CountDistances(-1));
    }

    [Fact]
    public void StaysOnTheCallingThreadByDefault()
    {
        var threads = new ConcurrentDictionary<int, bool>();

        KMedoids.Cluster(
            RandomVectors(seed: 1),
            3,
            (a, b) =>
            {
                threads.TryAdd(Environment.CurrentManagedThreadId, true);
                return VectorDistance.Euclidean(a, b);
            });

        Assert.Equal([Environment.CurrentManagedThreadId], threads.Keys);
    }

    [Fact]
    public void UsesSeveralThreadsButNoMoreThanAllowed()
    {
        var threads = new ConcurrentDictionary<int, bool>();

        KMedoids.Cluster(
            RandomVectors(seed: 1),
            3,
            (a, b) =>
            {
                threads.TryAdd(Environment.CurrentManagedThreadId, true);
                SpinWait.SpinUntil(() => threads.Count > 1, TimeSpan.FromSeconds(10));
                return VectorDistance.Euclidean(a, b);
            },
            new KMedoidsOptions { MaxDegreeOfParallelism = 4 });

        Assert.InRange(threads.Count, 2, 4);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public void LetsTheExceptionsOfTheDistanceThrough(int degree)
    {
        var options = new KMedoidsOptions { MaxDegreeOfParallelism = degree };

        var exception = Assert.Throws<InvalidOperationException>(() => KMedoids.Cluster(
            RandomVectors(seed: 1), 3, (_, _) => throw new InvalidOperationException("Broken distance."), options));
        Assert.Equal("Broken distance.", exception.Message);

        var invalid = Assert.Throws<ArgumentException>(() => KMedoids.Cluster(
            RandomVectors(seed: 1), 3, (_, _) => double.NaN, options));
        Assert.Contains("The distance between items", invalid.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void RejectsAnInvalidDegreeOfParallelism(int degree)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => KMedoids.Cluster(
            RandomVectors(seed: 1),
            3,
            VectorDistance.Euclidean,
            new KMedoidsOptions { MaxDegreeOfParallelism = degree }));
    }

    [Fact]
    public void AcceptsAnUnlimitedDegreeOfParallelism()
    {
        float[][] vectors = [.. Enumerable.Range(0, 100_000).Select(value => new float[] { value % 2 })];

        var result = KMedoids.Cluster(
            vectors,
            2,
            VectorDistance.Manhattan,
            new KMedoidsOptions { SampleSize = 50, MaxDegreeOfParallelism = int.MaxValue });

        Assert.Equal(0, result.TotalDistance);
    }

    [Fact]
    public void AcceptsMoreThreadsThanItems()
    {
        float[][] vectors = [[0], [1], [10]];

        var result = KMedoids.Cluster(
            vectors, 2, VectorDistance.Manhattan, new KMedoidsOptions { MaxDegreeOfParallelism = 64 });

        Assert.Equal(1, result.TotalDistance);
    }
}
