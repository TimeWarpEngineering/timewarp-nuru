# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 993bffcc0d5ab05122286da46fb3205a3f80978d..43ce2ac97fc48c8742b850a46a96fb2be167c759
- Round: 1
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:8

Violation. The documented validation command calls /tmp/630-003/classify.sh, and classify.sh calls an absolute binary path in the original task worktree. A fresh checkout cannot reproduce the matrix after those paths disappear. Resolve the helper relative to the script, invoke it through bash, and accept or resolve the DevCli executable explicitly. Propagate classifier failures and verify the documented invocation from a fresh checkout.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:6

Violation. The reset function recursively deletes the supplied checkout's entire .timewarp and .tools/devcli directories. A checkout containing Ganda signals or other local configuration loses those files, and the script restores only dev.jsonc. Run the matrix in disposable scratch directories or preserve and restore only the two configuration files with an exit trap. Verify that unrelated files survive both successful and interrupted runs.

## Reviewer summary

Reviewed the three byte-identical configuration moves, consumer compatibility, green-key coverage, audit comparisons, and rollback evidence. The migration itself looks sound. Two bugs in the validation scripts require a fix pass. The recorded build and 15 targeted tests passed. Hosted checks remain pending. I recorded the review disposition in work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1 M2
