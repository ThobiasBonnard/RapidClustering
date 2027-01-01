namespace RapidClustering;

internal sealed class MergeHierarchy
{
    private readonly int[] _firstChild;
    private readonly int[] _secondChild;
    private readonly int[] _sizes;
    private readonly int[] _smallestItems;
    private readonly float[] _distances;

    private MergeHierarchy(int itemCount)
    {
        ItemCount = itemCount;
        _firstChild = new int[itemCount - 1];
        _secondChild = new int[itemCount - 1];
        _sizes = new int[itemCount - 1];
        _smallestItems = new int[itemCount - 1];
        _distances = new float[itemCount - 1];
    }

    public int ItemCount { get; }

    public int Root => ItemCount + _sizes.Length - 1;

    public static MergeHierarchy Build(SpanningTree tree)
    {
        var hierarchy = new MergeHierarchy(tree.ItemCount);
        var groups = new DisjointGroups(tree.ItemCount);
        var groupNodes = Enumerable.Range(0, tree.ItemCount).ToArray();
        var shortestFirst = Enumerable.Range(0, tree.Lengths.Length).ToArray();
        Array.Sort([.. tree.Lengths], shortestFirst);
        for (var merge = 0; merge < shortestFirst.Length; merge++)
        {
            var edge = shortestFirst[merge];
            var first = groups.Find(tree.First[edge]);
            var second = groups.Find(tree.Second[edge]);
            hierarchy._firstChild[merge] = groupNodes[first];
            hierarchy._secondChild[merge] = groupNodes[second];
            hierarchy._sizes[merge] = hierarchy.SizeOf(groupNodes[first]) + hierarchy.SizeOf(groupNodes[second]);
            hierarchy._smallestItems[merge] = Math.Min(
                hierarchy.SmallestItemOf(groupNodes[first]),
                hierarchy.SmallestItemOf(groupNodes[second]));
            hierarchy._distances[merge] = tree.Lengths[edge];
            groupNodes[groups.Merge(first, second)] = tree.ItemCount + merge;
        }

        return hierarchy;
    }

    public bool IsItem(int node) => node < ItemCount;

    public int SizeOf(int node) => IsItem(node) ? 1 : _sizes[node - ItemCount];

    public int SmallestItemOf(int node) => IsItem(node) ? node : _smallestItems[node - ItemCount];

    public float DistanceOf(int node) => _distances[node - ItemCount];

    public void AddPartsBelow(int node, float distance, Stack<int> pending, List<int> parts)
    {
        pending.Push(node);
        while (pending.TryPop(out var current))
        {
            if (IsItem(current) || DistanceOf(current) < distance)
            {
                parts.Add(current);
                continue;
            }

            pending.Push(_secondChild[current - ItemCount]);
            pending.Push(_firstChild[current - ItemCount]);
        }
    }
}
