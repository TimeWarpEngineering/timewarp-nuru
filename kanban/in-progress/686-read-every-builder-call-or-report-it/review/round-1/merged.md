# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9406bb63cf65c93c93003bf777363868abfd9bcd..ecf37ab64212d180f08ccfb137dde5712b6a09e5
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 4 | 0 | 0 |
| nit | 1 | 0 | 1 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/interpreter/dsl-interpreter.expressions.cs:171

Violation. A call on a Nuru builder that Nuru does not declare is now dropped with no diagnostic. DispatchMethodCall returns null when IsDslBuilderMethod is false, before HandleNonDslMethod can see that the receiver is an IR builder. Before this change the same call reached HandleNonDslMethod and reported NURU_S999 "Unrecognized DSL method". Trigger: a user extension `static NuruAppBuilder AddShared(this NuruAppBuilder b)`. Confirmed with one targeted command, `dotnet run <tmp>/probe.cs`, a scratch file outside the repo that runs NuruGenerator and DslInterpreter; the reason was to check this one suspected bug. `b.AddShared();` as a statement gave a model without the shared route and zero diagnostics. `...Done().AddShared().Build()` gave no app model and zero diagnostics. Both sources compile. Impact: this breaks the card's contract ("read every builder call, or report it") and the Design regions of this file ("An unknown method on a Nuru builder receiver fails fast") and of dsl-interpreter.cs ("Fails fast on unrecognized DSL methods"). No org repo has such an extension today, but this is a regression of the exact behavior the card asks for, so it is not recorded as a constructed nit. Fix: when IsDslBuilderMethod is false, return HandleNonDslMethod(invocationExpressionSyntax, receiver, methodName) instead of null. It already throws only for builder receivers and ignores the rest. Recurrence: add a generator-83 case with a user extension method, both as a statement and inside the chain, that expects a diagnostic.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-nuru-tests/generator/generator-83-builder-coverage.cs:116

Opportunity. The done-when test does not fully prove that every public builder member is interpreted or reported. The `builders` array is hand-written, and so is the type-name list in IsDslBuilderMethod. A new public extension class on the builder that is missing from both lists passes the test while its calls are dropped (see M1). The overload count also proves only that Roslyn bound the call in the fixture, not that the interpreter acted on it. For example, EnableCompletion on EndpointBuilder<T> could be ignored and HasCompletion would still be true from the earlier app-level call. Fix: discover the types by reflection over the Nuru, Daemon and McpHost assemblies: the public builder types, plus every static class with a public extension method whose first parameter is a builder or a type parameter constrained to NuruAppBuilder. With M1 fixed, an unlisted extension class then reports NURU_S999, and the existing empty-diagnostics assertion catches it. Recurrence: the reflected discovery is itself the check.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/user/features/configuration.md:152

Opportunity, documentation drift. The change deletes ConfigureServices(Action<IServiceCollection, IConfiguration?>), but the user docs still teach it: documentation/user/features/configuration.md:152 and :180 (section "ConfigureServices Overloads"), and documentation/user/reference/builder-api.md:132 ("With access to configuration"). Trigger: a reader copies any of the three examples. Impact: the code no longer compiles. Fix: remove the two-parameter examples and the "Overloads" heading. Show the supported route instead, which is AddConfiguration with IOptions<T> or IConfiguration injected into the handler or service. Recurrence: a check that compiles documentation snippets would catch this (proposed, not existing).

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/user/features/analyzer.md:212

Opportunity, documentation drift. The new error is NURU_D001, but documentation/user/features/analyzer.md:212 and documentation/developer/guides/using-analyzers.md:221 both say "There is no `NURU_D001` diagnostic." The All Error Codes section of analyzer.md does not list it either. Impact: a user whose build fails with NURU_D001 looks it up and reads that it does not exist. The id also had another meaning before: documentation/changelog/releases-2025.md:108 describes it as the missing Mediator.SourceGenerator check. Fix: either give the new rule an unused id, or keep NURU_D001, delete both sentences, and document the rule with an example of each reported case (help and REPL options, DiscoverEndpoints, AddBehavior, AddTypeConverter, ConfigureServices). Also say in documentation/user/reference/nuru-app-options.md that ConfigureHelp values and AutoStartWhenEmpty must be compile-time constants, as it already does for telemetry options.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: changelog.md:8

Opportunity. The [Unreleased] section has no entry for this change, although it breaks builds and the file records comparable analyzer additions and breaking changes (for example NURU_I002 and NURU_H010). Missing: the removed two-parameter ConfigureServices overload; the new error NURU_D001; non-constant WithName, WithDescription and WithExample description values, which were silently dropped and now fail with NURU_S999; NURU052 for named or untyped AddHttpClient calls under source-generated DI, which breaks warnings-as-errors builds; and the fix that runs every ConfigureServices callback under UseMicrosoftDependencyInjection instead of only the last. Trigger: a consumer upgrades. Impact: builds fail with no upgrade note. Fix: add entries under Added, Fixed and Changed, with the remedy for each.

### M6 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/interpreter/dsl-interpreter.behaviors.cs:16

Opportunity. Three Design regions no longer match the code. (1) dsl-interpreter.behaviors.cs:16 says that when AddTypeConverter's type cannot be extracted "a warning is logged and interpretation continues"; a non-construction argument now reports error NURU_D001. (2) dsl-interpreter.route-dispatch.cs:9 describes a semantic check specific to WithName; that check was deleted and is now the single one before dispatch. (3) source/timewarp-nuru/help/help-options.cs:7-8 says the extractor reads ExcludePatterns string literals and that a run-time value is "not seen by the generator"; it now reads any constant and reports an error for anything else. Impact: Design regions are intent evidence, so stale ones mislead the next change. Fix: update the three passages.

### M7 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/interpreter/dsl-interpreter.app-config.cs:183

Violation, constructed. Under source-generated DI, some ConfigureServices arguments still register nothing and get no diagnostic at the call. The new report fires only when ExtractConfigureServicesLambdaBody returns null, and that body is used only by runtime DI. Trigger (constructed, found by reading the code): `ConfigureServices(delegate(IServiceCollection s) { ... })`, or a qualified method group from a referenced assembly such as `ConfigureServices(SharedLib.Registrations.Configure)`. ServiceExtractor.Extract returns an empty result for both, while the body is non-null. Impact: the registrations are dropped. Fix: have ServiceExtractor say whether it could read the delegate, and report NURU_D001 when it could not and runtime DI is off. Recurrence: a generator-83 case for each form. Rationale for wontfix: constructed trigger, recorded once; no org app was identified with this setup, the extractor is outside the places the card names, and it does not block.

## Reviewer summary

Round 1 needs a fix pass: 1 bug, 4 suggestions and 1 nit are open, and 1 nit is recorded as wontfix. The three card items are implemented as described. The builder check runs once before dispatch, values are read with GetConstantValue, unreadable configuration reports NURU_D001, ConfigureServices bodies are kept in a list, and the two-parameter overload is gone.

The bug (M1) is a regression against the card's title. An extension method on the builder that Nuru does not own, such as `builder.AddShared()`, used to fail with NURU_S999. It is now skipped with no diagnostic. When it sits in the chain before `Build()`, the whole app is silently not generated.

The suggestions are:
- **Coverage test (M2):** it uses a hand-written list of builder types and shows that calls bind, not that each one is interpreted.
- **User docs (M3):** three examples still use the deleted overload.
- **Analyzer docs (M4):** two pages say NURU_D001 does not exist.
- **Changelog (M5):** there is no entry for the removed overload or the new build errors.

I did not run the build, the test suite or the audit. The implementer's recorded results cover the merged tree with a build, generator tests 82 and 83, and the audit. Tests 15 and 40 were recorded only before the merge. The recorded runs do not include the existing REPL and help suites, so CI is the first check of the rewritten option extractors against them.

I ran one targeted command to confirm M1: a scratch probe outside the repo that runs NuruGenerator and DslInterpreter on two small sources. The implementer's restatement matches the task, so there is no misread. I added a short review note to `work.md`.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6
