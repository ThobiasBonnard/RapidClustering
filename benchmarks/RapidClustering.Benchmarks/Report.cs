using System.Diagnostics;

namespace RapidClustering.Benchmarks;

internal static class Report
{
    public const int EveryProcessor = -1;

    private const double Gigabyte = 1e9;

    public static void MeasureInNewProcess(params string[] arguments)
    {
        var program = typeof(Report).Assembly.Location;
        using var process = Process.Start("dotnet", [program, .. arguments]);
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"The run of {string.Join(' ', arguments)} failed.");
        }
    }

    public static string Describe(int threads) => threads == EveryProcessor ? "all threads" : "1 thread";

    public static string PeakMemory()
    {
        using var process = Process.GetCurrentProcess();
        return (process.PeakWorkingSet64 / Gigabyte).ToString("F2");
    }

    public static string Spread(double[] values, string format)
    {
        var sorted = values.Order().ToArray();
        var median = sorted[sorted.Length / 2].ToString(format);
        return $"{median} ({sorted[0].ToString(format)} to {sorted[^1].ToString(format)})";
    }
}
