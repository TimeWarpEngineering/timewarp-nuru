# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 005e25bfb780f835a2dc83b6fcd6d5ac1218ddd3..15d9d6f319287400ed90384e4836ad36aa2231b9
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/route-matcher-emitter.option-conversions.cs:264

Violation in round 1: the delegate default was lost for an option that uses a registered type converter. Fixed in fix pass 2: both branches of EmitOptionCustomTypeConversion read DefaultValueLiteral. Fix pass 3 only adds the null-default case to the nullable branch, so the non-null default still reaches this line. Should_keep_enum_default_with_registered_converter covers it.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/behavior-emitter.cs:156

Violation in round 1: positional defaults did not reach the command object that behaviors receive. Fixed in fix pass 2: the command object and the handler call use the same RouteArgument expression. The round 3 probe also showed the behavior and the handler seeing the same option values, including null defaults. Should_pass_the_same_defaults_to_behavior_and_handler covers the positional and option defaults.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/handler-invoker-emitter.output.cs:274

Violation in round 1: a default on a non-nullable parameter did not compile when the option's value was optional. Fixed in fix pass 2 and not touched by fix pass 3. Should_default_an_optional_option_value_in_argv_and_json covers it.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/models/parameter-binding.cs:9

Opportunity in round 1: two Design regions were out of date. Fixed in fix pass 2: parameter-binding.cs and segment-definition.cs now describe the handler parameter default.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/route-matcher-emitter.option-conversions.cs:46

Violation in round 2: an explicit null default on a nullable value-type parameter generated `int count = null;` and failed with CS0037. Fixed: the built-in (line 46), converter (line 241) and plain enum (line 283) branches now declare a nullable local when the literal is "null" and parse into a non-nullable temp. Two new routing tests assert null when omitted and the value when supplied for all three forms. Checked with the scratch probe `dotnet run probe.cs`, run because the new tests cover only delegate handlers on the command line: null also arrives through --json-args {} and method handlers for these forms, and through behaviors for the built-in and plain enum forms. A supplied 0 stays 0, and an invalid value still exits 1 with an error.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/handler-invoker-emitter.output.cs:298

Violation, constructed. An option written with the optional marker before the type does not compile. Trigger (constructed): --count? {count?:int} with (int count = 7); the round 2 search of the org's master worktrees found no option written this way. ParameterIsOptional is true but the type constraint has no `?`, so the local is a plain int and RouteArgument emits `count ?? 7`, error CS0019. By reading the base code, the same route already failed in the JSON path before this task. Fix if it is ever needed: choose the nullable branch in EmitOptionTypeConversion when ParameterIsOptional is true. Recurrence: a routing test for that spelling. Rationale for wontfix: constructed trigger, recorded once; does not block.

## Reviewer summary

Round 3 review of task 688 at 15d9d6f31, covering the fix delta in f509bd3c0. No finding is open, so the review is done with accepted exceptions.

M5 is fixed. An option bound to a nullable int or enum parameter with an explicit `= null` default compiles again, and the handler receives null when the option is omitted. This holds for built-in types, plain enums and registered converters. M1 to M4 stay fixed. M6 stays wontfix: it is an option spelling no org repo uses, and it already failed in the JSON path before this task.

I did not run the build, the test suite or the audit. The implementer's record in work.md covers all three for this fix pass (15 routing tests passed, audit 47 passed and 0 failed). I ran one targeted check, a scratch probe in /tmp (`dotnet run probe.cs`, since deleted), because the new tests cover only delegate handlers on the command line and I suspected the null default could still fail through --json-args, behaviors or method handlers. The first attempt compiled but could not run because of a mistake in my probe; the corrected run gave the expected result for all seven routes.

No product file was changed. I added a Review disposition section to Results in work.md and left it unstaged for the host. The implementer restatement matches the task, so there is no misread to record. The branch was 31 commits behind master by the local refs, and I did not check the merge.
