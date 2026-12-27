# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 142e99c1af644ebfc68569e729ce52165cbacd1d..5a0075df5777fbebb4f0e8403e7c028f825f5b5b
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/ci-standalone/run-standalone-tests.cs:146

Violation. `dev test` and `dev test --phase standalone` can still pass against an old library build, so RR-dev-cli-01 is ticked but not fixed for the standalone phase. JaribuDevTestRunner passes --no-cache only to the suite runfile. That suite then starts each standalone test file with `DotNet.Run().WithFile(fullPath).WithProperty("BuildProjectReferences", "false")` and no WithNoCache(). Those files get timewarp-nuru and the analyzers through tests/Directory.Build.props, the same setup that misses library edits. Trigger (produced): run the suite, edit only source/timewarp-nuru or the analyzers, and run it again on the same machine. The shared projects are rebuilt, but each child reuses its cached output with the old DLL. Checked with one targeted probe in a temp folder, using the child's flags: after changing the library from 'first' to 'second' and rebuilding it, the cached run printed 'first' and the run with --no-cache printed 'second'. Impact: a false pass for the standalone files, which include most Roslyn-hosted generator tests. work.md says child processes keep their own caching, but this child runner is Nuru's own suite, not a consumer's. Fix: add `.WithNoCache()` to the child DotNet.Run() chain and give the reason in that file's Design region. Keep BuildProjectReferences=false and the Debug shared build. Correct the spec correction in work.md that excludes child processes. Recurrence: a test or check that suite runners starting runfiles pass --no-cache.

### M2 — Severity: suggestion — Status: open

- Location: changelog.md:8

Opportunity. The [Unreleased] section has no entry for this change, although DevCli changes that consumers see are recorded there. Trigger: a repo that uses JaribuDevTestRunner updates TimeWarp.Nuru.DevCli. Impact: its tests move from Debug to Release and every run bypasses the runfile cache (the implementer measured a repeat run going from 2.3 s to about 10 s), with nothing in the changelog to explain it. Fix: add a DevCli entry (649) under [Unreleased] that says `dev test` with the Jaribu runner now runs Release with --no-cache, why, and that `configuration: "Debug"` restores Debug.

### M3 — Severity: nit — Status: open

- Location: source/Directory.Build.props:31

Opportunity. The comment on Release-only packing says samples, tests and file-based programs reference these projects and build them in Debug. After this change, `dev test` builds named files and the multi-mode suite in Release, so GeneratePackageOnBuild is on for those referenced projects. Trigger: any `dev test` run. Impact: a reader would wrongly conclude that a test run can never pack. Checked with one targeted run: after a Release build of timewarp-nuru, a Release run of dev-test-01-session.cs left all six nupkg hashes unchanged, so behavior is fine and only the comment is wrong. Fix: reword it to say that direct runs and the standalone phase build Debug, that `dev test` builds Release, and that packing is skipped when its inputs are unchanged, with the package integrity gate as the check.

## Reviewer notes

Reviewed the full diff, the task, the Goal restatement, the spec corrections and the recorded results. Also read NuruDevTestRunner, the multi-mode and standalone suite runners, the workflow command's package integrity gate, the Release packing setup, and Jaribu's coverage relaunch code (by search only).

The restatement matches the task, so there is no misread. The spec corrections hold: Nuru has no private test endpoint, its partial TestCommand adds only --phase and --coverage, and the shared session refuses --filter for the Jaribu runner. The caching problem was reproduced in this repository before the runner was changed, as the task required. The BannedSymbols.txt wording change is unrelated to the task and harmless.

The runner change is sound. Configuration defaults to Release to match dev build and can be overridden, --no-cache is always passed, and the new test checks the command line for both the default and a Debug override. The recorded build, changed-file test and audit cover the implementer's part; the full suite in Release is left to CI.

The main gap is the standalone phase, whose child runs stay cached and can test an old library (M1, confirmed with a probe). The change also needs a changelog entry (M2) and leaves one comment outdated (M3). A suspected package integrity failure from Release test runs did not occur in a one-file check.
