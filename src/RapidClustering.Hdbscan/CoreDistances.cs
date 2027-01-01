namespace RapidClustering;

internal static class CoreDistances
{
    private const int ItemsPerBlock = 64;
    private const int ItemsPerTile = 512;

    public static float[] Measure<TDistances>(TDistances distances, int minSamples, WorkerTeam team)
        where TDistances : struct, IIndexedDistances
    {
        var itemCount = distances.ItemCount;
        var coreDistances = new float[itemCount];
        var closestByWorker = new SmallestValues[team.Size][];
        team.ForEachBlock(itemCount, ItemsPerBlock, (worker, start, end) =>
        {
            var closest = closestByWorker[worker] ??= CreateOnePerItem(minSamples);
            foreach (var values in closest)
            {
                values.Clear();
            }

            for (var tileStart = 0; tileStart < itemCount; tileStart += ItemsPerTile)
            {
                var tileEnd = Math.Min(itemCount, tileStart + ItemsPerTile);
                for (var item = start; item < end; item++)
                {
                    AddDistances(distances, item, tileStart, tileEnd, closest[item - start]);
                }
            }

            for (var item = start; item < end; item++)
            {
                coreDistances[item] = closest[item - start].Largest;
            }
        });
        return coreDistances;
    }

    private static SmallestValues[] CreateOnePerItem(int minSamples)
    {
        var closest = new SmallestValues[ItemsPerBlock];
        for (var position = 0; position < closest.Length; position++)
        {
            closest[position] = new SmallestValues(minSamples);
        }

        return closest;
    }

    private static void AddDistances<TDistances>(
        TDistances distances,
        int item,
        int start,
        int end,
        SmallestValues closest)
        where TDistances : struct, IIndexedDistances
    {
        var largest = closest.Largest;
        for (var other = start; other < end; other++)
        {
            var distance = other == item ? 0 : distances.Between(item, other);
            if (distance < largest)
            {
                closest.ReplaceLargest(distance);
                largest = closest.Largest;
            }
        }
    }
}
