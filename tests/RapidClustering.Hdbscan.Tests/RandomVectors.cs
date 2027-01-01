namespace RapidClustering.Tests;

internal static class RandomVectors
{
    public static float[][] Create(int seed, int count, int dimensions, int groupCount)
    {
        var random = new Random(seed);
        var centers = Enumerable.Range(0, groupCount).Select(_ => CreatePoint(() => random.Next(100))).ToArray();
        return [.. Enumerable.Range(0, count).Select(_ => CreateAround(centers[random.Next(groupCount)]))];

        float[] CreateAround(float[] center) =>
            [.. CreatePoint(() => Gaussian() * 5).Zip(center, (offset, middle) => offset + middle)];

        float[] CreatePoint(Func<double> value) =>
            [.. Enumerable.Range(0, dimensions).Select(_ => (float)value())];

        double Gaussian() =>
            Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());
    }

    public static float[][] CreateOnGrid(int seed, int count, int dimensions, int groupCount) =>
        [.. Create(seed, count, dimensions, groupCount).Select(vector => vector.Select(value => MathF.Round(value)).ToArray())];
}
