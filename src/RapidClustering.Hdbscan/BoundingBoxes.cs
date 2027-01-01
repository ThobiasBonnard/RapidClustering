using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace RapidClustering;

internal sealed class BoundingBoxes
{
    private const float ShareKeptAfterRounding = 1 - 2e-5f;

    private readonly float[] _lowest;
    private readonly float[] _highest;
    private readonly int _paddedLength;

    private BoundingBoxes(int blockCount, int paddedLength)
    {
        _lowest = new float[blockCount * paddedLength];
        _highest = new float[blockCount * paddedLength];
        _paddedLength = paddedLength;
    }

    public static BoundingBoxes Around(float[] values, int paddedLength, int itemCount)
    {
        var boxes = new BoundingBoxes(ItemBlocks.CountFor(itemCount), paddedLength);
        for (var block = 0; block < ItemBlocks.CountFor(itemCount); block++)
        {
            var (start, end) = ItemBlocks.RangeOf(block, itemCount);
            var lowest = boxes._lowest.AsSpan(block * paddedLength, paddedLength);
            var highest = boxes._highest.AsSpan(block * paddedLength, paddedLength);
            values.AsSpan(start * paddedLength, paddedLength).CopyTo(lowest);
            values.AsSpan(start * paddedLength, paddedLength).CopyTo(highest);
            for (var item = start + 1; item < end; item++)
            {
                Extend(lowest, highest, values.AsSpan(item * paddedLength, paddedLength));
            }
        }

        return boxes;
    }

    public float SmallestDistanceTo(ReadOnlySpan<float> vector, int block) =>
        SmallestDistance(vector, vector, LowestOf(block), HighestOf(block));

    public float SmallestDistanceBetween(int firstBlock, int secondBlock) =>
        SmallestDistance(LowestOf(firstBlock), HighestOf(firstBlock), LowestOf(secondBlock), HighestOf(secondBlock));

    private static void Extend(Span<float> lowest, Span<float> highest, ReadOnlySpan<float> vector)
    {
        for (var dimension = 0; dimension < vector.Length; dimension++)
        {
            lowest[dimension] = Math.Min(lowest[dimension], vector[dimension]);
            highest[dimension] = Math.Max(highest[dimension], vector[dimension]);
        }
    }

    private static float SmallestDistance(
        ReadOnlySpan<float> firstLowest,
        ReadOnlySpan<float> firstHighest,
        ReadOnlySpan<float> secondLowest,
        ReadOnlySpan<float> secondHighest)
    {
        var sum = Vector256<float>.Zero;
        for (var position = 0; position < firstLowest.Length; position += Vector256<float>.Count)
        {
            var gap = Vector256.Max(
                VectorAt(secondLowest, position) - VectorAt(firstHighest, position),
                VectorAt(firstLowest, position) - VectorAt(secondHighest, position));
            var positiveGap = Vector256.Max(gap, Vector256<float>.Zero);
            sum += positiveGap * positiveGap;
        }

        return Math.Min(float.MaxValue, MathF.Sqrt(Vector256.Sum(sum))) * ShareKeptAfterRounding;
    }

    private static Vector256<float> VectorAt(ReadOnlySpan<float> values, int position) =>
        Vector256.LoadUnsafe(ref MemoryMarshal.GetReference(values), (nuint)position);

    private ReadOnlySpan<float> LowestOf(int block) => _lowest.AsSpan(block * _paddedLength, _paddedLength);

    private ReadOnlySpan<float> HighestOf(int block) => _highest.AsSpan(block * _paddedLength, _paddedLength);
}
