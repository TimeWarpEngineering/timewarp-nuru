# Compare the packages with the packable projects in every build

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 708

## Checklist

- [x] **RR-ci-tool-08:** The build stage does not compare the packages with the packable projects.

## What to do

- **Confirm first:** ci-tool-08. A packable project that is missing from the build list still gives a green build.
- Compare in the build stage. Keep the hand-written list, because two of its projects are not packable.

## Findings

### RR-ci-tool-08

- **Where:** `dc/endpoints/build-command.cs:81-91`; `dc/endpoints/workflow-command.verification.cs:44-83`;
`dc/endpoints/workflow-command.release.cs:267-284`; `dc/endpoints/workflow-command.green-key.cs:88-109`
- **Fix:** compare in the build stage as well. Keep the hand-written list, because two of its projects are not packable.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-ci-tool-08. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T56 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
