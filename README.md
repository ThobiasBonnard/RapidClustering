# RapidClustering

[![CI](https://github.com/ThobiasBonnard/RapidClustering/actions/workflows/ci.yml/badge.svg)](https://github.com/ThobiasBonnard/RapidClustering/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-14-512BD4)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)

Clustering algorithms for .NET, written in C#, for data sets that are too large for the usual implementations.

> **Status: early versions.** The API may still change before 1.0.

## Packages

Each algorithm has its own NuGet package, so you only install what you use. They all share the `RapidClustering` namespace and the same version number.

| Package | Algorithm | NuGet |
|---|---|---|
| [`RapidClustering.Hdbscan`](src/RapidClustering.Hdbscan/README.md) | HDBSCAN: finds the number of clusters and the outliers | [![NuGet](https://img.shields.io/nuget/v/RapidClustering.Hdbscan)](https://www.nuget.org/packages/RapidClustering.Hdbscan) |
| [`RapidClustering.KMedoids`](src/RapidClustering.KMedoids/README.md) | k-medoids with bounded memory | [![NuGet](https://img.shields.io/nuget/v/RapidClustering.KMedoids)](https://www.nuget.org/packages/RapidClustering.KMedoids) |

They need [`RapidClustering.Core`](src/RapidClustering.Core/README.md), which has fast distances between vectors. NuGet installs it with them. Update all the packages together: they only work with the same version of `RapidClustering.Core`.

## Example

Pass your own items and the numbers that describe them. The result has the same items, in groups:

```csharp
using RapidClustering;

var result = Hdbscan.Cluster(customers, minClusterSize: 20, customer => [customer.Age, customer.Orders]);

foreach (var cluster in result.Clusters)
{
    Console.WriteLine($"{cluster.Items.Count} customers, such as {cluster.Items[0].Name}");
}
```

## Benchmarks

[The benchmarks](benchmarks/README.md) compare the packages with other libraries on time, memory and quality, including the cases where RapidClustering is less accurate or gains little.

## Samples

- [Atlantic storm tracks](samples/StormTracks/README.md) analyzes where storms form and which routes they follow. It uses both packages, and a distance between paths of different lengths.
- [NBA player archetypes](samples/NbaArchetypes/README.md) gives a playing style to 428 players, finds who plays like whom, and draws a map of the league.

## Build

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```sh
dotnet build
dotnet test
```

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

[MIT](LICENSE), except the data file and the map of the NBA sample, which are under [CC BY-SA 4.0](samples/NbaArchetypes/README.md#data).
