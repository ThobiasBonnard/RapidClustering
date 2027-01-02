using System.Numerics;
using System.Runtime.CompilerServices;

namespace RapidClustering;

internal sealed class ItemVectors<T>(IReadOnlyList<float[]> values, Func<T, float[]> measure, long allocatedBytes)
{

    public IReadOnlyList<float[]> Values => values;

    public long AllocatedBytes => allocatedBytes;

    public Func<T, float[]> Measure => measure;
}

internal static class ItemVectors
{
    private const int BytesPerArrayObject = 3 * sizeof(long);
    private const int NewItem = -1;

    public static ItemVectors<T> Measure<T, TNumber>(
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
        var measureVector = converted.Measure;
        return new ItemVectors<T>(
            converted.Values,
            item => measureVector(features(item)),
            converted.AllocatedBytes + BytesOfArray<TNumber[]>(vectors.Length));
    }

    public static ItemVectors<TNumber[]> Convert<TNumber>(
        IReadOnlyList<TNumber[]> vectors,
        bool scale,
        string parameterName)
        where TNumber : INumber<TNumber>
    {
        var length = vectors.Count == 0 ? 0 : vectors[0]?.Length ?? 0;
        for (var index = 0; index < vectors.Count; index++)
        {
            ThrowIfInvalid(vectors[index], length, index, parameterName);
        }

        if (!scale && vectors is IReadOnlyList<float[]> alreadyConverted)
        {
            return new ItemVectors<TNumber[]>(alreadyConverted, KeepNewVector, 0);
        }

        var units = scale ? FeatureUnits.MakeEqual(vectors, length) : FeatureUnits.Keep(vectors, length);
        var converted = new float[vectors.Count][];
        for (var index = 0; index < converted.Length; index++)
        {
            converted[index] = units.Measure(vectors[index]);
        }

        return new ItemVectors<TNumber[]>(
            converted,
            MeasureNewVector,
            BytesOfArray<float[]>(converted.Length)
                + (converted.Length * BytesOfArray<float>(length))
                + (2 * BytesOfArray<double>(length)));

        float[] MeasureNewVector(TNumber[] vector)
        {
            ThrowIfInvalid(vector, length, NewItem, "item");
            return units.Measure(vector);
        }

        float[] KeepNewVector(TNumber[] vector)
        {
            ThrowIfInvalid(vector, length, NewItem, "item");
            return (float[])(object)vector;
        }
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

    private static void ThrowIfInvalid<TNumber>(TNumber[]? vector, int length, int index, string parameterName)
        where TNumber : INumber<TNumber>
    {
        if (vector is null)
        {
            throw new ArgumentException($"The vector of {NameOf(index)} is null.", parameterName);
        }

        if (vector.Length != length)
        {
            throw new ArgumentException(
                $"The vectors must have the same length, but item 0 has {length} values and {NameOf(index)} " +
                $"has {vector.Length}.",
                parameterName);
        }

        foreach (var value in vector)
        {
            if (!(Math.Abs(double.CreateSaturating(value)) <= float.MaxValue))
            {
                throw new ArgumentException(
                    $"The vector of {NameOf(index)} has the value {value}. Values must be between {-float.MaxValue} " +
                    $"and {float.MaxValue}.",
                    parameterName);
            }
        }
    }

    private static string NameOf(int index) => index == NewItem ? "the new item" : $"item {index}";

    private static long BytesOfArray<TElement>(int length) =>
        BytesPerArrayObject + (((((long)length * Unsafe.SizeOf<TElement>()) + sizeof(long) - 1) / sizeof(long)) * sizeof(long));
}
