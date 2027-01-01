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
    /// <summary>
    /// The Euclidean distance: the square root of the sum of the squared differences.
    /// </summary>
    /// <param name="a">The first vector.</param>
    /// <param name="b">The second vector.</param>
    /// <returns>The distance between the two vectors.</returns>
    /// <exception cref="ArgumentNullException">A vector is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The vectors do not have the same length.</exception>
    public static double Euclidean(float[] a, float[] b) =>
        MathF.Sqrt(VectorSum.OfSquaredDifferences(Validate(a, b), b));

    /// <summary>
    /// The squared Euclidean distance: the sum of the squared differences.
    /// </summary>
    /// <param name="a">The first vector.</param>
    /// <param name="b">The second vector.</param>
    /// <returns>The distance between the two vectors.</returns>
    /// <exception cref="ArgumentNullException">A vector is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The vectors do not have the same length.</exception>
    public static double SquaredEuclidean(float[] a, float[] b) =>
        VectorSum.OfSquaredDifferences(Validate(a, b), b);

    /// <summary>
    /// The Manhattan distance: the sum of the absolute differences.
    /// </summary>
    /// <param name="a">The first vector.</param>
    /// <param name="b">The second vector.</param>
    /// <returns>The distance between the two vectors.</returns>
    /// <exception cref="ArgumentNullException">A vector is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The vectors do not have the same length.</exception>
    public static double Manhattan(float[] a, float[] b) =>
        VectorSum.OfAbsoluteDifferences(Validate(a, b), b);

    private static float[] Validate(float[] a, float[] b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        return a.Length == b.Length ? a : throw LengthsDiffer(a.Length, b.Length);
    }

    private static ArgumentException LengthsDiffer(int firstLength, int secondLength) =>
        new($"The vectors must have the same length, but they have {firstLength} and {secondLength} values.");
}
