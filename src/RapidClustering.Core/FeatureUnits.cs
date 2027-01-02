using System.Numerics;

namespace RapidClustering;

internal sealed class FeatureUnits
{
    private const double SmallestDeviationAboveRounding = 1e-14;

    private readonly double[] _origins;
    private readonly double[] _units;

    private FeatureUnits(int length)
    {
        _origins = new double[length];
        _units = new double[length];
        Array.Fill(_units, 1);
    }

    public static FeatureUnits Keep<TNumber>(IReadOnlyList<TNumber[]> vectors, int length)
        where TNumber : INumber<TNumber>
    {
        var features = new FeatureUnits(length);
        features.MoveOriginsToMeans(vectors);
        for (var feature = 0; feature < length; feature++)
        {
            features._origins[feature] = Math.Round(features._origins[feature]);
        }

        return features;
    }

    public static FeatureUnits MakeEqual<TNumber>(IReadOnlyList<TNumber[]> vectors, int length)
        where TNumber : INumber<TNumber>
    {
        var features = new FeatureUnits(length);
        features.MoveOriginsToMeans(vectors);
        features.SetUnitsToDeviations(vectors);
        return features;
    }

    public float[] Measure<TNumber>(TNumber[] vector)
        where TNumber : INumber<TNumber>
    {
        var measured = new float[vector.Length];
        for (var feature = 0; feature < measured.Length; feature++)
        {
            var value = (double.CreateSaturating(vector[feature]) - _origins[feature]) / _units[feature];
            measured[feature] = (float)Math.Clamp(value, -float.MaxValue, float.MaxValue);
        }

        return measured;
    }

    private void MoveOriginsToMeans<TNumber>(IReadOnlyList<TNumber[]> vectors)
        where TNumber : INumber<TNumber>
    {
        for (var feature = 0; feature < _origins.Length; feature++)
        {
            var first = double.CreateSaturating(vectors[0][feature]);
            var total = 0.0;
            for (var index = 1; index < vectors.Count; index++)
            {
                total += double.CreateSaturating(vectors[index][feature]) - first;
            }

            _origins[feature] = first + (total / vectors.Count);
        }
    }

    private void SetUnitsToDeviations<TNumber>(IReadOnlyList<TNumber[]> vectors)
        where TNumber : INumber<TNumber>
    {
        for (var feature = 0; feature < _units.Length; feature++)
        {
            var mean = _origins[feature];
            var total = 0.0;
            for (var index = 0; index < vectors.Count; index++)
            {
                var difference = double.CreateSaturating(vectors[index][feature]) - mean;
                total += difference * difference;
            }

            var deviation = Math.Sqrt(total / vectors.Count);
            var isConstant = deviation <= Math.Abs(mean) * SmallestDeviationAboveRounding;
            _units[feature] = isConstant ? double.PositiveInfinity : deviation;
        }
    }
}
