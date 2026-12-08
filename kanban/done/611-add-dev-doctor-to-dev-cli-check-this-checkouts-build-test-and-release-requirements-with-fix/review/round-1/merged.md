# Round 1 — merged findings
**Date:** 2026-12-08
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-nuru-devcli/content/any/services/dev-doctor-nuget-checks.cs:69
- Description: `DevDoctorNuGetConfig.Find` treats the GitHub Packages URL as configured when any searched file has an `add` for it. The user config is searched first, and `packageSources`/`clear` is ignored. This checkout's `nuget.config` starts with `<clear />` and then nuget.org, so a user-level source is not on the effective restore list. The source check still passes, and `--fix` writes that user source and the re-check reports pass. The recorded doctor run already prints that user-config add as a Local remedy.
- Suggestion: Resolve the effective source list (user config, then the repo file, honoring `<clear />`). If this checkout clears the feed, report that `--fix` cannot add it without editing the tracked `nuget.config`, mark the remedy `NeedsHuman`, and do not write the user config. Add a `doctor-03` case whose repo `nuget.config` clears and whose user config lists the feed; that case must not pass and must not be Local.
- Source: general
- Disposition notes: Fixed. `DevDoctorNuGetConfig.Resolve` applies the user config and then the checkout's nuget.config in NuGet's merge order: an add replaces its key and `<clear />` drops earlier sources. `Find` returns the effective entry only. When the checkout's file clears and the feed is not effective, the source check warns NeedsHuman and names the tracked file. `FixAsync` returns Failed without writing the user config. `doctor-03` adds a clears-plus-user-feed case (not Pass, NeedsHuman, fix leaves the user config unchanged) and a feed-added-after-clear case.

## Duplicates / conflicts

- One reviewer. No overlap.

## Evidence

No screenshots were listed under `evidence/` for this task. None viewed.
