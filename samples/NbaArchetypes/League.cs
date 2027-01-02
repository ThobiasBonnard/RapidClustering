using System.Globalization;
using RapidClustering;

namespace NbaArchetypes;

internal sealed class League
{
    private readonly Player[] _players;
    private readonly double[] _averages;
    private readonly double[] _deviations;

    public League(Player[] players)
    {
        _players = players;
        var regulars = players.Where(player => player.IsRegular).ToArray();
        _averages = AverageOf(regulars);
        _deviations = [.. _averages.Select((average, statistic) =>
            Math.Sqrt(regulars.Average(player => Math.Pow(player.Statistics[statistic] - average, 2))))];
    }

    public static double[] AverageOf(IReadOnlyCollection<Player> players) =>
        [.. Player.StatisticNames.Select((_, statistic) => players.Average(player => player.Statistics[statistic]))];

    public float[] Compare(double[] statistics) =>
        [.. statistics.Select((value, statistic) => (float)((value - _averages[statistic]) / _deviations[statistic]))];

    public Player Find(string name) =>
        _players.Where(player => Contains(player.Name, name)).MaxBy(player => player.TotalMinutes)
        ?? throw new ArgumentException($"No player is called {name}.");

    public IEnumerable<Player> FindMostSimilar(Player player) =>
        _players
            .Where(other => other != player && !other.HasPlayedLittle)
            .OrderBy(other => VectorDistance.Euclidean(Compare(other.Statistics), Compare(player.Statistics)));

    private static bool Contains(string name, string part) => CultureInfo.InvariantCulture.CompareInfo.IndexOf(
        name, part, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
}
