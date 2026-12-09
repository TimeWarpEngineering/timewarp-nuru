# Review framework — task 623

**Date:** 2026-12-09
**Host task:** kanban/in-progress/623-fix-twa0023-in-timewarp-nuru-analyzers/
**Diff scope:** branch `task/623-fix-twa0023-in-timewarp-nuru-analyzers` vs merge-base with `master` (`f1ec89e2`), product commit `aae446a1`
**Plan / brief:** Rename identifiers in `source/timewarp-nuru-analyzers` so each ends with its type stem (TWA0023). Leave shared `source/timewarp-nuru-parsing` for task 624. No `#pragma`, `<NoWarn>`, `.editorconfig` change, or `[TypeStemIdentifier]` except where an outside contract fixes the name. Generated consumer code stays the same, or each difference is listed. Callers outside the folder are updated to the new member names.
**Effort:** round 1 was 3 (whole rename). Round 2 is 1 (general only).
**Reviewer roster:** general
**Session IDs:** implementer claude `ff13ecf0-ce99-46f4-8610-693211e083c5`; fix pass 2 claude `dff11b0b-bebc-4249-896f-85305c417f35`; round-1 reviewer grok `01a25aab-88c2-7230-bebe-d20b4ea1ef82`; round-2 reviewer grok (grok-4.7), session id not supplied by this launch

## Round 2 scope

**Date:** 2026-12-09
**Diff scope:** product delta `744dab48..196d7150` (commit `196d7150`), Design-region comments for M1. Do not re-review the whole rename.
**Effort:** 1

## Budget (by-diff)

Round 1 budget, kept so this file still records it: 19008 lines, effort 3, turn cap 200.

Round 2 budget (this launch):

- Lines changed: 158
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
