using System.Text.Json;
using Xunit;

namespace RapidClustering.Tests;

public class PythonReferenceTests
{
    private const double LargestShareOfDifferentItems = 0.005;
    private const double ScorePrecision = 0.001;

    [Theory]
    [InlineData("plane-euclidean")]
    [InlineData("space-euclidean")]
    public void MatchesPythonOnVectors(string dataSet)
    {
        var reference = Reference.Load(dataSet);

        AssertCloseToPython(reference, Hdbscan.Cluster(reference.Items, reference.MinClusterSize, reference.Options));
    }

    [Fact]
    public void MatchesPythonWithADistanceFunction()
    {
        var reference = Reference.Load("space-manhattan");

        AssertCloseToPython(
            reference,
            Hdbscan.Cluster(reference.Items, reference.MinClusterSize, Distances.Manhattan, reference.Options));
    }

    private static void AssertCloseToPython(Reference reference, HdbscanResult result)
    {
        var differences = reference.Assignments.Zip(result.Assignments).Count(pair => pair.First != pair.Second);
        var scoreDifferences = reference.OutlierScores.Zip(result.OutlierScores)
            .Count(pair => Math.Abs(pair.First - pair.Second) > ScorePrecision);

        Assert.Equal(reference.Assignments.Max() + 1, result.ClusterCount);
        Assert.InRange(differences, 0, reference.Items.Length * LargestShareOfDifferentItems);
        Assert.InRange(scoreDifferences, 0, reference.Items.Length * LargestShareOfDifferentItems);
    }

    private sealed record Reference(
        int MinClusterSize,
        int MinSamples,
        int[] Assignments,
        double[] OutlierScores,
        float[][] Items)
    {
        public HdbscanOptions Options => new() { MinSamples = MinSamples };

        public static Reference Load(string dataSet)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "References", $"{dataSet}.json");
            return JsonSerializer.Deserialize<Reference>(File.ReadAllText(path), JsonSerializerOptions.Web)!;
        }
    }
}
