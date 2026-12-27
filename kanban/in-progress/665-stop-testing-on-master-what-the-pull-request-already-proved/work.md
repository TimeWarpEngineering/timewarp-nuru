## Goal (implementer restatement)

- Stop testing on master what the pull request already proved.
- RR-ci-tool-01: Delete PredictAsync's string decision and call GreenKeySkip.RunKind. An empty candidate list means pack only. A failed probe still means a full run.
- RR-ci-tool-07: Trust a marker or package set only when its repository id is this repository. Keep only rows where workflow_run.head_repository_id and repository_id are equal. For packages, also require a push run.
- RR-ci-tool-09: Confirm first. Delete GreenKeyShadow, StoreAvailable, carryArtifact and the reads of GREEN_KEY_PIPELINE and GREEN_KEY_RUNNER_IMAGE.
- Make the lookup result a closed enum, and turn values into text only where the log line is written.
- Done when a master push after a green pull request packs without testing, and the test for that case passes.
- Change only what this card names. Stop before a release.

## Session

Task 665 implementation in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T03:53:47Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 0cfb1b6c-1854-4f16-9a1b-6d769c6e35d6, max-turns 120, artifacts verdict.json — 2026-12-27T03:56:05Z

## Review

- Round 1: Blocked — open M1, M2

## Notes

Confirmed against the current tree. PredictMasterCarryAsync returns full on zero candidates, and the marker projection and package probe omit provenance. The shadow switch is fixed off, StoreAvailable has no readers, and the only production caller supplies null for carryArtifact. Neither environment override has a producer in the repository. The workflow supplies GREEN_KEY_RUN, GREEN_KEY_STAGE and GREEN_KEY_CARRY. The package download and set verification in the endpoint remain active.

The repository and run artifact endpoints returned workflow_run.id, repository_id and head_repository_id for a live Packages-* artifact (run 52044481207). The event is available on the run itself, so the probe checks that endpoint before accepting a package set.

## Results

A master push with a matching green pull request marker now builds and packs without repeating tests when there are no packages to carry. A failed probe still triggers a full run. Markers and packages require matching repository IDs, and package reuse requires a push run. The ledger uses one typed run decision and a lookup status enum. Removed the completed shadow trial and unused inputs.

### How to validate

- Smoke — Use a same-repository PR marker with no master carry candidates, then simulate a failed package probe and mismatched repository IDs in the green-key rules test.
- Expect — The PR hit selects `pack-only` without probing. A failed probe selects `full`. Fork artifacts cannot supply a marker or packages, and pull request runs cannot supply packages.
- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/green-key-01-rules.cs` passed all 19 tests.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one live task whose store could not be read and 104 unmatched written paths.
