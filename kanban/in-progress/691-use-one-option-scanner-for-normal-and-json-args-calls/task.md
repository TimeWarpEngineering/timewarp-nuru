# Use one option scanner for normal and `--json-args` calls

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 682

## Checklist

- [ ] **RR-emit-05:** Constructed: --json-args has its own argv scanner, and it binds repeated options differently.

## What to do

- Emit the normal scanner in both paths. Run one table of arguments through both.

## Findings

### RR-emit-05

- **Where:** `emitters/json-args-emitter.attempt.cs:229-276`;
`emitters/route-matcher-emitter.option-parsing.cs:11-23`, `:167`
- **Fix:** emit one option scanner and use it from both paths. The JSON emitter files total about 2,446
  lines, so this also removes code.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T37 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
