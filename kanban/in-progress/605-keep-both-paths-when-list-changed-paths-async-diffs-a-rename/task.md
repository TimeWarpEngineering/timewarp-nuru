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

## Checklist

- [ ] `ListChangedPathsAsync` passes `--no-renames`
- [ ] Rename-from-source test requires a build and lists both paths
- [ ] Failed listing still fails closed to a full build
- [ ] All outdated pins bumped (`ganda nuget outdated` reports none); `ganda repo audit` clean

## Notes

- Filed from timewarp-ganda task 738 review round 2 M7 (2026-11-29). Round 1 M1 asked for this card. The ganda slice copy is `tools/dev-cli/endpoints/workflow/slice-diff-paths.cs`.
- Code: `source/timewarp-nuru-devcli/content/any/services/pull-request-build-classifier.cs` (`ListChangedPathsAsync`, around the `diff --name-only` arguments). Precedent in the same package: `source/timewarp-nuru-devcli/content/any/endpoints/release-command.guards.cs`.
- timewarp-ganda `BranchBuildDiff` (`source/timewarp-ganda-audit/branch-build-diff.cs`) has the same shape. `RequiresBuildAsync` runs `git diff --name-only origin/<default>...HEAD` with rename detection on, so a committed move from source into documentation can skip `dev audit`. Porcelain status already keeps both sides of a rename (`StatusPaths` splits ` -> `). That file is pre-existing and outside the 738 diff. A ganda follow-up should add `--no-renames` there. It is named here so the package fix and the ganda copy are not treated as the same change.

## Session

- Created: 3395561 (2026-11-28)
- Filed by timewarp-ganda task 738 implement-fix-3 (2026-11-29)
