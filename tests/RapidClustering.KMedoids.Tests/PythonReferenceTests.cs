using System.Text.Json;
using Xunit;

namespace RapidClustering.Tests;

public class PythonReferenceTests
{
    private const double LargestGapWithEveryItem = 0.02;
    private const double LargestGapWithTheDefaultSample = 0.05;

    public static TheoryData<int> Seeds => [0, 1, 2];

    [Theory]
    [MemberData(nameof(Seeds))]
    public void MatchesPythonOnPointsWithTheEuclideanDistance(int seed) =>
        AssertCloseToPython<double[]>("plane-euclidean", Euclidean, seed);

    [Theory]
    [MemberData(nameof(Seeds))]
    public void MatchesPythonOnVectorsWithTheManhattanDistance(int seed) =>
        AssertCloseToPython<double[]>("space-manhattan", Manhattan, seed);

    [Theory]
    [MemberData(nameof(Seeds))]
    public void MatchesPythonOnWordsWithTheLevenshteinDistance(int seed) =>
        AssertCloseToPython<string>("words-levenshtein", Levenshtein, seed);

    private static void AssertCloseToPython<T>(string dataSet, Func<T, T, double> distance, int seed)
    {
        var reference = Reference<T>.Load(dataSet);

        var everyItem = Cluster(new KMedoidsOptions { Seed = seed, SampleSize = reference.Items.Length });
        var defaultSample = Cluster(new KMedoidsOptions { Seed = seed });

        Assert.InRange(everyItem, 0, reference.BestTotalDistance * (1 + LargestGapWithEveryItem));
        Assert.InRange(defaultSample, 0, reference.BestTotalDistance * (1 + LargestGapWithTheDefaultSample));

        double Cluster(KMedoidsOptions options) =>
            KMedoids.Cluster(reference.Items, reference.ClusterCount, distance, options).TotalDistance;
    }

    private static double Euclidean(double[] a, double[] b)
    {
        var horizontal = a[0] - b[0];
        var vertical = a[1] - b[1];
        return Math.Sqrt((horizontal * horizontal) + (vertical * vertical));
    }

    private static double Manhattan(double[] a, double[] b)
    {
        var total = 0.0;
        for (var dimension = 0; dimension < a.Length; dimension++)
        {
            total += Math.Abs(a[dimension] - b[dimension]);
        }

        return total;
    }

    private static double Levenshtein(string a, string b)
    {
        Span<int> edits = stackalloc int[b.Length + 1];
        for (var column = 0; column < edits.Length; column++)
        {
            edits[column] = column;
        }

        for (var row = 0; row < a.Length; row++)
        {
            var diagonal = edits[0];
            edits[0] = row + 1;
            for (var column = 0; column < b.Length; column++)
            {
                var substitution = diagonal + (a[row] == b[column] ? 0 : 1);
                diagonal = edits[column + 1];
                edits[column + 1] = Math.Min(substitution, Math.Min(edits[column], diagonal) + 1);
            }
        }

        return edits[^1];
    }

    private sealed record Reference<T>(int ClusterCount, double BestTotalDistance, T[] Items)
    {
        public static Reference<T> Load(string dataSet)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "References", $"{dataSet}.json");
            return JsonSerializer.Deserialize<Reference<T>>(File.ReadAllText(path), JsonSerializerOptions.Web)!;
        }
    }
}
