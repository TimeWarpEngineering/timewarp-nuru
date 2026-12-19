# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 43ce2ac97fc48c8742b850a46a96fb2be167c759..e95afabf649d6dcc3e92665e0a40be7fb32f8568
- Round: 2
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 2 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:47

Violation resolved. The matrix now invokes its sibling classifier through bash, resolves DevCli through DEV or the checkout’s bin/dev, and propagates classifier failures. Recorded fresh-clone and failing-executable checks cover the original portability issue.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:41

Violation resolved. Reset now removes only the two configuration files. The exit trap restores saved copies and removes newly created directories only when empty. Recorded successful and interrupted runs preserved unrelated files.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:19

Violation. A full temporary filesystem can cause mktemp or either backup copy to fail. The script ignores these failures, installs a restore trap that removes the originals, and deletes the backup directory even when restoration fails. Check temporary directory creation and every backup before permitting any destructive operation. Preserve recoverable backups and exit nonzero on restoration failure. Add a scratch check that forces backup and restoration failures and verifies the original configuration remains recoverable.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:9

Violation. The implementer observed overlapping matrix runs during interrupt testing. A second run can save the first run’s temporary configuration and restore it after the first run finishes, replacing the checkout’s original configuration. Acquire an exclusive per-checkout lock before reading or changing configuration, or isolate each run in a disposable checkout. Verify overlapping runs leave both original files unchanged.

## Reviewer summary

Round 2 confirmed that M1 and M2 are fixed. Two new bugs remain in the matrix script. Failed backups or restores can lose configuration, and concurrent runs can restore another run’s scratch files. The recorded build, audit and targeted scratch checks passed. I updated the review disposition in work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M3 M4
