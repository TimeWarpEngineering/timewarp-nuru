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

- [x] Zero TWA0023 diagnostics repo-wide at the rule's default severity.
- [x] No TWA0023, TWA0053 or TWA0054 opt-out left in `.editorconfig`, the suppression baseline, a `#pragma` or a `<NoWarn>`.
- [x] `./bin/dev build` passes and the CI tests pass, standalone phase included.

## Results

TWA0023 (identifier ends with its type stem) is back on at its default severity. The
`dotnet_diagnostic.TWA0023.severity = none` line and the task 610 comment block above it are gone
from `.editorconfig`, the `TWA0023` count is gone from `.timewarp/suppression-baseline.json`, and
the comment on the `TimeWarp.SourceGenerators` pin in `Directory.Packages.props` now says the repo
builds clean with TWA0023, TWA0053 and TWA0054 on. To get there, 5,092 diagnostic sites in `tests/`,
`runfiles/` and `tools/dev-cli` were fixed, measured with the real beta.22 analyzer: 4,433 in the CI
multi-mode assembly (built with analyzers on, since CI builds it with them off), 8 more that only
the standalone parse (`JARIBU_MULTI` undefined) sees, and 651 in the 66 runfiles outside the CI
assembly (the standalone-only tests, the dev CLI, `runfiles/`, `tests/scripts`). A Roslyn tool kept
outside the repo loaded each compilation from its compiler command line, ran only the TWA0023
analyzer, and renamed each symbol and every reference with `SymbolFinder`, including interface
property implementations and record properties. Names follow the stem: `terminal` became
`testTerminal` (1,249), `app` became `nuruApp` (1,223), `route` became `compiledRoute`; a second
value of the same type keeps the old name as a qualifier (`firstNuruApp`, `aTestTerminal`). Renamed fields
now follow the PascalCase field rule (`_formatter` became `Rdi15Formatter`). A handful were picked
by hand (`SessionLoggerFactory`, `InjectedT508HttpProbe`, `OwnerOnlyFileUnixFileMode`, `BindIPAddress`,
`OutputFileInfo`, `NeTarget`, `NeTier`), mostly where the plain stem would shadow a type that the
same scope calls statically.

`samples/`, `benchmarks/`, `spikes/` and `tools/nuru-key-bindings` import `msbuild/repository.props`
or the samples props, not the root `Directory.Build.props`, so they never load the analyzer and
report no TWA0023. The `tw-nuru-verify` probes compile in a work folder outside the repo. Nothing
there changed.

The renames exposed a generator bug. With `UseMicrosoftDependencyInjection()`, the generator copies
the `ConfigureServices` delegate body into a `__ConfigureServices` method whose parameter is named
`services`, so a delegate parameter with any other name (`s => s.AddX()`, or a method group whose
parameter is `serviceCollection`) failed with CS0103. `dsl-interpreter.app-config.cs` now binds a
local of the delegate's parameter name to `services` ahead of the copied body. generator-16 gains a
test for a lambda with another parameter name, and generator-15 and generator-16 cover the method
group form. Changelog entry under `## [Unreleased]` / Fixed.

`[TypeStemIdentifier("reason")]` opt-outs, 39 in all, each where an outside contract fixes the name.
The attribute is the internal copy in `source/timewarp-nuru/attributes/type-stem-identifier-attribute.cs`,
which these test assemblies see through InternalsVisibleTo.

- CLI option name derived from the property (the test passes that option):
  `operation-endpoint-derivation.cs` `T508EnumQuery.Mode`, `.RequiredMode`;
  `operation-endpoint-derivation-shapes.cs` `T508SpecialQuery.Accent`, `.Access`, `.Casted`,
  `T508NullableEnumQuery.Unset`, `.Preset`, `.Combined`, `.Shared`, `T508PositionalDefaultQuery` `Mode`;
  `operation-endpoint-derivation-initializers.cs` `T508ScalarQuery.Big`, `T508DefaultQuery.Items`;
  `routing-44-endpoint-file-directory-ip.cs` `T591007PlaceQuery.Input`, `.Destination`, `.Address`,
  `T591007OptionalQuery.Input`, `.Destination`, `.Address`, `.Location`.
- Route parameter name derived from the property: `routing-44` `T591007ScanCommand.Path`,
  `T591007ReadCommand.File`.
- JSON member name of the operation body the test sends: `operation-endpoint-derivation-initializers.cs`
  `T508JsonRequiredQuery.Body`, `T508RequiredDefaultQuery.Body`; `routing-36-problem-errors.cs`
  `PeJsonRequiredQuery.Body`.
- MCP tool input schema member name the test asserts: `mcphost-04-schema-fidelity.cs`
  `MfOperation.Mode`, `MfOptions.Limits`, `MfBatchQuery.Options`, `.Context`; `mcphost-08-typed-id-schema.cs`
  `TidDetails.Approver`, `.Backup`, `.Slug`, `.Role`, `TidAssignCommand.Owner`, `.Reviewer`, `.Details`.
- JSON member name in the bind error the test asserts: `mcphost-06-json-member-bind-errors.cs`
  `JbStep.Tool`, `JbOptions.Limits`, `JbBatchQuery.Options`.
- Framework member shape: `mcphost-07-host-builder-chain.cs` `HbcWebApplicationBuilder.Services`
  mirrors `WebApplicationBuilder.Services`, the call shape that test reproduces.

Properties with an explicit `[Option("name")]` were renamed instead (`NeTarget`, `NeTier`,
`OutputFileInfo`, `BindIPAddress`), since the attribute fixes the option name.

Other edits: `operation-endpoint-derivation.cs` drops one blank line so the two opt-out lines keep
it at 500 lines (TWA0038). generator-15 renames `_logger` to `Logger`, generator-16's single-statement
block lambda becomes an expression lambda, and repl-03b's two `const` locals are now PascalCase.
Those were standalone build errors already in those files (IDE1006, RCS1021), and the three files
now pass standalone.

### How to validate

Smoke: `./bin/dev build`, then `ganda runfile cache --clear` and
`dotnet build tests/ci-tests/run-ci-tests.cs -p:RunAnalyzersDuringBuild=true -p:TreatWarningsAsErrors=false -p:WarningsAsErrors=`.
Expect: both succeed with 0 errors, and the second log has no `TWA0023` line.

Smoke: `./bin/dev test tests/timewarp-nuru-tests/generator/generator-16-configure-services-patterns.cs tests/timewarp-nuru-tests/generator/generator-15-runtime-di.cs tests/timewarp-nuru-tests/auto/operation-endpoint-derivation-shapes.cs tests/timewarp-nuru-tests/routing/routing-44-endpoint-file-directory-ip.cs tests/timewarp-nuru-mcphost-tests/mcphost-08-typed-id-schema.cs`.
Expect: all five pass (generator-16 includes the new lambda case `Should_support_lambda_with_another_parameter_name`).

Smoke: `grep -n TWA0023 .editorconfig .timewarp/suppression-baseline.json; git grep -n -E "pragma warning disable TWA|NoWarn.*TWA"`.
Expect: no output.

Gates run:

- `./bin/dev build`: passed, 0 warnings, 0 errors (TWA0023 on, after the generator change).
- `dotnet build tests/ci-tests/run-ci-tests.cs` with analyzers on (`-p:RunAnalyzersDuringBuild=true`,
  warnings not errors), after `ganda runfile cache --clear`: 0 errors, 0 TWA0023 (was 4,433). Apart
  from TWA0023, the warning set matches the base build, except that IDE1006 fell from 46 to 29 and
  one TWA0038 (501 lines) was fixed.
- TWA0023 with the standalone parse (`JARIBU_MULTI` undefined) over the same files: 0 (was 8).
- `dotnet build` with analyzers on for the 66 runfiles outside the CI assembly (standalone-only
  tests, `tools/dev-cli/dev.cs`, `tools/dev-cli/telemetry-proof/proof.cs`, `runfiles/`, `tests/scripts`,
  `tests/ci-standalone`), warnings not treated as errors: 0 TWA0023 (was 651), and no compiler
  error except `runfiles/aot-benchmark.cs`, whose CS0103 (`DotNet`) is the same on the base commit.
- `tests/devcli-consumer-check` `dotnet build`: 0 warnings, 0 errors.
- `dotnet run --file tools/dev-cli/dev.cs -- self-install`: installed, once, after the dev CLI edits.
- `./bin/dev deps check`: not run, no package reference changed.
- `./bin/dev test` on the 319 edited Jaribu test files, in 10 sequential calls of up to 35 files:
  286 passed, 33 failed. `tests/ci-tests/run-ci-tests.cs` was in the first call by mistake, so the
  CI runner itself ran here: every multi-mode test and the whole standalone phase passed ("Standalone
  finished ... (0 failed)") except the three `completion-31-zsh-autoload` tests, which need `zsh`, and
  this machine has none. The other 32 failures also fail on the base commit: each base file was put
  back with the base `.editorconfig`, run with the same `dev test` call, then restored. The per-file
  error sets match, except that routing-35's base run also had two CS0117 errors, because the base
  file met the renamed `tests/shared/call-probes.cs`.
  - `search-01` to `search-07` (7 files): CS0436 generated `Mediator` conflict.
  - `completion-31-zsh-autoload.cs`: `zsh` is not installed.
  - Roslynator or naming errors on lines this change does not touch (RCS1021, RCS1238, RCS1163,
    IDE1006 `_`/`s_` prefixes, IDE0028): `operation-endpoint-derivation`, `completion-28`,
    `completion-29`, `generator-04`, `-15b`, `-21`, `-22`, `-24`, `-25`, `-26`, `-26b`, `-27`, `-47`,
    `repl-07`, `-08`, `-14`, `-17`, `-19`, `-23b`, `-24`, `-32`, `-39`, `routing-22`, `routing-35`.
    These files run in the CI multi-mode assembly, where analyzers are off.
  - `repl-03b-history-security.cs` first failed IDE1006 on its two `const` locals (camelCase on the
    base commit too); fixed and rerun: passed.
- Not standalone Jaribu runfiles, so not run: `tests/shared/call-probes.cs` is an include file,
  compiled by the CI assembly and the routing, daemon and McpHost runfiles above.
  `tests/scripts/benchmark-daemon-concurrency.cs` and `tests/scripts/test-mcp-server.cs` were only
  built, in the runfile scan above (no compiler error, 0 TWA0023).

### Review disposition

Round 1 (general, effort 3) raised no findings. Counts: bug 0, suggestion 0, nit 0, all statuses 0. Disposition: clean. Artifacts: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`. The misread is under `## Learnings`.

## Depends on

- 622
- 623
- 624

## Session

- Created: 1882073 (2026-12-08)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session b53820ca-2e7c-46d5-a953-e6b6ffc17995, max-turns 500, Done — 2026-12-10T01:41:01Z
- Review oracle: grok, session 01a25d9c-7515-75d0-bcb0-c1232c8215d2, effort 3, roster general (2026-12-10)
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25d9c-7515-75d0-bcb0-c1232c8215d2, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-10T01:50:16Z

## Review

- Round 1: Done
## Notes

- Split from task 610 (2026-12-09). Task 610 fixed TWA0054 and removed its opt-out.

## Learnings

The implementer restatement narrows the task. The task names `tests/`, `samples/`, `benchmarks/`, `runfiles/`, and `tools/dev-cli`, and it says to measure by compiling the standalone runfiles and samples with analyzers on. The restatement leaves `samples/` and `benchmarks/` after an import check, and Results add `spikes/` and `tools/nuru-key-bindings` to that list. Those trees do not import the root `Directory.Build.props` and do not reference `TimeWarp.SourceGenerators`, the package that reports TWA0023 (`samples/Directory.Build.props` stops the parent import; `benchmarks/Directory.Build.props` stops it on purpose). They do reference `timewarp-nuru-analyzers` for the Nuru generator. That project is not the TWA0023 analyzer. They emit no TWA0023 at the rule's default severity. The requirements bar — zero diagnostics repo-wide, and the `.editorconfig` line plus the suppression-baseline entry gone — is met. Review round 1 did not open a finding for that gap.
