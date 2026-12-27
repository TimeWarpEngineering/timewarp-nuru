# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1710a3eabf0d79e5d3082df1a2bfcf0e20efa2da..967407e2d88284280401274c0cdfdafc3a7e7568
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/user/features/analyzer.md:92

Opportunity, documentation drift. The docs describe NURU_P004 as the error for unsupported or misspelled type names, but it only reports a constraint that is not a valid identifier. Trigger (produced): an author writes `{id:integer}`, the example the docs use, and gets NURU_S010, not NURU_P004. An author who writes `{x:my-type}` gets 'use a valid identifier', then finds a supported-type list under NURU_P004. Impact: the docs contradict the message this change introduces, and they keep partial copies of the type list the card removes because it steers authors away from types that work. syntax-rules.md even shows `float` as an error, although it converts. The mismatch on `integer` predates this change, but this change settles what NURU_P004 means, and no open task found on the board covers the docs. Fix: in the NURU_P004 text of documentation/user/features/analyzer.md:92-106, documentation/developer/guides/using-analyzers.md:72, documentation/developer/design/parser/syntax-rules.md:76-96, and documentation/developer/design/cross-cutting/error-handling.md:71, use a malformed name such as `{id:my-type}` as the example, state the identifier rule, delete the partial type lists, and point unknown names to NURU_S010 and supported-types.md. In documentation/user/reference/supported-types.md:372, change the code for `integer` to NURU_S010. In tests/timewarp-nuru-tests/parser/parser-test-plan.md:585-587 and 628-630, `invalidtype` is a valid identifier, so change the pattern or the expected code. Recurrence: generator-53 and generator-76 already pin the two diagnostics; one link to supported-types.md instead of copied lists prevents the lists drifting again.

## Reviewer summary

Round 1 reviewed commit 967407e2d. The code change is correct and does both things the card asks. NURU_P001 now shows one pair of braces, because the parser stores the bare name and both formatters add the braces. The parser's second list of built-in type names is gone with no references left. NURU_P004 now says the constraint must be a valid identifier, and unknown names still go to NURU_S010 through TypeConversionMap. The implementer's goal restatement matches the task, so there is no misread to record.

One suggestion is open (M1). The documentation still says NURU_P004 reports unsupported type names such as `integer`, and prints partial supported-type lists. Such names are valid identifiers and get NURU_S010, so the docs now contradict the new message. A docs-only fix pass closes it.

I ran no build, tests or audit. The recorded results cover the change: build passed, parser-19 9/9, generator-53 7/7, generator-76 5/5, and the audit had zero failures. The branch is 22 commits behind master, and a trial merge showed no conflicts. I added the round 1 outcome to work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1
