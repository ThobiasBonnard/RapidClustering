using System.Numerics;
using System.Runtime.CompilerServices;

namespace RapidClustering;

internal readonly struct ItemVectors
{
    private const int BytesPerArrayObject = 3 * sizeof(long);

    private ItemVectors(IReadOnlyList<float[]> values, long allocatedBytes)
    {
        Values = values;
        AllocatedBytes = allocatedBytes;
    }

    public IReadOnlyList<float[]> Values { get; }

    public long AllocatedBytes { get; }

    public static ItemVectors Measure<T, TNumber>(IReadOnlyList<T> items, Func<T, TNumber[]> features)
        where TNumber : INumber<TNumber>
    {
        var vectors = new TNumber[items.Count][];
        for (var index = 0; index < vectors.Length; index++)
        {
            vectors[index] = features(items[index]);
        }

        var converted = Convert(vectors, nameof(features));
        return new ItemVectors(converted.Values, converted.AllocatedBytes + BytesOfArray<TNumber[]>(vectors.Length));
    }

    public static ItemVectors Convert<TNumber>(IReadOnlyList<TNumber[]> vectors, string parameterName)
        where TNumber : INumber<TNumber>
    {
        var length = vectors.Count == 0 ? 0 : vectors[0]?.Length ?? 0;
        for (var index = 0; index < vectors.Count; index++)
        {
            ThrowIfInvalid(vectors[index], index, length, parameterName);
        }

        if (vectors is IReadOnlyList<float[]> alreadyConverted)
        {
            return new ItemVectors(alreadyConverted, 0);
        }

        var origin = FindOrigin(vectors, length);
        var converted = new float[vectors.Count][];
        for (var index = 0; index < converted.Length; index++)
        {
            converted[index] = MeasureFrom(origin, vectors[index]);
        }

        return new ItemVectors(
            converted,
            BytesOfArray<float[]>(converted.Length)
                + (converted.Length * BytesOfArray<float>(length))
                + BytesOfArray<double>(length));
    }

    private static double[] FindOrigin<TNumber>(IReadOnlyList<TNumber[]> vectors, int length)
        where TNumber : INumber<TNumber>
    {
        var origin = new double[length];
        for (var index = 0; index < vectors.Count; index++)
        {
            var vector = vectors[index];
            for (var dimension = 0; dimension < length; dimension++)
            {
                origin[dimension] += ToDouble(vector[dimension]);
            }
        }

        for (var dimension = 0; dimension < length; dimension++)
        {
            origin[dimension] = Math.Round(origin[dimension] / vectors.Count);
        }

        return origin;
    }

    private static float[] MeasureFrom<TNumber>(double[] origin, TNumber[] vector)
        where TNumber : INumber<TNumber>
    {
        var measured = new float[origin.Length];
        for (var dimension = 0; dimension < measured.Length; dimension++)
        {
            var value = ToDouble(vector[dimension]) - origin[dimension];
            measured[dimension] = (float)Math.Clamp(value, -float.MaxValue, float.MaxValue);
        }

        return measured;
    }

    private static void ThrowIfInvalid<TNumber>(TNumber[]? vector, int index, int length, string parameterName)
        where TNumber : INumber<TNumber>
    {
        if (vector is null)
        {
            throw new ArgumentException($"The vector of item {index} is null.", parameterName);
        }

        if (vector.Length != length)
        {
            throw new ArgumentException(
                $"The vectors must have the same length, but item 0 has {length} values and item {index} has " +
                $"{vector.Length}.",
                parameterName);
        }

        foreach (var value in vector)
        {
            if (!(Math.Abs(ToDouble(value)) <= float.MaxValue))
            {
                throw new ArgumentException(
                    $"Item {index} has the value {value}. Values must be between {-float.MaxValue} and " +
                    $"{float.MaxValue}.",
                    parameterName);
            }
        }
    }

    private static double ToDouble<TNumber>(TNumber value)
        where TNumber : INumber<TNumber> => double.CreateSaturating(value);

    private static long BytesOfArray<TElement>(int length) =>
        BytesPerArrayObject + (((((long)length * Unsafe.SizeOf<TElement>()) + sizeof(long) - 1) / sizeof(long)) * sizeof(long));
}
