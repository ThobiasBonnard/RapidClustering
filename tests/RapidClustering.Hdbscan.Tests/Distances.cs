namespace RapidClustering.Tests;

internal static class Distances
{
    public static double Euclidean(float[] a, float[] b)
    {
        var total = 0.0;
        for (var dimension = 0; dimension < a.Length; dimension++)
        {
            var difference = (double)a[dimension] - b[dimension];
            total += difference * difference;
        }

        return Math.Sqrt(total);
    }

    public static double Manhattan(float[] a, float[] b)
    {
        var total = 0.0;
        for (var dimension = 0; dimension < a.Length; dimension++)
        {
            total += Math.Abs((double)a[dimension] - b[dimension]);
        }

        return total;
    }
}
