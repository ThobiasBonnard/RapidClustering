using System.Diagnostics;
using System.Globalization;

namespace RapidClustering.Benchmarks;

internal static class KMedoidsBenchmark
{
    private const string WarmUpDataSet = "groups-5000";
    private const string EveryItem = "every item";
    private const string DefaultSample = "default sample";
    private const string OneGigabyteBudget = "1 GB budget";
    private const int ClusterCount = 20;
    private const int Runs = 5;
    private const int EveryProcessor = -1;
    private const double Gigabyte = 1e9;

    public static (string DataSet, string Sample)[] Cases =>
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

    public static int[] ThreadCounts => [1, EveryProcessor];

    public static void MeasureInNewProcess(string dataSet, string sample, int threads)
    {
        var program = typeof(KMedoidsBenchmark).Assembly.Location;
        using var process = Process.Start(
            "dotnet", [program, dataSet, sample, threads.ToString(CultureInfo.InvariantCulture)]);
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"The run on {dataSet} with {sample} failed.");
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

        using var process = Process.GetCurrentProcess();
        var peak = process.PeakWorkingSet64 / Gigabyte;
        var threadLabel = threads == 1 ? "1 thread" : "all threads";
        Console.WriteLine(
            $"| {dataSet} | RapidClustering, {sample}, {threadLabel} | {Spread(seconds, "N2")} | {peak:F2} | " +
            $"{Spread(totals, "N0")} |");
    }

    private static KMedoidsOptions CreateOptions(string sample, int threads, int itemCount, int seed) => new()
    {
        Seed = seed,
        MaxDegreeOfParallelism = threads,
        SampleSize = sample == EveryItem ? itemCount : null,
        MemoryBudgetInBytes = sample == OneGigabyteBudget ? (long)Gigabyte : null,
    };

    private static string Spread(double[] values, string format)
    {
        var sorted = values.Order().ToArray();
        var median = sorted[sorted.Length / 2].ToString(format);
        return $"{median} ({sorted[0].ToString(format)} to {sorted[^1].ToString(format)})";
    }
}
