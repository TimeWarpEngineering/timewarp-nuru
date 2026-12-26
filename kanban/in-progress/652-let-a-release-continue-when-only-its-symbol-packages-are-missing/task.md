# Let a release continue when only its symbol packages are missing

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-delivery-04:** Move the release pipeline into the shared DevCli package.
- [ ] **RR-delivery-01:** A failed push of the last symbol package cannot be resumed.

## What to do

- The release steps moved into DevCli with task 647. Check what that code does when all packages of a version are published but a symbol package is missing.
- A run whose tag matches the commit must continue then, so that the missing symbols can be pushed. Test that decision.
- Move the trace helper into DevCli too, if task 644 has not done that already.

## Findings

### RR-delivery-04

- **Where:** `endpoints/workflow.release.cs`, `endpoints/workflow.release-gates.cs`,
  `endpoints/incoming-trace-context.cs`; the shared helpers in `endpoints/workflow.cs:151-274`
- **Fix:** move the release steps and the trace helper into the package. This repository keeps its build,
  sample, and test steps, plus its solution name. The work belongs to timewarp-nuru.

### RR-delivery-01

- **Where:** `endpoints/workflow.release.cs:117-123` (the check), `:305-315` (the push order)
- **Fix:** when the tag pin is `Match`, let `AlreadyReleased` continue instead of stopping. The commit is
  the tagged one, the bytes come from CI, and every push already uses `--skip-duplicate`, so repeating it
  is safe. The handler already exposes the outcome as `LastCheckVersionOutcome`. Keep the refusal when
  there is no tag.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot eb0ee81da.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T8 of the repository review in TimeWarpEngineering/timewarp-terminal#065. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
