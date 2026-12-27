# Delete dead generator and parser code

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 678

## Checklist

- [x] **RR-extract-13:** Dead code from earlier designs.
- [x] **RR-gen-model-06:** NURU_I001 covers `RunAsync` but not `RunReplAsync`.
- [x] **RR-gen-model-07:** 22 of the 27 locators are dead.
- [x] **RR-parsing-15:** Dead and duplicate code in the parser and validators.

## What to do

- **Confirm first:** extract-13, from the list in `challenge/drift-1/rr-extract-13.md`. Keep `AnalyzableMethods` and
  `IsServiceTypeRegistered`.
- Delete the 22 unused locators and the three unused `Extract` methods in the live ones. The challenger checked only a sample of the
  locators, so search for each one.
- Let `RunAsyncLocator` cover `RunReplAsync`, so that NURU_I001 does too. The separate REPL locator is one of the 22.
- Raise NURU_P002 where a closing brace is missing, and delete NURU_P003 and the unused log messages.

## Findings

### RR-extract-13

- **Where:** listed below. Callers were checked by text search in `source/`, `tests/`, `tools/` and
`benchmarks/`.
- **Fix:** delete them.

### RR-gen-model-06

- **Where:** `locators/run-async-locator.cs:20`, `:99-119`; `locators/run-repl-async-locator.cs`; `nuru-generator.cs:201-211`
- **Fix:** let `RunAsyncLocator` accept both names, and compare each call with the sites of its own method. Delete `RunReplAsyncLocator`,
  which nothing calls.

### RR-gen-model-07

- **Where:** `locators/`, every file except `add-configuration-locator.cs`, `build-locator.cs`, `create-builder-locator.cs`,
`referenced-endpoint-locator.cs` and `run-async-locator.cs`
- **Fix:** delete the 22 files and the three `Extract` methods.

### RR-parsing-15

- **Where:** listed below
- **Fix:** delete them. For NURU_P002, raise it where the closing brace is missing; delete NURU_P003. Write one closure check
  that takes `AnonymousFunctionExpressionSyntax`, the base of both node types.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-extract-13. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T47 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
