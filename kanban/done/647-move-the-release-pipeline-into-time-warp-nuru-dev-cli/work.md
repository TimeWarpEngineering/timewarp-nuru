## Goal (implementer restatement)

Move the release pipeline into TimeWarp.Nuru.DevCli
- Compare the bodies of the copies first. The review compared only the method names. Record what really differs.
- Move the release mode into DevCli as one tested service. A repository supplies only what differs, such as the feed and the site to notify.
- Use it in this repository, and prove it with `dev release --dry-run`.
- If the pipeline reads the CI run list, use `ListRunsAsync` from `TimeWarp.Amuru.Tools`, or say in `work.md` why not. Amuru deletes that method when nothing calls it.
- Do not change the other repositories here, and do not cut a release.

## Session
Fix pass 3 follows the goal and checklist above and addresses M7 through M9.

Fix pass 2 follows the goal and all checklist items above, addressing M1 through M6.

2026-12-26 · Task 646 is done. Read Amuru 173 decisions, T34, disposition and RR-build-06. Compared the four named method bodies and surrounding release paths on the nine local master checkouts before extraction.

All nine probe the version tag, resolve its commit against HEAD, check ancestry against origin/master with local fallback, query successful workflow.yml runs by SHA and download a named Packages artifact into artifacts/packages. Amuru, Nuru and Ramani match on both Git checks after stripping comments and whitespace. Builder and Muundo match each other, as do Multiavatar and Pele. Differences include result names, diagnostics, cancellation and error handling. Roslynk builds gh arguments directly and restricts pushes to GitHub Packages. Pele and Muundo deserialize run JSON even without the fluent WithJson call. The others use the four-field projection through gh or its builder.

Nuru checks downloaded DLL configuration and optimization after package-set verification, traces stages and reuses downloads for green-key carry. Amuru and Multiavatar dispatch software-site updates with package versions. Builder, Taratibu, Muundo, Pele and Ramani use NuGet.org with differing source constants and credential checks. Amuru reports push failure via exit status while Nuru throws. Keep Nuru's fail-closed gates and allow feed and post-publish customization. No other repository changes.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T06:06:22Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 16cd013f-7f8c-42f2-82a1-03e9fc7e7548, max-turns 200, artifacts verdict.json — 2026-12-26T06:09:20Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T06:17:04Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T06:26:12Z

## Results

TimeWarp.Nuru.DevCli now owns release promotion from the tag and ancestry gates through verified NuGet push. Consumers opt in by compiling the release sources. Nuru uses the service with the default NuGet.org feed. A caller can set the feed and supply a notification callback after all pushes succeed. Both release target selection and CI promotion use Amuru.Tools ListRunsAsync and the same candidate ordering. Green-key carry still uses the same artifact downloader.

### How to validate

- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/release-04-pipeline.cs tests/timewarp-nuru-tests/devcli/nupkg-layout-03-release-configuration.cs` passed in one invocation.
  - release-04-pipeline.cs passed both tests for tag refusal and typed run selection.
  - nupkg-layout-03-release-configuration.cs passed all five assembly checks.
- Smoke with `./bin/dev release --dry-run`. Expect guards to refuse a dirty checkout or a task branch. On clean, synced master with an eligible version and CI artifact, expect a target preview without a tag or release.
- The dry run authenticated and refused the dirty tree. After the product commit it confirmed a clean tree and exited 1 at the master-only guard. The fix pass below exercises live run selection.
- `GITHUB_EVENT_NAME=release GITHUB_REF_NAME=invalid-test-tag ./bin/dev workflow --mode release` entered the shared pipeline and exited 1 at stage 1 as expected, reporting the required v4.0.0-beta.32 tag. Nothing was published.
- `ganda repo audit --fix` passed 44 checks with zero failures. Two notices concerned task 643 and a live-task store read.

### Fix pass 2 validation

- M1 and M2. The pipeline is opt-in, the artifact parser uses the qualified serializer and the default release command calls static CiRunLookup. The package glob includes the release sources.
- M3. PushAndNotifyAsync tests use two temporary packages and a local feed. The success callback checks both files and its arguments. An invalid second archive leaves one package and no notification.
- M5 and M6. Restored gate design notes, corrected workflow references, documented adoption and removed the obsolete run-list JSON registration and fixtures.
- `dotnet run --file tools/dev-cli/dev.cs -- self-install` succeeded. `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/release-04-pipeline.cs tests/timewarp-nuru-tests/devcli/promotion-04-json-parse.cs` ran serially.
  - `release-04-pipeline.cs` initially failed TWA0023. After correcting identifier names, `./bin/dev test tests/timewarp-nuru-tests/devcli/release-04-pipeline.cs` passed all four cases.
  - `promotion-04-json-parse.cs` passed all three artifact cases.
- Supplemental CI consumer check `dotnet build tests/devcli-consumer-check` passed with zero warnings and errors.
- M4 smoke. Run the task binary with `env -C ../master "$PWD/bin/dev" release --dry-run`. Expect selection of the tested commit before attestation. At 0e5d170a5 the command reported gh authenticated, working tree clean, on master, in sync with origin/master, tag v4.0.0-beta.32 available, evaluating 9 projects, version 4.0.0-beta.32 not yet published, then “HEAD is 3 kanban-only commit(s) past a1c154d (CI run 51905900324)”. The subsequent attestation guard refused a1c154dd781a with NoNote (exit 1). No tag or release was created.
- `ganda repo audit --fix` flagged the 501-line README. Compacting its XML example brought it below the cap. Rerun passed 44 checks with no failures and notices for task 643 and the live-task store read.

### Review round 1

Effort 3, roster general, reviewed 3565d6de0. Open: 4 bugs (M1 to M4), 2 suggestions (M5, M6). No disposition yet, because findings are open. The goal restatement matches the task, so no misread is recorded.

The reviewer ran one targeted command, `dotnet build` in `tests/devcli-consumer-check`, to check M1. It failed with CS0103 on `JsonSerializer` at `release-pipeline.gates.cs(176,58)`. CI runs the same build in the samples stage. The findings are in `review/round-1/`.

### Review round 2

Effort 2, roster general, reviewed 5195d6c31 (delta since 3565d6de0). M1 to M6 are fixed. Open: 2 suggestions (M7 consumer check does not compile `release/`, M8 no changelog entry) and 1 nit (M9 stale reference in `release-guard.cs`). No disposition yet, because findings are open. The goal restatement still matches the task.

The reviewer ran one targeted check for M7: `dotnet build tests/devcli-consumer-check` with `release/*.cs` and a class that constructs `ReleasePipeline` added from a temporary targets file outside the repo. It built with no warnings or errors, so the shipped sources compile for a consumer today. The first attempt failed on a mistake in the reviewer's own probe class, not on product code.

### Review round 3 and disposition

Effort 2, roster general, reviewed c94a9f5b6 (delta since 5195d6c31, product commit 5bd6c5dce). M7, M8 and M9 are fixed, and there are no new findings. The goal restatement still matches the task. The reviewer ran no build or test this round.

Disposition: `clean` after 3 rounds. Final counts: 4 bugs, 4 suggestions and 1 nit, all fixed. None open, none wontfix. The findings are in `review/round-1/` to `review/round-3/`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6
- Round 2: Blocked — open M7, M8, M9

### Fix pass 3 validation

- M7. The consumer project now includes `release/*.cs`. Smoke with `dotnet build tests/devcli-consumer-check`. Expect the documented constructor with feed and notifyAsync and the RunAsync call to compile under consumer analyzers without executing a release.
- M8 and M9. Added the adoption link under Unreleased and corrected the release guard's references to all three status enums.
- `./bin/dev build` passed with zero warnings and errors.
- `tests/devcli-consumer-check/release-workflow.cs` passed the consumer build above with zero warnings and errors. It is a compile-only fixture without a standalone Jaribu guard. CI compiles it in the samples stage.
- `ganda repo audit --fix` passed 44 checks with zero failures. Two notices concerned task 643 and a live-task store read failure.
- Round 3: Done
