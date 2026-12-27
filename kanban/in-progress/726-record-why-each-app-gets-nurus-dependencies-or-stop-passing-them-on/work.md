## Goal (implementer restatement)

- Record why each app gets Nuru's dependencies, or stop passing them on.
- Depends on 725. The system clipboard code is deleted. Pasting is left to the terminal.
- RR-package-12: DevCli ships source that needs packages it does not declare. Check the minimum versions so restore reports a mismatch.
- Confirm first that no Design region or check gives a reason.
- For each package group at timewarp-nuru.csproj:31-67, write the reason in a Design region, or keep the group out of the package's dependencies.
- Check that each place still looks as described before changing it against snapshot 1bd08a7dd. Drop any part that does not hold and say so here.
- Change only what this card names. Stop before a release.

## Session

- 2026-12-28. Checked RR-package-12 against the claimed tree. Dropped the DevCli part because task 669 (ebad72337) already declared Nuru via ProjectReference and Terminal, Mediator, Amuru and Amuru.Tools via centrally versioned PackageReferences.
- The mediator comment already explains generator flow. AppModel identifies the source of commit metadata and the logging guide documents AddConsole. PackageSetCheck checks the package list and NupkgLayoutCheck checks payloads. Neither those checks nor the existing Design regions explain all the dependency groups.
- Traced generated calls through ConfigurationEmitter, ServiceResolverEmitter, TelemetryEmitter and the operation extractor. Task 725 removed clipboard access. CapabilitySearch.SearchAsync still runs the external nuru search command through Amuru.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T18:16:35Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 6c5d6083-ff4e-45e1-ada5-194d67d4f232, max-turns 80, artifacts verdict.json — 2026-12-27T18:18:31Z

## Results

Documented why Nuru passes each dependency group to consuming apps and keeps GlobalUsingsAnalyzer private. The Design region distinguishes calls generated in the app from runtime uses such as capability search. Package references and versions are unchanged. DevCli already declares all five dependencies.

### How to validate

- `./bin/dev build` passed and produced the packages in artifacts/packages.
- No test files or executable code changed. Python ElementTree canonicalization confirmed identical project XML before and after excluding comments and formatting.
- Smoke — inspect the Nuru and DevCli nuspec dependency groups in the built packages and compare them with the Design comments.
- Expect — confirmed Nuru ships 17 dependencies including Amuru and excludes GlobalUsingsAnalyzer. DevCli declares Nuru 4.0.0-beta.32, Terminal 2.0.0-beta.11, Mediator 15.0.0-beta.13 and both Amuru packages at 3.0.0-beta.19.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable live task store entry and 32 unmatched paths.

## Review

- Round 1: Blocked — open M1
