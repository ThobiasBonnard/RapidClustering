import json
from pathlib import Path

import kmedoids
import numpy as np
from scipy.spatial.distance import cdist

REFERENCE_RUNS = 10


def scattered_groups(random, item_count, dimensions, group_count):
    centers = random.uniform(0, 100, (group_count, dimensions))
    spreads = random.uniform(2, 12, group_count)
    groups = random.choice(group_count, item_count, p=random.dirichlet(np.full(group_count, 2)))
    points = centers[groups] + random.normal(size=(item_count, dimensions)) * spreads[groups, None]
    return np.round(points, 2)


def misspelled_words(random, item_count, word_count):
    letters = list("abcdefghijklmnopqrstuvwxyz")
    words = [list(random.choice(letters, random.integers(5, 12))) for _ in range(word_count)]
    items = []
    for _ in range(item_count):
        word = list(words[random.integers(word_count)])
        for _ in range(random.integers(0, 4)):
            position = random.integers(len(word))
            edit = random.integers(3)
            if edit == 0:
                word[position] = random.choice(letters)
            elif edit == 1:
                word.insert(position, random.choice(letters))
            elif len(word) > 1:
                del word[position]
        items.append("".join(word))
    return items


def levenshtein(first, second):
    previous = list(range(len(second) + 1))
    for row, first_letter in enumerate(first, 1):
        current = [row]
        for column, second_letter in enumerate(second, 1):
            current.append(min(
                previous[column] + 1,
                current[-1] + 1,
                previous[column - 1] + (first_letter != second_letter)))
        previous = current
    return previous[-1]


def levenshtein_matrix(words):
    matrix = np.zeros((len(words), len(words)))
    for row, word in enumerate(words):
        for column in range(row):
            matrix[row, column] = matrix[column, row] = levenshtein(word, words[column])
    return matrix


def best_total_distance(distances, cluster_count):
    single_precision = distances.astype(np.float32)
    totals = []
    for seed in range(REFERENCE_RUNS):
        medoids = kmedoids.fasterpam(single_precision, cluster_count, random_state=seed).medoids
        totals.append(distances[:, medoids].min(axis=1).sum())
    return min(totals)


def write_reference(name, items, distances, cluster_count):
    reference = {
        "clusterCount": cluster_count,
        "bestTotalDistance": round(float(best_total_distance(distances, cluster_count)), 6),
        "items": items,
    }
    path = Path(__file__).parent / f"{name}.json"
    path.write_text(json.dumps(reference, separators=(",", ":")) + "\n")


def main():
    plane = scattered_groups(np.random.default_rng(1), 3000, 2, 12)
    write_reference("plane-euclidean", plane.tolist(), cdist(plane, plane), 8)

    space = scattered_groups(np.random.default_rng(2), 2000, 16, 20)
    write_reference("space-manhattan", space.tolist(), cdist(space, space, "cityblock"), 15)

    words = misspelled_words(np.random.default_rng(3), 1500, 25)
    write_reference("words-levenshtein", words, levenshtein_matrix(words), 10)


if __name__ == "__main__":
    main()
