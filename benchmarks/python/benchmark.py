import resource
import statistics
import subprocess
import sys
import time
from pathlib import Path

import kmedoids
import numpy as np
from scipy.spatial.distance import cdist

DATA = Path(__file__).parent.parent / "data"
DATA_SETS = ["groups-5000", "groups-20000", "covertype-20000", "groups-100000", "covertype-581012"]
WARM_UP_DATA_SET = "groups-5000"
CLUSTER_COUNT = 20
RUNS = 5
ROWS_PER_BLOCK = 1_000
GIGABYTE = 1e9


def read_items(name):
    with open(DATA / f"{name}.bin", "rb") as file:
        item_count, dimensions = np.fromfile(file, dtype="<i4", count=2)
        return np.fromfile(file, dtype="<f4").reshape(item_count, dimensions)


def compute_distances(items):
    distances = np.empty((len(items), len(items)), dtype=np.float32)
    for start in range(0, len(items), ROWS_PER_BLOCK):
        distances[start:start + ROWS_PER_BLOCK] = cdist(items[start:start + ROWS_PER_BLOCK], items)
    return distances


def find_medoids(items, seed, threads):
    return kmedoids.fasterpam(compute_distances(items), CLUSTER_COUNT, random_state=seed, n_cpu=threads).medoids


def total_distance(items, medoids):
    return cdist(items, items[medoids]).min(axis=1).sum()


def available_memory():
    fields = dict(line.split(":") for line in Path("/proc/meminfo").read_text().splitlines())
    return int(fields["MemAvailable"].split()[0]) * 1024


def spread(values, digits):
    return f"{statistics.median(values):,.{digits}f} ({min(values):,.{digits}f} to {max(values):,.{digits}f})"


def measure(name, threads):
    find_medoids(read_items(WARM_UP_DATA_SET), 0, threads)
    items = read_items(name)
    seconds, totals = [], []
    for seed in range(RUNS):
        start = time.perf_counter()
        medoids = find_medoids(items, seed, threads)
        seconds.append(time.perf_counter() - start)
        totals.append(total_distance(items, medoids))
    peak = resource.getrusage(resource.RUSAGE_SELF).ru_maxrss * 1024
    label = "1 thread" if threads == 1 else "all threads"
    print(f"| {name} | kmedoids, {label} | {spread(seconds, 2)} | {peak / GIGABYTE:.2f} | {spread(totals, 0)} |")


def main():
    if len(sys.argv) == 3:
        measure(sys.argv[1], int(sys.argv[2]))
        return
    print("| Data set | Configuration | Seconds | Peak memory (GB) | Total distance |", flush=True)
    print("|---|---|---|---|---|", flush=True)
    for name in DATA_SETS:
        matrix_bytes = 4 * len(read_items(name)) ** 2
        if matrix_bytes > available_memory():
            print(f"| {name} | kmedoids | Not run: the matrix needs {matrix_bytes / GIGABYTE:,.0f} GB | | |", flush=True)
            continue
        for threads in (1, -1):
            subprocess.run([sys.executable, __file__, name, str(threads)], check=True)


if __name__ == "__main__":
    main()
