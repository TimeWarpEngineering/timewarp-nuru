# Review framework

## Budget (by-diff)

- Lines changed: 525
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Scope

**Date:** 2026-12-12
**Host task:** kanban/in-progress/626-update-outdated-nu-get-packages-and-bump-version-to-4-0-0-beta-23/
**Diff scope:** branch `task/626-update-outdated-nu-get-packages-and-bump-version` vs `master` (`git diff master...HEAD`): `Directory.Packages.props`, `source/Directory.Build.props`, `changelog.md`, task 570 proof files, kanban move
**Plan / brief:** minor/patch NuGet pin refresh (21 packages), `<Version>` 4.0.0-beta.23, task 570 proof recapture on published 4.0.0-beta.22
**Effort:** 2 (by-diff budget); roster general only
**Reviewer roster:** general
**Session IDs:** review oracle, Claude Code (claude-opus-5-5), 2026-12-12

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks
- Exception: one targeted command may check one suspected bug; the finding names it
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
