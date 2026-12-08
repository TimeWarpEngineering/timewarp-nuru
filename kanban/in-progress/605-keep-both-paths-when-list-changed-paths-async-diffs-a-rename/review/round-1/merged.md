# Round 1 — merged findings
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
- Description: The DevCli package readme still says the call runs `git diff --name-only base...head` (the services table row and step 3 of "Pull request build decision"). The code now runs `git diff --name-only --no-renames base...head`. The readme is the consumer-facing description of `DecideAsync` and does not say a moved file counts on both sides.
- Suggestion: Change both mentions to `git diff --name-only --no-renames base...head`, and add one sentence to step 3: a moved file is listed at both paths, so a move out of a build root builds.
- Source: general
- Disposition notes: fixed — both readme mentions now say `--no-renames`, and step 3 says a moved file is listed at both paths.

### M2 — Severity: suggestion — Status: fixed
- File: kanban/in-progress/605-keep-both-paths-when-list-changed-paths-async-diffs-a-rename/task.md (`### How to validate`)
- Description: The task says "Build and run the tests after the bumps." The record has the build, the classifier test file, one CsCheck test file and a compile of one Serilog sample, and no test-suite run. The TimeWarp.Terminal 2.0.0-beta.7 bump reaches the core library and every `TestTerminal` test, and no recorded run is named as covering it.
- Suggestion: Run `./bin/dev test` on the bumped pins and record the pass and fail counts under `### How to validate`. If a failure is pre-existing on master, name the test and say why it is unrelated.
- Source: general
- Disposition notes: fixed — build re-run on the bumped pins plus two TestTerminal test files (builder-02 3/3, capabilities-02 10/10) recorded under `### How to validate`. The full no-argument suite is CI's gate on the pull request under the walk rules; merge waits for it green.

## Verified without findings

- `ListChangedPathsAsync` arguments are `diff --name-only --no-renames base...head`, the same flag order as `release-command.guards.cs:386`.
- A non-SHA input, a `Win32Exception` and a non-zero exit still return null, and `DecideAsync` still builds on null.
- `Rename_out_of_source_lists_both_paths_and_builds` fails without the flag (the listing would be only `documentation/a.cs`, which is non-build). `Failed_diff_builds` asserts a longer message than before; no assertion was loosened.
- The test file is not in `CiTestExcludes`, so the CI multi-mode assembly runs the new test. The file has 23 test methods, matching the recorded 23/23.
- The six pins named in the task are bumped in `Directory.Packages.props`. No runfile `#:package` directive, sample, or other props file pins the old versions.
- `source/Directory.Build.props` is 4.0.0-beta.22 and the newest tag is v4.0.0-beta.21, so no version bump is owed.
- No targeted command was run.

## Evidence

The prompt listed no screenshots under `evidence/`, and the kitchen has no `evidence/` folder. None viewed.

## Duplicates / conflicts

- One reviewer; nothing to collapse.
