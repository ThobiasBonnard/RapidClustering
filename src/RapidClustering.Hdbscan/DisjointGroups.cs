namespace RapidClustering;

internal sealed class DisjointGroups(int itemCount)
{
    private readonly int[] _parents = [.. Enumerable.Range(0, itemCount)];
    private readonly int[] _sizes = [.. Enumerable.Repeat(1, itemCount)];

    public int Find(int item)
    {
        while (_parents[item] != item)
        {
            _parents[item] = _parents[_parents[item]];
            item = _parents[item];
        }

        return item;
    }

    public int Merge(int firstGroup, int secondGroup)
    {
        var (larger, smaller) = _sizes[firstGroup] >= _sizes[secondGroup]
            ? (firstGroup, secondGroup)
            : (secondGroup, firstGroup);
        _parents[smaller] = larger;
        _sizes[larger] += _sizes[smaller];
        return larger;
    }
}
