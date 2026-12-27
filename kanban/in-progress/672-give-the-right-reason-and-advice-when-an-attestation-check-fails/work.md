## Goal (implementer restatement)

Give the right reason and advice when an attestation check fails.

- RR-devcli-07: A failed fetch of the attestation notes is reported as a missing attestation.
- RR-ci-tool-02: On a pull request, the attestation warning gives advice that cannot work.
- Confirm first: ci-tool-02. On a pull request, the warning tells the author to attest master, which attests a different tree.
- Add a `FetchFailed` status with the first line of the git error and the advice to try again.
- On a pull request, leave out the two sentences of advice. Both texts are in DevCli, so every consumer gets the fix.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- If RR-ci-tool-02 does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Implementation by Codex for task 672 on 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T05:43:44Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session a37b2b31-0ab2-458e-87ab-12bc5a2b88dc, max-turns 80, artifacts verdict.json — 2026-12-27T05:46:39Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T05:55:17Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T06:17:05Z
- Conflict: ci found origin/master (f2798ac39) conflicting in source/timewarp-nuru-devcli/migration-notes.md; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T06:05:10Z

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
- Round 3: Done
## Notes

Confirmed both findings before editing. The runner discards fetch errors other than a missing ref when local lookup returns no note. The release guard then recommends attesting. Both workflow-command.cs and workflow-command.green-key.cs use the shared policy step in release-pipeline.gates.cs. With the default warn policy in dev.jsonc, Describe suggests pulling master for the PR tree and the banner suggests enforcing the shared policy. The repeated advisory also includes the master advice.

## Results

DevCli now reports `FetchFailed` with the first Git error line and retry advice when a notes fetch fails and no local note is available. A missing remote ref and a missing tree note retain their distinct outcomes. Pull request builds and green-key skips still verify the tree, but their warnings omit the suggestions to pull master and enforce attestation. Merge and release guidance stays in place. Callers of `AttestationVerifyRunner.Describe` now supply `isPullRequest` explicitly.

Round 1 disposition — fixed M1 by registering release-03 in standalone CI, M2 by documenting the fetch refusal and PR wording, and M3 by requiring explicit context in both methods and removing the environment fallback.

Review disposition: clean after 3 rounds (effort 1, `general` reviewer). Round 3 covered the merge of `origin/master` and raised nothing new. Final counts: 1 bug and 2 suggestions fixed, 0 open, 0 wontfix. Records are in `review/review-framework.md`, `review/round-1/`, `review/round-2/` and `review/round-3/`.

### How to validate

- Smoke by running the two targeted files below. The attestation suite’s temporary Git repositories exercise an unreachable origin, a missing ref, a missing tree note and a signed local note.
- Expect retry advice for a failed fetch, refusal under require and continuation under warn. Expect the PR advisory and its repeat to identify the unattested tree without master or enforcement advice. Merge warnings keep both suggestions.
- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/release-03-target-attestation.cs tests/timewarp-nuru-tests/devcli/release-04-pipeline.cs` passed both files in sequence.
  - `release-03-target-attestation.cs` passed 9/9 including the PR wording case.
  - `release-04-pipeline.cs` passed 9/9.
- `tests/ci-standalone/run-standalone-tests.cs` is the CI driver with no `#if !JARIBU_MULTI` guard. CI runs it.
- `ganda repo audit --fix` passed 48 checks with 0 failures after shortening the migration notes to 500 lines. Two warnings remain for a live-task store read failure and 104 unmatched paths.

#### Fix pass 3

Merged `origin/master` at `f2798ac39` into the task branch. The only conflict was in the next-release section of DevCli’s migration notes. It now includes both the required `isPullRequest` argument and the automatic build rule for `.github/actions`.

- Smoke by checking the two entries under “Next release after 4.0.0-beta.31” and running the targeted tests below.
- Expect PR warnings to omit master advice and changes under `.github/actions` to require a build even when `.github/**` is excluded.
- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/release-03-target-attestation.cs tests/timewarp-nuru-tests/devcli/pull-request-build-01-classifier.cs` passed both files in sequence.
  - `release-03-target-attestation.cs` passed 9/9.
  - `pull-request-build-01-classifier.cs` passed 24/24.
- `ganda repo audit --fix` passed 48 checks with 0 failures. The live-task store read failed for one task and 104 written paths were unmatched.
