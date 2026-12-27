# Machine and checkout checks (`dev doctor`)

Part of [TimeWarp.Nuru.DevCli](readme.md).

`dev doctor` answers one question: can this machine and this checkout build, test and release
this repo? It reports each requirement on one line, with the command that fixes it.

## `doctor` versus `audit`

| | `dev audit` ([dev-audit.md](dev-audit.md)) | `dev doctor` |
|---|---|---|
| Checks | The repo's tracked content | The machine and the checkout |
| Fixes | Commits | Never change a tracked file |
| Run by | `ganda repo audit`, before every walk and merge | You, on a new machine, a fresh clone, or after a confusing failure |

`ganda doctor` checks whether the machine can run ganda (agents, harnesses, ganda config).
`dev doctor` does not repeat those areas and never calls `ganda doctor`, `dev audit` or
`ganda repo audit`.

## Run it

```bash
./bin/dev doctor                        # every check, as a table
./bin/dev doctor --fix                  # apply the local fixes, then check again
./bin/dev doctor --json                 # one machine-readable report, no table
./bin/dev doctor --only dotnet,nuget    # only these areas (or check names)
./bin/dev doctor --skip tools           # every area except these
```

On a fresh clone there is no `./bin/dev` yet. Run the dev CLI as a runfile instead:

```bash
dotnet run tools/dev-cli/dev.cs doctor
dotnet run tools/dev-cli/dev.cs doctor --fix   # builds ./bin/dev with self-install
```

Exit code 0 when no check fails, 1 when any check fails or `--only` / `--skip` names an area no
check has. Warnings do not fail. The default run makes no network call.

```
PASS  dotnet   dotnet-sdk                  SDK 11.0.100 satisfies global.json 11.0.100 (rollForward latestFeature)
PASS  dotnet   aot-toolchain               clang at /usr/bin/clang, zlib headers at /usr/include/zlib.h
WARN  dev-cli  dev-binary                  ./bin/dev is older than tools/dev-cli/endpoints/build-command.cs
      remedy: ./bin/dev self-install  (dev doctor --fix runs this)
FAIL  tools    gh                          gh has no stored login
      remedy: gh auth login  (run it yourself; --fix does not)
dev doctor: 5 passed, 1 warned, 1 failed
```

## Common checks

DevCli ships these checks for every repo that consumes it.

Both `nuget` checks apply only when `checkVersionConfig.feeds` in `dev.jsonc` includes
`github-packages` or the checkout's own `nuget.config` lists the TimeWarp GitHub Packages
source. Otherwise both checks pass as **not applicable**. A source in the user NuGet config
alone does not opt the checkout in.

| Area | Check | Passes when | Remedy |
|------|-------|-------------|--------|
| `dotnet` | `dotnet-sdk` | `dotnet --version` in the repo root succeeds, so an installed SDK satisfies `global.json` (version, `rollForward`, `allowPrerelease`) | Install a matching SDK (you) |
| `dotnet` | `aot-toolchain` | Native AOT can link: Linux has `clang` on PATH and `zlib.h`; macOS has the Xcode command line tools; Windows has the Visual Studio C++ tools. `dev self-install` needs it | `sudo apt-get install clang zlib1g-dev` or your package manager's equivalent (you) |
| `dev-cli` | `dev-binary` | `./bin/dev` exists (fail when missing) and is not older than the sources under `tools/dev-cli/` or the root `Directory.Packages.props`, `Directory.Build.props` and `global.json` (warn when stale). Passes when the repo has no `tools/dev-cli/dev.cs` | `dev self-install` (`--fix`) |
| `nuget` | `github-packages-source` | The feed is undeclared, or `https://nuget.pkg.github.com/TimeWarpEngineering/index.json` is on the effective source list: the user NuGet config, then the checkout's `nuget.config`, honoring `<clear />` (warn otherwise) | When the checkout's `nuget.config` has a `<clear />` that drops the feed: add the source after `<clear />` in that tracked file (you). Otherwise, with a GitHub token found: `dotnet nuget add source ... --username --password --configfile <user config>` (`--fix`); with none: `gh auth login --scopes read:packages` (you) |
| `nuget` | `github-packages-credential` | The feed is undeclared, the source has a stored credential, or `GITHUB_TOKEN`, `GH_TOKEN` or `gh auth token` gives one (the lookup `dev check-version` uses). The token's scope is not checked offline | `gh auth login --scopes read:packages` (you) |
| `tools` | `gh` | `gh` is on PATH and `gh auth token` has a stored login | `gh auth login` (you) |
| `tools` | `pwsh` | `pwsh` is on PATH | Install PowerShell (you) |
| `tools` | `git` | `git` is on PATH and the checkout is a git work tree | Clone the repo |

## What `--fix` does

`--fix` runs only fixes that are local, cheap and reversible, and never change a tracked file:

- `dev self-install` for a missing or stale `./bin/dev` (`./bin` is gitignored build output).
- When the repo declares GitHub Packages, add the missing source to the **user** NuGet config. The command
  uses `--configfile` to leave the checkout unchanged. It adds the source with the token
  `GITHUB_TOKEN`, `GH_TOKEN` or `gh auth token` gives (stored in clear text off Windows, where
  NuGet cannot encrypt). Requests to GitHub Packages without credentials can return HTTP 401.
  With no token, `--fix` adds nothing and prints the `gh auth login` remedy.
  `dotnet nuget remove source TimeWarpEngineering` undoes it.
  The check reads the effective source list the way NuGet merges it: the user config first, then
  the checkout's `nuget.config`. A `<clear />` drops every source listed before it, and an `add`
  after it can put the feed back. So `--fix` adds the user-config source only when nothing nearer
  clears the feed. If `checkVersionConfig.feeds` declares GitHub Packages and the checkout's
  `nuget.config` clears the source without adding it back, the check warns you to add the
  source after `<clear />` in that file. `--fix` writes nothing.
- A repo's own Local fix, such as Nuru's runfile cache clear.

After a fix the check runs again and the report shows its new status. A `NeedsHuman` remedy
(`sudo`, an interactive login, or an edit to a tracked file) is printed with "run it yourself"
and never run.

## Add a repo check

Add a check in your own `tools/dev-cli`, then register it by implementing the `AddRepoChecks`
partial method once. Common checks run first, then yours, in the order added.

```csharp
namespace DevCli;

internal sealed class RunfileCacheDoctorCheck : IDevDoctorCheck
{
  public string Name => "runfile-cache";

  public string Area => "cache";

  public ValueTask<DevDoctorCheckResult> RunAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    bool stale = /* read files under devDoctorContext.RepoRoot; no network */;
    return ValueTask.FromResult
    (
      stale
        ? DevDoctorCheckResult.Warn("cache built before the last analyzer change", "ganda runfile cache --clear", DevDoctorFix.Local)
        : DevDoctorCheckResult.Pass("cache is current")
    );
  }

  // Only for a Local remedy. Omit it and the default reports "no automatic fix".
  public async ValueTask<DevDoctorFixOutcome> FixAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    CommandOutput? commandOutput = await DevDoctorPath
      .RunAsync("ganda", ["runfile", "cache", "--clear"], devDoctorContext.RepoRoot, cancellationToken)
      .ConfigureAwait(false);
    return commandOutput is { ExitCode: 0 }
      ? DevDoctorFixOutcome.Done("cleared the runfile cache")
      : DevDoctorFixOutcome.Failed("ganda runfile cache --clear failed");
  }
}

internal static partial class DevDoctorChecks
{
  static partial void AddRepoChecks(List<IDevDoctorCheck> checks)
  {
    checks.Add(new RunfileCacheDoctorCheck());
  }
}
```

Mark a remedy with the right `DevDoctorFix`:

- `Local`: cheap, reversible, touches no tracked file. `--fix` runs `FixAsync`.
- `NeedsHuman`: a remedy `--fix` does not run: it needs `sudo` (`apt install clang`), an
  interactive login (`gh auth login`), or an edit to a tracked file (the checkout's `nuget.config`).
  Printed, never run.
- `None`: advice with no command to run from here.

A check that throws counts as failed with the exception as its detail. `DevDoctorPath` has the
helpers the common checks use: `Find` (PATH lookup with no process start), `RunAsync` (a local
command, null when it cannot start), and `NewestFile` (skips `bin` and `obj`).

timewarp-nuru registers one repo check: `runfile-cache` (area `cache`) warns when a runfile cache
entry was built before the newest file under `source/timewarp-nuru-analyzers/` changed, because a
cached test runfile keeps the old generated code. `--fix` runs `ganda runfile cache --clear` when
`ganda` is on PATH.

**Why a partial method:** the same reasons as `DevAuditChecks`: DevCli is source-only, so the
registry compiles into your dev CLI's own assembly with no reflection or DI, and works under AOT.
`AddRepoChecks` can be implemented only once per dev CLI; add every check there.
