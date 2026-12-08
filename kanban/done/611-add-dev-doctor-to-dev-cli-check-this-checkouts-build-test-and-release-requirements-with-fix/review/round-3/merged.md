# Round 3 — merged findings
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
- File: source/timewarp-nuru-devcli/content/any/services/dev-doctor-nuget-checks.cs:86
- Description: Round 1: `Find` treated any `add` of the GitHub Packages URL as configured and ignored `<clear />`, so a user-config source passed in this checkout and `--fix` wrote a source restore does not use.
- Suggestion: Resolve the effective list and, when the checkout clears the feed, warn `NeedsHuman` without writing the user config. Covered by `doctor-03`.
- Source: general
- Disposition notes: Still fixed on this delta. `e5823662` does not change `Resolve`, `RunAsync`, or `FixAsync`. Round 2 re-verified the merge order, the `NeedsHuman` clear path, and the two `doctor-03` cases. This round only confirms the doc now describes that behavior.

### M2 — Severity: bug — Status: fixed
- File: source/timewarp-nuru-devcli/dev-doctor.md:59
- Description: Round 2: `dev-doctor.md` still documented the pre-fix check. The `github-packages-source` row said the URL passes when it is in the user NuGet config or the checkout `nuget.config`, and that a found token is fixed by `dotnet nuget add source ... --configfile` (`--fix`). The `--fix` section did not mention `<clear />`. `NeedsHuman` in that doc and in `dev-doctor-check.cs` was only sudo or an interactive login. The clear remedy is a tracked-file edit. This checkout's `nuget.config` starts with `<clear />`.
- Suggestion: Document the effective source list (user config, then the checkout `nuget.config`, honoring `<clear />`). A checkout `<clear />` that drops the feed warns with a tracked-file edit, and `--fix` does not write the user config. Keep the user-config add only when nothing nearer clears the feed. Define `NeedsHuman` once as a remedy `--fix` does not run: sudo, an interactive login, or a tracked-file edit.
- Source: general
- Disposition notes: Fixed on `e5823662`. `dev-doctor.md` row for `github-packages-source` (line 59) states the effective list and the tracked-file remedy when `<clear />` drops the feed, and keeps `--configfile` / `gh auth login` for the other cases. Lines 76–86 say `<clear />` drops sources listed before it, an `add` after it can put the feed back, `--fix` adds the user-config source only when nothing nearer clears the feed, and this repo's file clears it so `--fix` writes nothing. Lines 137–139 and `dev-doctor-check.cs` lines 14–16 and the enum summary (line 48) define `NeedsHuman` as a remedy `--fix` does not run: sudo, an interactive login, or a tracked-file edit. Checked against `GitHubPackagesSourceDoctorCheck.RunAsync` (pass on an effective source; `NeedsHuman` when `CheckoutClearedBy` is set; otherwise Local add with a token, or `NeedsHuman` login with none) and `FixAsync` (returns without writing when the checkout cleared the feed). `nuget.config` is `<clear />` then nuget.org only. Fix-pass record: `./bin/dev build` 0 warnings 0 errors; `doctor-01-runner.cs` 10/10; `doctor-03-checks.cs` 13/13. Docs and comments only, so those runs cover the delta.

## Issues

None.

## Duplicates / conflicts

- One reviewer. M1 and M2 carried forward as fixed. No new findings.

## Evidence

No screenshots were listed under `evidence/` for this round. None viewed.
