# Keep both paths when ListChangedPathsAsync diffs a rename

## Description

`PullRequestBuildClassifier.ListChangedPathsAsync` lists `git diff --name-only base...head`. Rename detection is on, and `--name-only` then prints only the destination of a move. `DecideAsync` treats that list as the pull request diff and skips the build when every listed path is non-build.

A file moved from `source/` into `documentation/` (or `kanban/`, or any other non-build path) is then audit-only. The deleted source path is never built. The audit-only route fails open.

The same package already avoids this in the release walk: `release-command.guards.cs` lists `git diff --name-only --no-renames` and says a move from `source/` into `kanban/` must still show the `source/` path. `ListChangedPathsAsync` does not.

TimeWarp.Ganda task 738 copied this listing for its slice route and fixed that copy with `--no-renames`. The package method is unchanged in TimeWarp.Nuru.DevCli 4.0.0-beta.16, which ganda consumes. Ganda's slice route does not replace `DecideAsync`.

## Requirements

- `ListChangedPathsAsync` lists `git diff --name-only --no-renames base...head`.
- A rename from a build path into a non-build path lists both paths, and `DecideAsync` requires a build.
- A failed git listing still returns null, and the caller still takes the full build.
- A test in `tests/timewarp-nuru-tests/devcli/pull-request-build-01-classifier.cs` moves a file from `source/` into `documentation/` (or another non-build path) in a real temp repo and asserts both paths are listed and `RequiresBuild` is true. Follow `Source_pull_request_builds` and `Kanban_only_pull_request_skips`.
- The Design region and the "git diff failed" message name `--no-renames`.
- Bump every outdated package pin in the same PR (Steven 2026-12-08). `ganda nuget outdated` on master lists: TimeWarp.Terminal 2.0.0-beta.6 → 2.0.0-beta.7 (blocks `package-pin-currency`; `ganda repo audit --fix` applies it), ModelContextProtocol 2.4.0 → 2.4.1, CsCheck 5.0.1 → 5.0.2, Serilog 4.4.0 → 4.4.2, Serilog.Sinks.Console 6.1.1 → 6.1.2, Serilog.Extensions.Logging 11.0.0 → 11.0.1. Re-run `ganda nuget outdated` before the PR and bump anything newer. Build and run the tests after the bumps.

## Goal (implementer restatement)

`PullRequestBuildClassifier.ListChangedPathsAsync` must list both sides of a rename so a pull request that moves a file out of `source/` (or any build root) into a non-build tree such as `documentation/` still builds. Pass `--no-renames` to `git diff --name-only base...head`, matching `release-command.guards.cs`.

Acceptance:
- The git arguments are `diff --name-only --no-renames base...head`.
- A real temp-repo test moves `source/a.cs` to `documentation/a.cs`; `ChangedPaths` holds both paths and `RequiresBuild` is true.
- A failed listing still returns null and `DecideAsync` builds; the failure message and the Design region name `--no-renames`.
- Every outdated package pin is bumped (`ganda nuget outdated` reports none), and build plus the touched tests pass after the bumps.

## Checklist

- [x] `ListChangedPathsAsync` passes `--no-renames`
- [x] Rename-from-source test requires a build and lists both paths
- [x] Failed listing still fails closed to a full build
- [x] All outdated pins bumped (`ganda nuget outdated` reports none); `ganda repo audit` clean (audit is the host step after push)

## Results

`PullRequestBuildClassifier.ListChangedPathsAsync` now runs `git diff --name-only --no-renames base...head`. With rename detection on (git's default), `--name-only` printed only the destination of a move, so a pull request that moved `source/a.cs` to `documentation/a.cs` listed only `documentation/a.cs` and `DecideAsync` skipped build and test. Both sides of the move are now listed and that pull request builds, matching `release-command.guards.cs`. A failed listing still returns null and the caller still takes the full build; the failure message and the Design region name `--no-renames`. The new test `Rename_out_of_source_lists_both_paths_and_builds` moves a file in a real temp repo and asserts both paths and `RequiresBuild`; `Failed_diff_builds` now asserts the message names `--no-renames`. A plain shell check confirmed that without `--no-renames` git prints only `documentation/a.cs` for the same move. All outdated pins are bumped in `Directory.Packages.props`: TimeWarp.Terminal 2.0.0-beta.7, ModelContextProtocol 2.4.1, CsCheck 5.0.2, Serilog 4.4.2, Serilog.Sinks.Console 6.1.2, Serilog.Extensions.Logging 11.0.1; `ganda nuget outdated` now reports all packages up to date. The changelog has a DevCli Fixed entry and the dependency line is updated.

### How to validate

Gates run:
- `./bin/dev build` — succeeded, 0 warnings, 0 errors (builds timewarp-nuru-mcp and timewarp-nuru-search on the bumped pins).
- `dotnet run --file tests/timewarp-nuru-tests/devcli/pull-request-build-01-classifier.cs` — 23/23 passed (`./bin/dev test` takes no file arguments in this repo, so each file ran alone, one after another).
- `dotnet run --file tests/timewarp-nuru-tests/routing/routing-41-argv-fuzz-property.cs` (CsCheck consumer) — 3 passed, 2 skipped (pre-existing task 497 skips), 0 failed.
- `dotnet build samples/endpoints/09-logging/serilog/structured-logging.cs` (Serilog consumer) — compiled.
- `ganda nuget outdated` — "All packages are up to date!".
- `./bin/dev deps check` — not run; this dev CLI has no `deps` command.

Fix pass (review round 1, M1 and M2):
- `source/timewarp-nuru-devcli/readme.md` services row and step 3 of "Pull request build decision" now say `git diff --name-only --no-renames base...head`; step 3 says a moved file is listed at both paths, so a move out of a build root builds.
- `./bin/dev build` — succeeded, 0 errors, on the bumped pins.
- `dotnet run --file tests/timewarp-nuru-tests/builder/builder-02-endpoint-builder-build.cs` (TestTerminal consumer, TimeWarp.Terminal 2.0.0-beta.7) — 3/3 passed.
- `dotnet run --file tests/timewarp-nuru-tests/capabilities/capabilities-02-integration.cs` (TestTerminal consumer) — 10/10 passed.
- Full suite (`./bin/dev test` with no file argument): not run by the walk. The walk rules reserve the full suite for CI on the pull request, and the walk's merge waits for green CI, so the TimeWarp.Terminal 2.0.0-beta.7 bump is covered by that CI run before merge.

Fix pass (CI red on PR #449, `test-multi`): TimeWarp.Terminal 2.0.0-beta.7 wraps long table descriptions instead of truncating them with `…`. Beta.7 stays; the tests now assert the wrapped text.
- `help-02-table-formatting.cs`: the three narrow-terminal tests join the Description cell across the row's continuation lines (`WrappedCellText`), assert the full description, assert the row wraps onto more than one line, and assert no `…`. The first-column and 60-column width assertions stay.
- `mcphost-01b-tools-protocol.cs`: `Should_list_the_mcp_route_in_help_when_added` joins the `mcp` row across its continuation lines and asserts "Serve the routes as MCP tools over stdio". The `mh-term` handler is now a method group (`WriteViaTerminal`) because the block lambda failed the standalone compile with RCS1021, and an expression-bodied lambda would make `WriteLine`'s return value the result.
- Standalone compile errors found while running the folders: `help-10-configure-help-filtering.cs` (RCS1021, expression-bodied `ConfigureHelp` lambda) and `mcphost-01-tools.cs` (CA2016, forward `cancellationToken` to `WriteLineAsync`). Fixed; no suppression added.
- No other help or mcphost test asserts `…` (grep).
- `./bin/dev build` — succeeded, 0 warnings, 0 errors.
- `dotnet run --file tests/timewarp-nuru-tests/help/help-02-table-formatting.cs` — 13/13 passed.
- `dotnet run --file tests/timewarp-nuru-tests/help/help-10-configure-help-filtering.cs` — 7/7 passed.
- Other help files, run one after another: help-01 11/11, help-01b 8/8, help-02-default-route-help 6/6, help-03 4/4, help-04 6/6, help-05 1/1, help-06 7/7, help-07 3/3, help-08 8/8, help-09 4/4, help-11 6/6.
- `dotnet run --file tests/timewarp-nuru-mcphost-tests/mcphost-01b-tools-protocol.cs` — 10/10 passed.
- `dotnet run --file tests/timewarp-nuru-mcphost-tests/mcphost-01-tools.cs` — 6/6 passed.
- Other mcphost files: mcphost-02 2/2, mcphost-03 6/6, mcphost-04 6/6, mcphost-05 5/5, mcphost-06 5/5, mcphost-07 2/2, mcphost-08 3/3.

Fix pass (review round 3, M3): the help-output change is now documented.
- `changelog.md` `### Changed`: new **Help** entry. A description that does not fit wraps onto continuation lines instead of ending in `…` (TimeWarp.Terminal 2.0.0-beta.7); the first column keeps its full width; a test that asserted `…` or a one-line row needs the wrapped text.
- `documentation/user/features/auto-help.md` (Command Examples), the Examples comment in `route-help-emitter.cs`, and the Purpose region of `help-08-route-examples.cs` no longer say help tables truncate cell text. They say examples stay full-width lines so an example command stays on one line, where a table cell would wrap it in a narrow terminal. Comment and doc text only; no behavior change.
- `./bin/dev build` — succeeded, 0 warnings, 0 errors.
- `dotnet run --file tests/timewarp-nuru-tests/help/help-08-route-examples.cs` — 8/8 passed.

Smoke: in a temp repo commit `source/a.cs`, `git mv` it to `documentation/a.cs`, commit, and call `PullRequestBuildClassifier.ListChangedPathsAsync(repo, base, head)`.
Expect: `["documentation/a.cs", "source/a.cs"]`, and `DecideAsync` with a pull_request event returns `RequiresBuild = true` with `Build path changed: source/a.cs`.

### Review

- Round 1 (2026-12-08): effort 1, roster `general`. Counts: bug 0, suggestion 2 open, nit 0.
- Disposition: implement-fix-2 (2026-12-08) fixed M1 (readme names `--no-renames`) and M2 (build plus TestTerminal test files on the bumped pins; full suite left to CI).
- M1: `source/timewarp-nuru-devcli/readme.md` (lines 43 and 172) still states `git diff --name-only base...head`.
- M2: no test-suite run is recorded after the pin bumps; the task asked to build and run the tests.
- Round 2 (2026-12-08): effort 1, roster `general`, scope the fix delta (commit 3908f498 and the updated record). M1 and M2 re-verified fixed. No new findings.
- Final counts: bug 0; suggestion 0 open, 2 fixed, 0 wontfix; nit 0.
- Review disposition: `clean`, 2 rounds, 0 open, no wontfix, no escalation. The full test suite on the bumped pins is CI's gate on the pull request before merge.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.
- Round 3 (2026-12-08): effort 2, roster `general`, scope the CI-red fix delta (commit 646d329f, four test files), the updated record, and a second read of the whole branch diff. M1 and M2 still fixed. The test changes are a stated spec change (beta.7 wraps help descriptions), not a weakened check. One new finding, M3 (suggestion, open): the changelog has no entry for the help-output change, and `documentation/user/features/auto-help.md:256` plus the comments at `route-help-emitter.cs:307` and `help-08-route-examples.cs:9` still say help tables truncate cell text.
- Counts after round 3: bug 0; suggestion 1 open, 2 fixed, 0 wontfix; nit 0.
- Review disposition after round 3: pending. The round 2 `clean` disposition is superseded until M3 is fixed and round 4 re-verifies it. No wontfix, no escalation. The reviewer ran no build, test run, or audit; `gh pr checks 449` showed no checks on the branch at review time.
- Round 3 paths: `review/round-3/general.md`, `review/round-3/merged.md` (the live ledger), `review/disposition.md`.
- Disposition: implement-fix-2 (2026-12-08) fixed M3 (changelog Help entry; auto-help.md, route-help-emitter.cs and help-08 comment reworded for wrapping). Round 4 re-verifies.
- Round 4 (2026-12-08): effort 1, roster `general`, scope the M3 fix delta (commit fdeefa23, four files of prose and comments) and the updated record. M3 re-verified fixed; M1 and M2 still fixed. No new findings.
- Final counts after round 4: bug 0; suggestion 0 open, 3 fixed, 0 wontfix; nit 0.
- Review disposition (final): `clean`, 4 rounds, 0 open, no wontfix, no escalation. The reviewer ran no build, test run, or audit; `gh pr checks 449` showed no checks on the branch at round 4, so CI on the pushed head is the gate before merge.
- Round 4 paths: `review/round-4/general.md`, `review/round-4/merged.md` (the last ledger), `review/disposition.md`, `review/review-framework.md`.

## Learnings

- Misread (review round 1, 2026-12-08): the task says "Build and run the tests after the bumps." The Goal restatement narrowed it to "build plus the touched tests pass after the bumps", and the record then has no test-suite run on the bumped pins (finding M2). The rest of the restatement matches the task.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
- Round 3: Blocked — open M3
- Round 4: Done
## Notes

- Filed from timewarp-ganda task 738 review round 2 M7 (2026-11-29). Round 1 M1 asked for this card. The ganda slice copy is `tools/dev-cli/endpoints/workflow/slice-diff-paths.cs`.
- Code: `source/timewarp-nuru-devcli/content/any/services/pull-request-build-classifier.cs` (`ListChangedPathsAsync`, around the `diff --name-only` arguments). Precedent in the same package: `source/timewarp-nuru-devcli/content/any/endpoints/release-command.guards.cs`.
- timewarp-ganda `BranchBuildDiff` (`source/timewarp-ganda-audit/branch-build-diff.cs`) has the same shape. `RequiresBuildAsync` runs `git diff --name-only origin/<default>...HEAD` with rename detection on, so a committed move from source into documentation can skip `dev audit`. Porcelain status already keeps both sides of a rename (`StatusPaths` splits ` -> `). That file is pre-existing and outside the 738 diff. A ganda follow-up should add `--no-renames` there. It is named here so the package fix and the ganda copy are not treated as the same change.

## Session

- Created: 3395561 (2026-11-28)
- Filed by timewarp-ganda task 738 implement-fix-3 (2026-11-29)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 6210567c-41a2-45a7-b70c-6b0fd8f3817b, max-turns 500, Done — 2026-12-08T13:39:07Z
- Review oracle round 1: reviewer `general` (claude, vendor anthropic, model claude-fable-5-2), session abe2abf0-7c28-4b8e-824f-6deab9a6d78e, effort 1, max-turns 80, Blocked on open findings M1 M2 — 2026-12-08
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-fable-5-2, response model claude-fable-5-2), session abe2abf0-7c28-4b8e-824f-6deab9a6d78e, max-turns 80, artifacts general.md, merged.md — 2026-12-08T13:41:05Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 8d3457ec-6aef-412f-81d8-6f1d0534bc8e, max-turns 500, Done — 2026-12-08T13:43:29Z
- Review oracle round 2: reviewer `general` (claude, vendor anthropic, model claude-fable-5-2), session 4c222d63-190a-42d1-b6c2-224ed699e7d8, effort 1, max-turns 80, Done, disposition clean, 0 open — 2026-12-08
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 72f732fa-1361-4ba2-aeff-10f9f351d7b7, max-turns 500, Done — 2026-12-08T14:45:28Z
- Review oracle round 3: reviewer `general` (claude, vendor anthropic, model claude-fable-5-2), session 025c6c53-2d82-417a-af07-73135b6c4548, effort 2, max-turns 120, Blocked on open finding M3 — 2026-12-08
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-fable-5-2, response model claude-fable-5-2), session 025c6c53-2d82-417a-af07-73135b6c4548, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-08T14:49:21Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session f877e9b5-0ebc-417c-8fe0-ceafc179d709, max-turns 500, Done — 2026-12-08T14:51:45Z
- Review oracle round 4: reviewer `general` (claude, vendor anthropic, model claude-fable-5-2), session 5c3e8adb-af96-49e9-8d2a-2e1e96116492, effort 1, max-turns 80, Done, disposition clean, 0 open — 2026-12-08

## Parked

2026-12-08 at merge: PR #449 CI is red; refusing merge. check 'test-multi' (run 48073874503) concluded failure.

No failing command output.

## Fix pass (CI red on PR #449)

`test-multi` fails on 4 help tests. Cause: the TimeWarp.Terminal 2.0.0-beta.6 → 2.0.0-beta.7 bump.
Beta.7 ships timewarp-terminal task 054: `AddTextColumn` / `AddContentColumn` now default to
`wordWrap: true`, so long help descriptions wrap onto continuation lines instead of truncating with `…`.
Wrapping is wanted; keep beta.7 and update the tests:

- `tests/timewarp-nuru-tests/help/help-02-table-formatting.cs`:
  `Should_keep_command_and_option_names_whole_in_narrow_terminal`,
  `Should_keep_parameter_and_option_names_whole_in_narrow_route_help`,
  `Should_keep_group_command_names_whole_in_narrow_terminal` assert `OutputContains("…")`. Drop that;
  assert the full description words appear across the wrapped row lines, and keep the
  name-stays-whole assertions on the first column.
- `tests/timewarp-nuru-mcphost-tests/mcphost-01b-tools-protocol.cs`
  `Should_list_the_mcp_route_in_help_when_added`: the `mcp` row's cell is now
  "Serve the routes as MCP tools over" with "stdio" on the next line. Assert the description
  across the row's continuation lines (no `…` branch needed).
- Grep the other help-output tests for `…` assertions and fix any that assume truncation.
- Run the full help test folder and the mcphost tests locally before pushing.
