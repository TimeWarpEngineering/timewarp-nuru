# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 9290d9a24631614fbf18e79ad49154ec90f86cf6..005e25bfb780f835a2dc83b6fcd6d5ac1218ddd3
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/route-matcher-emitter.option-conversions.cs:264

Violation in round 1: the delegate default was lost for an option that uses a registered type converter. Fixed: both branches of EmitOptionCustomTypeConversion now read DefaultValueLiteral. The probe gave Prod when --env was omitted, Dev when supplied, and Prod through --json-args {}, for both {env:Env} and {env:Env?}. Should_keep_enum_default_with_registered_converter covers it. The new fallback at this line causes the converter form of M5.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/behavior-emitter.cs:157

Violation in round 1: positional defaults did not reach the command object that behaviors receive. Fixed: EmitCommandCreation uses the same RouteArgument expression as the handler call. In the probe, behavior and handler both saw guest and 7 when the argument was omitted, including through --json-args {}. Should_pass_the_same_defaults_to_behavior_and_handler covers it.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/emitters/handler-invoker-emitter.output.cs:274

Violation in round 1: a default on a non-nullable parameter did not compile when the option's value was optional. Fixed for the reported forms: --count? {count:int?}, --count {count:int?} and --env? {env?} compile and give the default when omitted (where the flag is optional) and when given bare. The JSON path gives the default for the two optional-flag forms. Should_default_an_optional_option_value_in_argv_and_json covers it. The separate spelling {count?:int} is recorded as M6.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/models/parameter-binding.cs:9

Opportunity in round 1: two Design regions were out of date. Fixed: parameter-binding.cs says a flag defaults to "false" unless the handler parameter has a C# default, and segment-definition.cs says DefaultValueLiteral holds the property or handler parameter default.

### M5 — Severity: bug — Status: open

- Location: source/timewarp-nuru-analyzers/generators/emitters/route-matcher-emitter.option-conversions.cs:69

Violation. An explicit null default on a nullable value-type parameter now breaks the build of a route that compiled before this task. Trigger: .Map("p --count? {count:int}").WithHandler((int? count = null) => ...). The generated line is `int count = null;`, error CS0037, with no Nuru diagnostic. The same happens at line 299 for a plain enum (`--env? {env}` with `(Env? env = null)`: `global::Env env = null;`) and at line 264 for a registered converter (`--env? {env:Env}` with `(Env? env = null)`: `... : null;`). Cause: ApplyOptionDefaults now sets DefaultValueLiteral to "null", and these branches put that literal into a non-nullable local. At base dcd491a0b the literal was never set for delegates, so the local was `default` and the code compiled, although the handler got 0 or the first enum value instead of null. Lines 69 and 299 broke in the first commit of this task; line 264 broke in this fix pass. Impact: `= null` is the usual way to write an optional nullable parameter, and the card asks for the C# default to be carried through. It stays a bug because it is a regression in the card's own requirement; a single-line search of the org's master worktrees found no current use. Fix: in these three branches, declare the local as nullable when the literal is "null" (`int? count = null`), parsing into a non-nullable temp as the isNullableValueType branch already does, so the handler receives null. The parameters and command properties are already nullable. Do not simply map "null" back to `default`; that passes 0 instead of the declared null. Recurrence: routing tests for `(int? count = null)`, `(Env? env = null)` and the converter-backed form, each with the option omitted and supplied, asserting null when omitted. Checked with the scratch probe `dotnet run probe.cs`, run because the new initializers looked able to emit invalid C#.

### M6 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/emitters/handler-invoker-emitter.output.cs:298

Violation, constructed. An option written with the optional marker before the type does not compile. Trigger (constructed): --count? {count?:int} with (int count = 7); a search of the org's master worktrees found no option written this way. ParameterIsOptional is true but the type constraint has no `?`, so the local is `int count = 7;` and RouteArgument emits `count ?? 7`, error CS0019. This is older than the task: with no C# default the same route fails in the JSON path at `count = null;` (CS0037), and the base code has that same path. The positional form {count?:int} works. Fix if it is ever needed: choose the nullable branch in EmitOptionTypeConversion when ParameterIsOptional is true, not only when the constraint ends in `?`. Recurrence: a routing test for that spelling. Constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the fix delta 9378d1028..af4a07fcc: the behavior, invoker, JSON slot and option conversion emitters, the two Design region edits and the new tests. Also read the round 1 code they depend on (ApplyOptionDefaults, RebindHandlerParameters, OptionBindingMatcher, CommandClassEmitter) and the validation record in work.md. The delta fixes M1 to M4, and the new tests assert the values that matter. The shared RouteArgument helper is a sound choice because the command object and the handler call now use one expression. A scratch probe of 42 handler shapes found one regression, M5: a literal null default is placed in a non-nullable local. It also found one older, unused spelling that does not compile, M6, recorded as wontfix. Two other probe results are outside this card and are not findings: an untyped enum positional {env?} does not compile even without a default, and an int? parameter without a C# default receives 0 when a {count:int} option is omitted. The recorded build, test and audit results cover the delta. The implementer restatement matches the task.
