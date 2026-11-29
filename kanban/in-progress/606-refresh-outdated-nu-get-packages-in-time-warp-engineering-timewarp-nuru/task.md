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

## Session

- Minted by ganda task wave run 20261128T223459Z-6b848e
