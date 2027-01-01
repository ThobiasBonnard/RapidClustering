using System.Globalization;
using RapidClustering.Benchmarks;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

switch (args)
{
    case [KMedoidsBenchmark.Name]:
        KMedoidsBenchmark.MeasureEveryCase();
        break;
    case [KMedoidsBenchmark.Name, var dataSet, var sample, var threads]:
        KMedoidsBenchmark.Measure(dataSet, sample, int.Parse(threads));
        break;
    case [HdbscanBenchmark.Name]:
        HdbscanBenchmark.MeasureEveryCase();
        break;
    case [HdbscanBenchmark.Name, var dataSet, var library, var threads]:
        HdbscanBenchmark.Measure(dataSet, library, int.Parse(threads));
        break;
    default:
        Console.Error.WriteLine($"Usage: {KMedoidsBenchmark.Name} | {HdbscanBenchmark.Name}");
        return 1;
}

return 0;
