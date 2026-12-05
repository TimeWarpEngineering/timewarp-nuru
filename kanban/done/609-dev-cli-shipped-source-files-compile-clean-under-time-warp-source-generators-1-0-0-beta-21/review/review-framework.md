# Review framework — task 609

**Date:** 2026-12-05
**Host task:** kanban/in-progress/609-dev-cli-shipped-source-files-compile-clean-under-time-warp-source-generators-1-0-0-beta-21/
**Diff scope:** branch `task/609-dev-cli-shipped-source-files-compile-clean-under` vs merge-base with `master` (`git diff master...HEAD`, 173 files, +1240/−1361)
**Plan / brief:** Pin `TimeWarp.SourceGenerators` at 1.0.0-beta.21, make shipped DevCli `content/any/` compile clean of TWA0023 and TW0007 (and TWA0054) without suppressing those files, opt the rest of the repo out of TWA0023, TWA0053 and TWA0054 until task 610, and cut no release.
**Effort:** 3 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle on this walk (host did not pass a vendor session id). Implementer sessions are on `task.md`.

## Budget (by-diff)

- Lines changed: 133
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Round 2

**Date:** 2026-12-05
**Diff scope:** delta since round 1, `git diff 6086ca82..HEAD` (docs: `source/timewarp-nuru-devcli/readme.md`, `source/timewarp-nuru-devcli/dev-audit.md`, `changelog.md`, plus this kitchen)
**Plan / brief:** Re-verify M1 and scan that delta for new defects
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review-2 oracle (host did not pass a vendor session id)

## Round 3

**Date:** 2026-12-05
**Diff scope:** full branch vs merge-base `d7416f1d` (the by-diff budget, 4193 lines), with the post-round-2 delta read in full: `e368401a` (audit), `4d1c006e` (migration notes moved), `d82ed775` (consumer-check ownership and `nuruApp`)
**Plan / brief:** Re-verify M1 after the notes move. Check the consumer-check fix against the beta.21 ownership and type-stem analyzers. Scan the caller-facing snippets for identifiers those analyzers reject.
**Effort:** 3 (general only)
**Reviewer roster:** general
**Session IDs:** review-3 oracle (host did not pass a vendor session id)

## Round 4

**Date:** 2026-12-05
**Diff scope:** delta since round 3, `git diff 8c935b91..HEAD` (docs: `source/timewarp-nuru-devcli/readme.md`, `source/timewarp-nuru-devcli/dev-audit.md`, `source/timewarp-nuru-devcli/migration-notes.md`, `changelog.md`, plus this kitchen)
**Plan / brief:** Re-verify M2 and scan that delta for new defects
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review-4 oracle (host did not pass a vendor session id)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
