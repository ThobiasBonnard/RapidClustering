# Benchmarks

These benchmarks compare the packages with other libraries, on run time, peak memory and quality:

- [k-medoids](#k-medoids): [`RapidClustering.KMedoids`](../src/RapidClustering.KMedoids/README.md) and the Python [`kmedoids`](https://python-kmedoids.readthedocs.io/en/latest/) package
- [HDBSCAN](#hdbscan): [`RapidClustering.Hdbscan`](../src/RapidClustering.Hdbscan/README.md), [`HdbscanSharp`](https://www.nuget.org/packages/HdbscanSharp) and [`HDBSCAN`](https://scikit-learn.org/stable/modules/generated/sklearn.cluster.HDBSCAN.html) of scikit-learn

## k-medoids

| Data set | Configuration | Seconds | Peak memory (GB) | Total distance |
|---|---|---|---|---|
| `groups-5000` | RapidClustering, every item, 1 thread | 0.37 (0.37 to 0.39) | 0.14 | 284,077 (284,077 to 284,077) |
| `groups-5000` | RapidClustering, every item, all threads | 0.16 (0.13 to 0.16) | 0.14 | 284,077 (284,077 to 284,077) |
| `groups-5000` | RapidClustering, default sample, 1 thread | 0.11 (0.10 to 0.14) | 0.06 | 287,176 (286,478 to 289,541) |
| `groups-5000` | RapidClustering, default sample, all threads | 0.09 (0.05 to 0.10) | 0.06 | 287,176 (286,478 to 289,541) |
| `groups-5000` | kmedoids, 1 thread | 0.62 (0.60 to 0.82) | 0.21 | 284,077 (284,077 to 284,077) |
| `groups-5000` | kmedoids, all threads | 0.51 (0.50 to 0.71) | 0.21 | 284,077 (284,077 to 284,077) |
| `groups-20000` | RapidClustering, every item, 1 thread | 5.56 (5.53 to 6.36) | 1.74 | 1,060,937 (1,060,937 to 1,060,937) |
| `groups-20000` | RapidClustering, every item, all threads | 1.22 (1.19 to 1.26) | 1.74 | 1,060,937 (1,060,937 to 1,060,937) |
| `groups-20000` | RapidClustering, default sample, 1 thread | 0.42 (0.41 to 0.48) | 0.16 | 1,077,589 (1,070,404 to 1,083,251) |
| `groups-20000` | RapidClustering, default sample, all threads | 0.11 (0.09 to 0.23) | 0.17 | 1,077,589 (1,070,404 to 1,083,251) |
| `groups-20000` | kmedoids, 1 thread | 11.22 (9.91 to 13.84) | 1.84 | 1,060,937 (1,060,937 to 1,063,133) |
| `groups-20000` | kmedoids, all threads | 7.87 (7.04 to 11.11) | 1.84 | 1,060,937 (1,060,937 to 1,063,133) |
| `covertype-20000` | RapidClustering, every item, 1 thread | 6.06 (5.85 to 6.96) | 1.74 | 36,403 (36,333 to 36,434) |
| `covertype-20000` | RapidClustering, every item, all threads | 1.34 (1.25 to 1.37) | 1.74 | 36,403 (36,333 to 36,434) |
| `covertype-20000` | RapidClustering, default sample, 1 thread | 0.45 (0.43 to 0.50) | 0.16 | 36,595 (36,583 to 36,782) |
| `covertype-20000` | RapidClustering, default sample, all threads | 0.11 (0.11 to 0.24) | 0.16 | 36,595 (36,583 to 36,782) |
| `covertype-20000` | kmedoids, 1 thread | 12.62 (10.79 to 20.05) | 1.84 | 36,449 (36,405 to 36,527) |
| `covertype-20000` | kmedoids, all threads | 10.64 (9.50 to 16.86) | 1.84 | 36,449 (36,405 to 36,527) |
| `groups-100000` | RapidClustering, default sample, 1 thread | 2.25 (2.23 to 2.57) | 0.65 | 6,918,659 (6,911,354 to 6,967,958) |
| `groups-100000` | RapidClustering, default sample, all threads | 0.44 (0.42 to 0.56) | 0.65 | 6,918,659 (6,911,354 to 6,967,958) |
| `groups-100000` | kmedoids | Not run: the matrix needs 40 GB | | |
| `covertype-581012` | RapidClustering, default sample, 1 thread | 17.21 (16.02 to 36.45) | 3.89 | 1,052,856 (1,050,720 to 1,053,754) |
| `covertype-581012` | RapidClustering, default sample, all threads | 2.84 (2.74 to 3.25) | 3.89 | 1,052,856 (1,050,720 to 1,053,754) |
| `covertype-581012` | RapidClustering, 1 GB budget, 1 thread | 4.30 (4.14 to 4.79) | 1.09 | 1,071,349 (1,070,362 to 1,076,502) |
| `covertype-581012` | RapidClustering, 1 GB budget, all threads | 0.80 (0.74 to 1.07) | 1.09 | 1,071,349 (1,070,362 to 1,076,502) |
| `covertype-581012` | kmedoids | Not run: the matrix needs 1,350 GB | | |

With 20,000 items and all threads, compared to `kmedoids`:

- The default sample is about 70 to 100 times faster, and the process uses 11 times less memory. In exchange, the median total distance is 0.4% to 1.6% higher.
- With every item, RapidClustering is 6 to 8 times faster, for the same memory and an equal or slightly lower total distance.

In these `kmedoids` runs, a quarter to a third of the time goes to the distances, which SciPy computes on one thread. The rest goes to the search. With 1 thread for both libraries and every item, RapidClustering is about 2 times faster.

On `covertype-581012` with the default sample and 1 thread, one run took 36 seconds. It did not happen again: 10 more runs took 16 to 19 seconds.

With 100,000 items or more, the full distance matrix does not fit in the memory of this computer, so there is no reference to compare the quality with.

### Where RapidClustering is less accurate or gains little

- **The default sample is less accurate.** Its median total distance is higher than the one of `kmedoids` on every data set where both ran: 1.1% on `groups-5000`, 1.6% on `groups-20000` and 0.4% on `covertype-20000`. The worst run is 2.1% above the median of `kmedoids`, on `groups-20000`.
- **With every item, RapidClustering saves little memory.** It stores the full distance matrix too: 1.74 GB instead of 1.84 GB with 20,000 items.
- **A memory budget costs accuracy.** On `covertype-581012`, a budget of 1 GB gives a total distance 1.8% higher than the default sample. The process peaks at 1.09 GB, because the budget does not cover the items or the .NET runtime.
- **Threads help less on small data.** On `groups-5000` with the default sample, all threads only save 0.02 seconds.

### What is measured for k-medoids

Both libraries look for 20 clusters with the Euclidean distance. Each row of the results runs in its own process: one warm-up on `groups-5000`, then 5 measured runs with seeds 0 to 4.

- **Seconds**: computing the distances and searching the medoids, without reading the file. Median, then minimum and maximum.
- **Peak memory**: the most physical memory that the whole process used, runtime and data included.
- **Total distance**: sum of the distances between each item and its medoid, over all items. Lower is better. Median, then minimum and maximum.

| Configuration | Meaning |
|---|---|
| RapidClustering, every item | `SampleSize` is the number of items, so nothing is estimated |
| RapidClustering, default sample | Default options |
| RapidClustering, 1 GB budget | `MemoryBudgetInBytes` is 1,000,000,000 |
| RapidClustering, 1 thread | `MaxDegreeOfParallelism` is 1, the default |
| RapidClustering, all threads | `MaxDegreeOfParallelism` is -1 |
| kmedoids, 1 thread | `fasterpam` with `n_cpu=1`, on the full distance matrix |
| kmedoids, all threads | `fasterpam` with `n_cpu=-1`, on the full distance matrix |

To read the times fairly:

- The Python distances come from `cdist` of SciPy, which computes with 64-bit numbers and uses one thread, even with `n_cpu=-1`. They are stored as 32-bit numbers, as in RapidClustering.
- The .NET distance is `VectorDistance.Euclidean`, which computes with 32-bit numbers. With all threads, RapidClustering also computes the distances on several threads.
- `kmedoids` is not run when the full distance matrix is larger than the available memory.

## HDBSCAN

| Data set | Configuration | Seconds | Peak memory (GB) | Clusters | Items left out |
|---|---|---|---|---|---|
| `groups-5000` | RapidClustering, 1 thread | 0.21 (0.21 to 0.23) | 0.04 | 15 | 840 |
| `groups-5000` | RapidClustering, all threads | 0.08 (0.05 to 0.09) | 0.04 | 15 | 840 |
| `groups-5000` | HdbscanSharp | 0.48 (0.48 to 0.51) | 0.06 | 15 | 840 |
| `groups-5000` | scikit-learn, 1 thread | 0.32 (0.32 to 0.34) | 0.14 | 15 | 839 |
| `groups-5000` | scikit-learn, all threads | 0.23 (0.22 to 0.23) | 0.14 | 15 | 839 |
| `groups-20000` | RapidClustering, 1 thread | 1.41 (1.41 to 1.44) | 0.05 | 19 | 4,241 |
| `groups-20000` | RapidClustering, all threads | 0.32 (0.31 to 0.38) | 0.05 | 19 | 4,241 |
| `groups-20000` | HdbscanSharp | 8.25 (8.17 to 8.28) | 0.06 | 19 | 4,241 |
| `groups-20000` | scikit-learn, 1 thread | 3.99 (3.94 to 4.04) | 0.16 | 19 | 4,236 |
| `groups-20000` | scikit-learn, all threads | 2.94 (2.89 to 2.97) | 0.17 | 19 | 4,236 |
| `covertype-20000` | RapidClustering, 1 thread | 0.60 (0.60 to 0.63) | 0.05 | 2 | 15,611 |
| `covertype-20000` | RapidClustering, all threads | 0.12 (0.11 to 0.25) | 0.05 | 2 | 15,611 |
| `covertype-20000` | HdbscanSharp | 7.85 (7.70 to 8.69) | 0.06 | 2 | 15,611 |
| `covertype-20000` | scikit-learn, 1 thread | 3.01 (3.00 to 3.03) | 0.16 | 2 | 15,610 |
| `covertype-20000` | scikit-learn, all threads | 2.36 (2.32 to 2.39) | 0.17 | 2 | 15,610 |
| `scattered-20000` | RapidClustering, 1 thread | 13.82 (13.68 to 13.88) | 0.06 | 0 | 20,000 |
| `scattered-20000` | RapidClustering, all threads | 1.89 (1.88 to 1.94) | 0.06 | 0 | 20,000 |
| `scattered-20000` | HdbscanSharp | 11.26 (10.69 to 11.45) | 0.07 | 0 | 20,000 |
| `scattered-20000` | scikit-learn, 1 thread | 25.26 (24.90 to 26.67) | 0.17 | 0 | 20,000 |
| `scattered-20000` | scikit-learn, all threads | 10.52 (10.34 to 10.70) | 0.18 | 0 | 20,000 |
| `groups-100000` | RapidClustering, 1 thread | 18.80 (18.54 to 18.95) | 0.08 | 19 | 35,788 |
| `groups-100000` | RapidClustering, all threads | 2.91 (2.89 to 3.07) | 0.08 | 19 | 35,788 |
| `covertype-581012` | RapidClustering, all threads | 6.80 (6.79 to 7.06) | 0.20 | 4 | 752 |

With 20,000 items that form groups and all threads, RapidClustering is about 25 to 65 times faster than `HdbscanSharp`, and 9 to 20 times faster than scikit-learn. With 1 thread, it is 6 to 13 times faster than `HdbscanSharp`, and 3 to 5 times faster than scikit-learn. All the libraries find the same number of clusters.

### Where RapidClustering is slower or gains little

- **Without groups and with 1 thread, `HdbscanSharp` is faster**: 11 seconds instead of 14 on `scattered-20000`. RapidClustering is fast because it skips the vectors that are too far to matter, and there are none in this data set.
- **With a distance function, nothing is skipped.** These results only apply to the Euclidean distance between vectors or features.
- **`HdbscanSharp` uses little memory too**: 0.06 GB instead of 0.05 GB on `groups-20000`.

### What is measured for HDBSCAN

The Euclidean distance is used, with 25 for both the minimum cluster size and the minimum number of samples. Each row of the results runs in its own process: one warm-up on `groups-5000`, then 5 measured runs. There is no random draw.

- **Seconds**: the whole clustering, without reading the file. Median, then minimum and maximum.
- **Peak memory**: the most physical memory that the whole process used, runtime and data included.
- **Items left out**: items that are in no cluster. The few differences with scikit-learn come from [equal distances](../src/RapidClustering.Hdbscan/README.md#equal-distances).

To read the times fairly:

- `HdbscanSharp` has no setting for the number of threads. It is run with its own Euclidean distance, and it also computes an outlier score for each item.
- scikit-learn is run with its default options, except `n_jobs`, which is 1 or -1.
- On `groups-100000` and `covertype-581012`, only RapidClustering was run.

## Data sets

| Data set | Items | Values per item | Source |
|---|---|---|---|
| `groups-5000`, `groups-20000`, `groups-100000` | 5,000, 20,000 and 100,000 | 16 | Generated: 20 normal groups of different sizes and spreads, with fixed seeds |
| `scattered-20000` | 20,000 | 64 | Generated: values drawn evenly between 0 and 1, without any group, with a fixed seed |
| `covertype-581012` | 581,012 | 10 | Covertype, all items |
| `covertype-20000` | 20,000 | 10 | Covertype, random subset with a fixed seed |

Covertype: Blackard, J. (1998). Covertype [Dataset]. UCI Machine Learning Repository. <https://doi.org/10.24432/C50K5N>. It is licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Only its 10 numeric measurements are used, each scaled to a mean of 0 and a standard deviation of 1. The data is downloaded, not stored in this repository.

## Environment

| | |
|---|---|
| CPU | AMD Ryzen 5 3600X, 6 cores, 12 threads |
| RAM | 32 GB |
| Operating system | Fedora Linux 45, kernel 7.3.11 |
| .NET | SDK 10.0.116, runtime 10.0.16 |
| Python | 3.15.3, `kmedoids` 0.5.5, scikit-learn 1.10.0, NumPy 2.6.0, SciPy 1.18.1 |
| NuGet | `HdbscanSharp` 3.0.1 |

## Run them again

You need the .NET 10 SDK and Python. From the root of the repository, prepare the data once:

```sh
python -m venv benchmarks/python/.venv
benchmarks/python/.venv/bin/pip install -r benchmarks/python/requirements.txt
benchmarks/python/.venv/bin/python benchmarks/python/prepare.py
```

Then run two commands per algorithm, one for .NET and one for Python. Each one prints its table:

```sh
dotnet run --configuration Release --project benchmarks/RapidClustering.Benchmarks -- kmedoids
benchmarks/python/.venv/bin/python benchmarks/python/benchmark.py
```

```sh
dotnet run --configuration Release --project benchmarks/RapidClustering.Benchmarks -- hdbscan
benchmarks/python/.venv/bin/python benchmarks/python/hdbscan_benchmark.py
```

`kmedoids` is licensed under GPL-3.0. It is only run as an external tool: none of its code is copied here.
