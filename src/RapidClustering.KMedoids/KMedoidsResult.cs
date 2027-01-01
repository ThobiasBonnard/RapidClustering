namespace RapidClustering;

public sealed class KMedoidsResult
{
    internal KMedoidsResult(int[] medoids, int[] assignments, double totalDistance)
    {
        Medoids = Array.AsReadOnly(medoids);
        Assignments = Array.AsReadOnly(assignments);
        TotalDistance = totalDistance;
    }

    public IReadOnlyList<int> Medoids { get; }

    public IReadOnlyList<int> Assignments { get; }

    public double TotalDistance { get; }
}
