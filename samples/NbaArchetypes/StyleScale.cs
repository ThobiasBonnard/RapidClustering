namespace NbaArchetypes;

internal static class StyleScale
{
    public static float[][] Standardize(Player[] players)
    {
        var scaled = players.Select(player => new float[player.Style.Length]).ToArray();
        for (var statistic = 0; statistic < Player.StyleNames.Length; statistic++)
        {
            var mean = players.Average(player => (double)player.Style[statistic]);
            var deviation = Math.Sqrt(players.Average(player => Math.Pow(player.Style[statistic] - mean, 2)));
            for (var player = 0; player < players.Length; player++)
            {
                scaled[player][statistic] = (float)((players[player].Style[statistic] - mean) / deviation);
            }
        }

        return scaled;
    }
}
