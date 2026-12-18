# Add backwards-compatible DevCli .tools config discovery

## Description

Implement native discovery of `.tools/devcli/dev.jsonc` in Nuru DevCli while preserving `.timewarp/dev.jsonc` as a legacy fallback. Coordinate the discovery contract with TimeWarpEngineering/timewarp-flow task 265 and Ganda's DevCli reads in TimeWarpEngineering/timewarp-ganda task 878.

## Checklist

- [ ] Use a single discovery rule for RepoConfigService and PullRequestBuildClassifier. Preserve explicit overrides where supported, select the tool-owned file before the legacy file, and otherwise use existing defaults. Diagnose differing files when both exist without combining them. Preserve existing parse and error semantics.
- [ ] Resolve the current repository or linked Git worktree root from nested invocation paths, including when `.git` is a file. Verify classifier behavior for each configuration path and for a change that moves the config.
- [ ] Cover new only, legacy only, both present, absent, nested directory, and linked worktree cases in focused tests. Document precedence, conflict behavior, and the staged migration.
- [ ] Identify the shipped DevCli version the pilot can consume.

## Notes

Research: Nuru task 629. Coordinate with the Flow contract as it develops before finalizing behavior.

## Session

- Created: 01a28455-2b40-7342-9e3f-819cb5b0f165 (2026-12-18)
