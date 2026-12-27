# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 5ac93493ca10e4778904d857c6d7b86460d07e9e..40eb7279e4ff3447e11ac6defe921a06f711ba86
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: skills/tw-nuru/SKILL.md:439

Opportunity (documentation drift). NURU053 now also rejects supplied instances, but the shipped text still names only factories. Trigger (produced): an agent or developer follows the tw-nuru skill, writes services.AddSingleton(new Settings()) under the default source-generated DI, and gets a NURU053 error the skill does not mention. Impact: the skill's list of reasons to choose runtime DI is incomplete for a case that is now a build error. Fix: add supplied instances (AddSingleton(instance)) beside factory delegates in the skill's Runtime DI list. In the same pass, change the NURU053 row in source/timewarp-nuru-analyzers/AnalyzerReleases.Unshipped.md:56 to the new title 'Factory or instance registration not supported'. Update the Design line in service-extractor.cs:9 ('Factory delegate registrations (NURU053)') to include instances. Correct the Purpose lines of extension-method-lowerer.registration.cs and extension-method-lowerer.helpers.cs, which still claim type resolution and argument checks that moved to ServiceExtractor. Recurrence: none needed beyond editing the text.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-analyzers/generators/models/service-definition.cs:67

Opportunity (deletion). ServiceDefinition.Singleton, Scoped and Transient have no callers in source/ or tests/. This change had to edit all three to map isFactoryRegistration to ServiceRegistrationKind. Trigger: any future caller of these methods can pass only a bool, so it cannot state the new Instance kind and would record an instance as Type or Factory. Impact: about 50 lines of dead code keep the two-valued model that RR-extract-03 replaced. Fix: delete the three static methods; every real construction already uses the primary constructor. Recurrence: with one constructor taking ServiceRegistrationKind, the lossy bool cannot be written.

### M3 — Severity: nit — Status: open

- Location: source/timewarp-nuru-analyzers/generators/extractors/service-extractor.chain-and-logging.cs:132

Opportunity (duplicate). The card says to use one helper that returns the semantic model of a node's own file. SemanticModelExtensions.ForNode replaced the three copies the card lists, but two identical hand-written copies remain in the same ServiceExtractor partial class: service-extractor.chain-and-logging.cs:132-134 and service-extractor.http-clients.cs:102-104. Trigger: both method-group paths (AddLogging and AddHttpClient) still compare SyntaxTree and call Compilation.GetSemanticModel inline. Impact: no wrong behavior today, but the rule still lives in three places. Fix: replace both with semanticModel.ForNode(methodSyntaxNode). Recurrence: after that, ForNode is the only place in the analyzer project that contains semanticModel.Compilation.GetSemanticModel, so a search finds any new copy.

### M4 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/emitters/service-resolver-emitter.cs:136

Violation, constructed. FindService now skips every factory and instance registration, and the runtime DI branch of ResolveServiceExpression uses the same lookup to learn a service's lifetime. Trigger (constructed): UseMicrosoftDependencyInjection() with AddSessionScoped<T>(factory) or AddSessionScoped(instance). A search of the org worktrees found no AddSessionScoped call outside the nuru repo, and no nuru test or sample passes it a factory or instance. Impact: the generated code calls GetResolutionProvider instead of GetServiceProvider, against this file's Design rule that session-scoped services stay on the root provider. Before this change such registrations were found and used the root provider. No observable failure was found, from reading the code only: NuruSessionCache still builds from the root provider, and NuruCommandLease.ReleaseSessionInstances removes tracked session instances before the command scope is disposed. Fix if it is ever touched: have the runtime DI branch look up the lifetime without the CanConstruct filter. Recurrence: a generator-51 REPL case with a session-scoped factory under runtime DI. Constructed trigger, recorded once; does not block.

## Reviewer notes

I reviewed the full diff from the merge base to 40eb7279e, plus the code it reaches: the validator, the service resolver, handler invoker and runtime DI emitters, the DSL interpreter, the add-on lowerer, the decompiler, and the runtime session cache and command lease. I read the recorded results and did not run any gates.

RR-extract-01: both named loops now bind with the model of the declaration's own file. The interpreter swaps its model while evaluating the right side of a field assignment and restores it in a finally block, so nested evaluation also binds correctly. The new test puts the builder assignment, the build and RunAsync across two partial files.

RR-extract-02: service and implementation types stay as symbols through lowering, and the name-based lookup is gone. Open generics, type parameters and error types still fail closed. Decompiled bodies are bound with accessibility ignored, and accessibility is then checked from the app compilation, so NURU054 still has a symbol to report.

RR-extract-03: one rule, GetRegistrationKind, serves both direct registrations and lowered methods. It reads the bound parameter, so method-group factories are recognized and an explicit collection argument is skipped. Instances and factories are reported as NURU053 and are not constructed. No caller in the nuru samples or tests relied on an instance under source-generated DI.

RR-extract-10: the method is matched in the lib assembly by declaration id, and the matched token is used for the body check, the cache key and the decompile. When nothing matches, lowering is refused. The test inserts a decoy overload ahead of the wanted one.

Conclusion: the behavior is correct for the inputs I traced. The open items are documentation drift, dead factory methods and two leftover copies of the helper. One constructed nit is recorded as wontfix.
