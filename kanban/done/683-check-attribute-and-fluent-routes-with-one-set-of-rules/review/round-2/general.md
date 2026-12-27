# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: db5323483c11443177405eae671212a9f6ce4795..1640de00c97717340bc3d89937765a318f3285b5
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/validation/route-pattern-validator.cs:19

Violation, fixed in bc41f275c. The member check compared names that attribute endpoints never emit, so it missed a real collision and rejected a valid endpoint. IsValid now checks matcher locals for every route (CamelCaseName for parameters, RouteMatcherEmitter.GetOptionLocalName for options). It checks command property names only when CommandClassEmitter.HasCommandClass is true. The three option parsing emitters and the JSON after-match emitter use the same GetOptionLocalName helper. The Design region is corrected. generator-81 Should_check_endpoint_locals_without_synthesizing_command_properties covers both round 1 cases, and the record shows 10 passing tests in that file.

### M2 — Severity: bug — Status: fixed

- Location: kanban/in-progress/683-check-attribute-and-fluent-routes-with-one-set-of-rules/work.md:42

Violation, fixed. The ganda commands `workspace repo add` and `workspace repo update` declare two optional positionals and will fail with NURU_S002 on upgrade. timewarp-ganda task 954 now exists in to-do, its commit 05c2737 is on origin/master, and its checklist covers both commands. ## Results names the task and says to do it before Ganda upgrades from 4.0.0-beta.31. The rule was not weakened.

### M3 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-parsing/parsing/validation/pattern-rules.cs:72

Opportunity, fixed in bc41f275c. One misplaced optional reported NURU_S006 for every later required segment. CheckRequired now reports only the first one, and the flag resets when a new optional appears, so NURU_S002 still sees a second optional. parser-03 asserts exactly two errors for `move {from?} now to here {dest?}`, and generator-81 asserts the count with several trailing literals.

### M4 — Severity: suggestion — Status: fixed

- Location: documentation/developer/reference/parsing-flow-dependency-analysis.md:85

Opportunity, fixed in bc41f275c. The listed developer and user docs now describe PatternRules, PatternErrors and RoutePatternValidator, and the current NURU_S002 and NURU_S006 rules. The messages in semantic-error.cs match the diagnostic descriptors. A search for SemanticValidator and ValidationContext over documentation, source, skills, samples and tests finds nothing.

### M5 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/683-check-attribute-and-fluent-routes-with-one-set-of-rules/work.md:62

Opportunity, fixed. ### How to validate now records a runfile cache clear, a build, and passing runs of group-options-01, the four operation-endpoint-derivation files, operation-endpoint-dispatch, operation-camelcase-members, routing-33, routing-34, generator-59 and parser-03, 04, 06, 07, 09 and 12. It also records a build and five generator files run after the merge of origin/master.

### M6 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/nuru-generator.model.cs:90

Violation, constructed. Pattern rules are skipped when a compilation has no app, because CreateGeneratorModelWithValidation returns before ValidatePatterns runs. Trigger (constructed): no org library declares routes without building an app. Impact: such a library learns of the error only in the consuming app. Fix if wanted: call ValidatePatterns on the endpoints before the early return. Wontfix rationale: constructed trigger, recorded once; does not block.

### M7 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/generators/extractors/endpoint-extractor.properties.cs:124

Violation, constructed. An endpoint that overrides a virtual [GroupOption] property without repeating an attribute silently loses the option. Trigger (constructed): round 1 found no virtual or overridden group option in this repo and no redeclared one in the org. Fix if wanted: skip a hidden base property only when the derived one produced a segment. Wontfix rationale: constructed trigger, recorded once; does not block.

### M8 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-analyzers/validation/model-validator.cs:24

Opportunity. Pattern diagnostics on attribute endpoints point at the [NuruRoute] attribute instead of the offending property. Wontfix rationale: the card directs the rules to ModelValidator, where only route-level locations exist. The route model holds no Roslyn locations so generator caching works, and each message names the segment involved.

### M9 — Severity: nit — Status: wontfix

- Location: documentation/user/features/routing.md:446

Opportunity: documentation drift. routing.md:446 and documentation/user/guides/best-practices.md:19 recommend `deploy {env} {version?} {region?}` as the good form. It has two optional positionals and fails with NURU_S002. Trigger (produced): a reader copies the example. Impact: a compile error from recommended code. Fix: use `deploy {env} --version? {version?} --region? {region?}` in both files. Recurrence: compile the documentation patterns in a test. Wontfix rationale: the examples date from before this task, NURU_S002 already rejected consecutive optionals then, and the card limits changes to what it names. It can go with the next documentation change.

## Reviewer notes

Reviewed the delta since round 1: fix commit bc41f275c and the merge of origin/master in 9b1f2e540, with the emitters, validators, tests, docs and recorded results they touch. M1 to M5 are fixed. The new local-name check matches what the parameter and option emitters declare, and the shared option helper removes the duplicated naming in the route matcher. The merge resolution is sound. It starts the per-app diagnostic count before pattern validation, so an app with an invalid fluent route is excluded from emission like any other failed app. Intercept sites and logging context are still collected before the exclusion. The generator-81 change that moves the valid route to its own app follows from that rule and does not weaken the test. Invalid attribute endpoints are still reported and dropped while their neighbors emit. A trial merge with the current origin/master had no text conflicts. No build, test, audit or probe was run in this round. One new nit on older guide examples is recorded as wontfix.
