# RapidClustering.KMedoids

k-medoids clustering for .NET, written in C#, with a memory use you control.

k-medoids groups items around real items of the data set, called medoids. It only needs a distance function, so it also works on data that has no meaningful average, such as words, paths or sessions.

## Install

You need .NET 10 or later.

```sh
dotnet add package RapidClustering.KMedoids
```

## Usage

```csharp
using RapidClustering;

double[] prices = [10, 11, 12, 50, 52, 53, 200, 210];

var result = KMedoids.Cluster(prices, 3, (a, b) => Math.Abs(a - b));

for (var i = 0; i < prices.Length; i++)
{
    var medoid = prices[result.Medoids[result.Assignments[i]]];
    Console.WriteLine($"{prices[i]} is in the group of {medoid}");
}
```

The items can be of any type. The distance must be symmetric, between 0 and the largest `float`, and does not have to respect the triangle inequality. An invalid distance throws an exception.

### Vectors

`VectorDistance` has distances for `float[]` vectors, computed with SIMD instructions:

```csharp
float[][] vectors = [[0, 0], [0, 1], [50, 50], [50, 51]];

var options = new KMedoidsOptions { MaxDegreeOfParallelism = -1 };
var result = KMedoids.Cluster(vectors, 2, VectorDistance.Euclidean, options);
```

| Distance | Meaning |
|---|---|
| `Euclidean` | Square root of the sum of the squared differences |
| `SquaredEuclidean` | Sum of the squared differences |
| `Manhattan` | Sum of the absolute differences |

They compute with 32-bit numbers. The relative difference with a 64-bit computation is less than 0.001% for vectors of up to 10,000 values.

### Samples

- [Atlantic storm tracks](https://github.com/ThobiasBonnard/RapidClustering/blob/main/samples/StormTracks/README.md) groups paths of different lengths, and compares several numbers of clusters.
- [NBA player archetypes](https://github.com/ThobiasBonnard/RapidClustering/blob/main/samples/NbaArchetypes/README.md) groups players by playing style.

## Result

| Property | Meaning |
|---|---|
| `Medoids` | For each cluster, the index of the item that represents it |
| `Assignments` | For each item, the index of its cluster in `Medoids` |
| `TotalDistance` | Sum of the distances between each item and its medoid |

## Options

Pass a `KMedoidsOptions` as the last argument.

| Option | Default | Meaning |
|---|---|---|
| `Seed` | `0` | Seed of the random draws. The same items, options and seed give the same result on the same .NET version |
| `SampleSize` | `100 × ln(clusters × items)` | Number of items that every item is compared to. Larger is more accurate, but takes more time and memory |
| `MemoryBudgetInBytes` | No limit | Maximum number of bytes that a run may allocate. The sample shrinks to fit in it |
| `MaxPasses` | `100` | Maximum number of times that the search goes through all items |
| `MaxDegreeOfParallelism` | `1` | Maximum number of threads. `-1` uses every processor |

## Parallelism

By default, a run stays on the calling thread. With a larger `MaxDegreeOfParallelism`, several threads compute the distances and search for better medoids:

- Your distance function is then called from several threads at once, so it must support that. The functions of `VectorDistance` do.
- The result does not depend on the number of threads.
- A run uses at most one thread for every 64 items, and 256 threads.

## Memory

Most implementations store the distance between every pair of items. This one compares the n items to a random sample of m items, and stores 4 × n × m bytes. With 100,000 items, 20 clusters and the default sample, that is about 580 MB instead of 40 GB.

When the sample is as large as the data set, every item is used and nothing is estimated.

To use less memory, set a budget:

```csharp
var options = new KMedoidsOptions { MemoryBudgetInBytes = 256_000_000 };
var result = KMedoids.Cluster(items, 20, distance, options);
```

The run then uses the largest sample that fits, up to the default size, or up to `SampleSize` if you set it. The budget covers the distances, the working arrays and the result. It does not cover your items, the stacks of the threads, or what your distance function allocates.

If the budget is too small for a useful sample of 40 + 2 × clusters items, an exception gives the smallest budget that works, before any distance is computed.

## Benchmarks

[The benchmarks](https://github.com/ThobiasBonnard/RapidClustering/blob/main/benchmarks/README.md) compare this package with the Python `kmedoids` package on time, memory and quality.

## Papers

- L. Kaufman, P. J. Rousseeuw, [Clustering Large Applications](https://doi.org/10.1002/9780470316801.ch3), 1990: the smallest useful sample (CLARA)
- A. de Mathelin et al., [OneBatchPAM: A Fast and Frugal K-Medoids Algorithm](https://arxiv.org/abs/2501.19285), 2025: the search on one sample, its default size and its weights
- E. Schubert, P. J. Rousseeuw, [Fast and Eager k-Medoids Clustering](https://arxiv.org/abs/2008.05171), 2021: the swap search (FasterPAM)
