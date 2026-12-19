# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 43ce2ac97fc48c8742b850a46a96fb2be167c759..e95afabf649d6dcc3e92665e0a40be7fb32f8568
- Round: 2
- Axis: general
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:47

Violation resolved. The matrix now invokes its sibling classifier through bash, resolves DevCli through DEV or the checkout’s bin/dev, and propagates classifier failures. Recorded fresh-clone and failing-executable checks cover the original portability issue.

### M2 — Severity: bug — Status: fixed

- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:41

Violation resolved. Reset now removes only the two configuration files. The exit trap restores saved copies and removes newly created directories only when empty. Recorded successful and interrupted runs preserved unrelated files.

### M3 — Severity: bug — Status: open

- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:19

Violation. A full temporary filesystem can cause mktemp or either backup copy to fail. The script ignores these failures, installs a restore trap that removes the originals, and deletes the backup directory even when restoration fails. Check temporary directory creation and every backup before permitting any destructive operation. Preserve recoverable backups and exit nonzero on restoration failure. Add a scratch check that forces backup and restoration failures and verifies the original configuration remains recoverable.

### M4 — Severity: bug — Status: open

- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:9

Violation. The implementer observed overlapping matrix runs during interrupt testing. A second run can save the first run’s temporary configuration and restore it after the first run finishes, replacing the checkout’s original configuration. Acquire an exclusive per-checkout lock before reading or changing configuration, or isolate each run in a disposable checkout. Verify overlapping runs leave both original files unchanged.

## Reviewer notes

Reviewed the two changed shell scripts and the updated validation record against the original task and implementer restatement. The restatement matches the task. The recorded fresh-clone, linked-worktree, legacy-layout, signal and classifier failure checks resolve both prior findings. The new backup and restore logic still permits data loss on I/O failure and concurrent execution. The recorded fix-pass build and audit passed. Hosted checks remain pending.
