using System.Globalization;

namespace NbaArchetypes;

internal sealed record Player(string Name, double TotalMinutes, double TotalPoints, double[] Statistics)
{
    private const double ReferenceMinutes = 36;
    private const double MinutesThatCountAsMuchAsTheLeague = 250;
    private const double MinutesOfARegularPlayer = 1000;

    public static string[] StatisticNames { get; } =
        ["points", "rebounds", "assists", "steals", "blocks", "field goal percentage"];

    public bool IsRegular => TotalMinutes >= MinutesOfARegularPlayer;

    public bool HasPlayedLittle => TotalMinutes < MinutesThatCountAsMuchAsTheLeague;

    public static Player[] ReadAll(string path)
    {
        var lines = File.ReadAllLines(path);
        var columns = lines[0].Split(',');
        return MoveTowardsTheLeague([.. lines.Skip(1).Select(line => Read(columns, line.Split(',')))]);
    }

    private static Player Read(string[] columns, string[] values)
    {
        double Number(string column) =>
            double.Parse(values[Array.IndexOf(columns, column)], CultureInfo.InvariantCulture);

        double PerReferenceMinutes(string column) => Number(column) / Number("Minutes") * ReferenceMinutes;

        return new Player(
            values[Array.IndexOf(columns, "Player")],
            Number("Games") * Number("Minutes"),
            Number("Games") * Number("Points"),
            [
                PerReferenceMinutes("Points"),
                PerReferenceMinutes("Rebounds"),
                PerReferenceMinutes("Assists"),
                PerReferenceMinutes("Steals"),
                PerReferenceMinutes("Blocks"),
                Number("FieldGoalPercentage") * 100,
            ]);
    }

    private static Player[] MoveTowardsTheLeague(Player[] players)
    {
        var leagueMinutes = players.Sum(player => player.TotalMinutes);
        var league = StatisticNames
            .Select((_, statistic) => players.Sum(player => player.Statistics[statistic] * player.TotalMinutes))
            .Select(total => total / leagueMinutes)
            .ToArray();

        return [.. players.Select(player => player with
        {
            Statistics = [.. player.Statistics.Zip(league, (own, average) =>
                ((own * player.TotalMinutes) + (average * MinutesThatCountAsMuchAsTheLeague))
                / (player.TotalMinutes + MinutesThatCountAsMuchAsTheLeague))],
        })];
    }
}
