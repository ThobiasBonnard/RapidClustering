using System.Numerics;

namespace RapidClustering;

internal static class IndexExtensions
{
    public static ReadOnlySpan<int> DrawToFront(this Random random, int[] indices, int drawCount)
    {
        for (var drawn = 0; drawn < drawCount; drawn++)
        {
            var swappedWith = random.Next(drawn, indices.Length);
            (indices[drawn], indices[swappedWith]) = (indices[swappedWith], indices[drawn]);
        }

        return indices.AsSpan(0, drawCount);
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
