# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 142e99c1af644ebfc68569e729ce52165cbacd1d..5a0075df5777fbebb4f0e8403e7c028f825f5b5b
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/ci-standalone/run-standalone-tests.cs:146

Violation. `dev test` and `dev test --phase standalone` can still pass against an old library build, so RR-dev-cli-01 is ticked but not fixed for the standalone phase. JaribuDevTestRunner passes --no-cache only to the suite runfile. That suite then starts each standalone test file with `DotNet.Run().WithFile(fullPath).WithProperty("BuildProjectReferences", "false")` and no WithNoCache(). Those files get timewarp-nuru and the analyzers through tests/Directory.Build.props, the same setup that misses library edits. Trigger (produced): run the suite, edit only source/timewarp-nuru or the analyzers, and run it again on the same machine. The shared projects are rebuilt, but each child reuses its cached output with the old DLL. Checked with one targeted probe in a temp folder, using the child's flags: after changing the library from 'first' to 'second' and rebuilding it, the cached run printed 'first' and the run with --no-cache printed 'second'. Impact: a false pass for the standalone files, which include most Roslyn-hosted generator tests. work.md says child processes keep their own caching, but this child runner is Nuru's own suite, not a consumer's. Fix: add `.WithNoCache()` to the child DotNet.Run() chain and give the reason in that file's Design region. Keep BuildProjectReferences=false and the Debug shared build. Correct the spec correction in work.md that excludes child processes. Recurrence: a test or check that suite runners starting runfiles pass --no-cache.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: changelog.md:8

Opportunity. The [Unreleased] section has no entry for this change, although DevCli changes that consumers see are recorded there. Trigger: a repo that uses JaribuDevTestRunner updates TimeWarp.Nuru.DevCli. Impact: its tests move from Debug to Release and every run bypasses the runfile cache (the implementer measured a repeat run going from 2.3 s to about 10 s), with nothing in the changelog to explain it. Fix: add a DevCli entry (649) under [Unreleased] that says `dev test` with the Jaribu runner now runs Release with --no-cache, why, and that `configuration: "Debug"` restores Debug.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: source/Directory.Build.props:31

Opportunity. The comment on Release-only packing says samples, tests and file-based programs reference these projects and build them in Debug. After this change, `dev test` builds named files and the multi-mode suite in Release, so GeneratePackageOnBuild is on for those referenced projects. Trigger: any `dev test` run. Impact: a reader would wrongly conclude that a test run can never pack. Checked with one targeted run: after a Release build of timewarp-nuru, a Release run of dev-test-01-session.cs left all six nupkg hashes unchanged, so behavior is fine and only the comment is wrong. Fix: reword it to say that direct runs and the standalone phase build Debug, that `dev test` builds Release, and that packing is skipped when its inputs are unchanged, with the package integrity gate as the check.

## Reviewer summary

The shared Jaribu runner change is correct for what it launches directly: named files and suite runfiles now run in Release with --no-cache, and a consumer can pick another configuration. One gap remains. Nuru's own `dev test` still starts the standalone phase's test files with a cached `dotnet run`, so those files can pass against an old library build, which is the problem RR-dev-cli-01 describes.

Checks run (no full build, test suite or audit):
1. Temporary probe with the same flags the standalone children use. After a library edit and rebuild, the cached run still printed the old value; the same run with --no-cache printed the new one. This confirms M1.
2. Built source/timewarp-nuru in Release, then ran dev-test-01-session.cs in Release with --no-cache, to see whether Release test runs repack nupkgs and trip the package integrity gate. All 13 tests passed and all six package hashes were unchanged, so there is no finding. This covered one test file, not the multi-mode suite, which also references the MCP, daemon and search projects.

The full suite has not run in Release yet. The implementer ran only the changed test file, and no pull request was open when I checked, so CI will be the first full run.

Open: M1 (bug), M2 (suggestion, missing changelog entry), M3 (nit, outdated comment). I added a review section to work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
