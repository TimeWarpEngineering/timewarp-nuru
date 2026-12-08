# Review framework — task 611

**Date:** 2026-12-08
**Host task:** kanban/in-progress/611-add-dev-doctor-to-dev-cli-check-this-checkouts-build-test-and-release-requirements-with-fix/
**Diff scope:** branch `task/611-add-dev-doctor-to-dev-cli-check-this-checkouts` vs `master` (three-dot), 3 commits ahead. Product and kanban files in that diff. One later `master` commit (`835684be land kanban 611`) is not in the branch; its diff against this tree is empty of content.
**Plan / brief:** `task.md` requirements and `## Goal (implementer restatement)`. The restatement matches the task. No misread recorded.
**Effort:** 3
**Reviewer roster:** general
**Session IDs:** review oracle grok `01a25686-a3fb-7d31-b1a9-80d8f13b802c` (2026-12-08). Implementer session `40e38c1c-f458-4bc1-bc78-875c8f9dc307`.

## Budget (by-diff)

- Lines changed: 2638
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
