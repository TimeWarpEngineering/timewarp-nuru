# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 63dba15b42c095d38dd1e31538b1f25a02db572d..b4aba14183d8dd7faf3115c3b53783a0a9716b40
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/timewarp-nuru-tests/devcli/release-03-target-attestation.cs:80

Violation. The only test for RR-ci-tool-02, Pull_request_omits_master_and_enforcement_advice_without_skipping_verification, never runs in CI. Trigger (produced): every CI run. The method is inside #if !JARIBU_MULTI, so the multi-mode assembly compiles it out, and release-03-target-attestation.cs is not in the standaloneTests list in tests/ci-standalone/run-standalone-tests.cs. Impact: the pull request wording can regress with green CI; the recorded 9-test pass came from running the file directly. Fix: move the test to a file that already runs standalone, such as release-04-pipeline.cs (it already compiles ReleasePipeline), or add release-03 to the standaloneTests list and name the gated case in that file's Design region, as generator-19 and generator-20 do. Recurrence: a check that every test file with a #if !JARIBU_MULTI test method is on the standalone list.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/developer/guides/releasing.md:126

Opportunity, documentation drift. Trigger (produced): an operator hits a FetchFailed refusal and looks it up. The guide's status list omits FetchFailed, its remedy table sends 'any other' status to ganda repo attest, which is the wrong advice this task removes, and the quoted refusal 'is not attested' is not the FetchFailed text. source/timewarp-nuru-devcli/migration-notes.md:290-294 also lists outcomes without FetchFailed and gives the 'pull master locally' message with no pull request exception. Impact: the docs still give the wrong reason and advice. Fix: add FetchFailed to the guide's status list and a remedy row (check access to origin, rerun dev release), and mention its different headline. In the migration notes, add the FetchFailed outcome and message, and say pull request runs omit the pull-master and enforcement advice. Recurrence: none proposed; this is prose.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/services/attestation-verify-runner.cs:167

Opportunity. The optional parameters let a caller silently keep the wrong pull request advice. Trigger (produced): timewarp-architecture calls AttestationVerifyRunner.Describe(attestationVerifyOutcome) at tools/dev-cli/endpoints/workflow-template-repository.cs:147 from its classify job, which runs on pull_request. After upgrading DevCli it compiles unchanged, gets isPullRequest=false and still prints 'pull master locally'. The card says the fix reaches every consumer. In addition, RunAttestationPolicyStepAsync (release-pipeline.gates.cs:238) takes CiMode? ciMode = null and falls back to GITHUB_EVENT_NAME. All three production callers and the test pass a mode, and I found no call to it in the other org repos' master checkouts, so the fallback is dead code. It also disagrees with CiModeDetector, which maps an unset event to Pr. Fix: make isPullRequest required on Describe, make ciMode a required CiMode on RunAttestationPolicyStepAsync, and delete the environment fallback. Add one line to the migration notes under the next release telling callers of Describe to pass it. Breaking changes are allowed here. Recurrence: the required parameter makes a caller that has not decided fail to compile.

## Reviewer summary

I reviewed task 672 round 1 at b4aba1418 (general axis, effort 1). The change is correct. A failed notes fetch with no local note now reports FetchFailed with the first git error line and retry advice. A missing ref and a missing note keep their own outcomes, and the release guard refuses or warns without telling the operator to attest. In this repo, pull request runs and green-key skips drop both advice sentences, including in the repeated advisory. The goal restatement matches the task, so there is no misread to record.

Three findings are open:
- M1 (bug): the only test of the pull request wording is compiled out of the multi-mode CI assembly, and its file is not on the standalone list, so CI never runs it.
- M2 (suggestion): the releasing guide and the DevCli migration notes still describe the old statuses, remedies and messages.
- M3 (suggestion): the new parameters are optional, so timewarp-architecture's pull request job would silently keep the 'pull master' advice after upgrading. The null fallback in the shared policy step has no caller.

I ran no build, tests or audit. I read the diff, the recorded results, the CI test lists and the callers in the other org repos. The recorded pass of 9 tests is a direct run of the file, which is why it did not show M1. I wrote no kitchen files. The review disposition line in Results is still to be added once the findings are closed.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
