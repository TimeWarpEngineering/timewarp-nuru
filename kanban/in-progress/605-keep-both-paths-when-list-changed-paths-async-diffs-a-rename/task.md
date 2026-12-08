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

Smoke: in a temp repo commit `source/a.cs`, `git mv` it to `documentation/a.cs`, commit, and call `PullRequestBuildClassifier.ListChangedPathsAsync(repo, base, head)`.
Expect: `["documentation/a.cs", "source/a.cs"]`, and `DecideAsync` with a pull_request event returns `RequiresBuild = true` with `Build path changed: source/a.cs`.

## Notes

- Filed from timewarp-ganda task 738 review round 2 M7 (2026-11-29). Round 1 M1 asked for this card. The ganda slice copy is `tools/dev-cli/endpoints/workflow/slice-diff-paths.cs`.
- Code: `source/timewarp-nuru-devcli/content/any/services/pull-request-build-classifier.cs` (`ListChangedPathsAsync`, around the `diff --name-only` arguments). Precedent in the same package: `source/timewarp-nuru-devcli/content/any/endpoints/release-command.guards.cs`.
- timewarp-ganda `BranchBuildDiff` (`source/timewarp-ganda-audit/branch-build-diff.cs`) has the same shape. `RequiresBuildAsync` runs `git diff --name-only origin/<default>...HEAD` with rename detection on, so a committed move from source into documentation can skip `dev audit`. Porcelain status already keeps both sides of a rename (`StatusPaths` splits ` -> `). That file is pre-existing and outside the 738 diff. A ganda follow-up should add `--no-renames` there. It is named here so the package fix and the ganda copy are not treated as the same change.

## Session

- Created: 3395561 (2026-11-28)
- Filed by timewarp-ganda task 738 implement-fix-3 (2026-11-29)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 6210567c-41a2-45a7-b70c-6b0fd8f3817b, max-turns 500, Done — 2026-12-08T13:39:07Z
