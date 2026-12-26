# Correct the pattern error messages

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-parsing-03:** NURU_P001 tells the author to write double braces.
- [ ] **RR-parsing-14:** Two lists of built-in type names, and the one in the error text is incomplete.

## What to do

- Store the bare parameter name, so that NURU_P001 shows one pair of braces.
- Keep one list of built-in type names, beside the conversions.

## Findings

### RR-parsing-03

- **Where:** `parsing/parser/parser.segments.cs:235`; `parsing/parser/parse-error.cs:28`;
`an/diagnostics/diagnostic-descriptors.syntax.cs:12`
- **Fix:** store the bare name at line 235.

### RR-parsing-14

- **Where:** `parsing/parser/built-in-type-names.cs:5-46`; `parsing/parser/parser.validation.cs:20-25`;
`an/diagnostics/diagnostic-descriptors.syntax.cs:36-43`; `an/generators/emitters/type-conversion-map.cs:102-136`
- **Fix:** keep one list, next to the conversions. Let NURU_P004 say that the constraint is not a valid name, and leave
  unknown types to NURU_S010.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T26 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
