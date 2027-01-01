namespace RapidClustering;

internal interface IIndexedDistances
{
    public int ItemCount { get; }

    public float Between(int firstIndex, int secondIndex);
}
