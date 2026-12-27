# Keep route descriptions as written

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-parsing-01:** Help text loses the punctuation of inline descriptions.
- [ ] **RR-parsing-02:** The description of an option's value is thrown away.

## What to do

- **Confirm first:** parsing-01. Help text loses the punctuation of an inline description.
- Copy the raw text between the pipe and the token that ends it, and correct the parser Design sentence.
- Show the description of an option's value when the option has none of its own.

## Findings

### RR-parsing-01

- **Where:** `parsing/parser/parser.cs:162-199`; `parsing/lexer/token.cs:8`
- **Fix:** copy the raw text from the pipe to the stop token, and replace the parser Design sentence at `parser.cs:12-13` that says to skip tokens.
- Round 1 called this an Opportunity. Round 2 found the rule it breaks, so it stays a Violation.

### RR-parsing-02

- **Where:** `parsing/compiler/compiler.cs:163-173`;
`an/generators/extractors/pattern-string-extractor.cs:107-118`
- **Fix:** use `optionSyntax.Description ?? optionSyntax.ParameterSyntax?.Description`.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-parsing-01. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T25 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
