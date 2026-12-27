# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: ecf37ab64212d180f08ccfb137dde5712b6a09e5..a1c47e4114eb058c8e2fbeafd912746484fcaf01
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/interpreter/dsl-interpreter.expressions.cs:171

Violation. A call on a Nuru builder that Nuru does not declare was dropped with no diagnostic. Fixed: when IsDslBuilderMethod is false, DispatchMethodCall now returns HandleNonDslMethod, which throws for IR builder receivers (NURU_S999) and ignores every other receiver. A built app is a BuiltAppMarker, so calls on it are not affected. Recurrence: Should_report_unknown_builder_extensions_in_statements_and_chains in generator-83 covers the statement and chained forms.

### M2 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-nuru-tests/generator/generator-83-builder-coverage.cs:125

Opportunity. The coverage test used a hand-written list of builder types. Fixed: it now discovers the fluent builder classes and every public extension on them, including constrained type parameters, by reflection over the Nuru, McpHost and Daemon assemblies, and compares containing types by symbol. App-level completion is checked in its own app. An extension class missing from IsDslBuilderMethod now reports NURU_S999, which the empty-diagnostics assertion catches.

### M3 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/configuration.md:137

Opportunity, documentation drift. The user docs still taught the deleted two-parameter ConfigureServices overload. Fixed: all three examples and the Overloads heading are gone, and a search finds no remaining two-parameter use outside kanban. The replacement text has its own problem, recorded as M8.

### M4 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/analyzer.md:334

Opportunity, documentation drift. Two pages said NURU_D001 does not exist. Fixed: both sentences are removed, analyzer.md documents the rule with a failing call and a fix for each reported case, using-analyzers.md links to it, and nuru-app-options.md states the constant requirement for AutoStartWhenEmpty and ConfigureHelp.

### M5 — Severity: suggestion — Status: fixed

- Location: changelog.md:11

Opportunity. The Unreleased section had no entry for this change. Fixed: entries now cover NURU_D001, the runtime DI callback fix, the removed overload, the nonconstant name, description and example failures, and NURU052 for named or untyped HTTP clients, each with a remedy. The remedy for the removed overload is inaccurate for services under runtime DI; see M8.

### M6 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/interpreter/dsl-interpreter.behaviors.cs:16

Opportunity. Three Design regions did not match the code. Fixed: dsl-interpreter.behaviors.cs, dsl-interpreter.route-dispatch.cs and help-options.cs now describe NURU_D001 and the single declaring-type check, as the code does.

### M7 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/interpreter/dsl-interpreter.app-config.cs:183

Violation, constructed. Under source-generated DI, an anonymous delegate or a qualified method group from a referenced assembly passed to ConfigureServices registers nothing and gets no diagnostic at the call. Fix: have ServiceExtractor say whether it could read the delegate, and report NURU_D001 when it could not and runtime DI is off. Rationale for wontfix: constructed trigger, recorded once; no org app was identified with this setup, the extractor is outside the places the card names, and it does not block.

### M8 — Severity: suggestion — Status: open

- Location: documentation/user/features/configuration.md:139

Opportunity, documentation drift (produced trigger: a reader copies the example this fix pass wrote). The new DataAnnotations example uses AddConfiguration(), UseMicrosoftDependencyInjection() and AddOptions<DatabaseOptions>().BindConfiguration("Database").ValidateDataAnnotations().ValidateOnStart(), but it validates nothing. The runtime DI container registers ITerminal and NuruApp only, never IConfiguration (interceptor-emitter.scopes-and-runtime-di.cs, BuildServiceProvider), and a delegate handler's IOptions<T> parameter did not go through the registered validation. Confirmed with one targeted check, a scratch app outside the repo (`dotnet build probe2.cs`, then the binary run with valid and invalid environment values); the reason was to check this one suspected bug. Results: with Database__TimeoutSeconds=999 and no ConnectionString, a handler taking IOptions<DatabaseOptions> printed timeout=999 and exited 0. A service taking IOptions<DatabaseOptions> failed with "No service for type 'Microsoft.Extensions.Configuration.IConfiguration' has been registered", and a service taking IConfiguration failed to activate, even with valid values. Impact: readers believe bad configuration is rejected when it is accepted. The advice to inject IOptions<T> or IConfiguration into a service is also wrong under runtime DI at documentation/user/reference/builder-api.md:132 and changelog.md:82 (the upgrade note for the removed overload), and configuration.md:180 says only 'where you use the settings'. Fix (docs only): remove the DataAnnotations example and point to the IValidateOptions<T> section above it, or replace it with an example that has been run and does reject a bad value. In configuration.md, builder-api.md and changelog.md, say to inject into the handler, and state that runtime DI does not register IConfiguration for services. documentation/user/guides/best-practices.md:383 and :408 teach the same BindConfiguration pattern from before this change; correcting them is optional here. Registering IConfiguration in the runtime container would be a product change outside this card. Recurrence: a check that compiles and runs documentation snippets (proposed, not existing).

## Reviewer notes

Reviewed the fix delta 3bd3b8c98 (between ecf37ab64 and a1c47e411) against round 1's findings, the task card and the implementer's restatement. Read the full dispatch file, the option readers, the ConfigureServices and type converter handlers, the runtime DI emitter, the coverage test and every changed document.

The M1 fix is correct and does not widen reporting to unrelated calls: HandleNonDslMethod throws only for IR builder receivers. The reflected coverage test, together with that fix, now supports the card's done-when condition. The NURU_D001 table in analyzer.md matches the handlers that report it. The three Design regions match the code.

The one new problem is in the rewritten configuration docs (M8). A scratch app outside the repo showed that the new DataAnnotations example accepts invalid values in a handler and throws in a service, because the runtime DI container has no IConfiguration.

The recorded results for this pass cover the build, the generator-83 file and the audit. No full build, test run or audit was run for this review. The restatement matches the task, so there is no misread.
