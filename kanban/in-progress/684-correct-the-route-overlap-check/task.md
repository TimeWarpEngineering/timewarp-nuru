# Correct the route overlap check

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-parsing-07:** Constructed: NURU_R003 calls a route unreachable when it can run.
- [ ] **RR-parsing-08:** Constructed: NURU_R001 compares the wrong options.
- [ ] **RR-parsing-09:** Constructed: route aliases are left out of the overlap check.

## What to do

- Call a route unreachable only when the first route also accepts everything the second one does.
- Compare options by position. Include aliases. task 695 gives aliases their final form, and this task does not wait for it.

## Findings

### RR-parsing-07

- **Where:** `an/validation/overlap-validator.cs:10-14`, `:233-280`, `:313-352`
- **Fix:** report a route only when the first one also has each of its options and takes at least as many positionals.
  Partial overlap needs its own message, or none, because the score already decides it.

### RR-parsing-08

- **Where:** `an/validation/overlap-validator.cs:209-228`
- **Fix:** both routes have the same structure signature at this point, so compare options by position, as the parameters
  above are.

### RR-parsing-09

- **Where:** `an/validation/overlap-validator.cs:32-133`
- **Fix:** add one entry per alias to the groups, with the alias words in place of the group prefix and literals.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T31 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
