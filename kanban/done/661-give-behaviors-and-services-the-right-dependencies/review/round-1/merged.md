# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3b8f83cc4f075fc93de17cd239e11ebabea42e2a..cc610b5af06d6fa8d5db831fa2e4c12763fdcc5b
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 3 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/interceptor-emitter.services.cs:312

Violation. IOptions<T> on a service or behavior constructor is bound without [ConfigurationKey] and without its IValidateOptions<T>. The new call passes GetConfigurationSectionKey(innerType), which is only the type name minus Options, and null for the validator. Trigger (produced shape): a service or behavior takes IOptions<ApiSettings> where ApiSettings has [ConfigurationKey("Api")], as in samples/endpoints/07-configuration/basics/models/api-settings.cs. The field reads section "ApiSettings", finds nothing and silently holds defaults, while a handler in the same app reads "Api". A type with a validator is handed over unvalidated. Impact: wrong settings with no diagnostic, and two rules for the same type; the Design region of endpoint-extractor.handler.cs and that of service-resolver-emitter.cs state one shared rule. The data is lost earlier: dsl-interpreter.behaviors.cs:115 calls ParameterBinding.FromService without the key or validator, and ConstructorParameter has no place for either. Fix: extract both with HandlerExtractor.CreateServiceBinding (which needs the compilation) for behavior dependencies, carry the same two facts on ConstructorParameter, and emit through TryDescribeBoundOptions so the type-name fallback is not a second path. Also update documentation/user/features/configuration.md:63, which names only endpoint Handler constructors. Recurrence: extend the generator-67 options test with a [ConfigurationKey] type and a validator, for both a service and a behavior.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/interceptor-emitter.services.cs:309

Violation. Constructor IOptions<T> values are bound eagerly inside EnsureServicesInitializedLocked. EmitMethodBody calls that at the start of every run, before help, route matching and built-ins. Trigger (produced): a malformed value in appsettings, such as text in an int property, for an options type that only one service uses. Get<T>() throws, so --help, --version and unrelated routes all fail. Once M1 adds validators, a failing validator would do the same. In a compilation with several apps, every app binds the options of every source-gen app, because frameworkServiceTypes is shared. Impact: this breaks the Design rule in this same file (a call that never reaches a service never constructs it) and the lazy binding pinned by configuration-01-validate-on-start.cs. Fix: keep the app's configuration in app state and bind each IOptions<T> on first read, through a __Resolve-style accessor under the init lock that GetFieldRead calls. Recurrence: a test where a service takes IOptions<T> with an invalid value, asserting that another route and --version still succeed and that the route using the service fails.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/behavior-emitter.cs:277

Violation. A disposable transient nested inside a behavior's transient dependency is never disposed. Behaviors moved from ServiceResolveMode.Command, which wraps every constructed level in __TrackCommand, to ProcessInit, where ServiceScopeExpressions.TrackMethod returns an empty string. Only the outermost instance gets the explicit __State.Own. Trigger: a behavior takes transient A, and A takes transient B, which is IDisposable. The emitted code is __State.Own(new A(new B())), so B is never owned. Before this change B was tracked, though it was released too early. Impact: buffered writers or handles held by B are not flushed or closed when the app is disposed. Singleton and process-scoped resolvers already have the same gap, because they use the same mode. Fix: make TrackMethod return "__State.Own" for ProcessInit so every level is owned, then delete the explicit __State.Own wrappers here and in EmitSourceGenScopeMethods so nothing is owned twice. Check the transient problem renderer in handler-invoker-emitter.command.cs:228, which also uses ProcessInit and would then add an owned disposable on each render. Recurrence: extend generator-15b with a transient dependency that has a disposable transient dependency, and assert it is disposed once with the app.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/validation/service-validator.cs:207

Opportunity. The change leaves dead code in the validator. The parameter onlyBoundOptionsResolve of ValidateServiceRequirement is no longer read and no caller passes it. In ValidateServiceConstructorDependencies, the IsLoggingServiceType and IsBoundOptionsType branches (lines 253 to 257) cannot be reached with an effect, because FrameworkServices.IsFrameworkServiceType on line 250 now covers both. Trigger: any read of these lines. Impact: the parameter suggests that behaviors still have a separate options rule, and the framework-type fact is stated twice. Fix: delete the parameter and the two redundant branches. Recurrence: RCS1163 (unused parameter) is already set to warning in .editorconfig.

### M5 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/models/framework-services.cs:41

Violation, constructed. A user type named IOptions<T> in the global namespace is treated as the framework type. IsFrameworkServiceType strips global:: and then calls TryGetOptionsInnerType, which also accepts the bare prefix "IOptions<". IsBoundOptionsType has the same bare match. Trigger (constructed): a repository declares its own IOptions<T> with no namespace; I know of no org repo that does. Impact: the type passes validation without a registration, and the generated assignment from Options.Create does not compile. Fix: match only Microsoft.Extensions.Options.IOptions< here. Recurrence: a generator-67 case with a global-namespace IOptions<T>. Rationale for wontfix: constructed trigger, recorded once; does not block.

## Reviewer summary

I reviewed commit cc610b5af against the task card and the implementer's restated goal. The restatement matches the card, so there is no misread to record.

The three card items are in place:
- Behaviors now resolve from their own app's root provider under runtime DI, or from app fields and process-lifetime resolvers under source-gen DI. The generated file on disk for generator-15b shows this for both modes.
- Framework types are matched by full name.
- An unregistered IOptionsMonitor<T> or IOptionsSnapshot<T> in a service constructor now reports NURU051.

The problems are in what the change added around those items. Service and behavior constructors now receive a bound IOptions<T>, but:
- The binding ignores [ConfigurationKey] and IValidateOptions<T>, so it can silently read the wrong section or skip validation (M1).
- It runs at the start of every command, before route matching, so one malformed setting breaks every command, including --help (M2).
- Moving behaviors to process-lifetime resolution also means a disposable nested inside a transient dependency is never disposed (M3).

There is also dead code to delete (M4). One constructed nit is recorded as wontfix (M5).

I ran no build, tests or audit. M1 to M3 come from reading the generator source, not from running a reproduction. The recorded results cover the two changed test files, the build and the audit; they record no full test run, so CI is the check on the other generator tests. I added a short round 1 note to the Results in work.md. A fix pass is needed for M1 to M4.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
