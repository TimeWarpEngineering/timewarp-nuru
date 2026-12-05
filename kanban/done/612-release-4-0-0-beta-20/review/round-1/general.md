# Round 1 — general
**Date:** 2026-12-05
**Scope reviewed:** branch `task/612-release-4-0-0-beta-20` vs `master`. Product file `source/Directory.Build.props`. Proof pin in `Directory.Packages.props`. Kanban card path against master's land of the flat in-progress file.

## Summary

The product diff is the one required edit: `<Version>` in `source/Directory.Build.props` is `4.0.0-beta.20`. No other product file changes. `Directory.Packages.props` still pins the published-package proof `TimeWarp.Nuru` at `4.0.0-beta.19`. No tag points at the bump commit. The goal restatement matches the original walk scope (version bump only; the launcher cuts the release). Recorded `## Results` cover `./bin/dev build` (0 warnings, 0 errors) and say tests were not run because no test asserts the version property. Those gates were not re-run.

The branch is one commit behind `master`. That commit and this branch both moved the flat task card, then this branch deleted the flat file when it folderized. A merge with master stops on that rename/delete. The version file itself is not part of the conflict.

## Issues

### Issue 1 — Severity: bug
- File: kanban/in-progress/612-release-4-0-0-beta-20.md (on `master` at `8231a440`); deleted on this branch in `3639c951`
- Description: `master` (`8231a440`, "land kanban 612") renamed `kanban/to-do/612-release-4-0-0-beta-20.md` to `kanban/in-progress/612-release-4-0-0-beta-20.md`. This branch made the same rename in `19824223`, then `3639c951` deleted that flat file and added `kanban/in-progress/612-release-4-0-0-beta-20/task.md`. The branch does not contain `8231a440`. A merge of `HEAD` with `master` conflicts, so the version-bump pull request cannot land as it stands. The conflict is the kanban card only; `source/Directory.Build.props` is not in the conflict. Checked with `git merge-tree --write-tree --name-only --messages HEAD master` because the branch is one commit behind `master` and both sides moved the same card. The command exited 1 and reported `CONFLICT (rename/delete): kanban/to-do/612-release-4-0-0-beta-20.md renamed to kanban/in-progress/612-release-4-0-0-beta-20.md in master, but deleted in HEAD.`
- Suggestion: Merge `master` into this branch and resolve the rename/delete by keeping the folder `kanban/in-progress/612-release-4-0-0-beta-20/task.md` and removing the flat `kanban/in-progress/612-release-4-0-0-beta-20.md`. Leave `<Version>` at `4.0.0-beta.20` and leave the proof pin at `4.0.0-beta.19`.
- Status: open
