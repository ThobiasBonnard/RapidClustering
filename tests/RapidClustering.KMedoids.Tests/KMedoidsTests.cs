using Xunit;

namespace RapidClustering.Tests;

public class KMedoidsTests
{
    private readonly record struct Point(double X, double Y);

    private static double Euclidean(Point a, Point b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));

    private static Point[] RandomPoints(int count, int seed)
    {
        var random = new Random(seed);
        return [.. Enumerable.Range(0, count).Select(_ => new Point(random.NextDouble(), random.NextDouble()))];
    }

    private static Point[] EvenlySpacedGroups(int count, int groups, int seed)
    {
        var noise = RandomPoints(count, seed);
        return [.. noise.Select((point, i) => new Point((10 * (i % groups)) + point.X, point.Y))];
    }

    private static double TotalDistance(Point[] points, IReadOnlyList<int> medoids) =>
        points.Sum(point => medoids.Min(medoid => Euclidean(point, points[medoid])));

    [Fact]
    public void WorksWithTheDistancesOfCore()
    {
        float[][] vectors = [[0, 0], [0, 1], [1, 0], [50, 50], [50, 51], [51, 50]];

        var result = KMedoids.Cluster(vectors, 2, VectorDistance.Euclidean);

        Assert.Equal(4, result.TotalDistance);
        Assert.Equal([0, 3], result.Medoids.Order());
    }

    [Theory]
    [InlineData(null)]
    [InlineData(20)]
    public void FindsSeparatedGroups(int? sampleSize)
    {
        var points = EvenlySpacedGroups(count: 200, groups: 4, seed: 1);

        var result = KMedoids.Cluster(points, 4, Euclidean, new KMedoidsOptions { SampleSize = sampleSize });

        for (var i = 0; i < points.Length; i++)
        {
            Assert.Equal(i % 4, result.Medoids[result.Assignments[i]] % 4);
        }
    }

    [Fact]
    public void AcceptsAnyItemTypeAndDistance()
    {
        string[] words = ["a", "bb", "cc", "dddddddd", "eeeeeeeee", "fffffffff"];

        var result = KMedoids.Cluster(words, 2, (a, b) => Math.Abs(a.Length - b.Length));

        Assert.Equal(2, result.TotalDistance);
        Assert.Equal(result.Assignments[0], result.Assignments[2]);
        Assert.Equal(result.Assignments[3], result.Assignments[5]);
        Assert.NotEqual(result.Assignments[0], result.Assignments[3]);
    }

    [Fact]
    public void AssignsEveryItemToItsNearestMedoid()
    {
        var points = RandomPoints(count: 500, seed: 2);

        var result = KMedoids.Cluster(points, 7, Euclidean, new KMedoidsOptions { SampleSize = 60 });

        Assert.Equal(7, result.Medoids.Distinct().Count());
        Assert.Equal(points.Length, result.Assignments.Count);
        for (var i = 0; i < points.Length; i++)
        {
            var assigned = Euclidean(points[i], points[result.Medoids[result.Assignments[i]]]);
            Assert.Equal(result.Medoids.Min(medoid => Euclidean(points[i], points[medoid])), assigned);
        }

        Assert.Equal(TotalDistance(points, result.Medoids), result.TotalDistance, precision: 9);
    }

    [Fact]
    public void ComputesOnlyTheDistancesToTheSampleAndToTheMedoids()
    {
        var points = RandomPoints(count: 1000, seed: 3);
        var calls = 0;

        KMedoids.Cluster(
            points,
            5,
            (a, b) =>
            {
                calls++;
                return Euclidean(a, b);
            },
            new KMedoidsOptions { SampleSize = 50 });

        Assert.InRange(calls, 1, (1000 * 50) + (1000 * 5));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(42)]
    public void GivesTheSameResultForTheSameSeed(int seed)
    {
        var points = RandomPoints(count: 400, seed: 4);
        var options = new KMedoidsOptions { Seed = seed, SampleSize = 40 };

        var first = KMedoids.Cluster(points, 6, Euclidean, options);
        var second = KMedoids.Cluster(points, 6, Euclidean, options);

        Assert.Equal(first.Medoids, second.Medoids);
        Assert.Equal(first.Assignments, second.Assignments);
        Assert.Equal(first.TotalDistance, second.TotalDistance);
    }

    [Fact]
    public void UsesEveryItemWhenTheSampleIsLargerThanTheData()
    {
        var points = RandomPoints(count: 80, seed: 5);

        var exact = KMedoids.Cluster(points, 4, Euclidean, new KMedoidsOptions { SampleSize = 80 });
        var larger = KMedoids.Cluster(points, 4, Euclidean, new KMedoidsOptions { SampleSize = 1000 });

        Assert.Equal(exact.Medoids, larger.Medoids);
        Assert.Equal(exact.TotalDistance, larger.TotalDistance);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(12)]
    public void StopsWhenNoSwapImprovesTheFullData(int clusterCount)
    {
        var points = RandomPoints(count: 60, seed: 6);

        var result = KMedoids.Cluster(points, clusterCount, Euclidean);

        for (var cluster = 0; cluster < clusterCount; cluster++)
        {
            for (var candidate = 0; candidate < points.Length; candidate++)
            {
                var swapped = result.Medoids.ToArray();
                swapped[cluster] = candidate;
                Assert.True(TotalDistance(points, swapped) >= result.TotalDistance - 1e-5);
            }
        }
    }

    [Fact]
    public void MatchesAnExhaustiveSearchOnSmallData()
    {
        var points = EvenlySpacedGroups(count: 24, groups: 3, seed: 7);
        var best = double.PositiveInfinity;
        for (var a = 0; a < points.Length; a++)
        {
            for (var b = a + 1; b < points.Length; b++)
            {
                for (var c = b + 1; c < points.Length; c++)
                {
                    best = Math.Min(best, TotalDistance(points, [a, b, c]));
                }
            }
        }

        for (var seed = 0; seed < 10; seed++)
        {
            var result = KMedoids.Cluster(points, 3, Euclidean, new KMedoidsOptions { Seed = seed });

            Assert.Equal(best, result.TotalDistance, precision: 5);
        }
    }

    [Fact]
    public void StaysCloseToTheFullSearchWithASample()
    {
        var points = RandomPoints(count: 2000, seed: 8);

        var full = KMedoids.Cluster(points, 10, Euclidean, new KMedoidsOptions { SampleSize = points.Length });
        var sampled = KMedoids.Cluster(points, 10, Euclidean, new KMedoidsOptions { SampleSize = 400 });

        Assert.InRange(sampled.TotalDistance, 0, full.TotalDistance * 1.05);
    }

    [Fact]
    public void FindsTheBestSingleMedoid()
    {
        var points = RandomPoints(count: 100, seed: 9);

        var result = KMedoids.Cluster(points, 1, Euclidean);

        var best = Enumerable.Range(0, points.Length).Min(i => TotalDistance(points, [i]));
        Assert.Equal(best, result.TotalDistance, precision: 5);
        Assert.All(result.Assignments, cluster => Assert.Equal(0, cluster));
    }

    [Fact]
    public void MakesEveryItemAMedoidWhenThereAreAsManyClustersAsItems()
    {
        var points = RandomPoints(count: 10, seed: 10);

        var result = KMedoids.Cluster(points, 10, Euclidean);

        Assert.Equal(0, result.TotalDistance);
        Assert.Equal(Enumerable.Range(0, 10), result.Medoids.Order());
    }

    [Fact]
    public void HandlesIdenticalItems()
    {
        var points = new Point[20];

        var result = KMedoids.Cluster(points, 3, Euclidean);

        Assert.Equal(0, result.TotalDistance);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(6)]
    public void RejectsAnInvalidNumberOfClusters(int clusterCount)
    {
        var points = RandomPoints(count: 5, seed: 11);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => KMedoids.Cluster(points, clusterCount, Euclidean));

        Assert.Contains("between 1 and the number of items (5)", exception.Message);
    }

    [Theory]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.MaxValue)]
    public void RejectsAnInvalidDistance(double invalid)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => KMedoids.Cluster([1, 2, 3], 2, (a, b) => a == b ? 0 : invalid));

        Assert.Contains("The distance between items", exception.Message);
    }

    [Fact]
    public void RejectsInvalidOptions()
    {
        var points = RandomPoints(count: 50, seed: 12);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => KMedoids.Cluster(points, 5, Euclidean, new KMedoidsOptions { SampleSize = 4 }));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => KMedoids.Cluster(points, 5, Euclidean, new KMedoidsOptions { MaxPasses = 0 }));
    }

    [Fact]
    public void RejectsAMatrixTooLargeForAnArrayBeforeComputingDistances()
    {
        var items = new int[100_000];

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => KMedoids.Cluster(
            items,
            2,
            (_, _) => throw new InvalidOperationException("No distance should be computed."),
            new KMedoidsOptions { SampleSize = items.Length }));

        Assert.Contains("SampleSize", exception.Message);
    }
}
