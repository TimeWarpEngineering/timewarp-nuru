# Fix TWA0023 in timewarp-nuru-analyzers

## Description

Task 610 split the TimeWarp.SourceGenerators 1.0.0-beta.21 cleanup into follow-up tasks.
This one fixes TWA0023 (an identifier must end with its type name) in
`source/timewarp-nuru-analyzers`, excluding the shared `source/timewarp-nuru-parsing`
files (task 624 owns those). It waits on task 619 so the comment removal and the renames do
not collide in the same files.

Count measured by task 610 with the rule at warning: 2,552 unique diagnostics.

TWA0023 has no code fix. Rename each identifier so it ends with its type stem.
`[TypeStemIdentifier("reason")]` is the analyzer's own opt-out. Use it only where an outside
contract fixes the name (a serialized name, or a framework member the rule does not already
skip), and list each use under Results. No `#pragma`, `<NoWarn>` or `.editorconfig` change.

The analyzer assembly is not a public API, so renames here need no release-note entry
unless a name appears in generated code a consumer sees. Check the generated output of a
sample after the renames.

To see the diagnostics while the repo opt-out is in place, set the rule's
`.editorconfig` line to `warning` locally and build with
`dotnet build timewarp-nuru.slnx -p:TreatWarningsAsErrors=false -p:WarningsAsErrors=`.
Restore the line before you commit. Only the last task for each rule removes it.

## Requirements

- Zero TWA0023 diagnostics in files under `source/timewarp-nuru-analyzers` with the rule at `warning`.
- Generated code a consumer compiles is unchanged, or each change is listed under Results.
- `./bin/dev build` passes; analyzer and generator tests pass.

## Checklist

- [ ] Zero TWA0023 diagnostics in files under `source/timewarp-nuru-analyzers` with the rule at `warning`.
- [ ] Generated code a consumer compiles is unchanged, or each change is listed under Results.
- [ ] `./bin/dev build` passes; analyzer and generator tests pass.

## Depends on

- 619

## Session

- Created: 1882073 (2026-12-08)

## Notes

- Split from task 610 (2026-12-09). Task 610 fixed TWA0054 and removed its opt-out.
