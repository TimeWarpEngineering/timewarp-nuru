# Review framework — task 616

**Date:** 2026-12-08
**Host task:** kanban/in-progress/616-help-tables-first-column-must-not-shrink-use-table-column-shrink-false/
**Diff scope:** branch `task/616-help-tables-first-column-must-not-shrink-use-table` vs `master` (merge-base `4f1dc1dd`). Product files: `source/timewarp-nuru-analyzers/generators/emitters/help-emitter.cs`, `source/timewarp-nuru-analyzers/generators/emitters/route-help-emitter.cs`, `tests/timewarp-nuru-tests/help/help-02-table-formatting.cs`, `source/Directory.Build.props`. The branch is 3 ahead and 1 behind; the commit only on `master` is a kanban land with a 0-line diff.
**Plan / brief:** Generated help keeps Command, Option, Name, Required, and Type at natural width. Description grows and truncates with an ellipsis. Root, per-route, and group help are covered. Package version moves from 4.0.0-beta.21 to 4.0.0-beta.22.
**Effort:** 2 (general only)
**Reviewer roster:** general
**Session IDs:** implementer `708ff2cf-a339-442b-80ea-169970e80e65` (claude, 2026-12-07); fix-pass implementer `8443d987-bedd-428b-84e1-b156d9c1354b` (claude, 2026-12-08); review round 1 grok `01a252b4-ce6a-7311-b163-6fd603147b34`; review round 2 grok `01a25360-a0a4-7a00-af30-e87d1add7e07` (print mode, max-turns 120)

## Round 2 scope

Re-review after the CI fix pass. Same merge-base `4f1dc1dd`. The branch is 9 commits ahead of `master` and 3 behind (kanban lands on master). The product diff adds `tests/timewarp-nuru-mcphost-tests/mcphost-01b-tools-protocol.cs` and the audit pin in `Directory.Packages.props` (`TimeWarp.Nuru` 4.0.0-beta.20 to 4.0.0-beta.21). Round 1 files stay frozen. The diff-scope sentence above is the round 1 scope.

## Budget (by-diff)

- Lines changed: 455
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/` and the task kitchen fields this review owns (`## Results`, `## Session`)
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
