using System.Globalization;
using NbaArchetypes;
using RapidClustering;

const int StyleCount = 6;
const int LargestStyleCountToCompare = 10;
const int SimilarPlayersToShow = 5;
const int LineLength = 100;
const string MapOption = "--map";

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

var players = Player.ReadAll(Path.Combine(AppContext.BaseDirectory, "players.csv"));
var regulars = players.Where(player => player.IsRegular).ToArray();
var league = new League(players);
var options = new KMedoidsOptions { ScaleFeatures = true, Attempts = 50 };

var clusters = FindStyles(StyleCount);
var styles = players
    .GroupBy(clusters.FindCluster)
    .Select(group => Style.Describe(group.Key.Medoid, [.. group], group.Key.Items, league))
    .OrderByDescending(style => style.Typical.Statistics[0])
    .ToArray();

if (args is [MapOption, var path])
{
    StyleMap.Save(path, styles, players, league);
    Console.WriteLine($"The map is in {Path.GetFullPath(path)}");
}
else if (args.Length > 0)
{
    ShowPlayer(league.Find(string.Join(' ', args)));
}
else
{
    ShowScores();
    foreach (var style in styles)
    {
        ShowStyle(style);
    }
}

KMedoidsResult<Player> FindStyles(int count) =>
    KMedoids.Cluster(regulars, count, player => player.Statistics, options);

void ShowScores()
{
    Console.WriteLine($"{players.Length} players, 2025-26 regular season, {regulars.Length} of them regular");
    Console.WriteLine();
    Console.WriteLine("Styles  Score");
    for (var count = 2; count <= LargestStyleCountToCompare; count++)
    {
        var score = FindStyles(count).MedoidSilhouette;
        Console.WriteLine($"{count,6}  {score:F3}{(count == StyleCount ? "  <- used below" : "")}");
    }
}

void ShowStyle(Style style)
{
    Console.WriteLine();
    Console.WriteLine($"Like {style.Typical.Name} ({style.Players.Length} players): {style.Description}");
    var line = "";
    foreach (var name in style.Players.Select(player => player.Name + (player.HasPlayedLittle ? "*" : "")))
    {
        if (line.Length + name.Length > LineLength)
        {
            Console.WriteLine($"  {line.TrimEnd()}");
            line = "";
        }

        line += $"{name}, ";
    }

    Console.WriteLine($"  {line.TrimEnd(',', ' ')}");
}

void ShowPlayer(Player player)
{
    var style = styles.Single(style => style.Players.Contains(player));
    var similar = league.FindMostSimilar(player).Take(SimilarPlayersToShow).Select(other => other.Name);
    Console.WriteLine($"{player.Name}, {player.TotalMinutes:N0} minutes");
    Console.WriteLine($"  Style:        like {style.Typical.Name} ({style.Description})");
    Console.WriteLine($"  Most similar: {string.Join(", ", similar)}");
    if (player.HasPlayedLittle)
    {
        Console.WriteLine("  Too few minutes to be sure.");
    }
}
