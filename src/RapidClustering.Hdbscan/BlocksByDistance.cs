namespace RapidClustering;

internal sealed class BlocksByDistance
{
    private readonly int[] _blocks;
    private readonly float[] _smallestPossibleDistances;

    public BlocksByDistance(int itemCount)
    {
        Count = ItemBlocks.CountFor(itemCount);
        _blocks = [.. Enumerable.Range(0, Count)];
        _smallestPossibleDistances = new float[Count];
    }

    public int Count { get; }

    public (int Block, float SmallestPossibleDistance) this[int position] =>
        (_blocks[position], _smallestPossibleDistances[position]);

    public void SortFrom<TDistances>(TDistances distances, int block)
        where TDistances : struct, IIndexedDistances
    {
        if (!TDistances.KnowsFarBlocks)
        {
            return;
        }

        for (var other = 0; other < Count; other++)
        {
            _blocks[other] = other;
            _smallestPossibleDistances[other] = distances.SmallestPossibleBetweenBlocks(block, other);
        }

        Array.Sort(_smallestPossibleDistances, _blocks);
    }
}
