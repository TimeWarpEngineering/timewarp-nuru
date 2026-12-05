# Round 2 — general
**Date:** 2026-12-05
**Scope reviewed:** Fix delta since round 1. Round 1 HEAD was `2d10e7d8`. This round reads `2d10e7d8`..`30c44d3b` (merge `a8194def` of `origin/master` `8231a440`, then kitchen commits `2a8f86e7` and `30c44d3b`) and re-checks the branch against `origin/master`.

## Summary

M1 is fixed. Merge `a8194def` has parents `2d10e7d8` and `8231a440`. Master's only commit past the old merge-base is `8231a440`, a rename of `kanban/to-do/612-release-4-0-0-beta-20.md` to the flat in-progress card, with no content edit. `git diff --name-status 2d10e7d8 a8194def` is empty: the merge kept the branch tree, so the flat card stays deleted and `kanban/in-progress/612-release-4-0-0-beta-20/task.md` stays. The folder card at the merge is a superset of that flat card. `git merge-base --is-ancestor origin/master HEAD` exits 0. `git rev-list --left-right --count origin/master...HEAD` is `0	6`. The flat path is absent at HEAD; the folder `task.md` is present.

The product diff versus `origin/master` is still the one required edit: `<Version>` in `source/Directory.Build.props` is `4.0.0-beta.20`. `Directory.Packages.props` still pins `TimeWarp.Nuru` at `4.0.0-beta.19` and `TimeWarp.SourceGenerators` at `1.0.0-beta.21`. No tag points at `3639c951`. Commits after the merge change only this task kitchen. The goal restatement matches the walk scope (version bump only; the launcher cuts the release). Tasks 609 and 607 are already on `origin/master` (pull requests #444 and #443). Recorded `## Results` cover `./bin/dev build` on the bump and again after the merge, and they record a clean merge-tree. Those gates were not re-run.

## Issues

No new issues.

## Resolved prior

### M1 — Severity: bug — Status: fixed
- File: `kanban/in-progress/612-release-4-0-0-beta-20.md` (deleted); folder card kept
- Description: Round 1's rename/delete conflict is gone. `origin/master` (`8231a440`) is a parent of `a8194def` and an ancestor of HEAD. The resolution keeps the folder card and drops the flat card. `<Version>` stays `4.0.0-beta.20`. The proof pin stays `4.0.0-beta.19`.
- Status: fixed
