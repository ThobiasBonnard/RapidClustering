# RapidClustering.Hdbscan

HDBSCAN clustering for .NET, written in C#, with SIMD distances, several threads and little memory.

HDBSCAN finds the groups of items that are close to each other. You do not choose the number of clusters, and the items that belong to no group are left out instead of being forced into one.

## Install

You need .NET 10 or later.

```sh
dotnet add package RapidClustering.Hdbscan
```

## Usage

Pass your items and the numbers that describe them:

```csharp
using RapidClustering;

Customer[] customers =
[
    new("Ana", 24, 3), new("Ben", 26, 4), new("Chloe", 25, 2),
    new("David", 61, 30), new("Emma", 63, 28), new("Farid", 60, 31),
    new("Grace", 40, 95),
];

var result = Hdbscan.Cluster(customers, minClusterSize: 3, customer => [customer.Age, customer.Orders]);

foreach (var cluster in result.Clusters)
{
    Console.WriteLine($"Group: {string.Join(", ", cluster.Items.Select(customer => customer.Name))}");
}

Console.WriteLine($"No group: {string.Join(", ", result.Unclustered.Select(customer => customer.Name))}");

record Customer(string Name, int Age, int Orders);
```

It prints:

```text
Group: Ana, Ben, Chloe
Group: David, Emma, Farid
No group: Grace
```

The items can be of any type, in an array, a list or a LINQ query. They are compared with the Euclidean distance.

### The most unusual items

`OutlierScores` tells how unusual each item is, from 0 to 1, in the same order as the items:

```csharp
foreach (var (customer, score) in customers.Zip(result.OutlierScores).OrderByDescending(pair => pair.Second).Take(3))
{
    Console.WriteLine($"{customer.Name}: {score:F2}");
}
```

With the customers above, Grace gets 0.97 and everyone else 0.

An item is compared with the group next to it, not with the whole data set. The same gap can be normal around a sparse group and unusual around a dense one. Items that belong to a cluster have a score too, so you can also find those at its edge.

There is no limit that works for every data set: sort the items, and look at the first ones.

### Numbers with different units

An income goes up to tens of thousands and an age to about a hundred. Compared as they are, the income decides almost alone. Set `ScaleFeatures` to make them count the same:

```csharp
var options = new HdbscanOptions { ScaleFeatures = true };
var result = Hdbscan.Cluster(customers, 20, customer => [customer.Age, customer.Income], options);
```

Each number is divided by its standard deviation over all the items. Leave the option off when the numbers already have the same unit, such as the coordinates of a point or the values of an embedding.

### Vectors

If your items already have a vector, such as the embedding of a text, pass it directly. You can also pass vectors without items. Any type of number works, and `float` uses the least memory.

```csharp
var result = Hdbscan.Cluster(documents, minClusterSize: 10, document => document.Embedding);
```

```csharp
double[][] vectors = [[1, 1], [1, 2], [2, 1], [50, 50], [50, 51], [51, 50], [200, 0]];

var result = Hdbscan.Cluster(vectors, minClusterSize: 3);
```

### Any other distance

Pass a function that compares two items:

```csharp
string[] words = ["cat", "car", "cap", "elephant", "elephants", "elegant"];

var result = Hdbscan.Cluster(words, minClusterSize: 3, (a, b) => Math.Abs(a.Length - b.Length));
```

[`VectorDistance`](https://github.com/ThobiasBonnard/RapidClustering/blob/main/src/RapidClustering.Core/README.md) has other distances between `float[]` vectors:

```csharp
float[][] vectors = [[1, 1], [1, 2], [2, 1], [50, 50], [50, 51], [51, 50], [200, 0]];

var result = Hdbscan.Cluster(vectors, minClusterSize: 3, VectorDistance.Manhattan);
```

The distance must be symmetric, between 0 and the largest `float`, and does not have to respect the triangle inequality. An invalid distance throws an exception.

### Sample

[Atlantic storm tracks](https://github.com/ThobiasBonnard/RapidClustering/blob/main/samples/StormTracks/README.md) analyzes a real data set, and explains how the settings were chosen.

## Minimum cluster size

`minClusterSize` is the smallest group that you want to call a cluster. A group with fewer items is left out. It is the only setting that you have to choose: a larger value gives fewer and larger clusters.

## Result

| Property | Meaning |
|---|---|
| `Clusters` | The clusters, each with its `Items` |
| `Unclustered` | The items that are in no cluster |
| `Assignments` | For each item, the number of its cluster, or `HdbscanResult.Noise` (-1) if it is in no cluster |
| `ClusterCount` | The number of clusters |
| `OutlierScores` | For each item, how unusual it is compared with the items around it, from 0 to 1 |

Clusters are numbered in the order of their first item. There is no random draw, and the order of the items does not change the groups.

The whole data set is never returned as a single cluster. If nothing separates the items into at least two groups, they are all left out.

## Options

Pass an `HdbscanOptions` as the last argument.

| Option | Default | Meaning |
|---|---|---|
| `ScaleFeatures` | `false` | Whether numbers with different units count the same. It cannot be used with a distance function |
| `MinSamples` | The minimum cluster size | Number of items, including the item itself, that must be close to an item for it to be in a dense area. A larger number leaves more items out |
| `MaxDegreeOfParallelism` | `1` | Maximum number of threads. `-1` uses every processor |

With more than one thread, your distance function is called from several threads at once, so it must support that. The functions of `VectorDistance` do. The result does not depend on the number of threads. A run uses at most one thread for every 64 items, and 256 threads.

## Time and memory

The distances are computed when they are needed and never stored, so the memory is proportional to the number of items.

- **Without a distance function**, vectors that are close to each other are kept in blocks of 64, and blocks that are too far to matter are skipped. The result is the same, and large data sets are much faster. It does not help when the vectors are scattered evenly in many dimensions.
- **With a distance function**, almost every pair of items is compared, because nothing is known about the distance. The time is then proportional to the square of the number of items: twice as many items take about four times longer.

The Euclidean distance is computed with 32-bit numbers and SIMD instructions. Passing `VectorDistance.Euclidean` gives the same result, but is much slower.

[The benchmarks](https://github.com/ThobiasBonnard/RapidClustering/blob/main/benchmarks/README.md#hdbscan) compare this package with `HdbscanSharp` and scikit-learn.

## Equal distances

Items at exactly the same distance are separated at the same time, as in the definition of the algorithm. Some implementations separate them one after the other, so their result changes with the order of the items. On the same data, a few items can then be in another cluster, and sometimes a small cluster appears or disappears.

## Papers

- R. J. G. B. Campello, D. Moulavi, J. Sander, [Density-Based Clustering Based on Hierarchical Density Estimates](https://doi.org/10.1007/978-3-642-37456-2_14), 2013: the algorithm
- R. J. G. B. Campello, D. Moulavi, A. Zimek, J. Sander, [Hierarchical Density Estimates for Data Clustering, Visualization, and Outlier Detection](https://doi.org/10.1145/2733381), 2015: the outlier scores, called GLOSH
- L. McInnes, J. Healy, [Accelerated Hierarchical Density Based Clustering](https://arxiv.org/abs/1705.07321), 2017: the definitions used here, and the search for the shortest link of every group at once
- J. H. Friedman, J. L. Bentley, R. A. Finkel, [An Algorithm for Finding Best Matches in Logarithmic Expected Time](https://doi.org/10.1145/355744.355745), 1977: the blocks of close vectors, split in two along the widest dimension
