# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: e95afabf649d6dcc3e92665e0a40be7fb32f8568..55bb012ffe33aa7bc863aa26375789705f726423
- Round: 3
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 4 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:88

Violation resolved. The matrix invokes its sibling classifier through bash, resolves DevCli through DEV or the checkout’s bin/dev, and propagates classifier failures. The recorded fresh-clone and failing-executable checks cover portability.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:82

Violation resolved. Reset removes only the two configuration files. Restoration preserves unrelated files and removes newly created directories only when empty. Recorded normal and interrupted runs cover this behavior.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:43

Violation resolved. The script checks backup directory creation, copies and comparisons before modifying configuration. Failed restoration preserves the backups and returns an error. The recorded scratch checks exercise both backup and restore failures.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:29

Violation resolved. Atomic directory creation in the checkout’s Git directory prevents overlapping runs from saving scratch configuration as originals. The recorded concurrency check confirms the second run refuses and both original files survive.

### M5 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:32

Violation. A process killed during either backup copy leaves the lock directory with potentially incomplete data while the checkout still contains the originals. The next invocation tells the operator to restore from that directory, which can overwrite intact configuration with a partial copy. Publish a completion marker only after both backups are verified and before changing configuration. Give separate recovery instructions for incomplete backups, and add a scratch check that interrupts backup creation and verifies recovery preserves the originals.

## Reviewer summary

Round 3 confirmed M1–M4 are fixed. One new recovery bug remains. An interruption during backup can leave incomplete copies that the script recommends restoring over intact configuration. The recorded build, audit and 16 scratch checks passed. I updated the review disposition in work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M5
