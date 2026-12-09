# Review framework — task 624

**Date:** 2026-12-09
**Host task:** kanban/in-progress/624-fix-twa0023-in-timewarp-nuru-and-the-other-source-projects/
**Diff scope:** branch `task/624-fix-twa0023-in-timewarp-nuru-and-the-other-source` vs `master` (merge-base `bc0202dd5bb0865de8fbb790a00831a309e34b19`), 220 files, the rename commit `dbc3c58b` plus the kanban goal/results commit. Untracked kitchen files under `review/` are this round.
**Plan / brief:** Rename shipped-source identifiers so each ends with its TWA0023 type stem. Opt out with `[TypeStemIdentifier("reason")]` only where a serialized or framework-shaped name must stay. List every renamed public member in the changelog for the next beta. No `#pragma`, `<NoWarn>`, or `.editorconfig` change.
**Effort:** 3
**Reviewer roster:** general
**Session IDs:** review oracle grok session `01a25b1d-03f8-7c13-a6f7-60edec8a8bf5` (2026-12-09). Implementer session is on `task.md`.

## Budget (by-diff)

- Lines changed: 7924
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
