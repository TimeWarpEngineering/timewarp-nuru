# Round 1 — general
**Date:** 2026-11-29
**Scope reviewed:** branch vs master: `Directory.Packages.props`, `source/Directory.Build.props`, `changelog.md`, `task.md`

## Summary

The change bumps TimeWarp.Amuru and TimeWarp.Amuru.Tools to 3.0.0-beta.12, TimeWarp.Terminal to 2.0.0-beta.3, TimeWarp.Build.Tasks to 2.0.1-beta.2, and TimeWarp.Contracts to 2.0.0-beta.35. It sets `<Version>` to 4.0.0-beta.19 with the `-beta.N` suffix, as the task requires. The task 570 proof pin TimeWarp.Nuru stays on 4.0.0-beta.18. The Contracts/Mediator comment was updated to name beta.35. No source change, no suppression, and no severity downgrade. The goal restatement matches the task. Risk is low.

Targeted check (one command): `grep -i mediator ~/.nuget/packages/timewarp.contracts/2.0.0-beta.35/timewarp.contracts.nuspec`. Reason: to confirm the new comment and changelog claim that Contracts beta.35 depends on Mediator 15.0.0-beta.10. Result: `TimeWarp.Mediator` version `15.0.0-beta.10`, which matches the pin.

The recorded `## Results` / `### How to validate` covers the change: `./bin/dev build` passed with 0 warnings and packed 4.0.0-beta.19, three runfiles passed (Nuru/Amuru/Terminal/Contracts, Amuru, DevCli content against Amuru.Tools), and `ganda repo audit` passed. The note about standalone failures of `search-01` and `mcphost-01` says they also fail on the previous pins and run in CI multi-mode, so they are not a regression from this diff.

## Issues

None.

Not raised: the pre-existing "Held at beta.11" comment above the TimeWarp.SourceGenerators pin (pin is beta.17). This diff does not touch it.
