using System.Globalization;
using RapidClustering.Benchmarks;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

if (args is [var dataSet, var sample, var threads])
{
    KMedoidsBenchmark.Measure(dataSet, sample, int.Parse(threads));
    return;
}

Console.WriteLine("| Data set | Configuration | Seconds | Peak memory (GB) | Total distance |");
Console.WriteLine("|---|---|---|---|---|");
foreach (var (name, sampled) in KMedoidsBenchmark.Cases)
{
    foreach (var threadCount in KMedoidsBenchmark.ThreadCounts)
    {
        KMedoidsBenchmark.MeasureInNewProcess(name, sampled, threadCount);
    }
}
