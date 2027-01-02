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

    public static ItemVectors Measure<T, TNumber>(
        IReadOnlyList<T> items,
        Func<T, TNumber[]> features,
        bool scale)
        where TNumber : INumber<TNumber>
    {
        var vectors = new TNumber[items.Count][];
        for (var index = 0; index < vectors.Length; index++)
        {
            vectors[index] = features(items[index]);
        }

        var converted = Convert(vectors, scale, nameof(features));
        return new ItemVectors(converted.Values, converted.AllocatedBytes + BytesOfArray<TNumber[]>(vectors.Length));
    }

    public static ItemVectors Convert<TNumber>(
        IReadOnlyList<TNumber[]> vectors,
        bool scale,
        string parameterName)
        where TNumber : INumber<TNumber>
    {
        var length = vectors.Count == 0 ? 0 : vectors[0]?.Length ?? 0;
        for (var index = 0; index < vectors.Count; index++)
        {
            ThrowIfInvalid(vectors[index], index, length, parameterName);
        }

        if (!scale && vectors is IReadOnlyList<float[]> alreadyConverted)
        {
            return new ItemVectors(alreadyConverted, 0);
        }

        var units = scale ? FeatureUnits.MakeEqual(vectors, length) : FeatureUnits.Keep(vectors, length);
        var converted = new float[vectors.Count][];
        for (var index = 0; index < converted.Length; index++)
        {
            converted[index] = units.Measure(vectors[index]);
        }

        return new ItemVectors(
            converted,
            BytesOfArray<float[]>(converted.Length)
                + (converted.Length * BytesOfArray<float>(length))
                + (2 * BytesOfArray<double>(length)));
    }

    public static void ThrowIfScaledWithoutFeatures(bool scaleFeatures)
    {
        if (scaleFeatures)
        {
            throw new ArgumentException(
                "Only features and vectors can be scaled. A distance function compares the items as they are.",
                "ScaleFeatures");
        }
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
            if (!(Math.Abs(double.CreateSaturating(value)) <= float.MaxValue))
            {
                throw new ArgumentException(
                    $"Item {index} has the value {value}. Values must be between {-float.MaxValue} and " +
                    $"{float.MaxValue}.",
                    parameterName);
            }
        }
    }

    private static long BytesOfArray<TElement>(int length) =>
        BytesPerArrayObject + (((((long)length * Unsafe.SizeOf<TElement>()) + sizeof(long) - 1) / sizeof(long)) * sizeof(long));
}
