# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: dcd491a0b7053659446f4206c679975ea4bff3db..9290d9a24631614fbf18e79ad49154ec90f86cf6
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-nuru-analyzers/generators/emitters/route-matcher-emitter.option-conversions.cs:225

Violation. The delegate default is silently lost for an option that uses a registered type converter. Trigger: `.AddTypeConverter(new EnumTypeConverter<Env>())` with `.Map("p --env? {env:Env}").WithHandler((Env env = Env.Prod) => ...)`, run as `p`. The handler receives Env.Dev (the zero value). The same route without the converter gives Prod, and so does the positional form `{env:Env?}` with the converter. This is the defect RR-extract-06 asks to remove, and nothing reports it. Cause: ApplyOptionDefaults sets DefaultValueLiteral, but EmitOptionCustomTypeConversion never reads it; line 243 initializes to null and line 264 falls back to `default`. Fix: use `optionDefinition.DefaultValueLiteral` as the initializer or fallback in both branches, as EmitOptionEnumTypeConversion does. Recurrence: a routing test with a converter-backed enum option, a non-zero default and the option omitted. Checked with the scratch generator probe described in the summary, run to confirm the suspected lost default.

### M2 — Severity: bug — Status: open

- Location: source/timewarp-nuru-analyzers/generators/emitters/behavior-emitter.cs:154

Violation. Positional defaults are applied only in the handler argument list, not in the command object that behaviors receive. Trigger 1: any `.AddBehavior(...)` with `.Map("p {count:int?}").WithHandler((int count = 7) => ...)`. The generated code fails with CS0266 at `Count = count,` because the local is `int?` and the command property is `int`. The same route compiles and prints 7 without the behavior. Trigger 2: `{name?}` with `(string name = "guest")` and a behavior, run without the argument. The behavior sees Name = null while the handler gets "guest". Options are consistent: `--count? {count:int}` gives the behavior 7. Impact: adding a behavior breaks the build of a route this change is meant to support, and behaviors that log or validate see a value the handler does not. Fix: apply the default once, before both the command creation and the invocation, or reuse the PositionalArgument expression in EmitCommandCreation. Recurrence: a test with a behavior on a delegate route with an omitted string and an omitted int positional, asserting the command values. Checked with the same scratch probe.

### M3 — Severity: bug — Status: open

- Location: source/timewarp-nuru-analyzers/generators/emitters/handler-invoker-emitter.output.cs:274

Violation. A default on a non-nullable parameter does not reach the emitted code when the option's value is optional; the generated code does not compile and no Nuru diagnostic is reported. Trigger: `.Map("p --count? {count:int?}").WithHandler((int count = 7) => ...)`, also `--count {count:int?}`, and the enum form `--env? {env?}` with `(Env env = Env.Prod)`. Errors: CS1503 `cannot convert from 'int?' to 'int'` at `__handler_0(count)`, and CS0037 at `count = null;` in the JSON path. The positional equivalent `{count:int?}` with `(int count = 7)` works after this change, so the two forms now disagree. The changed initializer at route-matcher-emitter.option-conversions.cs:49 helps only when the handler parameter is itself nullable. Fix: apply the same `?? literal` handling to option arguments whose ParameterIsOptional is true, in both BuildArgumentListFromRoute and BuildArgumentList, and widen the JSON local for those options in json-args-emitter.slots.cs as was done for positionals. Alternatively emit a non-nullable local initialized to the default. The command object that behaviors receive (M2) needs the same value. Recurrence: routing tests for `--count? {count:int?}` with the option omitted, given without a value, and through --json-args. Checked with the same scratch probe.

### M4 — Severity: nit — Status: open

- Location: source/timewarp-nuru-analyzers/generators/models/parameter-binding.cs:9

Opportunity. Two Design regions no longer match the code. parameter-binding.cs:9 says flag bindings always have default "false", but RebindHandlerParameters now replaces it with the C# default, so `(bool color = true)` gives "true". segment-definition.cs:25 says DefaultValueLiteral is the literal of the property default, but ApplyOptionDefaults now also fills it from a delegate or method parameter default. Trigger: reading either file for intent. Impact: these regions are the intent record for the model, so a later change could rely on a false rule. Fix: say that a flag defaults to "false" unless the handler parameter has a C# default, and that DefaultValueLiteral holds the property or handler parameter default. Recurrence: none needed beyond the edit.

## Reviewer notes

Reviewed the full product and test diff from dcd491a0b to 9290d9a24, and the code it reaches: the endpoint literal formatter, pattern binding, option and positional conversion, delegate and method invocation, JSON slots, behavior command creation and the command class emitter.

RR-extract-07 is done. Each handler parameter is bound by itself with TryBindParameter, BuildBindings and the index are gone, and the first parameter that fails is the one NURU_H005 names. The updated generator-31 test puts the failing parameter before a valid one, which is the case the old code got wrong.

RR-extract-06 is done on the main paths. In the probe, defaults were correct for optional positionals (string, int, enum), typed options, enum options without a converter, flags with a true default, float and double options, short-only options, and `--json-args {}` on an optional int positional. Supplied values, including 0, were not replaced by the default. It is not complete: M1 loses the default silently, M2 breaks or misinforms behaviors, and M3 does not compile. The added tests cover none of those shapes. M4 is a comment correction.

The recorded Results cover the build, both changed test files and the audit. The goal restatement repeats the card, so no misread was recorded.
