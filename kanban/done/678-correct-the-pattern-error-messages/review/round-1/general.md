# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1710a3eabf0d79e5d3082df1a2bfcf0e20efa2da..967407e2d88284280401274c0cdfdafc3a7e7568
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: documentation/user/features/analyzer.md:92

Opportunity, documentation drift. The docs describe NURU_P004 as the error for unsupported or misspelled type names, but it only reports a constraint that is not a valid identifier. Trigger (produced): an author writes `{id:integer}`, the example the docs use, and gets NURU_S010, not NURU_P004. An author who writes `{x:my-type}` gets 'use a valid identifier', then finds a supported-type list under NURU_P004. Impact: the docs contradict the message this change introduces, and they keep partial copies of the type list the card removes because it steers authors away from types that work. syntax-rules.md even shows `float` as an error, although it converts. The mismatch on `integer` predates this change, but this change settles what NURU_P004 means, and no open task found on the board covers the docs. Fix: in the NURU_P004 text of documentation/user/features/analyzer.md:92-106, documentation/developer/guides/using-analyzers.md:72, documentation/developer/design/parser/syntax-rules.md:76-96, and documentation/developer/design/cross-cutting/error-handling.md:71, use a malformed name such as `{id:my-type}` as the example, state the identifier rule, delete the partial type lists, and point unknown names to NURU_S010 and supported-types.md. In documentation/user/reference/supported-types.md:372, change the code for `integer` to NURU_S010. In tests/timewarp-nuru-tests/parser/parser-test-plan.md:585-587 and 628-630, `invalidtype` is a valid identifier, so change the pattern or the expected code. Recurrence: generator-53 and generator-76 already pin the two diagnostics; one link to supported-types.md instead of copied lists prevents the lists drifting again.

## Reviewer notes

Reviewed the full product diff against the card, the goal restatement, and the source findings RR-parsing-03 and RR-parsing-14 from task 643.

NURU_P001: ParseInvalidToken now passes the bare name. InvalidParameterSyntaxError.ToString and the NURU_P001 descriptor each add one pair of braces, and the other creator of this error (a catch-all used as an option value) already passed the bare name, so all paths agree.

NURU_P004: every name in the deleted BuiltInTypeNames list is a valid identifier, so replacing IsValidTypeConstraint with IsValidIdentifierFormat accepts exactly the same patterns. A search found no remaining reference to the deleted class or its members. UnknownTypeConstraintValidator resolves names through TypeConversionMap.IsBuiltInType, so the names stay beside the conversions and unknown names still report NURU_S010. The new descriptor text matches the identifier check.

Tests: the old assertion on the printed type list was removed because the card removes that list; RR-parsing-14 says that test has to change with it. This is a stated contract change, not a weakened check. New tests pin the single braces and the NURU_P004 text in both the parser and the generator. The lambda rename in parser-19 answers TWA0023.

Record: Results and How to validate cover the change. A trial merge with master has no conflicts.

Conclusion: no code defect. One open suggestion, M1, for documentation that still gives NURU_P004 its old meaning.
