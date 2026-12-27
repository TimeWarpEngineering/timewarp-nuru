# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 63b2cb82eb95bebe4ac79b5a8448d191bebb2839..8911decc280faf440375b2dff77d2df23d92e797
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: fixed

- Location: documentation/developer/design/resolver/specificity-algorithm.md:73

Opportunity (documentation drift). Design principle 2 said optional segments are marked in the pattern, which is wrong for endpoint classes. Fixed in fa57e7a4c: the sentence now gives the fluent `?` rule and the endpoint rules. It matches endpoint-extractor.properties.cs:244 (a nullable [Parameter] is optional) and endpoint-extractor.option-attributes.cs:37 and :59-60 (an [Option] is optional unless IsRequired = true).

### M2 — Severity: nit — Status: wontfix

- Location: documentation/developer/design/parser/route-pattern-anatomy.md:127

Opportunity (documentation drift that predates this change). The page says a type constraint "Increases route specificity (typed routes match before untyped)", but a parameter scores the same with or without a type. Fix: replace the line with "Does not change route specificity". Wontfix here: the card says to change only what it names, and it does not name this page. It needs a separate documentation task.

## Reviewer notes

Reviewed the delta from 63b2cb82e to 8911decc2: one sentence in specificity-algorithm.md plus kitchen files. The new design principle 2 agrees with the endpoint extractors, and the optional and required weights it relates to (50 or 100 for parameters, 25 or 75 for options) agree with SegmentDefinition. It is also consistent with the score table on the same page. M1 is fixed. M2 is unchanged and stays wontfix because the card does not name that page. The recorded results and validation steps cover the fix pass. No new findings.
