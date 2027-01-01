namespace RapidClustering;

internal static class ItemBlocks
{
    public const int Size = 64;

    public static int CountFor(int itemCount) => (itemCount + Size - 1) / Size;

    public static (int Start, int End) RangeOf(int block, int itemCount) =>
        (block * Size, (int)Math.Min(itemCount, (block + 1L) * Size));
}
