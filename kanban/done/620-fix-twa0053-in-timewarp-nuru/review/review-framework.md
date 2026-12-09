# Review framework — task 620

**Date:** 2026-12-09
**Host task:** kanban/in-progress/620-fix-twa0053-in-timewarp-nuru/
**Diff scope:** branch `task/620-fix-twa0053-in-timewarp-nuru` vs `master` (`master...HEAD`, 3 commits). Product diff is `source/timewarp-nuru/**/*.cs` plus five pages under `documentation/user/`. `.editorconfig`, `source/timewarp-nuru-parsing`, and `tests/` are unchanged.
**Plan / brief:** Remove TWA0053 from `source/timewarp-nuru` (not the shared parsing files). Keep rules and constraints in Purpose, Design, and Open Questions. Move public usage that `documentation/user/` does not already cover onto the matching page. Leave the TWA0053 `.editorconfig` opt-out at `none`. Keep region text free of TWA0054.
**Effort:** 3
**Reviewer roster:** general
**Session IDs:** review oracle, Grok, this walk (no separate vendor session id). Implementer session is on `task.md`.

## Budget (by-diff)

- Lines changed: 7461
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
