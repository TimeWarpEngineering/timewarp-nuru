# Correct the pattern rules and the REPL guides

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 658
- 677
- 700
- 701
- 704

## Checklist

- [ ] **RR-parsing-16:** Documentation drift: the pattern rules and the parsing readme.
- [ ] **RR-repl-19:** Documentation drift: the REPL guides.

## What to do

- **Confirm first:** repl-19, as corrected. The key table on the page is the Default table.
- Do it after the code it describes has settled. Generate the key page from the table in task 704.

## Findings

### RR-parsing-16

- **Where:** `documentation/user/features/analyzer.md:55-106`; `documentation/user/features/auto-help.md:139`, `:318-326`;
`documentation/developer/design/resolver/specificity-algorithm.md:7-19`; `timewarp-nuru-parsing/readme.md:3-28`
- **Fix:** edit the documents after findings 01, 13 and 15 are settled. Delete the readme or reduce it to one paragraph.

### RR-repl-19

- **Where:** `documentation/user/guides/using-repl-mode.md:182`; `documentation/user/features/repl-key-bindings.md:63`; `:77-82`; `:109`
- **Fix:** correct the two pages. Do the Alt rows after RR-repl-04, and generate the page once RR-repl-15 leaves one table.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-repl-19. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T70 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
