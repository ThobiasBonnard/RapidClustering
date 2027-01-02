namespace NbaArchetypes;

internal sealed record Style(Player Typical, Player[] Players, string Description)
{
    private const double NotableDeviation = 0.5;

    public static Style Describe(Player typical, Player[] players, IReadOnlyList<Player> regulars, League league)
    {
        var notable = league.Compare(League.AverageOf(regulars))
            .Zip(Player.StatisticNames, (deviation, name) => (Deviation: deviation, Name: name))
            .Where(statistic => Math.Abs(statistic.Deviation) >= NotableDeviation)
            .OrderByDescending(statistic => Math.Abs(statistic.Deviation))
            .Select(statistic => $"{(statistic.Deviation > 0 ? "high" : "low")} {statistic.Name}")
            .DefaultIfEmpty("close to the average on everything");
        return new Style(
            typical,
            [.. players.OrderByDescending(player => player.TotalPoints)],
            string.Join(", ", notable));
    }
}
