using Xunit;

namespace RapidClustering.Tests;

[CollectionDefinition(nameof(ParallelMemoryBudgetTests), DisableParallelization = true)]
public class AloneInTheProcess;

[Collection(nameof(ParallelMemoryBudgetTests))]
public class ParallelMemoryBudgetTests
{
    [Theory]
    [InlineData(2_000, 5, 2, 1_000_000)]
    [InlineData(5_000, 20, 4, 2_000_000)]
    [InlineData(5_000, 500, 16, 21_500_000)]
    [InlineData(20_000, 3, 8, 30_000_000)]
    public void CountsTheMemoryOfEveryThread(int itemCount, int clusterCount, int degree, long budget)
    {
        var random = new Random(1);
        double[] items = [.. Enumerable.Range(0, itemCount).Select(_ => random.NextDouble())];
        var options = new KMedoidsOptions { MemoryBudgetInBytes = budget, MaxDegreeOfParallelism = degree };
        static double AbsoluteDifference(double a, double b) => Math.Abs(a - b);
        KMedoids.Cluster(items, clusterCount, AbsoluteDifference, options);

        var before = GC.GetTotalAllocatedBytes(precise: true);
        KMedoids.Cluster(items, clusterCount, AbsoluteDifference, options);
        var allocated = GC.GetTotalAllocatedBytes(precise: true) - before;

        Assert.InRange(allocated, budget * 0.9, budget);
    }
}
