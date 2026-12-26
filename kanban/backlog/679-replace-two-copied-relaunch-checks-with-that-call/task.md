# Replace two copied relaunch checks with that call

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- TimeWarpEngineering/timewarp-jaribu#114

This waits for the next release of `TimeWarp.Jaribu` with the tasks above in it. Steven decides about releases.

## Checklist

- [ ] **RR-run-artifacts-07:** Consumers copy the check for the coverage relaunch.

## What to do

- They are in `tests/ci-tests/run-ci-tests.cs:54-59` and `tests/ci-standalone/run-standalone-tests.cs:39-44`. The
  challenger did not reopen them, so check them first.

## Findings

### RR-run-artifacts-07

- **Where:** `runfile-coverage.cs:170-200`
- **Fix:** make the relaunch a public call that returns the child's exit code, or null when the caller should
  carry on. Runners call it first, and both copies go away.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T23 of the repository review in TimeWarpEngineering/timewarp-jaribu#094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
