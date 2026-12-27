# Review round 5 — merged

Written by the host from review/round-5/verdict.json.

- Scope reviewed: 1449a16445d6dc5b9cf8e4266e3d7d780b8704db..742bfcd8cc8cec380d72213435b8c86d115f37bc
- Round: 5
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 3 | 0 |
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

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/services/attestation-verify-runner.cs:149

Violation. Shipped code detected a missing program only by catching Win32Exception, but Amuru 3.0.0-beta.19 returns a result with NotFound = true and exit code -1. A missing openssl was reported as a bad signature, and a missing gh as a sign-in or run-list failure. Fixed in 5be127760: attestation-verify-runner.cs, release-command.cs (through ReleaseGuard.CheckAuthentication), release-pipeline.gates.cs, dev-doctor-path.cs, capabilities-client.cs and green-key-ledger-io.cs test NotFound before the exit code and return the existing missing-program outcome. The three Design comments are updated. The new test Missing_tools_report_launch_failures in release-04-pipeline.cs uses an empty PATH and expects VerifierUnavailable, GhUnavailable, the install-gh message and a null doctor result. The remaining Win32Exception sites reach the same outcome through the exit code.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/terminal-abstractions.md:163

Opportunity (documentation drift). The terminal guide and the feature overview still taught the CSS color names that Terminal 2.0.0-beta.11 removed. Fixed in 5be127760: the CSS examples and claims are deleted, and the guide shows BrightBlue and WithStyle with AnsiColors.Cyan and AnsiColors.Magenta, as the samples do. A repo-wide search outside kanban finds no remaining CSS color claim.

## Reviewer summary

Round 5 is clean. M3 and M4 are fixed, M1 and M2 stay fixed, and there are no new findings.

I reviewed the changes since round 4, which are the fix pass in 5be127760 plus kitchen-only commits.

**M3 (missing programs):** every place round 4 named now checks Amuru's NotFound flag before the exit code. A missing openssl gives "verifier unavailable" again, not "possible tampering". A missing gh gives the install advice again. The doctor check returns null for a missing program. The capabilities client logs a failed start, and the green-key lookup reports "unavailable". A new test runs with an empty PATH and covers openssl, gh sign-in, the CI run lookup and the doctor check. The capabilities client and green-key changes have no missing-program test of their own; I checked those by reading the code.

**M4 (color docs):** the terminal guide and the feature overview no longer mention the removed CSS colors. They now show bright ANSI colors and WithStyle, as the samples do.

I ran no build, tests, audit or targeted command. The implementer's record covers self-install, the build, both test files and the audit for this fix.

**Before merge:** PR 536 has no CI result for the fixes. The last completed run, 52121402281, failed before them. GitHub also reports the PR as conflicting with master. A local trial merge with origin/master at cab74c83d was clean and carried the M3 fix into the green-key file that master moved into the shipped DevCli content. With rename detection turned off, that same file conflicts, which may be what GitHub sees. The branch needs master merged in and a green CI run.

The published analyzer package versions still need to be unlisted by hand. I added the round 5 result and a clean disposition to work.md. There is no new misread of the task.
