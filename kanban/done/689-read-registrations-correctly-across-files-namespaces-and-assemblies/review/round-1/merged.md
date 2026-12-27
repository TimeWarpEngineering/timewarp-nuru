# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 5ac93493ca10e4778904d857c6d7b86460d07e9e..40eb7279e4ff3447e11ac6defe921a06f711ba86
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 1 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: skills/tw-nuru/SKILL.md:439

Opportunity (documentation drift). NURU053 now also rejects supplied instances, but the shipped text still names only factories. Trigger (produced): an agent or developer follows the tw-nuru skill, writes services.AddSingleton(new Settings()) under the default source-generated DI, and gets a NURU053 error the skill does not mention. Impact: the skill's list of reasons to choose runtime DI is incomplete for a case that is now a build error. Fix: add supplied instances (AddSingleton(instance)) beside factory delegates in the skill's Runtime DI list. In the same pass, change the NURU053 row in source/timewarp-nuru-analyzers/AnalyzerReleases.Unshipped.md:56 to the new title 'Factory or instance registration not supported'. Update the Design line in service-extractor.cs:9 ('Factory delegate registrations (NURU053)') to include instances. Correct the Purpose lines of extension-method-lowerer.registration.cs and extension-method-lowerer.helpers.cs, which still claim type resolution and argument checks that moved to ServiceExtractor. Recurrence: none needed beyond editing the text.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/models/service-definition.cs:67

Opportunity (deletion). ServiceDefinition.Singleton, Scoped and Transient have no callers in source/ or tests/. This change had to edit all three to map isFactoryRegistration to ServiceRegistrationKind. Trigger: any future caller of these methods can pass only a bool, so it cannot state the new Instance kind and would record an instance as Type or Factory. Impact: about 50 lines of dead code keep the two-valued model that RR-extract-03 replaced. Fix: delete the three static methods; every real construction already uses the primary constructor. Recurrence: with one constructor taking ServiceRegistrationKind, the lossy bool cannot be written.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/extractors/service-extractor.chain-and-logging.cs:132

Opportunity (duplicate). The card says to use one helper that returns the semantic model of a node's own file. SemanticModelExtensions.ForNode replaced the three copies the card lists, but two identical hand-written copies remain in the same ServiceExtractor partial class: service-extractor.chain-and-logging.cs:132-134 and service-extractor.http-clients.cs:102-104. Trigger: both method-group paths (AddLogging and AddHttpClient) still compare SyntaxTree and call Compilation.GetSemanticModel inline. Impact: no wrong behavior today, but the rule still lives in three places. Fix: replace both with semanticModel.ForNode(methodSyntaxNode). Recurrence: after that, ForNode is the only place in the analyzer project that contains semanticModel.Compilation.GetSemanticModel, so a search finds any new copy.

### M4 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/service-resolver-emitter.cs:136

Violation, constructed. FindService now skips every factory and instance registration, and the runtime DI branch of ResolveServiceExpression uses the same lookup to learn a service's lifetime. Trigger (constructed): UseMicrosoftDependencyInjection() with AddSessionScoped<T>(factory) or AddSessionScoped(instance). A search of the org worktrees found no AddSessionScoped call outside the nuru repo, and no nuru test or sample passes it a factory or instance. Impact: the generated code calls GetResolutionProvider instead of GetServiceProvider, against this file's Design rule that session-scoped services stay on the root provider. Before this change such registrations were found and used the root provider. No observable failure was found, from reading the code only: NuruSessionCache still builds from the root provider, and NuruCommandLease.ReleaseSessionInstances removes tracked session instances before the command scope is disposed. Fix if it is ever touched: have the runtime DI branch look up the lifetime without the CanConstruct filter. Recurrence: a generator-51 REPL case with a session-scoped factory under runtime DI. Constructed trigger, recorded once; does not block.

## Reviewer summary

Round 1 review of task 689 at 40eb7279e found no bugs. All four card items (RR-extract-01, 02, 03 and 10) are implemented as asked, and the implementer's restatement matches the card, so there is no misread to record.

Three small cleanups are open for a fix pass:
- M1: the shipped docs and Design regions still say only factories are unsupported by source-generated DI. Supplied instances now also fail with NURU053.
- M2: three unused ServiceDefinition factory methods carry a bool that cannot express the new Instance kind.
- M3: two hand-written copies of the new semantic-model helper remain in ServiceExtractor.

One nit, M4, is recorded as wontfix. Under runtime DI, session-scoped services registered with a factory or an instance now resolve through the command scope instead of the root provider. That goes against a Design rule, but the command lease still stops the session instance from being disposed, so I found no observable failure. My search found no org code outside the nuru repo that calls AddSessionScoped, and no nuru test or sample that calls it with a factory or instance.

I ran no build, test or audit. This review rests on reading the diff, its call sites and the recorded results: a clean build, generator-42 with 10 passed, generator-82 with 4 passed, and an audit with 0 failures. The recorded test runs cover only those two files, so CI is the first recorded full-suite run for the changed emitters. I added a Review section to work.md Results; the disposition is pending the fix pass.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
