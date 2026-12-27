# Delete dead REPL and completion code

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 656
- 704

## Checklist

- [ ] **RR-repl-17:** Dead code in the REPL and completion.

## What to do

- **Confirm first:** repl-17, from the list in `challenge/drift-1/rr-repl-17.md`. Keep `EmptyShellCompletionProvider`.

## Findings

### RR-repl-17

- **Where:** listed in the table
- **Fix:** delete them. `EmptyShellCompletionProvider` looks unused too, but emitted code uses it, so keep it.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-repl-17. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T51 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
