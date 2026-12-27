# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7b9b6ae86e1f9a72f2f183c4a85654d634bc3d8e..f819fd6bfc14c805ee4d0e2c33d4b41d27162560
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings

No findings on this axis.

## Reviewer notes

Reviewed the source and test diff from the merge base to f819fd6bf, plus the code it reaches: both matcher emitters, the option conversion emitter, the segment scores, the endpoint extractor, the group and route builders, shared-prefix help, the overlap validator and the built-in route emitter.

Score: Literals yields the prefix words and the route literals, and the second sum covers only non-literal segments, so nothing is counted twice. A stripped group prefix is now scored from the effective prefix automatically. In the new test the old scores were 1100 for `grp-admin {action}` and 1000 for the grouped `status`, so the test would have failed before the change.

Search flags: PatternMatchExpression is built from the help, version and capabilities arrays, which are declared before it, so static initialization order is safe. The generated list pattern is valid C#. No source reference to a deleted member remains.

Conversion order: the word checks and positional captures do not use converted option values, and the skip labels sit after the block, so moving the conversions is safe. Existing tests that expect an invalid option value error use input whose words and counts match, so they should still reach the conversion. The alias `send` in the new test covers the alias matcher with a matching count and a different word.

Tests: the skipped test was enabled with the pair the card requires, which is a stated spec change and not a weakened check. The recorded results cover the build and both changed test files. The full suite is left to CI. Conclusion: no findings.
