import resource
import subprocess
import sys
import time

from sklearn.cluster import HDBSCAN

from benchmark import GIGABYTE, RUNS, WARM_UP_DATA_SET, read_items, spread

DATA_SETS = ["groups-5000", "groups-20000", "covertype-20000", "scattered-20000"]
MIN_CLUSTER_SIZE = 25


def find_clusters(items, threads):
    return HDBSCAN(min_cluster_size=MIN_CLUSTER_SIZE, n_jobs=threads, copy=True).fit(items).labels_


def measure(name, threads):
    find_clusters(read_items(WARM_UP_DATA_SET), threads)
    items = read_items(name)
    seconds = []
    for _ in range(RUNS):
        start = time.perf_counter()
        labels = find_clusters(items, threads)
        seconds.append(time.perf_counter() - start)
    peak = resource.getrusage(resource.RUSAGE_SELF).ru_maxrss * 1024
    configuration = "1 thread" if threads == 1 else "all threads"
    print(
        f"| {name} | scikit-learn, {configuration} | {spread(seconds, 2)} | {peak / GIGABYTE:.2f} | "
        f"{labels.max() + 1} | {(labels < 0).sum():,} |")


def main():
    if len(sys.argv) == 3:
        measure(sys.argv[1], int(sys.argv[2]))
        return
    print("| Data set | Configuration | Seconds | Peak memory (GB) | Clusters | Items left out |", flush=True)
    print("|---|---|---|---|---|---|", flush=True)
    for name in DATA_SETS:
        for threads in (1, -1):
            subprocess.run([sys.executable, __file__, name, str(threads)], check=True)


if __name__ == "__main__":
    main()
