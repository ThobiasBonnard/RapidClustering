namespace RapidClustering;

internal sealed class ItemDistances<T>(IReadOnlyList<T> items, Func<T, T, double> distance)
{
    private const double LargestStorableDistance = float.MaxValue;

    public int ItemCount => items.Count;

    public double Between(int firstItem, int secondItem)
    {
        var value = distance(items[firstItem], items[secondItem]);
        if (value is >= 0 and <= LargestStorableDistance)
        {
            return value;
        }

        throw new ArgumentException(
            $"The distance between items {firstItem} and {secondItem} is {value}. " +
            $"Distances must be between 0 and {LargestStorableDistance}.",
            nameof(distance));
    }
}
