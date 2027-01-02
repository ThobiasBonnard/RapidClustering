namespace RapidClustering.Tests;

internal sealed class HdbscanDefinition
{
    private readonly float[][] _reachability;
    private readonly int _minClusterSize;
    private readonly double[] _outlierScores;

    private HdbscanDefinition(float[][] reachability, int minClusterSize)
    {
        _reachability = reachability;
        _minClusterSize = minClusterSize;
        _outlierScores = new double[reachability.Length];
    }

    public static (int[] Assignments, double[] OutlierScores) Cluster<T>(
        T[] items,
        int minClusterSize,
        int minSamples,
        Func<T, T, double> distance)
    {
        var distances = items.Select(a => items.Select(b => (float)distance(a, b)).ToArray()).ToArray();
        var coreDistances = distances.Select(row => row.Order().ElementAt(minSamples - 1)).ToArray();
        var reachability = distances
            .Select((row, a) => row.Select((d, b) => Math.Max(d, Math.Max(coreDistances[a], coreDistances[b]))).ToArray())
            .ToArray();

        var definition = new HdbscanDefinition(reachability, minClusterSize);
        var root = definition.FindCluster([.. Enumerable.Range(0, items.Length)], birthDensity: 0);
        var clusters = root.Children.SelectMany(child => child.MostStable).OrderBy(members => members.Min()).ToArray();
        var assignments = Enumerable.Repeat(HdbscanResult.Noise, items.Length).ToArray();
        for (var cluster = 0; cluster < clusters.Length; cluster++)
        {
            foreach (var item in clusters[cluster])
            {
                assignments[item] = cluster;
            }
        }

        return (assignments, definition._outlierScores);
    }

    private FoundCluster FindCluster(int[] members, double birthDensity)
    {
        var remaining = members;
        var stability = 0.0;
        var leavingDistances = new Dictionary<int, float>();
        while (true)
        {
            var distance = FindDistanceThatConnects(remaining);
            var density = 1 / (double)distance;
            var largeParts = FindPartsCloserThan(distance, remaining)
                .Where(part => part.Length >= _minClusterSize)
                .ToArray();
            foreach (var member in remaining.Except(largeParts.SelectMany(part => part)))
            {
                leavingDistances[member] = distance;
            }

            if (largeParts.Length == 1)
            {
                stability += (remaining.Length - largeParts[0].Length) * (density - birthDensity);
                remaining = largeParts[0];
                continue;
            }

            stability += remaining.Length * (density - birthDensity);
            var children = largeParts.Select(part => FindCluster(part, density)).ToArray();
            var stabilityOfChildren = children.Sum(child => child.BestStability);
            var endDistance = children.Select(child => child.EndDistance).Append(distance).Min();
            foreach (var (member, leavingDistance) in leavingDistances)
            {
                _outlierScores[member] = leavingDistance == 0 ? 0 : 1 - ((double)endDistance / leavingDistance);
            }

            return stability >= stabilityOfChildren
                ? new FoundCluster(stability, [members], children, endDistance)
                : new FoundCluster(
                    stabilityOfChildren,
                    [.. children.SelectMany(child => child.MostStable)],
                    children,
                    endDistance);
        }
    }

    private float FindDistanceThatConnects(int[] members)
    {
        var outside = members.Skip(1).ToDictionary(member => member, member => _reachability[members[0]][member]);
        var longest = 0f;
        while (outside.Count > 0)
        {
            var (closest, distance) = outside.MinBy(pair => pair.Value);
            longest = Math.Max(longest, distance);
            outside.Remove(closest);
            foreach (var member in outside.Keys)
            {
                outside[member] = Math.Min(outside[member], _reachability[closest][member]);
            }
        }

        return longest;
    }

    private List<int[]> FindPartsCloserThan(float distance, int[] members)
    {
        var parts = new List<int[]>();
        var left = members.ToHashSet();
        while (left.Count > 0)
        {
            var part = new List<int> { left.First() };
            left.Remove(part[0]);
            for (var position = 0; position < part.Count; position++)
            {
                var neighbors = left.Where(other => _reachability[part[position]][other] < distance).ToArray();
                part.AddRange(neighbors);
                left.ExceptWith(neighbors);
            }

            parts.Add([.. part]);
        }

        return parts;
    }

    private sealed record FoundCluster(
        double BestStability,
        int[][] MostStable,
        FoundCluster[] Children,
        float EndDistance);
}
