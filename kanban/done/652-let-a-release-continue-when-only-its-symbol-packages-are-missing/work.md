## Goal (implementer restatement)

Let a release continue when only its symbol packages are missing.

- RR-delivery-04 — Move the release pipeline into the shared DevCli package.
- RR-delivery-01 — A failed push of the last symbol package cannot be resumed.
- Check what the release steps moved into DevCli with task 647 do when all packages of a version are published but a symbol package is missing.
- When the tag pin is `Match`, let `AlreadyReleased` continue so that the missing symbols can be pushed. Test that decision.
- Keep the refusal when there is no tag.
- Move the trace helper into DevCli too, if task 644 has not done that already.
- Check that each place still looks as described before changing it. Change only what this card names. Stop before a release.

## Session

2026-12-27 — Implementing task 652 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T00:05:45Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 45c6b6d7-6bc6-4b6f-841b-d7f276297dfb, max-turns 80, artifacts verdict.json — 2026-12-27T00:07:59Z

- Fix pass 2 — Address M1 by pushing matching symbol packages explicitly and M2 by exercising the tag decision through the pipeline.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T00:19:26Z

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

Task 647 moved the release stages into DevCli. The local workflow delegates to ReleasePipeline. The shared push uses WithSkipDuplicate on each .nupkg. Feed membership cannot tell whether the companion symbols arrived. Nuru itself uses embedded symbols (source/Directory.Build.props). No release or external push was attempted during testing.

Task 644 added remote parent handling to Nuru's TelemetryBehavior. The dev CLI references Nuru from source, so removing its redundant IncomingTraceContext avoids writing a private Activity field.

## Results

DevCli now retries an already published version when its tag points to HEAD, pushing each matching .snupkg from the CI artifact separately even when the .nupkg returns HTTP 409. A failed symbol push stops the release before notification. The version check still refuses an untagged retry and standalone checks still require a version bump. Nuru's dev CLI now relies on the built-in telemetry behavior to join the caller's trace.

### How to validate

- Smoke — Run the pipeline test below. It uses temporary Git repositories, a simulated version lookup and a loopback NuGet v3 feed.
- Expect — A tag at HEAD reaches Step 3. An untagged run refuses the published version at Step 2. Both an initial publish and a retry after HTTP 409 upload symbols once. HTTP 400 on symbols prevents notification.
- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/release-04-pipeline.cs` passed all 9 tests after fixing analyzer diagnostics and handling trailing slashes on NuGet PUT requests.
- `ganda repo audit --fix` passed all 48 checks with two warnings. One live task could not be read and 104 written paths were unmatched.

### Initial implementation gates

- Smoke — Run the three files below together with `./bin/dev test`. The version test simulates a fully published feed with a matching pin, no pin and a different version.
- Expect — Only the matching version exits successfully with a symbol retry message. A wrong release tag stops before lookup. Command spans inherit a valid remote parent when no ambient activity exists.
- `./bin/dev build` passed.
- `tests/timewarp-nuru-tests/devcli/check-version-07-endpoint-fail-closed.cs` passed all 10 tests.
- `tests/timewarp-nuru-tests/devcli/release-04-pipeline.cs` passed all 4 tests. The temporary local feed does not support duplicate skipping, so this does not verify a live symbol upload.
- `tests/timewarp-nuru-tests/telemetry/telemetry-05-use-telemetry-command-spans.cs` passed all 10 tests.
- `ganda repo audit --fix` passed after shortening the migration note to meet the 500-line cap. All 48 checks passed with two warnings (one live task could not be read and 104 written paths were unmatched).

### Review

- Round 1 (effort 1, general), reviewed at dac974d90: 1 bug and 1 suggestion open, no disposition yet. Fix pass needed.
- M1 (bug): the retry passes the version check, but `dotnet nuget push x.nupkg --skip-duplicate` does not send the companion `.snupkg` when the feed answers 409 for the `.nupkg`. The missing symbols stay missing and the run reports success.
- M2 (suggestion): no test covers the pipeline step that turns a `Match` tag pin into permission to continue.
- Findings: `review/round-1/merged.md`.

### Round 1 fixes

- M1 — Disabled implicit symbol pushes and added separate duplicate-safe pushes for matching .snupkg files. Documented the CI artifact requirement and tested success, conflict and failure against a local HTTP feed.
- M2 — Exercised the pipeline with and without the version tag at HEAD, using attestation off and a fully published fixture version.

### Review disposition

- Round 2 (effort 2, general), reviewed at 09cee5522: M1 and M2 fixed, no new findings.
- Final counts: 1 bug fixed, 1 suggestion fixed, 0 open, 0 wontfix.
- Disposition: clean after 2 rounds. Records are in `review/review-framework.md`, `review/round-1/` and `review/round-2/`.
