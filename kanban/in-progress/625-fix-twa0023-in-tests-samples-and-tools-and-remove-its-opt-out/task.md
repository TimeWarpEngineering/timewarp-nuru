# Fix TWA0023 in tests, samples and tools and remove its opt-out

## Description

Task 610 split the TimeWarp.SourceGenerators 1.0.0-beta.21 cleanup into follow-up tasks.
This is the last task of that split. It fixes TWA0023 in `tests/`, `samples/`, `benchmarks/`,
`runfiles/` and `tools/dev-cli`, then removes the `dotnet_diagnostic.TWA0023.severity = none`
line from `.editorconfig`, its `TWA0023` entry from `.timewarp/suppression-baseline.json`,
and the task 610 comment block above those lines. Update the comment on the
`TimeWarp.SourceGenerators` pin in `Directory.Packages.props`.

The CI multi-mode assembly builds with analyzers off, so measure by compiling the standalone
runfiles and samples with analyzers on. After the `tools/dev-cli` edits, run
`dotnet run --file tools/dev-cli/dev.cs -- self-install` once.

TWA0023 has no code fix. Rename each identifier so it ends with its type stem.
`[TypeStemIdentifier("reason")]` is the analyzer's own opt-out. Use it only where an outside
contract fixes the name (a serialized name, or a framework member the rule does not already
skip), and list each use under Results. No `#pragma`, `<NoWarn>` or `.editorconfig` change.

## Goal (implementer restatement)

Turn TWA0023 (an identifier must end with its type stem) back on repo-wide. Rename every
identifier in the code that still reports it: test files under `tests/` (standalone and CI
multi-mode parses), `runfiles/`, and `tools/dev-cli`. `samples/` and `benchmarks/` do not import
the root `Directory.Build.props`, so they never load the analyzer; check that and leave them.
Then delete the `.editorconfig` opt-out line and the task 610 comment block above it, drop the
`TWA0023` count from `.timewarp/suppression-baseline.json`, and reword the comment on the
`TimeWarp.SourceGenerators` pin in `Directory.Packages.props`.

Acceptance:

- No TWA0023 diagnostic at default severity in any file that loads the analyzer, measured with
  analyzers on (the CI assembly builds with them off).
- No TWA0023, TWA0053 or TWA0054 opt-out in `.editorconfig`, the suppression baseline, a
  `#pragma` or a `<NoWarn>`. `[TypeStemIdentifier("reason")]` only where an outside contract fixes
  the name, each use listed under Results.
- `./bin/dev build` passes, the edited test files pass standalone, and `dev self-install` is run
  once after the `tools/dev-cli` edits.

## Requirements

- Zero TWA0023 diagnostics repo-wide at the rule's default severity.
- No TWA0023, TWA0053 or TWA0054 opt-out left in `.editorconfig`, the suppression baseline, a `#pragma` or a `<NoWarn>`.
- `./bin/dev build` passes and the CI tests pass, standalone phase included.

## Checklist

- [ ] Zero TWA0023 diagnostics repo-wide at the rule's default severity.
- [ ] No TWA0023, TWA0053 or TWA0054 opt-out left in `.editorconfig`, the suppression baseline, a `#pragma` or a `<NoWarn>`.
- [ ] `./bin/dev build` passes and the CI tests pass, standalone phase included.

## Depends on

- 622
- 623
- 624

## Session

- Created: 1882073 (2026-12-08)

## Notes

- Split from task 610 (2026-12-09). Task 610 fixed TWA0054 and removed its opt-out.
