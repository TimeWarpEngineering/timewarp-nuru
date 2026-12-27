# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e1c73828243667711edf089c3f46fd2a7f2a2425..1511b7bf9a4e391a99d9a2679d11e7a57d690ad9
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-nuru-analyzers/generators/emitters/service-resolver-emitter.cs:47

Violation. The card says to prefix emitted locals, and the original RR-emit-06 fix says to prefix all of them with `__`. Service parameter locals still use EscapeIfKeyword(ParameterName), and the handler result local is still named `result` (handler-invoker-emitter.cs:99 and :141, handler-invoker-emitter.command.cs:73, :105 and :369, handler-invoker-emitter.output.cs:53). Trigger: `.WithHandler((IBox result) => "ok")` with IBox registered through AddSingleton. Confirmed by compiling that consumer in a temporary project against the built generator, run because the emitted names looked like they collide: `NuruGenerated.g.cs(425,14): error CS0128: A local variable or function named 'result' is already defined in this scope`, and the same error at lines 525 and 715. No org handler was found with this name; the finding is open because the card's own bullet is unmet. Impact: a compile error in generated code the consumer cannot edit. Fix: use CSharpIdentifierUtils.BindingLocal for the service local in ServiceResolverEmitter and for the two BindingSource.Service arguments in handler-invoker-emitter.output.cs:284 and :337, and check the options locals built from the same name. The special case for a parameter named `configuration` can then go. Recurrence: add service parameters named result, app and configuration to the table test in generator-78.

### M2 — Severity: bug — Status: open

- Location: source/timewarp-nuru-analyzers/generators/models/behavior-definition.cs:91

Violation. The card says to use one name sanitizer. CSharpIdentifierUtils.TypeNameSuffix was added, but BehaviorDefinition.SafeIdentifierName still only replaces `.` with `_`, and FrameworkServices.ToIdentifier (framework-services.cs:80) is a third version that maps every other character to `_`, so different type names can get the same field name. Trigger: `.AddBehavior(typeof(B<int>))`, where B<T> implements INuruBehavior. Confirmed by compiling that consumer in a temporary project against the built generator, run because the dot-only replacement looked unsafe for generics: the emitted field is `__behavior_B<int>` and fails with CS0106, CS0501 and CS0708. No org repo was searched for a closed generic behavior; the finding is open because the card's own bullet is unmet. Impact: a compile error in generated code the consumer cannot edit. Fix: delete SafeIdentifierName and ToIdentifier and build both names with CSharpIdentifierUtils.TypeNameSuffix. Also check EffectiveStateTypeName, which builds `<ShortTypeName>_GeneratedState` from the raw type name. Recurrence: add a closed generic behavior to the table test in generator-78.

### M3 — Severity: nit — Status: open

- Location: source/timewarp-nuru-analyzers/generators/emitters/handler-invoker-emitter.output.cs:19

Opportunity. Design regions still describe the names this change replaced. handler-invoker-emitter.output.cs:19-22 says typed parameters use the escaped original name and simple parameters the escaped camelCase name, and says these must match the route matcher. behavior-emitter.cs:17 and route-matcher-emitter.unknown-options.cs:14 also describe keyword escaping. handler-extractor.options.cs says the validator search covers all non-abstract, non-interface types, but it now also requires an accessible, non-generic, non-file-local type with an accessible parameterless constructor. Trigger: the next person or agent who edits these emitters reads the Design region as intent. Impact: they could bring back escaped names that no longer match. Fix: describe the `__bound_` names from CSharpIdentifierUtils.BindingLocal and the new validator filter, and update the SafeIdentifierName line in behavior-definition.cs when M2 removes it. Recurrence: none beyond review; this is prose.

### M4 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/emitters/interceptor-emitter.scopes-and-runtime-di.cs:329

Violation, constructed. Two source-generated apps in one assembly that register the same typed client now share one static field, and the first configuration wins without any message. Trigger (constructed): two NuruApp instances that both call AddHttpClient<IC, C> with different base addresses; a search of the org's AddHttpClient calls found no such pair. Confirmed by running that consumer in a temporary project: both apps printed https://one.example/. Impact: the second app sends requests to the first app's host, where this used to be a compile error (CS0102). The original finding asked to emit each field once, and work.md records the first-wins choice, so the change does what was asked. Fix: add the app index to the field name, as the logger factory field does, or report a diagnostic when the configurations differ. Recurrence: a two-app test that checks each base address. Wontfix: constructed trigger, recorded once.

### M5 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/extractors/handler-extractor.options.cs:90

Violation, constructed. A validator the generated code cannot construct is now skipped with no diagnostic, so the options are used without validation. Trigger (constructed): a handler takes IOptions<S> and the only IValidateOptions<S> needs a constructor argument. The validators found in org Nuru apps and tests were not seen to have this shape, though their constructors were not all read. Confirmed by running that consumer in a temporary project: the command printed `ran:bad` although the validator always fails. Impact: invalid configuration is accepted silently, where this used to be a compile error. The card asks only for the accessibility and constructor requirement, which is met. Fix: report a warning that names the skipped validator and the reason. Recurrence: a generator test that expects that diagnostic. Wontfix: constructed trigger, recorded once.

### M6 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/extractors/lambda-body-qualifier.cs:216

Violation, constructed. When the extension class name is ambiguous between two references, the qualifier keeps the extension syntax and depends on the user's imports. ExtractUserUsings reads only the usings at the top of the entry file, so an import inside a namespace block is lost. Trigger (constructed): under runtime DI, `AddLogging(b => b.AddConsole().SetMinimumLevel(LogLevel.Error))` in a file whose `using Microsoft.Extensions.Logging` is inside the namespace block. The org's SetMinimumLevel calls in Nuru apps are samples and probes, and none was seen with this layout. Confirmed by compiling that consumer in a temporary project: CS1061, ILoggingBuilder does not contain a definition for SetMinimumLevel. The other names in that body were qualified correctly. This is not a regression, because the whole body was copied unqualified before. Fix: also collect usings from the namespace blocks that enclose the copied node, in the file the node comes from. Recurrence: a namespace-scoped import case in the table test in generator-78. Wontfix: constructed trigger, recorded once.

## Reviewer notes

I reviewed the full source and test diff against the card, the implementer's restatement and the original findings in task 643, and read the code around each change.

RR-emit-04 is done. The alias label uses the alias index within the route, and both string.GetHashCode overloads are banned through a BannedSymbols.txt in the analyzer project. The analyzer package was already referenced, and I found no remaining string hash call in the generators.

RR-emit-06 is partly done. The nullable char conversion asks the map again with the temporary's name. The HTTP client factory names its local after the lambda parameter and emits one field per type. Service, session and command fields use the new sanitizer, which keeps distinct type names distinct. Route parameters and options use prefixed locals in the argv, JSON and behavior paths; a consumer with parameters named app, result, configuration, args, fromRepl and routeArgs compiled and ran correctly. Service parameter locals and the result local are still unprefixed (M1), and two other sanitizers remain (M2).

RR-extract-08 is done as the card words it. Private, generic and file-local validators, and those without an accessible parameterless constructor, are filtered out. The silent skip is recorded as M5.

RR-extract-09 is done at every location the card lists, including method bodies that live in another file. Keeping the user imports is explained in work.md and in the Design regions. The remaining gap for imports inside a namespace block is M6.

The changed test assertions follow the intended renames and do not weaken a check. The new table test compiles each case but does not cover the shapes in M1 and M2. The recorded Results cover the build, the affected generator tests, one routing test file and the audit, so there is no missing-record finding. The restatement matches the card.
