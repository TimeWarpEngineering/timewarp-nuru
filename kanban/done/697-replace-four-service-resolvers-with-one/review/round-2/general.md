# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 680165c62de27ae908f5f84014f09d3d881c6365..705be434dad17f7c2883fdd106a7ac4729d92fae
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/emitters/interceptor-emitter.cs:56

Violation, constructed. The validator and the emitter give the shared resolver different service lists, so a dependency that passes validation can crash the generator. The validator passes every registration of the app. InterceptorEmitter.Emit first applies DistinctBy(ImplementationTypeName), which drops the second service type of a shared implementation.

Trigger (constructed): AddSingleton<IReader, Store>(); AddSingleton<IWriter, Store>(); AddSingleton<ISvc, Svc>(), where Svc takes IWriter. Round 1 scanned the org master checkouts that call NuruApp.CreateBuilder and found no source-generated app with this setup.

Impact: ServiceScopeExpressions.Construct calls Emit() on NotRegistered and throws. The compiler reports CS8785 and the generator emits no code. An optional parameter silently gets its default instead of the registered service.

Fix: deduplicate by the pair (ServiceTypeName, ImplementationTypeName) in Emit, and keep the per-implementation deduplication for fields and accessors. Recurrence: a generator-67 case with one implementation behind two interfaces and a constructor that takes the second.

Status rationale: constructed trigger, recorded once; does not block. The M2 fix did not change this code.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/service-resolver.cs:80

Violation, now fixed. The validator reported a factory, instance or inaccessible registration as not registered (NURU050 or NURU051), on top of the correct NURU053 or NURU054.

Fix in b9aba862f: FindService no longer skips registrations where CanConstruct is false, and Resolve returns a separate NotConstructible result whose IsRegistered is true. CanConstruct is false only for a non-Type registration (NURU053) or an inaccessible implementation (NURU054). Both are errors, and CreateGeneratorModelWithValidation drops the app before emission, so NotConstructible never reaches Emit().

Recurrence: generator-42 Should_report_invalid_registrations_without_missing_dependency_errors covers factory, instance and private implementation. Each case injects the service into a handler and a service constructor, and asserts the expected id, no NURU050 or NURU051, and no generated source.

## Reviewer notes

I reviewed the fix delta in b9aba862f: service-resolver.cs and the generator-42 test. I then traced every caller of FindService, IsRegistered and Emit.

FindService now returns registrations that generated code cannot construct, so I checked who could be affected. The validator treats them as present, which is the intended fix. Interceptor field emission still filters on CanConstruct. The two problem-renderer lookups read the app's unfiltered list, but an app with such a registration has already been dropped because NURU053 and NURU054 are errors. Apps that use Microsoft DI resolve through the runtime provider before the registration lookup, so a factory registration there behaves as before. Optional constructor parameters and renderer fallbacks still depend on IsRegistered and are unchanged for apps that pass validation.

The third result state goes slightly beyond the card's 'expression or not registered' wording. It is the smallest way to keep one resolver and correct diagnostics, and the Design region explains it.

The test change does not weaken a check. The former private-nested case is now one of three variants, keeps its NURU054 assertion and gains stricter ones.

The recorded results cover the build, the audit and the generator-20, 42, 67 and 82 files after the fix. Generator-15b, 51, 56 and 69 were recorded only before it. I found no new issues. M2 is fixed and M1 stays wontfix.
