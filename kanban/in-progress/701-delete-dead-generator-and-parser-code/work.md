## Session

- Implementation under ganda task work 701, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T11:04:04Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 4a6ef8f3-acf1-4fca-80bd-f7089820cb54, max-turns 200, artifacts verdict.json — 2026-12-27T11:06:29Z

## Goal (implementer restatement)

Delete dead generator and parser code.

- RR-extract-13: Confirm first from the list in challenge/drift-1/rr-extract-13.md. Delete dead code from earlier designs. Keep AnalyzableMethods and IsServiceTypeRegistered.
- RR-gen-model-06: Let RunAsyncLocator accept both names, and compare each call with the sites of its own method so NURU_I001 covers RunReplAsync.
- RR-gen-model-07: Search for each locator. Delete the 22 unused locators and the three unused Extract methods in the live ones.
- RR-parsing-15: Delete dead and duplicate code in the parser and validators. Raise NURU_P002 where a closing brace is missing, and delete NURU_P003 and the unused log messages.
- Write one closure check that takes AnonymousFunctionExpressionSyntax.
- Check each place against the review snapshot, drop unconfirmed parts and stop before a release.

## Review

- Round 1: Blocked — open M1, M2, M3, M4

## Notes

- Checked each locator by class name in source, tests, tools and benchmarks. Only AddConfigurationLocator, BuildLocator, CreateBuilderLocator, ReferencedEndpointLocator and RunAsyncLocator had callers. The last three unused Extract methods were on BuildLocator, CreateBuilderLocator and RunAsyncLocator.
- Checked the RR-extract-13 challenge list. The generator and build task use ExtractFromBuildCall. Kept Interpret, InterpretTopLevelStatements, AnalyzableMethods, IsServiceTypeRegistered, the symbol-based property default reader, WithAlias and single-item WithImplements. ExtractTypeOfArgument and ExtractServiceTypes were already absent. ValidationContext.Literals was also gone.
- Removed 32 unused logging definitions and preserved all six in use. The public InvalidOptionFormatError and CompiledRoute.RepeatedOptions removals can affect callers outside this repository.
- The first build flagged TWA0023 on two loop variables and CA1823 on the route attribute constant left by the deleted extractor. Renamed the variables and removed the unused constant.

## Results

NURU_I001 now identifies untraced RunReplAsync calls and matches traced sites by method. NURU_I002 remains specific to RunAsync. A missing parameter closing brace raises NURU_P002 with the affected span. Removed NURU_P003, 22 unused locators, obsolete extraction paths and unused parser code. Lambdas and anonymous methods now share one closure check.

### How to validate

Smoke the generator with both entry points on a built app and a conditional RunReplAsync call on a parameter. Expect one NURU_I001 on the parameter call. Check captured locals in lambda and delegate handlers for NURU_H002. Parse `deploy {env` and expect UnbalancedBracesError at position 7 with length 4. Expect NURU_P002 and no generated route for an unterminated parameter.

- `./bin/dev build` passed with zero warnings and zero errors.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-{38,53,72}-*.cs tests/timewarp-nuru-tests/parser/parser-12-error-reporting.cs` passed all four files sequentially.
  - `generator-38-h002-sole-identifier-body.cs` passed 3 tests.
  - `generator-53-invalid-route-patterns.cs` passed 7 tests.
  - `generator-72-run-async-not-intercepted-diagnostic.cs` passed 9 tests.
  - `parser-12-error-reporting.cs` passed 30 tests.
- `ganda repo audit --fix` passed 47 checks with no failures. Three notices covered task 695 in another worktree, an unreadable live task store and 103 unmatched written paths.
