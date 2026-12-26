# Record why each app gets Nuru's dependencies, or stop passing them on

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 725

## Decisions

- The system clipboard code is deleted. Pasting is left to the terminal.

## Checklist

- [ ] **RR-package-12:** DevCli ships source that needs packages it does not declare; evidence gap: no source says why each app gets Nuru's dependencies.

## What to do

- This is the evidence gap in package-12. **Confirm first** that no Design region or check gives a reason.
- For each package group at `timewarp-nuru.csproj:31-67`, write the reason in a Design region, or keep the group out of the package's
  dependencies. The Amuru group depends on Q4, so this follows T74.

## Findings

### RR-package-12

- **Where:** `source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj:15`; `nuru.csproj:31-67`
- **Fix:** for DevCli, declare the packages with their minimum versions, so restore reports a mismatch. For Nuru, write the reason into
  a comment on each group, or move the group out.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-package-12. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T75 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
