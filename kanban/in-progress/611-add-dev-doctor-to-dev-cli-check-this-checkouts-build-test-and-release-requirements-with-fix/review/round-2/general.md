# Round 2 — general
**Date:** 2026-12-08
**Scope reviewed:** Fix delta since round 1 (commit `d8dc3463`): `DevDoctorNuGetConfig.Resolve`, the GitHub Packages source check's clear/`NeedsHuman` path, and the two new `doctor-03` cases. M1 re-verified. The published check contract in `dev-doctor.md` read against that behavior.

## Summary

M1 is fixed. `Resolve` applies the user NuGet config and then the checkout `nuget.config`: an `add` replaces its key, and `<clear />` drops sources listed before it. When the checkout file clears the feed, the source check warns `NeedsHuman` and `FixAsync` returns without writing the user config. The new tests lock both that case and an `add` after `<clear />`. The recorded fix-pass build, `doctor-03` 13/13, `self-install`, and the pasted `./bin/dev doctor` warning cover this delta. The implementer restatement matches the original task. The user-facing doc still describes the pre-fix pass condition.

## Issues

### Issue 1 — Severity: bug
- File: source/timewarp-nuru-devcli/dev-doctor.md:59
- Description: The fix changed when `github-packages-source` passes and what `--fix` will do, and `dev-doctor.md` still states the contract M1 rejected. The table says the check passes when `https://nuget.pkg.github.com/TimeWarpEngineering/index.json` is in the user NuGet config or the checkout's `nuget.config`, and that a found token's remedy is `dotnet nuget add source ... --configfile <user config>` (`--fix`). "What `--fix` does" (lines 70–75) still says `--fix` adds the source to the user config and never mentions a checkout `<clear />`. `NeedsHuman` (line 131, and `dev-doctor-check.cs` lines 14–15) is still only "sudo or an interactive login", while this remedy is a tracked-file edit that `--fix` must not run. This repo's `nuget.config` is `<clear />` plus nuget.org, which is the case the doc now gets wrong. The Design region in `dev-doctor-nuget-checks.cs` and `## Results` already describe the effective list.
- Suggestion: State that a pass means the URL is on the effective list after the user config and then the checkout `nuget.config`, honoring `<clear />`. When the checkout file clears the feed, the remedy is an edit after `<clear />` in that tracked file, marked so `--fix` does not write the user config. Keep the user-config `dotnet nuget add source` remedy for the case where no nearer config clears the feed. Give `NeedsHuman` one meaning in that doc and in the enum comment: `--fix` does not run it (sudo, an interactive login, or a tracked-file edit).
- Status: open
