# TimeWarp.Nuru.DevCli

Reusable dev-cli endpoints and services for TimeWarp repositories. This package provides source-only files that can be consumed by any TimeWarp repository.

## What's Included

### Endpoints

| Endpoint | Description | Dependencies |
|----------|-------------|--------------|
| `build [--verbose,-v]` | Opt-in Release build of the root solution. See [Switching commands](#switching-commands) | None |
| `clean` | Clean solution and build artifacts | `IRepoCleanService` (TimeWarp.Amuru) |
| `self-install` | AOT compile dev CLI to ./bin | None (standalone) |
| `check-version` | Verify version is ready to release — rejects versions behind the latest on any declared feed, plus an honest prerelease-increment distance (warns when more than one ahead; `--strict` exits non-zero) | `NuGetVersionService`, `IRepoConfigService`, `IPackableProjectService` |
| `release` | Cut a release: create tag `v{Version}` (from `source/Directory.Build.props`) and the GitHub Release, gated by working-tree/branch/sync/tag-availability/publish-state/CI-run/target-attestation guards; `--dry-run` runs every guard and previews the exact commands without creating anything | `NuGetVersionService`, `IRepoConfigService`, `IPackableProjectService` |
| `audit [--force] [--verbose,-v]` | Run this repo's fast pre-test checks, one line each with wall time, then a passed/failed summary; exits 1 when any check fails. With no checks it prints that there is nothing to run and exits 0. With a pass cache, skips the run when these inputs already passed (`--force` runs anyway). `ganda repo audit` runs it. See [Repo audit checks](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/source/timewarp-nuru-devcli/dev-audit.md) | None (checks come from `DevAuditChecks.AddRepoChecks`, the optional cache from `DevAuditChecks.ConfigurePassCache`) |
| `doctor [--fix] [--json] [--only <areas>] [--skip <areas>]` | Check that this machine and checkout can build, test and release the repo: .NET SDK against `global.json`, native AOT toolchain, `./bin/dev` present and current, the TimeWarp GitHub Packages source and a credential when the repo declares that feed, `gh` with a login, `pwsh`, `git`, plus the repo's own checks. One line per check (pass, warn, fail) with a remedy; exits 1 only on a fail. `--fix` runs the local, reversible fixes and checks again; sudo and login remedies are printed only. No network call. See [Machine and checkout checks](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/source/timewarp-nuru-devcli/dev-doctor.md) | None (repo checks come from `DevDoctorChecks.AddRepoChecks`) |
| `test [files...] [--filter] [--filter-tag]... [--exclude-tag]... [--filter-class] [--filter-method]` | Opt-in (compile `content/any/test/`). Run the full suite, or only the named files one at a time in order with a PASS/FAIL line each; exits 1 when any file fails. Selection options use Jaribu's names; a runner that cannot honour one refuses the run. See [Running tests](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/source/timewarp-nuru-devcli/dev-test.md) | None (the runner comes from `DevTestRunners.ConfigureRunner`; `JaribuDevTestRunner` or `DotNetDevTestRunner` in `content/any/test-runners/` is ready-made) |
| `benchmark list` | Print the repo's named benchmarks, one per line (`--json` for an array). Empty means the repo is not in a perf sweep. See [Benchmark contract](#benchmark-contract-dev-benchmark) | None (benchmarks come from `DevBenchmarks.AddRepoBenchmarks`) |
| `benchmark run <name> --base <ref>` | Build and run the named benchmark at the base ref and at the working tree in the same run, then print one JSON verdict (`win`, `noise`, or `regression`) on stdout | None |

### Services

| Service | Description |
|---------|-------------|
| `GreenKeyLedger` | Opt in with `<Compile Include="$(NuruDevCliContentDirectory)green-key/*.cs" />`. Pass `new GreenKeyPaths(ExcludedPrefixes: ["notes/"], ExcludedFiles: ["changes.md"])` as the second argument to `ObserveAsync`. Match workflow `paths-ignore` and exclude only paths CI never reads. See the [consumer example](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/tests/devcli-consumer-check/green-key-workflow.cs). |
| `IRepoConfigService` / `RepoConfigService` | Reads per-repo config from `.tools/timewarp/dev-cli/dev.jsonc`, else the pilot `.tools/devcli/dev.jsonc`, else the legacy `.timewarp/dev.jsonc`. See [Configuration file location](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/source/timewarp-nuru-devcli/dev-config.md). Takes `ITerminal` for the conflict warning |
| `DevCliConfigLocator` (`DevCliConfigLocation`, `DevCliConfigSource`) | The one rule for which `dev.jsonc` a repo uses, shared by `RepoConfigService` and `PullRequestBuildClassifier`: resolves the repo or linked-worktree root, selects the file, and reports differing copies |
| `IPackableProjectService` / `PackableProjectService` | Derives the packable project set (`IsPackable=true`, via real MSBuild evaluation) under a repo's `source/` tree — no hand-maintained project/package-ID lists |
| `TagAssertion` | Pure release-gate check: tag must equal `v` + `<Version>` from `source/Directory.Build.props` |
| `CheckVersionConfig` | Config model for the check-version command (`packages`, `feeds`) |
| `PackageFeedsResolver` (`PackageFeeds`, `PackageFeedsResolution`) | Pure resolver for `checkVersionConfig.feeds`: absent → `nuget.org`; `nuget.org` / `github-packages`, comma-separated, case-insensitive → the flags; an unknown name or a value naming no feed → an error. `check-version` and `dev release` both use it |
| `RepoConfig` | Top-level config model for `dev.jsonc` |
| `CiMode` (enum) / `CiModeDetector` | Pure CI mode detection (`pr`/`merge`/`release`); `workflow_dispatch` auto-detects `merge`; unknown explicit mode throws |
| `NuGetVersionService` | Reads a package's versions from the feeds the repo declares (`LookupAsync(packageId, feeds, cancellationToken)`): nuget.org, the org GitHub Packages feed, or both. Both URLs are constants. An undeclared feed is never contacted, and without `github-packages` no GitHub token is resolved |
| `PackageFeedLookup` / `PackagePublishVerdict` / `PackageFeedUnreadableException` | One package's versions on the declared feeds. `Check(version)` is Published (on any declared feed), NotPublished, or Unknown (on no declared feed while the declared GitHub Packages feed is unreadable). `FormatUnknownRefusal` is the shared refusal text |
| `GitHubPackagesCredential` | The GitHub Packages token: `GITHUB_TOKEN`, then `GH_TOKEN`, then `gh auth token` |
| `CheckVersionService` / `CheckVersionResult` | `CheckAsync` returns a `CheckVersionOutcome` (NewVersion, PartiallyPublished, AlreadyReleased, LookupFailed, NoPackages or Behind) and an `AbortReason` for refusals |
| `PublishState` (enum) / `PublishStateClassifier` | Pure none/some/all classification of published packages for the `check-version` gate; throws on zero packages or an out-of-range published count |
| `PrereleaseDistance` | Pure prerelease-increment distance between source and the latest published version. Defined only when major.minor.patch and the prerelease label match and only the numeric identifier differs |
| `ReleasePipeline` | Opt in with [the release sources](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/source/timewarp-nuru-devcli/migration-notes.md) to verify and publish CI packages to a configured feed and optionally notify a site after success |
| `WorkflowStageSpan` | Records workflow stage timing and outcomes for telemetry |
| `CiRunPromotion` | Pure logic for release-mode artifact promotion: orders candidate CI runs for a commit, selects a run's `Packages-*` artifact (including expiry handling), and verifies a downloaded `.nupkg` set against the derived packable set — no process execution |
| `ReleaseGuard` (`GuardVerdict`) | Pure per-guard classifiers for the `release` gate: working tree clean, on master, synced with origin, tag `v{Version}` available (neither local nor remote), and publish state (none/partial/all) — no process execution |
| `AttestationVerifier` (`AttestationNoteDto`, `AttestationEvaluation`, `AttestationVerificationStatus`) | Pure verifier for ganda-audit attestation notes (kanban task 458-010): parses the frozen v1 note JSON, rebuilds the canonical signed payload, decodes the unpadded-base64url signature, resolves `key_id` against a baked-in key registry (or a test-only `keyOverride`), and compares the note's tree against the tree being verified — no process execution; the actual Ed25519 verify (via `openssl pkeyutl -verify -rawin`) runs in `AttestationVerifyRunner`, not here |
| `AttestationVerifyRunner` (`AttestationVerifyOutcome`) | The process half of the attestation verify (kanban task 592): fetches `refs/notes/ganda-audit`, reads the note for a commit's tree, runs `AttestationVerifier.Evaluate` and the openssl signature check. `dev workflow` verifies `HEAD`; `dev release` verifies the release target |
| `ReleaseAttestationGuard` (`ReleaseAttestationGuardVerdict`) | Pure verdict for the `dev release` target-attestation guard: release-mode `attestation.mode` (unset or typo → require), then pass / warn / refuse / skipped with the refusal block and remedy — no process execution |
| `AttestationConfig` | Config model for the attestation verify step's `mode` (`"off"`\|`"warn"`\|`"require"`; blank uses a context-sensitive default) |
| `AttestationConfigResolver` (`AttestationMode`, `AttestationModeResolution`) | Pure resolver for `attestation.mode`: blank/absent → `(null, null)`; `"off"`/`"warn"`/`"require"` (case-insensitive) → enum; unrecognized non-blank → `(null, trimmed)` so callers can warn about a typo. `EffectiveMode(resolution, whenUnset)` applies context defaults (`DefaultPrAttestationMode` = Warn, `DefaultReleaseAttestationMode` = Require). Typos never silently become Off |
| `PullRequestBuildClassifier` (`PullRequestBuildDecision`) | The fleet pull request build decision (kanban task 595). `DecideAsync(repoRoot, cancellationToken)` reads the GitHub event, runs `git diff --name-only --no-renames base...head`, applies the non-build rule plus the repo's `pullRequestBuild` additions, and returns build or skip with the line to print. See [Pull request build decision](#pull-request-build-decision) |
| `PullRequestBuildConfig` | Config model for `pullRequestBuild` in `dev.jsonc`: `buildPaths` and `nonBuildPaths` |
| `IDevAuditCheck` / `DevAuditCheckResult` | One repo-specific `dev audit` check: `Name`, `RunAsync(DevAuditContext, CancellationToken)`, and `Pass(message?)` or `Fail(message)` |
| `DevAuditContext` | What one `dev audit` run hands each check and the pass cache: `RepoRoot`, `Force` (`--force`), `Verbose` (`--verbose`, `-v`) |
| `DevAuditChecks` | The `dev audit` registry. `All()` returns the checks the repo adds in its `AddRepoChecks` partial method; none by default. `Named(...)` / `Select(checks, names)` pick checks by name (an unknown name throws). `PassCache()` returns the cache the repo sets in `ConfigurePassCache`; none by default |
| `IDevAuditPassCache` / `DevAuditTreeStamp` | The optional `dev audit` pass cache: `KeyAsync` (null: cannot name these inputs, run everything), `HasPass`, `RecordPass`. `DevAuditTreeStamp.Create(ignoredEntries?)` keys the committed tree (without `kanban/` by default) plus the SDK version, and stores the last passing key in `artifacts/dev-audit/passed.key` |
| `DevAuditRunner` (`DevAuditSummary`) | Runs the checks in order with the context, prints the per-check lines and the summary, and returns the passed/failed counts, `Skipped`, and exit code. With a pass cache it skips a run whose inputs already passed and records a pass only when every check passed |
| `IDevDoctorCheck` / `DevDoctorCheckResult` / `DevDoctorFixOutcome` | One `dev doctor` check: `Name`, `Area`, `RunAsync(DevDoctorContext, CancellationToken)` returning `Pass(detail)`, `Warn(detail, remedy, fix)` or `Fail(detail, remedy, fix)`, and an optional `FixAsync` for a `DevDoctorFix.Local` remedy (`NeedsHuman` remedies are printed, never run) |
| `DevDoctorChecks` | The `dev doctor` registry. `Common()` is the checks DevCli ships; `All()` adds the ones the repo registers in its `AddRepoChecks` partial method |
| `DevDoctorRunner` (`DevDoctorOptions`, `DevDoctorReport`) | Selects checks by `--only` / `--skip` (area or name), runs them, applies `--fix`, and prints the table or the `--json` report; the report's `ExitCode` is 1 only on a fail or an unknown area |
| `IDevBenchmark` / `IDevBenchmarkSide` / `DevBenchmarkTree` | One named `dev benchmark`: `PrepareAsync(devBenchmarkTree)` builds it from a tree and returns a side whose `MeasureAsync` takes one sample (a cost; lower is better) |
| `DevBenchmarks` | The `dev benchmark` registry. `All()` returns the benchmarks the repo adds in its `AddRepoBenchmarks` partial method; none by default |
| `DevBenchmarkRunner` (`DevBenchmarkRunOptions`) | Prepares base and head, discards warmup rounds, takes interleaved samples (order alternates per round), and returns the comparison |
| `BenchmarkComparison` (`BenchmarkVerdict`, `BenchmarkSideStatistics`) | Pure statistics: medians, MADs, the head/base ratio, the noise band, and the `win` / `noise` / `regression` verdict |
| `DevBenchmarkResult` (`DevBenchmarkRevision`) | The `dev-benchmark/v1` JSON result and the stderr summary line |
| `BenchmarkBaseCheckout` | Resolves `--base`, checks it out into a temporary detached worktree (hooks off), reads the head commit and dirty flag, and removes the worktree afterwards |
| `ProcessInvocationBenchmark` | Opt-in ready-made benchmark (`content/any/benchmarks/`): publish a project (AOT by default) from each tree and time one process invocation per sample, in ms |
| `ReportedMetricBenchmark` | Opt-in ready-made benchmark (`content/any/benchmarks/`): build a project or runfile from each tree, run it once per sample, and read the sample from a `key=value` stdout line |

## Switching commands

Replace the local build route with this item in the dev CLI project.

```xml
<ItemGroup>
  <Compile Include="$(NuruDevCliContentDirectory)build/build-command.cs" />
</ItemGroup>
```

Use endpoint discovery or map `DevCli.BuildCommand`. Reinstall the CLI with
`dotnet run --file tools/dev-cli/dev.cs -- self-install`. Run `dev build` for minimal
output or `dev build --verbose` for the command and full normal MSBuild output.
The SDK selects the solution in the Git root and builds Release. Replace
`dev build --clean` with `dev clean` followed by `dev build`.

Switch test independently with the [dotnet test runner](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/source/timewarp-nuru-devcli/dev-test.md#dotnet-test).

## Configuration

### Configuration file location

DevCli reads `.tools/timewarp/dev-cli/dev.jsonc`, else the pilot `.tools/devcli/dev.jsonc`, else
the legacy `.timewarp/dev.jsonc`, else uses defaults, from the repository or linked-worktree root. Explicit values win over the file.
`DevCliConfigLocator` is the one rule. See [dev-config.md](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/source/timewarp-nuru-devcli/dev-config.md) for the precedence,
what happens when more than one file exists, errors, and the staged migration.

### Package set

`check-version`'s package set is resolved with this precedence: `--package` (single ad-hoc
run) → `checkVersionConfig.packages` in `dev.jsonc` (explicit repo-level override) →
**derived** from every project under `source/**/*.csproj` with `IsPackable=true` (via
`dotnet msbuild -getProperty:IsPackable,PackageId`, no build/restore needed). Most repos need
no configuration at all — the derived set is correct as long as packable projects live under a
`source/` directory at the repo root, following the convention that project layout mirrors
package boundaries.

Create a `dev.jsonc` file ([location](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/source/timewarp-nuru-devcli/dev-config.md)) only to override the derived set:

```jsonc
{
  "checkVersionConfig": {
    // packages: comma-separated NuGet package IDs to check.
    // Optional — omit to use the derived (IsPackable=true) set under source/.
    "packages": "TimeWarp.Nuru,TimeWarp.Nuru.Analyzers",
    // feeds: nuget.org | github-packages, comma-separated. Default: nuget.org.
    "feeds": "nuget.org"
  }
}
```

If neither file exists, `IRepoConfigService` returns defaults and the package set is fully
derived.

### Feeds (`checkVersionConfig.feeds`)

`feeds` names the feeds the repo publishes to. `check-version` and `dev release` read only
those feeds to decide whether a version is already published. Both commands resolve the key the
same way, and there is no separate switch.

| Value | Feeds read |
|-------|------------|
| absent | nuget.org (the default) |
| `"nuget.org"` | nuget.org |
| `"github-packages"` | the org GitHub Packages feed (`https://nuget.pkg.github.com/TimeWarpEngineering/index.json`) |
| `"nuget.org,github-packages"` | both; a version on either is published |

The grammar matches `packages`: comma-separated, entries trimmed, empty entries ignored. Names
are case-insensitive. An unknown name, or a value that names no feed (`""`, `","`), is a
configuration error. Both commands report it and exit 1 before any network call.

A repo that does not publish to GitHub Packages never needs `packages: read` for check-version.
Without `github-packages`, DevCli never contacts GitHub Packages and never looks for a token. A
repo that publishes there declares it, and then its token needs `read:packages` (in GitHub
Actions, `packages: read` on the job). See the 4.0.0-beta.8 migration note below for the
refusal when that feed cannot be read.

## Prerelease distance (`check-version`)

After the source version and the latest published NuGet version, `check-version` states the
distance when that distance is a single prerelease number:

```text
Source is 5 prerelease increments ahead of v2.0.0-beta.9
```

The pair has to share major, minor, and patch (NuGet core normalization applies, so `2.0` and
`2.0.0` match) and the same prerelease label, with only the numeric identifier different
(`beta.9` → `beta.14` is 5). A major, minor, or patch change, a different label, a prerelease
that is not `{label}.{number}`, or no published version prints both versions and omits the
distance line. The command does not invent a metric for those shapes.

A distance of 1 is a normal bump: the distance line prints, and there is no warning. A distance
of 0 is the existing already-released failure (exit 1); the distance line is the only addition.
A distance greater than 1 means intermediate numbers were bumped and never published. The warning
counts those intermediates (distance minus the source version, which is the one being released)
and the process exits 0, because a deliberate jump is legitimate:

```text
4 version(s) were bumped but never released — was a release step skipped?
```

Pass `--strict` to exit non-zero when that warning is present, for a CI job that should fail a
skipped release step. `--strict` does not change the distance-0 already-released failure, and it
does not fail a one-increment bump. The "safe to release" line means this exact source
version is absent from NuGet; `--strict` fails the gap, not that membership check.

`PrereleaseDistance` (namespace `DevCli`) is the pure function behind the line. A consuming repo
that already declares that type name fails to compile with `CS0101`.

## Pull request build decision

The fleet standard for pull request CI (decided in timewarp-ganda tasks 476, 479, 565, 587):

- One workflow, `.github/workflows/workflow.yml`. Its `pull_request` trigger has **no `paths`
  or `paths-ignore` filter**, so every pull request reports the `CI` check and a docs-only pull
  request is never refused at merge for a missing check. The `push` trigger may keep a filter.
- The decision "does this pull request need build and test?" is made in `dev workflow` (C#), not
  in YAML, by `PullRequestBuildClassifier` in this package. A rule change ships in a DevCli
  version, and the pin-currency audit carries it to every repo.

### The one call

A repo's `workflow` command makes this call before it builds, in pull request mode:

```csharp
PullRequestBuildDecision pullRequestBuildDecision = await PullRequestBuildClassifier.DecideAsync(repoRoot, cancellationToken);
Terminal.WriteLine(pullRequestBuildDecision.Message);
if (!pullRequestBuildDecision.RequiresBuild)
{
  return Unit.Value; // skip build and test; the run still reports success
}
```

`repoRoot` is the repository root or any directory inside it, including inside a linked worktree;
the call resolves the root as described in
[Configuration file location](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/source/timewarp-nuru-devcli/dev-config.md). The call:

1. Reads `GITHUB_EVENT_NAME`. Anything other than `pull_request` builds, including `push`,
   `release`, `workflow_dispatch`, and a local run with no event name.
2. Reads `pull_request.base.sha` and `pull_request.head.sha` from the file at
   `GITHUB_EVENT_PATH`.
3. Runs `git diff --name-only --no-renames base...head` in `repoRoot`. A moved file is listed at
   both paths, so a move out of a build root builds. The checkout needs the history between
   the two commits (`fetch-depth: 0`); a shallow checkout fails the diff, and a failed diff builds.
4. Reads `pullRequestBuild` from `.tools/timewarp/dev-cli/dev.jsonc`, else `.tools/devcli/dev.jsonc`,
   else `.timewarp/dev.jsonc`, and applies the rule below. When more than one exists and they
   differ, the message ends with the warning.

An unreadable event, a failed diff, and an unreadable or invalid `dev.jsonc` build. Only a
definite all-non-build diff skips.

### The rule

A pull request skips build and test only when **every** changed path is a non-build path.
DevCli extends ganda's `WorkflowChangeFilter.RequiresBuild` to cover local GitHub actions.

| Path | Result |
|------|--------|
| `.github/workflows/**`, `.github/actions/**` | build, always |
| `source/**`, `tests/**`, `tools/**`, `msbuild/**` (markdown too) | build, always |
| `kanban/**`, `documentation/**`, `assets/**`, `notes/**`, the rest of `.github/**` | skip |
| a file named `.editorconfig` anywhere else (warnings are errors) | build |
| a file named `.gitignore` | skip |
| any other `*.md` | skip |
| anything else | build |
| an empty diff | skip |

### Repo additions (`pullRequestBuild`)

A repo extends the lists in `dev.jsonc`. It does not fork the rule:

```jsonc
{
  "pullRequestBuild": {
    // Always build, even when a default non-build path covers them
    // (here: files packed into the nupkgs).
    "buildPaths": ["readme.md", "assets/logo.png"],
    // Extra non-build trees and files.
    "nonBuildPaths": ["skills/**", ".agent/**"]
  }
}
```

An entry is a repo-relative path. `dir`, `dir/`, and `dir/**` mean the directory tree; anything
else is one exact path (`readme.md` is the root readme only). No other wildcards: an entry with
`*` or `?` anywhere else is invalid, and an invalid entry makes the decision build with a message
naming it. `buildPaths` win over every non-build list. `nonBuildPaths` cannot make `source/`,
`tests/`, `tools/`, `msbuild/`, `.github/workflows/`, `.github/actions/`, or `.editorconfig` non-build.
The rule checks those first.

The additions live in `dev.jsonc`, not in a call argument, so the call is the same line in
every repo (ganda's audit looks for it) and the additions are data that a person or an audit
reads without parsing C#.

### Split CI jobs

A workflow that runs build and test in several jobs runs the decision once, in a first job, and
gates the others on its output. timewarp-nuru does this: `dev workflow --stage classify` makes
the one call and writes `code=true|false` to `GITHUB_OUTPUT`; the stage jobs run only when
`code != 'false'`, and the required `ci` job is skipped (which reports success) on `false`.

## Repo audit checks (`dev audit`)

DevCli owns the `audit` route; a repo adds `IDevAuditCheck`s, an optional pass cache, and
in-process subset runs. See [dev-audit.md](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/source/timewarp-nuru-devcli/dev-audit.md).

## Machine and checkout checks (`dev doctor`)

`dev audit` checks the repo's tracked content and its fixes are commits. `dev doctor` checks the
machine and the checkout, and its fixes never change a tracked file. On a fresh clone with no
`./bin/dev`, run it as `dotnet run tools/dev-cli/dev.cs doctor`. See [dev-doctor.md](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/source/timewarp-nuru-devcli/dev-doctor.md).

## Running tests (`dev test`)

`dev test` runs the repo's full suite, or `dev test <file1> <file2> ...` runs only those files,
each alone and in order, with Jaribu's `--filter`, `--filter-tag`, `--exclude-tag`,
`--filter-class` and `--filter-method`. It is opt-in; the repo registers how tests run. See
[dev-test.md](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/source/timewarp-nuru-devcli/dev-test.md).

## Benchmark contract (`dev benchmark`)

Every TimeWarp repo answers the same perf-sweep questions the same way:

| Command | Answer |
|---------|--------|
| `dev benchmark list` | The named benchmarks this repo offers. Nothing printed (exit 0) means the repo does not take part in a perf sweep |
| `dev benchmark run <name> --base <git-ref>` | Is the working tree faster or slower than `<git-ref>` on this benchmark? One JSON object on stdout |

DevCli owns both routes and the plumbing: checking out the base, building and running both
sides, the ratio, the noise band and the verdict. A repo only names its benchmarks.

### What `run` does

1. Resolves `--base` with `git rev-parse --verify <ref>^{commit}`. It does not fetch, so run
   `git fetch` first for `origin/master`. A branch, tag or SHA works.
2. Checks the base out into a temporary detached `git worktree` under the system temp
   directory, with repo hooks off. Head is the current working tree, uncommitted changes
   included (`"dirty": true` in the result).
3. Calls the benchmark's `PrepareAsync` for base, then for head. Build output goes to
   `artifacts/benchmarks/<name>/base` and `/head`. The benchmark definition is the head's
   code, applied to both trees, so it must build from any tree that has the paths it names.
4. Takes `--warmup` rounds (default 3, discarded), then `--samples` rounds (default 30). Each
   round measures base and head once; even rounds measure base first, odd rounds head first,
   so drift on the machine hits both sides equally.
5. Compares the two sides and removes the temporary worktree.

Both sides run in one process on one machine, and only the ratio is compared. There is no
stored absolute number: shared CI runners are too noisy for that.

### Ratio, noise band, verdict

A sample is a cost (a wall time, nanoseconds per call); lower is better.

```
spread(side) = 1.4826 * MAD / median        robust relative spread
ratio        = median(head) / median(base)  below 1 is faster
noiseBand    = max(noiseFloor, 3 * 1.2533 * sqrt(spread(base)^2 / n(base) + spread(head)^2 / n(head)))

ratio < 1 - noiseBand  -> win
ratio > 1 + noiseBand  -> regression
otherwise              -> noise
```

The band is three standard errors of the relative difference between the medians.
`--noise-floor` (default `0.02`, 2%) keeps two very quiet sides from calling a tiny change a
win. Medians and MADs, not means, so one descheduled sample does not move the answer.

### Output

stdout carries only the result (schema `dev-benchmark/v1`); progress and one summary line go
to stderr:

```json
{
  "schema": "dev-benchmark/v1",
  "benchmark": "aot-startup",
  "unit": "ms",
  "base": { "ref": "origin/master", "commit": "<sha>", "dirty": false, "median": 2.713, "mad": 0.1517, "samples": 30 },
  "head": { "ref": "HEAD", "commit": "<sha>", "dirty": true, "median": 2.8074, "mad": 0.0828, "samples": 30 },
  "ratio": 1.0348,
  "noiseBand": 0.0788,
  "verdict": "noise"
}
```

Exit 0 means a verdict was produced, whatever it is; read `verdict`. Exit 1 means there is no
verdict (unknown name, no `--base`, a ref that names no commit, a failed build, a failing
sample) and nothing is written to stdout.

### What a repo implements

Implement `IDevBenchmark` (or use a ready-made one) in your own `tools/dev-cli`, and register
it by implementing the `AddRepoBenchmarks` partial method once.

The two ready-made benchmarks are opt-in. The package's props do not compile
`content/any/benchmarks/`: each is an internal class that only your `AddRepoBenchmarks`
constructs, so a repo that compiled one without constructing it would fail CA1812. Compile
the ones you use:

```xml
<ItemGroup>
  <Compile Include="$(NuruDevCliContentDirectory)benchmarks/process-invocation-benchmark.cs" />
  <Compile Include="$(NuruDevCliContentDirectory)benchmarks/reported-metric-benchmark.cs" />
</ItemGroup>
```

`NuruDevCliContentDirectory` is the package's `content/any/` folder, set by its props.
Then register them:

```csharp
namespace DevCli;

internal static partial class DevBenchmarks
{
  static partial void AddRepoBenchmarks(List<IDevBenchmark> benchmarks)
  {
    // Cold start: publish (AOT) from each tree, time one invocation per sample.
    benchmarks.Add(new ProcessInvocationBenchmark(
      name: "aot-startup",
      description: "Cold start of an AOT-published sample app",
      projectPath: "benchmarks/startup-app/startup-app.csproj",
      executableName: "startup-app",
      arguments: ["--version"]));

    // In-process metric: build from each tree, run once per sample, read `key=value` from stdout.
    benchmarks.Add(new ReportedMetricBenchmark(
      name: "dispatch",
      description: "Nanoseconds per dispatched call",
      unit: "ns",
      path: "benchmarks/dispatch/dispatch.cs",
      assemblyName: "dispatch",
      metricKey: "per-call-ns"));
  }
}
```

A custom benchmark implements `Name`, `Description`, `Unit`, and
`PrepareAsync(DevBenchmarkTree devBenchmarkTree, CancellationToken)`. `PrepareAsync` builds from
`devBenchmarkTree.Root` into `devBenchmarkTree.OutputDirectory` and returns an `IDevBenchmarkSide` whose
`MeasureAsync` returns one sample. Throw `InvalidOperationException` with a full message when
the tree cannot be built or a sample fails. Keep one sample short (milliseconds to a second or
two): the run takes `2 * (warmup + samples)` of them.

The registry is a partial method for the same reasons as `DevAuditChecks` (see
[Repo audit checks](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/source/timewarp-nuru-devcli/dev-audit.md)): source-only, AOT-safe, no reflection or DI.
A repo without benchmarks writes nothing.

Bench runs stay off the pull request path. They are for a perf sweep or a manual check.

## Installation

Add the package to your project:

```bash
dotnet add package TimeWarp.Nuru.DevCli
```

The source files will be automatically included in your project's compilation via the `.props` file.

## Requirements

- NuGet restores TimeWarp.Nuru, TimeWarp.Terminal, TimeWarp.Mediator, TimeWarp.Amuru and
  TimeWarp.Amuru.Tools as dependencies of DevCli. If your project pins any of these packages
  directly, use at least the version required by DevCli.
- Global usings in the consuming project. The content files have no file-level `using`
  directives (TimeWarp.SourceGenerators TW0007), so the consumer's `global-usings.cs` (or
  `<Using Include>` items) must import `System`, `System.Collections.Generic`,
  `System.Diagnostics`, `System.IO`, `System.Linq`, `System.Net.Http`, `System.Threading`,
  `System.Threading.Tasks`, `Microsoft.Extensions.DependencyInjection`, `TimeWarp.Amuru`,
  `TimeWarp.Mediator`, `TimeWarp.Nuru`, `TimeWarp.Terminal`, and `DevCli`. Types from any
  other namespace are fully qualified in the content.

## Usage

The endpoints will be automatically discovered when you use `DiscoverEndpoints()`:

```csharp
NuruApp nuruApp = NuruApp.CreateBuilder()
  .ConfigureServices(services =>
  {
    // Register required services
    services.AddSingleton<IRepoCleanService, RepoCleanService>();
    services.AddSingleton<NuGetVersionService>();
    services.AddSingleton<IRepoConfigService, RepoConfigService>();
    services.AddSingleton<IPackableProjectService, PackableProjectService>();
  })
  .UseMicrosoftDependencyInjection()
  .DiscoverEndpoints()
  .Build();

return await nuruApp.RunAsync(args);
```

## Migration Notes

Breaking changes and the steps a consuming repo takes for each release are in
[migration-notes.md](https://github.com/TimeWarpEngineering/timewarp-nuru/blob/master/source/timewarp-nuru-devcli/migration-notes.md).

## Source-Only Package

This is a **source-only NuGet package**. The endpoint and service files are included in your project's compilation, not as a compiled assembly. This is required for Nuru's source generators to work correctly.

### Why Source-Only?

Nuru uses source generators to create route matching code at compile time. The generator needs to see the endpoint class definitions in your project's source. Traditional NuGet packages with compiled DLLs would hide the source from the generator.

### Creating Your Own Source-Only Endpoint Packages

This package serves as a reference for creating your own reusable endpoint packages:

1. Create a project with `IncludeBuildOutput=false`
2. Place endpoint files in `content/any/endpoints/`
3. Place service files in `content/any/services/`. Put a type only the consumer constructs
   (such as this package's `content/any/benchmarks/`) in a folder the props do not compile,
   so a consumer that does not use it does not fail CA1812
4. Create a `.props` file in `build/` to include the content files
5. Pack the project as a NuGet package

Example `.props` file:

```xml
<Project>
  <ItemGroup>
    <Compile Include="$(MSBuildThisFileDirectory)../content/any/endpoints/*.cs" Visible="false" />
    <Compile Include="$(MSBuildThisFileDirectory)../content/any/services/*.cs" Visible="false" />
  </ItemGroup>
</Project>
```
