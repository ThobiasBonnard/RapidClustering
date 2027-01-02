namespace RapidClustering;

internal sealed class ItemDistances<T>(IReadOnlyList<T> items, Func<T, T, double> distance)
{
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
        if (ItemDistances.IsValid(value))
        {
            return value;
        }

        throw ItemDistances.Invalid(value, $"items {firstIndex} and {secondIndex}");
    }
}

internal static class ItemDistances
{
    private const double LargestStorableDistance = float.MaxValue;

    public static bool IsValid(double distance) => distance is >= 0 and <= LargestStorableDistance;

    public static ArgumentException Invalid(double distance, string items) =>
        new(
            $"The distance between {items} is {distance}. Distances must be between 0 and {LargestStorableDistance}.",
            nameof(distance));
}
