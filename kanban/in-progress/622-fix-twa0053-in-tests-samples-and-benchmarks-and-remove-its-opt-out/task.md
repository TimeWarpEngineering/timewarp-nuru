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

- [ ] Zero TWA0053 diagnostics repo-wide at the rule's default severity.
- [ ] The TWA0053 `.editorconfig` line and its suppression-baseline entry are gone. No `#pragma`, no `<NoWarn>`.
- [ ] `./bin/dev build` passes and the CI tests pass, standalone phase included.

## Depends on

- 619
- 620
- 621

## Session

- Created: 1882073 (2026-12-08)

## Notes

- Split from task 610 (2026-12-09). Task 610 fixed TWA0054 and removed its opt-out.
