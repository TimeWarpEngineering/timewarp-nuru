## Goal (implementer restatement)

Ship shared build and dotnet test commands in TimeWarp.Nuru.DevCli
- Compare the copies in our repositories first. Write in `work.md` what they share, what differs, and which differences the shared commands support
- Add a shared `build`: Release, the repository's solution, the full output with `--verbose`. No clean option, because `dev clean` does that
- Add a test runner for repositories that use `dotnet test`, beside the Jaribu one, under the same `dev test` command
- One test class can be run alone, with `--filter-class`
- Both are opt-in, so a repository with its own command keeps it until it switches
- Tests for both commands, and documentation that says how a repository switches
- File a timewarp-ganda task for the option name: its check of a failed CI test looks for `--class` on `dev test` (`services/red-ci-local-check.cs`), and its own dev CLI uses that name too
- **Option name:** keep `--filter-class`. The shared command already has it, and so do timewarp-architecture and timewarp-dev-tools-app. Only ganda uses `--class`.
- `workflow` is not included. It differs more between repositories.
- Size it to what our own repositories need.
- Do not switch other repositories here. timewarp-build-tasks task 039 is the first to switch.

## Session

2026-12-26, implement oracle in the task 645 claim.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-25T17:12:51Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 950f30b6-972e-47fb-9bd6-4b70901416d4, max-turns 120, artifacts verdict.json — 2026-12-25T17:16:58Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-25T17:20:18Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-25T17:34:32Z
- Conflict: ci found origin/master (7815e2181) conflicting in changelog.md; implement merges that commit and resolves (try 1 of 2) — 2026-12-25T17:30:05Z

## Comparison

Reviewed timewarp-build-tasks 030 T11 and RR-dev-cli-02 and compared tools/dev-cli/endpoints on local master checkouts. Build-tasks runs Amuru dotnet build and test from Git.FindRoot in Release, streams by default and offers --quiet. Across build-command.cs copies 17 expose quiet, six verbose and 20 clean. Nuru also restores separately. Share root solution discovery through the SDK, Release, failure exit codes and full output on --verbose. Leave clean to dev clean and omit custom restore, configuration and quiet switches.

Build-tasks selects Microsoft.Testing.Platform and Jaribu.TestingPlatform. Architecture and dev-tools-app forward --filter-class to MTP but also select projects and manage ports and coverage. Support the suite and that class filter. Leave project grouping, file mapping and coverage local. Ganda uses --class for a named Jaribu run. Nuru's runfiles keep the existing runner. Neither opt-in changes workflow.

Published timewarp-ganda task 934 at b87b2a3 to align red CI replay and Ganda's own CLI. Inspected the generated NuGet archive and found both opt-in sources outside the default endpoint and service globs.

## Results

TimeWarp.Nuru.DevCli now offers an opt-in Release build and a dotnet test runner for the existing test route. The runner passes --filter-class to Jaribu on Microsoft.Testing.Platform and rejects file arguments. The package guide explains how to switch each command independently. Existing consumers keep their routes.

### How to validate

- Smoke with `./bin/dev build`. Passed with zero warnings and errors. Expect both opt-in sources in the DevCli package.
- Smoke with `./bin/dev test tests/timewarp-nuru-tests/devcli/dev-test-02-endpoint.cs`. All eight passed after fixing TWA0023 and RS0030. Expect Release commands, minimal and normal verbosity, class forwarding and source file rejection.
- In a consumer following the guide, run `dev build --verbose` and `dev test --filter-class Example.LoginTests` with a unique class from its suite. Expect normal MSBuild output and only that class to run.
- `ganda repo audit --fix` passed after shortening the README to fit the line cap. 44 passed, zero failed, two notices for unrelated tasks 643 and 604.

### Round 1 fixes

- M1. The consumer project includes the shared build command and both test runners.
- M2 and M3. Added the switching guide to the changelog and build to the package description.
- Smoke with `./bin/dev build`. Passed. Expect build in the DevCli package description.
- `tests/devcli-consumer-check/dev-test-runners.cs` has no `#if !JARIBU_MULTI` guard. CI compiles it in the samples stage. Expect both runner registrations to pass consumer analyzers.
- `ganda repo audit --fix` passed 44 checks with zero failures. Notices concerned task 643 and a live task store read failure.

### CI conflict resolution

Merged origin/master (d056c562d) into the task branch and kept both Unreleased additions. No test file changed in the resolution or was named by the finding. No test covers changelog contents.

- `./bin/dev build` passed.
- Smoke checked both entries against their parent revisions and verified the switching guide heading. Expect the DevCli (645) and Telemetry (644) entries exactly once under Added. Passed.
- `ganda repo audit --fix` passed 44 checks with zero failures. Two notices concerned task 643 and a live task store read failure.

### Review

- Round 1 (effort 2, roster general) at 6e8c2e7c7: 0 bugs, 1 suggestion (M1) and 2 nits (M2, M3), all open. Findings are in `review/round-1/`.
- Round 2 (effort 1, roster general) at 9a44358b7: M1, M2 and M3 fixed, no new findings. The consumer check built with 0 errors in a scratch export.
- Round 3 (effort 1, roster general) at 2a2f7400e: reviewed the merge of origin/master. Both changelog entries are kept, the DevCli files are unchanged since round 2, and there are no new findings.
- Disposition: clean. Final counts are 0 open, 3 fixed (1 suggestion, 2 nits), 0 wontfix. The framework is `review/review-framework.md` and the last merged round is `review/round-3/merged.md`.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
- Round 3: Done
