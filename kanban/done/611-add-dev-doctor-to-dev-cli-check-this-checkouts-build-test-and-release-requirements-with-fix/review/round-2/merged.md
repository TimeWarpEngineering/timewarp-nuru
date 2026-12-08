# Round 2 — merged findings
**Date:** 2026-12-08
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Resolved prior

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-nuru-devcli/content/any/services/dev-doctor-nuget-checks.cs:86
- Description: Round 1: `Find` treated any `add` of the GitHub Packages URL as configured and ignored `<clear />`, so a user-config source passed in this checkout and `--fix` wrote a source restore does not use.
- Suggestion: Resolve the effective list and, when the checkout clears the feed, warn `NeedsHuman` without writing the user config. Covered by `doctor-03`.
- Source: general
- Disposition notes: Re-verified on `d8dc3463`. `DevDoctorNuGetConfig.Resolve` merges user config then the checkout file; `<clear />` drops earlier sources; an `add` after it can put the feed back. `GitHubPackagesSourceDoctorCheck.RunAsync` warns `NeedsHuman` when the checkout file cleared the feed. `FixAsync` returns `Failed` without writing. The runner only calls `FixAsync` for `Local`, so `--fix` does not attempt it. `Github_packages_source_in_the_user_config_cleared_by_the_checkout_needs_a_human` asserts not-pass, `NeedsHuman`, an unchanged user config, and `ClearedBy`. `Github_packages_source_added_after_the_checkout_clear_passes` asserts the feed added after `<clear />` is the effective source and that a same-key credential in the user config still counts. Recorded `./bin/dev doctor` output warns on this checkout's `nuget.config` and marks the remedy `run it yourself; --fix does not`. Fix-pass record: `./bin/dev build` 0 warnings 0 errors, `doctor-03` 13/13, `./bin/dev self-install` succeeded.

## Issues

### M2 — Severity: bug — Status: open
- File: source/timewarp-nuru-devcli/dev-doctor.md:59
- Description: `dev-doctor.md` still documents the pre-fix check. The `github-packages-source` row says the URL passes when it is in the user NuGet config or the checkout `nuget.config`, and that a found token is fixed by `dotnet nuget add source ... --configfile` (`--fix`). Lines 70–75 say `--fix` adds that user-config source and do not mention `<clear />`. Line 131, and the `NeedsHuman` comment in `dev-doctor-check.cs` (lines 14–15), still limit `NeedsHuman` to sudo or an interactive login. The clear remedy is a tracked-file edit. This checkout's `nuget.config` starts with `<clear />`, so the published pass condition and remedy are the behavior M1 removed. The code Design region and `## Results` already say otherwise.
- Suggestion: Document the effective source list (user config, then the checkout `nuget.config`, honoring `<clear />`). A checkout `<clear />` that drops the feed warns with a tracked-file edit, and `--fix` does not write the user config. Keep the user-config add only when nothing nearer clears the feed. Define `NeedsHuman` once as a remedy `--fix` does not run: sudo, an interactive login, or a tracked-file edit.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- One reviewer. M1 carried forward as fixed. M2 is new.

## Evidence

No screenshots were listed under `evidence/` for this round. None viewed.
