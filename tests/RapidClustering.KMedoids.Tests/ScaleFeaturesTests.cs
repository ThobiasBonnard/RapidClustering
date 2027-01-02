using Xunit;

namespace RapidClustering.Tests;

public class ScaleFeaturesTests
{
    private static readonly KMedoidsOptions Scaled = new() { ScaleFeatures = true };

    private static readonly Person[] People =
        [.. Enumerable.Range(0, 60).Select(number => new Person(
            (number % 2 == 0 ? 20 : 60) + (number % 5), 30_000 + (1_000 * (number * 7 % 31))))];

    [Fact]
    public void MakesAgesCountAsMuchAsIncomes()
    {
        var withoutScale = KMedoids.Cluster(People, 2, person => [person.Age, person.Income]);
        var withScale = KMedoids.Cluster(People, 2, person => [person.Age, person.Income], Scaled);

        Assert.False(SeparatesAges(withoutScale));
        Assert.True(SeparatesAges(withScale));

        static bool SeparatesAges(KMedoidsResult<Person> result) =>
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

        var expected = KMedoids.Cluster(vectors, 15, vector => [vector[0] / deviations[0], vector[1] / deviations[1]]);

        Assert.True(expected.Assignments.Distinct().Count() > 2);
        Assert.Equal(expected.Assignments, KMedoids.Cluster(vectors, 15, Scaled).Assignments);
        Assert.Equal(expected.Assignments, KMedoids.Cluster(vectors, 15, vector => vector, Scaled).Assignments);
        Assert.Equal(
            expected.Assignments,
            KMedoids.Cluster(vectors.Select(vector => Array.ConvertAll(vector, value => (float)value)), 15, Scaled)
                .Assignments);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.1)]
    [InlineData(-123_456.789)]
    public void IgnoresAFeatureThatIsAlwaysTheSame(double constant)
    {
        var expected = KMedoids.Cluster(People, 2, person => [person.Age, 0], Scaled);

        var result = KMedoids.Cluster(People, 2, person => [person.Age, constant], Scaled);

        Assert.Equal(expected.Assignments, result.Assignments);
        Assert.NotEqual(result.Assignments[0], result.Assignments[1]);
    }

    [Fact]
    public void IgnoresDifferencesDueToRounding()
    {
        var result = KMedoids.Cluster(
            People, 2, person => [person.Age, person.Income < 45_000 ? 0.3 : 0.1 + 0.2], Scaled);

        Assert.Equal(KMedoids.Cluster(People, 2, person => [person.Age]).Assignments, result.Assignments);
    }

    [Fact]
    public void AcceptsNoFeatures()
    {
        Assert.Equal(60, KMedoids.Cluster(People, 1, _ => [], Scaled).Clusters[0].Items.Count);
    }

    [Fact]
    public void RejectsADistanceFunction() =>
        Assert.Throws<ArgumentException>(
            "ScaleFeatures", () => KMedoids.Cluster(People, 2, (a, b) => Math.Abs(a.Age - b.Age), Scaled));

    private static double DeviationOf(double[][] vectors, int feature)
    {
        var mean = vectors.Average(vector => vector[feature]);
        return Math.Sqrt(vectors.Average(vector => Math.Pow(vector[feature] - mean, 2)));
    }

    private sealed record Person(int Age, int Income);
}
