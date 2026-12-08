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

## Checklist

- [ ] `doctor` route with `--fix`, `--json`, `--only`, `--skip`
- [ ] Check model: name, area, status, detail, remedy; exit 1 only on fail
- [ ] Common checks: SDK, AOT toolchain, `./bin/dev` freshness, NuGet source and credential, `gh`, `pwsh`, `git`
- [ ] Repo-check hook, following `DevAuditChecks.AddRepoChecks`
- [ ] Nuru repo check: stale runfile cache after analyzer changes
- [ ] `--fix` limited to local, reversible fixes; sudo and login remedies are printed only
- [ ] Runs as `dotnet run tools/dev-cli/dev.cs doctor` with no `./bin/dev`
- [ ] Tests in `tests/timewarp-nuru-tests/devcli/`
- [ ] Documentation beside `audit`
- [ ] `dev self-install` run; `./bin/dev doctor` output for this repo pasted into Results

## Notes

- Shape to follow: `source/timewarp-nuru-devcli/content/any/endpoints/audit-command.cs` and the `dev-audit-*.cs` services (check type, checks registry, runner, context).
- Name: `doctor` matches `brew doctor`, `flutter doctor`, `npm doctor` and `ganda doctor`. `--fix` matches `ganda repo audit --fix`.
- Out of scope: a `ganda task work` step that runs `dev doctor` before the walk starts. That is a timewarp-ganda change and needs this command released first.
- Out of scope: installing .NET itself. A machine with no `dotnet` cannot run the command; that stays a readme line.
- Size the checks to what TimeWarp repos hit. No checks for other consumers' setups.

## Session

- Created: 19975b6e-1487-4ac6-944b-06dd35e179fd (2026-12-05)
- Filed at Steven's request ("yes file it", 2026-12-05) after a design discussion in the same Claude session.

## Results
