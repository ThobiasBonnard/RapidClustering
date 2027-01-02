# Reference results

The JSON files hold generated items and the clusters that [`HDBSCAN`](https://scikit-learn.org/stable/modules/generated/sklearn.cluster.HDBSCAN.html) of scikit-learn finds in them, with the outlier scores of the [`hdbscan`](https://pypi.org/project/hdbscan/) package, because scikit-learn does not have them. The .NET tests read them, so they do not need Python.

The tests require the same number of clusters, and accept a different cluster or score for at most 0.5% of the items: when several distances are equal, the results of the Python packages change with the order of the items.

`hdbscan` does not count the item itself in `min_samples`, unlike scikit-learn and this library, so the script gives it one less.

To write the files again, from this folder, with Python 3.14 or earlier (`hdbscan` has no package for later versions yet):

```sh
python -m venv .venv
.venv/bin/pip install -r requirements.txt
.venv/bin/python generate.py
```

The seeds and the package versions are fixed, so the files should not change.
