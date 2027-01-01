using System.Runtime.Intrinsics;

namespace RapidClustering;

internal readonly struct EuclideanDistances : IIndexedDistances
{
    private readonly float[] _values;
    private readonly int _paddedLength;

    private EuclideanDistances(float[] values, int paddedLength, int itemCount)
    {
        _values = values;
        _paddedLength = paddedLength;
        ItemCount = itemCount;
    }

    public int ItemCount { get; }

    public static EuclideanDistances Create(IReadOnlyList<float[]> vectors)
    {
        var length = vectors.Count == 0 ? 0 : vectors[0]?.Length ?? 0;
        var width = Vector256<float>.Count;
        var paddedLength = (length + width - 1) / width * width;
        var values = new float[checked(vectors.Count * paddedLength)];
        for (var index = 0; index < vectors.Count; index++)
        {
            ThrowIfInvalid(vectors[index], index, length);
            vectors[index].CopyTo(values, index * paddedLength);
        }

        return new EuclideanDistances(values, paddedLength, vectors.Count);
    }

    public float Between(int firstIndex, int secondIndex) =>
        Math.Min(
            float.MaxValue,
            MathF.Sqrt(VectorSum.OfSquaredDifferences(ValuesOf(firstIndex), ValuesOf(secondIndex))));

    private static void ThrowIfInvalid(float[]? vector, int index, int length)
    {
        if (vector is null)
        {
            throw new ArgumentException($"Vector {index} is null.", "vectors");
        }

        if (vector.Length != length)
        {
            throw new ArgumentException(
                $"The vectors must have the same length, but vector 0 has {length} values and vector {index} has " +
                $"{vector.Length}.",
                "vectors");
        }

        foreach (var value in vector)
        {
            if (!float.IsFinite(value))
            {
                throw new ArgumentException($"Vector {index} has a value that is not finite: {value}.", "vectors");
            }
        }
    }

    private ReadOnlySpan<float> ValuesOf(int index) => _values.AsSpan(index * _paddedLength, _paddedLength);
}
