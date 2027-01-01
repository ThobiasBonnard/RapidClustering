# Reference results

The JSON files hold generated items and the best total distance of 10 runs of `fasterpam`, from the Python [`kmedoids`](https://python-kmedoids.readthedocs.io/en/latest/) package. The .NET tests read them, so they do not need Python.

`kmedoids` is licensed under GPL-3.0. It is only run as an external tool: none of its code is copied here.

To write the files again, from this folder:

```sh
python -m venv .venv
.venv/bin/pip install -r requirements.txt
.venv/bin/python generate.py
```

The seeds and the package versions are fixed, so the files should not change.
