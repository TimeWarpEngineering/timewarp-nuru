# Retarget changes, green-key, and stage runs-on from twe-001/wslc to self-hosted linux

## Description

The weekly runner-label check (2026-11-30) still finds this repo on the old machine labels. In `.github/workflows/workflow.yml`, the `changes`, `green-key`, and `stage` jobs use:

```yaml
fromJSON('["self-hosted", "twe-001", "wslc"]')
```

Change only that label list, in all three jobs, to:

```yaml
fromJSON('["self-hosted", "linux"]')
```

Keep the rest of each `runs-on` expression: `vars.CI_HOSTED_ONLY`, the same-repo `push` / `pull_request` guards, and the `ubuntu-latest` fallback. This is a public repository, so fork pull requests must stay on `ubuntu-latest`. Jobs that already run on `ubuntu-latest` (the `ci` aggregator and `release`) stay there. Update comments that still name the `wslc` / `twe-001` labels as the self-hosted target.

The four `twe-runner-01` instances already carry the `linux` label (timewarp-ganda task 508 is done). The old `twe-001` and `wslc` labels stay on the runners until these three holdouts retarget, then they can be dropped (timewarp-infrastructure task 006).

This repo already sets top-level `defaults.run.shell: pwsh`. Leave that in place. Do not change runner registration or labels in this task.

## Requirements

- In `.github/workflows/workflow.yml`, the `changes`, `green-key`, and `stage` jobs' `fromJSON(...)` lists are `["self-hosted", "linux"]`. Every other token in those `runs-on` expressions stays the same.
- Fork pull requests still run on `ubuntu-latest`. `CI_HOSTED_ONLY=true` still sends every run to `ubuntu-latest`.
- The `ci` aggregator and `release` jobs stay on `ubuntu-latest`.
- Comments that name `twe-001` / `wslc` as the self-hosted target are updated to the `linux` capability label.
- `defaults.run.shell: pwsh` stays. Do not change runner labels or registration.

## Checklist

- [x] Swap the `changes`, `green-key`, and `stage` `fromJSON` label lists to `["self-hosted", "linux"]`
- [x] Update comments that still name `twe-001` / `wslc` as the self-hosted target
- [x] Confirm fork PRs and `CI_HOSTED_ONLY` still stay on `ubuntu-latest`
- [x] Leave the pwsh default, hosted-only jobs, and runner labels alone

## Review

- Round 1: Done

## Notes

- Filed by Msingi on 2026-11-30 after Steven asked to file a retarget task for each remaining holdout (kiini, nuru, architecture). Verified on `master` before filing.
- Precedent: timewarp-ganda task 508 (audit and `--fix` already expect `["self-hosted", "linux"]`). This repo was missed by last week's audit because Ganda's audit skips public repos.
- Companion boards: timewarp-kiini (the `test` job still uses `["self-hosted", "twe-001"]`) and timewarp-architecture (same `["self-hosted", "twe-001", "wslc"]` list); timewarp-infrastructure task 006 (drop the old labels once no workflow asks for them).
- Earlier routing: task 539 put same-repo CI onto `["self-hosted", "twe-001", "wslc"]`. This task only changes the label list.

## Goal (implementer restatement)

Same-repo `changes`, `green-key`, and `stage` still request the machine labels `twe-001` and `wslc`. Those three jobs should request the capability label `linux` so they land on the runners that already carry it. The `CI_HOSTED_ONLY` switch, the same-repo `push` and `pull_request` guards, and the `ubuntu-latest` fallback stay, so a fork pull request and a hosted-only run still use GitHub-hosted runners. `ci` and `release` stay on `ubuntu-latest`. Comments that still name `twe-001` or `wslc` as the label these jobs ask for are rewritten to `linux`. The PowerShell default and runner registration stay as they are.

Acceptance:

- The three `fromJSON` lists are `["self-hosted", "linux"]`, and every other token in those `runs-on` expressions is unchanged.
- A fork pull request still resolves to `ubuntu-latest`, and `CI_HOSTED_ONLY=true` still sends every run there.
- `ci` and `release` remain `ubuntu-latest`.
- Comments that name `twe-001` or `wslc` as the self-hosted target name `linux` instead.
- `defaults.run.shell: pwsh` is unchanged, and this task does not register or relabel runners.

## Session

- Created: 1660317 (2026-11-30)
- Filed by Msingi, weekly runner-label check (2026-11-30)
- 2026-12-01 implement: retargeted the three jobs to `["self-hosted", "linux"]`. Boy-scout: `package-pin-currency` had the task 570 proof on TimeWarp.Nuru 4.0.0-beta.18 after 4.0.0-beta.19 reached nuget.org. The pin, proof comments, and Unreleased changelog line now name 4.0.0-beta.19. `proof/capture.sh` printed `8 PASS` and `0 FAIL`, and the capture files did not change. `ganda repo audit --fix` wrote the ignored `.vscode/settings.json` for `vscode-window-icon`. The commit then made TimeWarp.Jaribu 1.0.0-beta.18 stale against 1.0.0-beta.20; `--fix` bumped that pin.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-01T01:08:21Z
- Review oracle: claude-opus-5-5 (Claude Code), effort 1, roster general, round 1, max-turns 80; disposition clean (0 findings) — 2026-12-01
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session de8bb6be-f010-4637-a7af-3be4140c04b8, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-12-01T01:09:26Z

## Results

Same-repo `changes`, `green-key`, and `stage` request `["self-hosted", "linux"]`. Each `runs-on` expression still checks `vars.CI_HOSTED_ONLY`, the same-repo `push` or `pull_request` guard, and falls back to `ubuntu-latest`. `ci` and `release` stay on `ubuntu-latest`. `defaults.run.shell` stays `pwsh`.

Comments that named `twe-001` or `wslc` as the label those jobs ask for now name `linux`: the green-key job, the stage runner comment, the stage NuGet-cache comment, and the setup-dotnet `nuget-cache` input. The test-multi comment still says the wslc image bakes zsh. That names the container image, not the runs-on label.

### How to validate

Smoke: On a same-repo pull request, open the workflow run and read the runner for `changes` and each `stage` leg. On a master push, also read `green-key`. Compare a fork pull request, or a run with `CI_HOSTED_ONLY=true`.

Expect: Same-repo `changes`, `green-key`, and `stage` land on a `twe-runner-01-*` runner that carries `linux`. A fork pull request and a `CI_HOSTED_ONLY=true` run use `ubuntu-latest`. `ci` and `release` stay on `ubuntu-latest`.

- `./bin/dev build` — passed, 0 warnings, 0 errors
- `dotnet run --file tests/timewarp-nuru-tests/devcli/green-key-01-rules.cs` — 14 passed (standalone runfile; rerun after the Jaribu bump also 14 passed)
- `ganda repo audit` — passed after the pin bumps: `ganda repo audit --fix` reported 44 passed, 0 failed, 0 warnings. The first run failed `package-pin-currency` (TimeWarp.Nuru 4.0.0-beta.18 behind 4.0.0-beta.19) and warned `vscode-window-icon`. The commit attest then failed the same check for TimeWarp.Jaribu 1.0.0-beta.18 behind 1.0.0-beta.20; `--fix` bumped it and passed again (44 passed, 0 failed, 0 warnings).

### Review disposition

- Rounds: 1. Effort 1, roster: general.
- Final counts: bug 0, suggestion 0, nit 0 (0 open, 0 fixed, 0 wontfix).
- Disposition: **clean**. No findings; the implementer restatement matches the task (no misread).
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.
