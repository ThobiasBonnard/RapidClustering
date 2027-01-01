using Xunit;

namespace RapidClustering.Tests;

public class VectorDistanceTests
{
    private const double RelativeTolerance = 1e-5;

    public static TheoryData<int> Lengths => [.. Enumerable.Range(0, 70), 768, 1_536, 9_999, 10_000];

    private static float[] RandomVector(int length, int seed)
    {
        var random = new Random(seed);
        return [.. Enumerable.Range(0, length).Select(_ => (random.NextSingle() * 200) - 100)];
    }

    private static double SumInDoublePrecision(float[] a, float[] b, Func<double, double> term) =>
        a.Zip(b, (x, y) => term((double)x - y)).Sum();

    private static void AssertClose(double expected, double actual) =>
        Assert.InRange(actual, expected * (1 - RelativeTolerance), expected * (1 + RelativeTolerance));

    [Theory]
    [MemberData(nameof(Lengths))]
    public void MatchesASimpleVersionForEveryLength(int length)
    {
        for (var seed = 0; seed < 5; seed++)
        {
            var a = RandomVector(length, seed);
            var b = RandomVector(length, seed + 100);
            var sumOfSquares = SumInDoublePrecision(a, b, difference => difference * difference);

            AssertClose(Math.Sqrt(sumOfSquares), VectorDistance.Euclidean(a, b));
            AssertClose(sumOfSquares, VectorDistance.SquaredEuclidean(a, b));
            AssertClose(SumInDoublePrecision(a, b, Math.Abs), VectorDistance.Manhattan(a, b));
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(8)]
    [InlineData(35)]
    public void CountsEveryPositionOnce(int length)
    {
        for (var position = 0; position < length; position++)
        {
            var a = new float[length];
            var b = new float[length];
            b[position] = 3;

            Assert.Equal(3, VectorDistance.Euclidean(a, b));
            Assert.Equal(9, VectorDistance.SquaredEuclidean(a, b));
            Assert.Equal(3, VectorDistance.Manhattan(a, b));
        }
    }

    [Fact]
    public void IsSymmetricAndZeroForTheSameVector()
    {
        var a = RandomVector(100, seed: 1);
        var b = RandomVector(100, seed: 2);

        foreach (var distance in new Func<float[], float[], double>[]
        {
            VectorDistance.Euclidean, VectorDistance.SquaredEuclidean, VectorDistance.Manhattan,
        })
        {
            Assert.Equal(distance(a, b), distance(b, a));
            Assert.Equal(0, distance(a, a));
        }
    }

    [Fact]
    public void RejectsInvalidVectors()
    {
        var exception = Assert.Throws<ArgumentException>(() => VectorDistance.Euclidean(new float[3], new float[4]));

        Assert.Contains("3 and 4 values", exception.Message);
        Assert.Throws<ArgumentNullException>(() => VectorDistance.Manhattan(null!, []));
        Assert.Throws<ArgumentNullException>(() => VectorDistance.SquaredEuclidean([], null!));
    }

    [Fact]
    public void CanBeUsedToCluster()
    {
        float[][] vectors = [[0, 0], [0, 1], [1, 0], [50, 50], [50, 51], [51, 50]];

        var result = KMedoids.Cluster(vectors, 2, VectorDistance.Euclidean);

        Assert.Equal(4, result.TotalDistance);
        Assert.Equal([0, 3], result.Medoids.Order());
    }
}
