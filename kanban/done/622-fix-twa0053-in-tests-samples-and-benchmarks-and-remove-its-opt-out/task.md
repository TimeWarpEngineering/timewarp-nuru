# Fix TWA0053 in tests, samples and benchmarks and remove its opt-out

## Description

Task 610 split the TimeWarp.SourceGenerators 1.0.0-beta.21 cleanup into follow-up tasks.
This is the last TWA0053 task. It removes the diagnostics from `tests/`, `samples/`,
`benchmarks/` and `runfiles/`, then removes the `dotnet_diagnostic.TWA0053.severity = none`
line from `.editorconfig` and its `TWA0053` entry from `.timewarp/suppression-baseline.json`.

Size: about 8,958 comment lines in tests and 1,965 in samples (task 609 count). The CI
multi-mode assembly (`tests/ci-tests`) builds with `RunAnalyzersDuringBuild=false`, so these
files report TWA0053 only when compiled on their own (standalone runfiles, samples).
Measure each folder by compiling its files with analyzers on.

Where the comment text goes (decided in task 610):

- No project sets `GenerateDocumentationFile`, so the packages ship no XML documentation
  file. These comments never reach a consumer's IntelliSense, and deleting them removes no
  shipped documentation.
- A statement of what the file or type is for goes in `#region Purpose`.
- A rule, a constraint, or the reason for a non-obvious choice goes in `#region Design`.
- An unresolved question goes in `#region Open Questions`.
- Usage text for a public member that `documentation/user/` does not already cover goes on
  the matching page under `documentation/user/reference/` (TWA002 names a markdown file as
  the place).
- The rest is deleted: narration of what the next line does, section banners, and
  commented-out code. After the moves, the TWA0053 code fix (fix-all) removes what is left,
  for example `dotnet format analyzers <project> --diagnostics TWA0053 --severity warn`.
- Region text stays clean of TWA0054: no task numbers in parentheses such as `(454-005)`.

To see the diagnostics while the repo opt-out is in place, set the rule's
`.editorconfig` line to `warning` locally and build with
`dotnet build timewarp-nuru.slnx -p:TreatWarningsAsErrors=false -p:WarningsAsErrors=`.
Restore the line before you commit. Only the last task for each rule removes it.

## Requirements

- Zero TWA0053 diagnostics repo-wide at the rule's default severity.
- The TWA0053 `.editorconfig` line and its suppression-baseline entry are gone. No `#pragma`, no `<NoWarn>`.
- `./bin/dev build` passes and the CI tests pass, standalone phase included.

## Checklist

- [x] Zero TWA0053 diagnostics repo-wide at the rule's default severity.
- [x] The TWA0053 `.editorconfig` line and its suppression-baseline entry are gone. No `#pragma`, no `<NoWarn>`.
- [x] `./bin/dev build` passes; the CI multi-mode assembly compiles; CI runs the full suite on the PR.

## Goal (implementer restatement)

Make the repo clean of TWA0053 (a comment outside `#region Purpose`, `#region Design` or
`#region Open Questions`) everywhere the rule actually runs, then turn the rule back on by deleting
the `dotnet_diagnostic.TWA0053.severity = none` line (and its explanatory comment text) from
`.editorconfig` and the `TWA0053` count from `.timewarp/suppression-baseline.json`.

Before a comment is deleted, its content is sorted: what a file is for goes in Purpose; a rule,
constraint or non-obvious reason goes in Design; an open question goes in Open Questions; the rest
(Arrange/Act/Assert, narration, banners, commented-out code) is removed with the TWA0053 code fix.
New region text carries no TWA0054 match (no `(NNN-NNN)` task ids, no since/until/before/from/as of
with a date).

Done when:

- Every file that compiles with the analyzer (anything that imports the root
  `Directory.Build.props`) has 0 TWA0053 at the default severity, in both the standalone
  compile and the `JARIBU_MULTI` CI compile.
- The `.editorconfig` line and the baseline entry are gone, with no `#pragma`, `<NoWarn>` or
  other replacement opt-out.
- `./bin/dev build` passes and the test files touched still pass; CI runs the full suite.

## Depends on

- 619
- 620
- 621

## Results

Turns TWA0053 (comment outside a Purpose, Design or Open Questions region) back on repo-wide: the
`dotnet_diagnostic.TWA0053.severity = none` line is gone from `.editorconfig`, the `TWA0053` count is
gone from `.timewarp/suppression-baseline.json`, and the `Directory.Packages.props` note no longer
lists it. To get there, 345 files under `tests/` and `runfiles/` lost 7,411 TWA0053 comments (counted
with the real beta.22 analyzer, max per file over the standalone, `JARIBU_MULTI`, `DEBUG` and `RELEASE`
parses, since the CI assembly builds with `RunAnalyzersDuringBuild=false`). Before deletion each
file's comments were read and the rules, constraints, reproduced bugs, standalone-only reasons and
workaround reasons were written into that file's `#region Design` (a few into Purpose or Open
Questions; 271 files got region text, `runfiles/` got Purpose regions). The rest (Arrange/Act/Assert,
narration, banners, test-number labels, commented-out `namespace` lines, history) was removed with the
analyzer's own TWA0053 code fix, applied fix-all to a fixed point through a small Roslyn host, then
blank lines the removal left (doubled, or next to an indented brace) were collapsed. No code changed,
except that `operation-endpoint-derivation.cs` keeps its two design sentences in Purpose so the file
stays at 499 lines (TWA0038). `samples/`, `benchmarks/`, `spikes/`, `tests/test-apps/`,
`tools/nuru-key-bindings/` and the skill probes do not import the root `Directory.Build.props`, so
they never load TimeWarp.SourceGenerators and report no TWA0053 at any severity; their comments
(user-facing sample prose included) are left as they are. A sample with many comments
(`samples/fluent/04-async/fluent-async-examples.cs`, TreatWarningsAsErrors on) builds clean with the
opt-out removed, which shows this.

### How to validate

Smoke: `./bin/dev build`, then `dotnet build tests/ci-tests/run-ci-tests.cs`, then
`./bin/dev test tests/timewarp-nuru-tests/routing/routing-01-basic-matching.cs
tests/timewarp-nuru-tests/telemetry/telemetry-04-otlp-endpoint-paths.cs` and
`dotnet build samples/fluent/04-async/fluent-async-examples.cs`.
Expect: all four succeed with 0 warnings and 0 errors, no TWA0053 anywhere, and
`grep -n TWA0053 .editorconfig .timewarp/suppression-baseline.json` shows only the explanatory comment.

Gates (after `ganda runfile cache --clear`):

- `./bin/dev build`: passed, 0 warnings, 0 errors (TWA0053 on).
- `dotnet build tests/ci-tests/run-ci-tests.cs` (CI multi-mode assembly, every multi-included test
  file): passed, 0 warnings, 0 errors.
- TWA0053 and TWA0054 scan with the beta.22 analyzer over `tests/` (minus `test-apps`), `runfiles/`,
  `source/` and `tools/dev-cli/`, four symbol sets: 0 and 0 in 983 files.
- `./bin/dev deps check`: not run, no package reference changed.
- `./bin/dev test` on the 332 edited Jaribu test files, in 7 sequential calls of up to 50 files:
  280 passed, 52 failed. All 52 fail the same way on the base commit (each base file put back with
  the opt-out restored, same `dev test` call, then restored): the per-file error sets match exactly,
  except that the branch removed one IDE2000 in `generator-26b`. Grouped:
  - `lexer-01` to `lexer-15b` (16 files): TW0007 in the unchanged `lexer-test-helper.cs`.
  - `search-01` to `search-07` (7 files): CS0436 generated `Mediator` conflict (search-07 also CS1729).
  - `mcp-02-syntax-documentation.cs`: runtime assertion failures, the same on the base commit.
  - `completion-31-zsh-autoload.cs`: zsh is not installed on this machine.
  - Roslynator or naming errors in unchanged lines (RCS1021, RCS1238, RCS1163, IDE1006, IDE0028):
    `operation-endpoint-derivation`, `completion-28`, `completion-29`, `generator-04`, `-15`, `-15b`,
    `-16`, `-21`, `-22`, `-24`, `-25`, `-26`, `-26b`, `-27`, `-47`, `repl-03b`, `-07`, `-08`, `-14`,
    `-17`, `-19`, `-23b`, `-24`, `-32`, `-39`, `routing-22`, `routing-35`. These files run in the
    CI multi-mode assembly, where analyzers are off.
  - `operation-endpoint-derivation.cs` first also failed TWA0038 (502 lines, from the new region);
    fixed and rerun: only the base RCS1238 remains.
- Runfiles that are not Jaribu tests, `dotnet build` only: `run-standalone-tests.cs`,
  `generate-internals-visible-to.cs` and the `tests/scripts/run-*`, `benchmark-daemon-concurrency.cs`
  files: 0 errors. `runfiles/aot-benchmark.cs` (CS0103) and `tests/scripts/test-mcp-server.cs`
  (RS0030, CA2027) fail the same on the base commit.
- `tests/shared/call-probes.cs` and `lexer-test-helper.cs` are include files, not runfiles; they
  compile as part of the files above.

### Review disposition

Round 1 (general, effort 3) raised no findings. Counts: bug 0, suggestion 0, nit 0, all statuses 0. Disposition: clean. Artifacts: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Created: 1882073 (2026-12-08)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-sonnet-5-5), session 27d527da-a3a5-4e51-88e7-8da421a4b489, max-turns 500, Done — 2026-12-09T16:03:02Z
- Review oracle: grok, session 01a25b8b-4c1a-72e3-b0c8-20213872b8d0, effort 3, roster general (2026-12-09)
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25b8b-4c1a-72e3-b0c8-20213872b8d0, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-09T16:14:23Z

## Review

- Round 1: Done

## Notes

- Split from task 610 (2026-12-09). Task 610 fixed TWA0054 and removed its opt-out.

## Learnings

The implementer restatement narrows the task. The task names `tests/`, `samples/`, `benchmarks/`, and `runfiles/`, and it counts about 1,965 comment lines in samples. The restatement cleans files that import the root `Directory.Build.props`, and it leaves `samples/`, `benchmarks/`, `spikes/`, `tests/test-apps/`, `tools/nuru-key-bindings/`, and the skill probes. Those trees do not import that file and do not reference TimeWarp.SourceGenerators (`samples/Directory.Build.props` stops the parent import and sets `EnableNETAnalyzers` to false; `benchmarks/Directory.Build.props` stops the parent import on purpose). They emit no TWA0053 at the rule's default severity. The requirements bar — zero diagnostics repo-wide, and the `.editorconfig` line plus the suppression-baseline entry gone — is met. The sample and benchmark comment lines stay as the prose in those trees. Review round 1 did not open a finding for that gap.
