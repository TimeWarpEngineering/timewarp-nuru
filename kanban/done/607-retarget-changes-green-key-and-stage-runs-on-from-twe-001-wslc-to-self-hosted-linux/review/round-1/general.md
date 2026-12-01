# Round 1 — general
**Date:** 2026-12-01
**Scope reviewed:** branch `task/607-retarget-changes-green-key-and-stage-runs-on-from` vs `master` (commits 7882cf1a, 13291de1, 2d3ea697): `.github/workflows/workflow.yml`, `.github/actions/setup-dotnet/action.yml`, `Directory.Packages.props`, `changelog.md`, task 570 proof comments, kanban task move.

## Summary

The three `runs-on` expressions (`changes`, `green-key`, `stage`) swap only the `fromJSON` list from `["self-hosted", "twe-001", "wslc"]` to `["self-hosted", "linux"]`. `vars.CI_HOSTED_ONLY`, the same-repo push / pull_request guards, and the `ubuntu-latest` fallback are unchanged, so fork PRs and hosted-only runs still go to `ubuntu-latest`. `ci` (line 350) and `release` (line 541) stay `runs-on: ubuntu-latest`; `defaults.run.shell: pwsh` is untouched. Comments naming wslc / twe-001 as the runs-on target are rewritten (green-key, stage runner, stage NuGet cache, setup-dotnet `nuget-cache` input). `rg 'twe-001|wslc' .github` leaves one hit, workflow.yml:239 ("The wslc image bakes zsh"), which describes the container image, not the label, and sits under a `runner.environment == 'github-hosted'` gate, so the label change cannot alter its behavior.

The boy-scout pin bumps (TimeWarp.Nuru 4.0.0-beta.19 for the task 570 proof, TimeWarp.Jaribu 1.0.0-beta.20) came from `ganda repo audit --fix` `package-pin-currency`, which is policy baseline. The proof capture was rerun (8 PASS / 0 FAIL, captures unchanged) as the props comment requires, and the changelog Unreleased line records both. Risk is low; the runner routing itself can only be observed in CI, and `### How to validate` gives the smoke steps for that.

The implementer restatement matches the task: no misread.

## Issues

None.
