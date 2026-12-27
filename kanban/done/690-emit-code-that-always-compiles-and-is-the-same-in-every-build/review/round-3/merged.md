# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 524a55e55af8a79199764aabfc322142495bf794..a15dab34d319177517c527f5252c13f289bf1616
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 2 | 3 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/service-resolver-emitter.cs:47

Violation, fixed in round 1's fix pass. Service parameter locals and the emitted handler result were unprefixed, so a service parameter named result failed with CS0128. Service locals now use CSharpIdentifierUtils.BindingLocal and the result local is __result. The generator-78 table covers services named result, app, configuration and optionsValue. The round 2 fix pass did not touch this code.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/behavior-emitter.cs:332

Violation, fixed in round 1's fix pass. Behavior and framework-service fields used their own sanitizers, so a closed generic behavior did not compile. Both names now come from CSharpIdentifierUtils.TypeNameSuffix, and the generator-78 table covers AddBehavior(typeof(B<int>)). The round 2 fix pass did not touch this code.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/handler-invoker-emitter.output.cs:19

Opportunity, fixed in round 1's fix pass. The Design regions now describe the __bound_ names, the shared encoder and the validator filter. The one remaining wrong sentence, in behavior-definition.cs, was M8 and is now fixed too.

### M4 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/interceptor-emitter.scopes-and-runtime-di.cs:329

Violation, constructed. Two source-generated apps in one assembly that register the same typed client share one static field, and the first configuration wins without any message. Trigger (constructed): two NuruApp instances that both call AddHttpClient<IC, C> with different base addresses; round 1 found no such pair in the org. Impact: the second app sends requests to the first app's host. Fix: add the app index to the field name, or report a diagnostic when the configurations differ. Recurrence: a two-app test that checks each base address. Wontfix: constructed trigger, recorded once.

### M5 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/extractors/handler-extractor.options.cs:90

Violation, constructed. A validator the generated code cannot construct is skipped with no diagnostic, so the options are used without validation. Trigger (constructed): a handler takes IOptions<S> and the only IValidateOptions<S> needs a constructor argument; round 1 saw no org validator with this shape. Impact: invalid configuration is accepted silently. The card asks only for the accessibility and constructor requirement, which is met. Fix: report a warning that names the skipped validator and the reason. Recurrence: a generator test that expects that diagnostic. Wontfix: constructed trigger, recorded once.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/extractors/lambda-body-qualifier.cs:216

Violation, constructed. When the extension class name is ambiguous between two references, the qualifier keeps the extension syntax and depends on the user's imports, and an import inside a namespace block is lost. Trigger (constructed): under runtime DI, AddLogging(b => b.AddConsole().SetMinimumLevel(LogLevel.Error)) in a file whose using Microsoft.Extensions.Logging is inside the namespace block; round 1 saw no org app with this layout. Impact: CS1061 in generated code. Fix: also collect usings from the namespace blocks that enclose the copied node. Recurrence: a namespace-scoped import case in the generator-78 table. Wontfix: constructed trigger, recorded once.

### M7 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/timewarp-nuru-tests/generator/generator-35-m8-idata-service.cs:101

Violation, now fixed. The test asserted the old emitted local names and failed. Lines 101 and 103 now expect `global::IData __bound_svc = __Resolve__svc_DataImpl();` and `string __bound_name = __positionalArgs_0[1];`. The assertions stay exact, and work.md states the deliberate name change, so this is not a weakened test. The implementer recorded generator-35 and the rest of the 48 standalone generator files as passing, and that record matches the list in run-standalone-tests.cs. The result is taken from the record; no test was run in this round.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/models/behavior-definition.cs:9

Opportunity, now fixed. The unused BehaviorDefinition.EffectiveStateTypeName and ShortTypeName properties are deleted, a search finds no remaining code reference to them, and the Design sentence now describes behavior field names only.

## Reviewer summary

Round 3 review of task 690 at a15dab34d, covering the fix commit 6fdc5d4d4. Both open findings from round 2 are fixed, there are no new findings, and nothing is open. The disposition is accepted-exceptions, because M4, M5 and M6 stay wontfix.

M7: generator-35-m8-idata-service.cs now expects the exact emitted declarations with __bound_svc and __bound_name. The assertions are as strict as before; only the names changed, and work.md states why. The implementer recorded a run of the standalone generator list. I compared that record with run-standalone-tests.cs, and all 48 files are listed as passed.

M8: EffectiveStateTypeName and ShortTypeName are gone from BehaviorDefinition, no code still refers to them, and the design note now covers behavior field names only.

I ran no tests, build, audit or hooks, so the passing results are the implementer's record and not something I reproduced. That record covers the build and the named test files. It does not include a run of the multi-file CI test assembly, so CI is the check for that.

The branch was 26 commits behind master at the start of this review. A trial merge with the local origin/master had no conflicts, and I found no references in the merged code to the removed names. That does not prove the merged code builds. Task 686, now on master, changed some of the same generator files, so CI on the merged result matters.

I added a round 3 entry with the disposition to work.md and changed no product files. The implementer's restatement matches the card, so there is no misread to record.
