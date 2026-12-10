# Review framework — task 625

**Date:** 2026-12-10
**Host task:** kanban/in-progress/625-fix-twa0023-in-tests-samples-and-tools-and-remove-its-opt-out/
**Diff scope:** branch `task/625-fix-twa0023-in-tests-samples-and-tools-and-remove` vs `master` (5 commits, 356 files, +15950/−15751). Product diff is `.editorconfig`, `.timewarp/suppression-baseline.json`, `Directory.Packages.props`, `changelog.md`, `source/timewarp-nuru-analyzers/generators/interpreter/dsl-interpreter.app-config.cs`, and identifier renames under `tests/`, `runfiles/`, and `tools/dev-cli/`.
**Plan / brief:** Turn TWA0023 back on. Rename identifiers in tests, samples, benchmarks, runfiles, and tools/dev-cli so each ends with its type stem. Remove the `.editorconfig` opt-out, the suppression-baseline entry, and the task 610 comment. Update the `TimeWarp.SourceGenerators` pin comment. `[TypeStemIdentifier]` only where an outside contract fixes the name.
**Effort:** 3
**Reviewer roster:** general
**Session IDs:** review oracle grok session 01a25d9c-7515-75d0-bcb0-c1232c8215d2 (2026-12-10). Implementer session b53820ca-2e7c-46d5-a953-e6b6ffc17995.

## Budget (by-diff)

- Lines changed: 31701
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
