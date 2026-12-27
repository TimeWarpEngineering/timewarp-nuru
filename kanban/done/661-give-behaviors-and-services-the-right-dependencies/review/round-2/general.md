# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: cc610b5af06d6fa8d5db831fa2e4c12763fdcc5b..249ca8dc923bce6b6b36cf3430eccbb47a96f20e
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/interceptor-emitter.services.cs:271

Violation, fixed. IOptions<T> on a service or behavior constructor was bound without [ConfigurationKey] and without its IValidateOptions<T>. ConstructorParameter now carries a ParameterBinding built by HandlerExtractor.CreateServiceBinding, behavior dependencies use the same call, and EmitOptionsResolver emits through TryDescribeBoundOptions with the validator. The generated file for configuration-01 reads section "Cfg01Api" and runs Cfg01Validator. generator-67 asserts separate keys and validators for a service and a behavior. documentation/user/features/configuration.md now covers both constructor kinds.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/interceptor-emitter.services.cs:271

Violation, fixed. Constructor options were bound at the start of every run, before routing. Initialization now stores only the app's IConfigurationRoot. Each IOptions<T> binds on first read through a __Resolve accessor under the app's init lock, and FrameworkServices.GetFieldRead calls that accessor. The new configuration-01 test shows that a route which does not use the service, and --version, succeed with an invalid port, while the route that uses the service throws OptionsValidationException.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/service-scope-expressions.cs:62

Violation, fixed. A disposable transient nested in a behavior's transient dependency was never disposed. TrackMethod now returns __State.Own for ProcessInit, so every constructed level is owned, and the outer wrappers in behavior-emitter.cs and EmitSourceGenScopeMethods were removed so nothing is owned twice. The generated file for generator-15b shows Own(new Rdi15Branch(..., Own(new Rdi15Leaf(...)))), and the test expects each to be disposed once. The transient problem renderer uses a new Render mode whose scope is disposed after each render, so it does not add to the app's owned list.

### M4 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-analyzers/validation/service-validator.cs:202

Opportunity, fixed. The unused onlyBoundOptionsResolve parameter and the redundant logging and options branches in ValidateServiceConstructorDependencies were deleted.

### M5 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/models/framework-services.cs:33

Violation, constructed. A user type named IOptions<T> in the global namespace is treated as the framework type, because TryGetOptionsInnerType also accepts the bare prefix "IOptions<". Trigger (constructed): a repository declares its own IOptions<T> with no namespace; no org repo is known to. Impact: the type passes validation without a registration and the generated assignment does not compile. Fix: match only Microsoft.Extensions.Options.IOptions<. Recurrence: a generator-67 case with a global-namespace IOptions<T>. Rationale for wontfix: constructed trigger, recorded once in round 1; does not block.

### M6 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/extractors/service-extractor.constructors.cs:28

Violation, constructed. Service and behavior constructors now go through CreateServiceBinding even when the app uses runtime DI. FindValidatorForOptionsType throws when the options type has more than one eligible IValidateOptions<T>. Trigger (constructed): a runtime-DI app registers a service or behavior that takes IOptions<T>, and T has two validators with parameterless constructors. Microsoft DI allows that and runs both; I found no org CLI that does it. Impact: generation for that app stops with an extraction diagnostic, although the generated code never uses the validator there. Delegate handler parameters already had this limit. Fix: look up the validator only when source-generated DI emits the binding. Recurrence: a generator-15b case with two validators under UseMicrosoftDependencyInjection. Rationale for wontfix: constructed trigger, recorded once; does not block.

### M7 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/emitters/service-resolver-emitter.cs:7

Opportunity. The Design region says delegate parameters and endpoint Handler constructors share EmitOptionsBinding, and lists the route local and the mediator container as the configuration sources. Service and behavior constructors now share it too, and read the app's __fw_IConfigurationRoot field. Trigger: any read of that region. Impact: the list of users is incomplete, but the binding rule it states is still correct. Fix: add the two constructor kinds and the app field to the sentence when the file is next edited. Rationale for wontfix: the Design regions of framework-services.cs and service-validator.cs already describe this path, so one incomplete sentence does not justify another fix pass.

## Reviewer notes

I reviewed the fix delta in 4dce78ecc and the code it reaches: options extraction, constructor parameters, the service field and scope emitters, the behavior initializer, the problem renderer, the validator, the user documentation and the four changed test files. I also read the emitted code on disk for configuration-01 and generator-15b, which matches the current emitters.

M1 to M4 are fixed. Options for service and behavior constructors use the shared key and validator rule and bind on first read from the app's own configuration. The init lock is re-entrant, so resolving options while a singleton is being built is safe. Every constructed level is owned exactly once, and the state releases instances in reverse creation order. The Render mode avoids growing the app's owned list when problems are rendered repeatedly.

The three card items from round 1 still hold: behaviors resolve from the app's provider, namespaced framework types match by full name, and unregistered monitor or snapshot options produce diagnostics. The restated goal matches the task card.

No test was weakened. The generator-67 and generator-15b assertions are stricter, and the changed expected text in generator-67 follows from the new accessor. I found two new nits, both recorded as wontfix: a constructed two-validator case under runtime DI (M6) and an incomplete Design sentence (M7).

The recorded results cover the build, the four affected test files and the audit, but not a full test run. I ran no gates and no targeted command.
