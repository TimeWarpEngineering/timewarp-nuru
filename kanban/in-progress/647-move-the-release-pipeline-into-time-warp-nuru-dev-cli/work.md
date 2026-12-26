## Goal (implementer restatement)

Move the release pipeline into TimeWarp.Nuru.DevCli
- Compare the bodies of the copies first. The review compared only the method names. Record what really differs.
- Move the release mode into DevCli as one tested service. A repository supplies only what differs, such as the feed and the site to notify.
- Use it in this repository, and prove it with `dev release --dry-run`.
- If the pipeline reads the CI run list, use `ListRunsAsync` from `TimeWarp.Amuru.Tools`, or say in `work.md` why not. Amuru deletes that method when nothing calls it.
- Do not change the other repositories here, and do not cut a release.

## Session

2026-12-26 · Task 646 is done. Read Amuru 173 decisions, T34, disposition and RR-build-06. Compared the four named method bodies and surrounding release paths on the nine local master checkouts before extraction.

All nine probe the version tag, resolve its commit against HEAD, check ancestry against origin/master with local fallback, query successful workflow.yml runs by SHA and download a named Packages artifact into artifacts/packages. Amuru, Nuru and Ramani match on both Git checks after stripping comments and whitespace. Builder and Muundo match each other, as do Multiavatar and Pele. Differences include result names, diagnostics, cancellation and error handling. Roslynk builds gh arguments directly and restricts pushes to GitHub Packages. Pele and Muundo deserialize run JSON even without the fluent WithJson call. The others use the four-field projection through gh or its builder.

Nuru checks downloaded DLL configuration and optimization after package-set verification, traces stages and reuses downloads for green-key carry. Amuru and Multiavatar dispatch software-site updates with package versions. Builder, Taratibu, Muundo, Pele and Ramani use NuGet.org with differing source constants and credential checks. Amuru reports push failure via exit status while Nuru throws. Keep Nuru's fail-closed gates and allow feed and post-publish customization. No other repository changes.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T06:06:22Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 16cd013f-7f8c-42f2-82a1-03e9fc7e7548, max-turns 200, artifacts verdict.json — 2026-12-26T06:09:20Z

## Results

TimeWarp.Nuru.DevCli now owns release promotion from the tag and ancestry gates through verified NuGet push. Nuru uses the service with the default NuGet.org feed. A caller can set the feed and supply a notification callback after all pushes succeed. Both release target selection and CI promotion use Amuru.Tools ListRunsAsync and the same candidate ordering. Green-key carry still uses the same artifact downloader.

### How to validate

- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/release-04-pipeline.cs tests/timewarp-nuru-tests/devcli/nupkg-layout-03-release-configuration.cs` passed in one invocation.
  - release-04-pipeline.cs passed both tests for tag refusal and typed run selection.
  - nupkg-layout-03-release-configuration.cs passed all five assembly checks.
- Smoke with `./bin/dev release --dry-run`. Expect guards to refuse a dirty checkout or a task branch. On clean, synced master with an eligible version and CI artifact, expect a target preview without a tag or release.
- The dry run authenticated and refused the dirty tree. After the product commit it confirmed a clean tree and exited 1 at the master-only guard. This does not exercise a successful master preview or live run selection.
- `GITHUB_EVENT_NAME=release GITHUB_REF_NAME=invalid-test-tag ./bin/dev workflow --mode release` entered the shared pipeline and exited 1 at stage 1 as expected, reporting the required v4.0.0-beta.32 tag. Nothing was published.
- `ganda repo audit --fix` passed 44 checks with zero failures. Two notices concerned task 643 and a live-task store read.

### Review round 1

Effort 3, roster general, reviewed 3565d6de0. Open: 4 bugs (M1 to M4), 2 suggestions (M5, M6). No disposition yet, because findings are open. The goal restatement matches the task, so no misread is recorded.

The reviewer ran one targeted command, `dotnet build` in `tests/devcli-consumer-check`, to check M1. It failed with CS0103 on `JsonSerializer` at `release-pipeline.gates.cs(176,58)`. CI runs the same build in the samples stage. The findings are in `review/round-1/`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6
