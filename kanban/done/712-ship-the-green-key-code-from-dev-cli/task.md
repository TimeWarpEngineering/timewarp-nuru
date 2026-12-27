# Ship the green-key code from DevCli

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 665

## Checklist

- [x] **RR-ci-tool-10:** Four repositories have their own green-key code.

## What to do

- T58 ships it from DevCli, with the excluded paths as configuration. T59 is one task in each of the three repositories.

## Findings

### RR-ci-tool-10

- **Where:** `dc/services/green-key-*.cs`
- **Fix:** ship the ledger from DevCli, with the excluded paths as configuration. This is the same move as RR-devcli-01, which asks for the release job.
  Do RR-ci-tool-01 and RR-ci-tool-09 first, so that the shared version is the small, correct one.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T58 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
