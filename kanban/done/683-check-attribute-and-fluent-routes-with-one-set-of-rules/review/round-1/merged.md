# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1333ef9e1dcb4699a33180ce3bd09118fe52ef65..db5323483c11443177405eae671212a9f6ce4795
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 3 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/validation/route-pattern-validator.cs:27

Violation. For attribute endpoints the member check compares names that are never emitted, so checklist item RR-parsing-06 is not met for that style. IsValid always uses CommandClassEmitter.GetParameterPropertyName and GetOptionPropertyName, but CommandClassEmitter.HasCommandClass is true only for Delegate and Method handlers. An endpoint uses its own class, and the names the generator does emit for it are the matcher locals and the __JsonBound_N members. Both failures were confirmed with the targeted probe (built analyzer DLLs, new against master). (a) Missed collision: `[Option("force")] bool Enabled` with `[Option("level")] string? Force` reports no NURU_S001, and the generated code fails with CS0102 ('__JsonBound_0' already contains a definition for 'force'), CS0128 and CS0029. (b) False rejection: `[Parameter] string Output` with `[Option("output")] string? OutputPath` has distinct properties and distinct locals (output, outputpath). It emitted and compiled on master and now fails with NURU_S001 and loses its route. The triggers are constructed (the org scan found no such endpoint). It is still raised as a blocking bug because the card explicitly scopes this constructed case and ticks it as done. Fix: compare the names actually emitted for each handler kind. For every route use the matcher local: the parameter name, ToCamelCase(LongForm ?? ShortForm) for a flag, and ParameterName for a value option. Add the command-class property names only when CommandClassEmitter.HasCommandClass(routeDefinition). Correct the Design region, which says property names are emitted for every route. Recurrence: take the local name from one shared helper used by both the route matcher and the validator, and add both cases above to generator-81.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/nuru-generator.model.cs:91

Violation: a current consumer is left broken and nothing records it. Trigger (produced): timewarp-ganda source/ganda-workspace/endpoints/workspace-repo-commands.cs:10-14 (`workspace repo add`, optional Path then optional Title) and :142-146 (`workspace repo update`, optional Title then optional Path). The targeted probe with the same shape emits a route on master and now fails with `NURU_S002: Multiple optional positional parameters create ambiguity: path, title`. Impact: ganda is on TimeWarp.Nuru 4.0.0-beta.31 and stops compiling when it takes this version. The card treats this class of input as constructed, but ganda ships it. The rule itself is what the card asks for, so do not weaken NURU_S002 or add an exemption. Fix: file a timewarp-ganda task to change those two commands (for example make the first positional required, since `add` already errors without a path, or turn the second into an option). Name that task and the break in ## Results of work.md so the release and downstream bump account for it. Recurrence: the diagnostic itself catches any further case at compile time. The regex scan of the org's master worktrees found no other affected Nuru endpoint or fluent route.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru-parsing/parsing/validation/pattern-rules.cs:70

Opportunity. One misplaced optional reports NURU_S006 once for every required segment after it. Trigger: `Map("d {a?} b c d")` gave three NURU_S006 errors at the same location in the targeted probe. The deleted validator reported only the first and stopped. Impact: duplicate errors for one mistake, and duplicate OptionalBeforeRequiredError entries in PatternException.SemanticErrors. Fix: in CheckRequired, report only the first required segment after an optional (a bool, or a flag on the tracked optional), while keeping the optional state so NURU_S002 still sees a second optional. Recurrence: assert a count of 1 for a pattern with several trailing literals.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/developer/reference/parsing-flow-dependency-analysis.md:87

Opportunity: documentation drift caused by this change. Developer docs still describe the deleted SemanticValidator and ValidationContext: parsing-flow-dependency-analysis.md:17, 61, 70, 87-89 and 140; parser-classes-syntax-vs-semantics.md:57; design/cross-cutting/error-handling.md:85, 91 and 109. parsing-flow-dependency-analysis.md:7 also says the analyzer calls PatternParser.TryParse, which it no longer does. NURU_S002 is still described as `consecutive` in user/features/analyzer.md:120, user/features/routing.md:237, developer/guides/using-analyzers.md:136, design/parser/syntax-rules.md:175 and 181, error-handling.md:95 and reference/glossary.md:171. The runtime message in source/timewarp-nuru-parsing/parsing/validation/semantic-error.cs:36 also still says `Multiple consecutive optional parameters`, while the diagnostic descriptor now says `Multiple optional positional parameters`. Impact: readers are sent to deleted types, and the parser and the generator state different rules for the same id. Fix: update these passages to PatternRules with its two consumers (PatternErrors and RoutePatternValidator), and align the S002 and S006 wording, the semantic-error.cs message included. Recurrence: a grep for the deleted type names over documentation when a type is removed.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/683-check-attribute-and-fluent-routes-with-one-set-of-rules/work.md:36

Opportunity: the recorded validation does not cover the RR-extract-11 rewrite. ### How to validate lists generator-79, generator-81 and three parser files. The change also replaced the binding path for inherited group options, derived operation members and bool-default options, and moved every fluent pattern diagnostic. No recorded run covers those. Impact: a regression in binding order, group options or operation members would not show in the record. Fix: run and record at least tests/timewarp-nuru-tests/group-options/group-options-01-basic.cs, the auto/operation-endpoint-derivation*.cs files, auto/operation-endpoint-dispatch.cs, auto/operation-camelcase-members.cs, routing/routing-33-json-args.cs, routing/routing-34-json-bind-invoke.cs, generator/generator-59-referenced-operation-endpoints.cs, and parser-03, parser-04, parser-06, parser-07, parser-09 and parser-12. Clear the runfile cache first, as the repo instructions require after generator changes. Recurrence: the CI multi-mode and standalone phases run the full set.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/nuru-generator.model.cs:84

Violation, constructed. Pattern rules are skipped when a compilation has no app. CreateGeneratorModelWithValidation returns at uniqueApps.Count == 0 before ValidatePatterns runs. The targeted probe showed a library with an invalid raw catch-all endpoint and no NuruApp reported NURU_S011 on master and reports nothing now. Trigger (constructed): the scan of org projects that reference TimeWarp.Nuru found none that declare routes without building an app. Impact: such a library learns of the error only in the consuming app. Fix if wanted: call ValidatePatterns on the endpoints before the early return. Wontfix rationale: constructed trigger, recorded once; does not block.

### M7 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/extractors/endpoint-extractor.properties.cs:124

Violation, constructed. An endpoint that overrides a virtual [GroupOption] property without repeating an attribute silently loses the option. The derived name enters seenPropertyNames, so the base property and its attribute are skipped. The targeted probe showed `--verbose` emitted on master and absent now, with no diagnostic. Trigger (constructed): a search of this repo's source, tests, samples and tools found no virtual or overridden group option, and the org scan found no endpoint option that redeclares one. Fix if wanted: skip a hidden base property only when the derived one produced a segment, or read the attribute through OverriddenProperty. Wontfix rationale: constructed trigger, recorded once; does not block.

### M8 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-analyzers/validation/model-validator.cs:24

Opportunity. Pattern diagnostics on attribute endpoints now point at the [NuruRoute] attribute instead of the offending property. The targeted probe showed NURU_S011 at the property on master and at the class attribute now. Wontfix rationale: the card directs the rules to ModelValidator, where only route-level locations exist. The route model is kept free of Roslyn locations for generator caching, and each message names the segment involved.

## Reviewer summary

Round 1 review of task 683 at db5323483. The main restructuring is sound. Fluent and attribute routes now go through one PatternRules class before emission, SemanticValidator and the second NURU_S011 check are gone, and each property yields its segment and binding as one record. The optional-value rules (NURU_S006 and NURU_S002) work across options and literals.

Five findings are open:
- M1 (bug): the member-name check is wrong for attribute endpoints. It misses a real C# name collision and rejects an endpoint that worked before.
- M2 (bug): two ganda commands, `workspace repo add` and `workspace repo update`, take two optional positionals. They will stop compiling when ganda picks up this version, and nothing records that.
- M3 (nit): one misplaced optional reports NURU_S006 once per following segment.
- M4 (suggestion): docs and one runtime message still describe the deleted validator or the old "consecutive" rule.
- M5 (suggestion): the recorded test runs do not cover the rewritten group-option and operation binding code.

Three nits are recorded as wontfix (M6, M7, M8).

What I ran: no build, test suite, audit or hook. I ran one targeted probe, a scratch console project in /tmp that feeds eight small sources to the already built Release analyzer DLLs from this worktree and from master. Its purpose was to confirm the suspected regressions, and it confirmed M1, M2, M3, M6, M7 and M8. I also ran a regex scan over the org's master worktrees for affected routes; it is approximate, not a compile. The scratch files are still in /tmp/rev683 because the hook refused a cleanup command there. An in-memory merge with current master (11 commits ahead of this branch) showed no conflicts. The implementer's goal restatement matches the task, so there is no misread to record. I changed no product or kitchen files.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5
