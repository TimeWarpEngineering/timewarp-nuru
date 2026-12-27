# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 5a0075df5777fbebb4f0e8403e7c028f825f5b5b..03915a776e79903d32a34a517b28f272f157ac2d
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/ci-standalone/run-standalone-tests.cs:155

Violation. The standalone phase started each test file with a cached dotnet run, so those files could pass against an old library build. Fixed in 5cfea7d03: the child DotNet.Run() chain now has WithNoCache(), and so does the launch of the standalone suite at tests/ci-tests/run-ci-tests.cs:48. Both Design regions give the reason. The serial Debug builds and BuildProjectReferences=false are kept, and the spec correction in work.md now covers the nested launches. The implementer captured 57 child commands with --no-cache and BuildProjectReferences=false.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:73

Opportunity. The changelog had no entry for the change to Release and --no-cache. Fixed in 5cfea7d03: the Changed list under [Unreleased] now has a DevCli entry (649) that gives the Release default, the configuration: "Debug" override, the slower repeat runs and the reason for --no-cache.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/Directory.Build.props:31

Opportunity. The Release-only packing comment said tests always build these projects in Debug. Fixed in 5cfea7d03: it now says direct runs and standalone tests use Debug, dev test uses Release for named files and the multi-mode suite, packing is skipped when inputs are unchanged, and the package integrity gate checks the packages. The history from task 503 is kept.

## Reviewer summary

Round 2 is clean: M1, M2 and M3 are fixed, and there are no new findings.

- M1: the multi-mode suite now starts the standalone suite with --no-cache, and the standalone suite starts each test file with --no-cache. The shared projects are still built once in Debug first, and the children still use BuildProjectReferences=false, so the parallel runs do not rebuild them. Round 1's probe had already shown that --no-cache with these flags picks up the edited library.
- M2: the changelog has an Unreleased entry covering the Release default, how to go back to Debug, and the slower repeat runs.
- M3: the packing comment now describes which runs build Debug and which build Release.

I also checked the other places where tests start runfiles. The two MCP host tests run samples that name the library with #:project in the file, which the task describes as the form that avoids the stale cache. The scripts in tests/scripts still start the suite with a cached run, but they are legacy wrappers for direct runs, which the task's spec corrections leave out of scope.

I read the diff and the recorded results only. I ran no build, tests, audit or probe this round. The implementer recorded a passing build, 13 passing tests in the changed test file, a captured list of the 57 child commands with the right flags, and an audit with 0 failures.

Remaining risk: nobody has run the full suite in Release yet, and no pull request is open, so CI will be the first full run. The branch was also 9 commits behind master when I checked.

I added the round 2 disposition to work.md and left it unstaged.
