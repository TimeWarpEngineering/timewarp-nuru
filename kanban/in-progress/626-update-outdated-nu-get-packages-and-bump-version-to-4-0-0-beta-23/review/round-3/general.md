# Round 3 — general
**Date:** 2026-12-12
**Scope reviewed:** the delta since round 2 (`git diff fe408f92..HEAD`). Product commit `2ee481bf`
(`build: pin TimeWarp.Amuru 3.0.0-beta.15 so nuget outdated stays empty`) touches
`Directory.Packages.props` and `changelog.md`. Kanban commits `f95444a1` and `2445a164` touch `task.md`.
Total delta: 3 files, +25 / -26.

## Summary

The pass moves `TimeWarp.Amuru` and `TimeWarp.Amuru.Tools` from 3.0.0-beta.14 to 3.0.0-beta.15 in
`Directory.Packages.props`. It also moves Amuru in the Unreleased `Changed > Dependencies` changelog bullet
from the "stay current" list to the list of bumped pins. This is the scope Steven added on 2026-12-12. The
risk is low: two central pins move by one prerelease each, with no code change. No issues raised.

## What was checked

- **Pins match the task.** `Directory.Packages.props:24-25` now reads `3.0.0-beta.15` for both packages.
  This matches the added Requirements rows and the restatement.
- **No stray version pins.** I grepped the repo (outside `kanban/` and `changelog.md`) for
  `TimeWarp.Amuru` and for `Amuru@` or a `3.0.0-beta.1[0-4]` Amuru version. Every reference is
  versionless: `#:package TimeWarp.Amuru` in `benchmarks/operation-dispatch/operation-dispatch-overhead.cs`
  and `tests/ci-standalone/run-standalone-tests.cs`, plus `<PackageReference Include="TimeWarp.Amuru" />`
  in `source/timewarp-nuru`, `source/timewarp-nuru-search`, and `runfiles/Directory.Build.props`. All of
  them resolve through central package management, so the two-line props edit covers every consumer.
  The DevCli readme and migration notes say "3.0.0-beta.9 or later", which beta.15 still satisfies.
- **Generated code that names Amuru.** `capabilities-emitter.cs:79-82` emits
  `global::TimeWarp.Amuru.CommandOutput` and `Shell.Builder`. Consumers pick Amuru up transitively from
  the TimeWarp.Nuru package, so beta.15 must keep those APIs. The recorded `./bin/dev build` (0 warnings,
  0 errors) compiles the generator output across the repo. The recorded covering tests (`routing-33`,
  `routing-33b`, `check-version-08`) compile against both packages.
- **Changelog accuracy.** The Dependencies bullet now lists Amuru and Amuru.Tools 3.0.0-beta.15 among
  the 626 bumps and drops them from the "stay current" sentence. The bullet matches
  `Directory.Packages.props`.
- **Recorded gates.** `### How to validate` covers this pass: build, the targeted tests above,
  `routing-43` 7/7 (the Ctrl+C test stays green), `repl-42` 6/6, and `ganda nuget outdated` "All packages
  are up to date!". It also explains why `./bin/dev deps check` was not run (no `deps` verb). The
  `search-05` standalone CS0436 failure is recorded as pre-existing, and the CI multi-mode assembly runs
  that file. CI `test-multi` reruns the full suite.
- **Restatement against the task.** The restatement's added paragraph matches the Session scope note
  (bump both Amuru packages, re-run `ganda nuget outdated`, keep the `TryArm` fix). No misread.

## Issues

None.

No targeted command was run. Every check above used read-only `git show`, `git diff`, and search.
