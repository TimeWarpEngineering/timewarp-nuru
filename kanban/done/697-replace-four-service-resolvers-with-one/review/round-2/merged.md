# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 680165c62de27ae908f5f84014f09d3d881c6365..705be434dad17f7c2883fdd106a7ac4729d92fae
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/interceptor-emitter.cs:56

Violation, constructed. The validator and the emitter give the shared resolver different service lists, so a dependency that passes validation can crash the generator. The validator passes every registration of the app. InterceptorEmitter.Emit first applies DistinctBy(ImplementationTypeName), which drops the second service type of a shared implementation.

Trigger (constructed): AddSingleton<IReader, Store>(); AddSingleton<IWriter, Store>(); AddSingleton<ISvc, Svc>(), where Svc takes IWriter. Round 1 scanned the org master checkouts that call NuruApp.CreateBuilder and found no source-generated app with this setup.

Impact: ServiceScopeExpressions.Construct calls Emit() on NotRegistered and throws. The compiler reports CS8785 and the generator emits no code. An optional parameter silently gets its default instead of the registered service.

Fix: deduplicate by the pair (ServiceTypeName, ImplementationTypeName) in Emit, and keep the per-implementation deduplication for fields and accessors. Recurrence: a generator-67 case with one implementation behind two interfaces and a constructor that takes the second.

Status rationale: constructed trigger, recorded once; does not block. The M2 fix did not change this code.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/service-resolver.cs:80

Violation, now fixed. The validator reported a factory, instance or inaccessible registration as not registered (NURU050 or NURU051), on top of the correct NURU053 or NURU054.

Fix in b9aba862f: FindService no longer skips registrations where CanConstruct is false, and Resolve returns a separate NotConstructible result whose IsRegistered is true. CanConstruct is false only for a non-Type registration (NURU053) or an inaccessible implementation (NURU054). Both are errors, and CreateGeneratorModelWithValidation drops the app before emission, so NotConstructible never reaches Emit().

Recurrence: generator-42 Should_report_invalid_registrations_without_missing_dependency_errors covers factory, instance and private implementation. Each case injects the service into a handler and a service constructor, and asserts the expected id, no NURU050 or NURU051, and no generated source.

## Reviewer summary

Round 2 passes with no open findings. I reviewed the fix commit b9aba862f, at branch tip 705be434d.

M2 is fixed. The resolver now separates "registered but generated code cannot construct it" from "not registered". A factory, instance or inaccessible registration therefore reports only NURU053 or NURU054, without the false "not registered" messages NURU050 and NURU051. The two diagnostics cover every registration the resolver puts in that group, and both are errors that drop the app before any code is emitted. The new outcome therefore cannot reach the throwing path during emission.

The updated generator-42 test checks the factory, instance and private-class cases, with the service injected into both a handler and another service's constructor. It replaces the older private-class test and still checks for NURU054.

M1 is still in the code and stays wontfix. If one class is registered under two interfaces and another service's constructor takes the second one, validation passes and then the generator throws (CS8785) and emits no code. Round 1 found no org app with that setup. The fix is small if a human wants it as a follow-up.

I ran no build, tests, audit or targeted command. The implementer's record shows a clean build, a passing audit and passing runs of generator-20 (both files), 42, 67 and 82 after the fix. Generator-15b, 51, 56 and 69 were last recorded before the fix, so for those I rely on reading the code and on CI. The implementer's restatement matches the task, so I recorded no misread. I added the review disposition to Results in work.md and left it unstaged for the host.
