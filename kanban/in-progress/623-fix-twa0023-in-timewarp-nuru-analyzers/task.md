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

## Goal (implementer restatement)

Rename every identifier in `source/timewarp-nuru-analyzers` (not the shared parsing files,
which task 624 owns) so it ends with its type stem, as TWA0023 requires. Do it without
`#pragma`, `<NoWarn>` or an `.editorconfig` change, and use `[TypeStemIdentifier]` only where
an outside contract fixes a name. The repo `.editorconfig` opt-out line stays (task 625 removes it).

Acceptance:

- With the TWA0023 line set to `warning` locally, the analyzers project build reports 0
  TWA0023 in files under `source/timewarp-nuru-analyzers` (was 2,552).
- The generator emits the same code for the CI test assembly and the solution projects as
  before the renames, or each difference is listed here.
- Code outside the folder that uses the renamed members still compiles (it is updated, not
  renamed for its own TWA0023).
- `./bin/dev build` passes, and the generator test files that host the analyzer pass.

## Checklist

- [x] Zero TWA0023 diagnostics in files under `source/timewarp-nuru-analyzers` with the rule at `warning`.
- [x] Generated code a consumer compiles is unchanged, or each change is listed under Results.
- [x] `./bin/dev build` passes; analyzer and generator tests pass.

## Depends on

- 619

## Session

- Created: 1882073 (2026-12-08)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ff13ecf0-ce99-46f4-8610-693211e083c5, max-turns 500, Done — 2026-12-09T11:58:38Z
- Reviewer: grok session 01a25aab-88c2-7230-bebe-d20b4ea1ef82 (2026-12-09). Round 1, effort 3, roster general. Open finding M1. Artifacts: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25aab-88c2-7230-bebe-d20b4ea1ef82, max-turns 200, artifacts general.md, merged.md — 2026-12-09T12:07:23Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session dff11b0b-bebc-4249-896f-85305c417f35, max-turns 500, Done — 2026-12-09T12:09:28Z
- Reviewer: grok (grok-4.7), round 2, effort 1, roster general (2026-12-09). Artifacts: `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Review

- Round 1: M1 (suggestion) fixed in fix pass 2.
- Round 2: Done
## Notes

- Split from task 610 (2026-12-09). Task 610 fixed TWA0054 and removed its opt-out.

## Results

All 2,552 TWA0023 diagnostics in `source/timewarp-nuru-analyzers` are fixed by renaming,
with nothing suppressed and no `[TypeStemIdentifier]` opt-out. The renames cover 1,376 locals,
1,021 method and lambda parameters, 73 record positional parameters (and their properties),
71 fields (51 of them `DiagnosticDescriptors` fields, now ending in `DiagnosticDescriptor`)
and 11 properties. A Roslyn runfile (MSBuildWorkspace, kept outside the repo) mapped each
diagnostic to its symbol and picked the name: the type stem when the old name was part of
it (`route` to `routeDefinition`, `sb` to `stringBuilder`, `invocation` to
`invocationExpressionSyntax`), otherwise the old name as a qualifier in front of the stem
(`classSymbol` to `classNamedTypeSymbol`, `Routes` to `RoutesEquatableArray`). It renamed
every reference with `SymbolFinder`, also renamed the matching parameter on overrides and
implementations, and fell back to a qualified name when the plain one was already used in
the member or type. Seven doubled fallback names (such as `serviceServiceDefinition`) were
shortened by hand where the scopes were siblings, and two left-over
names chosen by hand (`readyServiceDefinition`, `handledRequestNamedTypeSymbol`).
`source/timewarp-nuru-build/GenerateNuruJsonContextTask.Extraction.cs` reads the analyzer
models as a library, so its 13 member references were updated to the new names (its own
TWA0023 sites stay for task 624). The `.editorconfig` TWA0023 line is unchanged at `none`.

Generated code: the Nuru generator output for the CI test assembly (`run-ci-tests.cs`) and the
solution projects under `artifacts/generated` is identical before and after, apart from the
`alias_skip_{route}_{hash}` goto labels. Those labels use `string.GetHashCode`
(`route-matcher-emitter.alias-match.cs`), which .NET randomizes per process, so they
change between any two builds, even with no code change. That nondeterminism was already
there and is not part of this change. No consumer-visible name changed, so no release note is needed.

### How to validate

Smoke: set `dotnet_diagnostic.TWA0023.severity = warning` in `.editorconfig` locally, run
`dotnet build source/timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj -p:TreatWarningsAsErrors=false -p:WarningsAsErrors=`,
then restore the line.
Expect: no TWA0023 (or any other) warning or error in a file under
`source/timewarp-nuru-analyzers`. The remaining TWA0023 hits are in the shared
`source/timewarp-nuru-parsing` files (task 624).

Gates run:

- `./bin/dev build`: passed (0 errors), after the renames and the `timewarp-nuru-build` update.
- Rule at `warning`, analyzers project build: 0 TWA0023 under `source/timewarp-nuru-analyzers` (was 2,552), 0 errors.
- `dotnet build tests/ci-tests/run-ci-tests.cs` before and after, `diff -r` of `artifacts/generated`: identical once the `alias_skip` hash labels are normalized.
- `./bin/dev test` on the 43 generator test files that reference the analyzer project
  (`tests/timewarp-nuru-tests/generator/generator-28` through `generator-81`, each run alone): 43 passed, 0 failed.
- No test file was edited; the CI multi-mode run (full `./bin/dev test`) is left to CI.
- No package reference changed, so `./bin/dev deps check` was not run.

Fix pass 2 (review round 1, M1): the Design regions of `handler-definition.cs`, `app-model.cs`,
`route-definition.cs`, `service-definition.cs`, `service-resolver-emitter.cs`, `generator-model.cs`,
`delegate-signature.cs`, `enum-info.cs`, `help-model.cs`, `repl-model.cs` and
`service-extraction-result.cs` now backtick the renamed members. Comments only.

- `./bin/dev build`: passed (0 warnings, 0 errors).
- No test file covers comment text; no test was rerun for this pass.

### Review disposition

Rounds: 2. Roster: general. Round 1 effort 3 (19008 lines, turn cap 200). Round 2 effort 1 (158-line delta, turn cap 80).

Final counts from `review/round-2/merged.md`: suggestion 1 fixed (M1); bug 0; nit 0; open 0; wontfix 0.

Disposition: clean (`review/disposition.md`). No wontfix. No escalation. The implementer restatement matches the original task. No misread.

Paths: `review/review-framework.md`, `review/round-1/`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.
