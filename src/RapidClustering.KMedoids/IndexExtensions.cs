using System.Numerics;

namespace RapidClustering;

internal static class IndexExtensions
{
    public static int[] DrawDistinctIndices(this Random random, int itemCount, int drawCount)
    {
        var indices = Enumerable.Range(0, itemCount).ToArray();
        for (var drawn = 0; drawn < drawCount; drawn++)
        {
            var swappedWith = random.Next(drawn, itemCount);
            (indices[drawn], indices[swappedWith]) = (indices[swappedWith], indices[drawn]);
        }

        return indices[..drawCount];
    }

    public static int IndexOfSmallest(this double[] values) => IndexOfSmallest<double>(values);

    public static int IndexOfSmallest<T>(this ReadOnlySpan<T> values)
        where T : INumber<T>
    {
        var smallest = 0;
        for (var index = 1; index < values.Length; index++)
        {
            if (values[index] < values[smallest])
            {
                smallest = index;
            }
        }

        return smallest;
    }
}
