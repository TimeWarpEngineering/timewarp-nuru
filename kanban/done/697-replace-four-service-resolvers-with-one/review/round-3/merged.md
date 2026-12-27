# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: a99d1f8a486f035a8d291b7f971efc86915a7621..85d3034f85e5519cb70b2329fd33b20ad326f5e5
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 2 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/interceptor-emitter.cs:56

Violation, constructed. The validator and the emitter give the shared resolver different service lists, so a dependency that passes validation can crash the generator. The validator passes every registration of the app. InterceptorEmitter.Emit first applies DistinctBy(ImplementationTypeName), which drops the second service type of a shared implementation.

Trigger (constructed): AddSingleton<IReader, Store>(); AddSingleton<IWriter, Store>(); AddSingleton<ISvc, Svc>(), where Svc takes IWriter. Round 1 scanned the org master checkouts that call NuruApp.CreateBuilder and found no source-generated app with this setup.

Impact: ServiceScopeExpressions.Construct calls Emit() on NotRegistered and throws. The compiler reports CS8785 and the generator emits no code. An optional parameter silently gets its default instead of the registered service.

Fix: deduplicate by the pair (ServiceTypeName, ImplementationTypeName) in Emit, and keep the per-implementation deduplication for fields and accessors. Recurrence: a generator-67 case with one implementation behind two interfaces and a constructor that takes the second.

Status rationale: constructed trigger, recorded once; does not block. The round 3 delta did not change this code.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/service-resolver.cs:80

Violation, now fixed. The validator reported a factory, instance or inaccessible registration as not registered (NURU050 or NURU051), on top of the correct NURU053 or NURU054.

Fix in b9aba862f: FindService no longer skips registrations where CanConstruct is false, and Resolve returns a separate NotConstructible result whose IsRegistered is true. The round 3 delta did not change this code.

Recurrence: generator-42 Should_report_invalid_registrations_without_missing_dependency_errors covers factory, instance and private implementation.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/extractors/service-extractor.http-clients.cs:164

Violation, constructed. The one-type client form now treats any TClient as its own implementation, including a type that cannot be constructed.

Trigger (constructed): AddHttpClient<IFoo>() with an interface or abstract class, for example followed by AddTypedClient, in an app that injects IFoo without UseMicrosoftDependencyInjection. A search of the org master checkouts found one-type registrations only in generator-75 and generator-78, both with concrete classes.

Impact: the resolver emits `new IFoo(...)`, so the user sees a compile error (CS0144) in generated code. Before this commit the branch reported NURU050 at the app. I read this from the code and did not run it.

Fix: fall back to the service type only when the type argument symbol is a non-abstract class; otherwise leave the implementation empty so that NURU050 is reported. Recurrence: a generator-67 case with AddHttpClient<IFoo>() that expects NURU050.

Status rationale: constructed trigger, recorded once; does not block.

## Reviewer summary

Round 3 reviewed the CI fix in 84e52801d and found nothing that blocks. The review ends with 0 open findings.

The red CI run 52161026121 had one failing test: the endpoint case in generator-75. It registers `AddHttpClient<Gen75Http>()`, and the validator said Gen75Http was not registered (NURU050). The extractor left the implementation type empty for the one-type form, and the shared resolver skips a client without one. The fix uses the client type as its own implementation, as Microsoft's container does.

This also fixes an older silent fault. On master the same app compiled, but the handler received `default!` (null) instead of a client. The test now also requires the generated code to construct Gen75Http with its HTTP client.

I recorded one new nit, M3, as wontfix. `AddHttpClient<IFoo>()` with an interface or abstract class now produces a compile error in generated code instead of NURU050. I searched the org master checkouts and found no such registration. M1 stays wontfix and M2 stays fixed.

I ran no build, tests or audit. The implementer's record shows a clean build, all 6 generator-75 tests passing and a passing audit after the fix. The other generator files were not recorded again after this change. CI had not started on the new commit when I checked: PR #556 is at 84e52801d with no checks reported, so CI still has to pass before merge.

The implementer's restatement matches the task, so I recorded no misread. I updated the review disposition in work.md and left it unstaged for the host.
