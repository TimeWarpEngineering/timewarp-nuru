# Round 2 — merged findings
**Date:** 2026-12-08
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/timewarp-nuru-devcli/readme.md:43 and source/timewarp-nuru-devcli/readme.md:172
- Description: The DevCli package readme stated `git diff --name-only base...head` after the code changed to `--no-renames` (round 1).
- Suggestion: Name `--no-renames` in both mentions and say a moved file is listed at both paths.
- Source: general
- Disposition notes: fixed in 3908f498. Re-verified in round 2: both mentions name the flag, and step 3 says a moved file is listed at both paths, so a move out of a build root builds.

### M2 — Severity: suggestion — Status: fixed
- File: kanban/in-progress/605-keep-both-paths-when-list-changed-paths-async-diffs-a-rename/task.md (`### How to validate`)
- Description: The record had no test run that covered the TimeWarp.Terminal 2.0.0-beta.7 bump (round 1).
- Suggestion: Record a test run on the bumped pins.
- Source: general
- Disposition notes: fixed. The record now has `./bin/dev build` on the bumped pins and two `TestTerminal` test files (builder-02 3/3, capabilities-02 10/10; the counts match the files). The record says the full suite was not run by the walk and is CI's gate on the pull request before merge.

No new findings in round 2.

## Verified without findings

- The delta's only product change is `source/timewarp-nuru-devcli/readme.md`. The readme text matches the arguments at `pull-request-build-classifier.cs:240` and the failure message at line 158.
- `git diff 74ff60bf..HEAD --check` reports no whitespace errors.
- `changelog.md:14` (the task 595 Added entry) still says `git diff --name-only base...head`. It records what 595 shipped, and the task 605 Fixed entry at `changelog.md:35` in the same Unreleased section states the new command. Not a finding.
- No targeted command was run. No build, test run, or audit was run by the reviewer.

## Evidence

The prompt listed no screenshots under `evidence/`, and the kitchen has no `evidence/` folder. None viewed.

## Duplicates / conflicts

- One reviewer; nothing to collapse.
