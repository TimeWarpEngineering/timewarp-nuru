# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: a99d1f8a486f035a8d291b7f971efc86915a7621..85d3034f85e5519cb70b2329fd33b20ad326f5e5
- Round: 3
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

Status rationale: constructed trigger, recorded once; does not block. The round 3 delta did not change this code.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/service-resolver.cs:80

Violation, now fixed. The validator reported a factory, instance or inaccessible registration as not registered (NURU050 or NURU051), on top of the correct NURU053 or NURU054.

Fix in b9aba862f: FindService no longer skips registrations where CanConstruct is false, and Resolve returns a separate NotConstructible result whose IsRegistered is true. The round 3 delta did not change this code.

Recurrence: generator-42 Should_report_invalid_registrations_without_missing_dependency_errors covers factory, instance and private implementation.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/extractors/service-extractor.http-clients.cs:164

Violation, constructed. The one-type client form now treats any TClient as its own implementation, including a type that cannot be constructed.

Trigger (constructed): AddHttpClient<IFoo>() with an interface or abstract class, for example followed by AddTypedClient, in an app that injects IFoo without UseMicrosoftDependencyInjection. A search of the org master checkouts found one-type registrations only in generator-75 and generator-78, both with concrete classes.

Impact: the resolver emits `new IFoo(...)`, so the user sees a compile error (CS0144) in generated code. Before this commit the branch reported NURU050 at the app. I read this from the code and did not run it.

Fix: fall back to the service type only when the type argument symbol is a non-abstract class; otherwise leave the implementation empty so that NURU050 is reported. Recurrence: a generator-67 case with AddHttpClient<IFoo>() that expects NURU050.

Status rationale: constructed trigger, recorded once; does not block.

## Reviewer notes

I reviewed the delta since round 2: the one-line extractor change in 84e52801d, the new marker in generator-75, and the updated Results record.

The fix is at the right place. HttpClientConfiguration is created only in this extractor. The implementation name is read in two places: the shared resolver, and the mediator container registration in interceptor-emitter.services.cs. Both skipped a client without an implementation, so both now handle the one-type form. The HttpClient field is named from the service type and does not change. Apps that use Microsoft DI resolve through the runtime provider before the client lookup, so they behave as before.

The CI log confirms the cause. Generator-75 was the only failed standalone file, with NURU050 for Gen75Http. On master the old resolver emitted `default!` for this case, so the stricter shared validation exposed an existing fault.

The test change strengthens the check. The source under test is unchanged, and the new marker requires `new global::Gen75Http(__httpClient_` in the generated code.

The null checks on ImplementationTypeName in the resolver and the mediator emitter can no longer be false. They are harmless, and I raised no finding for them.

The record covers this change with a build, the generator-75 file and an audit. CI had not reported on the new commit when I checked. The only new finding is M3, a constructed nit marked wontfix. M1 stays wontfix and M2 stays fixed.
