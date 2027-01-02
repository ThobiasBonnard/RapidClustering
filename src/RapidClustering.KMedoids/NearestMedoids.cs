namespace RapidClustering;

internal sealed class NearestMedoids<T>(ItemDistances<T> distances, int clusterCount)
{
    private const int ItemsPerBlock = 64;

    private readonly T[] _medoidItems = new T[clusterCount];
    private readonly double[] _blockTotals = new double[((distances.ItemCount - 1) / ItemsPerBlock) + 1];
    private readonly double[] _blockSilhouettes = new double[((distances.ItemCount - 1) / ItemsPerBlock) + 1];

    public int[] Medoids { get; } = new int[clusterCount];

    public int[] Assignments { get; } = new int[distances.ItemCount];

    public double TotalDistance { get; private set; }

    public double Silhouette { get; private set; }

    public void Assign(ReadOnlySpan<int> medoids, WorkerTeam team)
    {
        medoids.CopyTo(Medoids);
        distances.CopyTo(_medoidItems, medoids);
        team.ForEachBlock(distances.ItemCount, ItemsPerBlock, (_, start, end) =>
        {
            var total = 0.0;
            var silhouette = 0.0;
            for (var index = start; index < end; index++)
            {
                var (nearest, secondNearest) = AssignItem(index);
                total += nearest;
                silhouette += nearest == 0 ? 1 : 1 - (nearest / secondNearest);
            }

            _blockTotals[start / ItemsPerBlock] = total;
            _blockSilhouettes[start / ItemsPerBlock] = silhouette;
        });

        TotalDistance = _blockTotals.Sum();
        Silhouette = clusterCount == 1 ? 0 : _blockSilhouettes.Sum() / distances.ItemCount;
    }

    private (double Nearest, double SecondNearest) AssignItem(int index)
    {
        var item = distances[index];
        var nearest = double.PositiveInfinity;
        var secondNearest = double.PositiveInfinity;
        for (var cluster = 0; cluster < clusterCount; cluster++)
        {
            var distance = distances.Between(item, index, _medoidItems[cluster], Medoids[cluster]);
            if (distance < nearest || (distance == nearest && Medoids[cluster] == index))
            {
                secondNearest = nearest;
                nearest = distance;
                Assignments[index] = cluster;
            }
            else if (distance < secondNearest)
            {
                secondNearest = distance;
            }
        }

        return (nearest, secondNearest);
    }
}
