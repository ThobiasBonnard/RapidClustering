using System.Diagnostics;
using System.Globalization;

namespace RapidClustering.Benchmarks;

internal static class KMedoidsBenchmark
{
    public const string Name = "kmedoids";

    private const string WarmUpDataSet = "groups-5000";
    private const string EveryItem = "every item";
    private const string DefaultSample = "default sample";
    private const string OneGigabyteBudget = "1 GB budget";
    private const int ClusterCount = 20;
    private const int Runs = 5;
    private const long OneGigabyte = 1_000_000_000;

    private static (string DataSet, string Sample)[] Cases =>
    [
        ("groups-5000", EveryItem),
        ("groups-5000", DefaultSample),
        ("groups-20000", EveryItem),
        ("groups-20000", DefaultSample),
        ("covertype-20000", EveryItem),
        ("covertype-20000", DefaultSample),
        ("groups-100000", DefaultSample),
        ("covertype-581012", DefaultSample),
        ("covertype-581012", OneGigabyteBudget),
    ];

    public static void MeasureEveryCase()
    {
        Console.WriteLine("| Data set | Configuration | Seconds | Peak memory (GB) | Total distance |");
        Console.WriteLine("|---|---|---|---|---|");
        foreach (var (dataSet, sample) in Cases)
        {
            Report.MeasureInNewProcess(Name, dataSet, sample, "1");
            Report.MeasureInNewProcess(Name, dataSet, sample, Report.EveryProcessor.ToString(CultureInfo.InvariantCulture));
        }
    }

    public static void Measure(string dataSet, string sample, int threads)
    {
        var warmUpItems = ItemFile.Read(WarmUpDataSet);
        var warmUpOptions = CreateOptions(sample, threads, warmUpItems.Length, 0);
        KMedoids.Cluster(warmUpItems, ClusterCount, VectorDistance.Euclidean, warmUpOptions);

        var items = ItemFile.Read(dataSet);
        var seconds = new double[Runs];
        var totals = new double[Runs];
        for (var run = 0; run < Runs; run++)
        {
            GC.Collect();
            var options = CreateOptions(sample, threads, items.Length, run);
            var start = Stopwatch.GetTimestamp();
            var result = KMedoids.Cluster(items, ClusterCount, VectorDistance.Euclidean, options);
            seconds[run] = Stopwatch.GetElapsedTime(start).TotalSeconds;
            totals[run] = result.TotalDistance;
        }

        Console.WriteLine(
            $"| {dataSet} | RapidClustering, {sample}, {Report.Describe(threads)} | {Report.Spread(seconds, "N2")} | " +
            $"{Report.PeakMemory()} | {Report.Spread(totals, "N0")} |");
    }

    private static KMedoidsOptions CreateOptions(string sample, int threads, int itemCount, int seed) => new()
    {
        Seed = seed,
        MaxDegreeOfParallelism = threads,
        SampleSize = sample == EveryItem ? itemCount : null,
        MemoryBudgetInBytes = sample == OneGigabyteBudget ? OneGigabyte : null,
    };
}
