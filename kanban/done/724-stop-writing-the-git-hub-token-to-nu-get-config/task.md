# Stop writing the GitHub token to NuGet.Config

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 723

## Decisions

- No. `dev doctor --fix` stops writing the GitHub token. It prints the command, and the person uses a token with `read:packages` only.
- Yes. `dev doctor` asks for the GitHub Packages feed only in repositories that declare it.

## Checklist

- [x] **RR-devcli-03:** dev doctor --fix writes the GitHub token to a clear-text file, for a reason that is not true on every machine.

## What to do

- **Confirm first:** devcli-03. The Design says gh already keeps the token on disk, which is false on this machine.
- **If the answer is no:** delete the token part of the fix, and print the command. **If yes:** correct that sentence in the Design.
- It follows task 723 when Q2 is yes. When Q2 is no, it needs only the answer to Q1.

## Findings

### RR-devcli-03

- **Where:** `services/dev-doctor-nuget-checks.cs:20-21`; `:217-228`
- **Fix:** needs a Design change; see Open decisions.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-devcli-03. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T72 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
