# Correct two guards of `dev release`

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-devcli-08:** After an interrupted release, the tag guard gives the wrong advice.
- [ ] **RR-devcli-09:** Constructed: a failed git status reads as a clean tree.

## What to do

- Give a tag that exists only on this machine its own reason and its own command.
- Refuse to release when `git status` fails.

## Findings

### RR-devcli-08

- **Where:** `endpoints/release-command.guards.cs:252-288`; `services/release-guard.cs:171-189`
- **Fix:** give the local-only case its own reason, with that command. `CheckTagAvailability` already tells the cases apart. It could also
  avoid the state: push the object to the tag ref and create no local tag.

### RR-devcli-09

- **Where:** `endpoints/release-command.cs:162-168`
- **Fix:** refuse on a nonzero exit code.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T21 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
