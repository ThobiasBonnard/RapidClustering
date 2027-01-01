# Contributing to RapidClustering

Thanks for your interest. Everything in this repository is in English: code, commits, issues and pull requests.

## Before you start

- Open an issue first, or pick an existing one, so that the goal and the acceptance criteria are clear.
- All code is written from published papers. Do not copy or translate code from another project, whatever its license. Cite the paper in your pull request.

## Build and test

You need the .NET 10 SDK. Run these commands from the root of the repository:

```sh
dotnet restore
dotnet format --verify-no-changes
dotnet build --configuration Release
dotnet test --configuration Release
```

CI runs the same commands in a job named `build`, which must pass before a merge. Warnings are errors. If the format check fails, run `dotnet format` and commit the result.

## Code style

- Public types and their members have XML documentation, because editors show it to the people who use the package. The build fails if it is missing.
- The code has no other comments. Names of types, methods and variables say what the code does. If a part needs an explanation, rename it or move it to a method with a clear name.
- The usage, the options and the papers are described in the README of each package.

## Packages

- Each algorithm has its own project in `src/`, its own test project in `tests/` and its own NuGet package, named `RapidClustering.<Algorithm>`.
- Public types are in the `RapidClustering` namespace.
- Code is shared between packages only once two of them need it. It goes in `RapidClustering.Core`, which the other packages reference. A type is public there only if it is useful to the people who use the packages.
- Each package needs exactly the same version of `RapidClustering.Core` as its own, so its internal code can change at any time. CI checks it.
- Every package has the same version number, even when only one of them changed. The maintainer publishes them all by pushing a tag with the version, such as `v0.3.0`. The workflow publishes every package of `src/`, then creates a GitHub release with its notes.

## Workflow

1. **One issue = one branch = one pull request.** The maintainer keeps at most one open branch besides `main`: if another one exists, it is finished first.

2. **Start from the latest `main`.**

   ```sh
   git fetch origin
   git switch --no-track -c feat/<issue>/<slug> origin/main
   ```

   Branch prefixes: `feat`, `fix`, `perf`, `docs`, `test`, `chore`.

3. **Make small commits** that follow [Conventional Commits](https://www.conventionalcommits.org). They land on `main` as they are, so each one must build and pass the tests. Clean them up with a rebase before you open the pull request.

4. **Rebase on `main`** before you open the pull request, and again before the merge if `main` has moved.

   ```sh
   git fetch origin
   git rebase origin/main
   git push --force-with-lease
   ```

   Never merge `main` into your branch. Never use `--force` on its own.

5. **Open the pull request** with `Closes #<issue>` in its description, then wait for CI. A documentation or configuration pull request can be merged once CI is green. A code pull request always waits for the maintainer's approval.

6. **The maintainer merges** with a rebase, which keeps the history of `main` linear:

   ```sh
   gh pr merge --rebase --delete-branch
   ```

   Only `main` should be left afterwards. GitHub rewrites the commit SHAs when it merges, so `git branch -d` may refuse to delete your local branch: use `-D` in that case only.

If you work from a fork, add this repository as a remote named `upstream` and use `upstream/main` instead of `origin/main` in the commands above.
