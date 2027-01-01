namespace RapidClustering;

internal sealed class SmallestValues
{
    private readonly float[] _largestFirst;

    public SmallestValues(int count)
    {
        _largestFirst = new float[count];
        Clear();
    }

    public float Largest => _largestFirst[0];

    public void Clear() => Array.Fill(_largestFirst, float.PositiveInfinity);

    public void ReplaceLargest(float value)
    {
        var position = 0;
        while (true)
        {
            var child = (2 * position) + 1;
            if (child >= _largestFirst.Length)
            {
                break;
            }

            if (child + 1 < _largestFirst.Length && _largestFirst[child + 1] > _largestFirst[child])
            {
                child++;
            }

            if (_largestFirst[child] <= value)
            {
                break;
            }

            _largestFirst[position] = _largestFirst[child];
            position = child;
        }

        _largestFirst[position] = value;
    }
}
