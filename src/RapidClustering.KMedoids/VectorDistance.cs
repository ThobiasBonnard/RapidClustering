using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace RapidClustering;

/// <summary>
/// Distances between two vectors of the same length, computed with SIMD instructions.
/// </summary>
/// <remarks>
/// They compute with 32-bit numbers. The relative difference with a 64-bit computation is less than 0.001%
/// for vectors of up to 10,000 values. They can be called from several threads at once.
/// </remarks>
public static class VectorDistance
{
    private const int UnrolledVectors = 4;

    private interface ITerm
    {
        public static abstract Vector256<float> Of(Vector256<float> difference);

        public static abstract float Of(float difference);
    }

    /// <summary>
    /// The Euclidean distance: the square root of the sum of the squared differences.
    /// </summary>
    /// <param name="a">The first vector.</param>
    /// <param name="b">The second vector.</param>
    /// <returns>The distance between the two vectors.</returns>
    /// <exception cref="ArgumentNullException">A vector is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The vectors do not have the same length.</exception>
    public static double Euclidean(float[] a, float[] b) => MathF.Sqrt(SumOverDifferences<Square>(a, b));

    /// <summary>
    /// The squared Euclidean distance: the sum of the squared differences.
    /// </summary>
    /// <param name="a">The first vector.</param>
    /// <param name="b">The second vector.</param>
    /// <returns>The distance between the two vectors.</returns>
    /// <exception cref="ArgumentNullException">A vector is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The vectors do not have the same length.</exception>
    public static double SquaredEuclidean(float[] a, float[] b) => SumOverDifferences<Square>(a, b);

    /// <summary>
    /// The Manhattan distance: the sum of the absolute differences.
    /// </summary>
    /// <param name="a">The first vector.</param>
    /// <param name="b">The second vector.</param>
    /// <returns>The distance between the two vectors.</returns>
    /// <exception cref="ArgumentNullException">A vector is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The vectors do not have the same length.</exception>
    public static double Manhattan(float[] a, float[] b) => SumOverDifferences<Magnitude>(a, b);

    private static float SumOverDifferences<TTerm>(float[] a, float[] b)
        where TTerm : struct, ITerm
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        ThrowIfLengthsDiffer(a.Length, b.Length);

        ref var firstOfA = ref MemoryMarshal.GetArrayDataReference(a);
        ref var firstOfB = ref MemoryMarshal.GetArrayDataReference(b);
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

    private static void ThrowIfLengthsDiffer(int firstLength, int secondLength)
    {
        if (firstLength != secondLength)
        {
            throw new ArgumentException(
                $"The vectors must have the same length, but they have {firstLength} and {secondLength} values.");
        }
    }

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
