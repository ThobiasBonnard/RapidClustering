using System.Globalization;
using RapidClustering.Benchmarks;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

if (args is [var dataSet, var configuration])
{
    KMedoidsBenchmark.Measure(dataSet, configuration);
    return;
}

Console.WriteLine("| Data set | Configuration | Seconds | Peak memory (GB) | Total distance |");
Console.WriteLine("|---|---|---|---|---|");
foreach (var (name, options) in KMedoidsBenchmark.Cases)
{
    KMedoidsBenchmark.MeasureInNewProcess(name, options);
}
