# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 40eb7279e4ff3447e11ac6defe921a06f711ba86..4b8b755752c8ea50cf9eb2f6aebfce6fa352fd6a
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-nuru/SKILL.md:439

Opportunity (documentation drift). NURU053 also rejects supplied instances, but the shipped text named only factories. Fixed: the skill's Runtime DI list now names services.AddSingleton(instance), the NURU053 row in AnalyzerReleases.Unshipped.md matches the descriptor title, the Design line in service-extractor.cs names supplied instances, and the Purpose lines of the two ExtensionMethodLowerer partials describe what those files now contain.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/models/service-definition.cs:67

Opportunity (deletion). ServiceDefinition.Singleton, Scoped and Transient had no callers and carried a bool that could not state the Instance kind. Fixed: all three are deleted, and a search of the .cs files finds no remaining reference. Construction goes through the primary constructor, which takes ServiceRegistrationKind.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/extractors/service-extractor.chain-and-logging.cs:132

Opportunity (duplicate). Two hand-written copies of the semantic model selection remained in ServiceExtractor. Fixed: the logging and HTTP client method-group paths both call semanticModel.ForNode(methodSyntaxNode), with the same behavior as before. semantic-model-extensions.cs is now the only place in the analyzer project that calls semanticModel.Compilation.GetSemanticModel.

### M4 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/emitters/service-resolver-emitter.cs:136

Violation, constructed. FindService skips factory and instance registrations, and the runtime DI branch of ResolveServiceExpression uses the same lookup to learn a service's lifetime. Trigger (constructed): UseMicrosoftDependencyInjection() with AddSessionScoped given a factory or an instance; round 1 found no org code that does this. Impact: the generated code calls GetResolutionProvider instead of GetServiceProvider, against this file's Design rule; round 1 found no observable failure. Fix if it is ever touched: look up the lifetime in the runtime DI branch without the CanConstruct filter. Recurrence: a generator-51 REPL case with a session-scoped factory under runtime DI. Rationale for wontfix: constructed trigger, recorded once; does not block.

## Reviewer summary

Round 2 review of task 689 covered the fix delta 40eb7279e..4b8b75575. M1, M2 and M3 are fixed, I found no new problems, and nothing is open.

- M1: the tw-nuru skill, the NURU053 release row and the extractor comments now cover supplied instances as well as factories.
- M2: the three unused ServiceDefinition factory methods are gone, and a search found no remaining callers.
- M3: the logging and HTTP client method-group paths now use the shared ForNode helper, which is the only place in the analyzer project that calls semanticModel.Compilation.GetSemanticModel.
- M4 stays wontfix: its trigger is constructed and round 1 found no observable failure.

The disposition is accepted-exceptions, for M4 only. I updated the Review section of work.md with the final counts and left it unstaged for the host. The implementer's restatement matches the card, so there is no misread to record.

I ran no build, test or audit. The recorded results for the fix pass are a clean build, generator tests 42, 44, 68 and 82 passing (10, 2, 8 and 4), and an audit with 0 failures and 3 warnings. No full test suite run is recorded, and generator-17 was left to CI, so CI should be green before merge. The branch was 16 commits behind its base when I checked, without a fetch.
