namespace RapidClustering;

internal readonly struct CustomDistances<T>(IReadOnlyList<T> items, Func<T, T, double> distance) : IIndexedDistances
{
    private readonly ItemDistances<T> _distances = new([.. items], distance);

    public int ItemCount => _distances.ItemCount;

    public float Between(int firstIndex, int secondIndex) =>
        (float)_distances.Between(_distances[firstIndex], firstIndex, _distances[secondIndex], secondIndex);
}
