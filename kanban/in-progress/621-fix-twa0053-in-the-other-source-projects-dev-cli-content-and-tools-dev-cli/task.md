# Fix TWA0053 in the other source projects, DevCli content and tools/dev-cli

## Description

Task 610 split the TimeWarp.SourceGenerators 1.0.0-beta.21 cleanup into follow-up tasks.
This one removes the TWA0053 diagnostics from the remaining product code:

| Folder | TWA0053 (task 610 count) |
|---|---|
| `source/timewarp-nuru-parsing` | 714 |
| `source/timewarp-nuru-daemon` | 352 |
| `source/timewarp-nuru-mcphost` | 295 |
| `source/timewarp-nuru-mcp` | 141 |
| `source/timewarp-nuru-build` | 107 |
| `source/timewarp-nuru-search` | 84 |
| `source/timewarp-nuru-devcli` (core and `content/any`) | not in the solution build; about 821 comments in `content/any` (task 609) |
| `tools/dev-cli` | not in the solution build; measure it |

`source/timewarp-nuru-devcli/content/any` ships as source to consumers. It is already clean
of TWA0023, TW0007 and TWA0054 (task 609). Keep it clean. A solution-wide `dotnet format`
sweep skips that folder and `tools/dev-cli`, so fix both by hand, then run
`dotnet run --file tools/dev-cli/dev.cs -- self-install` once.

`tests/devcli-consumer-check` points `RepositoryRoot` at its own folder so the content is
not "owned", as in a consumer's NuGet cache. That copies consumer behaviour; it is not a
TWA0053 exemption, so leave it.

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

- Zero TWA0053 diagnostics in the folders above with the rule at `warning`, including DevCli content compiled from the repo path.
- DevCli content still clean of TWA0023, TW0007 and TWA0054.
- `./bin/dev build` passes, and `dev self-install` succeeds after the `tools/dev-cli` edits.
- Tests that cover the touched files pass, including `tests/devcli-consumer-check`.

## Checklist

- [ ] Zero TWA0053 diagnostics in the folders above with the rule at `warning`, including DevCli content compiled from the repo path.
- [ ] DevCli content still clean of TWA0023, TW0007 and TWA0054.
- [ ] `./bin/dev build` passes, and `dev self-install` succeeds after the `tools/dev-cli` edits.
- [ ] Tests that cover the touched files pass, including `tests/devcli-consumer-check`.
- [ ] `cd tests/devcli-consumer-check && dotnet build` is clean before pushing. It builds the content without the repo `.editorconfig`, so rules the repo silences (TWA0023 broke 611's first CI run) are errors there. Do not suppress rules in the content.

## Depends on

- 610

## Session

- Created: 1882073 (2026-12-08)

## Notes

- Split from task 610 (2026-12-09). Task 610 fixed TWA0054 and removed its opt-out.
