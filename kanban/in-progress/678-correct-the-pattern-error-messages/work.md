## Session

- Implementation: ganda task work 678 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T07:33:16Z

## Goal (implementer restatement)

- Correct the pattern error messages.
- RR-parsing-03: Store the bare parameter name, so that NURU_P001 shows one pair of braces.
- RR-parsing-14: Keep one list of built-in type names, beside the conversions.
- Let NURU_P004 say that the constraint is not a valid name, and leave unknown types to NURU_S010.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Notes

Both formatters already wrap the suggestion in braces. All names in the removed parser list pass the identifier check. TypeConversionMap.GetClrTypeName already supplies built-in names to the unknown-type validator.

## Results

NURU_P001 and the parser now suggest `{env}` for `<env>`. NURU_P004 and the parser explain that a malformed type constraint needs a valid identifier. Removing the parser's incomplete built-in list leaves type recognition with the conversion map and preserves NURU_S010 for unknown names.

### How to validate

- Smoke — parse `deploy <env>`, `use {value:not-a-type}` and a route with an unregistered type name through the generator.
- Expect — NURU_P001 suggests exactly `{env}`, NURU_P004 asks for a valid identifier, and the unregistered name triggers NURU_S010.
- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/parser/parser-19-option-description-boundaries.cs tests/timewarp-nuru-tests/generator/generator-53-invalid-route-patterns.cs tests/timewarp-nuru-tests/generator/generator-76-converter-constraint-alias.cs` ran the following files in sequence.
  - `parser-19-option-description-boundaries.cs` initially failed TWA0023 on two variable names. After renaming them, `./bin/dev test tests/timewarp-nuru-tests/parser/parser-19-option-description-boundaries.cs` passed 9/9.
  - `generator-53-invalid-route-patterns.cs` passed 7/7.
  - `generator-76-converter-constraint-alias.cs` passed 5/5.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable live task store and 104 unmatched paths.
