# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1333ef9e1dcb4699a33180ce3bd09118fe52ef65..db5323483c11443177405eae671212a9f6ce4795
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-nuru-analyzers/validation/route-pattern-validator.cs:27

Violation. For attribute endpoints the member check compares names that are never emitted, so checklist item RR-parsing-06 is not met for that style. IsValid always uses CommandClassEmitter.GetParameterPropertyName and GetOptionPropertyName, but CommandClassEmitter.HasCommandClass is true only for Delegate and Method handlers. An endpoint uses its own class, and the names the generator does emit for it are the matcher locals and the __JsonBound_N members. Both failures were confirmed with the targeted probe (built analyzer DLLs, new against master). (a) Missed collision: `[Option("force")] bool Enabled` with `[Option("level")] string? Force` reports no NURU_S001, and the generated code fails with CS0102 ('__JsonBound_0' already contains a definition for 'force'), CS0128 and CS0029. (b) False rejection: `[Parameter] string Output` with `[Option("output")] string? OutputPath` has distinct properties and distinct locals (output, outputpath). It emitted and compiled on master and now fails with NURU_S001 and loses its route. The triggers are constructed (the org scan found no such endpoint). It is still raised as a blocking bug because the card explicitly scopes this constructed case and ticks it as done. Fix: compare the names actually emitted for each handler kind. For every route use the matcher local: the parameter name, ToCamelCase(LongForm ?? ShortForm) for a flag, and ParameterName for a value option. Add the command-class property names only when CommandClassEmitter.HasCommandClass(routeDefinition). Correct the Design region, which says property names are emitted for every route. Recurrence: take the local name from one shared helper used by both the route matcher and the validator, and add both cases above to generator-81.

### M2 — Severity: bug — Status: open

- Location: source/timewarp-nuru-analyzers/generators/nuru-generator.model.cs:91

Violation: a current consumer is left broken and nothing records it. Trigger (produced): timewarp-ganda source/ganda-workspace/endpoints/workspace-repo-commands.cs:10-14 (`workspace repo add`, optional Path then optional Title) and :142-146 (`workspace repo update`, optional Title then optional Path). The targeted probe with the same shape emits a route on master and now fails with `NURU_S002: Multiple optional positional parameters create ambiguity: path, title`. Impact: ganda is on TimeWarp.Nuru 4.0.0-beta.31 and stops compiling when it takes this version. The card treats this class of input as constructed, but ganda ships it. The rule itself is what the card asks for, so do not weaken NURU_S002 or add an exemption. Fix: file a timewarp-ganda task to change those two commands (for example make the first positional required, since `add` already errors without a path, or turn the second into an option). Name that task and the break in ## Results of work.md so the release and downstream bump account for it. Recurrence: the diagnostic itself catches any further case at compile time. The regex scan of the org's master worktrees found no other affected Nuru endpoint or fluent route.

### M3 — Severity: nit — Status: open

- Location: source/timewarp-nuru-parsing/parsing/validation/pattern-rules.cs:70

Opportunity. One misplaced optional reports NURU_S006 once for every required segment after it. Trigger: `Map("d {a?} b c d")` gave three NURU_S006 errors at the same location in the targeted probe. The deleted validator reported only the first and stopped. Impact: duplicate errors for one mistake, and duplicate OptionalBeforeRequiredError entries in PatternException.SemanticErrors. Fix: in CheckRequired, report only the first required segment after an optional (a bool, or a flag on the tracked optional), while keeping the optional state so NURU_S002 still sees a second optional. Recurrence: assert a count of 1 for a pattern with several trailing literals.

### M4 — Severity: suggestion — Status: open

- Location: documentation/developer/reference/parsing-flow-dependency-analysis.md:87

Opportunity: documentation drift caused by this change. Developer docs still describe the deleted SemanticValidator and ValidationContext: parsing-flow-dependency-analysis.md:17, 61, 70, 87-89 and 140; parser-classes-syntax-vs-semantics.md:57; design/cross-cutting/error-handling.md:85, 91 and 109. parsing-flow-dependency-analysis.md:7 also says the analyzer calls PatternParser.TryParse, which it no longer does. NURU_S002 is still described as `consecutive` in user/features/analyzer.md:120, user/features/routing.md:237, developer/guides/using-analyzers.md:136, design/parser/syntax-rules.md:175 and 181, error-handling.md:95 and reference/glossary.md:171. The runtime message in source/timewarp-nuru-parsing/parsing/validation/semantic-error.cs:36 also still says `Multiple consecutive optional parameters`, while the diagnostic descriptor now says `Multiple optional positional parameters`. Impact: readers are sent to deleted types, and the parser and the generator state different rules for the same id. Fix: update these passages to PatternRules with its two consumers (PatternErrors and RoutePatternValidator), and align the S002 and S006 wording, the semantic-error.cs message included. Recurrence: a grep for the deleted type names over documentation when a type is removed.

### M5 — Severity: suggestion — Status: open

- Location: kanban/in-progress/683-check-attribute-and-fluent-routes-with-one-set-of-rules/work.md:36

Opportunity: the recorded validation does not cover the RR-extract-11 rewrite. ### How to validate lists generator-79, generator-81 and three parser files. The change also replaced the binding path for inherited group options, derived operation members and bool-default options, and moved every fluent pattern diagnostic. No recorded run covers those. Impact: a regression in binding order, group options or operation members would not show in the record. Fix: run and record at least tests/timewarp-nuru-tests/group-options/group-options-01-basic.cs, the auto/operation-endpoint-derivation*.cs files, auto/operation-endpoint-dispatch.cs, auto/operation-camelcase-members.cs, routing/routing-33-json-args.cs, routing/routing-34-json-bind-invoke.cs, generator/generator-59-referenced-operation-endpoints.cs, and parser-03, parser-04, parser-06, parser-07, parser-09 and parser-12. Clear the runfile cache first, as the repo instructions require after generator changes. Recurrence: the CI multi-mode and standalone phases run the full set.

### M6 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/nuru-generator.model.cs:84

Violation, constructed. Pattern rules are skipped when a compilation has no app. CreateGeneratorModelWithValidation returns at uniqueApps.Count == 0 before ValidatePatterns runs. The targeted probe showed a library with an invalid raw catch-all endpoint and no NuruApp reported NURU_S011 on master and reports nothing now. Trigger (constructed): the scan of org projects that reference TimeWarp.Nuru found none that declare routes without building an app. Impact: such a library learns of the error only in the consuming app. Fix if wanted: call ValidatePatterns on the endpoints before the early return. Wontfix rationale: constructed trigger, recorded once; does not block.

### M7 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/extractors/endpoint-extractor.properties.cs:124

Violation, constructed. An endpoint that overrides a virtual [GroupOption] property without repeating an attribute silently loses the option. The derived name enters seenPropertyNames, so the base property and its attribute are skipped. The targeted probe showed `--verbose` emitted on master and absent now, with no diagnostic. Trigger (constructed): a search of this repo's source, tests, samples and tools found no virtual or overridden group option, and the org scan found no endpoint option that redeclares one. Fix if wanted: skip a hidden base property only when the derived one produced a segment, or read the attribute through OverriddenProperty. Wontfix rationale: constructed trigger, recorded once; does not block.

### M8 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/validation/model-validator.cs:24

Opportunity. Pattern diagnostics on attribute endpoints now point at the [NuruRoute] attribute instead of the offending property. The targeted probe showed NURU_S011 at the property on master and at the class attribute now. Wontfix rationale: the card directs the rules to ModelValidator, where only route-level locations exist. The route model is kept free of Roslyn locations for generator caching, and each message names the segment involved.

## Reviewer notes

Reviewed the full diff against master, the task card, the goal restatement and the recorded results, plus the code the change reaches: the matcher, command-construction, JSON-args and command-class emitters, the IR builders, route location lookup, endpoint filtering and the existing parser and generator tests.

What holds: the positional, alias, separator, catch-all and raw rules in PatternRules match the deleted validator apart from the intended changes. Invalid fluent and attribute routes are removed before emission while valid neighbours still emit. Segments and bindings are now extracted and reordered as pairs. Option names, types and flag detection come from the segment, which removes the duplicated name helpers. The goal restatement matches the card. A trial merge with current master has no conflicts.

What does not hold: the member-name check uses command-class property names for endpoints that have no command class, so it both misses and invents collisions (M1). The stricter second-optional rule breaks two shipping ganda commands and nothing records it (M2). NURU_S006 repeats for one mistake (M3), documentation and one runtime message are stale (M4), and the recorded tests do not exercise the rewritten group-option and operation bindings (M5). Three smaller behaviour differences are recorded as wontfix (M6, M7, M8).

Targeted command: a scratch console project in /tmp ran eight small sources through the built Release analyzer DLLs of this worktree and of master, to confirm the suspected regressions. No build of the repo, test suite, audit or hook was run.
