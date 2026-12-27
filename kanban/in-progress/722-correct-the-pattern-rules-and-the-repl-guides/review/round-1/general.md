# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: a0e8fc663376f73cd3c89a28f8a369b0efc83f3c..63b2cb82eb95bebe4ac79b5a8448d191bebb2839
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: nit — Status: open

- Location: documentation/developer/design/resolver/specificity-algorithm.md:73

Opportunity (documentation drift introduced by this change). Design principle 2 now reads "Optional segments: Mark optional segments explicitly in the pattern". That holds for fluent Map patterns only. Trigger (produced): an endpoint class, which this same page uses in its NURU_R004 examples. There, a [Parameter] is optional when its property is nullable (endpoint-extractor.properties.cs:244), and an [Option] is optional unless IsRequired = true (endpoint-extractor.option-attributes.cs:39 and :61). No pattern text marks either one. Line 224 of the page also says an optional parameter is `string?`. Impact: a reader who writes endpoints looks for a pattern marker that does not exist, and cannot tell which segments score 50 or 25 instead of 100 or 75. Fix: state both forms in one sentence, for example: "In a fluent pattern, mark optional segments with `?`. In an endpoint class, a nullable `[Parameter]` property is optional, and an `[Option]` is optional unless `IsRequired = true`." Recurrence: none needed beyond the source links already on the page.

### M2 — Severity: nit — Status: wontfix

- Location: documentation/developer/design/parser/route-pattern-anatomy.md:127

Opportunity (documentation drift that predates this change). The page says a type constraint "Increases route specificity (typed routes match before untyped)". ParameterDefinition.SpecificityContribution gives 100 points with or without a type, and the corrected specificity-algorithm.md now says so, so the two design pages disagree. Fix: replace the line with "Does not change route specificity". Wontfix here: the task's constraint is "Change only what this card names", and the card does not name this page. It belongs in a separate documentation task.

## Reviewer notes

Reviewed the full diff at 63b2cb82e against the task, the goal restatement, the source review findings RR-parsing-16 and RR-repl-19, and the code each page describes.

Specificity page: the seven weights match SegmentDefinition, the sums match RouteForm, and equal scores keep input order because the emitter uses a stable OrderByDescending. The bound and unbound flag text matches IsFlagBound and the option matcher. The reworded principle 2 is wrong for endpoint classes (M1).

Analyzer and help pages: a missing closing brace takes the UnbalancedBracesError path and a stray one takes the UnexpectedTokenError path, as the page says. ConsumeDescription keeps the original substring, so punctuation and internal spacing survive.

REPL pages: ReplHistory returns HistoryFilePath unchanged, so resolving the home directory in the example is right. The Emacs profile binds no plain arrows. One targeted check compared the generated table with key-binding-catalog.assignments.cs, because a hand-pasted generated table could have drifted. It found no differences across 62 actions and 261 bindings.

Parsing readme: reduced to one paragraph, as the card asked.

Scope and record: only files the card names were changed, the recorded results cover the change, and there is no misread. A neighbouring design page still carries the old typed-route claim (M2, outside this card). The key table has no automated drift check, which is noted as a follow-up and not raised as a finding.
