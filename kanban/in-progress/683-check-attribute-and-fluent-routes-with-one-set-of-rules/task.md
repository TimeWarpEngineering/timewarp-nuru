# Check attribute and fluent routes with one set of rules

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-parsing-04:** Constructed: an optional value before a required segment passes validation and then crashes.
- [ ] **RR-parsing-05:** Constructed: attribute endpoints skip the pattern rules that fluent routes must pass.
- [ ] **RR-parsing-06:** Constructed: two names that become the same C# member are not reported.
- [ ] **RR-extract-11:** Route segments and property bindings come from two parallel walks.

## What to do

- Extract each segment and its binding in one walk, as one record.
- Run the pattern rules on the route model, where both styles meet, and delete `SemanticValidator`.
- Report a required segment after an optional value, and two names that become the same C# member.

## Findings

### RR-parsing-04

- **Where:** `parsing/validation/semantic-validator.cs:111-141`, `:143-173`;
`an/generators/emitters/route-matcher-emitter.cs:201-236`
- **Fix:** do not reset the state. Report NURU_S006 when any required positional or literal follows an optional one, and
  NURU_S002 for a second optional.

### RR-parsing-05

- **Where:** `parsing/validation/semantic-validator.cs:21-40`; `an/validation/model-validator.cs:28-48`;
`an/generators/extractors/endpoint-extractor.properties.cs:150-191`
- **Fix:** run the rules on `RouteDefinition` segments in `ModelValidator`, where both styles meet. Delete
  `SemanticValidator`, the second copy of NURU_S011, and the mapping from semantic errors to diagnostics.

### RR-parsing-06

- **Where:** `parsing/validation/semantic-validator.cs:68-109`
- **Fix:** compare the final member names, flags included, and report NURU_S001.

### RR-extract-11

- **Where:** `extractors/endpoint-extractor.properties.cs`; `extractors/endpoint-extractor.option-attributes.cs`;
`extractors/endpoint-extractor.groups.cs`; `extractors/operation-endpoint-extractor.bindings.cs`
- **Fix:** one walk that returns the segment and its binding as one record.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T30 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
