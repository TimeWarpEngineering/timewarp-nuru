# Review framework — task 628

## Budget (by-diff)

- Lines changed: 16
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

**Date:** 2026-12-17
**Host task:** kanban/in-progress/628-release-4-0-0-beta-24/
**Diff scope:** branch `task/628-release-4-0-0-beta-24` vs `master` (`git diff master...HEAD`). Product change: `source/Directory.Build.props` (`4.0.0-beta.23` → `4.0.0-beta.24`). Kitchen: `work.md`.
**Plan / brief:** `task.md` — release 4.0.0-beta.24 with the help layout fix from PR #463. Checked item is the shared version bump. Merge, master CI, attestation, publish, and consumer checks stay unchecked for later host steps.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle Grok 4.7, print mode (no vendor session id on this launch). Implementer session `a44aa5a2-a09c-41c2-9117-4bbdc1cd5925` is recorded in `work.md`.

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
