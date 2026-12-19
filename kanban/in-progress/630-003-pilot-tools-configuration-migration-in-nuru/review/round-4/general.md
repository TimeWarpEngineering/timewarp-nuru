# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 55bb012ffe33aa7bc863aa26375789705f726423..c4f4e9e1dc884361779602b061e35139ddb6988f
- Round: 4
- Axis: general
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:100

Violation resolved. The matrix invokes its sibling classifier through Bash, resolves DevCli through DEV or the checkout’s bin/dev, and propagates failures. Recorded fresh-clone and failing-executable checks cover portability.

### M2 — Severity: bug — Status: fixed

- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:94

Violation resolved. Reset removes only the two configuration files. Restoration preserves unrelated files and removes newly created directories only when empty. Recorded normal and interrupted runs cover this behavior.

### M3 — Severity: bug — Status: fixed

- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:48

Violation resolved. Backup creation, copies and comparisons are checked before configuration changes. Failed restoration retains the saved originals and returns an error. Scratch checks cover backup and restore failures.

### M4 — Severity: bug — Status: fixed

- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:34

Violation resolved. Atomic directory creation in the checkout’s Git directory excludes overlapping runs. The recorded concurrency check confirms the second run refuses and both originals survive.

### M5 — Severity: bug — Status: fixed

- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:55

Violation resolved. The completion marker is published after both backups are verified and before configuration changes. Recovery instructions distinguish partial backups from verified copies. The new SIGKILL scratch check verifies the originals survive interruption, refusal and recovery.

### M6 — Severity: bug — Status: open

- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:86

Violation. A cancellation after trap restore EXIT is installed but before the previous INT or TERM handler is replaced runs the old handler, which deletes the backup and exits. EXIT then invokes restore, whose put_back treats each missing backup as an originally absent file and deletes the intact configuration. The targeted command `bash -c 'trap "echo discard-backup; exit 143" TERM; trap "echo restore-on-exit" EXIT; kill -TERM $$; trap "exit 143" TERM'` checked this ordering and printed discard-backup followed by restore-on-exit. Use a single EXIT cleanup handler that restores only from a completed backup, with signal handlers that only exit. Add a scratch check that delivers TERM during this handoff and verifies both original files survive.

## Reviewer notes

Reviewed the round 3 fix delta against the task, matching implementer restatement, prior findings and validation record. The completion marker and interruption check resolve M5 without regressing M1–M4. The new signal handlers introduce a cancellation window that can destroy the original configuration. The recorded build passed with zero warnings and errors, all 25 scratch checks passed, and the audit passed with one unrelated store warning. No full gates were rerun. Hosted validation remains pending.
