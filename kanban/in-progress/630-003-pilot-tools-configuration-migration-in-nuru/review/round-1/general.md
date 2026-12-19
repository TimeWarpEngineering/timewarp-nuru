# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 993bffcc0d5ab05122286da46fb3205a3f80978d..43ce2ac97fc48c8742b850a46a96fb2be167c759
- Round: 1
- Axis: general
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:8

Violation. The documented validation command calls /tmp/630-003/classify.sh, and classify.sh calls an absolute binary path in the original task worktree. A fresh checkout cannot reproduce the matrix after those paths disappear. Resolve the helper relative to the script, invoke it through bash, and accept or resolve the DevCli executable explicitly. Propagate classifier failures and verify the documented invocation from a fresh checkout.

### M2 — Severity: bug — Status: open

- Location: kanban/in-progress/630-003-pilot-tools-configuration-migration-in-nuru/report/matrix.sh:6

Violation. The reset function recursively deletes the supplied checkout's entire .timewarp and .tools/devcli directories. A checkout containing Ganda signals or other local configuration loses those files, and the script restores only dev.jsonc. Run the matrix in disposable scratch directories or preserve and restore only the two configuration files with an exit trap. Verify that unrelated files survive both successful and interrupted runs.

## Reviewer notes

The implementer restatement matches the original task. The three R100 renames preserve the recorded configuration and baseline contents. DevCli discovery, workflow references, green-key assertions, audit ratchets, and rollback evidence support the migration. Retaining the existing hooks preserves shared worktree settings. The recorded validation covers local behavior, with hosted gates deferred to the walk. The committed reproduction scripts need fixes for portability and preservation of unrelated files.
