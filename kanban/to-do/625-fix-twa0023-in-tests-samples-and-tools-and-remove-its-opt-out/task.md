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
