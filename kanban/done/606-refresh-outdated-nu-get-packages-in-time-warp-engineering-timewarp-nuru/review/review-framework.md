# Review framework

## Budget (by-diff)

- Lines changed: 73
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Scope (reviewer)

**Date:** 2026-11-29
**Host task:** kanban/in-progress/606-refresh-outdated-nu-get-packages-in-time-warp-engineering-timewarp-nuru/
**Diff scope:** branch `task/606-refresh-outdated-nu-get-packages-in-time-warp` vs `master` (commit ac361628 plus kanban commits)
**Plan / brief:** bump five TimeWarp pins in `Directory.Packages.props`; set `<Version>` to 4.0.0-beta.19; keep the task 570 proof pin on TimeWarp.Nuru 4.0.0-beta.18
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle (claude, claude-opus-5-5), session id not exposed

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Zero issues is a valid outcome
- No full build, test run, audit, or hooks; one targeted command may check one suspected bug
- Prior rounds are immutable; new work goes in `round-(N+1)/`
