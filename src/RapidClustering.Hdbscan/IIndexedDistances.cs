namespace RapidClustering;

internal interface IIndexedDistances
{
    public static abstract bool KnowsFarBlocks { get; }

    public int ItemCount { get; }

    public int OriginalIndexOf(int index);

    public float Between(int firstIndex, int secondIndex);

    public float SmallestPossibleToBlock(int index, int block);

    public float SmallestPossibleBetweenBlocks(int firstBlock, int secondBlock);
}
