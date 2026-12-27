# Replace four service resolvers with one

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 661

## Checklist

- [ ] **RR-emit-09:** Four resolvers answer one question, and failure is a string.

## What to do

- It returns an expression or "not registered", and the second is a diagnostic. The validator asks the same resolver.

## Findings

### RR-emit-09

- **Where:** `emitters/service-resolver-emitter.cs:83`, `:334`, `:361`;
`emitters/behavior-emitter.cs:280`; `ResolveServiceForCommand`
- **Fix:** one resolver that takes the type, the lifetime it is needed for and the app's DI mode, and
  returns a closed result: an expression or "not registered". Report the second as a diagnostic. Delete
  the other three methods and the string test.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T43 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
