# Review framework — task 612

**Date:** 2026-12-05
**Host task:** kanban/in-progress/612-release-4-0-0-beta-20/
**Diff scope:** branch `task/612-release-4-0-0-beta-20` vs `master` (merge-base `0e9a1c2d`; branch ahead 3, behind 1)
**Plan / brief:** Bump `<Version>` in `source/Directory.Build.props` from 4.0.0-beta.19 to 4.0.0-beta.20. No other product file. Do not run `dev release`, tag, or move the published-package proof pin.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review grok `092341d4-fdab-4084-aeb0-685360ec983b` (2026-12-05); implementer session `badbb9a8-cbb3-4f5c-9f9c-ae064b5a7794`; review-2 grok `16a8437b-b2ad-4db8-85f9-153503f8d350` (2026-12-05)

## Budget (by-diff)

- Lines changed: 91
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

## Round 2

**Date:** 2026-12-05
**Diff scope:** re-review of `2d10e7d8`..`30c44d3b` (merge `a8194def` of `origin/master` `8231a440`, then kitchen commits). Branch is 6 ahead of `origin/master` and 0 behind. Product diff versus `origin/master` is still only `<Version>` in `source/Directory.Build.props`.
**Session ID:** review grok `16a8437b-b2ad-4db8-85f9-153503f8d350`
**Effort:** 1 (general only). Lines changed on this delta: 91.
