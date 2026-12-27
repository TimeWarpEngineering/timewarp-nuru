# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 5a0075df5777fbebb4f0e8403e7c028f825f5b5b..03915a776e79903d32a34a517b28f272f157ac2d
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/ci-standalone/run-standalone-tests.cs:155

Violation. The standalone phase started each test file with a cached dotnet run, so those files could pass against an old library build. Fixed in 5cfea7d03: the child DotNet.Run() chain now has WithNoCache(), and so does the launch of the standalone suite at tests/ci-tests/run-ci-tests.cs:48. Both Design regions give the reason. The serial Debug builds and BuildProjectReferences=false are kept, and the spec correction in work.md now covers the nested launches. The implementer captured 57 child commands with --no-cache and BuildProjectReferences=false.

### M2 — Severity: suggestion — Status: fixed

- Location: changelog.md:73

Opportunity. The changelog had no entry for the change to Release and --no-cache. Fixed in 5cfea7d03: the Changed list under [Unreleased] now has a DevCli entry (649) that gives the Release default, the configuration: "Debug" override, the slower repeat runs and the reason for --no-cache.

### M3 — Severity: nit — Status: fixed

- Location: source/Directory.Build.props:31

Opportunity. The Release-only packing comment said tests always build these projects in Debug. Fixed in 5cfea7d03: it now says direct runs and standalone tests use Debug, dev test uses Release for named files and the multi-mode suite, packing is skipped when inputs are unchanged, and the package integrity gate checks the packages. The history from task 503 is kept.

## Reviewer notes

Reviewed the fix commit 5cfea7d03 and the kitchen commit 03915a776 against the three round 1 findings, the task and the Goal restatement. I also reread the full product diff for context.

All three findings are resolved. Both nested launches pass --no-cache, and the standalone suite still builds the shared projects serially in Debug before its parallel children start, so the change does not make the children rebuild shared projects. The changelog entry and the packing comment match what the code does.

I searched the tests for other launches that could reuse an old library build. The MCP host tests run two samples that reference the library through #:project lines, not only through Directory.Build.props. The JSON args test writes its harness file fresh on each run. The tests/scripts wrappers are legacy entry points for direct runs, which the spec corrections exclude. None of these is a finding.

The restatement matches the task, so there is no misread. The recorded results cover the change: build, the changed test file, the captured child commands and the audit. No targeted command was needed this round. The full suite in Release is left to CI.
