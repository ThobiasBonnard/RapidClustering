namespace RapidClustering;

internal static class ClusterSelection
{
    private const int NotNumbered = -2;

    public static (int[] Assignments, int ClusterCount) LeaveEveryItemOut(int itemCount)
    {
        var assignments = new int[itemCount];
        Array.Fill(assignments, HdbscanResult.Noise);
        return (assignments, 0);
    }

    public static (int[] Assignments, int ClusterCount) SelectMostStable(CondensedTree tree)
    {
        var selected = FindSelectedClusters(tree, FindClustersMoreStableThanTheirParts(tree));
        var numbers = new int[tree.ClusterCount];
        Array.Fill(numbers, NotNumbered);
        var clusterCount = 0;
        var assignments = new int[tree.LastClusters.Length];
        for (var item = 0; item < assignments.Length; item++)
        {
            var cluster = selected[tree.LastClusters[item]];
            if (cluster == HdbscanResult.Noise)
            {
                assignments[item] = HdbscanResult.Noise;
                continue;
            }

            if (numbers[cluster] == NotNumbered)
            {
                numbers[cluster] = clusterCount++;
            }

            assignments[item] = numbers[cluster];
        }

        return (assignments, clusterCount);
    }

    private static bool[] FindClustersMoreStableThanTheirParts(CondensedTree tree)
    {
        var isMoreStable = new bool[tree.ClusterCount];
        var bestStabilityOfParts = new double[tree.ClusterCount];
        for (var cluster = tree.ClusterCount - 1; cluster > CondensedTree.Root; cluster--)
        {
            var stability = tree.StabilityOf(cluster);
            isMoreStable[cluster] = stability >= bestStabilityOfParts[cluster];
            bestStabilityOfParts[tree.ParentOf(cluster)] += Math.Max(stability, bestStabilityOfParts[cluster]);
        }

        return isMoreStable;
    }

    private static int[] FindSelectedClusters(CondensedTree tree, bool[] isMoreStable)
    {
        var selected = new int[tree.ClusterCount];
        selected[CondensedTree.Root] = HdbscanResult.Noise;
        for (var cluster = CondensedTree.Root + 1; cluster < selected.Length; cluster++)
        {
            var selectedAbove = selected[tree.ParentOf(cluster)];
            selected[cluster] = selectedAbove == HdbscanResult.Noise && isMoreStable[cluster] ? cluster : selectedAbove;
        }

        return selected;
    }
}
