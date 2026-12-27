# Emit JSON calls that are safe for trimming and AOT

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-package-02:** Generated JSON output gives trim and AOT warnings, and this repo hides them from itself.

## What to do

- Emit the `Serialize` overload that takes a `JsonTypeInfo`, then remove the seven IL codes from the root `NoWarn`. Fix whatever appears.

## Findings

### RR-package-02

- **Where:** `Directory.Build.props:67-68`; the cause is
`source/timewarp-nuru-analyzers/generators/emitters/handler-invoker-emitter.output.cs:114`, `:121`
- **Fix:** emit `Serialize(value, context.GetTypeInfo(typeof(T)))`. Then remove the seven IL codes from the root `NoWarn`.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T15 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
