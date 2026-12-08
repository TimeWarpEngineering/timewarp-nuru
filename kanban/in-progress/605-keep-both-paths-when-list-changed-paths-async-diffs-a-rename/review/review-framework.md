# Review framework

## Budget (by-diff)

- Lines changed: 154
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`

# Review framework — task 605

**Date:** 2026-12-08
**Host task:** kanban/in-progress/605-keep-both-paths-when-list-changed-paths-async-diffs-a-rename/
**Diff scope:**
- Round 1: branch `task/605-keep-both-paths-when-list-changed-paths-async` vs `master` (`git diff master...HEAD`), product commit 346654b4.
- Round 2: the fix delta since round 1 (`git diff 74ff60bf..HEAD`), product commit 3908f498 (`source/timewarp-nuru-devcli/readme.md`), plus the updated `## Results` and `### How to validate` record.
- Round 3: the fix delta since round 2 (`git diff 24fc0545..HEAD`), product commit 646d329f (four test files, after CI went red on PR #449), the updated record, and a second read of the whole branch diff (`git diff 52c2eb18..HEAD`).
- Round 4: the fix delta since round 3 (`git diff 3aa49fc7..HEAD`), product commit fdeefa23 (`changelog.md`, `auto-help.md`, one emitter comment, the `help-08` Purpose region), plus the updated record.
**Plan / brief:** `ListChangedPathsAsync` passes `--no-renames` so a move out of a build root lists both paths and builds; a real temp-repo rename test; every outdated package pin bumped. Round 3 adds the CI-red fix pass: TimeWarp.Terminal 2.0.0-beta.7 wraps long help descriptions, and the tests assert the wrapped text.
**Effort:** rounds 1, 2 and 4: 1 (general only). Round 3: 2 (general only).
**Reviewer roster:** general
**Session IDs:** round 1 claude abe2abf0-7c28-4b8e-824f-6deab9a6d78e; round 2 claude 4c222d63-190a-42d1-b6c2-224ed699e7d8; round 3 claude 025c6c53-2d82-417a-af07-73135b6c4548; round 4 claude 5c3e8adb-af96-49e9-8d2a-2e1e96116492 (reviewer, claude-fable-5-2)
