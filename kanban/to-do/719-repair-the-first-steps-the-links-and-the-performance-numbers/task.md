# Repair the first steps, the links and the performance numbers

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-surface-05:** Documentation drift: the first steps do not work with the package they install.
- [ ] **RR-surface-07:** Documentation drift: links and file names from an older folder layout.
- [ ] **RR-surface-08:** Documentation drift: the published performance numbers contradict the repository's own measurements.

## What to do

- Install with `--prerelease` until 4.0.0 is stable. Repair the links, and add a link check to the samples stage. Replace the
  performance tables with a link to the newest result file.
- The count of 27 other documents with old links was not repeated. Count again before deleting a page.

## Findings

### RR-surface-05

- **Where:** `readme.md:22`; `:30-62`; `documentation/user/getting-started.md:10`; `:40-76`
- **Fix:** write `dotnet add package TimeWarp.Nuru --prerelease` until 4.0.0 is stable, and say that the page describes 4.0.

### RR-surface-07

- **Where:** `readme.md:203-213`; `:292`; `:296`; `:313`; `samples/readme.md`; `samples/endpoints/readme.md`;
`documentation/user/tutorials/overview.md:9-54`; `.agent/local/nuru-specific.md:8`; `:18`; `:33`; 27 more documents
- **Fix:** repair the links. Delete the tutorials page. Replace the file tables in the sample readmes with a list of folders.

### RR-surface-08

- **Where:** `documentation/user/reference/performance.md:7-90`; `readme.md:215-223`; `documentation/user/reference/overview.md:46-47`;
`documentation/user/guides/architecture-choices.md:134-139`
- **Fix:** delete the page's tables, and the table in the readme. Link to the newest result file, with its date and machine.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T67 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
