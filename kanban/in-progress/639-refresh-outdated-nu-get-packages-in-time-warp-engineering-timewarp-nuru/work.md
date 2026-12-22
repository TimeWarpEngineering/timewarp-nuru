# Work: 639 Refresh outdated NuGet packages

## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-nuru (filter TimeWarp*).
- TimeWarp.Builder 2.1.0-beta.2 -> 2.1.0-beta.3
- TimeWarp.Terminal 2.0.0-beta.8 -> 2.0.0-beta.9
- TimeWarp.Build.Tasks 2.0.1-beta.3 -> 2.0.1-beta.4 (dev-only)
- TimeWarp.SourceGenerators 1.0.0-beta.22 -> 1.0.0-beta.23 (dev-only)
- TimeWarp.Contracts 2.0.0-beta.38 -> 2.0.0-beta.40
- TimeWarp.Mediator 15.0.0-beta.12 -> 15.0.0-beta.13
- TimeWarp.Mediator.Generators 15.0.0-beta.12 -> 15.0.0-beta.13
- Bump the dev-only pins in this same task, so one release carries them.
- After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`; apply shipped code fixes with `ganda repo fix <ID>` and commit; hand-fix the rest (never name an id whose fix deletes text, e.g. TWA0053).
- Edit Directory.Packages.props in this repo only.
- Set <Version> in source/Directory.Build.props from 4.0.0-beta.27 to 4.0.0-beta.28 (-beta.N suffix).

## Review

- Round 1: Done

## Notes

- `./bin/dev build` after the bump failed only on TWA0023 (282 errors in the analyzers project alone, then more per project). TimeWarp.SourceGenerators 1.0.0-beta.23 now checks lambda parameters (its Design region: "Catch and lambda parameters are in").
- `ganda repo fix TWA0023 --dry-run --path source` reported `no code fix in the project's analyzer packages; 401 remain`, so every site is a hand fix. The repo-wide dry run (25 projects, 444 runfiles) did not finish inside 10 minutes and was stopped; the per-path run answered the code-fix question.
- The hand fix renamed each reported identifier to the camelCase type stem (`s => s.X` becomes `serviceDefinition => serviceDefinition.X`), with a syntax-only Roslyn script fed the build diagnostics (file, line, column, stem). It renames the lambda parameter and its references inside the lambda, skips member-access names, named arguments, initializer targets and crefs, and keeps anonymous-object member names (`new { s }` becomes `new { s = newName }`).
- Where the stem name is already declared in an enclosing scope (CS0136) or is a keyword (`string`), the rename takes an `each` prefix (`eachRouteDefinition`), about 90 sites. Two dev-cli sites were tuned by hand: `(leftGreenKeyEntry, rightGreenKeyEntry)` in green-key-manifest.cs and `loopCancellationToken` in verify-samples-command.cs.
- The multi-mode CI assembly (tests/ci-tests) sets `RunAnalyzersDuringBuild=false`, so TWA0023 reaches only the source projects, tools/dev-cli (warnings there), the standalone test files in tests/ci-standalone/run-standalone-tests.cs, and the samples. Each was compiled after the fix: 123 sample and standalone runfiles, `samples/endpoints/17-referenced-contracts` with its library, tests/devcli-consumer-check, tools/dev-cli/dev.cs, the benchmarks project, the delegates test app, and tests/ci-tests/run-ci-tests.cs. All build with no errors.
- No new diagnostic ids besides TWA0023 came from the bump.
- TimeWarp.Contracts 2.0.0-beta.40 depends on TimeWarp.Mediator 15.0.0-beta.13, the pin this task sets, so the two stay in step.

## Results

Bumps the TimeWarp packages (Builder 2.1.0-beta.3, Terminal 2.0.0-beta.9, Build.Tasks 2.0.1-beta.4, SourceGenerators 1.0.0-beta.23, Contracts 2.0.0-beta.40, Mediator and Mediator.Generators 15.0.0-beta.13) in Directory.Packages.props and sets the package version to 4.0.0-beta.28. SourceGenerators beta.23 extends TWA0023 (identifier must end with its type stem) to lambda parameters and ships no code fix, so this change renames about 500 lambda parameters across source, tools/dev-cli and the standalone generator/devcli tests to their type stem (for example `route => route.Name` becomes `routeDefinition => routeDefinition.Name`). Where the plain stem name was already in scope it uses an `each` prefix. The renames don't change behavior. `ganda repo audit --fix` also raised TimeWarp.Amuru and Amuru.Tools to 3.0.0-beta.17, TimeWarp.Terminal to 2.0.0-beta.10 and the TimeWarp.Nuru proof pin to 4.0.0-beta.27. The task 570 proof capture (`proof/capture.sh`) was rerun on beta.27: 8 PASS, 0 FAIL, output byte-identical, and its version notes now name beta.27.

### How to validate

Smoke: `./bin/dev build`, then `./bin/dev test` on the 46 edited test files (list: `git diff --name-only <merge-base>..HEAD -- tests`).
Expect: build succeeds with 0 warnings and 0 errors; 46 passed, 0 failed.

Gates run on this tree (after the audit bumps; the build and tests were run again on it):
- `./bin/dev build`: exit 0, 8 projects, 0 Warning(s), 0 Error(s).
- `./bin/dev test <46 files>` in one call: `dev test: 46 passed, 0 failed`. Files (all standalone runfiles listed in tests/ci-standalone/run-standalone-tests.cs):
  - PASS tests/timewarp-nuru-tests/auto/operation-endpoint-dispatch.cs
  - PASS tests/timewarp-nuru-tests/devcli/check-version-07-endpoint-fail-closed.cs
  - PASS tests/timewarp-nuru-tests/devcli/check-version-07b-endpoint-declared-feeds.cs
  - PASS tests/timewarp-nuru-tests/devcli/doctor-02-endpoint.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-17-local-function-config.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-20-parameterized-service-constructor.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-29-h002-named-arguments.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-30-nuru-r003-overlap.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-31-m7-param-mismatch.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-32-m9-unrelated-fluent.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-34-m8-ilistmanager-repeated.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-35-m8-idata-service.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-36-m8-typeconverter-fqn.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-37-incrementality-caching.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-38-h002-sole-identifier-body.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-39-keyword-param-identifiers.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-40-with-example-non-literal-command.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-42-extension-method-lowering-diagnostics.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-43-telemetry-options.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-44-referenced-type-arguments.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-45-constructor-default-literals.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-48-async-expression-body-emission.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-49-nuru-r004-repl-default-route.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-50-json-args-reserved.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-52-configuration-detection.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-53-invalid-route-patterns.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-54-h002-nested-lambda-parameter.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-55-missing-operation-handler.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-55b-missing-operation-handler-constructors.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-56-problem-renderer.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-59-referenced-operation-endpoints.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-60-json-context-referenced-endpoints.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-63-telemetry-without-logging-using.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-64-discover-endpoints-across-apps.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-65-check-updates-consumer-no-ivt.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-67-delegate-handler-service-resolution.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-68-add-logging-call-shapes.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-69-endpoint-constructor-logger-warning.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-72-run-async-not-intercepted-diagnostic.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-72b-run-async-not-intercepted-closures.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-73-nested-handler-factories.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-75-consumer-surface-no-ivt.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-76-converter-constraint-alias.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-79-binding-attribute-diagnostics.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-80-startup-work-omission.cs
  - PASS tests/timewarp-nuru-tests/generator/generator-81-raw-catchall-diagnostic.cs
- The source renames (analyzers, core, mcp, daemon, search, build) have no test file of their own; the 46 generator/devcli runfiles above exercise the generator, and CI runs the full multi-mode and standalone suites on the pull request.
- `ganda repo audit --fix`: first run 45 passed, 0 failed, 1 warning (`task-live-dead-end`: store read failed), and it raised Amuru, Amuru.Tools, Terminal and the Nuru proof pin (committed). Final run on the committed tree: 45 passed, 0 failed, 1 warning (same `task-live-dead-end` store-read warning), no further changes.
- Compile checks after the audit bumps (not gates, CI-equivalent): 66 sample runfiles plus samples/endpoints/17-referenced-contracts, tools/dev-cli/dev.cs (0 diagnostics), tests/ci-tests/run-ci-tests.cs and tests/devcli-consumer-check all exit 0.

### Review disposition

Round 1 (2026-12-22), effort 3, roster general, head `a0145badce913c3d5e18aaebd6938c4f7b97c652`. The implementer restatement matches the task. No findings. Disposition: clean. Counts: bug 0, suggestion 0, nit 0 (open 0, fixed 0, wontfix 0). Artifacts: `review/review-framework.md`; the host writes `review/round-1/` from this round.

## Checklist additions

- None.

## Refactor proposal

- TimeWarp.SourceGenerators could ship a TWA0023 code fix (rename to camelCase stem, prefix on scope conflict). This walk used a throwaway syntax-only script for about 500 sites; every consumer repo bumping to beta.23 hits the same wall.

## Spec corrections

- None.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 6eaf02bf-d293-443a-9a8f-c4953199111c, max-turns 500, Done — 2026-12-22T00:59:59Z
- Review oracle round 1: grok (xAI Grok 4.7), effort 3, axis general, clean, head a0145badce913c3d5e18aaebd6938c4f7b97c652 — 2026-12-22
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a29b43-9f7d-7511-8c73-929718366d08, max-turns 200, artifacts verdict.json — 2026-12-22T01:08:28Z
