# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 63b2cb82eb95bebe4ac79b5a8448d191bebb2839..8911decc280faf440375b2dff77d2df23d92e797
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: nit — Status: fixed

- Axis: general
- Location: documentation/developer/design/resolver/specificity-algorithm.md:73

Opportunity (documentation drift). Design principle 2 said optional segments are marked in the pattern, which is wrong for endpoint classes. Fixed in fa57e7a4c: the sentence now gives the fluent `?` rule and the endpoint rules. It matches endpoint-extractor.properties.cs:244 (a nullable [Parameter] is optional) and endpoint-extractor.option-attributes.cs:37 and :59-60 (an [Option] is optional unless IsRequired = true).

### M2 — Severity: nit — Status: wontfix

- Axis: general
- Location: documentation/developer/design/parser/route-pattern-anatomy.md:127

Opportunity (documentation drift that predates this change). The page says a type constraint "Increases route specificity (typed routes match before untyped)", but a parameter scores the same with or without a type. Fix: replace the line with "Does not change route specificity". Wontfix here: the card says to change only what it names, and it does not name this page. It needs a separate documentation task.

## Reviewer summary

Round 2 review of task 722: the fix pass resolved M1, no new findings came up, and no finding is open. The disposition is accepted-exceptions, because M2 stays wontfix.

The only product change since round 1 is one sentence in specificity-algorithm.md. It now says fluent patterns mark optional segments with `?`, a nullable [Parameter] property is optional, and an [Option] is optional unless IsRequired = true. I read the two endpoint extractors and the segment weights, and the sentence matches them.

M2 is the old claim in route-pattern-anatomy.md:127 that typed routes match before untyped ones. It predates this change and the card does not name that page.

I did not run a build, tests or an audit. The implementer recorded a passing build and audit for both passes, which covers a one-sentence documentation change. The goal restatement matches the task, so there is no misread to record.

I updated the review notes in work.md and wrote review/disposition.md. Both are unstaged for the host.

Follow-ups outside this card:
- File a small documentation task for M2.
- Consider a test or dev command that keeps the key-binding table in step with the catalog. The regeneration script exists only in this task's work.md.
