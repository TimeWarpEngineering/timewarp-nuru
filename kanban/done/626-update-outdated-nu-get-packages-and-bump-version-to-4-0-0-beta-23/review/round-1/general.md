# Round 1 — general
**Date:** 2026-12-12
**Scope reviewed:** `git diff master...HEAD` (same as framework)

## Summary

The change moves every pin in the task table to the listed target in `Directory.Packages.props`
(14 Microsoft.Extensions.* and Microsoft.Data.Sqlite.Core to 11.0.1, Microsoft.Build.Utilities.Core
18.13.1, NetAnalyzers 11.0.101, CliFx 3.1.0, System.CommandLine 3.0.1, Jaribu 1.0.0-beta.22, the
TimeWarp.Nuru proof pin 4.0.0-beta.22). It bumps `<Version>` to 4.0.0-beta.23 and recaptures the task 570
proof on the published beta.22. No majors, no suppressions, no code changes. Risk is low.

Checked:

- All 21 table rows match the diff; no other `Directory.Packages.props` exists, and no inline
  `#:package …@version` or stray 11.0.0 / beta.21 pin remains outside `kanban/`.
- The proof-pin comment, `calc.cs`, `capture.sh` and `readme.md` all name beta.22; the
  recaptured `help-root*.txt` shows the full-width first column, which matches the existing
  changelog Help bullet. The other capture files (help-add, capabilities.json, json-args.txt) were
  unchanged, so the recapture is consistent.
- The changelog Dependencies bullet names the new pins. The TimeWarp pins it calls "stay current"
  (Amuru/Amuru.Tools beta.14, Terminal beta.8, Build.Tasks 2.0.1-beta.3, Contracts beta.38,
  Mediator/Generators beta.12) match `Directory.Packages.props`; the old bullet had stale
  versions for them.
- The recorded `## Results` / `### How to validate` covers the build, the targeted tests for the
  configuration, logging, hosting, mcphost and Build.Utilities (nupkg layout) pins, the proof run,
  and `ganda nuget outdated`. The full suite goes to CI, as the task's checklist says.
  The one standalone CS0436 failure (search-03) is recorded as pre-existing and runs in CI multi-mode.
- The trailing newline added at the end of `Directory.Packages.props` is harmless.

Goal restatement vs task: matches. Saying "covering tests pass" instead of "the CI test suite
passes" follows the recorded-gates split (CI runs the full suite), so it is not a misread.

Outside the diff (not a finding): the `Directory.Packages.props:33` comment still names Contracts
beta.37 / Mediator beta.11 while the pins are beta.38 / beta.12. The 570 proof readme still
dates its PASS run and `--json-args` table 2026-11-21. Both predate this change, and the readme
text is still true of that run.

## Issues

None.
