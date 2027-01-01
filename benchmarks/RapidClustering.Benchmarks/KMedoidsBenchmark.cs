using System.Diagnostics;
using System.Numerics.Tensors;

namespace RapidClustering.Benchmarks;

internal static class KMedoidsBenchmark
{
    private const string WarmUpDataSet = "groups-5000";
    private const string EveryItem = "every item";
    private const string DefaultSample = "default sample";
    private const string OneGigabyteBudget = "1 GB budget";
    private const int ClusterCount = 20;
    private const int Runs = 5;
    private const double Gigabyte = 1e9;

    public static (string DataSet, string Configuration)[] Cases =>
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

    public static void MeasureInNewProcess(string dataSet, string configuration)
    {
        var program = typeof(KMedoidsBenchmark).Assembly.Location;
        using var process = Process.Start("dotnet", [program, dataSet, configuration]);
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"The run on {dataSet} with {configuration} failed.");
        }
    }

    public static void Measure(string dataSet, string configuration)
    {
        var warmUpItems = ItemFile.Read(WarmUpDataSet);
        KMedoids.Cluster(warmUpItems, ClusterCount, Euclidean, CreateOptions(configuration, warmUpItems.Length, 0));

        var items = ItemFile.Read(dataSet);
        var seconds = new double[Runs];
        var totals = new double[Runs];
        for (var run = 0; run < Runs; run++)
        {
            GC.Collect();
            var options = CreateOptions(configuration, items.Length, run);
            var start = Stopwatch.GetTimestamp();
            var result = KMedoids.Cluster(items, ClusterCount, Euclidean, options);
            seconds[run] = Stopwatch.GetElapsedTime(start).TotalSeconds;
            totals[run] = result.TotalDistance;
        }

        using var process = Process.GetCurrentProcess();
        var peak = process.PeakWorkingSet64 / Gigabyte;
        Console.WriteLine(
            $"| {dataSet} | RapidClustering, {configuration} | {Spread(seconds, "N2")} | {peak:F2} | " +
            $"{Spread(totals, "N0")} |");
    }

    private static double Euclidean(float[] a, float[] b) => TensorPrimitives.Distance(a, b);

    private static KMedoidsOptions CreateOptions(string configuration, int itemCount, int seed) => configuration switch
    {
        EveryItem => new KMedoidsOptions { Seed = seed, SampleSize = itemCount },
        DefaultSample => new KMedoidsOptions { Seed = seed },
        OneGigabyteBudget => new KMedoidsOptions { Seed = seed, MemoryBudgetInBytes = (long)Gigabyte },
        _ => throw new ArgumentException($"Unknown configuration: {configuration}.", nameof(configuration)),
    };

    private static string Spread(double[] values, string format)
    {
        var sorted = values.Order().ToArray();
        var median = sorted[sorted.Length / 2].ToString(format);
        return $"{median} ({sorted[0].ToString(format)} to {sorted[^1].ToString(format)})";
    }
}
