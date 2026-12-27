# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3b8f83cc4f075fc93de17cd239e11ebabea42e2a..cc610b5af06d6fa8d5db831fa2e4c12763fdcc5b
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-nuru-analyzers/generators/emitters/interceptor-emitter.services.cs:312

Violation. IOptions<T> on a service or behavior constructor is bound without [ConfigurationKey] and without its IValidateOptions<T>. The new call passes GetConfigurationSectionKey(innerType), which is only the type name minus Options, and null for the validator. Trigger (produced shape): a service or behavior takes IOptions<ApiSettings> where ApiSettings has [ConfigurationKey("Api")], as in samples/endpoints/07-configuration/basics/models/api-settings.cs. The field reads section "ApiSettings", finds nothing and silently holds defaults, while a handler in the same app reads "Api". A type with a validator is handed over unvalidated. Impact: wrong settings with no diagnostic, and two rules for the same type; the Design region of endpoint-extractor.handler.cs and that of service-resolver-emitter.cs state one shared rule. The data is lost earlier: dsl-interpreter.behaviors.cs:115 calls ParameterBinding.FromService without the key or validator, and ConstructorParameter has no place for either. Fix: extract both with HandlerExtractor.CreateServiceBinding (which needs the compilation) for behavior dependencies, carry the same two facts on ConstructorParameter, and emit through TryDescribeBoundOptions so the type-name fallback is not a second path. Also update documentation/user/features/configuration.md:63, which names only endpoint Handler constructors. Recurrence: extend the generator-67 options test with a [ConfigurationKey] type and a validator, for both a service and a behavior.

### M2 — Severity: bug — Status: open

- Location: source/timewarp-nuru-analyzers/generators/emitters/interceptor-emitter.services.cs:309

Violation. Constructor IOptions<T> values are bound eagerly inside EnsureServicesInitializedLocked. EmitMethodBody calls that at the start of every run, before help, route matching and built-ins. Trigger (produced): a malformed value in appsettings, such as text in an int property, for an options type that only one service uses. Get<T>() throws, so --help, --version and unrelated routes all fail. Once M1 adds validators, a failing validator would do the same. In a compilation with several apps, every app binds the options of every source-gen app, because frameworkServiceTypes is shared. Impact: this breaks the Design rule in this same file (a call that never reaches a service never constructs it) and the lazy binding pinned by configuration-01-validate-on-start.cs. Fix: keep the app's configuration in app state and bind each IOptions<T> on first read, through a __Resolve-style accessor under the init lock that GetFieldRead calls. Recurrence: a test where a service takes IOptions<T> with an invalid value, asserting that another route and --version still succeed and that the route using the service fails.

### M3 — Severity: bug — Status: open

- Location: source/timewarp-nuru-analyzers/generators/emitters/behavior-emitter.cs:277

Violation. A disposable transient nested inside a behavior's transient dependency is never disposed. Behaviors moved from ServiceResolveMode.Command, which wraps every constructed level in __TrackCommand, to ProcessInit, where ServiceScopeExpressions.TrackMethod returns an empty string. Only the outermost instance gets the explicit __State.Own. Trigger: a behavior takes transient A, and A takes transient B, which is IDisposable. The emitted code is __State.Own(new A(new B())), so B is never owned. Before this change B was tracked, though it was released too early. Impact: buffered writers or handles held by B are not flushed or closed when the app is disposed. Singleton and process-scoped resolvers already have the same gap, because they use the same mode. Fix: make TrackMethod return "__State.Own" for ProcessInit so every level is owned, then delete the explicit __State.Own wrappers here and in EmitSourceGenScopeMethods so nothing is owned twice. Check the transient problem renderer in handler-invoker-emitter.command.cs:228, which also uses ProcessInit and would then add an owned disposable on each render. Recurrence: extend generator-15b with a transient dependency that has a disposable transient dependency, and assert it is disposed once with the app.

### M4 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-analyzers/validation/service-validator.cs:207

Opportunity. The change leaves dead code in the validator. The parameter onlyBoundOptionsResolve of ValidateServiceRequirement is no longer read and no caller passes it. In ValidateServiceConstructorDependencies, the IsLoggingServiceType and IsBoundOptionsType branches (lines 253 to 257) cannot be reached with an effect, because FrameworkServices.IsFrameworkServiceType on line 250 now covers both. Trigger: any read of these lines. Impact: the parameter suggests that behaviors still have a separate options rule, and the framework-type fact is stated twice. Fix: delete the parameter and the two redundant branches. Recurrence: RCS1163 (unused parameter) is already set to warning in .editorconfig.

### M5 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/models/framework-services.cs:41

Violation, constructed. A user type named IOptions<T> in the global namespace is treated as the framework type. IsFrameworkServiceType strips global:: and then calls TryGetOptionsInnerType, which also accepts the bare prefix "IOptions<". IsBoundOptionsType has the same bare match. Trigger (constructed): a repository declares its own IOptions<T> with no namespace; I know of no org repo that does. Impact: the type passes validation without a registration, and the generated assignment from Options.Create does not compile. Fix: match only Microsoft.Extensions.Options.IOptions< here. Recurrence: a generator-67 case with a global-namespace IOptions<T>. Rationale for wontfix: constructed trigger, recorded once; does not block.

## Reviewer notes

I reviewed the full source and test diff from 3b8f83cc4 to cc610b5af, plus the code it reaches: the behavior, service and options extractors, the service and logger expression helpers, the scope and runtime DI emitters, the dispatch method body, the validator, the configuration documentation, and the generated file on disk for generator-15b.

RR-emit-03 is fixed. Runtime DI behaviors resolve from GetServiceProvider for their own app index, and source-gen behaviors use app fields and process-lifetime resolvers. The per-app index matches the provider suffix, and the updated generator-15b test asserts that the scoped dependency survives a second isolated call and is disposed with the app. The switch to process-lifetime resolution loses disposal of nested transients (M3).

RR-gen-model-05 is fixed for namespaced types. IConfigurationSection and ILoggerProvider are no longer treated as framework types, and the dead ILogger and options branches of GetInitExpression are gone. A bare IOptions< match remains for global-namespace types, which is a constructed case (M5).

RR-parsing-11 is fixed. Monitor and snapshot options are reported for services (NURU051) and behaviors (NURU050). The bound IOptions<T> that replaces the old null has two defects: it ignores the configuration key and validator (M1), and it binds before routing (M2). The validator keeps an unused parameter and redundant branches (M4).

The recorded results cover the build, the two changed test files and the audit. They do not record a full test run. I ran no gates and no targeted command. No test was weakened: the exit-code assertions in generator-15b are stricter than before.
