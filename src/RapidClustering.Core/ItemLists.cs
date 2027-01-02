namespace RapidClustering;

internal static class ItemLists
{
    public static IReadOnlyList<T> ToReadOnlyList<T>(this IEnumerable<T> items) =>
        items as IReadOnlyList<T> ?? [.. items];

    public static T[][] SplitByGroup<T>(this IReadOnlyList<T> items, int[] groupOfItems, int firstGroup, int groupCount)
    {
        var sizes = new int[groupCount];
        foreach (var group in groupOfItems)
        {
            sizes[group - firstGroup]++;
        }

        var groups = new T[groupCount][];
        for (var group = 0; group < groupCount; group++)
        {
            groups[group] = new T[sizes[group]];
        }

        for (var index = groupOfItems.Length - 1; index >= 0; index--)
        {
            var group = groupOfItems[index] - firstGroup;
            groups[group][--sizes[group]] = items[index];
        }

        return groups;
    }
}
