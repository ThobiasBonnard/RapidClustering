using Xunit;

namespace RapidClustering.Tests;

public class InvalidInputTests
{
    private static readonly double[] Items = [1, 2, 3, 10, 11, 12];

    [Fact]
    public void RejectsMissingArguments()
    {
        Assert.Throws<ArgumentNullException>("vectors", () => Hdbscan.Cluster<float>(null!, 2));
        Assert.Throws<ArgumentNullException>("items", () => Hdbscan.Cluster<double>(null!, 2, Gap));
        Assert.Throws<ArgumentNullException>("distance", () => Hdbscan.Cluster(Items, 2, distance: null!));
        Assert.Throws<ArgumentNullException>("items", () => Hdbscan.Cluster<double>(null!, 2, item => [item]));
        Assert.Throws<ArgumentNullException>(
            "features", () => Hdbscan.Cluster(Items, 2, (Func<double, double[]>)null!));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    public void RejectsAMinimumClusterSizeBelowTwo(int minClusterSize) =>
        Assert.Throws<ArgumentOutOfRangeException>(
            "minClusterSize", () => Hdbscan.Cluster(Items, minClusterSize, Gap));

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(7)]
    public void RejectsAnInvalidMinimumNumberOfSamples(int minSamples) =>
        Assert.Throws<ArgumentOutOfRangeException>(
            "MinSamples", () => Hdbscan.Cluster(Items, 2, Gap, new HdbscanOptions { MinSamples = minSamples }));

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void RejectsAnInvalidDegreeOfParallelism(int degree) =>
        Assert.Throws<ArgumentOutOfRangeException>(
            "MaxDegreeOfParallelism",
            () => Hdbscan.Cluster(Items, 2, Gap, new HdbscanOptions { MaxDegreeOfParallelism = degree }));

    [Theory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void RejectsAnInvalidDistance(double distance) =>
        Assert.Throws<ArgumentException>("distance", () => Hdbscan.Cluster(Items, 2, (_, _) => distance));

    [Fact]
    public void RejectsInvalidVectors()
    {
        AssertInvalid([1, 2], [3]);
        AssertInvalid([1, 2], null!);
        AssertInvalid(null!, [1, 2]);
        AssertInvalid([1, 2], [3, float.NaN]);
        AssertInvalid([1, float.PositiveInfinity], [3, 4]);

        static void AssertInvalid(params float[][] vectors) =>
            Assert.Throws<ArgumentException>("vectors", () => Hdbscan.Cluster(vectors, 2));
    }

    private static double Gap(double a, double b) => Math.Abs(a - b);
}
