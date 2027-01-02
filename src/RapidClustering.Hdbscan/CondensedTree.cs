namespace RapidClustering;

internal sealed class CondensedTree
{
    public const int Root = 0;

    private readonly MergeHierarchy _hierarchy;
    private readonly int _minClusterSize;
    private readonly List<int> _parents = [];
    private readonly List<double> _birthDensities = [];
    private readonly List<double> _stabilities = [];
    private readonly Stack<int> _pendingNodes = new();

    private CondensedTree(MergeHierarchy hierarchy, int minClusterSize)
    {
        _hierarchy = hierarchy;
        _minClusterSize = minClusterSize;
        LastClusters = new int[hierarchy.ItemCount];
        LeavingDistances = new float[hierarchy.ItemCount];
    }

    public int ClusterCount => _parents.Count;

    public int[] LastClusters { get; }

    public float[] LeavingDistances { get; }

    public static CondensedTree Build(MergeHierarchy hierarchy, int minClusterSize)
    {
        var tree = new CondensedTree(hierarchy, minClusterSize);
        var pending = new Stack<(int Node, int Cluster)>();
        var parts = new List<int>();
        pending.Push((hierarchy.Root, tree.AddCluster(parent: Root, birthDensity: 0)));
        while (pending.TryPop(out var next))
        {
            parts.Clear();
            hierarchy.AddPartsBelow(next.Node, hierarchy.DistanceOf(next.Node), tree._pendingNodes, parts);
            parts.Sort((first, second) => hierarchy.SmallestItemOf(first).CompareTo(hierarchy.SmallestItemOf(second)));
            tree.Split(next.Node, next.Cluster, parts, pending);
        }

        return tree;
    }

    public int ParentOf(int cluster) => _parents[cluster];

    public double StabilityOf(int cluster) => _stabilities[cluster];

    private int AddCluster(int parent, double birthDensity)
    {
        _parents.Add(parent);
        _birthDensities.Add(birthDensity);
        _stabilities.Add(0);
        return _parents.Count - 1;
    }

    private void Split(int node, int cluster, List<int> parts, Stack<(int Node, int Cluster)> pending)
    {
        var density = 1 / (double)_hierarchy.DistanceOf(node);
        var isTrueSplit = parts.Count(IsLargeEnough) > 1;
        foreach (var part in parts)
        {
            if (!IsLargeEnough(part))
            {
                CountLeaving(part, cluster, density);
                LeaveAfter(part, cluster, _hierarchy.DistanceOf(node));
            }
            else if (isTrueSplit)
            {
                CountLeaving(part, cluster, density);
                pending.Push((part, AddCluster(cluster, density)));
            }
            else
            {
                pending.Push((part, cluster));
            }
        }
    }

    private bool IsLargeEnough(int node) => _hierarchy.SizeOf(node) >= _minClusterSize;

    private void CountLeaving(int node, int cluster, double density) =>
        _stabilities[cluster] += _hierarchy.SizeOf(node) * (density - _birthDensities[cluster]);

    private void LeaveAfter(int node, int cluster, float distance)
    {
        var items = new List<int>(_hierarchy.SizeOf(node));
        _hierarchy.AddPartsBelow(node, float.NegativeInfinity, _pendingNodes, items);
        foreach (var item in items)
        {
            LastClusters[item] = cluster;
            LeavingDistances[item] = distance;
        }
    }
}
