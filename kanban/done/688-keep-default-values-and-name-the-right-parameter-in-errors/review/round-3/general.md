# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 005e25bfb780f835a2dc83b6fcd6d5ac1218ddd3..15d9d6f319287400ed90384e4836ad36aa2231b9
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/route-matcher-emitter.option-conversions.cs:264

Violation in round 1: the delegate default was lost for an option that uses a registered type converter. Fixed in fix pass 2: both branches of EmitOptionCustomTypeConversion read DefaultValueLiteral. Fix pass 3 only adds the null-default case to the nullable branch, so the non-null default still reaches this line. Should_keep_enum_default_with_registered_converter covers it.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/behavior-emitter.cs:156

Violation in round 1: positional defaults did not reach the command object that behaviors receive. Fixed in fix pass 2: the command object and the handler call use the same RouteArgument expression. The round 3 probe also showed the behavior and the handler seeing the same option values, including null defaults. Should_pass_the_same_defaults_to_behavior_and_handler covers the positional and option defaults.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/handler-invoker-emitter.output.cs:274

Violation in round 1: a default on a non-nullable parameter did not compile when the option's value was optional. Fixed in fix pass 2 and not touched by fix pass 3. Should_default_an_optional_option_value_in_argv_and_json covers it.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/models/parameter-binding.cs:9

Opportunity in round 1: two Design regions were out of date. Fixed in fix pass 2: parameter-binding.cs and segment-definition.cs now describe the handler parameter default.

### M5 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/route-matcher-emitter.option-conversions.cs:46

Violation in round 2: an explicit null default on a nullable value-type parameter generated `int count = null;` and failed with CS0037. Fixed: the built-in (line 46), converter (line 241) and plain enum (line 283) branches now declare a nullable local when the literal is "null" and parse into a non-nullable temp. Two new routing tests assert null when omitted and the value when supplied for all three forms. Checked with the scratch probe `dotnet run probe.cs`, run because the new tests cover only delegate handlers on the command line: null also arrives through --json-args {} and method handlers for these forms, and through behaviors for the built-in and plain enum forms. A supplied 0 stays 0, and an invalid value still exits 1 with an error.

### M6 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/emitters/handler-invoker-emitter.output.cs:298

Violation, constructed. An option written with the optional marker before the type does not compile. Trigger (constructed): --count? {count?:int} with (int count = 7); the round 2 search of the org's master worktrees found no option written this way. ParameterIsOptional is true but the type constraint has no `?`, so the local is a plain int and RouteArgument emits `count ?? 7`, error CS0019. By reading the base code, the same route already failed in the JSON path before this task. Fix if it is ever needed: choose the nullable branch in EmitOptionTypeConversion when ParameterIsOptional is true. Recurrence: a routing test for that spelling. Rationale for wontfix: constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the fix delta 005e25bfb..15d9d6f31: three changed conditions in route-matcher-emitter.option-conversions.cs, two new routing tests and the validation record in work.md. Also read the code the delta depends on: the endpoint literal formatter, JSON slot assignment and default initializer, RouteArgument and the behavior command creation.

The fix is correct and small. The literal "null" comes only from nullable types, because the formatter gives `default` for a non-nullable value type and a separate null-forgiving literal for a non-nullable reference type. So the new condition cannot turn a non-nullable default into a nullable local. Endpoint properties share these branches and their nullable property types accept the nullable local.

A scratch probe ran seven routes covering built-in, plain enum and converter-backed options, with required and optional values, delegate and method handlers, a behavior, and --json-args. Every route compiled and gave the declared default when omitted and the supplied value otherwise. A non-null default on a nullable parameter (`int? count = 5`) and `Guid id = default` were also correct.

The new tests assert values and weaken nothing. The recorded build, test and audit results cover the delta. No new findings.
