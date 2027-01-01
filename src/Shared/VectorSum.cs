using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace RapidClustering;

internal static class VectorSum
{
    private const int UnrolledVectors = 4;

    private interface ITerm
    {
        public static abstract Vector256<float> Of(Vector256<float> difference);

        public static abstract float Of(float difference);
    }

    public static float OfSquaredDifferences(ReadOnlySpan<float> a, ReadOnlySpan<float> b) =>
        OverDifferences<Square>(a, b);

    public static float OfAbsoluteDifferences(ReadOnlySpan<float> a, ReadOnlySpan<float> b) =>
        OverDifferences<Magnitude>(a, b);

    private static float OverDifferences<TTerm>(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
        where TTerm : struct, ITerm
    {
        ref var firstOfA = ref MemoryMarshal.GetReference(a);
        ref var firstOfB = ref MemoryMarshal.GetReference(b);
        var width = Vector256<float>.Count;
        var position = 0;
        var sum = Vector256<float>.Zero;
        if (a.Length >= UnrolledVectors * width)
        {
            var secondSum = Vector256<float>.Zero;
            var thirdSum = Vector256<float>.Zero;
            var fourthSum = Vector256<float>.Zero;
            for (; position <= a.Length - (UnrolledVectors * width); position += UnrolledVectors * width)
            {
                sum += TermsAt<TTerm>(ref firstOfA, ref firstOfB, position);
                secondSum += TermsAt<TTerm>(ref firstOfA, ref firstOfB, position + width);
                thirdSum += TermsAt<TTerm>(ref firstOfA, ref firstOfB, position + (2 * width));
                fourthSum += TermsAt<TTerm>(ref firstOfA, ref firstOfB, position + (3 * width));
            }

            sum = sum + secondSum + (thirdSum + fourthSum);
        }

        for (; position <= a.Length - width; position += width)
        {
            sum += TermsAt<TTerm>(ref firstOfA, ref firstOfB, position);
        }

        var total = Vector256.Sum(sum);
        for (; position < a.Length; position++)
        {
            total += TTerm.Of(a[position] - b[position]);
        }

        return total;
    }

    private static Vector256<float> TermsAt<TTerm>(ref float firstOfA, ref float firstOfB, int position)
        where TTerm : struct, ITerm =>
        TTerm.Of(
            Vector256.LoadUnsafe(ref firstOfA, (nuint)position) - Vector256.LoadUnsafe(ref firstOfB, (nuint)position));

    private readonly struct Square : ITerm
    {
        public static Vector256<float> Of(Vector256<float> difference) => difference * difference;

        public static float Of(float difference) => difference * difference;
    }

    private readonly struct Magnitude : ITerm
    {
        public static Vector256<float> Of(Vector256<float> difference) => Vector256.Abs(difference);

        public static float Of(float difference) => MathF.Abs(difference);
    }
}
