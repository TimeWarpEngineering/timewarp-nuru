# Round 1 — merged findings
**Date:** 2026-12-05
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: kanban/in-progress/612-release-4-0-0-beta-20.md (on `master` at `8231a440`); deleted on this branch in `3639c951`
- Description: `master` (`8231a440`, "land kanban 612") renamed `kanban/to-do/612-release-4-0-0-beta-20.md` to `kanban/in-progress/612-release-4-0-0-beta-20.md`. This branch made the same rename in `19824223`, then `3639c951` deleted that flat file and added `kanban/in-progress/612-release-4-0-0-beta-20/task.md`. The branch does not contain `8231a440`. A merge of `HEAD` with `master` conflicts, so the version-bump pull request cannot land as it stands. The conflict is the kanban card only; `source/Directory.Build.props` is not in the conflict. Checked with `git merge-tree --write-tree --name-only --messages HEAD master` because the branch is one commit behind `master` and both sides moved the same card. The command exited 1 and reported `CONFLICT (rename/delete): kanban/to-do/612-release-4-0-0-beta-20.md renamed to kanban/in-progress/612-release-4-0-0-beta-20.md in master, but deleted in HEAD.`
- Suggestion: Merge `master` into this branch and resolve the rename/delete by keeping the folder `kanban/in-progress/612-release-4-0-0-beta-20/task.md` and removing the flat `kanban/in-progress/612-release-4-0-0-beta-20.md`. Leave `<Version>` at `4.0.0-beta.20` and leave the proof pin at `4.0.0-beta.19`.
- Source: general
- Disposition notes: fixed in `a8194def` (implement-fix-2). Merged `origin/master` (`8231a440`) into the branch and resolved the rename/delete by removing the flat `kanban/in-progress/612-release-4-0-0-beta-20.md`; the folder card `task.md` stays. The flat card's text is already in `task.md`. `git merge-tree --write-tree --name-only HEAD origin/master` now exits 0. `<Version>` stays `4.0.0-beta.20`; the proof pin stays `4.0.0-beta.19`.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

The review prompt listed no screenshots. This task kitchen has no `evidence/` directory. No screenshot was opened. The page-judgment check does not apply to this version-bump diff.
