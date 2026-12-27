# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: a99d1f8a486f035a8d291b7f971efc86915a7621..680165c62de27ae908f5f84014f09d3d881c6365
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/interceptor-emitter.cs:56

Violation, constructed. The validator and the emitter give the shared resolver different service lists, so a dependency that passes validation can crash the generator. The validator passes every registration of the app. InterceptorEmitter.Emit first applies DistinctBy(ImplementationTypeName), which drops the second service type of a shared implementation.

Trigger (constructed): AddSingleton<IReader, Store>(); AddSingleton<IWriter, Store>(); AddSingleton<ISvc, Svc>(), where Svc takes IWriter. A scan of the org master checkouts that call NuruApp.CreateBuilder found no source-generated app with this setup.

Impact: ServiceScopeExpressions.Construct calls Emit() on NotRegistered and throws 'An unregistered dependency reached emission after service validation'. The compiler reports CS8785 and the generator emits no code. The base commit generated code but passed `default!` for IWriter. An optional parameter silently gets its default instead of the registered service.

Confirmed with one targeted command: dotnet run of a scratch generator test on a temporary export of HEAD, then again with the base source, to check this suspected bug.

Fix: deduplicate by the pair (ServiceTypeName, ImplementationTypeName) in Emit. EmitServiceFields already deduplicates processServices by implementation for fields and accessors; check that replCommandServices does too. Recurrence: a generator-67 case with one implementation behind two interfaces and a constructor that takes the second.

Status rationale: constructed trigger, recorded once; does not block. The fix is small, so a human may choose to include it in the M2 fix pass.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/service-resolver.cs:108

Violation. The validator now says a registered service is not registered. FindService skips every registration where CanConstruct is false (factory, instance, or inaccessible implementation type), so Resolve returns NotRegistered for them. ServiceValidator then adds NURU050 for a handler or behavior, or NURU051 for a service constructor, on top of the correct NURU053 or NURU054. The deleted BuildRegisteredServiceSet counted every registration, so the base commit reported only the correct one.

Trigger (produced): a factory registration that a handler injects, in an app that has not called UseMicrosoftDependencyInjection(). NURU053 exists to report this mistake. Org apps register factories this way (timewarp-ganda source/ganda-video/video-services.cs:20-21, and samples/endpoints/12-runtime-di/advanced/advanced.cs:28 in this repo), so leaving out the opt-in call produces it.

Impact: for AddSingleton<IReader>(static _ => new Store()) and a handler taking IReader, HEAD reports 'NURU050: Handler requires service IReader but it is not registered in ConfigureServices. Register it...' at the route, as well as NURU053. The base commit reports NURU053 alone. The extra message is false and sends the developer to the wrong fix.

Confirmed with the same targeted scratch generator run as M1, on HEAD and on the base source, to check this suspected bug. The NURU051 and NURU054 variants come from reading the code.

Fix: keep one resolver, but have the result separate 'registered but not constructible' from 'not registered'. The validator should skip NURU050 and NURU051 for the first, because ValidateUnsupportedRegistrations and ValidateTypeAccessibility already report it as an error and stop emission. Recurrence: a test where a handler and a service constructor both depend on a factory-registered service, asserting NURU053 is reported and NURU050 and NURU051 are not. Add the same check for an inaccessible implementation with NURU054.

## Reviewer summary

I reviewed 680165c62 against a99d1f8a4 for task 697. The change does what the card asks. One ServiceResolver now serves delegate parameters, endpoint handlers, behaviors, service constructors and the validator. The other resolver methods and the "ERROR: Service" string test are gone. Typed HTTP clients now reach behavior and service constructors. The implementer's restatement matches the task, so I recorded no misread.

M2 is open and needs a fix pass. When a handler uses a service registered with a factory or instance, or one whose implementation type generated code cannot reach, the validator now also reports NURU050 ("not registered in ConfigureServices. Register it"). The service is registered, so that message is false. The base commit reported only NURU053 for the factory case.

M1 is a real regression that I recorded as wontfix, and a human may want to overrule that. If one class is registered under two interfaces and another service's constructor takes the second interface, validation passes and then the generator throws (CS8785) and emits no code. The base commit generated code but passed null for that dependency. I scanned the org's master checkouts that use Nuru and found no source-generated app with this setup, so the review standards call it constructed, which does not block. The fix looks like one line in interceptor-emitter.cs, and the coming fix pass would be a cheap time to make it.

Checks: I ran one targeted check, a scratch generator test with two cases, on temporary exported copies of HEAD and of the base source. It confirmed M1 and the factory case of M2. The temporary copy is deleted and the claim worktree is unchanged. I did not run the build, the test suite, the audit or the hooks. The implementer's record covers a clean build and five test files. It does not list generator-20, 42 or 82, which also assert service-validator diagnostics, so those rest on the host gates and CI.

## Reviewer detail

fix pass needed for open findings M2
