namespace RapidClustering;

internal sealed class RepeatedSearch<T>
{
    private readonly ItemDistances<T> _distances;
    private readonly SampledDistances _sampledDistances;
    private readonly T[] _sampledItems;
    private readonly int[] _medoids;
    private readonly int[] _itemsToDraw;
    private readonly SwapSearch _swapSearch;
    private readonly double[] _weightedTotals;
    private readonly int _maxPasses;
    private readonly Random _random;
    private readonly WorkerTeam _team;

    public RepeatedSearch(
        ItemDistances<T> distances,
        int clusterCount,
        int sampleSize,
        int maxPasses,
        Random random,
        WorkerTeam team)
    {
        _distances = distances;
        _sampledDistances = new SampledDistances(distances.ItemCount, sampleSize);
        _sampledItems = new T[sampleSize];
        _medoids = new int[clusterCount];
        _itemsToDraw = [.. Enumerable.Range(0, distances.ItemCount)];
        _swapSearch = new SwapSearch(_sampledDistances, clusterCount, team);
        _weightedTotals = clusterCount == 1 ? new double[distances.ItemCount] : [];
        _maxPasses = maxPasses;
        _random = random;
        _team = team;
    }

    public NearestMedoids<T> FindBest(int attempts) =>
        _sampledDistances.EveryItemIsSampled ? FindBestWithEveryItem(attempts) : FindBestWithNewSamples(attempts);

    private NearestMedoids<T> FindBestWithEveryItem(int attempts)
    {
        MeasureNewSample();
        var bestMedoids = new int[_medoids.Length];
        var smallestTotal = double.PositiveInfinity;
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            var total = FindMedoids();
            if (total < smallestTotal)
            {
                smallestTotal = total;
                _medoids.CopyTo(bestMedoids, 0);
            }
        }

        var best = new NearestMedoids<T>(_distances, _medoids.Length);
        best.Assign(bestMedoids, _team);
        return best;
    }

    private NearestMedoids<T> FindBestWithNewSamples(int attempts)
    {
        var best = new NearestMedoids<T>(_distances, _medoids.Length);
        AttemptWithNewSample(best);
        if (attempts == 1)
        {
            return best;
        }

        var next = new NearestMedoids<T>(_distances, _medoids.Length);
        for (var attempt = 1; attempt < attempts; attempt++)
        {
            AttemptWithNewSample(next);
            if (next.TotalDistance < best.TotalDistance)
            {
                (best, next) = (next, best);
            }
        }

        return best;
    }

    private void AttemptWithNewSample(NearestMedoids<T> nearestMedoids)
    {
        MeasureNewSample();
        FindMedoids();
        nearestMedoids.Assign(_medoids, _team);
    }

    private void MeasureNewSample() => _sampledDistances.MeasureNewSample(_distances, _sampledItems, _random, _team);

    private double FindMedoids()
    {
        if (_medoids.Length == 1)
        {
            _medoids[0] = _sampledDistances.FindMostCentralItem(_weightedTotals, _team);
            return _weightedTotals[_medoids[0]];
        }

        var total = _swapSearch.SwapWhileItHelps(_random.DrawToFront(_itemsToDraw, _medoids.Length), _maxPasses);
        _swapSearch.Medoids.CopyTo(_medoids);
        return total;
    }
}
