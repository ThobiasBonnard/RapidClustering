using System.Globalization;
using NbaArchetypes;
using RapidClustering;

const int SmallestNumberOfGames = 41;
const int SmallestMinutesPerGame = 15;
const int ArchetypeCount = 6;
const int LargestArchetypeCountToCompare = 10;
const int Attempts = 20;
const int MembersToShow = 6;
const double NotableDeviation = 0.5;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

var players = Player.ReadAll(Path.Combine(AppContext.BaseDirectory, "players.csv"))
    .Where(player => player.Games >= SmallestNumberOfGames && player.MinutesPerGame >= SmallestMinutesPerGame)
    .ToArray();
var styles = StyleScale.Standardize(players);

Console.WriteLine($"{players.Length} players, 2025-26 regular season, averages per 36 minutes");
Console.WriteLine();
Console.WriteLine("Archetypes  Average silhouette");
for (var count = 2; count <= LargestArchetypeCountToCompare; count++)
{
    var silhouette = Silhouette.Average(styles, FindArchetypes(count).Assignments, count);
    Console.WriteLine($"{count,10}  {silhouette:F3}{(count == ArchetypeCount ? "  <- used below" : "")}");
}

var archetypes = FindArchetypes(ArchetypeCount);
foreach (var group in Enumerable.Range(0, players.Length)
    .GroupBy(player => archetypes.Assignments[player])
    .OrderByDescending(group => group.Average(player => players[player].PointsPerGame)))
{
    Describe(archetypes.Medoids[group.Key], [.. group]);
}

KMedoidsResult FindArchetypes(int count) =>
    Enumerable.Range(0, Attempts)
        .Select(seed => KMedoids.Cluster(styles, count, VectorDistance.Euclidean, new KMedoidsOptions { Seed = seed }))
        .MinBy(result => result.TotalDistance)!;

void Describe(int medoid, int[] members)
{
    var statistics = Player.StyleNames.Select((name, statistic) => (
        Name: name,
        Average: members.Average(member => players[member].Style[statistic]),
        Deviation: members.Average(member => styles[member][statistic]))).ToArray();
    var notable = statistics
        .Where(statistic => Math.Abs(statistic.Deviation) >= NotableDeviation)
        .OrderByDescending(statistic => Math.Abs(statistic.Deviation))
        .Select(statistic => $"{(statistic.Deviation > 0 ? "high" : "low")} {statistic.Name}");
    var otherScorers = members.Where(member => member != medoid)
        .OrderByDescending(member => players[member].TotalPoints)
        .Take(MembersToShow)
        .Select(member => players[member].Name);

    Console.WriteLine();
    Console.WriteLine($"{players[medoid].Name} ({members.Length} players)");
    Console.WriteLine($"  Style:   {string.Join(", ", notable.DefaultIfEmpty("close to the average on everything"))}");
    Console.WriteLine($"  Average: {string.Join(", ", statistics.Select(s => $"{s.Average:F1} {s.Name}"))}");
    Console.WriteLine($"  Also:    {string.Join(", ", otherScorers)}");
}
