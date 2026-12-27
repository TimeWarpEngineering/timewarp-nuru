## Goal (implementer restatement)

Repair the DevCli package: readme, dependencies, packing
- **RR-package-03:** The DevCli package shows the readme of a different package.
- **RR-package-04:** DevCli is packed on every build, against the repo's own rule.
- **RR-package-12:** DevCli ships source that needs packages it does not declare; evidence gap: no source says why each app gets Nuru's dependencies.
- **Confirm first:** package-12. Put DevCli 4.0.0-beta.31 beside Roslynk's pins and check that the build fails in shipped source.
- Pack DevCli's own readme, with absolute links to files that are not in the package.
- Delete `SuppressDependenciesWhenPacking`, and reference Nuru, Terminal, Mediator, Amuru and Amuru.Tools.
- Delete `GeneratePackageOnBuild`.
- **Done when** `devcli-consumer-check` builds against the packed package. The Nuru half of package-12 is task 726.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-package-12. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Implementing task 669 in the claimed worktree on 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T05:04:39Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session b2c0779f-ddf4-45b9-81d4-0917bcb46092, max-turns 80, artifacts verdict.json — 2026-12-27T05:07:04Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T05:10:50Z

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

- Confirmed RR-package-12 before editing. A net11 probe used Roslynk's dev-cli references, global usings and central pins (Nuru beta.12, Terminal beta.1, Amuru and Amuru.Tools beta.2), changing only DevCli to 4.0.0-beta.31. Restore succeeded. Compilation failed with CS0246 for GhReleaseCreateBuilder in the package's release-command.guards.cs:247 and release-guard.cs:273.
- The first pack with dependencies failed NU5128. An empty lib/net11.0/_._ matches the dependency group while keeping the package source-only. Nuru follows the sibling project version and the four other minimums follow central package versions. Task 726 owns the Nuru review.

## Results

DevCli now packs its own README with absolute links to the supporting documents and inherits Release-only packing. Its NuGet manifest declares Nuru, Terminal, Mediator, Amuru and Amuru.Tools so restore detects incompatible direct pins before the consumer compiles the shipped source. The migration notes explain how to resolve NU1605 when upgrading DevCli.

### How to validate

- Smoke — `./bin/dev build` passed after the NU5128 fix. Inspect artifacts/packages/TimeWarp.Nuru.DevCli.4.0.0-beta.32.nupkg. Expect the project README, five dependencies, the empty framework marker and no DLL. Verified these and all linked document paths.
- Smoke — `dotnet msbuild source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj -getProperty:GeneratePackageOnBuild -p:Configuration=Debug` and repeat for Release. Expect false then true. Both matched.
- Smoke — Temporarily remove the source props import and replace the project references and Amuru references in tests/devcli-consumer-check/devcli-consumer-check.csproj with a TimeWarp.Nuru.DevCli PackageReference using VersionOverride 4.0.0-beta.32. Run `dotnet msbuild tests/devcli-consumer-check/devcli-consumer-check.csproj -restore -p:RestoreSources="$PWD/artifacts/packages" -p:RestorePackagesPath="$PWD/artifacts/669/cache" -p:RestoreFallbackFolders="$HOME/.nuget/packages"` with external packages cached. Expect successful compilation. Passed and restored the original project. No production C# or test files changed.
- Smoke — Repeat the Roslynk probe with the local beta.32 package and run `dotnet restore`. Expect NU1605 for older direct pins. Confirmed.
- `ganda repo audit --fix` passed with 47 checks, 0 failures and 3 warnings. The build creates the marker under obj to satisfy the tracked filename rule.
- Smoke — For M1, compare the next-release migration notes with the beta.32 nuspec. Expect all five dependencies, a matching Nuru version and instructions for raising older direct pins after NU1605. Confirmed. The documentation-only fix passed the build above and touched no test files.

### Review

- Round 1 (effort 1, roster: general, reviewed 00680f2b0): fix pass requested. One open suggestion, M1 (the new version floors have no entry in `source/timewarp-nuru-devcli/migration-notes.md`), and one wontfix nit, M2 (constructed trigger). No bugs. Goal restatement matches the task. Details are in `review/round-1/`.
- Round 2 (effort 1, roster: general, reviewed 77ee1b214): M1 is fixed by the new paragraph in the migration notes. No new findings.
- Disposition: accepted-exceptions after 2 rounds. Final counts: 0 open, 1 fixed (M1, suggestion), 1 wontfix (M2, nit). M2 stays wontfix because its trigger is constructed: every org dev CLI found in round 1 references TimeWarp.Nuru directly. Details are in `review/round-2/`.
