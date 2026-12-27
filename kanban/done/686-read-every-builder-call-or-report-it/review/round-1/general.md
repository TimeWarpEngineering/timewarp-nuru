# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9406bb63cf65c93c93003bf777363868abfd9bcd..ecf37ab64212d180f08ccfb137dde5712b6a09e5
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-nuru-analyzers/generators/interpreter/dsl-interpreter.expressions.cs:171

Violation. A call on a Nuru builder that Nuru does not declare is now dropped with no diagnostic. DispatchMethodCall returns null when IsDslBuilderMethod is false, before HandleNonDslMethod can see that the receiver is an IR builder. Before this change the same call reached HandleNonDslMethod and reported NURU_S999 "Unrecognized DSL method". Trigger: a user extension `static NuruAppBuilder AddShared(this NuruAppBuilder b)`. Confirmed with one targeted command, `dotnet run <tmp>/probe.cs`, a scratch file outside the repo that runs NuruGenerator and DslInterpreter; the reason was to check this one suspected bug. `b.AddShared();` as a statement gave a model without the shared route and zero diagnostics. `...Done().AddShared().Build()` gave no app model and zero diagnostics. Both sources compile. Impact: this breaks the card's contract ("read every builder call, or report it") and the Design regions of this file ("An unknown method on a Nuru builder receiver fails fast") and of dsl-interpreter.cs ("Fails fast on unrecognized DSL methods"). No org repo has such an extension today, but this is a regression of the exact behavior the card asks for, so it is not recorded as a constructed nit. Fix: when IsDslBuilderMethod is false, return HandleNonDslMethod(invocationExpressionSyntax, receiver, methodName) instead of null. It already throws only for builder receivers and ignores the rest. Recurrence: add a generator-83 case with a user extension method, both as a statement and inside the chain, that expects a diagnostic.

### M2 — Severity: suggestion — Status: open

- Location: tests/timewarp-nuru-tests/generator/generator-83-builder-coverage.cs:116

Opportunity. The done-when test does not fully prove that every public builder member is interpreted or reported. The `builders` array is hand-written, and so is the type-name list in IsDslBuilderMethod. A new public extension class on the builder that is missing from both lists passes the test while its calls are dropped (see M1). The overload count also proves only that Roslyn bound the call in the fixture, not that the interpreter acted on it. For example, EnableCompletion on EndpointBuilder<T> could be ignored and HasCompletion would still be true from the earlier app-level call. Fix: discover the types by reflection over the Nuru, Daemon and McpHost assemblies: the public builder types, plus every static class with a public extension method whose first parameter is a builder or a type parameter constrained to NuruAppBuilder. With M1 fixed, an unlisted extension class then reports NURU_S999, and the existing empty-diagnostics assertion catches it. Recurrence: the reflected discovery is itself the check.

### M3 — Severity: suggestion — Status: open

- Location: documentation/user/features/configuration.md:152

Opportunity, documentation drift. The change deletes ConfigureServices(Action<IServiceCollection, IConfiguration?>), but the user docs still teach it: documentation/user/features/configuration.md:152 and :180 (section "ConfigureServices Overloads"), and documentation/user/reference/builder-api.md:132 ("With access to configuration"). Trigger: a reader copies any of the three examples. Impact: the code no longer compiles. Fix: remove the two-parameter examples and the "Overloads" heading. Show the supported route instead, which is AddConfiguration with IOptions<T> or IConfiguration injected into the handler or service. Recurrence: a check that compiles documentation snippets would catch this (proposed, not existing).

### M4 — Severity: suggestion — Status: open

- Location: documentation/user/features/analyzer.md:212

Opportunity, documentation drift. The new error is NURU_D001, but documentation/user/features/analyzer.md:212 and documentation/developer/guides/using-analyzers.md:221 both say "There is no `NURU_D001` diagnostic." The All Error Codes section of analyzer.md does not list it either. Impact: a user whose build fails with NURU_D001 looks it up and reads that it does not exist. The id also had another meaning before: documentation/changelog/releases-2025.md:108 describes it as the missing Mediator.SourceGenerator check. Fix: either give the new rule an unused id, or keep NURU_D001, delete both sentences, and document the rule with an example of each reported case (help and REPL options, DiscoverEndpoints, AddBehavior, AddTypeConverter, ConfigureServices). Also say in documentation/user/reference/nuru-app-options.md that ConfigureHelp values and AutoStartWhenEmpty must be compile-time constants, as it already does for telemetry options.

### M5 — Severity: suggestion — Status: open

- Location: changelog.md:8

Opportunity. The [Unreleased] section has no entry for this change, although it breaks builds and the file records comparable analyzer additions and breaking changes (for example NURU_I002 and NURU_H010). Missing: the removed two-parameter ConfigureServices overload; the new error NURU_D001; non-constant WithName, WithDescription and WithExample description values, which were silently dropped and now fail with NURU_S999; NURU052 for named or untyped AddHttpClient calls under source-generated DI, which breaks warnings-as-errors builds; and the fix that runs every ConfigureServices callback under UseMicrosoftDependencyInjection instead of only the last. Trigger: a consumer upgrades. Impact: builds fail with no upgrade note. Fix: add entries under Added, Fixed and Changed, with the remedy for each.

### M6 — Severity: nit — Status: open

- Location: source/timewarp-nuru-analyzers/generators/interpreter/dsl-interpreter.behaviors.cs:16

Opportunity. Three Design regions no longer match the code. (1) dsl-interpreter.behaviors.cs:16 says that when AddTypeConverter's type cannot be extracted "a warning is logged and interpretation continues"; a non-construction argument now reports error NURU_D001. (2) dsl-interpreter.route-dispatch.cs:9 describes a semantic check specific to WithName; that check was deleted and is now the single one before dispatch. (3) source/timewarp-nuru/help/help-options.cs:7-8 says the extractor reads ExcludePatterns string literals and that a run-time value is "not seen by the generator"; it now reads any constant and reports an error for anything else. Impact: Design regions are intent evidence, so stale ones mislead the next change. Fix: update the three passages.

### M7 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/interpreter/dsl-interpreter.app-config.cs:183

Violation, constructed. Under source-generated DI, some ConfigureServices arguments still register nothing and get no diagnostic at the call. The new report fires only when ExtractConfigureServicesLambdaBody returns null, and that body is used only by runtime DI. Trigger (constructed, found by reading the code): `ConfigureServices(delegate(IServiceCollection s) { ... })`, or a qualified method group from a referenced assembly such as `ConfigureServices(SharedLib.Registrations.Configure)`. ServiceExtractor.Extract returns an empty result for both, while the body is non-null. Impact: the registrations are dropped. Fix: have ServiceExtractor say whether it could read the delegate, and report NURU_D001 when it could not and runtime DI is off. Recurrence: a generator-83 case for each form. Rationale for wontfix: constructed trigger, recorded once; no org app was identified with this setup, the extractor is outside the places the card names, and it does not block.

## Reviewer notes

I reviewed the diff from merge base 9406bb63c to ecf37ab64 against task.md and the implementer's restatement, plus the interpreter, extractors, emitter, IR builder, public builder API, tests, user docs and changelog it touches.

RR-extract-04: the declaring-type check runs once before the switch and the per-method checks are gone. However, returning null there bypasses the existing fail-fast for unknown methods on a builder, so those calls are now silent (M1, confirmed with a targeted probe).

RR-extract-05: route strings, help options and AutoStartWhenEmpty use GetConstantValue. Unreadable DiscoverEndpoints, AddBehavior, AddTypeConverter and ConfigureServices arguments are reported. Named HTTP clients report NURU052. ConfigureServices bodies are kept as a list, and each is emitted as its own method and called in order. One constructed gap under source-generated DI is recorded as wontfix (M7).

RR-gen-model-02: the two-parameter overload is deleted. A search of the org's C# sources outside timewarp-nuru found no callers, but three documentation examples still use it (M3).

Tests: generator-40 changed its input from a const to a property. That is legitimate because constants are now supported, and generator-83 covers the constant case. Generator-15 now covers two callbacks. The coverage test's hand-kept type list weakens the done-when proof (M2).

Docs and changelog lag the new behavior (M4, M5), and three Design regions are stale (M6).

The recorded results cover the merged tree with a build, generator tests 82 and 83, and the audit. No recorded run covers the existing REPL and help suites, so CI is the first check there. The restatement matches the task, with no misread.
