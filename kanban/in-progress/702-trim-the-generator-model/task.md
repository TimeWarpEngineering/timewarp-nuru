# Trim the generator model

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 688
- 701

## Checklist

- [x] **RR-gen-model-08:** The model carries types and fields that nothing sets or reads.
- [x] **RR-gen-model-10:** The message type of a route is a string.

## What to do

- **Confirm first:** gen-model-08, from the list in `challenge/drift-1/rr-gen-model-08.md`. Keep `AutoStartWhenEmpty` and `HasRepl`.
- task 688 comes first because it may start to read `DefaultValueExpression`.
- Move the readers of `ConstructorDependencyTypesEquatableArray` before deleting it. Make the message type an enum.

## Findings

### RR-gen-model-08

- **Where:** listed below, all in `models/`
- **Fix:** delete them. Replace `ReplModel` by one bool. `ConstructorDependencyTypesEquatableArray` still has readers in the dependency graph
  and the validator; move those to `ConstructorParametersEquatableArray` first.

### RR-gen-model-10

- **Where:** `models/route-definition.cs:36`, `:60`, `:6`; `models/app-model.cs:110-114`; `ir-builders/ir-route-builder.cs:73-89`;
`extractors/endpoint-extractor.properties.cs:44-61`; `extractors/endpoint-extractor.cs:114`; `emitters/capabilities-emitter.cs:419-426`
- **Fix:** an enum beside `HandlerKind` and `BindingSource`, which are already enums in the same model.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-gen-model-08. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T48 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
