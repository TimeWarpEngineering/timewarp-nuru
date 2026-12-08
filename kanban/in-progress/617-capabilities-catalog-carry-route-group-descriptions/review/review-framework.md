# Review framework

## Budget (by-diff)

- Lines changed: 592
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Round 1

**Date:** 2026-12-08
**Host task:** kanban/in-progress/617-capabilities-catalog-carry-route-group-descriptions/
**Diff scope:** branch `task/617-capabilities-catalog-carry-route-group` vs its merge base with `master`
(commit `6dcc4a14`; product paths under `source/`, `tests/`, `documentation/`)
**Plan / brief:** `task.md` `## Goal (implementer restatement)` and the original card checklist
**Effort:** 2 (general only)
**Reviewer roster:** general
**Session IDs:** claude d723d7aa-70db-431c-8123-e783653d45b8 (claude-fable-5-2)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit. Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
