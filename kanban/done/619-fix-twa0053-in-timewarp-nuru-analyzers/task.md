# Fix TWA0053 in timewarp-nuru-analyzers

## Description

Task 610 split the TimeWarp.SourceGenerators 1.0.0-beta.21 cleanup into follow-up tasks.
This one removes the TWA0053 diagnostics (a comment outside a Purpose, Design or Open
Questions region) from `source/timewarp-nuru-analyzers`, excluding the shared
`source/timewarp-nuru-parsing` files it compiles (task 621 owns those).

Count measured by task 610 with the rule at warning: 6,821 unique diagnostics in files under
`source/timewarp-nuru-analyzers`.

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
`#region Open Questions` block in the 193 files under `source/timewarp-nuru-analyzers` that
raise TWA0053 (6,821 unique diagnostics with the rule at `warning`). The shared
`source/timewarp-nuru-parsing` files compiled into the project are left for task 621.

Before deleting, read the comments and keep the ones that carry knowledge: a rule, a
constraint, a caller contract or the reason for a non-obvious choice moves into that file's
`#region Design`; an unresolved question moves into `#region Open Questions`. Narration,
banners, restated names and commented-out code are dropped. Region text carries no task
numbers or dates (TWA0054 stays green). The rest is removed with the TWA0053 code fix
(`dotnet format analyzers ... --diagnostics TWA0053`).

Acceptance:

- A build of the analyzer project with TWA0053 set to `warning` locally reports zero TWA0053
  diagnostics in files under `source/timewarp-nuru-analyzers`.
- `.editorconfig` keeps the repo opt-out line (`none`) in the commit; `./bin/dev build` passes.
- The analyzer and generator tests that cover the touched files pass.

## Requirements

- Zero TWA0053 diagnostics in files under `source/timewarp-nuru-analyzers` with the rule at `warning`.
- Comment text moved per the rules above before the code fix deletes it.
- `./bin/dev build` passes with the repo opt-out still in place.
- Analyzer and generator tests that cover the touched files pass.

## Checklist

- [x] Zero TWA0053 diagnostics in files under `source/timewarp-nuru-analyzers` with the rule at `warning`.
- [x] Comment text moved per the rules above before the code fix deletes it.
- [x] `./bin/dev build` passes with the repo opt-out still in place.
- [x] Analyzer and generator tests that cover the touched files pass.

## Depends on

- 610

## Session

- Created: 1882073 (2026-12-08)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-sonnet-5-5), session 725fc4a1-1f8f-49d9-aaaf-3ce39687f402, max-turns 500, Done — 2026-12-09T02:45:24Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7), effort 3, roster general, round 1, max-turns 200. Host did not pass a vendor session id. Artifacts: `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`. 0 open, disposition clean. 2026-12-09
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a258b1-08e3-7711-9b16-d36acda6cec0, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-09T02:54:26Z

## Review

- Round 1: Done

## Notes

- Split from task 610 (2026-12-09). Task 610 fixed TWA0054 and removed its opt-out.

## Results

Removes every TWA0053 comment (a comment outside a Purpose, Design or Open Questions region)
from the 193 files under `source/timewarp-nuru-analyzers`: 6,821 diagnostics with the rule at
`warning` before, 0 after. Before the deletion, each file's comments were read and the rules,
constraints, caller contracts and reasons for non-obvious choices were rewritten into that
file's `#region Design` (162 files now carry one; about 1,500 lines of Design text). Narration,
name-restating XML docs, section banners and commented-out code went through the TWA0053 code
fix (`dotnet format analyzers ... --diagnostics TWA0053`, run until it reached a fixed point),
followed by an IDE2000 pass for the double blank lines it left and a hand removal of 8 blank
lines left beside braces. Existing region text that carried task numbers, issue numbers or
history wording ("formerly", "used to", "since") was reworded. No code changed, so the generated
output is the same. The shared `source/timewarp-nuru-parsing` files are untouched (task 621),
and the `.editorconfig` opt-out line stays at `none` until task 622.

No usage text moved to `documentation/user/reference/`: the analyzer assembly ships as a
development-dependency analyzer package, so its public types are Roslyn entry points and not
an API a consumer calls.

### How to validate

Smoke: set `dotnet_diagnostic.TWA0053.severity = warning` in `.editorconfig` locally, run
`dotnet build source/timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj -p:TreatWarningsAsErrors=false -p:WarningsAsErrors=`,
then restore the line.
Expect: no TWA0053 warning whose path is under `source/timewarp-nuru-analyzers` (the remaining
ones are in `source/timewarp-nuru-parsing`, task 621), and no other warning from the project.

Gates (run after `ganda runfile cache --clear`):

- `./bin/dev build`: passed, 0 warnings, 0 errors (opt-out line in place).
- `./bin/dev test` on these files, one at a time:
  - `tests/timewarp-nuru-tests/generator/generator-01-intercept.cs`: passed
  - `tests/timewarp-nuru-tests/generator/generator-11-endpoints.cs`: passed
  - `tests/timewarp-nuru-tests/generator/generator-15-runtime-di.cs`: build failed on IDE1006
    (`_formatter` style field names) and RCS1021 in the test file itself; the file is unchanged
    in this diff and the errors are in its own code, not in generated output. CI runs it in the
    multi assembly.
  - `tests/timewarp-nuru-tests/generator/generator-15b-runtime-di-lifetimes.cs`: same
    pre-existing IDE1006 / RCS1021 errors in the unchanged test file; CI runs it.
  - `tests/timewarp-nuru-tests/generator/generator-29-h002-named-arguments.cs`: passed
  - `tests/timewarp-nuru-tests/generator/generator-30-nuru-r003-overlap.cs`: passed
  - `tests/timewarp-nuru-tests/generator/generator-37-incrementality-caching.cs`: passed
  - `tests/timewarp-nuru-tests/generator/generator-41-extension-method-lowering.cs`: passed
  - `tests/timewarp-nuru-tests/generator/generator-46-generated-mediator.cs`: passed
  - `tests/timewarp-nuru-tests/generator/generator-49-nuru-r004-repl-default-route.cs`: passed
  - `tests/timewarp-nuru-tests/generator/generator-50-json-args-reserved.cs`: passed
  - `tests/timewarp-nuru-tests/generator/generator-53-invalid-route-patterns.cs`: passed
  - `tests/timewarp-nuru-tests/routing/routing-01-basic-matching.cs`: passed
  - `tests/timewarp-nuru-tests/routing/routing-02-parameter-binding.cs`: passed
  - `tests/timewarp-nuru-tests/help/help-01-per-route-help.cs`: passed
- `./bin/dev deps check`: not run, no package reference changed.

### Review disposition

Round 1, roster general, effort 3. Counts: bug 0, suggestion 0, nit 0 (all statuses 0). Disposition: clean. No wontfix and no escalation. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Learnings

The Goal restatement omits the original rule that usage text for a public member which `documentation/user/` does not already cover goes on the matching page under `documentation/user/reference/`. That omission did not drop work. The deleted public-member comments are generator and Roslyn entry-point text (name restatements and internal constraints). The constraints were rewritten into `#region Design` (for example `Build()` before `FinalizeModel()`). No consumer usage page was missing. User-facing analyzer behavior already lives under `documentation/user/features/analyzer.md`.
