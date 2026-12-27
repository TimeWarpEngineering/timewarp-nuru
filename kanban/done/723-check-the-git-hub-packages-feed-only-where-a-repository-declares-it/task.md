# Check the GitHub Packages feed only where a repository declares it

## Description

The repository review found the problems below. This task fixes them together.

## Decisions

- Yes. `dev doctor` asks for the GitHub Packages feed only in repositories that declare it.

## Checklist

- [x] **RR-devcli-04:** Doctor requires the GitHub Packages feed in repositories that do not use it.

## What to do

- **Confirm first:** devcli-04. Both checks follow the doctor Design today, so this is a change of Design.
- **If yes:** run both checks only when `PackageFeedsResolver` returns GitHub Packages or the `nuget.config` lists the feed.
  **If no:** nothing to do.

## Findings

### RR-devcli-04

- **Where:** `services/dev-doctor-nuget-checks.cs:12-19`; `:153-183`; `:257-276`
- **Fix:** correct that sentence now. Limiting the checks needs a Design change; see Open decisions.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-devcli-04. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T71 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
