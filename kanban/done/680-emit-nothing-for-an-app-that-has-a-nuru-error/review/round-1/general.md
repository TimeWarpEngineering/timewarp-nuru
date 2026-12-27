# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 5d2d09fa0f20e254b8620e4e64f9868f1ee1641a..22665c1b0f870f4e7beb3ec062641d68aa829c7e
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/timewarp-nuru-tests/generator/generator-49-nuru-r004-repl-default-route.cs:127

Violation. The change breaks three existing tests, and the recorded validation does not cover them. Trigger (produced): NURU_R004 is an Error from ModelValidator, so the app is now excluded and nothing is generated. Should_emit_nuru_r004_for_attributed_default_route (line 127), Should_emit_nuru_r004_for_discovered_default_route (line 162) and Should_emit_nuru_r004_for_optional_parameter_on_empty_pattern (line 342) still assert that the generated source contains the endpoint type. Checked with one targeted command, `dotnet run tests/timewarp-nuru-tests/generator/generator-49-nuru-r004-repl-default-route.cs`, because these assertions contradict the new rule: 7 passed, 3 failed with an empty generated source. Impact: the test suite is red. `## Results` lists only the four edited test files, although the change affects every generator test whose app reports an error. Fix: in those three tests, assert that GeneratedTrees is empty, as generator-53 and generator-81 now do. Then run every generator test file that hosts `new NuruGenerator()`, or the full suite, and record the result in `### How to validate`. Recurrence: the full suite in CI catches this.

### M2 — Severity: bug — Status: open

- Location: source/timewarp-nuru-analyzers/generators/nuru-generator.model.cs:133

Violation. An excluded app can also get a false NURU_I001 warning. ReportRunAsyncDiagnostics (nuru-generator.diagnostics.cs:45-72) builds its intercepted sites from GeneratorModel.AppsEquatableArray, which no longer holds failed apps. It skips a call only when an error is located in the same entry-point scope. Trigger (produced): top-level `NuruApp.CreateBuilder().DiscoverEndpoints().Build()` plus a [NuruRoute] class whose Handler constructor takes an unregistered service. NURU050 is located on the endpoint attribute, outside the scope of the RunAsync call. Errors with Location.None, such as unregistered behavior constructor dependencies, take the same path. Checked with one targeted scratch run of NuruGenerator on that source, because the filtered model feeds this report. Output: `error NURU050` and `warning NURU_I001: This RunAsync() call is not intercepted... The generator could not trace 'app' to a NuruApp built in this compilation.` Impact: the message is false, because the app was traced and then excluded. It points the user away from the real error. Before this change the app was emitted, so its call counted as intercepted. ReportLoggerWithoutConfigurationWarnings reads the same filtered model: if the only app with AddLogging is excluded, a valid sibling can get a false NURU_H007. Fix: carry the RunAsync intercept sites of excluded apps on GeneratorModelWithDiagnostics and treat them as already explained in ReportRunAsyncDiagnostics. Keep an excluded app's logging state in the NURU_H007 check. Update the NURU_I001 bullet in the Design region of nuru-generator.diagnostics.cs. Recurrence: add a test beside Should_not_add_a_warning_to_an_extraction_error in generator-72b with the error in an endpoint class, and assert that there is no NURU_I001.

## Reviewer notes

I reviewed the diff from 5d2d09fa0 to 22665c1b0 and the code it reaches: model creation and emission, RunAsync and logger diagnostics, service validation, cycle detection, constructor expansion, and the generator tests.

RR-emit-07: fixed. Validation runs first, and an app with an extraction or validation error is left out before Construct and ResolveConstructorArguments can recurse. The cycle detector resolves a service to its first registration, as the emitter does, so an ordinary transient cycle is caught. A new test covers one broken app beside a healthy one.

RR-x-04: fixed. The false sentence is gone from the NURU055 description, and the message no longer recommends runtime DI. Runtime DI still skips compile-time validation, as the card requires. The runtime DI test now has a real cycle and shows that the Microsoft container rejects it. Renaming that test from resolve to reject is justified by the result.

The new expectations in generator-53 and generator-81 follow from the card's rule and do not weaken a check. The other renames in generator-26 are naming fixes that work.md explains.

Errors found while extracting an endpoint class, such as NURU_A005, do not exclude the app that uses the endpoint. The existing NURU_A005 test in generator-79 pins that behavior, and it has no part in the recursion, so I raise no finding.

Six samples suppress NURU_H002. A targeted run showed that all six still emit code.

Two bugs are open. M1: three generator-49 tests fail, and the recorded validation missed them. M2: leaving an app out can add a false NURU_I001 warning.
