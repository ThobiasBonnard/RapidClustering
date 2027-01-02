using Xunit;

namespace RapidClustering.Tests;

public class MemoryBudgetTests
{
    private const long Megabyte = 1_000_000;

    private static double AbsoluteDifference(double a, double b) => Math.Abs(a - b);

    private static double[] RandomNumbers(int count)
    {
        var random = new Random(1);
        return [.. Enumerable.Range(0, count).Select(_ => random.NextDouble())];
    }

    private static long MeasureAllocatedBytes(double[] items, int clusterCount, KMedoidsOptions options)
    {
        KMedoids.Cluster(items[..100], Math.Min(clusterCount, 100), AbsoluteDifference);

        var before = GC.GetAllocatedBytesForCurrentThread();
        KMedoids.Cluster(items, clusterCount, AbsoluteDifference, options);
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    private static int CountSampledItems(double[] items, int clusterCount, KMedoidsOptions options)
    {
        var calls = 0L;
        KMedoids.Cluster(
            items,
            clusterCount,
            (a, b) =>
            {
                calls++;
                return AbsoluteDifference(a, b);
            },
            options);
        return (int)((calls / items.Length) - clusterCount);
    }

    [Theory]
    [InlineData(1_000, 1, 400_000)]
    [InlineData(1_000, 5, 400_000)]
    [InlineData(5_000, 20, 2_000_000)]
    [InlineData(5_000, 500, 21_500_000)]
    [InlineData(20_000, 3, 30_000_000)]
    public void StaysWithinTheBudgetAndUsesMostOfIt(int itemCount, int clusterCount, long budget)
    {
        var options = new KMedoidsOptions { MemoryBudgetInBytes = budget };

        var allocated = MeasureAllocatedBytes(RandomNumbers(itemCount), clusterCount, options);

        Assert.InRange(allocated, budget * 0.9, budget);
    }

    [Theory]
    [InlineData(1_000, 5, 3, false, 600_000)]
    [InlineData(5_000, 20, 64, true, 6_000_000)]
    [InlineData(5_000, 500, 5, false, 24_000_000)]
    public void CountsTheVectorsMadeFromTheItems(int itemCount, int clusterCount, int length, bool scale, long budget)
    {
        var items = RandomNumbers(itemCount).Select(number => Enumerable.Repeat(number, length).ToArray()).ToArray();
        var options = new KMedoidsOptions { MemoryBudgetInBytes = budget, ScaleFeatures = scale };
        KMedoids.Cluster(items, clusterCount, item => item, options);

        var before = GC.GetAllocatedBytesForCurrentThread();
        KMedoids.Cluster(items, clusterCount, item => item, options);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.InRange(allocated, budget * 0.9, budget);
    }

    [Fact]
    public void ClustersOneHundredThousandItemsWithin256Megabytes()
    {
        var options = new KMedoidsOptions { MemoryBudgetInBytes = 256 * Megabyte };

        var allocated = MeasureAllocatedBytes(RandomNumbers(100_000), 20, options);

        Assert.InRange(allocated, 200 * Megabyte, 256 * Megabyte);
    }

    [Fact]
    public void KeepsTheDefaultSampleWhenTheBudgetIsLarge()
    {
        var items = RandomNumbers(3_000);

        var withoutBudget = CountSampledItems(items, 4, new KMedoidsOptions());
        var withBudget = CountSampledItems(items, 4, new KMedoidsOptions { MemoryBudgetInBytes = 1_000 * Megabyte });

        Assert.Equal(withoutBudget, withBudget);
    }

    [Fact]
    public void NeverSamplesMoreThanRequested()
    {
        var options = new KMedoidsOptions { SampleSize = 60, MemoryBudgetInBytes = 1_000 * Megabyte };

        Assert.Equal(60, CountSampledItems(RandomNumbers(3_000), 4, options));
    }

    [Fact]
    public void ShrinksTheRequestedSampleToTheBudget()
    {
        var options = new KMedoidsOptions { SampleSize = 1_000, MemoryBudgetInBytes = 2 * Megabyte };

        Assert.InRange(CountSampledItems(RandomNumbers(3_000), 4, options), 48, 166);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(100_000)]
    public void RejectsABudgetTooSmallBeforeComputingDistances(long budget)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => KMedoids.Cluster(
            RandomNumbers(1_000),
            5,
            (_, _) => throw new InvalidOperationException("No distance should be computed."),
            new KMedoidsOptions { MemoryBudgetInBytes = budget }));

        Assert.Contains("need a budget of at least", exception.Message);
    }

    [Fact]
    public void AcceptsTheSmallestBudgetGivenByTheError()
    {
        var items = RandomNumbers(1_000);
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => KMedoids.Cluster(
            items, 5, AbsoluteDifference, new KMedoidsOptions { MemoryBudgetInBytes = 1 }));
        var smallestBudget = long.Parse(exception.Message.Split("at least ")[1].Split(' ')[0]);

        var options = new KMedoidsOptions { MemoryBudgetInBytes = smallestBudget };
        var allocated = MeasureAllocatedBytes(items, 5, options);

        Assert.Equal(50, CountSampledItems(items, 5, options));
        Assert.InRange(allocated, 1, smallestBudget);
        Assert.Throws<ArgumentOutOfRangeException>(() => KMedoids.Cluster(
            items, 5, AbsoluteDifference, new KMedoidsOptions { MemoryBudgetInBytes = smallestBudget - 1 }));
    }
}
