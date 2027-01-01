# Reference results

The JSON files hold generated items and the clusters that [`HDBSCAN`](https://scikit-learn.org/stable/modules/generated/sklearn.cluster.HDBSCAN.html) of scikit-learn finds in them. The .NET tests read them, so they do not need Python.

The tests require the same number of clusters, and accept a different cluster for at most 0.5% of the items: when several distances are equal, the result of scikit-learn changes with the order of the items.

To write the files again, from this folder:

```sh
python -m venv .venv
.venv/bin/pip install -r requirements.txt
.venv/bin/python generate.py
```

The seeds and the package versions are fixed, so the files should not change.
