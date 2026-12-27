## Goal (implementer restatement)

- Record why each app gets Nuru's dependencies, or stop passing them on.
- Depends on 725. The system clipboard code is deleted. Pasting is left to the terminal.
- RR-package-12: DevCli ships source that needs packages it does not declare. Check the minimum versions so restore reports a mismatch.
- Confirm first that no Design region or check gives a reason.
- For each package group at timewarp-nuru.csproj:31-67, write the reason in a Design region, or keep the group out of the package's dependencies.
- Check that each place still looks as described before changing it against snapshot 1bd08a7dd. Drop any part that does not hold and say so here.
- Change only what this card names. Stop before a release.
- M1. Remove the unused OpenTelemetry.Extensions.Hosting reference, central version and global using, update the Design comment and changelog, and check the build, telemetry tests and nuspec.

## Session

- 2026-12-28. Checked RR-package-12 against the claimed tree. Dropped the DevCli part because task 669 (ebad72337) already declared Nuru via ProjectReference and Terminal, Mediator, Amuru and Amuru.Tools via centrally versioned PackageReferences.
- The mediator comment already explains generator flow. AppModel identifies the source of commit metadata and the logging guide documents AddConsole. PackageSetCheck checks the package list and NupkgLayoutCheck checks payloads. Neither those checks nor the existing Design regions explain all the dependency groups.
- Traced generated calls through ConfigurationEmitter, ServiceResolverEmitter, TelemetryEmitter and the operation extractor. Task 725 removed clipboard access. CapabilitySearch.SearchAsync still runs the external nuru search command through Amuru.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T18:16:35Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 6c5d6083-ff4e-45e1-ada5-194d67d4f232, max-turns 80, artifacts verdict.json — 2026-12-27T18:18:31Z

- M1. TelemetryEmitter creates SDK providers and calls the logging builder extension. No project used the Hosting package for service registration. Removed the unused import and central version. Three telemetry runfiles initially failed TWA0023, so the retry used type-specific lambda parameter names with the same assertions.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T18:26:12Z

## Results

Documented why each Nuru dependency reaches consuming apps and why GlobalUsingsAnalyzer stays private. Removed OpenTelemetry.Extensions.Hosting from Nuru and documented the direct reference needed by apps that call IServiceCollection.AddOpenTelemetry(). DevCli already declares all five dependencies.

### How to validate

- `./bin/dev build` passed and produced the packages in artifacts/packages.
- Smoke — inspect the Nuru and DevCli nuspec dependency groups in the rebuilt packages and compare them with the Design comments.
- Expect — verified 16 Nuru dependencies, down from 17. OpenTelemetry and the OTLP exporter remain at 1.22.0. Hosting and GlobalUsingsAnalyzer are absent. DevCli still declares Nuru 4.0.0-beta.32, Terminal 2.0.0-beta.11, Mediator 15.0.0-beta.13 and both Amuru packages at 3.0.0-beta.19.
- `./bin/dev test tests/timewarp-nuru-tests/{telemetry/*.cs,generator/*telemetry*.cs,generator/generator-83-builder-coverage.cs}` passed seven files on the first run. `./bin/dev test tests/timewarp-nuru-tests/telemetry/telemetry-{01,06,07}*.cs` passed all three on retry.
- `tests/timewarp-nuru-tests/telemetry/telemetry-02-error-message-redaction.cs` passed.
- `tests/timewarp-nuru-tests/telemetry/telemetry-03-flush-without-providers.cs` passed.
- `tests/timewarp-nuru-tests/telemetry/telemetry-04-otlp-endpoint-paths.cs` passed.
- `tests/timewarp-nuru-tests/telemetry/telemetry-05-use-telemetry-command-spans.cs` passed.
- `tests/timewarp-nuru-tests/generator/generator-43-telemetry-options.cs` passed.
- `tests/timewarp-nuru-tests/generator/generator-63-telemetry-without-logging-using.cs` passed.
- `tests/timewarp-nuru-tests/generator/generator-83-builder-coverage.cs` passed.
- `tests/timewarp-nuru-tests/telemetry/telemetry-01-use-telemetry-options.cs` passed after the TWA0023 fix.
- `tests/timewarp-nuru-tests/telemetry/telemetry-06-extra-activity-sources.cs` passed after the TWA0023 fix.
- `tests/timewarp-nuru-tests/telemetry/telemetry-07-flush-budget.cs` passed after the TWA0023 fix.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable live task entry and 32 unmatched paths.

### Review disposition

- Clean after 2 rounds at effort 1 (general). M1 (suggestion) is fixed. Final counts are 0 open, 1 fixed and 0 wontfix.
- Records are in `review/review-framework.md`, `review/round-1/merged.md` and `review/round-2/merged.md`.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
