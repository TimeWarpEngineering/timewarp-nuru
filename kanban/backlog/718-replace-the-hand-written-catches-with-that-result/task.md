# Replace the hand-written catches with that result

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- TimeWarpEngineering/timewarp-amuru#207

This waits for the next release of `TimeWarp.Amuru` with the tasks above in it. Steven decides about releases.

## Checklist

- [ ] **RR-x-07:** Each caller handles a missing program by hand, and two forgot.

## What to do

- T65 adds the result to TimeWarp.Amuru. T66 deletes the 16 catches in 11 files. T12 and T24 fix the two callers that forgot and do not
  wait for this.

## Findings

### RR-x-07

- **Where:** 16 catches of `Win32Exception` in 11 files: seven under `source/timewarp-nuru-devcli/content/any/`, eight
  under `tools/dev-cli/`, and one emitted by `G/emitters/capabilities-emitter.cs`. The two without one are
  `source/timewarp-nuru-search/services/capabilities-client.cs:30` (RR-hosts-03) and `runfiles/aot-benchmark.cs:158`
  (RR-package-05).
- **Fix:** a "not found" result in TimeWarp.Amuru, then delete the catches. Amuru is a sibling repository, so this is a
  task there. RR-hosts-03 and RR-package-05 keep their own small fixes and do not wait for it.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T66 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
