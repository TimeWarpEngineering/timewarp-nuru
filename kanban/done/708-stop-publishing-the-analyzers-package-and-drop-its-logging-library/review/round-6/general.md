# Review round 6 — general

Written by the host from review/round-6/verdict.json.

- Scope reviewed: a0e8fc663376f73cd3c89a28f8a369b0efc83f3c..f1d4ab9472dac98f9531951e2d57aee53d28b749
- Round: 6
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: tests/devcli-consumer-check/devcli-consumer-check.csproj:42

Opportunity. The DevCli consumer check compiled the shipped content with SourceGenerators 1.0.0-beta.23 while the repo and its consumers use beta.24. Fixed in e9da11c6e: the VersionOverride item is deleted, so the check follows the central pin. The fix survives the merge of a0e8fc663. The project restores beta.24 and builds with zero warnings, including the green-key files master added to it.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-devcli/migration-notes.md:12

Opportunity (documentation drift). The changelog and the DevCli migration notes did not cover the retired analyzers package or the new DevCli dependency minimums. Fixed in e9da11c6e: the changelog lists both, and the migration notes name the new minimums. Both edits survive the merge of a0e8fc663.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-devcli/content/any/services/attestation-verify-runner.cs:149

Violation. Shipped code detected a missing program only by catching Win32Exception, but Amuru 3.0.0-beta.19 returns a result with NotFound = true and exit code -1. A missing openssl was reported as a bad signature, and a missing gh as a sign-in or run-list failure. Fixed in 5be127760: each affected site tests NotFound before the exit code, and a test in release-04-pipeline.cs runs with an empty PATH. The merge of a0e8fc663 carries the green-key fix into source/timewarp-nuru-devcli/content/any/green-key/green-key-ledger-io.cs:47, where master moved that file.

### M4 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/terminal-abstractions.md:163

Opportunity (documentation drift). The terminal guide and the feature overview still taught the CSS color names that Terminal 2.0.0-beta.11 removed. Fixed in 5be127760: the examples and claims are deleted, and the guide shows the ANSI colors the samples use. A search of the merged tree outside kanban finds no removed color name in use.

## Reviewer notes

Scope: the delta since round 5 (742bfcd8c..f1d4ab947), which is the merge of origin/master at a0e8fc663 plus kitchen-only commits.

Conflict resolution: I read the merge against a fresh automatic merge. The conflicts were four modify/delete conflicts in tests/scripts and the task's work.md. The four scripts are deleted, as master's task 717 intended, and no reference to them remains outside kanban. The work.md notes from both sides are kept.

Branch changes: I compared the branch's own product diff before and after the merge. The only differences are the four deleted scripts and the new path of green-key-ledger-io.cs. The packaging change, the CS8785 promotion in tests, the package pins and the M3 and M4 fixes are all intact.

Incoming code: I searched the merged tree for the old Amuru calls, removed color names and the deleted logging settings. None remain. The WithProject calls left belong to the Build, Publish and MsBuild builders, which still have it.

Targeted command: dotnet build tests/devcli-consumer-check/devcli-consumer-check.csproj, because master added the green-key files to that project and the record does not name a build of it after the merge. It passed with zero warnings and errors on SourceGenerators beta.24.

Record: work.md covers self-install, build, two test files and the audit after the merge, and leaves the full suites to CI. The restatement covers the latest resume note, and there is no new misread.

Integration: master at b3597476f adds only kanban files after a0e8fc663. The pushed head 33f1f6044 conflicts with it in work.md only, and the unpushed f1d4ab947 merges cleanly. CI on 33f1f6044 was still running.

Conclusion: no open findings.
