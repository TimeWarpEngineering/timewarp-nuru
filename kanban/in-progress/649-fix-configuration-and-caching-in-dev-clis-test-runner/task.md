# Fix configuration and caching in DevCli's test runner

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-dev-cli-01:** `dev test` can pass against an old copy of the library.
- [ ] **RR-dev-cli-04:** The `test` command is a private copy of one that DevCli ships (deletion).

## What to do

In timewarp-nuru. `JaribuDevTestRunner` passes no configuration, so it cannot test a Release build. It also does not pass
`--no-cache`, so it can reuse an old library build when the reference comes from a `Directory.Build.props`. That second
problem was measured here but not in repos that use the shared runner, so test it there first.

## Findings

### RR-dev-cli-01

- **Where:** `tools/dev-cli/endpoints/test.cs:115-136`, with the cause in
  `tests/Directory.Build.props:33`.
- **Fix:** delete the `ProjectReference` at `tests/Directory.Build.props:33` and put
  `#:project $(RepositoryRoot)source/timewarp-builder/timewarp-builder.csproj` in each test file. That
  covers `dev test`, coverage runs and direct runs. The alternative is `WithNoCache()` in `test.cs`. It
  leaves direct runs wrong, and it took one test file from 2.5 s to about 6 s.

### RR-dev-cli-04

- **Fix:** delete `--filter` (RR-dev-cli-02).

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1a1eaf9f3.
- Change only what this card names. Stop before a release.
- Test the caching problem in a repository that uses the shared runner before changing it. It was measured only in timewarp-builder.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T14 of the repository review in TimeWarpEngineering/timewarp-builder#030. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
