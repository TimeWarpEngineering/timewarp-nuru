# Round 4 — merged findings
**Date:** 2026-12-09
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Resolved prior

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-nuru-devcli/content/any/services/dev-doctor-nuget-checks.cs:183
- Description: Round 1: `Find` treated any `add` of the GitHub Packages URL as configured and ignored `<clear />`, so a user-config source passed in this checkout and `--fix` wrote a source restore does not use.
- Suggestion: Resolve the effective list and, when the checkout clears the feed, warn `NeedsHuman` without writing the user config. Covered by `doctor-03`.
- Source: general
- Disposition notes: Still fixed after `5cf76c91`. The rename changes `Source` to `DevDoctorNuGetSource` and local names only. `Resolve` (line 86) still applies the user config, then the checkout `nuget.config`, and a `<clear />` drops earlier sources. `RunAsync` (line 183) warns `NeedsHuman` and names the tracked file when `CheckoutClearedBy` is set. `FixAsync` (line 210) returns without writing the user config in that case. `doctor-03` still asserts not-pass, `NeedsHuman`, an unchanged user config, and a null effective source (`resolution.DevDoctorNuGetSource`). This repo's `nuget.config` is `<clear />` then nuget.org only.

### M2 — Severity: bug — Status: fixed
- File: source/timewarp-nuru-devcli/dev-doctor.md:59
- Description: Round 2: `dev-doctor.md` still documented the pre-fix check. The `github-packages-source` row said the URL passes when it is in the user NuGet config or the checkout `nuget.config`, and that a found token is fixed by `dotnet nuget add source ... --configfile` (`--fix`). The `--fix` section did not mention `<clear />`. `NeedsHuman` in that doc and in `dev-doctor-check.cs` was only sudo or an interactive login. The clear remedy is a tracked-file edit. This checkout's `nuget.config` starts with `<clear />`.
- Suggestion: Document the effective source list (user config, then the checkout `nuget.config`, honoring `<clear />`). A checkout `<clear />` that drops the feed warns with a tracked-file edit, and `--fix` does not write the user config. Keep the user-config add only when nothing nearer clears the feed. Define `NeedsHuman` once as a remedy `--fix` does not run: sudo, an interactive login, or a tracked-file edit.
- Source: general
- Disposition notes: Still fixed. `5cf76c91` does not edit `dev-doctor.md`. The `github-packages-source` row (line 59) and the `--fix` section (lines 76–86) still describe the effective list, the tracked-file remedy, and that `--fix` writes nothing when this repo's file clears the feed. Lines 137–139 and `dev-doctor-check.cs` lines 14–16 and the enum summary (line 48) still define `NeedsHuman` as sudo, an interactive login, or a tracked-file edit. The JSON report still emits `status` and `fix` from `DevDoctorReportEntry`; the renamed `DevDoctorCheckResult` members are not the JSON contract.

## Issues

None.

## Duplicates / conflicts

- One reviewer. M1 and M2 carried forward as fixed. No new findings. The TWA0023 rename is the required type-stem fix, not a suppression and not a weakened test: `doctor-03` assertions are the same checks on the new member names.

## Evidence

No screenshots were listed under `evidence/` for this round. None viewed.
