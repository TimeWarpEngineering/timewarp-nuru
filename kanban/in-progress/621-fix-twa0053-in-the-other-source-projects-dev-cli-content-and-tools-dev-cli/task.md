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

## Goal (implementer restatement)

Remove every comment that sits outside a `#region Purpose`, `#region Design` or
`#region Open Questions` block in the remaining product code: `source/timewarp-nuru-parsing`,
`-daemon`, `-mcphost`, `-mcp`, `-build`, `-search`, the DevCli source content
(`source/timewarp-nuru-devcli/content/any`) and `tools/dev-cli`. Measured with the rule at
`warning` before the change: 1,693 diagnostics in the six solution projects, 1,054 in the DevCli
content and 412 in `tools/dev-cli` (162 files).

Before deleting, read the comments and keep what carries knowledge: purpose goes in
`#region Purpose`, a rule, constraint or reason for a non-obvious choice in `#region Design`, an
unresolved question in `#region Open Questions`, and public usage text `documentation/user/`
lacks goes to a page under `documentation/user/reference/`. The rest (narration, banners,
name-restating XML docs, commented-out code) goes through the TWA0053 code fix. Region text has
no task numbers in parentheses (TWA0054).

Acceptance:

- Zero TWA0053 with the rule at `warning` in those folders, including the DevCli content as
  compiled from the repo path by `tools/dev-cli`.
- DevCli content still clean of TWA0023, TW0007 and TWA0054; `tests/devcli-consumer-check`
  `dotnet build` is clean with no new suppressions.
- `./bin/dev build` passes with the repo opt-out line restored to `none`; `dev self-install`
  succeeds after the `tools/dev-cli` edits.
- Tests that cover the touched files pass.

## Requirements

- Zero TWA0053 diagnostics in the folders above with the rule at `warning`, including DevCli content compiled from the repo path.
- DevCli content still clean of TWA0023, TW0007 and TWA0054.
- `./bin/dev build` passes, and `dev self-install` succeeds after the `tools/dev-cli` edits.
- Tests that cover the touched files pass, including `tests/devcli-consumer-check`.

## Checklist

- [x] Zero TWA0053 diagnostics in the folders above with the rule at `warning`, including DevCli content compiled from the repo path.
- [x] DevCli content still clean of TWA0023, TW0007 and TWA0054.
- [x] `./bin/dev build` passes, and `dev self-install` succeeds after the `tools/dev-cli` edits.
- [x] Tests that cover the touched files pass, including `tests/devcli-consumer-check`.
- [x] `cd tests/devcli-consumer-check && dotnet build` is clean before pushing. It builds the content without the repo `.editorconfig`, so rules the repo silences (TWA0023 broke 611's first CI run) are errors there. Do not suppress rules in the content.

## Depends on

- 610

## Session

- Created: 1882073 (2026-12-08)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-sonnet-5-5), session e8d22a4e-e03b-4f21-ac17-5a085a16dd75, max-turns 500, Done — 2026-12-09T10:11:47Z
- Review oracle: Grok, effort 3, roster general, round 1, 2026-12-09
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25a49-bec7-7660-be9d-5d7f924fb600, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-09T10:22:33Z

## Review

- Round 1: Done

## Notes

- Split from task 610 (2026-12-09). Task 610 fixed TWA0054 and removed its opt-out.

## Results

Removes every TWA0053 comment (a comment outside a Purpose, Design or Open Questions region)
from the remaining product code: 162 files in `source/timewarp-nuru-parsing`, `-daemon`,
`-mcphost`, `-mcp`, `-build`, `-search`, the DevCli source content
(`source/timewarp-nuru-devcli/content/any`) and `tools/dev-cli`. With the rule at `warning`
there were 1,693 diagnostics in the six solution projects, 1,054 in the DevCli content and 412 in
`tools/dev-cli` before; 0 after, both in the solution build and in the `tools/dev-cli` runfile
build that compiles the content from the repo path. Before the deletion each file's comments
were read, and the rules, caller contracts, ordering constraints and reasons for non-obvious
choices were rewritten into that file's `#region Design` (or Purpose); existing region text that
carried task or kanban numbers in parentheses was reworded. Narration, name-restating XML docs,
section banners, trailing per-line comments, history notes and commented-out code were removed
with the TWA0053 code fix (`dotnet format analyzers <project> --diagnostics TWA0053 --severity
warn`, and `dotnet format analyzers tools/dev-cli/dev.cs ...` for the runfile and the content it
compiles), run until it reached a fixed point, then an IDE2000/IDE2003 pass and two hand-removed
blank lines after an opening brace. The `dev.cs` command-list banner is gone (`dev --help` and
`dev --capabilities` list the commands); its bootstrap steps are in Design. One pre-existing TW0007
in `tools/dev-cli/endpoints/analyze-command.cs` was fixed by moving `System.Xml.Linq` into
`tools/dev-cli/global-usings.cs`. No code changed otherwise. No `documentation/user/` page needed
new usage text: the daemon (`served-apps.md`) and MCP host (`mcp-hosting.md`) public members were
already covered, and the rest is internal or the frozen MCP server. The `.editorconfig` opt-out
line stays at `none` (task 621 is not the last TWA0053 task).

### How to validate

Smoke: set `dotnet_diagnostic.TWA0053.severity = warning` in `.editorconfig` locally, run
`dotnet build timewarp-nuru.slnx -p:TreatWarningsAsErrors=false -p:WarningsAsErrors=` and
`dotnet build tools/dev-cli/dev.cs -p:TreatWarningsAsErrors=false -p:WarningsAsErrors=`, then
restore the line. Then `cd tests/devcli-consumer-check && dotnet build`.
Expect: no warning of any kind in either build (0 TWA0053 under the listed folders, including the
DevCli content compiled by `tools/dev-cli`), and the consumer check builds with 0 warnings and
0 errors (DevCli content clean of TWA0023 and TW0007 without the repo `.editorconfig`).

Gates (after `ganda runfile cache --clear`):

- TWA0053 at `warning`, solution build and `tools/dev-cli/dev.cs` build: 0 warnings, 0 errors.
- `cd tests/devcli-consumer-check && dotnet build`: Build succeeded, 0 warnings, 0 errors.
- `./bin/dev build`: passed, 0 warnings, 0 errors (opt-out line in place).
- `./bin/dev self-install`: succeeded, installed to `./bin`.
- `./bin/dev deps check`: not run, no package reference changed.
- `./bin/dev test` on the files covering the touched code (comment-only change, so chosen by type
  under test), one call:
  - `tests/timewarp-nuru-tests/lexer/lexer-01-basic-token-types.cs`: build failed on TW0007 in the
    unchanged `lexer-test-helper.cs`; fails the same on the base commit. CI runs it multi-mode.
  - `tests/timewarp-nuru-tests/lexer/lexer-11-error-reporting.cs`: same TW0007 failure, pre-existing.
  - `tests/timewarp-nuru-tests/parser/parser-01-basic-parameters.cs`: passed
  - `tests/timewarp-nuru-tests/parser/parser-12-error-reporting.cs`: passed
  - `tests/timewarp-nuru-tests/routing/routing-01-basic-matching.cs`: passed
  - `tests/timewarp-nuru-tests/generator/generator-60-json-context-referenced-endpoints.cs`: passed
  - `tests/timewarp-nuru-daemon-tests/daemon-01-server.cs`: passed
  - `tests/timewarp-nuru-daemon-tests/daemon-02-forwarding.cs`: passed
  - `tests/timewarp-nuru-mcphost-tests/mcphost-01-tools.cs`: passed
  - `tests/timewarp-nuru-mcphost-tests/mcphost-05-problem-errors.cs`: passed
  - `tests/timewarp-nuru-mcp-tests/mcp-03-route-validation.cs`: passed
  - `tests/timewarp-nuru-search-tests/search-03-search-index.cs`: build failed on CS0436 (generated
    `Mediator` conflicts with the one in `TimeWarp.Nuru.Search`); fails the same on the base
    commit. CI runs it multi-mode.
  - `tests/timewarp-nuru-tests/devcli/attestation-01-verifier.cs`: passed
  - `tests/timewarp-nuru-tests/devcli/audit-01-runner.cs`: passed
  - `tests/timewarp-nuru-tests/devcli/check-version-01-version-comparison.cs`: passed
  - `tests/timewarp-nuru-tests/devcli/doctor-01-runner.cs`: passed
  - `tests/timewarp-nuru-tests/devcli/dev-test-01-session.cs`: passed
  - `tests/timewarp-nuru-tests/devcli/nupkg-layout-01-check.cs`: passed
  - `tests/timewarp-nuru-tests/devcli/packable-projects-01-parse.cs`: passed
  - `tests/timewarp-nuru-tests/devcli/pull-request-build-01-classifier.cs`: passed
  - `tests/timewarp-nuru-tests/devcli/release-01-guard-matrix.cs`: passed
  - `tests/timewarp-nuru-tests/devcli/green-key-01-rules.cs`: passed
  - `tests/timewarp-nuru-tests/devcli/workflow-01-mode-detection.cs`: passed

### Review

Round 1, general reviewer, effort 3. Counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. Disposition: clean. The implementer restatement matches the original task, so there is no misread under Learnings. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.
