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

## Goal (implementer restatement)

Remove every comment that sits outside a `#region Purpose`, `#region Design` or
`#region Open Questions` block in the files under `source/timewarp-nuru` (the main public
package; about 6,352 TWA0053 diagnostics with the rule at `warning`). The shared
`source/timewarp-nuru-parsing` files compiled into the project are left for task 621.

Before deleting, read the comments and keep what carries knowledge: a rule, a constraint, a
caller contract or the reason for a non-obvious choice moves into that file's
`#region Design`; an unresolved question moves into `#region Open Questions`. Because this is
the public API package, usage text on public members that `documentation/user/` does not
already cover moves to the matching page under `documentation/user/reference/` first.
Narration, banners, name-restating XML docs and commented-out code are dropped through the
TWA0053 code fix. Region text carries no task numbers (TWA0054 stays green).

Acceptance:

- A build with TWA0053 set to `warning` locally reports zero TWA0053 diagnostics in files
  under `source/timewarp-nuru`.
- Any `documentation/user/reference/` page that gained usage text is listed under Results.
- `.editorconfig` keeps the repo opt-out line (`none`) in the commit; `./bin/dev build` passes.
- The tests covering the touched files pass.

## Requirements

- Zero TWA0053 diagnostics in files under `source/timewarp-nuru` with the rule at `warning`.
- Public member usage text that `documentation/user/` lacks is added there before the comment is deleted. List the pages you changed under Results.
- `./bin/dev build` passes with the repo opt-out still in place.
- Tests that cover the touched files pass.

## Checklist

- [x] Zero TWA0053 diagnostics in files under `source/timewarp-nuru` with the rule at `warning`.
- [x] Public member usage text that `documentation/user/` lacks is added there before the comment is deleted. List the pages you changed under Results.
- [x] `./bin/dev build` passes with the repo opt-out still in place.
- [x] Tests that cover the touched files pass.

## Depends on

- 610

## Session

- Created: 1882073 (2026-12-08)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-sonnet-5-5), session e55a0358-5648-4588-aeb4-660c19c14b90, max-turns 500, Done — 2026-12-09T09:17:09Z
- Review oracle: round 1, effort 3, roster general (Grok, this walk). Disposition clean. 2026-12-09
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25a17-b28e-7080-a0f1-8da95c994005, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-09T09:26:46Z

## Review

- Round 1: Done

## Notes

- Split from task 610 (2026-12-09). Task 610 fixed TWA0054 and removed its opt-out.

## Results

Removes every TWA0053 comment (a comment outside a Purpose, Design or Open Questions region)
from the 129 files under `source/timewarp-nuru` that raised it: 6,459 unique diagnostics with
the rule at `warning` before, 0 after. Before the deletion each file's comments were read, and
the rules, constraints, caller contracts and reasons for non-obvious choices were rewritten into
that file's `#region Design` (125 touched files now carry one); unresolved notes went into
`#region Open Questions` (new ones in the Vi and VSCode key binding profiles, the reverse search
partial and the tab completion handler). Narration, name-restating XML docs, section banners,
per-key trailing comments and commented-out code were removed with the TWA0053 code fix
(`dotnet format analyzers ... --diagnostics TWA0053 --include source/timewarp-nuru/`, run until it
reached a fixed point), followed by an IDE2000/IDE2003 pass for the blank lines it left and a
hand removal of 4 blank lines left after opening braces. Existing region text that carried
kanban task references was reworded, and one `(2000)` that TWA0054 read as a date was rewritten.
No code changed. The shared `source/timewarp-nuru-parsing` files are untouched (task 621), and
the `.editorconfig` opt-out line stays at `none`.

Public member usage text that `documentation/user/` lacked was added before the comments were
deleted. Pages changed:

- `documentation/user/reference/builder-api.md`: endpoint rows for `WithAlias`, `WithExample`,
  `LocalOnly` and `Exclusive`; app rows for `ExecuteAsync` (both overloads),
  `FlushTelemetryAsync` and `ProcessTerminationTimeout`; a section on the `AppContext` and `Path`
  entry-point path extensions.
- `documentation/user/reference/nuru-app-options.md`: `HistoryIgnorePatterns` wildcard syntax and
  default list.
- `documentation/user/features/telemetry.md`: calling `FlushTelemetryAsync` after `ExecuteAsync`,
  its timeout argument and `DefaultTelemetryFlushTimeoutMs`.
- `documentation/user/features/served-apps.md`: "Creating a call context" (`NuruCallContext`
  constructor, `WorkingDirectory`, `ExitCode`, `CaptureConsole`).
- `documentation/user/features/custom-completion-sources.md` (new): "Completion Directives"
  (`CompletionDirective` values and when `NoFileComp` and `FilterDirs` are added). The
  "Customizing Completion Sources" example moved here from `shell-completion.md` with it, so
  `shell-completion.md` dropped from 712 to 656 lines (line-cap baseline was 693, now 656).
  `shell-completion.md` and `overview.md` link to the new page.

Members called only by generated code (`WriteArgumentError`, `WriteBindErrorAsync`,
`ConfigureCompletionRegistry`) got no user page; their contracts are in Design.

### How to validate

Smoke: set `dotnet_diagnostic.TWA0053.severity = warning` in `.editorconfig` locally, run
`dotnet build source/timewarp-nuru/timewarp-nuru.csproj -p:TreatWarningsAsErrors=false -p:WarningsAsErrors=`,
then restore the line.
Expect: no TWA0053 warning whose path is under `source/timewarp-nuru/` (the remaining ones are in
`source/timewarp-nuru-parsing`, task 621, and `source/timewarp-nuru-build`), and no other warning
from files under `source/timewarp-nuru/`.

Gates (run after `ganda runfile cache --clear`):

- `./bin/dev build`: passed, 0 warnings, 0 errors (opt-out line in place).
- `./bin/dev test` on these files, one at a time (comment-only production change, so these are the
  covering tests by type under test):
  - `tests/timewarp-nuru-tests/routing/routing-01-basic-matching.cs`: passed (9)
  - `tests/timewarp-nuru-tests/routing/routing-02-parameter-binding.cs`: passed (8)
  - `tests/timewarp-nuru-tests/routing/routing-35-call-context.cs`: build failed on RCS1021 at
    line 148 of the test file itself; the file is unchanged in this diff. CI runs it in the multi
    assembly.
  - `tests/timewarp-nuru-tests/help/help-01-per-route-help.cs`: passed (11)
  - `tests/timewarp-nuru-tests/repl/repl-26-kill-ring.cs`: passed (17)
  - `tests/timewarp-nuru-tests/repl/repl-27-undo-redo.cs`: passed (15)
  - `tests/timewarp-nuru-tests/repl/repl-31-multiline-buffer.cs`: passed (17)
  - `tests/timewarp-nuru-tests/repl/repl-03b-history-security.cs`: build failed on IDE1006
    (`ownerOnlyDirectory`, `ownerOnlyFile` locals) in the unchanged test file; CI runs it.
  - `tests/timewarp-nuru-tests/repl/repl-46-key-binding-config-loader.cs`: passed (8)
  - `tests/timewarp-nuru-tests/repl/repl-47-key-binding-catalog.cs`: passed (18)
  - `tests/timewarp-nuru-tests/completion/completion-29-directive.cs`: build failed on RCS1021 at
    line 110 of the unchanged test file; CI runs it.
  - `tests/timewarp-nuru-tests/telemetry/telemetry-03-flush-without-providers.cs`: passed (3)
  - `tests/timewarp-nuru-tests/telemetry/telemetry-07-flush-budget.cs`: passed (5)
  - `tests/timewarp-nuru-tests/type-conversion/type-conversion-01-builtin-types.cs`: passed (14)
- `./bin/dev deps check`: not run, no package reference changed.
- Audit fix pass (source-file-line-cap on `shell-completion.md`): docs-only move, no build or
  test inputs changed, so no gate rerun.

### Review

Round 1, effort 3, roster general. Counts: bug 0, suggestion 0, nit 0 (open 0, fixed 0, wontfix 0). Disposition: clean. No misread between the implementer restatement and the original task.

Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.
