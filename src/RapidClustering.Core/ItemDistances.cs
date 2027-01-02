namespace RapidClustering;

internal sealed class ItemDistances<T>(IReadOnlyList<T> items, Func<T, T, double> distance)
{
    private const double LargestStorableDistance = float.MaxValue;

    public int ItemCount => items.Count;

    public T this[int index] => items[index];

    public void CopyTo(T[] copies, ReadOnlySpan<int> indices)
    {
        for (var position = 0; position < indices.Length; position++)
        {
            copies[position] = items[indices[position]];
        }
    }

    public double Between(T first, int firstIndex, T second, int secondIndex)
    {
        var value = distance(first, second);
        if (value is >= 0 and <= LargestStorableDistance)
        {
            return value;
        }

        throw new ArgumentException(
            $"The distance between items {firstIndex} and {secondIndex} is {value}. " +
            $"Distances must be between 0 and {LargestStorableDistance}.",
            nameof(distance));
    }
}
