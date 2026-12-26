# Drift pass 1: disposition

- Written by: claude-opus-5-6 / 6fe40c1c-235b-4314-9c2b-e1385b857664
- Date: 2026-12-26
- Source checkout: 1bd08a7dd, identity in `drift-1.md`
- Scope: the 11 findings that `drift-1.md` marks `unverified`
- Claims judged: `reverify/1-opus-2591b6ec-7e51-44a7-af66-86f1963d10f1.md`
- Challenges: `challenge/drift-1/rr-<id>.md`, one per finding, by grok-4.7 through the launcher
- This session neither raised, re-verified nor challenged any of the 11. It is the same model as the raiser and the re-verifier.

**Independence of the challenges.** Different model from the raiser and the re-verifier for all 11. For RR-package-08 and RR-package-11 the
round 1 reviser was also grok-4.7, so for those two corrections the challenge is `same model, fresh context`. The challenge files record no
session id. The launcher starts a new worker for each call, and these calls ran three days after round 1.

**Why this file and not `disposition.md`.** `disposition.md` is one output for all other findings and is frozen when it is finished. Eleven
rows would either freeze it too early or leave it looking unfinished. This file is in force for the 11 IDs. `disposition.md` covers the rest
and does not repeat them.

| ID | Kind | Challenge | Verdict | Text in force |
|----|------|-----------|---------|---------------|
| RR-hosts-15 | Violation | Uphold | Accept | `synthesis.md`, line numbers from the re-verify file |
| RR-package-03 | Violation | Uphold | Revise | re-verify file |
| RR-package-04 | Violation | Uphold | Accept | boundary file |
| RR-package-08 | Opportunity | Revise | Revise | below |
| RR-package-09 | Opportunity | Uphold | Accept | boundary file, plus one line below |
| RR-package-11 | Opportunity | Revise | Revise | re-verify file |
| RR-package-12 | Violation (was Opportunity) | Revise | Revise | below |
| RR-ci-tool-14 | Opportunity | Uphold | Accept | boundary file |
| RR-surface-06 | Opportunity | Uphold | Accept | boundary file, line numbers from the re-verify file |
| RR-surface-11 | Opportunity | Uphold | Revise | re-verify file |
| RR-x-01 | Violation | Uphold | Accept | `synthesis.md`, one line number from the re-verify file |

`Revise` with an `Uphold` challenge means the challenger upheld the corrected claim of the re-verify file. No challenger is overruled and no
finding is escalated.

## RR-hosts-15

**Accept.** The server is still built (`tools/dev-cli/endpoints/build-command.cs:88`) and tested. Checked again here: `samples/examples.json` has
58 rows and 28 name a file that does not exist. The fix is the deletion described in `synthesis.md`.

The two test sizes in the record count different things. The test tree is 1,812 lines, of which 1,204 are `.cs` files.

## RR-package-03

**Revise.** `timewarp-nuru-devcli.csproj:36` packs the root readme. Checked here: the readme in the published 4.0.0-beta.31 package is titled
"TimeWarp.Nuru".

- **Claim:** Violation. The DevCli package shows the readme of a different package. The readme it leaves out also holds the only steps for the
  opt-in `build` command and the link to the opt-in release pipeline.
- **Fix:** pack the project's own `readme.md`, as the daemon, MCP host and search projects do. Make links to files that are not packed absolute.
- **Recurrence:** the package layout check: the first heading of a packed readme names the package.

## RR-package-04

**Accept.** `timewarp-nuru-devcli.csproj:14` sets `GeneratePackageOnBuild` with no condition, against the rule and reason written at
`source/Directory.Build.props:31-38`. The package holds source only, so no Debug assembly can ship this way. Fix: delete the line.

## RR-package-08

**Revise.** The re-verifier and the challenger measured the same sizes from the published package. Nobody has repeated the two runtime
measurements.

- **Claim:** Opportunity. The JSON task ships eight third-party DLLs, 12.2 MB installed and about half of the 4.0.0-beta.31 download.
- **Hypotheses:** the task works without the six support files, and it is about 0.4 s faster per build with the SDK's copies of Roslyn. The
  boundary reviewer measured each once.
- **Fix:** first build one consumer app against a package without the six files and compare the generated JSON context. If it matches, stop
  packing them. Then try loading Roslyn from the SDK and time several builds. Shorten `NuruRequiredPackageEntries` to match.
- The title says the task "does not need" the files and "runs slower". Read both as hypotheses.

## RR-package-09

**Accept.** The logging code is compiled out of the analyzer, and the challenger found no reference to the library in the published
`TimeWarp.Nuru.Analyzers.dll`. One addition to the fix: the comment at `nupkg-layout-check.cs:30-32` uses this DLL as its example and needs another.

## RR-package-11

**Revise.** The challenger kept the rows of the re-verify table and withdrew the same four that the re-verifier withdrew. Checked here: the five
unused properties of `msbuild/repository.props` have no reader in props, targets, project, C# or workflow files, and `scripts/` and
`reference-only/` do not exist.

- **Claim, fix and recurrence:** as in the re-verify file, for the rows of its table only.
- `source/timewarp-nuru-build/timewarp-nuru-build.csproj:22` says "Disable packing for now - will enable when ready". Its pack items are
  unused, not forgotten. They can go because `timewarp-nuru.csproj` already packs the task's files.

## RR-package-12

**Revise.** The kind changes from Opportunity to Violation for the DevCli half. The challenger wrote: "the DevCli half is a broken package
contract rather than an evidence gap". That is right: a broken contract is a finding from facts alone and needs no written rule.

The trigger is wider than the re-verify file and the challenge say. Both tie it to `ci-run-lookup.cs`, which no release has yet. Checked here in
the local package cache:

| Package | Finding |
|---------|---------|
| DevCli 4.0.0-beta.17 to 4.0.0-beta.31 | every cached version calls `Gh.Run()` in `endpoints/release-command.guards.cs`, which each consumer compiles |
| DevCli 4.0.0-beta.12 and 4.0.0-beta.15 | no such call |
| Amuru.Tools 3.0.0-beta.2 and 3.0.0-beta.5 | no `Gh` type |
| Amuru.Tools 3.0.0-beta.10 | has it; the readme gives 3.0.0-beta.9 as the minimum |
| Roslynk `Directory.Packages.props` | DevCli 4.0.0-beta.12 with Amuru.Tools 3.0.0-beta.2 |

- **Claim:** Violation. DevCli ships source that every consumer compiles, and declares none of the packages that source needs.
- **Trigger:** Roslynk, with its pins of today, moves DevCli alone to 4.0.0-beta.17 or later. The pins are real. The upgrade has not
  happened, and the failed build was not run.
- **Impact:** restore reports nothing, and the build fails in files the consumer does not own. The needed versions are stated only in a
  readme that is not packed (RR-package-03).
- **Fix:** remove `SuppressDependenciesWhenPacking` and reference the packages the content uses: Nuru, Terminal, Mediator, Amuru and
  Amuru.Tools. The repository pins versions centrally, so the package will ask for the pinned version (Amuru.Tools 3.0.0-beta.18 today), not for
  the readme's minimum. That is acceptable: it is the version the consumer check compiles with.
- **Recurrence:** build `devcli-consumer-check` against the packed package.
- **Nuru half:** stays an evidence gap. Nothing enforceable says why each app gets the packages at `timewarp-nuru.csproj:31-67`. Write the reason
  for each group in a Design region, or keep the group out of the package's dependencies with `PrivateAssets`. The clipboard is the only use of Amuru
  there, so that group depends on RR-repl-08 (`synthesis.md`, Fixes that conflict or depend on each other).

## RR-ci-tool-14

**Accept.** Checked here: `build-command.cs:8-10` explains why a project that does not exist is not built, `releasing.md:42-43` gives one sequence and the
file never mentions the green key, and `nuru-specific.md:93` says `dotnet format` runs in the build. Fix: correct the three texts.

## RR-surface-06

**Accept.** Checked here: the four attributes with a parameter are at the lines given in the re-verify file. The fifth example is RR-surface-02, so do that
one with it. The count of 47 of 133 blocks was measured once, and the finding does not depend on it.

## RR-surface-11

**Revise.** Checked here: the exclude list has 54 files. The re-verifier and the challenger both found that the runner's list has these 54 plus the three that run
in both phases.

- **Claim:** Opportunity. The two lists agree today and nothing compares them. The written copy of the reasons in the runner has already
  fallen behind.
- **Fix:** the runner reads the list from the props file and keeps only the three extra files. Delete the per-file reasons from its Design region.
- **Recurrence:** the single list.

## RR-x-01

**Accept.** Checked here: all eleven places still end with a bare `await` of `RunAsync(args)`. The one in the DevCli readme is at `:462`. The
challenger confirmed that the failure paths return 1 without setting `Environment.ExitCode`. Fix: return the result in the eleven places. Recurrence:
the analyzer rule of RR-hosts-02.

Status: complete
