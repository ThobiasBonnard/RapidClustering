using System.Globalization;
using RapidClustering;
using StormTracks;

const int SmallestAreaSize = 20;
const int StormsNearbyInAnArea = 10;
const int RouteCount = 4;
const int LargestRouteCountToCompare = 8;
const int Attempts = 50;
const int StrongestStormsToShow = 3;
const double SmallestShareToShow = 0.1;
const double LargestTieInKm = 1;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

var storms = Storm.ReadAll(Path.Combine(AppContext.BaseDirectory, "storms.csv"));
Console.WriteLine($"{storms.Length} Atlantic storms, {storms[0].Start.Year} to {storms[^1].Start.Year}");

var areas = Hdbscan.Cluster(
    [.. storms.Select(storm => storm.Birthplace)],
    SmallestAreaSize,
    Position.DistanceInKm,
    new HdbscanOptions { MinSamples = StormsNearbyInAnArea });

Console.WriteLine();
Console.WriteLine("1. Where do storms form?");
Console.WriteLine();
Console.WriteLine($"{"Area",-19}{Report.Header}");
foreach (var area in GroupStorms(areas.Assignments))
{
    Console.WriteLine($"{NameOfArea(area),-19}{Report.Describe(Members(area))}");
}

var stormNumbers = Enumerable.Range(0, storms.Length).ToArray();
var distances = TrackDistance.MeasureEveryPair([.. storms.Select(storm => storm.Track)]);

Console.WriteLine();
Console.WriteLine("2. Which routes do they follow?");
Console.WriteLine();
Console.WriteLine($"{"Routes",-8}{"Average distance to the typical storm",-39}Attempts that find them");
for (var count = 2; count <= LargestRouteCountToCompare; count++)
{
    var attempts = FindRoutes(count);
    var average = $"{attempts[0].TotalDistance / storms.Length:F0} km";
    var successes = attempts.Count(attempt => attempt.TotalDistance - attempts[0].TotalDistance < LargestTieInKm);
    Console.WriteLine(
        $"{count,-8}{average,-39}{successes} of {Attempts}{(count == RouteCount ? "  <- used below" : "")}");
}

var routes = FindRoutes(RouteCount)[0];
Console.WriteLine();
Console.WriteLine($"{"Typical storm",-16}{"From",-10}{"To",-10}{Report.Header}{"Strongest"}");
foreach (var route in GroupStorms(routes.Assignments))
{
    var typical = TypicalStorm(route.Key);
    var strongest = Members(route)
        .OrderByDescending(storm => storm.MaxWindInKnots)
        .Take(StrongestStormsToShow)
        .Select(storm => storm.Name);
    Console.WriteLine(
        $"{typical.Name,-16}{typical.Track[0],-10}{typical.Track[^1],-10}{Report.Describe(Members(route))}" +
        string.Join(", ", strongest));
}

Console.WriteLine();
Console.WriteLine("3. Which routes do the storms of each area take?");
Console.WriteLine();
foreach (var area in GroupStorms(areas.Assignments))
{
    var shares = area
        .CountBy(storm => routes.Assignments[storm])
        .Select(route => (Route: TypicalStorm(route.Key).Name, Share: (double)route.Value / area.Count()))
        .Where(route => route.Share >= SmallestShareToShow)
        .OrderByDescending(route => route.Share)
        .Select(route => $"{Report.Percent(route.Share)} like {route.Route}");
    Console.WriteLine($"{NameOfArea(area),-19}{string.Join(", ", shares)}");
}

KMedoidsResult[] FindRoutes(int count) =>
    [.. Enumerable.Range(0, Attempts)
        .Select(seed => KMedoids.Cluster(
            stormNumbers, count, (a, b) => distances[a][b], new KMedoidsOptions { Seed = seed }))
        .OrderBy(result => result.TotalDistance)];

IEnumerable<IGrouping<int, int>> GroupStorms(IReadOnlyList<int> assignments) =>
    Enumerable.Range(0, storms.Length)
        .GroupBy(storm => assignments[storm])
        .OrderBy(group => group.Key == HdbscanResult.Noise)
        .ThenByDescending(group => group.Count());

Storm[] Members(IEnumerable<int> group) => [.. group.Select(storm => storms[storm])];

Storm TypicalStorm(int route) => storms[routes.Medoids[route]];

string NameOfArea(IGrouping<int, int> area) =>
    area.Key == HdbscanResult.Noise
        ? "Elsewhere"
        : $"Around {Position.Average(Members(area).Select(storm => storm.Birthplace))}";
