# RapidClustering.KMedoids

k-medoids clustering for .NET, written in C#, with a memory use you control.

k-medoids groups items around real items of the data set, called medoids. It only needs a distance function, so it also works on data that has no meaningful average, such as words, paths or sessions.

## Install

You need .NET 10 or later.

```sh
dotnet add package RapidClustering.KMedoids
```

## Usage

Pass your items, the number of groups and the numbers that describe an item:

```csharp
using RapidClustering;

Customer[] customers =
[
    new("Ana", 24, 3), new("Ben", 26, 4), new("Chloe", 25, 2),
    new("David", 61, 30), new("Emma", 63, 28), new("Farid", 60, 31),
];

var result = KMedoids.Cluster(customers, 2, customer => [customer.Age, customer.Orders]);

foreach (var cluster in result.Clusters)
{
    Console.WriteLine($"{cluster.Items.Count} customers like {cluster.Medoid.Name}");
}

record Customer(string Name, int Age, int Orders);
```

It prints:

```text
3 customers like Ana
3 customers like David
```

The items can be of any type, in an array, a list or a LINQ query. They are compared with the Euclidean distance.

### Numbers with different units

An income goes up to tens of thousands and an age to about a hundred. Compared as they are, the income decides almost alone. Set `ScaleFeatures` to make them count the same:

```csharp
var options = new KMedoidsOptions { ScaleFeatures = true };
var result = KMedoids.Cluster(customers, 5, customer => [customer.Age, customer.Income], options);
```

Each number is divided by its standard deviation over all the items. Leave the option off when the numbers already have the same unit, such as the coordinates of a point or the values of an embedding.

### Vectors

If your items already have a vector, such as the embedding of a text, pass it directly. You can also pass vectors without items. Any type of number works, and `float` uses the least memory.

```csharp
var result = KMedoids.Cluster(documents, 20, document => document.Embedding);
```

```csharp
double[][] vectors = [[0, 0], [0, 1], [50, 50], [50, 51]];

var result = KMedoids.Cluster(vectors, 2);
```

### New items

`FindCluster` puts a new item in one of the groups, without running the clustering again:

```csharp
var cluster = result.FindCluster(new Customer("Hugo", 27, 5));
Console.WriteLine($"Hugo is like {cluster.Medoid.Name}");
```

With the first example, it prints `Hugo is like Ana`. The new item is compared to the medoids with the same numbers, scale and distance as the others. The groups do not change.

### Any other distance

Pass a function that compares two items:

```csharp
string[] words = ["cat", "car", "elephant", "elegant"];

var result = KMedoids.Cluster(words, 2, (a, b) => Math.Abs(a.Length - b.Length));
```

[`VectorDistance`](https://github.com/ThobiasBonnard/RapidClustering/blob/main/src/RapidClustering.Core/README.md) has other distances between `float[]` vectors:

```csharp
float[][] vectors = [[0, 0], [0, 1], [50, 50], [50, 51]];

var result = KMedoids.Cluster(vectors, 2, VectorDistance.Manhattan);
```

The distance must be symmetric, between 0 and the largest `float`, and does not have to respect the triangle inequality. An invalid distance throws an exception.

### Choose the number of clusters

Try several numbers, and keep the result with the largest `MedoidSilhouette`:

```csharp
var options = new KMedoidsOptions { Attempts = 10 };

var best = Enumerable.Range(2, 9)
    .Select(count => KMedoids.Cluster(customers, count, customer => [customer.Age, customer.Orders], options))
    .MaxBy(result => result.MedoidSilhouette)!;

Console.WriteLine($"{best.Clusters.Count} groups");
```

The score tells how much closer the items are to their medoid than to the next one. It goes from 0 to 1, and a larger value means better separated groups. `Attempts` runs the search several times and keeps the best result, which makes the scores easier to compare.

The score is a guide, not a proof. On 120 generated data sets, it found the real number of groups 57 times, and the usual silhouette, which is much slower to compute, 59 times. Both fail when the groups overlap: look at the groups too, and choose the number that is the most useful to you.

### Samples

- [Atlantic storm tracks](https://github.com/ThobiasBonnard/RapidClustering/blob/main/samples/StormTracks/README.md) groups paths of different lengths, and compares several numbers of clusters.
- [NBA player archetypes](https://github.com/ThobiasBonnard/RapidClustering/blob/main/samples/NbaArchetypes/README.md) gives a playing style to 428 players. It uses `ScaleFeatures`, `Attempts`, `MedoidSilhouette` and `FindCluster`.

## Result

| Property | Meaning |
|---|---|
| `Clusters` | The clusters, each with its `Medoid` and its `Items` |
| `Medoids` | For each cluster, the index of the item that represents it |
| `Assignments` | For each item, the number of its cluster, which is its position in `Clusters` and `Medoids` |
| `TotalDistance` | Sum of the distances between each item and its medoid |
| `MedoidSilhouette` | How well the clusters are separated, from 0 to 1. With one cluster, it is 0 |

Clusters are numbered in the order of their first item, so two runs that choose the same medoids give the same result, whatever the seed. An item at the same distance from two medoids goes to the one that comes first in the data.

## Options

Pass a `KMedoidsOptions` as the last argument.

| Option | Default | Meaning |
|---|---|---|
| `ScaleFeatures` | `false` | Whether numbers with different units count the same. It cannot be used with a distance function |
| `Seed` | `0` | Seed of the random draws. The same items, options and seed give the same result on the same .NET version |
| `Attempts` | `1` | Number of times that the search is run with other random draws. The result with the smallest total distance is kept |
| `SampleSize` | `100 × ln(clusters × items)` | Number of items that every item is compared to. Larger is more accurate, but takes more time and memory |
| `MemoryBudgetInBytes` | No limit | Maximum number of bytes that a run may allocate. The sample shrinks to fit in it |
| `MaxPasses` | `100` | Maximum number of times that the search goes through all items in an attempt |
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

The run then uses the largest sample that fits, up to the default size, or up to `SampleSize` if you set it. The budget covers the distances, the vectors made from your items, the working arrays and the result. It does not cover your items, which are first copied if they are not in an array or a list, the stacks of the threads, or what your functions allocate.

If the budget is too small for a useful sample of 40 + 2 × clusters items, an exception gives the smallest budget that works, before any distance is computed.

## Benchmarks

[The benchmarks](https://github.com/ThobiasBonnard/RapidClustering/blob/main/benchmarks/README.md) compare this package with the Python `kmedoids` package on time, memory and quality.

## Papers

- L. Kaufman, P. J. Rousseeuw, [Clustering Large Applications](https://doi.org/10.1002/9780470316801.ch3), 1990: the smallest useful sample (CLARA)
- A. de Mathelin et al., [OneBatchPAM: A Fast and Frugal K-Medoids Algorithm](https://arxiv.org/abs/2501.19285), 2025: the search on one sample, its default size and its weights
- M. van der Laan, K. Pollard, J. Bryan, [A new partitioning around medoids algorithm](https://doi.org/10.1080/0094965031000136012), 2003, and L. Lenssen, E. Schubert, [Clustering by Direct Optimization of the Medoid Silhouette](https://arxiv.org/abs/2209.12553), 2022: the medoid silhouette
- E. Schubert, P. J. Rousseeuw, [Fast and Eager k-Medoids Clustering](https://arxiv.org/abs/2008.05171), 2021: the swap search (FasterPAM)
