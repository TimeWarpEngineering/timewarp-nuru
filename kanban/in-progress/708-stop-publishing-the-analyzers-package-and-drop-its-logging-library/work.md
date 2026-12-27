## Goal (implementer restatement)

- Stop publishing the Analyzers package, and drop its logging library.
- RR-package-07. Set IsPackable to false and delete the packing items. TimeWarp.Nuru already carries the DLL.
- Update the example in source/timewarp-nuru-devcli/readme.md that names the package.
- Unlisting the published versions is a separate manual step.
- RR-package-09. Delete the packed logging DLL, AnalyzerDependencyTfm, the two package references with their NU1510 exceptions, the layout entry, and the three suppressions.
- Make CS8785 an error in tests.
- Give the comment in nupkg-layout-check.cs another example.
- Check that each place still looks as described before changing it. Change only what this card names. Stop before a release.

## Session

Verified the current pack items and warning settings. The main project is source/timewarp-nuru/timewarp-nuru.csproj. Keep the decompiler output copy because the main package reads it from the analyzer build.

Removed the unused central version for the two deleted references. Test apps disable blanket warning promotion, so they explicitly promote CS8785. Two packaging fixtures failed compilation with TWA0023. Renamed only the lambda parameters in those tests and reran both.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Blocked — 2026-12-27T13:26:40Z

## Results

TimeWarp.Nuru now ships the analyzer and its decompiler without the unused logging DLL. The analyzer project no longer produces a separate package. The package layout check and DevCLI example reflect that change, and generator failures surface as errors in tests. Existing package versions still need manual unlisting.

### How to validate

- Smoke by running `./bin/dev build` and inspecting the Release archives under `artifacts/packages`. Build passed.
- Expect no standalone analyzer package and exactly TimeWarp.Nuru.Analyzers.dll and ICSharpCode.Decompiler.dll under analyzers/dotnet/cs in TimeWarp.Nuru. Verified both and confirmed no logging abstractions DLL anywhere in the main archive.
- Ran `./bin/dev test tests/timewarp-nuru-tests/devcli/nupkg-layout-*.cs tests/timewarp-nuru-tests/devcli/packable-projects-02-derivation-fixture.cs` in file order.
- nupkg-layout-01-check.cs passed.
- nupkg-layout-02-csproj-gate-parity.cs passed after TWA0023 fix.
- nupkg-layout-03-release-configuration.cs passed.
- packable-projects-02-derivation-fixture.cs passed after TWA0023 fix.
- `ganda repo audit --fix` removed the three obsolete CS8785 baseline entries. It reported 48 passes, two warnings and one failure in verify-build. The cached CLI worked, but self-install fails against the pinned Amuru packages. The build and verify-samples endpoints pass strings for Verbosity, jaribu-dev-test-runner.cs calls a missing WithFile method and release-pipeline.gates.cs passes a string for a long. Repairing the separate DevCLI API mismatch is outside this card. Rerun the audit after that repair.

## Blocked

2026-12-27: Resolve the existing DevCLI incompatibilities with TimeWarp.Amuru 3.0.0-beta.19 so self-install and the audit verify-build gate pass, then resume task 708.
