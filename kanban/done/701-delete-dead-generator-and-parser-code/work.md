## Session

- Implementation under ganda task work 701, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T11:04:04Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 4a6ef8f3-acf1-4fca-80bd-f7089820cb54, max-turns 200, artifacts verdict.json — 2026-12-27T11:06:29Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T11:11:11Z

## Goal (implementer restatement)

Delete dead generator and parser code.

- RR-extract-13: Confirm first from the list in challenge/drift-1/rr-extract-13.md. Delete dead code from earlier designs. Keep AnalyzableMethods and IsServiceTypeRegistered.
- RR-gen-model-06: Let RunAsyncLocator accept both names, and compare each call with the sites of its own method so NURU_I001 covers RunReplAsync.
- RR-gen-model-07: Search for each locator. Delete the 22 unused locators and the three unused Extract methods in the live ones.
- RR-parsing-15: Delete dead and duplicate code in the parser and validators. Raise NURU_P002 where a closing brace is missing, and delete NURU_P003 and the unused log messages.
- Write one closure check that takes AnonymousFunctionExpressionSyntax.
- Check each place against the review snapshot, drop unconfirmed parts and stop before a release.

## Checklist additions

- M1. Keep NURU_P006 for unexpected tokens before a closing brace and test missing braces before another parameter.
- M2. Remove ServiceExtractionResult.Merge and its design note.
- M3. Document the diagnostic changes and public removals in Unreleased.
- M4. Correct the locator tree in the architecture presentation.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
## Notes

- Fixed round 1 M1–M4. Confirmed no Merge callers in source, tests, tools or benchmarks. Updated both presentation trees that still listed deleted locators and documented the upgrade impact in Unreleased.
- The first parser test run flagged TWA0023 and CA1826. Named the lambda parameter parseError and indexed the error list directly.

- Checked each locator by class name in source, tests, tools and benchmarks. Only AddConfigurationLocator, BuildLocator, CreateBuilderLocator, ReferencedEndpointLocator and RunAsyncLocator had callers. The last three unused Extract methods were on BuildLocator, CreateBuilderLocator and RunAsyncLocator.
- Checked the RR-extract-13 challenge list. The generator and build task use ExtractFromBuildCall. Kept Interpret, InterpretTopLevelStatements, AnalyzableMethods, IsServiceTypeRegistered, the symbol-based property default reader, WithAlias and single-item WithImplements. ExtractTypeOfArgument and ExtractServiceTypes were already absent. ValidationContext.Literals was also gone.
- Removed 32 unused logging definitions and preserved all six in use. The public InvalidOptionFormatError and CompiledRoute.RepeatedOptions removals can affect callers outside this repository.
- The first build flagged TWA0023 on two loop variables and CA1823 on the route attribute constant left by the deleted extractor. Renamed the variables and removed the unused constant.

## Results

NURU_I001 now identifies untraced RunReplAsync calls and matches traced sites by method. NURU_I002 remains specific to RunAsync. A missing parameter closing brace raises NURU_P002 with the affected span. Balanced parameters with extra tokens retain NURU_P006 at the unexpected token. Removed NURU_P003, 22 unused locators, obsolete extraction paths and unused parser code. Lambdas and anonymous methods now share one closure check.

### Review disposition

Clean after 2 rounds with the general reviewer (effort 3, then 2). M1 (bug), M2 and M3 (suggestions) and M4 (nit) are fixed. No finding is open or wontfix. See `review/review-framework.md` and `review/round-2/merged.md`.

### How to validate

Smoke `greet {first name}`. Expect NURU_P006 on `name` at position 13 and no NURU_P002. Expect NURU_P002 on `{env` in both `deploy {env {tag}` and `deploy {env --force`.

#### Round 1 fixes

- `./bin/dev build` passed with zero warnings and zero errors.
- `./bin/dev test tests/timewarp-nuru-tests/parser/parser-12-error-reporting.cs tests/timewarp-nuru-tests/generator/generator-72b-run-async-not-intercepted-closures.cs` ran sequentially.
  - `parser-12-error-reporting.cs` passed all 32 tests on retry with `./bin/dev test tests/timewarp-nuru-tests/parser/parser-12-error-reporting.cs` after the analyzer fixes.
  - `generator-72b-run-async-not-intercepted-closures.cs` passed all 10 tests.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable live task store and 103 unmatched written paths.

#### Initial implementation

Smoke the generator with both entry points on a built app and a conditional RunReplAsync call on a parameter. Expect one NURU_I001 on the parameter call. Check captured locals in lambda and delegate handlers for NURU_H002. Parse `deploy {env` and expect UnbalancedBracesError at position 7 with length 4. Expect NURU_P002 and no generated route for an unterminated parameter.

- `./bin/dev build` passed with zero warnings and zero errors.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-{38,53,72}-*.cs tests/timewarp-nuru-tests/parser/parser-12-error-reporting.cs` passed all four files sequentially.
  - `generator-38-h002-sole-identifier-body.cs` passed 3 tests.
  - `generator-53-invalid-route-patterns.cs` passed 7 tests.
  - `generator-72-run-async-not-intercepted-diagnostic.cs` passed 9 tests.
  - `parser-12-error-reporting.cs` passed 30 tests.
- `ganda repo audit --fix` passed 47 checks with no failures. Three notices covered task 695 in another worktree, an unreadable live task store and 103 unmatched written paths.
