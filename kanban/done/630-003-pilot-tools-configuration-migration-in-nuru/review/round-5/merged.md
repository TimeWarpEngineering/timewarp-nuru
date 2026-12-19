# Review round 5 — merged

Written by the host from review/round-5/verdict.json.

- Scope reviewed: c4f4e9e1dc884361779602b061e35139ddb6988f..ee2a8aff33b5e80c2187e2c2f3714938561c8680
- Round: 5
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 6 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:113

Violation resolved. The matrix invokes its sibling classifier through Bash, resolves DevCli from DEV or the checkout and propagates classifier failures. Recorded fresh-clone and failing-executable checks cover portability.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:107

Violation resolved. Reset removes only the two configuration files. Cleanup preserves unrelated files and removes newly created directories only when empty. Normal and interrupted runs cover restoration.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:97

Violation resolved. Backup creation, copying and comparison are checked before configuration changes. Failed restoration retains the originals and reports failure. Scratch checks cover both failure paths.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:74

Violation resolved. Atomic directory creation excludes overlapping runs in the same checkout. The concurrency check verifies that the second run refuses and both originals survive.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:97

Violation resolved. The completion marker follows successful backup verification and precedes configuration changes. Recovery instructions distinguish incomplete backups. The SIGKILL check covers interruption, refusal and recovery.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:43

Violation resolved. A single EXIT handler owns cleanup throughout the run. INT and TERM only request exit, eliminating the stale handler that could discard the backup before restoration. Restoration starts only after backup completion. Scratch checks 6 and 7 verify exit 143, preservation of both originals and lock removal before backup completion and after configuration changes.

## Reviewer summary

Round 5 is clean. All six prior bugs are fixed. The revised cleanup handler prevents cancellation from discarding the backup before restoration. The implementer recorded 31 passing scratch checks, a successful build and a passing audit with one unrelated warning. I reviewed those results without rerunning the gates and recorded the disposition in work.md. Hosted checks remain pending.
