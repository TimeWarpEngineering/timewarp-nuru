## Session

- Implementation by Codex in the claimed task 677 worktree on 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T07:11:24Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 97ebc55e-926f-4f4a-bf6a-850efa42e6a4, max-turns 80, artifacts verdict.json — 2026-12-27T07:13:03Z

## Goal (implementer restatement)

Keep route descriptions as written.

- RR-parsing-01. Help text loses the punctuation of inline descriptions.
- RR-parsing-02. The description of an option's value is thrown away.
- Confirm first that help text loses the punctuation of an inline description.
- Copy the raw text between the pipe and the token that ends it, and correct the parser Design sentence.
- Show the description of an option's value when the option has none of its own.
- Use `optionSyntax.Description ?? optionSyntax.ParameterSyntax?.Description` in the compiler and pattern string extractor.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Done

## Notes

Confirmed both findings in the claimed tree. The lexer emits a comma as Comma and a colon as Colon. ConsumeDescription kept only Identifier tokens and joined them with single spaces, so `Input: a,  b` became `Input a b`. Both the compiler and generator copied only the option's own description.

## Results

Inline route descriptions now keep punctuation and internal spacing from the original pattern. The runtime compiler and generated help both use the value description when an option has no description of its own. An explicit option description still takes precedence.

### How to validate

- Smoke — Run the two test files below together with `./bin/dev test`. The help test invokes `h07-copy --help` on a route with both forms of option description.
- Expect — Help shows `Input: a/b.txt` and `Pick: fast, slow!` and omits `Ignored`. The parser keeps repeated spaces and stops at the same segment boundaries.
- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/parser/parser-19-option-description-boundaries.cs` passed 9/9 after correcting two TWA0023 names in the test file.
- `./bin/dev test tests/timewarp-nuru-tests/help/help-07-description-special-chars.cs` passed 4/4 in the combined run.
- `ganda repo audit --fix` passed with 47 checks passed, 0 failures and 3 warnings covering another live kitchen, task-store access and unmatched paths.

### Review

- Round 1, effort 1, roster `general`, reviewed at c1aa0d6b4. Reviewer: Claude Opus 5.6.
- Findings: 0 bug, 0 suggestion, 0 nit.
- Disposition: `clean`.
- Files: `review/review-framework.md` and `review/round-1/`.
