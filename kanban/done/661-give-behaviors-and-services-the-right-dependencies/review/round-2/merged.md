# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: cc610b5af06d6fa8d5db831fa2e4c12763fdcc5b..249ca8dc923bce6b6b36cf3430eccbb47a96f20e
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 3 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/interceptor-emitter.services.cs:271

Violation, fixed. IOptions<T> on a service or behavior constructor was bound without [ConfigurationKey] and without its IValidateOptions<T>. ConstructorParameter now carries a ParameterBinding built by HandlerExtractor.CreateServiceBinding, behavior dependencies use the same call, and EmitOptionsResolver emits through TryDescribeBoundOptions with the validator. The generated file for configuration-01 reads section "Cfg01Api" and runs Cfg01Validator. generator-67 asserts separate keys and validators for a service and a behavior. documentation/user/features/configuration.md now covers both constructor kinds.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/interceptor-emitter.services.cs:271

Violation, fixed. Constructor options were bound at the start of every run, before routing. Initialization now stores only the app's IConfigurationRoot. Each IOptions<T> binds on first read through a __Resolve accessor under the app's init lock, and FrameworkServices.GetFieldRead calls that accessor. The new configuration-01 test shows that a route which does not use the service, and --version, succeed with an invalid port, while the route that uses the service throws OptionsValidationException.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/service-scope-expressions.cs:62

Violation, fixed. A disposable transient nested in a behavior's transient dependency was never disposed. TrackMethod now returns __State.Own for ProcessInit, so every constructed level is owned, and the outer wrappers in behavior-emitter.cs and EmitSourceGenScopeMethods were removed so nothing is owned twice. The generated file for generator-15b shows Own(new Rdi15Branch(..., Own(new Rdi15Leaf(...)))), and the test expects each to be disposed once. The transient problem renderer uses a new Render mode whose scope is disposed after each render, so it does not add to the app's owned list.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/validation/service-validator.cs:202

Opportunity, fixed. The unused onlyBoundOptionsResolve parameter and the redundant logging and options branches in ValidateServiceConstructorDependencies were deleted.

### M5 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/models/framework-services.cs:33

Violation, constructed. A user type named IOptions<T> in the global namespace is treated as the framework type, because TryGetOptionsInnerType also accepts the bare prefix "IOptions<". Trigger (constructed): a repository declares its own IOptions<T> with no namespace; no org repo is known to. Impact: the type passes validation without a registration and the generated assignment does not compile. Fix: match only Microsoft.Extensions.Options.IOptions<. Recurrence: a generator-67 case with a global-namespace IOptions<T>. Rationale for wontfix: constructed trigger, recorded once in round 1; does not block.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/extractors/service-extractor.constructors.cs:28

Violation, constructed. Service and behavior constructors now go through CreateServiceBinding even when the app uses runtime DI. FindValidatorForOptionsType throws when the options type has more than one eligible IValidateOptions<T>. Trigger (constructed): a runtime-DI app registers a service or behavior that takes IOptions<T>, and T has two validators with parameterless constructors. Microsoft DI allows that and runs both; I found no org CLI that does it. Impact: generation for that app stops with an extraction diagnostic, although the generated code never uses the validator there. Delegate handler parameters already had this limit. Fix: look up the validator only when source-generated DI emits the binding. Recurrence: a generator-15b case with two validators under UseMicrosoftDependencyInjection. Rationale for wontfix: constructed trigger, recorded once; does not block.

### M7 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/service-resolver-emitter.cs:7

Opportunity. The Design region says delegate parameters and endpoint Handler constructors share EmitOptionsBinding, and lists the route local and the mediator container as the configuration sources. Service and behavior constructors now share it too, and read the app's __fw_IConfigurationRoot field. Trigger: any read of that region. Impact: the list of users is incomplete, but the binding rule it states is still correct. Fix: add the two constructor kinds and the app field to the sentence when the file is next edited. Rationale for wontfix: the Design regions of framework-services.cs and service-validator.cs already describe this path, so one incomplete sentence does not justify another fix pass.

## Reviewer summary

Round 2 reviewed the fix commit 4dce78ecc at branch tip 249ca8dc9. All four open findings from round 1 are fixed, and nothing is open.

- M1: service and behavior constructors now read IOptions<T> with the same [ConfigurationKey] and validator that handlers use.
- M2: those options bind on first use, so a bad setting no longer breaks --version or unrelated routes.
- M3: every level of a transient dependency is now owned and disposed with the app. A transient problem renderer gets its own scope for each render.
- M4: the unused validator parameter and the redundant branches are gone.

I read the emitted code from the implementer's runs of configuration-01 and generator-15b. It shows the "Cfg01Api" section, the validator, the first-use accessor and the nested ownership.

I recorded two new nits as wontfix. M6 is a constructed case: two validators for one options type under runtime DI. M7 is one incomplete sentence in a Design region. M5 stays wontfix. The disposition is accepted-exceptions, and it is written in the Results in work.md. The implementer's restated goal matches the task, so there is no misread to record.

I ran no build, tests, audit or targeted command. The implementer recorded a passing build, 32 passing tests across the four affected files and a clean audit. They did not record a full test run, so CI is the check on the other generator tests. The branch is 15 commits behind master, so CI should run against the merged result.
