namespace RapidClustering;

internal static class CoreDistances
{
    public static float[] Measure<TDistances>(TDistances distances, int minSamples, WorkerTeam team)
        where TDistances : struct, IIndexedDistances
    {
        var itemCount = distances.ItemCount;
        var coreDistances = new float[itemCount];
        var closestByWorker = new SmallestValues[team.Size][];
        var blocksByWorker = new BlocksByDistance[team.Size];
        team.ForEachBlock(itemCount, ItemBlocks.Size, (worker, start, end) =>
        {
            var closest = closestByWorker[worker] ??= CreateOnePerItem(minSamples);
            var blocks = blocksByWorker[worker] ??= new BlocksByDistance(itemCount);
            foreach (var values in closest)
            {
                values.Clear();
            }

            blocks.SortFrom(distances, start / ItemBlocks.Size);
            for (var position = 0; position < blocks.Count; position++)
            {
                var (block, smallestPossible) = blocks[position];
                if (smallestPossible >= FindLargest(closest.AsSpan(0, end - start)))
                {
                    break;
                }

                for (var item = start; item < end; item++)
                {
                    AddDistances(distances, item, block, closest[item - start]);
                }
            }

            for (var item = start; item < end; item++)
            {
                coreDistances[item] = closest[item - start].Largest;
            }
        });
        return coreDistances;
    }

    private static float FindLargest(ReadOnlySpan<SmallestValues> closest)
    {
        var largest = 0f;
        foreach (var values in closest)
        {
            largest = Math.Max(largest, values.Largest);
        }

        return largest;
    }

    private static SmallestValues[] CreateOnePerItem(int minSamples)
    {
        var closest = new SmallestValues[ItemBlocks.Size];
        for (var position = 0; position < closest.Length; position++)
        {
            closest[position] = new SmallestValues(minSamples);
        }

        return closest;
    }

    private static void AddDistances<TDistances>(
        TDistances distances,
        int item,
        int block,
        SmallestValues closest)
        where TDistances : struct, IIndexedDistances
    {
        var largest = closest.Largest;
        if (distances.SmallestPossibleToBlock(item, block) >= largest)
        {
            return;
        }

        var (start, end) = ItemBlocks.RangeOf(block, distances.ItemCount);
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
