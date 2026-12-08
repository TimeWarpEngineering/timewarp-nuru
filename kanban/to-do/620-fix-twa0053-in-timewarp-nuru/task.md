# Fix TWA0053 in timewarp-nuru

## Description

Task 610 split the TimeWarp.SourceGenerators 1.0.0-beta.21 cleanup into follow-up tasks.
This one removes the TWA0053 diagnostics from `source/timewarp-nuru`, excluding the shared
`source/timewarp-nuru-parsing` files it compiles (task 621 owns those). This is the main
public API package, so most of its XML doc comments are on public members.

Count measured by task 610 with the rule at warning: 6,352 unique diagnostics in files under
`source/timewarp-nuru`.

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

- Zero TWA0053 diagnostics in files under `source/timewarp-nuru` with the rule at `warning`.
- Public member usage text that `documentation/user/` lacks is added there before the comment is deleted. List the pages you changed under Results.
- `./bin/dev build` passes with the repo opt-out still in place.
- Tests that cover the touched files pass.

## Checklist

- [ ] Zero TWA0053 diagnostics in files under `source/timewarp-nuru` with the rule at `warning`.
- [ ] Public member usage text that `documentation/user/` lacks is added there before the comment is deleted. List the pages you changed under Results.
- [ ] `./bin/dev build` passes with the repo opt-out still in place.
- [ ] Tests that cover the touched files pass.

## Depends on

- 610

## Session

- Created: 1882073 (2026-12-08)

## Notes

- Split from task 610 (2026-12-09). Task 610 fixed TWA0054 and removed its opt-out.
