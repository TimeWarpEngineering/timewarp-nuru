# Bump pins in TimeWarpEngineering/timewarp-nuru

## Description

Bump pins in TimeWarpEngineering/timewarp-nuru.
An upstream repo released these packages in this wave, and the central pin is behind that version:
- TimeWarp.Contracts 2.0.0-beta.36 -> 2.0.0-beta.37 (library: source/timewarp-nuru/timewarp-nuru.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Mediator 15.0.0-beta.10 -> 15.0.0-beta.11 (library: source/timewarp-nuru/timewarp-nuru.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Mediator.Generators 15.0.0-beta.10 -> 15.0.0-beta.11 (library: source/timewarp-nuru/timewarp-nuru.csproj has no PrivateAssets=all)
Move each pin to the released version.

Version: set <Version> in source/Directory.Build.props from 4.0.0-beta.20 to 4.0.0-beta.21 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- Minted by ganda task wave run 20261206T211935Z-5dd746
