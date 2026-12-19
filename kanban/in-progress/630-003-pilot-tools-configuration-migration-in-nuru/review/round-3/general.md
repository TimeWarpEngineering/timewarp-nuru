# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: e95afabf649d6dcc3e92665e0a40be7fb32f8568..55bb012ffe33aa7bc863aa26375789705f726423
- Round: 3
- Axis: general
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:88

Violation resolved. The matrix invokes its sibling classifier through bash, resolves DevCli through DEV or the checkout’s bin/dev, and propagates classifier failures. The recorded fresh-clone and failing-executable checks cover portability.

### M2 — Severity: bug — Status: fixed

- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:82

Violation resolved. Reset removes only the two configuration files. Restoration preserves unrelated files and removes newly created directories only when empty. Recorded normal and interrupted runs cover this behavior.

### M3 — Severity: bug — Status: fixed

- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:43

Violation resolved. The script checks backup directory creation, copies and comparisons before modifying configuration. Failed restoration preserves the backups and returns an error. The recorded scratch checks exercise both backup and restore failures.

### M4 — Severity: bug — Status: fixed

- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:29

Violation resolved. Atomic directory creation in the checkout’s Git directory prevents overlapping runs from saving scratch configuration as originals. The recorded concurrency check confirms the second run refuses and both original files survive.

### M5 — Severity: bug — Status: open

- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:32

Violation. A process killed during either backup copy leaves the lock directory with potentially incomplete data while the checkout still contains the originals. The next invocation tells the operator to restore from that directory, which can overwrite intact configuration with a partial copy. Publish a completion marker only after both backups are verified and before changing configuration. Give separate recovery instructions for incomplete backups, and add a scratch check that interrupts backup creation and verifies recovery preserves the originals.

## Reviewer notes

Reviewed the delta since round 2 against the original task, matching implementer restatement, prior findings and validation record. The checked copies, retained recovery files and per-checkout lock resolve M3 and M4 without regressing M1 or M2. The new recovery instructions cannot distinguish an interrupted backup from a completed backup. The recorded build passed with zero warnings and errors, all 16 scratch checks passed, and the audit passed with one unrelated store warning. No gates were rerun. Hosted validation remains pending.
