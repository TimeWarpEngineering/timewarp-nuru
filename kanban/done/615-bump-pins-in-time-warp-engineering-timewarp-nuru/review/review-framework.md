# Review framework — task 615

**Date:** 2026-12-07
**Host task:** kanban/in-progress/615-bump-pins-in-time-warp-engineering-timewarp-nuru/
**Diff scope:** branch `task/615-bump-pins-in-time-warp-engineering-timewarp-nuru` vs `master` (merge-base). Product files: `Directory.Packages.props`, `changelog.md`, `source/Directory.Build.props`, `tests/timewarp-nuru-tests/generator/generator-46-generated-mediator.cs`. Kitchen: `task.md`.
**Plan / brief:** Move the central pins to TimeWarp.Contracts 2.0.0-beta.37 and TimeWarp.Mediator plus TimeWarp.Mediator.Generators 15.0.0-beta.11. Set `<Version>` in `source/Directory.Build.props` from 4.0.0-beta.20 to 4.0.0-beta.21 (hyphen suffix).
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** Implementer session 698f74ff-5f69-4f85-a6b2-7764cac97c4d (claude-opus-5-5, 2026-12-07). Reviewer: grok general, this oracle, 2026-12-07 (no harness session id on the review prompt).

## Budget (by-diff)

- Lines changed: 96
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

**Date:** 2026-12-07
**Diff scope:** delta since round 1 (`9682fd44..HEAD`). Product file: `changelog.md` (Unreleased Dependencies bullet, review round 1 M1). Pins and `<Version>` were re-read and are outside this delta.
**Session IDs:** Fix-pass implementer session 9a633dbc-7b5d-4fa0-b95a-897446192f19 (claude-opus-5-5). Reviewer round 2: grok general, 2026-12-07 (no harness session id on the review prompt).
