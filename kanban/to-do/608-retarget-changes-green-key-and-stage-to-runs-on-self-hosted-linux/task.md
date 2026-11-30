# Retarget changes, green-key, and stage to runs-on self-hosted linux

## Description

Change the self-hosted `runs-on` expressions in `.github/workflows/workflow.yml` so `changes`, `green-key`, and `stage` select `fromJSON('["self-hosted", "linux"]')` instead of `fromJSON('["self-hosted", "twe-001", "wslc"]')`. Keep every other token in those expressions: the `vars.CI_HOSTED_ONLY != 'true'` guard, the event and same-repo checks, and the `ubuntu-latest` fallback. Fork pull requests must stay on GitHub-hosted runners. Do not change `ci` or `release`, which already use `ubuntu-latest`.

Verified on `origin/master` (2026-11-30):

- `changes` (line 71): self-hosted only for a same-repo pull request
- `green-key` (line 126): self-hosted only for `push`
- `stage` (line 200): self-hosted for `push` or a same-repo pull request

timewarp-nuru is public, so `ganda repo audit --fix` will not rewrite these jobs (the `self-hosted-runner` check skips public repos). Edit the three `fromJSON` label arrays by hand, or with an equivalent surgical replace that leaves the rest of each expression alone.

This is the fleet standard from timewarp-ganda task 508 (done). The four `twe-runner-01` instances already carry the `linux` label. Do not drop `twe-001` or `wslc` from runner registrations; that is timewarp-infrastructure task 006, and it waits until this repo and the remaining holdouts (kiini and architecture) have retargeted.

## Requirements

- Only the label array changes: `["self-hosted", "twe-001", "wslc"]` becomes `["self-hosted", "linux"]` on `changes`, `green-key`, and `stage`.
- `CI_HOSTED_ONLY`, event, and same-repo guards stay as they are. Fork PRs stay on `ubuntu-latest`.
- `ci` and `release` stay on `ubuntu-latest`.
- Comments that name `twe-001` or `wslc` as the target labels are updated to the `linux` capability label.

## Checklist

- [ ] `changes`, `green-key`, and `stage` use `fromJSON('["self-hosted", "linux"]')`
- [ ] Each job's `CI_HOSTED_ONLY`, event, and same-repo guards, and the `ubuntu-latest` fallback, are unchanged
- [ ] `ci` and `release` remain on `ubuntu-latest`
- [ ] This PR's own same-repo run starts the three jobs on a `twe-runner-01` instance and is green

## Notes

- Predecessor that put CI on `twe-001,wslc`: `kanban/done/539-run-ci-on-the-local-wslc-runner-for-same-repo-push-and-pr-events-forks-stay-on-github-hosted/`
- Related: timewarp-ganda 508 (audit + `--fix` already expect `linux` in private repos); timewarp-infrastructure 006 (drop the old labels after every workflow retargets)
- Filed 2026-11-30 after a weekly runner-label check. No existing open or done kanban task, and no open GitHub issue or PR, already covered this retarget.

## Session

- Created: 1670443 (2026-11-30)
- Filed at Steven's request ("just file tasks for each"), after confirming no existing task
