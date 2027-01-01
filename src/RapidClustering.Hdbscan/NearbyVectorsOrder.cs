namespace RapidClustering;

internal sealed class NearbyVectorsOrder
{
    private readonly IReadOnlyList<float[]> _vectors;
    private readonly int[] _order;
    private readonly float[] _sortKeys;

    private NearbyVectorsOrder(IReadOnlyList<float[]> vectors)
    {
        _vectors = vectors;
        _order = [.. Enumerable.Range(0, vectors.Count)];
        _sortKeys = new float[vectors.Count];
    }

    public static int[] Find(IReadOnlyList<float[]> vectors)
    {
        var order = new NearbyVectorsOrder(vectors);
        order.SplitIntoBlocks(0, vectors.Count);
        return order._order;
    }

    private void SplitIntoBlocks(int start, int count)
    {
        if (count <= ItemBlocks.Size)
        {
            return;
        }

        var dimension = FindWidestDimension(start, count);
        for (var position = start; position < start + count; position++)
        {
            _sortKeys[position] = _vectors[_order[position]][dimension];
        }

        Array.Sort(_sortKeys, _order, start, count);
        var firstHalf = ItemBlocks.CountFor(count) / 2 * ItemBlocks.Size;
        SplitIntoBlocks(start, firstHalf);
        SplitIntoBlocks(start + firstHalf, count - firstHalf);
    }

    private int FindWidestDimension(int start, int count)
    {
        var lowest = _vectors[_order[start]].ToArray();
        var highest = _vectors[_order[start]].ToArray();
        for (var position = start + 1; position < start + count; position++)
        {
            var vector = _vectors[_order[position]];
            for (var dimension = 0; dimension < vector.Length; dimension++)
            {
                lowest[dimension] = Math.Min(lowest[dimension], vector[dimension]);
                highest[dimension] = Math.Max(highest[dimension], vector[dimension]);
            }
        }

        var widest = 0;
        for (var dimension = 1; dimension < lowest.Length; dimension++)
        {
            if (highest[dimension] - lowest[dimension] > highest[widest] - lowest[widest])
            {
                widest = dimension;
            }
        }

        return widest;
    }
}
