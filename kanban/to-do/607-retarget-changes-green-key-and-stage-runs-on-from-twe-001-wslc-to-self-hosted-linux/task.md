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

- [ ] Swap the `changes`, `green-key`, and `stage` `fromJSON` label lists to `["self-hosted", "linux"]`
- [ ] Update comments that still name `twe-001` / `wslc` as the self-hosted target
- [ ] Confirm fork PRs and `CI_HOSTED_ONLY` still stay on `ubuntu-latest`
- [ ] Leave the pwsh default, hosted-only jobs, and runner labels alone

## Notes

- Filed by Msingi on 2026-11-30 after Steven asked to file a retarget task for each remaining holdout (kiini, nuru, architecture). Verified on `master` before filing.
- Precedent: timewarp-ganda task 508 (audit and `--fix` already expect `["self-hosted", "linux"]`). This repo was missed by last week's audit because Ganda's audit skips public repos.
- Companion boards: timewarp-kiini (the `test` job still uses `["self-hosted", "twe-001"]`) and timewarp-architecture (same `["self-hosted", "twe-001", "wslc"]` list); timewarp-infrastructure task 006 (drop the old labels once no workflow asks for them).
- Earlier routing: task 539 put same-repo CI onto `["self-hosted", "twe-001", "wslc"]`. This task only changes the label list.

## Session

- Created: 1660317 (2026-11-30)
- Filed by Msingi, weekly runner-label check (2026-11-30)
