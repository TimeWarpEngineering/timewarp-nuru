## Session

- Implementation: ganda task work 678 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T07:33:16Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session f0f5ae22-00fd-47f8-86b7-b526cc15c26b, max-turns 80, artifacts verdict.json — 2026-12-27T07:35:05Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T07:39:06Z

## Goal (implementer restatement)

- Correct the pattern error messages.
- RR-parsing-03: Store the bare parameter name, so that NURU_P001 shows one pair of braces.
- RR-parsing-14: Keep one list of built-in type names, beside the conversions.
- Let NURU_P004 say that the constraint is not a valid name, and leave unknown types to NURU_S010.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- M1: State the identifier rule, delete the partial type lists, and point unknown names to NURU_S010 and supported-types.md. Correct both parser test plan examples.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

Both formatters already wrap the suggestion in braces. All names in the removed parser list pass the identifier check. TypeConversionMap.GetClrTypeName already supplies built-in names to the unknown-type validator.

## Results

NURU_P001 and the parser now suggest `{env}` for `<env>`. NURU_P004 and the parser explain that a malformed type constraint needs a valid identifier. Removing the parser's incomplete built-in list leaves type recognition with the conversion map and preserves NURU_S010 for unknown names. The analyzer guides and parser test plan now distinguish malformed identifiers from unknown types and link readers to the supported types reference.

### How to validate

- Smoke — parse `deploy <env>`, `use {value:not-a-type}` and a route with an unregistered type name through the generator.
- Expect — NURU_P001 suggests exactly `{env}`, NURU_P004 asks for a valid identifier, and the unregistered name triggers NURU_S010.
- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/parser/parser-19-option-description-boundaries.cs tests/timewarp-nuru-tests/generator/generator-53-invalid-route-patterns.cs tests/timewarp-nuru-tests/generator/generator-76-converter-constraint-alias.cs` ran the following files in sequence.
  - `parser-19-option-description-boundaries.cs` initially failed TWA0023 on two variable names. After renaming them, `./bin/dev test tests/timewarp-nuru-tests/parser/parser-19-option-description-boundaries.cs` passed 9/9.
  - `generator-53-invalid-route-patterns.cs` passed 7/7.
  - `generator-76-converter-constraint-alias.cs` passed 5/5.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable live task store and 104 unmatched paths.

#### Fix pass 2

- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/parser/parser-19-option-description-boundaries.cs tests/timewarp-nuru-tests/generator/generator-53-invalid-route-patterns.cs tests/timewarp-nuru-tests/generator/generator-76-converter-constraint-alias.cs` ran the following files in sequence.
  - `parser-19-option-description-boundaries.cs` passed 9/9.
  - `generator-53-invalid-route-patterns.cs` passed 7/7.
  - `generator-76-converter-constraint-alias.cs` passed 5/5.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable live task store and 104 unmatched paths.

- Verified that all four guides link to the supported types reference.

### Review

- Round 1 (effort 1, `general`) reviewed 967407e2d. The code change has no defect, and the goal restatement matches the task.
- Round 1 raised one suggestion, M1: the documentation still said that NURU_P004 reports unsupported type names.
- Fix pass 2 addressed M1 in the five documentation pages and both parser test plan examples. The examples use `{id:my-type}` for NURU_P004 and identify `integer` as NURU_S010 when unregistered.
- Round 2 (effort 1, `general`) reviewed the fix delta at 673a86139. M1 is fixed, and there are no new findings.
- Final counts: 0 bugs, 1 suggestion (fixed), 0 nits; 0 open.
- Disposition: `clean`. The record is in `review/review-framework.md` and `review/round-2/merged.md`.
