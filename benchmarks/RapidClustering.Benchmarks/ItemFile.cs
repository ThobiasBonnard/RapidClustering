using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RapidClustering.Benchmarks;

internal static class ItemFile
{
    public static float[][] Read(string dataSet)
    {
        using var file = File.OpenRead(Path.Combine(FindDataFolder(), $"{dataSet}.bin"));
        Span<int> shape = stackalloc int[2];
        file.ReadExactly(MemoryMarshal.AsBytes(shape));
        var items = new float[shape[0]][];
        for (var item = 0; item < items.Length; item++)
        {
            items[item] = new float[shape[1]];
            file.ReadExactly(MemoryMarshal.AsBytes(items[item].AsSpan()));
        }

        return items;
    }

    private static string FindDataFolder([CallerFilePath] string sourceFile = "") =>
        Path.Combine(Path.GetDirectoryName(sourceFile)!, "..", "data");
}
