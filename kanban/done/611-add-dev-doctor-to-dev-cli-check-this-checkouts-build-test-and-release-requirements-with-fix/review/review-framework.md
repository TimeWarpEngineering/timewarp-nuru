# Review framework — task 611

**Date:** 2026-12-08
**Host task:** kanban/in-progress/611-add-dev-doctor-to-dev-cli-check-this-checkouts-build-test-and-release-requirements-with-fix/
**Diff scope:** Round 4 reviews commit `5cf76c91` (TWA0023 type-stem renames), not the whole branch. Round 3 scope stays commit `e5823662` (`dev-doctor.md`, `dev-doctor-check.cs` comments) plus the kitchen land in `60ff816a`. Round 2 scope stays commit `d8dc3463`. Round 1 scope stays the branch `task/611-add-dev-doctor-to-dev-cli-check-this-checkouts` vs `master`.
**Plan / brief:** `task.md` requirements and `## Goal (implementer restatement)`. The restatement matches the task. No misread recorded. Round 4 re-verifies M1 and M2 on the TWA0023 rename and scans that delta.
**Effort:** Round 1 was 3. Round 2 was 2. Round 3 was 1. Round 4 is 3 (by-diff, roster general).
**Reviewer roster:** general
**Session IDs:** Round 1 review oracle grok `01a25686-a3fb-7d31-b1a9-80d8f13b802c` (2026-12-08). Implementer session `40e38c1c-f458-4bc1-bc78-875c8f9dc307`. Fix-pass implementer session `60c77750-27a7-4588-b6b5-bfc16908b18c`. Round 2 review oracle grok `01a25693-a191-7813-a829-3c5e675471a5` (2026-12-08). Fix-pass implementer session `4fb45ff3-a11e-4111-ab37-c23220b6dc4b`. Round 3 review oracle grok `01a25699-b93c-76b0-b0c8-6675bc66bace` (2026-12-09). Round 4 review oracle grok `01a256d5-3918-76c2-b8aa-ebe07a2deaa0` (2026-12-09). CI fix-pass implementer session `42052251-1752-4aac-9727-11d3d44812b8`.

## Budget (by-diff)

- Lines changed: 2996
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Round 2 scope

Re-verify M1 on the post-fix nuget source check, the new `doctor-03` cases, and the recorded `## Results` / `### How to validate` for that fix. Scan the same delta for new defects. Prior `review/round-1/` stays frozen.

## Round 3 scope

Re-verify M1 and M2 on the post-fix doctor doc and `NeedsHuman` comments, and the recorded `## Results` / `### How to validate` for that fix. Scan the same delta for new defects. Prior `review/round-1/` and `review/round-2/` stay frozen.

## Round 4 scope

Re-verify M1 and M2 after commit `5cf76c91` (TWA0023 type-stem renames in the doctor services and `doctor-03-checks.cs`), and the recorded `## Results` for that CI fix pass. Scan that delta for new defects. The goal restatement is checked against the original task. Prior `review/round-1/` through `review/round-3/` stay frozen.

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
