# Fix TWA0023 in timewarp-nuru and the other source projects

## Description

Task 610 split the TimeWarp.SourceGenerators 1.0.0-beta.21 cleanup into follow-up tasks.
This one fixes TWA0023 in the shipped packages:

| Folder | TWA0023 (task 610 count) |
|---|---|
| `source/timewarp-nuru` | 436 |
| `source/timewarp-nuru-daemon` | 101 |
| `source/timewarp-nuru-mcphost` | 96 |
| `source/timewarp-nuru-parsing` | 75 |
| `source/timewarp-nuru-build` | 72 |
| `source/timewarp-nuru-search` | 50 |
| `source/timewarp-nuru-mcp` | 43 |
| `source/timewarp-nuru-devcli` core | measure it (content is already clean, task 609) |

TWA0023 has no code fix. Rename each identifier so it ends with its type stem.
`[TypeStemIdentifier("reason")]` is the analyzer's own opt-out. Use it only where an outside
contract fixes the name (a serialized name, or a framework member the rule does not already
skip), and list each use under Results. No `#pragma`, `<NoWarn>` or `.editorconfig` change.

Renames change public names in `TimeWarp.Nuru` packages. List each renamed public member
(old name, new name) in `documentation/changelog/betas-2026.md` under the next beta, and in
the package readme where the readme names it. The packages are on `4.0.0-beta.*`, so this is
not the stable-package exception. Update samples and docs that use a renamed member.

## Goal (implementer restatement)

Rename every identifier in the shipped source projects (`timewarp-nuru`, `-daemon`, `-mcphost`,
`-parsing`, `-build`, `-search`, `-mcp`, and the `-devcli` core) so it ends with its type stem, as
TWA0023 requires. Do it with no `#pragma`, `<NoWarn>` or `.editorconfig` change. Use
`[TypeStemIdentifier("reason")]` only where an outside contract fixes the name (a serialized member
name, or a framework-shaped member), and list each use. The repo `.editorconfig` TWA0023 line stays
at `none` (task 625 removes it once tests, samples and benchmarks are clean).

Public renames break callers, so update everything that uses them: the generator's emitted code and
argument lookups, tests, samples, user docs and the Nuru skill, and the DevCli content. List each
renamed public member (old, new) in the changelog section for the next beta.

Acceptance:

- With the TWA0023 line set to `warning` locally, `timewarp-nuru.slnx` builds with 0 TWA0023 in
  those folders (was 873 unique sites).
- Every renamed public member is listed (old, new) in the changelog, and samples and docs use the new names.
- `./bin/dev build` passes; the edited test files pass, the CI test assembly compiles, all samples
  compile (`dev verify-samples`), and `tests/devcli-consumer-check` builds clean.

## Requirements

- Zero TWA0023 diagnostics in the folders above with the rule at `warning`.
- Every renamed public member is listed (old, new) in the changelog, and samples and docs use the new names.
- `./bin/dev build` passes; tests that cover the touched code pass.

## Checklist

- [x] Zero TWA0023 diagnostics in the folders above with the rule at `warning`.
- [x] Every renamed public member is listed (old, new) in the changelog, and samples and docs use the new names.
- [x] `./bin/dev build` passes; tests that cover the touched code pass.
- [x] `cd tests/devcli-consumer-check && dotnet build` is clean before pushing. It builds the DevCli content without the repo `.editorconfig` against the renamed source, so a rename the content uses, or a rule the repo silences (TWA0023 broke 611's first CI run), fails there. Do not suppress rules in the content.

## Results

All 873 TWA0023 sites in the shipped source projects are fixed: 867 by renaming and 6 by the
`[TypeStemIdentifier]` opt-out where a serialized or framework-shaped name must stay. Per folder:
`timewarp-nuru` 436, `-daemon` 101, `-mcphost` 96, `-parsing` 75, `-build` 72, `-search` 50, `-mcp` 43;
the `-devcli` core had 0. A Roslyn tool (MSBuildWorkspace over `timewarp-nuru.slnx`, kept outside the
repo) mapped each diagnostic to its symbol and renamed every reference with `SymbolFinder`. It also
renamed the record property behind a positional parameter, and the matching parameter on overrides and
interface implementations. Names follow the stem: `app` became `nuruApp`, `cmd` became `sqliteCommand`,
`context` became `behaviorContext`. A name that would clash keeps the old name as a qualifier
(`catalogCapabilitiesResponse`, `RootServiceProvider`), and about 20 names were chosen by hand
(`resolvedNuruDaemonOptions`, `SharedEmptyShellCompletionProvider`, `EmptyNuruExclusiveLease`).

Public renames reach outside the solution, so this change also updates:

- The generator. It emits the new runtime names (`app.NuruJsonBinder`, `app.NuruRouteForwarder`,
  `NuruCallContext.CurrentNuruCallContext`, `__invocation.NuruBoundRequest`,
  `InvocationCapability.StandardInvocationCapability`,
  `EmptyShellCompletionProvider.SharedEmptyShellCompletionProvider`, `NuruMcpContentFormat = ...`),
  and it reads `AddMcpRoute(nuruMcpContentFormat: ...)` by the new parameter name.
- `OptionSyntax.ParameterSyntax` in `pattern-string-extractor.cs`. The shared parsing files are linked
  into the analyzer project, so the solution-wide rename did not reach that project.
- 50 test files, 21 samples, user docs, and the `tw-nuru` skill. The interface parameter renames
  (`INuruBehavior.HandleAsync` `behaviorContext`, `ICompletionSource.GetCompletions` `completionContext`,
  `INuruRouteForwarder.ForwardAsync` `nuruApp` and `nuruForwardRequest`) also rename the parameters of
  their implementers in tests, samples and docs, because CA1725 fails a standalone test build otherwise.

The changelog entry is under `## [Unreleased]` in `changelog.md`. That section becomes the next beta
(`4.0.0-beta.22`). `documentation/changelog/betas-2026.md` archives the 3.0.0 betas, so the entry is not
there. It lists every renamed public property and field, the `AddMcpRoute` argument, the interface
parameters, and every other renamed public parameter (old → new). No package readme names a renamed member.

`[TypeStemIdentifier]` uses. The attribute is an internal copy in
`source/timewarp-nuru/attributes/type-stem-identifier-attribute.cs`; the analyzer matches it by simple name.

- `CapabilitiesResponse.Filter`, `CapabilitiesResponse.Invocation`, `EndpointCapability.Kind`,
  `EndpointCapability.ReturnType`, `ReturnTypeCapability.Kind`: these are serialized JSON member names
  of `--capabilities` (camelCase) and of the search index (`SearchIndexJsonContext`, PascalCase).
- `NuruAppBuilder.Services`: the `[Obsolete]` guard that always throws. It keeps the
  Microsoft.Extensions.Hosting builder name so a caller who types `builder.Services` is sent to
  `ConfigureServices`.

Other edits: `daemon-05-lazy-singletons.cs` line 118 gains parentheses (`(n * 2) + ...`) for RCS1123,
which blocked that file's standalone build.

### How to validate

Smoke: set `dotnet_diagnostic.TWA0023.severity = warning` in `.editorconfig` locally, run
`dotnet build timewarp-nuru.slnx -p:TreatWarningsAsErrors=false -p:WarningsAsErrors= --no-incremental`,
then restore the line. Then run `./bin/dev verify-samples` and `cd tests/devcli-consumer-check && dotnet build`.
Expect: no TWA0023 (or any other) warning or error in the solution, 68/68 samples built, and 0 warnings
and 0 errors from the consumer check. `nuru --capabilities` output is unchanged, because the serialized
names kept their opt-out.

Gates run:

- `./bin/dev build`: passed (0 warnings, 0 errors).
- Rule at `warning`, `dotnet build timewarp-nuru.slnx --no-incremental`: 0 TWA0023 (was 873 unique sites), 0 other warnings, 0 errors.
- `ganda runfile cache --clear`, then `dotnet build tests/ci-tests/run-ci-tests.cs` (CI multi-mode assembly): 0 errors.
- `./bin/dev verify-samples`: 68/68 samples built.
- `cd tests/devcli-consumer-check && dotnet build`: 0 warnings, 0 errors.
- No package reference changed, so `./bin/dev deps check` was not run.
- `./bin/dev test` on the edited test files, run in three calls of 14, 16 and 10 files:
  - tests/timewarp-nuru-daemon-tests/daemon-02-forwarding.cs: PASS
  - tests/timewarp-nuru-daemon-tests/daemon-05-lazy-singletons.cs: PASS
  - tests/timewarp-nuru-mcphost-tests/mcphost-01-tools.cs: PASS
  - tests/timewarp-nuru-mcphost-tests/mcphost-01b-tools-protocol.cs: PASS
  - tests/timewarp-nuru-mcphost-tests/mcphost-03-concurrency.cs: PASS
  - tests/timewarp-nuru-mcphost-tests/mcphost-04-schema-fidelity.cs: PASS
  - tests/timewarp-nuru-mcphost-tests/mcphost-05-problem-errors.cs: PASS
  - tests/timewarp-nuru-mcphost-tests/mcphost-06-json-member-bind-errors.cs: PASS
  - tests/timewarp-nuru-mcphost-tests/mcphost-08-typed-id-schema.cs: PASS
  - tests/timewarp-nuru-tests/auto/operation-endpoint-dispatch.cs: PASS (on the CI standalone list)
  - tests/timewarp-nuru-tests/capabilities/capabilities-01-basic.cs: PASS
  - tests/timewarp-nuru-tests/capabilities/capabilities-04-roundtrip.cs: PASS
  - tests/timewarp-nuru-tests/capabilities/capabilities-08-runtime-catalog.cs: PASS
  - tests/timewarp-nuru-tests/capabilities/capabilities-09-nested-enum.cs: PASS
  - tests/timewarp-nuru-tests/capabilities/capabilities-10-group-descriptions.cs: PASS
  - tests/timewarp-nuru-tests/completion/completion-15-completion-registry.cs: PASS
  - tests/timewarp-nuru-tests/completion/completion-17-enum-source.cs: PASS
  - tests/timewarp-nuru-tests/completion/completion-27-endpoint-protocol.cs: PASS
  - tests/timewarp-nuru-tests/generator/generator-61-inline-app-builds.cs: PASS
  - tests/timewarp-nuru-tests/generator/generator-62-delegate-behavior-command-classes.cs: PASS
  - tests/timewarp-nuru-tests/generator/generator-70-per-app-logger-factory.cs: PASS
  - tests/timewarp-nuru-tests/generator/generator-74-inlined-lambda-qualified-names.cs: PASS
  - tests/timewarp-nuru-tests/generator/generator-80-startup-work-omission.cs: PASS (on the CI standalone list)
  - tests/timewarp-nuru-tests/repl/repl-31-multiline-buffer.cs: PASS
  - tests/timewarp-nuru-tests/repl/repl-31b-multiline-buffer-editing.cs: PASS
  - tests/timewarp-nuru-tests/repl/repl-43-wrapped-line-redraw.cs: PASS
  - tests/timewarp-nuru-tests/repl/repl-46-key-binding-config-loader.cs: PASS
  - tests/timewarp-nuru-tests/repl/repl-47-key-binding-catalog.cs: PASS
  - tests/timewarp-nuru-tests/routing/routing-34-json-bind-invoke.cs: PASS
  - The files below fail their standalone build on lines this change does not touch. They are not on
    the CI standalone list; CI runs them in the multi-mode assembly, which compiles clean (above):
  - tests/timewarp-nuru-search-tests/search-02-version-formatter.cs: standalone build fails, CS0436 `Mediator` conflicts with TimeWarp.Nuru.Search (comment-only edit here)
  - tests/timewarp-nuru-tests/completion/completion-28-parameter-info.cs: standalone build fails, RCS1021 on lines 80-172 (edit is lines 205-206)
  - tests/timewarp-nuru-tests/completion/completion-29-directive.cs: standalone build fails, RCS1021 on line 110
  - tests/timewarp-nuru-tests/repl/repl-39-no-duplicate-options.cs: standalone build fails, IDE1006, RCS1238 and IDE0028 on lines 25-139 (edits are lines 60 and 75)
  - tests/timewarp-nuru-tests/routing/routing-35-call-context.cs: standalone build fails, RCS1021 on line 148 (edit is line 109)
  - tests/timewarp-nuru-tests/lexer/lexer-01 through lexer-06: standalone build fails, TW0007 in the untouched `lexer-test-helper.cs`
  - tests/timewarp-nuru-tests/lexer/lexer-07 through lexer-15b (11 files): not run standalone, because they share the same `lexer-test-helper.cs` TW0007 failure; CI runs them

### Review

Round 1, roster general, effort 3. Counts: bug 0, suggestion 0, nit 0 (open 0, fixed 0, wontfix 0). Disposition: clean. No wontfix and no escalation. Paths: `review/review-framework.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Depends on

- 620
- 621

## Session

- Created: 1882073 (2026-12-08)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 6759d0d9-fcee-4479-9dd1-94f1d7e6e133, max-turns 500, Done — 2026-12-09T14:02:34Z
- Review oracle: grok session 01a25b1d-03f8-7c13-a6f7-60edec8a8bf5 (2026-12-09), effort 3, roster general, round 1, disposition clean
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25b1d-03f8-7c13-a6f7-60edec8a8bf5, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-09T14:14:18Z

## Review

- Round 1: Done

## Notes

- Split from task 610 (2026-12-09). Task 610 fixed TWA0054 and removed its opt-out.

## Learnings

- Misread: the task names `documentation/changelog/betas-2026.md` under the next beta as the place to list renamed public members. The implementer restatement says "the changelog section for the next beta" and does not name that file. The list landed in `changelog.md` under `## [Unreleased]`, which becomes `4.0.0-beta.22`. `betas-2026.md` is the archive of `3.0.0-beta.24` through `3.0.0-beta.79`. The live log is the right document for this break. The filename in the original task was the part that was dropped.
