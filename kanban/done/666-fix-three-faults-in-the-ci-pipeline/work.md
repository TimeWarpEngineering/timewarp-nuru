## Session

- Resumed 2026-12-27 after the CI timeout on PR #496. All six active checks on cd5646ca8 subsequently passed.

- Implementation: Codex, task 666 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T04:18:21Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session badb1158-0ce2-4833-9e31-51fc768e6cb8, max-turns 80, artifacts verdict.json — 2026-12-27T04:20:25Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T07:11:20Z

## Goal (implementer restatement)

Fix three faults in the CI pipeline
- **RR-ci-tool-04:** dev workflow finds the repository root in its own way, and fails in a subfolder.
- **RR-ci-tool-06:** One failed API call while old artifacts are pruned turns a green master run red.
- **RR-ci-tool-12:** The local pipeline leaves out a check that CI requires.
- Find the repository root with `Git.FindRoot()`, and correct the Design text beside it.
- Add `continue-on-error` to the step that prunes old artifacts.
- Run the DevCli consumer check inside the samples stage, and delete the separate YAML step.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- Delete ReadPropsVersion, a second copy of PropsVersionReader, so that all gates agree on the version.

## Review

- Round 1: Done
- Round 2: Done
## Notes

- Verified the three findings against the claim. The workflow still guessed the root from the binary path, pruning could fail the run, and only the YAML samples job built the consumer project.
- The attestation partial and its duplicate ReadPropsVersion were already gone. Package layout and green-key verification both use PropsVersionReader.Read.
- No test file references WorkflowCommand directly. Exercise the samples stage from a subfolder and check the workflow configuration separately.
- Master changed both attestation paths to pass CiMode in af3532fb0. Keep those signatures independent of root lookup. A three-way file comparison against origin/master retained both CiMode arguments and the Git.FindRoot() property without conflicts.

## Results

The workflow now uses Git.FindRoot() so that running from a subfolder finds the same repository and packages. Local and hosted samples stages both build the DevCli consumer project and fail if it fails. GitHub Actions tolerates package pruning errors because seven-day retention still limits artifact lifetime.

### How to validate

- Build with `./bin/dev build`. Passed after the CLI self-install on resume.
- Smoke with `cd tools && ../bin/dev workflow --mode pr --stage samples`. Expect the repository samples directory, one consumer check and a successful pipeline. All 68 samples passed and the consumer project built with zero warnings or errors. SHA-256 checks confirmed all six packages were unchanged.
- Parse `.github/workflows/workflow.yml` with PyYAML. Expect the pruning step to allow failure, the CI stage to remain blocking and no separate consumer step. All three assertions passed. Live artifact deletion was not exercised.
- `ganda repo audit --fix` passed 47 checks on resume with zero failures. Warnings were task-live-dead-end (store read failed for one task) and written-paths (104 unmatched paths).

### Review

- Round 1, effort 1, roster general, reviewed 58ddce196. Disposition: clean.
- Round 2, effort 1, roster general, reviewed the changes since round 1 up to 11df61a1a. Disposition: clean.
- Findings across both rounds: 0 bugs, 0 suggestions, 0 nits. None open, fixed or wontfix.
- The goal restatement matches the task. The reviewer read the diff and the record above and ran no build, test or audit. In round 2 a trial merge with the local copy of origin/master had no conflicts and kept both CiMode arguments. The merged code was not built.
- Paths: `review/review-framework.md`, `review/round-1/` and `review/round-2/`.
