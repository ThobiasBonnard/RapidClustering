using Xunit;

namespace RapidClustering.Tests;

public class ScaleFeaturesTests
{
    private static readonly HdbscanOptions Scaled = new() { ScaleFeatures = true };

    private static readonly Person[] People =
        [.. Enumerable.Range(0, 60).Select(number => new Person(
            (number % 2 == 0 ? 20 : 60) + (number % 5), 30_000 + (1_000 * (number * 7 % 31))))];

    [Fact]
    public void MakesAgesCountAsMuchAsIncomes()
    {
        var withoutScale = Hdbscan.Cluster(People, 10, person => [person.Age, person.Income]);
        var withScale = Hdbscan.Cluster(People, 10, person => [person.Age, person.Income], Scaled);

        Assert.False(SeparatesAges(withoutScale));
        Assert.True(SeparatesAges(withScale));

        static bool SeparatesAges(HdbscanResult<Person> result) =>
            result.Clusters.Count == 2
            && result.Clusters.All(cluster => cluster.Items.Count == 30)
            && result.Clusters.All(cluster => cluster.Items.Select(person => person.Age / 20).Distinct().Count() == 1);
    }

    [Fact]
    public void DividesByTheStandardDeviation()
    {
        var random = new Random(5);
        var vectors = Enumerable.Range(0, 400)
            .Select(item => new[] { (item % 3) + random.NextDouble(), 1000 * ((item % 5) + random.NextDouble()) })
            .ToArray();
        var deviations = Enumerable.Range(0, 2).Select(feature => DeviationOf(vectors, feature)).ToArray();

        var expected = Hdbscan.Cluster(vectors, 10, vector => [vector[0] / deviations[0], vector[1] / deviations[1]]);

        Assert.True(expected.Assignments.Distinct().Count() > 2);
        Assert.Equal(expected.Assignments, Hdbscan.Cluster(vectors, 10, Scaled).Assignments);
        Assert.Equal(expected.Assignments, Hdbscan.Cluster(vectors, 10, vector => vector, Scaled).Assignments);
        Assert.Equal(
            expected.Assignments,
            Hdbscan.Cluster(vectors.Select(vector => Array.ConvertAll(vector, value => (float)value)), 10, Scaled)
                .Assignments);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.1)]
    [InlineData(-123_456.789)]
    public void IgnoresAFeatureThatIsAlwaysTheSame(double constant)
    {
        var expected = Hdbscan.Cluster(People, 10, person => [person.Age, 0], Scaled);

        var result = Hdbscan.Cluster(People, 10, person => [person.Age, constant], Scaled);

        Assert.Equal(expected.Assignments, result.Assignments);
        Assert.NotEqual(result.Assignments[0], result.Assignments[1]);
    }

    [Fact]
    public void IgnoresDifferencesDueToRounding()
    {
        var result = Hdbscan.Cluster(
            People, 10, person => [person.Age, person.Income < 45_000 ? 0.3 : 0.1 + 0.2], Scaled);

        Assert.Equal(Hdbscan.Cluster(People, 10, person => [person.Age]).Assignments, result.Assignments);
    }

    [Fact]
    public void AcceptsNoItemsAndNoFeatures()
    {
        Assert.Empty(Hdbscan.Cluster(Array.Empty<Person>(), 3, person => [person.Age], Scaled).Clusters);
        Assert.Equal(60, Hdbscan.Cluster(People, 10, _ => [], Scaled).Unclustered.Count);
    }

    [Fact]
    public void RejectsADistanceFunction() =>
        Assert.Throws<ArgumentException>(
            "ScaleFeatures", () => Hdbscan.Cluster(People, 10, (a, b) => Math.Abs(a.Age - b.Age), Scaled));

    private static double DeviationOf(double[][] vectors, int feature)
    {
        var mean = vectors.Average(vector => vector[feature]);
        return Math.Sqrt(vectors.Average(vector => Math.Pow(vector[feature] - mean, 2)));
    }

    private sealed record Person(int Age, int Income);
}
