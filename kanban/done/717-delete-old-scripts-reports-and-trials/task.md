# Delete old scripts, reports and trials

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 699

## Checklist

- [x] **RR-surface-12:** Old scripts, reports and trials can go.

## What to do

- **Confirm first:** surface-12, from the list in its row of `disposition.md`.
- Move the glossary terms that still hold to the root `glossary.md`, and change the links. Read the test plans before deciding on them.

## Findings

### RR-surface-12

- **Where:** `.agent/workspace/`; `tests/scripts/`; `tests/test-apps/timewarp-nuru-testapp-delegates/`; `spikes/roslynk-cli/`;
`documentation/developer/reference/glossary.md`; `documentation/developer/ubiquitous-language.md`; `tests/**/*-test-plan*.md`
- **Fix:** delete them. Move a term that is still useful to the root glossary. The test plans were seen only through their dead links, so read them
  first.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-surface-12. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T64 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
