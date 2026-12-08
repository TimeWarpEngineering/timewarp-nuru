# Review framework — task 611

**Date:** 2026-12-08
**Host task:** kanban/in-progress/611-add-dev-doctor-to-dev-cli-check-this-checkouts-build-test-and-release-requirements-with-fix/
**Diff scope:** Round 2 reviews the fix delta since round 1, not the whole branch. Product delta is commit `d8dc3463` (`dev-doctor-nuget-checks.cs`, `doctor-03-checks.cs`) plus the kitchen updates in that commit and `64912887`. Round 1 scope stays the branch `task/611-add-dev-doctor-to-dev-cli-check-this-checkouts` vs `master`.
**Plan / brief:** `task.md` requirements and `## Goal (implementer restatement)`. The restatement matches the task. No misread recorded. Round 2 re-verifies M1 and scans the fix delta.
**Effort:** Round 1 was 3. Round 2 is 2.
**Reviewer roster:** general
**Session IDs:** Round 1 review oracle grok `01a25686-a3fb-7d31-b1a9-80d8f13b802c` (2026-12-08). Implementer session `40e38c1c-f458-4bc1-bc78-875c8f9dc307`. Fix-pass implementer session `60c77750-27a7-4588-b6b5-bfc16908b18c`. Round 2 review oracle grok `01a25693-a191-7813-a829-3c5e675471a5` (2026-12-08).

## Budget (by-diff)

### Round 1

- Lines changed: 2638
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

### Round 2

- Lines changed: 258
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Round 2 scope

Re-verify M1 on the post-fix nuget source check, the new `doctor-03` cases, and the recorded `## Results` / `### How to validate` for that fix. Scan the same delta for new defects. Prior `review/round-1/` stays frozen.

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
