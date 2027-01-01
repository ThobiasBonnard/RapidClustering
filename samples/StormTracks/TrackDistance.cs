namespace StormTracks;

internal static class TrackDistance
{
    public static float[][] MeasureEveryPair(Position[][] tracks)
    {
        var distances = new float[tracks.Length][];
        Parallel.For(0, tracks.Length, track =>
            distances[track] = [.. tracks.Select(other => (float)FrechetInKm(tracks[track], other))]);
        return distances;
    }

    public static double FrechetInKm(Position[] a, Position[] b)
    {
        var largestGaps = new double[b.Length];
        Array.Fill(largestGaps, double.PositiveInfinity);
        var diagonal = 0.0;
        foreach (var position in a)
        {
            var left = double.PositiveInfinity;
            for (var other = 0; other < b.Length; other++)
            {
                var above = largestGaps[other];
                var smallestBefore = Math.Min(diagonal, Math.Min(above, left));
                left = Math.Max(smallestBefore, Position.DistanceInKm(position, b[other]));
                largestGaps[other] = left;
                diagonal = above;
            }

            diagonal = double.PositiveInfinity;
        }

        return largestGaps[^1];
    }
}
