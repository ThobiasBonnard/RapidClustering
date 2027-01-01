using System.Diagnostics;
using System.Globalization;
using HdbscanSharp.Distance;
using HdbscanSharp.Runner;

namespace RapidClustering.Benchmarks;

internal static class HdbscanBenchmark
{
    public const string Name = "hdbscan";

    private const string RapidClustering = "RapidClustering";
    private const string HdbscanSharp = "HdbscanSharp";
    private const string WarmUpDataSet = "groups-5000";
    private const int MinClusterSize = 25;
    private const int Runs = 5;

    private static (string DataSet, string Library, int Threads)[] Cases =>
    [
        ("groups-5000", RapidClustering, 1),
        ("groups-5000", RapidClustering, Report.EveryProcessor),
        ("groups-5000", HdbscanSharp, 1),
        ("groups-20000", RapidClustering, 1),
        ("groups-20000", RapidClustering, Report.EveryProcessor),
        ("groups-20000", HdbscanSharp, 1),
        ("covertype-20000", RapidClustering, 1),
        ("covertype-20000", RapidClustering, Report.EveryProcessor),
        ("covertype-20000", HdbscanSharp, 1),
        ("scattered-20000", RapidClustering, 1),
        ("scattered-20000", RapidClustering, Report.EveryProcessor),
        ("scattered-20000", HdbscanSharp, 1),
        ("groups-100000", RapidClustering, 1),
        ("groups-100000", RapidClustering, Report.EveryProcessor),
        ("covertype-581012", RapidClustering, Report.EveryProcessor),
    ];

    public static void MeasureEveryCase()
    {
        Console.WriteLine("| Data set | Configuration | Seconds | Peak memory (GB) | Clusters | Items left out |");
        Console.WriteLine("|---|---|---|---|---|---|");
        foreach (var (dataSet, library, threads) in Cases)
        {
            Report.MeasureInNewProcess(Name, dataSet, library, threads.ToString(CultureInfo.InvariantCulture));
        }
    }

    public static void Measure(string dataSet, string library, int threads)
    {
        Cluster(ItemFile.Read(WarmUpDataSet), library, threads);

        var items = ItemFile.Read(dataSet);
        var seconds = new double[Runs];
        var (clusterCount, leftOutCount) = (0, 0);
        for (var run = 0; run < Runs; run++)
        {
            GC.Collect();
            var start = Stopwatch.GetTimestamp();
            (clusterCount, leftOutCount) = Cluster(items, library, threads);
            seconds[run] = Stopwatch.GetElapsedTime(start).TotalSeconds;
        }

        Console.WriteLine(
            $"| {dataSet} | {library}, {Report.Describe(threads)} | {Report.Spread(seconds, "N2")} | " +
            $"{Report.PeakMemory()} | {clusterCount} | {leftOutCount:N0} |");
    }

    private static (int ClusterCount, int LeftOutCount) Cluster(float[][] items, string library, int threads) =>
        library == HdbscanSharp ? ClusterWithHdbscanSharp(items) : ClusterWithRapidClustering(items, threads);

    private static (int ClusterCount, int LeftOutCount) ClusterWithRapidClustering(float[][] items, int threads)
    {
        var options = new HdbscanOptions { MaxDegreeOfParallelism = threads };
        var result = Hdbscan.Cluster(items, MinClusterSize, options);
        return (result.ClusterCount, result.Assignments.Count(cluster => cluster == HdbscanResult.Noise));
    }

    private static (int ClusterCount, int LeftOutCount) ClusterWithHdbscanSharp(float[][] items)
    {
        var distance = GenericEuclideanDistance.GetFunc(items);
        var labels = HdbscanRunner.Run(items.Length, MinClusterSize, MinClusterSize, distance).Labels;
        return (labels.Where(label => label > 0).Distinct().Count(), labels.Count(label => label == 0));
    }
}
