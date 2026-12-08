# Review framework — task 613

**Date:** 2026-12-09
**Host task:** kanban/in-progress/613-name-the-nuru-failures-that-slipped-past-current-verification/
**Diff scope:** branch `task/613-name-the-nuru-failures-that-slipped-past-current` vs merge-base `751ad3d8` (`master...HEAD`). Three commits. Product delta is `skills/tw-nuru-verify/` (SKILL.md, probes/telemetry.cs, probes/cases.tsv, scripts/nuru-consumer-check.sh). Kanban move of task 613 is in the same range. 206 insertions, 50 deletions (256 lines changed).
**Plan / brief:** Name real Nuru failures that shipped past review and the repo tests, judge each against `tw-nuru-verify`, and amend that skill only where a named failure shows the skill would have missed it. No new skill, no per-feature map, no upkeep pass, no pstack code. Answer the Ramani / Taratibu research question.
**Effort:** 2
**Reviewer roster:** general
**Session IDs:** implementer claude `73fc5b59-d0b7-4482-a824-0b11100e5c4d`; reviewer grok `01a256f8-000d-7452-9095-fc3a57fa84a1`

## Budget (by-diff)

- Lines changed: 256
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
