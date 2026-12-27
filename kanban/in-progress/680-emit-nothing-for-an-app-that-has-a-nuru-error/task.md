# Emit nothing for an app that has a Nuru error

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-emit-07:** Constructed: a cycle of transient services recurses without end inside the generator.
- [ ] **RR-x-04:** Constructed: NURU055 promises that runtime DI handles a cycle, and nothing here does.

## What to do

- **Confirm first:** x-04. NURU055 says that runtime DI "handles cycles via lazy resolution", and nothing here does that.
- Stop emitting an app that has a Nuru error. Today a cycle of transient services makes the generator recurse without end.
- Delete the sentence. The validation that runtime DI skips is the Design and stays.
- Give `Should_resolve_circular_dependency_with_runtime_di` a real cycle. Today it has none.

## Findings

### RR-emit-07

- **Where:** `emitters/service-scope-expressions.cs:65`;
`emitters/service-resolver-emitter.cs:315-361`; `nuru-generator.cs` (emission stage)
- **Fix:** do not emit an app whose services have a detected cycle.

### RR-x-04

- **Where:** `an/diagnostics/diagnostic-descriptors.service.cs:61-68`; `an/validation/service-validator.cs:35`.
- **Fix:** delete that sentence. The skipped validation is the Design and stays. What the Microsoft container does with a cycle was not run.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-x-04. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T27 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
