# Review framework — task 621

**Date:** 2026-12-09
**Host task:** kanban/in-progress/621-fix-twa0053-in-the-other-source-projects-dev-cli-content-and-tools-dev-cli/
**Diff scope:** branch `task/621-fix-twa0053-in-the-other-source-projects-dev-cli` vs `master` (product commit `28414c4f`; 165 files, +923/−3377 under `source/` and `tools/dev-cli`)
**Plan / brief:** Remove TWA0053 from the remaining product folders (parsing, daemon, mcphost, mcp, build, search, DevCli `content/any`, and `tools/dev-cli`). Keep rules and constraints in Purpose, Design, and Open Questions. Move public usage that `documentation/user/` does not already cover onto a page under `documentation/user/reference/`. Leave the TWA0053 `.editorconfig` opt-out at `none`. Keep region text free of TWA0054. Leave `tests/devcli-consumer-check` alone.
**Effort:** 3 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle, Grok, 2026-12-09. Implementer session is on `task.md`.

## Budget (by-diff)

- Lines changed: 4300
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
