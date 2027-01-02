using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace RapidClustering;

internal sealed class SwapSearch
{
    private const double SmallestRelativeGainAboveRounding = 1e-9;
    private const int DistancesPerBlock = 32_768;

    private readonly SampledDistances _distances;
    private readonly double[] _weights;
    private readonly int[] _medoids;
    private readonly bool[] _isMedoid;
    private readonly int[] _nearestCluster;
    private readonly float[] _nearestDistance;
    private readonly float[] _secondNearestDistance;
    private readonly double[] _removalCost;
    private readonly WorkerTeam _team;
    private readonly Action<int> _searchBlocks;
    private readonly double[][] _removalCostWithCandidate;
    private readonly int _candidatesPerBlock;
    private double _totalDistance;
    private int _nextCandidate;
    private int _firstUsefulCandidate;

    public SwapSearch(SampledDistances distances, int clusterCount, WorkerTeam team)
    {
        _distances = distances;
        _weights = distances.SampleWeights;
        _medoids = new int[clusterCount];
        _isMedoid = new bool[distances.ItemCount];
        _nearestCluster = new int[distances.SampleSize];
        _nearestDistance = new float[distances.SampleSize];
        _secondNearestDistance = new float[distances.SampleSize];
        _removalCost = new double[clusterCount];
        _team = team;
        _searchBlocks = SearchBlocks;
        _candidatesPerBlock = Math.Max(1, DistancesPerBlock / distances.SampleSize);
        _removalCostWithCandidate = new double[team.Size][];
        for (var worker = 0; worker < team.Size; worker++)
        {
            _removalCostWithCandidate[worker] = new double[clusterCount];
        }
    }

    public ReadOnlySpan<int> Medoids => _medoids;

    public double SwapWhileItHelps(ReadOnlySpan<int> initialMedoids, int maxPasses)
    {
        StartFrom(initialMedoids);
        var candidatesSinceLastSwap = 0;
        for (var pass = 0; pass < maxPasses; pass++)
        {
            var candidate = 0;
            while (candidate < _distances.ItemCount)
            {
                var end = Math.Min(_distances.ItemCount, candidate + _distances.ItemCount - candidatesSinceLastSwap);
                var useful = FindFirstUsefulCandidate(candidate, end);
                if (useful < end)
                {
                    SwapIn(useful);
                    candidatesSinceLastSwap = 0;
                    candidate = useful + 1;
                    continue;
                }

                candidatesSinceLastSwap += end - candidate;
                candidate = end;
                if (candidatesSinceLastSwap == _distances.ItemCount)
                {
                    return _totalDistance;
                }
            }
        }

        return _totalDistance;
    }

    private void StartFrom(ReadOnlySpan<int> initialMedoids)
    {
        initialMedoids.CopyTo(_medoids);
        Array.Clear(_isMedoid);
        foreach (var medoid in _medoids)
        {
            _isMedoid[medoid] = true;
        }

        FindTwoNearestMedoids();
        ComputeRemovalCosts();
    }

    private int FindFirstUsefulCandidate(int start, int end)
    {
        var endOfFirstBlock = _team.Size == 1 ? end : Math.Min(end, start + _candidatesPerBlock);
        for (var candidate = start; candidate < endOfFirstBlock; candidate++)
        {
            if (IsUseful(candidate, _removalCostWithCandidate[0]))
            {
                return candidate;
            }
        }

        if (endOfFirstBlock == end)
        {
            return end;
        }

        _nextCandidate = endOfFirstBlock;
        _firstUsefulCandidate = end;
        _team.Run(_searchBlocks);
        return _firstUsefulCandidate;
    }

    private void SearchBlocks(int worker)
    {
        while (true)
        {
            var end = Interlocked.Add(ref _nextCandidate, _candidatesPerBlock);
            for (var candidate = end - _candidatesPerBlock; candidate < end; candidate++)
            {
                if (candidate >= Volatile.Read(ref _firstUsefulCandidate))
                {
                    return;
                }

                if (IsUseful(candidate, _removalCostWithCandidate[worker]))
                {
                    KeepFirstUsefulCandidate(candidate);
                    return;
                }
            }
        }
    }

    private void KeepFirstUsefulCandidate(int candidate)
    {
        var known = Volatile.Read(ref _firstUsefulCandidate);
        while (candidate < known)
        {
            var seen = Interlocked.CompareExchange(ref _firstUsefulCandidate, candidate, known);
            if (seen == known)
            {
                return;
            }

            known = seen;
        }
    }

    private bool IsUseful(int candidate, double[] removalCostWithCandidate)
    {
        if (_isMedoid[candidate])
        {
            return false;
        }

        var additionCost = ComputeCostsWithCandidate(candidate, removalCostWithCandidate);
        var gain = -(additionCost + removalCostWithCandidate[removalCostWithCandidate.IndexOfSmallest()]);
        return gain > SmallestRelativeGainAboveRounding * _totalDistance;
    }

    private void SwapIn(int candidate)
    {
        var removalCostWithCandidate = _removalCostWithCandidate[0];
        ComputeCostsWithCandidate(candidate, removalCostWithCandidate);
        ReplaceMedoid(removalCostWithCandidate.IndexOfSmallest(), candidate);
    }

    private double ComputeCostsWithCandidate(int candidate, double[] removalCostWithCandidate)
    {
        _removalCost.CopyTo(removalCostWithCandidate, 0);
        var additionCost = 0.0;
        var candidateDistances = _distances.From(candidate);
        ref var firstCandidateDistance = ref MemoryMarshal.GetReference(candidateDistances);
        ref var firstSecondNearest = ref MemoryMarshal.GetArrayDataReference(_secondNearestDistance);
        var sampled = 0;
        for (; sampled <= candidateDistances.Length - Vector256<float>.Count; sampled += Vector256<float>.Count)
        {
            var closerThanSecondNearest = Vector256.LessThan(
                Vector256.LoadUnsafe(ref firstCandidateDistance, (nuint)sampled),
                Vector256.LoadUnsafe(ref firstSecondNearest, (nuint)sampled)).ExtractMostSignificantBits();
            for (; closerThanSecondNearest != 0; closerThanSecondNearest &= closerThanSecondNearest - 1)
            {
                var closer = sampled + BitOperations.TrailingZeroCount(closerThanSecondNearest);
                additionCost += AddCandidate(closer, candidateDistances[closer], removalCostWithCandidate);
            }
        }

        for (; sampled < candidateDistances.Length; sampled++)
        {
            if (candidateDistances[sampled] < _secondNearestDistance[sampled])
            {
                additionCost += AddCandidate(sampled, candidateDistances[sampled], removalCostWithCandidate);
            }
        }

        return additionCost;
    }

    private double AddCandidate(int sampled, double candidateDistance, double[] removalCostWithCandidate)
    {
        double nearest = _nearestDistance[sampled];
        double secondNearest = _secondNearestDistance[sampled];
        var weight = _weights[sampled];
        removalCostWithCandidate[_nearestCluster[sampled]] -=
            weight * (secondNearest - Math.Max(nearest, candidateDistance));
        return weight * Math.Min(0, candidateDistance - nearest);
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
