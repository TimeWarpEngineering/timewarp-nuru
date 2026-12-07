# Round 1 — general
**Date:** 2026-12-07
**Scope reviewed:** branch `task/615-bump-pins-in-time-warp-engineering-timewarp-nuru` vs `master` (merge-base): `Directory.Packages.props`, `changelog.md`, `source/Directory.Build.props`, `tests/timewarp-nuru-tests/generator/generator-46-generated-mediator.cs`, and the task kitchen.

## Summary

The central pins and the package version match the task. `Directory.Packages.props` sets TimeWarp.Contracts to 2.0.0-beta.37 and TimeWarp.Mediator and TimeWarp.Mediator.Generators to 15.0.0-beta.11. `source/Directory.Build.props` sets `<Version>` to 4.0.0-beta.21 with a hyphen suffix. The library project references those three packages without `PrivateAssets=all` (`TimeWarp.Mediator.Generators` is `PrivateAssets="none"`), so the pins belong in the central file. The goal restatement matches the original task; the extra acceptance line about the generated-mediator and referenced-operation runfiles is the validation the implementer recorded, not a different goal.

The cached nuspec `~/.nuget/packages/timewarp.contracts/2.0.0-beta.37/timewarp.contracts.nuspec` depends on TimeWarp.Mediator 15.0.0-beta.11, which matches the pin and the props comment. That was a file read, not a build, test, or audit. Recorded `## Results` cover `./bin/dev build` (0 warnings, 0 errors), generator-46 (7 passed), and generator-59 (9 passed). Those gates were not re-run.

The three handler lambdas in `generator-46-generated-mediator.cs` are now expression-bodied. RCS1021 is a warning in `.editorconfig`, test projects treat warnings as errors, and earlier tasks (566, 609) already record that this runfile did not compile standalone for that rule. The two `Publish` lambdas await a non-generic `ValueTask`, so the delegate stays a `Task`. The echo lambda awaits `ValueTask<Unit>`; the output strategy treats `TimeWarp.Mediator.Unit` as no output, and the test still asserts the handler's `echo: bridged` line. That edit does the work the analyzer measures. It does not suppress the rule or weaken an assertion.

The Unreleased Dependencies bullet does not. It still states Contracts 2.0.0-beta.35 and Mediator 15.0.0-beta.10 as the current pins, then adds a second current state for beta.37 and beta.11.

## Issues

### Issue 1 — Severity: bug
- File: changelog.md:62
- Description: The Unreleased **Dependencies** bullet still lists TimeWarp.Contracts 2.0.0-beta.35 and says Contracts beta.35 still depends on TimeWarp.Mediator 15.0.0-beta.10, already pinned (606). The same bullet then says TimeWarp.Contracts 2.0.0-beta.37 with TimeWarp.Mediator and TimeWarp.Mediator.Generators 15.0.0-beta.11 (615). After this change the first claim is false. `Directory.Packages.props` has only the beta.37 and beta.11 pins. Earlier pin bumps rewrote the current versions in this sentence; this one appended a second current state. Those notes are what ships with 4.0.0-beta.21.
- Suggestion: Make the bullet state one current set. Name TimeWarp.Contracts 2.0.0-beta.37, and TimeWarp.Mediator and TimeWarp.Mediator.Generators 15.0.0-beta.11, and say Contracts beta.37 depends on Mediator beta.11. Remove the beta.35 / beta.10 "already pinned" claim from this bullet. Leave the Amuru, Terminal, Build.Tasks, proof-pin, and Jaribu clauses as they are.
- Status: open
