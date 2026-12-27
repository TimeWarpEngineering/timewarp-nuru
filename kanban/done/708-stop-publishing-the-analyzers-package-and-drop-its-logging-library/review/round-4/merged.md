# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 942af4d57f330ecb3c3186eda3315917c587e711..1449a16445d6dc5b9cf8e4266e3d7d780b8704db
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 2 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/devcli-consumer-check/devcli-consumer-check.csproj:42

Opportunity. The DevCli consumer check compiled the shipped content with SourceGenerators 1.0.0-beta.23 while the repo and its consumers use beta.24. Fixed in e9da11c6e: the VersionOverride item is deleted, so the check follows the central pin. This round's delta does not touch it.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/migration-notes.md:12

Opportunity (documentation drift). The changelog and the DevCli migration notes did not cover the retired analyzers package or the new DevCli dependency minimums. Fixed in e9da11c6e: the changelog lists both, and the migration notes name the new minimums. This round's delta does not touch them.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/services/attestation-verify-runner.cs:138

Violation. Shipped code still detects a missing program by catching Win32Exception, but Amuru 3.0.0-beta.19 no longer throws it for a call that uses WithNoValidation. It returns a CommandOutput with NotFound = true and ExitCode -1 (command-result.cs:316-319 at tag v3.0.0-beta.19; beta.18 has no such handling). b25562642 fixed only capability-search.cs. The other sites have the same defect, caused by this task's package update.

Trigger: run DevCli on a machine without openssl or gh on PATH, for example a stock Windows machine. The code has explicit states for this case, and CI run 52121402281 failed on the same behavior in the capability search test.

Impact:
- attestation-verify-runner.cs:138: a missing openssl becomes BadSignature. The user reads 'attestation invalid (possible tampering)' and is told to re-attest. The Design region at line 26 says a missing binary is VerifierUnavailable, whose remedy is to install openssl.
- release-command.cs:199: a missing gh is reported as 'gh is not authenticated'. The message that says to install gh can no longer appear.
- release/release-pipeline.gates.cs:161: a missing gh becomes GhFailed ('gh run list failed', with advice to retry) and not GhUnavailable.
- dev-doctor-path.cs:73: RunAsync returns a result where its Design region promises null, so 'dotnet is not on PATH' and 'could not start dotnet' can no longer appear.
- source/timewarp-nuru-search/services/capabilities-client.cs:38: a missing CLI is logged as 'returned exit code -1' and not as a failed start.
- tools/dev-cli/services/green-key-ledger-io.cs:42: a missing gh gives LookupStatus.Failed and not Unavailable. Current master has moved this file to source/timewarp-nuru-devcli/content/any/green-key/, so it ships after the next merge.

Fix: at these sites, test NotFound before ExitCode and return the existing missing-program outcome. For the run list, read it from ghRunListResult.Output. Keep a catch only where another start failure, such as permission denied, should give the same outcome. Update the Design comments in dev-doctor-path.cs, github-packages-credential.cs and release-pipeline.gates.cs that say a missing binary throws. The other Win32Exception sites (pull-request-build-classifier, github-packages-credential, benchmark-base-checkout, and the git, dotnet and docker calls in the green-key code) reach the same outcome through the exit code and need no behavior change.

Recurrence: add tests with the program missing (an empty PATH as in search-05, or Amuru's ProgramNotFound mock) that expect VerifierUnavailable, GhUnavailable, the install-gh message and a null doctor result. No test covers these today.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/user/features/terminal-abstractions.md:163

Opportunity (documentation drift). The user guide still teaches the CSS color names that Terminal 2.0.0-beta.11 removed. Lines 163-172 show .Orange(), .Pink(), .Purple(), .Gold(), .Coral(), .Crimson(), .Teal() and .Navy(). Lines 193-195 use AnsiColors.Coral and AnsiColors.DodgerBlue, and line 201 promises '140+ CSS named colors'. documentation/user/features/overview.md:107 promises 'Full CSS named colors support'.

Trigger: copy one of these examples into an app on the version this task pins. Impact: it does not compile. CI run 52121402281 shows CS1061 for Coral, Gold and Navy and CS0117 for AnsiColors.Coral, DeepPink and DodgerBlue in the samples.

Fix: delete the CSS color examples and claims, and show the bright ANSI colors the samples now use. Recurrence: the samples CI stage already compiles this API, so keep the guide's examples in line with those samples.

## Reviewer summary

Round 4 needs a fix pass. Two new findings are open: one bug (M3) and one suggestion (M4).

I reviewed the changes since round 3, which are the fix for CI run 52121402281. That run failed on the capability search test and on two color samples. Both fixes are correct:
- **Capability search:** it now checks Amuru's NotFound flag, so a missing tool gives the install guidance again.
- **Color samples:** they use colors that Terminal beta.11 still has.

**M3 (bug):** the same Amuru change breaks other code in this repo. Since beta.19, a call without validation reports a missing program as a result with exit code -1. Before, it threw an exception. The shipped DevCli still waits for the exception. On a machine without openssl, the attestation check now says "attestation invalid (possible tampering)" where it used to say "install openssl". The release commands also give the wrong advice when gh is missing.

**M4 (suggestion):** the terminal guide and the feature overview still describe the CSS color names that Terminal beta.11 removed. Examples copied from the guide do not compile.

M1 and M2 stay fixed. I ran no targeted command and no gates. M3 comes from reading the Amuru beta.18 and beta.19 source and the callers in this repo, and the failed CI test shows the same behavior. The implementer's record covers the build, the search test, both samples and the audit for this delta.

**CI and master:** CI has not run on the fix commit yet. GitHub reported PR 536 as conflicting, but a local trial merge with the fetched origin/master was clean. Master has moved the green-key code into the shipped DevCli content, so the M3 fix should cover it there after the next merge.

I added the round 4 result to work.md and replaced the old clean disposition. There is no new misread of the task.

## Reviewer detail

fix pass needed for open findings M3, M4
