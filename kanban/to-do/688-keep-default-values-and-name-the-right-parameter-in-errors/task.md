# Keep default values, and name the right parameter in errors

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-extract-06:** Constructed: a C# default value on a delegate handler parameter is lost.
- [ ] **RR-extract-07:** Constructed: NURU_H005 can name the parameter that is correct.

## What to do

- Carry a C# default value of a delegate parameter through to the emitted code, with the formatter that endpoints use.
- Bind each parameter by itself, so that NURU_H005 names the one that failed.

## Findings

### RR-extract-06

- **Where:** `extractors/handler-extractor.method-symbols.cs:39`, `:93`;
`extractors/builders/route-definition-builder.cs:165-207`
- **Fix:** carry the default through rebinding and emit it with the endpoint formatter
  (RR-extract-12), or report a diagnostic and delete the unused property. Today's
  `ExplicitDefaultValue?.ToString()` is not a valid C# expression for strings and depends on culture.

### RR-extract-07

- **Where:** `extractors/builders/route-definition-builder.cs:165-207`;
`extractors/pattern-string-extractor.cs:139-157`
- **Fix:** bind each parameter in the loop with `TryBindParameter`, and throw for the one that returns null.
  `BuildBindings` and the index then go away.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T34 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
