# Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-nuru

## Description

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-nuru.
Filter: TimeWarp.*
Outdated:
  TimeWarp.Amuru 3.0.0-beta.10 -> 3.0.0-beta.12 (library: source/timewarp-nuru-search/timewarp-nuru-search.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
  TimeWarp.Amuru.Tools 3.0.0-beta.10 -> 3.0.0-beta.12 (dev-only: tests/timewarp-nuru-mcphost-tests/Directory.Build.props)
  TimeWarp.Terminal 2.0.0-beta.2 -> 2.0.0-beta.3 (library: source/timewarp-nuru-search/timewarp-nuru-search.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
  TimeWarp.Build.Tasks 2.0.1-beta.1 -> 2.0.1-beta.2 (dev-only: PrivateAssets=all on Directory.Build.props)
  TimeWarp.Contracts 2.0.0-beta.34 -> 2.0.0-beta.35 (library: source/timewarp-nuru/timewarp-nuru.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
Bump the dev-only pins in this same task, so one release carries them.
Edit Directory.Packages.props in this repo only.

Version: set <Version> in source/Directory.Build.props from 4.0.0-beta.18 to 4.0.0-beta.19 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Goal (implementer restatement)

Bring the five stale TimeWarp pins in `Directory.Packages.props` up to the versions nuget.org already has, and set this repo's package version to `4.0.0-beta.19` so the wave can release that refresh after merge.

Acceptance:
- `TimeWarp.Amuru` and `TimeWarp.Amuru.Tools` are `3.0.0-beta.12`.
- `TimeWarp.Terminal` is `2.0.0-beta.3`.
- `TimeWarp.Build.Tasks` is `2.0.1-beta.2`.
- `TimeWarp.Contracts` is `2.0.0-beta.35`.
- `source/Directory.Build.props` `<Version>` is `4.0.0-beta.19` (the suffix is `-beta.N`).
- The task 570 proof pin `TimeWarp.Nuru` stays on the published `4.0.0-beta.18` package. Beta.19 is not on nuget.org until the wave releases it.
- Any new diagnostic from the bumps is fixed in code. No suppression and no severity downgrade.

## Session

- Minted by ganda task wave run 20261128T223459Z-6b848e
- Implement: bumped the five TimeWarp pins and set the package version to 4.0.0-beta.19. Contracts beta.35 still depends on Mediator 15.0.0-beta.10, already pinned. No new diagnostic in the library build.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-29T01:18:40Z
- Review oracle: claude (claude-opus-5-5), effort 1, roster general, turn cap 80, session id not exposed. Round 1, disposition clean — 2026-11-29
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session d23cc0f6-3228-4177-9d4f-262a4a13911b, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-11-29T01:19:48Z

## Results

`Directory.Packages.props` now pins TimeWarp.Amuru and TimeWarp.Amuru.Tools at 3.0.0-beta.12, TimeWarp.Terminal at 2.0.0-beta.3, TimeWarp.Build.Tasks at 2.0.1-beta.2, and TimeWarp.Contracts at 2.0.0-beta.35. `source/Directory.Build.props` `<Version>` is 4.0.0-beta.19. The task 570 proof pin stays on the published TimeWarp.Nuru 4.0.0-beta.18 package, because beta.19 is not on nuget.org until the wave releases it. The Unreleased changelog records the dependency move. The library build brought no new warnings, so no source change and no suppression.

`search-01-fts-sanitizer.cs` and `mcphost-01-tools.cs` are in the CI multi-mode assembly, which turns analyzers off and suppresses CS0436. A standalone `dotnet run --file` of each fails the same way on the previous pins (CS0436 between the runfile's generated Mediator and TimeWarp.Nuru.Search; CA2016 on `Console.Out.WriteLineAsync`). CI runs those files. The recorded runfiles are the ones that execute standalone against the bumped packages.

### How to validate

- `./bin/dev build` — passed (0 warnings, 0 errors; packed TimeWarp.Nuru 4.0.0-beta.19).
- `dotnet run --file tests/timewarp-nuru-tests/routing/routing-36-problem-errors.cs` — passed (8/8). Covers TimeWarp.Nuru, which references Amuru, Terminal, and Contracts.
- `dotnet run --file tests/timewarp-nuru-tests/routing/routing-33b-json-args-stdin-and-defaults.cs` — passed (4/4). The runfile references TimeWarp.Amuru.
- `dotnet run --file tests/timewarp-nuru-tests/devcli/check-version-08-prerelease-distance.cs` — passed (14/14). Compiles the DevCli content against TimeWarp.Amuru.Tools.
- `ganda repo audit` — passed (43 passed, 0 failed, 1 warning: `vscode-window-icon`, pre-existing).

Smoke:

```bash
grep -E 'Include="TimeWarp\.(Amuru|Amuru\.Tools|Terminal|Build\.Tasks|Contracts)"' Directory.Packages.props
grep '<Version>' source/Directory.Build.props
```

Expect: Amuru and Amuru.Tools `3.0.0-beta.12`, Terminal `2.0.0-beta.3`, Build.Tasks `2.0.1-beta.2`, Contracts `2.0.0-beta.35`, and `<Version>4.0.0-beta.19</Version>`.

### Review disposition

- Rounds: 1. Effort 1, roster: general.
- Final counts: bug 0, suggestion 0, nit 0 (0 open, 0 fixed, 0 wontfix).
- Disposition: **clean**. No wontfix and no escalations.
- One targeted check: the cached `timewarp.contracts` 2.0.0-beta.35 nuspec depends on TimeWarp.Mediator 15.0.0-beta.10, which matches the pin and the updated comment.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done
