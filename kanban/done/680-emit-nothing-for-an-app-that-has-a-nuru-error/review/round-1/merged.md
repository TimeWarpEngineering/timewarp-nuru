# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 5d2d09fa0f20e254b8620e4e64f9868f1ee1641a..22665c1b0f870f4e7beb3ec062641d68aa829c7e
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/timewarp-nuru-tests/generator/generator-49-nuru-r004-repl-default-route.cs:127

Violation. The change breaks three existing tests, and the recorded validation does not cover them. Trigger (produced): NURU_R004 is an Error from ModelValidator, so the app is now excluded and nothing is generated. Should_emit_nuru_r004_for_attributed_default_route (line 127), Should_emit_nuru_r004_for_discovered_default_route (line 162) and Should_emit_nuru_r004_for_optional_parameter_on_empty_pattern (line 342) still assert that the generated source contains the endpoint type. Checked with one targeted command, `dotnet run tests/timewarp-nuru-tests/generator/generator-49-nuru-r004-repl-default-route.cs`, because these assertions contradict the new rule: 7 passed, 3 failed with an empty generated source. Impact: the test suite is red. `## Results` lists only the four edited test files, although the change affects every generator test whose app reports an error. Fix: in those three tests, assert that GeneratedTrees is empty, as generator-53 and generator-81 now do. Then run every generator test file that hosts `new NuruGenerator()`, or the full suite, and record the result in `### How to validate`. Recurrence: the full suite in CI catches this.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/nuru-generator.model.cs:133

Violation. An excluded app can also get a false NURU_I001 warning. ReportRunAsyncDiagnostics (nuru-generator.diagnostics.cs:45-72) builds its intercepted sites from GeneratorModel.AppsEquatableArray, which no longer holds failed apps. It skips a call only when an error is located in the same entry-point scope. Trigger (produced): top-level `NuruApp.CreateBuilder().DiscoverEndpoints().Build()` plus a [NuruRoute] class whose Handler constructor takes an unregistered service. NURU050 is located on the endpoint attribute, outside the scope of the RunAsync call. Errors with Location.None, such as unregistered behavior constructor dependencies, take the same path. Checked with one targeted scratch run of NuruGenerator on that source, because the filtered model feeds this report. Output: `error NURU050` and `warning NURU_I001: This RunAsync() call is not intercepted... The generator could not trace 'app' to a NuruApp built in this compilation.` Impact: the message is false, because the app was traced and then excluded. It points the user away from the real error. Before this change the app was emitted, so its call counted as intercepted. ReportLoggerWithoutConfigurationWarnings reads the same filtered model: if the only app with AddLogging is excluded, a valid sibling can get a false NURU_H007. Fix: carry the RunAsync intercept sites of excluded apps on GeneratorModelWithDiagnostics and treat them as already explained in ReportRunAsyncDiagnostics. Keep an excluded app's logging state in the NURU_H007 check. Update the NURU_I001 bullet in the Design region of nuru-generator.diagnostics.cs. Recurrence: add a test beside Should_not_add_a_warning_to_an_extraction_error in generator-72b with the error in an endpoint class, and assert that there is no NURU_I001.

## Reviewer summary

The core fix is right, but the change needs a fix pass for two confirmed bugs. An app with a transient dependency cycle is now left out before the code that recursed without end, valid sibling apps still emit, and NURU055 no longer promises that runtime DI handles cycles.

M1: three tests in generator-49-nuru-r004-repl-default-route.cs now fail. They still expect generated code for an app that reports NURU_R004. The implementer recorded only the four test files they edited, so this was missed.

M2: when an app is left out because of an error in an endpoint class, the user also gets a NURU_I001 warning saying the generator could not trace the app to a NuruApp. That is false, and the warning is new with this change.

I ran two targeted checks and no build, full test run or audit:
- `dotnet run tests/timewarp-nuru-tests/generator/generator-49-nuru-r004-repl-default-route.cs`, to check whether the untouched R004 tests still pass: 7 passed, 3 failed.
- A throwaway script in /tmp, since deleted, that ran the generator on an endpoint with an unregistered service: it reported NURU050 plus the false NURU_I001. The same script showed that the six samples that suppress NURU_H002 still emit code.

The branch has no pull request yet, so there is no CI result. The restatement matches the task, so there is no misread to record. I added a review note to work.md.

## Reviewer detail

fix pass needed for open findings M1, M2
