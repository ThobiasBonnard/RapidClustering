using RapidClustering;

namespace NbaArchetypes;

internal static class Silhouette
{
    public static double Average(float[][] items, IReadOnlyList<int> assignments, int clusterCount) =>
        Enumerable.Range(0, items.Length).Average(item => Of(item, items, assignments, clusterCount));

    private static double Of(int item, float[][] items, IReadOnlyList<int> assignments, int clusterCount)
    {
        var totals = new double[clusterCount];
        var counts = new int[clusterCount];
        for (var other = 0; other < items.Length; other++)
        {
            if (other != item)
            {
                totals[assignments[other]] += VectorDistance.Euclidean(items[item], items[other]);
                counts[assignments[other]]++;
            }
        }

        var own = assignments[item];
        if (counts[own] == 0)
        {
            return 0;
        }

        var toOwnCluster = totals[own] / counts[own];
        var toNearestOtherCluster = Enumerable.Range(0, clusterCount)
            .Where(cluster => cluster != own && counts[cluster] > 0)
            .Min(cluster => totals[cluster] / counts[cluster]);
        return (toNearestOtherCluster - toOwnCluster) / Math.Max(toOwnCluster, toNearestOtherCluster);
    }
}
