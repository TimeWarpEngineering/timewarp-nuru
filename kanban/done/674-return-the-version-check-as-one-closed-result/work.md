## Goal (implementer restatement)

Return the version check as one closed result

- **RR-devcli-10:** Constructed: check-version says "safe to release" for a version below the latest one.
- **RR-devcli-15:** Results travel through the process exit code, and two commands repeat the version check.
- One service returns: new, partly published, all published, lookup failed, no packages, or behind. `check-version`, `release` and the release job each switch on it.
- "Behind the latest version" fails. Widen the Purpose region of `check-version` to say so.
- **Fix:** fail when the source version is lower than the latest one. The Purpose region claims only "has not already been released", so widen it in the same change.

- **Fix:** one service that returns a closed outcome: new, partly published, all published, lookup failed, or no packages. Both commands and the release job switch on it. Give the guards of `dev release` the same shape: an ordered list of steps that each return a verdict, with one place that prints and sets the exit code.
- This does not propose a Ramani machine. Task 568 evaluated one for this pipeline and decided "not now", because the steps are a straight line and the lasting state is outside the process. The code still fits that reason.

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

Confirmed the duplicate feed loops, the pipeline exit-code read and the missing lower-version refusal in the shared DevCli sources after task 673.

The focused run first caught identifier and nullability diagnostics. Compiling the CLI also identified three guards that could be static and a nested conditional. Fixed these before the passing runs below.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T06:21:25Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session d16d8ce5-9f8c-4839-b356-3d979a1eb27b, max-turns 200, artifacts verdict.json — 2026-12-27T06:24:36Z

Round 1 follow-up covers the custom pipeline migration, the Behind refusal during resume, the nuget.org outage abort reason and diagnostic formatting (M1–M4).
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T06:36:19Z

Merged origin/master at fe1b07af0 into the task branch. Kept both changelog entries, the compact shared-source include and the custom pipeline migration. The task branch held the newer copy of this work record.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T06:44:04Z
- Conflict: verify found origin/master (fe1b07af0) conflicting in changelog.md, source/timewarp-nuru-devcli/migration-notes.md; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T06:36:28Z

CI run 52070799406 failed with CS0103 because the shared two-feed suite called ReleasePipeline, which only the standalone DevCli tests compile. Keep the service checks in the shared suite and exercise the release gate in the standalone suite.
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T07:01:55Z

## Results

A single version check now compares the source with the highest version across packages and declared feeds. An older version fails even if it would otherwise qualify for a partial push or a pinned symbol retry. Both commands and the release job consume the six outcomes directly. The release guards run in order and report their verdicts through one loop. Custom pipelines can read the abort reason directly from the result. The migration notes and releasing guide cover the API change and when a newer version blocks a retry.

### How to validate

Smoke with the following commands. The five files ran together in one invocation of `./bin/dev test`.

- `./bin/dev build` passed.
- `dotnet run --file tools/dev-cli/dev.cs -- --help` compiled the shared CLI endpoints and passed.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/check-version-04-endpoint-zero-package.cs` passed 1 test.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/check-version-07-endpoint-fail-closed.cs` passed 12 tests.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/check-version-07b-endpoint-declared-feeds.cs` passed 2 tests.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/check-version-09-two-feed-lookup.cs` passed 17 tests.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/release-01-guard-matrix.cs` passed 38 tests.
- `ganda repo audit --fix` passed 48 checks with 0 failures. Warnings covered one live task skipped after a store read failure and 104 unmatched paths.

Expect an older source version to exit 1 without reporting it safe. An equal, fully published version permits a symbol retry only at the matching pin. A failed feed lookup names the cause. No release was attempted.

#### Round 1 fixes

Smoke with `./bin/dev build` (passed), then run these files together in one `./bin/dev test` invocation.

- `tests/timewarp-nuru-tests/devcli/check-version-07-endpoint-fail-closed.cs` passed 12 tests.
- `tests/timewarp-nuru-tests/devcli/check-version-09-two-feed-lookup.cs` passed 18 tests.
- `tests/timewarp-nuru-tests/devcli/check-version-09b-declared-feed-lookup.cs` passed 10 tests.
- `ganda repo audit --fix` initially flagged the migration notes line cap. After extracting the custom pipeline example, 48 checks passed with no failures. Warnings covered one unreadable live task and 107 unmatched paths.

Expect a simulated nuget.org 503 to produce LookupFailed, a single Error prefix and the same nuget.org abort reason in the service and release job. A matching pin still permits symbol retries for an already released version unless a higher version exists.

#### Verify conflict resolution

Smoke with `./bin/dev build` (passed after CLI self-install), then run the following files together with `./bin/dev test`.

- `tests/timewarp-nuru-tests/devcli/green-key-01-rules.cs` passed 21 tests.
- `tests/timewarp-nuru-tests/devcli/pull-request-build-01-classifier.cs` passed 24 tests.
- `tests/timewarp-nuru-tests/devcli/release-03-target-attestation.cs` passed 9 tests.
- `tests/timewarp-nuru-tests/devcli/check-version-07-endpoint-fail-closed.cs` passed 12 tests.
- `tests/timewarp-nuru-tests/devcli/check-version-09-two-feed-lookup.cs` passed 18 tests.

- `ganda repo audit --fix` passed 48 checks with 0 failures. Warnings covered one live task whose store could not be read and 104 unmatched paths.

Expect changelog-only changes to skip a build, local action changes to trigger one, and the release gate to reject an older version. Compared the two documents with both parents and confirmed the entries for 670 and 674, the attestation instructions and the custom pipeline guide link.

#### PR 504 CI fix

Smoke with `./bin/dev build` (passed), then run both files together with `./bin/dev test`.

- `tests/timewarp-nuru-tests/devcli/check-version-07-endpoint-fail-closed.cs` passed 13 tests.
- `tests/timewarp-nuru-tests/devcli/check-version-09-two-feed-lookup.cs` passed 18 tests.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 notices covering another live walk, one unreadable task store and 104 unmatched paths.

Expect the shared suite to compile without ReleasePipeline. A simulated nuget.org 503 must identify the failed feed. The standalone release gate must return the same reason and print a single error prefix. PR CI runs the full multi-test assembly.

### Review disposition

Clean after 3 rounds (general reviewer). Final counts are 0 open, 4 fixed (3 suggestions, 1 nit) and 0 wontfix. Round 2 read the fixes for M1–M4 and the merge of origin/master, and raised nothing new. Round 3 read the PR 504 CI fix (b46b0050a), which moves the release gate assertions to the standalone suite without dropping any, and raised nothing new. The framework and all rounds are under `review/`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
- Round 3: Done
