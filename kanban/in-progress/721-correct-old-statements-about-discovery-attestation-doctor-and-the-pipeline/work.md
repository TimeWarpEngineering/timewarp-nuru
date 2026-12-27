## Goal (implementer restatement)

Correct old statements about discovery, attestation, doctor and the pipeline
- **RR-core-10:** One Design region and one sample describe the old generator.
- **RR-devcli-04:** Doctor requires the GitHub Packages feed in repositories that do not use it.
- **RR-devcli-16:** Documentation drift: the attestation option has two names.
- **RR-ci-tool-14:** Documentation drift: build and release text describes an older pipeline.
- **Confirm first:** core-10 and the devcli-04 sentence.
- Correct the Design region in `nuru-route-attribute.cs` and the sample `endpoint-discovery-basic.cs`.
- The option is `--attestation`, not `--attestation-mode`.
- `check-version` and `release` need no token in a repository that uses only nuget.org. The rest of devcli-04 is task 723.
- Correct the three texts of ci-tool-14.

- Check the BooleanConverter and TelemetryBehavior texts in RR-core-10.

## Session

- Implementation: 01a2b801-ef7d-7bf1-a477-de45836a0c79 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T15:08:15Z

## Notes

- RR-core-10 still applied to NuruRouteAttribute. InterceptorEmitter generates route dispatch. Dropped three stale findings after checking the current files. The discovery sample already describes generated matching, invocation and help. BooleanConverter describes direct generated calls and TelemetryBehavior no longer claims allocation-free calls.
- RR-devcli-04 still applied to the Design comment. NuGetVersionService queries only configured feeds and defaults to nuget.org. Doctor can still fail its unconditional credential check. Task 723 covers changing the checks.
- RR-devcli-16 covered two option references and a separate claim in dev-doctor.md that every restore would fail with HTTP 401.
- RR-ci-tool-14 still applied at all three locations. Checked the build list, workflow matrix and artifact steps, Directory.Build.props and FormatCommand.

## Results

Corrected the route discovery and build comments, the workflow attestation option and the guidance on GitHub Packages credentials. The release guide now explains when CI runs four stages in parallel, builds packages only or reuses packages from an earlier green master run. The local guide distinguishes build-time style checks from running the formatter.

### How to validate

- Smoke — Run `./bin/dev workflow --help` and compare the release guide with the stage matrix and package upload in `.github/workflows/workflow.yml`.
- Expect — Help lists `--attestation` with off, warn and require (confirmed). The four stage names, build-only matrix and package carry on a master skip match the workflow (confirmed).
- `./bin/dev build` passed.
- No test files applied. Verified that all C# edits were comments and no executable code changed.
- `ganda repo audit --fix` passed with 47 checks, zero failures and three warnings. The report noted other active tasks, a task store read failure and unmatched paths.
