# Review round 5 — general

Written by the host from review/round-5/verdict.json.

- Scope reviewed: 1449a16445d6dc5b9cf8e4266e3d7d780b8704db..742bfcd8cc8cec380d72213435b8c86d115f37bc
- Round: 5
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: tests/devcli-consumer-check/devcli-consumer-check.csproj:42

Opportunity. The DevCli consumer check compiled the shipped content with SourceGenerators 1.0.0-beta.23 while the repo and its consumers use beta.24. Fixed in e9da11c6e: the VersionOverride item is deleted, so the check follows the central pin. This round's delta does not touch it.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-devcli/migration-notes.md:12

Opportunity (documentation drift). The changelog and the DevCli migration notes did not cover the retired analyzers package or the new DevCli dependency minimums. Fixed in e9da11c6e: the changelog lists both, and the migration notes name the new minimums. This round's delta does not touch them.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-devcli/content/any/services/attestation-verify-runner.cs:149

Violation. Shipped code detected a missing program only by catching Win32Exception, but Amuru 3.0.0-beta.19 returns a result with NotFound = true and exit code -1. A missing openssl was reported as a bad signature, and a missing gh as a sign-in or run-list failure. Fixed in 5be127760: attestation-verify-runner.cs, release-command.cs (through ReleaseGuard.CheckAuthentication), release-pipeline.gates.cs, dev-doctor-path.cs, capabilities-client.cs and green-key-ledger-io.cs test NotFound before the exit code and return the existing missing-program outcome. The three Design comments are updated. The new test Missing_tools_report_launch_failures in release-04-pipeline.cs uses an empty PATH and expects VerifierUnavailable, GhUnavailable, the install-gh message and a null doctor result. The remaining Win32Exception sites reach the same outcome through the exit code.

### M4 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/terminal-abstractions.md:163

Opportunity (documentation drift). The terminal guide and the feature overview still taught the CSS color names that Terminal 2.0.0-beta.11 removed. Fixed in 5be127760: the CSS examples and claims are deleted, and the guide shows BrightBlue and WithStyle with AnsiColors.Cyan and AnsiColors.Magenta, as the samples do. A repo-wide search outside kanban finds no remaining CSS color claim.

## Reviewer notes

Reviewed the delta since round 4 (1449a1644..742bfcd8c). The only product commit is 5be127760.

M3: read each changed call site against the Amuru beta.19 source. GhRunListResult carries the CommandOutput, so checking Output.NotFound before Success is correct. In the openssl, gh sign-in and green-key code, a caught start failure and NotFound now lead to the same outcome. Searched every other Win32Exception site in source and tools; each one treats a nonzero exit code the same as a start failure, so none needs a change. The members made internal for the test are in shipped DevCli content but stay internal. The new test changes PATH for the process and restores it. The file is excluded from the multi-mode CI assembly and runs in the standalone list, so it does not affect other tests.

M4: compared the guide with the two color samples. The methods and constants match, and the added TimeWarp.Terminal using is needed.

The recorded Results cover this delta: self-install, build, both test files and audit. The restatement now lists M3 and M4 correctly, and there is no new misread.

Integration: a local trial merge with origin/master at cab74c83d is clean and keeps the NotFound check in the moved green-key-ledger-io.cs. GitHub still reports PR 536 as conflicting and has no checks for the fix commits. That is for the host and CI, not a finding on the diff.

Conclusion: no open findings.
