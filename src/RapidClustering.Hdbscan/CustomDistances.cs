namespace RapidClustering;

internal readonly struct CustomDistances<T>(IReadOnlyList<T> items, Func<T, T, double> distance) : IIndexedDistances
{
    private readonly ItemDistances<T> _distances = new([.. items], distance);

    public static bool KnowsFarBlocks => false;

    public int ItemCount => _distances.ItemCount;

    public int OriginalIndexOf(int index) => index;

    public float Between(int firstIndex, int secondIndex) =>
        (float)_distances.Between(_distances[firstIndex], firstIndex, _distances[secondIndex], secondIndex);

    public float SmallestPossibleToBlock(int index, int block) => 0;

    public float SmallestPossibleBetweenBlocks(int firstBlock, int secondBlock) => 0;
}
