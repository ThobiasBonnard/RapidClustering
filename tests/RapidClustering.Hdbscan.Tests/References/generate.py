import json
from pathlib import Path

import hdbscan
import numpy as np
from sklearn.cluster import HDBSCAN


def scattered_groups(random, item_count, dimensions, group_count, noise_share):
    centers = random.uniform(0, 100, (group_count, dimensions))
    spreads = random.uniform(1, 8, group_count)
    groups = random.choice(group_count, item_count, p=random.dirichlet(np.full(group_count, 3)))
    points = centers[groups] + random.normal(size=(item_count, dimensions)) * spreads[groups, None]
    is_noise = random.random(item_count) < noise_share
    points[is_noise] = random.uniform(0, 100, (is_noise.sum(), dimensions))
    return np.round(points, 4).astype(np.float32)


def number_in_order_of_items(labels):
    numbers = {}
    return [-1 if label < 0 else numbers.setdefault(label, len(numbers)) for label in labels.tolist()]


def write_reference(name, points, metric, min_cluster_size, min_samples):
    model = HDBSCAN(
        min_cluster_size=min_cluster_size, min_samples=min_samples, metric=metric, algorithm="brute", copy=True)
    assignments = number_in_order_of_items(model.fit(points.astype(np.float64)).labels_)
    scorer = hdbscan.HDBSCAN(
        min_cluster_size=min_cluster_size, min_samples=min_samples - 1, metric=metric, algorithm="generic")
    outlier_scores = scorer.fit(points.astype(np.float64)).outlier_scores_
    reference = {
        "minClusterSize": min_cluster_size,
        "minSamples": min_samples,
        "assignments": assignments,
        "outlierScores": [round(score, 4) for score in outlier_scores.tolist()],
        "items": [[round(value, 4) for value in point] for point in points.tolist()],
    }
    path = Path(__file__).parent / f"{name}.json"
    path.write_text(json.dumps(reference, separators=(",", ":")) + "\n")
    print(name, max(assignments) + 1, "clusters,", assignments.count(-1), "noise")


def main():
    plane = scattered_groups(np.random.default_rng(1), 2000, 2, 10, 0.1)
    write_reference("plane-euclidean", plane, "euclidean", 20, 2)

    space = scattered_groups(np.random.default_rng(2), 1500, 16, 12, 0.05)
    write_reference("space-euclidean", space, "euclidean", 15, 10)

    block = scattered_groups(np.random.default_rng(3), 1500, 6, 8, 0.1)
    write_reference("space-manhattan", block, "manhattan", 25, 5)


if __name__ == "__main__":
    main()
