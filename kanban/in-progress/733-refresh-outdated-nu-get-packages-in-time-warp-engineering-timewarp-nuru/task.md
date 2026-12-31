# Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-nuru

## Description

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-nuru.
Filter: TimeWarp.Mediator*
Outdated:
  TimeWarp.Mediator 15.0.0-beta.13 -> 15.0.0-beta.14 (library: source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
  TimeWarp.Mediator.Generators 15.0.0-beta.13 -> 15.0.0-beta.14 (library: source/timewarp-nuru/timewarp-nuru.csproj has no PrivateAssets=all)
After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`. When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff. Hand-fix only the ids it reports with no code fix and the sites it leaves. Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
Edit Directory.Packages.props in this repo only.

Version: set <Version> in source/Directory.Build.props from 4.0.0-beta.36 to 4.0.0-beta.37 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- Minted by ganda task wave run 20261231T120234Z-bfd3f2
- Wave plan: release 4.0.0-beta.37
