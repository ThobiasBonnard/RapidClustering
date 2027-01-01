namespace RapidClustering;

internal sealed class SwapSearch
{
    private const double SmallestRelativeGainAboveRounding = 1e-9;

    private readonly SampledDistances _distances;
    private readonly double[] _weights;
    private readonly int[] _medoids;
    private readonly bool[] _isMedoid;
    private readonly int[] _nearestCluster;
    private readonly float[] _nearestDistance;
    private readonly float[] _secondNearestDistance;
    private readonly double[] _removalCost;
    private readonly double[] _removalCostWithCandidate;
    private double _totalDistance;

    public SwapSearch(SampledDistances distances, int[] initialMedoids)
    {
        _distances = distances;
        _weights = distances.SampleWeights;
        _medoids = initialMedoids;
        _isMedoid = new bool[distances.ItemCount];
        _nearestCluster = new int[distances.SampleSize];
        _nearestDistance = new float[distances.SampleSize];
        _secondNearestDistance = new float[distances.SampleSize];
        _removalCost = new double[initialMedoids.Length];
        _removalCostWithCandidate = new double[initialMedoids.Length];

        foreach (var medoid in initialMedoids)
        {
            _isMedoid[medoid] = true;
        }

        FindTwoNearestMedoids();
        ComputeRemovalCosts();
    }

    public int[] SwapWhileItHelps(int maxPasses)
    {
        var candidatesSinceLastSwap = 0;
        for (var pass = 0; pass < maxPasses; pass++)
        {
            for (var candidate = 0; candidate < _distances.ItemCount; candidate++)
            {
                candidatesSinceLastSwap = TrySwapIn(candidate) ? 0 : candidatesSinceLastSwap + 1;
                if (candidatesSinceLastSwap == _distances.ItemCount)
                {
                    return _medoids;
                }
            }
        }

        return _medoids;
    }

    private bool TrySwapIn(int candidate)
    {
        if (_isMedoid[candidate])
        {
            return false;
        }

        var additionCost = ComputeCostsWithCandidate(candidate);
        var cheapestToRemove = _removalCostWithCandidate.IndexOfSmallest();
        var gain = -(additionCost + _removalCostWithCandidate[cheapestToRemove]);
        if (gain <= SmallestRelativeGainAboveRounding * _totalDistance)
        {
            return false;
        }

        ReplaceMedoid(cheapestToRemove, candidate);
        return true;
    }

    private double ComputeCostsWithCandidate(int candidate)
    {
        _removalCost.CopyTo(_removalCostWithCandidate, 0);
        var additionCost = 0.0;
        var candidateDistances = _distances.From(candidate);
        for (var sampled = 0; sampled < candidateDistances.Length; sampled++)
        {
            double candidateDistance = candidateDistances[sampled];
            double secondNearest = _secondNearestDistance[sampled];
            if (candidateDistance >= secondNearest)
            {
                continue;
            }

            double nearest = _nearestDistance[sampled];
            var weight = _weights[sampled];
            additionCost += weight * Math.Min(0, candidateDistance - nearest);
            _removalCostWithCandidate[_nearestCluster[sampled]] -=
                weight * (secondNearest - Math.Max(nearest, candidateDistance));
        }

        return additionCost;
    }

    private void ReplaceMedoid(int cluster, int newMedoid)
    {
        _isMedoid[_medoids[cluster]] = false;
        _isMedoid[newMedoid] = true;
        _medoids[cluster] = newMedoid;
        FindTwoNearestMedoids();
        ComputeRemovalCosts();
    }

    private void FindTwoNearestMedoids()
    {
        Array.Fill(_nearestDistance, float.PositiveInfinity);
        Array.Fill(_secondNearestDistance, float.PositiveInfinity);
        for (var cluster = 0; cluster < _medoids.Length; cluster++)
        {
            var medoidDistances = _distances.From(_medoids[cluster]);
            for (var sampled = 0; sampled < medoidDistances.Length; sampled++)
            {
                var distance = medoidDistances[sampled];
                if (distance < _nearestDistance[sampled])
                {
                    _secondNearestDistance[sampled] = _nearestDistance[sampled];
                    _nearestDistance[sampled] = distance;
                    _nearestCluster[sampled] = cluster;
                }
                else if (distance < _secondNearestDistance[sampled])
                {
                    _secondNearestDistance[sampled] = distance;
                }
            }
        }
    }

    private void ComputeRemovalCosts()
    {
        _totalDistance = 0;
        Array.Clear(_removalCost);
        for (var sampled = 0; sampled < _weights.Length; sampled++)
        {
            double nearest = _nearestDistance[sampled];
            _totalDistance += _weights[sampled] * nearest;
            _removalCost[_nearestCluster[sampled]] += _weights[sampled] * (_secondNearestDistance[sampled] - nearest);
        }
    }
}
