# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: a99d1f8a486f035a8d291b7f971efc86915a7621..680165c62de27ae908f5f84014f09d3d881c6365
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/emitters/interceptor-emitter.cs:56

Violation, constructed. The validator and the emitter give the shared resolver different service lists, so a dependency that passes validation can crash the generator. The validator passes every registration of the app. InterceptorEmitter.Emit first applies DistinctBy(ImplementationTypeName), which drops the second service type of a shared implementation.

Trigger (constructed): AddSingleton<IReader, Store>(); AddSingleton<IWriter, Store>(); AddSingleton<ISvc, Svc>(), where Svc takes IWriter. A scan of the org master checkouts that call NuruApp.CreateBuilder found no source-generated app with this setup.

Impact: ServiceScopeExpressions.Construct calls Emit() on NotRegistered and throws 'An unregistered dependency reached emission after service validation'. The compiler reports CS8785 and the generator emits no code. The base commit generated code but passed `default!` for IWriter. An optional parameter silently gets its default instead of the registered service.

Confirmed with one targeted command: dotnet run of a scratch generator test on a temporary export of HEAD, then again with the base source, to check this suspected bug.

Fix: deduplicate by the pair (ServiceTypeName, ImplementationTypeName) in Emit. EmitServiceFields already deduplicates processServices by implementation for fields and accessors; check that replCommandServices does too. Recurrence: a generator-67 case with one implementation behind two interfaces and a constructor that takes the second.

Status rationale: constructed trigger, recorded once; does not block. The fix is small, so a human may choose to include it in the M2 fix pass.

### M2 — Severity: bug — Status: open

- Location: source/timewarp-nuru-analyzers/generators/emitters/service-resolver.cs:108

Violation. The validator now says a registered service is not registered. FindService skips every registration where CanConstruct is false (factory, instance, or inaccessible implementation type), so Resolve returns NotRegistered for them. ServiceValidator then adds NURU050 for a handler or behavior, or NURU051 for a service constructor, on top of the correct NURU053 or NURU054. The deleted BuildRegisteredServiceSet counted every registration, so the base commit reported only the correct one.

Trigger (produced): a factory registration that a handler injects, in an app that has not called UseMicrosoftDependencyInjection(). NURU053 exists to report this mistake. Org apps register factories this way (timewarp-ganda source/ganda-video/video-services.cs:20-21, and samples/endpoints/12-runtime-di/advanced/advanced.cs:28 in this repo), so leaving out the opt-in call produces it.

Impact: for AddSingleton<IReader>(static _ => new Store()) and a handler taking IReader, HEAD reports 'NURU050: Handler requires service IReader but it is not registered in ConfigureServices. Register it...' at the route, as well as NURU053. The base commit reports NURU053 alone. The extra message is false and sends the developer to the wrong fix.

Confirmed with the same targeted scratch generator run as M1, on HEAD and on the base source, to check this suspected bug. The NURU051 and NURU054 variants come from reading the code.

Fix: keep one resolver, but have the result separate 'registered but not constructible' from 'not registered'. The validator should skip NURU050 and NURU051 for the first, because ValidateUnsupportedRegistrations and ValidateTypeAccessibility already report it as an error and stop emission. Recurrence: a test where a handler and a service constructor both depend on a factory-registered service, asserting NURU053 is reported and NURU050 and NURU051 are not. Add the same check for an inaccessible implementation with NURU054.

## Reviewer notes

I read the full source and test diff, the new ServiceResolver, all its call sites, the service validator, FrameworkServices, LoggerExpressions, DependencyGraphBuilder, and the generator flow from validation to emission. I compared each deleted resolver with its replacement.

What holds: configuration, terminal, NuruApp, logger, IOptions<T> and mediator types resolve as before at each site. Runtime DI still uses the app root for behaviors and the active scope for routes. An app with a service error is dropped before emission. Expression building is deferred, so a transient cycle is reported rather than expanded. Renderer fallback now tests IsRegistered instead of searching generated text. HTTP client fields exist for every configured typed client, so the new behavior and constructor expressions refer to real fields. Behaviors are now validated even when an app has no routes, which the stricter Emit() needs. CancellationToken remains a framework service.

What does not hold: the resolver is shared, but the facts given to it are not. The emitter's service list is deduplicated by implementation while the validator's is not (M1, constructed, wontfix). The resolver's not-registered result also merges two cases the validator used to keep apart (M2, open).

The implementer's restatement matches the task. The new generator-67 test covers typed clients in both constructors, the optional default, and the missing-registration diagnostics. The recorded results cover the build and five test files, but do not list generator-20, 42 or 82, which also assert service-validator diagnostics.
