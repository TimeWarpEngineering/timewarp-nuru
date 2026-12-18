# Review framework — task 630-002

**Date:** 2026-12-18
**Host task:** kanban/in-progress/630-002-add-backwards-compatible-dev-cli-tools-config-discovery/
**Diff scope:** branch `task/630-002-add-backwards-compatible-dev-cli-tools-config` vs `master` (merge-base `3e4750b5`), 18 files, 836 insertions / 52 deletions. Product scope is `DevCliConfigLocator`, `RepoConfigService`, `PullRequestBuildClassifier`, the discovery tests, and the DevCli config docs.
**Plan / brief:** `task.md` — discover `.tools/devcli/dev.jsonc`, keep `.timewarp/dev.jsonc` as a legacy fallback, one rule for both readers, diagnose differing files without merging, resolve a linked worktree root, and name the DevCli version the pilot consumes.
**Effort:** 3 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle grok session `01a286b3-3e99-7490-93dc-4d3dd1315b9e`. Implementer session `e23def0c-8e92-448c-acac-c591dd8015b0` (recorded in `work.md`).

## Budget (by-diff)

- Lines changed: 138
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/` and the kitchen `work.md` session, results, and learnings
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
- No screenshots were listed under `evidence/` for this round

## Round 2

**Date:** 2026-12-18
**Diff scope:** the fix delta since round 1, commit `f5c834bd` (operator strings, Design and Purpose comments, `releasing.md`, and the feeds-error assertions) plus the kitchen note in `175db1b8`. Not the whole branch.
**Effort:** 1 (general only), matching the Budget section above (138 lines, turn cap 80). The header Effort 3 is the round 1 record.
**Reviewer roster:** general
**Session IDs:** review-2 oracle, grok. Implement-fix session `ae4de8db-d881-47a1-80da-686ea6f8fda1` (recorded in `work.md`).
