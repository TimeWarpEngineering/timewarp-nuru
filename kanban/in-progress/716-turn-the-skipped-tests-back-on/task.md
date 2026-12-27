# Turn the skipped tests back on

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 653
- 682

## Checklist

- [ ] **RR-surface-10:** Tests are skipped for reasons that ended.

## What to do

- Enable the skipped tests whose reason ended, and delete the old comment in `repl-16-enum-completion.cs`.

## Findings

### RR-surface-10

- **Where:** `tests/timewarp-nuru-tests/routing/routing-41-argv-fuzz-property.cs:132-145`; `:284-299`;
`tests/timewarp-nuru-tests/repl/repl-23-key-binding-profiles.cs:58`; `:137`; `:217`; `:268`;
`tests/timewarp-nuru-tests/repl/repl-16-enum-completion.cs:9-16`
- **Fix:** enable the five tests, remove the rewrite, and delete the comment.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T63 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
