using Xunit;

namespace RapidClustering.Tests;

public class ItemsTests
{
    private static readonly City[] Cities =
    [
        new("Lille", 50.63, 3.06m), new("Nice", 43.70, 7.27m), new("Roubaix", 50.69, 3.18m),
        new("Cannes", 43.55, 7.02m), new("Tourcoing", 50.72, 3.16m), new("Antibes", 43.58, 7.12m),
        new("Lisbon", 38.72, -9.14m),
    ];

    [Fact]
    public void GivesTheItemsOfEachCluster()
    {
        var result = Hdbscan.Cluster(Cities, 3, city => [city.Latitude, (double)city.Longitude]);

        Assert.Equal(2, result.Clusters.Count);
        Assert.Equal(["Lille", "Roubaix", "Tourcoing"], result.Clusters[0].Items.Select(city => city.Name));
        Assert.Equal(["Nice", "Cannes", "Antibes"], result.Clusters[1].Items.Select(city => city.Name));
        Assert.Equal(["Lisbon"], result.Unclustered.Select(city => city.Name));
    }

    [Fact]
    public void GivesTheSameItemsAsTheAssignments()
    {
        float[][] vectors = [[5000, 0, 0], .. RandomVectors(600), [0, 9000, 0]];

        var result = Hdbscan.Cluster(vectors, 10);

        Assert.NotEmpty(result.Unclustered);
        Assert.Equal(result.ClusterCount, result.Clusters.Count);
        Assert.Equal(ItemsOf(HdbscanResult.Noise), result.Unclustered);
        Assert.All(result.Clusters.Index(), cluster => Assert.Equal(ItemsOf(cluster.Index), cluster.Item.Items));

        IEnumerable<float[]> ItemsOf(int cluster) => vectors.Where((_, item) => result.Assignments[item] == cluster);
    }

    [Fact]
    public void AcceptsAnyTypeOfNumber()
    {
        var wholeNumbers = RandomVectors(600).Select(vector => vector.Select(value => (int)value).ToArray()).ToArray();
        var expected = Hdbscan.Cluster(ConvertAll(wholeNumbers, number => (float)number), 10);

        AssertSame(Hdbscan.Cluster(wholeNumbers, 10));
        AssertSame(Hdbscan.Cluster(ConvertAll(wholeNumbers, number => (double)number), 10));
        AssertSame(Hdbscan.Cluster(ConvertAll(wholeNumbers, number => (decimal)number), 10));
        AssertSame(Hdbscan.Cluster(wholeNumbers, 10, vector => vector));
        AssertSame(Hdbscan.Cluster(wholeNumbers, 10, vector => [vector[0], vector[1], vector[2]]));
        AssertSame(Hdbscan.Cluster(wholeNumbers, 10, vector => ConvertAll([vector], number => (float)number)[0]));
        AssertSame(Hdbscan.Cluster(ConvertAll(wholeNumbers, number => (float)number), 10, VectorDistance.Euclidean));

        void AssertSame(HdbscanResult result)
        {
            Assert.True(expected.Assignments.Distinct().Count() > 2);
            Assert.Equal(expected.Assignments, result.Assignments);
        }
    }

    [Fact]
    public void ReadsAQueryOnlyOnce()
    {
        var reads = 0;
        var query = Cities.Select(city =>
        {
            reads++;
            return city;
        });

        var byFeatures = Hdbscan.Cluster(query, 3, city => [city.Latitude]);
        var byDistance = Hdbscan.Cluster(query, 3, (a, b) => Math.Abs(a.Latitude - b.Latitude));

        Assert.Equal(2 * Cities.Length, reads);
        Assert.Equal(byDistance.Assignments, byFeatures.Assignments);
    }

    [Fact]
    public void KeepsSmallDifferencesBetweenLargeNumbers()
    {
        const double Start = 1_800_000_000;
        double[] seconds = [Start, Start + 1, Start + 2, Start + 20, Start + 21, Start + 22];

        var result = Hdbscan.Cluster(seconds, 3, second => [second]);

        Assert.Equal(seconds[..3], result.Clusters[result.Assignments[0]].Items);
        Assert.Equal(seconds[3..], result.Clusters[result.Assignments[3]].Items);
    }

    [Fact]
    public void AcceptsTheLargestNumbers()
    {
        double[] numbers = [-float.MaxValue, -float.MaxValue, float.MaxValue, float.MaxValue, float.MaxValue];

        var result = Hdbscan.Cluster(numbers, 2, number => [number]);

        Assert.Equal(numbers[..2], result.Clusters[result.Assignments[0]].Items);
        Assert.Equal(numbers[2..], result.Clusters[result.Assignments[2]].Items);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(1e39)]
    public void RejectsInvalidNumbers(double invalid)
    {
        double[] items = [1, 2, invalid, 3];

        var fromFeatures = Assert.Throws<ArgumentException>("features", () => Hdbscan.Cluster(items, 2, item => [item]));
        var fromVectors = Assert.Throws<ArgumentException>(
            "vectors", () => Hdbscan.Cluster(items.Select(item => new[] { item }), 2));

        Assert.StartsWith($"The vector of item 2 has the value {invalid}.", fromFeatures.Message);
        Assert.StartsWith($"The vector of item 2 has the value {invalid}.", fromVectors.Message);
    }

    [Fact]
    public void RejectsMissingAndDifferentFeatures()
    {
        string[] items = ["a", "b", "c", "dd"];

        var missing = Assert.Throws<ArgumentException>(
            "features", () => Hdbscan.Cluster(items, 2, item => item == "b" ? null! : new double[1]));
        var different = Assert.Throws<ArgumentException>(
            "features", () => Hdbscan.Cluster(items, 2, item => new float[item.Length]));

        Assert.StartsWith("The vector of item 1 is null.", missing.Message);
        Assert.Contains("item 0 has 1 values and item 3 has 2.", different.Message);
    }

    private static float[][] RandomVectors(int count)
    {
        var random = new Random(3);
        return [.. Enumerable.Range(0, count).Select(item => Enumerable.Range(0, 3)
            .Select(_ => (float)((item % 4 * 100) + (random.NextDouble() * 60))).ToArray())];
    }

    private static TResult[][] ConvertAll<TNumber, TResult>(TNumber[][] vectors, Converter<TNumber, TResult> convert) =>
        [.. vectors.Select(vector => Array.ConvertAll(vector, convert))];

    private sealed record City(string Name, double Latitude, decimal Longitude);
}
