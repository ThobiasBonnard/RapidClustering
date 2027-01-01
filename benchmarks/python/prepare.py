import gzip
import hashlib
import io
import urllib.request
import zipfile
from pathlib import Path

import numpy as np

DATA = Path(__file__).parent.parent / "data"
COVERTYPE_URL = "https://archive.ics.uci.edu/static/public/31/covertype.zip"
COVERTYPE_SHA256 = "89a975c2457cd48e824238ae43c5a3cb762e42c4b4078d9b44a4514055105f6d"
COVERTYPE_MEASUREMENTS = 10


def write_items(name, items):
    with open(DATA / f"{name}.bin", "wb") as file:
        np.array(items.shape, dtype="<i4").tofile(file)
        items.astype("<f4").tofile(file)
    print(f"{name}: {items.shape[0]} items of {items.shape[1]} values")


def generate_groups(item_count, seed, dimensions=16, group_count=20):
    random = np.random.default_rng(seed)
    centers = random.uniform(0, 100, (group_count, dimensions))
    spreads = random.uniform(5, 25, group_count)
    groups = random.choice(group_count, item_count, p=random.dirichlet(np.full(group_count, 2)))
    return centers[groups] + random.normal(size=(item_count, dimensions)) * spreads[groups, None]


def generate_scattered(item_count, seed, dimensions=64):
    return np.random.default_rng(seed).uniform(0, 1, (item_count, dimensions))


def download_covertype():
    with urllib.request.urlopen(COVERTYPE_URL) as response:
        archive = response.read()
    if hashlib.sha256(archive).hexdigest() != COVERTYPE_SHA256:
        raise ValueError("The Covertype archive is not the expected one.")
    with zipfile.ZipFile(io.BytesIO(archive)) as files:
        rows = gzip.decompress(files.read("covtype.data.gz"))
    measurements = np.loadtxt(io.BytesIO(rows), delimiter=",", usecols=range(COVERTYPE_MEASUREMENTS))
    return (measurements - measurements.mean(axis=0)) / measurements.std(axis=0)


def main():
    DATA.mkdir(exist_ok=True)
    for seed, item_count in enumerate([5_000, 20_000, 100_000]):
        write_items(f"groups-{item_count}", generate_groups(item_count, seed))
    write_items("scattered-20000", generate_scattered(20_000, 3))
    covertype = download_covertype()
    subset = np.random.default_rng(0).choice(len(covertype), 20_000, replace=False)
    write_items("covertype-20000", covertype[subset])
    write_items("covertype-581012", covertype)


if __name__ == "__main__":
    main()
