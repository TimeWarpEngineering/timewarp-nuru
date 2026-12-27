# Report a route that a built-in REPL command hides

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-repl-09:** Built-in REPL commands hide an app's own routes, with no warning.

## What to do

- Add the check to the existing REPL validator, and rename the sample route `history`. That the built-in command wins is the Design and
  stays.
- Remove `help` from the list of built-in commands, or handle it.

## Findings

### RR-repl-09

- **Where:** `repl/repl-session.cs:187-223`; `source/timewarp-nuru-analyzers/generators/emitters/help-emitter.cs:30-41`;
`samples/endpoints/10-repl/custom-keys/endpoints/history-command.cs`
- **Fix:** report the collision from the REPL validator, and rename the sample route `history`. `help-emitter.cs:29-40` also lists `help`, which the session does not handle.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T53 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
