# Delete build settings for things that no longer exist

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-package-11:** Build files describe projects and settings that no longer exist.

## What to do

- **Confirm first:** package-11. Use only the rows of the table in `reverify/1-opus-2591b6ec-7e51-44a7-af66-86f1963d10f1.md`.

## Findings

### RR-package-11

- **Where:** listed below
- **Fix:** delete them, and correct the two comments. Rule C6 in `architecture.md` is stale wording: only `timewarp-nuru-build` and
  what it references must not import the targets.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-package-11. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T61 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
