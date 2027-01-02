namespace RapidClustering;

internal static class OutlierScores
{
    public static double[] Measure(CondensedTree tree)
    {
        var shortestDistances = FindShortestDistancesInsideClusters(tree);
        return [.. tree.LastClusters.Zip(
            tree.LeavingDistances,
            (cluster, distance) => Compare(shortestDistances[cluster], distance))];
    }

    private static float[] FindShortestDistancesInsideClusters(CondensedTree tree)
    {
        var shortestDistances = new float[tree.ClusterCount];
        Array.Fill(shortestDistances, float.PositiveInfinity);
        for (var item = 0; item < tree.LastClusters.Length; item++)
        {
            var cluster = tree.LastClusters[item];
            shortestDistances[cluster] = Math.Min(shortestDistances[cluster], tree.LeavingDistances[item]);
        }

        for (var cluster = tree.ClusterCount - 1; cluster > CondensedTree.Root; cluster--)
        {
            var parent = tree.ParentOf(cluster);
            shortestDistances[parent] = Math.Min(shortestDistances[parent], shortestDistances[cluster]);
        }

        return shortestDistances;
    }

    private static double Compare(float shortestDistance, float distance) =>
        distance == 0 ? 0 : 1 - ((double)shortestDistance / distance);
}
