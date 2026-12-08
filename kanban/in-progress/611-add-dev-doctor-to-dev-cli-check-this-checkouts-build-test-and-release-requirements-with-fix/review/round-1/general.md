# Round 1 — general
**Date:** 2026-12-08
**Scope reviewed:** branch `task/611-add-dev-doctor-to-dev-cli-check-this-checkouts` vs `master` (three-dot). `dev doctor` route, checks, runner, Nuru runfile-cache check, tests, and `dev-doctor.md`.

## Summary

`dev doctor` matches the task: DevCli owns the route and the eight common checks, Nuru adds the runfile-cache warn through `AddRepoChecks`, `--json` goes through `DevCliJsonContext`, and `--fix` is limited to self-install, a user NuGet source, and `ganda runfile cache --clear`. The implementer restatement matches the original requirements. Recorded build, doctor runfiles, format, and `./bin/dev doctor` output cover the change. One check is wrong for this checkout: a GitHub Packages source in the user NuGet config is reported as configured even when `nuget.config` clears inherited sources, and `--fix` writes that user source and then reports pass.

## Issues

### Issue 1 — Severity: bug
- File: source/timewarp-nuru-devcli/content/any/services/dev-doctor-nuget-checks.cs:69
- Description: `DevDoctorNuGetConfig.Find` returns the first config file that contains an `add` of `https://nuget.pkg.github.com/TimeWarpEngineering/index.json`. It searches the user config before the checkout (`ConfigPaths`) and never reads `packageSources`/`clear`. This repo's `nuget.config` is `<clear />` followed by nuget.org only, which drops every inherited source, including one just added to the user config. `GitHubPackagesSourceDoctorCheck.RunAsync` then returns pass (`source {key} in {user config}`). `--fix` always writes the user config (`--configfile` at `FixAsync`) and the re-check uses the same lookup, so the report shows pass while `dotnet restore` in this checkout still does not see the feed. The recorded `./bin/dev doctor` output already offers that user-config command as a Local fix. `Github_packages_source_in_the_user_config_passes` locks the pass for a temp checkout that has no `nuget.config`, so it does not cover this repo's `<clear />`.
- Suggestion: Decide the source from NuGet's effective list for the checkout: user config, then the repo file, and honor `<clear />` (an `add` before a `clear` does not count). When the repo file clears inherited sources and does not re-add the feed, do not pass and do not let `--fix` write the user config and report success. The remedy should say the checkout's `nuget.config` clears inherited sources, and that adding the feed there would edit a tracked file, so the fix is `NeedsHuman`. Keep the user-config add only when no nearer config clears it. Extend `doctor-03-checks.cs` with a checkout `nuget.config` that clears and a user config that lists the feed; that case must not pass and must not be Local.
- Status: open
