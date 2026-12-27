# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: dcd491a0b7053659446f4206c679975ea4bff3db..9290d9a24631614fbf18e79ad49154ec90f86cf6
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 3 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/route-matcher-emitter.option-conversions.cs:225

Violation. The delegate default is silently lost for an option that uses a registered type converter. Trigger: `.AddTypeConverter(new EnumTypeConverter<Env>())` with `.Map("p --env? {env:Env}").WithHandler((Env env = Env.Prod) => ...)`, run as `p`. The handler receives Env.Dev (the zero value). The same route without the converter gives Prod, and so does the positional form `{env:Env?}` with the converter. This is the defect RR-extract-06 asks to remove, and nothing reports it. Cause: ApplyOptionDefaults sets DefaultValueLiteral, but EmitOptionCustomTypeConversion never reads it; line 243 initializes to null and line 264 falls back to `default`. Fix: use `optionDefinition.DefaultValueLiteral` as the initializer or fallback in both branches, as EmitOptionEnumTypeConversion does. Recurrence: a routing test with a converter-backed enum option, a non-zero default and the option omitted. Checked with the scratch generator probe described in the summary, run to confirm the suspected lost default.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/behavior-emitter.cs:154

Violation. Positional defaults are applied only in the handler argument list, not in the command object that behaviors receive. Trigger 1: any `.AddBehavior(...)` with `.Map("p {count:int?}").WithHandler((int count = 7) => ...)`. The generated code fails with CS0266 at `Count = count,` because the local is `int?` and the command property is `int`. The same route compiles and prints 7 without the behavior. Trigger 2: `{name?}` with `(string name = "guest")` and a behavior, run without the argument. The behavior sees Name = null while the handler gets "guest". Options are consistent: `--count? {count:int}` gives the behavior 7. Impact: adding a behavior breaks the build of a route this change is meant to support, and behaviors that log or validate see a value the handler does not. Fix: apply the default once, before both the command creation and the invocation, or reuse the PositionalArgument expression in EmitCommandCreation. Recurrence: a test with a behavior on a delegate route with an omitted string and an omitted int positional, asserting the command values. Checked with the same scratch probe.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/handler-invoker-emitter.output.cs:274

Violation. A default on a non-nullable parameter does not reach the emitted code when the option's value is optional; the generated code does not compile and no Nuru diagnostic is reported. Trigger: `.Map("p --count? {count:int?}").WithHandler((int count = 7) => ...)`, also `--count {count:int?}`, and the enum form `--env? {env?}` with `(Env env = Env.Prod)`. Errors: CS1503 `cannot convert from 'int?' to 'int'` at `__handler_0(count)`, and CS0037 at `count = null;` in the JSON path. The positional equivalent `{count:int?}` with `(int count = 7)` works after this change, so the two forms now disagree. The changed initializer at route-matcher-emitter.option-conversions.cs:49 helps only when the handler parameter is itself nullable. Fix: apply the same `?? literal` handling to option arguments whose ParameterIsOptional is true, in both BuildArgumentListFromRoute and BuildArgumentList, and widen the JSON local for those options in json-args-emitter.slots.cs as was done for positionals. Alternatively emit a non-nullable local initialized to the default. The command object that behaviors receive (M2) needs the same value. Recurrence: routing tests for `--count? {count:int?}` with the option omitted, given without a value, and through --json-args. Checked with the same scratch probe.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/models/parameter-binding.cs:9

Opportunity. Two Design regions no longer match the code. parameter-binding.cs:9 says flag bindings always have default "false", but RebindHandlerParameters now replaces it with the C# default, so `(bool color = true)` gives "true". segment-definition.cs:25 says DefaultValueLiteral is the literal of the property default, but ApplyOptionDefaults now also fills it from a delegate or method parameter default. Trigger: reading either file for intent. Impact: these regions are the intent record for the model, so a later change could rely on a false rule. Fix: say that a flag defaults to "false" unless the handler parameter has a C# default, and that DefaultValueLiteral holds the property or handler parameter default. Recurrence: none needed beyond the edit.

## Reviewer summary

Round 1 review of task 688 at 9290d9a24: a fix pass is needed. The change does what the card asks on the main paths. NURU_H005 now names the first parameter that failed to bind, because each parameter is bound by itself. C# defaults go through the endpoint literal formatter and reach plain delegate and method handlers.

Three gaps remain in RR-extract-06, where the default is still lost or the generated code does not compile:
- M1: an option with a registered type converter ignores the default and silently passes the type's zero value.
- M2: a route with a behavior does not apply positional defaults to the command object. A value type fails to compile; a string shows null to the behavior while the handler gets the default.
- M3: an option whose value is optional (`{count:int?}`) with a non-nullable defaulted parameter does not compile.

M4 is a nit about two Design comments that are now out of date.

I did not run the build, test suite or audit; the implementer's record in work.md covers build, both changed test files and audit. I ran one scratch probe from /tmp (`dotnet run probe.cs`, since deleted). It ran 22 handler shapes through the generator, compiled each one and executed those that compiled, to check the suspected lost-default bug. No product file was changed.

The implementer restatement matches the task, so there is no misread to record. Two things the probe also showed are older behavior outside this card, so they are not findings: positional arguments bind to delegate parameters by order rather than name, and a method handler whose parameter name differs from the option's value name does not compile.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
