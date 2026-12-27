# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 967407e2d88284280401274c0cdfdafc3a7e7568..673a86139fd827b6464ab05331463d654b5e556e
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/analyzer.md:92

Opportunity, documentation drift. The docs described NURU_P004 as the error for unsupported type names, but it only reports a constraint that is not a valid identifier. Fixed in af82f0f02: analyzer.md, using-analyzers.md, syntax-rules.md and error-handling.md state the identifier rule, use `{id:my-type}` as the example, drop the partial type lists, and point unknown names to NURU_S010 and supported-types.md. supported-types.md gives NURU_S010 for `integer`, and both parser-test-plan.md examples use `{id:my-type}`.

## Reviewer notes

Reviewed the fix delta 967407e2d..673a86139 against M1, the card and the goal restatement. The documented rule (starts with a letter or underscore, then letters, digits or underscores) matches IsValidIdentifierFormat in parser.validation.cs and the NURU_P004 descriptor text. `my-type` fails that check because of the hyphen, and `integer` passes it, so it reaches the NURU_S010 validator as the docs now say. The quoted error text in the parser test plan matches the message in parse-error.cs. A search of documentation, skills, samples and tests found no remaining text that gives NURU_P004 its old meaning, and the relative links to supported-types.md resolve from all four pages. No product code or test code changed in this delta, so the round 1 conclusion on the code stands. The M1 line added to the goal restatement matches the finding, and there is no misread to record. The recorded build, test and audit results for fix pass 2 cover the change. Conclusion: M1 is fixed, with no new findings.
