# Benchmarks

These benchmarks compare [`RapidClustering.KMedoids`](../src/RapidClustering.KMedoids/README.md) with the Python [`kmedoids`](https://python-kmedoids.readthedocs.io/en/latest/) package, on run time, peak memory and quality.

## Results

| Data set | Configuration | Seconds | Peak memory (GB) | Total distance |
|---|---|---|---|---|
| `groups-5000` | RapidClustering, every item | 0.62 (0.61 to 0.63) | 0.13 | 284,077 (284,077 to 284,077) |
| `groups-5000` | RapidClustering, default sample | 0.17 (0.16 to 0.20) | 0.06 | 287,176 (286,478 to 289,541) |
| `groups-5000` | kmedoids, 1 thread | 0.62 (0.60 to 0.82) | 0.21 | 284,077 (284,077 to 284,077) |
| `groups-5000` | kmedoids, all threads | 0.51 (0.50 to 0.71) | 0.21 | 284,077 (284,077 to 284,077) |
| `groups-20000` | RapidClustering, every item | 11.28 (11.14 to 12.00) | 1.74 | 1,060,937 (1,060,937 to 1,060,937) |
| `groups-20000` | RapidClustering, default sample | 0.64 (0.63 to 0.70) | 0.16 | 1,077,589 (1,070,404 to 1,083,251) |
| `groups-20000` | kmedoids, 1 thread | 11.22 (9.91 to 13.84) | 1.84 | 1,060,937 (1,060,937 to 1,063,133) |
| `groups-20000` | kmedoids, all threads | 7.87 (7.04 to 11.11) | 1.84 | 1,060,937 (1,060,937 to 1,063,133) |
| `covertype-20000` | RapidClustering, every item | 10.77 (10.71 to 12.01) | 1.74 | 36,403 (36,333 to 36,434) |
| `covertype-20000` | RapidClustering, default sample | 0.66 (0.62 to 0.71) | 0.16 | 36,595 (36,583 to 36,782) |
| `covertype-20000` | kmedoids, 1 thread | 12.62 (10.79 to 20.05) | 1.84 | 36,449 (36,405 to 36,527) |
| `covertype-20000` | kmedoids, all threads | 10.64 (9.50 to 16.86) | 1.84 | 36,449 (36,405 to 36,527) |
| `groups-100000` | RapidClustering, default sample | 3.77 (3.62 to 4.15) | 0.65 | 6,918,659 (6,911,354 to 6,967,958) |
| `groups-100000` | kmedoids | Not run: the matrix needs 40 GB | | |
| `covertype-581012` | RapidClustering, default sample | 29.86 (27.90 to 33.75) | 3.89 | 1,052,856 (1,050,720 to 1,053,754) |
| `covertype-581012` | RapidClustering, 1 GB budget | 6.20 (6.07 to 6.75) | 1.09 | 1,069,422 (1,067,345 to 1,077,345) |
| `covertype-581012` | kmedoids | Not run: the matrix needs 1,350 GB | | |

With 20,000 items, the default sample is 12 to 16 times faster than `kmedoids` with all threads, and the process uses 11 times less memory. In exchange, the median total distance is 0.4% to 1.6% higher.

With 100,000 items or more, the full distance matrix does not fit in the memory of this computer, so there is no reference to compare the quality with.

### Where RapidClustering is slower or less accurate

- **The default sample is less accurate.** Its median total distance is higher than the one of `kmedoids` on every data set where both ran: 1.1% on `groups-5000`, 1.6% on `groups-20000` and 0.4% on `covertype-20000`. The worst run is 2.1% above the median of `kmedoids`, on `groups-20000`.
- **With every item, RapidClustering is not faster.** It takes about as long as `kmedoids` with 1 thread on the generated groups. With all threads, `kmedoids` is faster: RapidClustering takes 22% more time on `groups-5000` and 43% more on `groups-20000`. On `covertype-20000`, both take about the same time.
- **With every item, RapidClustering saves little memory.** It stores the full distance matrix too: 1.74 GB instead of 1.84 GB with 20,000 items.
- **A memory budget costs accuracy.** On `covertype-581012`, a budget of 1 GB gives a total distance 1.6% higher than the default sample. The process peaks at 1.09 GB, because the budget does not cover the items or the .NET runtime.

## What is measured

Both libraries look for 20 clusters with the Euclidean distance. Each row of the results runs in its own process: one warm-up on `groups-5000`, then 5 measured runs with seeds 0 to 4.

- **Seconds**: computing the distances and searching the medoids, without reading the file. Median, then minimum and maximum.
- **Peak memory**: the most physical memory that the whole process used, runtime and data included.
- **Total distance**: sum of the distances between each item and its medoid, over all items. Lower is better. Median, then minimum and maximum.

| Configuration | Meaning |
|---|---|
| RapidClustering, every item | `SampleSize` is the number of items, so nothing is estimated |
| RapidClustering, default sample | Default options |
| RapidClustering, 1 GB budget | `MemoryBudgetInBytes` is 1,000,000,000 |
| kmedoids, 1 thread | `fasterpam` with `n_cpu=1`, on the full distance matrix |
| kmedoids, all threads | `fasterpam` with `n_cpu=-1`, on the full distance matrix |

To read the times fairly:

- RapidClustering uses one thread.
- The Python distances come from `cdist` of SciPy, which uses one thread and computes with 64-bit numbers. They are stored as 32-bit numbers, as in RapidClustering. The .NET distance is `TensorPrimitives.Distance`, which computes with 32-bit numbers.
- `kmedoids` is not run when the full distance matrix is larger than the available memory.

## Data sets

| Data set | Items | Values per item | Source |
|---|---|---|---|
| `groups-5000`, `groups-20000`, `groups-100000` | 5,000, 20,000 and 100,000 | 16 | Generated: 20 normal groups of different sizes and spreads, with fixed seeds |
| `covertype-581012` | 581,012 | 10 | Covertype, all items |
| `covertype-20000` | 20,000 | 10 | Covertype, random subset with a fixed seed |

Covertype: Blackard, J. (1998). Covertype [Dataset]. UCI Machine Learning Repository. <https://doi.org/10.24432/C50K5N>. It is licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Only its 10 numeric measurements are used, each scaled to a mean of 0 and a standard deviation of 1. The data is downloaded, not stored in this repository.

## Environment

| | |
|---|---|
| CPU | AMD Ryzen 5 3600X, 6 cores, 12 threads |
| RAM | 32 GB |
| Operating system | Fedora Linux 45, kernel 7.3.11 |
| .NET | SDK 10.0.116, runtime 10.0.16, `System.Numerics.Tensors` 10.0.16 |
| Python | 3.15.3, `kmedoids` 0.5.5, NumPy 2.6.0, SciPy 1.18.1 |

## Run them again

You need the .NET 10 SDK and Python. From the root of the repository, prepare the data once:

```sh
python -m venv benchmarks/python/.venv
benchmarks/python/.venv/bin/pip install -r benchmarks/python/requirements.txt
benchmarks/python/.venv/bin/python benchmarks/python/prepare.py
```

Then run one command per library. Each one prints its table:

```sh
dotnet run --configuration Release --project benchmarks/RapidClustering.Benchmarks
benchmarks/python/.venv/bin/python benchmarks/python/benchmark.py
```

`kmedoids` is licensed under GPL-3.0. It is only run as an external tool: none of its code is copied here.
