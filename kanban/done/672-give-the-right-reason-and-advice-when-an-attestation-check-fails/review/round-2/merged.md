# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: b4aba14183d8dd7faf3115c3b53783a0a9716b40..9d43141d5ddc4029157aff64c338d13b4b9627dc
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/ci-standalone/run-standalone-tests.cs:59

Violation in round 1: the only pull request wording test was compiled out of the multi-mode CI assembly and its file was not on the standalone list, so CI never ran it. Fixed: release-03-target-attestation.cs is now in standaloneTests and the Design region names the gated case. The devcli test props compile release/*.cs, so ReleasePipeline is available to the standalone file.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/developer/guides/releasing.md:126

Opportunity in round 1, documentation drift: the releasing guide and migration notes omitted FetchFailed and the pull request wording. Fixed: the guide now has the FetchFailed headline, status and remedy row, and migration-notes.md lists the FetchFailed message and says pull requests omit the pull-master and enforcement advice. Both agree with Describe and ReleaseAttestationGuard.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/services/attestation-verify-runner.cs:167

Opportunity in round 1: optional parameters let a caller silently keep the wrong pull request advice, and the environment fallback was dead code. Fixed: isPullRequest is required on Describe, ciMode is a required CiMode on RunAttestationPolicyStepAsync, and the GITHUB_EVENT_NAME fallback is deleted. The three production callers and the tests pass the mode, and the migration notes tell callers of Describe to pass it.

## Reviewer summary

Round 2 review of task 672 at 9d43141d5 (general axis, effort 1). The fix commit bb25be915 resolves all three round 1 findings, and I found no new ones, so the disposition is clean.

- M1 fixed: release-03-target-attestation.cs is now on the standalone CI list, so CI runs the pull request wording test. That directory's props compile ReleasePipeline, which the test needs.
- M2 fixed: the releasing guide and the DevCli migration notes now describe FetchFailed, its headline and remedy, and the shorter pull request wording. I compared both with the code's messages and they agree.
- M3 fixed: isPullRequest and ciMode are now required, and the GITHUB_EVENT_NAME fallback is gone. Every caller in this repo passes the mode, and the migration notes tell other callers what to change.

I ran no build, tests or audit. I relied on the recorded results: build passed, release-03 passed 9/9, release-04 passed 9/9, and the audit had 0 failures. The full standalone CI run is not in the record, so CI will be the first to run release-03 from that list.

Follow-up: timewarp-architecture calls Describe without the new argument, so it will fail to compile when it upgrades DevCli until it passes isPullRequest. That is intended and is in the migration notes.

I added the review disposition to Results in work.md and left it unstaged for the host.
