# Print the result of an endpoint on plain `IRequest<T>`

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-x-03:** Constructed: a `[NuruRoute]` class on plain `IRequest<T>` runs, and its result is thrown away.
- [ ] **RR-extract-12:** The same formatting and lookup rules are written several times.

## What to do

- Read the response type from `IRequest<T>` in one method that both extractors use. An `[Operation]` type with no mediator kind stays
  "not an endpoint".
- Give literal formatting, bindable types and options reading one owner each (extract-12).

## Findings

### RR-x-03

- **Where:** `G/extractors/endpoint-extractor.handler.cs:116-137`;
  `G/extractors/operation-endpoint-extractor.mediator.cs:50-71`.
- **Fix:** one method that reads the response type from `IRequest<T>`, used by both extractors. In the mediator source
  the command and query interfaces all derive from it. This also removes that duplicate from RR-extract-12. Keep the
  rule that an `[Operation]` type with no mediator kind is not an endpoint.

### RR-extract-12

- **Where:** listed per rule below
- **Fix:** one owner per rule: a literal formatter, one table of bindable types, one response-type method, and
  one options-lambda reader that takes the allowed property names.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T38 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
