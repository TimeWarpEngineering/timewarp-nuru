# Review framework — task 627

**Date:** 2026-12-17
**Host task:** kanban/in-progress/627-wrap-long-command-patterns-in-help-without-squeezing-descriptions/
**Diff scope:** branch `task/627-wrap-long-command-patterns-in-help-without` vs `master` (help emitters, shared column helper, `help-12` regression). Kitchen `task.md` / `work.md` are the task record, not product behavior.
**Plan / brief:** `task.md` — wrap long help command patterns with TimeWarp.Terminal Flexbox sizing so descriptions keep a readable floor. Goal restatement in `work.md` matches that brief.
**Effort:** 2 (by-diff, 376 lines). Roster is general only.
**Reviewer roster:** general
**Session IDs:** review oracle (grok). Vendor session id was not exposed to this walk.

## Budget (by-diff)

- Lines changed: 376
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
