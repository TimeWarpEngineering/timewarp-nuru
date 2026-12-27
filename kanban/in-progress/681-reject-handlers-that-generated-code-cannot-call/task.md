# Reject handlers that generated code cannot call

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 680

## Checklist

- [ ] **RR-surface-02:** A local function cannot be a handler, although the error message recommends one.
- [ ] **RR-parsing-10:** Constructed: NURU_H004 promises a fallback that does not exist, and the build then fails.

## What to do

- **Confirm first:** both findings. A local function, and a public method in a private nested class, should each fail to compile today.
- Use one accessibility check over the method and its containing types. Reject every local function with its own text.
- Make NURU_H004 an error, and delete the promise of a fallback from its text. Leave `nameof` alone. That rule is the Design.
- Remove the advice to use a local function from NURU_H001, NURU_H003, the Design region and the AOT guide.

## Findings

### RR-surface-02

- **Where:** `source/timewarp-nuru-analyzers/validation/handler-validator.cs:169-175`;
`source/timewarp-nuru-analyzers/diagnostics/diagnostic-descriptors.handler.cs:11`; `:26-33`; `documentation/developer/guides/aot-compilation.md:155`
- **Fix:** reject every local function with its own text, remove the advice from H001, H003 and the Design region, and change the guide example (`aot-compilation.md:180`, `:186`). Do it with RR-parsing-10.

### RR-parsing-10

- **Where:** `an/validation/handler-validator.cs:251-255`, `:319-323`, `:176-182`, `:209-216`;
`an/diagnostics/diagnostic-descriptors.handler.cs:53-60`
- **Fix:** make NURU_H004 an error, do not emit that route, delete the fallback sentence, and check the containing types. Do it with RR-surface-02.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-surface-02, RR-parsing-10. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T28 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
