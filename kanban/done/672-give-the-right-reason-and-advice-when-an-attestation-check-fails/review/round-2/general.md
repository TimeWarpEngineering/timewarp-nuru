# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: b4aba14183d8dd7faf3115c3b53783a0a9716b40..9d43141d5ddc4029157aff64c338d13b4b9627dc
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/ci-standalone/run-standalone-tests.cs:59

Violation in round 1: the only pull request wording test was compiled out of the multi-mode CI assembly and its file was not on the standalone list, so CI never ran it. Fixed: release-03-target-attestation.cs is now in standaloneTests and the Design region names the gated case. The devcli test props compile release/*.cs, so ReleasePipeline is available to the standalone file.

### M2 — Severity: suggestion — Status: fixed

- Location: documentation/developer/guides/releasing.md:126

Opportunity in round 1, documentation drift: the releasing guide and migration notes omitted FetchFailed and the pull request wording. Fixed: the guide now has the FetchFailed headline, status and remedy row, and migration-notes.md lists the FetchFailed message and says pull requests omit the pull-master and enforcement advice. Both agree with Describe and ReleaseAttestationGuard.

### M3 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-devcli/content/any/services/attestation-verify-runner.cs:167

Opportunity in round 1: optional parameters let a caller silently keep the wrong pull request advice, and the environment fallback was dead code. Fixed: isPullRequest is required on Describe, ciMode is a required CiMode on RunAttestationPolicyStepAsync, and the GITHUB_EVENT_NAME fallback is deleted. The three production callers and the tests pass the mode, and the migration notes tell callers of Describe to pass it.

## Reviewer notes

Reviewed the delta since round 1 (656714f73..9d43141d5; the only product commit is bb25be915). Checked each earlier finding against the code. For M1, confirmed the standalone list entry, the Design note, and that the devcli test props compile ReleasePipeline for release-03; its fixtures use unique temp directories, so parallel standalone runs do not share state. For M2, compared the new guide and migration-note text with the strings in Describe and ReleaseAttestationGuard; they agree. For M3, confirmed both parameters are required, the environment fallback is gone, and the release pipeline, workflow and green-key callers all pass a CiMode. No test was weakened: the one test edit supplies the new required argument. The goal restatement still matches the task, so there is no misread to record. The recorded build, targeted test and audit results cover the change; no gates were rerun. No new findings.
