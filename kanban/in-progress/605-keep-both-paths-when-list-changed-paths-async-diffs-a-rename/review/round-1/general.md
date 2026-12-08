# Round 1 — general
**Date:** 2026-12-08
**Scope reviewed:** `git diff master...HEAD` (product commit 346654b4): `pull-request-build-classifier.cs`, `pull-request-build-01-classifier.cs`, `Directory.Packages.props`, `changelog.md`, plus the kitchen `## Results` and `### How to validate` record.

## Summary

The code change is correct and small. `ListChangedPathsAsync` now passes `--no-renames`, the argument order matches `release-command.guards.cs`, the null-on-failure path is untouched, and the failure message, the XML summary and the Design region name the flag. The new test `Rename_out_of_source_lists_both_paths_and_builds` is discriminating: without the flag the listing is only `documentation/a.cs`, every path is non-build, and both the `ChangedPaths` and the `RequiresBuild` assertions fail. `Failed_diff_builds` was tightened, not loosened. The test file is compiled into the CI multi-mode assembly (it is not in `CiTestExcludes`), so CI runs the new test. All six pins named in the task are bumped and no other file pins those versions. No targeted command was run. Two things are open: the shipped package readme still states the old command, and the record has no test-suite run after the pin bumps.

## Issues

### Issue 1 — Severity: suggestion
- File: source/timewarp-nuru-devcli/readme.md:43 and source/timewarp-nuru-devcli/readme.md:172
- Description: The DevCli package readme still says the call runs `git diff --name-only base...head` in two places: the services table row for `PullRequestBuildClassifier` and step 3 of "Pull request build decision". The code now runs `git diff --name-only --no-renames base...head`. The readme is the consumer-facing description of `DecideAsync`, and it is the only place a consumer reads that a moved file counts on both sides. The task asked for the Design region and the failure message to name the flag; the readme describes the same command and was left behind.
- Suggestion: Change both mentions to `git diff --name-only --no-renames base...head`, and add one sentence to step 3: a moved file is listed at both paths, so a move out of a build root builds.
- Status: open

### Issue 2 — Severity: suggestion
- File: kanban/in-progress/605-keep-both-paths-when-list-changed-paths-async-diffs-a-rename/task.md (`### How to validate`)
- Description: The task says "Build and run the tests after the bumps." The record has `./bin/dev build`, the classifier test file, one CsCheck test file and a compile of one Serilog sample. No test-suite run is recorded. TimeWarp.Terminal 2.0.0-beta.6 → 2.0.0-beta.7 is a runtime dependency of the core library and of every `TestTerminal` test, and none of the recorded runs is named as covering it. The Goal restatement narrowed the requirement to "build plus the touched tests pass", which is where the gap came from (recorded under `## Learnings`). CI will run the suite on the pull request, but the task asked for the run before the PR and the record does not have it.
- Suggestion: Run `./bin/dev test` (the "Run the CI test suite" route in `tools/dev-cli/endpoints/test-command.cs`) on the bumped pins and record the pass and fail counts under `### How to validate`. If a failure is pre-existing on master, say which test and why it is unrelated.
- Status: open
