# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 40eb7279e4ff3447e11ac6defe921a06f711ba86..4b8b755752c8ea50cf9eb2f6aebfce6fa352fd6a
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: skills/tw-nuru/SKILL.md:439

Opportunity (documentation drift). NURU053 also rejects supplied instances, but the shipped text named only factories. Fixed: the skill's Runtime DI list now names services.AddSingleton(instance), the NURU053 row in AnalyzerReleases.Unshipped.md matches the descriptor title, the Design line in service-extractor.cs names supplied instances, and the Purpose lines of the two ExtensionMethodLowerer partials describe what those files now contain.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/models/service-definition.cs:67

Opportunity (deletion). ServiceDefinition.Singleton, Scoped and Transient had no callers and carried a bool that could not state the Instance kind. Fixed: all three are deleted, and a search of the .cs files finds no remaining reference. Construction goes through the primary constructor, which takes ServiceRegistrationKind.

### M3 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/extractors/service-extractor.chain-and-logging.cs:132

Opportunity (duplicate). Two hand-written copies of the semantic model selection remained in ServiceExtractor. Fixed: the logging and HTTP client method-group paths both call semanticModel.ForNode(methodSyntaxNode), with the same behavior as before. semantic-model-extensions.cs is now the only place in the analyzer project that calls semanticModel.Compilation.GetSemanticModel.

### M4 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/emitters/service-resolver-emitter.cs:136

Violation, constructed. FindService skips factory and instance registrations, and the runtime DI branch of ResolveServiceExpression uses the same lookup to learn a service's lifetime. Trigger (constructed): UseMicrosoftDependencyInjection() with AddSessionScoped given a factory or an instance; round 1 found no org code that does this. Impact: the generated code calls GetResolutionProvider instead of GetServiceProvider, against this file's Design rule; round 1 found no observable failure. Fix if it is ever touched: look up the lifetime in the runtime DI branch without the CanConstruct filter. Recurrence: a generator-51 REPL case with a session-scoped factory under runtime DI. Rationale for wontfix: constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the fix delta 40eb7279e..4b8b75575 against M1 to M4, the card, the implementer restatement and the updated Results record. The delta edits documentation and comments, deletes three unused factory methods, and replaces two inline semantic model selections with the shared ForNode helper. I read ForNode and both call sites: the replacement is equivalent to the removed code. Searches found no remaining callers of the deleted methods and no other copy of the selection logic. The NURU053 release row matches the descriptor title. The recorded build, the four generator test files and the audit cover the delta. M1, M2 and M3 are fixed, M4 stays wontfix as a constructed trigger, and there are no new findings. The restatement matches the card.
