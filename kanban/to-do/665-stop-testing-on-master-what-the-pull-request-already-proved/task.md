# Stop testing on master what the pull request already proved

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-ci-tool-01:** Every master push tests again what its pull request already proved.
- [ ] **RR-ci-tool-07:** Constructed: a marker or a package set from a fork is trusted by its name.
- [ ] **RR-ci-tool-09:** Some green-key code serves a finished trial or inputs that do not exist.

## What to do

- **Confirm first:** ci-tool-09. Only `GreenKeyShadow`, `StoreAvailable`, `carryArtifact` and the reads of `GREEN_KEY_PIPELINE` and
  `GREEN_KEY_RUNNER_IMAGE` are unused.
- Decide the run kind in one function that returns `GreenKeyRunKind`. An empty candidate list means pack only. A failed probe still
  means a full run.
- Trust a marker or package set only when its repository id is this repository.
- **Done when** a master push after a green pull request packs without testing, and the test for that case passes.

## Findings

### RR-ci-tool-01

- **Where:** `dc/services/green-key-ledger.cs:255-268`; `:381-385`; `dc/services/green-key-skip.cs:6-10`; `:38-56`
- **Fix:** delete `PredictAsync`'s string decision and call `GreenKeySkip.RunKind`. An empty candidate list means nothing to carry. Keep
  `full` for a probe that failed.

### RR-ci-tool-07

- **Where:** `dc/services/green-key-markers.cs:26-27`; `:78-112`; `dc/services/green-key-skip.cs:80-115`;
`dc/services/green-key-ledger-io.cs:64-101`
- **Fix:** the API returns `workflow_run.head_repository_id` and `repository_id` for each artifact. Keep only rows where they are equal. For packages, also
  require a `push` run.

### RR-ci-tool-09

- **Where:** `dc/services/green-key-*.cs`; `dc/endpoints/workflow-command.green-key.cs`
- **Fix:** delete these parts. Make the lookup result a closed enum, and turn values into text only where the log line is written. "A quarter" is an
  estimate from reading.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-ci-tool-09. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T13 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
