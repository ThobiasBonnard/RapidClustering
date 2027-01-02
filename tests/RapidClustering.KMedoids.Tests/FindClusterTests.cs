using System.Runtime.CompilerServices;
using Xunit;

namespace RapidClustering.Tests;

public class FindClusterTests
{
    private static readonly KMedoidsOptions Scaled = new() { ScaleFeatures = true };

    public static TheoryData<string> Calls => new("features", "scaled features", "vectors", "scaled vectors", "distance");

    [Theory]
    [MemberData(nameof(Calls))]
    public void FindsTheSameClustersAsTheRun(string call)
    {
        var points = RandomPoints(500);
        var result = Cluster(points, call);

        Assert.True(result.Clusters.Count(cluster => cluster.Items.Count > 1) > 5);
        for (var index = 0; index < points.Length; index++)
        {
            Assert.Same(result.Clusters[result.Assignments[index]], result.FindCluster(points[index]));
            Assert.Same(result.Clusters[result.Assignments[index]], result.FindCluster([.. points[index]]));
        }
    }

    [Fact]
    public void KeepsOnlyTheVectorsOfTheMedoids()
    {
        var vectors = new List<WeakReference>();
        var result = ClusterNumbers(vectors);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.Equal(300, vectors.Count);
        Assert.Equal(4, vectors.Count(vector => vector.IsAlive));
        Assert.Contains(299, result.FindCluster(299).Items);
    }

    [Fact]
    public void FindsTheNearestMedoidOfANewItem()
    {
        var byFloat = KMedoids.Cluster([[1f], [2f], [3f], [50f], [51f], [52f]], 2);
        var byDistance = KMedoids.Cluster(["a", "bb", "abcdefg", "abcdefgh"], 2, (a, b) => Math.Abs(a.Length - b.Length));

        Assert.Equal([2f], byFloat.FindCluster([20f]).Medoid);
        Assert.Equal([51f], byFloat.FindCluster([1e9f]).Medoid);
        Assert.Contains("abcdefg", byDistance.FindCluster("abcdef").Items);
    }

    [Fact]
    public void RejectsAnInvalidNewItem()
    {
        double[] numbers = [1, 2, 3, 50, 51, 52];
        var byFeatures = KMedoids.Cluster(numbers, 2, number => number > 99 ? [] : [number], Scaled);
        var byVectors = KMedoids.Cluster([[1f], [2f], [3f]], 2);
        var byDistance = KMedoids.Cluster(numbers, 2, (a, b) => a < 0 ? a : Math.Abs(a - b));

        Assert.StartsWith(
            "The vector of the new item has the value NaN.", MessageOf(() => byFeatures.FindCluster(double.NaN)));
        Assert.Contains("item 0 has 1 values and the new item has 0.", MessageOf(() => byFeatures.FindCluster(100)));
        Assert.StartsWith("The vector of the new item is null.", MessageOf(() => byVectors.FindCluster(null!)));
        Assert.Contains("item 0 has 1 values and the new item has 2.", MessageOf(() => byVectors.FindCluster([1, 2])));
        Assert.StartsWith(
            "The distance between the new item and medoid 0 is -5.", MessageOf(() => byDistance.FindCluster(-5)));

        static string MessageOf(Action action) => Assert.Throws<ArgumentException>(action).Message;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static KMedoidsResult<int> ClusterNumbers(List<WeakReference> vectors) =>
        KMedoids.Cluster(Enumerable.Range(0, 300), 4, number =>
        {
            float[] vector = [number];
            vectors.Add(new WeakReference(vector));
            return vector;
        });

    private static KMedoidsResult<double[]> Cluster(double[][] points, string call)
    {
        var options = new KMedoidsOptions { ScaleFeatures = call.StartsWith("scaled") };
        return call switch
        {
            "distance" => KMedoids.Cluster(
                points, 9, (a, b) => Math.Abs(a[0] - b[0]) + Math.Abs(a[1] - b[1]), options),
            "vectors" or "scaled vectors" => KMedoids.Cluster(points, 9, options),
            _ => KMedoids.Cluster(points, 9, point => [point[0], point[1]], options),
        };
    }

    private static double[][] RandomPoints(int count)
    {
        var random = new Random(4);
        return [.. Enumerable.Range(0, count).Select(_ => new[] { random.NextDouble(), 500 * random.NextDouble() })];
    }
}
