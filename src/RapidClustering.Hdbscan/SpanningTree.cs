namespace RapidClustering;

internal sealed class SpanningTree
{
    private int _linkCount;

    private SpanningTree(int itemCount)
    {
        First = new int[itemCount - 1];
        Second = new int[itemCount - 1];
        Lengths = new float[itemCount - 1];
    }

    public int[] First { get; }

    public int[] Second { get; }

    public float[] Lengths { get; }

    public int ItemCount => Lengths.Length + 1;

    public static SpanningTree Connect<TDistances>(TDistances distances, float[] coreDistances, WorkerTeam team)
        where TDistances : struct, IIndexedDistances
    {
        var tree = new SpanningTree(distances.ItemCount);
        var groups = new DisjointGroups(distances.ItemCount);
        var search = new ShortestLinkSearch<TDistances>(distances, coreDistances, team);
        while (tree._linkCount < tree.Lengths.Length)
        {
            search.Run(groups);
            for (var group = 0; group < tree.ItemCount; group++)
            {
                if (search.TryGetShortestLink(group, out var link))
                {
                    tree.AddIfItJoinsTwoGroups(link, groups, distances);
                }
            }
        }

        return tree;
    }

    private void AddIfItJoinsTwoGroups<TDistances>(
        (int First, int Second, float Length) link,
        DisjointGroups groups,
        TDistances distances)
        where TDistances : struct, IIndexedDistances
    {
        var firstGroup = groups.Find(link.First);
        var secondGroup = groups.Find(link.Second);
        if (firstGroup == secondGroup)
        {
            return;
        }

        groups.Merge(firstGroup, secondGroup);
        First[_linkCount] = distances.OriginalIndexOf(link.First);
        Second[_linkCount] = distances.OriginalIndexOf(link.Second);
        Lengths[_linkCount] = link.Length;
        _linkCount++;
    }
}
