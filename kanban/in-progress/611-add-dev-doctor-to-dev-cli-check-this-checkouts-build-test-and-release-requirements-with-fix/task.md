# Add dev doctor to DevCli: check this checkout's build, test and release requirements, with --fix

## Description

Add a `dev doctor` command to the TimeWarp.Nuru.DevCli package. It answers one question: can this machine and this checkout build, test and release this repo? Today those requirements fail late and with unclear errors (a missing AOT toolchain inside `self-install`, an unauthenticated GitHub Packages source inside restore, a stale `./bin/dev`, a stale runfile cache after a generator change).

The line between `doctor` and `audit`:

- `dev audit` checks the tracked content of the repo. Its fixes are commits.
- `dev doctor` checks the machine and the checkout. Its fixes never change a tracked file.

`ganda doctor` already checks whether the machine can run ganda (tools, agents, gh, git, env). `dev doctor` does not repeat the agent, harness or ganda-config areas, and does not call `ganda doctor`.

The command and the common checks live in DevCli so every repo that consumes the package gets them. A repo adds its own checks the same way it adds audit checks.

## Requirements

- Route `doctor` in `source/timewarp-nuru-devcli/content/any/endpoints/`, owned by DevCli so no repo defines it. Options: `--fix`, `--json`, `--only <areas>`, `--skip <areas>`.
- Each check reports a name, an area, a status (pass, warn, fail), a one-line detail, and the remedy command when it is not a pass.
- Exit code 0 when no check fails, 1 when any check fails. Warnings do not fail.
- `--json` prints one machine-readable report and no table. Add its types to the DevCli JSON context so it stays AOT-safe.
- The default run makes no network call.
- Common checks shipped in the package:
  - .NET SDK satisfies the repo's `global.json` (version and `rollForward`).
  - Native AOT toolchain is present for the current OS (on Linux: `clang` and zlib headers), because `dev self-install` needs it.
  - `./bin/dev` exists and is not older than the newest file under `tools/dev-cli/`.
  - The TimeWarp GitHub Packages NuGet source (`https://nuget.pkg.github.com/TimeWarpEngineering/index.json`) is configured and has a credential. Reuse `github-packages-credential.cs`.
  - `gh` is on the path and has a stored login.
  - `pwsh` is on the path.
  - `git` is on the path and the checkout is a git work tree.
- A repo registers extra checks through an `AddRepoChecks`-style hook, following `DevAuditChecks.AddRepoChecks` in `dev-audit-checks.cs`. With none registered, the common checks still run.
- In this repo, register one repo check in `tools/dev-cli/`: the runfile cache is older than the newest file under `source/timewarp-nuru-analyzers/` (warn). Its fix is `ganda runfile cache --clear` when `ganda` is on the path; otherwise the remedy is printed.
- `--fix` applies only fixes that are local, cheap and reversible, and never changes a tracked file: run `dev self-install` for a missing or stale `./bin/dev`, add the NuGet source when it is missing, clear the runfile cache. After a fix, that check runs again and the report shows the new status.
- `--fix` never runs a command that needs `sudo` or an interactive login (`apt install clang`, `gh auth login`). It prints that exact command as the remedy.
- The command works as a runfile when `./bin/dev` does not exist: `dotnet run tools/dev-cli/dev.cs doctor`. The "`./bin/dev` missing" check reports from that entry point and does not crash.
- Never call `dev audit`, `ganda repo audit` or `ganda doctor` from `dev doctor`.
- Purpose and Design regions on each new file, as `audit-command.cs` has.
- Tests under `tests/timewarp-nuru-tests/devcli/`, following the existing DevCli test files: exit code 1 on a failed check, 0 on warnings only, the `--json` shape, `--only` / `--skip` filtering, a repo-registered check runs, `--fix` re-runs a fixed check, and `--fix` does not run a fix marked as needing a human.
- The solution-wide format sweep skips `source/timewarp-nuru-devcli/content` and `tools/dev-cli`. Check both by hand for format diagnostics and run `dev self-install` once.
- Document the command beside `audit` in the DevCli documentation: what it checks, the `doctor` versus `audit` line, and the runfile form for a fresh clone.

## Goal (implementer restatement)

Ship `dev doctor` in the DevCli source package so any repo's dev CLI can answer "can this machine and this
checkout build, test and release this repo?" before a late, unclear failure does.

Acceptance:

- DevCli owns the `doctor` route with `--fix`, `--json`, `--only <areas>`, `--skip <areas>`.
- Each check reports name, area, status (pass, warn, fail), a one-line detail, and a remedy when not a pass.
  Exit 1 only when a check fails; warnings exit 0.
- `--json` prints one report and no table; its types are in `DevCliJsonContext` (AOT-safe).
- The default run makes no network call, and doctor never calls `dev audit`, `ganda repo audit` or `ganda doctor`.
- Common checks: SDK against `global.json`, the native AOT toolchain, `./bin/dev` presence and freshness against
  `tools/dev-cli/`, the TimeWarp GitHub Packages source and a credential (via `GitHubPackagesCredential`), `gh` with
  a stored login, `pwsh`, `git` plus a git work tree.
- A repo adds checks through a `DevDoctorChecks.AddRepoChecks` partial method, like `DevAuditChecks`.
  Nuru registers one: runfile cache entries built before the newest analyzer source change (warn), fixed by
  `ganda runfile cache --clear` when `ganda` is on the path.
- `--fix` runs only local, reversible fixes that touch no tracked file (self-install, add the NuGet source to the
  user config, clear the runfile cache), re-runs the check, and reports the new status. Fixes that need `sudo` or a
  login are printed, never run.
- `dotnet run tools/dev-cli/dev.cs doctor` works with no `./bin/dev` and reports it missing.
- Purpose and Design regions on new files; tests in `tests/timewarp-nuru-tests/devcli/` for the listed behaviours;
  docs beside `audit`; `dev self-install` run and `./bin/dev doctor` output in Results.

## Checklist

- [x] `doctor` route with `--fix`, `--json`, `--only`, `--skip`
- [x] Check model: name, area, status, detail, remedy; exit 1 only on fail
- [x] Common checks: SDK, AOT toolchain, `./bin/dev` freshness, NuGet source and credential, `gh`, `pwsh`, `git`
- [x] Repo-check hook, following `DevAuditChecks.AddRepoChecks`
- [x] Nuru repo check: stale runfile cache after analyzer changes
- [x] `--fix` limited to local, reversible fixes; sudo and login remedies are printed only
- [x] Runs as `dotnet run tools/dev-cli/dev.cs doctor` with no `./bin/dev`
- [x] Tests in `tests/timewarp-nuru-tests/devcli/`
- [x] Documentation beside `audit`
- [x] `dev self-install` run; `./bin/dev doctor` output for this repo pasted into Results

## Review

- Round 1: M1 fixed in the round 2 fix pass. The source check resolves the effective source list and honors `<clear />`. A checkout that clears gets a NeedsHuman remedy, and `--fix` does not write the user config.
- Round 2: M2 fixed in the round 3 fix pass. `dev-doctor.md` documents the effective source list and the `<clear />` remedy, and `NeedsHuman` is defined once as a remedy `--fix` does not run: sudo, an interactive login, or a tracked-file edit.
- Round 3: Done
- CI fix pass (2026-12-09): TWA0023 renames in the doctor content; the consumer check builds clean.
- Round 4: Done
## Notes

- Shape to follow: `source/timewarp-nuru-devcli/content/any/endpoints/audit-command.cs` and the `dev-audit-*.cs` services (check type, checks registry, runner, context).
- Name: `doctor` matches `brew doctor`, `flutter doctor`, `npm doctor` and `ganda doctor`. `--fix` matches `ganda repo audit --fix`.
- Out of scope: a `ganda task work` step that runs `dev doctor` before the walk starts. That is a timewarp-ganda change and needs this command released first.
- Out of scope: installing .NET itself. A machine with no `dotnet` cannot run the command; that stays a readme line.
- Size the checks to what TimeWarp repos hit. No checks for other consumers' setups.

## Session

- Created: 19975b6e-1487-4ac6-944b-06dd35e179fd (2026-12-05)
- Filed at Steven's request ("yes file it", 2026-12-05) after a design discussion in the same Claude session.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 40e38c1c-f458-4bc1-bc78-875c8f9dc307, max-turns 500, Done — 2026-12-08T16:39:51Z
- Review oracle: grok session 01a25686-a3fb-7d31-b1a9-80d8f13b802c (2026-12-08). Effort 3, roster general, round 1. Open finding M1. Disposition not written.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25686-a3fb-7d31-b1a9-80d8f13b802c, max-turns 200, artifacts general.md, merged.md — 2026-12-08T16:50:00Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 60c77750-27a7-4588-b6b5-bfc16908b18c, max-turns 500, Done — 2026-12-08T16:54:02Z
- Review oracle: review-2 by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 01a25693-a191-7813-a829-3c5e675471a5, max-turns 120, effort 2, roster general, artifacts review/round-2/general.md and review/round-2/merged.md — 2026-12-08. M1 stays fixed. Open bug M2. Disposition not written.
- Implement oracle: implement-fix-3 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 4fb45ff3-a11e-4111-ab37-c23220b6dc4b, max-turns 500, Done — 2026-12-08T17:00:42Z
- Review oracle: review-3 by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 01a25699-b93c-76b0-b0c8-6675bc66bace, max-turns 80, effort 1, roster general, artifacts review/round-3/general.md, review/round-3/merged.md, and review/disposition.md — 2026-12-09. M1 and M2 stay fixed. No new findings. Disposition clean.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 42052251-1752-4aac-9727-11d3d44812b8, max-turns 500, Done — 2026-12-08T18:05:40Z
- Review oracle: review-4 by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 01a256d5-3918-76c2-b8aa-ebe07a2deaa0, max-turns 200, effort 3, roster general, artifacts review/round-4/general.md, review/round-4/merged.md, and review/disposition.md — 2026-12-09. M1 and M2 stay fixed after the TWA0023 rename. No new findings. Disposition clean.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a256d5-3918-76c2-b8aa-ebe07a2deaa0, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-08T18:10:39Z
- Installed ganda changed during this walk: was 12288 bytes 385854fa79072a6ebe56320b1089781e9bacb5545c527562b5adc6a4e3bcbf54; now 12288 bytes 27e28fe65f6bfec274a9943c19848e3f96097203bae5ac82017c27b96b79e600

## Results

Adds `dev doctor` to TimeWarp.Nuru.DevCli: one command that answers whether this machine and checkout can build, test and release the repo. It reports each requirement as pass, warn or fail with a one-line detail and the remedy command, exits 1 only on a fail, and makes no network call. DevCli ships eight common checks (SDK against `global.json` via `dotnet --version` in the repo root, native AOT toolchain per OS, `./bin/dev` present and newer than `tools/dev-cli/`, the TimeWarp GitHub Packages source and a credential through `GitHubPackagesCredential`, `gh` with a stored login via `gh auth token`, `pwsh`, `git` plus a work tree). A repo adds its own through `DevDoctorChecks.AddRepoChecks`, the same partial-method hook as `dev audit`; Nuru registers `runfile-cache`, which warns when a runfile cache entry was built before the newest analyzer source change. `--fix` runs only local, reversible fixes that touch no tracked file (`self-install`, add the source to the user NuGet config with `--configfile`, `ganda runfile cache --clear`), re-runs the check and reports the new status; sudo, login and tracked-file-edit remedies (`NeedsHuman`) are printed and never run. `--json` prints one `DevDoctorReport` through `DevCliJsonContext`; `--only` / `--skip` select by area or check name, and an unknown value is an error. It works as `dotnet run tools/dev-cli/dev.cs doctor` with no `./bin/dev`. Documented in the new `source/timewarp-nuru-devcli/dev-doctor.md` and beside `audit` in the DevCli readme.

The GitHub Packages source check reads the effective source list the way NuGet merges it: the user config first, then the checkout's `nuget.config`, honoring `<clear />`. When the checkout's `nuget.config` clears package sources (this repo's does), a source in the user config is not used. The check then warns NeedsHuman and names the tracked file to edit, and `--fix` does not write the user config (review round 1, M1).

Review round 2 (2026-12-08, effort 2, roster general) re-verified M1 as fixed and opened M2: `source/timewarp-nuru-devcli/dev-doctor.md` still documented the pre-fix pass condition and the user-config `--fix`. The round 3 fix pass rewrote the `github-packages-source` row and the `--fix` section to describe the effective source list (user config, then the checkout `nuget.config`, honoring `<clear />`), the tracked-file remedy when the checkout clears the feed, and that `--fix` then writes nothing. `NeedsHuman` is now defined once, in the doc and in `dev-doctor-check.cs`, as a remedy `--fix` does not run: sudo, an interactive login, or a tracked-file edit.

Review round 3 (2026-12-09, effort 1, roster general) re-verified M1 and M2 as fixed on that doc delta and found nothing new. Counts then: bug 2 fixed, 0 open, 0 wontfix; suggestion 0; nit 0. Disposition was clean. Paths at that round: `review/review-framework.md`, `review/round-3/merged.md`, `review/disposition.md`. The implementer restatement matches the original task; no misread.

Review round 4 (2026-12-09, effort 3, roster general) re-verified M1 and M2 after the TWA0023 rename in `5cf76c91`. That commit renames identifiers only (`DevDoctorCheckResult.DevDoctorStatus` / `.DevDoctorFix`, `DevDoctorFixOutcome.NoFixDevDoctorFixOutcome`, `DevDoctorNuGetResolution.DevDoctorNuGetSource`, and locals such as `newestFileInfo`). `Resolve`, the `NeedsHuman` clear path, `FixAsync`, and the JSON `status` / `fix` names are unchanged, and `dev-doctor.md` still describes the effective source list. No new findings. Gates were not re-run; the CI fix-pass record covers the delta (consumer check build clean, `./bin/dev build` succeeded, `doctor-01` 10/10, `doctor-02` 7/7, `doctor-03` 13/13, `./bin/dev self-install` succeeded). Final counts: bug 2 fixed, 0 open, 0 wontfix; suggestion 0; nit 0. Disposition is clean. Paths: `review/review-framework.md`, `review/round-4/merged.md`, `review/disposition.md`.

One design call beyond the spec: the NuGet source fix stores the resolved GitHub token with the source (clear text off Windows, where NuGet cannot encrypt). A source added with no credential would make every restore that reads the user config fail with 401. With no token, the remedy is `gh auth login --scopes read:packages` (NeedsHuman) and `--fix` adds nothing.

Gates:

- `./bin/dev build`: succeeded, 0 warnings, 0 errors.
- `dotnet run --file tests/timewarp-nuru-tests/devcli/doctor-01-runner.cs`: 10/10 passed (the dev CLI's `test` command takes no file argument).
- `dotnet run --file tests/timewarp-nuru-tests/devcli/doctor-02-endpoint.cs`: 7/7 passed (standalone only: `#if !JARIBU_MULTI`, in `CiTestExcludes` and `tests/ci-standalone/run-standalone-tests.cs`).
- `dotnet run --file tests/timewarp-nuru-tests/devcli/doctor-03-checks.cs`: 13/13 passed (fix pass for review round 1 M1: two new cases, a checkout `nuget.config` that clears plus a user config that lists the feed, and a feed added after the checkout's clear).
- `dotnet run --file tests/timewarp-nuru-tests/devcli/audit-01-runner.cs`: 6/6 passed (the devcli props now compile the doctor files into every devcli runfile).
- `dotnet build tests/ci-tests/run-ci-tests.cs`: compiled (the multi-mode assembly now includes the doctor services and doctor-01/03).
- `dotnet build tools/dev-cli/dev.cs --no-incremental`: only the existing `analyze-command.cs` TW0007 warning; no diagnostic in the new files.
- `dotnet format whitespace --folder` over `source/timewarp-nuru-devcli/content` and `tools/dev-cli/services`: no diagnostic in the new production files (test files show the same namespace-indent noise as the existing devcli tests in folder mode).
- `./bin/dev deps check`: not run; no package reference changed.
- `./bin/dev self-install`: succeeded.
- Fix pass (review round 1 M1): `./bin/dev build` succeeded with 0 warnings and 0 errors. `dotnet run --file tests/timewarp-nuru-tests/devcli/doctor-03-checks.cs` passed 13/13. `./bin/dev self-install` succeeded.
- Fix pass (review round 2 M2, docs and code comments only): `./bin/dev build` succeeded, 0 warnings, 0 errors. `./bin/dev test <files>` is not accepted by this dev CLI ("Unknown command"), so each file ran alone with `dotnet run --file`, one after another: `doctor-01-runner.cs` 10/10 passed; `doctor-03-checks.cs` 13/13 passed.

- Fix pass (CI red on PR #451, `samples` check, TWA0023 in the DevCli consumer check): renamed the 14 flagged identifiers to end in their type stem (`DevDoctorCheckResult.DevDoctorStatus` / `.DevDoctorFix`, `DevDoctorFixOutcome.NoFixDevDoctorFixOutcome`, `DevDoctorNuGetResolution.DevDoctorNuGetSource`, and locals such as `newestFileInfo`, `configurationXElement`, `errorDevDoctorReport`). No suppression. `cd tests/devcli-consumer-check && dotnet build`: 0 warnings, 0 errors. `./bin/dev build`: succeeded. `dotnet run --file` one after another: `doctor-01-runner.cs` 10/10 passed; `doctor-02-endpoint.cs` 7/7 passed; `doctor-03-checks.cs` 13/13 passed. `dotnet build tools/dev-cli/dev.cs --no-incremental`: only the existing `analyze-command.cs` TW0007 warning. `./bin/dev self-install`: succeeded.

`./bin/dev doctor` in this worktree (exit 0; the nuget source lines are from the `--only nuget` rerun after the round 1 fix, and `<worktree>` stands for this checkout's path):

```
PASS  dotnet   dotnet-sdk                  SDK 11.0.100 satisfies global.json 11.0.100 (rollForward latestFeature)
PASS  dotnet   aot-toolchain               clang at /usr/sbin/clang, zlib headers at /usr/include/zlib.h
PASS  dev-cli  dev-binary                  ./bin/dev is newer than every file under tools/dev-cli/
WARN  nuget    github-packages-source      https://nuget.pkg.github.com/TimeWarpEngineering/index.json is not on the effective source list: <worktree>/nuget.config clears package sources, so the user config's sources are not used
      remedy: add <add key="TimeWarpEngineering" value="https://nuget.pkg.github.com/TimeWarpEngineering/index.json" /> after <clear /> in <worktree>/nuget.config if this checkout needs the feed; --fix does not edit the tracked nuget.config  (run it yourself; --fix does not)
PASS  nuget    github-packages-credential  token from gh auth token (read:packages scope not checked offline)
PASS  tools    gh                          /usr/sbin/gh has a stored login
PASS  tools    pwsh                        pwsh at /home/steve/.local/share/mise/installs/powershell/7.7.0/pwsh
PASS  tools    git                         /home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-nuru/task-611-add-dev-doctor-to-dev-cli-check-this-checkouts is a git work tree
WARN  cache    runfile-cache               9 of 18 runfile cache entries were built before source/timewarp-nuru-analyzers/validation/handler-validator.cs changed
      remedy: ganda runfile cache --clear  (dev doctor --fix runs this)
dev doctor: 7 passed, 2 warned, 0 failed
Run dev doctor --fix to apply the fixes marked "dev doctor --fix runs this".
```

With `./bin/dev` moved aside, `dotnet run tools/dev-cli/dev.cs doctor --only dev-cli` reported `FAIL dev-binary ./bin/dev is missing` (exit 1), and `... doctor --fix --only dev-cli` ran `dotnet run tools/dev-cli/dev.cs -- self-install`, re-checked, and reported `PASS` (exit 0). `--fix` was not run on this machine for the NuGet source or the runfile cache: the first edits the user's NuGet config and the second could disturb other sessions' cached runfiles. Both fix paths are covered by the runner tests with fake checks.

### How to validate

Smoke:

```bash
./bin/dev self-install
./bin/dev doctor
./bin/dev doctor --json --only tools,dotnet
./bin/dev doctor --only dotnte; echo $?
dotnet run --file tests/timewarp-nuru-tests/devcli/doctor-01-runner.cs
dotnet run --file tests/timewarp-nuru-tests/devcli/doctor-02-endpoint.cs
dotnet run --file tests/timewarp-nuru-tests/devcli/doctor-03-checks.cs
```

Expect:

- `./bin/dev doctor` prints one PASS/WARN/FAIL line per check, a remedy under each non-pass, and `dev doctor: N passed, N warned, N failed`; exit 0 unless a line is FAIL.
- `--json` prints one JSON object (`passed`, `warned`, `failed`, `error`, `exitCode`, `checks[]` with `name`, `area`, `status`, `detail`, `remedy`, `fix`, `fixAttempted`, `fixDetail`) and no table.
- `--only dotnte` prints `dev doctor has no area or check named dotnte; areas: dotnet, dev-cli, nuget, tools, cache` and exits 1.
- In this checkout, `github-packages-source` warns that `nuget.config` clears package sources, and the remedy is marked `run it yourself; --fix does not`.
- The three runfiles pass 10, 7 and 13 tests.

## Parked

2026-12-08 at merge: PR #451 CI is red; refusing merge. check 'samples' (run 48114236156) concluded failure.

No failing command output.

## Fix pass (CI red on PR #451)

The `samples` check fails at the "DevCli consumer check" step (`cd tests/devcli-consumer-check && dotnet build`).
That build compiles the shipped DevCli content as a NuGet consumer would: no repo `.editorconfig`, warnings as
errors. The repo `.editorconfig` turns TWA0023 off until task 610, so `./bin/dev build` passes while the
consumer check fails. Task 609 made the content clean for TWA0023; the new doctor files broke that.

14 TWA0023 identifiers (type-stem naming) under `source/timewarp-nuru-devcli/content/any/services/`:

- `dev-doctor-check.cs`: `NoFix` (107) → stem `DevDoctorFixOutcome`; `Status` (83) → `DevDoctorStatus`;
  `Fix` (86), `fix` (93, 97) → `DevDoctorFix`
- `dev-doctor-nuget-checks.cs`: `Source` (45), `stored` (285), `found` (178) → `DevDoctorNuGetSource`;
  `configuration` (95), `element` (102), `credentials` (148) → `XElement`
- `dev-doctor-dev-binary-check.cs` (54), `dev-doctor-path.cs` (111): `newest` → `FileInfo`
- `dev-doctor-runner.cs` (82): `errorReport` → `DevDoctorReport`

Rename to end in the type stem (a public member rename is fine; the package is beta). Then run
`cd tests/devcli-consumer-check && dotnet build` locally until it is clean, and re-run the doctor tests.
Do not suppress TWA0023 in the content.
