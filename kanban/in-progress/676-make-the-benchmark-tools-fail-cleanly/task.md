# Make the benchmark tools fail cleanly

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-package-05:** The AOT benchmark script fails without hyperfine, and can report old timings as new.
- [ ] **RR-devcli-12:** Constructed: cancelling a benchmark during its checkout leaves the worktree behind.

## What to do

- `aot-benchmark.cs` stops when `hyperfine` is missing, and reports only results from its own run.
- A cancelled benchmark checkout removes its worktree.

## Findings

### RR-package-05

- **Where:** `runfiles/aot-benchmark.cs:158-168`, `:252`
- **Fix:** look for the program on the path first. Pass the result of this run to `GenerateReport` instead of testing for a file.

### RR-devcli-12

- **Where:** `services/benchmark-base-checkout.cs:47-75`
- **Fix:** a `try`/`catch` around the call that removes the folder, prunes, and throws again.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T24 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
