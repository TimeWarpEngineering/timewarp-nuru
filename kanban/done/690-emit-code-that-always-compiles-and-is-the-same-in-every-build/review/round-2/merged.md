# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 1511b7bf9a4e391a99d9a2679d11e7a57d690ad9..524a55e55af8a79199764aabfc322142495bf794
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 2 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 1 | 3 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/service-resolver-emitter.cs:47

Violation, now fixed. Service parameter locals and the emitted handler result were unprefixed, so a service parameter named result failed with CS0128. The service declaration and both service argument paths now use CSharpIdentifierUtils.BindingLocal, and the result local is __result in every invocation and output path. Constructor dependencies use a separate __dependency_ prefix, options temporaries have their own prefixes, and the special case for a parameter named configuration is gone. The generator-78 table compiles services named result, app, configuration and optionsValue, and an endpoint constructor parameter named result. The implementer recorded that file as passing 5 tests.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/behavior-emitter.cs:332

Violation, now fixed. Behavior fields and framework-service fields used their own sanitizers, so a closed generic behavior did not compile. SafeIdentifierName and FrameworkServices.ToIdentifier are deleted, and both names now come from CSharpIdentifierUtils.TypeNameSuffix. Field declarations and reads go through the same GetFieldName and GetBehaviorFieldName helpers, so they stay in step. The generator-78 table covers AddBehavior(typeof(B<int>)) and separate logger fields for A.Item and A_Item.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/handler-invoker-emitter.output.cs:19

Opportunity, now fixed. The Design regions in handler-invoker-emitter.output.cs, behavior-emitter.cs, route-matcher-emitter.unknown-options.cs, service-resolver-emitter.cs, handler-extractor.options.cs and framework-services.cs now describe the __bound_ names, the shared encoder and the validator filter. One sentence in behavior-definition.cs describes output that is not generated; M8 covers it.

### M4 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/interceptor-emitter.scopes-and-runtime-di.cs:329

Violation, constructed. Two source-generated apps in one assembly that register the same typed client share one static field, and the first configuration wins without any message. Trigger (constructed): two NuruApp instances that both call AddHttpClient<IC, C> with different base addresses; round 1 found no such pair in the org. Impact: the second app sends requests to the first app's host. Fix: add the app index to the field name, or report a diagnostic when the configurations differ. Recurrence: a two-app test that checks each base address. Wontfix: constructed trigger, recorded once. The round 1 fix commit did not touch this code.

### M5 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/extractors/handler-extractor.options.cs:90

Violation, constructed. A validator the generated code cannot construct is skipped with no diagnostic, so the options are used without validation. Trigger (constructed): a handler takes IOptions<S> and the only IValidateOptions<S> needs a constructor argument; round 1 saw no org validator with this shape. Impact: invalid configuration is accepted silently. The card asks only for the accessibility and constructor requirement, which is met. Fix: report a warning that names the skipped validator and the reason. Recurrence: a generator test that expects that diagnostic. Wontfix: constructed trigger, recorded once.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/extractors/lambda-body-qualifier.cs:216

Violation, constructed. When the extension class name is ambiguous between two references, the qualifier keeps the extension syntax and depends on the user's imports, and an import inside a namespace block is lost. Trigger (constructed): under runtime DI, AddLogging(b => b.AddConsole().SetMinimumLevel(LogLevel.Error)) in a file whose using Microsoft.Extensions.Logging is inside the namespace block; round 1 saw no org app with this layout. Impact: CS1061 in generated code. Fix: also collect usings from the namespace blocks that enclose the copied node. Recurrence: a namespace-scoped import case in the generator-78 table. Wontfix: constructed trigger, recorded once.

### M7 — Severity: bug — Status: open

- Axis: general
- Location: tests/timewarp-nuru-tests/generator/generator-35-m8-idata-service.cs:101

Violation. An existing generator test still asserts the old emitted local names and now fails. Line 101 expects `global::IData svc = __Resolve__svc_DataImpl();` and line 103 expects `string name = __positionalArgs_0[1];`, but the emitters now write __bound_svc and __bound_name. Line 101 broke in the round 1 fix pass. Line 103 broke in the first implementation commit, and the round 1 review missed it. Trigger (produced): run the file. I ran one targeted command to confirm this, because a search showed the stale assertions: `dotnet run tests/timewarp-nuru-tests/generator/generator-35-m8-idata-service.cs` gave 0 passed, 1 failed, at the line 101 assertion. Impact: the file is listed in tests/ci-standalone/run-standalone-tests.cs:78, so the standalone CI phase should fail. The recorded Results never ran this file, so they do not show the failure. Fix: expect `global::IData __bound_svc = __Resolve__svc_DataImpl();` and `string __bound_name = __positionalArgs_0[1];`, which is a deliberate name change and not a weaker test. Then run the generator files in the standalone list and record the result, since the emitted names changed across all of them. Recurrence: that standalone run in Results is the check that catches this.

### M8 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/models/behavior-definition.cs:76

Opportunity. BehaviorDefinition.EffectiveStateTypeName has no callers in the repo, so no <Name>_GeneratedState type is ever emitted. The fix pass changed how it builds that unused name, which also left BehaviorDefinition.ShortTypeName (line 78) with no callers. The Design region at lines 9-10 now says generated state names use TypeNameSuffix, which describes output that does not exist. Round 1 asked for this property to be checked without noticing that it was unused. Trigger: the next person or agent who reads the Design region as intent. Impact: dead code and a false statement about the generated output. Fix: delete EffectiveStateTypeName and ShortTypeName from BehaviorDefinition, and limit the Design sentence to behavior field names. Recurrence: none beyond review.

## Reviewer summary

Round 2 review of task 690 at 524a55e55, covering the fix commit 0cbd6fa2d. The three open findings from round 1 are fixed. Service parameters and the handler result now use prefixed local names, behavior and framework-service fields use the one shared name encoder, and the Design regions describe the new names. The table test in generator-78 has new cases for all of this.

One bug blocks the walk (M7). The existing test generator-35-m8-idata-service.cs still expects the old emitted names, `svc` and `name`, and now fails. It is on the standalone CI list, so CI should fail on it too. I ran that one file with `dotnet run` to confirm: 0 passed, 1 failed. Its second stale assertion, on `string name`, was already out of date at round 1, and that review missed it. The recorded results never ran this file, so they did not show the failure. I searched the other tests for assertions on the old names and found no others, but that was a text search, not a test run.

One nit is also open (M8): two properties on BehaviorDefinition have no callers, and a Design sentence describes generated output that does not exist. Round 1 pointed the implementer at one of them without checking that it was used.

M4, M5 and M6 stay wontfix, because each needs a setup no org repo was found to have.

I did not run the build, the full test suite, the audit or the hooks. No product file was changed. I added a round 2 entry to the Review section of work.md. The implementer's restatement matches the card, so there is no misread to record.

## Reviewer detail

fix pass needed for open findings M7, M8
