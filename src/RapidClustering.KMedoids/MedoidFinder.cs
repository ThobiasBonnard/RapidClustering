namespace RapidClustering;

internal sealed class MedoidFinder<T, TCompared>(
    TCompared[] medoids,
    Func<T, TCompared> prepare,
    Func<TCompared, TCompared, double> distance)
{
    public int FindNearest(T item)
    {
        var prepared = prepare(item);
        var nearest = 0;
        var nearestDistance = double.PositiveInfinity;
        for (var cluster = 0; cluster < medoids.Length; cluster++)
        {
            var value = distance(prepared, medoids[cluster]);
            if (!ItemDistances.IsValid(value))
            {
                throw ItemDistances.Invalid(value, $"the new item and medoid {cluster}");
            }

            if (value < nearestDistance)
            {
                nearest = cluster;
                nearestDistance = value;
            }
        }

        return nearest;
    }
}
