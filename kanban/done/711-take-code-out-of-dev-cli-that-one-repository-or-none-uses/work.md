## Goal (implementer restatement)

- Take code out of DevCli that one repository, or none, uses.
- RR-devcli-13. Delete DevAuditTreeStamp, its test and its documentation. Keep IDevAuditPassCache, which ganda implements.
- Guard the two calls, or correct the Design.
- RR-devcli-14. Move the two nuru-only package checks to tools/dev-cli/.
- Delete the wrapper and both old config paths.
- ReadAssemblyBuildInfo stays, because the new release check uses it.
- Move Roslynk's config file when it takes the new version.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Session

- 2026-12-27. Verified the findings against the claimed tree after 709.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T16:40:36Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 1b6d0e63-cec0-4b85-a171-e2f669ca7c97, max-turns 200, artifacts verdict.json — 2026-12-27T16:42:45Z

- Fix pass 2 addressed M1–M4. Updated the migration notes, changelog, release guide and readme. Removed the terminal constructor and updated five explicit calls and four target-typed calls.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T16:48:38Z

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
## Notes

- The shared release pipeline still calls FindDebugAssemblies. Its entry reader and ReadAssemblyBuildInfo stay shared. Nuru's workflow and tests compile the two local members through a partial class.
- Corrected the runner Design. Only KeyAsync failures other than cancellation count as no key. HasPass and RecordPass errors propagate.
- Roslynk must move .timewarp/dev.jsonc to .tools/timewarp/dev-cli/dev.jsonc when it takes the new pin. No release or Roslynk pin change belongs to this task.
- The first CLI bootstrap reported CA1822 after conflict reporting was removed. Made LoadAsync static. The first pass kept the constructor until M4 identified the unused dependency.

## Results

DevCli now reads only `.tools/timewarp/dev-cli/dev.jsonc`. Move older configurations there before upgrading or the readers will use defaults. The locator returns a nullable path and RepoConfigService now uses a parameterless constructor. Nuru's package entry list and named assembly check now compile only with Nuru's tooling and tests. The shared release check still scans packages for debug assemblies. Removed the unused parser wrapper and tree stamp, retained the repository cache hook, and documented which cache errors propagate.

### Review disposition

- Clean after two rounds with the `general` reviewer (effort 3, then effort 2).
- Final counts are 0 open, 4 fixed (M1 to M4, all suggestions) and 0 wontfix.
- See `review/review-framework.md`, `review/round-1/merged.md` and `review/round-2/merged.md`.

### How to validate

- Smoke by running `./bin/dev build`, then `./bin/dev test` with the eight files below as arguments in order. Expect defaults for retired paths, worktree-local vendor configuration, and passing package, parsing, cache and doctor checks.
- `./bin/dev build` passed with zero warnings and errors.
- `tests/timewarp-nuru-tests/devcli/dev-cli-config-01-discovery.cs` passed 5 tests.
- `tests/timewarp-nuru-tests/devcli/dev-cli-config-02-vendor-path.cs` passed 5 tests.
- `tests/timewarp-nuru-tests/devcli/packable-projects-01-parse.cs` passed 21 tests after renaming a lambda parameter for TWA0023.
- `tests/timewarp-nuru-tests/devcli/nupkg-layout-01-check.cs` passed 4 tests.
- `tests/timewarp-nuru-tests/devcli/nupkg-layout-02-csproj-gate-parity.cs` passed 3 tests.
- `tests/timewarp-nuru-tests/devcli/nupkg-layout-03-release-configuration.cs` passed 5 tests.
- `tests/timewarp-nuru-tests/devcli/audit-03-pass-cache-and-subset.cs` passed 14 tests after renaming a lambda parameter for TWA0023.
- `tests/timewarp-nuru-tests/devcli/doctor-03-checks.cs` passed 17 tests.
- Inspected all 85 C# entries in the built DevCli NuGet archive with Python zipfile. Confirmed the local and deleted members and retired paths are absent, while the shared reader, release scan, cache interface, vendor path and TryParse method remain.
- `ganda repo audit --fix` passed after shortening the migration history to meet the line cap. 47 passed, 0 failed, 3 nonblocking notices covering the live task 716, a task-store read and unmatched paths.

#### Fix pass 2

- Smoke by running `./bin/dev build` and one `./bin/dev test` invocation with the four files below in order. Expect the parameterless service to compile and the version, attestation and release checks to pass.
- `./bin/dev build` passed with zero warnings and errors.
- `tests/timewarp-nuru-tests/devcli/check-version-04-endpoint-zero-package.cs` passed 1 test.
- `tests/timewarp-nuru-tests/devcli/check-version-07-endpoint-fail-closed.cs` passed 13 tests.
- `tests/timewarp-nuru-tests/devcli/release-03-target-attestation.cs` passed 9 tests.
- `tests/timewarp-nuru-tests/devcli/release-04-pipeline.cs` passed 10 tests.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 nonblocking notices for live task 716, a task-store read and unmatched paths.
