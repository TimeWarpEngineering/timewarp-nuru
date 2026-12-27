# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 63dba15b42c095d38dd1e31538b1f25a02db572d..b4aba14183d8dd7faf3115c3b53783a0a9716b40
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/timewarp-nuru-tests/devcli/release-03-target-attestation.cs:80

Violation. The only test for RR-ci-tool-02, Pull_request_omits_master_and_enforcement_advice_without_skipping_verification, never runs in CI. Trigger (produced): every CI run. The method is inside #if !JARIBU_MULTI, so the multi-mode assembly compiles it out, and release-03-target-attestation.cs is not in the standaloneTests list in tests/ci-standalone/run-standalone-tests.cs. Impact: the pull request wording can regress with green CI; the recorded 9-test pass came from running the file directly. Fix: move the test to a file that already runs standalone, such as release-04-pipeline.cs (it already compiles ReleasePipeline), or add release-03 to the standaloneTests list and name the gated case in that file's Design region, as generator-19 and generator-20 do. Recurrence: a check that every test file with a #if !JARIBU_MULTI test method is on the standalone list.

### M2 — Severity: suggestion — Status: open

- Location: documentation/developer/guides/releasing.md:126

Opportunity, documentation drift. Trigger (produced): an operator hits a FetchFailed refusal and looks it up. The guide's status list omits FetchFailed, its remedy table sends 'any other' status to ganda repo attest, which is the wrong advice this task removes, and the quoted refusal 'is not attested' is not the FetchFailed text. source/timewarp-nuru-devcli/migration-notes.md:290-294 also lists outcomes without FetchFailed and gives the 'pull master locally' message with no pull request exception. Impact: the docs still give the wrong reason and advice. Fix: add FetchFailed to the guide's status list and a remedy row (check access to origin, rerun dev release), and mention its different headline. In the migration notes, add the FetchFailed outcome and message, and say pull request runs omit the pull-master and enforcement advice. Recurrence: none proposed; this is prose.

### M3 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-devcli/content/any/services/attestation-verify-runner.cs:167

Opportunity. The optional parameters let a caller silently keep the wrong pull request advice. Trigger (produced): timewarp-architecture calls AttestationVerifyRunner.Describe(attestationVerifyOutcome) at tools/dev-cli/endpoints/workflow-template-repository.cs:147 from its classify job, which runs on pull_request. After upgrading DevCli it compiles unchanged, gets isPullRequest=false and still prints 'pull master locally'. The card says the fix reaches every consumer. In addition, RunAttestationPolicyStepAsync (release-pipeline.gates.cs:238) takes CiMode? ciMode = null and falls back to GITHUB_EVENT_NAME. All three production callers and the test pass a mode, and I found no call to it in the other org repos' master checkouts, so the fallback is dead code. It also disagrees with CiModeDetector, which maps an unset event to Pr. Fix: make isPullRequest required on Describe, make ciMode a required CiMode on RunAttestationPolicyStepAsync, and delete the environment fallback. Add one line to the migration notes under the next release telling callers of Describe to pass it. Breaking changes are allowed here. Recurrence: the required parameter makes a caller that has not decided fail to compile.

## Reviewer notes

Reviewed the full diff against the card and the goal restatement, which match. Traced VerifyAsync: the FetchFailed branch is reached only when no local note is readable and the fetch failed for a reason other than a missing remote ref, so a cached valid note still verifies and RefMissing and NoNote stay distinct. An empty stderr falls back to the exit code. Describe and ReleaseAttestationGuard both handle the new status, and require still fails closed. The CI mode reaches the policy step from the PR/merge workflow, the green-key skip and the release pipeline, and the repeated advisory uses the same trimmed message. The existing tests gained an origin so they still reach NoNote and RefMissing; no assertion was weakened. Checked CI coverage of the new tests, the docs that list the statuses, and callers in other org repos, which gave M1, M2 and M3. The recorded build, targeted test and audit results are present; no gates were rerun.
