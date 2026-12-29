# Bump pins in TimeWarpEngineering/timewarp-nuru

## Description

Bump pins in TimeWarpEngineering/timewarp-nuru.
An upstream repo released these packages in this wave, and the central pin is behind that version:
- TimeWarp.Amuru 3.0.0-beta.20 -> 3.0.0-beta.22 (library: source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Amuru.Tools 3.0.0-beta.20 -> 3.0.0-beta.22 (library: source/timewarp-nuru-devcli/timewarp-nuru-devcli.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
Move each pin to the released version.

Version: set <Version> in source/Directory.Build.props from 4.0.0-beta.34 to 4.0.0-beta.35 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- Minted by ganda task wave run 20261229T104721Z-cc758c
- Wave plan: release 4.0.0-beta.35
