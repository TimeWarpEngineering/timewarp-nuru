# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 22665c1b0f870f4e7beb3ec062641d68aa829c7e..fe7174650d024128958a203530ed4d466d48e4a4
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/timewarp-nuru-tests/generator/generator-49-nuru-r004-repl-default-route.cs:127

Violation. Three R004 tests still expected generated source from an app that is now excluded, and the recorded validation did not cover them. Fixed: all three now assert that GeneratedTrees is empty (lines 127, 162 and 342). The record in work.md lists all 43 files that contain `new NuruGenerator(`; I matched that list against the tree and none is missing. The wider run also exposed generator-45, 48, 52 and 73, which were corrected and recorded as passing.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/nuru-generator.model.cs:105

Violation. An excluded app could also get a false NURU_I001, and a valid sibling could get a false NURU_H007. Fixed: CreateGeneratorModelWithValidation collects every traced app's RunAsync sites and logging state before it excludes any app, and carries both on GeneratorModelWithDiagnostics, including when no app is left. ReportRunAsyncDiagnostics and the NURU_H007 check now read those values. The error-scope fallback stays for extraction failures where no site was traced. The Design region is updated. Should_not_add_a_warning_to_an_endpoint_error and Should_count_logging_from_an_excluded_app in generator-72b cover both cases.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/validation/service-validator.cs:245

Violation, constructed. The relaxed NURU051 rule skips every constructor parameter that has a default, but ResolveParameterExpression (service-resolver-emitter.cs:341) returns `__GetMediator()` for IMediator, ISender and IPublisher before it looks at the default. Trigger (constructed): a registered service with a constructor parameter such as `IMediator? mediator = null`, in a compilation with no generated mediator. A search of the org worktrees found no such parameter. Impact: this was a NURU051 compile error; now it compiles and `__GetMediator()` throws InvalidOperationException at run time. Fix: keep mediator types in requiredTypes even when they have a default, or let the emitter use the default when no mediator is generated. Recurrence: a generator test with an optional mediator parameter and no generated mediator. Wontfix: constructed trigger, recorded once; does not block.

### M4 — Severity: nit — Status: wontfix

- Location: tests/timewarp-nuru-tests/generator/generator-73-nested-handler-factories.cs:50

Opportunity. Adding .UseMicrosoftDependencyInjection() to the shared fixture moves all four tests to the runtime DI container, so no generator test asserts the handler factory registrations that EmitSourceGenMediator writes. Trigger: a later change that moves those registrations ahead of AddGeneratedMediator in the source-generated container would pass every test. Impact: lost coverage of registration order on the path the DevCli content uses. Fix: add a source-generated app that maps only T573Simple and T573NoDependencies with the mediator on, and keep runtime DI for the optional-argument and no-mediator cases. Recurrence: that test. Wontfix: work.md records the fixture change, and tests/devcli-consumer-check builds a source-generated DI app in CI with CA1812 on, which fails if the factories disappear. Only the order is unguarded, and a wrong order falls back to the mediator's own reflection registration.

## Reviewer notes

Reviewed the fix delta 22665c1b0..fe7174650 in source and tests, the code it reaches (model creation, diagnostics reporting, service validation, constructor argument emission, handler factory emission) and the updated record in work.md. M1 and M2 are fixed.

Capturing RunAsync sites and logging state before exclusion is correct on all three return paths: no apps found, all apps excluded, and some apps left.

The NURU051 change follows the emitter's default rule, and an explicit null default is formatted as `null`, so nullable optional parameters are handled. Cycle and lifetime checks still use the full dependency list. The one mismatch with the emitter is mediator types (M3), on a constructed trigger.

I checked the fixture changes in generator-45, 48, 49, 52 and 73 for weakened assertions. Generator-45 and 73 gained a no-errors assertion, generator-48 and 52 only make their source valid, and generator-49 follows the new rule. Generator-73 moved to the runtime DI container, which leaves a small coverage gap (M4).

The recorded validation names all 43 generator host files. The goal restatement matches the task, so there is no misread. I ran no targeted build or test command this round.
