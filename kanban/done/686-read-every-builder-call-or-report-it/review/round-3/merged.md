# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: a1c47e4114eb058c8e2fbeafd912746484fcaf01..778d1f105f5eda8f9ee62cb20d870910fadf7f25
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 5 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/interpreter/dsl-interpreter.expressions.cs:171

Violation. A call on a Nuru builder that Nuru does not declare was dropped with no diagnostic. Fixed in round 2: DispatchMethodCall returns HandleNonDslMethod, which reports NURU_S999 for builder receivers and ignores every other receiver. The round 3 delta does not touch this code. Recurrence: Should_report_unknown_builder_extensions_in_statements_and_chains in generator-83.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-nuru-tests/generator/generator-83-builder-coverage.cs:125

Opportunity. The coverage test used a hand-written list of builder types. Fixed in round 2: it discovers the fluent builder classes and their public extensions by reflection over the Nuru, McpHost and Daemon assemblies. The round 3 delta does not touch it.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/configuration.md:150

Opportunity, documentation drift. The user docs taught the deleted two-parameter ConfigureServices overload. Fixed: the examples are gone, a search of documentation, samples, skills, source and tests finds no remaining use, and the guide says the callback takes only the service collection.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/analyzer.md:334

Opportunity, documentation drift. Two pages said NURU_D001 does not exist. Fixed in round 2: the rule is documented with a failing call and a fix for each reported case. The round 3 delta does not touch it.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:82

Opportunity. The Unreleased section had no entry for this change. Fixed in round 2, and round 3 corrected the remedy for the removed overload: inject into the handler, because runtime DI does not register IConfiguration for services.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/interpreter/dsl-interpreter.behaviors.cs:16

Opportunity. Three Design regions did not match the code. Fixed in round 2: they describe NURU_D001 and the single declaring-type check. The round 3 delta does not touch them.

### M7 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/interpreter/dsl-interpreter.app-config.cs:183

Violation, constructed. Under source-generated DI, an anonymous delegate or a qualified method group from a referenced assembly passed to ConfigureServices registers nothing and gets no diagnostic at the call. Fix: have ServiceExtractor say whether it could read the delegate, and report NURU_D001 when it could not and runtime DI is off. Rationale for wontfix: constructed trigger, recorded once; no org app was identified with this setup, the extractor is outside the places the card names, and it does not block.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/configuration.md:130

Opportunity, documentation drift. The DataAnnotations example validated nothing, and the docs advised injecting IConfiguration or IOptions<T> into services, which fails under runtime DI. Fixed: the example is removed from configuration.md and the same BindConfiguration pattern is removed from best-practices.md. configuration.md, builder-api.md and changelog.md now say to inject into the handler and that runtime DI does not register IConfiguration for services. The new text matches ServiceResolverEmitter.EmitOptionsBinding, the runtime DI registrations in interceptor-emitter.scopes-and-runtime-di.cs, and the generator-14 assertions.

## Reviewer summary

Round 3 is approved with one accepted exception. M8 is fixed, M1 to M6 stay fixed, M7 stays wontfix, and I found nothing new.

This round's delta changes four documentation files and no product code. The DataAnnotations example that validated nothing is gone from configuration.md, and the same pattern is gone from best-practices.md. The configuration guide, builder reference and changelog now say to inject settings into the handler, and that runtime DI does not register IConfiguration for services. I checked these statements by reading the generator code and the existing generator-14 tests. A validator runs when the command binds its options, before the handler, and invalid settings throw OptionsValidationException.

I ran no build, tests or audit. The implementer recorded a clean build, 4 passing generator-83 tests and an audit with zero failures for this pass. The recorded runs still do not include the existing REPL and help suites, so CI is their first check against the rewritten option extractors.

Two older places still teach the wrong validation behavior and are outside this delta. The header of samples/endpoints/07-configuration/validation/validation.cs lists ValidateOnStart(). samples/fluent/07-configuration/fluent-configuration-validation.cs says validation throws during Build(). They would suit a small follow-up task.

The branch is 18 commits behind the local copy of origin/master, and a trial merge showed no conflicts. The implementer's restatement matches the task, so there is no misread. I recorded the round and the disposition in work.md.
