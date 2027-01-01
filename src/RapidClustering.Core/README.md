# RapidClustering.Core

Fast distances between vectors for .NET, and the code shared by the RapidClustering packages.

You do not need to install it: it comes with each algorithm, such as [`RapidClustering.KMedoids`](https://www.nuget.org/packages/RapidClustering.KMedoids) and [`RapidClustering.Hdbscan`](https://www.nuget.org/packages/RapidClustering.Hdbscan).

## Usage

`VectorDistance` has distances for `float[]` vectors, computed with SIMD instructions:

```csharp
using RapidClustering;

float[] a = [0, 0];
float[] b = [3, 4];

Console.WriteLine(VectorDistance.Euclidean(a, b));
Console.WriteLine(VectorDistance.Manhattan(a, b));
```

It prints 5, then 7. To group vectors, pass one of these functions to an algorithm:

```csharp
float[][] vectors = [[0, 0], [0, 1], [50, 50], [50, 51]];

var result = KMedoids.Cluster(vectors, 2, VectorDistance.Manhattan);
```

| Distance | Meaning |
|---|---|
| `Euclidean` | Square root of the sum of the squared differences |
| `SquaredEuclidean` | Sum of the squared differences |
| `Manhattan` | Sum of the absolute differences |

They compute with 32-bit numbers. The relative difference with a 64-bit computation is less than 0.001% for vectors of up to 10,000 values.

The functions can be called from several threads at once.

## Versions

Each algorithm needs exactly the same version of this package as its own, so update them all together. Otherwise, NuGet reports a version conflict.
